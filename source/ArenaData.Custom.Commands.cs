using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CricketArena
{
    [Serializable]
    public sealed class CommandBinding
    {
        public string slot = "", label = "", cond = "", move = "";
        public int priority;
        public bool separate;
    }

    public static partial class ArenaData
    {
        private static CommandBinding ReadCommand(Dictionary<string, object> map, string tag, List<string> warnings)
        {
            var row = JsonLite.Object(JsonLite.Get(map, "command"));
            string Field(string key) => (JsonLite.Text(JsonLite.Get(row, key)) ?? "").Trim();
            var c = new CommandBinding {
                slot = Field("slot").ToLowerInvariant(), label = Field("label"), cond = Field("cond"),
                move = SkillRuleCore.NormalizeSkillId(Field("move")),
                priority = Mathf.Clamp(JsonLite.IntVal(JsonLite.Get(row, "priority"), 0), -99, 99),
                separate = JsonLite.IntVal(JsonLite.Get(row, "separate"), 0) == 1
            };
            if (!MoveKeys.Contains(c.slot))
            {
                warnings.Add(tag + " 指令位置无效，已取消改名。");
                c.slot = "";
            }
            return c;
        }

        private static void WriteCommand(StringBuilder sb, CommandBinding c)
        {
            if (c.slot.Length == 0 && c.label.Length == 0 && c.cond.Length == 0 && c.move.Length == 0
                && c.priority == 0 && !c.separate) return;
            sb.Append("      \"command\": {\"slot\":").Append(JsonWrite.Quote(c.slot))
                .Append(",\"label\":").Append(JsonWrite.Quote(c.label))
                .Append(",\"cond\":").Append(JsonWrite.Quote(c.cond))
                .Append(",\"move\":").Append(JsonWrite.Quote(c.move))
                .Append(",\"priority\":").Append(c.priority)
                .Append(",\"separate\":").Append(c.separate ? 1 : 0).Append("},\n");
        }

        internal static string CommandDescription(CommandBinding c, string name, string active = "")
        {
            var granted = c.move.Length == 0 ? null : GetCustomSkill(CustomSkillKey(c.move));
            string key = granted?.activeAction ?? (active.Length == 0 ? c.slot : active);
            if (string.IsNullOrEmpty(key) || c.separate) return "";
            return "\n" + (c.cond.Length > 0 ? c.cond + " 时，" : "") + MoveLabel(key) + "替换为「"
                + (c.label.Length > 0 ? c.label : granted?.name ?? name) + "」。";
        }
    }
}
