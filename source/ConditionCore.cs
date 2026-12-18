using System;
using System.Collections.Generic;
using System.Globalization;

namespace CricketArena
{
    /// <summary>
    /// 4.29.47：一次条件判断所需的战斗快照。除了旧版血量/气力百分比与回合数，
    /// 还带境界、绝对值、毒/麻、攻击/防御与三套基础伤害，纯数据，可由测试独立构造。
    /// </summary>
    public struct ConditionFacts
    {
        public float HpPct, HpValue, MaxHp;
        public float MpPct, MpValue, MaxMp;
        public float Realm;
        public float Poison, Paralyzed;
        public float Attack, Defence, WeaponDamage, UltimateDamage;
        public int Round;
        public bool Hurt;
        /// <summary>真实战斗中尚未取得这一侧的状态时置位；纯数据预览与测试默认不置位。</summary>
        public bool Missing;
    }

    /// <summary>
    /// 4.29.47：词条/助战/自制步骤/技能规则共用的条件表达式核心（不依赖 Unity）。
    /// 旧写法 hp/mp/round/foehp/foemp/hurt/safe 与数字码全部保留；新增指标既可用英文键，也可用中文名。
    /// </summary>
    public static class ConditionCore
    {
        private static readonly Dictionary<string,string> MetricAliases = BuildAliases();

        private static Dictionary<string,string> BuildAliases()
        {
            var d = new Dictionary<string,string>(StringComparer.Ordinal);
            Action<string,string[]> add = (key, names) => { for (int i = 0; i < names.Length; i++) d[names[i]] = key; };
            add("hp", new[] { "hp", "血量", "血量百分比", "生命", "生命百分比" });
            // v 是绝对当前值的简写：既支持自身 v<100，也支持文档里的 foev<100。
            add("hpv", new[] { "hpv", "v", "当前血量", "血量值", "生命值", "hp值" });
            add("maxhp", new[] { "maxhp", "最大血量", "血量上限", "最大生命", "生命上限" });
            add("mp", new[] { "mp", "气力", "气力百分比" });
            add("mpv", new[] { "mpv", "当前气力", "气力值", "mp值" });
            add("maxmp", new[] { "maxmp", "最大气力", "气力上限" });
            add("realm", new[] { "realm", "境界", "境界等级", "境界级" });
            add("round", new[] { "round", "回合", "回合数" });
            add("poison", new[] { "poison", "中毒", "中毒值", "中毒累积", "毒值" });
            add("para", new[] { "para", "paralyzed", "paralysis", "麻痹", "麻痹值", "麻痹果积", "麻痹累积" });
            add("atk", new[] { "atk", "attack", "攻击", "攻击力" });
            add("def", new[] { "def", "defence", "defense", "防御", "防御力" });
            add("wdmg", new[] { "wdmg", "weapon", "weapondamage", "暗器伤害", "暗器基础伤害" });
            add("udmg", new[] { "udmg", "ult", "ultimate", "ultimatedamage", "绝招伤害", "绝招基础伤害" });
            return d;
        }

        /// <summary>把表达式片段统一成无空白/百分号的小写写法。</summary>
        public static string Normalize(string raw)
        {
            return (raw ?? "").Trim().ToLowerInvariant()
                .Replace("％", "").Replace("%", "").Replace(" ", "").Replace("　", "");
        }

        /// <summary>
        /// 解析指标名。返回 core 是自身视角的规范键（hp/hpv/...）；foe=true 表示取对手那一侧的同名指标。
        /// 兼容旧 foe（=foehp）、foehp/foemp，以及 foe+新键、对方/对手/敌方+中文名。
        /// </summary>
        public static bool TryResolveMetric(string raw, out string core, out bool foe)
        {
            core = ""; foe = false;
            string s = Normalize(raw);
            if (s.Length == 0) return false;
            if (s == "foe") { core = "hp"; foe = true; return true; }
            if (s.StartsWith("foe", StringComparison.Ordinal) && s.Length > 3)
            {
                string tail = s.Substring(3);
                if (MetricAliases.TryGetValue(tail, out core)) { foe = true; return true; }
            }
            string[] prefixes = { "对方", "对手", "敌方", "敌人" };
            for (int i = 0; i < prefixes.Length; i++)
            {
                if (s.Length <= prefixes[i].Length || !s.StartsWith(prefixes[i], StringComparison.Ordinal)) continue;
                string tail = s.Substring(prefixes[i].Length);
                if (MetricAliases.TryGetValue(tail, out core)) { foe = true; return true; }
            }
            if (MetricAliases.TryGetValue(s, out core)) return true;
            core = "";
            return false;
        }

