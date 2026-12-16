using System;
using UnityEngine;
using Mortal.Combat;
using Mortal.Core;

namespace CricketArena
{
    /// <summary>
    /// 4.23.27：抗毒 / 抗麻 / 血毒 / 麻毒 四项的「战斗内漂移」守卫 + 每场开战／结束快照日志。
    ///
    /// 玩家反馈「斗蛐蛐时间长了，敌我双方的毒麻和抗毒抗麻会凭空提高」。静态检查的结论是：
    /// 游戏侧只有 CombatManager.SetPlayerStat 会在开战时按存档数值（绝对值）写一次这四个字段，
    /// 战斗中的增益走 CombatStatItem.ModifyList（不改 CombatStat 上的这四个字段），
    /// 本 MOD 的数值管线也只写绝对值、且每次 Compute 前后都做快照还原。
    /// 也就是说这四项在一场战斗里本来就该是常量。
    ///
    /// 所以这里：开战拍一次快照（并写一条能逐场比对的开战日志，含 psm 的原始值／最终值），
    /// 之后每 0.5 秒核对一次，一旦发现跟开战不一样就按快照纠正并记警告。
    /// 这样即使真有未知来源在改，也只会影响极短时间，而且日志里能看出是第几回合、从多少变成多少。
    /// </summary>
    public static partial class ArenaRuntime
    {
        private struct StatStamp
        {
            public int PoisonResist;
            public int ParalyzedResist;
            public int WeaponPoison;
            public int WeaponParalyzed;
        }

        private static StatStamp _stampL;
        private static StatStamp _stampR;
        private static bool _stampReady;
        private static float _stampNextCheck;
        private static int _stampFixes;

        private static StatStamp StampOf(CombatActionController ctl)
        {
            var s = new StatStamp();
            try
            {
                var d = ctl != null && ctl.Stat != null ? ctl.Stat.Data : null;
                if (d == null) return s;
                s.PoisonResist = d.PoisonResist;
                s.ParalyzedResist = d.ParalyzedResist;
                s.WeaponPoison = d.WeaponPoisonValue;
                s.WeaponParalyzed = d.WeaponParalyzedValue;
            }
            catch { }
            return s;
        }

        private static string StampText(StatStamp s)
        {
            return "抗毒=" + s.PoisonResist + " 抗麻=" + s.ParalyzedResist
                + " 血毒=" + s.WeaponPoison + " 麻毒=" + s.WeaponParalyzed;
        }

        /// <summary>状态栏上真正显示的毒麻（CombatStatItem 的最终值 = 基础值 + 各种增益）。</summary>
        private static string ItemText(CombatActionController ctl)
        {
            try
            {
                var st = ctl != null ? ctl.Stat : null;
                if (st == null) return "显示=-";
                int wp = st.WeaponPoisonValue != null ? st.WeaponPoisonValue.FinalValue : 0;
                int wpa = st.WeaponParalyzedValue != null ? st.WeaponParalyzedValue.FinalValue : 0;
                return "显示 血毒=" + wp + " 麻毒=" + wpa;
            }
            catch { return "显示=?"; }
        }

        private static string PsmText()
        {
            try
            {
                var psm = PlayerStatManagerData.Instance;
                if (psm == null || psm.Stats == null) return "psm=-";
                var a = psm.Stats.Get(GameStatType.抗毒);
                var b = psm.Stats.Get(GameStatType.抗麻);
                var c = psm.Stats.Get(GameStatType.毒藥);
                var d = psm.Stats.Get(GameStatType.全毒藥點數);
                return "psm 抗毒=" + (a != null ? a.Value + "/" + a.FinalValue : "-")
                    + " 抗麻=" + (b != null ? b.Value + "/" + b.FinalValue : "-")
                    + " 毒藥=" + (c != null ? c.Value + "/" + c.FinalValue : "-")
                    + " 全毒藥=" + (d != null ? d.Value + "/" + d.FinalValue : "-");
            }
            catch { return "psm=?"; }
        }

