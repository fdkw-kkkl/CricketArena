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

        /// <summary>
        /// 4.29.46：原版结算前用 UnityEngine.Random.value 判断「行动失败」，两边各自抽签。
        /// 同一回合可能房主成功、客端失败，于是实际招式被改成無動作（界面显示闲置）。
        /// 联机中改用房主随出招包发来的共享种子：同一回合、同一逻辑角色得到相同结果。
        /// 其它分支（無動作 / Invincible）仍完全照原版；未收到种子的异常情况回退原方法。
        /// </summary>
        [HarmonyPatch(typeof(CombatActionController), "CheckActionResult")]
        internal static class Patch_NetDeterministicActionCheck
        {
            static bool Prepare() { return AccessTools.Method(typeof(CombatActionController), "CheckActionResult") != null; }

            static bool Prefix(CombatActionController __instance, CombatActionResult selfActionResult,
                CombatActionResult targetActionResult, CombatActionController target)
            {
                if (!NetOn || __instance == null || target == null || selfActionResult == null || targetActionResult == null)
                    return true;
                var m = CombatManager.Instance;
                if (m == null) return true;
                int round = m.CurrentRounds;
                int seed;
                if (!NetSession.TryGetRoundSeed(round, out seed)) return true;
                bool localIsPlayer = ReferenceEquals(__instance, m.PlayerAction);
                if (!localIsPlayer && !ReferenceEquals(__instance, m.EnemyAction)) return true;
                bool hostActor = localIsPlayer == NetSession.IsHost;
                float roll = NetBattle.ActionRoll(seed, round, hostActor);
                CombatStatController stat = __instance.Stat;
                CombatStatController stat2 = target.Stat;
                CombatActionType action = selfActionResult.Action;
                CombatActionType action2 = targetActionResult.Action;
                selfActionResult.IsForce = false;
                targetActionResult.IsForce = false;
                if (roll <= stat.ActionFailureRate)
                {
                    selfActionResult.IsSuccess = false;
                    selfActionResult.Action = CombatActionType.無動作;
                    selfActionResult.ResultType = CombatActionResultType.行動失敗;
                }
                else if (action == CombatActionType.無動作)
                {
                    selfActionResult.IsSuccess = false;
                }
                else if (stat.Invincible && !stat2.Invincible)
                {
                    selfActionResult.IsSuccess = true;
                }
                else if (action2 == CombatActionType.無動作 || action2 == CombatActionType.備揍)
                {
                    selfActionResult.IsSuccess = true;
                }
                else if (stat2.Invincible)
                {
                    selfActionResult.IsSuccess = false;
                    selfActionResult.Action = CombatActionType.無動作;
                    selfActionResult.ResultType = CombatActionResultType.絕對先制攻擊;
                }
                Plugin.Log.LogInfo("[net] action-check round=" + round + " actor=" + (hostActor ? "host" : "client")
                    + " pick=" + action + "->" + selfActionResult.Action + " success=" + selfActionResult.IsSuccess
                    + " type=" + selfActionResult.ResultType + " roll=" + roll.ToString("F6")
                    + " failRate=" + stat.ActionFailureRate.ToString("F4") + " invincible=" + stat.Invincible
                    + "/" + stat2.Invincible);
                return false;
            }

        }
    }
}
