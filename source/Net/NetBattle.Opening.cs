using System;
using System.Collections;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    internal static partial class NetBattle
    {
        // 房主完成原版回气、回合初事件后下发。和上回合结算快照分开保存，允许在同一帧收到两包。
        private sealed class Opening
        {
            internal int Match, Fight, Round, Attempt, Mask;
            internal int HostHp, ClientHp, HostSt, ClientSt;
            internal bool Current => Match == NetSession.MatchId && Fight == NetSession.FightId;
        }

        private const float SyncTimeout = 30f;
        private static Opening _opening;
        private static int _inputRound = -1, _attempt;
        private static bool _retryPeer;
        private static string _retryNotice = "";
        internal static string RetryNotice => _retryNotice;
        internal static bool CanPickRound(int round) => _inputRound == round;
        internal static int AttemptFor(int round) => _inputRound == round ? _attempt : 0;
        private static readonly CombatActionType[] NativeActions = {
            CombatActionType.嘴砲, CombatActionType.捅人, CombatActionType.備揍, CombatActionType.暗器,
            CombatActionType.絕招1, CombatActionType.絕招2, CombatActionType.絕招3
        };

        private static bool IsUltimate(CombatActionType action)
            => action == CombatActionType.絕招1 || action == CombatActionType.絕招2 || action == CombatActionType.絕招3;

        internal static bool AcceptProposal(int round, int attempt)
        {
            if (attempt < 0 || attempt > 8) return false;
            if (NextReady) return round == 1 && attempt == 0;
            if (_commitReady && round <= _commitRound) return false;
            if (NetSession.IsHost && _inputRound >= 0 && round != _inputRound) return false;
            return attempt == (NetSession.IsHost ? AttemptFor(round) : 0);
        }

        internal static void ReceiveOpening(int round, int attempt, int mask, int h, int c, int sh, int sc)
        {
            if (_opening != null && _opening.Current &&
                (round < _opening.Round || (round == _opening.Round && attempt <= _opening.Attempt))) return;
            _opening = new Opening { Match = NetSession.MatchId, Fight = NetSession.FightId, Round = round,
                Attempt = attempt, Mask = mask, HostHp = h, ClientHp = c, HostSt = sh, ClientSt = sc };
        }

        private static bool HasOpening(int round) => _opening != null && _opening.Current && _opening.Round == round;
        private static bool IsNewAttempt(int round) => HasOpening(round) && _opening.Attempt > _attempt;

        private static void ApplyOpening(CombatManager m)
        {
            WriteHp(m.PlayerAction, _opening.ClientHp, _opening.ClientSt);
            WriteHp(m.EnemyAction, _opening.HostHp, _opening.HostSt);
            _attempt = _opening.Attempt;
            _forcedCacheRound = -1;
            ArenaRuntime.RefreshNetButtons();
        }

        private static bool PublishOpening(CombatManager m, int round)
        {
            int mask = 0;
            var peer = m.EnemyAction;
            if (PeerManualSide && GameCanAct(peer))
                for (int i = 0; i < NativeActions.Length; i++)
                    if (ArenaRuntime.ActionUsable(peer, NativeActions[i])) mask |= 1 << i;
            Plugin.Log.LogInfo("[net] open round=" + round + " attempt=" + _attempt + " mask=" + mask
                + " stamina=" + St(m.PlayerAction) + "/" + St(peer));
            return NetSession.SendOpening(round, _attempt, mask, Hp(m.PlayerAction), Hp(peer), St(m.PlayerAction), St(peer));
        }

        internal static bool NativeSelectable(CombatActionController ctl, CombatActionType action, int round)
        {
            if (action == CombatActionType.無動作) return true;
            if (ctl == null) return false;
            var forced = ForcedAction(ctl);
            if (forced.HasValue) return forced.Value == action;
            if (!ArenaRuntime.ActionUsable(ctl, action)) return false;
            if (!NetSession.IsClient || !HasOpening(round)) return true;
            int index = Array.IndexOf(NativeActions, action);
            return index >= 0 && (_opening.Mask & (IsUltimate(action) ? 112 : 1 << index)) != 0;
        }

        internal static IEnumerator OpenRound(CombatManager m)
        {
            if (!NetSession.InBattle || !Active || HostEnded || m == null) yield break;
            int round = m.CurrentRounds;
            if (_inputRound == round) yield break;
            _attempt = 0;
            _retryNotice = "";
            _roundManager = m;
            if (NetSession.IsHost)
            {
                if (!PublishOpening(m, round))
                {
                    AbortSync("回合准备信息发送失败");
                    yield break;
                }
            }
            else
            {
                float deadline = Time.realtimeSinceStartup + (round <= 1 ? 90f : SyncTimeout);
                NetSession.Status = "第 " + round + " 回合，正在同步出招条件";
                while (Active && !HostEnded && NetSession.InBattle && !HasOpening(round)
                    && Time.realtimeSinceStartup < deadline) yield return null;
                if (!NetSession.InBattle || !Active || HostEnded || m.CurrentRounds != round) yield break;
                if (!HasOpening(round)) { AbortSync("未收到第 " + round + " 回合的出招条件"); yield break; }
                ApplyOpening(m);
            }
            _inputRound = round;
        }

        // 原版 Action 会重新计算绝招等级，其他补丁也可能更新敌方意图。进入结算时以同一份裁定为准。
        internal static void RestoreRoundActions(int round, CombatActionResult own, CombatActionResult peer)
        {
            if (!Active || !NetSession.InBattle || !RoundCommitReady(round) || own == null || peer == null) return;
            var a = NetSession.IsHost ? _commitHostAction : _commitClientAction;
            var b = NetSession.IsHost ? _commitClientAction : _commitHostAction;
            if (own.Action != a || peer.Action != b)
                Plugin.Log.LogWarning("[net] restore commit round=" + round + " local=" + own.Action + "->" + a
                    + " peer=" + peer.Action + "->" + b);
            own.Action = a;
            peer.Action = b;
        }
    }
}
