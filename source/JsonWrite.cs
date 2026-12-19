using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CricketArena
{
    /// <summary>
    /// 4.29.23：写自定义内容用的最小 JSON 输出（读用 JsonLite）。只做字符串转义与拼接，不依赖 Unity。
    /// </summary>
    public static class JsonWrite
    {
        public static string Quote(string s)
        {
            var sb = new StringBuilder();
            sb.Append('"');
            if (s != null)
            {
                for (int i = 0; i < s.Length; i++)
                {
                    char c = s[i];
                    switch (c)
                    {
                        case '"': sb.Append("\\\""); break;
                        case '\\': sb.Append("\\\\"); break;
                        case '\n': sb.Append("\\n"); break;
                        case '\r': sb.Append("\\r"); break;
                        case '\t': sb.Append("\\t"); break;
                        default:
                            if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                            else sb.Append(c);
                            break;
                    }
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        /// <summary>
        /// 把 JsonLite 解析出的对象重新输出为格式化 JSON（供配置迁移保留原字段）。
        /// 支持 Dictionary&lt;string, object&gt; / List&lt;object&gt; / string / bool / double / null。
        /// </summary>
        public static string Value(object value, int indent = 0)
        {
            var sb = new StringBuilder();
            AppendValue(sb, value, indent);
            return sb.ToString();
        }

        private static void NewLine(StringBuilder sb, int indent)
        {
            sb.Append('\n').Append(' ', indent * 2);
        }

        private static void AppendValue(StringBuilder sb, object value, int indent)
        {
            if (value == null) { sb.Append("null"); return; }
            if (value is string) { sb.Append(Quote((string)value)); return; }
            if (value is bool) { sb.Append((bool)value ? "true" : "false"); return; }
            var map = value as IDictionary<string, object>;
            if (map != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (var kv in map)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    NewLine(sb, indent + 1);
                    sb.Append(Quote(kv.Key)).Append(": ");
                    AppendValue(sb, kv.Value, indent + 1);
                }
                if (!first) NewLine(sb, indent);
                sb.Append('}');
                return;
            }
            var list = value as IEnumerable;
            if (list != null && !(value is string))
            {
                sb.Append('[');
                bool first = true;
                foreach (var item in list)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    NewLine(sb, indent + 1);
                    AppendValue(sb, item, indent + 1);
                }
                if (!first) NewLine(sb, indent);
                sb.Append(']');
                return;
            }
            if (value is double) { sb.Append(((double)value).ToString("R", CultureInfo.InvariantCulture)); return; }
            if (value is float) { sb.Append(((float)value).ToString("R", CultureInfo.InvariantCulture)); return; }
            sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
        }
    }
}
