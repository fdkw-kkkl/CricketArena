using System;
using System.Collections.Generic;
using System.Linq;
using Mortal.Combat;
using Mortal.Core;
using UnityEngine;

namespace CricketArena
{
    public static partial class ArenaData
    {
        /// <summary>把某本秘笈在 level 级时授予的天赋累加进 into（id → 等级）。</summary>
        public static void AddBookTalentGrants(BookInfo info, int level, Dictionary<string, int> into)
        {
            if (info != null && into != null && IsCustomBook(info.Id))
            {
                var def = GetCustomBook(info.Id);
                if (def != null)
                {
                    GrantLevelTalents(def, level, into);
                    if (level >= Mathf.Max(1, def.maxLevel)) GrantMaxTalents(def, into);
                }
                return;
            }
            if (info?.Levels == null || into == null) return;
            int max = Mathf.Clamp(level, 0, Mathf.Min(info.MaxLevel, info.Levels.Length));
            for (int i = 0; i < max; i++)
            {
                var mods = info.Levels[i];
                if (mods == null) continue;
                for (int j = 0; j < mods.Count; j++)
                {
                    var m = mods[j];
                    if (m?.Stat == null) continue;
                    if (m.Stat.StatType != MartialLevelupStatType.天賦) continue;
                    int v;
                    try { v = m.Value; } catch { continue; }
                    if (v == 0) continue;
                    string id = BookTalentId(m);
                    if (string.IsNullOrEmpty(id)) continue;
                    into.TryGetValue(id, out int cur);
                    into[id] = Mathf.Clamp(cur + v, 0, Mathf.Max(1, GetTalent(id)?.MaxLevel ?? int.MaxValue));
                }
            }
        }

        private static void GrantMaxTalents(CustomBookDef def, Dictionary<string, int> into)
        {
            if (def?.atMaxTalents == null) return;
            foreach (string raw in def.atMaxTalents)
            {
                string id = (raw ?? "").Trim();
                if (id.Length == 0) continue;
                var talent = GetTalent(id);
                if (UsableTalent(talent)) into[id] = Mathf.Max(1, talent.MaxLevel);
            }
        }

        private static void GrantLevelTalents(CustomBookDef def, int level, Dictionary<string, int> into)
        {
            if (def?.atLevelTalents == null || into == null) return;
            int max = Mathf.Clamp(level, 0, Mathf.Max(1, def.maxLevel));
            foreach (var row in def.atLevelTalents)
            {
                if (row.Key < 1 || row.Key > max) continue;
                foreach (string raw in row.Value ?? new string[0])
                {
                    string id = (raw ?? "").Trim();
                    var talent = GetTalent(id);
                    if (!UsableTalent(talent)) continue;
                    into[id] = Mathf.Max(into.TryGetValue(id, out int old) ? old : 0, Mathf.Max(1, talent.MaxLevel));
                }
            }
        }

        public static Dictionary<string, int> BookTalentGrants(FighterBuild build)
        {
            var result = new Dictionary<string, int>();
            if (build?.Books == null) return result;
            foreach (var kv in build.Books)
            {
                var info = GetBook(kv.Key);
                if (info == null) continue;
                AddBookTalentGrants(info, kv.Value, result);
            }
            return result;
        }


