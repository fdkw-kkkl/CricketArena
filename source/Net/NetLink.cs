using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace CricketArena
{
    /// <summary>
    /// 一条 TCP 连接。后台线程负责收帧、拆帧、校验，主线程用 TryReceive 取（不跨线程碰 Unity）。
    /// 只做局域网/直连，不做重传（TCP 本身可靠）。
    /// </summary>
    internal sealed class NetLink : IDisposable
    {
        internal struct NetFrame
        {
            public ushort Msg;
            public byte[] Payload;
        }

        private TcpClient _tcp;
        private NetworkStream _stream;
        private Thread _reader;
        private readonly ConcurrentQueue<NetFrame> _inbox = new ConcurrentQueue<NetFrame>();
        // 4.29.12：发送改到后台线程（有界队列 + 写超时）。以前主线程在 Write 里等对方读数据，
        // 对端一卡整帧冻住，看起来像死机。
        private readonly ConcurrentQueue<byte[]> _outq = new ConcurrentQueue<byte[]>();
        private Thread _writer;
        // 4.29.13：发完立刻叫醒写线程，别让它靠 Sleep 轮询（Windows 的 Sleep(2) 实际睡 15 毫秒，
        // 每一包都白等一个调度周期，ping 的往返、开战握手都被拖慢）。
        private readonly AutoResetEvent _sendSignal = new AutoResetEvent(false);
        private const int MaxQueuedFrames = 128;
        private const int SendTimeoutMs = 5000;
        private volatile bool _closed;
        private volatile bool _alive;

        public string LastError = "";
        // 4.29.15：后台连接的结果记在「这一条链路」自己身上。以前写在 NetSession 的静态字段里，
        // 上一次连接线程晚收尾一拍，就会把新一次连接的「完成 / 成功」提前盖掉 ——
        // 新连接被当成超时误关，表现是「重连时好时坏」。
        public volatile bool ConnectDone;
        public volatile bool ConnectOk;
        public bool Alive => _alive && !_closed;
        public bool HasInbox => !_inbox.IsEmpty;

        /// <summary>
        /// 连对方。域名也支持（樱花映射给的就是「节点域名:端口」），解析失败单独报错；
        /// 一个域名可能解析出多个 IPv4，按总预算逐个试，不会每个都等满。
        /// </summary>
        public bool Connect(string host, int port, int timeoutMs)
        {
            host = (host ?? "").Trim();
            if (host.Length == 0) { LastError = "地址是空的"; return false; }
            if (timeoutMs < 1000) timeoutMs = 1000;

            var targets = new List<IPAddress>();
            IPAddress one;
            if (IPAddress.TryParse(host, out one))
            {
                targets.Add(one);
            }
            else
            {
                try
                {
                    var all = Dns.GetHostAddresses(host);
                    foreach (var ad in all)
                        if (ad.AddressFamily == AddressFamily.InterNetwork) targets.Add(ad);
                }
                catch (Exception ex)
                {
                    LastError = "域名解析失败：" + host + "（" + ex.Message + "）";
                    return false;
                }
                if (targets.Count == 0)
                {
                    LastError = "域名解析失败：" + host + " 没有 IPv4 地址";
                    return false;
                }
            }

            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            string last = "连不上 " + host + ":" + port;
            foreach (var ip in targets)
            {
                int left = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
                if (left < 800) break;
                var tcp = new TcpClient { NoDelay = true };
                try
                {
                    IAsyncResult ar = tcp.BeginConnect(ip, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(left))
                    {
                        try { tcp.Close(); } catch { }
                        last = "连接超时（" + host + ":" + port + "）—— 对方没开房，或樱花映射的隧道还没启动";
                        continue;
                    }
                    tcp.EndConnect(ar);
                    Adopt(tcp);
                    return true;
                }
                catch (SocketException se)
                {
                    last = ExplainConnect(se, host, port);
                    try { tcp.Close(); } catch { }
                }
                catch (Exception ex)
                {
                    last = "连不上 " + host + ":" + port + " —— " + ex.Message;
                    try { tcp.Close(); } catch { }
                }
            }
            LastError = last;
            return false;
        }

        private static string ExplainConnect(SocketException se, string host, int port)
        {
            switch (se.SocketErrorCode)
            {
                case SocketError.ConnectionRefused:
                    return "对方没开房，或端口填错了（" + host + ":" + port + "）";
                case SocketError.HostNotFound:
                case SocketError.NoData:
                    return "找不到这个地址：" + host;
                case SocketError.TimedOut:
                    return "连接超时（" + host + ":" + port + "）—— 穿透隧道可能没启动";
                case SocketError.NetworkUnreachable:
                case SocketError.HostUnreachable:
                    return "网络不通（" + host + ":" + port + "）";
                default:
                    return "连不上 " + host + ":" + port + " —— " + se.SocketErrorCode + " " + se.Message;
            }
        }

        public void Adopt(TcpClient tcp)
        {
            try { tcp.NoDelay = true; } catch { }
            _tcp = tcp;
            _stream = tcp.GetStream();
            try { tcp.SendTimeout = SendTimeoutMs; } catch { }
            try { _stream.WriteTimeout = SendTimeoutMs; } catch { }
            _closed = false;
            _alive = true;
            _reader = new Thread(ReadLoop) { IsBackground = true, Name = "CricketNetRead" };
            _reader.Start();
            _writer = new Thread(WriteLoop) { IsBackground = true, Name = "CricketNetWrite" };
            _writer.Start();
        }

        private void ReadLoop()
        {
            var head = new byte[NetProto.FrameHeadLen];
            try
            {
                while (!_closed)
                {
                    if (!ReadFull(head, head.Length)) break;
                    int len = head[0] | (head[1] << 8) | (head[2] << 16) | (head[3] << 24);
                    if (len < NetProto.BodyHeadLen || len > NetProto.MaxBody)
                    {
                        LastError = "帧长度异常：" + len;
                        break;
                    }
                    var body = new byte[len];
                    if (!ReadFull(body, len)) break;
                    ushort msg;
                    byte[] payload;
                    string err;
                    if (!NetProto.TryParse(body, len, out msg, out payload, out err))
                    {
                        LastError = err;
                        break;
                    }
                    _inbox.Enqueue(new NetFrame { Msg = msg, Payload = payload });
                }
            }
            catch (Exception ex)
            {
                if (!_closed) LastError = ex.Message;
            }
            finally
            {
                _alive = false;
                _closed = true;
                try { if (_tcp != null) _tcp.Close(); } catch { }
            }
        }

        private bool ReadFull(byte[] buf, int count)
        {
            int got = 0;
            while (got < count)
            {
                int n;
                try { n = _stream.Read(buf, got, count - got); }
                catch { return false; }
                if (n <= 0) return false;
                got += n;
            }
            return true;
        }

        /// <summary>
        /// 4.29.12：只把帧塞进发送队列就返回，绝不在主线程上写 socket。
        /// 队列积压说明对面根本没在读（或网络卡死），直接判链路有问题。
        /// </summary>
        public bool Send(ushort msg, byte[] payload)
        {
            if (!Alive || _stream == null) return false;
            if (_outq.Count >= MaxQueuedFrames)
            {
                LastError = "发送积压太多（对面一直没收数据），连接已断";
                Close();
                return false;
            }
            try
            {
                _outq.Enqueue(NetProto.Frame(msg, payload));
                _sendSignal.Set();
                return true;
            }
            catch (Exception ex)
            {
                LastError = "发送失败：" + ex.Message;
                Close();
                return false;
            }
        }

        /// <summary>4.29.12：发送线程。卡住的只是这条线程，画面不受影响（最多 5 秒被写超时打断）。</summary>
        private void WriteLoop()
        {
            while (true)
            {
                byte[] frame;
                if (!_outq.TryDequeue(out frame))
                {
                    if (_closed) break;   // Close 之后把队列里剩下的写完就收工
                    _sendSignal.WaitOne(50);   // 4.29.13：有新帧就立刻醒；超过 50 毫秒没动静再看一眼 _closed
                    continue;
                }
                var s = _stream;
                if (s == null) break;
                try
                {
                    s.Write(frame, 0, frame.Length);
                    s.Flush();
                }
                catch (Exception ex)
                {
                    LastError = "发送失败：" + ex.Message;
                    break;
                }
            }
            _alive = false;
            _closed = true;
            try { if (_stream != null) _stream.Close(); } catch { }
            try { if (_tcp != null) _tcp.Close(); } catch { }
        }

        public bool Send(ushort msg, NetWriter w)
        {
            return Send(msg, w == null ? Array.Empty<byte>() : w.ToArray());
        }

        public bool TryReceive(out NetFrame f)
        {
            return _inbox.TryDequeue(out f);
        }

        public void Close()
        {
            _closed = true;
            _alive = false;
            // 4.29.12：发送线程还活着就让它把队列里剩下的（比如 MsgBye）写完再关 socket；
            // 已经没线程了就自己关。Close 本身不做任何阻塞写。
            var wr = _writer;
            if (wr != null && wr.IsAlive) return;
            try { if (_stream != null) _stream.Close(); } catch { }
            try { if (_tcp != null) _tcp.Close(); } catch { }
            // 4.29.16：socket 关掉以后等读线程收尾 —— 它这时候正卡在 Read 上，会立刻返回。
            // 以前不 Join，反复重连会积一堆短命线程，旧读线程还可能往 _inbox 里塞上一条链路的包。
            var rd = _reader;
            if (rd != null && rd.IsAlive && rd != Thread.CurrentThread)
            {
                try { rd.Join(200); } catch { }
            }
            _stream = null;
            _tcp = null;
            _writer = null;
            _reader = null;
        }

        public void Dispose() { Close(); }
    }
}
