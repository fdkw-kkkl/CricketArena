using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace CricketArena
{
    /// <summary>局域网里看到的一间房。</summary>
    internal sealed class NetRoomInfo
    {
        public string Name = "";
        public string Address = "";
        public int Port;
        public string Fighter = "";
        public string Code = "";          // 4.28.0：房主开房时生成的 4 位房间码，随广播一起发
        public float SeenAt;
        public string Label => string.IsNullOrEmpty(Name) ? Address + ":" + Port : Name + "（" + Address + ":" + Port + "）";
    }

    /// <summary>
    /// 局域网发现：开房那台机器每秒往 47777 广播一次自己的存在，同时回应查询；
    /// 找房那台机器先广播一次查询，然后一直收。
    /// 组播（mDNS）在很多路由器上被禁，所以这里只用广播 + 单播回应，失败还能手输 IP。
    /// </summary>
    internal sealed class NetDiscovery : IDisposable
    {
        private const string Magic = "CRICKETARENA1";
        private UdpClient _udp;
        private Thread _rx;
        private volatile bool _stop;
        private volatile bool _announce;
        private string _name = "";
        private string _fighter = "";
        private string _code = "";
        private int _port;
        private float _lastSend;
        private readonly ConcurrentQueue<NetRoomInfo> _seen = new ConcurrentQueue<NetRoomInfo>();

        public readonly List<NetRoomInfo> Rooms = new List<NetRoomInfo>();
        public string LastError = "";

        public void StartAnnounce(string name, int port, string fighter, string code)
        {
            _announce = true;
            _name = name ?? "竞技场";
            _port = port;
            _fighter = fighter ?? "";
            _code = code ?? "";
            Open();
            SendNow(true);
            _lastSend = 0f;
        }

        public void StartListen()
        {
            _announce = false;
            Open();
            Query();
        }

        private void Open()
        {
            if (_udp != null) return;
            try
            {
                _udp = new UdpClient();
                _udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _udp.EnableBroadcast = true;
                _udp.Client.Bind(new IPEndPoint(IPAddress.Any, NetProto.DiscoverPort));
                _stop = false;
                _rx = new Thread(ReceiveLoop) { IsBackground = true, Name = "CricketNetDisc" };
                _rx.Start();
            }
            catch (Exception e)
            {
                LastError = "局域网发现打不开（" + e.Message + "），请手输对方地址";
                try { if (_udp != null) _udp.Close(); } catch { }
                _udp = null;
            }
        }

        /// <summary>找房的一方发一次广播查询，让开房那边立刻回应（不用等它下一次广播）。</summary>
        public void Query()
        {
            Send("Q|");
        }

        private void SendNow(bool announce)
        {
            if (!announce) return;
            Send(AnnounceLine());
        }

        /// <summary>广播内容：A|名字|端口|出战角色|房间码。4.28.0 之前的老版本只有前四段，照样能解析。</summary>
        private string AnnounceLine()
        {
            return "A|" + San(_name) + "|" + _port + "|" + San(_fighter) + "|" + San(_code);
        }

        private static string San(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("|", "/").Replace("\n", " ");
        }

        private void Send(string text)
        {
            if (_udp == null) return;
            try
            {
                byte[] b = Encoding.UTF8.GetBytes(Magic + text);
                _udp.Send(b, b.Length, new IPEndPoint(IPAddress.Broadcast, NetProto.DiscoverPort));
            }
            catch (Exception e) { LastError = "广播失败：" + e.Message; }
        }

        private void ReceiveLoop()
        {
            var any = new IPEndPoint(IPAddress.Any, 0);
            while (!_stop)
            {
                try
                {
                    byte[] b = _udp.Receive(ref any);
                    if (b == null || b.Length < Magic.Length + 2) continue;
                    string s = Encoding.UTF8.GetString(b);
                    if (!s.StartsWith(Magic)) continue;
                    string body = s.Substring(Magic.Length);
                    if (body.StartsWith("Q|"))
                    {
                        // 有人找房：我是开房的就立刻单播回应
                        if (_announce)
                        {
                            byte[] r = Encoding.UTF8.GetBytes(Magic + AnnounceLine());
                            try { _udp.Send(r, r.Length, any); } catch { }
                        }
                        continue;
                    }
                    if (!body.StartsWith("A|")) continue;
                    var info = ParseAnnounce(body, any.Address.ToString(), Time.realtimeSinceStartup);
                    if (info == null) continue;
                    if (_announce && info.Port == _port && info.Name == San(_name)) continue;   // 自己播的，忽略
                    _seen.Enqueue(info);
                }
                catch (Exception)
                {
                    if (_stop) return;
                    Thread.Sleep(50);
                }
            }
        }

        /// <summary>
        /// 4.28.0：把一条局域网广播（A|名字|端口|出战角色|房间码）解析成房间。
        /// 老版本发来的只有前四段，房间码就是空；解析不出来返回 null。
        /// </summary>
        public static NetRoomInfo ParseAnnounce(string body, string address, float now)
        {
            if (string.IsNullOrEmpty(body) || !body.StartsWith("A|")) return null;
            string[] f = body.Split('|');
            if (f.Length < 3) return null;
            int port;
            if (!int.TryParse(f[2], out port) || port <= 0) return null;
            return new NetRoomInfo
            {
                Name = f[1] ?? "",
                Port = port,
                Fighter = f.Length > 3 ? f[3] : "",
                Code = f.Length > 4 ? f[4] : "",
                Address = address ?? "",
                SeenAt = now
            };
        }

        /// <summary>主线程每帧调：收进来的房间合并进列表，4 秒没再听到就当作关了房。</summary>
        public void Tick()
        {
            NetRoomInfo info;
            while (_seen.TryDequeue(out info))
            {
                if (info.Address == null) continue;
                var old = Rooms.Find(r => r.Address == info.Address && r.Port == info.Port);
                if (old != null) { old.Name = info.Name; old.Fighter = info.Fighter; old.Code = info.Code; old.SeenAt = info.SeenAt; }
                else Rooms.Add(info);
            }
            float now = Time.realtimeSinceStartup;
            Rooms.RemoveAll(r => now - r.SeenAt > 4f);
            if (_announce && now - _lastSend > 1f)
            {
                _lastSend = now;
                SendNow(true);
            }
        }

        public void UpdateFighter(string fighter) { _fighter = fighter ?? ""; }

        public void Dispose()
        {
            _stop = true;
            try { if (_udp != null) _udp.Close(); } catch { }
            _udp = null;
            Rooms.Clear();
        }
    }

    /// <summary>开房那台机器的 TCP 监听（只接受一个对手）。</summary>
    internal sealed class NetListener : IDisposable
    {
        private TcpListener _l;
        private Thread _t;
        private volatile bool _stop;
        private readonly ConcurrentQueue<TcpClient> _pending = new ConcurrentQueue<TcpClient>();
        public string LastError = "";
        public bool Listening => _l != null;

        public bool Start(int port)
        {
            try
            {
                _l = new TcpListener(IPAddress.Any, port);
                _l.Start(4);
                _stop = false;
                _t = new Thread(AcceptLoop) { IsBackground = true, Name = "CricketNetAccept" };
                _t.Start();
                return true;
            }
            catch (Exception e)
            {
                LastError = "端口 " + port + " 开不了（" + e.Message + "）";
                _l = null;
                return false;
            }
        }

        private void AcceptLoop()
        {
            while (!_stop)
            {
                try
                {
                    TcpClient c = _l.AcceptTcpClient();
                    _pending.Enqueue(c);
                }
                catch (Exception)
                {
                    if (_stop) return;
                    Thread.Sleep(50);
                }
            }
        }

        public bool TryAccept(out TcpClient c)
        {
            return _pending.TryDequeue(out c);
        }

        public void Dispose()
        {
            _stop = true;
            try { if (_l != null) _l.Stop(); } catch { }
            _l = null;
            // 4.29.32：排队里还没被接收的连接也要关掉，否则关房后这些 socket 只能等 GC。
            while (_pending.TryDequeue(out var c)) { try { c.Close(); } catch { } }
        }
    }
}
