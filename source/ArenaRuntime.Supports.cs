using System;
using System.Collections;
using System.Collections.Generic;
using Mortal.Combat;

namespace CricketArena
{
    public static partial class ArenaRuntime
    {
        /// <summary>本场已经触发过的助战条件（side:key），每场战斗开始时清空。</summary>
        private static readonly HashSet<string> _supportDone = new HashSet<string>();
        /// <summary>4.23.63：每隔 N 回合补一份时，这条助战本场补过几次（side:key）。</summary>
        private static readonly Dictionary<string, int> _supportEveryHits = new Dictionary<string, int>();
        /// <summary>4.29.43：第一次到点补份前的基数（带额外条件的 every 助战开战不会先挂一份）。</summary>
        private static readonly Dictionary<string, int> _supportEveryBase = new Dictionary<string, int>();
        /// <summary>同一条助战最多叠几份，防止每隔 1 回合刷爆。</summary>
        private const int SupportStackCap = 9;

        public static void BeginSupportBattle()
        {
            _supportDone.Clear();
            _supportEveryHits.Clear();
            _supportEveryBase.Clear();
        }

        /// <summary>
        /// 开战应用助战：只处理「立即生效」的；带条件的等 CheckSupportTriggers。
        /// </summary>
        private static IEnumerator ApplySupports(CombatActionController ctl, FighterBuild build, string side)
        {
            if (ctl == null || build?.Supports == null) yield break;
            string owner = OnceOwner(build, side);
            for (int i = 0; i < build.Supports.Count; i++)
            {
                string key = build.Supports[i];
                if (string.IsNullOrEmpty(key)) continue;
                string cond = null;
                if (build.SupportTriggers != null) build.SupportTriggers.TryGetValue(key, out cond);
                var spec = ParseTrigger(cond);
                // 4.23.63：每隔 N 回合的助战，开战先挂一个（带额外条件时由触发点自己补）。
                string extraCond = (spec.expr ?? "").Trim();
                if (!spec.immediate && !(spec.every > 0 && extraCond.Length == 0)) continue;
                // 4.23.60：勾了「对对方」的助战直接挂到对手身上，自己不会获得。
                var tgt = SupportTarget(ctl, build, key);
                if (spec.once && OnceUsed(owner, key)) continue;
                if (spec.once) yield return AddOnceEffect(tgt, key, owner, true);
                else yield return AddSupport(tgt, key);
            }
        }

