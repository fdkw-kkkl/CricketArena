using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.23.21 战斗中改词条：暂停时把改动写进人物配置并入队，恢复战斗后按「目标份数」对齐场上效果。
    /// 之所以要排队而不是立刻应用：暂停时 Time.timeScale = 0，协程里的 WaitForSeconds 不会推进。
    /// 4.23.22：份数不再按回合无限增长（触发路径只补 1 份），次數型词条（人海战术）按次数折算份数。
    /// 4.23.28：扩展成「战斗中调整」，除了词条还能改助战（排队）与数值（立刻生效）。
    /// </summary>
    public static partial class ArenaRuntime
    {
        /// <summary>排队改动的类型：0 = 词条，1 = 助战。</summary>
        public const int LiveKindSpecial = 0;
        public const int LiveKindSupport = 1;

        private struct LiveEdit
        {
            public bool Left;
            public int Kind;
            public string Key;
        }

        private static readonly List<LiveEdit> _liveEdits = new List<LiveEdit>();
        private static bool _liveApplying;

        public static int LivePendingCount { get { return _liveEdits.Count; } }
        public static bool LiveApplying { get { return _liveApplying; } }

        /// <summary>这个词条在配置里手选了几份（不含角色自带的那一份）。</summary>
        public static int LiveTargetCopies(bool left, string key)
        {
            var b = left ? LeftBuild : RightBuild;
            if (b == null || string.IsNullOrEmpty(key) || b.Specials == null) return 0;
            int n = 0;
            for (int i = 0; i < b.Specials.Count; i++)
                if (b.Specials[i] == key) n++;
            return n;
        }

        /// <summary>场上应该存在的份数：手选份数 + 自带且没被关掉的那一份（与开战瞬间同一套算法）。</summary>
        public static int LiveDesiredCopies(bool left, string key)
        {
            return DesiredCopies(left ? LeftBuild : RightBuild, key);
        }

        /// <summary>
        /// 场上「相当于几份」。次數型词条（人海战术这类）游戏侧只留一条、用次数累加，
        /// 所以要按「剩余次数 / 每次次数」折算，否则选了 3 份也只会显示 1 份、永远补不到位。
        /// </summary>
        /// <summary>4.23.94：这条词条实际挂在谁身上 —— 勾了「对对方」就挂在对手的 ctl 上。
        /// 以前这里固定按 left 取自己的 ctl，战斗中改份数会把效果挂到自己身上、取消时也摘不掉对方身上的。</summary>
        private static CombatActionController LiveOwnerCtl(bool left, string key)
        {
            var m = CombatManager.Instance;
            if (m == null) return null;
            var b = left ? LeftBuild : RightBuild;
            bool onFoe = b != null && b.SpecialFoe != null && !string.IsNullOrEmpty(key) && b.SpecialFoe.Contains(key);
            if (onFoe) return left ? m.EnemyAction : m.PlayerAction;
            return left ? m.PlayerAction : m.EnemyAction;
        }

        public static int LiveEffectCopies(bool left, string key)
        {
            var m = CombatManager.Instance;
            if (m == null) return 0;
            var ctl = LiveOwnerCtl(left, key);
            if (ctl == null) return 0;
            try
            {
                CombatStateEffectScriptable eff;
                string use = ResolveEffectKey(key, out eff);
                int n = CountEffectExact(ctl, use);
                if (n <= 0) return 0;
                if (eff != null && eff.Rounds > 0)
                {
                    var ge = ctl.GetEffect(use);
                    if (ge != null && ge.Type == CombatStateEffectType.次數)
                    {
                        int units = Mathf.RoundToInt((float)ge.RemainRounds / eff.Rounds);
                        if (units > 0) return units;
                    }
                }
                return n;
            }
            catch { return 0; }
        }

        private static void EnqueueLive(bool left, int kind, string key)
        {
            for (int i = _liveEdits.Count - 1; i >= 0; i--)
                if (_liveEdits[i].Left == left && _liveEdits[i].Kind == kind && _liveEdits[i].Key == key)
                    _liveEdits.RemoveAt(i);
            _liveEdits.Add(new LiveEdit { Left = left, Kind = kind, Key = key });
            ConfigStatus = "\u2060战斗中改动已排队：" + _liveEdits.Count + " 项（继续战斗时生效）";
        }

        /// <summary>
        /// 界面改完 build.Specials / DisabledSpecials 之后调用：登记这一条待应用。
        /// 同一侧同一 key 只保留一项（应用时按目标份数整体对齐，天然幂等）。
        /// </summary>
        public static void QueueLiveEdit(bool left, string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            var b = left ? LeftBuild : RightBuild;
            if (b == null) return;
            int target = LiveTargetCopies(left, key);
            if (b.DisabledSpecials == null) b.DisabledSpecials = new List<string>();
            if (target <= 0)
            {
                // 彻底移除：记进 DisabledSpecials，顺带挡掉自带词条与条件触发器的自动补挂
                if (!b.DisabledSpecials.Contains(key)) b.DisabledSpecials.Add(key);
            }
            else b.DisabledSpecials.Remove(key);
            EnqueueLive(left, LiveKindSpecial, key);
        }

        // ===== 4.23.28 助战 =====

        /// <summary>配置里这一方是否选了这条助战。</summary>
        public static bool LiveHasSupport(bool left, string key)
        {
            var b = left ? LeftBuild : RightBuild;
            if (b == null || string.IsNullOrEmpty(key) || b.Supports == null) return false;
            return b.Supports.Contains(key);
        }

        /// <summary>场上挂着的助战份数（助战都是单份，正常只有 0 / 1）。</summary>
        public static int LiveSupportCopies(bool left, string key)
        {
            var m = CombatManager.Instance;
            if (m == null) return 0;
            var ctl = LiveOwnerCtl(left, key);
            if (ctl == null || string.IsNullOrEmpty(key)) return 0;
            try
            {
                CombatStateEffectScriptable eff;
                string use = ResolveEffectKey(key, out eff);
                return CountEffectExact(ctl, use);
            }
            catch { return 0; }
        }

        /// <summary>切换一条助战：已选就取消（场上会摘掉），未选就加上（排队补挂）。</summary>
        public static void QueueLiveSupportEdit(bool left, string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            var b = left ? LeftBuild : RightBuild;
            if (b == null) return;
            if (b.Supports == null) b.Supports = new List<string>();
            if (b.Supports.Contains(key))
            {
                b.Supports.Remove(key);
                ArenaData.PruneConditions(b);
                ConfigStatus = "\u2060已取消助战：" + key;
            }
            else
            {
                if (b.Supports.Count >= Mathf.Max(0, MaxSupports))
                {
                    ConfigStatus = "\u2060助战最多 " + MaxSupports + " 条";
                    return;
                }
                b.Supports.Add(key);
                ConfigStatus = "\u2060已添加助战：" + key;
            }
            EnqueueLive(left, LiveKindSupport, key);
        }

        // ===== 4.23.28 数值 =====

        private static CombatStat LiveStat(bool left)
        {
            var m = CombatManager.Instance;
            if (m == null) return null;
            var ctl = left ? m.PlayerAction : m.EnemyAction;
            return ctl?.Stat?.Data;
        }

        /// <summary>场上这一项数值当前是多少（读实际在用的 CombatStat，不是预览）。</summary>
        public static int LiveStatValue(bool left, string key)
        {
            var d = LiveStat(left);
            if (d == null) return 0;
            switch (key)
            {
                case "hp": return d.MaxHealth;
                case "mp": return d.MaxStamina;
                case "str": return d.Strength;
                case "sta": return d.Stamina;
                case "dex": return d.Dexterity;
                case "talk": return d.Talking;
                case "def": return d.Defence;
                case "sword": return d.Sword;
                case "fist": return d.Fist;
                case "wpn": return d.MartialWeapon;
                case "yinyang": return d.Internal;
                case "pres": return d.PoisonResist;
                case "pares": return d.ParalyzedResist;
                case "karma": return d.Karma;
                case "disp": return d.Disposition;
                case "beh": return d.Behaviour;
                case "training": return d.Training;
                case "mental": return d.Mental;
            }
            return 0;
        }

        /// <summary>4.23.30：本场左右两侧的「自身底值」与「装备增量」（19 项，顺序同 ArenaData.EquipDeltaNames）。</summary>
        public static int[] LeftOwnStats;
        public static int[] RightOwnStats;
        public static int[] LeftEquipEffect;
        public static int[] RightEquipEffect;
        /// <summary>4.23.31：本场武学（秘笈）给的那一份（19 项，顺序同上）。</summary>
        public static int[] LeftBookEffect;
        public static int[] RightBookEffect;
        /// <summary>4.23.37：本场天赋被动给的那一份（ExtCount 项，下标同 ArenaData.ExtPoison 那套）。</summary>
        public static int[] LeftTalentEffect;
        public static int[] RightTalentEffect;

        /// <summary>某一项（数值页键）在这一侧身上的装备增量。</summary>
        public static int LiveEquipEffect(bool left, string ovKey)
        {
            int[] eq = left ? LeftEquipEffect : RightEquipEffect;
            if (eq == null || string.IsNullOrEmpty(ovKey)) return 0;
            int idx = ArenaData.OverrideIndex(ovKey);
            return (idx >= 0 && idx < eq.Length) ? eq[idx] : 0;
        }

        /// <summary>4.23.31：某一项（数值页键）在这一侧身上的武学增量。</summary>
        public static int LiveBookEffect(bool left, string ovKey)
        {
            int[] bk = left ? LeftBookEffect : RightBookEffect;
            if (bk == null || string.IsNullOrEmpty(ovKey)) return 0;
            int idx = ArenaData.OverrideIndex(ovKey);
            return (idx >= 0 && idx < bk.Length) ? bk[idx] : 0;
        }

        /// <summary>4.23.37：某一项（数值页键）在这一侧身上的天赋增量。</summary>
        public static int LiveTalentEffect(bool left, string ovKey)
        {
            int[] tl = left ? LeftTalentEffect : RightTalentEffect;
            if (tl == null || string.IsNullOrEmpty(ovKey)) return 0;
            int idx = ArenaData.OverrideIndex(ovKey);
            return (idx >= 0 && idx < tl.Length) ? tl[idx] : 0;
        }

        public static bool LiveHasOverride(bool left, string ovKey, out int value)
        {
            value = 0;
            var b = left ? LeftBuild : RightBuild;
            if (b == null || b.Overrides == null || string.IsNullOrEmpty(ovKey)) return false;
            return b.Overrides.TryGetValue(ovKey, out value);
        }

        /// <summary>
        /// 改一项数值：写进 build.Overrides（与配置页「数值」同一套覆盖），再立刻套到场上。
        /// value &lt; 0 表示取消覆盖、回到算出来的原值。数值不需要排队，暂停中也能立刻生效。
        /// </summary>
        public static void SetLiveOverride(bool left, string ovKey, int value)
        {
            var b = left ? LeftBuild : RightBuild;
            if (b == null || string.IsNullOrEmpty(ovKey)) return;
            if (b.Overrides == null) b.Overrides = new Dictionary<string, int>();
            // 4.23.31 / 4.23.37：传进来的是「显示总量」，覆盖里存的是「自身数值」，先把武学、装备、天赋那三份减掉。
            if (value < 0) b.Overrides.Remove(ovKey);
            else b.Overrides[ovKey] = Mathf.Clamp(value - LiveBookEffect(left, ovKey) - LiveEquipEffect(left, ovKey) - LiveTalentEffect(left, ovKey) - CustomStatBonus(left, ovKey), 0, 99999);
            ApplyLiveOverrides(left);
        }

        /// <summary>
        /// 4.29.43：SetStat 会重建所有 CombatStatItem，但本 MOD 在战斗中改数值时不能丢掉
        /// 引擎已挂在人物身上的战斗数值加成（ModifyList）。这里先备份每个 CombatStatItem 的
        /// ModifyList，SetStat 后用同样的 key/value 重新挂上（会重新计算 FinalValue）。
        /// </summary>
        private static void SetStatKeepModifiers(CombatActionController ctl, CombatStat d)
        {
            if (ctl == null) return;
            if (ctl.Stat == null || d == null) { ctl.SetStat(d); return; }
            var saved = new List<KeyValuePair<string, List<KeyValuePair<string, int>>>>();
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                foreach (var p in ctl.Stat.GetType().GetProperties(flags))
                {
                    if (!p.CanRead || p.GetIndexParameters().Length != 0) continue;
                    if (!typeof(CombatStatItem).IsAssignableFrom(p.PropertyType)) continue;
                    var item = p.GetValue(ctl.Stat, null) as CombatStatItem;
                    if (item == null || item.ModifyList == null || item.ModifyList.Count == 0) continue;
                    var mods = new List<KeyValuePair<string, int>>();
                    for (int i = 0; i < item.ModifyList.Count; i++)
                    {
                        var mod = item.ModifyList[i];
                        if (mod == null || string.IsNullOrEmpty(mod.Key)) continue;
                        mods.Add(new KeyValuePair<string, int>(mod.Key, mod.Value));
                    }
                    if (mods.Count > 0)
                        saved.Add(new KeyValuePair<string, List<KeyValuePair<string, int>>>(p.Name, mods));
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[live] 备份战斗数值加成失败: " + e.Message); }

            ctl.SetStat(d);

            if (saved.Count == 0) return;
            var restoreFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            for (int i = 0; i < saved.Count; i++)
            {
                try
                {
                    var p = ctl.Stat.GetType().GetProperty(saved[i].Key, restoreFlags);
                    if (p == null) continue;
                    var item = p.GetValue(ctl.Stat, null) as CombatStatItem;
                    if (item == null) continue;
                    var mods = saved[i].Value;
                    for (int j = 0; j < mods.Count; j++) item.AddModify(mods[j].Key, mods[j].Value);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[live] 恢复战斗数值加成失败 " + saved[i].Key + ": " + e.Message); }
            }
        }

        /// <summary>把 build.Overrides 重新套到场上那一份 CombatStat 上，刷新状态条并保留战斗中的数值加成。</summary>
        public static void ApplyLiveOverrides(bool left)
        {
            var m = CombatManager.Instance;
            if (m == null) return;
            var ctl = left ? m.PlayerAction : m.EnemyAction;
            var b = left ? LeftBuild : RightBuild;
            if (ctl == null || b == null || ctl.Stat == null || ctl.Stat.Data == null) return;
            try
            {
                var d = ctl.Stat.Data;
                int[] own = left ? LeftOwnStats : RightOwnStats;
                int[] eq = left ? LeftEquipEffect : RightEquipEffect;
                int[] bk = left ? LeftBookEffect : RightBookEffect;
                int[] skill = left ? LeftCustomSkillEffect : RightCustomSkillEffect;
                if (own == null)
                {
                    // 没有本场快照（理论上不该发生）：退回旧行为，只按覆盖整值写
                    ArenaData.ApplyOverrides(d, b);
                }
                else
                {
                    // 4.23.31：逐项重建 —— 自身数值（没改过就用本场底值）+ 武学 + 装备。
                    // 这样战斗里把总量改回 600 时，武学与装备那两份仍然在。
                    for (int i = 0; i < own.Length; i++)
                    {
                        int total = own[i];
                        string k = ArenaData.DeltaStatKey(i);
                        if (k != null && b.Overrides != null && b.Overrides.TryGetValue(k, out int ov)) total = ov;
                        int add = CustomStatBonus(left, i);
                        if (bk != null && i < bk.Length) add += bk[i];
                        if (eq != null && i < eq.Length) add += eq[i];
                        if (skill != null && i < skill.Length) add += skill[i];
                        ArenaData.WriteDeltaStat(d, i, total + add);
                    }
                    // 4.29.27：第 19–26 项（血毒 / 神经毒 / 捅人 / 备揍 / 暗器 / 命中 / 骰子 / 攻击骰）不在数值页快照里，
                    // 底值在第一次套数值时抄一份，之后各自加自制加成。
                    CaptureExtraBase(left, d);
                    int extraCount = ArenaData.ExtraCount;
                    for (int k = 0; k < extraCount; k++)
                    {
                        int idx = 19 + k;
                        ArenaData.WriteExtraStat(d, k, CustomStatBase(left, idx) + CustomStatBonus(left, idx));
                    }
                }
                SetStatKeepModifiers(ctl, d);
                Plugin.Log.LogInfo("[live] " + (left ? "L" : "R") + " stat applied hp=" + ctl.Stat.Data.MaxHealth
                    + " str=" + ctl.Stat.Data.Strength + " pres=" + ctl.Stat.Data.PoisonResist
                    + " pares=" + ctl.Stat.Data.ParalyzedResist);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[live] stat apply failed: " + e.Message); }
        }

        public static void ClearLiveEdits()
        {
            _liveEdits.Clear();
        }

        /// <summary>恢复时间流之后再调用，否则协程里的等待不会推进。</summary>
        public static void FlushLiveEdits()
        {
            if (_liveEdits.Count == 0 || _liveApplying) return;
            RunCoroutine(ApplyLiveEditsRoutine());
        }

        private static List<string> EffectKeysFor(CombatActionController ctl, string key)
        {
            var keys = new List<string>();
            if (ctl == null || string.IsNullOrEmpty(key)) return keys;
            string use = key;
            try { CombatStateEffectScriptable eff; use = ResolveEffectKey(key, out eff); }
            catch { }
            try
            {
                foreach (var ak in ctl.GetEffectKeyList())
                    if (ak != null && (ak == key || ak == use || ak.StartsWith(key + "_", StringComparison.Ordinal)))
                        keys.Add(ak);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[live] list effects failed: " + e.Message); }
            return keys;
        }

        private static IEnumerator ApplyLiveEditsRoutine()
        {
            _liveApplying = true;
            int changed = 0;
            try
            {
                while (_liveEdits.Count > 0)
                {
                    var e = _liveEdits[0];
                    _liveEdits.RemoveAt(0);
                    var m = CombatManager.Instance;
                    if (m == null) break;
                    // 4.23.94：「对对方」的词条挂在对手身上，应用/摘除都要找那一边的 ctl。
                    var ctl = LiveOwnerCtl(e.Left, e.Key);
                    if (ctl == null) continue;

                    if (e.Kind == LiveKindSupport)
                    {
                        int sw = LiveHasSupport(e.Left, e.Key) ? 1 : 0;
                        int sh = LiveSupportCopies(e.Left, e.Key);
                        for (int guard = 0; sh > sw && guard < 9; guard++)
                        {
                            var keys = EffectKeysFor(ctl, e.Key);
                            if (keys.Count == 0) break;
                            yield return ctl.InstantlyRemoveEffectByKey(keys[keys.Count - 1], false);
                            sh = LiveSupportCopies(e.Left, e.Key);
                            yield return null;
                        }
                        if (sh < sw)
                        {
                            yield return AddSupport(ctl, e.Key);
                            yield return null;
                            sh = LiveSupportCopies(e.Left, e.Key);
                        }
                        changed++;
                        Plugin.Log.LogInfo("[live] " + (e.Left ? "L" : "R") + " support " + e.Key
                            + " want=" + sw + " have=" + sh);
                        yield return null;
                        continue;
                    }

                    int want = LiveDesiredCopies(e.Left, e.Key);
                    int have = LiveEffectCopies(e.Left, e.Key);
                    // 多了就一条条摘（变体也算），少了就一次补到 want 份：
                    // 次數型效果只保留一条，必须一次补足次数，否则永远差一截。
                    for (int guard = 0; have > want && guard < 9; guard++)
                    {
                        var keys = EffectKeysFor(ctl, e.Key);
                        if (keys.Count == 0) break;
                        yield return ctl.InstantlyRemoveEffectByKey(keys[keys.Count - 1], false);
                        have = LiveEffectCopies(e.Left, e.Key);
                        yield return null;
                    }
                    if (have < want)
                    {
                        yield return AddSpecial(ctl, e.Key, want, true);
                        yield return null;
                        have = LiveEffectCopies(e.Left, e.Key);
                    }
                    changed++;
                    Plugin.Log.LogInfo("[live] " + (e.Left ? "L" : "R") + " " + e.Key
                        + " want=" + want + " have=" + have);
                    yield return null;
                }
            }
            finally
            {
                _liveApplying = false;
            }
            if (changed > 0) ConfigStatus = "\u2060战斗中改动已生效：" + changed + " 项";
        }

        /// <summary>触发器（safe / round / each / 条件）在补充前先看这个：被手动移除的词条不许自己回来。</summary>
        public static bool SpecialBlocked(FighterBuild build, string key)
        {
            if (build == null || string.IsNullOrEmpty(key)) return false;
            try { return build.DisabledSpecials != null && build.DisabledSpecials.Contains(key); }
            catch { return false; }
        }
    }
}
