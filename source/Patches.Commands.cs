using System;
using System.Reflection;
using HarmonyLib;
using Mortal.Combat;

namespace CricketArena
{
    // 原版每回合先决定五个指令的名字，再在 Show 内重置气耗和可用性。
    // 在重置之后写入最终显示，不往原生 CombatActionItem 塞持久覆盖项。
    [HarmonyPatch(typeof(CombatActionButtonPanel), "UpdateButtonState")]
    internal static class Patch_CommandPanel
    {
        private static readonly MethodInfo Tip = AccessTools.Method(typeof(CombatActionButtonPanel), "GetActionTip");

        internal static void Postfix(CombatActionButtonPanel __instance, CombatActionController ____playerAction,
            CombatActionButton ____talkingButton, CombatActionButton ____attackButton, CombatActionButton ____blockButton,
            CombatActionButton ____weaponButton, CombatActionButton ____ultimateButton)
        {
            if (!ArenaRuntime.KeyActive || !ArenaRuntime.BattlePrepared || ____playerAction == null) return;
            var owner = ____playerAction;
            var m = CombatManager.Instance;
            if (m == null || owner != m.PlayerAction) return;
            void Apply(CombatActionButton button, CombatActionType action)
            {
                if (button == null) return;
                var cmd = ArenaRuntime.PrimaryCommand(owner, action, m.CurrentRounds);
                var item = owner.GetActionItem(action);
                var tipAction = button == ____ultimateButton ? CombatActionType.絕招1 : action;
                if (item == null) return;
                if (NetSession.InBattle && NetBattle.Active && NetBattle.LocalManualSide && cmd?.Move == null
                    && NetBattle.CanPickRound(m.CurrentRounds))
                    button.Active(NetBattle.NativeSelectable(owner, action, m.CurrentRounds));
                if (cmd == null)
                {
                    button.SetName(item.Name, item.OverrideCount);
                    if (Tip != null) button.SetTipText((string)Tip.Invoke(__instance, new object[] { tipAction }));
                    return;
                }
                var move = cmd.Move;
                button.SetName(cmd.Name, cmd.Count + item.OverrideCount);
                string detail = cmd.Source + " · " + item.Name + " → " + cmd.Name;
                if (cmd.Binding.cond.Length > 0) detail += "\n条件 " + cmd.Binding.cond;
                if (move != null)
                {
                    button.Active(true);
                    if (move.staminaCost >= 0) button.SetCost(-move.staminaCost);
                    if (move.Direct)
                    {
                        button.SetInfoText(Info(move));
                        detail += "\n首段 " + move.damageFormula + " · 命中 " + move.hitChance + "% · 暴击 " + move.critChance + "%";
                        foreach (var part in move.extraHits)
                            detail += "\n追加 " + part.damageFormula + " · 命中 " + part.hitChance + "% · 暴击 " + part.critChance + "%";
                    }
                    if (move.moveCooldown > 0) detail += "\n冷却 " + move.moveCooldown + " 回合";
                    if (!string.IsNullOrWhiteSpace(move.desc)) detail += "\n" + move.desc;
                }
                if (move?.Direct != true && Tip != null) detail += "\n" + (string)Tip.Invoke(__instance, new object[] { tipAction });
                button.SetTipText(detail);
            }
            Apply(____talkingButton, CombatActionType.嘴砲);
            Apply(____attackButton, CombatActionType.捅人);
            Apply(____blockButton, CombatActionType.備揍);
            Apply(____weaponButton, CombatActionType.暗器);
            Apply(____ultimateButton, owner.GetCurrentUltimateLevel());
        }

        internal static string Info(CustomSkillDef move) => move.extraHits.Count == 0
            ? "命中 " + move.hitChance + "%" : (1 + move.extraHits.Count) + "段 · 首段 " + move.hitChance + "%";
    }

    [HarmonyPatch(typeof(CombatActionButtonPanel), "ShowPreviewMpBar")]
    internal static class Patch_CommandPreview
    {
        internal static bool Prefix(CombatActionType __0, CombatActionController ____playerAction,
            UnityEngine.GameObject ____mpBar, CombatStatPreviewBar ____previewMpBar)
        {
            if (!ArenaRuntime.KeyActive || !ArenaRuntime.BattlePrepared || ____playerAction == null
                || ____mpBar == null || ____previewMpBar == null) return true;
            var cmd = ArenaRuntime.PrimaryCommand(____playerAction, __0, CombatManager.Instance.CurrentRounds);
            int fixedCost = cmd?.Move?.staminaCost ?? -1;
            if (fixedCost < 0) return true;
            ____mpBar.SetActive(fixedCost == 0);
            ____previewMpBar.gameObject.SetActive(fixedCost > 0);
            if (fixedCost > 0) ____previewMpBar.Setup(____playerAction.Stat.CurrentStamina,
                ____playerAction.Stat.Data.MaxStamina, -fixedCost);
            return false;
        }
    }

    [HarmonyPatch(typeof(CombatActionController), "UpdateCurrentActionName")]
    internal static class Patch_CommandResult
    {
        internal static void Postfix(CombatActionController __instance)
        {
            if (!ArenaRuntime.KeyActive || __instance.CurrentActionResult == null) return;
            var result = __instance.CurrentActionResult;
            string label = ArenaRuntime.ResolvedCommand(__instance, result.Action);
            if (!string.IsNullOrEmpty(label)) result.Name = label;
        }
    }

    [HarmonyPatch(typeof(CombatActionController), "UpdateCurrentActionInfoText")]
    internal static class Patch_CommandInfo
    {
        internal static void Postfix(CombatActionController __instance)
        {
            if (!ArenaRuntime.KeyActive || __instance.ActionInfo == null
                || __instance.CurrentActionResult?.Action == CombatActionType.無動作) return;
            var move = ArenaRuntime.CurrentMove(__instance)?.Skill;
            if (move?.Direct == true) __instance.ActionInfo.SetActionInfoText(Patch_CommandPanel.Info(move));
        }
    }
}
