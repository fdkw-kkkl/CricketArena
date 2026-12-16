using System;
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
    }
}
