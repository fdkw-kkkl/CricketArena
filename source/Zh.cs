using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;

namespace CricketArena
{
    /// <summary>
    /// 游戏文案（角色名 / 天赋 / 武学 / 台词 / 事件文本…）的简繁归一。
    /// 4.23.7 起方向由「MOD 界面语言」与「游戏语言」共同决定：
    ///   任一为繁体   → 保持繁体（MOD 选繁体、游戏仍是简体时把简体原文转成繁体）；
    ///   两边都是简体 → 用 LCMapStringEx 转成简体（原来的行为）。
    /// 之前这里无条件转简体，导致游戏里选繁体后竞技场台词仍然是简体。
    /// </summary>
    public static class Zh
    {
        private const uint LCMAP_SIMPLIFIED_CHINESE = 0x02000000;
        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();
        private static string _cacheMode;
        private static bool _unavailable;

        private static int _tradCheckedAt;
        private static bool _tradCached;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int LCMapStringEx(string locale, uint flags, string src, int srcLen,
            [Out] char[] dst, int dstLen, IntPtr version, IntPtr reserved, IntPtr sortHandle);

        /// <summary>游戏本体是不是繁体（原游戏「系统设置 → 语言」选择了繁体）。</summary>
        public static bool GameTraditional
        {
            get
            {
                int now = Environment.TickCount;
                if (now - _tradCheckedAt < 500 && now >= _tradCheckedAt) return _tradCached;
                _tradCheckedAt = now;
                _tradCached = DetectGameTraditional();
                return _tradCached;
            }
        }

        /// <summary>MOD 界面语言或游戏语言，任一为繁体就算繁体模式。</summary>
        public static bool TraditionalMode
        {
            get { return UiLang.Traditional || GameTraditional; }
        }