        /// <summary>每个 tick 检查助战的生效 / 失效条件。</summary>
        private static void CheckSupportTriggers(CombatActionController ctl, FighterBuild build, string side, bool hurt)
        {
            if (ctl == null || build == null) return;
            string owner = OnceOwner(build, side);

            if (build.SupportTriggers != null && build.SupportTriggers.Count > 0)
            {
                foreach (var kv in build.SupportTriggers)
                {
                    if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                    if (!build.Supports.Contains(kv.Key)) continue;
                    var spec = ParseTrigger(kv.Value);
                    if (spec.immediate) continue;                 // 开战已经处理
                    // 4.23.60：勾了「对对方」的助战，条件按对手判定、效果挂到对手身上。
                    var tgt = SupportTarget(ctl, build, kv.Key);
                    // 4.23.65：持续——条件满足才挂着，不满足自动移除。
                    if (spec.hold)
                    {
                        string wk = "s:" + side + ":" + kv.Key;
                        string wcond = (spec.expr ?? "").Trim();
                        bool wmet = wcond.Length == 0 || ConditionMet(tgt, wcond, hurt, ctl);
                        bool on = false;
                        // 4.29.43：自制助战以 _customAdded 为准（显示效果/原版效果只是它的表现）。
                        bool customWhile = ArenaData.IsCustomSupport(kv.Key);
                        if (customWhile) on = CustomSourceActive(tgt, kv.Key, true);
                        else { try { on = HasEffectBase(tgt, kv.Key); } catch { } }
                        if (wmet)
                        {
                            _whilePurging.Remove(wk);
                            // 4.29.32：正在补挂时不再重复起协程
                            if (!on && _whilePending.Add(wk))
                                RunCoroutine(AddSupportTracked(wk, tgt, kv.Key));
                            if (_whileHold.Add(wk))
                                Plugin.Log.LogInfo("[arena] support hold on " + kv.Key + " side=" + side + " cond=" + wcond);
                        }
                        else if (on)
                        {
                            if (!_whilePurging.Contains(wk))
                            {
                                _whilePurging.Add(wk);
                                _whilePending.Remove(wk);   // 4.29.32：条件没了就不再补
                                if (_whileHold.Remove(wk))
                                    Plugin.Log.LogInfo("[arena] support hold off " + kv.Key + " side=" + side);
                                // 4.29.43：自制助战整套失活（回退数值/效果/标签并从 _customAdded 摘除），
                                // 条件再次满足时 AddSupport 能重新挂上并重新执行 when=add。
                                if (customWhile) DeactivateCustomSource(tgt, kv.Key, true);
                                else RemoveEffectCopies(tgt, kv.Key);
                            }
                        }
                        else
                        {
                            _whilePurging.Remove(wk);
                            _whileHold.Remove(wk);
                        }
                        continue;
                    }
                    if (spec.every > 0)
                    {
                        // 4.23.63：每隔 N 回合「再补一个」——同一助战允许叠份（第 3、6、9… 回合各 +1）。
                        int r = RoundNow();
                        if (r <= 0 || r % spec.every != 0) continue;
                        string ekey = "every:" + side + ":" + kv.Key + "@" + r;
                        if (_supportDone.Contains(ekey)) continue;
                        string extra = (spec.expr ?? "").Trim();
                        if (extra.Length > 0 && !ConditionMet(tgt, extra, hurt, ctl)) continue;
                        _supportDone.Add(ekey);
                        if (spec.once && OnceUsed(owner, kv.Key)) continue;
                        // 原版对 NoRepeat 的效果会直接拒绝第二份，叠不上去就记一条，别静默失败。
                        var db = CombatManager.Instance != null ? CombatManager.Instance.EffectDatabase : null;
                        var sc = db != null ? db.GetByKey(kv.Key) : null;
                        if (sc != null && sc.NoRepeat)
                        {
                            Plugin.Log.LogInfo("[arena] support no-repeat " + kv.Key + " side=" + side + " (不可叠加)");
                            continue;
                        }
                        // 4.29.43：自制助战只挂一条显示效果，实际份数看 _customAdded 的叠层标记。
                        int have = ArenaData.IsCustomSupport(kv.Key) ? CustomSupportStacks(tgt, kv.Key) : CountEffectExact(tgt, kv.Key);
                        string hitKey = side + ":" + kv.Key;
                        int hits;
                        if (!_supportEveryHits.TryGetValue(hitKey, out hits))
                        {
                            hits = 0;
                            _supportEveryBase[hitKey] = have;
                        }
                        hits++;
                        _supportEveryHits[hitKey] = hits;
                        int baseHave;
                        _supportEveryBase.TryGetValue(hitKey, out baseHave);
                        // 目标份数 = 首次到点前已有的份数（立即型是开战挂的那一个）+ 每次到点补一个。
                        int want = System.Math.Min(baseHave + hits, SupportStackCap);
                        Plugin.Log.LogInfo("[arena] support every " + spec.every + " rounds " + kv.Key
                            + " side=" + side + " round=" + r + " hits=" + hits
                            + " have=" + have + " want=" + want + (extra.Length > 0 ? " cond=" + extra : ""));
                        for (int c = have; c < want; c++) RunCoroutine(AddSupport(tgt, kv.Key));
                        continue;
                    }
                    string expr = (spec.expr ?? "").Trim();
                    if (expr.Length == 0) continue;
                    if (HasEffectBase(tgt, kv.Key)) continue;      // 已经挂上了
                    string doneKey = side + ":" + kv.Key;
                    if (_supportDone.Contains(doneKey)) continue;
                    if (spec.once && OnceUsed(owner, kv.Key)) continue;
                    bool met;
                    if (expr == "safe" || expr == "nohurt") met = !hurt;
                    else if (expr == "each") met = true;
                    else if (expr == "hurt" || expr == "damaged") met = hurt;
                    else met = ConditionMet(tgt, expr, hurt, ctl);
                    if (!met) continue;
                    _supportDone.Add(doneKey);
                    Plugin.Log.LogInfo("[arena] support trigger " + kv.Key + " side=" + side + " cond=" + expr);
                    if (spec.once) RunCoroutine(AddOnceEffect(tgt, kv.Key, owner, true));
                    else RunCoroutine(AddSupport(tgt, kv.Key));
                }
            }

            if (build.SupportExpires != null && build.SupportExpires.Count > 0)
            {
                foreach (var kv in build.SupportExpires)
                {
                    if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                    if (ArenaData.IsCustomSupport(kv.Key) || ArenaData.IsCustomKey(kv.Key)) continue;
                    // 4.23.65：持续生效那条由条件自己接管，别再被失效串移除。
                    string trgHold;
                    if (build.SupportTriggers != null && build.SupportTriggers.TryGetValue(kv.Key, out trgHold)
                        && ParseTrigger(trgHold).hold) continue;
                    int holdRounds;
                    if (ParseAfter(kv.Value, out holdRounds)) continue;   // 「获得后 N 回合失效」由 CheckHoldExpireSide 统一处理
                    string expr = kv.Value.Trim().ToLowerInvariant();
                    string repeat = expr;
                    if (expr.StartsWith("once+")) repeat = expr.Substring(5);
                    if (repeat.Length == 0) continue;
                    // 4.23.60：失效判定与移除都按效果实际挂在谁身上。
                    var etgt = SupportTarget(ctl, build, kv.Key);
                    if (!ConditionMet(etgt, repeat, hurt, ctl)) continue;
                    bool on = false;
                    try { on = HasEffectBase(etgt, kv.Key); } catch { }
                    if (!on) continue;
                    string doneKey = "exp:" + side + ":" + kv.Key;
                    if (_supportDone.Contains(doneKey)) continue;
                    _supportDone.Add(doneKey);
                    Plugin.Log.LogInfo("[arena] support expire " + kv.Key + " side=" + side + " cond=" + repeat);
                    var keys = new List<string>(etgt.GetEffectKeyList());
                    foreach (var ak in keys)
                        if (ak == kv.Key || ak.StartsWith(kv.Key + "_"))
                            RunCoroutine(etgt.InstantlyRemoveEffectByKey(ak, notify: false));
                }
            }
        }

        /// <summary>
        /// 一次性（once）效果：词条走 AddSpecial，助战走 AddSupport；
        /// 挂上后进入监控，被消耗才记为已用。
        /// </summary>
        private static IEnumerator AddOnceEffect(CombatActionController ctl, string key, string owner, bool support)
        {
            if (ctl == null) yield break;
            string k = owner + ":" + key;
            if (_onceUsed.Contains(k)) yield break;
            if (support) yield return AddSupport(ctl, key);
            else yield return AddSpecial(ctl, key);
            if (HasEffectBase(ctl, key))
            {
                _onceArmed.Add(k);
                _onceSeen.Add(k);
                Plugin.Log.LogInfo("[special] 一次性" + (support ? "助战" : "词条") + "已挂上，等待触发：" + k);
            }
            else
            {
                Plugin.Log.LogWarning("[special] 一次性" + (support ? "助战" : "词条") + "未挂上（下一场还会尝试）：" + k);
            }
        }
    }
}
