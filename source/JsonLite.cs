using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CricketArena
{
    /// <summary>
    /// 4.29.20：自带的小 JSON 解析器，不依赖 UnityEngine.JsonUtility。
    /// 对象 -> Dictionary&lt;string, object&gt;，数组 -> List&lt;object&gt;，字符串 -> string，数字 -> double，true/false -> bool，null -> null。
    /// 出错时会说明是第几个字符附近出的问题，玩家手改配置时能自己定位。
    /// </summary>
    public static class JsonLite
    {
        private const int MaxDepth = 64;

        /// <summary>解析整段文本；失败时 error 里是中文说明（带字符位置）。</summary>
        public static bool TryParse(string text, out object value, out string error)
        {
            value = null;
            error = null;
            if (string.IsNullOrEmpty(text)) { error = "文本是空的"; return false; }
            int i = text[0] == '\uFEFF' ? 1 : 0;
            try
            {
                value = ParseValue(text, ref i, 0);
                SkipWs(text, ref i);
                if (i < text.Length) throw Fail(text, i, "根节点后面还有多余内容");
                return true;
            }
            catch (FormatException e)
            {
                value = null;
                error = e.Message;
                return false;
            }
            catch (Exception e)
            {
                value = null;
                error = e.GetType().Name + "：" + e.Message;
                return false;
            }
        }

        private static FormatException Fail(string s, int i, string msg)
        {
            int from = i - 12;
            if (from < 0) from = 0;
            int len = s.Length - from;
            if (len > 24) len = 24;
            string near = len > 0 ? s.Substring(from, len).Replace("\r", " ").Replace("\n", " ") : "";
            return new FormatException("第 " + (i + 1) + " 个字符附近：" + msg + "（这里读到「" + near + "」）");
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length)
            {
                char c = s[i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\uFEFF') i++;
                else break;
            }
        }

        private static void Expect(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) throw Fail(s, i, "这里应该是 " + word);
            i += word.Length;
        }

        private static object ParseValue(string s, ref int i, int depth)
        {
            if (depth > MaxDepth) throw Fail(s, i, "嵌套太深");
            SkipWs(s, ref i);
            if (i >= s.Length) throw Fail(s, i, "内容意外结束");
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i, depth);
            if (c == '[') return ParseArray(s, ref i, depth);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't') { Expect(s, ref i, "true"); return true; }
            if (c == 'f') { Expect(s, ref i, "false"); return false; }
            if (c == 'n') { Expect(s, ref i, "null"); return null; }
            return ParseNumber(s, ref i);
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i, int depth)
        {
            var map = new Dictionary<string, object>();
            i++; // {
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return map; }
            while (true)
            {
                SkipWs(s, ref i);
                if (i >= s.Length) throw Fail(s, i, "对象没有收尾的 }");
                if (s[i] == '}') { i++; return map; } // 容忍多余的逗号
                if (s[i] != '"') throw Fail(s, i, "对象的键要用双引号包起来");
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != ':') throw Fail(s, i, "键后面缺冒号");
                i++;
                object val = ParseValue(s, ref i, depth + 1);
                map[key] = val;
                SkipWs(s, ref i);
                if (i >= s.Length) throw Fail(s, i, "对象没有收尾的 }");
                if (s[i] == ',') { i++; continue; }
                if (s[i] == '}') { i++; return map; }
                throw Fail(s, i, "两个键之间少逗号，或者对象少收尾的 }");
            }
        }

        private static List<object> ParseArray(string s, ref int i, int depth)
        {
            var list = new List<object>();
            i++; // [
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return list; }
            while (true)
            {
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return list; } // 容忍多余的逗号
                list.Add(ParseValue(s, ref i, depth + 1));
                SkipWs(s, ref i);
                if (i >= s.Length) throw Fail(s, i, "数组没有收尾的 ]");
                if (s[i] == ',') { i++; continue; }
                if (s[i] == ']') { i++; return list; }
                throw Fail(s, i, "数组元素之间少逗号，或者数组少收尾的 ]");
            }
        }

        private static string ParseString(string s, ref int i)
        {
            i++; // 开头的双引号
            var sb = new StringBuilder();
            while (true)
            {
                if (i >= s.Length) throw Fail(s, i, "字符串没有收尾的双引号");
                char c = s[i];
                if (c == '"') { i++; return sb.ToString(); }
                if (c != '\\') { sb.Append(c); i++; continue; }
                i++;
                if (i >= s.Length) throw Fail(s, i, "反斜杠后面没有内容");
                char e = s[i];
                switch (e)
                {
                    case '"': sb.Append('"'); i++; break;
                    case '\\': sb.Append('\\'); i++; break;
                    case '/': sb.Append('/'); i++; break;
                    case 'b': sb.Append('\b'); i++; break;
                    case 'f': sb.Append('\f'); i++; break;
                    case 'n': sb.Append('\n'); i++; break;
                    case 'r': sb.Append('\r'); i++; break;
                    case 't': sb.Append('\t'); i++; break;
                    case 'u':
                        if (i + 4 >= s.Length) throw Fail(s, i, "\\u 后面要跟 4 位十六进制");
                        int code;
                        if (!int.TryParse(s.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            throw Fail(s, i, "\\u 后面要跟 4 位十六进制");
                        sb.Append((char)code);
                        i += 5;
                        break;
                    default: throw Fail(s, i, "不认识的转义「\\" + e + "」");
                }
            }
        }

        private static object ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length)
            {
                char c = s[i];
                bool ok = (c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E';
                if (!ok) break;
                i++;
            }
            if (i == start) throw Fail(s, i, "这里应该是一个值（字符串、数字、{ }、[ ]、true/false/null）");
            string t = s.Substring(start, i - start);
            double d;
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                throw Fail(s, start, "数字「" + t + "」看不懂");
            return d;
        }

        // ===== 取值助手（读配置用，容错优先） =====

        public static Dictionary<string, object> Object(object v)
        {
            return v as Dictionary<string, object>;
        }

        public static List<object> Array(object v)
        {
            return v as List<object>;
        }

        /// <summary>先按原样找键，找不到再忽略大小写找一次，免得玩家写成 Steps / ID 就读不到。</summary>
        public static object Get(Dictionary<string, object> map, string key)
        {
            if (map == null || string.IsNullOrEmpty(key)) return null;
            object v;
            if (map.TryGetValue(key, out v)) return v;
            foreach (var kv in map)
            {
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)) return kv.Value;
            }
            return null;
        }

        /// <summary>字符串原样返回，数字/布尔转成文本，null 或对象/数组返回 null。</summary>
        public static string Text(object v)
        {
            if (v == null) return null;
            string str = v as string;
            if (str != null) return str;
            if (v is bool) return ((bool)v) ? "true" : "false";
            if (v is double) return NumText((double)v);
            if (v is int) return ((int)v).ToString(CultureInfo.InvariantCulture);
            return null;
        }

        private static string NumText(double d)
        {
            if (Math.Abs(d - Math.Round(d)) < 0.000001) return ((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture);
            return d.ToString("0.######", CultureInfo.InvariantCulture);
        }

        public static int IntVal(object v, int fallback)
        {
            if (v == null) return fallback;
            if (v is double) return (int)Math.Round((double)v);
            if (v is bool) return ((bool)v) ? 1 : 0;
            string str = v as string;
            int iv;
            if (str != null && int.TryParse(str.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out iv)) return iv;
            double dv;
            if (str != null && double.TryParse(str.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) return (int)Math.Round(dv);
            return fallback;
        }

        public static bool BoolVal(object v, bool fallback)
        {
            if (v == null) return fallback;
            if (v is bool) return (bool)v;
            if (v is double) return (double)v != 0;
            string str = Text(v);
            if (str == null) return fallback;
            str = str.Trim().ToLowerInvariant();
            if (str == "true" || str == "1" || str == "yes" || str == "on") return true;
            if (str == "false" || str == "0" || str == "no" || str == "off") return false;
            return fallback;
        }

        /// <summary>字符串数组：既接受 ["a","b"]，也接受单个 "a"。</summary>
        public static string[] TextArray(object v)
        {
            if (v == null) return new string[0];
            var list = v as List<object>;
            if (list == null)
            {
                string one = Text(v);
                return string.IsNullOrEmpty(one) ? new string[0] : new string[] { one };
            }
            var outp = new List<string>();
            for (int i = 0; i < list.Count; i++)
            {
                string t = Text(list[i]);
                if (t != null) outp.Add(t);
            }
            return outp.ToArray();
        }

        /// <summary>出错提示用：说清读到的是什么类型。</summary>
        public static string Describe(object v)
        {
            if (v == null) return "空值";
            if (v is string) return "字符串";
            if (v is double) return "数字";
            if (v is bool) return "布尔值";
            if (v is List<object>) return "数组";
            if (v is Dictionary<string, object>) return "对象";
            return v.GetType().Name;
        }
    }
}
