using System;
using System.Collections.Generic;
using System.Net.Sockets;
using UnityEngine;

namespace CricketArena
{
    internal enum NetRole { None, Host, Client }

    // Searching：4.28.0 按房间码在局域网里找房（只听广播，还没建 TCP）
    // Reconnecting：4.29.0 客端掉线后自动重连（最多 3 次，每次隔 2 秒）
    internal enum NetState { Off, Listening, Connecting, Handshaking, Lobby, InBattle, Closed, Searching, Reconnecting }

    /// <summary>
    /// 一次局域网对局的会话：开房 / 加入 / 握手 / 交换队伍 / 开打 / 每回合换招 / 结束。
    /// 只负责收发与状态，战斗本身在 <see cref="NetBattle"/> 与 MOD 原来的流程里。
    /// 所有消息都在主线程处理（NetLink 后台线程只负责收包入队）。
    /// </summary>
    internal static class NetSession
    {
        public static NetRole Role = NetRole.None;
        public static NetState State = NetState.Off;
        public static NetLink Link;
        public static NetListener Listener;
        public static NetDiscovery Discovery;

        public static string MyName = "侠客";
        public static string PeerName = "";
        public static string PeerFighter = "";      // 对方的角色配置行
        public static string MyFighter = "";        // 我这边要带进对局的配置行
        public static int Port = NetProto.DefaultPort;
        public static int Rtt = -1;
        public static int RttAvg = -1;   // 4.29.16：平滑后的延迟（面板只显示一个数，抖得像心电图没法看）
        public static string RoomCode = "";          // 房主开房时生成的 4 位房间码（4.28.0）
        public static string Status = "";
        public static string LastError = "";

        private static float _lastPingAt;
        private static float _pingSentAt;
        private static float _lastInbound = -999f;
        private static ushort _pingSeq;

        // 4.28.0：按房间码找房（Searching 状态用）
        private static string _codeWant = "";
        private static float _codeDeadline = -1f;
        private static float _codeQueryAt;

        // 4.29.0：断线自动重连。客端记住上次连的地址与剩余重试次数；房主掉线时不关监听、房间码照旧
        private static string _joinHost = "";
        private static int _joinPort;
        private static int _retries;
        private static float _retryAt = -1f;

        // 4.29.12：后台连接（首次加入 / 断线重连都走它），结果由 TickConnecting 收
        // 4.29.15：结果记在这一条 NetLink 上（ConnectDone / ConnectOk），不再用全局静态量 ——
        // 上一次连接线程晚收尾会把新连接的「完成」提前置真，新的那条被当成超时误关。
        private static NetLink _connLink;
        private static bool _connRetry;
        private static float _connAt;

        // 4.29.12：结果窗兜底超时（对面走开了也不会永远停在这一窗）
        private const float ResultTimeoutSec = 60f;
        private static float _resultDeadline = -1f;

        // 对方本回合的出招（NetBattle 每回合取）
        public static int PeerPickRound = -1;
        internal static string PeerMove = "";
        public static int PeerPickAction = -1;
        public static bool HasPeerPick;
        // 4.29.46：房主给每回合发一个随机种子。两边用同一个种子判断「行动失败 / 绝对先制」，
        // 不再各自抽 UnityEngine.Random —— 否则同一招可能一边成功、一边变成「闲置」。
        // 客端只采信 side==0 的房主包；房主用自己的出招种子，不采用客端回传的 0。
        private static int _localSeedRound = -1;
        private static int _localSeed;
        private static int _hostSeedRound = -1;
        private static int _hostSeed;
        public static bool TryGetRoundSeed(int round, out int seed)
        {
            if (IsHost && _localSeedRound == round) { seed = _localSeed; return true; }
            if (IsClient && _hostSeedRound == round) { seed = _hostSeed; return true; }
            // 4.29.48：首轮在出招交换前就要开始原版 StartRound 的状态/开场随机，
            // 上一轮 seed 又已随回合递增失效。用开局握手时双方共享的整场种子派生本轮种子；
            // 后续收到/发送的本轮显式 seed 仍优先，二者数值也保持一致。
            int matchSeed;
            if (TryGetRuleSeed(out matchSeed))
            {
                seed = CombatRngCore.DeriveRoundSeed(matchSeed, round);
                return round >= 0;
            }
            seed = 0;
            return false;
        }
        internal static void ResetRoundSeed()
        {
            _localSeedRound = -1;
            _localSeed = 0;
            _hostSeedRound = -1;
            _hostSeed = 0;
        }

        internal static void AcceptHostRoundSeed(int round, int seed)
        {
            _hostSeedRound = round;
            _hostSeed = seed;
        }

        // 4.29.46：自制技能规则的概率也必须在两边得到同一结果。开战时由房主发一个整场
        // 共用的种子，规则每抽一次按固定顺序递增计数；不能各自读 UnityEngine.Random。
        private static bool _hasLocalRuleSeed;
        private static int _localRuleSeed;
        private static bool _hasHostRuleSeed;
        private static int _hostRuleSeed;
        public static bool TryGetRuleSeed(out int seed)
        {
            if (IsHost && _hasLocalRuleSeed) { seed = _localRuleSeed; return true; }
            if (IsClient && _hasHostRuleSeed) { seed = _hostRuleSeed; return true; }
            seed = 0;
            return false;
        }
        internal static void ResetRuleSeed()
        {
            _hasLocalRuleSeed = false;
            _localRuleSeed = 0;
            _hasHostRuleSeed = false;
            _hostRuleSeed = 0;
        }

        // 候场（Lobby）时对方摆到「对面」那侧的配置，以及开战请求的状态
        public static FighterBuild PeerBuild;   // 对方报来的配置，已解析
        public static bool PeerAskedStart;      // 客端：房主请求开战，等本地同意
        public static bool StartAsked;          // 房主：已经向对方发出开战请求

        // 4.29.11：一局打完先停在结果窗，两边各自选「再战 / 调整」，选同一样才回配置界面继续
        public static bool InResult;            // 打完一局、结果窗还开着
        public static int WantNext = -1;        // 我选的：-1 还没选 / 0 调整 / 1 再战
        public static int PeerWantNext = -1;    // 对面选的：同上取值
        public static bool AutoRematch;         // 两边都选再战：回配置界面后自动再请求一次开战

        // 4.29.24（P3 内容包）：自制内容两边要对得上，否则对面认不出 @ 开头的词条 / 武学
        public static int PeerCustomCount = -1;   // 对面报来的条数（-1 还没报）
        public static uint PeerCustomHash;        // 对面报来的指纹
        private static int _askedCustomVersion;
        private static int _startRequestId;
        internal static int MatchId => _startRequestId;
        internal static int FightId => NetBattle.ChainOn ? NetBattle.ChainRound : 0;
        private static bool _acceptedStart;
        private static int _sentCustomVersion = -1;
        private static string _pendingCustomPack;
        public static bool HasPendingPack => !string.IsNullOrEmpty(_pendingCustomPack);
        public static bool CustomMatched;         // 条数与指纹都一样

        // 自动再战用的时间点：换场会把 ArenaRuntime 的 _startRequested 清掉，必须等场景回调之后再请求
        private static bool _autoReady;         // 已经换回竞技场场景
        private static float _autoRetryAt;      // 下次可以自动请求的时刻
        private static float _autoFallback;     // 场景回调迟迟不来时的兜底时刻
        private static float _autoDeadline;     // 自动再战的总超时

        public static bool Live => State == NetState.Handshaking || State == NetState.Lobby || State == NetState.InBattle;
        public static bool InBattle => State == NetState.InBattle;
        public static bool IsHost => Role == NetRole.Host;
        public static bool IsClient => Role == NetRole.Client;
        public static bool Ready => State == NetState.Lobby;

        // ===== 开房 / 加入 =====

        public static bool StartHost(int port, string name)
        {
            Stop();
            Role = NetRole.Host;
            Port = port;
            MyName = SafeName(name, "房主");   // 4.29.5：名字截到 16 字、去掉换行与竖线
            Listener = new NetListener();
            if (!Listener.Start(port))
            {
                LastError = Listener.LastError;
                // 4.29.14：失败要回到 Off。以前停在 Closed，而房间浏览只在 Off 时才会建，
                // 端口被占用失败一次以后，整个联机面板的房间列表就再也不刷新了。
                State = NetState.Off;
                Role = NetRole.None;
                return false;
            }
            State = NetState.Listening;
            LastError = "";   // 4.29.5：开房成功就把上一条旧报错清掉，面板不再挂着红字
            RoomCode = NewRoomCode();   // 4.28.0：随广播一起发出去，对方输这 4 位就能进来
            Status = "房已开在 " + port + " 端口，房间码 " + RoomCode + "，等对方加入…";
            Discovery = new NetDiscovery();
            Discovery.StartAnnounce(MyName, port, NetFighterPreview(), RoomCode);
            Plugin.Log.LogInfo("[net] host listening on " + port + " code=" + RoomCode);
            return true;
        }

        public static bool StartJoin(string host, int port, string name)
        {
            Stop();   // 主动加入：先断干净，顺便取消还在排队的那次重连
            return BeginJoin(host, port, name);
        }

        /// <summary>4.29.0：真正建连接。首次加入与断线重连共用（重连不能走 Stop()，否则会把自己的重试计数清掉）。</summary>
        private static bool BeginJoin(string host, int port, string name)
        {
            return BeginJoin(host, port, name, false);
        }

