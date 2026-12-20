using System;

namespace CricketArena
{
    /// <summary>
    /// 4.29.44：自制技能「战斗规则」的纯逻辑。数据校验、运行时调度和单元测试共用同一套口径。
    /// </summary>
    public static class SkillRuleCore
    {
        public const int MaxDepth = 8;

        public static readonly string[] WhenKeys = { "add", "round", "hurt", "hit", "kill", "end", "cast", "movehit", "movecrit", "movecounter" };
        public static readonly string[] WhenNames =
        {
            "开战时", "每 N 回合", "受到伤害后", "命中敌人后", "击倒敌人后", "回合结束时", "施放或被触发", "本招每段命中", "本招每段暴击", "本招克制命中"
        };

        public static readonly string[] OpKeys = { "stat", "heal", "stamina", "damage", "effect", "trigger", "remove" };
        public static readonly string[] OpNames =
        {
            "修改数值", "回复气血", "回复气力", "造成伤害", "挂词条 / 助战", "触发其他技能", "移除 / 封印"
        };

        public static readonly string[] TargetKeys = { "self", "foe" };
        public static readonly string[] TargetNames = { "自己", "对手" };

        public static string NormalizeWhen(string raw)
        {
            string v = (raw ?? "").Trim().ToLowerInvariant();
            return Array.IndexOf(WhenKeys, v) >= 0 ? v : "round";
        }

        public static bool IsRuleWhen(string raw)
        {
            return Array.IndexOf(WhenKeys, (raw ?? "").Trim().ToLowerInvariant()) >= 0;
        }

        public static string NormalizeOp(string raw)
        {
            string v = (raw ?? "").Trim().ToLowerInvariant();
            return Array.IndexOf(OpKeys, v) >= 0 ? v : "stat";
        }

        public static bool IsRuleOp(string raw)
        {
            return Array.IndexOf(OpKeys, (raw ?? "").Trim().ToLowerInvariant()) >= 0;
        }

        public static string NormalizeTarget(string raw)
        {
            string v = (raw ?? "").Trim().ToLowerInvariant();
            return v == "foe" ? "foe" : "self";
        }

        public static string NormalizeSkillId(string raw)
        {
            string v = (raw ?? "").Trim();
            if (v.StartsWith("@skill:", StringComparison.OrdinalIgnoreCase)) v = v.Substring(7).Trim();
            return v;
        }

        public static string SkillKey(string id)
        {
            string v = NormalizeSkillId(id);
            return v.Length == 0 ? "" : "@skill:" + v;
        }

        public static bool IsSelfTrigger(string ownerId, string targetId)
        {
            string a = NormalizeSkillId(ownerId);
            string b = NormalizeSkillId(targetId);
            return a.Length > 0 && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        public static bool EveryReady(int round, int every)
        {
            int n = Math.Max(1, every);
            return round > 0 && round % n == 0;
        }

        public static bool ChancePass(int chance, int roll)
        {
            if (chance >= 100) return true;
            return chance > 0 && roll >= 0 && roll < chance;
        }

        public static bool RollPass(int chance)
        {
            if (chance >= 100) return true;
            if (chance <= 0) return false;
            return ChancePass(chance, UnityEngine.Random.Range(0, 100));
        }

        /// <summary>lastRound 用 -1 表示从未触发；同一回合不能重复触发冷却规则。</summary>
        public static bool CooldownReady(int lastRound, int currentRound, int cooldown)
        {
            if (cooldown <= 0) return true;
            if (lastRound < 0) return true;
            if (currentRound < 0) return false;
            return currentRound - lastRound > cooldown;
        }

        internal static bool Ready(System.Collections.Generic.Dictionary<string, int> history,
            string key, int round, int cooldown)
        {
            return cooldown <= 0 || !history.TryGetValue(key, out var last) || CooldownReady(last, round, cooldown);
        }

        public static bool CanDescend(int depth)
        {
            return depth < MaxDepth;
        }

        /// <summary>
        /// 4.29.47：一条 trigger 是否真的具备执行条件（目标存在且未被封印、递归未越界、战斗上下文可用）。
        /// 概率与冷却都应在这之后结算，避免空目标或越界断链只留下冷却。
        /// </summary>
        public static bool TriggerReady(int depth, string normalizedTargetId, bool hasManager, bool targetHasRules, bool targetSealed)
        {
            return CanDescend(depth) && !string.IsNullOrEmpty(normalizedTargetId)
                && hasManager && targetHasRules && !targetSealed;
        }

        /// <summary>
        /// 4.29.47：目标技能是否有机会在该时机真正执行。除 when/op 合法、概率非零外，
        /// 回合类规则还需满足 EveryReady；条件、冷却和随机结果仍由运行时逐条判定。
        /// </summary>
        public static bool HasRunnableRule(CustomStep[] rules, string when, int round)
        {
            if (rules == null || string.IsNullOrEmpty(when)) return false;
            string wanted = when.Trim().ToLowerInvariant();
            for (int i = 0; i < rules.Length; i++)
            {
                var st = rules[i];
                if (st == null || !IsRuleWhen(st.when) || !IsRuleOp(st.op)) continue;
                if (!string.Equals((st.when ?? "").Trim(), wanted, StringComparison.OrdinalIgnoreCase)) continue;
                if (wanted == "round" && !EveryReady(round, st.every)) continue;
                if (ClampChance(st.chance) <= 0) continue;
                return true;
            }
            return false;
        }

        public static int ClampChance(int value)
        {
            return value < 0 ? 0 : (value > 100 ? 100 : value);
        }

        public static int ClampCooldown(int value)
        {
            return value < 0 ? 0 : (value > 99 ? 99 : value);
        }
    }
}
