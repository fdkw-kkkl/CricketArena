using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mortal.Combat;
using Mortal.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace CricketArena
{
    public static partial class ArenaData
    {
        // 4.23.27：SetPlayerStat 会把「血毒 / 麻毒加成」写回实时玩家控制器，
        // 而这份加成是按本次 build（临时改过的玩家数值）算出来的。Compute 结束后必须由
        // 调用方按左右各自取走并写回，否则玩家的显示毒麻会一直沿用最后一次 Compute
        // （通常是对手那一侧）的数值，看起来就是「毒麻凭空提高」。
        public static int LastWeaponPoisonAddition;
        public static int LastWeaponParalyzedAddition;

        // 4.23.30：数值页的覆盖现在代表「人物自身的数值」，装备加成叠在它上面。
        // 这里记下本次算出来的「自身底值」与「装备带来的增量」：19 项，顺序同 EquipDeltaNames。
        // 配置页靠它把总量拆成「自身 + 装备」显示，战斗里改数值也按同样的拆分写回。
        public static int[] LastOwnStats;
        public static int[] LastEquipEffect;
        /// <summary>4.23.31：本场武学（秘笈）给的那一份（19 项，顺序同 EquipDeltaNames）。</summary>
        public static int[] LastBookEffect;
        public static int[] LastCustomSkillEffect;

        /// <summary>
        /// 4.23.35：原版属性面板「决斗数值」的六项（攻击 / 防御 / 绝招 / 爆发 / 暗器威力 / 暗器爆发），
        /// 顺序固定：0 攻击、1 防御、2 绝招、3 爆发、4 暗器威力、5 暗器爆发。公式与原版一致：
        /// 攻击 = 捅人伤害补正 + 转换(内力, 刀剑, 拳掌)；
        /// 防御 = 备揍防御(体力, 拳掌) + 防御补正 + 防御；
        /// 绝招 = 捅人伤害补正 + 转换(六维) × 绝招补正倍率；
        /// 爆发 = 捅人骰子数；暗器威力 = 暗器伤害补正 + 转换(暗器)；暗器爆发 = 转换(暗器骰) + 暗器骰子数。
        /// Compute 每次都会刷新，所以数值页改任何一项都会带着这六项一起变。
        /// </summary>
        public static int[] LastDerived;

        private static CombatStatConvertData _convertCache;
        private static FieldInfo _convertField;

        /// <summary>取原版「数值计算」资产（CombatActionController 的私有序列化字段），取到就缓存。</summary>
        public static CombatStatConvertData ConvertOf(CombatManager manager)
        {
            if (_convertCache != null) return _convertCache;
            try
            {
                var ctl = manager != null ? manager.PlayerAction : null;
                if (ctl == null) return null;
                if (_convertField == null)
                    _convertField = typeof(CombatActionController).GetField("_combatStatConvert",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                _convertCache = _convertField != null ? _convertField.GetValue(ctl) as CombatStatConvertData : null;
                if (_convertCache == null)
                    Plugin.Log.LogWarning("[arena] 取不到 CombatStatConvertData，决斗数值先按 0 显示");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] 取 CombatStatConvertData 失败：" + e.Message);
            }
            return _convertCache;
        }

        /// <summary>
        /// 按最终 CombatStat 算原版面板那六项决斗数值（转换曲线走游戏自己的资产，不硬编码）。
        /// 4.23.37：传 stats（天赋投影后的显示值）时用它取代原始字段，天赋被动才会体现在这六项里。
        /// </summary>
        public static int[] DerivedOf(CombatStat s, CombatManager manager, int[] stats = null)
        {
            if (s == null) return null;
            var conv = ConvertOf(manager);
            if (conv == null) return null;
            try
            {
                int sta = Pick(stats, 3, s.Stamina);
                int str = Pick(stats, 2, s.Strength);
                int dex = Pick(stats, 4, s.Dexterity);
                int swd = Pick(stats, 12, s.Sword);
                int fist = Pick(stats, 13, s.Fist);
                int wpn = Pick(stats, 14, s.MartialWeapon);
                int def = Pick(stats, 8, s.Defence);
                int addAll = s.AttackDamageAddition + Pick(stats, ExtAllDamage, 0);
                float meleeRate = Mathf.Clamp(Pick(stats, ExtMeleeDamage, 0) / 100f, -1f, 1f);
                float ultRate = Mathf.Clamp(Pick(stats, ExtUltimateDamage, 0) / 100f, -1f, 1f);
                int attack = Mathf.RoundToInt((float)(addAll + conv.GetAttackDamage(sta, swd, fist)) * (1f + meleeRate));
                int defence = conv.GetBlockDefence(str, fist) + s.DefenceAddition + def;
                int ultimate = Mathf.RoundToInt((float)(addAll
                    + conv.GetUltimateDamage(sta, str, dex, swd, fist, wpn, s.UltimateDamageRate)) * (1f + ultRate));
                int burst = s.AttackDiceAddition + Pick(stats, ExtAttackDice, 0);
                int weaponDamage = s.WeaponDamageAddition + Pick(stats, ExtWeaponDamage, 0) + conv.GetWeaponDamage(wpn);
                int weaponBurst = conv.GetWeaponDice(wpn) + s.WeaponDiceAddition + Pick(stats, ExtWeaponDice, 0);
                return new[] { attack, defence, ultimate, burst, weaponDamage, weaponBurst };
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] 决斗数值计算失败：" + e.Message);
                return null;
            }
        }

        public static CombatStat Compute(CombatManager manager, FighterBuild build)
        {
            if (manager == null) return null;
            CharacterInfo info = GetCharacter(build?.CharId);
            if (info == null || info.Stat == null) return null;

            if (_setPlayerStat == null || _statDataField == null) return null;

            CombatStat baseStat = info.Stat;
            var psm = PlayerStatManagerData.Instance;
            if (psm == null)
            {
                Plugin.Log.LogWarning("[arena] PlayerStatManagerData 不可用，跳过数值计算");
                return null;
            }
            var books = ItemDatabase.Instance?.Books?.List;
            var action = manager.PlayerAction;
            if (action == null)
            {
                Plugin.Log.LogWarning("[arena] PlayerAction 为空，跳过数值计算");
                return null;
            }
            object originalData = _statDataField.GetValue(action.Stat);

            Snapshot snap = new Snapshot(psm, books);
            CombatStat result = null;
            CombatStat scratch = null;
            CombatStat baseScratch = null;      // 装备加成基线（不带所选装备）
            CombatStat bookBase = null;         // 武学基线（还没上秘笈）
            int[] bookEffect = null;            // 武学（秘笈）那部分增量，必须在 try 里量（基线随后就销毁）
            int[] equipDelta = null;           // 所选装备这次算出来的增量（只用于非赵活角色）
            // 赵活用「新游戏初始」数值，不读当前存档
            bool initialStat = build != null && build.CharId == PlayerKey;
            bool prevComputing = Computing;
            try
            {
                snap.Capture(build);
                Computing = true;
                ResetGlobals(psm, books);
                if (initialStat) ResetStatsToDefault(psm);
                else ApplyBaseStats(psm, baseStat);
                ApplyTalentLevels(psm, build, snap);
                // 4.23.31：武学（秘笈）那部分单独度量，数值页的覆盖值只代表「人物自身」。
                // 先在还没上秘笈的状态上算一份基线，上完秘笈再算一份，两者差值就是武学那部分。
                bool hasBooks = build?.Books != null && build.Books.Count > 0;
                if (hasBooks)
                {
                    bookBase = UnityEngine.Object.Instantiate(baseStat);
                    bookBase.name = baseStat.name + "_bookbase";
                    _statDataField.SetValue(action.Stat, bookBase);
                    try { _setPlayerStat.Invoke(manager, null); }
                    catch (TargetInvocationException e) { Plugin.Log.LogError("[arena] 武学基线计算失败: " + e.InnerException); }
                }
                ApplyBooks(build, snap);

                // 先在「不带所选装备」的全局状态上算一份基线，稍后取差值得到装备增量。
                // 装备加成走的是全局（玩家）数值管线，而 NPC 的血量/气力最后又会被 baseStat 覆盖，
                // 所以统一用「基线 + 增量」的方式落到每个角色身上。
                // 原版装备加成走的是全局（玩家）数值管线，NPC 自己的血量/气力又会被 baseStat 覆盖，
                // 所以只能把「装备带来的增量」单独加到 NPC 身上，否则只有赵活吃得到（4.18.2）。
                bool needDelta = build?.Equips != null && build.Equips.Count > 0;
                if (needDelta)
                {
                    baseScratch = UnityEngine.Object.Instantiate(baseStat);
                    baseScratch.name = baseStat.name + "_equipbase";
                    _statDataField.SetValue(action.Stat, baseScratch);
                    try { _setPlayerStat.Invoke(manager, null); }
                    catch (TargetInvocationException e) { Plugin.Log.LogError("[arena] 装备基线计算失败: " + e.InnerException); }
                }

                ApplyEquips(psm, build, snap);

                scratch = UnityEngine.Object.Instantiate(baseStat);
                scratch.name = baseStat.name + "_scratch";
                _statDataField.SetValue(action.Stat, scratch);

                try
                {
                    _setPlayerStat.Invoke(manager, null);
                }
                catch (TargetInvocationException e)
                {
                    Plugin.Log.LogError("[arena] SetPlayerStat failed: " + e.InnerException);
                }
                // 记下这一侧 build 自己的毒麻加成（此时 psm 还是本次 build 的数值）
                try
                {
                    LastWeaponPoisonAddition = action.Stat.WeaponPoisonValueAddition;
                    LastWeaponParalyzedAddition = action.Stat.WeaponParalyzedValueAddition;
                }
                catch (Exception ex)
                {
                    LastWeaponPoisonAddition = 0;
                    LastWeaponParalyzedAddition = 0;
                    Plugin.Log.LogWarning("[arena] 读取毒麻加成失败：" + ex.Message);
                }

                result = UnityEngine.Object.Instantiate(baseStat);
                result.name = baseStat.name + "_arena";
                TrackClone(result);
                if (needDelta && baseScratch != null) equipDelta = EquipDeltaOf(scratch, baseScratch);
                // 有装备时先铺「不带装备」的基线，装备带来的那部分统一用 equipDelta 补，
                // 赵活和 NPC 走同一套逻辑，也不会重复加。
                CombatStat srcStat = (needDelta && baseScratch != null) ? baseScratch : scratch;
                CopyComputed(srcStat, result);
                if (!initialStat)
                {
                    RestoreBaseMinimum(result, baseStat);
                }
                else
                {
                    // 初始状态：血量/气力直接用新游戏算出来的值
                    result.MaxHealth = Mathf.Max(1, srcStat.MaxHealth);
                    result.DefaultHealth = result.MaxHealth;
                    result.CurrentHealth = result.MaxHealth;
                    result.MaxStamina = Mathf.Max(1, srcStat.MaxStamina);
                    int def0 = srcStat.DefaultStamina > 0 ? srcStat.DefaultStamina : Mathf.Max(1, result.MaxStamina / 3);
                    result.DefaultStamina = Mathf.Clamp(def0, 1, result.MaxStamina);
                }
                MergeTalentItems(result, baseStat, build);
                CheckStats(build, result, baseStat, initialStat);
                if (Plugin.DebugMode)
                    Plugin.Log.LogInfo($"[calc] {baseStat.Name} initial={initialStat} baseHp={baseStat.MaxHealth} calcHp={scratch.MaxHealth} calcStr={scratch.Strength} books={build.Books.Count} equips={build.Equips.Count} talents={build.Talents.Count}");
                // 4.23.31：武学增量 = 上秘笈后（不带装备那份）− 上秘笈前。
                // 必须在这里量：baseScratch / bookBase 在 finally 里就被销毁了。
                CombatStat noEquip = (needDelta && baseScratch != null) ? baseScratch : scratch;
                if (bookBase != null && noEquip != null)
                {
                    bookEffect = EquipEffectOf(ReadDeltaStats(bookBase), noEquip);
                    // 非赵活的血量/气力最后会被角色自带值盖住，武学在那两项上加的到不了场上，别算进去
                    if (bookEffect != null && !initialStat && bookEffect.Length > 1)
                    {
                        bookEffect[0] = 0;
                        bookEffect[1] = 0;
                    }
                }
            }
            finally
            {
                // 每一步单独兜底：任何一步抛异常都不能把 Computing 永久留在 true，
                // 否则启动时挂的 GameStat / MartialModifyStatEvent 前缀会让全游戏的数值事件被静默。
                try { _statDataField.SetValue(action.Stat, originalData); }
                catch (Exception e) { Plugin.Log.LogWarning("[arena] 还原 Stat 数据失败：" + e.Message); }
                try { if (scratch != null) { UnityEngine.Object.Destroy(scratch); scratch = null; } }
                catch (Exception e) { Plugin.Log.LogWarning("[arena] 销毁 scratch 失败：" + e.Message); }
                try { if (baseScratch != null) { UnityEngine.Object.Destroy(baseScratch); baseScratch = null; } }
                catch (Exception e) { Plugin.Log.LogWarning("[arena] 销毁装备基线失败：" + e.Message); }
                try { if (bookBase != null) { UnityEngine.Object.Destroy(bookBase); bookBase = null; } }
                catch (Exception e) { Plugin.Log.LogWarning("[arena] 销毁武学基线失败：" + e.Message); }
                try { snap.Restore(); }
                catch (Exception e) { Plugin.Log.LogError("[arena] 快照还原失败（存档可能残留改动）：" + e); }
                Computing = prevComputing;
            }

            if (result == null) return null;

            if (!initialStat)
            {
                // Keep the character's own health / stamina pools; 武學 mainly reshapes
                // the six combat attributes and the derived combat formulas.
                result.MaxHealth = baseStat.MaxHealth > 0 ? baseStat.MaxHealth : Mathf.Max(100, result.MaxHealth);
                result.DefaultHealth = result.MaxHealth;
                result.DefaultStamina = baseStat.DefaultStamina > 0 ? baseStat.DefaultStamina : Mathf.Max(5, baseStat.MaxStamina / 3);
                result.MaxStamina = baseStat.MaxStamina > 0 ? baseStat.MaxStamina : result.DefaultStamina;
            }
            result.CurrentHealth = result.MaxHealth;
            result.CurrentStamina = result.DefaultStamina;
            result.CurrentPoisonValue = 0;
            result.CurrentParalyzedValue = 0;
            if (result.WeaponPoisonValue <= 0) result.WeaponPoisonValue = 20;
            if (result.WeaponParalyzedValue <= 0) result.WeaponParalyzedValue = 20;
            if (build != null && build.CarryHealth > 0)
            {
                int ch = Mathf.Clamp(build.CarryHealth, 1, Mathf.Max(1, result.MaxHealth));
                result.MaxHealth = Mathf.Max(result.MaxHealth, ch);
                result.DefaultHealth = result.MaxHealth;
                result.CurrentHealth = ch;
            }
            if (build != null && build.CarryStamina > 0)
            {
                int cs = Mathf.Clamp(build.CarryStamina, 0, Mathf.Max(1, result.MaxStamina));
                result.DefaultStamina = Mathf.Max(result.DefaultStamina, 1);
                result.CurrentStamina = cs;
            }
            if (equipDelta != null && HasAnyDelta(equipDelta))
            {
                ApplyEquipDelta(result, equipDelta);
                if (Plugin.DebugMode)
                    Plugin.Log.LogInfo("[arena] 装备增量 " + baseStat.name + "：" + DeltaText(equipDelta));
            }
            // 游戏管线没给到的属性，用装备自己写的「决斗关联数值」直接补（武器/暗器类靠这一条）
            int[] beforeDeclared = ReadDeltaStats(result);
            int declaredApplied = ApplyEquipDeclared(result, build, equipDelta);
            int[] declaredEffect = EquipEffectOf(beforeDeclared, result);
            if (equipDelta != null && !HasAnyDelta(equipDelta) && declaredApplied <= 0 && build?.Equips != null)
            {
                // 选了装备但数值完全没变：这件装备在这次决斗里没有可用的数值链路（多为纯外观/暗器类）
                foreach (var k in build.Equips.Keys)
                    if (!ArenaData.IsCustomEquip(k) && _noDeltaWarned.Add(k))
                    {
                        var ei = ArenaData.GetEquip(k);
                        Plugin.Log.LogWarning("[arena] 装备「" + (ei != null ? ei.Name : k) + "」在这次决斗里没有产生任何数值变化");
                    }
            }
            // 4.23.31：result 到这里已经是「自身 + 武学 + 装备」。三层分别度量：
            //   武学 = 上秘笈后 − 上秘笈前（bookEffect，在 try 里量好）；装备 = 装备增量 + 装备自己声明的关联数值；
            //   剩下的算「自身」。数值页的覆盖值只替换自身那一层，武学与装备各自再叠回去。
            // 以前覆盖值放在最后整值写，武学那份（以及 4.23.30 之前的装备那份）会被一起吞掉。
            int[] equipEffect = new int[19];
            if (equipDelta != null)
                for (int i = 0; i < equipEffect.Length && i < equipDelta.Length; i++) equipEffect[i] = equipDelta[i];
            if (declaredEffect != null)
                for (int i = 0; i < equipEffect.Length && i < declaredEffect.Length; i++) equipEffect[i] += declaredEffect[i];
            // 4.29.29：自制装备没有 UpgradeItemData 资产，游戏管线一个数都不会给；
            // 在这里叠进「装备那一份」，面板三层归属、战斗里的 LiveEquipEffect、数值页覆盖语义都跟原版装备一致。
            int[] customEquip = ArenaData.CustomEquipDelta(build);
            if (customEquip != null && HasAnyDelta(customEquip))
            {
                for (int i = 0; i < equipEffect.Length && i < customEquip.Length; i++) equipEffect[i] += customEquip[i];
                int[] beforeCustomEq = ReadDeltaStats(result);
                if (beforeCustomEq != null)
                {
                    for (int i = 0; i < beforeCustomEq.Length && i < customEquip.Length; i++)
                    {
                        if (customEquip[i] == 0) continue;
                        WriteDeltaStat(result, i, Mathf.Clamp(beforeCustomEq[i] + customEquip[i], 0, 99999));
                    }
                }
            }
            // 4.29.26（需求③）：自制武学没有 Book 资产、自制技能借的是别人的技能，两份数值都不走游戏管线，
            // 必须在这里叠进 result —— 否则面板「自身 = 总和 − 武学 − 装备」会把这一份当成不存在（勾了武学数值不变）。
            // 原版武学已包含在 result 中。自制武学和技能只加一次，分别记入面板的武学和技能栏。
            var customContent = new int[EquipDeltaNames.Length];
            AddCustomBookEffect(build, customContent);
            if (bookEffect == null) bookEffect = new int[customContent.Length];
            var customSkill = new int[customContent.Length];
            AddCustomSkillEffect(build, customSkill);
            LastCustomSkillEffect = customSkill;
            for (int i = 0; i < customContent.Length; i++)
            {
                bookEffect[i] += customContent[i];
                customContent[i] += customSkill[i];
            }
            if (customContent != null && HasAnyDelta(customContent))
            {
                int[] beforeCustom = ReadDeltaStats(result);
                if (beforeCustom != null)
                {
                    for (int i = 0; i < beforeCustom.Length && i < customContent.Length; i++)
                    {
                        if (customContent[i] == 0) continue;
                        WriteDeltaStat(result, i, Mathf.Clamp(beforeCustom[i] + customContent[i], 0, 99999));
                    }
                }
            }
            int[] withAll = ReadDeltaStats(result);
            if (withAll != null)
            {
                int[] ownStats = new int[withAll.Length];
                int[] addOn = new int[withAll.Length];
                for (int i = 0; i < withAll.Length; i++)
                {
                    int bk = bookEffect != null && i < bookEffect.Length ? bookEffect[i] : 0;
                    int eq = i < equipEffect.Length ? equipEffect[i] : 0;
                    addOn[i] = bk + eq + customSkill[i];
                    ownStats[i] = Mathf.Max(0, withAll[i] - addOn[i]);
                }
                if (build?.Overrides != null && build.Overrides.Count > 0) ApplyOverrides(result, build, addOn);
                LastOwnStats = ownStats;
                LastBookEffect = bookEffect;
                LastEquipEffect = equipEffect;
            }
            // 覆盖了血量时，武学/装备那份是之后才叠上去的，这里把当前血量补满（否则开局残血）。
            if (build?.Overrides?.ContainsKey("hp") == true || customContent[0] != 0 || customEquip[0] != 0)
            {
                result.DefaultHealth = result.MaxHealth;
                result.CurrentHealth = build != null && build.CarryHealth > 0
                    ? Mathf.Min(build.CarryHealth, result.MaxHealth) : result.MaxHealth;
            }
            // 4.23.37：天赋被动（B_Stat_001 / 012 / 026 那套加法）只在「显示口径」里算一次。
            // 不能烘进 result —— 战斗里 AddTalents 会真的给 CombatStatItem 加一遍，烘进来就重复了。
            int[] displayStats;
            LastTalentEffect = TalentEffect(result, manager, out displayStats);
            if (LastTalentEffect != null)
                for (int i = 0; i < customSkill.Length && i < LastTalentEffect.Length; i++)
                    LastTalentEffect[i] += customSkill[i];
            LastDisplayStats = displayStats;
            LastDerived = DerivedOf(result, manager, displayStats);
            return result;
        }

        /// <summary>数值自检：只在 debug.flag 下输出，发现异常写 Warning。</summary>
        private static void CheckStats(FighterBuild build, CombatStat r, CombatStat b, bool initial)
        {
            if (!Plugin.DebugMode || r == null || b == null) return;
            try
            {
                var bad = new List<string>();
                if (r.MaxHealth <= 0) bad.Add("血量=" + r.MaxHealth);
                if (r.MaxStamina <= 0) bad.Add("气力=" + r.MaxStamina);
                if (r.DefaultHealth > r.MaxHealth) bad.Add("默认血量>上限");
                if (r.DefaultStamina > r.MaxStamina) bad.Add("默认气力>上限");
                void C(string label, int cur, int baseVal)
                {
                    if (cur < 0) { bad.Add(label + "为负(" + cur + ")"); return; }
                    if (!initial && cur < baseVal) bad.Add(label + "低于自带(" + cur + "<" + baseVal + ")");
                }
                C("体魄", r.Strength, b.Strength);
                C("内力", r.Stamina, b.Stamina);
                C("轻功", r.Dexterity, b.Dexterity);
                C("嘴力", r.Talking, b.Talking);
                C("防御", r.Defence, b.Defence);
                C("刀剑", r.Sword, b.Sword);
                C("拳掌", r.Fist, b.Fist);
                C("暗器", r.MartialWeapon, b.MartialWeapon);
                C("阴阳", r.Internal, b.Internal);
                C("道德", r.Karma, b.Karma);
                C("修养", r.Training, b.Training);
                string who = build != null ? BaseNameOf(build.CharId) : "?";
                if (bad.Count > 0)
                    Plugin.Log.LogWarning("[check] " + who + " 数值异常：" + string.Join("，", bad));
                else
                    Plugin.Log.LogInfo("[check] " + who + " ok hp=" + r.MaxHealth + " st=" + r.MaxStamina
                        + " 体魄=" + r.Strength + " 内力=" + r.Stamina + " 轻功=" + r.Dexterity
                        + " 刀剑=" + r.Sword + " 拳掌=" + r.Fist + " 暗器=" + r.MartialWeapon
                        + " 防御=" + r.Defence + " 阴阳=" + r.Internal + " 技能=" + (r.TalentItems?.Count ?? 0));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[check] failed: " + e.Message); }
        }

        /// <summary>
        /// 计算值不得低于角色自带的数值。
        /// 原版 GameStat 有 _min/_max 上限（按玩家设计），NPC 的原始属性可能超过上限，
        /// 直接被 Clamp 掉就会「算出来比自带值还低」，这里以自带值为下限兜住。
        /// </summary>
        private static void RestoreBaseMinimum(CombatStat result, CombatStat baseStat)
        {
            if (result == null || baseStat == null) return;
            result.Strength = Mathf.Max(result.Strength, baseStat.Strength);
            result.Stamina = Mathf.Max(result.Stamina, baseStat.Stamina);
            result.Dexterity = Mathf.Max(result.Dexterity, baseStat.Dexterity);
            result.Talking = Mathf.Max(result.Talking, baseStat.Talking);
            result.Fate = Mathf.Max(result.Fate, baseStat.Fate);
            result.Defence = Mathf.Max(result.Defence, baseStat.Defence);
            result.Sword = Mathf.Max(result.Sword, baseStat.Sword);
            result.Fist = Mathf.Max(result.Fist, baseStat.Fist);
            result.MartialWeapon = Mathf.Max(result.MartialWeapon, baseStat.MartialWeapon);
            result.Internal = Mathf.Max(result.Internal, baseStat.Internal);
            result.PoisonResist = Mathf.Max(result.PoisonResist, baseStat.PoisonResist);
            result.ParalyzedResist = Mathf.Max(result.ParalyzedResist, baseStat.ParalyzedResist);
            result.Training = Mathf.Max(result.Training, baseStat.Training);
            result.Karma = Mathf.Max(result.Karma, baseStat.Karma);
            result.Disposition = Mathf.Max(result.Disposition, baseStat.Disposition);
            result.Behaviour = Mathf.Max(result.Behaviour, baseStat.Behaviour);
            result.Mental = Mathf.Max(result.Mental, baseStat.Mental);
            result.TotalMartial = Mathf.Max(result.TotalMartial, baseStat.TotalMartial);
        }

        private static void MergeTalentItems(CombatStat result, CombatStat baseStat, FighterBuild build)
        {
            result.TalentItems = NativeTalentItems(build, baseStat.TalentItems);
        }

        /// <summary>
        /// 把 build.Overrides（自身数值，不含装备）写进 stat。
        /// 4.23.30：override 记的是人物自己的数值，装备加成叠在它上面，不再被整值覆盖。
        /// 传 addEquip 时把同一套下标（<see cref="EquipDeltaNames"/>）的装备增量一起加上。
        /// </summary>
        public static void ApplyOverrides(CombatStat stat, FighterBuild build, int[] addEquip = null)
        {
            if (stat == null || build?.Overrides == null) return;
            foreach (var kv in build.Overrides)
            {
                int v = kv.Value;
                if (addEquip != null)
                {
                    int ai = OverrideIndex(kv.Key);
                    if (ai >= 0 && ai < addEquip.Length) v += addEquip[ai];
                }
                switch (kv.Key)
                {
                    case "hp":
                        stat.MaxHealth = Mathf.Max(1, v);
                        stat.DefaultHealth = stat.MaxHealth;
                        stat.CurrentHealth = stat.MaxHealth;
                        break;
                    case "mp":
                        // 只改「气力上限」：开局气力沿用角色本身的气势值，不会因为上限调高就开局满气
                        stat.MaxStamina = Mathf.Max(1, v);
                        if (stat.DefaultStamina <= 0) stat.DefaultStamina = Mathf.Max(1, stat.MaxStamina / 3);
                        stat.DefaultStamina = Mathf.Clamp(stat.DefaultStamina, 1, stat.MaxStamina);
                        if (stat.CurrentStamina <= 0) stat.CurrentStamina = stat.DefaultStamina;
                        stat.CurrentStamina = Mathf.Clamp(stat.CurrentStamina, 0, stat.MaxStamina);
                        break;
                    case "str": stat.Strength = ClampStat(v); break;
                    case "sta": stat.Stamina = ClampStat(v); break;
                    case "dex": stat.Dexterity = ClampStat(v); break;
                    case "talk": stat.Talking = ClampStat(v); break;
                    case "fate": stat.Fate = Mathf.Max(0, v); break;
                    case "def": stat.Defence = ClampStat(v); break;
                    case "sword": stat.Sword = ClampStat(v); break;
                    case "fist": stat.Fist = ClampStat(v); break;
                    case "wpn": stat.MartialWeapon = ClampStat(v); break;
                    case "inner": stat.Internal = ClampStat(v); break;
                    case "yinyang": stat.Internal = ClampStat(v); break;   // 数值页「阴阳」用的键
                    case "pres": stat.PoisonResist = Mathf.Max(0, v); break;
                    case "pares": stat.ParalyzedResist = Mathf.Max(0, v); break;
                    case "training": stat.Training = ClampStat(v); break;
                    case "karma": stat.Karma = ClampStat(v); break;
                    case "disp": stat.Disposition = ClampStat(v); break;
                    case "beh": stat.Behaviour = ClampStat(v); break;
                    case "mental": stat.Mental = ClampStat(v); break;
                    case "total": stat.TotalMartial = Mathf.Max(0, v); break;
                }
            }
        }

        private static int ClampStat(int v)
        {
            return Mathf.Clamp(v, 0, 999);
        }

        /// <summary>数值页的覆盖键 → 19 项下标（同 EquipDeltaNames），不在这张表里返回 -1。</summary>
        public static int OverrideIndex(string key)
        {
            switch (key)
            {
                case "hp": return 0;
                case "mp": return 1;
                case "str": return 2;
                case "sta": return 3;
                case "dex": return 4;
                case "training": return 5;
                case "talk": return 6;
                case "fate": return 7;
                case "def": return 8;
                case "karma": return 9;
                case "disp": return 10;
                case "beh": return 11;
                case "sword": return 12;
                case "fist": return 13;
                case "wpn": return 14;
                case "inner": return 15;
                case "yinyang": return 15;
                case "pres": return 16;
                case "pares": return 17;
                case "mental": return 18;
                default: return -1;
            }
        }

        /// <summary>19 项下标 → 数值页的覆盖键。</summary>
        public static string DeltaStatKey(int index)
        {
            switch (index)
            {
                case 0: return "hp";
                case 1: return "mp";
                case 2: return "str";
                case 3: return "sta";
                case 4: return "dex";
                case 5: return "training";
                case 6: return "talk";
                case 7: return "fate";
                case 8: return "def";
                case 9: return "karma";
                case 10: return "disp";
                case 11: return "beh";
                case 12: return "sword";
                case 13: return "fist";
                case 14: return "wpn";
                case 15: return "inner";
                case 16: return "pres";
                case 17: return "pares";
                case 18: return "mental";
                default: return null;
            }
        }

        /// <summary>4.29.27：CombatStat 里另存的 8 项（游戏数值管线不给，但决斗里真的参与计算）。</summary>
        public static readonly string[] ExtraStatKeys =
        {
            "wpoison", "wnerve", "stab", "blockcut", "hdmg", "hit", "dice", "atkdice"
        };

        public static int ExtraCount { get { return DeclaredExtraNames.Length; } }

        /// <summary>8 项的键或中文名 → 0–7，不认识返回 -1。</summary>
        public static int ExtraIndex(string key)
        {
            if (string.IsNullOrEmpty(key)) return -1;
            string k = key.Trim().ToLowerInvariant();
            for (int i = 0; i < ExtraStatKeys.Length; i++)
                if (ExtraStatKeys[i] == k) return i;
            string t = key.Trim();
            for (int i = 0; i < DeclaredExtraNames.Length; i++)
                if (DeclaredExtraNames[i] == t) return i;
            return -1;
        }

        /// <summary>自定义步骤的数值键 → 27 项下标（0–18 数值页，19–26 上面那 8 项）。</summary>
        public static int StepIndex(string key)
        {
            int i = OverrideIndex((key ?? "").Trim().ToLowerInvariant());
            if (i >= 0) return i;
            int e = ExtraIndex(key);
            return e < 0 ? -1 : EquipDeltaNames.Length + e;
        }

        public static string StepStatKey(int idx)
        {
            if (idx < EquipDeltaNames.Length) return DeltaStatKey(idx);
            int e = idx - EquipDeltaNames.Length;
            return (e >= 0 && e < ExtraStatKeys.Length) ? ExtraStatKeys[e] : null;
        }

        public static string StepStatName(int idx)
        {
            if (idx >= 0 && idx < EquipDeltaNames.Length) return EquipDeltaNames[idx];
            int e = idx - EquipDeltaNames.Length;
            return (e >= 0 && e < DeclaredExtraNames.Length) ? DeclaredExtraNames[e] : ("#" + idx);
        }

        public static int ReadExtraStat(CombatStat s, int idx)
        {
            if (s == null) return 0;
            switch (idx)
            {
                case 0: return s.WeaponPoisonValue;
                case 1: return s.WeaponParalyzedValue;
                case 2: return s.AttackDamageAddition;
                case 3: return s.DefenceAddition;
                case 4: return s.WeaponDamageAddition;
                case 5: return s.WeaponHitAddition;
                case 6: return s.WeaponDiceAddition;
                case 7: return s.AttackDiceAddition;
                default: return 0;
            }
        }

        public static void WriteExtraStat(CombatStat s, int idx, int v)
        {
            if (s == null) return;
            v = Mathf.Clamp(v, -99999, 99999);
            switch (idx)
            {
                case 0: s.WeaponPoisonValue = Mathf.Max(0, v); break;
                case 1: s.WeaponParalyzedValue = Mathf.Max(0, v); break;
                case 2: s.AttackDamageAddition = v; break;
                case 3: s.DefenceAddition = v; break;
                case 4: s.WeaponDamageAddition = v; break;
                case 5: s.WeaponHitAddition = v; break;
                case 6: s.WeaponDiceAddition = v; break;
                case 7: s.AttackDiceAddition = v; break;
            }
        }
        /// <summary>按 19 项的顺序读出一份数值快照（装备增量也用同一套顺序）。</summary>
        public static int[] ReadDeltaStats(CombatStat s)
        {
            if (s == null) return null;
            return new[]
            {
                s.MaxHealth, s.MaxStamina, s.Strength, s.Stamina, s.Dexterity, s.Training,
                s.Talking, s.Fate, s.Defence, s.Karma, s.Disposition, s.Behaviour,
                s.Sword, s.Fist, s.MartialWeapon, s.Internal, s.PoisonResist, s.ParalyzedResist, s.Mental
            };
        }

        /// <summary>按 19 项下标把数值写回（战斗里改数值用；血量/气力顺带夹住当前值与默认值）。</summary>
        public static void WriteDeltaStat(CombatStat s, int idx, int v)
        {
            if (s == null) return;
            switch (idx)
            {
                case 0:
                    {
                        int cur = s.CurrentHealth;
                        int max = Mathf.Max(1, v);
                        s.MaxHealth = max;
                        s.DefaultHealth = max;
                        s.CurrentHealth = cur <= 0 ? max : Mathf.Clamp(cur, 1, max);
                        break;
                    }
                case 1:
                    {
                        int cur = s.CurrentStamina;
                        int max = Mathf.Max(1, v);
                        s.MaxStamina = max;
                        if (s.DefaultStamina <= 0) s.DefaultStamina = Mathf.Max(1, max / 3);
                        s.DefaultStamina = Mathf.Clamp(s.DefaultStamina, 1, max);
                        s.CurrentStamina = Mathf.Clamp(cur <= 0 ? s.DefaultStamina : cur, 0, max);
                        break;
                    }
                case 2: s.Strength = ClampStat(v); break;
                case 3: s.Stamina = ClampStat(v); break;
                case 4: s.Dexterity = ClampStat(v); break;
                case 5: s.Training = ClampStat(v); break;
                case 6: s.Talking = ClampStat(v); break;
                case 7: s.Fate = Mathf.Max(0, v); break;
                case 8: s.Defence = ClampStat(v); break;
                case 9: s.Karma = ClampStat(v); break;
                case 10: s.Disposition = ClampStat(v); break;
                case 11: s.Behaviour = ClampStat(v); break;
                case 12: s.Sword = ClampStat(v); break;
                case 13: s.Fist = ClampStat(v); break;
                case 14: s.MartialWeapon = ClampStat(v); break;
                case 15: s.Internal = ClampStat(v); break;
                case 16: s.PoisonResist = Mathf.Max(0, v); break;
                case 17: s.ParalyzedResist = Mathf.Max(0, v); break;
                case 18: s.Mental = ClampStat(v); break;
            }
        }

        /// <summary>装备增量 = 带装备后的数值 − 之前的数值（19 项）。</summary>
        private static int[] EquipEffectOf(int[] before, CombatStat after)
        {
            int[] now = ReadDeltaStats(after);
            if (before == null || now == null) return null;
            int n = Mathf.Min(before.Length, now.Length);
            var d = new int[now.Length];
            for (int i = 0; i < n; i++) d[i] = now[i] - before[i];
            return d;
        }

        private static void CopyComputed(CombatStat src, CombatStat dst)
        {
            dst.Strength = src.Strength;
            dst.Stamina = src.Stamina;
            dst.Dexterity = src.Dexterity;
            dst.Talking = src.Talking;
            dst.Fate = src.Fate;
            dst.Defence = src.Defence;
            dst.Karma = src.Karma;
            dst.Disposition = src.Disposition;
            dst.Behaviour = src.Behaviour;
            dst.Training = src.Training;
            dst.Sword = src.Sword;
            dst.Fist = src.Fist;
            dst.MartialWeapon = src.MartialWeapon;
            dst.Internal = src.Internal;
            dst.PoisonResist = src.PoisonResist;
            dst.ParalyzedResist = src.ParalyzedResist;
            dst.Mental = src.Mental;
            dst.TotalMartial = src.TotalMartial;
            dst.TalentItems = src.TalentItems != null
                ? new List<CombatTalentItem>(src.TalentItems)
                : new List<CombatTalentItem>();
        }

        private static readonly string[] EquipDeltaNames =
        {
            "体力", "气力", "体魄", "内力", "轻功", "修养", "嘴力", "命运", "防御",
            "道德", "性情", "处世", "刀剑", "拳掌", "暗器", "内功", "抗毒", "抗麻", "心相"
        };

        /// <summary>装备带来的增量 = (带装备的玩家侧数值) - (不带装备的玩家侧数值)。</summary>
        private static int[] EquipDeltaOf(CombatStat withEquip, CombatStat baseline)
        {
            return new[]
            {
                withEquip.MaxHealth - baseline.MaxHealth,
                withEquip.MaxStamina - baseline.MaxStamina,
                withEquip.Strength - baseline.Strength,
                withEquip.Stamina - baseline.Stamina,
                withEquip.Dexterity - baseline.Dexterity,
                withEquip.Training - baseline.Training,
                withEquip.Talking - baseline.Talking,
                withEquip.Fate - baseline.Fate,
                withEquip.Defence - baseline.Defence,
                withEquip.Karma - baseline.Karma,
                withEquip.Disposition - baseline.Disposition,
                withEquip.Behaviour - baseline.Behaviour,
                withEquip.Sword - baseline.Sword,
                withEquip.Fist - baseline.Fist,
                withEquip.MartialWeapon - baseline.MartialWeapon,
                withEquip.Internal - baseline.Internal,
                withEquip.PoisonResist - baseline.PoisonResist,
                withEquip.ParalyzedResist - baseline.ParalyzedResist,
                withEquip.Mental - baseline.Mental
            };
        }

        /// <summary>装备「决斗关联数值」里的属性名 → 增量数组下标（与 EquipDeltaNames 对应）。</summary>
        private static readonly string[][] DeclaredKeywords =
        {
            new[] { "氣血", "气血", "血量", "生命" },        // 0 体力上限
            new[] { "氣力", "气力", "精氣", "精气" },        // 1 气力上限
            new[] { "體魄", "体魄", "體力", "体力" },        // 2 体魄
            new[] { "內力", "内力" },                          // 3 内力
            new[] { "輕功", "轻功" },                          // 4 轻功
            new[] { "修養", "修养" },                          // 5 修养
            new[] { "嘴力" },                                   // 6 嘴力
            new[] { "命運", "命运" },                          // 7 命运
            new[] { "防禦", "防御" },                          // 8 防御
            new[] { "道德" },                                   // 9 道德
            new[] { "性情" },                                   // 10 性情
            new[] { "處世", "处世" },                          // 11 处世
            new[] { "刀劍", "刀剑" },                          // 12 刀剑
            new[] { "拳掌" },                                   // 13 拳掌
            new[] { "暗器", "武功暗器" },                      // 14 暗器
            new[] { "內功", "内功", "陰陽", "阴阳" },      // 15 内功
            new[] { "抗毒" },                                   // 16 抗毒
            new[] { "抗麻" },                                   // 17 抗麻
            new[] { "心相" },                                   // 18 心相
            new[] { "血毒", "毒傷", "毒伤", "劇毒", "剧毒", "毒" },  // 19 武器血毒值
            new[] { "神經毒", "神经毒", "麻痺", "麻痹" },        // 20 武器神经毒值
            new[] { "捅人", "攻擊傷害", "攻击伤害" },            // 21 捅人伤害
            new[] { "備揍", "备揍" },                            // 22 备揍减免
            new[] { "暗器傷害", "暗器伤害", "武器傷害", "武器伤害" }, // 23 暗器伤害
            new[] { "命中" },                                    // 24 命中
            new[] { "骰" },                                      // 25 骰子加成
            new[] { "攻擊骰", "攻击骰" },                        // 26 攻击骰加成
        };

        /// <summary>
        /// 关键词匹配顺序：特定词必须先于泛用词（「神经毒」不能被「毒」抢走、「暗器伤害」不能被「暗器」抢走、
        /// 「抗毒/抗麻」要先于「毒/麻」）。
        /// </summary>
        private static readonly int[] DeclaredMatchOrder =
        {
            // 4.29.32：「攻擊骰」(26) 必须排在泛用的「骰」(25) 之前，否则「攻擊骰 +1」会被认成骰子加成。
            23, 21, 22, 24, 26, 25, 16, 17, 20, 19, 14, 12, 13,
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 15, 18
        };

        /// <summary>从本地化的效果文字里认属性名（例如「防禦 +12」）。</summary>
        private static int MapDeclaredStat(string text)
        {
            if (string.IsNullOrEmpty(text)) return -1;
            // 带「上限」的先判：体力/气血上限 → 血量池，内力/气力上限 → 气力池
            if (text.IndexOf("上限", StringComparison.Ordinal) >= 0)
            {
                if (HasAnyWord(text, 0)) return 0;
                if (HasAnyWord(text, 1)) return 1;
            }
            for (int n = 0; n < DeclaredMatchOrder.Length; n++)
            {
                int i = DeclaredMatchOrder[n];
                if (HasAnyWord(text, i)) return i;
            }
            return -1;
        }

        private static bool HasAnyWord(string text, int idx)
        {
            if (idx < 0 || idx >= DeclaredKeywords.Length) return false;
            var ks = DeclaredKeywords[idx];
            if (ks == null) return false;
            for (int i = 0; i < ks.Length; i++)
                if (text.IndexOf(ks[i], StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        private static readonly string[] DeclaredExtraNames =
        {
            "武器血毒值", "武器神经毒值", "捅人伤害加成", "备揍减免",
            "暗器伤害加成", "命中加成", "骰子加成", "攻击骰加成"
        };

        private static string DeclaredStatLabel(int idx)
        {
            if (idx < 0) return "?";
            if (idx < EquipDeltaNames.Length) return EquipDeltaNames[idx];
            int k = idx - EquipDeltaNames.Length;
            return k >= 0 && k < DeclaredExtraNames.Length ? DeclaredExtraNames[k] : ("#" + idx);
        }

        private static void AddDeclared(CombatStat r, int idx, int value)
        {
            if (value == 0) return;
            switch (idx)
            {
                case 0:
                    r.MaxHealth = Mathf.Max(1, r.MaxHealth + value);
                    r.DefaultHealth = Mathf.Max(1, r.DefaultHealth + value);
                    r.CurrentHealth = Mathf.Min(r.MaxHealth, Mathf.Max(0, r.CurrentHealth) + value);
                    break;
                case 1:
                    r.MaxStamina = Mathf.Max(1, r.MaxStamina + value);
                    r.DefaultStamina = Mathf.Max(1, r.DefaultStamina + value);
                    break;
                case 2: r.Strength += value; break;
                case 3: r.Stamina += value; break;
                case 4: r.Dexterity += value; break;
                case 5: r.Training += value; break;
                case 6: r.Talking += value; break;
                case 7: r.Fate += value; break;
                case 8: r.Defence += value; break;
                case 9: r.Karma += value; break;
                case 10: r.Disposition += value; break;
                case 11: r.Behaviour += value; break;
                case 12: r.Sword += value; break;
                case 13: r.Fist += value; break;
                case 14: r.MartialWeapon += value; break;
                case 15: r.Internal += value; break;
                case 16: r.PoisonResist += value; break;
                case 17: r.ParalyzedResist += value; break;
                case 18: r.Mental += value; break;
                case 19: r.WeaponPoisonValue = Mathf.Max(0, r.WeaponPoisonValue + value); break;
                case 20: r.WeaponParalyzedValue = Mathf.Max(0, r.WeaponParalyzedValue + value); break;
                case 21: r.AttackDamageAddition += value; break;
                case 22: r.DefenceAddition += value; break;
                case 23: r.WeaponDamageAddition += value; break;
                case 24: r.WeaponHitAddition += value; break;
                case 25: r.WeaponDiceAddition += value; break;
                case 26: r.AttackDiceAddition += value; break;
            }
        }

        /// <summary>
        /// 游戏数值管线没提供、但装备自己声明了的加成就直接补上：
        /// 逐项读 CombatRelationItem 的数值（按等级换算），只有在该属性增量为 0 时才补，避免和管线重复。
        /// 武器/暗器类装备在原版决斗里改数值也走这条声明数据（效果文字里写着加什么）。
        /// </summary>
        private static int ApplyEquipDeclared(CombatStat result, FighterBuild build, int[] delta)
        {
            if (result == null || build?.Equips == null || build.Equips.Count == 0) return 0;
            int applied = 0;
            foreach (var kv in build.Equips)
            {
                var info = ArenaData.GetEquip(kv.Key);
                var item = info?.Data;
                if (item == null) continue;
                int level = Mathf.Clamp(kv.Value, 0, Mathf.Max(0, item.LevelCounts));
                if (level <= 0) continue;
                try
                {
                    var rels = item.CombatRelationItem;
                    if (rels == null) continue;
                    for (int r = 0; r < rels.Length; r++)
                    {
                        var rel = rels[r];
                        if (rel == null) continue;
                        if (_relationConvertFieldCache == null)
                            _relationConvertFieldCache = AccessTools_Field(typeof(UpgradeRelationItem), "_statConvert");
                        var converts = _relationConvertFieldCache?.GetValue(rel) as UpgradeItemStatConvertData[];
                        if (converts == null || converts.Length == 0) continue;
                        float v = 0f;
                        try { v = converts[0].GetResult(level); } catch { }
                        int value = Mathf.RoundToInt(v);
                        if (value == 0) continue;
                        string text = "";
                        try { text = Loc(rel.GetDescKey(), ""); } catch { }
                        int idx = MapDeclaredStat(text);
                        if (idx < 0) continue;
                        if (delta != null && idx < delta.Length && delta[idx] != 0) continue;  // 管线已经给了
                        AddDeclared(result, idx, value);
                        applied++;
                        if (Plugin.DebugMode)
                            Plugin.Log.LogInfo("[equip] 声明数值补入 " + info.Name + "：" + text + " = " + value + "（→ " + DeclaredStatLabel(idx) + "）");
                    }
                }
                catch (Exception e) { Plugin.Log.LogWarning("[equip] 声明数值应用失败 " + kv.Key + "：" + e.Message); }
            }
            if (applied > 0)
                Plugin.Log.LogInfo("[arena] 装备声明数值已补入 " + applied + " 项（游戏管线未提供的部分）");
            return applied;
        }

        private static bool HasAnyDelta(int[] d)
        {
            if (d == null) return false;
            for (int i = 0; i < d.Length; i++) if (d[i] != 0) return true;
            return false;
        }

        private static void ApplyEquipDelta(CombatStat r, int[] d)
        {
            r.MaxHealth = Mathf.Max(1, r.MaxHealth + d[0]);
            r.DefaultHealth = Mathf.Max(1, r.DefaultHealth + d[0]);
            r.CurrentHealth = Mathf.Min(r.CurrentHealth <= 0 ? r.MaxHealth : r.CurrentHealth + d[0], r.MaxHealth);
            r.MaxStamina = Mathf.Max(1, r.MaxStamina + d[1]);
            r.DefaultStamina = Mathf.Max(1, r.DefaultStamina + d[1]);
            r.Strength += d[2];
            r.Stamina += d[3];
            r.Dexterity += d[4];
            r.Training += d[5];
            r.Talking += d[6];
            r.Fate += d[7];
            r.Defence += d[8];
            r.Karma += d[9];
            r.Disposition += d[10];
            r.Behaviour += d[11];
            r.Sword += d[12];
            r.Fist += d[13];
            r.MartialWeapon += d[14];
            r.Internal += d[15];
            r.PoisonResist += d[16];
            r.ParalyzedResist += d[17];
            r.Mental += d[18];
        }

        private static string DeltaText(int[] d)
        {
            if (d == null) return "";
            var parts = new List<string>();
            for (int i = 0; i < d.Length && i < EquipDeltaNames.Length; i++)
                if (d[i] != 0) parts.Add(EquipDeltaNames[i] + (d[i] > 0 ? "+" : "") + d[i]);
            return string.Join(" ", parts);
        }

        private static void ResetGlobals(PlayerStatManagerData psm, List<ItemData> books)
        {
            foreach (var st in psm.Stats.List)
            {
                if (st != null) st.SetValue(0);
            }
            foreach (var t in psm.Talents.List)
            {
                if (t != null) t.Setup(0);
            }
            if (books != null)
            {
                foreach (var item in books)
                {
                    if (item is Book b) b.SetMartial(0, 0);
                }
            }
        }

        private static void ApplyBaseStats(PlayerStatManagerData psm, CombatStat s)
        {
            Set(psm, GameStatType.體力, s.Strength);
            Set(psm, GameStatType.內力, s.Stamina);
            Set(psm, GameStatType.輕功, s.Dexterity);
            Set(psm, GameStatType.嘴力, s.Talking);
            Set(psm, GameStatType.命運, s.Fate);
            Set(psm, GameStatType.防禦, s.Defence);
            Set(psm, GameStatType.道德, s.Karma);
            Set(psm, GameStatType.性情, s.Disposition);
            Set(psm, GameStatType.處世, s.Behaviour);
            Set(psm, GameStatType.武功暗器, s.MartialWeapon);
            Set(psm, GameStatType.陰陽內功, s.Internal);
            Set(psm, GameStatType.武功刀劍, s.Sword);
            Set(psm, GameStatType.武功拳掌, s.Fist);
            Set(psm, GameStatType.抗毒, s.PoisonResist);
            Set(psm, GameStatType.抗麻, s.ParalyzedResist);
            Set(psm, GameStatType.心理衛生, s.Mental);
            Set(psm, GameStatType.修養, s.Training);
            Set(psm, GameStatType.全武學點數, s.TotalMartial);
            Set(psm, GameStatType.武學點數, 0);
            Set(psm, GameStatType.儒學, s.Confucianism);
            Set(psm, GameStatType.道學, s.Taoism);
            Set(psm, GameStatType.佛學, s.Buddhism);
        }

        private static void Set(PlayerStatManagerData psm, GameStatType type, int value)
        {
            var stat = psm.Stats.Get(type);
            if (stat != null) stat.SetValue(Mathf.Max(0, value));
        }

        /// <summary>把所有数值恢复成「新游戏初始」（GameStat 的默认值），用于赵活。</summary>
        private static void ResetStatsToDefault(PlayerStatManagerData psm)
        {
            if (psm?.Stats?.List == null) return;
            if (_statDefaultField == null) _statDefaultField = AccessTools_Field(typeof(GameStat), "_default");
            foreach (var st in psm.Stats.List)
            {
                if (st == null) continue;
                int def = 0;
                try { def = (int)(_statDefaultField?.GetValue(st) ?? 0); }
                catch { }
                st.SetValue(Mathf.Max(0, def));
            }
        }

        private static FieldInfo _statDefaultField;

        private static void ApplyTalentLevels(PlayerStatManagerData psm, FighterBuild build, Snapshot snap)
        {
            if (build?.Talents == null) return;
            foreach (var kv in build.Talents)
            {
                var info = GetTalent(kv.Key);
                if (info?.Data == null) continue;
                // 书本授予的隐藏天赋可能不在 psm.Talents.List 里，必须单独登记才能还原
                snap?.TrackTalent(info.Data);
                int level = Mathf.Clamp(kv.Value, 0, info.MaxLevel);
                if (!IsCustomSkill(kv.Key) && info.DisplayLevel) level = EffectKeys.Rank(info.Data.CombatSkillKey, level);
                info.Data.Setup(level);
            }
        }

        /// <summary>
        /// 临时装备：只改本次计算用的全局装备状态（等级 + 当前装备 key），快照会在 finally 里还原。
        /// 原版战斗数值里的曲线会读装备资产的 CurrentLevel，暗器/陷阱的发射物则按「当前装备」查 WeaponReferenceData。
        /// </summary>
        private static FieldInfo _levelFlagModifyField;
        private static FieldInfo _flagModifyDataField;

        /// <summary>取某一级的 FlagModifyStat[]（私有字段 `_flagModify`）。</summary>
        private static FlagModifyStat[] LevelFlagMods(UpgradeItemLevel lv)
        {
            if (lv == null) return null;
            try
            {
                if (_levelFlagModifyField == null)
                    _levelFlagModifyField = AccessTools_Field(typeof(UpgradeItemLevel), "_flagModify");
                return _levelFlagModifyField?.GetValue(lv) as FlagModifyStat[];
            }
            catch { return null; }
        }

        private static FlagData FlagOfModify(FlagModifyStat mod)
        {
            if (mod == null) return null;
            try
            {
                if (_flagModifyDataField == null)
                    _flagModifyDataField = AccessTools_Field(typeof(FlagModifyStat), "_data");
                return _flagModifyDataField?.GetValue(mod) as FlagData;
            }
            catch { return null; }
        }

        private static bool _equipDiagDone;
        private static FieldInfo _relationConvertFieldCache;
        private static readonly HashSet<string> _noDeltaWarned = new HashSet<string>();

        private static int FieldInt(object obj, string name)
        {
            try { return (int)(AccessTools_Field(obj.GetType(), name)?.GetValue(obj) ?? 0); }
            catch { return 0; }
        }

        /// <summary>
        /// debug.flag 下打一次诊断：这件装备各级会改哪些旗标，以及战斗数值加成里到底用「旗标」还是「装备等级」做转换。
        /// 装备效果不生效时，靠这行日志能立刻看出该走哪条链路。
        /// </summary>
        private static void DumpEquipDiag(UpgradeItemData item, int level)
        {
            try
            {
                var levels = item.UpgradeLevels;
                int max = Mathf.Min(level, levels != null ? levels.Length : 0);
                for (int i = 0; i < max; i++)
                {
                    var mods = LevelFlagMods(levels[i]);
                    if (mods == null) continue;
                    for (int j = 0; j < mods.Length; j++)
                    {
                        var fd = FlagOfModify(mods[j]);
                        if (fd == null) continue;
                        Plugin.Log.LogInfo("[equip] " + item.Key + " Lv" + (i + 1) + " 旗标 " + fd.name + "=" + FieldInt(mods[j], "_value"));
                    }
                }
                // 装备自己声明的「决斗关联数值」逐条打出来：效果对不上时能直接看出文字与数值
                try
                {
                    var rels = item.CombatRelationItem;
                    if (rels != null)
                    {
                        for (int i = 0; i < rels.Length; i++)
                        {
                            var rel = rels[i];
                            if (rel == null) continue;
                            string fmt = Loc(rel.GetDescKey(), "");
                            object[] vals = null;
                            try { vals = rel.GetValueArray(); } catch { }
                            Plugin.Log.LogInfo("[equip] 关系 " + item.Key + "：\"" + fmt + "\" 值="
                                + (vals != null ? string.Join(",", Array.ConvertAll(vals, v => v != null ? v.ToString() : "?")) : "?")
                                + " → 识别=" + DeclaredStatLabel(MapDeclaredStat(fmt)));
                        }
                    }
                }
                catch (Exception e) { Plugin.Log.LogWarning("[equip] 关系诊断失败：" + e.Message); }

                var mgr = CombatManager.Instance;
                if (mgr == null) return;
                var fields = typeof(CombatManager).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                for (int i = 0; i < fields.Length; i++)
                {
                    var f = fields[i];
                    if (f == null || !f.Name.StartsWith("_player", StringComparison.Ordinal)) continue;
                    StatConvertCollectionData[] arr = null;
                    try { arr = f.GetValue(mgr) as StatConvertCollectionData[]; } catch { }
                    if (arr == null) continue;
                    for (int c = 0; c < arr.Length; c++)
                    {
                        var col = arr[c];
                        if (col?.List == null) continue;
                        for (int k = 0; k < col.List.Count; k++)
                        {
                            var conv = col.List[k];
                            if (conv == null) continue;
                            string detail = "";
                            if (conv is FlagDataRateConvertData fr)
                            {
                                var fd = AccessTools_Field(typeof(FlagDataRateConvertData), "_flagData")?.GetValue(fr) as FlagData;
                                detail = "flag=" + (fd != null ? fd.name : "?") + " rate=" + AccessTools_Field(typeof(FlagDataRateConvertData), "_convertRate")?.GetValue(fr);
                            }
                            else if (conv is UpgradeItemStatConvertData ur)
                            {
                                var it = AccessTools_Field(typeof(UpgradeItemStatConvertData), "_statData")?.GetValue(ur) as UpgradeItemData;
                                detail = "item=" + (it != null ? it.Key : "?");
                            }
                            Plugin.Log.LogInfo("[equip] 战斗加成 " + f.Name + " 第" + c + "组 " + conv.GetType().Name + " " + detail);
                        }
                    }
                }
                // 3) 每个 GameStat 自己的加成里，有没有用旗标/装备等级做转换（血量、防御就在这些地方）
                var psm2 = PlayerStatManagerData.Instance;
                var addField = AccessTools_Field(typeof(GameStat), "_statAdditionData");
                if (psm2?.Stats?.List != null && addField != null)
                {
                    foreach (var st in psm2.Stats.List)
                    {
                        if (st == null) continue;
                        StatConvertCollectionData col = null;
                        try { col = addField.GetValue(st) as StatConvertCollectionData; } catch { }
                        if (col?.List == null || col.List.Count == 0) continue;
                        for (int k = 0; k < col.List.Count; k++)
                        {
                            var conv = col.List[k];
                            if (conv is FlagDataRateConvertData fr2)
                            {
                                var fd = AccessTools_Field(typeof(FlagDataRateConvertData), "_flagData")?.GetValue(fr2) as FlagData;
                                Plugin.Log.LogInfo("[equip] stat " + st.StatType + " flag=" + (fd != null ? fd.name : "?")
                                    + " rate=" + AccessTools_Field(typeof(FlagDataRateConvertData), "_convertRate")?.GetValue(fr2));
                            }
                            else if (conv is UpgradeItemStatConvertData ur2)
                            {
                                var it = AccessTools_Field(typeof(UpgradeItemStatConvertData), "_statData")?.GetValue(ur2) as UpgradeItemData;
                                Plugin.Log.LogInfo("[equip] stat " + st.StatType + " item=" + (it != null ? it.Key : "?"));
                            }
                        }
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[equip] 诊断失败：" + e.Message); }
        }

        /// <summary>
        /// 把装备升到 level 级对应的旗标套上（等价于原版逐级 Upgrade 时的 ModifyFlag）。
        /// 先把会被改到的旗标原值交给快照，算完统一还原。
        /// </summary>
        private static void ApplyEquipFlags(UpgradeItemData item, int level, Snapshot snap)
        {
            if (item == null) return;
            var levels = item.UpgradeLevels;
            if (levels == null || levels.Length == 0) return;
            int max = Mathf.Clamp(level, 0, levels.Length);
            if (max <= 0) return;
            for (int i = 0; i < max; i++)
            {
                var mods = LevelFlagMods(levels[i]);
                if (mods == null) continue;
                for (int j = 0; j < mods.Length; j++)
                {
                    var fd = FlagOfModify(mods[j]);
                    if (fd != null) snap?.TrackFlag(fd);
                }
            }
            for (int i = 0; i < max; i++)
            {
                try { levels[i].ModifyFlag(); }
                catch (Exception e) { Plugin.Log.LogWarning("[arena] 装备旗标应用失败：" + e.Message); break; }
            }
        }

        private static void ApplyEquips(PlayerStatManagerData psm, FighterBuild build, Snapshot snap)
        {
            if (psm == null || build?.Equips == null || build.Equips.Count == 0) return;
            var applied = new List<string>();
            foreach (var kv in build.Equips)
            {
                var info = ArenaData.GetEquip(kv.Key);
                var item = info?.Data;
                if (item == null) continue;
                // 只换 psm 里登记过的装备：没登记的 key 会让 GetUpgradeItem 返回 null，进而让暗器/陷阱的引用查找炸掉
                bool registered = false;
                try { registered = psm.GetUpgradeItemByKey(item.Key) != null; } catch { }
                if (!registered)
                {
                    Plugin.Log.LogWarning("[arena] 装备不在 psm 登记表里，已跳过：" + kv.Key);
                    continue;
                }
                try
                {
                    int level = Mathf.Clamp(kv.Value, 0, Mathf.Max(0, item.LevelCounts));
                    // 原版装备的加成走「等级 → 旗标 → 战斗数值曲线」：UpgradeItemLevel.ModifyFlag() 才是真正的效果来源，
                    // 只改 CurrentLevel 不会动血量/防御这些（4.18.0 就少了这一步，所以防具没加血量）。
                    ApplyEquipFlags(item, level, snap);
                    item.Setup(level, 0, true);
                    psm.SetCurrentUpgradeItem(item.ItemType, item.Key);
                    applied.Add(info.Name + "@" + level);
                    if (Plugin.DebugMode && !_equipDiagDone) { _equipDiagDone = true; DumpEquipDiag(item, level); }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("[arena] 装备应用失败 " + kv.Key + "：" + e.Message);
                }
            }
            if (applied.Count > 0)
                Plugin.Log.LogInfo("[arena] 临时装备：" + string.Join("、", applied));
        }

        /// <summary>
        /// 应用秘笈等级：只把「角色數值 / 天賦」写进本次计算用的全局快照，
        /// 好感度、書籍、貴重品、雜物、各類秘笈数**一律跳过**。
        /// 原版的 Book.DirectLevelUp() 会真的写这些存档数据（MartialStatReference.AddValue），
        /// 而 Snapshot 还原不到，等于每进一次竞技场就悄悄改一次存档（4.16.0 修复）。
        /// </summary>
        private static void ApplyBooks(FighterBuild build, Snapshot snap)
        {
            if (build?.Books == null || build.Books.Count == 0) return;
            var skipped = new HashSet<string>();
            foreach (var kv in build.Books)
            {
                var info = GetBook(kv.Key);
                if (info?.Book == null || info.Levels == null) continue;
                int max = Mathf.Min(info.MaxLevel, info.Levels.Length);
                int level = Mathf.Clamp(kv.Value, 0, max);
                if (level <= 0) continue;
                int bookLevel = BookMartialLevel(info.Book);
                for (int i = 0; i < level; i++)
                {
                    var mods = info.Levels[i];
                    if (mods == null) continue;
                    for (int j = 0; j < mods.Count; j++)
                    {
                        var m = mods[j];
                        if (m?.Stat == null) continue;
                        try
                        {
                            int value = m.Value;                 // 含「中心值」计算，与原版一致
                            if (value == 0) continue;
                            // 同 Book.CanModifyMartialStat：武功类数值要过这条过滤
                            if (m.IsMartialStat() && m.GetValue() / 25 + 1 < bookLevel) continue;
                            switch (m.Stat.StatType)
                            {
                                case MartialLevelupStatType.角色數值:
                                    {
                                        var gs = m.Stat.GetStat() as GameStat;
                                        if (gs == null) { skipped.Add("未知数值引用"); break; }
                                        snap?.TrackStat(gs);
                                        m.Apply();
                                        break;
                                    }
                                case MartialLevelupStatType.天賦:
                                    {
                                        var t = m.Stat.GetStat() as PlayerTalentData;
                                        if (t == null) { skipped.Add("未知技能引用"); break; }
                                        snap?.TrackTalent(t);
                                        m.Apply();
                                        break;
                                    }
                                default:
                                    skipped.Add(m.Stat.StatType.ToString());
                                    break;
                            }
                        }
                        catch (Exception e)
                        {
                            skipped.Add("读取失败");
                            Plugin.Log.LogWarning("[arena] 秘笈条目应用失败（已跳过）：" + e.Message);
                        }
                    }
                }
                // 与原版 DirectLevelUp 结束时的书籍状态保持一致（等级点归零），Snapshot 之后会还原
                try { info.Book.SetMartial(level, 0); } catch { }
            }
            if (skipped.Count > 0)
                Plugin.Log.LogInfo("[arena] 秘笈等级里的非数值条目已跳过（不写进存档）：" + string.Join("、", skipped));
        }

        private static FieldInfo _bookMartialLevelField;

        /// <summary>读 Book 的私有 `_martialLevel`（原版 CanModifyMartialStat 用它）。</summary>
        private static int BookMartialLevel(Book book)
        {
            try
            {
                if (book == null) return 0;
                if (_bookMartialLevelField == null)
                    _bookMartialLevelField = AccessTools_Field(typeof(Book), "_martialLevel");
                return _bookMartialLevelField != null ? (int)_bookMartialLevelField.GetValue(book) : 0;
            }
            catch { return 0; }
        }


        public static string Loc(string key, string fallback)
        {
            try
            {
                // ① 先读「当前模式对应语言」的官方表（繁体 = 原游戏的 zh-tw 表，例如 CombatTalking/*）。
                //    这样显示的是原游戏自己的繁体用字，不需要拿简体原文硬转，也不会转出字体里没有的字。
                string official = Zh.Table(key);
                // 4.23.32：表里读出来的文本不一定是简体（未翻译条目会沿用繁体原文），再按当前模式归一一次
                if (!string.IsNullOrEmpty(official) && official != key) return Zh.Wrap(Zh.Dlg(official));

                // ② 表里没有这条（我们自己的文案 / 新增条目）：退回游戏按当前语言给的文本，再做简繁归一。
                var lm = LocalizationManager.Instance;
                if (lm?.LocaleResolver == null) return Zh.S(fallback);
                string s = lm.LocaleResolver.GetString(key);
                if (string.IsNullOrEmpty(s) || s == key) return Zh.S(fallback);
                return Zh.S(s);
            }
            catch
            {
                return fallback;
            }
        }

        internal static FieldInfo AccessTools_Field(Type type, string name)
        {
            Type t = type;
            while (t != null)
            {
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (f != null) return f;
                t = t.BaseType;
            }
            return null;
        }

        private class Snapshot
        {
            private readonly PlayerStatManagerData _psm;
            private readonly List<ItemData> _books;
            private readonly List<KeyValuePair<GameStat, int>> _stats = new List<KeyValuePair<GameStat, int>>();
            private readonly List<KeyValuePair<PlayerTalentData, int>> _talents = new List<KeyValuePair<PlayerTalentData, int>>();
            private readonly List<KeyValuePair<Book, KeyValuePair<int, int>>> _bookStates = new List<KeyValuePair<Book, KeyValuePair<int, int>>>();
            private readonly HashSet<GameStat> _statSeen = new HashSet<GameStat>();
            private readonly HashSet<PlayerTalentData> _talentSeen = new HashSet<PlayerTalentData>();

            // ---- 装备（UpgradeItemData）状态 ----
            private readonly List<UpgradeItemData> _upItems = new List<UpgradeItemData>();
            private readonly List<int> _upLevels = new List<int>();
            private readonly List<int> _upPoints = new List<int>();
            private readonly List<bool> _upDevelop = new List<bool>();
            private readonly List<string> _upKeys = new List<string>();
            private readonly List<KeyValuePair<FlagData, int>> _flagStates = new List<KeyValuePair<FlagData, int>>();
            private readonly HashSet<FlagData> _flagSeen = new HashSet<FlagData>();
            private readonly HashSet<UpgradeItemData> _upSeen = new HashSet<UpgradeItemData>();
            private FighterBuild _equipBuild;
            private static readonly string[] _upKeyFields =
            {
                "_currentUpdradePoison1", "_currentUpdradePoison2",
                "_currentUpgradeWeapon1", "_currentUpgradeWeapon2", "_currentUpgradeWeapon3",
                "_currentUpgradeWeapon4", "_currentUpgradeWeapon5"
            };
            private static readonly FieldInfo[] _upKeyInfos = new FieldInfo[_upKeyFields.Length];

            public Snapshot(PlayerStatManagerData psm, List<ItemData> books)
            {
                _psm = psm;
                _books = books;
            }

            /// <summary>记录一个「稍后会被改写」的 GameStat 原值（同一个实例只记第一次）。</summary>
            public void TrackStat(GameStat stat)
            {
                if (stat == null || !_statSeen.Add(stat)) return;
                _stats.Add(new KeyValuePair<GameStat, int>(stat, stat.Value));
            }

            /// <summary>记录一个「稍后会被改写」的天赋实例原等级（含不在 psm.Talents.List 里的隐藏天赋）。</summary>
            public void TrackTalent(PlayerTalentData talent)
            {
                if (talent == null || !_talentSeen.Add(talent)) return;
                _talents.Add(new KeyValuePair<PlayerTalentData, int>(talent, talent.Level));
            }

            /// <summary>记下某个旗标的原值（同一个旗标只记第一次）。装备等级效果就是改这些旗标。</summary>
            public void TrackFlag(FlagData flag)
            {
                if (flag == null || !_flagSeen.Add(flag)) return;
                _flagStates.Add(new KeyValuePair<FlagData, int>(flag, flag.State));
            }
            /// <summary>记下所有装备资产的等级/点数/已开发，以及 psm 上七条「当前装备」字符串。</summary>
            public void CaptureUpgradeItems()
            {
                try
                {
                    // 只记会被改动的那些装备：全量扫描几百件会让每次数值计算变慢（4.18.3 卡顿修复）。
                    // 改动来源只有 ApplyEquips 里选中的那几件。
                    if (_equipBuild?.Equips != null)
                    {
                        foreach (var kv in _equipBuild.Equips)
                        {
                            var info = ArenaData.GetEquip(kv.Key);
                            var u = info != null ? info.Data : null;
                            if (u == null || !_upSeen.Add(u)) continue;
                            _upItems.Add(u);
                            _upLevels.Add(u.CurrentLevel);
                            _upPoints.Add(u.CurrentPoints);
                            _upDevelop.Add(u.AlreadyDevelop);
                        }
                    }
                    for (int i = 0; i < _upKeyFields.Length; i++)
                    {
                        if (_upKeyInfos[i] == null)
                            _upKeyInfos[i] = AccessTools_Field(typeof(PlayerStatManagerData), _upKeyFields[i]);
                        _upKeys.Add(_upKeyInfos[i] != null && _psm != null
                            ? (_upKeyInfos[i].GetValue(_psm) as string) ?? ""
                            : "");
                    }
                }
                catch (Exception e) { Plugin.Log.LogWarning("[arena] 装备快照失败：" + e.Message); }
            }

            public void Capture(FighterBuild equipBuild = null)
            {
                _equipBuild = equipBuild;
                CaptureUpgradeItems();
                if (_psm?.Stats?.List != null)
                    foreach (var st in _psm.Stats.List) TrackStat(st);
                if (_psm?.Talents?.List != null)
                    foreach (var t in _psm.Talents.List) TrackTalent(t);
                if (_books == null) return;
                foreach (var item in _books)
                {
                    if (item is Book b)
                        _bookStates.Add(new KeyValuePair<Book, KeyValuePair<int, int>>(b,
                            new KeyValuePair<int, int>(b.CurrentMartialLevel, b.CurrentLevelPoints)));
                }
            }

            public void Restore()
            {
                // 逐项兜底：单个对象已销毁也不能中断其余还原
                for (int i = 0; i < _stats.Count; i++)
                {
                    try { _stats[i].Key.SetValue(_stats[i].Value); }
                    catch (Exception e) { Plugin.Log.LogWarning("[arena] 还原数值失败：" + e.Message); }
                }
                for (int i = 0; i < _talents.Count; i++)
                {
                    try { _talents[i].Key.Setup(_talents[i].Value); }
                    catch (Exception e) { Plugin.Log.LogWarning("[arena] 还原技能失败：" + e.Message); }
                }
                for (int i = 0; i < _bookStates.Count; i++)
                {
                    try { _bookStates[i].Key.SetMartial(_bookStates[i].Value.Key, _bookStates[i].Value.Value); }
                    catch (Exception e) { Plugin.Log.LogWarning("[arena] 还原秘笈等级失败：" + e.Message); }
                }
                // 装备：先还原各资产的等级/点数/已开发，再把「当前装备」字符串写回去
                for (int i = 0; i < _upItems.Count; i++)
                {
                    try { _upItems[i].Setup(_upLevels[i], _upPoints[i], _upDevelop[i]); }
                    catch (Exception e) { Plugin.Log.LogWarning("[arena] 还原装备等级失败：" + e.Message); }
                }
                for (int i = 0; i < _upKeys.Count && i < _upKeyFields.Length; i++)
                {
                    try { _upKeyInfos[i]?.SetValue(_psm, _upKeys[i] ?? ""); }
                    catch (Exception e) { Plugin.Log.LogWarning("[arena] 还原当前装备失败：" + e.Message); }
                }
                // 装备等级带来的旗标也要还原，否则会污染存档里的旗标进度
                for (int i = 0; i < _flagStates.Count; i++)
                {
                    try { _flagStates[i].Key.State = _flagStates[i].Value; }
                    catch (Exception e) { Plugin.Log.LogWarning("[arena] 还原旗标失败：" + e.Message); }
                }
            }
        }
    }
}
