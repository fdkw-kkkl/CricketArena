using System;
using System.Collections;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    // 夏灵犀的两个幻相都是空标记。竞技场没有剧情关卡，按持有者选择对应的能力池。
    internal sealed class HrsYosa
    {
        internal const string Normal = "HRS_Y3M_Yosa";
        internal const string Dream = "HRS_Y4_DREAM_Yosa";
        internal enum Face { Tancheon, Janhon, Geumseom, Wangryak, Donghon }
        private static readonly string[] Ailments = { "D101", "D102", "D103", "D201", "D202", "D203" };

        private sealed class Fighter
        {
            internal int Combo, ComboRound = -1, Tactics;
            internal CombatStateEffect Icon, Bonus, Strategy;
        }

        private readonly ConditionalWeakTable<CombatActionController, Fighter> fighters =
            new ConditionalWeakTable<CombatActionController, Fighter>();
        private int lastRound = -1;
        internal static HrsYosa Battle { get; private set; } = new HrsYosa();
        internal static void Reset() => Battle = new HrsYosa();

        private Fighter State(CombatActionController actor) => fighters.GetValue(actor, _ => new Fighter());

        internal void Remember(CombatActionController actor, int round)
        {
            var state = State(actor);
            state.Combo = actor.Stat.AttackComboCount;
            state.ComboRound = round;
        }

        internal static Face Pick(bool dream, bool host, int round)
        {
            int size = dream ? 4 : 5;
            int roll;
            if (NetSession.InBattle)
            {
                // 两端左右摆位相反。按房客身份独立取样，不消耗其他战斗事件的随机序列。
                if (!NetSession.TryGetRoundSeed(round, out int seed)) seed = CombatRngCore.DeriveRoundSeed(0, round);
                roll = NetBattle.RuleRoll(seed, host ? 0x594F5300 : 0x594F5301, size);
            }
            else roll = UnityEngine.Random.Range(0, size);
            // 梦境没有残魂摇动。
            return (Face)(dream && roll >= (int)Face.Janhon ? roll + 1 : roll);
        }

        internal static bool Equipped(CombatActionController actor)
            => ArenaHrs.Active(actor, Normal) != null || ArenaHrs.Active(actor, Dream) != null;

        internal IEnumerator BeforeCommands(CombatManager m, int round, IEnumerator original)
        {
            if (!Current(m, round)) yield break;
            if (lastRound != round)
            {
                lastRound = round;
                bool reverse = NetSession.InBattle && NetSession.IsClient;
                var first = reverse ? m.EnemyAction : m.PlayerAction;
                var second = reverse ? m.PlayerAction : m.EnemyAction;
                yield return Turn(m, round, first, second, true);
                if (Current(m, round)) yield return Turn(m, round, second, first, false);
            }
            if (Current(m, round)) yield return original;
        }

        private bool Current(CombatManager m, int round) => Battle == this && ArenaRuntime.KeyActive &&
            m != null && m == CombatManager.Instance && m.CurrentRounds == round;

        private IEnumerator Turn(CombatManager m, int round, CombatActionController owner, CombatActionController foe, bool host)
        {
            if (!Current(m, round) || owner == null || foe == null || owner.IsDead || foe.IsDead) yield break;
            // 旧配置可能同时挂了两个同名词条。只抽一次，五相优先。
            bool dream = ArenaHrs.Active(owner, Normal) == null;
            if (dream && ArenaHrs.Active(owner, Dream) == null) yield break;
            Face face = Pick(dream, host, round);
            var state = State(owner);
            string key = "HRS_Y3M_Face_" + face;
            yield return RemoveOwn(owner, state.Icon);
            if (!Current(m, round)) yield break;
            state.Icon = null;
            if (owner.GetEffect(key) == null)
            {
                yield return owner.AddStateEffect(key, 0);
                state.Icon = owner.GetEffect(key);
            }
            if (!Current(m, round)) yield break;
            var ui = owner.GetEffect(key)?.UI;
            if (ui != null) yield return ui.Cast();
            if (!Current(m, round)) yield break;
            if (ArenaHrs.Active(owner, dream ? Dream : Normal) != null && !owner.IsDead && !foe.IsDead)
            {
                Plugin.Log.LogInfo("[arena] 妖蛇幻相 round=" + round + " side=" + (owner == m.PlayerAction ? "L" : "R") + " " + key);
                yield return Apply(face, owner, foe, round);
            }
            if (Current(m, round) && ui != null) yield return ui.CastFinish();
        }

        // 同名状态可能由玩家另外添加。仅替换这名选手上次幻相创建的实例。
        private static IEnumerator RemoveOwn(CombatActionController actor, CombatStateEffect effect)
        {
            if (effect != null && !effect.IsRemove && actor.GetEffect(effect.Key) == effect)
                yield return actor.InstantlyRemoveEffectByKey(effect.Key);
        }

        internal IEnumerator Apply(Face face, CombatActionController owner, CombatActionController foe, int round)
        {
            var state = State(owner);
            switch (face)
            {
                case Face.Tancheon:
                    var opponent = State(foe);
                    int hits = opponent.ComboRound == round - 1 ? opponent.Combo : 0;
                    if (hits > 0) yield return foe.ModifyStamina(-10 * hits);
                    if (hits >= 2) yield return owner.AddStateEffect("HRS_Y3M_Tancheon_" + Math.Min(3, hits), 0);
                    break;
                case Face.Janhon:
                    yield return owner.AddStateEffect("D019", 0);
                    break;
                case Face.Geumseom:
                    var data = owner.Stat.Data;
                    float total = (float)Math.Max(0, data.CurrentPoisonValue) + Math.Max(0, data.CurrentParalyzedValue);
                    yield return owner.ResetPoisonValue();
                    yield return owner.ResetParalyzedValue();
                    foreach (string key in Ailments)
                        if (owner.GetEffect(key) != null) yield return owner.InstantlyRemoveEffectByKey(key);
                    owner.UI?.SetPoisonLevel(1);
                    owner.UI?.SetParalyzedLevel(1);
                    yield return RemoveOwn(owner, state.Bonus);
                    state.Bonus = null;
                    int tier = Math.Min(10, Mathf.RoundToInt(total / 20f));
                    string bonus = "HRS_Y3M_Geumseom_" + tier;
                    if (tier > 0 && owner.GetEffect(bonus) == null)
                    {
                        yield return owner.AddStateEffect(bonus, 0);
                        state.Bonus = owner.GetEffect(bonus);
                    }
                    break;
                case Face.Wangryak:
                    if (state.Tactics >= 9) break;
                    yield return RemoveOwn(owner, state.Strategy);
                    state.Strategy = null;
                    string strategy = "HRS_Y3M_Wangryak_" + (++state.Tactics);
                    if (owner.GetEffect(strategy) == null)
                    {
                        yield return owner.AddStateEffect(strategy, 0);
                        state.Strategy = owner.GetEffect(strategy);
                    }
                    break;
                case Face.Donghon:
                    yield return foe.ModifyParalyzedValue(40);
                    break;
            }
        }
    }

    [HarmonyPatch(typeof(CombatActionController), "ResetAttackCombo")]
    internal static class Patch_YosaCombo
    {
        internal static void Prefix(CombatActionController __instance)
        {
            if (!ArenaRuntime.KeyActive || __instance == null) return;
            var m = CombatManager.Instance;
            if (m != null && (__instance == m.PlayerAction || __instance == m.EnemyAction))
                HrsYosa.Battle.Remember(__instance, m.CurrentRounds);
        }
    }

    [HarmonyPatch(typeof(CombatActionController), "ApplyEffectInitAction")]
    internal static class Patch_YosaRound
    {
        internal static void Postfix(CombatActionController __instance, ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive || __result == null) return;
            var m = CombatManager.Instance;
            // 左侧先初始化指令。此时双方回合前的毒麻恢复、银蛇公子等助战均已结算，
            // 不受夏灵犀与斗蛐蛐各自包装 ApplyEffectBeforeAction 的先后顺序影响。
            if (m != null && __instance == m.PlayerAction &&
                (HrsYosa.Equipped(m.PlayerAction) || HrsYosa.Equipped(m.EnemyAction)))
                __result = HrsYosa.Battle.BeforeCommands(m, m.CurrentRounds, __result);
        }
    }
}
