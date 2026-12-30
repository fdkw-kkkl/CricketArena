using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Mortal.Combat;

namespace CricketArena
{
    // 夏灵犀 1.3.7 只给 PlayerAction 注册这两种指令。右侧使用游戏同一套名称和气力覆盖接口。
    internal sealed class HrsActions
    {
        internal const string Fog = "HRS_WL_ChiyouFog_1";
        internal const string Debuff = "HRS_WL_ChiyouFogDebuff";
        private static readonly string[] Dragon = { null, "HRS_WL_Dragon_1", "HRS_WL_Dragon_2", "HRS_WL_Dragon_3" };
        internal static HrsActions Battle = new HrsActions();
        private int dragon, stacks;
        private bool fog, resolving;

        internal static bool Right(CombatActionController actor) => ArenaRuntime.KeyActive
            && actor != null && CombatManager.Instance?.EnemyAction == actor;

        private int Level(CombatActionController actor)
        {
            for (int i = 3; i > 0; i--)
                if (ArenaHrs.Active(actor, Dragon[i]) != null) return i;
            return 0;
        }

        internal void Refresh(CombatActionController actor, CombatActionType action)
        {
            bool block = action == CombatActionType.備揍;
            if ((!block && action != CombatActionType.暗器) || !Right(actor)) return;
            var item = actor.GetActionItem(action);
            if (item == null) return;
            int level = block ? 0 : (resolving ? dragon : Level(actor));
            string key = block ? Fog : Dragon[level];
            var source = key != null ? ArenaHrs.Active(actor, key) : null;
            if (source != null && ((resolving ? block && !fog : actor.GetStaminaLevel() < 2)
                || actor.IsActionSuppressed(action, key))) source = null;
            bool changed = false;
            void RemoveOld(string old)
            {
                if ((source != null && old == key) || !item.HasNameOverride(old)) return;
                actor.ResetActionName(action, old);
                actor.RemoveActionCostOverride(action, old);
                changed = true;
            }
            if (block) RemoveOld(Fog);
            else for (int i = 1; i <= 3; i++) RemoveOld(Dragon[i]);
            if (source != null && !item.HasNameOverride(key))
            {
                actor.SetActionName(action, source, block ? "HRS_WL_chiyou" : "HRS_WL_dragon", 0, false);
                actor.SetActionCostOverride(action, source, block ? -20 : -10, false);
                changed = true;
            }
            if (changed || source != null) item.RefreshPrimary(actor.Stat.Data.CurrentStamina);
        }

        internal IEnumerator Round(CombatManager m, CombatActionResult move, IEnumerator original)
        {
            var actor = m.EnemyAction;
            var target = m.PlayerAction;
            if (this != Battle || !Right(actor) || target == null || move == null || ArenaRuntime.CurrentMove(actor) != null)
            {
                yield return original;
                yield break;
            }
            Refresh(actor, move.Action);
            bool ready = actor.GetStaminaLevel() >= 2;
            fog = ready && move.Action == CombatActionType.備揍 && ArenaHrs.Active(actor, Fog) != null
                && actor.IsPrimaryVariant(move.Action, Fog);
            dragon = ready && move.Action == CombatActionType.暗器 ? Level(actor) : 0;
            if (dragon != 0 && !actor.IsPrimaryVariant(move.Action, Dragon[dragon])) dragon = 0;
            resolving = true;
            try
            {
                if (fog && !target.IsDead)
                {
                    if (ArenaHrs.Active(target, Debuff) == null)
                    {
                        stacks = 0;
                        yield return target.AddStateEffect(Debuff, 0);
                    }
                    if (ArenaHrs.Active(target, Debuff) != null) stacks++;
                }
                yield return original;
            }
            finally
            {
                resolving = fog = false;
                dragon = 0;
            }
        }

        internal bool DragonActive(CombatActionController attacker)
            => dragon > 0 && Right(attacker) && ArenaHrs.Active(attacker, Dragon[dragon]) != null
                && attacker.IsPrimaryVariant(CombatActionType.暗器, Dragon[dragon])
                && attacker.CurrentActionResult?.Action == CombatActionType.暗器;

