using System;
using System.Collections.Generic;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    public static partial class ArenaRuntime
    {
        // 4.29.56：词条 / 助战步骤独立冷却。每个实际堆叠层、每个步骤各自计时，
        // 避免同名来源互相吞掉触发次数，也避免把技能规则的冷却表混在一起。
        private static readonly Dictionary<string, int> _customStepLastRound = new Dictionary<string, int>();

        private static void ClearStepCooldowns(string tag)
        {
            if (_customStepLastRound.Count == 0) return;
            foreach (var key in new List<string>(_customStepLastRound.Keys))
                if (key.StartsWith(tag + "|", StringComparison.Ordinal)) _customStepLastRound.Remove(key);
        }

        private static void ApplyCustomSteps(CombatActionController owner, CustomSpecialDef def, string when, string source)
        {
            if (def == null || def.steps == null) return;
            for (int i = 0; i < def.steps.Length; i++)
            {
                var st = def.steps[i];
                if (st == null) continue;
                string w = (st.when ?? "add").Trim().ToLowerInvariant();
                if (w != when) continue;
                if (when == "round")
                {
                    int every = Mathf.Max(1, st.every);
                    if (_arenaRounds <= 0 || _arenaRounds % every != 0) continue;
                }
                var tgt = ResolveCustomTarget(owner, st.target);
                if (tgt == null) continue;
                // 4.29.47：steps.cond 以前只被读入和导出，运行时完全没判断。
                // 条件按这一步实际作用的对象判断；foe 指标仍相对效果主人 owner，与词条条件一致。
                string cond = (st.cond ?? "").Trim();
                if (cond.Length > 0 && !ConditionMet(tgt, cond, when == "hurt", owner)) continue;
                int round = RoundNow();
                string cdKey = source + "|" + i;
                if (!SkillRuleCore.Ready(_customStepLastRound, cdKey, round, st.cooldown)) continue;
                // 词条 / 助战步骤与自制技能规则共用概率判定。联机时走房主下发的共享随机流，
                // 让同一个命中 / 受击事件在双方都得到相同结果。
                if (!SkillRuleChancePass(st.chance, owner, ArenaData.CustomSupports.Contains(def) ? "support" : "special", def.id, i, round)) continue;
                if (ApplyCustomStep(owner, tgt, def.id, st, source) && st.cooldown > 0 && _customAdded.Contains(source))
                    _customStepLastRound[cdKey] = round;
            }
        }

        private static CombatActionController ResolveCustomTarget(CombatActionController owner, string target)
        {
            string t = (target ?? "self").Trim().ToLowerInvariant();
            if (t == "foe") return FoeOf(owner);
            return owner;
        }
    }
}
