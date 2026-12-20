using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.29.23：把选人界面编辑器里的自定义内容写回 JSON（读入仍走 JsonLite）。
    /// 写盘前先备份成 .before_edit.bak，写完立刻重读，列表与战斗侧当场用上新值。
    /// </summary>
    public static partial class ArenaData
    {
        // 尚未保存的新条目不在目录字典里，必须从编辑器当前列表分配编号。
        private static string NextCustomId(string prefix, IEnumerable<string> ids)
        {
            var used = new HashSet<string>(ids.Select(x => (x ?? "").Trim()), StringComparer.OrdinalIgnoreCase);
            int n = 1;
            while (used.Contains(prefix + n)) n++;
            return prefix + n;
        }

        public static string NewCustomSpecialId() => NextCustomId("my_special_", CustomSpecials.Select(x => x?.id));
        public static string NewCustomBookId() => NextCustomId("my_book_", CustomBooks.Select(x => x?.id));
        public static string NewCustomSupportId() => NextCustomId("my_support_", CustomSupports.Select(x => x?.id));
        public static string NewCustomSkillId() => NextCustomId("my_skill_", CustomSkills.Select(x => x?.id));
        public static string NewCustomEquipId() => NextCustomId("my_equip_", CustomEquips.Select(x => x?.id));

        private static bool CheckIds(string kind, IEnumerable<string> ids, out string error)
        {
            error = null;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int n = 0;
            foreach (var raw in ids)
            {
                n++;
                string id = (raw ?? "").Trim();
                if (id.Length == 0 || id.Any(c => char.IsWhiteSpace(c) || "|@,;:".Contains(c)) || IsSampleId(id))
                    error = kind + "第 " + n + " 条编号为空、为旧示例保留名或含空白、| @ , ; : 等分隔符";
                else if (!used.Add(id)) error = kind + "第 " + n + " 条编号重复：" + id;
                if (error != null) return false;
            }
            return true;
        }

        public static bool SaveCustomContent(out string error)
        {
            return SaveAndReload(CustomSpecials, CustomBooks, CustomSupports, CustomSkills, CustomEquips, out error);
        }

        // 只处理本地玩家主动确认的清空操作。备份不覆盖旧包，写回仍走外部改动检查。
        internal static bool ArchiveCustomContent(out string archive, out string error)
        {
            archive = null;
            error = null;
            try
            {
                string path = Plugin.CustomContentPath;
                if (CustomTotal() == 0) { error = "没有需要备份的作品。"; return false; }
                if (CustomEdited) { error = "请先保存全部作品或重读配置。"; return false; }
                if (_customSourceText == null || _customSourcePath != path || File.ReadAllText(path) != _customSourceText)
                { error = "配置已更改，请先重读。"; return false; }
                string dir = CustomPackDir();
                Directory.CreateDirectory(dir);
                string copy = Path.Combine(dir, "backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".json");
                File.Copy(path, copy, false);
                if (File.ReadAllText(copy) != _customSourceText)
                { error = "备份校验失败，已取消清空。"; return false; }
                archive = copy;
                return SaveAndReload(new List<CustomSpecialDef>(), new List<CustomBookDef>(),
                    new List<CustomSpecialDef>(), new List<CustomSkillDef>(), new List<CustomEquipDef>(), out error);
            }
            catch (Exception e) { error = e.Message; return false; }
        }

        private static bool SaveAndReload(List<CustomSpecialDef> sp, List<CustomBookDef> bk,
            List<CustomSpecialDef> sup, List<CustomSkillDef> sk, List<CustomEquipDef> eq, out string error)
        {
            if (!CheckIds("词条", sp.Select(x => x?.id), out error)
                || !CheckIds("武学", bk.Select(x => x?.id), out error)
                || !CheckIds("助战", sup.Select(x => x?.id), out error)
                || !CheckIds("技能", sk.Select(x => x?.id), out error)
                || !CheckIds("装备", eq.Select(x => x?.id), out error)) return false;
            if (!WriteCustomFile(sp, bk, sup, sk, eq, out error)) return false;
            int oldVersion = CustomVersion;
            LoadCustomContent();
            if (CustomVersion != oldVersion) return true;
            error = "文件已写入但重读失败，请查看 custom_content_report.txt";
            return false;
        }

        public static bool SaveCustomContentRaw(out string error)
            => WriteCustomFile(CustomSpecials, CustomBooks, CustomSupports, CustomSkills, CustomEquips, out error);

        private static bool WriteCustomFile(List<CustomSpecialDef> sp, List<CustomBookDef> bk,
            List<CustomSpecialDef> sup, List<CustomSkillDef> sk, List<CustomEquipDef> eq, out string error)
        {
            error = null;
            string path = Plugin.CustomContentPath;
            if (string.IsNullOrEmpty(path)) { error = "没有自定义内容的配置路径"; return false; }
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var sb = new StringBuilder();
                sb.Append("{\n  \"schema\": 1,\n  \"specials\": [");
                bool first = true;
                for (int i = 0; i < sp.Count; i++)
                {
                    var d = sp[i];
                    if (d == null) continue;
                    if (!first) sb.Append(",");
                    first = false;
                    sb.Append("\n");
                    WriteSpecial(sb, d);
                }
                sb.Append("\n  ],\n  \"books\": [");
                first = true;
                for (int i = 0; i < bk.Count; i++)
                {
                    var b = bk[i];
                    if (b == null) continue;
                    if (!first) sb.Append(",");
                    first = false;
                    sb.Append("\n");
                    WriteBook(sb, b);
                }
                sb.Append("\n  ],\n  \"supports\": [");
                first = true;
                for (int i = 0; i < sup.Count; i++)
                {
                    var d = sup[i];
                    if (d == null) continue;
                    if (!first) sb.Append(",");
                    first = false;
                    sb.Append("\n");
                    WriteSpecial(sb, d);
                }
                sb.Append("\n  ],\n  \"skills\": [");
                first = true;
                for (int i = 0; i < sk.Count; i++)
                {
                    var d = sk[i];
                    if (d == null) continue;
                    if (!first) sb.Append(",");
                    first = false;
                    sb.Append("\n");
                    WriteBook(sb, d);
                }
                sb.Append("\n  ],\n  \"equips\": [");
                first = true;
                for (int i = 0; i < eq.Count; i++)
                {
                    var d = eq[i];
                    if (d == null) continue;
                    if (!first) sb.Append(",");
                    first = false;
                    sb.Append("\n");
                    WriteBook(sb, d);
                }
                sb.Append("\n  ]\n}\n");
                if (_customSourceText == null || _customSourcePath != path || !File.Exists(path)
                    || File.ReadAllText(path) != _customSourceText)
                {
                    error = "配置已在外部修改、移走或读取失败。请先导出草稿，检查文件后点「重读」。";
                    return false;
                }
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                File.Replace(tmp, path, path + ".before_edit.bak");
                _customSourceText = sb.ToString();
                TouchStamp(path);   // 4.29.28：自己写的盘不算「外面改过」，别让热重载再白读一遍
                Plugin.Log.LogInfo("[custom] 已在编辑器里保存自定义内容：词条 " + sp.Count + " 条、武学 " + bk.Count + " 条、助战 " + sup.Count + " 条、技能 " + sk.Count + " 条、装备 " + eq.Count + " 条 -> " + path);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                Plugin.Log.LogError("[custom] 保存自定义内容失败: " + e);
                return false;
            }
        }

        private static void WriteSpecial(StringBuilder sb, CustomSpecialDef d)
        {
            sb.Append("    {\n");
            sb.Append("      \"id\": ").Append(JsonWrite.Quote(d.id ?? "")).Append(",\n");
            sb.Append("      \"name\": ").Append(JsonWrite.Quote(d.name ?? "")).Append(",\n");
            sb.Append("      \"desc\": ").Append(JsonWrite.Quote(d.desc ?? "")).Append(",\n");
            sb.Append("      \"copies\": ").Append(d.copies <= 0 ? 1 : d.copies).Append(",\n");
            sb.Append("      \"rounds\": ").Append(Mathf.Clamp(d.rounds, 0, 99)).Append(",\n");
            sb.Append("      \"trigger\": ").Append(JsonWrite.Quote(d.trigger ?? "")).Append(",\n");
            sb.Append("      \"expire\": ").Append(JsonWrite.Quote(d.expire ?? "")).Append(",\n");
            WriteCommand(sb, d.command);
            if (!string.IsNullOrEmpty(d.avatar))
                sb.Append("      \"avatar\": ").Append(JsonWrite.Quote(d.avatar)).Append(",\n");
            sb.Append("      \"baseEffects\": [");
            var be = d.baseEffects ?? new string[0];
            for (int i = 0; i < be.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(JsonWrite.Quote(be[i] ?? ""));
            }
            sb.Append("],\n      \"steps\": [");
            WriteSteps(sb, d.steps);
            sb.Append("\n      ]\n    }");
        }

        private static void WriteBook(StringBuilder sb, CustomBookDef b)
        {
            sb.Append("    {\n");
            sb.Append("      \"id\": ").Append(JsonWrite.Quote(b.id ?? "")).Append(",\n");
            sb.Append("      \"name\": ").Append(JsonWrite.Quote(b.name ?? "")).Append(",\n");
            sb.Append("      \"desc\": ").Append(JsonWrite.Quote(b.desc ?? "")).Append(",\n");
            sb.Append("      \"type\": ").Append(JsonWrite.Quote(b.type ?? "")).Append(",\n");
            // 4.29.26：自制技能多一个 borrow（借用的原版技能 Id），写盘时要带上
            var skill = b as CustomSkillDef;
            if (skill != null)
            {
                sb.Append("      \"borrow\": ").Append(JsonWrite.Quote(skill.borrow ?? "")).Append(",\n");
                if (!string.IsNullOrWhiteSpace(skill.activeAction))
                    sb.Append("      \"activeAction\": ").Append(JsonWrite.Quote(skill.activeAction)).Append(",\n");
                WriteCommand(sb, skill.command);
                if (skill.staminaCost >= 0) sb.Append("      \"staminaCost\": ").Append(skill.staminaCost).Append(",\n");
                if (skill.moveCooldown > 0) sb.Append("      \"moveCooldown\": ").Append(skill.moveCooldown).Append(",\n");
                if (skill.Direct) sb.Append("      \"damageFormula\": ").Append(JsonWrite.Quote(skill.damageFormula)).Append(",\n");
                if (skill.hitChance != 100) sb.Append("      \"hitChance\": ").Append(skill.hitChance).Append(",\n");
                if (skill.critChance != 0) sb.Append("      \"critChance\": ").Append(skill.critChance).Append(",\n");
                if (skill.critPercent != 150) sb.Append("      \"critPercent\": ").Append(skill.critPercent).Append(",\n");
                if (skill.counterAction.Length > 0) sb.Append("      \"counterAction\": ").Append(JsonWrite.Quote(skill.counterAction)).Append(",\n");
                if (skill.counterSkill.Length > 0) sb.Append("      \"counterSkill\": ").Append(JsonWrite.Quote(skill.counterSkill)).Append(",\n");
                if (skill.counterPercent != 150) sb.Append("      \"counterPercent\": ").Append(skill.counterPercent).Append(",\n");
                if (skill.extraHits.Count > 0)
                {
                    sb.Append("      \"extraHits\": [");
                    for (int i = 0; i < skill.extraHits.Count; i++)
                    {
                        var hit = skill.extraHits[i];
                        if (i > 0) sb.Append(", ");
                        sb.Append("{\"damageFormula\":").Append(JsonWrite.Quote(hit.damageFormula))
                            .Append(",\"hitChance\":").Append(hit.hitChance)
                            .Append(",\"critChance\":").Append(hit.critChance).Append("}");
                    }
                    sb.Append("],\n");
                }
                if (!string.IsNullOrEmpty(skill.animation)) sb.Append("      \"animation\": ").Append(JsonWrite.Quote(skill.animation)).Append(",\n");
            }
            if (skill?.onLearnSpecials?.Length > 0)
            {
                sb.Append("      \"onLearnSpecials\": [");
                for (int i = 0; i < skill.onLearnSpecials.Length; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(JsonWrite.Quote(skill.onLearnSpecials[i] ?? ""));
                }
                sb.Append("],\n");
            }
            if (b is CustomEquipDef equip)
                sb.Append("      \"slot\": ").Append(JsonWrite.Quote(equip.slot ?? "防具")).Append(",\n");
            sb.Append("      \"maxLevel\": ").Append(Mathf.Max(1, b.maxLevel)).Append(",\n");
            sb.Append("      \"perLevel\": ");
            WriteDeltaMap(sb, b.perLevel);
            if (b.curves?.Count > 0)
            {
                sb.Append(",\n      \"curves\": ");
                WriteCurveMap(sb, b.curves);
            }
            sb.Append(",\n      \"atMaxStats\": ");
            WriteDeltaMap(sb, b.atMaxStats);
            sb.Append(",\n      \"atMaxSpecials\": [");
            var ms = b.atMaxSpecials ?? new string[0];
            for (int i = 0; i < ms.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(JsonWrite.Quote(ms[i] ?? ""));
            }
            sb.Append("]");
            sb.Append(",\n      \"atLevelTalents\": ");
            WriteTalentLevels(sb, b.atLevelTalents);
            // 4.29.30：练满送的原版技能（武学才有；技能 / 装备留空数组）
            sb.Append(",\n      \"atMaxTalents\": [");
            var mt = b.atMaxTalents ?? new string[0];
            for (int i = 0; i < mt.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(JsonWrite.Quote(mt[i] ?? ""));
            }
            sb.Append("]");
            if (skill != null && skill.rules != null && skill.rules.Length > 0)
            {
                sb.Append(",\n      \"rules\": [");
                WriteSteps(sb, skill.rules);
                sb.Append("\n      ]");
            }
            sb.Append("\n    }");
        }

        // 4.29.31：对着「真写出去的条数」数逗号，旧词条与技能规则共用，避免 null 项造成前导逗号。
        private static void WriteSteps(StringBuilder sb, CustomStep[] steps)
        {
            bool first = true;
            if (steps != null)
            {
                for (int i = 0; i < steps.Length; i++)
                {
                    var st = steps[i];
                    if (st == null) continue;
                    if (!first) sb.Append(",");
                    first = false;
                    sb.Append("\n        { \"when\": ").Append(JsonWrite.Quote(st.when ?? "add"))
                      .Append(", \"every\": ").Append(st.every <= 0 ? 1 : st.every)
                      .Append(", \"op\": ").Append(JsonWrite.Quote(st.op ?? "stat"))
                      .Append(", \"target\": ").Append(JsonWrite.Quote(st.target ?? "self"))
                      .Append(", \"key\": ").Append(JsonWrite.Quote(st.key ?? ""))
                      .Append(", \"value\": ").Append(st.value)
                      .Append(", \"pct\": ").Append(st.pct)
                      .Append(", \"from\": ").Append(JsonWrite.Quote(st.from ?? ""))
                      .Append(", \"ratio\": ").Append(st.ratio == 0 ? 100 : st.ratio)
                      .Append(", \"duration\": ").Append(st.duration)
                      .Append(", \"cond\": ").Append(JsonWrite.Quote(st.cond ?? ""))
                      .Append(", \"chance\": ").Append(st.chance)
                      .Append(", \"cooldown\": ").Append(st.cooldown).Append(" }");
                }
            }
        }

        private static void WriteTalentLevels(StringBuilder sb, Dictionary<int, string[]> levels)
        {
            sb.Append("{");
            bool firstLevel = true;
            if (levels != null)
            {
                foreach (var kv in levels.OrderBy(x => x.Key))
                {
                    if (kv.Key < 1 || kv.Key > 30) continue;
                    var ids = (kv.Value ?? new string[0]).Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
                    if (ids.Length == 0) continue;
                    if (!firstLevel) sb.Append(", ");
                    firstLevel = false;
                    sb.Append(JsonWrite.Quote(kv.Key.ToString())).Append(": [");
                    for (int i = 0; i < ids.Length; i++)
                    {
                        if (i > 0) sb.Append(", ");
                        sb.Append(JsonWrite.Quote(ids[i].Trim()));
                    }
                    sb.Append("]");
                }
            }
            sb.Append("}");
        }

        private static void WriteDeltaMap(StringBuilder sb, Dictionary<string, int> map)
        {
            sb.Append("{");
            if (map != null)
            {
                bool first = true;
                foreach (var kv in map.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                {
                    if (string.IsNullOrEmpty(kv.Key)) continue;
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(JsonWrite.Quote(kv.Key)).Append(": ").Append(kv.Value);
                }
            }
            sb.Append("}");
        }

        private static void WriteCurveMap(StringBuilder sb, Dictionary<string, int[]> map)
        {
            sb.Append("{");
            if (map != null)
            {
                bool first = true;
                foreach (var kv in map.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                {
                    if (string.IsNullOrEmpty(kv.Key) || kv.Value == null || kv.Value.Length == 0) continue;
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(JsonWrite.Quote(kv.Key)).Append(": [");
                    for (int i = 0; i < kv.Value.Length; i++)
                    {
                        if (i > 0) sb.Append(", ");
                        sb.Append(kv.Value[i]);
                    }
                    sb.Append("]");
                }
            }
            sb.Append("}");
        }
    }
}