        private static bool DetectGameTraditional()
        {
            try
            {
                var lm = Mortal.Core.LocalizationManager.Instance;
                if (lm != null && lm.LocaleResolver != null)
                {
                    string lang = lm.LocaleResolver.GetCurrentLang();
                    if (!string.IsNullOrEmpty(lang))
                    {
                        if (lang.IndexOf("Traditional", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                        if (lang.IndexOf("Simplified", StringComparison.OrdinalIgnoreCase) >= 0) return false;
                        if (lang.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                        if (lang.IndexOf("Hans", StringComparison.OrdinalIgnoreCase) >= 0) return false;
                        if (lang.IndexOf("繁", StringComparison.Ordinal) >= 0) return true;
                        if (lang.IndexOf("简", StringComparison.Ordinal) >= 0) return false;
                        if (lang.IndexOf("簡", StringComparison.Ordinal) >= 0) return false;
                    }
                }
            }
            catch { }

            try
            {
                // 兜底：SystemSettings.Language == 0 即 LeanLanguages[0] = "ChineseTraditional"
                var t = Type.GetType("Mortal.Core.SystemSettings, Mortal.Core");
                var p = t != null ? t.GetProperty("Language", BindingFlags.Public | BindingFlags.Static) : null;
                if (p != null && p.PropertyType == typeof(int)) return (int)p.GetValue(null, null) == 0;
            }
            catch { }

            return false;
        }

        private static string ModeKey()
        {
            return TraditionalMode ? "T" : "S";
        }

        /// <summary>
        /// 4.23.29：Windows 的简体映射表（LCMapStringEx + LCMAP_SIMPLIFIED_CHINESE）只处理字形不同的字，
        /// 凡是「一个简体字对应多个繁体字」的合并字（後面→后面、關於→关于、屍體→尸体、摺扇→折扇…）
        /// 它一律不动，于是简体模式下内置 zh-tw 台词表里这些字会原样漏出来（玩家看到「於」「後」）。
        /// 这里补一张「繁体 → 简体」的合并表。只在繁→简方向用，单方向没有歧义，
        /// 所以不会把简体里本来就正确的「干」「后」「折」误改成繁体。
        /// 「乾」故意不收：乾坤在简体里仍然写乾坤，只有「乾（gān）」才化成「干」。
        /// </summary>
        private const string MergeTrad = "\u65bc\u5f8c\u5c4d\u647a\u7652\u5925\u81e2\u9427\u7260\u7942\u7962\u9b2a\u9b2d\u5cef\u7fa3\u7240\u64e1\u771e\u654e\u7add\u9ebd";
        private const string MergeSimp = "\u4e8e\u540e\u5c38\u6298\u6108\u4f19\u81dc\u950f\u5b83\u4ed6\u4f60\u6597\u6597\u5cf0\u7fa4\u5e8a\u62ac\u771f\u6559\u5e76\u4e48";

        /// <summary>把 LCMapStringEx 漏掉的合并字补转成简体（没有命中就直接返回原串）。</summary>
        private static string FixSimplified(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int at = -1;
            for (int i = 0; i < text.Length; i++)
            {
                if (MergeTrad.IndexOf(text[i]) >= 0) { at = i; break; }
            }
            if (at < 0) return text;

            var buf = text.ToCharArray();
            for (int i = at; i < buf.Length; i++)
            {
                int idx = MergeTrad.IndexOf(buf[i]);
                if (idx < 0) continue;
                // 「幺麽」是 mó，不是「麼（me）」的简化，保持原样。
                if (buf[i] == '\u9ebd' && i > 0 && buf[i - 1] == '\u5e7a') continue;
                buf[i] = MergeSimp[idx];
            }
            return new string(buf);
        }

        /// <summary>繁→简（不带 \u2060 前缀），给内置台词表的简体输出用。</summary>
        private static string ToSimplifiedRaw(string text)
        {
            if (string.IsNullOrEmpty(text) || _unavailable || !HasHan(text)) return text;
            try
            {
                int len = LCMapStringEx("zh-CN", LCMAP_SIMPLIFIED_CHINESE, text, text.Length, null, 0, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                if (len <= 0) return text;
                var buf = new char[len];
                int n = LCMapStringEx("zh-CN", LCMAP_SIMPLIFIED_CHINESE, text, text.Length, buf, len, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                return n > 0 ? FixSimplified(new string(buf, 0, n)) : text;
            }
            catch
            {
                _unavailable = true;
                return text;
            }
        }

        public static string S(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            string mode = ModeKey();
            if (mode != _cacheMode) { Cache.Clear(); _cacheMode = mode; }
            if (Cache.TryGetValue(text, out var cached)) return cached;
            if (Cache.Count > 20000) Cache.Clear();

            string result = text;
            if (mode == "T")
            {
                // 繁体模式（MOD 选了繁体，或游戏本体是繁体）：一律往繁体转，
                // 游戏本来就给繁体时转换是幂等的，我们自己写死的简体句子也会被转过去。
                result = UiLang.ToTraditional(text);
            }
            else
            {
                // 4.23.29：统一走 ToSimplifiedRaw，免得这里的 LCMap 副本绕开合并字补转（於→于 等）。
                result = ToSimplifiedRaw(text);
            }
            if (!string.IsNullOrEmpty(result) && result[0] != '\u2060') result = "\u2060" + result;
            Cache[text] = result;
            return result;
        }

        // ------------------------------------------------------------------
        //  直接读原游戏某个语言的本地化表（LeanLocalization）
        //  原游戏繁体台词表是 CombatTalking_zh-tw（语言名 ChineseTraditional），
        //  这样就不用拿简体原文硬转，避免「转出来的字不在地狱字体里 / 跟官方用语不一致」。
        // ------------------------------------------------------------------
        private static readonly Dictionary<string, string> TableCache = new Dictionary<string, string>();
        private static Type _leanType;
        private static MethodInfo _leanGetTranslation;
        private static bool _leanUnavailable;

        /// <summary>语言名 → 依次尝试的候选（原游戏语言名 / 资产后缀）。</summary>
        private static readonly string[] TradLanguages = { "ChineseTraditional", "zh-tw", "Traditional" };
        private static readonly string[] SimpLanguages = { "ChineseSimplified", "zh-cn", "Simplified" };

        /// <summary>当前模式对应的游戏本地化语言名（用于查表）。</summary>
        public static string TableLanguage
        {
            get { return TraditionalMode ? TradLanguages[0] : SimpLanguages[0]; }
        }

        /// <summary>
        /// 4.23.32：把表里读出来的文本归一到「请求的那个语言」。
        /// 原版 Lean 表里没翻译的条目会直接沿用源语言（繁体）原文，所以「查简体表」也不保证拿到简体字
        /// （玩家看到的「刀劍」「體魄」这类就是从这里漏出来的）。两个方向都兜一次。
        /// </summary>
        private static string ToLanguage(string language, string text)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(language)) return text;
            bool trad = language.IndexOf("Trad", StringComparison.OrdinalIgnoreCase) >= 0
                || language.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0
                || language.StartsWith("zh-tw", StringComparison.OrdinalIgnoreCase);
            if (trad) return UiLang.ToTraditional(text);
            return ToSimplifiedRaw(text);
        }

        /// <summary>
        /// 读原游戏指定语言的文案；没有这条翻译时返回 null。
        /// 纯反射实现：不新增对 LeanLocalization.dll 的编译期引用。
        /// </summary>
        public static string Table(string key, string language)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(language)) return null;

            // 4.23.16：台词优先用内置的官方繁体表。游戏运行时会把 zh-cn 台词用一张有错字的转换表
            // 转成 zh-tw（实测「貧→講」「淨→儂」「污→標」），只要走 Lean / LocaleResolver 就会看到错字。
            if (key.StartsWith("CombatTalking/", StringComparison.Ordinal))
            {
                string suffix = key.Substring("CombatTalking/".Length);
                string twLine;
                if (ArenaTalkTable.TryGet(suffix, out twLine) && !string.IsNullOrEmpty(twLine))
                {
                    return ToLanguage(language, twLine);
                }
            }

            string ck = language + "|" + key;
            if (TableCache.TryGetValue(ck, out var cached)) return cached.Length == 0 ? null : cached;
            if (TableCache.Count > 40000) TableCache.Clear();

            string result = ToLanguage(language, TableRaw(key, language));
            if (result == null) TableMisses++; else TableHits++;
            TableCache[ck] = result ?? "";
            return result;
        }

        /// <summary>按当前模式读表（繁体模式读 zh-tw，简体模式读 zh-cn）。</summary>
        public static string Table(string key)
        {
            string v = Table(key, TableLanguage);
            if (v != null) return v;
            // 语言名对不上时换候选名再试一次
            string[] cands = TraditionalMode ? TradLanguages : SimpLanguages;
            for (int i = 1; i < cands.Length; i++)
            {
                v = Table(key, cands[i]);
                if (v != null) return v;
            }
            return null;
        }

        /// <summary>统计：读表命中 / 缺失多少次（Build 完打一条日志，方便确认繁/简表是否生效）。</summary>
        public static int TableHits;
        public static int TableMisses;

        private static string TableRaw(string key, string language)
        {
            if (_leanUnavailable) return null;
            try
            {
                if (_leanType == null)
                {
                    _leanType = Type.GetType("Lean.Localization.LeanLocalization, LeanLocalization");
                    if (_leanType == null)
                    {
                        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                        {
                            var t = asm.GetType("Lean.Localization.LeanLocalization", false);
                            if (t != null) { _leanType = t; break; }
                        }
                    }
                    if (_leanType == null) { _leanUnavailable = true; return null; }
                    _leanGetTranslation = _leanType.GetMethod("GetTranslation",
                        BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
                    if (_leanGetTranslation == null) { _leanUnavailable = true; return null; }
                }

                object tr = _leanGetTranslation.Invoke(null, new object[] { key });
                if (tr == null) return null;

                var entriesProp = tr.GetType().GetProperty("Entries", BindingFlags.Public | BindingFlags.Instance);
                var entries = entriesProp != null ? entriesProp.GetValue(tr, null) as System.Collections.IEnumerable : null;
                if (entries == null) return null;

                foreach (var e in entries)
                {
                    if (e == null) continue;
                    Type et = e.GetType();
                    var langField = et.GetField("Language", BindingFlags.Public | BindingFlags.Instance);
                    var ownerField = et.GetField("Owner", BindingFlags.Public | BindingFlags.Instance);
                    if (langField == null || ownerField == null) continue;
                    string lang = langField.GetValue(e) as string;
                    if (!string.Equals(lang, language, StringComparison.OrdinalIgnoreCase)) continue;
                    object owner = ownerField.GetValue(e);
                    if (owner == null) continue;
                    string text = PhraseText(owner, language);
                    if (!string.IsNullOrEmpty(text)) return text;
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>从 LeanPhrase 里取指定语言的文本。</summary>
        private static string PhraseText(object owner, string language)
        {
            try
            {
                MethodInfo mi = owner.GetType().GetMethod("TryFindTranslation",
                    BindingFlags.Public | BindingFlags.Instance);
                if (mi == null) return null;
                var prms = mi.GetParameters();
                if (prms.Length != 2) return null;
                object[] args = { language, null };
                if (!(bool)mi.Invoke(owner, args)) return null;
                object entry = args[1];
                if (entry == null) return null;
                var tf = entry.GetType().GetField("Text", BindingFlags.Public | BindingFlags.Instance);
                return tf != null ? tf.GetValue(entry) as string : null;
            }
            catch { return null; }
        }

        /// <summary>4.23.32：带符号的数值文本（+30 / -30），避免拼出「＋武学 +-30」这种。</summary>
        public static string Sign(int value)
        {
            return (value > 0 ? "+" : "-") + (value > 0 ? value : -value);
        }

        /// <summary>给界面文字补上零宽前缀（IMGUI 首字会被吃掉 / 触发输入法）。</summary>
        public static string Wrap(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (text[0] == '\u2060') return text;
            return "\u2060" + text;
        }

        private static readonly Dictionary<string, string> KeyCache = new Dictionary<string, string>();

        /// <summary>
        /// 用来做「名字 / 资产名」匹配的规范化：一律转成简体，跟界面语言无关。
        /// 台词资产名（Talk_唐門弟子）与角色名（唐门弟子）必须在同一套字下比较，
        /// 否则选了繁体之后两边一个繁一个简就会匹配失败。
        /// </summary>
        public static string Key(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (KeyCache.TryGetValue(text, out var cached)) return cached;
            if (KeyCache.Count > 20000) KeyCache.Clear();
            // 4.23.29：统一走 ToSimplifiedRaw（含合并字补转），不再自己写一份 LCMap。
            string result = ToSimplifiedRaw(text);
            KeyCache[text] = result;
            return result;
        }

        private static readonly Dictionary<string, string> DlgCache = new Dictionary<string, string>();
        private static bool _dlgCacheMode;

        /// <summary>
        /// 战斗台词专用：按当前模式把整句归一（繁体模式 → 繁体，简体模式 → 简体）。
        /// 台词来源有三类：原游戏本地化键（已经跟着游戏语言走，转换是幂等的）、我们写死的中文（本该是简体，
        /// 但历史文案里混进过繁体字）、内置 zh-tw 表在 LCMapStringEx 不可用时的原样返回。
        /// 所以两个方向都要兜一次，不能只在繁体模式转。
        /// 不走 <see cref="S"/> 是因为台词由游戏 UI 直接绘制，不需要 ZWSP 前缀。
        /// </summary>
        public static string Dlg(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            bool mode = TraditionalMode;
            if (mode != _dlgCacheMode) { DlgCache.Clear(); _dlgCacheMode = mode; }
            if (DlgCache.TryGetValue(text, out var cached)) return cached;
            if (DlgCache.Count > 20000) DlgCache.Clear();
            string result = mode ? UiLang.ToTraditional(text) : ToSimplifiedRaw(text);
            DlgCache[text] = result;
            return result;
        }

        private static bool HasHan(string s)
        {
            foreach (char c in s)
                if (c >= '\u3400' && c <= '\u9fff') return true;
            return false;
        }
    }
}
