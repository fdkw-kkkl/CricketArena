using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Mortal.Combat;

namespace CricketArena
{
    [HarmonyPatch(typeof(CombatActionController), "GetActionCost")]
    internal static class Patch_MoveProbe
    {
        private static void Postfix(CombatActionController __instance, CombatActionType __0, ref int __result)
        {
            __result = ArenaRuntime.ProbedCost(__instance, __0, __result);
        }
    }

    [HarmonyPatch(typeof(CombatActionController), "CanUseAnyAction")]
    internal static class Patch_MoveAvailable
    {
        private static void Postfix(CombatActionController __instance, ref bool __result)
        {
            if (__result || !ArenaRuntime.KeyActive || !ArenaRuntime.BattlePrepared || NetSession.InBattle
                || !ArenaRuntime.ManualMode || __instance != CombatManager.Instance?.PlayerAction) return;
            __result = ArenaRuntime.LearnedMoves(true).Any(d => ArenaRuntime.MoveReady(__instance, d, CombatManager.Instance.CurrentRounds));
        }
    }

    [HarmonyPatch(typeof(CombatManager), "ActionCost")]
    internal static class Patch_MoveCost
    {
        internal static bool Prefix(CombatActionController __0, ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive || !(ArenaRuntime.CurrentMove(__0)?.Skill.staminaCost >= 0)) return true;
            // 固定耗气已在双方施放规则之前扣除，不走原版比例扣费或回气。
            __result = Empty();
            return false;
        }

        private static IEnumerator Empty() { yield break; }
    }

    [HarmonyPatch(typeof(CombatManager), "SimpleActionHandle")]
    internal static class Patch_MoveSingle
    {
        internal static bool Prefix(CombatActionController __0, CombatActionController __1, ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive || !ArenaRuntime.DirectMove(__0)) return true;
            __result = ArenaRuntime.PlayStrike(__0, __1);
            return false;
        }
    }

    [HarmonyPatch(typeof(CombatManager), "CompareActionHandle")]
    internal static class Patch_MovePair
    {
        private static readonly MethodInfo Single = AccessTools.Method(typeof(CombatManager), "SimpleActionHandle");
        private static readonly MethodInfo Cost = AccessTools.Method(typeof(CombatManager), "ActionCost");

        internal static bool Prefix(CombatManager __instance, CombatActionController __0,
            CombatActionController __1, ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive || (!ArenaRuntime.DirectMove(__0) && !ArenaRuntime.DirectMove(__1))) return true;
            // 进入这里时原版已判定双方均可出手。公式招式采用单次独立打击，不再进入双人拼招及分段伤害。
            bool playerFirst = (__instance.CurrentRounds % 2 != 0) != (NetSession.InBattle && NetSession.IsClient);
            __result = Pair(__instance, playerFirst ? __0 : __1, playerFirst ? __1 : __0);
            return false;
        }

        private static IEnumerator Pair(CombatManager m, CombatActionController a, CombatActionController b)
        {
            IEnumerator Perform(CombatActionController actor, CombatActionController other)
            {
                if (ArenaRuntime.DirectMove(actor)) return ArenaRuntime.PlayStrike(actor, other);
                return (IEnumerator)Single.Invoke(m, new object[] { actor, other, actor.CurrentActionResult, other.CurrentActionResult });
            }
            if (!a.IsDead && !b.IsDead) yield return Perform(a, b);
            if (!a.IsDead && !b.IsDead) yield return Perform(b, a);
            foreach (var actor in new[] { a, b })
                yield return (IEnumerator)Cost.Invoke(m, new object[] { actor, actor.CurrentActionResult.Action, 1f });
        }
    }
}
