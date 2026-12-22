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
            if (_inputRound == m.CurrentRounds) ArenaRuntime.RefreshNetButtons();
            Plugin.Log.LogInfo("[net] panel round=" + m.CurrentRounds + " local stamina=" + St(m.PlayerAction)
                + " mask=" + _opening.Mask + " attempt=" + _attempt);
        }

        // 游戏在 ModifyHealth 返回后把死亡写入 _alreadyDead，之后即使回写正血量也不能出招。
        // 客机先等房主通过结算或下一份状态确认，避免本地误判直接退出回合协程。
        internal static IEnumerator ConfirmLethal(CombatManager m, CombatActionController actor, int round, int match, int fight)
        {
            if (actor?.Stat?.Data == null || Hp(actor) > 0 || !NetSession.IsClient) yield break;
            bool own = ReferenceEquals(actor, m.PlayerAction);
            if (!own && !ReferenceEquals(actor, m.EnemyAction)) yield break;
            float deadline = Time.realtimeSinceStartup + SyncTimeout;
            while (Active && !HostEnded && NetSession.InBattle && match == NetSession.MatchId && fight == NetSession.FightId
                   && m.CurrentRounds == round && Hp(actor) <= 0)
            {
                int hp = -1;
                if (PendingStates.TryGetValue(round, out var state))
                    hp = own ? state.ClientHp : state.HostHp;
                else if (!RoundCommitReady(round) && HasOpening(round))
                    hp = own ? _opening.ClientHp : _opening.HostHp;
                if (hp > 0)
                {
                    // 仅撤销本机提前判负，保留其余回合末效果，完整快照仍在下一轮入口消费。
                    actor.Stat.Data.CurrentHealth = Math.Min(hp, Math.Max(1, actor.Stat.Data.MaxHealth));
                    Plugin.Log.LogWarning("[net] client predicted KO corrected, round=" + round + " authoritative hp=" + hp);
                    yield break;
                }
                if (Time.realtimeSinceStartup >= deadline)
                {
                    AbortSync("未收到房主的胜负或存活状态");
                    yield break;
                }
                yield return null;
            }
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
            ArenaRuntime.RefreshNetButtons();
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
