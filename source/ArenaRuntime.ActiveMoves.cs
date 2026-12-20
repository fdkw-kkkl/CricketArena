using System;
using System.Collections;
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

        private static readonly Dictionary<string, int> MoveUsed = new Dictionary<string, int>();
        private static readonly Dictionary<CombatActionController, MoveExecution> Moves = new Dictionary<CombatActionController, MoveExecution>();
        internal sealed class MoveExecution
        {
            internal CustomSkillDef Skill;
            internal int Outcome;
            internal bool Played;
        }

        internal static MoveExecution CurrentMove(CombatActionController actor)
        {
            if (!_battlePrepared || actor == null || _movesResolvedRound != CombatManager.Instance?.CurrentRounds) return null;
            return Moves.TryGetValue(actor, out var move) ? move : null;
        }

        internal static int MoveWait(CombatActionController owner, CustomSkillDef def, int round)
        {
            if (!MoveUsed.TryGetValue(SideOf(owner) + "|" + def.id, out int last)) return 0;
            return Math.Max(0, last + def.moveCooldown + 1 - round);
        }

        // 仅在同步调用原版“可否出招”时替换该动作的气耗。普通按钮及其他角色不受影响。
        private static CombatActionController _costOwner;
        private static CombatActionType _costAction;
        private static int _costValue;
        internal static int ProbedCost(CombatActionController ctl, CombatActionType action, int native)
            => _costOwner != null && ctl == _costOwner && action == _costAction ? -_costValue : native;

        private static bool MoveUsable(CombatActionController owner, CombatActionType action, int cost)
        {
            if (cost < 0) return ActionUsable(owner, action);
            if (owner.Stat?.Data == null || owner.Stat.Data.CurrentStamina < cost) return false;
            _costOwner = owner;
            _costAction = action;
            _costValue = cost;
            try { return ActionUsable(owner, action); }
            finally { _costOwner = null; }
        }

        private static void ResetActiveMoves()
        {
            MoveUsed.Clear();
            Moves.Clear();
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
            if (action == CombatActionType.無動作 || !MoveUsable(owner, action, def.staminaCost)) return false;
            string side = SideOf(owner);
            if (MoveWait(owner, def, round) > 0 || SkillRuleSealed(side, def.id, round)) return false;
            if (def.Direct) return DamageFor(owner, def, out _);
            for (int i = 0; i < def.rules.Length; i++)
            {
                var st = def.rules[i];
                if (st == null || st.when != "cast" || !SkillRuleCore.IsRuleOp(st.op) || st.chance <= 0) continue;
                if (!SkillRuleCore.Ready(_skillRuleLastRound, side + "|" + def.id + "|" + i, round, st.cooldown)) continue;
                if (string.IsNullOrWhiteSpace(st.cond) || ConditionMet(owner, st.cond.Trim(), false, owner)) return true;
            }
            return false;
        }

        private static bool DamageFor(CombatActionController owner, CustomSkillDef def, out int damage)
        {
            bool left = IsLeftCtl(owner);
            var build = left ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild);
            int level = ArenaData.ActiveCustomSkills(build).FirstOrDefault(x => x.Key == def).Value;
            int Read(string key)
            {
                if (key == "lv") return level;
                bool foe = key.StartsWith("foe", StringComparison.Ordinal);
                var stat = (foe ? FoeOf(owner) : owner)?.Stat;
                if (stat == null) return 0;
                switch (foe ? key.Substring(3) : key)
                {
                    case "str": return stat.Strength.FinalValue;
                    case "sta": return stat.Stamina.FinalValue;
                    case "dex": return stat.Dexterity.FinalValue;
                    case "def": return stat.Defence.FinalValue;
                    case "sword": return stat.Sword.FinalValue;
                    case "fist": return stat.Fist.FinalValue;
                    case "talk": return stat.Talking.FinalValue;
                    case "wpn": return stat.MartialWeapon.FinalValue;
                    case "hp": return stat.Data.CurrentHealth;
                    case "mp": return stat.Data.CurrentStamina;
                    default: throw new FormatException();
                }
            }
            return MoveFormula.Evaluate(def.damageFormula, Read, out damage);
        }

        // 两个角色均在施放前取快照。联机只在房主执行，命中有自己的固定抽取位置。
        internal static int MoveOutcome(CombatActionController owner, string id, int? seed, bool host)
        {
            if (string.IsNullOrEmpty(id)) return MoveFormula.Native;
            var def = ArenaData.GetCustomSkill(ArenaData.CustomSkillKey(id));
            if (def == null || !def.Direct) return MoveFormula.Native;
            if (!DamageFor(owner, def, out int amount)) throw new InvalidOperationException("招式公式无效 " + id);
            int roll = seed.HasValue ? NetBattle.RuleRoll(seed.Value, host ? 57101 : 57102, 100) : UnityEngine.Random.Range(0, 100);
            return SkillRuleCore.ChancePass(def.hitChance, roll) ? amount : MoveFormula.Miss;
        }

        internal static bool ValidOutcome(string id, int outcome)
        {
            if (string.IsNullOrEmpty(id)) return outcome == MoveFormula.Native;
            var def = ArenaData.GetCustomSkill(ArenaData.CustomSkillKey(id));
            if (def == null || string.IsNullOrEmpty(def.activeAction)) return false;
            if (!def.Direct) return outcome == MoveFormula.Native;
            return outcome == MoveFormula.Miss || (outcome >= 0 && outcome <= MoveFormula.MaxDamage);
        }

        // 绝招档位以房主裁定为准，客端不按尚未同步的气力重选。
        internal static bool MatchesMove(bool left, string id, CombatActionType action)
        {
            if (string.IsNullOrEmpty(id)) return true;
            var def = LearnedMoves(left).FirstOrDefault(d => d.id == id);
            if (def == null || action == CombatActionType.無動作) return false;
            if (def.activeAction == "ultimate")
                return action == CombatActionType.絕招1 || action == CombatActionType.絕招2 || action == CombatActionType.絕招3;
            return MoveAction(def.activeAction, null) == action;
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

        internal static bool DirectMove(CombatActionController owner)
            => CurrentMove(owner)?.Skill.Direct == true;

        internal static IEnumerator PlayStrike(CombatActionController owner, CombatActionController target)
        {
            var move = CurrentMove(owner);
            if (move == null || move.Played || owner.IsDead || target.IsDead) yield break;
            move.Played = true;
            bool hit = move.Outcome >= 0;
            int delta = hit ? -move.Outcome : 0;
            var result = owner.CurrentActionResult;
            result.IsHit = hit;
            owner.SetCurrentTotalDamage(delta);
            string animation = move.Skill.animation;
            if (string.IsNullOrEmpty(animation))
                animation = result.Action == CombatActionType.暗器 ? "weapon"
                    : move.Skill.activeAction.StartsWith("ultimate", StringComparison.Ordinal) ? "ultimate" : "attack";
            Plugin.Log.LogInfo("[move] " + move.Skill.id + " " + animation + " " + (hit ? delta.ToString() : "miss"));
            // 角色的动画事件负责扣血。只传一段伤害，不再另外调用 ModifyHealth。
            if (animation == "weapon") yield return owner.Character.Weapon(delta, hit, "");
            else if (animation == "ultimate") yield return owner.Character.Ultimate(new[] { delta }, hit, "");
            else yield return owner.Character.Attack(new[] { delta }, hit, "");
            yield return target.TriggerEffectAfterAttacked();
        }

        internal static void ResolveActiveMoves(CombatManager m, CombatActionResult left, CombatActionResult right)
        {
            if (!_battlePrepared || m == null || _movesResolvedRound == m.CurrentRounds) return;
            int round = m.CurrentRounds;
            _resolvedMoveL = _resolvedMoveR = "";
            string l, r;
            int leftResult, rightResult;
            Moves.Clear();
            bool reverse = NetSession.InBattle && NetSession.IsClient;
            if (NetSession.InBattle)
            {
                if (!NetBattle.GetCommittedMoves(round, out var host, out var client)) return;
                l = reverse ? client : host;
                r = reverse ? host : client;
                leftResult = reverse ? NetBattle.ClientOutcome : NetBattle.HostOutcome;
                rightResult = reverse ? NetBattle.HostOutcome : NetBattle.ClientOutcome;
                if (!MatchesMove(true, l, left?.Action ?? CombatActionType.無動作)
                    || !MatchesMove(false, r, right?.Action ?? CombatActionType.無動作))
                {
                    NetBattle.AbortSync("联机主动招式与最终动作不符，已停止本局");
                    return;
                }
            }
            else
            {
                l = SelectMove(m.PlayerAction, true, left?.Action ?? CombatActionType.無動作,
                    round, ManualMode, _manualMoveRound == round ? _manualMove : "");
                r = SelectMove(m.EnemyAction, false, right?.Action ?? CombatActionType.無動作, round, false, "");
                leftResult = MoveOutcome(m.PlayerAction, l, null, true);
                rightResult = MoveOutcome(m.EnemyAction, r, null, false);
            }
            _movesResolvedRound = round;
            void Prepare(bool player, string id, int outcome)
            {
                if (string.IsNullOrEmpty(id)) return;
                var ctl = player ? m.PlayerAction : m.EnemyAction;
                var def = LearnedMoves(player).First(d => d.id == id);
                Moves[ctl] = new MoveExecution { Skill = def, Outcome = outcome };
                MoveUsed[SideOf(ctl) + "|" + def.id] = round;
                if (def.staminaCost > 0) DeltaCustomCurrent(ctl, -def.staminaCost, false);
                if (player) _resolvedMoveL = def.name;
                else _resolvedMoveR = def.name;
                Plugin.Log.LogInfo("[move] " + round + " " + SideOf(ctl) + " " + def.name + " / " + id);
            }
            Prepare(true, l, leftResult);
            Prepare(false, r, rightResult);
            void Cast(bool player)
            {
                var ctl = player ? m.PlayerAction : m.EnemyAction;
                var def = CurrentMove(ctl)?.Skill;
                if (def == null) return;
                RunSkillRulesCore(ctl, player ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild), "cast", def.id, 0);
            }
            // 联机时两端左右相反。始终先结算房主，确保概率、封印和触发链的顺序一致。
            Cast(!reverse);
            Cast(reverse);
        }
    }
}
