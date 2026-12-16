using System;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    /// <summary>规则修饰符：限制赛用的出招禁令（自动出招和联机选招生效，原版强制招式优先）。</summary>
    [Flags]
    public enum ArenaRuleFlags
    {
        None = 0,
        NoUltimate = 1 << 0,   // 禁绝招
        NoBlock = 1 << 1,      // 禁备揍
        NoAttack = 1 << 2,     // 禁捅人
        NoWeapon = 1 << 3,     // 禁暗器
        NoTalk = 1 << 4,       // 禁嘴攻
        OnlyTalk = 1 << 5,     // 只准嘴攻（其它全禁）
        OnlyAttack = 1 << 6,   // 只准捅人（其它全禁，裸拳局）
        Rotation = 1 << 7
    }

    public static partial class ArenaRuntime
    {
        /// <summary>当前规则（0 = 无限制）。界面里的开关会写进 ui.cfg。</summary>
        // 房间临时值与本地偏好分离。保存界面设置时只写 Local，不把房主偏好写进客端。
        internal sealed class RuleSettings
        {
            internal ArenaRuleFlags Rules;
            internal int RoundLimit, ChainHeal;
            internal int MaxTalentSlots = 32, MaxSpecialCopies = 3, MaxSupports = 3;
        }

        internal static readonly RuleSettings Local = new RuleSettings();
        private static RuleSettings _hostRules;
        private static RuleSettings CurrentRules { get { return _hostRules ?? Local; } }
        public static ArenaRuleFlags Rules { get { return CurrentRules.Rules; } set { Local.Rules = value; } }
        public static int RoundLimit { get { return CurrentRules.RoundLimit; } set { Local.RoundLimit = value; } }
        public static int ChainHeal { get { return CurrentRules.ChainHeal; } set { Local.ChainHeal = value; } }
        public static int MaxTalentSlots { get { return CurrentRules.MaxTalentSlots; } set { Local.MaxTalentSlots = value; } }
        public static int MaxSpecialCopies { get { return CurrentRules.MaxSpecialCopies; } set { Local.MaxSpecialCopies = value; } }
        public static int MaxSupports { get { return CurrentRules.MaxSupports; } set { Local.MaxSupports = value; } }


        public static bool HasRules { get { return Rules != ArenaRuleFlags.None; } }

        public static void SetRules(ArenaRuleFlags flags)
        {
            if (NetSession.IsClient) return;
            Rules = flags;
            ConfigStatus = HasRules ? ("规则：" + RulesLabel()) : "规则：无限制";
            try { UiTheme.SaveSettings(); } catch { }
            Plugin.Log.LogInfo("[arena] 规则修饰符 = " + RulesLabel());
        }

        // ---------------------------------------------------------------
        // 4.23.40 限时决胜：打到第 N 回合还没人倒下，就按剩余血量百分比判胜。
        // 只判一次；判完让输的一方「被打死」走原版结算，连战 / 锦标赛的
        // 血量继承与结算逻辑都不用改。
        // ---------------------------------------------------------------


        public static readonly int[] RoundLimitList = { 0, 20, 30, 50, 100 };

        public static string RoundLimitLabel()
        {
            return RoundLimit <= 0 ? "不限" : (RoundLimit + " 回合");
        }

        public static void SetRoundLimit(int round)
        {
            if (NetSession.IsClient) return;
            RoundLimit = Mathf.Clamp(round, 0, 999);
            ConfigStatus = "\u2060" + "回合上限：" + RoundLimitLabel()
                + (RoundLimit > 0 ? "（到点按剩余血量百分比判胜）" : "");
            try { UiTheme.SaveSettings(); } catch { }
            Plugin.Log.LogInfo("[arena] round limit = " + RoundLimit);
        }

        public static void ApplyPeerExtras(int flags, int roundLimit, int chainHeal, int slots, int copies, int supports)
        {
            _hostRules = new RuleSettings {
                Rules = (ArenaRuleFlags)(flags & 255),
                RoundLimit = Mathf.Clamp(roundLimit, 0, 999),
                ChainHeal = Mathf.Clamp(chainHeal, 0, 100),
                MaxTalentSlots = Mathf.Clamp(slots, 16, 64),
                MaxSpecialCopies = Mathf.Clamp(copies, 1, 9),
                MaxSupports = Mathf.Clamp(supports, 0, 8)
            };
            ArenaOverlay.SyncRoundLimitBox(RoundLimit);
            ArenaOverlay.MarkDirty();
            ConfigStatus = "\u2060房主规则　" + RulesLabel() + "・" + RoundLimitLabel() + "・" + ChainHealLabel()
                + "・技能 " + MaxTalentSlots + "・词条 " + MaxSpecialCopies + "・助战 " + MaxSupports;
            Plugin.Log.LogInfo("[net] " + ConfigStatus);
        }

        internal static void ClearPeerExtras()
        {
            if (_hostRules == null) return;
            _hostRules = null;
            ArenaOverlay.SyncRoundLimitBox(RoundLimit);
            ArenaOverlay.MarkDirty();
            ConfigStatus = "已恢复本地规则和上限";
        }

        // ---------------------------------------------------------------
        // 4.23.91 两场之间回血：小队赛 / 连战里，上一场留下的人进下一场之前
        // 按设定的比例回血（0 = 保持残血，与旧版一致）。
        // ---------------------------------------------------------------


        public static string ChainHealLabel()
        {
            // 4.23.94：以前 0<x<100 一律显示「回一半」，实际是按 ChainHeal/100 算，能设 80% 却写「回一半」。
            if (ChainHeal <= 0) return "不回血";
            if (ChainHeal >= 100) return "回满";
            if (ChainHeal == 50) return "回一半";
            return "回 " + ChainHeal + "%";
        }

        public static void SetChainHeal(int pct)
        {
            if (NetSession.IsClient) return;
            ChainHeal = Mathf.Clamp(pct, 0, 100);
            ConfigStatus = "\u2060两场之间：" + ChainHealLabel() + "（小队赛第 1 场打完进第 2 场时）";
            try { UiTheme.SaveSettings(); } catch { }
            Plugin.Log.LogInfo("[arena] chain heal = " + ChainHeal);
        }

        /// <summary>4.23.91：把残血按设定比例回一点；ChainHeal &lt;= 0 时原样返回。</summary>
        public static int ChainHealHp(int hp, int max)
        {
            int h = Mathf.Max(1, hp);
            if (ChainHeal <= 0 || max <= h) return h;
            int add = Mathf.RoundToInt((max - h) * (ChainHeal / 100f));
            return Mathf.Clamp(h + add, 1, max);
        }

        private static bool _limitJudged;

        public static void ResetRoundLimit()
        {
            _limitJudged = false;
        }

        /// <summary>每个新回合调一次：超过上限就按血量百分比判一次胜负，然后让输的一方倒下。</summary>
        public static void CheckRoundLimit(int round)
        {
            if (RoundLimit <= 0 || _limitJudged || !Fighting) return;
            if (round <= RoundLimit) return;
            // 4.29.12：联机时只由房主判（客端等房主发来的「本局结束」）—— 以前两边各按本机的血量百分比算，判出来的人可能不一样
            if (NetSession.InBattle && !NetSession.IsHost) return;
            var m = CombatManager.Instance;
            if (m == null) return;
            var l = m.PlayerAction;
            var r = m.EnemyAction;
            if (l == null || r == null || l.IsDead || r.IsDead) return;
            _limitJudged = true;
            int maxL = Mathf.Max(1, l.Stat.MaxHealthValue);
            int maxR = Mathf.Max(1, r.Stat.MaxHealthValue);
            int hpL = Mathf.Max(0, l.Stat.CurrentHealth);
            int hpR = Mathf.Max(0, r.Stat.CurrentHealth);
            // 只在显示时舍入。比例相同再比剩余血量，完全相同沿用左胜。
            long lhs = (long)hpL * maxR, rhs = (long)hpR * maxL;
            bool leftWins = lhs > rhs || (lhs == rhs && hpL >= hpR);
            string pctL = (100d * hpL / maxL).ToString("0.###");
            string pctR = (100d * hpR / maxR).ToString("0.###");
            var loser = leftWins ? r : l;
            string text = "回合上限 " + RoundLimit + " 已到：左 " + pctL + "% / 右 " + pctR
                + "%，判" + (leftWins ? "左" : "右") + "胜";
            ConfigStatus = "\u2060" + text;
            Plugin.Log.LogInfo("[arena] " + text);
            try
            {
                int dmg = Mathf.Max(1, loser.Stat.CurrentHealth);
                loser.StartCoroutine(loser.ModifyHealth(-dmg));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[arena] 限时决胜判负失败：" + e);
            }
        }

        /// <summary>界面上的规则名（顺序固定，方便按钮显示）。</summary>
        public static readonly ArenaRuleFlags[] RuleList =
        {
            ArenaRuleFlags.NoUltimate,
            ArenaRuleFlags.NoBlock,
            ArenaRuleFlags.NoAttack,
            ArenaRuleFlags.NoWeapon,
            ArenaRuleFlags.NoTalk,
            ArenaRuleFlags.OnlyTalk,
            ArenaRuleFlags.OnlyAttack,
            ArenaRuleFlags.Rotation
        };

        public static string RuleName(ArenaRuleFlags f)
        {
            switch (f)
            {
                case ArenaRuleFlags.NoUltimate: return "禁绝招";
                case ArenaRuleFlags.NoBlock: return "禁备揍";
                case ArenaRuleFlags.NoAttack: return "禁捅人";
                case ArenaRuleFlags.NoWeapon: return "禁暗器";
                case ArenaRuleFlags.NoTalk: return "禁嘴攻";
                case ArenaRuleFlags.OnlyTalk: return "只准嘴攻";
                case ArenaRuleFlags.OnlyAttack: return "只准捅人";
                case ArenaRuleFlags.Rotation: return "轮流封招";
                default: return "无限制";
            }
        }

        public static string RulesLabel()
        {
            if (Rules == ArenaRuleFlags.None) return "无限制";
            var parts = new System.Collections.Generic.List<string>();
            for (int i = 0; i < RuleList.Length; i++)
            {
                if ((Rules & RuleList[i]) != 0)
                {
                    if (RuleList[i] == ArenaRuleFlags.OnlyTalk) return "只准嘴攻";
                    if (RuleList[i] == ArenaRuleFlags.OnlyAttack) return "只准捅人";
                    parts.Add(RuleName(RuleList[i]));
                }
            }
            return string.Join("・", parts);
        }

        private static readonly ArenaRuleFlags[] Cycle = {
            ArenaRuleFlags.NoTalk, ArenaRuleFlags.NoAttack, ArenaRuleFlags.NoBlock,
            ArenaRuleFlags.NoWeapon, ArenaRuleFlags.NoUltimate
        };

        internal static ArenaRuleFlags BanAtRound(int round)
        {
            return Cycle[(Mathf.Max(1, round) - 1) % Cycle.Length];
        }

        internal static string RotationHint(int round)
        {
            int r = Mathf.Max(1, round);
            return "本轮" + RuleName(BanAtRound(r)) + " · 下轮" + RuleName(BanAtRound(r + 1));
        }

        public static bool IsActionBanned(CombatActionType action)
        {
            var mask = Rules;
            if (mask == ArenaRuleFlags.None) return false;
            if ((mask & ArenaRuleFlags.Rotation) != 0)
            {
                var manager = CombatManager.Instance;
                mask = BanAtRound(manager == null ? 1 : manager.CurrentRounds);
            }
            bool onlyTalk = (mask & ArenaRuleFlags.OnlyTalk) != 0;
            bool onlyAttack = (mask & ArenaRuleFlags.OnlyAttack) != 0;
            switch (action)
            {
                case CombatActionType.嘴砲:
                    return onlyAttack || (mask & ArenaRuleFlags.NoTalk) != 0;
                case CombatActionType.捅人:
                    return onlyTalk || (mask & ArenaRuleFlags.NoAttack) != 0;
                case CombatActionType.暗器:
                    return onlyTalk || onlyAttack || (mask & ArenaRuleFlags.NoWeapon) != 0;
                case CombatActionType.備揍:
                    return onlyTalk || onlyAttack || (mask & ArenaRuleFlags.NoBlock) != 0;
                case CombatActionType.無動作:
                    return false;
                default:
                    // 絕招1/2/3 都是绝招
                    return onlyTalk || onlyAttack || (mask & ArenaRuleFlags.NoUltimate) != 0;
            }
        }

        /// <summary>
        /// 规则兜底：两边的自动出招挑完之后都走这里，被禁的动作按权重重新抽一个允许的。
        /// 如果规则把所有可用动作都禁了（例如只准嘴攻但没气力），就闲置一回合恢复气力。
        /// </summary>
        public static CombatActionResult ApplyRules(CombatActionResult result, CombatActionController ctl, string side)
        {
            if (result == null || ctl == null || Rules == ArenaRuleFlags.None) return result;
            if (!IsActionBanned(result.Action)) return result;
            var pick = PickWeightedAction(ctl);
            if (pick == null) pick = new CombatActionResult { Action = CombatActionType.無動作 };
            DiagTrace("rules " + side + " " + result.Action + " -> " + pick.Action);
            return pick;
        }
    }
}
