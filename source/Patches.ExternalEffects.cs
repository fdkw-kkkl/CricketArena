using System;
using System.Collections;
using HarmonyLib;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    // 夏灵犀部分状态只有图标，结算由剧情关卡或固定阵营的插件回调实现。
    // 只读取斗蛐蛐本场实际挂载的状态，绝不设置剧情标记，也不替换原版状态的初始化。
    internal static class ArenaHrs
    {
        internal static CombatActionController Owner(CombatStatController stat)
        {
            if (!ArenaRuntime.KeyActive || stat == null) return null;
            var m = CombatManager.Instance;
            if (m == null) return null;
            if (m.PlayerAction?.Stat == stat) return m.PlayerAction;
            return m.EnemyAction?.Stat == stat ? m.EnemyAction : null;
        }

        internal static CombatStateEffect Active(CombatActionController actor, string key)
        {
            if (actor == null || !ArenaRuntime.KeyActive) return null;
            var m = CombatManager.Instance;
            if (m == null || (actor != m.PlayerAction && actor != m.EnemyAction)) return null;
            var effect = actor.GetEffect(key);
            return effect != null && !effect.Disable && !effect.IsRemove ? effect : null;
        }

        internal static bool Immune(CombatActionController actor)
            => Active(actor, "HRS_WL_ArtificialMonster") != null || Active(actor, "HRS_WL_Goldblood_1") != null;

        internal static bool Poison(string key) => key == "D101" || key == "D102" || key == "D103";
    }

    [HarmonyPatch(typeof(CombatStatController), "ModifyPoisonValue")]
    internal static class Patch_ArenaPoison
    {
        internal static void Prefix(CombatStatController __instance, ref int value)
        {
            if (value > 0 && ArenaHrs.Immune(ArenaHrs.Owner(__instance))) value = 0;
        }
    }

    [HarmonyPatch(typeof(CombatActionController), "AddStateEffect")]
    internal static class Patch_ArenaPoisonState
    {
        private static IEnumerator Skip() { yield break; }

        internal static bool Prefix(CombatActionController __instance, string key, ref IEnumerator __result)
        {
            if (!ArenaHrs.Poison(key) || !ArenaHrs.Immune(__instance)) return true;
            __result = Skip();
            return false;
        }
    }

    // 夏灵犀原回调已处理左侧金血。右侧持有时只调整对手的中毒伤害，保留其他比例扣血。
    [HarmonyPatch(typeof(D_Health_001), "ApplyBeforeAction")]
    internal static class Patch_ArenaGoldblood
    {
        internal static bool Prefix(CombatStateEffectParameter param, CombatCharacterType ____type,
            float ____rate, ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive || !ArenaHrs.Poison(param?.Effect?.Key) || ____rate >= 0.5f) return true;
            var m = param.CombatManager;
            var victim = ____type == CombatCharacterType.敵方 ? param.Target : param.Source;
            if (m == null || m != CombatManager.Instance || victim == null || victim != m.PlayerAction
                || ArenaHrs.Active(m.EnemyAction, "HRS_WL_Goldblood_1") == null) return true;
            int damage = Math.Max(1, Mathf.RoundToInt(victim.Stat.MaxHealth.FinalValue * ____rate));
            m.DisplayPoison(-damage, victim);
            __result = victim.ModifyHealth(-damage);
            return false;
        }
    }

    [HarmonyPatch(typeof(CombatManager), "GetTotalDamage")]
    internal static class Patch_ArenaHrsDamage
    {
        [HarmonyPriority(0)]
        internal static void Postfix(CombatActionController attacker, CombatActionController attacked, ref int __result)
        {
            if (__result <= 0 || attacked == null || attacker == attacked || !ArenaRuntime.KeyActive) return;
            if (HrsActions.Battle.DragonActive(attacker) && ArenaHrs.Active(attacked, "D203") == null)
            {
                __result = 0;
                return;
            }
            if (ArenaHrs.Active(attacker, "HRS_WL_Mercy") == null) return;
            var move = attacker.CurrentActionResult;
            if (move != null && (move.IsAttackAction() || move.IsWeaponAction())) __result = 1;
        }
    }

    // HRS 1.3.7 的银蛇公子只为 PlayerAction 计时，左侧继续用它的原始回调，避免重复扣气。
    [HarmonyPatch(typeof(CombatActionController), "ApplyEffectBeforeAction")]
    internal static class Patch_ArenaSilver
    {
        private const string Key = "HRS_Support_902";
        private static int lastRound, count;
        private static int generation;

        internal static void Reset()
        {
            lastRound = -1;
            count = 0;
            generation++;
        }

        internal static void Postfix(CombatActionController __instance, ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive || __result == null) return;
            var m = CombatManager.Instance;
            if (m == null || __instance != m.PlayerAction || ArenaHrs.Active(m.EnemyAction, Key) == null) return;
            __result = Run(__result, m, __instance, generation);
        }

        private static IEnumerator Run(IEnumerator original, CombatManager m, CombatActionController target, int battle)
        {
            yield return original;
            if (battle != generation || m == null || m != CombatManager.Instance || target == null ||
                target != m.PlayerAction || target.IsDead || lastRound == m.CurrentRounds) yield break;
            var support = ArenaHrs.Active(m.EnemyAction, Key);
            if (support == null) yield break;
            lastRound = m.CurrentRounds;
            if (++count % 3 != 0) yield break;
            var ui = support.UI;
            if (ui != null) yield return ui.Cast();
            bool Valid() => battle == generation && m != null && m == CombatManager.Instance
                && target != null && target == m.PlayerAction && ArenaRuntime.KeyActive;
            if (!Valid()) yield break;
            if (!target.IsDead && ArenaHrs.Active(m.EnemyAction, Key) == support)
            {
                yield return target.ModifyStamina(-20);
                if (Valid() && !target.IsDead) yield return target.ModifyPoisonValue(40);
                if (Valid() && !target.IsDead) yield return target.ModifyParalyzedValue(40);
            }
            if (Valid() && ui != null) yield return ui.CastFinish();
        }
    }
}