        /// <summary>指标的简短中文名，用于试跑说明。</summary>
        public static string MetricLabel(string core)
        {
            switch (core)
            {
                case "hp": return "血量%";
                case "hpv": return "当前血量";
                case "maxhp": return "最大血量";
                case "mp": return "气力%";
                case "mpv": return "当前气力";
                case "maxmp": return "最大气力";
                case "realm": return "境界";
                case "round": return "回合";
                case "poison": return "中毒值";
                case "para": return "麻痹值";
                case "atk": return "攻击";
                case "def": return "防御";
                case "wdmg": return "暗器伤害";
                case "udmg": return "绝招伤害";
                default: return core ?? "";
            }
        }

        public static bool TryGetMetric(ConditionFacts f, string core, out float value)
        {
            switch (core)
            {
                case "hp": value = f.HpPct; return true;
                case "hpv": value = f.HpValue; return true;
                case "maxhp": value = f.MaxHp; return true;
                case "mp": value = f.MpPct; return true;
                case "mpv": value = f.MpValue; return true;
                case "maxmp": value = f.MaxMp; return true;
                case "realm": value = f.Realm; return true;
                case "round": value = f.Round; return true;
                case "poison": value = f.Poison; return true;
                case "para": value = f.Paralyzed; return true;
                case "atk": value = f.Attack; return true;
                case "def": value = f.Defence; return true;
                case "wdmg": value = f.WeaponDamage; return true;
                case "udmg": value = f.UltimateDamage; return true;
                default: value = 0f; return false;
            }
        }

        /// <summary>
        /// 把口语化/原生境界条件的简写展开成普通比较式。境界按「至少」解释：
        /// 境界一＝realm&gt;=1（气力足够亮一境），境界二/三同理；原版满气力（三境）自然也包括低境条件。
        /// </summary>
        public static bool TryExpandShorthand(string raw, out string expanded)
        {
            string s = Normalize(raw);
            expanded = "";
            switch (s)
            {
                case "境界一": case "境界1": case "一境": case "realm1":
                case "境界一及以上": case "境界至少一":
                    expanded = "realm>=1"; return true;
                case "境界二": case "境界2": case "二境": case "realm2":
                case "境界二及以上": case "境界至少二":
                    expanded = "realm>=2"; return true;
                case "境界三": case "境界3": case "三境": case "realm3":
                case "境界三及以上": case "境界至少三":
                    expanded = "realm>=3"; return true;
                case "中毒": case "poisoned": expanded = "poison>0"; return true;
                case "麻痹": case "paralyzed": expanded = "para>0"; return true;
                case "满血": expanded = "hp>=100"; return true;
                default: return false;
            }
        }

        /// <summary>试跑/体检的纯数据快照；未由调用方提供的指标采用中性样本值。</summary>
        public static ConditionFacts PreviewFacts(float hpPct, float mpPct, int round, bool hurt)
        {
            return new ConditionFacts
            {
                HpPct = hpPct, HpValue = hpPct * 10f, MaxHp = 1000f,
                MpPct = mpPct, MpValue = mpPct, MaxMp = 100f,
                Realm = 0f, Poison = 0f, Paralyzed = 0f,
                Attack = 100f, Defence = 0f, WeaponDamage = 0f, UltimateDamage = 0f,
                Round = round, Hurt = hurt
            };
        }

        private static bool TryFloat(string s, out float val)
        {
            return float.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out val);
        }