        // 手选优先，再处理武学和装备赠技。只让实际入槽且满级的技能向下授予。
        internal static List<KeyValuePair<string, CombatTalentItem>> ActiveTalents(
            FighterBuild build, IEnumerable<CombatTalentItem> innate = null, Dictionary<string, int> granted = null)
        {
            var items = new Dictionary<string, CombatTalentItem>();
            var order = new List<string>();
            var queue = new Queue<string>();
            var expanded = new HashSet<string>();
            var gifts = BookTalentGrants(build);
            int limit = Mathf.Max(1, ArenaRuntime.MaxTalentSlots);
            if (build?.Equips != null)
                foreach (var kv in build.Equips)
                {
                    var eq = GetCustomEquip(kv.Key);
                    if (eq != null)
                    {
                        GrantLevelTalents(eq, kv.Value, gifts);
                        if (kv.Value >= Mathf.Max(1, eq.maxLevel)) GrantMaxTalents(eq, gifts);
                    }
                }

            void Include(string id, int level, bool gift)
            {
                if (level <= 0 || (gift && build?.DisabledTalents?.Contains(id) == true)) return;
                var info = GetTalent(id);
                if (!UsableTalent(info)) return;
                level = Mathf.Min(level, Mathf.Max(1, info.MaxLevel));
                if (!IsCustomSkill(id) && info.Data != null && info.DisplayLevel)
                    level = EffectKeys.Rank(info.Data.CombatSkillKey, level);
                if (!items.TryGetValue(id, out var old))
                {
                    if (items.Count >= limit) return;
                    order.Add(id);
                }
                if (gift && granted != null) granted[id] = level;
                if (old != null && old.Level >= level) return;
                items[id] = new CombatTalentItem { Data = info.Data, Level = level };
                var custom = GetCustomSkill(id);
                if (custom != null) GrantLevelTalents(custom, level, gifts);
                if (IsCustomSkill(id) && level >= info.MaxLevel) queue.Enqueue(id);
            }
            if (build?.Talents != null)
                foreach (var kv in build.Talents.OrderBy(k => k.Key, StringComparer.Ordinal)) Include(kv.Key, kv.Value, false);
            foreach (var item in items)
            {
                var custom = GetCustomSkill(item.Key);
                if (custom != null) GrantLevelTalents(custom, item.Value.Level, gifts);
            }
            // 4.29.43：赠技现在可能来自 atLevelTalents（武学/装备/自制技能）和满级 atMaxTalents 两条链。
            // 旧的「先处理完所有逐级赠技，再 while 展开满级赠技」会丢掉满级赠送的自制技能再带出来的逐级赠技，
            // 而且每一轮 gifts.Clear() 会把上一轮刚收集到的逐级赠技冲掉。这里统一用队列+礼物池相互喂到不再变化。
            int guard = 0;
            while (queue.Count > 0 || gifts.Count > 0)
            {
                if (++guard > 512) break;
                while (queue.Count > 0)
                {
                    string id = queue.Dequeue();
                    if (!expanded.Add(id)) continue;
                    GrantMaxTalents(GetCustomSkill(id), gifts);
                }
                var pending = gifts.OrderBy(k => k.Key, StringComparer.Ordinal).ToArray();
                gifts.Clear();
                foreach (var kv in pending) Include(kv.Key, kv.Value, true);
            }
            if (innate != null)
                foreach (var item in innate.Where(x => x?.Data != null).OrderBy(x => x.Data.Id, StringComparer.Ordinal))
                {
                    string id = item.Data.Id;
                    if (build?.DisabledTalents?.Contains(id) == true) continue;
                    if (!items.TryGetValue(id, out var old))
                    {
                        if (items.Count >= limit) continue;
                        order.Add(id);
                    }
                    if (old == null || old.Level < item.Level) items[id] = item;
                }
            return order.Select(id => new KeyValuePair<string, CombatTalentItem>(id, items[id])).ToList();
        }

        // 同一原版载体只向游戏提交一次，保留最高级。自制数值与赠送仍按入槽的配置分别计算。
        internal static List<CombatTalentItem> NativeTalentItems(FighterBuild build, IEnumerable<CombatTalentItem> innate)
        {
            return ActiveTalents(build, innate).Select(kv => kv.Value).Where(t => t.Data != null).GroupBy(t => t.Data.Id)
                .Select(g => g.OrderByDescending(t => t.Level).First()).ToList();
        }

