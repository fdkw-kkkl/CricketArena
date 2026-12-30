using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Mortal.Combat;
using Mortal.Core;

namespace CricketArena
{
    /// <summary>联机用的小补丁：只在对局中生效，平时完全透明。</summary>
    internal static class NetPatches
    {
        [HarmonyPatch(typeof(CombatStatController), "ModifyHealth")]
        internal static class Patch_ConfirmClientDeath
        {
            static void Postfix(CombatStatController __instance, ref System.Collections.IEnumerator __result)
            {
                if (!NetOn || !NetSession.IsClient || __result == null) return;
                var m = CombatManager.Instance;
                if (m == null) return;
                var actor = __instance == m.PlayerAction?.Stat ? m.PlayerAction :
                    __instance == m.EnemyAction?.Stat ? m.EnemyAction : null;
                if (actor != null)
                    __result = Check(__result, m, actor, m.CurrentRounds, NetSession.MatchId, NetSession.FightId);
            }

            private static System.Collections.IEnumerator Check(System.Collections.IEnumerator original, CombatManager m,
                CombatActionController actor, int round, int match, int fight)
            {
                yield return original;
                if (actor != null && actor.Stat.Data.CurrentHealth <= 0)
                    yield return NetBattle.ConfirmLethal(m, actor, round, match, fight);
            }
        }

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

        /// <summary>
        /// 4.29.51：原版 StartAction 中“对手按本机玩家意图改招”的分支依赖本机两侧
        /// CheckPlayerIntention()，联网时房主与客端看到的本机玩家并不是同一个逻辑角色。
        /// 联网对局统一让该条件为真以跳过 AI 改招，保留已经同步的双方手选出招；
        /// StartRound 里同名的意图旁白条件只播放提示，不改变动作。
        /// </summary>
        [HarmonyPatch(typeof(CombatManager), "CheckPlayerIntention")]
        internal static class Patch_NetDisableIntentionRewrite
        {
            static bool Prepare() { return AccessTools.Method(typeof(CombatManager), "CheckPlayerIntention") != null; }

            static void Postfix(ref bool __result)
            {
                if (NetOn) __result = true;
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

        /// <summary>
        /// 4.29.48：StartRound 是迭代器，方法体由 MoveNext 执行；Harmony Prefix 在它被调用时、
        /// 第一段 MoveNext 之前执行。此时先按 (整场种子, 当前回合号) 启用共享随机流，
        /// 覆盖 CombatEventBeforeAction / ApplyEffectBeforeAction / ApplyEffectInitAction / 敌招抽取。
        /// </summary>
        [HarmonyPatch(typeof(CombatManager), "StartRound")]
        internal static class Patch_NetRoundStartRandom
        {
            static bool Prepare() { return AccessTools.Method(typeof(CombatManager), "StartRound") != null; }

            static void Prefix(CombatManager __instance)
            {
                if (!NetOn || __instance == null) return;
                NetBattle.BeginRoundRandom(__instance.CurrentRounds);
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

        /// <summary>
        /// 4.29.47：原版伤害骰（SetCurrentDamageResult 的四类伤害、GetTotalDamage 的境界骰）
        /// 都走 DiceUtils.GetDiceResult → UnityEngine.Random.Range。联机结算窗口内改走共享流。
        /// </summary>
        [HarmonyPatch(typeof(DiceUtils), "GetDiceResult")]
        internal static class Patch_NetDiceRoll
        {
            static bool Prepare() { return AccessTools.Method(typeof(DiceUtils), "GetDiceResult") != null; }

            static bool Prefix(int dice, int sides, ref DiceResult __result)
            {
                if (!NetOn || !NetBattle.SharedRandomReady) return true;
                var result = new DiceResult();
                if (dice > 0)
                {
                    for (int i = 0; i < dice; i++) result.AddResult(NetBattle.SharedDie(sides));
                }
                __result = result;
                return false;
            }
        }

        private static readonly MethodInfo SharedValueMethod = AccessTools.Method(typeof(NetBattle), "SharedValue");
        private static readonly MethodInfo SharedRangeFloatMethod = AccessTools.Method(typeof(NetBattle), "SharedRange", new[] { typeof(float), typeof(float) });
        private static readonly MethodInfo SharedRangeIntMethod = AccessTools.Method(typeof(NetBattle), "SharedRange", new[] { typeof(int), typeof(int) });

        /// <summary>把指定原版方法内的 UnityEngine.Random 调用替换成 NetBattle.Shared* 包装。</summary>
        internal static IEnumerable<CodeInstruction> TranspileSharedRandom(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var ins in instructions)
            {
                var m = ins.operand as MethodInfo;
                switch (NetRandomPolicy.Classify(m))
                {
                    case NetRandomCall.Value:
                        if (SharedValueMethod != null) ins.operand = SharedValueMethod;
                        break;
                    case NetRandomCall.RangeFloat:
                        if (SharedRangeFloatMethod != null) ins.operand = SharedRangeFloatMethod;
                        break;
                    case NetRandomCall.RangeInt:
                        if (SharedRangeIntMethod != null) ins.operand = SharedRangeIntMethod;
                        break;
                }
                yield return ins;
            }
        }

        private static readonly OpCode[] OneByteOpCodes = new OpCode[0x100];
        private static readonly OpCode[] TwoByteOpCodes = new OpCode[0x100];

        static NetPatches()
        {
            foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType != typeof(OpCode)) continue;
                var op = (OpCode)field.GetValue(null);
                ushort value = (ushort)op.Value;
                if (value < 0x100) OneByteOpCodes[value] = op;
                else if ((value & 0xff00) == 0xfe00) TwoByteOpCodes[value & 0xff] = op;
            }
        }

