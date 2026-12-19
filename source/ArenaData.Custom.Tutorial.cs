using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.29.51：内置一组可实际运行的教程模板。五类各至少一条，另含带自定义技能链的武学。
    /// 新配置直接生成；旧配置第一次载入本版本时追加并备份，之后玩家可像普通条目一样修改或删除。
    /// </summary>
    public static partial class ArenaData
    {
        public const string TutorialExamplesMarker = "tutorial_examples_v1";

        public static readonly string[] TutorialExampleIds =
        {
            "tutorial_qixi", "tutorial_duye",
            "tutorial_sword", "tutorial_skill",
            "tutorial_support", "tutorial_armor"
        };

        // 仅用作示例文本：每个字段都能被当前版本的自制解析器读取。不要在这里写注释（会破坏 JSON）。
        private const string TutorialExamplesBody = @"{
  ""specials"": [
    {
      ""id"": ""tutorial_qixi"",
      ""name"": ""教程词条·调息"",
      ""desc"": ""示例：每两个回合回复 5% 最大气血与 4% 最大气力。"",
      ""copies"": 1,
      ""rounds"": 0,
      ""trigger"": """",
      ""expire"": """",
      ""baseEffects"": [],
      ""steps"": [
        { ""when"": ""round"", ""every"": 2, ""op"": ""heal"", ""target"": ""self"", ""pct"": 5 },
        { ""when"": ""round"", ""every"": 2, ""op"": ""stamina"", ""target"": ""self"", ""pct"": 4 }
      ]
    },
    {
      ""id"": ""tutorial_duye"",
      ""name"": ""教程词条·蚀脉"",
      ""desc"": ""示例：对手血量低于 80% 后获得，最多两份；每份独立持续 3 回合，每两回合给对手叠加 4 点血毒与 2 点神经毒。"",
      ""copies"": 2,
      ""rounds"": 3,
      ""trigger"": ""foehp<80"",
      ""expire"": """",
      ""baseEffects"": [],
      ""steps"": [
        { ""when"": ""round"", ""every"": 2, ""op"": ""stat"", ""target"": ""foe"", ""key"": ""wpoison"", ""value"": 4 },
        { ""when"": ""round"", ""every"": 2, ""op"": ""stat"", ""target"": ""foe"", ""key"": ""wnerve"", ""value"": 2 }
      ]
    }
  ],
  ""books"": [
    {
      ""id"": ""tutorial_sword"",
      ""name"": ""教程武学·松风剑诀"",
      ""desc"": ""示例：每级加 2 刀剑、1 体力；2 级学会教程技能，满级加 12 血上限并赠教程词条·调息。"",
      ""type"": ""刀剑"",
      ""maxLevel"": 3,
      ""perLevel"": { ""sword"": 2, ""str"": 1 },
      ""atMaxStats"": { ""hp"": 12 },
      ""atMaxSpecials"": [""@tutorial_qixi""],
      ""atMaxTalents"": [],
      ""atLevelTalents"": { ""2"": [""@skill:tutorial_skill""] }
    }
  ],
  ""supports"": [
    {
      ""id"": ""tutorial_support"",
      ""name"": ""教程助战·青囊随行"",
      ""desc"": ""示例：开战获得两份，每份独立持续 4 回合；每回合在气血未满时回复 3% 最大气血。"",
      ""copies"": 2,
      ""rounds"": 4,
      ""trigger"": """",
      ""expire"": """",
      ""baseEffects"": [],
      ""steps"": [
        { ""when"": ""round"", ""every"": 1, ""op"": ""heal"", ""target"": ""self"", ""pct"": 3, ""cond"": ""hp<100"" }
      ]
    }
  ],
  ""skills"": [
    {
      ""id"": ""tutorial_skill"",
      ""name"": ""教程技能·回风心法"",
      ""desc"": ""示例：每级加 1 内功、3 气力上限；开战时防御 +2、学会即附带教程词条·调息；每两回合在气血低于 70% 时回复 4% 最大气血。"",
      ""type"": ""内功"",
      ""maxLevel"": 3,
      ""borrow"": """",
      ""perLevel"": { ""inner"": 1, ""mp"": 3 },
      ""atMaxStats"": { ""hp"": 18 },
      ""onLearnSpecials"": [""@tutorial_qixi""],
      ""rules"": [
        { ""when"": ""add"", ""every"": 1, ""op"": ""stat"", ""target"": ""self"", ""key"": ""def"", ""value"": 2, ""cond"": """", ""chance"": 100, ""cooldown"": 0 },
        { ""when"": ""round"", ""every"": 2, ""op"": ""heal"", ""target"": ""self"", ""pct"": 4, ""cond"": ""hp<70"", ""chance"": 100, ""cooldown"": 0 }
      ]
    }
  ],
  ""equips"": [
    {
      ""id"": ""tutorial_armor"",
      ""name"": ""教程装备·护心软甲"",
      ""desc"": ""示例：防具；每级加 2 防御、8 血量上限，满级额外加 3 抗毒与 3 抗麻。"",
      ""type"": ""防具"",
      ""slot"": ""防具"",
      ""maxLevel"": 3,
      ""perLevel"": { ""def"": 2, ""hp"": 8 },
      ""atMaxStats"": { ""pres"": 3, ""pares"": 3 }
    }
  ]
}";

        // 解析后直接返回的完整 JSON：新配置文件作为模板，也供测试和文档核对。
        public static string TutorialExamplesJson()
        {
            return "{\n  \"schema\": 1,\n  \"" + TutorialExamplesMarker + "\": 1,\n  "
                + TutorialExamplesBody.Substring(1);
        }

        private static string TutorialTemplateText()
        {
            return TutorialExamplesJson() + "\n";
        }

        private static bool TutorialMarkerPresent(Dictionary<string, object> map)
        {
            object v;
            if (map == null || !map.TryGetValue(TutorialExamplesMarker, out v) || v == null) return false;
            if (v is bool) return (bool)v;
            return JsonLite.IntVal(v, 0) > 0;
        }

        /// <summary>
        /// 旧版本玩家已有配置不覆盖。首次升级时只追加缺少的教程示例并写一次标记；
        /// 之后玩家可以在编辑器里正常修改或删除它们，不会每次启动又被塞回来。
        /// </summary>
        private static string EnsureTutorialExamples(string path, string text, Dictionary<string, object> map, List<string> warns)
        {
            if (TutorialMarkerPresent(map)) return text;
            try
            {
                object exObj;
                string jerr;
                if (!JsonLite.TryParse(TutorialExamplesJson(), out exObj, out jerr))
                {
                    warns.Add("内置教程示例 JSON 无效，未追加：" + jerr);
                    return text;
                }
                var ex = JsonLite.Object(exObj);
                int added = 0;
                foreach (string section in new[] { "specials", "books", "supports", "skills", "equips" })
                {
                    var dst = JsonLite.Array(map.ContainsKey(section) ? map[section] : null);
                    if (dst == null)
                    {
                        dst = new List<object>();
                        map[section] = dst;
                    }
                    var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < dst.Count; i++)
                    {
                        var em = JsonLite.Object(dst[i]);
                        string id = em != null ? (JsonLite.Get(em, "id") as string ?? "").Trim() : "";
                        if (id.Length > 0) used.Add(id);
                    }
                    var src = JsonLite.Array(JsonLite.Get(ex, section));
                    if (src == null) continue;
                    for (int i = 0; i < src.Count; i++)
                    {
                        var em = JsonLite.Object(src[i]);
                        string id = em != null ? (JsonLite.Get(em, "id") as string ?? "").Trim() : "";
                        if (id.Length == 0 || !used.Add(id)) continue;
                        dst.Add(src[i]);
                        added++;
                    }
                }
                map[TutorialExamplesMarker] = 1.0;
                string merged = JsonWrite.Value(map, 0) + "\n";
                string backup = path + ".before_tutorial.bak";
                if (!File.Exists(backup)) File.Copy(path, backup, false);
                string tmp = path + ".tutorial.tmp";
                File.WriteAllText(tmp, merged, new UTF8Encoding(false));
                File.Replace(tmp, path, null);
                TouchStamp(path);
                if (added > 0)
                {
                    warns.Add("已追加 " + added + " 条内置教程示例；旧配置备份在 " + Path.GetFileName(backup));
                    Plugin.Log.LogInfo("[custom] 已追加内置教程示例 " + added + " 条 -> " + path);
                }
                return merged;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 追加内置教程示例失败（仍读取原配置）: " + e.Message);
                warns.Add("追加内置教程示例失败：" + e.Message);
                return text;
            }
        }
    }
}
