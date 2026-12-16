using System;
using System.Collections;
using System.Collections.Generic;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    public static partial class ArenaRuntime
    {
        /// <summary>
        /// 「一局只生效一次」中已经**真正触发/消耗**过的词条（key = side:special）。
        /// 只在词条被消耗（从身上消失）时记录；一直挂在身上的不算用掉，
        /// 连战下一场还会重新挂上。
        /// </summary>
        private static readonly HashSet<string> _onceUsed = new HashSet<string>();

        /// <summary>本场需要监控的一次性词条（已挂上，等它被消耗）。</summary>
        private static readonly HashSet<string> _onceArmed = new HashSet<string>();

        /// <summary>本场已经观察到确实挂上过的（避免刚添加就误判为消失）。</summary>
        private static readonly HashSet<string> _onceSeen = new HashSet<string>();

        /// <summary>
        /// 「获得后 N 回合失效」的追踪：key = side:效果键 → 第一次观察到它在场的回合。
        /// 词条与助战共用；效果不在场时清掉记录，重新获得会重新开始计时。
        /// </summary>
        private static readonly Dictionary<string, int> _holdSince = new Dictionary<string, int>();

        /// <summary>4.23.65：「持续」条件当前是否挂着（key = 侧:键），用来只在状态切换时写日志。</summary>
        private static readonly HashSet<string> _whileHold = new HashSet<string>();

        /// <summary>4.23.65：已经发出移除、等效果真的消失的键，避免每帧重复发移除。</summary>
        private static readonly HashSet<string> _whilePurging = new HashSet<string>();

        /// <summary>4.29.32：正在补挂的那一份（key = 侧:键）。挂效果要跨帧，以前每个 0.35s tick
        /// 只要数量还没涨上去就再起一个协程，叠起来会超过配置的份数。</summary>
        private static readonly HashSet<string> _whilePending = new HashSet<string>();

        private static IEnumerator AddSpecialTracked(string wk, CombatActionController ctl, string key, int copies, bool exact)
        {
            try { yield return AddSpecial(ctl, key, copies, exact); }
            finally { _whilePending.Remove(wk); }
        }

        private static IEnumerator AddSupportTracked(string wk, CombatActionController ctl, string key)
        {
            try { yield return AddSupport(ctl, key); }
            finally { _whilePending.Remove(wk); }
        }

        /// <summary>进入 / 离开竞技场时清空一次性词条与持续计时状态。</summary>
        public static void ResetOnceSpecials()
        {
            ResetCustomRuntime();
            _onceUsed.Clear();
            _onceArmed.Clear();
            _onceSeen.Clear();
            _holdSince.Clear();
            _whileHold.Clear();
            _whilePurging.Clear();
            _whilePending.Clear();
        }

        /// <summary>每场战斗开始：清空本场的监控 / 计时状态，但保留「已触发」记录。</summary>
        public static void BeginOnceBattle()
        {
            ResetCustomRuntime();
            _onceArmed.Clear();
            _onceSeen.Clear();
            _holdSince.Clear();
            _whileHold.Clear();
            _whilePurging.Clear();
            _whilePending.Clear();
        }

        public struct TriggerSpec
        {
            public bool immediate;   // 开战立即生效
            public bool once;        // 整局（竞技场会话）只生效一次
            public int every;        // >0：每隔 N 回合生效一次（第 N、2N、3N… 回合）
            public bool hold;        // 4.23.65：持续——条件满足才挂着，不满足自动移除
            public string expr;      // 条件表达式（可空）
        }

        /// <summary>
        /// 解析词条 / 助战的生效条件：
        ///   "" / "0"        → 开战立即生效
        ///   "once"          → 开战立即挂上，整局只生效一次（触发后不再补）
        ///   "once+hp&lt;50"   → 满足条件时挂上，整局只生效一次
        ///   "every3"        → 每隔 3 回合生效一次（第 3、6、9… 回合；已在身上则跳过）
        ///   "every3+hp&lt;50" → 每隔 3 回合检查一次，且满足血量条件时才补上
        ///   其它            → 条件触发（原样交给 ConditionMet）
        /// </summary>
        public static TriggerSpec ParseTrigger(string raw)
        {
            var spec = new TriggerSpec { immediate = false, once = false, every = 0, hold = false, expr = "" };
            string v = (raw ?? "").Trim();
            if (v.Length == 0 || v == "0")
            {
                spec.immediate = true;
                return spec;
            }
            string holdExpr;
            if (TryParseHold(v, out holdExpr))
            {
                if (holdExpr.Length == 0)
                {
                    spec.immediate = true;
                    return spec;
                }
                spec.hold = true;
                spec.expr = holdExpr;
                return spec;
            }
            string low = v.ToLowerInvariant();
            if (low == "once" || low == "只生效一次" || low == "一次性")
            {
                spec.immediate = true;
                spec.once = true;
                return spec;
            }
            if (low.StartsWith("once+") || low.StartsWith("once:"))
            {
                spec.once = true;
                v = v.Substring(5).Trim();
                low = v.ToLowerInvariant();
                if (v.Length == 0)
                {
                    spec.immediate = true;
                    return spec;
                }
            }
            int every;
            string rest;
            if (TryParseEvery(low, out every, out rest))
            {
                spec.every = every;
                spec.expr = rest;
                return spec;
            }
            spec.expr = v;
            return spec;
        }

        /// <summary>
        /// 识别「每隔 N 回合」：every3 / every 3 / 每3回合 / 每隔3回合 / 每隔3回合生效一次，
        /// 后面可接 +条件（every3+hp&lt;50）。不是这种写法就返回 false，交给普通条件解析。
        /// </summary>
        private static bool TryParseEvery(string low, out int every, out string rest)
        {
            every = 0;
            rest = "";
            string s = (low ?? "").Replace(" ", "").Replace("　", "");
            if (s.Length < 2) return false;
            int start = -1;
            if (s.StartsWith("every")) start = 5;
            else if (s.StartsWith("每隔")) start = 2;
            else if (s.StartsWith("每")) start = 1;
            if (start < 0) return false;
            int j = start;
            while (j < s.Length && s[j] >= '0' && s[j] <= '9') j++;
            if (j == start) return false;   // 「每回合」不是周期写法
            int n;
            if (!int.TryParse(s.Substring(start, j - start), out n)) return false;
            if (n < 1) return false;
            if (n > 99) n = 99;
            string tail = s.Substring(j);
            int plus = tail.IndexOfAny(new[] { '+', '#', ';' });
            if (plus >= 0)
            {
                rest = tail.Substring(plus + 1).Trim();
                every = n;
                return true;
            }
            // 只允许「回合 / 回合生效 / 回合一次 / 回合生效一次」这类尾巴
            if (tail.Length == 0 || tail == "回合" || tail == "回合生效" || tail == "回合一次"
                || tail == "回合生效一次" || tail == "回合生效1次")
            {
                every = n;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 4.23.65：识别「持续」前缀——while: / while+ / keep: / 持续:，后面跟条件（如 while+hp&lt;30）。
        /// 条件满足时效果挂在身上，不满足时自动移除。
        /// </summary>
        private static bool TryParseHold(string raw, out string expr)
        {
            expr = "";
            string s = (raw ?? "").Trim();
            if (s.Length == 0) return false;
            string low = s.ToLowerInvariant();
            int cut = -1;
            if (low.StartsWith("while:") || low.StartsWith("while+")) cut = 6;
            else if (low.StartsWith("while")) cut = 5;
            else if (low.StartsWith("keep:") || low.StartsWith("keep+")) cut = 5;
            else if (low.StartsWith("keep")) cut = 4;
            else if (s.StartsWith("持续:") || s.StartsWith("持续：") || s.StartsWith("持续+")) cut = 3;
            else if (s.StartsWith("持续") && s.Length > 2 && !char.IsDigit(s[2])) cut = 2;
            if (cut < 0) return false;
            string rest = s.Substring(cut).Trim();
            while (rest.StartsWith("+") || rest.StartsWith(":") || rest.StartsWith("：")) rest = rest.Substring(1).Trim();
            expr = rest;
            return true;
        }

        /// <summary>4.23.65：把某个 key 及其「key_N」变体全部从目标身上移除（持续条件不满足时用）。</summary>
        private static void RemoveEffectCopies(CombatActionController ctl, string key)
        {
            if (ctl == null || string.IsNullOrEmpty(key)) return;
            try
            {
                var keys = new List<string>(ctl.GetEffectKeyList());
                for (int i = 0; i < keys.Count; i++)
                {
                    string ak = keys[i];
                    if (ak == key || ak.StartsWith(key + "_"))
                        RunCoroutine(ctl.InstantlyRemoveEffectByKey(ak, notify: false));
                }
            }
            catch { }
        }

        /// <summary>识别「获得后 N 回合失效」：after3 / hold3 / 3回合后 / 持续3回合 / 获得后3回合。</summary>
        public static bool ParseAfter(string raw, out int rounds)
        {
            rounds = 0;
            string s = (raw ?? "").Trim().ToLowerInvariant().Replace(" ", "").Replace("　", "").Replace("％", "");
            if (s.Length < 2) return false;
            string num = null;
            if (s.StartsWith("after")) num = s.Substring(5);
            else if (s.StartsWith("hold")) num = s.Substring(4);
            else if (s.StartsWith("持续")) num = s.Substring(2);
            else if (s.StartsWith("获得后")) num = s.Substring(3);
            else if (s.StartsWith("获得")) num = s.Substring(2);
            if (num != null)
            {
                int k = 0;
                while (k < num.Length && num[k] >= '0' && num[k] <= '9') k++;
                if (k == 0) return false;
                if (!int.TryParse(num.Substring(0, k), out rounds)) return false;
                if (rounds < 1) return false;
                if (rounds > 99) rounds = 99;
                return true;
            }
            // 「3回合后」「3回合后失效」
            int d = 0;
            while (d < s.Length && s[d] >= '0' && s[d] <= '9') d++;
            if (d == 0) return false;
            string tail = s.Substring(d);
            if (tail != "回合" && tail != "回合后" && tail != "回合后失效") return false;
            if (!int.TryParse(s.Substring(0, d), out rounds)) return false;
            if (rounds < 1) return false;
            if (rounds > 99) rounds = 99;
            return true;
        }

        /// <summary>词条 / 助战列表里显示的生效条件文字。</summary>
        public static string CondText(string raw)
        {
            var spec = ParseTrigger(raw);
            string expr = (spec.expr ?? "").Trim();
            if (spec.hold) return expr.Length > 0 ? "持续·" + expr : "持续";
            if (spec.every > 0)
            {
                string t = "每" + spec.every + "回合";
                if (spec.once) t = "只一次·" + t;
                if (expr.Length > 0) t += "·" + expr;
                return t;
            }
            if (spec.once) return expr.Length > 0 ? "只一次·" + expr : "只生效一次";
            if (expr.Length == 0) return "立即";
            return expr;
        }

        /// <summary>4.23.63：助战列表里显示的生效条件（每隔 N 回合＝再补一个，会叠加）。</summary>
        public static string SupportCondText(string raw)
        {
            var spec = ParseTrigger(raw);
            string expr = (spec.expr ?? "").Trim();
            if (spec.hold) return expr.Length > 0 ? "持续·" + expr : "持续";
            if (spec.every > 0)
            {
                string t = "每" + spec.every + "回合再+1";
                if (expr.Length > 0) t += "·" + expr;
                return t;
            }
            return CondText(raw);
        }

        /// <summary>词条 / 助战列表里显示的失效条件文字。</summary>
        public static string ExpireText(string raw)
        {
            int n;
            if (ParseAfter(raw, out n)) return "获得后" + n + "回合";
            string v = (raw ?? "").Trim();
            return v.Length == 0 ? "无" : v;
        }

        /// <summary>条件里已有的「每隔 N 回合」数值，没有就用 dflt（给界面输入框回填用）。</summary>
        public static int EveryValue(string raw, int dflt)
        {
            var spec = ParseTrigger(raw);
            return spec.every > 0 ? spec.every : dflt;
        }

        /// <summary>条件里已有的「获得后 N 回合」数值，没有就用 dflt（给界面输入框回填用）。</summary>
        public static int AfterValue(string raw, int dflt)
        {
            int n;
            return ParseAfter(raw, out n) ? n : dflt;
        }

        // 游戏进入新回合时，上一回合的 end 步骤仍要按原回合号判定。
        private static int _endingRound;
        internal static bool RunEndingRound(int previous, int next, System.Action onEnd)
        {
            if (previous <= 0 || next <= previous) return false;
            _endingRound = previous;
            try { onEnd(); }
            finally { _endingRound = 0; }
            return true;
        }

        /// <summary>
        /// 当前回合数：与 round&gt;=N 条件同一计数（_arenaRounds 与游戏回合取大）。
        /// </summary>
        private static int RoundNow()
        {
            if (_endingRound > 0) return _endingRound;
            int gr = CombatManager.Instance != null ? CombatManager.Instance.CurrentRounds : 0;
            return Mathf.Max(_arenaRounds, gr);
        }

        /// <summary>
        /// 一次性词条按「角色身份」记账（不是按左右侧）：锦标赛小队模式下同一个人
        /// 可能在不同场次换到另一侧，也可能左右两侧都有不同角色持有同一个词条。
        /// </summary>
        private static string OnceOwner(FighterBuild build, string side)
        {
            return build != null && !string.IsNullOrEmpty(build.CharId) ? build.CharId : side;
        }
        private static bool OnceUsed(string side, string key)
        {
            return _onceUsed.Contains(side + ":" + key);
        }

        /// <summary>
        /// 一次性词条：挂上之后进入监控列表，等它被消耗（从身上消失）才算「生效过」。
        /// 这样「第 1 场没触发 → 第 2 场保留；触发过 → 第 2 场不再补」。
        /// </summary>
        private static IEnumerator AddOnceSpecial(CombatActionController ctl, string key, string side)
        {
            if (ctl == null) yield break;
            string k = side + ":" + key;
            if (_onceUsed.Contains(k)) yield break;
            yield return AddSpecial(ctl, key);
            if (HasEffectBase(ctl, key))
            {
                _onceArmed.Add(k);
                _onceSeen.Add(k);
                Plugin.Log.LogInfo("[special] 一次性词条已挂上，等待触发：" + k);
            }
            else
            {
                Plugin.Log.LogWarning("[special] 一次性词条未挂上（下一场还会尝试）：" + k);
            }
        }

        /// <summary>
        /// 每个 tick 检查：已经挂上过的一次性词条如果从身上消失，视为「已触发/消耗」，
        /// 记录到 _onceUsed，后续连战不再补。
        /// </summary>
        private static void CheckOnceTriggered(CombatActionController ctl, FighterBuild build, string side)
        {
            if (ctl == null || _onceArmed.Count == 0) return;
            List<string> gone = null;
            string prefix = side + ":";
            foreach (var k in _onceArmed)
            {
                if (k == null || !k.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string key = k.Substring(prefix.Length);
                // 4.23.94：勾了「对对方」的一次性词条挂在对手身上，探测也要看对手那一边，
                // 否则自己身上本来就没有 → 立刻误判「已触发消耗」，下一场再也不会补。
                var probe = ctl;
                if (build != null && build.SpecialFoe != null && build.SpecialFoe.Contains(key))
                {
                    var m = CombatManager.Instance;
                    if (m != null) probe = ReferenceEquals(build, LeftBuild) ? m.EnemyAction : m.PlayerAction;
                }
                if (probe == null) continue;
                bool present;
                try { present = HasEffectBase(probe, key); }
                catch { present = false; }
                if (present) { _onceSeen.Add(k); continue; }
                if (!_onceSeen.Contains(k)) continue;   // 还没观察到挂上过，先不判
                if (gone == null) gone = new List<string>();
                gone.Add(k);
            }
            if (gone == null) return;
            for (int i = 0; i < gone.Count; i++)
            {
                string k = gone[i];
                _onceArmed.Remove(k);
                _onceSeen.Remove(k);
                _onceUsed.Add(k);
                Plugin.Log.LogInfo("[special] 一次性词条已触发并消耗：" + k);
            }
        }

        /// <summary>
        /// 「获得后 N 回合失效」：第一次看到效果在身上时记下回合，之后每 tick 检查是否到期。
        /// 到期移除该键及其「键_N」变体；效果自己消失（被消耗 / 被移除）时清掉计时，
        /// 下次重新获得会重新计时。词条与助战共用同一套逻辑。
        /// </summary>
        private static void CheckHoldExpireSide(CombatActionController ctl, Dictionary<string, string> expires,
            string side, bool support, HashSet<string> foeSet = null, Dictionary<string, string> triggers = null)
        {
            if (ctl == null || expires == null || expires.Count == 0) return;
            int gr = RoundNow();
            foreach (var kv in expires)
            {
                if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                if (ArenaData.IsCustomKey(kv.Key) || ArenaData.IsCustomSupport(kv.Key)) continue;
                // 4.23.65：持续生效那条由条件自己接管，别再被「获得后 N 回合」移除。
                string trg;
                if (triggers != null && triggers.TryGetValue(kv.Key, out trg) && ParseTrigger(trg).hold) continue;
                int n;
                if (!ParseAfter(kv.Value, out n)) continue;
                string k = side + ":" + kv.Key;
                // 4.23.60：勾了「对对方」的效果挂在对手身上，计时与移除都要看对手那边。
                var tgt = (foeSet != null && foeSet.Contains(kv.Key)) ? FoeOf(ctl) : ctl;
                bool present;
                try { present = HasEffectBase(tgt, kv.Key); }
                catch { present = false; }
                if (!present)
                {
                    _holdSince.Remove(k);        // 已经不在身上 → 下次获得重新计时
                    continue;
                }
                int since;
                if (!_holdSince.TryGetValue(k, out since))
                {
                    _holdSince[k] = gr;
                    Plugin.Log.LogInfo("[arena] " + (support ? "support" : "special") + " hold start "
                        + kv.Key + " side=" + side + " round=" + gr + " keep=" + n);
                    continue;
                }
                if (gr - since < n) continue;
                _holdSince.Remove(k);
                Plugin.Log.LogInfo("[arena] " + (support ? "support" : "special") + " hold expire "
                    + kv.Key + " side=" + side + " round=" + gr + " (" + n + " 回合到期)");
                var keys = new List<string>(tgt.GetEffectKeyList());
                for (int i = 0; i < keys.Count; i++)
                {
                    string ak = keys[i];
                    if (ak == kv.Key || ak.StartsWith(kv.Key + "_"))
                        RunCoroutine(tgt.InstantlyRemoveEffectByKey(ak, notify: false));
                }
            }
        }
    }
}