        /// <summary>方法体是否直接引用了 UnityEngine.Random；用于扩展原版状态效果补丁而不碰纯 UI。</summary>
        private static bool UsesUnityRandom(MethodInfo method)
        {
            try
            {
                var body = method.GetMethodBody();
                if (body == null) return false;
                byte[] il = body.GetILAsByteArray();
                if (il == null || il.Length == 0) return false;
                Type[] typeArgs = method.DeclaringType != null && method.DeclaringType.IsGenericType
                    ? method.DeclaringType.GetGenericArguments() : null;
                Type[] methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : null;
                int i = 0;
                while (i < il.Length)
                {
                    byte b = il[i++];
                    OpCode op;
                    if (b == 0xfe)
                    {
                        if (i >= il.Length) break;
                        op = TwoByteOpCodes[il[i++]];
                    }
                    else op = OneByteOpCodes[b];
                    if (op.Size == 0) break; // 非法 opcode，保守地不接管
                    switch (op.OperandType)
                    {
                        case OperandType.InlineMethod:
                            if (i + 4 > il.Length) return false;
                            int token = BitConverter.ToInt32(il, i);
                            i += 4;
                            try
                            {
                                var called = method.Module.ResolveMethod(token, typeArgs, methodArgs) as MethodInfo;
                                if (called != null && called.DeclaringType == typeof(UnityEngine.Random)) return true;
                            }
                            catch { }
                            break;
                        case OperandType.InlineBrTarget:
                        case OperandType.InlineField:
                        case OperandType.InlineI:
                        case OperandType.InlineSig:
                        case OperandType.InlineString:
                        case OperandType.InlineTok:
                        case OperandType.InlineType:
                        case OperandType.ShortInlineR:
                            i += 4;
                            break;
                        case OperandType.InlineI8:
                        case OperandType.InlineR:
                            i += 8;
                            break;
                        case OperandType.InlineSwitch:
                            if (i + 4 > il.Length) return false;
                            int count = BitConverter.ToInt32(il, i);
                            i += 4 + 4 * count;
                            break;
                        case OperandType.InlineVar:
                            i += 2;
                            break;
                        case OperandType.ShortInlineBrTarget:
                        case OperandType.ShortInlineI:
                        case OperandType.ShortInlineVar:
                            i += 1;
                            break;
                    }
                    if (i > il.Length) break;
                }
            }
            catch { }
            return false;
        }

        private static bool _fogChecked;

