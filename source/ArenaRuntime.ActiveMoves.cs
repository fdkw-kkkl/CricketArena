using System;
using System.Collections.Generic;
using System.Linq;
using Mortal.Combat;

namespace CricketArena
{
    public static partial class ArenaRuntime
    {
        private static int _manualMoveRound = -1, _movesResolvedRound = -1;
        private static string _manualMove = "";
        private static string _resolvedMoveL = "", _resolvedMoveR = "";

        internal static string ReportedActionName(string side, CombatActionType action)
        {
            string move = side == "L" ? _resolvedMoveL : _resolvedMoveR;
            return ActionName(action) + (string.IsNullOrEmpty(move) ? "" : "·" + move);
        }

        private static void ResetActiveMoves()
        {
            _manualMoveRound = _movesResolvedRound = -1;
            _manualMove = _resolvedMoveL = _resolvedMoveR = "";
        }

        internal static CombatActionType MoveAction(string key, CombatActionController owner)
        {
            switch (key)
            {
                case "mouth": return CombatActionType.嘴砲;
                case "stab": return CombatActionType.捅人;
                case "throw": return CombatActionType.暗器;
                case "block": return CombatActionType.備揍;
                case "ultimate": return owner.GetCurrentUltimateLevel();
                case "ultimate1": return CombatActionType.絕招1;
                case "ultimate2": return CombatActionType.絕招2;
                case "ultimate3": return CombatActionType.絕招3;
                default: return CombatActionType.無動作;
            }
        }

        internal static IEnumerable<CustomSkillDef> LearnedMoves(bool left)
        {
            var build = left ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild);
            return ArenaData.ActiveCustomSkills(build).Select(k => k.Key)
                .Where(d => !string.IsNullOrEmpty(d.activeAction))
                .OrderBy(d => d.id, StringComparer.Ordinal);
        }

        internal static bool MoveReady(CombatActionController owner, CustomSkillDef def, int round)
        {
            if (def == null || string.IsNullOrEmpty(def.id) || def.id.Length > 256 || owner == null || owner.IsDead || owner.IsAutoAction() || def.rules == null) return false;
            var action = MoveAction(def.activeAction, owner);
            if (action == CombatActionType.無動作 || !ActionUsable(owner, action)) return false;
            string side = SideOf(owner);
            if (SkillRuleSealed(side, def.id, round)) return false;
            for (int i = 0; i < def.rules.Length; i++)
            {
                var st = def.rules[i];
                if (st == null || st.when != "cast" || !SkillRuleCore.IsRuleOp(st.op) || st.chance <= 0) continue;
                if (!SkillRuleCore.Ready(_skillRuleLastRound, side + "|" + def.id + "|" + i, round, st.cooldown)) continue;
                if (string.IsNullOrWhiteSpace(st.cond) || ConditionMet(owner, st.cond.Trim(), false, owner)) return true;
            }
            return false;
        }

        // 只允许已学会、符合本轮最终动作的招式。自动模式按编号排序选一招。
        internal static string SelectMove(CombatActionController owner, bool left, CombatActionType action,
            int round, bool manual, string requested)
        {
            if (action == CombatActionType.無動作 || (manual && string.IsNullOrEmpty(requested))) return "";
            foreach (var def in LearnedMoves(left))
                if ((!manual || def.id == requested) && MoveAction(def.activeAction, owner) == action
                    && MoveReady(owner, def, round)) return def.id;
            return "";
        }

        internal static void ChooseLocalMove(CombatManager m, CustomSkillDef def)
        {
            if (m == null || !MoveReady(m.PlayerAction, def, m.CurrentRounds)) return;
            var action = MoveAction(def.activeAction, m.PlayerAction);
            if (NetSession.InBattle)
            {
                if (NetBattle.WaitingPick) NetBattle.LocalPick(action, def.id);
                return;
            }
            if (!ManualMode || !ActionPanelVisible() || _manualMoveRound == m.CurrentRounds) return;
            _manualMoveRound = m.CurrentRounds;
            _manualMove = def.id;
            try { m.Action(action); }
            catch { _manualMoveRound = -1; _manualMove = ""; throw; }
        }

        internal static void ResolveActiveMoves(CombatManager m, CombatActionResult left, CombatActionResult right)
        {
            if (!_battlePrepared || m == null || _movesResolvedRound == m.CurrentRounds) return;
            int round = m.CurrentRounds;
            _resolvedMoveL = _resolvedMoveR = "";
            string l, r;
            bool reverse = NetSession.InBattle && NetSession.IsClient;
            if (NetSession.InBattle)
            {
                if (!NetBattle.GetCommittedMoves(round, out var host, out var client)) return;
                l = reverse ? client : host;
                r = reverse ? host : client;
            }
            else
            {
                l = SelectMove(m.PlayerAction, true, left?.Action ?? CombatActionType.無動作,
                    round, ManualMode, _manualMoveRound == round ? _manualMove : "");
                r = SelectMove(m.EnemyAction, false, right?.Action ?? CombatActionType.無動作, round, false, "");
            }
            _movesResolvedRound = round;
            void Cast(bool player, string id)
            {
                if (string.IsNullOrEmpty(id)) return;
                var ctl = player ? m.PlayerAction : m.EnemyAction;
                var result = player ? left : right;
                var def = LearnedMoves(player).FirstOrDefault(d => d.id == id);
                if (def == null || result == null || MoveAction(def.activeAction, ctl) != result.Action
                    || result.Action == CombatActionType.無動作) return;
                if (player) _resolvedMoveL = def.name;
                else _resolvedMoveR = def.name;
                Plugin.Log.LogInfo("[move] " + round + " " + SideOf(ctl) + " " + def.name + " / " + id);
                RunSkillRulesCore(ctl, player ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild), "cast", id, 0);
            }
            // 联机时两端左右相反。始终先结算房主，确保概率、封印和触发链的顺序一致。
            Cast(!reverse, reverse ? r : l);
            Cast(reverse, reverse ? l : r);
        }
    }
}