        /// <summary>
        /// 4.29.12：连接放到后台线程，界面不再冻住（以前同步 Connect 最长 15 秒，重连 3 次就是 45 秒卡死）。
        /// 结果由 Tick 里的 TickConnecting 收尾。
        /// </summary>
        private static bool BeginJoin(string host, int port, string name, bool isRetry)
        {
            Role = NetRole.Client;
            Port = port;
            MyName = SafeName(name, "侠客");
            _joinHost = host ?? "";
            _joinPort = port;
            _connRetry = isRetry;
            State = NetState.Connecting;
            Status = "连接 " + host + ":" + port + " …（走穿透节点时首次连接可能要几秒）";
            var link = new NetLink();
            _connLink = link;
            _connAt = Time.realtimeSinceStartup;
            string h = host ?? "";   // 捕获局部量：后台线程别去读会被 Stop() 改掉的静态字段
            int p = port;
            var th = new System.Threading.Thread(() =>
            {
                bool ok = false;
                try { ok = link.Connect(h, p, NetProto.ConnectTimeoutMs); }
                catch (Exception ex) { link.LastError = "连接失败：" + ex.Message; ok = false; }
                if (!ReferenceEquals(link, _connLink)) { try { link.Dispose(); } catch { } ok = false; }
                link.ConnectOk = ok;
                link.ConnectDone = true;
            }) { IsBackground = true, Name = "CricketNetConnect" };
            th.Start();
            Plugin.Log.LogInfo("[net] connecting to " + host + ":" + port);
            return true;
        }

        /// <summary>4.29.12：等后台连接的结果。连上就发 Hello 进握手；没连上按「首次加入 / 断线重连」分别收尾。</summary>
        private static void TickConnecting()
        {
            float now = Time.realtimeSinceStartup;
            var link = _connLink;
            bool done = link != null && link.ConnectDone;
            // 连接线程自己会超时；这里只兜底，防止线程卡死把状态焊在 Connecting 上
            if (!done && now - _connAt < (NetProto.ConnectTimeoutMs / 1000f) + 6f) return;
            _connLink = null;
            if (link == null) return;
            if (link.ConnectDone && link.ConnectOk)
            {
                Link = link;
                LastError = "";   // 4.29.5：连上了就不再显示上一次的报错
                State = NetState.Handshaking;
                _openedAt = now;
                _lastInbound = now;
                var w = new NetWriter();
                w.Str(MyName);
                w.Str(Plugin.Version);
                Link.Send(NetProto.MsgHello, w);
                _retries = 3;   // 4.29.0：这条连接断了最多自动重连 3 次
                bool retry = _connRetry;
                _connRetry = false;
                Status = retry ? "重连上了，握手中…" : "连上了，握手中…";
                Plugin.Log.LogInfo("[net] connected to " + _joinHost + ":" + _joinPort);
                return;
            }
            string err = string.IsNullOrEmpty(link.LastError) ? "连接超时" : link.LastError;
            try { link.Dispose(); } catch { }
            bool wasRetry = _connRetry;
            _connRetry = false;
            if (wasRetry && _retries > 0)
            {
                _retries--;
                if (_retries > 0)
                {
                    Role = NetRole.Client;
                    State = NetState.Reconnecting;
                    _retryAt = now + 2f;
                    LastError = err;
                    Status = "重连失败：" + err + "；2 秒后再试（还剩 " + _retries + " 次）";
                    Plugin.Log.LogWarning("[net] reconnect failed, retry later: " + err);
                    return;
                }
            }
            LastError = err;
            // 4.29.15：和 4.29.14 开房失败同一个坑 —— 停在 Closed 的话，联机面板的房间浏览
            // （只在 Off 状态下才会重建）就再也不刷新；回到 Off，面板才会重新扫描房间。
            State = NetState.Off;
            Role = NetRole.None;
            Status = err;
            Plugin.Log.LogWarning("[net] connect failed: " + err);
        }

        /// <summary>
        /// 4.28.0：按 4 位房间码进房。先在局域网广播里找房主的房间，找到了就直接连；
        /// 6 秒还找不到就报错（异地联机走不了这条路，还是填樱花映射给的地址）。
        /// </summary>
        public static bool JoinByCode(string code, string name)
        {
            code = (code ?? "").Trim();
            if (code.Length == 0)
            {
                LastError = "先填房间码（房主开房后，面板上会显示那 4 位数字）";
                return false;
            }
            Stop();
            Role = NetRole.Client;
            MyName = SafeName(name, "侠客");
            State = NetState.Searching;
            _codeWant = code;
            _codeDeadline = Time.realtimeSinceStartup + 6f;
            _codeQueryAt = 0f;
            Status = "正在找房间码 " + code + " …（同一个局域网里，房主要先把房间开着）";
            Discovery = new NetDiscovery();
            Discovery.StartListen();
            Plugin.Log.LogInfo("[net] looking for room code " + code);
            return true;
        }

        private static void TickCodeSearch()
        {
            float now = Time.realtimeSinceStartup;
            var d = Discovery;
            if (d != null)
            {
                d.Tick();
                if (now - _codeQueryAt > 1.5f)
                {
                    _codeQueryAt = now;
                    d.Query();   // 别只等房主下一次广播，自己也隔一会儿喊一次
                }
                var room = d.Rooms.Find(r => r != null && !string.IsNullOrEmpty(r.Code) && r.Code == _codeWant);
                if (room != null)
                {
                    string addr = room.Address;
                    int port = room.Port;
                    Plugin.Log.LogInfo("[net] room code " + _codeWant + " -> " + addr + ":" + port);
                    StartJoin(addr, port, MyName);   // 里面会 Stop() 掉扫描，再建 TCP
                    return;
                }
            }
            if (now > _codeDeadline)
            {
                string want = _codeWant;
                Stop();
                LastError = "没找到房间码 " + want + "（同一个局域网里，房主要先把房间开着；异地请用「樱花映射」）";
                Status = LastError;
                Plugin.Log.LogWarning("[net] room code not found: " + want);
            }
        }

        /// <summary>4 位数字房间码，1000-9999（不用 0 开头，方便口头念）。</summary>
        private static string NewRoomCode()
        {
            try { return new System.Random().Next(1000, 10000).ToString(); }
            catch { return "4821"; }
        }

        /// <summary>
        /// 4.29.5：房主换一个新房间码（码发错人、或者不想让旧码还能被找时用）。
        /// 已经在房间里的人不受影响，只是广播里换成新码，旧码从此找不到这间房。
        /// </summary>
        public static void RefreshRoomCode()
        {
            if (!IsHost) return;
            RoomCode = NewRoomCode();
            try
            {
                if (Discovery != null) Discovery.StartAnnounce(MyName, Port, NetFighterPreview(), RoomCode);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] refresh code: " + e.Message); }
            Status = "房间码换成 " + RoomCode + "（旧码作废），等对方加入…";
            Plugin.Log.LogInfo("[net] room code refreshed -> " + RoomCode);
        }

        /// <summary>4.29.5：名字只留 16 个字，顺手去掉会破坏广播 / 协议行的换行与竖线。</summary>
        private static string SafeName(string s, string fallback)
        {
            s = (s ?? "").Replace("\n", " ").Replace("\r", " ").Replace("|", "/").Trim();
            if (s.Length == 0) return fallback;
            return s.Length <= 16 ? s : s.Substring(0, 16);
        }

        /// <summary>4.29.0：只断这条连接、清掉「这一局」的状态；监听 / 房间码 / 重试计数都不动（断线重连要用）。</summary>
        private static void ResetLink()
        {
            try { if (Link != null) Link.Close(); } catch { }
            Link = null;
            PeerName = "";
            PeerFighter = "";
            HasPeerPick = false;
            PeerPickRound = -1;
            PeerPickAction = -1;
            ResetRoundSeed();
            ResetRuleSeed();
            PeerBuild = null;
            PeerAskedStart = false;
            StartAsked = false;
            InResult = false;
            WantNext = -1;
            PeerWantNext = -1;
            AutoRematch = false;
            _autoReady = false;
            Rtt = -1;
            RttAvg = -1;
            // 4.29.32：换对手后不能继续显示上一个对手的「自制内容一致」
            _pendingCustomPack = null;
            _acceptedStart = false;
            _sentCustomVersion = -1;
            PeerCustomCount = -1;
            PeerCustomHash = 0;
            CustomMatched = false;
            _lastInbound = Time.realtimeSinceStartup;
            NetBattle.Reset();
            NetBattle.PeerQueue.Clear();
            ArenaRuntime.ClearPeerExtras();
            NetChat.Reset();   // 4.28.3：断线 / 关房就把聊天记录清掉
        }

        public static void Stop()
        {
            _retries = 0;
            _retryAt = -1f;
            _joinHost = "";
            var pending = _connLink;   // 4.29.12：后台还在连的那条也断掉
            _connLink = null;
            _connRetry = false;
            if (pending != null) { try { pending.Close(); } catch { } }
            ResetLink();
            try { if (Listener != null) Listener.Dispose(); } catch { }
            try { if (Discovery != null) Discovery.Dispose(); } catch { }
            Listener = null;
            Discovery = null;
            Role = NetRole.None;
            State = NetState.Off;
            RoomCode = "";
            _codeWant = "";
            _codeDeadline = -1f;
        }

        /// <summary>
        /// 一局打完：连接留着，退回候场（Lobby），两边都能换人、改数值，再点「请求开战」打下一局。
        /// 以前这里直接 Stop()，房主一结算就把套接字关了，画面回到选人界面也连不上对面了。
        /// </summary>
        public static void EndBattleToLobby()
        {
            NetBattle.Reset();
            HasPeerPick = false;
            PeerPickRound = -1;
            PeerPickAction = -1;
            ResetRoundSeed();
            ResetRuleSeed();
            PeerAskedStart = false;
            StartAsked = false;
            InResult = false;
            WantNext = -1;
            PeerWantNext = -1;
            AutoRematch = false;
            _autoReady = false;
            try { NetGlue.OnBattleReturned(); } catch { }
            if (Role == NetRole.None || State == NetState.Off || State == NetState.Closed) return;
            // 4.29.15：链路已经没了就别把状态改成 Lobby —— 这个状态没人去 accept，
            // 房主会卡在「看着像在房间里、其实谁也连不进来」的死房间上（以前 Closed 顺手挡住了）。
            if (Link == null || !Link.Alive)
            {
                Plugin.Log.LogInfo("[net] back to lobby skipped, link gone role=" + Role);
                return;
            }
            State = NetState.Lobby;
            // 4.29.7：候场状态行顺带把系列赛比分报出来
            string ser = ArenaRuntime.SeriesStatus();
            Status = "本局结束：可以换人、改数值，再点「请求开战」打下一局"
                + (string.IsNullOrEmpty(ser) ? "" : "　" + ser);
            Plugin.Log.LogInfo("[net] back to lobby after battle role=" + Role);
        }

