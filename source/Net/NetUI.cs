using System;
using UnityEngine;

namespace CricketArena
{
    public partial class ArenaOverlay
    {
        private static bool _netPanel;
        private static string _netName = "";
        private static string _netPort = "";
        private static string _netJoin = "";
        private static string _netPublic = "";   // 樱花映射（内网穿透）给的「节点域名:端口」
        private static string _netCode = "";     // 4.28.0：房间码（4 位数字，进房用）
        private static Vector2 _netRoomScroll;
        private static bool _netHelp;                 // 折叠教程
        private static Vector2 _netHelpScroll;
        private static int _netTab;                  // 0 = 局域网，1 = 樱花映射（异地）

        public static bool NetPanelOpen => _netPanel;

        private static void OpenNetPanel()
        {
            _netPanel = true;
            if (string.IsNullOrEmpty(_netName)) _netName = "侠客";
            if (string.IsNullOrEmpty(_netPort)) _netPort = NetProto.DefaultPort.ToString();
            NetGlue.OnPanelOpened();
        }

        public static void CloseNetPanel()
        {
            _netPanel = false;
            UnityEngine.Input.imeCompositionMode = UnityEngine.IMECompositionMode.Off;
            NetGlue.OnPanelClosed();
        }

        private static int ParsePort(string text, int fallback)
        {
            int p;
            if (int.TryParse((text ?? "").Trim(), out p) && p > 0 && p < 65536) return p;
            return fallback;
        }

