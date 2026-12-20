using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mortal.Combat;

namespace CricketArena
{
    internal readonly struct MoveStrike
    {
        internal readonly int Damage;
        internal readonly bool Critical, Counter;
        internal MoveStrike(int amount, bool critical = false, bool counter = false)
        {
            Damage = amount;
            Critical = critical;
            Counter = counter;
        }
    }

    public static partial class ArenaRuntime
    {
        private static int _manualMoveRound = -1, _movesResolvedRound = -1;
        private static string _manualMove = "";
        private static bool _explicitMove;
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
            internal MoveStrike[] Outcome;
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

        internal static string StrikeNotice { get; private set; } = "";

        private static void ResetActiveMoves()
        {
            StrikeNotice = "";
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

        internal sealed class BoundCommand
        {
            internal CustomSkillDef Move;
            internal CommandBinding Binding;
            internal string Key, Source, Name, Slot;
            internal int Count;
        }

        // 实际挂载的词条才提供指令。同一词条叠层时保留一份，最后一层撤销后自动失效。
        private static IEnumerable<BoundCommand> Commands(bool left)
        {
            var build = left ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild);
            foreach (var pair in ArenaData.ActiveCustomSkills(build))
            {
                var skill = pair.Key;
                var c = skill.command;
                bool active = !string.IsNullOrEmpty(skill.activeAction);
                if (!active && c.slot.Length == 0) continue;
                yield return new BoundCommand { Move = active ? skill : null, Binding = c,
                    Key = "@skill:" + skill.id, Source = skill.name, Name = c.label.Length > 0 ? c.label : skill.name,
                    Slot = active ? skill.activeAction : c.slot };
            }
            string prefix = left ? "L|" : "R|";
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string tag in _customAdded)
            {
                if (!tag.StartsWith(prefix, StringComparison.Ordinal)) continue;
                int end = tag.LastIndexOf('|');
                if (end <= prefix.Length) continue;
                string key = tag.Substring(prefix.Length, end - prefix.Length);
                if (!seen.Add(key)) continue;
                var special = ArenaData.GetCustomSpecial(key);
                var c = special?.command;
                if (c == null || (c.move.Length == 0 && c.slot.Length == 0)) continue;
                var move = c.move.Length == 0 ? null : ArenaData.GetCustomSkill(ArenaData.CustomSkillKey(c.move));
                if (c.move.Length > 0 && string.IsNullOrEmpty(move?.activeAction)) continue;
                yield return new BoundCommand { Move = move, Binding = c, Key = key, Source = special.name,
                    Name = c.label.Length > 0 ? c.label : move?.name ?? special.name, Slot = move?.activeAction ?? c.slot };
            }
        }

        internal static IEnumerable<CustomSkillDef> LearnedMoves(bool left)
            => Commands(left).Where(x => x.Move != null).Select(x => x.Move).Distinct().OrderBy(d => d.id, StringComparer.Ordinal);

        private static bool CommandEnabled(CombatActionController actor, BoundCommand cmd, int round)
        {
            if (cmd.Key.StartsWith("@skill:", StringComparison.Ordinal)
                && SkillRuleSealed(SideOf(actor), cmd.Key.Substring(7), round)) return false;
            if (cmd.Move != null && cmd.Binding != cmd.Move.command)
            {
                string required = cmd.Move.command.cond;
                if (!string.IsNullOrWhiteSpace(required) && !ConditionMet(actor, required.Trim(), false, actor)) return false;
            }
            string cond = cmd.Binding.cond;
            return string.IsNullOrWhiteSpace(cond) || ConditionMet(actor, cond.Trim(), false, actor);
        }

        internal static BoundCommand PrimaryCommand(CombatActionController owner, CombatActionType action, int round,
            string selected = null, bool auto = false)
        {
            if (owner == null || owner.IsDead || owner.IsAutoAction() || action == CombatActionType.無動作) return null;
            BoundCommand best = null;
            int count = 0;
            foreach (var cmd in Commands(IsLeftCtl(owner)))
            {
                if (!MatchesAction(cmd.Slot, action) || (cmd.Binding.separate && selected == null && !auto)) continue;
                if (selected != null && (cmd.Move?.id ?? "") != selected) continue;
                if (!CommandEnabled(owner, cmd, round)) continue;
                if (cmd.Move != null && selected == null && !MoveReadyCore(owner, cmd.Move, round)) continue;
                count++;
                if (best == null || cmd.Binding.priority > best.Binding.priority
                    || (cmd.Binding.priority == best.Binding.priority && string.CompareOrdinal(cmd.Key, best.Key) < 0)) best = cmd;
            }
            if (best != null) best.Count = count;
            return best;
        }

