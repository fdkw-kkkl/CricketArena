using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace CricketArena
{
    /// <summary>
    /// 4.23.83：联机用的封包格式。
    /// 一帧 = 4 字节大端长度 + UTF-8 正文，正文是「类型 + 换行 + 负载」。
    /// 纯 C#，不带 Unity 依赖，可以由 tests/net 直接编译测试。
    /// </summary>
    public static class NetCodec
    {
        public const int MaxBody = 65535;

        public static byte[] Pack(string type, string payload)
        {
            string body = (type ?? "") + "\n" + (payload ?? "");
            byte[] raw = Encoding.UTF8.GetBytes(body);
            if (raw.Length > MaxBody) throw new ArgumentException("联机消息太长：" + raw.Length);
            byte[] frame = new byte[raw.Length + 4];
            frame[0] = (byte)((raw.Length >> 24) & 0xFF);
            frame[1] = (byte)((raw.Length >> 16) & 0xFF);
            frame[2] = (byte)((raw.Length >> 8) & 0xFF);
            frame[3] = (byte)(raw.Length & 0xFF);
            Buffer.BlockCopy(raw, 0, frame, 4, raw.Length);
            return frame;
        }

        public static bool TryParseBody(string body, out string type, out string payload)
        {
            type = null;
            payload = null;
            if (string.IsNullOrEmpty(body)) return false;
            int i = body.IndexOf('\n');
            if (i < 0) { type = body; payload = ""; return true; }
            type = body.Substring(0, i);
            payload = body.Substring(i + 1);
            return type.Length > 0;
        }
    }

    /// <summary>一条收到的消息。</summary>
    public sealed class NetFrame
    {
        public string Type;
        public string Payload;
    }

    /// <summary>
    /// 一条已经建立的连接（TCP）。读在后台线程里跑，收到的消息进队列，游戏线程只取不阻塞。
    /// 任何异常都只把连接标成断开并记下原因，绝不抛到游戏线程。
    /// </summary>
    public sealed class NetLink : IDisposable
    {
        private TcpClient _client;
        private NetworkStream _stream;
        private Thread _reader;
        private readonly ConcurrentQueue<NetFrame> _inbox = new ConcurrentQueue<NetFrame>();
        private readonly object _sendLock = new object();
        private volatile bool _closed;
        private string _error = "";

        public int RemotePort { get; private set; }

        public bool Connected { get { return !_closed && _client != null && _client.Connected; } }

        public string LastError { get { return _error; } }

        internal static NetLink Adopt(TcpClient c, string who)
        {
            NetLink link = new NetLink();
            link._client = c;
            try { c.NoDelay = true; } catch { }
            link._stream = c.GetStream();
            try { link.RemotePort = ((IPEndPoint)c.Client.RemoteEndPoint).Port; } catch { link.RemotePort = 0; }
            link._reader = new Thread(link.ReadLoop);
            link._reader.IsBackground = true;
            link._reader.Name = "CricketArenaNet-" + who;
            link._reader.Start();
            return link;
        }

        public static NetLink Join(string host, int port, int timeoutMs, out string error)
        {
            error = "";
            TcpClient c = new TcpClient();
            try
            {
                if (timeoutMs < 1000) timeoutMs = 1000;
                IAsyncResult ar = c.BeginConnect(host, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs))
                {
                    error = "连接 " + host + ":" + port + " 超时（" + (timeoutMs / 1000) + " 秒），检查地址、端口和防火墙";
                    try { c.Close(); } catch { }
                    return null;
                }
                c.EndConnect(ar);
                return Adopt(c, "client");
            }
            catch (Exception ex)
            {
                error = "连接失败：" + ex.Message;
                try { c.Close(); } catch { }
                return null;
            }
        }

        private void ReadLoop()
        {
            byte[] header = new byte[4];
            try
            {
                while (!_closed)
                {
                    if (!ReadFull(header, 4)) break;
                    int len = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
                    if (len < 0 || len > NetCodec.MaxBody) { _error = "收到的包长度异常：" + len; break; }
                    byte[] body = new byte[len];
                    if (!ReadFull(body, len)) break;
                    string type, payload;
                    if (NetCodec.TryParseBody(Encoding.UTF8.GetString(body, 0, len), out type, out payload))
                        _inbox.Enqueue(new NetFrame { Type = type, Payload = payload });
                }
            }
            catch (Exception ex)
            {
                _error = ex.Message;
            }
            finally
            {
                _closed = true;
                if (string.IsNullOrEmpty(_error)) _error = "对方断开了连接";
            }
        }

        private bool ReadFull(byte[] buf, int count)
        {
            int off = 0;
            while (off < count)
            {
                int n = _stream.Read(buf, off, count - off);
                if (n <= 0) return false;
                off += n;
            }
            return true;
        }

        public bool Send(string type, string payload)
        {
            if (!Connected) return false;
            byte[] frame;
            try { frame = NetCodec.Pack(type, payload); }
            catch (Exception ex) { _error = ex.Message; return false; }
            try
            {
                lock (_sendLock)
                {
                    _stream.Write(frame, 0, frame.Length);
                    _stream.Flush();
                }
                return true;
            }
            catch (Exception ex)
            {
                _error = "发送失败：" + ex.Message;
                _closed = true;
                return false;
            }
        }

        public bool TryReceive(out NetFrame frame)
        {
            return _inbox.TryDequeue(out frame);
        }

        public void Dispose()
        {
            _closed = true;
            try { if (_stream != null) _stream.Close(); } catch { }
            try { if (_client != null) _client.Close(); } catch { }
            _stream = null;
            _client = null;
        }
    }

    /// <summary>建房间：后台线程 accept 一个连接，游戏线程用 TryTake 取结果，不会卡帧。</summary>
    public sealed class NetListener : IDisposable
    {
        private TcpListener _lis;
        private Thread _thread;
        private volatile bool _stop;
        private volatile NetLink _link;
        private volatile string _error = "";

        public string LastError { get { return _error; } }

        public bool Start(int port)
        {
            try
            {
                _lis = new TcpListener(IPAddress.Any, port);
                _lis.Start();
                _thread = new Thread(Loop);
                _thread.IsBackground = true;
                _thread.Name = "CricketArenaNet-listen";
                _thread.Start();
                return true;
            }
            catch (Exception ex)
            {
                _error = "端口 " + port + " 用不了：" + ex.Message;
                return false;
            }
        }

        private void Loop()
        {
            try
            {
                while (!_stop)
                {
                    if (!_lis.Pending()) { Thread.Sleep(30); continue; }
                    TcpClient c = _lis.AcceptTcpClient();
                    _link = NetLink.Adopt(c, "host");
                    return;
                }
            }
            catch (Exception ex)
            {
                if (!_stop) _error = ex.Message;
            }
        }

        public NetLink TryTake()
        {
            NetLink link = _link;
            _link = null;
            return link;
        }

        public void Dispose()
        {
            _stop = true;
            try { if (_lis != null) _lis.Stop(); } catch { }
        }
    }

    /// <summary>
    /// 4.23.83：一次联机会话的状态机（建房间 / 加入 / 握手 / 心跳 / 互发选招）。
    /// 同样不依赖 Unity，Tick() 由游戏线程每帧调一次；所有异常都收在自己的状态里。
    /// </summary>
    public sealed partial class NetSession
    {
        public const int StateOff = 0;
        public const int StateWaiting = 1;
        public const int StateConnecting = 2;
        public const int StateHandshake = 3;
        public const int StateReady = 4;
        public const int StateClosed = 5;

        public int State = StateOff;
        public string StateText = "未联机";
        public string LastError = "";
        public string RemoteName = "";
        public string RemoteVersion = "";
        public int LatencyMs = -1;
        public int RemotePickRound = -1;
        public string RemotePickAction = "";
        public string LocalVersion = "";
        public string LocalName = "";
        public int LocalPort;

        private NetLink _link;
        private NetListener _listener;
        private Thread _joinThread;
        private volatile bool _joinDone;
        private volatile string _joinError = "";
        private volatile NetLink _joinLink;
        private volatile bool _abort;
        private DateTime _stateAt = DateTime.UtcNow;
        private DateTime _helloAt = DateTime.UtcNow;
        private DateTime _pingAt = DateTime.UtcNow;
        private DateTime _pingSentAt = DateTime.UtcNow;

        public bool IsReady { get { return State == StateReady; } }

        public bool IsAlive { get { return State == StateWaiting || State == StateConnecting || State == StateHandshake || State == StateReady; } }

        public void StartHost(int port, string version, string name)
        {
            Stop();
            LocalVersion = version ?? "";
            LocalName = name ?? "";
            LocalPort = port;
            _listener = new NetListener();
            if (!_listener.Start(port))
            {
                Fail("建房间失败：" + _listener.LastError);
                _listener = null;
                return;
            }
            State = StateWaiting;
            StateText = "房间已开，等对方连进来（端口 " + port + "）";
            _stateAt = DateTime.UtcNow;
        }

        public void StartJoin(string host, int port, string version, string name, int timeoutMs)
        {
            Stop();
            LocalVersion = version ?? "";
            LocalName = name ?? "";
            LocalPort = port;
            State = StateConnecting;
            StateText = "正在连接 " + host + ":" + port + " …";
            _stateAt = DateTime.UtcNow;
            _joinDone = false;
            _joinError = "";
            _joinLink = null;
            _abort = false;
            string h = host;
            int p = port;
            int to = timeoutMs;
            _joinThread = new Thread(delegate ()
            {
                string err = "";
                NetLink link = NetLink.Join(h, p, to, out err);
                if (_abort) { if (link != null) link.Dispose(); return; }
                _joinError = err ?? "";
                _joinLink = link;
                _joinDone = true;
            });
            _joinThread.IsBackground = true;
            _joinThread.Name = "CricketArenaNet-join";
            _joinThread.Start();
        }

        public void Stop()
        {
            _abort = true;
            if (_listener != null) { _listener.Dispose(); _listener = null; }
            if (_link != null) { _link.Dispose(); _link = null; }
            NetLink pending = _joinLink;
            _joinLink = null;
            if (pending != null) pending.Dispose();
            _joinDone = false;
            State = StateOff;
            StateText = "未联机";
            LastError = "";
            LatencyMs = -1;
            RemoteName = "";
            RemoteVersion = "";
            RemotePickRound = -1;
            RemotePickAction = "";
            ResetRelay();
        }

        public void Tick()
        {
            if (State == StateOff || State == StateClosed) return;
            DateTime now = DateTime.UtcNow;

            if (State == StateWaiting && _listener != null)
            {
                NetLink got = _listener.TryTake();
                if (got != null)
                {
                    _listener.Dispose();
                    _listener = null;
                    BeginLink(got, now);
                }
                else if (!string.IsNullOrEmpty(_listener.LastError))
                {
                    Fail("建房间失败：" + _listener.LastError);
                    return;
                }
                else if ((now - _stateAt).TotalSeconds > 600.0)
                {
                    Fail("等了 10 分钟没人连进来，房间已关闭");
                    return;
                }
            }

            if (State == StateConnecting && _joinDone)
            {
                _joinDone = false;
                NetLink got = _joinLink;
                _joinLink = null;
                // 4.23.84：中继模式连上的是中继服务器，先走登记 / 列表 / 撮合，撮合完才进握手。
                if (got != null) { if (RelayActive) BeginRelayLink(got, now); else BeginLink(got, now); }
                else { Fail(string.IsNullOrEmpty(_joinError) ? "连接失败" : _joinError); return; }
            }

            if (_link == null) return;

            // 4.23.83：先抓本地引用。Handle 收到 bye 会走 Fail 把 _link 置空，
            // 原来直接 while (_link.TryReceive(...)) 会在这一轮之后再解引用空对象（NetTest 已复现）。
            NetLink link = _link;
            NetFrame f;
            while (link.TryReceive(out f))
            {
                if (RelayActive && !RelayBridged) HandleRelay(f, now);
                else Handle(f, now);
                if (_link != link) return;
                if (RelayJustBridged)
                {
                    // 中继把我们俩接上了：从这里开始就是一条普通连接，双方各发一次 hello。
                    RelayJustBridged = false;
                    BeginLink(link, now);
                }
            }
            if (State == StateClosed || State == StateOff) return;

            if (!link.Connected)
            {
                Fail(string.IsNullOrEmpty(link.LastError) ? "对方断开了连接" : link.LastError);
                return;
            }
            if (State == StateHandshake && (now - _helloAt).TotalSeconds > 10.0)
            {
                Fail("握手超时：对方没有回话（版本不一致或对方没装同一个 MOD 时会这样）");
                return;
            }
            if (State == StateReady && (now - _pingAt).TotalSeconds > 1.5) SendPing(now);
            else if (RelayMode == RelayBrowse && (now - _relayListAt).TotalSeconds > 2.0) SendRelayList(now);
        }

        private void BeginLink(NetLink link, DateTime now)
        {
            _link = link;
            State = StateHandshake;
            StateText = "已连上，正在交换版本与出招…";
            _helloAt = now;
            _link.Send("hello", (LocalVersion ?? "") + "|" + (LocalName ?? ""));
        }

        private void Handle(NetFrame f, DateTime now)
        {
            if (f == null || string.IsNullOrEmpty(f.Type)) return;
            if (f.Type == "hello")
            {
                string v = f.Payload ?? "";
                string n = "";
                int bar = v.IndexOf('|');
                if (bar >= 0) { n = v.Substring(bar + 1); v = v.Substring(0, bar); }
                RemoteVersion = v;
                RemoteName = n;
                if (State == StateHandshake)
                {
                    State = StateReady;
                    StateText = "已连上" + (string.IsNullOrEmpty(n) ? "对方" : "：" + n);
                    _pingAt = DateTime.UtcNow;
                    SendPing(now);
                }
                return;
            }
            if (f.Type == "ping") { if (_link != null) _link.Send("pong", f.Payload ?? ""); return; }
            if (f.Type == "pong")
            {
                double ms = (DateTime.UtcNow - _pingSentAt).TotalMilliseconds;
                if (ms >= 0 && ms < 60000) LatencyMs = (int)Math.Round(ms);
                _pingAt = DateTime.UtcNow;
                return;
            }
            if (f.Type == "pick")
            {
                string p = f.Payload ?? "";
                int bar = p.IndexOf('|');
                if (bar > 0)
                {
                    int rd;
                    if (int.TryParse(p.Substring(0, bar), out rd))
                    {
                        RemotePickRound = rd;
                        RemotePickAction = p.Substring(bar + 1);
                    }
                }
                return;
            }
            if (f.Type == "bye")
            {
                Fail(string.IsNullOrEmpty(f.Payload) ? "对方结束了联机" : f.Payload);
            }
        }

        private void SendPing(DateTime now)
        {
            _pingAt = now;
            _pingSentAt = now;
            if (_link != null) _link.Send("ping", "1");
        }

        public bool SendPick(int round, string action)
        {
            if (_link == null || !IsReady) return false;
            return _link.Send("pick", round + "|" + (action ?? ""));
        }

        public bool SendBye()
        {
            if (_link == null) return false;
            bool ok = _link.Send("bye", "对方结束了联机");
            Stop();
            return ok;
        }

        private void Fail(string why)
        {
            LastError = why ?? "未知错误";
            State = StateClosed;
            StateText = "已断开：" + LastError;
            if (_link != null) { _link.Dispose(); _link = null; }
            if (_listener != null) { _listener.Dispose(); _listener = null; }
            LatencyMs = -1;
        }
    }
}