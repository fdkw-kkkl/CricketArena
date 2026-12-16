using System;
using System.Collections.Generic;
using System.Reflection;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.23.37：天赋被动的数值投影（只算显示，不动战斗里的真实加成）。
    /// 原版天赋资产本身没有数值字段（PlayerTalentData 只有 _combatSkillKey / _level / _priority），
    /// 被动全写在「状态效果」的 unit 脚本里：进战斗时 CombatActionController.InitSkill() 按 Priority
    /// 依次 AddStateEffect，再由 B_Stat_001（單一來源）/ B_Stat_012（複數來源）/ B_Stat_026（可選補數）
    /// 把增量写进 CombatStatItem.ModifyList。
    /// 选人界面不能真的 AddStateEffect（会挂 buff 图标、跑协程、回气不幂等、NoRepeat 会短路），
    /// 所以这里用同样的公式在影子数组上重算一遍，只用于面板显示。
    /// </summary>
    public static partial class ArenaData
    {
        /// <summary>投影数组里 19 项之后的扩展下标（面板直接看不到、但会影响决斗数值的 CombatStatItem）。</summary>
        public const int ExtAllDamage = 19;      // 所有傷害 → AttackDamageAddition
        public const int ExtWeaponDamage = 20;   // 暗器傷害 → WeaponDamageAddition
        public const int ExtAttackDice = 21;     // 額外武器骰 → AttackDiceAddition
        public const int ExtWeaponDice = 22;     // 額外暗器骰 → WeaponDiceAddition
        public const int ExtMeleeDamage = 23;    // 捅人傷害 → 普攻倍率
        public const int ExtUltimateDamage = 24; // 絕招傷害 → 绝招倍率
        public const int ExtPoison = 25;         // 毒藥 → WeaponPoisonValue
        public const int ExtPara = 26;           // 麻痺 → WeaponParalyzedValue
        public const int ExtTalkDamage = 27;     // 嘴功傷害
        public const int ExtCount = 28;

        /// <summary>天赋被动带来的增量（ExtCount 项，下标同上）。</summary>
        public static int[] LastTalentEffect;
        /// <summary>面板口径的 19 项数值 = 自身 + 武学 + 装备 + 天赋（顺序同 ReadDeltaStats）。</summary>
        public static int[] LastDisplayStats;

        private static readonly Dictionary<string, FieldInfo> _unitFieldCache = new Dictionary<string, FieldInfo>();
        private static readonly HashSet<string> _missingTalentKeys = new HashSet<string>();
        /// <summary>4.29.6：已经提示过的 unit 脚本类型（同一种只提一次）。</summary>
        private static readonly HashSet<string> _unitTypeSeen = new HashSet<string>();

        /// <summary>天赋效果资产找不到时只提示一次（原版战斗里会打「技能 X 未定義」，这里不动战斗，只报一次）。</summary>
        private static void WarnMissingTalent(string key)
        {
            if (!_missingTalentKeys.Add(key)) return;
            Plugin.Log.LogWarning("[arena] 技能效果没找到：" + key + "（面板按原版规则视为没有加成）");
        }

        /// <summary>从可能为 null 的投影数组里取值，越界/为空就用备用值。</summary>
        public static int Pick(int[] arr, int idx, int fallback)
        {
            if (arr == null || idx < 0 || idx >= arr.Length) return fallback;
            return arr[idx];
        }

        /// <summary>
        /// 原版 CombatStatType → 投影数组下标的映射。
        /// 与 CombatStatController.GetStatItem 一致：抗毒/抗麻/心相/儒釋道/形意 那几项游戏侧没有
        /// CombatStatItem（GetStatItem 返回 null），天赋不可能改到，这里也返回 -1 跳过。
        /// </summary>
        public static int StatTypeIndex(int type)
        {
            switch (type)
            {
                case 1: return 2;                 // 體力 → Strength
                case 2: return 3;                 // 內力 → Stamina
                case 3: return 4;                 // 輕功 → Dexterity
                case 4: return 14;                // 暗器 → MartialWeapon
                case 5: return 13;                // 拳掌 → Fist
                case 6: return 12;                // 刀劍 → Sword
                case 100: return 6;               // 嘴力 → Talking
                case 103: return ExtPoison;       // 毒藥
                case 104: return ExtPara;         // 麻痺
                case 200: return 8;               // 防禦 → Defence
                case 301: return ExtWeaponDamage; // 暗器傷害
                case 302: return ExtTalkDamage;   // 嘴功傷害
                case 303: return ExtAllDamage;    // 所有傷害
                case 304: return ExtWeaponDice;   // 額外暗器骰
                case 305: return ExtAttackDice;   // 額外武器骰
                case 306: return ExtMeleeDamage;  // 捅人傷害
                case 307: return ExtUltimateDamage;// 絕招傷害
                case 501: return 7;               // 命運 → Fate
                default: return -1;
            }
        }

        /// <summary>
        /// 按「战斗里真正会挂上去的那份天赋列表」算一遍被动增量。
        /// display 返回面板口径的 19 项（自身 + 武学 + 装备 + 天赋）。
        /// </summary>
        public static int[] TalentEffect(CombatStat result, CombatManager manager, out int[] display)
        {
            display = null;
            if (result == null) return null;
            int[] cur = new int[ExtCount];
            int[] base19 = ReadDeltaStats(result);
            if (base19 != null)
                for (int i = 0; i < base19.Length && i < 19; i++) cur[i] = base19[i];
            int[] start = (int[])cur.Clone();
            try { ApplyTalentUnits(result, manager, cur); }
            catch (Exception e) { Plugin.Log.LogWarning("[arena] 技能投影失败：" + e.Message); }
            int[] eff = new int[ExtCount];
            for (int i = 0; i < ExtCount; i++) eff[i] = cur[i] - start[i];
            display = new int[19];
            for (int i = 0; i < 19; i++) display[i] = cur[i];
            return eff;
        }

        private static void ApplyTalentUnits(CombatStat result, CombatManager manager, int[] cur)
        {
            var items = result.TalentItems;
            var db = manager != null ? manager.EffectDatabase : null;
            if (items == null || db == null || items.Count == 0) return;
            // 战斗里 InitSkill 是按 Priority 升序挂的，逐个累加才对得上（后面的天赋能吃到前面的加成）
            var ordered = new List<CombatTalentItem>(items);
            ordered.Sort((a, b) =>
            {
                int pa = a?.Data != null ? a.Data.Priority : 0;
                int pb = b?.Data != null ? b.Data.Priority : 0;
                return pa.CompareTo(pb);
            });
            for (int i = 0; i < ordered.Count; i++)
            {
                var item = ordered[i];
                if (item?.Data == null || item.Level <= 0) continue;
                string key = item.Data.CombatSkillKey;
                if (string.IsNullOrEmpty(key)) continue;
                // 与战斗里 InitSkill 完全一致：有等级后缀就用后缀，找不到就是没有这个效果（原版会打一条「技能 X 未定義」）
                string useKey = item.Data.DisplayLevel ? key + "_" + item.Level : key;
                CombatStateEffectScriptable eff = db.GetByKey(useKey);
                if (eff == null)
                {
                    WarnMissingTalent(useKey);
                    continue;
                }
                if (eff.Units == null) continue;
                for (int u = 0; u < eff.Units.Length; u++)
                {
                    var unit = eff.Units[u];
                    if (unit != null) ApplyUnit(unit, cur, result, key + " Lv" + item.Level);
                }
            }
        }

        /// <summary>只处理「数值加成」这几类脚本（001 / 012 / 026 / 003 / 023 / 006 / 009 / 010），
        /// 其余（回气、机制类、连锁类）对面板六维没有直接影响；第一次遇到时打一条日志，便于用户回报后再补。</summary>
        private static void ApplyUnit(object unit, int[] cur, CombatStat result, string talent)
        {
            string name = unit.GetType().Name;
            if (name == "B_Stat_001")
            {
                // 單一來源：value = Round(來源.FinalValue * rate)，写进每一个「影響數值」
                if (!IsSelfTarget(unit, "_character")) return;
                int src = StatTypeIndex(IntField(unit, "_statType"));
                if (src < 0) return;
                int v = Mathf.RoundToInt(SrcValue(cur, src, false) * FloatField(unit, "_rate"));
                AddTo(cur, TypeArray(unit, "_relationStat"), v);
                return;
            }
            if (name == "B_Stat_012")
            {
                // 複數來源：每个來源各算一次，全部加到「影響數值」上
                if (!IsSelfTarget(unit, "_character")) return;
                int[] srcs = TypeArray(unit, "_statTypes");
                float rate = FloatField(unit, "_rate");
                for (int i = 0; i < srcs.Length; i++)
                {
                    int src = StatTypeIndex(srcs[i]);
                    if (src < 0) continue;
                    int v = Mathf.RoundToInt(SrcValue(cur, src, false) * rate);
                    AddTo(cur, TypeArray(unit, "_relationStat"), v);
                }
                return;
            }
            if (name == "B_Stat_026")
            {
                // 可選補數：来源取 100 - 数值 后再乘倍率
                if (!IsSelfTarget(unit, "_checkTarget")) return;
                if (!IsSelfTarget(unit, "_castTarget")) return;
                int src = StatTypeIndex(IntField(unit, "_statType"));
                if (src < 0) return;
                int v = Mathf.RoundToInt(SrcValue(cur, src, BoolField(unit, "_useComplement")) * FloatField(unit, "_rate"));
                AddTo(cur, TypeArray(unit, "_relationStat"), v);
                return;
            }
            if (name == "B_Stat_003" || name == "B_Stat_023")
            {
                // 4.29.6 按比例抬高自己：每项 AddModify(Round(该项当前值 * rate))
                float rate = FloatField(unit, "_rate");
                if (rate == 0f) return;
                int[] types = TypeArray(unit, "_statType");
                for (int i = 0; i < types.Length; i++)
                {
                    int idx = StatTypeIndex(types[i]);
                    if (idx < 0 || idx >= ExtCount) continue;
                    int add = Mathf.RoundToInt(Pick(cur, idx, 0) * rate);
                    if (add != 0) cur[idx] += add;
                }
                return;
            }
            if (name == "B_Stat_006")
            {
                // 4.29.6 係數：coefficient = 兵法等級 * rate，再让每个「影響數值」按自己的值乘这个係數
                int lv = 0;
                try { lv = result != null ? result.StrategyLevel : 0; } catch { lv = 0; }
                float coef = lv * FloatField(unit, "_rate");
                if (coef == 0f) return;
                int[] rel = TypeArray(unit, "_relationStat");
                for (int i = 0; i < rel.Length; i++)
                {
                    int idx = StatTypeIndex(rel[i]);
                    if (idx < 0 || idx >= ExtCount) continue;
                    int add = Mathf.RoundToInt(Pick(cur, idx, 0) * coef);
                    if (add != 0) cur[idx] += add;
                }
                return;
            }
            if (name == "B_Stat_009")
            {
                // 4.29.6 固定值：每一个「數值」直接加 addValue
                AddTo(cur, TypeArray(unit, "_statType"), IntField(unit, "_addValue"));
                return;
            }
            if (name == "B_Stat_010")
            {
                // 4.29.6 毒 / 麻 固定加成
                int poison = IntField(unit, "_poison");
                int paralyze = IntField(unit, "_paralyzed");
                if (poison != 0) cur[ExtPoison] += poison;
                if (paralyze != 0) cur[ExtPara] += paralyze;
                return;
            }
            if (_unitTypeSeen.Add(name))
                Plugin.Log.LogInfo("[arena] 技能脚本 " + name + "（" + talent + "）没纳入面板计算，需要的数值可能偏低");
        }

        /// <summary>「我方」判定：原版资产里 _character 可能留空（默认 0），只有明确写「敵方」的才跳过。</summary>
        private static bool IsSelfTarget(object unit, string field)
        {
            string v = EnumName(unit, field);
            return v != "敵方";
        }

        private static float SrcValue(int[] cur, int idx, bool complement)
        {
            int raw = Pick(cur, idx, 0);
            if (complement) raw = Mathf.Max(0, 100 - raw);
            return raw;
        }

        private static void AddTo(int[] cur, int[] types, int value)
        {
            if (types == null || value == 0) return;
            for (int i = 0; i < types.Length; i++)
            {
                int idx = StatTypeIndex(types[i]);
                if (idx >= 0 && idx < ExtCount) cur[idx] += value;
            }
        }

        private static FieldInfo UnitField(object unit, string name)
        {
            var t = unit.GetType();
            string k = t.FullName + "|" + name;
            if (_unitFieldCache.TryGetValue(k, out var cached)) return cached;
            FieldInfo f = null;
            for (var tt = t; tt != null && f == null; tt = tt.BaseType)
                f = tt.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            _unitFieldCache[k] = f;
            return f;
        }

        private static int IntField(object unit, string name)
        {
            var f = UnitField(unit, name);
            if (f == null) return 0;
            try { return Convert.ToInt32(f.GetValue(unit)); } catch { return 0; }
        }

        private static float FloatField(object unit, string name)
        {
            var f = UnitField(unit, name);
            if (f == null) return 0f;
            try { return Convert.ToSingle(f.GetValue(unit)); } catch { return 0f; }
        }

        private static bool BoolField(object unit, string name)
        {
            var f = UnitField(unit, name);
            if (f == null) return false;
            try { return Convert.ToBoolean(f.GetValue(unit)); } catch { return false; }
        }

        private static string EnumName(object unit, string name)
        {
            var f = UnitField(unit, name);
            if (f == null) return null;
            try { var v = f.GetValue(unit); return v != null ? v.ToString() : null; } catch { return null; }
        }

        private static int[] TypeArray(object unit, string name)
        {
            var f = UnitField(unit, name);
            if (f == null) return new int[0];
            try
            {
                var arr = f.GetValue(unit) as Array;
                if (arr == null) return new int[0];
                var r = new int[arr.Length];
                for (int i = 0; i < arr.Length; i++) r[i] = Convert.ToInt32(arr.GetValue(i));
                return r;
            }
            catch { return new int[0]; }
        }
    }
}
