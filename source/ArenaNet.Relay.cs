using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace CricketArena
{
    /// <summary>
    /// 4.23.84：邀请码。把 地址:端口 编成一串大写字母数字，方便贴到聊天窗口里，
    /// 也顺手把容易看错的 I / O / 0 / 1 从字母表里去掉。
    /// </summary>
    public static class NetShare
    {
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        private const string Tag = "CA1";

        public static string Encode(string host, int port)
        {
            string s = (host ?? "") + ":" + port;
            byte[] raw = Encoding.UTF8.GetBytes(s);
            StringBuilder sb = new StringBuilder();
            int buffer = 0, bits = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                buffer = (buffer << 8) | raw[i];
                bits += 8;
                while (bits >= 5) { bits -= 5; sb.Append(Alphabet[(buffer >> bits) & 31]); }
            }
            if (bits > 0) sb.Append(Alphabet[(buffer << (5 - bits)) & 31]);
            return Tag + sb.ToString();
        }

        public static bool TryDecode(string code, out string host, out int port)
        {
            host = "";
            port = 0;
            if (string.IsNullOrEmpty(code)) return false;
            string s = code.Trim().ToUpperInvariant().Replace("-", "").Replace(" ", "");
            if (!s.StartsWith(Tag, StringComparison.Ordinal)) return false;
            s = s.Substring(Tag.Length);
            List<byte> bytes = new List<byte>();
            int buffer = 0, bits = 0;
            for (int i = 0; i < s.Length; i++)
            {
                int v = Alphabet.IndexOf(s[i]);
                if (v < 0) return false;
                buffer = (buffer << 5) | v;
                bits += 5;
                if (bits >= 8) { bits -= 8; bytes.Add((byte)((buffer >> bits) & 0xFF)); }
            }
            string text = Encoding.UTF8.GetString(bytes.ToArray());
            int colon = text.LastIndexOf(':');
            if (colon <= 0) return false;
            string h = text.Substring(0, colon);
            int p;
            if (!int.TryParse(text.Substring(colon + 1), out p)) return false;
            if (h.Length == 0 || p <= 0 || p > 65535) return false;
            host = h;
            port = p;
            return true;
        }
    }

    /// <summary>中继上的一个连接。</summary>
    internal sealed class RelayConn
    {
        public int Id;
        public NetLink Link;
        public string Name = "";
        public string Version = "";
        public int RoomId = -1;
        public RelayConn Partner;
    }

    /// <summary>中继上的一个房间。</summary>
    internal sealed class RelayRoom
    {
        public int Id;
        public string Name = "";
        public RelayConn Host;
        public RelayConn Guest;
    }

    /// <summary>
    /// 4.23.84：中继服务器。任何一位玩家都能在自己机器上开（「中继」页的「开中继」按钮），
    /// 两个都在内网 / 各自 NAT 后面、没法直连的人，都连到这台中继上，由它负责登记房间、
    /// 列表、撮合，撮合之后只做字节转发（客户端看到的就是一条普通连接）。
    /// </summary>
    public sealed class NetRelay : IDisposable
    {
        private TcpListener _lis;
        private Thread _thread;
        private volatile bool _stop;
        private readonly object _lock = new object();
        private readonly List<RelayConn> _conns = new List<RelayConn>();
        private readonly List<RelayRoom> _rooms = new List<RelayRoom>();
        private int _nextConn = 1;
        private int _nextRoom = 1;

        public int Port;
        public string LastError = "";

        public bool Running { get { return _thread != null && !_stop; } }

        public int PeerCount { get { lock (_lock) { return _conns.Count; } } }

        public int RoomCount
        {
            get
            {
                lock (_lock)
                {
                    int n = 0;
                    for (int i = 0; i < _rooms.Count; i++) if (_rooms[i].Guest == null) n++;
                    return n;
                }
            }
        }

        public bool Start(int port)
        {
            try
            {
                _lis = new TcpListener(IPAddress.Any, port);
                _lis.Start();
                Port = port;
                _stop = false;
                _thread = new Thread(Loop);
                _thread.IsBackground = true;
                _thread.Name = "CricketArenaRelay";
                _thread.Start();
                return true;
            }
            catch (Exception ex)
            {
                LastError = "中继端口 " + port + " 用不了：" + ex.Message;
                return false;
            }
        }

        private void Loop()
        {
            while (!_stop)
            {
                try
                {
                    while (_lis.Pending())
                    {
                        TcpClient c = _lis.AcceptTcpClient();
                        RelayConn rc = new RelayConn();
                        rc.Link = NetLink.Adopt(c, "relay");
                        lock (_lock)
                        {
                            rc.Id = _nextConn++;
                            _conns.Add(rc);
                        }
                    }
                    Pump();
                }
                catch (Exception ex)
                {
                    if (!_stop) LastError = ex.Message;
                }
                Thread.Sleep(15);
            }
        }

        private void Pump()
        {
            List<RelayConn> snapshot;
            lock (_lock) { snapshot = new List<RelayConn>(_conns); }
            for (int i = 0; i < snapshot.Count; i++)
            {
                RelayConn rc = snapshot[i];
                NetFrame f;
                while (rc.Link != null && rc.Link.TryReceive(out f))
                {
                    NetLink pl = rc.Partner == null ? null : rc.Partner.Link;
                    if (pl != null && pl.Connected) pl.Send(f.Type, f.Payload);
                    else Control(rc, f);
                }
            }
            Housekeeping();
        }

        private void Control(RelayConn rc, NetFrame f)
        {
            if (f == null || string.IsNullOrEmpty(f.Type)) return;
            string p = f.Payload ?? "";
            if (f.Type == "reg")
            {
                string[] parts = p.Split('|');
                rc.Name = parts.Length > 0 ? parts[0] : "";
                rc.Version = parts.Length > 1 ? parts[1] : "";
                string roomName = parts.Length > 2 ? parts[2] : "";
                if (string.IsNullOrEmpty(roomName))
                    roomName = string.IsNullOrEmpty(rc.Name) ? "无名房" : rc.Name + " 的房间";
                lock (_lock)
                {
                    RelayRoom room = new RelayRoom();
                    room.Id = _nextRoom++;
                    room.Name = roomName;
                    room.Host = rc;
                    rc.RoomId = room.Id;
                    _rooms.Add(room);
                    rc.Link.Send("regok", room.Id.ToString());
                }
                return;
            }
            if (f.Type == "list")
            {
                rc.Link.Send("rooms", RoomsPayload());
                return;
            }
            if (f.Type == "join")
            {
                int id;
                if (!int.TryParse(p.Trim(), out id)) { rc.Link.Send("err", "房间编号不对"); return; }
                lock (_lock)
                {
                    RelayRoom room = null;
                    for (int i = 0; i < _rooms.Count; i++) if (_rooms[i].Id == id) room = _rooms[i];
                    if (room == null) { rc.Link.Send("err", "这个房间没了（房主可能已经退出）"); return; }
                    if (room.Host == rc) { rc.Link.Send("err", "这是你自己开的房间"); return; }
                    if (room.Guest != null) { rc.Link.Send("err", "这个房间已经有人在里面了"); return; }
                    if (room.Host == null || !room.Host.Link.Connected) { rc.Link.Send("err", "房主已经掉线了"); return; }
                    room.Guest = rc;
                    rc.Partner = room.Host;
                    room.Host.Partner = rc;
                    room.Host.Link.Send("peer", rc.Name + "|" + rc.Version);
                    rc.Link.Send("joined", room.Host.Name + "|" + room.Host.Version);
                }
                return;
            }
            if (f.Type == "leave")
            {
                DropRoom(rc);
                return;
            }
            rc.Link.Send("err", "不认识的消息：" + f.Type);
        }

        private string RoomsPayload()
        {
            StringBuilder sb = new StringBuilder();
            lock (_lock)
            {
                for (int i = 0; i < _rooms.Count; i++)
                {
                    RelayRoom room = _rooms[i];
                    if (room.Guest != null) continue;
                    if (room.Host == null || !room.Host.Link.Connected) continue;
                    if (sb.Length > 0) sb.Append((char)10);
                    sb.Append(room.Id).Append('|').Append(room.Name).Append('|')
                      .Append(room.Host.Name).Append('|').Append(room.Host.Version);
                }
            }
            return sb.ToString();
        }

        private void DropRoom(RelayConn rc)
        {
            lock (_lock)
            {
                for (int i = _rooms.Count - 1; i >= 0; i--)
                {
                    RelayRoom room = _rooms[i];
                    if (room.Host == rc || room.Guest == rc) _rooms.RemoveAt(i);
                }
                rc.RoomId = -1;
            }
        }

        private void Housekeeping()
        {
            List<RelayConn> dead = new List<RelayConn>();
            lock (_lock)
            {
                for (int i = 0; i < _conns.Count; i++)
                {
                    RelayConn rc = _conns[i];
                    if (rc.Link != null && rc.Link.Connected) continue;
                    dead.Add(rc);
                }
                for (int i = 0; i < dead.Count; i++)
                {
                    RelayConn rc = dead[i];
                    _conns.Remove(rc);
                    if (rc.Partner != null)
                    {
                        rc.Partner.Partner = null;
                        if (rc.Partner.Link != null) rc.Partner.Link.Send("bye", "对方断开了连接");
                    }
                    for (int j = _rooms.Count - 1; j >= 0; j--)
                    {
                        if (_rooms[j].Host == rc || _rooms[j].Guest == rc) _rooms.RemoveAt(j);
                    }
                    if (rc.Link != null) rc.Link.Dispose();
                }
            }
        }

        public void Dispose()
        {
            _stop = true;
            try { if (_lis != null) _lis.Stop(); } catch { }
            lock (_lock)
            {
                for (int i = 0; i < _conns.Count; i++) if (_conns[i].Link != null) _conns[i].Link.Dispose();
                _conns.Clear();
                _rooms.Clear();
            }
        }
    }

    /// <summary>
    /// 4.23.84：会话的中继部分（partial）。三种用法：
    ///   1) 在中继上开一个房间（StartRelayHost），等陌生人进来；
    ///   2) 只连中继看房间列表（StartRelayBrowse）；
    ///   3) 连中继并进某个房间（StartRelayJoin）。
    /// 撮合成功后由中继转发，后面的握手 / 心跳 / 出招与直连完全一样。
    /// </summary>
    public sealed partial class NetSession
    {
        public const int RelayNone = 0;
        public const int RelayHostRoom = 1;
        public const int RelayBrowse = 2;
        public const int RelayJoin = 3;

        public int RelayMode = RelayNone;
        public string RelayRoomId = "";
        public string RelayServerText = "";
        public string RelayRoomName = "";
        public readonly List<string> RelayRooms = new List<string>();
        public bool RelayBridged;
        public bool RelayJustBridged;

        private string _relayPendingJoin = "";
        private DateTime _relayListAt = DateTime.UtcNow;

        public bool RelayActive { get { return RelayMode != RelayNone; } }

        /// <summary>在中继上登记一个房间，等人进来。</summary>
        public void StartRelayHost(string relayHost, int relayPort, string roomName, string version, string name)
        {
            LocalVersion = version ?? "";
            LocalName = name ?? "";
            StartJoin(relayHost, relayPort, version, name, 8000);
            if (State != StateConnecting) return;
            RelayMode = RelayHostRoom;
            RelayRoomName = roomName ?? "";
            RelayServerText = relayHost + ":" + relayPort;
            StateText = "正在连中继 " + relayHost + ":" + relayPort + " …";
        }

        /// <summary>只连中继取房间列表。</summary>
        public void StartRelayBrowse(string relayHost, int relayPort, string version, string name)
        {
            LocalVersion = version ?? "";
            LocalName = name ?? "";
            StartJoin(relayHost, relayPort, version, name, 8000);
            if (State != StateConnecting) return;
            RelayMode = RelayBrowse;
            RelayServerText = relayHost + ":" + relayPort;
            StateText = "正在连中继 " + relayHost + ":" + relayPort + " …";
        }

        /// <summary>连中继并进指定编号的房间。</summary>
        public void StartRelayJoin(string relayHost, int relayPort, string roomId, string version, string name)
        {
            LocalVersion = version ?? "";
            LocalName = name ?? "";
            StartJoin(relayHost, relayPort, version, name, 8000);
            if (State != StateConnecting) return;
            RelayMode = RelayJoin;
            RelayServerText = relayHost + ":" + relayPort;
            _relayPendingJoin = (roomId ?? "").Trim();
            StateText = "正在连中继 " + relayHost + ":" + relayPort + " …";
        }

        internal void BeginRelayLink(NetLink link, DateTime now)
        {
            _link = link;
            State = StateWaiting;
            RelayBridged = false;
            RelayJustBridged = false;
            _stateAt = now;
            if (RelayMode == RelayHostRoom)
            {
                _link.Send("reg", (LocalName ?? "") + "|" + (LocalVersion ?? "") + "|" + (RelayRoomName ?? ""));
                StateText = "已连上中继，正在登记房间…";
            }
            else if (RelayMode == RelayBrowse)
            {
                if (RelayRooms.Count > 0) RelayRooms.Clear();
                SendRelayList(now);
                StateText = "已连上中继，正在取房间列表…";
            }
            else
            {
                _link.Send("join", _relayPendingJoin ?? "");
                StateText = "已连上中继，正在进房…";
            }
        }

        internal void SendRelayList(DateTime now)
        {
            _relayListAt = now;
            if (_link != null) _link.Send("list", "");
        }

        internal void HandleRelay(NetFrame f, DateTime now)
        {
            if (f == null || string.IsNullOrEmpty(f.Type)) return;
            string p = f.Payload ?? "";
            if (f.Type == "regok")
            {
                RelayRoomId = p;
                StateText = "房间已挂到中继上（编号 " + p + "），等对方进来";
                return;
            }
            if (f.Type == "rooms")
            {
                RelayRooms.Clear();
                string[] lines = p.Split((char)10);
                for (int i = 0; i < lines.Length; i++)
                {
                    string s = (lines[i] ?? "").Trim();
                    if (s.Length > 0) RelayRooms.Add(s);
                }
                StateText = RelayRooms.Count == 0
                    ? "中继上没有空房间（可以自己在中继上开一个）"
                    : "中继上现在有 " + RelayRooms.Count + " 个空房间";
                return;
            }
            if (f.Type == "joined" || f.Type == "peer")
            {
                RelayBridged = true;
                RelayJustBridged = true;
                StateText = "中继已经把你们接上了，正在交换版本…";
                return;
            }
            if (f.Type == "err")
            {
                Fail("中继：" + p);
                return;
            }
        }

        internal void ResetRelay()
        {
            RelayMode = RelayNone;
            RelayRoomId = "";
            RelayServerText = "";
            RelayRoomName = "";
            RelayRooms.Clear();
            RelayBridged = false;
            RelayJustBridged = false;
            _relayPendingJoin = "";
        }
    }
}