        private static bool TryValue(string rhs, ConditionFacts self, ConditionFacts foeFacts, out float val)
        {
            val = 0f;
            string s = (rhs ?? "").Trim();
            if (s.Length == 0) return false;
            if (TryFloat(s, out val)) return true;
            int cut = -1;
            for (int i = 1; i < s.Length; i++)
                if (s[i] == '+' || s[i] == '-') { cut = i; break; }
            string mn = cut > 0 ? s.Substring(0, cut) : s;
            string core; bool foe;
            float baseVal;
            if (!TryResolveMetric(mn, out core, out foe)) return false;
            var facts = foe ? foeFacts : self;
            if (facts.Missing || !TryGetMetric(facts, core, out baseVal)) return false;
            if (cut > 0)
            {
                float off;
                if (!TryFloat(s.Substring(cut), out off)) return false;
                baseVal += off;
            }
            val = baseVal;
            return true;
        }

        private static List<string> Split(string s, bool or)
        {
            string[] seps = or
                ? new[] { "||", "|", "或" }
                : new[] { "&&", "&", "，", ",", "、", "并且", "同时", "且" };
            var outp = new List<string>();
            string cur = "";
            int i = 0;
            while (i < s.Length)
            {
                string hit = null;
                for (int k = 0; k < seps.Length; k++)
                {
                    string sp = seps[k];
                    if (i + sp.Length <= s.Length && string.CompareOrdinal(s, i, sp, 0, sp.Length) == 0)
                    { hit = sp; break; }
                }
                if (hit == null) { cur += s[i]; i++; }
                else { outp.Add(cur); cur = ""; i += hit.Length; }
            }
            outp.Add(cur);
            var clean = new List<string>();
            for (int k = 0; k < outp.Count; k++)
            {
                string t = outp[k].Trim();
                if (t.Length > 0) clean.Add(t);
            }
            return clean;
        }

        /// <summary>求值一条不含 &amp;| 的条件；看不懂返回 false（区别于看得懂但不成立）。</summary>
        public static bool TryEvaluateClause(string raw, ConditionFacts f, out bool met, out string why)
        {
            return TryEvaluateClause(raw, f, f, out met, out why);
        }

        /// <summary>用两份真实快照求值：自身指标取 self，带 foe / 对手前缀的指标取 foeFacts。</summary>
        public static bool TryEvaluateClause(string raw, ConditionFacts self, ConditionFacts foeFacts, out bool met, out string why)
        {
            met = false; why = "";
            string s = Normalize(raw);
            string ex;
            if (TryExpandShorthand(s, out ex)) s = ex;
            if (s == "hurt" || s == "damaged" || s == "受伤")
            { met = self.Hurt; why = "受伤=" + (self.Hurt ? "是" : "否"); return true; }
            if (s == "safe" || s == "nohurt" || s == "未受伤")
            { met = !self.Hurt; why = "未受伤=" + (!self.Hurt ? "是" : "否"); return true; }
            int iv;
            if (int.TryParse(s, out iv))
            {
                if (iv >= 200)
                {
                    if (self.Missing) return false;
                    met = self.MpPct <= iv - 200;
                    why = "气力 " + self.MpPct.ToString("0", CultureInfo.InvariantCulture) + "% ≤ " + (iv - 200) + "%";
                    return true;
                }
                if (iv > 0)
                {
                    if (self.Missing) return false;
                    met = self.HpPct <= iv;
                    why = "血量 " + self.HpPct.ToString("0", CultureInfo.InvariantCulture) + "% ≤ " + iv + "%";
                    return true;
                }
                if (iv < 0)
                {
                    if (self.Missing) return false;
                    met = self.Round >= -iv;
                    why = "回合 " + self.Round + " ≥ " + (-iv);
                    return true;
                }
                return false;
            }
            int op = s.IndexOfAny(new[] { '<', '>', '=' });
            if (op <= 0) return false;
            int numStart = op + 1;
            if (numStart < s.Length && s[numStart] == '=') numStart++;
            string name = s.Substring(0, op);
            string core; bool foe;
            float cur;
            if (!TryResolveMetric(name, out core, out foe)) return false;
            var facts = foe ? foeFacts : self;
            if (facts.Missing || !TryGetMetric(facts, core, out cur)) return false;
            float val;
            if (!TryValue(s.Substring(numStart), self, foeFacts, out val)) return false;
            bool ge = numStart > op + 1;
            bool r;
            if (s[op] == '<') r = ge ? cur <= val : cur < val;
            else if (s[op] == '>') r = ge ? cur >= val : cur > val;
            else r = Math.Abs(cur - val) < 0.01f;
            met = r;
            why = MetricLabel(core) + " " + cur.ToString("0.##", CultureInfo.InvariantCulture) + " "
                + s.Substring(op, numStart - op) + " " + val.ToString("0.##", CultureInfo.InvariantCulture)
                + " → " + (r ? "成立" : "不成立");
            return true;
        }