        // 等战斗插件全部加载后再找左侧蚩尤雾的闪避骰。非联机时 SharedValue 仍走游戏原随机。
        internal static void InstallFogRandom()
        {
            if (_fogChecked) return;
            _fogChecked = true;
            try
            {
                var assembly = Array.Find(AppDomain.CurrentDomain.GetAssemblies(),
                    a => a.GetName().Name == "HRS.WulingCombat");
                var type = assembly?.GetType("HRS.WulingCombat.ChiyouHit", false);
                var evade = type?.GetMethod("Evade", BindingFlags.Static | BindingFlags.NonPublic);
                if (evade == null || !UsesUnityRandom(evade)) return;
                var transpiler = typeof(NetPatches).GetMethod(nameof(TranspileSharedRandom), BindingFlags.Static | BindingFlags.NonPublic);
                new Harmony("lom.cricketarena.netrng").Patch(evade, transpiler: new HarmonyMethod(transpiler));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[net] 蚩尤雾联机随机适配失败 " + ex.Message); }
        }

        /// <summary>
        /// 4.29.47：一轮战斗里不止行动失败用随机。原版 CombatManager/CombatActionController 的
        /// 伤害骰、命中/格挡/招架/闪避、愤怒/懦弱等均直接调用 UnityEngine.Random；
        /// 这里只接管语义上是战斗结算的方法（含编译器生成的 IEnumerator.MoveNext），
        /// 不碰 SpawnDisplay 的抖动、头像和台词随机。未在联机结算窗口时包装函数原样回退。
        /// </summary>
        public static void InstallSharedRandom()
        {
            var harmony = new Harmony("lom.cricketarena.netrng");
            MethodInfo transpiler = typeof(NetPatches).GetMethod("TranspileSharedRandom", BindingFlags.Static | BindingFlags.NonPublic);
            int corePatched = 0, effectTypes = 0, failed = 0;
            var seen = new HashSet<MethodInfo>();
            Action<MethodInfo, string> patchOne = (mi, source) =>
            {
                if (mi == null || mi.IsAbstract || mi.ContainsGenericParameters || !seen.Add(mi)) return;
                try
                {
                    harmony.Patch(mi, transpiler: new HarmonyMethod(transpiler));
                    corePatched++;
                }
                catch (Exception ex)
                {
                    failed++;
                    Plugin.Log.LogWarning("[net] shared rng: patch " + source + "." + mi.Name + " failed: " + ex.Message);
                }
            };
            foreach (string name in new[] { "AutoAction", "GetActionByStat", "CheckActionResult", "IsAngry", "IsCoward" })
            {
                var mi = AccessTools.Method(typeof(CombatActionController), name);
                if (mi == null)
                {
                    Plugin.Log.LogWarning("[net] shared rng: missing CombatActionController." + name);
                    continue;
                }
                patchOne(mi, "CombatActionController");
            }
            // 4.29.51：原版状态效果条件也会经 StatValueReference.GetValue 的“隨機值”
            // 走 UnityEngine.Random.Range；它不是状态效果子类，需要单独显式接管。
            var statValue = AccessTools.Method(typeof(StatValueReference), "GetValue");
            if (statValue != null) patchOne(statValue, "StatValueReference");
            else Plugin.Log.LogWarning("[net] shared rng: missing StatValueReference.GetValue");
            string[] iterators = { "<StartAction>d__", "<StartRound>d__", "<SimpleActionHandle>d__", "<CompareActionHandle>d__" };
            foreach (var nested in typeof(CombatManager).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
            {
                bool wanted = false;
                foreach (string prefix in iterators)
                    if (nested.Name.StartsWith(prefix, StringComparison.Ordinal)) { wanted = true; break; }
                if (!wanted) continue;
                var mi = AccessTools.Method(nested, "MoveNext");
                patchOne(mi, "CombatManager");
            }

            // 4.29.47：状态效果子类（例如 C_Attack_001/S_041/C_Effect_107）和事件动作的
            // IEnumerator.MoveNext 里也有大量随机判定。它们不是固定的几个方法，按类型族
            // 反射发现并扫描 IL，只接管确实引用 UnityEngine.Random 的方法；不碰台词/头像抖动。
            try
            {
                foreach (Type type in typeof(CombatManager).Assembly.GetTypes())
                {
                    if (type == null || type.IsAbstract || type.IsInterface || type.ContainsGenericParameters) continue;
                    bool gameplay = typeof(CombatStateEffectUnitScriptable).IsAssignableFrom(type)
                        || typeof(CombatEventAction).IsAssignableFrom(type);
                    if (!gameplay) continue;
                    effectTypes++;
                    var pendingTypes = new Stack<Type>();
                    pendingTypes.Push(type);
                    while (pendingTypes.Count > 0)
                    {
                        Type current = pendingTypes.Pop();
                        foreach (var mi in current.GetMethods(BindingFlags.Instance | BindingFlags.Static
                            | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        {
                            if (mi.IsAbstract || mi.ContainsGenericParameters || !UsesUnityRandom(mi)) continue;
                            patchOne(mi, current.FullName);
                        }
                        foreach (var nested in current.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                            pendingTypes.Push(nested);
                    }
                }
            }
            catch (Exception ex)
            {
                failed++;
                Plugin.Log.LogWarning("[net] shared rng: effect scan failed: " + ex);
            }
            Plugin.Log.LogInfo("[net] shared battle rng patches installed=" + corePatched
                + " effectTypes=" + effectTypes + " failed=" + failed);
        }
    }
}
