using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 联机对局：一方（房主）当权威，每回合把双方的出招与血量发出去；
    /// 客端照房主的数值演，自己的出招也发给房主，让两边的回合推进一致。
    /// 战斗本身还是原版那一套，这里只在「出招」与「血量」两个点上接管。
    /// </summary>
    internal static partial class NetBattle
    {
        public static bool Active;            // 联机对局进行中（从开战到结算）
        public static bool HostEnded;         // 房主那边已经打完
        public static bool HostWon;           // 房主视角是否左（房主自己）赢

        // 4.26.4：这一局的结果（房主口径）。Reset() 不清，开新一局时才清 ——
        // 客端要靠它在「本机先打完、房主的结算包晚到」时认账：EndBattleToLobby 会调 Reset()，
        // 要是把结果也清掉，客端就永远等不到房主的结论了。
        public static bool SettleReady;
        public static bool SettleLeftWon;

        public static bool HasForcedEnemy;
        public static CombatActionType ForcedEnemy = CombatActionType.無動作;
        public static int ForcedRound = -1;

        // 4.29.47：一回合整场结算共用的确定性随机流。
        // 4.29.48：种子由双方共享的整场种子+回合派生；在 StartRound 入口就启用（覆盖开场效果），
        // 出招交换结束后再用同一回合种子重置一次，保证正式结算从固定起点开始。
        private static readonly CombatRngCore _combatRng = new CombatRngCore();
        private static int _combatRngRound = -1;
        private static CombatActionController _forcedCacheCtl;
        private static int _forcedCacheRound = -1;
        private static CombatActionType? _forcedCacheValue;
        public static bool SharedRandomReady
        {
            get
            {
                if (!Active || !NetSession.InBattle || _combatRngRound < 0) return false;
                try
                {
                    var m = CombatManager.Instance;
                    return m != null && m.CurrentRounds == _combatRngRound;
                }
                catch { return false; }
            }
        }

        // ===== 对局模式（4.27.1 起固定双方手操，房主在联机面板里没得选）=====
        // 自动出招是两边各自跑 AI，只能靠补丁硬对齐血量和气力，联机下很容易错位，
        // 而且一边掉帧就会越走越远，所以整档取消。常量与协议字段保留，只为跟老版本握手时说得通：
        // 老版本发来的 0（双方自动）一律按双方手操处理。
        public const int ModeAuto = 0;          // 旧版本的「双方自动」，现在不接受
        public const int ModeBothManual = 1;    // 双方手操（两边都点完才结算）
        public static int Mode = ModeBothManual;

        // 手操：轮到自己出招时，界面下方弹出按钮条，点完写到这里
        public static bool WaitingPick;
        public static int WaitingRound = -1;
        // 4.26.7：界面不再给「建议出招」，但这里仍要知道「这一回合选过没有 / 选的是哪招」
        public static bool HasLocalPick { get { return _pickReady; } }
        // 4.27.1：本方「还能不能动」是我们自己在探测；探测期间别让补丁把结果顶成 true
        public static bool Probing;
        public static CombatActionType PendingPick { get { return _pick; } }
        // 这一回合本方最后选的那一招（发出去之后还要显示「已选 X，等对方出招…」）
        internal static string LastPickName { get; private set; } = "";
        public static CombatActionType LastPick = CombatActionType.無動作;
        private static string _pickedMove = "", _proposalMove = "";
        internal static MoveStrike[] HostOutcome { get; private set; } = Array.Empty<MoveStrike>();
        internal static MoveStrike[] ClientOutcome { get; private set; } = Array.Empty<MoveStrike>();
        private static string _hostMove = "", _clientMove = "";
        internal static bool GetCommittedMoves(int round, out string host, out string client)
        {
            host = _hostMove;
            client = _clientMove;
            return RoundCommitReady(round);
        }

        private static bool _pickReady;
        private static int _pickRound = -1;
        private static bool _submitOpen;
        private static CombatActionType _pick = CombatActionType.無動作;
        private static int _pickLogRound = -1;

        // 4.29.52：联机回合采用“先提交、后结算、再确认”的房主权威流程。
        // 收到对方提案不等于可以直接把它交给原版战斗。房主先裁定一份 canonical commit，
        // 客户端只执行这份 commit，从源头消除指令被本机二次改写的问题。
        private static int _localProposalRound = -1;
        private static CombatActionType _localProposalAction = CombatActionType.無動作;
        private static bool _localProposalReady;
        private static int _commitRound = -1;
        private static CombatActionType _commitHostAction = CombatActionType.無動作;
        private static CombatActionType _commitClientAction = CombatActionType.無動作;
        private static int _commitSeed;
        private static int _commitHpHost = -1, _commitHpClient = -1;
        private static int _commitStHost = -1, _commitStClient = -1;
        private static bool _commitReady;

        // 4.29.52：房主结算完成后发送的权威状态。客户端必须在进入下一回合前收到，
        // 不能再用本机上一回合的伤害结果继续演算。
        // 连续空过回合时，房主可能在一次 Tick 内送来多份结算。按回合依次消费。
        private struct RoundState { internal int HostHp, ClientHp, HostSt, ClientSt; }
        private static readonly Dictionary<int, RoundState> PendingStates = new Dictionary<int, RoundState>();
        private static int _stateRound = -1;
        private static int _lastStateSentRound = -1;
        private static CombatManager _roundManager;

        // 正在等对面出招（手操时对面可能在思考）
        public static bool WaitingPeer;
        public static int WaitingPeerRound = -1;
        // 4.29.5：这一次点招的自动跳过时刻 —— 招式条据此显示「还剩 N 秒」，别让两边互相干等
        internal const float PickTimeout = 90f;
        internal const float PeerTimeout = PickTimeout + 30f;
        public static float PickAutoAt = -1f;
        public static int PickSecondsLeft
        {
            get
            {
                if (PickAutoAt < 0f) return -1;
                float s = PickAutoAt - Time.realtimeSinceStartup;
                return s <= 0f ? 0 : Mathf.CeilToInt(s);
            }
        }

        public static string ModeName(int mode)
        {
            return mode == ModeBothManual ? "双方手操" : "双方自动";
        }

        /// <summary>本方这一局要不要手操。</summary>
        public static bool LocalManualSide
        {
            get
            {
                if (Mode == ModeBothManual) return true;
                return false;
            }
        }

        /// <summary>对面这一局要不要手操（决定等他多久）。</summary>
        public static bool PeerManualSide
        {
            get
            {
                if (Mode == ModeBothManual) return true;
                return false;
            }
        }

        /// <summary>点招（游戏原版下方的出招按钮）：把选择交给 Exchange。</summary>
        public static void LocalPick(CombatActionType act, string move = "")
        {
            if (!Active || !LocalManualSide) return;
            if (WaitingPeer) return;   // 4.27.2：已经在等对面出招，这一下不属于本回合，别记成下一招
            if (_pickReady) return;   // 这一回合已经选过：后面再点不算，免得盖掉已经发出去的招
            if (ArenaRuntime.IsActionBanned(act))
            {
                var manager = CombatManager.Instance;
                if (manager == null || !ForcedAction(manager.PlayerAction).HasValue)
                {
                    NetSession.Status = "本轮禁用「" + ActionLabel(act) + "」，请重新选招";
                    NetChat.Notify(NetSession.Status);
                    return;
                }
            }
            var panel = CombatManager.Instance;
            if (panel != null && RoundCommitReady(panel.CurrentRounds)) return;
            if (panel != null && _inputRound == panel.CurrentRounds && string.IsNullOrEmpty(move))
            {
                if (IsUltimate(act)) act = panel.PlayerAction.GetCurrentUltimateLevel();
                if (!NativeSelectable(panel.PlayerAction, act, panel.CurrentRounds))
                {
                    _retryNotice = "「" + ActionLabel(act) + "」当前不可用，请重新选择";
                    NetSession.Status = _retryNotice;
                    return;
                }
            }
            _pickedMove = move ?? "";
            LastPickName = panel == null ? "" : ArenaRuntime.PrimaryCommand(panel.PlayerAction, act, panel.CurrentRounds, _pickedMove)?.Name ?? "";
            _pick = act;
            LastPick = act;
            _pickReady = true;
            _pickRound = (WaitingPick && WaitingRound > 0) ? WaitingRound : CurrentRoundOr(-1);
            // 原版按钮会连点好几下（面板还没收起来），日志只记这一回合的第一下
            if (_pickLogRound != _pickRound)
            {
                _pickLogRound = _pickRound;
                Plugin.Log.LogInfo("[net] local pick round " + _pickRound + " -> " + act);
            }
        }

        private static int CurrentRoundOr(int fallback)
        {
            try
            {
                var cm = _roundManager ?? CombatManager.Instance;
                return cm != null ? cm.CurrentRounds : fallback;
            }
            catch { return fallback; }
        }

        /// <summary>4.29.12：AutoPick 正要把已经和对面换过的招提交上去 —— 这条路径别再二次改写，
        /// 否则本机打出去的招和发给对面的对不上。Patches 里的提交前校验会先看这个。</summary>
        public static bool SubmitPending
        {
            get { return _submitOpen; }
        }

        /// <summary>AutoPick 提交本方已定好的招之前调一次，让拦截放行这一下。</summary>
        internal static void DisarmSubmit() => _submitOpen = false;

        public static void ArmSubmit()
        {
            _submitOpen = true;
        }

        /// <summary>
        /// 游戏原版下方的出招按钮最后都会调 CombatManager.Action。联机手操时在这里拦下来：
        /// 先记成本方的选择，交给 Exchange 和对面换招，再由 AutoPick 统一提交。
        /// 返回 true 表示放行原版 Action。
        /// </summary>
        /// <summary>按钮与状态栏里用的简体名字（游戏内部枚举名是繁体）。</summary>
        public static string ActionLabel(CombatActionType act)
        {
            // 用字符串比对（不直接引用枚举成员），测试工程里的精简枚举也能编过
            string s = act.ToString();
            if (act == CombatActionType.無動作) return "闲置";
            if (s == "嘴砲") return "嘴攻";
            if (s == "備揍") return "背揍";
            if (s.StartsWith("絕招")) return "绝招";
            return s;
        }

        public static bool InterceptNativeAction(CombatActionType act)
        {
            if (_submitOpen)
            {
                _submitOpen = false;   // 这是 AutoPick 提交本方已经选好的招，照常走；先于其它判断，免得漏消费
                return true;
            }
            if (!Active || !NetSession.InBattle || !LocalManualSide) return true;
            // 4.27.2：等对面出招时（面板还没收起来）点原版按钮，这一下吞掉，别记成下一招；
            // 这一回合已经选过也吞掉。面板刚亮、Exchange 还没接手的那零点几秒允许先记下（以前点了没反应）。
            if (WaitingPeer || _pickReady) return false;
            LocalPick(act);
            if (!_pickReady) return false;   // 兜底：LocalPick 没接（已选过）也别放行
            NetSession.Status = "已选 " + ActionLabel(act) + "，等对方出招…";
            return false;
        }

        private static int _hostHpOwn = -1, _hostHpPeer = -1, _hostStOwn = -1, _hostStPeer = -1;
        private static int _hostHpRound = -1;

        public static void Reset()
        {
            Active = false;
            _opening = null;
            ResetFight();
            _hostHpRound = -1;
            ChainOn = false;
            ChainRound = 0;
            ChainOver = false;
        }

        private static void ResetFight()
        {
            _inputRound = -1;
            _forcedCacheRound = -1;
            _forcedCacheCtl = null;
            _attempt = 0;
            _retryPeer = false;
            _retryNotice = "";
            NetSession.ResetRoundSeed();
            StopResolutionRandom();
            SettleReady = SettleLeftWon = ChainHostWon = false;
            HostEnded = false;
            HostWon = false;
            HasForcedEnemy = false;
            ForcedRound = -1;
            Probing = false;

            WaitingPick = false;
            WaitingRound = -1;
            HostOutcome = ClientOutcome = Array.Empty<MoveStrike>();
            _pickedMove = _proposalMove = _hostMove = _clientMove = "";
            _pickReady = false;
            _pickRound = -1;
            _pickLogRound = -1;
            _submitOpen = false;
            _pick = CombatActionType.無動作;
            _localProposalRound = -1;
            _localProposalAction = CombatActionType.無動作;
            _localProposalReady = false;
            _commitRound = -1;
            _commitHostAction = CombatActionType.無動作;
            _commitClientAction = CombatActionType.無動作;
            _commitSeed = 0;
            _commitHpHost = _commitHpClient = -1;
            _commitStHost = _commitStClient = -1;
            _commitReady = false;
            _stateRound = -1;
            PendingStates.Clear();
            _lastStateSentRound = -1;
            _roundManager = null;
            WaitingPeer = false;
            WaitingPeerRound = -1;
            LastPick = CombatActionType.無動作;
            LastPickName = "";
            PickAutoAt = -1f;
            NextReady = false;
            NextOwnLine = NextPeerLine = "";
            NextOwnHp = NextOwnSt = NextPeerHp = NextPeerSt = -1;
        }

        /// <summary>本回合是否已经收到房主裁定的最终出招。</summary>
        public static bool RoundCommitReady(int round)
        {
            return _commitReady && _commitRound == round;
        }

        /// <summary>记录本机提案，供房主收到客户端提案后生成 canonical commit。</summary>
        private static void SetLocalProposal(int round, CombatActionType action)
        {
            _localProposalRound = round;
            _localProposalAction = action;
            _localProposalReady = true;
            _commitReady = false;
            _commitRound = -1;
        }

        /// <summary>
        /// 房主收到客户端提案后在本机状态上重新校验双方动作，并广播唯一可执行的 commit。
        /// 客户端不再自行调用 SanitizePick，也不再根据本机状态猜测房主最后采用了什么招。
        /// </summary>
        public static bool OnPeerProposal(int round, int action)
        {
            if (!NetSession.IsHost || !Active || !_localProposalReady || _localProposalRound != round)
                return false;
            var m = _roundManager ?? CombatManager.Instance;
            if (m == null || m.PlayerAction == null || m.EnemyAction == null) return false;
            try
            {
                var host = _localProposalAction;
                var client = (CombatActionType)SafeActionId(action);

                int seed;
                if (!NetSession.TryGetRoundSeed(round, out seed))
                    seed = CombatRngCore.DeriveRoundSeed(0, round);
                _commitHpHost = Hp(m.PlayerAction);
                _commitHpClient = Hp(m.EnemyAction);
                _commitStHost = St(m.PlayerAction);
                _commitStClient = St(m.EnemyAction);
                _hostMove = ArenaRuntime.SelectMove(m.PlayerAction, true, host, round, LocalManualSide, _proposalMove);
                _clientMove = ArenaRuntime.SelectMove(m.EnemyAction, false, client, round, PeerManualSide, NetSession.PeerMove);
                if (_hostMove.Length == 0)
                {
                    var checkedHost = SanitizePick(m.PlayerAction, host, "host commit round " + round);
                    if (LocalManualSide && _inputRound == round && ((checkedHost == CombatActionType.無動作 && host != checkedHost)
                        || !string.IsNullOrEmpty(_proposalMove)))
                    {
                        AbortSync("房主锁定后行动状态变化，请重新开局");
                        return false;
                    }
                    host = checkedHost;
                }
                if (_clientMove.Length == 0)
                {
                    var checkedPeer = SanitizePick(m.EnemyAction, client, "client commit round " + round);
                    // 锁定后若条件已变，不让误判的闲置进入最终指令。保留房主原招，让客人重新选。
                    if (PeerManualSide && _inputRound == round && ((checkedPeer == CombatActionType.無動作 && client != checkedPeer)
                        || !string.IsNullOrEmpty(NetSession.PeerMove)))
                    {
                        _retryPeer = ++_attempt <= 8 && PublishOpening(m, round);
                        if (!_retryPeer) AbortSync("无法同步重选指令，本局已停止");
                        return false;
                    }
                    client = checkedPeer;
                }
                HostOutcome = ArenaRuntime.MoveOutcome(m.PlayerAction, _hostMove, seed, true, client, _clientMove);
                ClientOutcome = ArenaRuntime.MoveOutcome(m.EnemyAction, _clientMove, seed, false, host, _hostMove);
                SetCommit(round, host, client, seed, _commitHpHost, _commitHpClient, _commitStHost, _commitStClient);
                if (!NetSession.SendRoundCommit(round, host, client, seed,
                    _commitHpHost, _commitHpClient, _commitStHost, _commitStClient, _hostMove, _clientMove, HostOutcome, ClientOutcome))
                {
                    AbortSync("联机最终指令发送失败，已停止本局");
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[net] canonical commit failed: " + e.Message);
                AbortSync("联机回合无法裁定双方指令，已停止本局");
                return false;
            }
        }

        private static void SetCommit(int round, CombatActionType host, CombatActionType client, int seed,
            int hpHost, int hpClient, int stHost, int stClient)
        {
            _commitRound = round;
            _commitHostAction = host;
            _commitClientAction = client;
            _commitSeed = seed;
            _commitHpHost = hpHost;
            _commitHpClient = hpClient;
            _commitStHost = stHost;
            _commitStClient = stClient;
            _commitReady = true;
        }

        /// <summary>收到房主裁定的双方动作。只接受当前回合和当前对局的 commit。</summary>
        public static bool OnRoundCommit(int round, int hostAction, int clientAction, int seed,
            int hpHost, int hpClient, int stHost, int stClient, string hostMove = "", string clientMove = "",
            MoveStrike[] hostOutcome = null, MoveStrike[] clientOutcome = null)
        {
            if (!NetSession.IsClient || !Active || !NetSession.InBattle) return false;
            int current = CurrentRoundOr(round);
            if (round != current || round < 0) return false;
            var host = (CombatActionType)SafeActionId(hostAction);
            var client = (CombatActionType)SafeActionId(clientAction);
            if (RoundCommitReady(round) || !ArenaRuntime.ValidOutcome(hostMove, hostOutcome, client, clientMove)
                || !ArenaRuntime.ValidOutcome(clientMove, clientOutcome, host, hostMove)
                || !ArenaRuntime.MatchesMove(false, hostMove, host)
                || !ArenaRuntime.MatchesMove(true, clientMove, client)) return false;
            HostOutcome = hostOutcome ?? Array.Empty<MoveStrike>();
            ClientOutcome = clientOutcome ?? Array.Empty<MoveStrike>();
            _hostMove = hostMove;
            _clientMove = clientMove;
            SetCommit(round, host, client, seed, ClampStat(hpHost), ClampStat(hpClient),
                ClampStat(stHost), ClampStat(stClient));
            NetSession.AcceptHostRoundSeed(round, seed);
            _hostHpRound = round;
            _hostHpOwn = _commitHpHost;
            _hostHpPeer = _commitHpClient;
            _hostStOwn = _commitStHost;
            _hostStPeer = _commitStClient;
            return true;
        }

        /// <summary>把 canonical commit 应用到当前原版回合。返回 false 表示不能安全结算。</summary>
        private static bool ApplyCommit(CombatManager m, CombatActionResult own, int round)
        {
            if (m == null || own == null || !RoundCommitReady(round) || m.CurrentRounds != round) return false;
            if (NetSession.IsHost)
            {
                own.Action = _commitHostAction;
                ForcedEnemy = _commitClientAction;
            }
            else
            {
                own.Action = _commitClientAction;
                ForcedEnemy = _commitHostAction;
            }
            ForcedRound = round;
            HasForcedEnemy = true;
            ApplyEnemyField(m, ForcedEnemy);
            if (NetSession.IsClient)
            {
                InjectHostHp(m, round);
                if (LastPick != own.Action) Plugin.Log.LogInfo("[net] final action=" + own.Action + " requested=" + LastPick);
            }
            BeginResolutionRandom(round);
            return true;
        }

        /// <summary>原版回合末效果全部完成后，在下一轮入口发送结算状态。</summary>
        public static void OnRoundResolved(int round)
        {
            if (!Active || !NetSession.InBattle || !NetSession.IsHost || round < 0) return;
            if (_lastStateSentRound == round) return;
            var m = _roundManager ?? CombatManager.Instance;
            if (m == null) return;
            int hpHost = Hp(m.PlayerAction), hpClient = Hp(m.EnemyAction);
            int stHost = St(m.PlayerAction), stClient = St(m.EnemyAction);
            if (hpHost < 0 || hpClient < 0 || stHost < 0 || stClient < 0)
            {
                AbortSync("回合结束时无法读取气血或气力");
                return;
            }
            _lastStateSentRound = round;
            if (!NetSession.SendRoundState(round, hpHost, hpClient, stHost, stClient))
            {
                AbortSync("联机结算状态发送失败，已停止本局");
                return;
            }
            Plugin.Log.LogInfo("[net] round state sent round=" + round + " hp=" + hpHost + "/" + hpClient);
        }

        /// <summary>客户端收到结算后的房主权威状态，等下一回合入口安全注入。</summary>
        public static void OnRoundState(int round, int hpHost, int hpClient, int stHost, int stClient)
        {
            if (!NetSession.IsClient || !Active || !NetSession.InBattle || round < 0) return;
            if (round <= _stateRound || PendingStates.ContainsKey(round)) return;
            if (PendingStates.Count >= 64) { AbortSync("待同步回合过多，请重新开局"); return; }
            PendingStates[round] = new RoundState {
                HostHp = ClampStat(hpHost), ClientHp = ClampStat(hpClient),
                HostSt = ClampStat(stHost), ClientSt = ClampStat(stClient)
            };
        }

        public static int CurrentRoundForSync() => CurrentRoundOr(0);

        public static void ApplyFinalAuthoritativeState(int hpHost, int hpClient, int stHost, int stClient)
        {
            PendingStates.Clear();
            ApplyRoundState(_roundManager ?? CombatManager.Instance, new RoundState {
                HostHp = ClampStat(hpHost), ClientHp = ClampStat(hpClient),
                HostSt = ClampStat(stHost), ClientSt = ClampStat(stClient)
            });
        }

        private static void ApplyRoundState(CombatManager m, RoundState state)
        {
            if (m == null) return;
            WriteHp(m.PlayerAction, state.ClientHp, state.ClientSt);
            WriteHp(m.EnemyAction, state.HostHp, state.HostSt);
        }

        /// <summary>
        /// StartRound 入口等待上一回合的权威状态。等待期间不让原版推进任何状态效果，
        /// 超时直接停止本局，绝不回退到“各打各的”而制造不可恢复的分歧。
        /// </summary>
        public static IEnumerator WaitForAuthoritativeState(CombatManager m, int nextRound)
        {
            if (!NetSession.IsClient || !Active || !NetSession.InBattle || nextRound <= 1) yield break;
            int expected = nextRound - 1;
            float deadline = Time.realtimeSinceStartup + SyncTimeout;
            while (Active && !HostEnded && NetSession.InBattle && !PendingStates.ContainsKey(expected)
                && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!Active || HostEnded || !NetSession.InBattle) yield break;
            if (!PendingStates.TryGetValue(expected, out var state))
            {
                AbortSync("联机回合状态同步超时，已停止本局，避免双方伤害继续分叉");
                yield break;
            }
            PendingStates.Remove(expected);
            _stateRound = expected;
            ApplyRoundState(m, state);
        }

        public static void AbortSync(string reason, bool notify = true)
        {
            if (!Active && !NetSession.InBattle) return;
            Plugin.Log.LogWarning("[net] sync stopped round=" + CurrentRoundForSync() + " reason=" + reason);
            if (notify) NetSession.SendSyncAbort();
            WaitingPick = WaitingPeer = _pickReady = _submitOpen = false;
            _inputRound = -1;
            Active = false;
            HostEnded = true;
            HasForcedEnemy = false;
            StopResolutionRandom();
            try { NetSession.AbortBattleSync(reason); } catch { }
        }

        // 切场时保留名单、场次与提前到达的首轮出招。旧场收尾时就清掉旧的收招记录。
        internal static void BeginNextFight()
        {
            ResetFight();
            Active = true;
        }

        private static void EndChainFight()
        {
            _opening = null;
            _inputRound = -1;
            _hostHpRound = -1;
            StopResolutionRandom();
            NetSession.HasPeerPick = false;
            NetSession.PeerPickRound = NetSession.PeerPickAction = -1;
            WaitingPick = WaitingPeer = _pickReady = false;
            HasForcedEnemy = false;
        }

        // ===== 4.28.1：联机连战 =====
        // 一局定胜负改成「排队上场」：两边各带一个名单，输的那一位移出、下一位顶上，
        // 赢的那位带着残血继续打；谁先没人谁输。名单各自在本机维护（左侧＝自己），
        // 房主当权威：每场打完由房主算下一场两边上谁、带多少血，再发给客端照做。
        public static bool ChainOn;                  // 这一场是连战
        public static int ChainRound;                // 第几场（1 起）
        public static readonly List<string> MyQueue = new List<string>();
        public static readonly List<string> PeerQueue = new List<string>();
        public static bool ChainOver;                // 这场连战打完了
        public static bool ChainHostWon;             // 这一场房主（左侧）赢
        public static bool NextReady;                // 下一场的配置已经算好 / 收到
        public static string NextOwnLine = "";
        public static int NextOwnHp = -1, NextOwnSt = -1;
        public static string NextPeerLine = "";
        public static int NextPeerHp = -1, NextPeerSt = -1;

        /// <summary>本方这侧的连战名单（换行分隔的配置行；没开连战就是空串）。</summary>
        public static string QueueText()
        {
            var sb = new System.Text.StringBuilder();
            if (!ArenaRuntime.ChainMode) return "";
            var q = ArenaRuntime.ChainLeft;
            for (int i = 0; i < q.Count; i++)
            {
                if (q[i] == null) continue;
                string line = ArenaData.BuildToLine(q[i]);
                if (string.IsNullOrEmpty(line)) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(line);
            }
            return sb.ToString();
        }

        /// <summary>
        /// 4.29.2：这一回合人物被游戏限定了出招（愤怒 / 疯狂只准某一招，或者整回合 CanAction 关掉）时，
        /// 返回唯一允许的动作；没被限定返回 null。联机提交前拿它兜底，免得手操点出别的招。
        /// </summary>
        public static CombatActionType? ForcedAction(CombatActionController ctl)
        {
            if (ctl == null) return null;
            try
            {
                int round = CurrentRoundOr(-1);
                // 4.29.47：AutoAction 内含随机；一回合只能解析一次，否则 UI 每次重绘、
                // 提交前校验、敌招补丁会分别抽到不同结果。
                if (round >= 0 && _forcedCacheRound == round && ReferenceEquals(_forcedCacheCtl, ctl))
                    return _forcedCacheValue;
                if (!ctl.IsAutoAction()) return null;
                var r = ctl.AutoAction();
                CombatActionType? answer = r != null ? (CombatActionType?)r.Action : CombatActionType.無動作;
                if (round >= 0)
                {
                    _forcedCacheCtl = ctl;
                    _forcedCacheRound = round;
                    _forcedCacheValue = answer;
                }
                return answer;
            }
            catch { return null; }
        }

        /// <summary>
        /// 4.29.48：新一轮 StartRound 入口调用。回合号已经递增，但原版这里就开始跑
        /// CombatEventBeforeAction / ApplyEffectBeforeAction 等可能消耗随机的开场效果，
        /// 不能等出招收包才启用共享流。
        /// </summary>
        public static void BeginRoundRandom(int round)
        {
            _combatRngRound = -1;
            int seed;
            if (!Active || !NetSession.InBattle || round < 0 || !NetSession.TryGetRoundSeed(round, out seed)) return;
            _combatRng.Seed(seed, round);
            _combatRngRound = round;
            Plugin.Log.LogInfo("[net] shared battle rng begin round=" + round + " phase=start");
        }

        /// <summary>
        /// 4.29.47：开始本回合的确定性结算。若共享种子尚未到齐则保持关闭，
        /// 让原版随机兜底（同时日志明确标出不同步风险）。
        /// </summary>
        public static void BeginResolutionRandom(int round)
        {
            _combatRngRound = -1;
            int seed;
            if (!Active || !NetSession.InBattle || !NetSession.TryGetRoundSeed(round, out seed)) return;
            _combatRng.Seed(seed, round);
            _combatRngRound = round;
            Plugin.Log.LogInfo("[net] shared battle rng begin round=" + round + " phase=resolution");
        }

        public static void StopResolutionRandom()
        {
            _combatRngRound = -1;
            _forcedCacheCtl = null;
            _forcedCacheRound = -1;
            _forcedCacheValue = null;
        }

        // 原版 UnityEngine.Random 的同签名替身；仅在联机结算窗口内切到共享流。
        public static float SharedValue()
        {
            if (!SharedRandomReady) return UnityEngine.Random.value;
            return _combatRng.NextValue();
        }

        public static float SharedRange(float minInclusive, float maxInclusive)
        {
            if (!SharedRandomReady) return UnityEngine.Random.Range(minInclusive, maxInclusive);
            return _combatRng.NextRange(minInclusive, maxInclusive);
        }

        public static int SharedRange(int minInclusive, int maxExclusive)
        {
            if (!SharedRandomReady) return UnityEngine.Random.Range(minInclusive, maxExclusive);
            return _combatRng.NextRange(minInclusive, maxExclusive);
        }

        /// <summary>供 DiceUtils 补丁按 1..sides 抽单颗骰。</summary>
        public static int SharedDie(int sides)
        {
            if (!SharedRandomReady) return UnityEngine.Random.Range(1, sides + 1);
            return _combatRng.NextDie(sides);
        }

        public static int SharedRngCalls { get { return _combatRng.Calls; } }

        /// <summary>4.29.10：这一回合到底能不能出招 —— 直接问原版的 CanUseAnyAction()，
        /// 探的时候把 Probing 打开，绕开我们自己的「联机手操把面板全点亮」补丁。
        /// 这样不管「扰乱」这类状态在原版里是关 CanAction、加 BlockXxx 还是别的机制，都能拦住。</summary>
        public static bool GameCanAct(CombatActionController ctl)
        {
            if (ctl == null) return false;
            bool prev = Probing;
            try
            {
                Probing = true;
                return ctl.CanUseAnyAction();
            }
            catch { return ArenaRuntime.CanAct(ctl); }
            finally { Probing = prev; }
        }

        /// <summary>
        /// 4.29.3：把玩家点出来的招按游戏规则核一遍 —— 被限定出招就换成唯一那一招，
        /// 这一回合根本用不了（扰乱 / 虛脫 / 被禁用 / 被抑制）就换成「闲置」。
        /// 招式条和原版面板最后都要经过这一关，免得两边按不同动作结算。
        /// </summary>
        public static CombatActionType SanitizePick(CombatActionController ctl, CombatActionType act, string tag)
        {
            if (ctl == null) return act;
            try
            {
                // 4.29.10：原版说这回合「一招都用不了」（扰乱 / 虛脫）就只准闲置，不管它走的是哪条机制
                if (!GameCanAct(ctl))
                {
                    Plugin.Log.LogWarning("[net] " + tag + " 这一回合不能出招（扰乱 / 虛脫 之类），把 " + act + " 换成「闲置」");
                    return CombatActionType.無動作;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] can-act probe: " + e.Message); }
            try
            {
                var forced = ForcedAction(ctl);
                if (forced.HasValue)
                {
                    if (forced.Value != act)
                        Plugin.Log.LogWarning("[net] " + tag + " 人物被限定出招，把 " + act + " 换成 " + forced.Value);
                    return forced.Value;
                }
                if (act == CombatActionType.無動作) return act;
                // 绝招是一个按钮，等级取决于出招前气力。不同视角的等级差异不代表按了闲置。
                if (IsUltimate(act)) act = ctl.GetCurrentUltimateLevel();
                if (!ArenaRuntime.ActionUsable(ctl, act))
                {
                    Plugin.Log.LogWarning("[net] " + tag + " " + act + " 这一回合用不了（无法行动 / 被禁用 / 被抑制），按「闲置」跳过");
                    return CombatActionType.無動作;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] sanitize pick: " + e.Message); }
            return act;
        }

        /// <summary>4.29.5：把对面发来的动作号折成合法枚举；不认识的一律当「闲置」，别让坏包把战斗打崩。</summary>
        public static int SafeActionId(int act)
        {
            try
            {
                if (!Enum.IsDefined(typeof(CombatActionType), act)) return (int)CombatActionType.無動作;
                return act;
            }
            catch { return 0; }
        }

        /// <summary>
        /// 4.29.46：联机双方共享的每回合动作失败判定值，稳定落在 [0,1)。
        /// 只依赖房主发来的种子、回合号和逻辑角色（房主/客端），不读取本机 Random 状态。
        /// </summary>
        public static float ActionRoll(int seed, int round, bool hostActor)
        {
            uint x = unchecked((uint)seed);
            x ^= unchecked((uint)round * 0x9E3779B9u);
            x ^= hostActor ? 0xA5A5A5A5u : 0x5A5A5A5Au;
            x += 0x9E3779B9u;
            x = unchecked((x ^ (x >> 16)) * 0x85EBCA6Bu);
            x = unchecked((x ^ (x >> 13)) * 0xC2B2AE35u);
            x ^= x >> 16;
            return (x >> 8) * (1f / 16777216f);
        }

        /// <summary>
        /// 4.29.46：自制技能规则的概率抽取。只依赖开战时双方共享的种子与调用序号，
        /// 两边按相同的事件/技能/规则顺序抽取，就不会一边触发、一边没触发。
        /// </summary>
        public static int RuleRoll(int seed, int serial, int sides)
        {
            if (sides <= 1) return 0;
            uint x = unchecked((uint)seed);
            x ^= unchecked((uint)serial * 0x9E3779B1u);
            x += 0x7F4A7C15u;
            x = unchecked((x ^ (x >> 15)) * 0x2C1B3C6Du);
            x = unchecked((x ^ (x >> 12)) * 0x297A2D39u);
            x ^= x >> 15;
            return (int)(x % (uint)sides);
        }

        /// <summary>4.29.5：血量 / 气力这类数值只接受 0..999999，负数和天文数字都夹回去。</summary>
        public static int ClampStat(int v) { if (v < 0) return 0; return v > 999999 ? 999999 : v; }

        /// <summary>4.29.5：对面发来的配置行最长 4KB。</summary>
        public static string SafeBuildLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= 4096 ? s : s.Substring(0, 4096);
        }

        /// <summary>
        /// 4.29.7：把对面的角色原样抄到自己这边（连战模式则是整份名单一起抄），
        /// 用来打「双方同一个角色」的镜像对局。只在对局外的候场里可用。
        /// </summary>
        public static bool MirrorPeerTeam(out string msg)
        {
            msg = "";
            if (!NetSession.Live) { msg = "还没连上对面"; return false; }
            if (NetSession.InBattle || Active || ArenaRuntime.Fighting)
            {
                msg = "这一局已经开打了，回候场再镜像";
                return false;
            }
            // 连战：对面报来的整份名单抄进自己的左队
            if (ArenaRuntime.ChainMode && PeerQueue.Count > 0)
            {
                var list = new List<FighterBuild>();
                foreach (var line in PeerQueue)
                {
                    var b = ArenaData.BuildFromLine(line);
                    if (b != null) list.Add(b);
                }
                if (list.Count == 0) { msg = "对面的名单读不出来（版本可能不同）"; return false; }
                ArenaRuntime.ChainLeft.Clear();
                ArenaRuntime.ChainLeft.AddRange(list);
                ArenaRuntime.LeftBuild = list[0];
                MyQueue.Clear();
                MyQueue.AddRange(PeerQueue);          // 直接抄原始行，省一次往返序列化
                ArenaRuntime.OnChainQueueChanged();
                msg = "已镜像对面的名单：" + list.Count + " 人（技能、武学、装备、词条都一样）";
                return true;
            }
            // 单场：深拷贝对面这一位
            var peerBuild = NetSession.PeerBuild;
            if (peerBuild == null && !string.IsNullOrEmpty(NetSession.PeerFighter))
                peerBuild = ArenaData.BuildFromLine(NetSession.PeerFighter);   // 4.29.10：PeerBuild 还没同步时用原始行兜底
            if (peerBuild == null) { msg = "对面还没报角色"; return false; }
            string encoded = ArenaData.BuildToLine(peerBuild);
            var copy = ArenaData.BuildFromLine(encoded);
            if (copy == null) { msg = "对面的配置读不出来（版本可能不同）"; return false; }
            ArenaRuntime.LeftBuild = copy;
            try { ArenaOverlay.MarkPreviewDirty(); } catch { }
            msg = "已镜像对面：" + ArenaRuntime.NameOfBuild(copy) + "（技能、武学、装备、词条都一样）";
            return true;
        }

        public static void SetMyQueue(string text)
        {
            MyQueue.Clear();
            MyQueue.AddRange(SplitQueue(text));
        }

        private static List<string> SplitQueue(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (var s in text.Split('\n'))
            {
                string t = s.Trim();
                if (t.Length > 0) list.Add(t);
            }
            return list;
        }

        /// <summary>对面报来的名单：收下来，顺便摆到右侧（联机时那侧只读）。</summary>
        public static void SetPeerQueue(string text)
        {
            PeerQueue.Clear();
            PeerQueue.AddRange(SplitQueue(text));
            MirrorPeerQueue();
        }

        /// <summary>把对面的名单摆到右侧队列，候场时能看到下一场打谁。</summary>
        public static void MirrorPeerQueue()
        {
            try
            {
                if (!NetSession.Live || !ArenaRuntime.ChainMode) return;
                if (ArenaRuntime.ChainRight == null) return;
                ArenaRuntime.ChainRight.Clear();
                foreach (var line in PeerQueue)
                {
                    var b = ArenaData.BuildFromLine(line);
                    if (b != null) ArenaRuntime.ChainRight.Add(b);
                }
                ArenaRuntime.OnChainQueueChanged();
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] mirror peer queue: " + e.Message); }
        }

        /// <summary>客端收到房主的「这一场是连战」。</summary>
        public static void OnChainStart(bool on, string hostQueue)
        {
            ChainOn = on;
            ChainRound = 1;
            ChainOver = false;
            NextReady = false;
            NextOwnLine = NextPeerLine = "";
            NextOwnHp = NextOwnSt = NextPeerHp = NextPeerSt = -1;
            SetMyQueue(QueueText());
            SetPeerQueue(hostQueue ?? "");
            Plugin.Log.LogInfo("[net] chain start on=" + on + " mine=" + MyQueue.Count + " peer=" + PeerQueue.Count);
        }

        /// <summary>客端收到房主算好的下一场：两边上谁、各带多少残血。</summary>
        public static void OnChainNext(bool hostWon, bool over, string hostLine, int hostHp, int hostSt,
            string peerLine, int peerHp, int peerSt)
        {
            if (!Active || HostEnded) return;
            EndChainFight();
            CloseRoundInput();
            HostEnded = true;
            HostWon = hostWon;
            SettleReady = true;
            SettleLeftWon = hostWon;
            ChainHostWon = hostWon;
            ChainOver = over;
            NextReady = !over;
            NextOwnLine = peerLine ?? "";      // 房主发来的 peerLine 就是客端自己这边
            NextOwnHp = peerHp;
            NextOwnSt = peerSt;
            NextPeerLine = hostLine ?? "";
            NextPeerHp = hostHp;
            NextPeerSt = hostSt;
            // 名单也跟着往前走：输的那一侧移出队首
            if (hostWon) { if (MyQueue.Count > 0) MyQueue.RemoveAt(0); }
            else { if (PeerQueue.Count > 0) PeerQueue.RemoveAt(0); }
            ChainRound++;
            if (over)
            {
                Active = false;
                NetSession.BeginResult(); // 同一批收到对方的投票也能保留
            }
            NetRecord.Record(!hostWon, NetSession.PeerName, NetSession.MyName);
            // 客端死亡判定受联机补丁拦截，限时判胜时也可能双方都还活着。
            // 收到房主结果即触发与单场相同的结算流程，OnGameOver 会挡住重复调用。
            try
            {
                if (ArenaOverlay.Instance != null)
                    ArenaOverlay.Instance.StartCoroutine(ArenaRuntime.OnGameOver(!hostWon));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] chain settle: " + e.Message); }
            Plugin.Log.LogInfo("[net] chain next from host hostWon=" + hostWon + " over=" + over
                + " mine=" + MyQueue.Count + " peer=" + PeerQueue.Count);
        }

        // ===== 摆阵 =====

        /// <summary>房主点「开战」：把客端的配置摆到右侧，然后走 MOD 原来的开战流程。</summary>
        public static bool HostBegin()
        {
            if (ArenaRuntime.TournamentActive || ArenaRuntime.ChainActive)
            {
                NetSession.Status = "联机对战前请先退出锦标赛/连战";
                return false;
            }
            // 4.28.1：连战要两边都有名单才开打 —— 缺一边就明说，别静默退化成单场
            ChainOn = false;
            ChainOver = false;
            NextReady = false;
            ChainRound = 1;
            if (ArenaRuntime.ChainMode)
            {
                SetMyQueue(QueueText());
                if (MyQueue.Count == 0) { NetSession.Status = "连战：先给自己这侧加人"; return false; }
                if (PeerQueue.Count == 0) { NetSession.Status = "连战：对方的名单还没到（对方也要开「连战」并加上人）"; return false; }
                ChainOn = true;
            }
            var me = ArenaRuntime.LeftBuild;
            if (ChainOn)
            {
                var first = ArenaData.BuildFromLine(MyQueue[0]);
                if (first != null) me = first;   // 连战第一场：名单上的第一位，不是界面正在看的那位
            }
            var peer = ArenaData.BuildFromLine(NetSession.PeerFighter);
            if (ChainOn)
            {
                var pf = ArenaData.BuildFromLine(PeerQueue[0]);
                if (pf != null) peer = pf;
            }
            if (me == null) { NetSession.Status = "先选一个人物再开战"; return false; }
            if (peer == null) { NetSession.Status = "对方的角色配置读不出来（版本可能不同）"; return false; }
            ArenaRuntime.LeftBuild = me;
            ArenaRuntime.RightBuild = peer;
            ArenaRuntime.SetManual(false);   // 联机的手操由 MOD 自己的招式条接管，别开原版那种自动出招
            Mode = ModeBothManual;           // 4.27.1：自动出招已取消，联机只打手操
            if (ChainOn) NetSession.SendChainStart(QueueText());   // 先告诉客端「这一场是连战」
            if (!NetSession.HostBegin())
            {
                // 4.29.51：连战标记必须在发链包前就可回滚，不能把客端留在 ChainOn=true。
                if (ChainOn)
                {
                    ChainOn = false;
                    ChainRound = 0;
                    NetSession.SendChainMode(false);
                }
                return false;
            }
            // 超时中止后也可能直接从候场重开，清除上一局的结束标记、快照和已选指令。
            ResetFight();
            Active = true;
            NetSession.State = NetState.InBattle;
            NetSession.AutoRematch = false;   // 4.29.11：真的开打了，自动再战的任务到此结束
            NetSession.Status = ChainOn ? ("连战第 1 场（我 " + MyQueue.Count + " 人 / 对面 " + PeerQueue.Count + " 人）") : "对局开始（双方手操）";
            Plugin.Log.LogInfo("[net] host begins: L=" + (me.CharId ?? "?") + " R=" + (peer.CharId ?? "?")
                + " chain=" + ChainOn + " myQ=" + MyQueue.Count + " peerQ=" + PeerQueue.Count);
            ArenaRuntime.RequestStart();
            return true;
        }

        /// <summary>客端收到房主的「开战」：左＝自己，右＝房主。</summary>
        public static void OnStartReceived(string hostLine) { OnStartReceived(hostLine, Mode); }

        /// <summary>客端收到房主的「开战」，并照房主选的对战模式定下这一局谁手操。</summary>
        public static void OnStartReceived(string hostLine, int mode)
        {
            Mode = ModeBothManual;   // 4.27.1：自动出招已取消；老版本发来的 0（双方自动）也按双方手操打
            var foe = ArenaData.BuildFromLine(hostLine);
            var me = ArenaRuntime.LeftBuild;
            if (foe == null) { NetSession.Status = "房主的角色配置读不出来"; return; }
            if (me == null) { NetSession.Status = "你还没选人物，等下一局"; return; }
            if (ChainOn)
            {
                // 4.28.1：连战第一场，自己这边上名单的第一位
                SetMyQueue(QueueText());
                if (MyQueue.Count > 0)
                {
                    var first = ArenaData.BuildFromLine(MyQueue[0]);
                    if (first != null) me = first;
                }
            }
            ArenaRuntime.LeftBuild = me;
            ArenaRuntime.RightBuild = foe;
            ArenaRuntime.SetManual(false);
            // 超时中止后也可能直接从候场重开，清除上一局的结束标记、快照和已选指令。
            ResetFight();
            Active = true;
            NetSession.State = NetState.InBattle;
            NetSession.AutoRematch = false;   // 4.29.11：真的开打了，自动再战的任务到此结束
            NetSession.Status = "对局开始（" + ModeName(Mode) + "）";
            Plugin.Log.LogInfo("[net] client starts: L=" + (me.CharId ?? "?") + " R=" + (foe.CharId ?? "?") + " mode=" + ModeName(Mode));
            if (ArenaOverlay.NetPanelOpen) ArenaOverlay.CloseNetPanel();
            ArenaRuntime.RequestStart();
        }

        // ===== 每回合 =====

        /// <summary>模组自动出招算完之后调用：把出招发给对面、等对面的出招。</summary>
        public static IEnumerator Exchange(CombatManager m, CombatActionResult own)
        {
            if (!Active || HostEnded || m == null || own == null) yield break;
            _roundManager = m;
            StopResolutionRandom();   // 选招/等待 UI 不得消费本回合战斗随机流
            int round = m.CurrentRounds;

        chooseAgain:
            _proposalMove = "";
            // 手操模式：等本方选手点游戏原版下方的出招按钮（拦截在 CombatManager.Action 上）
            if (LocalManualSide)
            {
                WaitingPick = true;
                WaitingRound = round;
                _submitOpen = false;
                LastPick = CombatActionType.無動作;   // 新的一回合，重新选
                if (!_pickReady) LastPickName = "";
                if (_pickRound > 0 && _pickRound != round) _pickReady = false;   // 上一回合残留的点击作废
                NetSession.Status = "第 " + round + " 回合：轮到你出招（点游戏下方的按钮）";
                float pickLimit = Time.realtimeSinceStartup + 300f;
                float autoGo = Time.realtimeSinceStartup + PickTimeout;   // 面板亮着一直不点：一分半后自动走
                PickAutoAt = autoGo;                              // 4.29.5：招式条上显示这条倒计时
                float noActSince = -1f;
                float probeAt = 0f;
                bool cantAct = false;
                while (!_pickReady && Active && !HostEnded && ArenaRuntime.Fighting && Time.realtimeSinceStartup < pickLimit)
                {
                    if (!NetSession.InBattle) break;   // 对面掉线 / 关房：别再干等
                    if (m.CurrentRounds != round) break;   // 4.26.9：回合已经往前走了，别再等这一回合的点击
                    if (Time.realtimeSinceStartup >= probeAt)
                    {
                        probeAt = Time.realtimeSinceStartup + 0.2f;   // 每 0.2 秒探一次，不每帧反射
                        bool canAny = true;
                        Probing = true;   // 4.27.1：这一下是在探「本方还能不能动」，别被 CanUseAnyAction 补丁顶成 true
                        try { canAny = m.PlayerAction != null && m.PlayerAction.CanUseAnyAction(); }
                        catch { }
                        finally { Probing = false; }
                        if (!canAny && ArenaRuntime.LearnedMoves(true).Any(d => ArenaRuntime.MoveReady(m.PlayerAction, d, round))) canAny = true;
                        if (!canAny)
                        {
                            // 这一回合本方「无法行动」：出招按钮全灰、玩家根本点不出招。
                            // 以前这里死等 5 分钟、对面也在等 5 分钟，看着就是比赛卡死。
                            if (noActSince < 0f) noActSince = Time.realtimeSinceStartup;
                            else if (Time.realtimeSinceStartup - noActSince > 0.8f) { cantAct = true; break; }
                        }
                        else noActSince = -1f;
                    }
                    if (Time.realtimeSinceStartup >= autoGo) break;
                    yield return null;
                }
                WaitingPick = false;
                PickAutoAt = -1f;
                if (_pickReady)
                {
                    _proposalMove = _pickedMove;
                    own.Action = _pick;      // 手操的选择带回 AutoPick，提交时用的就是它
                    // 4.29.2：点游戏原版面板出的招不受招式条限制，人物被限定出招时也能点下去，
                    // 提交前按游戏规则再核一遍，否则两边按不同动作结算就直接错位。
                    // 4.29.3：核对逻辑收进 SanitizePick（顺手把扰乱这类「这一回合不能动」也管上）。
                    if (string.IsNullOrEmpty(_proposalMove))
                    {
                        var sanitized = SanitizePick(m.PlayerAction, own.Action, "round " + round);
                        if (_inputRound == round && sanitized == CombatActionType.無動作 && own.Action != sanitized)
                        {
                            _pickReady = false;
                            _retryNotice = "行动条件变化，请重新选招";
                            goto chooseAgain;
                        }
                        own.Action = sanitized;
                    }
                    Plugin.Log.LogInfo("[net] manual pick round " + round + " -> " + own.Action);
                }
                else if (cantAct)
                {
                    // 4.28.3：一个按钮都点不了就按「闲置」跳过这一回合。
                    // 以前这里沿用 AutoPick 的建议招（例如暗器），等于让游戏按一个根本用不出来的招结算，
                    // 气力和动作都不对；「闲置」是原版认可的动作（CheckActionResult 里 IsSuccess=false、补 15 气力）。
                    own.Action = CombatActionType.無動作;
                    Plugin.Log.LogInfo("[net] round " + round + " 本方无法行动，按「闲置」跳过");
                }
                else
                {
                    own.Action = SanitizePick(m.PlayerAction, CombatActionType.無動作, "timeout");
                    Plugin.Log.LogWarning("[net] manual pick timeout, fallback " + own.Action);
                }
                _pickReady = false;
                _pickRound = -1;
            }

            if (m.CurrentRounds != round)
            {
                // 4.28.2：等招期间回合已经翻页（另一次提交正在结算），这一回合的招不再发出去
                _pickReady = false;
                _pickRound = -1;
                yield break;
            }

            if (!Active || HostEnded || !ArenaRuntime.Fighting) yield break;
            LastPick = own.Action;   // 等招期间这局已经结束 / 对面走了
            if (!NetSession.InBattle) yield break;

            // 4.29.52：先记下提案，房主收到双方提案后会广播 canonical commit。
            SetLocalProposal(round, own.Action);

            bool proposalSent;
            if (NetSession.IsHost)
                proposalSent = NetSession.SendPick(round, (int)own.Action, true,
                    Hp(m.PlayerAction), Hp(m.EnemyAction), St(m.PlayerAction), St(m.EnemyAction));
            else
                proposalSent = NetSession.SendPick(round, (int)own.Action, false, 0, 0, 0, 0, _proposalMove);
            if (!proposalSent)
            {
                AbortSync("联机出招提案发送失败，已停止本局");
                yield break;
            }

            // 对面也是手操时他可能要想很久，但绝不能无限等：手操最多 2 分钟；
            // 自动模式也留出加载时间。断线或超时不再提交本地动作。
            WaitingPeer = true;
            WaitingPeerRound = round;
            NetSession.Status = "第 " + round + " 回合：等对方出招…";
            float wait = PeerManualSide ? PeerTimeout : SyncTimeout;
        awaitPeer:
            float deadline = Time.realtimeSinceStartup + wait;
            bool bothSent = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (!ArenaRuntime.Fighting || !Active || HostEnded) { WaitingPeer = false; yield break; }
                if (!NetSession.InBattle) break;   // 对方掉线 / 关房
                if (NetSession.IsHost)
                {
                    if (NetSession.HasPeerPick && NetSession.PeerPickRound == round) break;
                }
                else if (RoundCommitReady(round)) break;
                else if (NetSession.IsClient && IsNewAttempt(round))
                {
                    WaitingPeer = false;
                    ApplyOpening(m);
                    _retryNotice = "房主已同步本回合状态，原指令不可用，请重新选择";
                    Plugin.Log.LogWarning("[net] reselect round=" + round + " attempt=" + _attempt);
                    goto chooseAgain;
                }
                if (!bothSent && NetSession.IsClient && NetSession.HasPeerPick && NetSession.PeerPickRound == round)
                {
                    bothSent = true;
                    deadline = Math.Min(deadline, Time.realtimeSinceStartup + SyncTimeout);
                    NetSession.Status = "双方已选招，正在等待房主裁定";
                }
                yield return null;
            }
            WaitingPeer = false;

            bool committed = false;
            if (NetSession.IsHost && NetSession.HasPeerPick && NetSession.PeerPickRound == round)
            {
                int peerAction = NetSession.PeerPickAction;
                NetSession.HasPeerPick = false;
                _retryPeer = false;
                committed = OnPeerProposal(round, peerAction) && ApplyCommit(m, own, round);
                if (_retryPeer)
                {
                    WaitingPeer = true;
                    NetSession.Status = "对方指令不可用，等待重新选择";
                    goto awaitPeer;
                }
            }
            else if (NetSession.IsClient && RoundCommitReady(round))
            {
                committed = ApplyCommit(m, own, round);
            }
            if (!committed)
            {
                if (Active && NetSession.InBattle && !HostEnded)
                    AbortSync("第 " + round + " 回合同步失败，未收到" + (NetSession.IsHost ? "对方有效指令" : "房主裁定"));
                yield break;
            }
            Plugin.Log.LogInfo("[net] round " + round + " canonical commit host=" + _commitHostAction
                + " client=" + _commitClientAction + " local=" + own.Action);
        }

        private static int Hp(CombatActionController c)
        {
            try { return c != null && c.Stat != null && c.Stat.Data != null ? c.Stat.Data.CurrentHealth : -1; }
            catch { return -1; }
        }

        private static int St(CombatActionController c)
        {
            try { return c != null && c.Stat != null && c.Stat.Data != null ? c.Stat.Data.CurrentStamina : -1; }
            catch { return -1; }
        }

        private static int MaxHp(CombatActionController c)
        {
            try { return c != null && c.Stat != null && c.Stat.Data != null ? c.Stat.Data.MaxHealth : 0; }
            catch { return 0; }
        }

        /// <summary>
        /// 房主算下一场：输的那位下场、名单往前走，赢的那位带着残血接着打；
        /// 任意一边名单空了就是这场连战打完了。算好放进 Next* 再由 HostFinish 发给客端。
        /// </summary>
        public static void PrepareChainNext(bool leftWon)
        {
            NextReady = false;
            NextOwnLine = NextPeerLine = "";
            NextOwnHp = NextOwnSt = NextPeerHp = NextPeerSt = -1;
            var m = CombatManager.Instance;
            var ownAct = m != null ? m.PlayerAction : null;
            var peerAct = m != null ? m.EnemyAction : null;
            int ownHp = Hp(ownAct), ownSt = St(ownAct), ownMax = MaxHp(ownAct);
            int peerHp = Hp(peerAct), peerSt = St(peerAct), peerMax = MaxHp(peerAct);
            if (ownHp <= 0) ownHp = ArenaRuntime.LastLeftHp;
            if (peerHp <= 0) peerHp = ArenaRuntime.LastRightHp;
            if (ownHp < 0) ownHp = 0;
            if (peerHp < 0) peerHp = 0;
            if (ownMax <= 0) ownMax = ownHp;
            if (peerMax <= 0) peerMax = peerHp;
            // 输的那位下场，名单往前走
            if (leftWon) { if (PeerQueue.Count > 0) PeerQueue.RemoveAt(0); }
            else { if (MyQueue.Count > 0) MyQueue.RemoveAt(0); }
            ChainRound++;
            if (MyQueue.Count == 0 || PeerQueue.Count == 0)
            {
                ChainOver = true;
                Plugin.Log.LogInfo("[net] chain over: my=" + MyQueue.Count + " peer=" + PeerQueue.Count + " won=" + leftWon);
                return;
            }
            NextOwnLine = MyQueue[0];
            NextPeerLine = PeerQueue[0];
            // 赢的那位带残血接着打（按连战回血规则补一点）；输的那位换人，新上来的满血
            if (leftWon) { NextOwnHp = ArenaRuntime.ChainHealHp(ownHp, ownMax); NextOwnSt = ownSt; }
            else { NextPeerHp = ArenaRuntime.ChainHealHp(peerHp, peerMax); NextPeerSt = peerSt; }
            NextReady = true;
            Plugin.Log.LogInfo("[net] chain next: round=" + ChainRound + " my=" + MyQueue.Count + " peer=" + PeerQueue.Count
                + " hp=" + NextOwnHp + "/" + NextPeerHp);
        }

        // 反射查字段的结果缓存一份：每回合都 GetField 一次是白花的开销
        private static FieldInfo _enemyActionField;

        private static FieldInfo EnemyActionField()
        {
            if (_enemyActionField == null)
                _enemyActionField = typeof(CombatManager).GetField("_enemyActionResult", BindingFlags.Instance | BindingFlags.NonPublic);
            return _enemyActionField;
        }

        /// <summary>把「敌人这回合出什么招」塞进 CombatManager._enemyActionResult，StartAction 会直接用。</summary>
        private static void ApplyEnemyField(CombatManager m, CombatActionType act)
        {
            try
            {
                var f = EnemyActionField();
                if (f != null)
                    f.SetValue(m, new CombatActionResult { Action = act });
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] force enemy action failed: " + e.Message); }
        }

        // 房主报过来的血量（客端照抄）
        public static void OnHostPick(int round, int hpOwn, int hpPeer, int stOwn, int stPeer)
        {
            _hostHpRound = round;
            _hostHpOwn = hpOwn;
            _hostHpPeer = hpPeer;
            _hostStOwn = stOwn;
            _hostStPeer = stPeer;
        }

        private static void InjectHostHp(CombatManager m, int round)
        {
            if (_hostHpRound != round || _hostHpOwn < 0 || _hostHpPeer < 0) return;
            // 客端左＝自己（房主眼里的右），右＝房主
            WriteHp(m.PlayerAction, _hostHpPeer, _hostStPeer);
            WriteHp(m.EnemyAction, _hostHpOwn, _hostStOwn);
        }

        private static void WriteHp(CombatActionController c, int hp, int st)
        {
            try
            {
                var d = c != null && c.Stat != null ? c.Stat.Data : null;
                if (d == null || hp < 0) return;
                int max = Mathf.Max(1, d.MaxHealth);
                int now = Mathf.Clamp(hp, 0, max);
                // 4.29.51：房主发来的回合起点血量是权威值。即使只差 1~2 点也必须校正，
                // 否则微小漂移会跨回合累积，最终让两端的死亡/胜负判定不同。
                if (d.CurrentHealth != now)
                {
                    Plugin.Log.LogInfo("[net] inject hp " + c.name + " " + d.CurrentHealth + " -> " + now);
                    d.CurrentHealth = now;
                }
                if (st >= 0 && st != d.CurrentStamina)
                {
                    Plugin.Log.LogInfo("[net] inject stamina " + c.name + " " + d.CurrentStamina + " -> " + st);
                    d.CurrentStamina = Mathf.Clamp(st, 0, Mathf.Max(1, d.MaxStamina));
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] inject hp failed: " + e.Message); }
        }

        private static void CloseRoundInput()
        {
            WaitingPick = WaitingPeer = _pickReady = _submitOpen = false;
            _inputRound = -1;
            HasForcedEnemy = false;
            NetSession.HasPeerPick = false;
            StopResolutionRandom();
        }

        // ===== 结束 =====

        /// <summary>房主打完：把结果告诉客端。</summary>
        public static void HostFinish(bool leftWon)
        {
            if (!Active || HostEnded) return;
            CloseRoundInput();
            HostEnded = true;
            HostWon = leftWon;
            // 4.29.0：记一笔联机战绩（连战的每一场各算一场；HostEnded 保证一场只记一次）
            NetRecord.Record(leftWon, NetSession.PeerName, NetSession.MyName);
            SettleReady = true;
            SettleLeftWon = leftWon;
            if (ChainOn)
            {
                // 联机连战：这一场打完原地换人，不回候场；下一场两边上谁由房主算
                ChainHostWon = leftWon;
                EndChainFight();
                PrepareChainNext(leftWon);
                NetSession.SendChainNext(leftWon, ChainOver, NextOwnLine, NextOwnHp, NextOwnSt,
                    NextPeerLine, NextPeerHp, NextPeerSt);
                if (ChainOver) NetSession.BeginResult();
            }
            else
            {
                NetSession.SendEnd(leftWon);
                // 4.29.11：不再直接弹回选人界面，先停在结果窗，等两边各自选「再战 / 调整」
                NetSession.BeginResult();
            }
            Plugin.Log.LogInfo("[net] host finished leftWon=" + leftWon + " chain=" + ChainOn + " over=" + ChainOver);
        }

        /// <summary>客端收到房主的结果：按房主的口径结算。</summary>
        public static void OnPeerEnd(bool hostWon)
        {
            if (!Active || HostEnded) return;
            CloseRoundInput();
            HostEnded = true;
            HostWon = hostWon;
            SettleReady = true;
            SettleLeftWon = hostWon;
            NetRecord.Record(!hostWon, NetSession.PeerName, NetSession.MyName);   // 4.29.0：客端左＝自己
            bool clientWon = !hostWon;   // 客端左＝自己
            Plugin.Log.LogInfo("[net] client end, hostWon=" + hostWon);
            Active = false;
            HasForcedEnemy = false;
            try
            {
                if (ArenaOverlay.Instance != null)
                    ArenaOverlay.Instance.StartCoroutine(ArenaRuntime.OnGameOver(clientWon));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] client settle failed: " + e.Message); }
            NetSession.BeginResult();   // 4.29.11：等两边在结果窗里选下一手
        }
    }
}