        /// <summary>
        /// 4.29.52：同步协议遇到不可恢复的缺包/坏包时停止战斗，而不是让双方各自继续。
        /// 这条路径保留 TCP 房间，玩家可以查看日志并退出竞技场或重新开战。
        /// </summary>
        public static void AbortBattleSync(string reason)
        {
            if (string.IsNullOrEmpty(reason)) reason = "联机同步失败，本局已停止";
            HasPeerPick = false;
            PeerPickRound = -1;
            PeerPickAction = -1;
            ResetRoundSeed();
            ResetRuleSeed();
            StartAsked = false;
            PeerAskedStart = false;
            InResult = false;
            WantNext = -1;
            PeerWantNext = -1;
            if (Link != null && Link.Alive && (State == NetState.InBattle || State == NetState.Lobby))
                State = NetState.Lobby;
            Status = reason + "；为避免伤害分歧，已暂停，请返回竞技场配置后重新开战";
            try
            {
                ArenaRuntime.ConfigStatus = "\u2060" + Status;
                // Net/测试工程只提供最小 ArenaRuntime 桩，暂停字段和方法在完整游戏工程中才存在。
                // 用反射调用可选的暂停接口，避免协议层为了显示错误而依赖整套 Unity 运行时。
                var paused = typeof(ArenaRuntime).GetField("Paused",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (paused != null && paused.FieldType == typeof(bool)) paused.SetValue(null, true);
                var pause = typeof(ArenaRuntime).GetMethod("SetTimeScale",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (pause != null) pause.Invoke(null, new object[] { 0f });
            }
            catch { }
            NetChat.Notify(Status);
            Plugin.Log.LogWarning("[net] battle aborted: " + reason);
        }

        /// <summary>4.29.11：房主撤回还没被答应的开战请求。以前点了「请求开战」就只能干等对面点同意，
        /// 对面不在 / 改主意了就永远退不出来。</summary>
        public static void CancelAskStart()
        {
            bool was = StartAsked || PeerAskedStart;
            StartAsked = false;
            PeerAskedStart = false;
            AutoRematch = false;
            if (!was) return;
            if (IsHost && Link != null)
            {
                try { Link.Send(NetProto.MsgStartCancel, new NetWriter()); } catch { }
            }
            Status = "已取消开战请求：改完再点一次「请求开战」";
            Plugin.Log.LogInfo("[net] start request cancelled");
        }

        /// <summary>4.29.11：一局打完进入「等两边选下一手」的状态（不再自动弹回选人界面）。</summary>
        public static void BeginResult()
        {
            if (InResult) return;   // 4.29.12：两边都会调进来一次，别把我已经选好的清掉
            InResult = true;
            WantNext = -1;
            PeerWantNext = -1;
            _resultDeadline = Time.realtimeSinceStartup + ResultTimeoutSec;
            Status = "这一局打完了：选「再战」或「调整」，两边选一样才继续";
            Plugin.Log.LogInfo("[net] result window open role=" + Role);
        }

        /// <summary>4.29.12：结果窗还剩几秒自动回选人界面（不在结果窗时为 0）。</summary>
        public static float ResultSecondsLeft
        {
            get { return InResult ? Mathf.Max(0f, _resultDeadline - Time.realtimeSinceStartup) : 0f; }
        }

        /// <summary>4.29.12：不等对面了，直接回选人界面（结果窗超时 / 玩家点「不等了」都走这里）。连接不动。</summary>
        public static void LeaveResult(string status)
        {
            bool was = InResult;
            InResult = false;
            WantNext = -1;
            PeerWantNext = -1;
            AutoRematch = false;
            _autoReady = false;
            if (was) { try { EndBattleToLobby(); } catch { } }
            if (!string.IsNullOrEmpty(status)) Status = status;
            try { ArenaRuntime.NetAfterResult(false); }
            catch (Exception e) { Plugin.Log.LogWarning("[net] leave result: " + e.Message); }
        }

        private static void TickResultTimeout()
        {
            if (!InResult) return;
            if (Time.realtimeSinceStartup < _resultDeadline) return;
            Plugin.Log.LogWarning("[net] result window timeout, back to config");
            LeaveResult("对面一直没选，先回选人界面：要再打一局，再点一次「请求开战」");
        }

        /// <summary>
        /// 4.29.15：结果窗还开着的时候对面掉线、又连回来了 —— 那一局早就按本机算完了，
        /// 再没人会给它投票。把窗收掉回选人界面，否则两边都停在「马上回到选人界面」那一句上，
        /// 既没有按钮也等不到超时（重连之后状态是 Lobby，超时兜底那条路径已经走不到了）。
        /// </summary>
        private static void CloseStaleResultWindow()
        {
            if (!ArenaRuntime.NetResult) return;
            InResult = false;
            WantNext = -1;
            PeerWantNext = -1;
            _resultDeadline = -1f;
            Plugin.Log.LogInfo("[net] stale result window closed after reconnect");
            try { ArenaRuntime.NetAfterResult(false); }
            catch (Exception e) { Plugin.Log.LogWarning("[net] close stale result: " + e.Message); }
        }

        /// <summary>4.29.11：自己在结果窗里选「再战(1) / 调整(0)」，对面选同一样才往下走。</summary>
        public static void SendNextWant(int kind)
        {
            if (!InResult) return;
            int k = kind == 1 ? 1 : 0;
            WantNext = k;
            bool sent = false;
            if (Link != null)
            {
                try { var w = new NetWriter(); w.U8((byte)k); sent = Link.Send(NetProto.MsgNextWant, w); } catch { }
            }
            if (!sent)
            {
                // 4.29.16：以前发不出去也只写「等对面同意」，两边就那么干等到 60 秒超时。
                // 现在把选择撤回，并告诉玩家链路已经断了。
                WantNext = -1;
                Status = "这一手没发出去：" + (Link == null ? "连接已经断了" : (Link.LastError ?? "连接已经断了"))
                    + "；点「不等了」回选人界面";
                return;
            }
            Status = k == 1 ? "你选了再战，等对面同意" : "你选了调整，等对面同意";
            Plugin.Log.LogInfo("[net] next want sent " + (k == 1 ? "rematch" : "tune"));
            TryNextAgree();
        }

        private static void TryNextAgree()
        {
            if (!InResult) return;
            if (WantNext < 0 || PeerWantNext != WantNext) return;
            int k = WantNext;
            InResult = false;
            WantNext = -1;
            PeerWantNext = -1;
            Plugin.Log.LogInfo("[net] next step agreed: " + (k == 1 ? "rematch" : "tune"));
            EndBattleToLobby();   // 先把上一局的战斗状态清干净
            if (k == 1)
            {
                AutoRematch = true;
                _autoReady = false;
                _autoRetryAt = Time.realtimeSinceStartup + 0.8f;
                _autoFallback = Time.realtimeSinceStartup + 6f;
                _autoDeadline = Time.realtimeSinceStartup + 30f;
            }
            try { ArenaRuntime.NetAfterResult(k == 1); }
            catch (Exception e) { Plugin.Log.LogWarning("[net] after result: " + e.Message); }
        }

        /// <summary>4.29.11：ArenaRuntime 换场回竞技场时叫一声 —— 只有这时再请求开战才不会被清掉。</summary>
        public static void OnArenaSceneReady()
        {
            if (!AutoRematch) return;
            _autoReady = true;
            _autoRetryAt = Time.realtimeSinceStartup + 0.8f;
        }

        /// <summary>4.29.11：两边都说好再战之后，自动把开战握手再走一遍（房主重试、客端自动同意）。</summary>
        private static void TickAutoRematch()
        {
            if (!AutoRematch) return;
            if (State != NetState.Lobby) { AutoRematch = false; _autoReady = false; return; }
            float now = Time.realtimeSinceStartup;
            if (now > _autoDeadline)
            {
                AutoRematch = false;
                _autoReady = false;
                if (StartAsked) CancelAskStart();
                Status = "对面没回应，先停在这里：改完再点「请求开战」";
                Plugin.Log.LogWarning("[net] auto rematch timeout");
                return;
            }
            if (!_autoReady)
            {
                if (now < _autoFallback) return;
                _autoReady = true;   // 场景回调没来也别卡死
                _autoRetryAt = now + 0.5f;
            }
            if (ArenaRuntime.Phase != ArenaPhase.Configuring) return;
            if (now < _autoRetryAt) return;
            if (IsHost)
            {
                if (StartAsked || Link == null) return;
                _autoRetryAt = now + 0.8f;
                if (AskStart()) Status = "再战：已再次请求开战…";
            }
            else if (PeerAskedStart)
            {
                SendStartOk(true);
            }
        }

        private static string NetFighterPreview()
        {
            try
            {
                var b = ArenaRuntime.LeftBuild;
                return b == null ? "" : (ArenaRuntime.NameOf(b.CharId) ?? "");
            }
            catch { return ""; }
        }

        // ===== 每帧 =====

        public static void Tick()
        {
            if (State == NetState.Off || State == NetState.Closed) return;

            // 4.29.11：两边都同意再战 → 回配置界面后自动把开战请求再走一遍
            if (State == NetState.Lobby && Link != null && _sentCustomVersion != ArenaData.CustomVersion)
                SendCustomInfo();
            if (AutoRematch) TickAutoRematch();

            // 4.29.12：结果窗不能无限停 —— 对面走开了就自己回选人界面
            if (InResult) TickResultTimeout();

            // 4.29.5：按房间码找房时下面 TickCodeSearch 自己会 Tick，这里别再 Tick 一遍（以前每帧跑两回）
            if (Discovery != null && State != NetState.Searching)
            {
                Discovery.Tick();
                if (IsHost) Discovery.UpdateFighter(NetFighterPreview());
            }

            if (State == NetState.Listening)
            {
                TcpClient c;
                if (Listener != null && Listener.TryAccept(out c))
                {
                    // 4.29.14：万一还挂着上一条连接（掉线没清干净），先把它关掉再收新的，
                    // 否则旧连接的读线程会一直活着，两边的包还会串。
                    if (Link != null)
                    {
                        Plugin.Log.LogWarning("[net] stale link closed before accept");
                        try { Link.Close(); } catch { }
                        Link = null;
                    }
                    var link = new NetLink();
                    link.Adopt(c);
                    Link = link;
                    State = NetState.Handshaking;
                    _openedAt = Time.realtimeSinceStartup;
                    _lastInbound = Time.realtimeSinceStartup;
                    Status = "有人连进来了，握手中…";
                    Plugin.Log.LogInfo("[net] peer accepted");
                }
                return;
            }

            // 4.28.0：按房间码找房的阶段：听广播，找到就转成正式连接
            if (State == NetState.Searching)
            {
                TickCodeSearch();
                return;
            }

            // 4.29.0：客端断线重连中（到点了就去重连一次）
            if (State == NetState.Reconnecting)
            {
                TickReconnect();
                return;
            }

            // 4.29.12：后台连接中，等它回来
            if (State == NetState.Connecting)
            {
                TickConnecting();
                return;
            }

            if (Link == null) return;

            NetLink.NetFrame f;
            // 处理消息的过程中可能被 Stop()（对方 bye / 结算 / 版本不一致），
            // 那之后 Link 已经是 null，循环里必须用局部引用，并且停下来。
            var cur = Link;
            int guard = 0;
            while (guard++ < 64 && Link == cur && cur.TryReceive(out f)) Handle(f.Msg, f.Payload);
            if (Link != cur) return;

            if (!Link.Alive)
            {
                string why = string.IsNullOrEmpty(Link.LastError) ? "对方断开了" : Link.LastError;
                LastError = why;
                Status = why;
                Plugin.Log.LogWarning("[net] link lost: " + why);
                OnLinkLost(why);
                return;
            }

            float now = Time.realtimeSinceStartup;
            if (now - _lastPingAt > 1.5f)
            {
                _lastPingAt = now;
                var w = new NetWriter();
                w.U16(++_pingSeq);
                _pingSentAt = now;
                Link.Send(NetProto.MsgPing, w);
            }

            // 握手超时：连上了但对面不说话。走公网穿透（樱花映射）时延迟高，给 25 秒。
            if (State == NetState.Handshaking && now - _openedAt > 25f)
            {
                LastError = "握手超时（对方版本可能不同，或穿透隧道只通了 TCP 没通数据）";
                Status = LastError;
                OnLinkLost(LastError);
                return;
            }

            // 断线兜底：心跳是 1.5 秒一次，30 秒一个包都没收到说明连接已经死了
            // （樱花映射的节点偶尔会静默掉线，光看 Alive 是看不出来的）。
            if (now - _lastInbound > 30f)
            {
                LastError = "30 秒没收到对方任何数据，连接已断（穿透隧道可能掉线了）";
                Status = LastError;
                Plugin.Log.LogWarning("[net] inbound timeout, closing");
                OnLinkLost(LastError);
            }
        }

        /// <summary>
        /// 4.29.0：连接断了。候场里（刚握手完 / Lobby）断的才谈得上重连：客端自动试 3 次，
        /// 房主不关监听、房间码照旧，等对方回来。打到一半断的接不上（回合状态在两边各自的进程里），照旧退出。
        /// </summary>
        private static void OnLinkLost(string why)
        {
            LastError = why;
            bool wasFighting = State == NetState.InBattle;
            bool inLobby = State == NetState.Lobby || State == NetState.Handshaking;
            if (IsHost && inLobby && Listener != null)
            {
                ResetLink();
                Role = NetRole.Host;
                State = NetState.Listening;
                Status = why + "；房间还开着"
                    + (string.IsNullOrEmpty(RoomCode) ? "" : "（房间码 " + RoomCode + "）")
                    + "，等对面重连…";
                Plugin.Log.LogWarning("[net] link lost, keep listening: " + why);
                NetChat.Notify("对面断开了，房间还开着（房间码 " + RoomCode + "），等他重连…");
                return;
            }
            if (IsClient && inLobby && _retries > 0 && !string.IsNullOrEmpty(_joinHost))
            {
                ResetLink();
                Role = NetRole.Client;
                State = NetState.Reconnecting;
                _retryAt = Time.realtimeSinceStartup + 2f;
                Status = why + "；2 秒后自动重连（还剩 " + _retries + " 次）";
                Plugin.Log.LogWarning("[net] link lost, will retry x" + _retries + ": " + why);
                NetChat.Notify(why + "；2 秒后自动重连（还剩 " + _retries + " 次）");
                return;
            }
            Status = why;
            // 4.29.12：打到一半断线的不再 Stop() 毁房（房间码/监听全丢，对面想回来都找不着）。
            // 不能让本机 AI 接着提交未裁定的动作。保留房间，重连后重新开局。
            if (wasFighting)
            {
                if (NetBattle.Active && !NetBattle.HostEnded && !InResult)
                    NetBattle.AbortSync("战斗中断线", false);
                if (IsHost && Listener != null)
                {
                    ResetLink();
                    Role = NetRole.Host;
                    State = NetState.Listening;
                    Status = why + "；打到一半对面掉线了，房间还开着"
                        + (string.IsNullOrEmpty(RoomCode) ? "" : "（房间码 " + RoomCode + "）") + "，等他重连…";
                    Plugin.Log.LogWarning("[net] mid-battle link lost, keep listening: " + why);
                    NetChat.Notify("对面掉线了：" + why + "；本局中断，请返回配置，等对方重连后重新开战");
                    return;
                }
                if (IsClient && _retries > 0 && !string.IsNullOrEmpty(_joinHost))
                {
                    ResetLink();
                    Role = NetRole.Client;
                    State = NetState.Reconnecting;
                    _retryAt = Time.realtimeSinceStartup + 2f;
                    Status = why + "；打到一半对面掉线了，本局中断，请返回配置，2 秒后自动重连（还剩 " + _retries + " 次）";
                    Plugin.Log.LogWarning("[net] mid-battle link lost, will retry x" + _retries + ": " + why);
                    NetChat.Notify(why + "；本局中断，请返回配置，2 秒后自动重连（还剩 " + _retries + " 次）");
                    return;
                }
                NetChat.Notify("对面掉线了：" + why + "；本局中断，请返回配置后重新连接");
            }
            Stop();
        }

        /// <summary>4.29.0：重连计时。每次失败隔 2 秒再试，次数用完就报错退出。</summary>
        private static void TickReconnect()
        {
            float now = Time.realtimeSinceStartup;
            if (_retryAt < 0f)
            {
                Stop();
                return;
            }
            if (now < _retryAt) return;
            _retryAt = -1f;
            if (_retries <= 0 || string.IsNullOrEmpty(_joinHost))
            {
                string last = LastError;
                Stop();
                LastError = last;
                Status = last;
                return;
            }
            // 4.29.12：连接在后台跑，成败由 TickConnecting 收尾（失败才扣次数）
            Role = NetRole.Client;
            if (BeginJoin(_joinHost, _joinPort, MyName, true))
                Plugin.Log.LogInfo("[net] reconnecting to " + _joinHost + ":" + _joinPort + " (left " + _retries + ")");
        }

        private static float _openedAt = -999f;

        private static void Handle(ushort msg, byte[] payload)
        {
            _lastInbound = Time.realtimeSinceStartup;
            var r = new NetReader(payload);
            switch (msg)
            {
                case NetProto.MsgHello:
                    {
                        string name = r.Str();
                        string ver = r.Str();
                        PeerName = SafeName(name, "对方");
                        if (IsHost)
                        {
                            var w = new NetWriter();
                            bool ok = ver == Plugin.Version;
                            w.Bool(ok);
                            w.Str(ok ? "" : "版本不一致：我 " + Plugin.Version + "，你 " + (string.IsNullOrEmpty(ver) ? "?" : ver));
                            w.Str(MyName);
                            Link.Send(NetProto.MsgHelloAck, w);
                            if (!ok)
                            {
                                // 4.29.12：版本不一样只断这一条连接，房间留着（以前 Stop() 连房间码都作废，
                                // 对面换好版本回来还得重新约码）
                                LastError = "版本不一致：对方 " + ver + "，本机 " + Plugin.Version;
                                Status = LastError + "；请两边换成同一版，房间还开着，换好再让他连";
                                ResetLink();
                                Role = NetRole.Host;
                                State = NetState.Listening;
                                return;
                            }
                            State = NetState.Lobby;
                            LastError = "";
                            CloseStaleResultWindow();   // 4.29.15：上一局的结果窗别留在屏幕上
                            _retries = 3;   // 4.29.0：连上了，重连次数重新算
                            _retryAt = -1f;
                            Status = "已连上 " + PeerName + "，正在交换人物配置";
                            Plugin.Log.LogInfo("[net] peer hello " + PeerName + " v" + ver);
                            // 房主也要把自己的配置与开局设定报过去，否则客端那一侧永远是空的
                            SendTeam();
                            SendRules();
                            SendCustomInfo();   // 4.29.24：顺手报一下自己的自制内容
                        }
                        else
                        {
                            _openedAt = Time.realtimeSinceStartup;
                        }
                    }
                    break;

                case NetProto.MsgHelloAck:
                    {
                        bool ok = r.Bool();
                        string reason = r.Str();
                        string name = r.Str();
                        PeerName = SafeName(name, "房主");
                        if (!ok)
                        {
                            LastError = string.IsNullOrEmpty(reason) ? "对方拒绝了连接" : reason;
                            Status = LastError;
                            Stop();
                            return;
                        }
                        State = NetState.Lobby;
                        LastError = "";
                        CloseStaleResultWindow();   // 4.29.15：上一局的结果窗别留在屏幕上
                        _retries = 3;   // 4.29.0：重连成功后次数复原
                        _retryAt = -1f;
                        Status = "已连上 " + PeerName;
                        Plugin.Log.LogInfo("[net] hello ack from " + PeerName);
                        SendTeam();
                        SendCustomInfo();   // 4.29.24：顺手报一下自己的自制内容
                    }
                    break;

                case NetProto.MsgTeam:
                    {
                        string line = r.Str();
                        string name = r.Str();
                        if (!string.IsNullOrEmpty(name)) PeerName = SafeName(name, PeerName);
                        PeerFighter = line ?? "";
                        PeerBuild = string.IsNullOrEmpty(PeerFighter) ? null : ArenaData.BuildFromLine(PeerFighter);
                        try { ArenaOverlay.ApplyPeerBuild(PeerBuild); }
                        catch (Exception e) { Plugin.Log.LogWarning("[net] apply peer build: " + e.Message); }
                        Status = IsHost ? "已收到 " + PeerName + " 的角色，可以请求开战了"
                                        : "已收到 " + PeerName + " 的角色，等房主开局";
                        Plugin.Log.LogInfo("[net] peer team len=" + (PeerFighter == null ? 0 : PeerFighter.Length)
                            + " name=" + PeerName + " build=" + (PeerBuild == null ? "null" : (PeerBuild.CharId ?? "?")));
                    }
                    break;

                case NetProto.MsgStart:
                    {
                        if (r.Left < 7) break; // 空字符串长度 + 模式 + 请求编号
                        string hostLine = r.Str();
                        int mode = r.U8();      // 老版本的对端不带这一字节，读出来就是 0（双方自动）
                        if (r.Valid && mode >= 0 && mode <= (int)NetBattle.ModeBothManual && IsClient && State == NetState.Lobby && _acceptedStart
                            && r.Left >= 4)
                        {
                            int requestId = r.I32();
                            if (requestId != _startRequestId) break;
                            // 4.29.50：即使先前点过同意，真正开局前仍要确认最新自制内容一致。
                            if (!CustomReadyForStart(out var startGuardReason))
                            {
                                _acceptedStart = false;
                                Status = "开战已取消：" + startGuardReason;
                                Plugin.Log.LogWarning("[net] start rejected on client: custom content changed");
                                // 4.29.51：拒绝必须回传，否则房主已经进入战斗而客端静默停在候场。
                                // 复用 MsgStartCancel 并附带 requestId，旧版客端/房主会忽略多出的负载。
                                var reject = new NetWriter();
                                reject.I32(requestId);
                                try { if (Link != null) Link.Send(NetProto.MsgStartCancel, reject); } catch { }
                                break;
                            }
                            // 4.29.46 起房主在请求编号后多带一个整场规则随机种子。
                            // 老版本房主不带这个字段时保持原行为（本机随机兜底）。
                            bool hasRuleSeed = r.Left >= 4;
                            int ruleSeed = hasRuleSeed ? r.I32() : 0;
                            if (!r.Valid) break;
                            _acceptedStart = false;
                            _pendingCustomPack = null;
                            PeerAskedStart = false;
                            _hasHostRuleSeed = hasRuleSeed;
                            _hostRuleSeed = ruleSeed;
                            NetBattle.OnStartReceived(hostLine, mode);
                        }
                    }
                    break;

                case NetProto.MsgRules:
                    {
                        string scene = r.Str();
                        int music = r.I32();
                        int series = r.U8();
                        if (IsClient)
                        {
                            try { ArenaOverlay.ApplyPeerRules(scene, music, series); }
                            catch (Exception e) { Plugin.Log.LogWarning("[net] apply rules: " + e.Message); }
                            Plugin.Log.LogInfo("[net] rules from host scene=" + scene + " music=" + music + " series=" + series);
                        }
                    }
                    break;

                // 4.29.8：出招禁令 / 回合上限 / 回血，客端一律跟着房主走
                case NetProto.MsgRulesExtra:
                    {
                        int flags = r.U8();
                        int limit = r.U16();
                        int heal = r.U8();
                        int slots = r.U8(), copies = r.U8(), supports = r.U8();
                        if (IsClient)
                        {
                            try { ArenaRuntime.ApplyPeerExtras(flags, limit, heal, slots, copies, supports); }
                            catch (Exception ex) { Plugin.Log.LogWarning("[net] apply rules extra: " + ex.Message); }
                        }
                    }
                    break;

                case NetProto.MsgCustomInfo:
                    {
                        int count = r.I32();
                        uint hash = unchecked((uint)r.I32());
                        PeerCustomCount = count;
                        PeerCustomHash = hash;
                        int mine = ArenaData.CustomTotal();
                        CustomMatched = count == mine && hash == ArenaData.CustomFingerprint();
                        if (CustomMatched) Status = "自制内容一致（" + mine + " 条）";
                        else if (IsHost) Status = "自制内容不一致：我 " + mine + " 条 / 对面 " + count + " 条（可以在「自制…」里点「发给对面」）";
                        else Status = "自制内容不一致：我 " + mine + " 条 / 对面 " + count + " 条（可以让房主发一份过来）";
                        Plugin.Log.LogInfo("[net] custom info peer=" + count + " mine=" + mine + " match=" + CustomMatched);
                        break;
                    }

                case NetProto.MsgCustomPack:
                    {
                        if (!IsClient || State != NetState.Lobby || InResult || HasPendingPack) break;
                        string text = r.Str();
                        if (string.IsNullOrEmpty(text)) { Status = "房主发来的自制内容是空的"; break; }
                        if (System.Text.Encoding.UTF8.GetByteCount(text) > ArenaData.PackMaxBytes)
                        { Status = "房主发来的自制内容太大，没接收"; break; }
                        _pendingCustomPack = text;
                        Status = "房主发来了自制内容，请在联机面板选择是否合并。";
                        break;
                    }

                case NetProto.MsgStartAsk:
                    {
                        if (!IsClient || State != NetState.Lobby || r.Left < 4) break;
                        _acceptedStart = false;
                        _startRequestId = r.I32();
                        if (HasPendingPack || ArenaData.CustomEdited)
                        {
                            SendStartOk(false);
                            Status = HasPendingPack ? "请先处理房主的自制内容，再让房主请求开战。" : "请先保存本地自制内容，再让房主请求开战。";
                            break;
                        }
                        // 4.29.50：指纹不一致/尚未互报时不能只显示提示仍让玩家点同意。
                        if (!CustomReadyForStart(out var askGuardReason))
                        {
                            SendStartOk(false);
                            Status = askGuardReason;
                            Plugin.Log.LogWarning("[net] start ask declined: custom content not matched");
                            break;
                        }
                        PeerAskedStart = true;
                        Status = "房主请求开战，点「同意开战」开始";
                        Plugin.Log.LogInfo("[net] host asks to start");
                        // 4.29.11：刚打完一局、两边都说好了再战 → 自动同意，不用再点一次
                        if (AutoRematch && _autoReady && ArenaRuntime.Phase == ArenaPhase.Configuring)
                        {
                            Status = "再战：自动同意开局…";
                            try { SendStartOk(true); }
                            catch (Exception ex) { Plugin.Log.LogWarning("[net] auto rematch ok: " + ex.Message); }
                        }
                    }
                    break;

                case NetProto.MsgStartOk:
                    {
                        bool ok = r.Bool();
                        // 撤回后立即再次请求时，上一份同意可能仍在路上。
                        if (!IsHost || !StartAsked || r.Left < 4 || r.I32() != _startRequestId) break;
                        StartAsked = false;
                        // 4.29.14：只在候场里才认「同意开战」。迟到 / 重复的包不该把已经在打（或已结算）
                        // 的局再 HostBegin 一遍。
                        if (State != NetState.Lobby)
                        {
                            Plugin.Log.LogWarning("[net] late start ok ignored, state=" + State);
                            break;
                        }
                        if (!ok)
                        {
                            Status = "对方说先等等，还没开始";
                            Plugin.Log.LogInfo("[net] peer declined start");
                            break;
                        }
                        if (ArenaData.CustomEdited || ArenaData.CustomVersion != _askedCustomVersion)
                        {
                            Status = "自制内容已变化，请保存后重新请求开战";
                            Link.Send(NetProto.MsgStartCancel, new NetWriter());
                            break;
                        }
                        // 4.29.50：对方在请求后改过内容、或新指纹尚未传回时，不允许凭旧同意开局。
                        if (!CustomReadyForStart(out var okGuardReason))
                        {
                            Status = okGuardReason + "，已取消本次开战，请核对后重新请求";
                            Link.Send(NetProto.MsgStartCancel, new NetWriter());
                            Plugin.Log.LogWarning("[net] start ok ignored: custom content not matched");
                            break;
                        }
                        Plugin.Log.LogInfo("[net] peer agreed, starting");
                        if (!NetBattle.HostBegin())
                            Status = "开战失败：" + (string.IsNullOrEmpty(Status) ? "对面还没准备好" : Status);
                        else
                            try { ArenaOverlay.CloseNetPanel(); } catch (Exception e) { Plugin.Log.LogWarning("[net] close panel: " + e.Message); }
                    }
                    break;

                // 4.29.11：房主撤回了开战请求
                case NetProto.MsgStartCancel:
                    {
                        if (IsHost)
                        {
                            // 4.29.51：客端在真正读 MsgStart 时复核自制指纹失败，回传被拒的请求号。
                            // 只接受当前请求的拒绝，且只在已经排队进入本局时回滚，避免迟到包误伤下一局。
                            if (r.Left >= 4 && r.I32() == _startRequestId && State == NetState.InBattle && NetBattle.Active)
                            {
                                NetBattle.Reset();
                                State = NetState.Lobby;
                                StartAsked = false;
                                _autoReady = false;
                                AutoRematch = false;
                                try { NetGlue.OnBattleReturned(); } catch { }
                                Status = "客端未能进入本局（自制内容在开局前发生变化），已退回候场，请核对后重新请求";
                                Plugin.Log.LogWarning("[net] host rolled back start after client reject request=" + _startRequestId);
                            }
                            break;
                        }
                        _acceptedStart = false;
                        PeerAskedStart = false;
                        AutoRematch = false;   // 4.29.12：房主撤回请求 = 取消自动再战，别自己又答应一局
                        _autoReady = false;
                        Status = "房主取消了开战请求";
                        Plugin.Log.LogInfo("[net] host cancelled start request");
                    }
                    break;

                // 4.29.11：对面在结果窗里选了下一手（0 调整 / 1 再战）
                case NetProto.MsgNextWant:
                    {
                        int k = r.U8() == 1 ? 1 : 0;
                        if (!InResult) break;   // 4.29.12：已经走掉了（对面选得太晚）就别记了
                        PeerWantNext = k;
                        Status = (k == 1 ? "对面选了再战" : "对面选了调整")
                            + (WantNext < 0 ? "，等你选" : (WantNext == k ? "，两边一样，继续" : "，跟你选的不一样"));
                        Plugin.Log.LogInfo("[net] peer next want=" + k);
                        TryNextAgree();
                    }
                    break;

                // 4.28.1：连战名单（两边各报自己的）
                case NetProto.MsgQueue:
                    {
                        string q = r.Str();
                        NetBattle.SetPeerQueue(q);
                    }
                    break;

                case NetProto.MsgChainStart:
                    {
                        bool on = r.Bool();
                        string hostQueue = r.Str();
                        if (IsClient) NetBattle.OnChainStart(on, hostQueue);
                    }
                    break;

                case NetProto.MsgChainNext:
                    {
                        bool hostWon = r.Bool();
                        bool over = r.Bool();
                        string hostLine = r.Str();
                        int hostHp = r.I32();
                        int hostSt = r.I32();
                        string peerLine = r.Str();
                        int peerHp = r.I32();
                        int peerSt = r.I32();
                        if (IsClient && InBattle && NetBattle.ChainOn) NetBattle.OnChainNext(hostWon, over, NetBattle.SafeBuildLine(hostLine),
                            NetBattle.ClampStat(hostHp), NetBattle.ClampStat(hostSt),
                            NetBattle.SafeBuildLine(peerLine), NetBattle.ClampStat(peerHp), NetBattle.ClampStat(peerSt));
                    }
                    break;

                // 4.28.2：房主开关连战，客端跟着开关（客端不发这条，改不了房主的设定）
                case NetProto.MsgChainMode:
                    {
                        bool on = r.Bool();
                        if (!IsClient) break;
                        if (ArenaRuntime.ChainMode != on)
                        {
                            ArenaRuntime.ChainMode = on;
                            ArenaRuntime.OnChainQueueChanged();
                        }
                        // 4.29.51：房主回滚失败的连战开局时会发 false；候场必须清掉残留标记，
                        // 否则下一场单场的 MsgRound 会被按连战格式解析而整包丢弃。
                        if (!on && !InBattle)
                        {
                            NetBattle.ChainOn = false;
                            NetBattle.ChainRound = 0;
                        }
                        Status = on ? "房主开了连战：这边也开着，把名单排一排" : "房主关了连战";
                        Plugin.Log.LogInfo("[net] host chain mode -> " + on);
                    }
                    break;
                case NetProto.MsgRoundOpen:
                    {
                        if (!IsClient || !InBattle || r.Left != 36 || r.I32() != MatchId || r.I32() != FightId) break;
                        int round = r.I32(), attempt = r.I32(), mask = r.I32();
                        int h = r.I32(), c = r.I32(), sh = r.I32(), sc = r.I32();
                        if (r.Valid && r.End && round >= 0 && round <= 100000 && attempt >= 0 && attempt <= 8
                            && mask >= 0 && mask < 128 && h >= 0 && c >= 0 && sh >= 0 && sc >= 0)
                            NetBattle.ReceiveOpening(round, attempt, mask, h, c, sh, sc);
                    }
                    break;
                case NetProto.MsgRoundAbort:
                    if (InBattle && r.Left == 8 && r.I32() == MatchId && r.I32() == FightId)
                        NetBattle.AbortSync("对方同步失败，本局已停止", false);
                    break;
                case NetProto.MsgRound:
                    {
                        int need = NetBattle.ChainOn ? 31 : 27;
                        if (r.Left < need) break;
                        int side = r.U8();
                        int round = r.I32();
                        int act = r.U16();
                        int hpOwn = r.I32();
                        int hpPeer = r.I32();
                        int stOwn = r.I32();
                        int stPeer = r.I32();
                        if (!r.Valid || (side != 0 && side != 1) || !InBattle || (NetBattle.ChainOn && (r.Left < 4 || r.I32() != NetBattle.ChainRound))) break;
                        int seed = r.I32();
                        string move = r.Str();
                        if (!r.Valid || move.Length > 256 || r.Left != 12 || r.I32() != MatchId || r.I32() != FightId) break;
                        int attempt = r.I32();
                        if (!r.Valid || !r.End || side != (IsHost ? 1 : 0) || round < 0 || round > 100000) break;
                        // 这里只收提案。收到时本机可能还在跑上回合动画，不能用那一刻的资源判定出招。
                        if (round < PeerPickRound || (round == PeerPickRound && HasPeerPick)
                            || !NetBattle.AcceptProposal(round, attempt)) break;
                        PeerPickRound = round;
                        int safeAction = NetBattle.SafeActionId(act);
                        Plugin.Log.LogInfo("[net] received proposal round=" + round + " attempt=" + attempt
                            + " action=" + (Mortal.Combat.CombatActionType)safeAction);
                        PeerMove = move;
                        PeerPickAction = safeAction;
                        HasPeerPick = true;
                        if (side == 0)
                        {
                            _hostSeedRound = round;
                            _hostSeed = seed;
                            NetBattle.OnHostPick(round, NetBattle.ClampStat(hpOwn), NetBattle.ClampStat(hpPeer), NetBattle.ClampStat(stOwn), NetBattle.ClampStat(stPeer));
                        }
                        break;
                    }

                case NetProto.MsgRoundCommit:
                    {
                        // requestId + round + 2 actions + seed + 4 stats = 32 bytes
                        int need = NetBattle.ChainOn ? 36 : 32;
                        if (r.Left < need || !IsClient || !InBattle) break;
                        int requestId = r.I32();
                        int round = r.I32();
                        int hostAction = r.U16();
                        int clientAction = r.U16();
                        int seed = r.I32();
                        int hpHost = r.I32();
                        int hpClient = r.I32();
                        int stHost = r.I32();
                        int stClient = r.I32();
                        int chainRound = NetBattle.ChainOn ? r.I32() : -1;
                        bool hasMoves = !r.End;
                        string hostMove = hasMoves ? r.Str() : "";
                        string clientMove = hasMoves ? r.Str() : "";
                        MoveStrike[] hostOutcome = null, clientOutcome = null;
                        if (hasMoves && (!ReadStrikes(r, out hostOutcome) || !ReadStrikes(r, out clientOutcome))) break;
                        if (!r.Valid || !r.End || hostMove.Length > 256 || clientMove.Length > 256
                            || requestId != _startRequestId || round < 0 || round > 100000
                            || (NetBattle.ChainOn && chainRound != NetBattle.ChainRound)) break;
                        if (!NetBattle.OnRoundCommit(round, NetBattle.SafeActionId(hostAction),
                            NetBattle.SafeActionId(clientAction), seed,
                            NetBattle.ClampStat(hpHost), NetBattle.ClampStat(hpClient),
                            NetBattle.ClampStat(stHost), NetBattle.ClampStat(stClient), hostMove, clientMove, hostOutcome, clientOutcome))
                            Plugin.Log.LogWarning("[net] ignored round commit round=" + round);
                        else
                            Status = "第 " + round + " 回合：双方指令已确认";
                    }
                    break;

                case NetProto.MsgRoundState:
                    {
                        // requestId + round + 4 stats = 24 bytes
                        int need = NetBattle.ChainOn ? 28 : 24;
                        if (r.Left < need || !IsClient || !InBattle) break;
                        int requestId = r.I32();
                        int round = r.I32();
                        int hpHost = r.I32();
                        int hpClient = r.I32();
                        int stHost = r.I32();
                        int stClient = r.I32();
                        int chainRound = NetBattle.ChainOn ? r.I32() : -1;
                        if (!r.Valid || requestId != _startRequestId || round < 0 || round > 100000
                            || (NetBattle.ChainOn && chainRound != NetBattle.ChainRound)) break;
                        NetBattle.OnRoundState(round, NetBattle.ClampStat(hpHost), NetBattle.ClampStat(hpClient),
                            NetBattle.ClampStat(stHost), NetBattle.ClampStat(stClient));
                    }
                    break;

                case NetProto.MsgEnd:
                    {
                        if (r.Left < 5) break;
                        bool hostWon = r.Bool();
                        int requestId = r.I32();
                        int hpHost = -1, hpClient = -1, stHost = -1, stClient = -1;
                        if (r.Left >= 16)
                        {
                            hpHost = r.I32(); hpClient = r.I32(); stHost = r.I32(); stClient = r.I32();
                        }
                        if (r.Valid && IsClient && State == NetState.InBattle && requestId == _startRequestId)
                        {
                            if (hpHost >= 0 && hpClient >= 0)
                            {
                                NetBattle.ApplyFinalAuthoritativeState(hpHost, hpClient, stHost, stClient);
                            }
                            NetBattle.OnPeerEnd(hostWon);
                        }
                    }
                    break;

                case NetProto.MsgPing:
                    {
                        var w = new NetWriter();
                        w.U16(r.U16());
                        if (Link != null) Link.Send(NetProto.MsgPong, w);   // 4.29.5：这一包可能刚好是断线前最后一包
                        else break;
                    }
                    break;

                case NetProto.MsgPong:
                    {
                        ushort seq = r.U16();
                        if (seq == _pingSeq)
                        {
                            // 4.29.16：除了瞬时值再算一个四拍平滑值给面板显示（一次测量被卡一下就跳到 300ms，容易吓人）
                            Rtt = Mathf.RoundToInt((Time.realtimeSinceStartup - _pingSentAt) * 1000f);
                            RttAvg = RttAvg < 0 ? Rtt : (RttAvg * 3 + Rtt) / 4;
                        }
                    }
                    break;

                case NetProto.MsgChat:
                    {
                        string who = r.Str();
                        string chat = r.Str();
                        NetChat.OnReceive(SafeName(who, "对方"), chat);
                        Plugin.Log.LogInfo("[net] chat from " + who + ": " + chat);
                    }
                    break;

                case NetProto.MsgBye:
                    Status = "对方离开了房间";
                    Stop();
                    break;

                default:
                    // 4.29.14：以后两边版本不一样时，未知消息至少留一条日志，方便查「为什么没反应」
                    Plugin.Log.LogWarning("[net] unknown msg " + msg + " ignored");
                    break;
            }
        }

        // ===== 发送 =====

        public static void SendTeam()
        {
            if (Link == null) return;
            var b = ArenaRuntime.LeftBuild;
            MyFighter = b == null ? "" : (ArenaData.BuildToLine(b) ?? "");
            var w = new NetWriter();
            w.Str(MyFighter);
            w.Str(MyName);
            Link.Send(NetProto.MsgTeam, w);
            Status = IsHost ? "已报出我的角色，可以请求开战了" : "已报出我的角色，等房主开局";
            Plugin.Log.LogInfo("[net] team sent len=" + MyFighter.Length);
        }

        /// <summary>4.28.1：把自己的连战出场顺序报给对面（\n 分隔的配置行；空串＝没开连战）。</summary>
        public static void SendQueue(string queueText)
        {
            if (Link == null) return;
            var w = new NetWriter();
            w.Str(queueText ?? "");
            Link.Send(NetProto.MsgQueue, w);
            int n = string.IsNullOrEmpty(queueText) ? 0 : queueText.Split('\n').Length;
            Plugin.Log.LogInfo("[net] queue sent count=" + n);
        }

        /// <summary>4.28.1：房主开连战前先告诉客端「这一场是连战」，并把房主的名单带过去。</summary>
        public static void SendChainStart(string hostQueue)
        {
            if (!IsHost || Link == null) return;
            var w = new NetWriter();
            w.Bool(true);
            w.Str(ArenaRuntime.ChainMode ? (hostQueue ?? "") : "");
            Link.Send(NetProto.MsgChainStart, w);
        }
        /// <summary>4.28.2：房主开关连战，通知客端一起开 / 关（客端不能自己改）。</summary>
        public static void SendChainMode(bool on)
        {
            if (!IsHost || Link == null) return;
            var w = new NetWriter();
            w.Bool(on);
            Link.Send(NetProto.MsgChainMode, w);
            Plugin.Log.LogInfo("[net] chain mode sent " + on);
        }

        /// <summary>4.28.3：候场聊天一句话。老版本对端没有这个分支，收到会静默忽略，不影响开局。</summary>
        public static bool SendChat(string text)
        {
            if (Link == null || string.IsNullOrEmpty(text)) return false;
            var w = new NetWriter();
            w.Str(MyName ?? "");
            w.Str(text);
            Link.Send(NetProto.MsgChat, w);
            return true;
        }

        /// <summary>4.28.1：房主算好下一场两边上谁（含残血 / 气力），发给客端照做。</summary>
        public static void SendChainNext(bool hostWon, bool over, string hostLine, int hostHp, int hostSt,
            string peerLine, int peerHp, int peerSt)
        {
            if (!IsHost || Link == null) return;
            var w = new NetWriter();
            w.Bool(hostWon);
            w.Bool(over);
            w.Str(hostLine ?? "");
            w.I32(hostHp);
            w.I32(hostSt);
            w.Str(peerLine ?? "");
            w.I32(peerHp);
            w.I32(peerSt);
            Link.Send(NetProto.MsgChainNext, w);
            Plugin.Log.LogInfo("[net] chain next sent hostWon=" + hostWon + " over=" + over);
        }

        /// <summary>房主点「开战」：把自己的配置行发过去，客端据此摆阵。</summary>
        public static bool HostBegin()
        {
            if (!IsHost || Link == null) return false;
            if (!CustomReadyForStart(out var customReason))
            {
                Status = customReason;
                return false;
            }
            if (string.IsNullOrEmpty(PeerFighter))
            {
                Status = "对方还没报角色，等一下";
                return false;
            }
            var b = ArenaRuntime.LeftBuild;
            if (b == null) { Status = "先选一个人物"; return false; }
            MyFighter = ArenaData.BuildToLine(b) ?? "";
            SendRules();        // 客端要照着房主的设定摆场景 / 音乐 / 赛制
            _localRuleSeed = Guid.NewGuid().GetHashCode();
            _hasLocalRuleSeed = true;
            var w = new NetWriter();
            w.Str(MyFighter);
            w.U8((byte)NetBattle.Mode);     // 这一局的对战模式，客端据此决定谁手操
            w.I32(_startRequestId);
            w.I32(_localRuleSeed);          // 4.29.46：自制技能规则概率的共享种子
            if (Link.Send(NetProto.MsgStart, w)) return true;
            Status = "开战包发送失败，请检查连接";
            return false;
        }

        /// <summary>房主：把本局的对战场景 / 音乐 / 赛制推给客端。</summary>
        public static void SendRules()
        {
            if (!IsHost || Link == null) return;
            var w = new NetWriter();
            w.Str(ArenaRuntime.SceneLevelName ?? "");
            w.I32(ArenaRuntime.MusicIndex);
            w.U8((byte)Mathf.Clamp(ArenaRuntime.SeriesTarget, 1, 5));
            Link.Send(NetProto.MsgRules, w);
            // 4.29.8：规则修饰符 / 回合上限 / 回血也发一份，让两边的判定条件完全一致
            var extra = new NetWriter();
            extra.U8((byte)ArenaRuntime.Rules);
            extra.U16((ushort)Mathf.Clamp(ArenaRuntime.RoundLimit, 0, 999));
            extra.U8((byte)Mathf.Clamp(ArenaRuntime.ChainHeal, 0, 100));
            extra.U8((byte)ArenaRuntime.MaxTalentSlots);
            extra.U8((byte)ArenaRuntime.MaxSpecialCopies);
            extra.U8((byte)ArenaRuntime.MaxSupports);
            Link.Send(NetProto.MsgRulesExtra, extra);
        }

        /// <summary>
        /// 4.29.50：开局必须使用双方最新指纹相同的自制内容。
        /// 不能只在界面上提示差异——不一致时角色构建里的 @ 条目或规则会各算各的。
        /// </summary>
        private static bool CustomReadyForStart(out string reason)
        {
            int mine = ArenaData.CustomTotal();
            uint hash = ArenaData.CustomFingerprint();
            bool same = PeerCustomCount == mine && PeerCustomHash == hash;
            CustomMatched = same;
            if (PeerCustomCount < 0)
            {
                reason = "双方还没核对自制内容，请稍等再开战";
                return false;
            }
            if (!same)
            {
                reason = "双方自制内容不一致，请先由房主发送自制内容包并合并，核对一致后再开战";
                return false;
            }
            if (_sentCustomVersion != ArenaData.CustomVersion)
            {
                reason = "本机自制内容刚有变化，正在等对方核对，请稍等再开战";
                return false;
            }
            reason = "";
            return true;
        }

        /// <summary>房主：请求开战。对面同意（MsgStartOk）之后才真的发开局包。</summary>
        public static bool AskStart()
        {
            if (!IsHost || Link == null || State != NetState.Lobby || StartAsked) return false;
            if (ArenaData.CustomEdited) { Status = "请先保存编辑中的自制内容"; return false; }
            if (!CustomReadyForStart(out var customReason)) { Status = customReason; return false; }
            if (string.IsNullOrEmpty(PeerFighter)) { Status = "对方还没报角色，等一下"; return false; }
            if (ArenaRuntime.LeftBuild == null) { Status = "先选一个人物"; return false; }
            if (ArenaRuntime.TournamentActive || ArenaRuntime.ChainActive)
            {
                Status = "联机对战前请先退出锦标赛 / 连战";
                return false;
            }
            SendRules();
            // 4.29.14：发不出去就别把按钮切成「取消开战请求」等一个永远不会来的回复
            var request = new NetWriter();
            request.I32(++_startRequestId);
            if (!Link.Send(NetProto.MsgStartAsk, request))
            {
                Status = "开战请求没发出去：" + (string.IsNullOrEmpty(Link.LastError) ? "连接好像断了" : Link.LastError);
                Plugin.Log.LogWarning("[net] ask start send failed");
                return false;
            }
            _askedCustomVersion = ArenaData.CustomVersion;
            StartAsked = true;
            Status = "已请求开战，等对方同意…（再点一次按钮可取消）";
            Plugin.Log.LogInfo("[net] ask start sent");
            return true;
        }

        /// <summary>客端：回复房主的开战请求。</summary>
        public static void SendStartOk(bool ok)
        {
            PeerAskedStart = false;
            if (Link == null) return;
            string refused = null;
            if (ok && (HasPendingPack || ArenaData.CustomEdited))
            {
                ok = false;
                refused = "请先保存或处理自制内容，再请求开战";
            }
            else if (ok && !CustomReadyForStart(out var customReason))
            {
                ok = false;
                refused = customReason;
            }
            var w = new NetWriter();
            w.Bool(ok);
            w.I32(_startRequestId);
            if (!Link.Send(NetProto.MsgStartOk, w)) { Status = "回复开战请求失败，请检查连接"; return; }
            _acceptedStart = ok;
            Status = refused ?? (ok ? "已同意开战，等房主开局…" : "已回复：先等等");
            Plugin.Log.LogInfo("[net] start ok=" + ok);
        }

        /// <summary>4.29.24：报一下自己的自制内容（条数 + 指纹），两边一对就知道对不对得上。</summary>
        public static void SendCustomInfo()
        {
            if (Link == null) return;
            var w = new NetWriter();
            int count = ArenaData.CustomTotal();
            uint hash = ArenaData.CustomFingerprint();
            CustomMatched = count == PeerCustomCount && hash == PeerCustomHash;
            w.I32(count);
            w.I32(unchecked((int)hash));
            if (Link.Send(NetProto.MsgCustomInfo, w)) _sentCustomVersion = ArenaData.CustomVersion;
        }

        public static void ResolveCustomPack(bool accept)
        {
            if (!IsClient || State != NetState.Lobby || !HasPendingPack) return;
            if (!accept)
            {
                _pendingCustomPack = null;
                Status = "已拒绝内容包，本地配置未改动";
                return;
            }
            if (ArenaData.CustomEdited)
            {
                Status = "本地有未保存的自制内容，请先保存再合并";
                return;
            }
            string text = _pendingCustomPack;
            _pendingCustomPack = null;
            if (!ArenaData.ImportPackText(text, out var report))
            {
                Status = "内容包导入失败：" + report;
                return;
            }
            ArenaOverlay.MarkDirty();
            SendCustomInfo();
            Status = CustomMatched ? "已合并，双方自制内容一致" : "已合并，双方仍有差异，请核对本地额外条目";
            Plugin.Log.LogInfo("[net] custom pack merged: " + report);
        }

        /// <summary>只在候场时发送已保存的整包，客端确认后才写入。</summary>
        public static bool SendCustomPack()
        {
            if (!IsHost || Link == null || State != NetState.Lobby || InResult || StartAsked)
            { Status = "请在双方连上且尚未请求开战时由房主发送"; return false; }
            if (ArenaData.CustomEdited) { Status = "请先保存自制内容，再发给对方"; return false; }
            if (ArenaData.CustomTotal() == 0) { Status = "没有可以发送的自制内容"; return false; }
            string text = ArenaData.BuildPackJson(MyName + " 的自制内容");
            // 4.29.32：NetWriter.Str 的 16 位长度上限是 32767 字节（中文约 10922 字），
            // 以前这里按 PackMaxChars（24000 字）拦，10923～24000 字的包会被静默截断，
            // 对面收到半截 JSON 必然导入失败、两边却都以为发成功了。按字节数拦更准。
            int bytes = System.Text.Encoding.UTF8.GetByteCount(text);
            if (bytes > ArenaData.PackMaxBytes)
            {
                Status = "自制内容太大（" + text.Length + " 字 / " + bytes + " 字节），先在「自制…」里导出成包手动发";
                return false;
            }
            var w = new NetWriter();
            w.Str(text);
            if (!Link.Send(NetProto.MsgCustomPack, w)) { Status = "自制内容没发出去：连接好像断了"; return false; }
            Status = "已发送，等对方确认合并（" + ArenaData.CustomSummaryText() + "）";
            Plugin.Log.LogInfo("[net] custom pack sent chars=" + text.Length);
            return true;
        }
        internal static bool SendOpening(int round, int attempt, int mask, int h, int c, int sh, int sc)
        {
            if (Link == null || !InBattle || !IsHost) return false;
            var w = new NetWriter();
            w.I32(MatchId); w.I32(FightId); w.I32(round); w.I32(attempt); w.I32(mask);
            w.I32(h); w.I32(c); w.I32(sh); w.I32(sc);
            return Link.Send(NetProto.MsgRoundOpen, w);
        }

        internal static void SendSyncAbort()
        {
            if (Link == null || !InBattle) return;
            var w = new NetWriter();
            w.I32(MatchId); w.I32(FightId);
            Link.Send(NetProto.MsgRoundAbort, w);
        }

        public static bool SendPick(int round, int action, bool withHp, int hpOwn, int hpPeer, int stOwn, int stPeer, string move = "")
        {
            if (Link == null) return false;
            int seed = 0;
            if (IsHost)
            {
                // 4.29.48：优先从双方已知的整场种子派生，StartRound 前后得到同一回合流。
                // 只有旧版/异常地没有整场种子时才退回临时随机种子。
                int matchSeed;
                seed = TryGetRuleSeed(out matchSeed)
                    ? CombatRngCore.DeriveRoundSeed(matchSeed, round)
                    : Guid.NewGuid().GetHashCode();
                _localSeedRound = round;
                _localSeed = seed;
            }
            var w = new NetWriter();
            w.U8((byte)(IsHost ? 0 : 1));
            w.I32(round);
            w.U16((ushort)action);
            w.I32(withHp ? hpOwn : 0);
            w.I32(withHp ? hpPeer : 0);
            w.I32(withHp ? stOwn : 0);
            w.I32(withHp ? stPeer : 0);
            if (NetBattle.ChainOn) w.I32(NetBattle.ChainRound);
            w.I32(seed);
            w.Str(move ?? "");
            w.I32(MatchId);
            w.I32(FightId);
            w.I32(IsHost ? 0 : NetBattle.AttemptFor(round));
            return Link.Send(NetProto.MsgRound, w);
        }

        internal static void WriteStrikes(NetWriter writer, MoveStrike[] strikes)
        {
            int count = strikes?.Length ?? 0;
            if (count > CustomSkillDef.MaxHits) throw new ArgumentOutOfRangeException(nameof(strikes));
            writer.U8((byte)count);
            for (int i = 0; i < count; i++)
            {
                var strike = strikes[i];
                writer.I32(strike.Damage);
                writer.U8((byte)((strike.Critical ? 1 : 0) | (strike.Counter ? 2 : 0)));
            }
        }

        internal static bool ReadStrikes(NetReader reader, out MoveStrike[] strikes)
        {
            strikes = null;
            int count = reader.U8();
            if (!reader.Valid || count > CustomSkillDef.MaxHits || reader.Left < count * 5) return false;
            var hits = new MoveStrike[count];
            for (int i = 0; i < count; i++)
            {
                int amount = reader.I32();
                byte flags = reader.U8();
                if (flags > 3 || (amount == MoveFormula.Miss ? flags != 0 : amount < 0 || amount > MoveFormula.MaxDamage)) return false;
                hits[i] = new MoveStrike(amount, (flags & 1) != 0, (flags & 2) != 0);
            }
            strikes = hits;
            return true;
        }

        /// <summary>
        /// 4.29.52：房主在收到双方出招提案后发送唯一的最终动作。
        /// 负载按房主左侧 / 客户端右侧编码，客户端不再自行重做合法性判断。
        /// </summary>
        public static bool SendRoundCommit(int round, Mortal.Combat.CombatActionType hostAction,
            Mortal.Combat.CombatActionType clientAction, int seed,
            int hpHost, int hpClient, int stHost, int stClient, string hostMove = "", string clientMove = "",
            MoveStrike[] hostOutcome = null, MoveStrike[] clientOutcome = null)
        {
            if (!IsHost || Link == null) return false;
            var w = new NetWriter();
            w.I32(_startRequestId);
            w.I32(round);
            w.U16((ushort)hostAction);
            w.U16((ushort)clientAction);
            w.I32(seed);
            w.I32(hpHost); w.I32(hpClient); w.I32(stHost); w.I32(stClient);
            if (NetBattle.ChainOn) w.I32(NetBattle.ChainRound);
            if (!string.IsNullOrEmpty(hostMove) || !string.IsNullOrEmpty(clientMove))
            {
                w.Str(hostMove);
                w.Str(clientMove);
                WriteStrikes(w, hostOutcome);
                WriteStrikes(w, clientOutcome);
            }
            if (!Link.Send(NetProto.MsgRoundCommit, w))
            {
                Plugin.Log.LogWarning("[net] round commit send failed round=" + round);
                return false;
            }
            return true;
        }

        /// <summary>房主在回合末全部效果完成后发送权威状态。</summary>
        public static bool SendRoundState(int round, int hpHost, int hpClient, int stHost, int stClient)
        {
            if (!IsHost || Link == null) return false;
            var w = new NetWriter();
            w.I32(_startRequestId);
            w.I32(round);
            w.I32(hpHost); w.I32(hpClient); w.I32(stHost); w.I32(stClient);
            if (NetBattle.ChainOn) w.I32(NetBattle.ChainRound);
            if (!Link.Send(NetProto.MsgRoundState, w))
            {
                Plugin.Log.LogWarning("[net] round state send failed round=" + round);
                return false;
            }
            return true;
        }

        public static void SendEnd(bool hostWon)
        {
            if (Link == null) return;
            var w = new NetWriter();
            w.Bool(hostWon);
            w.I32(_startRequestId);
            var m = Mortal.Combat.CombatManager.Instance;
            try
            {
                var left = m != null && m.PlayerAction != null && m.PlayerAction.Stat != null
                    ? m.PlayerAction.Stat.Data : null;
                var right = m != null && m.EnemyAction != null && m.EnemyAction.Stat != null
                    ? m.EnemyAction.Stat.Data : null;
                if (left != null && right != null)
                {
                    w.I32(left.CurrentHealth);
                    w.I32(right.CurrentHealth);
                    w.I32(left.CurrentStamina);
                    w.I32(right.CurrentStamina);
                }
            }
            catch { }
            Link.Send(NetProto.MsgEnd, w);
        }

        public static void SendBye()
        {
            if (Link == null) return;
            Link.Send(NetProto.MsgBye, Array.Empty<byte>());
        }
    }
}