        internal bool Dodge(CombatActionController target) => fog && Right(target)
            && ArenaHrs.Active(target, Fog) != null && NetBattle.SharedValue() < 0.5f;

        internal int Cut(CombatActionController actor)
        {
            if (!ArenaRuntime.KeyActive || actor == null || CombatManager.Instance?.PlayerAction != actor
                || ArenaHrs.Active(actor, Debuff) == null) return 0;
            return Math.Max(1, stacks) * 30;
        }

        internal IEnumerator Hit(CombatActionController attacker, CombatActionController target, IEnumerator original)
        {
            int extra = DragonActive(attacker) ? attacker.Stat.WeaponParalyzedValue.FinalValue : 0;
            yield return original;
            if (this != Battle || target == null || attacker == null || attacker.CurrentActionResult?.IsHit != true) yield break;
            if (extra > 0 && !target.IsDead && DragonActive(attacker))
            {
                int factor = dragon + (attacker.CurrentTotalDamage < 0 ? 0 : 1);
                yield return target.ModifyParalyzedValue(extra * factor);
            }
            if (Cut(attacker) > 0 && Right(target))
            {
                stacks = 0;
                yield return attacker.InstantlyRemoveEffectByKey(Debuff);
            }
        }
    }

    [HarmonyPatch(typeof(CombatActionController), "GetActionCost")]
    internal static class Patch_HrsCost
    {
        private static void Prefix(CombatActionController __instance, CombatActionType action)
            => HrsActions.Battle.Refresh(__instance, action);
    }

    [HarmonyPatch(typeof(CombatActionController), "ApplyEffectInitAction")]
    internal static class Patch_HrsName
    {
        private static void Postfix(CombatActionController __instance, ref IEnumerator __result)
        {
            if (__result != null && HrsActions.Right(__instance)) __result = Refresh(__instance, __result);
        }

        private static IEnumerator Refresh(CombatActionController actor, IEnumerator original)
        {
            yield return original;
            HrsActions.Battle.Refresh(actor, CombatActionType.暗器);
            HrsActions.Battle.Refresh(actor, CombatActionType.備揍);
        }
    }

    [HarmonyPatch(typeof(CombatManager), "ActionRoundHandle")]
    internal static class Patch_HrsRound
    {
        private static void Postfix(CombatManager __instance, CombatActionResult enemyActionResult, ref IEnumerator __result)
        {
            if (ArenaRuntime.KeyActive && __result != null)
                __result = HrsActions.Battle.Round(__instance, enemyActionResult, __result);
        }
    }

    [HarmonyPatch]
    internal static class Patch_HrsHit
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (string method in new[] { "AttackActionHandle", "WeaponActionHandle", "UltimateActionHandle" })
                yield return AccessTools.Method(typeof(CombatManager), method);
        }

        private static void Prefix(CombatActionController target, ref bool isHit)
        {
            if (isHit && HrsActions.Battle.Dodge(target)) isHit = false;
        }

        private static void Postfix(CombatActionController attacker, CombatActionController target, ref IEnumerator __result)
        {
            var state = HrsActions.Battle;
            if (__result != null && (state.DragonActive(attacker) || state.Cut(attacker) > 0))
                __result = state.Hit(attacker, target, __result);
        }
    }

    [HarmonyPatch]
    internal static class Patch_HrsRestore
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CombatActionController), "RestorePoisonValue");
            yield return AccessTools.Method(typeof(CombatActionController), "RestoreParalyzedValue");
        }

        internal static bool Prefix(CombatActionController __instance, MethodBase __originalMethod, ref IEnumerator __result)
        {
            int cut = HrsActions.Battle.Cut(__instance);
            if (cut == 0) return true;
            var data = __instance.Stat.Data;
            __result = __originalMethod.Name == "RestorePoisonValue"
                ? __instance.ModifyPoisonValue(-Math.Max(1, data.PoisonResist - cut))
                : __instance.ModifyParalyzedValue(-Math.Max(1, data.ParalyzedResist - cut));
            return false;
        }
    }
}
