using System;
using System.Collections;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    public static partial class ArenaRuntime
    {
        /// <summary>
        /// 偏执（S148）：原版描述「当对手为夏侯兰时，毅力的次数提升3次」。
        /// 竞技场里改为无条件生效：只要配了 S148，就给持有者 +3 次「毅力」(B4104)。
        /// 毅力在游戏里是「次數」型状态：可用次数就是 CombatStateEffect.RemainRounds
        /// （触发后 TriggerEffectAfterAttacked 里 RemainRounds--，减到 0 才移除），
        /// 所以叠加没真正发生（InitCheck 不通过 / 不可重复 / 回合数为 0）时必须直接补足 RemainRounds，
        /// 只改显示次数是没用的。
        /// </summary>
        private static IEnumerator ApplyPianZhi(CombatActionController controller, FighterBuild owner, FighterBuild foe)
        {
            if (controller == null) yield break;
            if (owner?.Specials == null || !owner.Specials.Contains("S148")) yield break;

            string foeName = "";
            try
            {
                var info = foe != null ? ArenaData.GetCharacter(foe.CharId) : null;
                foeName = info?.Name ?? "";
            }
            catch { }

            bool existed = false;
            int rr0 = -1;
            try
            {
                var g0 = controller.GetEffect("B4104");
                if (g0 != null) { existed = true; rr0 = g0.RemainRounds; }
            }
            catch { }

            int added = 0;
            for (int i = 0; i < 3; i++)
            {
                IEnumerator add = null;
                try { add = controller.AddStateEffect("B4104", 0); }
                catch (Exception e) { Plugin.Log.LogWarning("[special] 偏执 追加毅力失败：" + e.Message); break; }
                if (add == null) break;
                yield return add;
                added++;
            }

            // 兜底：把可用次数补到「原本次数 + 3」
            bool fixedUp = false;
            int rr1 = -1;
            try
            {
                var ge = controller.GetEffect("B4104");
                if (ge != null)
                {
                    int baseCount = existed ? Mathf.Max(0, rr0) : 0;
                    int want = baseCount + 3;
                    if (ge.Type == CombatStateEffectType.次數)
                    {
                        if (ge.RemainRounds < want) { ge.RemainRounds = want; fixedUp = true; }
                    }
                    else if (ge.DisplayCount >= 0 && ge.DisplayCount < want)
                    {
                        ge.DisplayCount = want; fixedUp = true;
                    }
                    if (fixedUp)
                    {
                        try { if (ge.UI != null) ge.UI.UpdateEffect(); } catch { }
                    }
                    rr1 = ge.RemainRounds;
                }
            }
            catch { }

            Plugin.Log.LogInfo("[special] 偏执 生效（无条件）：对手 " + foeName
                + "，毅力次数 " + (existed ? rr0.ToString() : "无") + " → " + rr1
                + "（叠加 " + added + " 次" + (fixedUp ? "，兜底补足" : "") + "）");
        }
    }
}