        /// <summary>求值完整表达式，逐条给出依据。或组之间取并集；看不懂的组不算成立。</summary>
        public static bool TryEvaluateExpr(string expr, ConditionFacts f, out bool met, out List<string> lines)
        {
            return TryEvaluateExpr(expr, f, f, out met, out lines);
        }

        /// <summary>用自身与对手两份快照求完整表达式；一条真实指标取不到时该且组不成立。</summary>
        public static bool TryEvaluateExpr(string expr, ConditionFacts self, ConditionFacts foeFacts, out bool met, out List<string> lines)
        {
            met = false;
            lines = new List<string>();
            string s = Normalize(expr);
            var ors = Split(s, true);
            bool anyMet = false;
            bool anyOk = false;
            for (int gi = 0; gi < ors.Count; gi++)
            {
                var ands = Split(ors[gi], false);
                bool gMet = true;
                bool gOk = true;
                var gl = new List<string>();
                for (int ci = 0; ci < ands.Count; ci++)
                {
                    bool m;
                    string w;
                    if (!TryEvaluateClause(ands[ci], self, foeFacts, out m, out w))
                    {
                        gOk = false;
                        gl.Add("？ " + ands[ci] + "：看不懂（可用 hp/mp/hpv/mpv/realm/round/poison/para/atk/def/wdmg/udmg，加上 foe 前缀可看对手；hurt/safe 与数字也支持）");
                        continue;
                    }
                    if (!m) gMet = false;
                    gl.Add((m ? "✔ " : "✘ ") + w);
                }
                if (!gOk) { lines.AddRange(gl); continue; }
                anyOk = true;
                anyMet |= gMet;
                if (ors.Count > 1)
                    lines.Add(gMet ? "第 " + (gi + 1) + " 组成立（任一组即可）" : "第 " + (gi + 1) + " 组不成立");
                lines.AddRange(gl);
            }
            if (!anyOk) return false;
            met = anyMet;
            return true;
        }

        /// <summary>
        /// 4.29.48：把「配置者的动作事件」换成「效果实际持有者的事件」。
        /// 对对方词条/助战的效果由对手持有，所以配置者挨打时持有者算命中，配置者命中时持有者算挨打。
        /// kill 在定制步骤里指「配置者的对面倒下」。异侧持有者正是配置者的对面，
        /// RunCustomEvent 只在该持有者倒下的那一拍调用，因此 kill 不换向、也不能丢弃。
        /// round/add/end 等不带方向的事件不变。
        /// </summary>
        public static string RelativeHolderEvent(bool holderIsActor, string when)
        {
            string w = (when ?? "").Trim().ToLowerInvariant();
            if (!holderIsActor)
            {
                if (w == "hurt") return "hit";
                if (w == "hit") return "hurt";
            }
            return w;
        }

        /// <summary>给配置体检：列出表达式中不认识的子句（空列表＝全部认识）。</summary>
        public static List<string> UnknownClauses(string expr)
        {
            var bad = new List<string>();
            string s = Normalize(expr);
            if (s.Length == 0) return bad;
            var facts = PreviewFacts(50f, 100f, 3, false);
            var ors = Split(s, true);
            for (int gi = 0; gi < ors.Count; gi++)
            {
                var ands = Split(ors[gi], false);
                for (int ci = 0; ci < ands.Count; ci++)
                {
                    bool m; string w;
                    if (!TryEvaluateClause(ands[ci], facts, out m, out w) && !bad.Contains(ands[ci])) bad.Add(ands[ci]);
                }
            }
            return bad;
        }
    }
}