        // 角色天生技能排在手选和武学之后，影响不到自制技能的槽位。
        internal static IEnumerable<KeyValuePair<CustomSkillDef, int>> ActiveCustomSkills(FighterBuild build)
        {
            if (CustomSkills.Count == 0 || build == null) yield break;
            foreach (var kv in ActiveTalents(build))
            {
                var def = GetCustomSkill(kv.Key);
                if (def != null) yield return new KeyValuePair<CustomSkillDef, int>(def, kv.Value.Level);
            }
        }

        // 只为本场展开满级赠品和定义里的默认条件，不改角色配置或下一局的选项。
        internal static int SpecialCopyLimit(string key)
        {
            int limit = Mathf.Max(1, ArenaRuntime.MaxSpecialCopies);
            var def = GetCustomSpecial(key);
            return def == null ? limit : Mathf.Clamp(def.copies, 1, limit);
        }

        internal static FighterBuild BattleEffects(FighterBuild source)
        {
            if (source == null) return null;
            int supportLimit = Mathf.Clamp(ArenaRuntime.MaxSupports, 0, 8);
            if (CustomTotal() == 0 && source.Supports.Count <= supportLimit) return source;
            var result = source.Clone();
            // 队伍存档或联机房规变化时只裁本场副本，保留原始配置。
            var counts = new Dictionary<string, int>();
            result.Specials.RemoveAll(key =>
            {
                if (!IsCustomKey(key)) return false;
                counts.TryGetValue(key, out int count);
                counts[key] = count + 1;
                return count >= SpecialCopyLimit(key);
            });
            // 只裁本场生效的副本，房间上限不能删掉客端原有助战。
            if (result.Supports.Count > supportLimit)
                result.Supports.RemoveRange(supportLimit, result.Supports.Count - supportLimit);
            // 战斗中手动禁用仍需立即反映到触发器。
            result.DisabledSpecials = source.DisabledSpecials;
            void Attach(string[] keys)
            {
                if (keys == null) return;
                foreach (string raw in keys)
                {
                    string key = (raw ?? "").Trim();
                    if (key.Length == 0 || result.DisabledSpecials.Contains(key) || result.Specials.Contains(key)) continue;
                    result.Specials.Add(key);
                }
            }
            void Grant(CustomBookDef def, int level, int max)
            {
                if (level >= max) Attach(def?.atMaxSpecials);
            }
            foreach (var kv in source.Books)
            {
                var book = GetCustomBook(kv.Key);
                if (book != null) Grant(book, kv.Value, Mathf.Max(1, book.maxLevel));
            }
            foreach (var kv in source.Equips)
            {
                var eq = GetCustomEquip(kv.Key);
                if (eq != null) Grant(eq, kv.Value, Mathf.Max(1, eq.maxLevel));
            }
            foreach (var skill in ActiveCustomSkills(source))
            {
                Attach(skill.Key.onLearnSpecials);
                Grant(skill.Key, skill.Value, CustomSkillMaxLevel(skill.Key));
            }

            void DefaultTrigger(string key, CustomSpecialDef def, Dictionary<string, string> triggers)
            {
                if (!string.IsNullOrWhiteSpace(def?.trigger) && !triggers.ContainsKey(key))
                    triggers[key] = def.trigger.Trim();
            }
            // 4.29.40：定义里的 expire 也按「本场默认值」合并（玩家在本场手动改过的不覆盖）。
            void DefaultExpire(string key, CustomSpecialDef def, Dictionary<string, string> expires)
            {
                if (!string.IsNullOrWhiteSpace(def?.expire) && expires != null && !expires.ContainsKey(key))
                    expires[key] = def.expire.Trim();
            }
            foreach (string key in result.Specials)
            {
                var def = GetCustomSpecial(key);
                DefaultTrigger(key, def, result.SpecialTriggers);
                DefaultExpire(key, def, result.SpecialExpires);
            }
            foreach (string key in result.Supports)
            {
                var def = GetCustomSupport(key);
                DefaultTrigger(key, def, result.SupportTriggers);
                DefaultExpire(key, def, result.SupportExpires);
            }
            return result;
        }
    }
}
