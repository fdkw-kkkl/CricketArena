using System;
using System.Collections.Generic;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.29.44：自制技能的「战斗规则」。每条规则在指定战斗事件上检查条件、概率与冷却，
    /// 可以改数值/回复/造成伤害/挂词条或助战，也可以触发另一条自制技能或移除效果/封印技能。
    /// </summary>
    public static partial class ArenaRuntime
    {
        private static readonly Dictionary<string, int> _skillRuleLastRound = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> _skillRuleSealUntil = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> _ruleRollCounts = new Dictionary<string, int>();
        private static int _rollRound = -1;

        // 两端镜像摆位，同一事件始终先房主、后客端。单机保持左先右后。
        private static bool FirstIsLeft => !(NetSession.InBattle && NetSession.IsClient);

        private static void EachCombatSide(CombatManager m, Action<CombatActionController, FighterBuild, bool> visit)
        {
            bool first = FirstIsLeft;
            for (int n = 0; n < 2; n++)
            {
                bool left = n == 0 ? first : !first;
                visit(left ? m.PlayerAction : m.EnemyAction, left ? LeftBuild : RightBuild, left);
            }
        }

        internal static void ResetSkillRulesRuntime()
        {
            ResetActiveMoves();
            _skillRuleLastRound.Clear();
            _skillRuleSealUntil.Clear();
            _ruleRollCounts.Clear();
            _rollRound = -1;
        }

        internal static void RunSkillRulesOnPrepared()
        {
            if (!_battlePrepared) return;
            var m = CombatManager.Instance;
            if (m == null) return;
            EachCombatSide(m, (ctl, build, left) => RunSkillRules(ctl, build, "add"));
        }

        internal static void RunSkillRules(CombatActionController ctl, FighterBuild build, string when)
        {
            if (!_battlePrepared || ctl == null) return;
            var m = CombatManager.Instance;
            if (m == null || (ctl != m.PlayerAction && ctl != m.EnemyAction)) return;
            bool left = IsLeftCtl(ctl);
            var b = left ? (_effectsL ?? build ?? LeftBuild) : (_effectsR ?? build ?? RightBuild);
            RunSkillRulesCore(ctl, b, when, null, 0);
        }

        private static void RunSkillRulesCore(CombatActionController owner, FighterBuild build, string when, string onlySkillId, int depth, int segment = -1)
        {
            if (owner == null || build == null || string.IsNullOrEmpty(when)) return;
            string side = SideOf(owner);
            int round = RoundNow();
            // 词条临时授招只运行该次招式的施放和命中规则，不把被动和属性写进角色。
            var current = depth == 0 && !string.IsNullOrEmpty(onlySkillId) ? CurrentMove(owner)?.Skill : null;
            IEnumerable<KeyValuePair<CustomSkillDef, int>> skills = current != null && current.id == onlySkillId
                ? new[] { new KeyValuePair<CustomSkillDef, int>(current, 1) } : ArenaData.ActiveCustomSkills(build);
            foreach (var pair in skills)
            {
                var def = pair.Key;
                if (def == null || def.rules == null || def.rules.Length == 0) continue;
                if (!string.IsNullOrEmpty(onlySkillId) && !string.Equals(def.id, onlySkillId, depth == 0 ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase)) continue;
                for (int i = 0; i < def.rules.Length; i++)
                {
                    if (SkillRuleSealed(side, def.id, round)) break;
                    var st = def.rules[i];
                    if (st == null) continue;
                    if (!SkillRuleCore.IsRuleWhen(st.when) || !SkillRuleCore.IsRuleOp(st.op)) continue;
                    if (!string.Equals((st.when ?? "").Trim(), when, StringComparison.OrdinalIgnoreCase)) continue;
                    if (when == "round" && !SkillRuleCore.EveryReady(round, st.every)) continue;
                    string cond = (st.cond ?? "").Trim();
                    if (cond.Length > 0 && !ConditionMet(owner, cond, when == "hurt", owner)) continue;
                    string cdKey = side + "|" + def.id + "|" + i;
                    if (!SkillRuleCore.Ready(_skillRuleLastRound, cdKey, round, st.cooldown)) continue;
                    var tgt = ResolveCustomTarget(owner, st.target);
                    if (tgt == null) continue;
                    string source = "K" + side + "|" + def.id + "|" + i;
                    string op = (st.op ?? "").Trim().ToLowerInvariant();
                    // 4.29.47：先确认 trigger 目标确实能运行，再决定概率和记冷却。
                    // 否则递归到上限的断链、空 key 或已封印/不存在的目标也会白白进入冷却。
                    string targetId = "";
                    FighterBuild targetBuild = null;
                    if (op == "trigger")
                    {
                        if (!SkillRuleCore.CanDescend(depth))
                        {
                            Plugin.Log.LogWarning("[skillrule] 触发链超过 " + SkillRuleCore.MaxDepth + " 层，已停止：" + def.id + " -> " + st.key);
                            continue;
                        }
                        targetId = SkillRuleCore.NormalizeSkillId(st.key);
                        if (targetId.Length == 0) continue;
                        var m = CombatManager.Instance;
                        if (m == null) continue;
                        bool targetLeft = IsLeftCtl(tgt);
                        targetBuild = targetLeft ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild);
                        bool sealedNow;
                        bool hasRules = SkillRuleTargetReady(targetBuild, targetId, round, targetLeft, out sealedNow);
                        if (!SkillRuleCore.TriggerReady(depth, targetId, m != null, hasRules, sealedNow)) continue;
                    }
                    // 每段命中规则使用固定抽取位置，不受本地其他被动触发次数影响。
                    if (segment >= 0 && NetSession.InBattle && NetSession.TryGetRoundSeed(round, out int moveSeed))
                    {
                        bool host = IsLeftCtl(owner) != NetSession.IsClient;
                        int serial = (host ? 60000 : 160000) + segment * 10000 + i;
                        if (!SkillRuleCore.ChancePass(st.chance, NetBattle.RuleRoll(moveSeed, serial, 100))) continue;
                    }
                    else if (!SkillRuleChancePass(st.chance, owner, "skill", def.id, i, round)) continue;
                    _skillRuleLastRound[cdKey] = round;
                    if (op == "trigger")
                    {
                        Plugin.Log.LogInfo("[skillrule] " + def.id + "[" + st.when + "] 触发技能 " + targetId + " @ " + SideOf(tgt));
                        RunSkillRulesCore(tgt, targetBuild, "cast", targetId, depth + 1);
                    }
                    else if (op == "remove")
                    {
                        RemoveSkillRuleEffect(tgt, st.key ?? "", st.duration, source, def.id);
                    }
                    else if (op == "effect")
                    {
                        ApplyCustomRuleEffect(tgt, def.id, (st.key ?? "").Trim(), st.duration, source);
                    }
                    else if (op == "stat" || op == "heal" || op == "stamina" || op == "damage")
                    {
                        ApplyCustomStep(owner, tgt, def.id, st, source);
                    }
                }
            }
        }

        private static bool SkillRuleTargetReady(FighterBuild build, string targetId, int round, bool left, out bool sealedNow)
        {
            sealedNow = false;
            if (build == null || string.IsNullOrEmpty(targetId)) return false;
            foreach (var pair in ArenaData.ActiveCustomSkills(build))
            {
                var def = pair.Key;
                if (def == null || def.rules == null || def.rules.Length == 0) continue;
                if (!string.Equals(def.id, targetId, StringComparison.OrdinalIgnoreCase)) continue;
                sealedNow = SkillRuleSealed(left ? "L" : "R", def.id, round);
                return SkillRuleCore.HasRunnableRule(def.rules, "cast", round);
            }
            return false;
        }

        // 每个角色、回合、规则各有独立抽取次数。一次额外受击不会错位后面所有人的概率。
        private static bool SkillRuleChancePass(int chance, CombatActionController owner, string kind, string id, int index, int round)
        {
            int c = SkillRuleCore.ClampChance(chance);
            if (c >= 100) return true;
            if (c <= 0) return false;
            if (!NetSession.InBattle) return SkillRuleCore.RollPass(c);
            if (!NetSession.TryGetRuleSeed(out int seed)) seed = 0;
            if (_rollRound != round)
            {
                _rollRound = round;
                _ruleRollCounts.Clear();
            }
            bool host = IsLeftCtl(owner) == FirstIsLeft;
            string key = (host ? "H" : "C") + kind + "|" + id + "|" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _ruleRollCounts.TryGetValue(key, out int count);
            _ruleRollCounts[key] = count + 1;
            int serial = RulePosition(key, round, count);
            return SkillRuleCore.ChancePass(c, NetBattle.RuleRoll(seed, serial, 100));
        }

        internal static int RulePosition(string key, int round, int count)
        {
            unchecked
            {
                int value = 17;
                foreach (char ch in key) value = value * 31 + ch;
                return (value * 397 ^ round) * 397 ^ count;
            }
        }

        private static bool SkillRuleSealed(string side, string id, int round)
        {
            string key = side + "|" + (id ?? "").Trim().ToLowerInvariant();
            int until;
            if (!_skillRuleSealUntil.TryGetValue(key, out until)) return false;
            if (until == int.MaxValue || round <= until) return true;
            _skillRuleSealUntil.Remove(key);
            return false;
        }

        private static void SealSkillRules(CombatActionController tgt, string rawId, int duration)
        {
            if (tgt == null) return;
            string id = SkillRuleCore.NormalizeSkillId(rawId);
            if (id.Length == 0) return;
            string key = SideOf(tgt) + "|" + id.ToLowerInvariant();
            int until = duration > 0 ? RoundNow() + duration : int.MaxValue;
            int old;
            if (_skillRuleSealUntil.TryGetValue(key, out old) && old > until) until = old;
            _skillRuleSealUntil[key] = until;
        }

        private static void RemoveSkillRuleEffect(CombatActionController tgt, string rawKey, int duration, string source, string defId)
        {
            if (tgt == null) return;
            string key = (rawKey ?? "").Trim();
            if (key.Length == 0) return;
            bool left = IsLeftCtl(tgt);
            // 移除技能：封印其规则；duration=0 本场不再触发，>0 到回合后恢复。
            if (key.StartsWith("@skill:", StringComparison.OrdinalIgnoreCase) || ArenaData.IsCustomSkill(key))
            {
                SealSkillRules(tgt, key, duration);
                Plugin.Log.LogInfo("[skillrule] " + defId + " 封印技能 " + SkillRuleCore.NormalizeSkillId(key) + "，持续 " + (duration > 0 ? duration + " 回合" : "本场"));
                return;
            }
            if (ArenaData.IsCustomSupport(key))
            {
                SuppressCustomSource(tgt, key, true, duration);
                RemoveEffectGrant(source, left, key);
                Plugin.Log.LogInfo("[skillrule] " + defId + " " + (duration > 0 ? "暂时压制" : "永久移除") + "助战 " + key);
                return;
            }
            if (ArenaData.IsCustomKey(key))
            {
                SuppressCustomSource(tgt, key, false, duration);
                RemoveEffectGrant(source, left, key);
                Plugin.Log.LogInfo("[skillrule] " + defId + " " + (duration > 0 ? "暂时压制" : "永久移除") + "自制词条 " + key);
                return;
            }
            RemoveEffectCopies(tgt, key);
            RemoveEffectGrant(source, left, key);
            Plugin.Log.LogInfo("[skillrule] " + defId + " 移除词条 " + key);
        }
    }
}
