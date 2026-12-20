using System;
using System.Collections.Generic;
using Mortal.Core;
using UnityEngine;

namespace CricketArena
{
    public static partial class ArenaData
    {
        // 只读教材条目。不要在绘制时执行 Apply，也不要用当前存档值推算另一名选手的修炼结果。
        internal static string BookTalentId(MartialModifyStat mod)
        {
            if (mod?.Stat == null || mod.Stat.StatType != MartialLevelupStatType.天賦) return null;
            try
            {
                var talent = mod.Stat.GetStat() as PlayerTalentData;
                if (talent != null && !string.IsNullOrEmpty(talent.Id)) return talent.Id;
                const string prefix = "PlayerTalent/Name/";
                string key = mod.Stat.GetNameKey();
                return key != null && key.StartsWith(prefix, StringComparison.Ordinal) ? key.Substring(prefix.Length) : null;
            }
            catch { return null; }
        }

        internal static string[] BookPreview(BookInfo book, int level)
        {
            int max = Mathf.Max(1, book.MaxLevel);
            int target = level <= 0 ? max : Mathf.Clamp(level, 1, max);
            var totals = new Dictionary<string, long>();
            var centered = new Dictionary<string, long>();
            var conditional = new HashSet<string>();
            var unlocks = new Dictionary<string, int>();
            var skills = new List<string>();
            var stats = new List<string>();
            var def = GetCustomBook(book.Id);
            bool incomplete = false;
            void Add(Dictionary<string, long> dest, string key, long amount)
            {
                if (string.IsNullOrEmpty(key) || amount == 0) return;
                dest.TryGetValue(key, out long old);
                dest[key] = old + amount;
            }
            if (def != null)
            {
                void Accumulate(Dictionary<string, int> map, int times)
                {
                    if (map == null) return;
                    foreach (var kv in map)
                        if (OverrideIndex(kv.Key) >= 0) Add(totals, StatDisplayName(kv.Key), (long)times * kv.Value);
                }
                Accumulate(def.perLevel, target);
                if (def.curves != null)
                    foreach (var curve in def.curves)
                    {
                        if (OverrideIndex(curve.Key) < 0 || curve.Value == null || curve.Value.Length == 0) continue;
                        Add(totals, StatDisplayName(curve.Key), CurveGain(curve.Value, target));
                    }
                if (target == max) Accumulate(def.atMaxStats, 1);
                void AddUnlock(string raw, int lv)
                {
                    string id = (raw ?? "").Trim();
                    if (id.Length == 0) return;
                    int old;
                    if (!unlocks.TryGetValue(id, out old) || lv < old) unlocks[id] = lv;
                }
                // 4.29.43：预览也要显示 atLevelTalents 的逐级赠技（之前只显示 atMaxTalents，逐级配置像是没配）。
                if (def.atLevelTalents != null)
                    foreach (var row in def.atLevelTalents)
                    {
                        if (row.Key < 1 || row.Key > max) continue;
                        foreach (string id in row.Value ?? Array.Empty<string>()) AddUnlock(id, row.Key);
                    }
                foreach (var id in def.atMaxTalents ?? Array.Empty<string>()) AddUnlock(id, max);
            }
            else
            {
                // MartialPanel.UpdateStatRelation 分开读取等级转换曲线和逐级变化。
                // 天赋曲线与逐级授技是同一份效果的两种表示，技能只读逐级条目。
                if (book.Book != null && book.Book.RelationStatConvert != null)
                {
                    foreach (var curve in book.Book.RelationStatConvert)
                    {
                        try
                        {
                            if (curve == null || curve.RelationStat == null ||
                                curve.RelationStat.StatType != MartialLevelupStatType.角色數值 ||
                                curve.RelationStat.IsHiddenStat()) continue;
                            string key = curve.GetNameKey();
                            if (string.IsNullOrEmpty(key)) { incomplete = true; continue; }
                            int change = Mathf.RoundToInt(curve.GetResult(target)) - Mathf.RoundToInt(curve.GetResult(0));
                            Add(totals, Loc(key, key.Replace("PlayerStat/", "")), change);
                        }
                        catch { incomplete = true; }
                    }
                }
                for (int i = 0; book.Levels != null && i < book.Levels.Length && i < max; i++)
                {
                    if (book.Levels[i] == null) continue;
                    foreach (var mod in book.Levels[i])
                    {
                        if (mod?.Stat == null) continue;
                        try
                        {
                            if (mod.Stat.StatType == MartialLevelupStatType.天賦)
                            {
                                string id = BookTalentId(mod);
                                if (!string.IsNullOrEmpty(id) && mod.ModifyValue > 0 && !unlocks.ContainsKey(id))
                                    unlocks[id] = i + 1;
                            }
                            else if (i < target && mod.Stat.StatType == MartialLevelupStatType.角色數值 && !mod.Stat.IsHiddenStat())
                            {
                                string key = mod.Stat.GetNameKey();
                                if (string.IsNullOrEmpty(key)) { incomplete = true; continue; }
                                string name = Loc(key, key.Replace("PlayerStat/", ""));
                                if (mod.Center) Add(centered, name, Math.Abs((long)mod.ModifyValue));
                                else Add(totals, name, mod.ModifyValue);
                                if (mod.IsMartialStat() && book.Book != null && BookMartialLevel(book.Book) > 1)
                                    conditional.Add(name);
                            }
                        }
                        catch { incomplete = true; }
                    }
                }
            }
            foreach (var kv in unlocks)
            {
                string state = kv.Value > target ? "待 " : "";
                string name = TalentDisplayName(kv.Key);
                if (!UsableTalent(GetTalent(kv.Key))) name += "（未登记）";
                skills.Add(state + kv.Value + "级 " + name);
            }
            foreach (var kv in totals)
                if (kv.Value != 0) stats.Add(kv.Key + (kv.Value > 0 ? "+" : "") + kv.Value
                    + (conditional.Contains(kv.Key) ? "（有门槛）" : ""));
            foreach (var kv in centered)
                stats.Add(kv.Key + "趋向50，最多" + kv.Value + (conditional.Contains(kv.Key) ? "（有门槛）" : ""));
            if (def?.atMaxSpecials != null && def.atMaxSpecials.Length > 0)
                stats.Add("满级词条 " + SpecialNameList(def.atMaxSpecials));
            if (incomplete) stats.Add("部分条目无法读取");
            return new[] {
                "技能  " + (skills.Count == 0 ? "无直接授予" : string.Join("、", skills)),
                (level <= 0 ? "满级预览" : target + "级累计") + "  " +
                    (stats.Count == 0 ? "无直接属性加成" : string.Join("　", stats))
            };
        }
    }
}
