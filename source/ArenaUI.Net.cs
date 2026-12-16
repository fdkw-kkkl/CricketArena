using System;
using System.Collections.Generic;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.23.83 / 4.23.84：联机窗口。两个页签 ——
    ///   直连（熟人）：一方建房间，另一方填地址或邀请码；
    ///   中继房间（陌生人）：连一台中继服务器，看房间列表、开房、进房。
    /// 连接逻辑都在 ArenaNet.cs / ArenaNet.Relay.cs / ArenaRuntime.Net.cs，这里只画界面。
    /// </summary>
    public partial class ArenaOverlay
    {
        private static bool _netPanel;
        private static int _netTab;
        private static string _netAddr = "127.0.0.1";
        private static string _netPortText = "27015";
        private static string _netShareText = "";
        private static string _netRelayAddr = "127.0.0.1";
        private static string _netRelayPortText = "27016";
        private static string _netRelayPortTextLocal = "27017";
        private static string _netRoomName = "";
        private static int _netSelRoom = -1;
        private static Vector2 _netRoomsScroll;

        private static int NetPortValue()
        {
            int p;
            if (!int.TryParse((_netPortText ?? "").Trim(), out p)) return 0;
            if (p < 1024 || p > 65535) return 0;
            return p;
        }

        private static int PortOf(string s)
        {
            int p;
            if (!int.TryParse((s ?? "").Trim(), out p)) return 0;
            if (p < 1024 || p > 65535) return 0;
            return p;
        }

        private static void DrawNetPanel(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.07f, 0.07f, 0.08f, 1f));
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.35f));
            float w = Mathf.Min(720f, vw - 60f);
            float h = Mathf.Min(620f, vh - 40f);
            Rect win = UiTheme.Place(vw, vh, w, h, "net");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "net");
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 10f, win.width - 200f, 32f), "联机对战", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 116f, win.y + 12f, 96f, 30f), "关闭", UiTheme.Button))
            {
                _netPanel = false;
                return;
            }

            if (UiTheme.Btn(new Rect(win.x + 24f, win.y + 46f, 150f, 30f), "直连（熟人）", _netTab == 0 ? UiTheme.ButtonOn : UiTheme.Button)) _netTab = 0;
            if (UiTheme.Btn(new Rect(win.x + 182f, win.y + 46f, 190f, 30f), "中继房间（陌生人）", _netTab == 1 ? UiTheme.ButtonOn : UiTheme.Button)) _netTab = 1;

            if (_netTab == 0) DrawNetDirect(win);
            else DrawNetRelay(win);

            float cy = win.yMax - 50f;
            if (UiTheme.Btn(new Rect(win.xMax - 140f, cy, 116f, 34f), "关闭", UiTheme.ButtonOn)) _netPanel = false;
        }

        private static void DrawNetDirect(Rect win)
        {
            GUI.Label(new Rect(win.x + 24f, win.y + 84f, win.width - 48f, 44f),
                "一方点「建房间」，另一方填上对方的地址与同一个端口点「加入」；也可以把「邀请码」发给对方，粘贴后点「用邀请码连」。\n"
                + "家宽直连一般要在路由器把端口转发到开房那台机器；或者双方用 ZeroTier / Radmin 组网，填组网分配的地址。", UiTheme.SmallWrap);

            float y = win.y + 134f;
            GUI.Label(new Rect(win.x + 24f, y + 5f, 44f, 22f), "地址", UiTheme.Small);
            _netAddr = GUI.TextField(new Rect(win.x + 70f, y, 220f, 30f), _netAddr ?? "", 64, UiTheme.Field);
            GUI.Label(new Rect(win.x + 300f, y + 5f, 44f, 22f), "端口", UiTheme.Small);
            _netPortText = GUI.TextField(new Rect(win.x + 344f, y, 88f, 30f), _netPortText ?? "", 5, UiTheme.Field);
            if (UiTheme.Btn(new Rect(win.xMax - 280f, y, 130f, 30f), "复制我的地址", UiTheme.Button))
            {
                int p = NetPortValue();
                string mine = ArenaRuntime.NetLocalAddress() + ":" + (p == 0 ? (_netPortText ?? "") : p.ToString());
                GUIUtility.systemCopyBuffer = mine;
                ArenaRuntime.ConfigStatus = "\u2060已复制本机地址：" + mine;
            }
            if (UiTheme.Btn(new Rect(win.xMax - 144f, y, 110f, 30f), "生成邀请码", UiTheme.Button))
            {
                int p = NetPortValue();
                if (p == 0) ArenaRuntime.ConfigStatus = "\u2060端口要填 1024~65535 之间的数字";
                else
                {
                    _netShareText = ArenaRuntime.NetShareCode(p);
                    GUIUtility.systemCopyBuffer = _netShareText;
                    ArenaRuntime.ConfigStatus = "\u2060邀请码已复制：" + _netShareText + "（发给对方粘贴）";
                }
            }

            y += 38f;
            GUI.Label(new Rect(win.x + 24f, y + 5f, 58f, 22f), "邀请码", UiTheme.Small);
            _netShareText = GUI.TextField(new Rect(win.x + 84f, y, 300f, 30f), _netShareText ?? "", 128, UiTheme.Field);
            if (UiTheme.Btn(new Rect(win.x + 392f, y, 130f, 30f), "用邀请码连", UiTheme.Button))
            {
                string host; int port;
                if (!NetShare.TryDecode(_netShareText, out host, out port))
                    ArenaRuntime.ConfigStatus = "\u2060邀请码看不懂：让对面重新点一次「生成邀请码」";
                else
                {
                    _netAddr = host;
                    _netPortText = port.ToString();
                    ArenaRuntime.NetStartJoin(host, port);
                }
            }

            y += 44f;
            if (UiTheme.Btn(new Rect(win.x + 24f, y, 150f, 36f), "建房间", UiTheme.ButtonOn))
            {
                int p = NetPortValue();
                if (p == 0) ArenaRuntime.ConfigStatus = "\u2060端口要填 1024~65535 之间的数字";
                else ArenaRuntime.NetStartHost(p);
            }
            if (UiTheme.Btn(new Rect(win.x + 186f, y, 150f, 36f), "加入", UiTheme.Button))
            {
                int p = NetPortValue();
                if (p == 0) ArenaRuntime.ConfigStatus = "\u2060端口要填 1024~65535 之间的数字";
                else ArenaRuntime.NetStartJoin(_netAddr, p);
            }
            if (UiTheme.Btn(new Rect(win.x + 348f, y, 120f, 36f), "断开", UiTheme.Button)) ArenaRuntime.NetStop();

            DrawNetStatus(win, y + 50f, 128f);
            DrawNetPick(win, y + 186f);
        }

        private static void DrawNetRelay(Rect win)
        {
            GUI.Label(new Rect(win.x + 24f, win.y + 84f, win.width - 48f, 44f),
                "两个人都连到同一台中继上，就能隔着 NAT 打：有人在「中继地址」填一台公网可达的机器点「连中继」看房间，或者自己点「在我这开中继」。\n"
                + "中继只是转发字节，不参与战斗；双方仍然要版本一致。中继本身不占什么资源，一台家用机挂十来个房间没问题。", UiTheme.SmallWrap);

            float y = win.y + 134f;
            GUI.Label(new Rect(win.x + 24f, y + 5f, 58f, 22f), "中继址", UiTheme.Small);
            _netRelayAddr = GUI.TextField(new Rect(win.x + 84f, y, 200f, 30f), _netRelayAddr ?? "", 64, UiTheme.Field);
            GUI.Label(new Rect(win.x + 292f, y + 5f, 44f, 22f), "端口", UiTheme.Small);
            _netRelayPortText = GUI.TextField(new Rect(win.x + 336f, y, 80f, 30f), _netRelayPortText ?? "", 5, UiTheme.Field);
            if (UiTheme.Btn(new Rect(win.x + 424f, y, 128f, 30f), "连中继看房间", UiTheme.Button))
            {
                int p = PortOf(_netRelayPortText);
                if (p == 0) ArenaRuntime.ConfigStatus = "\u2060中继端口要填 1024~65535 之间的数字";
                else { _netSelRoom = -1; ArenaRuntime.NetRelayBrowse(_netRelayAddr, p); }
            }
            if (UiTheme.Btn(new Rect(win.x + 558f, y, 134f, 30f), "断开", UiTheme.Button))
            {
                ArenaRuntime.NetStop();
                _netSelRoom = -1;
            }

            y += 38f;
            GUI.Label(new Rect(win.x + 24f, y + 5f, 58f, 22f), "房间名", UiTheme.Small);
            _netRoomName = GUI.TextField(new Rect(win.x + 84f, y, 200f, 30f), _netRoomName ?? "", 24, UiTheme.Field);
            if (UiTheme.Btn(new Rect(win.x + 292f, y, 150f, 30f), "在中继上开房", UiTheme.ButtonOn))
            {
                int p = PortOf(_netRelayPortText);
                if (p == 0) ArenaRuntime.ConfigStatus = "\u2060中继端口要填 1024~65535 之间的数字";
                else ArenaRuntime.NetRelayHost(_netRelayAddr, p, _netRoomName);
            }
            if (UiTheme.Btn(new Rect(win.x + 450f, y, 130f, 30f), "在我这开中继", UiTheme.Button))
            {
                int lp = PortOf(_netRelayPortTextLocal);
                if (lp == 0) ArenaRuntime.ConfigStatus = "\u2060中继端口要填 1024~65535 之间的数字";
                else if (ArenaRuntime.RelayStart(lp))
                    ArenaRuntime.ConfigStatus = "\u2060中继已在这台机器上开着（端口 " + lp + "），把这个地址告诉别人";
                else ArenaRuntime.ConfigStatus = "\u2060中继开不起来：" + ArenaRuntime.Relay.LastError;
            }
            GUI.Label(new Rect(win.x + 588f, y + 6f, 110f, 22f), "中继端口", UiTheme.Small);
            _netRelayPortTextLocal = GUI.TextField(new Rect(win.x + 588f, y + 24f, 100f, 26f), _netRelayPortTextLocal ?? "", 5, UiTheme.Field);

            y += 50f;
            var net = ArenaRuntime.Net;
            Rect list = new Rect(win.x + 24f, y, win.width - 48f, 150f);
            UiTheme.Fill(list, new Color(0f, 0f, 0f, 0.22f));
            List<string> rooms = net.RelayRooms;
            if (rooms.Count == 0)
            {
                GUI.Label(new Rect(list.x + 8f, list.y + 6f, list.width - 16f, 22f),
                    net.RelayMode == NetSession.RelayBrowse || net.RelayMode == NetSession.RelayHostRoom
                    ? "中继上没有空房间（可以自己开一个）" : "先点「连中继看房间」", UiTheme.Small);
            }
            else
            {
                Rect view = new Rect(0f, 0f, list.width - 18f, Mathf.Max(list.height, rooms.Count * 30f));
                _netRoomsScroll = GUI.BeginScrollView(list, _netRoomsScroll, view);
                for (int i = 0; i < rooms.Count; i++)
                {
                    string[] parts = (rooms[i] ?? "").Split('|');
                    string id = parts.Length > 0 ? parts[0] : "?";
                    string name = parts.Length > 1 ? parts[1] : "";
                    string who = parts.Length > 2 ? parts[2] : "";
                    string ver = parts.Length > 3 ? parts[3] : "";
                    string label = "#" + id + "　" + name + "　房主 " + who + "　v" + ver;
                    if (GUI.Button(new Rect(0f, i * 30f, view.width, 28f), label,
                            _netSelRoom == i ? UiTheme.ButtonOn : UiTheme.Button))
                        _netSelRoom = i;
                }
                GUI.EndScrollView();
            }

            y += 158f;
            if (UiTheme.Btn(new Rect(win.x + 24f, y, 150f, 32f), "进选中的房间", UiTheme.Button))
            {
                int p = PortOf(_netRelayPortText);
                if (_netSelRoom < 0 || _netSelRoom >= net.RelayRooms.Count)
                    ArenaRuntime.ConfigStatus = "\u2060先在列表里点一个房间";
                else if (p == 0) ArenaRuntime.ConfigStatus = "\u2060中继端口要填 1024~65535 之间的数字";
                else
                {
                    string[] parts = (net.RelayRooms[_netSelRoom] ?? "").Split('|');
                    ArenaRuntime.NetRelayJoin(_netRelayAddr, p, parts.Length > 0 ? parts[0] : "");
                }
            }
            if (UiTheme.Btn(new Rect(win.x + 186f, y, 120f, 32f), "关掉中继", UiTheme.Button))
            {
                ArenaRuntime.RelayStop();
                ArenaRuntime.ConfigStatus = "\u2060本机的中继已经关了";
            }

            DrawNetStatus(win, y + 40f, 92f);
            DrawNetPick(win, y + 142f);
        }

        private static void DrawNetStatus(Rect win, float y, float height)
        {
            var net = ArenaRuntime.Net;
            Rect box = new Rect(win.x + 24f, y, win.width - 48f, height);
            UiTheme.Fill(box, new Color(0f, 0f, 0f, 0.26f));
            string lat = net.LatencyMs < 0 ? "—" : net.LatencyMs + " ms";
            string who = string.IsNullOrEmpty(net.RemoteName) ? "（还没连上）" : net.RemoteName + "　MOD v" + net.RemoteVersion;
            string mode = net.RelayMode == NetSession.RelayNone ? "直连" : "中继 " + net.RelayServerText;
            string body = "方式：" + mode + "　状态：" + net.StateText + "\n"
                + "对方：" + who + "　延迟：" + lat
                + (string.IsNullOrEmpty(net.RelayRoomId) ? "" : "　我的房间：#" + net.RelayRoomId) + "\n"
                + "我的地址：" + ArenaRuntime.NetLocalAddress() + ":" + (_netPortText ?? "").Trim()
                + "　本机中继：" + (ArenaRuntime.Relay.Running ? ("开着（端口 " + ArenaRuntime.Relay.Port + "，房间 " + ArenaRuntime.Relay.RoomCount + "）") : "没开");
            if (!string.IsNullOrEmpty(net.LastError)) body += "\n错误：" + net.LastError;
            GUI.Label(new Rect(box.x + 8f, box.y + 6f, box.width - 16f, box.height - 12f), body, UiTheme.SmallWrap);
        }

        private static void DrawNetPick(Rect win, float y)
        {
            var net = ArenaRuntime.Net;
            GUI.Label(new Rect(win.x + 24f, y, win.width - 48f, 22f), "出招测试（连上之后互发一次，验证通道）", UiTheme.SubTitle);
            string[] acts = { "捅人", "暗器", "備揍", "嘴砲" };
            float by = y + 26f;
            for (int i = 0; i < acts.Length; i++)
            {
                if (UiTheme.Btn(new Rect(win.x + 24f + i * 108f, by, 100f, 32f), acts[i], UiTheme.Button))
                {
                    int rd = ArenaRuntime.NetRoundNow();
                    if (!net.IsReady) ArenaRuntime.ConfigStatus = "\u2060还没连上：先建房间 / 加入 / 进中继房间";
                    else if (net.SendPick(rd, acts[i])) ArenaRuntime.ConfigStatus = "\u2060已把「第 " + rd + " 回合 · " + acts[i] + "」发给对方";
                    else ArenaRuntime.ConfigStatus = "\u2060发送失败：连接已经断了";
                }
            }
            GUI.Label(new Rect(win.x + 24f, by + 38f, win.width - 48f, 22f),
                net.RemotePickRound < 0 ? "对方还没发过出招" : "对方最近一次：第 " + net.RemotePickRound + " 回合 · " + net.RemotePickAction, UiTheme.Small);
        }
    }
}