        internal static bool MoveReady(CombatActionController owner, CustomSkillDef def, int round)
        {
            if (!MoveReadyCore(owner, def, round)) return false;
            return Commands(IsLeftCtl(owner)).Any(c => c.Move == def && CommandEnabled(owner, c, round));
        }

        private static bool MoveReadyCore(CombatActionController owner, CustomSkillDef def, int round)
        {
            if (def == null || string.IsNullOrEmpty(def.id) || def.id.Length > 256 || owner == null || owner.IsDead || owner.IsAutoAction() || def.rules == null) return false;
            var action = MoveAction(def.activeAction, owner);
            if (action == CombatActionType.無動作 || !MoveUsable(owner, action, def.staminaCost)) return false;
            string side = SideOf(owner);
            if (MoveWait(owner, def, round) > 0 || SkillRuleSealed(side, def.id, round)) return false;
            if (def.Direct)
            {
                if (def.extraHits.Count >= CustomSkillDef.MaxHits) return false;
                for (int i = 0; i <= def.extraHits.Count; i++)
                    if (!DamageFor(owner, def, i, out _)) return false;
                return true;
            }
            for (int i = 0; i < def.rules.Length; i++)
            {
                var st = def.rules[i];
                if (st == null || st.when != "cast" || !SkillRuleCore.IsRuleOp(st.op) || st.chance <= 0) continue;
                if (!SkillRuleCore.Ready(_skillRuleLastRound, side + "|" + def.id + "|" + i, round, st.cooldown)) continue;
                if (string.IsNullOrWhiteSpace(st.cond) || ConditionMet(owner, st.cond.Trim(), false, owner)) return true;
            }
            return false;
        }