        /// <summary>把用户粘进来的地址收拾干净：去空格、全角冒号、http:// 前缀、结尾斜杠。</summary>
        internal static string CleanAddress(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Trim().Replace(" ", "").Replace("\t", "").Replace("：", ":");
            if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) s = s.Substring(7);
            else if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) s = s.Substring(8);
            int slash = s.IndexOf('/');
            if (slash > 0) s = s.Substring(0, slash);
            return s;
        }

        /// <summary>4.28.0：房间码只留数字（顺手吃掉空格、全角数字、连字符）。</summary>
        internal static string OnlyDigits(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder(8);
            foreach (char c in s)
            {
                if (c >= '0' && c <= '9') sb.Append(c);
                else if (c >= '\uFF10' && c <= '\uFF19') sb.Append((char)('0' + (c - '\uFF10')));
            }
            return sb.ToString();
        }

        /// <summary>拆「主机:端口」；没写端口用 defPort。</summary>
        internal static void SplitAddress(string addr, int defPort, out string host, out int port)
        {
            host = CleanAddress(addr);
            port = defPort;
            int colon = host.LastIndexOf(':');
            if (colon > 0 && colon < host.Length - 1)
            {
                port = ParsePort(host.Substring(colon + 1), defPort);
                host = host.Substring(0, colon);
            }
        }

        /// <summary>联机候场：把对面报来的人物配置摆到右侧（能看到、不能改）。</summary>
        internal static void ApplyPeerBuild(FighterBuild b)
        {
            if (b == null || ArenaRuntime.Fighting) return;
            ArenaRuntime.RightBuild = b;
            MarkDirty();
        }

        /// <summary>联机候场：把房主定好的场景 / 音乐 / 赛制同步过来（客端只读）。</summary>
        internal static void ApplyPeerRules(string scene, int music, int series)
        {
            if (!string.IsNullOrEmpty(scene) && ArenaData.GetScene(scene) != null)
                ArenaRuntime.SceneLevelName = scene;
            if (music >= -1) ArenaRuntime.MusicIndex = music;
            int s = series <= 1 ? 1 : (series <= 3 ? 3 : 5);
            if (s != ArenaRuntime.SeriesTarget)
            {
                ArenaRuntime.SeriesTarget = s;
                // 4.29.7：打到一半房主改了赛制，比分留到这一局结束再按新赛制算，别当场清掉
                if (ArenaRuntime.Fighting || NetSession.InBattle)
                {
                    Plugin.Log.LogWarning("[net] 赛制在战斗中变了（" + s + "），比分保留");
                }
                else
                {
                    ArenaRuntime.LeftWins = 0;
                    ArenaRuntime.RightWins = 0;
                    ArenaRuntime.SeriesOver = false;
                }
            }
            MarkDirty();
            try { ArenaRuntime.PlaySelectedMusic(); } catch { }
        }

        private static void DrawNetPanel(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.07f, 0.07f, 0.08f, 1f));
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.35f));
            float w = Mathf.Min(880f, vw - 40f);
            float h = Mathf.Min(720f, vh - 40f);
            var win = UiTheme.Place(vw, vh, w, h, "netpanel"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "netpanel");
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, w - 160f, 34f), "⁠联机对战（局域网 / 樱花映射）", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 226f, win.y + 14f, 106f, 32f),
                    _netHelp ? "\u2060教程：开" : "\u2060教程：关", _netHelp ? UiTheme.ButtonOn : UiTheme.Button))
                _netHelp = !_netHelp;
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "⁠关闭", UiTheme.Button))
            {
                CloseNetPanel();
                return;
            }

            bool live = NetSession.State != NetState.Off && NetSession.State != NetState.Closed;
            NetRecord.EnsureLoaded();   // 4.29.0：战绩只在第一次打开面板时读一次文件
            // 4.29.15：开房 / 进房失败会回到 Off，这里顺手把房间浏览重建起来 ——
            // 以前这套浏览只在「打开面板」那一刻建，失败一次以后右列的房间就再也不刷新了。
            NetGlue.OnPanelOpened();
            bool inBattle = NetSession.State == NetState.InBattle;

            float lx = win.x + 20f;
            float lw = (w - 70f) * 0.47f;
            float rx = win.x + 30f + lw;
            float rw = win.xMax - 20f - rx;

            // 4.26.8：底部状态区先按实际行数量高再占位，正文一律排在它上面，避免叠字
            string footStatus = string.IsNullOrEmpty(NetSession.LastError) ? NetSession.Status : NetSession.LastError;
            // 4.29.16：面板里按钮点完的提示以前全写进 ArenaRuntime.ConfigStatus，可面板一打开
            // 选人界面（ArenaUI.DrawConfig）就提前 return 了，那句提示根本没人画 —— 并进底部状态行。
            string cfgHint = ArenaRuntime.ConfigStatus;
            if (!string.IsNullOrEmpty(cfgHint) && cfgHint != footStatus) footStatus = footStatus + "\n" + cfgHint;
            string footHint = "两页切换：同一个路由器用「局域网联机」，异地用「樱花映射（异地）」。点右上角「教程」查看房主和客人的操作步骤。";
            if (NetSession.State == NetState.Lobby && NetSession.PeerCustomCount >= 0)
                footHint = NetSession.HasPendingPack ? "房主发来了内容包。合并会写入本地配置，覆盖同编号条目并备份旧文件。"
                    : NetSession.CustomMatched ? "双方自制内容一致（" + NetSession.PeerCustomCount + " 条）"
                    : "自制内容不同，可能影响对战。请先核对双方作品，房主可在「自制」里发送内容包。";
            float footW = w - 40f;
            float footStatusH = Mathf.Max(22f, UiTheme.SmallWrap.CalcHeight(new GUIContent("\u2060" + (footStatus ?? "")), footW));
            float footHintH = Mathf.Max(22f, UiTheme.SmallWrap.CalcHeight(new GUIContent("\u2060" + footHint), footW));
            float footH = footStatusH + footHintH + 6f;
            float footTop = win.yMax - 14f - footH;
            float contentBottom = footTop - 12f;

            // ===== 左：我这边的房间 =====
            GUI.Label(new Rect(lx, win.y + 58f, lw, 26f), "⁠我这边的房间", UiTheme.SubTitle);

            GUI.Label(new Rect(lx, win.y + 92f, 56f, 24f), "⁠名字", UiTheme.Small);
            GUI.SetNextControlName("netNameField");
            _netName = GUI.TextField(new Rect(lx + 62f, win.y + 88f, lw - 62f, 28f), _netName ?? "", UiTheme.Field);

            GUI.Label(new Rect(lx, win.y + 128f, 56f, 24f), "⁠端口", UiTheme.Small);
            GUI.SetNextControlName("netPortField");
            _netPort = GUI.TextField(new Rect(lx + 62f, win.y + 124f, 100f, 28f), _netPort ?? "", UiTheme.Field);
            if (!live)
            {
                if (UiTheme.Btn(new Rect(lx + 176f, win.y + 124f, 140f, 30f), "⁠开  房", UiTheme.ButtonOn))
                {
                    int port = ParsePort(_netPort, NetProto.DefaultPort);
                    _netPort = port.ToString();
                    if (!NetGlue.Host(port, _netName))
                        ArenaRuntime.ConfigStatus = "⁠开房失败：" + (NetSession.LastError ?? "端口被占用");
                }
            }
            else
            {
                if (UiTheme.Btn(new Rect(lx + 176f, win.y + 124f, 140f, 30f), "⁠关  房", UiTheme.Button))
                {
                    NetGlue.Leave();
                    ArenaRuntime.ConfigStatus = "⁠已关闭房间";
                }
            }

            string who = NetSession.IsHost ? "房主" : (NetSession.IsClient ? "客端" : "未联机");
            string vsLine = string.IsNullOrEmpty(NetSession.PeerName) ? "" : NetRecord.VsSummary(NetSession.PeerName);   // 4.29.5：对这个对手的比分
            // 4.29.16：显示平滑延迟（瞬间值一抖就跳几百毫秒，看的人以为要掉线）
            string st = "⁠状态：" + who + "・" + NetSession.State
                + (NetSession.RttAvg >= 0 ? "・延迟 " + NetSession.RttAvg + "ms" : "")
                + (NetRecord.Wins + NetRecord.Losses > 0 ? "・联机 " + NetRecord.Short : "")   // 4.29.0：顺带把联机战绩亮出来
                + (string.IsNullOrEmpty(vsLine) ? "" : "・" + vsLine);
            GUI.Label(new Rect(lx, win.y + 160f, lw, 24f), st, UiTheme.Small);
            // 4.28.0：房主开房后把这 4 位房间码摆出来，对方在「局域网联机」页输码就能找到并进来
            // 4.29.4：这一行以前外面还套着一层「PeerName 非空」，没人进来时房主自己反而看不到房间码
            if (NetSession.IsHost && !string.IsNullOrEmpty(NetSession.RoomCode))
            {
                // 4.29.5：以前这里没加花括号，下面那颗「复制」把 else 抢走了 —— 对面一进来，
                // 「对面：某某」会在同一行再画一遍，正好叠在房间码上。整块包起来，两个按钮并排。
                GUI.Label(new Rect(lx, win.y + 182f, lw - 140f, 24f),
                    "⁠房间码 " + NetSession.RoomCode
                    + (string.IsNullOrEmpty(NetSession.PeerName) ? "" : "　" + NetSession.PeerName),
                    UiTheme.SubTitle);
                // 4.29.4：房间码一键复制（手抄四位数容易抄错）
                if (UiTheme.Btn(new Rect(lx + lw - 136f, win.y + 181f, 66f, 24f), "⁠复制", UiTheme.Button))
                {
                    try { GUIUtility.systemCopyBuffer = NetSession.RoomCode; } catch { }
                    ArenaRuntime.ConfigStatus = "⁠房间码 " + NetSession.RoomCode + " 已复制，发给对方就能进";
                }
                // 4.29.5：换一个码（发错人、或者不想让旧码还能被找时用）
                if (UiTheme.Btn(new Rect(lx + lw - 66f, win.y + 181f, 66f, 24f), "⁠换码", UiTheme.Button))
                {
                    NetSession.RefreshRoomCode();
                    ArenaRuntime.ConfigStatus = "⁠房间码换成 " + NetSession.RoomCode + "，旧码作废（已经在房间里的人不受影响）";
                }
            }
            else if (!string.IsNullOrEmpty(NetSession.PeerName))
                GUI.Label(new Rect(lx, win.y + 182f, lw, 24f), "⁠对面：" + NetSession.PeerName, UiTheme.Small);
            GUI.Label(new Rect(lx, win.y + 206f, lw, 44f),
                "⁠局域网地址：" + NetGlue.LocalAddresses() + "　端口 " + ParsePort(_netPort, NetProto.DefaultPort), UiTheme.SmallWrap);
            string pub = CleanAddress(_netPublic);
            GUI.Label(new Rect(lx, win.y + 250f, lw, 44f),
                string.IsNullOrEmpty(pub)
                    ? "⁠对外地址：还没填（用樱花映射时填进来，方便复制给对方）"
                    : "⁠对外地址：" + Trim(pub, 28) + "　（对方填这个）", UiTheme.SmallWrap);

            var me = ArenaRuntime.LeftBuild;
            GUI.Label(new Rect(lx, win.y + 300f, lw, 24f),
                "⁠我出战：" + (me == null ? "还没选人（先关掉这个窗口去选）" : Trim(ArenaRuntime.NameOfBuild(me), 14)), UiTheme.Small);
            if (string.IsNullOrEmpty(NetSession.PeerFighter))
                GUI.Label(new Rect(lx, win.y + 324f, lw - 160f, 24f), "⁠对面角色：还没报", UiTheme.Small);
            else
                GUI.Label(new Rect(lx, win.y + 324f, lw - 160f, 24f),
                    "⁠对面角色：" + Trim(ArenaRuntime.NameOfBuild(ArenaData.BuildFromLine(NetSession.PeerFighter)), 16), UiTheme.Small);
            // 4.29.7：镜像对面的角色（连战时整份名单一起抄），用来打同角色对局
            bool canMirror = !inBattle && NetSession.Live
                && (NetSession.PeerBuild != null || !string.IsNullOrEmpty(NetSession.PeerFighter)
                    || (ArenaRuntime.ChainMode && NetBattle.PeerQueue.Count > 0));   // 4.29.10：PeerBuild 还没同步时也能镜像
            if (canMirror)
            {
                bool chainMirror = ArenaRuntime.ChainMode && NetBattle.PeerQueue.Count > 0;
                if (UiTheme.Btn(new Rect(lx + lw - 150f, win.y + 320f, 150f, 26f),
                        (chainMirror ? "⁠镜像对面名单" : "⁠镜像对面"), UiTheme.Button))
                {
                    string mm;
                    NetBattle.MirrorPeerTeam(out mm);
                    ArenaRuntime.ConfigStatus = "⁠" + mm;
                    Plugin.Log.LogInfo("[net] mirror peer: " + mm);
                }
            }

            // 4.29.12：左列已经用到哪（开战按钮 + 下面那行说明），「对战模式」不能再往上顶到这
            float leftBot = (NetSession.IsHost && !inBattle) ? win.y + 446f : win.y + 398f;
            if (NetSession.IsHost && !inBattle)
            {
                bool asked = NetSession.StartAsked;
                // 4.29.11：请求发出去之后这颗按钮就是「取消开战请求」—— 以前点了只能干等
                if (UiTheme.Btn(new Rect(lx, win.y + 354f, 190f, 44f),
                        asked ? "⁠取消开战请求" : "⁠请求开战",
                        UiTheme.ButtonOn))
                {
                    if (asked)
                    {
                        NetSession.CancelAskStart();
                        ArenaRuntime.ConfigStatus = "⁠已取消开战请求，改好了再点一次「请求开战」";
                    }
                    else if (!NetSession.AskStart())
                        ArenaRuntime.ConfigStatus = "⁠开不了：" + (NetSession.Status ?? "对面还没准备好");
                    else
                        ArenaRuntime.ConfigStatus = "⁠已把场景/音乐/赛制发给对方，等他同意（再点一次可取消）";
                }
                GUI.Label(new Rect(lx, win.y + 402f, lw, 40f),
                    "⁠对面报角色后就能请求；\n⁠他要先点「同意开战」，两边都同意才开打", UiTheme.SmallWrap);
            }
            else if (NetSession.IsClient && !inBattle)
            {
                if (NetSession.HasPendingPack)
                {
                    float half = (lw - 8f) / 2f;
                    if (UiTheme.Btn(new Rect(lx, win.y + 354f, half, 44f), "合并并覆盖同编号", UiTheme.ButtonOn))
                        NetSession.ResolveCustomPack(true);
                    if (UiTheme.Btn(new Rect(lx + half + 8f, win.y + 354f, half, 44f), "拒绝内容包", UiTheme.Button))
                        NetSession.ResolveCustomPack(false);
                }
                else if (NetSession.PeerAskedStart)
                {
                    if (UiTheme.Btn(new Rect(lx, win.y + 354f, 190f, 44f), "⁠同意开战", UiTheme.ButtonOn))
                    {
                        NetSession.SendStartOk(true);
                        ArenaRuntime.ConfigStatus = NetSession.Status;
                    }
                    if (UiTheme.Btn(new Rect(lx + 200f, win.y + 354f, 150f, 44f), "⁠先等等", UiTheme.Button))
                    {
                        NetSession.SendStartOk(false);
                        ArenaRuntime.ConfigStatus = "⁠已请对方稍等，调好了再点「同意开战」";
                    }
                }
                else
                {
                    GUI.Label(new Rect(lx, win.y + 360f, lw, 44f),
                        "⁠角色已报给房主，等房主点「请求开战」（你同意后才开打）", UiTheme.SmallWrap);
                }
            }

            // 4.27.2：左下两块（模式标题 / 模式说明 / 本局设定）仍从底部往上排，说明按实际行数占位，
            // 中间那行「自动出招已取消」删掉，标题直接接说明，不再空出一行。
            float setTop = contentBottom - 78f;
            // 4.29.9：以前是一整句自动折行，窗口一窄就把「闲置」的引号和句号挤成孤零零一行；
            // 现在按语义断成三行，每行都在 20 字左右，怎么折都不会只剩标点。
            string modeNote = "\u2060每回合两边各点一招：点下方的联机招式条，\n"
                + "\u2060或点游戏原版按钮，两边都点完才结算。\n"
                + "\u2060没法行动或想回气，点招式条上的「闲置」。";
            float modeNoteH = Mathf.Max(58f, UiTheme.SmallWrap.CalcHeight(new GUIContent(modeNote), lw));
            float modeNoteTop = setTop - 10f - modeNoteH;
            float modeLabelTop = modeNoteTop - 30f;
            float modeFloor = Mathf.Max(win.y + 404f, leftBot + 8f);   // 4.29.12：按钮下面那行说明也要算进去
            if (modeLabelTop < modeFloor)   // 窗口特别矮时才退回固定位置
            {
                modeLabelTop = modeFloor;
                modeNoteTop = modeLabelTop + 28f;
                setTop = modeNoteTop + modeNoteH + 10f;
            }

            // ===== 对战模式（4.27.1 起固定双方手操）=====
            GUI.Label(new Rect(lx, modeLabelTop, lw, 24f), "\u2060对战模式（固定：双方手操）", UiTheme.Small);
            GUI.Label(new Rect(lx, modeNoteTop, lw, modeNoteH), modeNote, UiTheme.SmallWrap);

            // ===== 本局设定（房主定，客端自动同步）=====
            string sScene = ArenaRuntime.ScenePickLabel();
            var sMus = ArenaRuntime.MusicRandom ? null : ArenaData.GetMusic(ArenaRuntime.MusicIndex);
            string sMusic = ArenaRuntime.MusicRandom ? "随机" : (sMus != null ? sMus.Name : "默认");
            string serLine = ArenaRuntime.SeriesStatus();
            GUI.Label(new Rect(lx, setTop, lw, 78f),
                "⁠本局设定（房主定）：场景 " + sScene + "　音乐 " + sMusic + "　赛制 " + ArenaRuntime.SeriesLabel
                + (string.IsNullOrEmpty(serLine) ? "" : "\n⁠" + serLine) + "\n" +
                "⁠客端这边开局前会自动同步；自己改这些不生效。", UiTheme.SmallWrap);

            // ===== 右：局域网 / 樱花映射 两页（顶部切换）=====
            bool sakura = _netTab == 1;
            float tabW = (rw - 12f) * 0.5f;
            if (UiTheme.Btn(new Rect(rx, win.y + 56f, tabW, 30f), "\u2060局域网联机", sakura ? UiTheme.Button : UiTheme.ButtonOn))
                _netTab = 0;
            if (UiTheme.Btn(new Rect(rx + tabW + 12f, win.y + 56f, tabW, 30f), "\u2060樱花映射（异地）", sakura ? UiTheme.ButtonOn : UiTheme.Button))
                _netTab = 1;

            string joinAddr = null;
            int joinPort = 0;

            if (!sakura)
            {
                GUI.Label(new Rect(rx, win.y + 96f, rw - 120f, 26f), "\u2060局域网里的房间", UiTheme.SubTitle);
                if (UiTheme.Btn(new Rect(rx + rw - 110f, win.y + 94f, 110f, 28f), "\u2060重新扫描", UiTheme.Button))
                {
                    NetGlue.PauseBrowse();
                    NetGlue.OnPanelOpened();
                }

                var rooms = NetGlue.Browser != null ? NetGlue.Browser.Rooms : (NetSession.Discovery != null ? NetSession.Discovery.Rooms : null);
                // 4.26.8：底部「手输地址」整块先从 contentBottom 往上算，房间列表再占剩下的高度
                float joinHintH = Mathf.Max(22f, UiTheme.SmallWrap.CalcHeight(new GUIContent("\u2060同一路由器下：房主开房后把 4 位房间码告诉你，\n输进去就能进；也可以点上面的房间，\n或手输「局域网地址」加端口。"), rw));
                // 4.28.3：右列从底往上排：提示 → 手输地址 → 房间码 → 房间列表。
                // 以前是「提示上面留 66px」硬写的，算出来比实际占位少 40 多像素，矮窗口就压到页脚、
                // 房间码那一行还会和「也可以直接填对方的地址」叠在一起。
                float hintTop = contentBottom - joinHintH;
                float joinTop = hintTop - 38f;          // 手输地址那一行（30 高，间距 8）
                float joinLabelTop = joinTop - 26f;     // 「也可以直接填对方的地址」
                float codeTop = joinLabelTop - 40f;     // 房间码那一行（30 高，间距 10）
                float areaTop = win.y + 128f;
                var area = new Rect(rx, areaTop, rw, Mathf.Max(60f, codeTop - 12f - areaTop));
                float rowH = 52f;
                int n = rooms == null ? 0 : rooms.Count;
                float contentH = Mathf.Max(area.height, n * rowH + 4f);
                ScrollWheelFallback(area, ref _netRoomScroll, contentH);
                _netRoomScroll = GUI.BeginScrollView(area, _netRoomScroll, new Rect(0, 0, area.width - 20f, contentH));
                for (int i = 0; i < n; i++)
                {
                    var r = rooms[i];
                    if (r == null) continue;
                    var rect = new Rect(0f, i * rowH, area.width - 20f, rowH - 4f);
                    UiTheme.Fill(rect, new Color(0.98f, 0.97f, 0.93f, 0.45f));
                    GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 130f, 22f), "\u2060" + (r.Name ?? "房间"), UiTheme.SubTitle);
                    GUI.Label(new Rect(rect.x + 8f, rect.y + 26f, rect.width - 130f, 20f),
                        "\u2060" + r.Address + ":" + r.Port + (string.IsNullOrEmpty(r.Fighter) ? "" : "　出战 " + r.Fighter), UiTheme.Small);
                    if (!live && UiTheme.Btn(new Rect(rect.xMax - 110f, rect.y + 8f, 100f, 30f), "\u2060加入", UiTheme.ButtonOn))
                    {
                        joinAddr = r.Address;
                        joinPort = r.Port;
                    }
                }
                if (n == 0)
                    GUI.Label(new Rect(4f, 4f, area.width - 24f, 44f),
                        "\u2060没扫到房间：同一个局域网里会自动出现，\n"
                        + "\u2060异地联机请切到上面的「樱花映射」。", UiTheme.SmallWrap);
                GUI.EndScrollView();

                // 4.28.0：按 4 位房间码直接进房（走局域网广播发现，不用问地址）
                GUI.Label(new Rect(rx, codeTop + 3f, 70f, 24f), "\u2060房间码", UiTheme.Small);
                GUI.SetNextControlName("netCodeField");
                _netCode = GUI.TextField(new Rect(rx + 72f, codeTop, 90f, 30f), _netCode ?? "", UiTheme.Field);
                if (UiTheme.Btn(new Rect(rx + 170f, codeTop, 132f, 30f), "\u2060按房间码进房", UiTheme.ButtonOn))
                {
                    string code = OnlyDigits(_netCode);
                    if (code.Length != 4)
                        ArenaRuntime.ConfigStatus = "\u2060房间码是 4 位数字（房主开房后，在他的面板上能看到）";
                    else if (!NetGlue.JoinByCode(code, _netName))
                        ArenaRuntime.ConfigStatus = "\u2060" + (NetSession.LastError ?? "没找到这个房间码");
                    else
                        ArenaRuntime.ConfigStatus = "\u2060正在找房间码 " + code + " …（同一个局域网里几秒就能连上）";
                }

                GUI.Label(new Rect(rx, joinLabelTop, rw, 24f), "\u2060也可以直接填对方的地址", UiTheme.Small);
                GUI.SetNextControlName("netJoinField");
                _netJoin = GUI.TextField(new Rect(rx, joinTop, rw - 150f, 30f), _netJoin ?? "", UiTheme.Field);
                if (UiTheme.Btn(new Rect(rx + rw - 142f, joinTop, 142f, 30f), "\u2060连接这个地址", UiTheme.ButtonOn))
                {
                    string addr;
                    int port;
                    SplitAddress(_netJoin, ParsePort(_netPort, NetProto.DefaultPort), out addr, out port);
                    if (string.IsNullOrEmpty(addr))
                        ArenaRuntime.ConfigStatus = "\u2060先填对方地址，例如 192.168.1.20:47778";
                    else if (!NetGlue.Join(addr, port, _netName))
                        ArenaRuntime.ConfigStatus = "\u2060连接失败：" + (NetSession.LastError ?? "连不上");
                }
                GUI.Label(new Rect(rx, hintTop, rw, joinHintH),
                    "\u2060同一路由器下：房主开房后把 4 位房间码告诉你，\n输进去就能进；也可以点上面的房间，\n或手输「局域网地址」加端口。", UiTheme.SmallWrap);
            }
            else
            {
                GUI.Label(new Rect(rx, win.y + 96f, rw, 26f), "\u2060① 房主：建一条 TCP 隧道", UiTheme.SubTitle);
                string sakPort = ParsePort(_netPort, NetProto.DefaultPort).ToString();
                string sakText = "\u2060启动樱花映射客户端 → 隧道页 + → 选节点 → 类型 TCP；\n" +
                    "\u2060本地地址固定填 127.0.0.1（本机回环，哪个房主都一样；别填 192.168 开头的地址，也别填节点域名）；\n" +
                    "\u2060本地端口填 " + sakPort + "（就是你在上面「开房」用的端口，换过端口就填换过的）；\n" +
                    "\u2060开隧道后日志里那串「节点域名:端口」是樱花按你的账号和节点分给你的，每个房主都不一样 —— 发给对方的就是你自己这串。";
                float sakH = Mathf.Max(72f, UiTheme.SmallWrap.CalcHeight(new GUIContent(sakText), rw));
                GUI.Label(new Rect(rx, win.y + 124f, rw, sakH), sakText, UiTheme.SmallWrap);
                float pubTop = win.y + 124f + sakH + 8f;

                GUI.Label(new Rect(rx, pubTop + 4f, 90f, 24f), "\u2060映射地址", UiTheme.Small);
                GUI.SetNextControlName("netPublicField");
                _netPublic = GUI.TextField(new Rect(rx + 92f, pubTop, rw - 92f - 130f, 30f), _netPublic ?? "", UiTheme.Field);
                if (UiTheme.Btn(new Rect(rx + rw - 122f, pubTop, 122f, 30f), "\u2060复制邀请", UiTheme.Button))
                {
                    string pubNow = CleanAddress(_netPublic);
                    if (string.IsNullOrEmpty(pubNow))
                    {
                        ArenaRuntime.ConfigStatus = "\u2060先把樱花映射给的 节点:端口 填进去";
                    }
                    else
                    {
                        string invite = "来打蛐蛐！地址 " + pubNow + "　版本 " + Plugin.Version + "（活侠传·电子斗蛐蛐）";
                        try { GUIUtility.systemCopyBuffer = invite; } catch { }
                        ArenaRuntime.ConfigStatus = "\u2060已复制邀请：" + invite;
                    }
                }
                GUI.Label(new Rect(rx, pubTop + 38f, rw, 22f),
                    string.IsNullOrEmpty(pub) ? "\u2060（填好后这里显示要发给对方的完整地址）" : "\u2060发给对方：" + Trim(pub, 24) + "　版本 " + Plugin.Version, UiTheme.Small);

                GUI.Label(new Rect(rx, pubTop + 80f, rw, 26f), "\u2060② 客人：填房主给的地址", UiTheme.SubTitle);
                GUI.SetNextControlName("netJoinField");
                _netJoin = GUI.TextField(new Rect(rx, pubTop + 110f, rw - 150f, 30f), _netJoin ?? "", UiTheme.Field);
                if (UiTheme.Btn(new Rect(rx + rw - 142f, pubTop + 110f, 142f, 30f), "\u2060连接这个地址", UiTheme.ButtonOn))
                {
                    string addr;
                    int port;
                    SplitAddress(_netJoin, ParsePort(_netPort, NetProto.DefaultPort), out addr, out port);
                    if (string.IsNullOrEmpty(addr))
                        ArenaRuntime.ConfigStatus = "\u2060先填对方地址，例如 节点.cn:12345";
                    else if (!NetGlue.Join(addr, port, _netName))
                        ArenaRuntime.ConfigStatus = "\u2060连接失败：" + (NetSession.LastError ?? "连不上");
                }
                GUI.Label(new Rect(rx, pubTop + 150f, rw, 60f),
                    "\u2060隧道只在游戏已经开房（本地端口在监听）时才通：先开房，再开隧道。\n" +
                    "\u2060两边 MOD 版本必须一致，握手会比对。", UiTheme.SmallWrap);
            }

            if (joinAddr != null)
            {
                if (!NetGlue.Join(joinAddr, joinPort, _netName))
                    ArenaRuntime.ConfigStatus = "\u2060加入失败：" + (NetSession.LastError ?? "连不上");
            }

            GUI.Label(new Rect(win.x + 20f, footTop, footW, footStatusH), "\u2060" + (footStatus ?? ""), UiTheme.SmallWrap);
            GUI.Label(new Rect(win.x + 20f, footTop + footStatusH, footW, footHintH), "\u2060" + footHint, UiTheme.SmallWrap);
            if (_netHelp) DrawNetHelp(vw, vh);
        }

        // 折叠教程正文：以 # 开头的行当小标题，其余当正文
        private static readonly string[] NetHelpLines = new string[]
        {
            "# 先准备好两台电脑",
            "两人各自装好《活侠传》和同版 MOD。稳定版和分享版可以互联。进游戏后在标题画面按 P，选好自己的角色，点「联机」并填写名字。",
            "同一路由器下可直接用局域网，见文末。异地对战只需房主在运行游戏的电脑上使用 SakuraFrp。双方都是手动出招。",
            "",
            "# 房主 · 开房并创建 TCP 隧道",
            "1. 游戏里保留默认端口 47778，点「开房」，看到等待连接后保持游戏运行。如果改过端口，记下实际端口。",
            "2. 访问 https://www.natfrp.com/ 注册并按站点要求完成账号设置。从官网下载启动器，按官方说明用访问密钥登录。密钥只给自己使用。遇到安全警报先停下核对来源。",
            "3. 在启动器「隧道」页创建隧道，选择可用节点，类型选 TCP。本地 IP 填 127.0.0.1，本地端口填游戏里的开房端口，默认 47778。远程端口按节点要求分配。",
            "4. 开启隧道，打开「日志」，等到连接成功。复制日志里给出的公网域名和端口，例如 node.example:23456。这只是格式示例，请换成自己的地址。",
            "5. 在游戏「樱花映射（异地）」页把公网地址填入「映射地址」，点「复制邀请」，私发给好友。也可只发送公网地址和 MOD 版本。游戏运行期间保持启动器和隧道在线。",
            "",
            "# 客人 · 只需连接公网地址",
            "1. 打开「联机 → 樱花映射（异地）」。在「对方的地址」粘贴邀请中的域名:端口，点「连接这个地址」。只复制地址那一段，使用英文半角冒号。",
            "2. 例如房主游戏端口是 47778，启动器分配的公网地址是 node.example:23456，客人就用 23456。填 127.0.0.1 会连回自己。四位房间码只用于局域网。",
            "3. 双方在大厅看到对方的角色后再准备开战。看不到异地房间属于正常情况，不用等局域网列表刷新。",
            "",
            "# 一起开打",
            "1. 没有自制作品的双方可以直接选人。有自制作品时，先「保存全部」。房主打开「自制 → 发给对面」，客人核对来源后在联机窗口确认合并。同编号作品会被覆盖，请提前导出备份。",
            "2. 如果仍提示内容不一致，检查是否有额外作品。决定完全采用房主配置时，客人可在「自制」里点两次「备份并清空」，再接收房主的包。若房主是空配置，两边清空后无需发包。之后可用「导入包」恢复 backup_ 开头的备份。",
            "3. 双方重新检查角色。房主点「请求开战」，客人点「同意开战」。每回合各自选一招，双方都选好后结算。没有可用动作时可选「闲置」。",
            "4. 连战时各自排好上场名单。结算后两边选择同一个选项，可再战或回去调整。玩完断开联机，房主关闭隧道。请勿在公开截图或直播中展示地址、密钥和完整日志。",
            "",
            "# 连不上时按顺序检查",
            "看不到连接地址　确认隧道已开启、节点可用、账户状态和流量正常。切换节点后重新复制最新地址。",
            "超时或拒绝连接　确认房主仍在等待连接。核对类型 TCP、本地 IP、本地端口及客人的公网端口。若端口被占用，例如改用 47790，游戏与隧道的本地端口都要改。",
            "握手或版本错误　两台电脑都重启游戏，确认都显示 " + Plugin.Version + "，检查是否重复安装插件。不要用网页浏览器测试游戏端口。",
            "能进大厅却不能开战　检查双方是否已选人、处理完收到的内容包、保存了编辑并且自制内容一致。联机窗口可查看状态提示。",
            "点招后等待　显示双方已选招时，请等房主确认。指令不可用时按提示重选。同步超时或断线后请返回配置，重连后重新开战。",
            "连接中断　先看启动器日志，再回大厅重新连接。只向可信好友开放这个游戏端口，不必关闭防火墙。",
            "",
            "# 同一路由器 · 局域网",
            "房主点「开房」，客人在「局域网联机」页点「加入」，也可用四位房间码或房主的局域网地址和端口。看不到房间时检查是否处于隔离的访客网络。若系统询问网络权限，先核对游戏程序及当前网络。",
            "",
            "# SakuraFrp 官方启动器指南",
            "https://doc.natfrp.com/launcher/usage.html",
        };

        private static void DrawNetHelp(float vw, float vh)
        {
            float w = Mathf.Min(780f, vw - 60f);
            float h = Mathf.Min(680f, vh - 60f);
            var win = UiTheme.Place(vw, vh, w, h, "nethelp");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "nethelp");
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 18f, win.y + 12f, w - 220f, 32f), "\u2060联机教程（局域网 / 樱花映射）", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 106f, win.y + 14f, 88f, 30f), "\u2060关闭", UiTheme.Button))
            {
                _netHelp = false;
                return;
            }

            // 先按当前宽度量好每行高度（长句自动折行），再画目录与滚动区
            var area = new Rect(win.x + 16f, win.y + 96f, w - 32f, h - 112f);
            float colW = area.width - 22f;
            var ys = new float[NetHelpLines.Length];
            var hs = new float[NetHelpLines.Length];
            float y = 0f;
            for (int i = 0; i < NetHelpLines.Length; i++)
            {
                string t = NetHelpLines[i] ?? "";
                if (t.Length == 0)
                {
                    ys[i] = y;
                    hs[i] = 12f;
                    y += 12f;
                    continue;
                }
                bool head = t.StartsWith("#", StringComparison.Ordinal);
                string body = head ? t.Substring(1).Trim() : t;
                float lh = Mathf.Max(head ? 30f : 19f, (head ? UiTheme.SubTitle : UiTheme.SmallWrap).CalcHeight(new GUIContent(body), colW));
                ys[i] = y;
                hs[i] = lh;
                y += lh;
            }
            float contentH = y + 8f;

            string[] jumpLabels = { "准备", "房主开房", "客人加入", "开战", "排错", "局域网" };
            string[] jumpKeys = { "# 先准备", "# 房主", "# 客人", "# 一起开打", "# 连不上", "# 同一路由器" };
            float tabW = (w - 30f) / jumpLabels.Length;
            for (int j = 0; j < jumpLabels.Length; j++)
            {
                var jr = new Rect(win.x + 18f + j * tabW, win.y + 52f, tabW - 6f, 30f);
                if (!UiTheme.Btn(jr, "\u2060" + jumpLabels[j], UiTheme.Button)) continue;
                for (int k = 0; k < NetHelpLines.Length; k++)
                {
                    string t = NetHelpLines[k] ?? "";
                    if (!t.StartsWith(jumpKeys[j], StringComparison.Ordinal)) continue;
                    _netHelpScroll.y = Mathf.Max(0f, ys[k] - 6f);
                    break;
                }
            }

            _netHelpScroll = GUI.BeginScrollView(area, _netHelpScroll, new Rect(0f, 0f, colW, contentH));
            for (int i = 0; i < NetHelpLines.Length; i++)
            {
                string t = NetHelpLines[i] ?? "";
                if (t.Length == 0) continue;
                bool head = t.StartsWith("#", StringComparison.Ordinal);
                if (head)
                    GUI.Label(new Rect(0f, ys[i], colW, hs[i]), "\u2060" + t.Substring(1).Trim(), UiTheme.SubTitle);
                else
                    GUI.Label(new Rect(0f, ys[i], colW, hs[i]), "\u2060" + t, UiTheme.SmallWrap);
            }
            GUI.EndScrollView();
        }
    }
}
