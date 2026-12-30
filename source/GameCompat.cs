using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace CricketArena
{
    /// <summary>
    /// 4.29.0：游戏更新兼容自检。
    /// 游戏一升级，Mortal.Combat / Mortal.Core 里的私有字段、方法可能改名或者消失；
    /// 名字对不上不会立刻报错，而是等到某个功能用到时才炸（联机结算、竞技场读取数值最容易中）。
    /// 这里在启动时把 MOD 依赖的成员逐个点一遍，结果写进日志；缺的只报警告，不整档停用
    /// （关键方法缺失仍然由 Plugin.SelfCheck 直接停用）。
    /// </summary>
    internal static class GameCompat
    {
        // 反射读写的字段（缺了对应的功能会静默失效）
        private static readonly string[] FieldTable =
        {
            "CombatManager|_playerAction", "CombatManager|_combatLevel", "CombatManager|_levelConfig",
            "CombatManager|_currentSpeedTime", "CombatManager|_speedTime", "CombatManager|_backSprite",
            "CombatManager|_backImage", "CombatManager|_triggerNextInput", "CombatManager|_enemyActionResult",
            "CombatStatController|_statData", "CombatStatController|_talkingDialog",
            "CombatUIManager|_actionPanel", "CombatActionButtonPanel|_canvasGroup",
            "SceneController|_currentLoadingScene",
            "CombatCharacterController|_rightPosition", "CombatCharacterController|_weaponEffectItem",
            "CombatStatBar|_normalImage", "CombatStatBar|_backImage",
            "CombatActionController|_dialog", "CombatActionController|_combatStatConvert",
            "CombatDialogItem|_key", "CombatDialogItem|_character",
            "GameStat|_default", "GameStat|_statAdditionData", "PlayerTalentData|_level", "PlayerTalentData|_maxLevel",
            "UpgradeRelationItem|_statConvert", "UpgradeItemLevel|_flagModify", "FlagModifyStat|_data",
            "FlagDataRateConvertData|_flagData", "FlagDataRateConvertData|_convertRate",
            "UpgradeItemStatConvertData|_statData", "Book|_martialLevel", "CombatStateEffectDatabase|_items"
        };

        // Harmony 补丁目标 + 直接调用的方法
        private static readonly string[] MethodTable =
        {
            "CombatManager|StartRound", "CombatManager|Start", "CombatManager|Action", "CombatManager|ActionRoundHandle",
            "CombatManager|SimpleActionHandle", "CombatManager|GetEnemyAction", "CombatManager|CreateVFX",
            "CombatManager|SetPlayerStat", "CombatManager|CheckPlayerIntention", "CombatManager|GameOver",
            "CombatActionController|GetActionByPlayerAction", "CombatActionController|get_IsDead",
            "CombatActionController|InitSkill", "CombatActionController|CanUseAnyAction",
            "CombatActionController|GetCurrentUltimateLevel", "CombatActionController|CanUseAttackAction",
            "CombatActionController|CanUseTalkAction", "CombatActionController|CanUseBlockAction",
            "CombatActionController|CanUseWeaponAction", "CombatActionController|CanUseUltimateAction",
            "CombatActionController|CheckActionResult", "CombatActionController|ResetAttackCombo",
            "CombatStatController|ModifyPoisonValue", "CombatActionController|AddStateEffect",
            "CombatActionController|ApplyEffectBeforeAction", "CombatActionController|ApplyEffectInitAction",
            "CombatActionController|GetActionCost", "CombatActionController|RestorePoisonValue",
            "CombatActionController|RestoreParalyzedValue", "D_Health_001|ApplyBeforeAction",
            "CombatManager|GetTotalDamage", "CombatManager|AttackActionHandle",
            "CombatManager|WeaponActionHandle", "CombatManager|UltimateActionHandle",
            "CombatLevelConfig|Get",
            "CombatStatController|GetTalkingDialog", "CombatStatController|GetStopTalkDialog",
            "CombatStatController|GetTalkAttackedDialog", "CombatStatController|GetAutoAttackDialog",
            "CombatStatController|GetCombatTalkDialog", "CombatStatController|GetStopActionDialog",
            "CombatStateEffectUI|OnPointerEnter",
            "CombatCharacterController|CreateIndexWeaponVFX", "CombatCharacterController|get_RightPosition",
            "CombatCharacterController|get_RightDirection",
            "CombatDialogItem|Action", "PlayerStatManagerData|Save", "SoundManager|PlayMusic",
            "Mortal.Core.CallbackParticleSystem|PlayParticle", "Mortal.Core.SaveSystem|AutoSaveBattleData"
        };

        public static int FieldOk;
        public static int MethodOk;
        public static readonly List<string> Missing = new List<string>();
        public static string Report = "";

        private static readonly Dictionary<string, Type> Cache = new Dictionary<string, Type>();

        public static void Run()
        {
            FieldOk = 0;
            MethodOk = 0;
            Missing.Clear();
            Cache.Clear();
            foreach (string row in FieldTable) Check(row, false);
            foreach (string row in MethodTable) Check(row, true);
            Report = "游戏成员检查：字段 " + FieldOk + "/" + FieldTable.Length
                + "、方法 " + MethodOk + "/" + MethodTable.Length;
            try
            {
                if (Missing.Count == 0)
                    Plugin.Log.LogInfo("[compat] " + Report + "（游戏程序集 " + GameVersion() + "）");
                else
                    Plugin.Log.LogWarning("[compat] " + Report + "；缺：" + string.Join("、", Missing.ToArray())
                        + "（游戏更新后，用到这些成员的功能可能失效，其余功能不受影响）");
            }
            catch { }
        }

        private static string GameVersion()
        {
            try
            {
                var t = FindType("CombatManager");
                if (t == null) return "?";
                return t.Assembly.GetName().Version.ToString();
            }
            catch { return "?"; }
        }

        private static void Check(string row, bool method)
        {
            int bar = row.IndexOf('|');
            if (bar <= 0) return;
            string typeName = row.Substring(0, bar);
            string member = row.Substring(bar + 1);
            var t = FindType(typeName);
            if (t == null)
            {
                Missing.Add(typeName + "（类型）");
                return;
            }
            bool found = false;
            try
            {
                if (method)
                {
                    foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.Static
                        | BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        if (m.Name == member) { found = true; break; }
                    }
                }
                else
                {
                    found = t.GetField(member, BindingFlags.Instance | BindingFlags.Static
                        | BindingFlags.Public | BindingFlags.NonPublic) != null;
                }
            }
            catch { }
            if (found)
            {
                if (method) MethodOk++; else FieldOk++;
            }
            else
            {
                Missing.Add(typeName + "." + member);
            }
        }

        /// <summary>先按名字（可带命名空间）查，查不到再在已加载程序集里按简单类名找。</summary>
        private static Type FindType(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Type hit;
            if (Cache.TryGetValue(name, out hit)) return hit;
            Type found = null;
            try { found = AccessTools.TypeByName(name); } catch { }
            if (found == null)
            {
                string simple = name;
                int dot = name.LastIndexOf('.');
                if (dot >= 0) simple = name.Substring(dot + 1);
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type[] types;
                    try { types = asm.GetTypes(); } catch { continue; }
                    foreach (var cand in types)
                    {
                        if (cand != null && cand.Name == simple) { found = cand; break; }
                    }
                    if (found != null) break;
                }
            }
            Cache[name] = found;
            return found;
        }
    }
}