        /// <summary>开战（数值已套到双方身上）时拍快照，并写一条能逐场比对的日志。</summary>
        public static void StatGuardArm(CombatActionController l, CombatActionController r)
        {
            _stampL = StampOf(l);
            _stampR = StampOf(r);
            _stampFixes = 0;
            _stampNextCheck = Time.realtimeSinceStartup + 0.5f;
            _stampReady = l != null && r != null && l.Stat != null && r.Stat != null
                && l.Stat.Data != null && r.Stat.Data != null;
            try
            {
                Plugin.Log.LogInfo("[guard] 开战 左 " + StampText(_stampL) + "（" + ItemText(l) + "）"
                    + " ｜ 右 " + StampText(_stampR) + "（" + ItemText(r) + "） ｜ " + PsmText());
            }
            catch { }
        }

        public static void StatGuardDisarm()
        {
            _stampReady = false;
            _stampNextCheck = 0f;
        }

        /// <summary>战斗结束（结算前）再写一条，方便和开战那条对比。</summary>
        public static void StatGuardReport()
        {
            if (!_stampReady) return;
            try
            {
                var m = CombatManager.Instance;
                var l = m != null ? m.PlayerAction : null;
                var r = m != null ? m.EnemyAction : null;
                Plugin.Log.LogInfo("[guard] 结束 左 " + StampText(StampOf(l)) + "（" + ItemText(l) + "）"
                    + " ｜ 右 " + StampText(StampOf(r)) + "（" + ItemText(r) + "）"
                    + " ｜ 纠正 " + _stampFixes + " 次 ｜ " + PsmText());
            }
            catch { }
        }

        /// <summary>每帧调用（内部自己限频 0.5 秒），把这四项钉在开战时的值。</summary>
        public static void StatGuardTick()
        {
            if (!_stampReady || !Fighting || Paused || InspectOpen || GunWaiting) return;
            float now = Time.realtimeSinceStartup;
            if (now < _stampNextCheck) return;
            _stampNextCheck = now + 0.5f;
            var m = CombatManager.Instance;
            if (m == null) return;
            FixStamp(m.PlayerAction, "左", ref _stampL);
            FixStamp(m.EnemyAction, "右", ref _stampR);
        }

        private static void FixStamp(CombatActionController ctl, string tag, ref StatStamp want)
        {
            try
            {
                var d = ctl != null && ctl.Stat != null ? ctl.Stat.Data : null;
                if (d == null) return;
                int rd = CombatManager.Instance != null ? CombatManager.Instance.CurrentRounds : -1;
                if (d.PoisonResist != want.PoisonResist)
                {
                    WarnStamp(tag, "抗毒", d.PoisonResist, want.PoisonResist, rd);
                    d.PoisonResist = want.PoisonResist;
                }
                if (d.ParalyzedResist != want.ParalyzedResist)
                {
                    WarnStamp(tag, "抗麻", d.ParalyzedResist, want.ParalyzedResist, rd);
                    d.ParalyzedResist = want.ParalyzedResist;
                }
                if (d.WeaponPoisonValue != want.WeaponPoison)
                {
                    WarnStamp(tag, "血毒", d.WeaponPoisonValue, want.WeaponPoison, rd);
                    d.WeaponPoisonValue = want.WeaponPoison;
                }
                if (d.WeaponParalyzedValue != want.WeaponParalyzed)
                {
                    WarnStamp(tag, "麻毒", d.WeaponParalyzedValue, want.WeaponParalyzed, rd);
                    d.WeaponParalyzedValue = want.WeaponParalyzed;
                }
            }
            catch { }
        }

        private static void WarnStamp(string tag, string what, int from, int to, int round)
        {
            _stampFixes++;
            // 每场最多记 20 条，避免真的有来源在反复改时把日志刷爆。
            if (_stampFixes > 20) return;
            try
            {
                Plugin.Log.LogWarning("[guard] " + tag + " " + what + " " + from + " → " + to
                    + "（已按开战快照纠正，round=" + round + "）");
            }
            catch { }
        }
    }
}
