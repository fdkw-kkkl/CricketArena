using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CricketArena
{
    /// <summary>
    /// 4.29.24（P3 内容包）：把自制词条 / 自制武学导出成一个可分享的 JSON 包、导入别人的包，
    /// 以及给联机用的内容指纹。包与主配置同形（schema / specials / books），只多 kind / name 两个说明字段，
    /// 所以整份配置本身也能直接当包发给别人。
    /// </summary>
    public static partial class ArenaData
    {
        public const string PackKind = "lom-cricketarena-pack";
        /// <summary>联机单帧上限：协议里字符串用 u16 长度（32767 字节），留足余量。</summary>
        public const int PackMaxBytes = 30000;

        public static int CustomTotal()
        {
            return CustomSpecials.Count + CustomBooks.Count + CustomSupports.Count + CustomSkills.Count + CustomEquips.Count;
        }

        /// <summary>内容包目录：与配置文件同级的 packs/。</summary>
        public static string CustomPackDir()
        {
            string cfg = Plugin.CustomContentPath;
            string dir = string.IsNullOrEmpty(cfg) ? null : Path.GetDirectoryName(cfg);
            if (string.IsNullOrEmpty(dir)) dir = Plugin.DataDir;
            if (string.IsNullOrEmpty(dir)) return "packs";
            return Path.Combine(dir, "packs");
        }

        /// <summary>两边自制内容的指纹：条数一样、内容也一样才算一致。</summary>
        public static uint CustomFingerprint()
        {
            return FingerprintText(CanonicalText());
        }

        internal static uint FingerprintText(string text)
        {
            uint h = 2166136261u;
            for (int i = 0; i < text.Length; i++)
            {
                // 4.29.31：高低两个字节都要混进去，只混低字节时中文（U+4E00 以上）几乎不参与，
                // 只改名字的两个包指纹相同，联机核对会误判「两边一致」。
                h ^= (byte)(text[i] & 0xFF);
                h *= 16777619u;
                h ^= (byte)((text[i] >> 8) & 0xFF);
                h *= 16777619u;
            }
            return h;
        }

        public static string FingerprintHex(uint v)
        {
            return v.ToString("X8");
        }

        public static string CustomSummaryText()
        {
            return "词条 " + CustomSpecials.Count + " 条、武学 " + CustomBooks.Count + " 条、助战 " + CustomSupports.Count + " 条、技能 " + CustomSkills.Count + " 条、装备 " + CustomEquips.Count + " 条（指纹 " + FingerprintHex(CustomFingerprint()) + "）";
        }

        // 合并包会保留本地目录顺序。只对条目和属性表排序，步骤及赠送顺序仍影响战斗。
        // 复用保存格式，避免增加字段时漏计指纹。
        private static string CanonicalText()
        {
            var sb = new StringBuilder();
            void SpecialsOf(string kind, IEnumerable<CustomSpecialDef> defs)
            {
                sb.Append(kind);
                foreach (var d in defs.Where(x => x != null).OrderBy(x => x.id, StringComparer.Ordinal))
                    WriteSpecial(sb, d);
            }
            void BooksOf(string kind, IEnumerable<CustomBookDef> defs)
            {
                sb.Append(kind);
                foreach (var d in defs.Where(x => x != null).OrderBy(x => x.id, StringComparer.Ordinal))
                    WriteBook(sb, d);
            }
            SpecialsOf("specials", CustomSpecials);
            BooksOf("books", CustomBooks);
            SpecialsOf("supports", CustomSupports);
            BooksOf("skills", CustomSkills);
            BooksOf("equips", CustomEquips);
            return sb.ToString();
        }

        /// <summary>整包 JSON：主配置同形 + kind / name / version。</summary>
        public static string BuildPackJson(string packName)
        {
            var sb = new StringBuilder();
            sb.Append("{\n  \"schema\": 1,\n  \"kind\": ").Append(JsonWrite.Quote(PackKind));
            sb.Append(",\n  \"name\": ").Append(JsonWrite.Quote(packName ?? ""));
            sb.Append(",\n  \"version\": ").Append(JsonWrite.Quote(Plugin.Version ?? ""));
            sb.Append(",\n  \"specials\": [");
            bool first = true;
            for (int i = 0; i < CustomSpecials.Count; i++)
            {
                var d = CustomSpecials[i];
                if (d == null) continue;
                if (!first) sb.Append(",");
                first = false;
                sb.Append("\n");
                WriteSpecial(sb, d);
            }
            sb.Append("\n  ],\n  \"books\": [");
            first = true;
            for (int i = 0; i < CustomBooks.Count; i++)
            {
                var b = CustomBooks[i];
                if (b == null) continue;
                if (!first) sb.Append(",");
                first = false;
                sb.Append("\n");
                WriteBook(sb, b);
            }
            sb.Append("\n  ],\n  \"supports\": [");
            first = true;
            for (int i = 0; i < CustomSupports.Count; i++)
            {
                var d = CustomSupports[i];
                if (d == null) continue;
                if (!first) sb.Append(",");
                first = false;
                sb.Append("\n");
                WriteSpecial(sb, d);
            }
            sb.Append("\n  ],\n  \"skills\": [");
            first = true;
            for (int i = 0; i < CustomSkills.Count; i++)
            {
                var kd = CustomSkills[i];
                if (kd == null) continue;
                if (!first) sb.Append(",");
                first = false;
                sb.Append("\n");
                WriteBook(sb, kd);
            }
            sb.Append("\n  ],\n  \"equips\": [");
            first = true;
            for (int i = 0; i < CustomEquips.Count; i++)
            {
                var ed = CustomEquips[i];
                if (ed == null) continue;
                if (!first) sb.Append(",");
                first = false;
                sb.Append("\n");
                WriteBook(sb, ed);
            }
            sb.Append("\n  ]\n}\n");
            return sb.ToString();
        }

        /// <summary>导出成包文件（不含时间戳命名，调用方给全路径）。</summary>
        public static bool ExportPack(string path, out string error)
        {
            error = null;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, BuildPackJson(Path.GetFileNameWithoutExtension(path)), new UTF8Encoding(false));
                Plugin.Log.LogInfo("[custom] 导出内容包 -> " + path);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                Plugin.Log.LogError("[custom] 导出内容包失败: " + e);
                return false;
            }
        }

        /// <summary>自动命名导出：packs/pack_yyyyMMdd_HHmmss.json。</summary>
        public static bool ExportPackAuto(out string path, out string error)
        {
            path = Path.Combine(CustomPackDir(), "pack_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json");
            return ExportPack(path, out error);
        }

        public static string[] ListPacks()
        {
            try
            {
                string dir = CustomPackDir();
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return new string[0];
                var files = Directory.GetFiles(dir, "*.json");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                return files;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 列内容包失败: " + e.Message);
                return new string[0];
            }
        }

        /// <summary>
        /// 导入整包文本：同 id 的条目以包内为准（覆盖），新 id 追加；写完立刻重读，
        /// 所以联机收到房主的包之后当场就能用。
        /// </summary>
        public static bool ImportPackText(string text, out string report)
        {
            report = null;
            if (string.IsNullOrEmpty(text)) { report = "包是空的。"; return false; }
            object root;
            string err;
            if (!JsonLite.TryParse(text, out root, out err)) { report = "包不是合法 JSON：" + err; return false; }
            var map = JsonLite.Object(root);
            if (map == null) { report = "包的根节点必须是 { } 对象。"; return false; }
            if (JsonLite.IntVal(JsonLite.Get(map, "schema"), 1) != 1)
            { report = "暂不支持此内容包版本。"; return false; }
            foreach (string kind in new[] { "specials", "books", "supports", "skills", "equips" })
            {
                if (!map.ContainsKey(kind)) continue;
                var rows = JsonLite.Array(JsonLite.Get(map, kind));
                if (rows == null) { report = kind + " 需要数组。"; return false; }
                if (!CheckIds(kind, rows.Select(row => JsonLite.Text(JsonLite.Get(JsonLite.Object(row), "id"))), out report))
                    return false;
            }
            var spNodes = JsonLite.Array(JsonLite.Get(map, "specials"));
            var bkNodes = JsonLite.Array(JsonLite.Get(map, "books"));
            var supNodes = JsonLite.Array(JsonLite.Get(map, "supports"));
            var skNodes = JsonLite.Array(JsonLite.Get(map, "skills"));
            var eqNodes = JsonLite.Array(JsonLite.Get(map, "equips"));
            var warns = new List<string>();
            int newSp = 0, overSp = 0, newBk = 0, overBk = 0, newSup = 0, overSup = 0, newSk = 0, overSk = 0, newEq = 0, overEq = 0;
            var spList = new List<CustomSpecialDef>(CustomSpecials);
            var bkList = new List<CustomBookDef>(CustomBooks);
            var supList = new List<CustomSpecialDef>(CustomSupports);
            var skList = new List<CustomSkillDef>(CustomSkills);
            var eqList = new List<CustomEquipDef>(CustomEquips);
            if (spNodes != null)
            {
                for (int i = 0; i < spNodes.Count; i++)
                {
                    var def = ToSpecialDef(spNodes[i], i, warns);
                    if (def == null) continue;
                    string id = (def.id ?? "").Trim();
                    if (id.Length == 0) { warns.Add("specials 第 " + (i + 1) + " 条没有 id，已跳过。"); continue; }
                    def.id = id;
                    int at = FindSpecial(spList, id);
                    if (at >= 0) { spList[at] = def; overSp++; }
                    else { spList.Add(def); newSp++; }
                }
            }
            if (bkNodes != null)
            {
                for (int i = 0; i < bkNodes.Count; i++)
                {
                    var def = ToBookDef(bkNodes[i], i, warns);
                    if (def == null) continue;
                    string id = (def.id ?? "").Trim();
                    if (id.Length == 0) { warns.Add("books 第 " + (i + 1) + " 条没有 id，已跳过。"); continue; }
                    def.id = id;
                    int at = FindBook(bkList, id);
                    if (at >= 0) { bkList[at] = def; overBk++; }
                    else { bkList.Add(def); newBk++; }
                }
            }
            if (supNodes != null)
            {
                for (int i = 0; i < supNodes.Count; i++)
                {
                    var def = ToSpecialDef(supNodes[i], i, warns);
                    if (def == null) continue;
                    string id = (def.id ?? "").Trim();
                    if (id.Length == 0) { warns.Add("supports 第 " + (i + 1) + " 条没有 id，已跳过。"); continue; }
                    def.id = id;
                    int at = FindSpecial(supList, id);
                    if (at >= 0) { supList[at] = def; overSup++; }
                    else { supList.Add(def); newSup++; }
                }
            }
            if (skNodes != null)
            {
                for (int i = 0; i < skNodes.Count; i++)
                {
                    var def = ToSkillDef(skNodes[i], i, warns);
                    if (def == null) continue;
                    string id = (def.id ?? "").Trim();
                    if (id.Length == 0) { warns.Add("skills 第 " + (i + 1) + " 条没有 id，已跳过。"); continue; }
                    def.id = id;
                    int at = FindSkill(skList, id);
                    if (at >= 0) { skList[at] = def; overSk++; }
                    else { skList.Add(def); newSk++; }
                }
            }
            if (eqNodes != null)
            {
                for (int i = 0; i < eqNodes.Count; i++)
                {
                    var def = ToEquipDef(eqNodes[i], i, warns);
                    if (def == null) continue;
                    string id = (def.id ?? "").Trim();
                    if (id.Length == 0) { warns.Add("equips 第 " + (i + 1) + " 条没有 id，已跳过。"); continue; }
                    def.id = id;
                    int at = FindEquip(eqList, id);
                    if (at >= 0) { eqList[at] = def; overEq++; }
                    else { eqList.Add(def); newEq++; }
                }
            }
            if (newSp + overSp + newBk + overBk + newSup + overSup + newSk + overSk + newEq + overEq == 0) { report = "包里没有可用的词条、武学、助战、技能或装备。"; return false; }
            if (spList.Count > 200 || bkList.Count > 100 || supList.Count > 200 || skList.Count > 200 || eqList.Count > 200)
            {
                report = "导入后条目太多（词条 " + spList.Count + " / 武学 " + bkList.Count + " / 助战 " + supList.Count + " / 技能 " + skList.Count + " / 装备 " + eqList.Count + "，上限 200 / 100 / 200 / 200 / 200），已放弃。";
                return false;
            }
            // 先写候选列表，成功后再重读。写盘失败时目录、索引和原配置仍对应同一版。
            if (!SaveAndReload(spList, bkList, supList, skList, eqList, out var saveErr))
            { report = "写回配置失败：" + saveErr; return false; }
            report = "新增词条 " + newSp + " 条、覆盖 " + overSp + " 条；新增武学 " + newBk + " 条、覆盖 " + overBk + " 条；新增助战 " + newSup + " 条、覆盖 " + overSup + " 条；新增技能 " + newSk + " 条、覆盖 " + overSk + " 条；新增装备 " + newEq + " 条、覆盖 " + overEq + " 条。";
            if (warns.Count > 0) report += "（警告 " + warns.Count + " 条，见 custom_content_report.txt）";
            Plugin.Log.LogInfo("[custom] 导入内容包：" + report);
            return true;
        }

        private static int FindSpecial(List<CustomSpecialDef> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                if (d != null && string.Equals((d.id ?? "").Trim(), id, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private static int FindSkill(List<CustomSkillDef> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                if (d != null && string.Equals((d.id ?? "").Trim(), id, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private static int FindEquip(List<CustomEquipDef> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                if (d != null && string.Equals((d.id ?? "").Trim(), id, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private static int FindBook(List<CustomBookDef> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                if (d != null && string.Equals((d.id ?? "").Trim(), id, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }
    }
}
