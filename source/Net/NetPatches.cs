using System;
using HarmonyLib;
using Mortal.Combat;

namespace CricketArena
{
    /// <summary>联机用的小补丁：只在对局中生效，平时完全透明。</summary>
    internal static class NetPatches
    {
        private static bool NetOn => NetSession.InBattle && NetBattle.Active;
        [HarmonyPatch(typeof(CombatManager), "GetEnemyAction")]
        internal static class Patch_NetEnemyAction
        {
            static bool Prepare() { return AccessTools.Method(typeof(CombatManager), "GetEnemyAction") != null; }

            static bool Prefix(CombatManager __instance, ref CombatActionResult __result)
            {
                if (!NetOn || !NetBattle.HasForcedEnemy) return true;
                int round = __instance != null ? __instance.CurrentRounds : -1;
                if (NetBattle.ForcedRound != round) return true;
                __result = new CombatActionResult { Action = NetBattle.ForcedEnemy };
                return false;
            }
        }

        [HarmonyPatch(typeof(CombatActionController), "GetActionByPlayerAction")]
        internal static class Patch_NetEnemyReact
        {
            static bool Prepare() { return AccessTools.Method(typeof(CombatActionController), "GetActionByPlayerAction") != null; }

            static bool Prefix(ref CombatActionResult __result)
            {
                if (!NetOn || !NetBattle.HasForcedEnemy) return true;
                var m = CombatManager.Instance;
                int round = m != null ? m.CurrentRounds : -1;
                if (NetBattle.ForcedRound != round) return true;
                __result = new CombatActionResult { Action = NetBattle.ForcedEnemy };
                return false;
            }
        }

        /// <summary>客端不许自己被打死：等房主宣布结束再算。</summary>
        [HarmonyPatch(typeof(CombatActionController), "get_IsDead")]
        internal static class Patch_NetNoDeath
        {
            static bool Prepare() { return AccessTools.Method(typeof(CombatActionController), "get_IsDead") != null; }

            static bool Prefix(ref bool __result)
            {
                if (!NetOn || !NetSession.IsClient || NetBattle.HostEnded) return true;
                __result = false;
                return false;
            }
        }
    }
}