        private static bool DamageFor(CombatActionController owner, CustomSkillDef def, int segment, out int damage)
        {
            bool left = IsLeftCtl(owner);
            var build = left ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild);
            int level = Math.Max(1, ArenaData.ActiveCustomSkills(build).FirstOrDefault(x => x.Key == def).Value);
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
            return MoveFormula.Evaluate(segment == 0 ? def.damageFormula : def.extraHits[segment - 1].damageFormula, Read, out damage);
        }

        private static bool Counters(CustomSkillDef def, CombatActionType foeAction, string foeMove)
        {
            if (def.counterSkill.Length > 0 && !string.IsNullOrEmpty(foeMove)
                && SkillRuleCore.NormalizeSkillId(def.counterSkill) == foeMove) return true;
            return MatchesAction(def.counterAction, foeAction);
        }

        private static bool MatchesAction(string key, CombatActionType action)
        {
            if (string.IsNullOrEmpty(key) || action == CombatActionType.無動作) return false;
            if (key == "ultimate")
                return action == CombatActionType.絕招1 || action == CombatActionType.絕招2 || action == CombatActionType.絕招3;
            return MoveAction(key, null) == action;
        }

        // 统一取施放前快照。每方、每段的命中与暴击各占一个固定位置，前一段落空不改变后续抽取。
        internal static MoveStrike[] MoveOutcome(CombatActionController owner, string id, int? seed, bool host,
            CombatActionType foeAction, string foeMove)
        {
            if (string.IsNullOrEmpty(id)) return Array.Empty<MoveStrike>();
            var def = ArenaData.GetCustomSkill(ArenaData.CustomSkillKey(id));
            if (def == null || !def.Direct) return Array.Empty<MoveStrike>();
            bool counter = Counters(def, foeAction, foeMove);
            int Roll(int offset) => seed.HasValue ? NetBattle.RuleRoll(seed.Value, (host ? 58000 : 58100) + offset, 100)
                : UnityEngine.Random.Range(0, 100);
            var hits = new MoveStrike[1 + def.extraHits.Count];
            for (int i = 0; i < hits.Length; i++)
            {
                if (!DamageFor(owner, def, i, out int amount)) throw new InvalidOperationException("招式公式无效 " + id);
                var part = i == 0 ? null : def.extraHits[i - 1];
                if (!SkillRuleCore.ChancePass(part?.hitChance ?? def.hitChance, Roll(i * 2)))
                {
                    hits[i] = new MoveStrike(MoveFormula.Miss);
                    continue;
                }
                int rate = part?.critChance ?? def.critChance;
                bool crit = rate > 0 && SkillRuleCore.ChancePass(rate, Roll(i * 2 + 1));
                long scaled = (long)amount * (crit ? def.critPercent : 100) * (counter ? def.counterPercent : 100);
                hits[i] = new MoveStrike((int)Math.Min(MoveFormula.MaxDamage, (scaled + 5000) / 10000), crit, counter);
            }
            return hits;
        }

        internal static bool ValidOutcome(string id, MoveStrike[] outcome,
            CombatActionType foeAction = CombatActionType.無動作, string foeMove = "")
        {
            int count = outcome?.Length ?? 0;
            if (string.IsNullOrEmpty(id)) return count == 0;
            var def = ArenaData.GetCustomSkill(ArenaData.CustomSkillKey(id));
            if (def == null || string.IsNullOrEmpty(def.activeAction)) return false;
            if (!def.Direct) return count == 0;
            if (count != 1 + def.extraHits.Count || count > CustomSkillDef.MaxHits) return false;
            bool counter = Counters(def, foeAction, foeMove);
            for (int i = 0; i < count; i++)
            {
                var part = i == 0 ? null : def.extraHits[i - 1];
                int chance = part?.hitChance ?? def.hitChance, crit = part?.critChance ?? def.critChance;
                var hit = outcome[i];
                if (hit.Damage == MoveFormula.Miss)
                {
                    if (chance == 100 || hit.Critical || hit.Counter) return false;
                }
                else if (hit.Damage < 0 || hit.Damage > MoveFormula.MaxDamage || chance == 0
                    || hit.Counter != counter || (hit.Critical ? crit == 0 : crit == 100)) return false;
            }
            return true;
        }

        // 绝招档位以房主裁定为准，客端不按尚未同步的气力重选。
        internal static bool MatchesMove(bool left, string id, CombatActionType action)
        {
            if (string.IsNullOrEmpty(id)) return true;
            var def = LearnedMoves(left).FirstOrDefault(d => d.id == id);
            return def != null && MatchesAction(def.activeAction, action);
        }

        // 只允许已学会、符合本轮最终动作的招式。自动模式按优先级、编号选一招。
        internal static string SelectMove(CombatActionController owner, bool left, CombatActionType action,
            int round, bool manual, string requested)
        {
            if (action == CombatActionType.無動作 || (manual && string.IsNullOrEmpty(requested))) return "";
            if (!manual) return PrimaryCommand(owner, action, round, auto: true)?.Move?.id ?? "";
            foreach (var def in LearnedMoves(left))
                if (def.id == requested && MoveAction(def.activeAction, owner) == action
                    && MoveReady(owner, def, round)) return def.id;
            return "";
        }

        // 原版按键、手柄、鼠标均进入 CombatManager.Action。联机提交已交换的指令不能再选一次。
        internal static bool RouteCommand(CombatManager m, ref CombatActionType action)
        {
            if (!_battlePrepared || m == null || m.PlayerAction == null || NetBattle.SubmitPending) return true;
            bool online = NetSession.InBattle;
            if (online ? !NetBattle.LocalManualSide : !ManualMode) return true;
            if (!online && _manualMoveRound == m.CurrentRounds) return _explicitMove;
            if (action == CombatActionType.絕招1) action = m.PlayerAction.GetCurrentUltimateLevel();
            var cmd = PrimaryCommand(m.PlayerAction, action, m.CurrentRounds);
            if (cmd?.Move == null) return true;
            if (online)
            {
                NetBattle.LocalPick(action, cmd.Move.id);
                return false;
            }
            _manualMoveRound = m.CurrentRounds;
            _manualMove = cmd.Move.id;
            return true;
        }

        internal static void ChooseOriginal(CombatManager m, CombatActionType action)
        {
            if (m == null || !ActionUsable(m.PlayerAction, action)) return;
            if (NetSession.InBattle)
            {
                if (NetBattle.WaitingPick) NetBattle.LocalPick(action);
                return;
            }
            if (!ManualMode || !ActionPanelVisible() || _manualMoveRound == m.CurrentRounds) return;
            _manualMoveRound = m.CurrentRounds;
            _manualMove = "";
            SubmitExplicitMove(m, action);
        }

        internal static string ResolvedCommand(CombatActionController actor, CombatActionType action)
        {
            if (!_battlePrepared || actor == null || action == CombatActionType.無動作
                || _movesResolvedRound != CombatManager.Instance?.CurrentRounds) return "";
            return IsLeftCtl(actor) ? _resolvedMoveL : _resolvedMoveR;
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
            SubmitExplicitMove(m, action);
        }

        private static void SubmitExplicitMove(CombatManager m, CombatActionType action)
        {
            _explicitMove = true;
            try { m.Action(action); }
            catch { _manualMoveRound = -1; _manualMove = ""; throw; }
            finally { _explicitMove = false; }
        }

        internal static bool DirectMove(CombatActionController owner)
            => CurrentMove(owner)?.Skill.Direct == true;

        internal static IEnumerator PlayStrike(CombatActionController owner, CombatActionController target)
        {
            var move = CurrentMove(owner);
            if (move == null || move.Played || owner.IsDead || target.IsDead) yield break;
            move.Played = true;
            var result = owner.CurrentActionResult;
            string animation = move.Skill.animation;
            if (string.IsNullOrEmpty(animation))
                animation = result.Action == CombatActionType.暗器 ? "weapon"
                    : move.Skill.activeAction.StartsWith("ultimate", StringComparison.Ordinal) ? "ultimate" : "attack";
            bool left = IsLeftCtl(owner);
            var build = left ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild);
            bool anyHit = false;
            int total = 0;
            try
            {
                for (int i = 0; i < move.Outcome.Length && !owner.IsDead && !target.IsDead; i++)
                {
                    var part = move.Outcome[i];
                    bool hit = part.Damage >= 0;
                    int delta = hit ? -part.Damage : 0;
                    result.IsHit = hit;
                    owner.SetCurrentTotalDamage(delta);
                    StrikeNotice = (left ? "左方 · " : "右方 · ") + move.Skill.name + "   " + (i + 1) + "/" + move.Outcome.Length
                        + (hit ? "   伤害 " + part.Damage : "   未命中") + (part.Critical ? "   暴击" : "") + (part.Counter ? "   克制" : "");
                    Plugin.Log.LogInfo("[move] " + move.Skill.id + " " + animation + " " + StrikeNotice);
                    // 原版动画事件负责扣血。每段只播放一次，未命中仍显示闪避。
                    if (animation == "weapon") yield return owner.Character.Weapon(delta, hit, "");
                    else if (animation == "ultimate") yield return owner.Character.Ultimate(new[] { delta }, hit, "");
                    else yield return owner.Character.Attack(new[] { delta }, hit, "");
                    yield return target.TriggerEffectAfterAttacked();
                    if (!hit) continue;
                    anyHit = true;
                    total += delta;
                    RunSkillRulesCore(owner, build, "movehit", move.Skill.id, 0, i);
                    if (part.Critical) RunSkillRulesCore(owner, build, "movecrit", move.Skill.id, 0, i);
                    if (part.Counter) RunSkillRulesCore(owner, build, "movecounter", move.Skill.id, 0, i);
                }
            }
            finally { StrikeNotice = ""; }
            // 回合级的命中规则看整招，不能被最后一次闪避覆盖。
            result.IsHit = anyHit;
            owner.SetCurrentTotalDamage(total);
        }

        internal static void ResolveActiveMoves(CombatManager m, CombatActionResult left, CombatActionResult right)
        {
            if (!_battlePrepared || m == null || _movesResolvedRound == m.CurrentRounds) return;
            int round = m.CurrentRounds;
            _resolvedMoveL = _resolvedMoveR = "";
            string l, r;
            MoveStrike[] leftResult, rightResult;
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
                leftResult = MoveOutcome(m.PlayerAction, l, null, true, right?.Action ?? CombatActionType.無動作, r);
                rightResult = MoveOutcome(m.EnemyAction, r, null, false, left?.Action ?? CombatActionType.無動作, l);
            }
            // 名称也取扣气前的快照，跨境界后不会在亮招时变回原名。
            _resolvedMoveL = PrimaryCommand(m.PlayerAction, left?.Action ?? CombatActionType.無動作, round, l)?.Name ?? "";
            _resolvedMoveR = PrimaryCommand(m.EnemyAction, right?.Action ?? CombatActionType.無動作, round, r)?.Name ?? "";
            _movesResolvedRound = round;
            void Prepare(bool player, string id, MoveStrike[] outcome)
            {
                if (string.IsNullOrEmpty(id)) return;
                var ctl = player ? m.PlayerAction : m.EnemyAction;
                var def = LearnedMoves(player).First(d => d.id == id);
                Moves[ctl] = new MoveExecution { Skill = def, Outcome = outcome };
                MoveUsed[SideOf(ctl) + "|" + def.id] = round;
                if (def.staminaCost > 0) DeltaCustomCurrent(ctl, -def.staminaCost, false);
                if (player && _resolvedMoveL.Length == 0) _resolvedMoveL = def.name;
                if (!player && _resolvedMoveR.Length == 0) _resolvedMoveR = def.name;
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
