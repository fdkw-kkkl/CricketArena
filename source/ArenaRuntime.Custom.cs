using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Mortal.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace CricketArena
{
    /// <summary>
    /// 4.29.18：自定义词条的运行时——挂载（baseEffects + when=add 的步骤）与周期 / 受击 / 命中步骤。
    /// 数据来自 ArenaData.CustomSpecials（config 里的 lom.cricketarena_custom_content.json）。
    /// </summary>
    public static partial class ArenaRuntime
    {
        /// <summary>本场已经执行过 when=add 的自定义词条（「侧|key」）。</summary>
        private static readonly HashSet<string> _customAdded = new HashSet<string>();

        /// <summary>4.29.40：本场已经失效的自定义词条 / 助战来源（格式「S?侧|key」）。</summary>
        private static readonly HashSet<string> _customExpired = new HashSet<string>();

        // 4.29.51：技能规则 remove duration>0 的临时压制，到期后允许重新挂上（与永久 _customExpired 分开）。
        // key=「S?侧|key」，value=最后一个仍被压制的回合（含）。
        private static readonly Dictionary<string, int> _customSuppressedUntil = new Dictionary<string, int>();

        /// <summary>4.29.40：「获得后 N 回合失效」的来源首次进入计时的回合。</summary>
        private static readonly Dictionary<string, int> _customHoldSince = new Dictionary<string, int>();

        /// <summary>4.29.40：每个自定义来源实际给出的数值 / 原版效果，失效时按来源整体回退。</summary>
        private class CustomStatGrant
        {
            public bool left;
            public int idx;
            public int delta;
        }

        private class CustomEffectGrant
        {
            public bool left;
            public string key;
        }

        private static readonly Dictionary<string, List<CustomStatGrant>> _customStatGrants = new Dictionary<string, List<CustomStatGrant>>();
        private static readonly Dictionary<string, List<CustomEffectGrant>> _customEffectGrants = new Dictionary<string, List<CustomEffectGrant>>();
        // 4.29.50：第一次由自制 baseEffects 接管某个原版 key 之前，该侧原已存在的份数。
        // 回退时只撤自制新增的部分，不再把角色天赋、武学、装备或其它系统本来的词条一起删掉。
        private static readonly Dictionary<string, int> _customBaseBaseline = new Dictionary<string, int>();
        private static readonly Dictionary<string, string> _customSourceTag = new Dictionary<string, string>();
        // 4.29.45：每个词条栈自己的剩余回合（key = 侧|词条|栈号；只记录 rounds>0 的栈）。
        private static readonly Dictionary<string, int> _customStackRounds = new Dictionary<string, int>();
        // 每层对应的自制显示状态。只用来刷新倒计时 / 精确移除这一层的显示，不参与原版数值。
        private static readonly Dictionary<string, CombatStateEffect> _customDisplays = new Dictionary<string, CombatStateEffect>();
        private static FieldInfo _ctlEffectsField;
        private static FieldInfo _ctlEffectsUiField;

        /// <summary>4.29.32：「每 N 回合」步骤本回合是否已经结算过。
        /// WrapStartRound 与 TickSpecialTriggers 都会调一次 TickCustomSteps，以前同一回合结算两次
        /// （每回合 +50 实际 +100、限时步骤按两倍速到期）。</summary>
        private static int _customStepsRound = -1;
        /// <summary>4.29.21：自制词条 / 自制武学给这一侧数值的临时加成（19 项，顺序同数值页）。
        /// 只活在这一局里：不写 build.Overrides，所以下一局不会把加成当成新的底值继续叠。</summary>
        private static int[] _customStatL;
        private static int[] _customStatR;
        private const int DeltaCount = 27;   // 4.29.27：19 项数值页 + 8 项（血毒 / 神经毒 / 捅人 / 备揍 / 暗器 / 命中 / 骰子 / 攻击骰）

        /// <summary>4.29.27：第 19–26 项的本场底值——开战套数值之前从 CombatStat 抄一份，之后一直加在它上面。</summary>
        private static int[] _extraBaseL;
        private static int[] _extraBaseR;

        /// <summary>4.29.27：有时限的步骤（duration &gt; 0）。kind：0 = 数值，1 = 挂上的原版词条。</summary>
        private class CustomTimer
        {
            public bool left;
            public int kind;
            public int idx;
            public int delta;
            public string key;
            public int rounds;
            public string source;
        }

        private static readonly List<CustomTimer> _customTimers = new List<CustomTimer>();

        /// <summary>4.29.22：这一局场上挂着哪些自制词条（给战斗里的标签用，左 / 右各一份）。</summary>
        public static readonly List<string> CustomTagsL = new List<string>();
        public static readonly List<string> CustomTagsR = new List<string>();

        private static FighterBuild _effectsL, _effectsR;
        private static int[] LeftCustomSkillEffect, RightCustomSkillEffect;

        public static void ResetCustomRuntime()
        {
            _effectsL = _effectsR = null;
            _customAdded.Clear();
            PendingEndGrants.Clear();
            _customExpired.Clear();
            _customSuppressedUntil.Clear();
            _customHoldSince.Clear();
            _customStatGrants.Clear();
            _customEffectGrants.Clear();
            _customBaseBaseline.Clear();
            _customSourceTag.Clear();
            _customStackRounds.Clear();
            _customDisplays.Clear();
            CustomTagsL.Clear();
            CustomTagsR.Clear();
            if (_customStatL != null) Array.Clear(_customStatL, 0, _customStatL.Length);
            if (_customStatR != null) Array.Clear(_customStatR, 0, _customStatR.Length);
            _extraBaseL = null;
            _extraBaseR = null;
            _customTimers.Clear();
            _customStepsRound = -1;
            _customStepLastRound.Clear();
            ResetSkillRulesRuntime();
        }

        /// <summary>4.29.40：自定义来源 id——词条/助战实际挂在谁身上（侧）+ key；助战加 S 前缀。</summary>
        private static string CustomSourceId(CombatActionController owner, string key, bool support)
        {
            return (support ? "S" : "") + SideOf(owner) + "|" + (key ?? "");
        }

        private static string CustomSourceSide(string src)
        {
            if (string.IsNullOrEmpty(src)) return "?";
            int p = src.StartsWith("S", StringComparison.Ordinal) ? 1 : 0;
            return p < src.Length ? src.Substring(p, 1) : "?";
        }

        /// <summary>4.29.40：这个来源是否已经挂上（_customAdded 里有对应标记）。</summary>
        private static bool CustomSourceActive(CombatActionController owner, string key, bool support)
        {
            if (owner == null) return false;
            if (CustomSourceSuppressed(CustomSourceId(owner, key, support))) return false;
            string side = SideOf(owner);
            if (support)
            {
                string prefix = "S" + side + "|" + key + "|";
                foreach (string tag in _customAdded)
                    if (tag.StartsWith(prefix, StringComparison.Ordinal)) return true;
                return false;
            }
            string specialPrefix = side + "|" + key + "|";
            foreach (string tag in _customAdded)
                if (tag.StartsWith(specialPrefix, StringComparison.Ordinal)) return true;
            return false;
        }

        private static bool CustomSourceSuppressed(string src)
        {
            int until;
            if (!_customSuppressedUntil.TryGetValue(src, out until)) return false;
            if (RoundNow() <= until) return true;
            _customSuppressedUntil.Remove(src);
            return false;
        }

        /// <summary>4.29.43：自制助战当前叠了几份（显示效果只挂一条，份数由这里记账）。</summary>
        private static int CustomSupportStacks(CombatActionController owner, string key)
        {
            if (owner == null || string.IsNullOrEmpty(key)) return 0;
            string prefix = "S" + SideOf(owner) + "|" + key + "|";
            int n = 0;
            foreach (string tag in _customAdded)
                if (tag.StartsWith(prefix, StringComparison.Ordinal)) n++;
            return n;
        }

        private static int[] EnsureCustomStats(bool left)
        {
            if (left)
            {
                if (_customStatL == null) _customStatL = new int[DeltaCount];
                return _customStatL;
            }
            if (_customStatR == null) _customStatR = new int[DeltaCount];
            return _customStatR;
        }

        /// <summary>4.29.27：第一次把数值套到场上之前，先把 8 项的原值抄下来当底值（只抄一次）。</summary>
        public static void CaptureExtraBase(bool left, CombatStat d)
        {
            if (d == null) return;
            int n = ArenaData.ExtraCount;
            if (left)
            {
                if (_extraBaseL != null) return;
                _extraBaseL = new int[n];
                for (int i = 0; i < n; i++) _extraBaseL[i] = ArenaData.ReadExtraStat(d, i);
            }
            else
            {
                if (_extraBaseR != null) return;
                _extraBaseR = new int[n];
                for (int i = 0; i < n; i++) _extraBaseR[i] = ArenaData.ReadExtraStat(d, i);
            }
        }

        /// <summary>某一项上自定义词条给的加成（27 项下标）。</summary>
        public static int CustomStatBonus(bool left, int idx)
        {
            int[] a = left ? _customStatL : _customStatR;
            return (a != null && idx >= 0 && idx < a.Length) ? a[idx] : 0;
        }

        /// <summary>某一项（数值页键）上自定义词条给的加成。</summary>
        public static int CustomStatBonus(bool left, string ovKey)
        {
            int idx = ArenaData.StepIndex(ovKey);
            return idx < 0 ? 0 : CustomStatBonus(left, idx);
        }

        /// <summary>本场这一侧第 idx 项「自身底值 / 覆盖 + 武学 + 装备」（不含自定义加成）。</summary>
        private static int CustomStatBase(bool left, int idx)
        {
            if (idx < 0) return 0;
            if (idx >= 19)
            {
                // 4.29.27：第 19–26 项不在数值页快照里，底值来自开战时抄下的那一份
                int[] ex = left ? _extraBaseL : _extraBaseR;
                int e = idx - 19;
                return (ex != null && e >= 0 && e < ex.Length) ? ex[e] : 0;
            }
            var b = left ? LeftBuild : RightBuild;
            int[] own = left ? LeftOwnStats : RightOwnStats;
            int total = (own != null && idx >= 0 && idx < own.Length) ? own[idx] : 0;
            string k = ArenaData.DeltaStatKey(idx);
            int ov;
            if (b != null && b.Overrides != null && k != null && b.Overrides.TryGetValue(k, out ov)) total = ov;
            int[] skill = left ? LeftCustomSkillEffect : RightCustomSkillEffect;
            if (skill != null && idx < skill.Length) total += skill[idx];
            return total;
        }

        /// <summary>场上看到的第 idx 项总量（含自定义加成）。</summary>
        public static int CustomStatTotal(bool left, int idx)
        {
            if (idx < 0) return 0;
            int total = CustomStatBase(left, idx);
            int[] bk = left ? LeftBookEffect : RightBookEffect;
            int[] eq = left ? LeftEquipEffect : RightEquipEffect;
            if (bk != null && idx < bk.Length) total += bk[idx];
            if (eq != null && idx < eq.Length) total += eq[idx];
            return total + CustomStatBonus(left, idx);
        }

        /// <summary>改自定义加成的值，然后立刻套到场上。</summary>
        private static void AddCustomStatBonus(bool left, int idx, int delta)
        {
            if (idx < 0 || delta == 0) return;
            var a = EnsureCustomStats(left);
            if (idx >= a.Length) return;
            a[idx] = Mathf.Clamp(a[idx] + delta, -99999, 99999);
            ApplyLiveOverrides(left);
        }

        /// <summary>AddSpecial 里发现 key 是自定义词条时走这里：先挂 baseEffects，再执行 when=add 的步骤。</summary>
        public static IEnumerator AddCustomSpecial(CombatActionController controller, string key, int copies = 1, int[] keepRounds = null)
        {
            if (controller == null) yield break;
            var def = ArenaData.GetCustomSpecial(key);
            if (def == null) { Plugin.Log.LogWarning("[custom] 没有这条自定义词条: " + key); yield break; }
            if (_customExpired.Contains(CustomSourceId(controller, key, false))) yield break;
            if (CustomSourceSuppressed(CustomSourceId(controller, key, false))) yield break;
            string side = SideOf(controller);
            var tags = side == "R" ? CustomTagsR : CustomTagsL;
            string src = CustomSourceId(controller, key, false);
            int limit = Mathf.Clamp(def.copies, 1, Mathf.Max(1, MaxSpecialCopies));
            int want = Mathf.Clamp(copies, 1, limit);
            for (int ci = 0, added = 0; ci < limit && added < want; ci++)
            {
                string tag = side + "|" + key + "|" + ci;
                if (!_customAdded.Add(tag)) continue;
                string tagName = string.IsNullOrEmpty(def.name) ? key : def.name;
                _customSourceTag[tag] = tagName;
                if (!tags.Contains(tagName)) tags.Add(tagName);
                if (def.rounds > 0)
                {
                    int remain = keepRounds != null && added < keepRounds.Length ? keepRounds[added] : def.rounds;
                    _customStackRounds[tag] = Mathf.Max(1, remain);
                }
                if (def.baseEffects != null)
                {
                    var seenBases = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < def.baseEffects.Length; i++)
                    {
                        string k = def.baseEffects[i];
                        if (string.IsNullOrEmpty(k) || k.Trim().StartsWith("@", StringComparison.Ordinal)) continue;
                        // 4.29.50：按该侧「原版基数 + 活跃自制层数」协调，每层都参与但不删原版原有的份数。
                        string use = ResolveCustomBaseKey(k, false);
                        if (string.IsNullOrEmpty(use) || !seenBases.Add(use)) continue;
                        yield return ReconcileCustomBaseEffect(controller, use, false);
                    }
                }
                int roundsLeft;
                _customStackRounds.TryGetValue(tag, out roundsLeft);
                // 只有自己这一层：不能交给引擎的「次數」自动累加——那种状态只会在挨打时减次数。
                yield return AttachCustomStateEffect(controller, key, false, tag, roundsLeft);
                // 选了几份就结算几次「获得时」步骤；失效时按同一个来源 id 一次性回退。
                ApplyCustomSteps(controller, def, "add", tag);
                added++;
            }
        }

        private static int CountActiveCustomSpecials(string side, string key)
        {
            string prefix = side + "|" + key + "|";
            int n = 0;
            foreach (string tag in _customAdded)
                if (tag.StartsWith(prefix, StringComparison.Ordinal)) n++;
            return n;
        }

        /// <summary>4.29.25（P4）：自制助战挂上时走这里——先按 baseEffects 挂原版助战，再执行 when=add 的步骤。</summary>
        public static IEnumerator AddCustomSupport(CombatActionController controller, string key, int copies = 1, int[] keepRounds = null)
        {
            if (controller == null) yield break;
            var def = ArenaData.GetCustomSupport(key);
            if (def == null) { Plugin.Log.LogWarning("[custom] 没有这条自制助战: " + key); yield break; }
            if (_customExpired.Contains(CustomSourceId(controller, key, true))) yield break;
            if (CustomSourceSuppressed(CustomSourceId(controller, key, true))) yield break;
            string side = SideOf(controller);
            var tags = side == "R" ? CustomTagsR : CustomTagsL;
            string tagName = string.IsNullOrEmpty(def.name) ? key : def.name;
            // 4.29.51：助战与词条一样读 copies/rounds，逐份独立记账、独立到期。
            // 以前这里固定找 9 个空位、完全没读定义里的 copies/rounds，界面上填的「两份/持续N回合」对助战无效。
            string prefix = "S" + side + "|" + key + "|";
            int limit = Mathf.Clamp(def.copies, 1, Mathf.Max(1, MaxSpecialCopies));
            int want = Mathf.Clamp(copies, 1, limit);
            bool displayNeeded = !HasActiveCustomSupportStack(prefix);
            int totalAdded = 0;
            for (int ci = 0, added = 0; ci < limit && added < want; ci++)
            {
                if (_customAdded.Contains(prefix + ci)) continue;
                string tag = prefix + ci;
                // 助战的显示只保留一条；第一份仍在场时继续叠层只执行获得时步骤，不重复挂图标。
                _customAdded.Add(tag);
                if (def.rounds > 0)
                {
                    int remain = keepRounds != null && added < keepRounds.Length ? keepRounds[added] : def.rounds;
                    _customStackRounds[tag] = Mathf.Max(1, remain);
                }
                _customSourceTag[tag] = tagName;
                if (!tags.Contains(tagName)) tags.Add(tagName);
                if (def.baseEffects != null)
                {
                    var seenBases = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < def.baseEffects.Length; i++)
                    {
                        string k = def.baseEffects[i];
                        if (string.IsNullOrEmpty(k) || k.Trim().StartsWith("@", StringComparison.Ordinal)) continue;
                        string use = ResolveCustomBaseKey(k, true);
                        if (string.IsNullOrEmpty(use) || !seenBases.Add(use)) continue;
                        yield return ReconcileCustomBaseEffect(controller, use, true);
                    }
                }
                if (displayNeeded)
                {
                    yield return AttachCustomStateEffect(controller, key, true);
                    displayNeeded = false;
                }
                ApplyCustomSteps(controller, def, "add", tag);
                added++;
                totalAdded++;
            }
            if (totalAdded == 0) yield break;
            string src = CustomSourceId(controller, key, true);
            _customSourceTag[src] = tagName;
        }

        private static bool HasActiveCustomSupportStack(string prefix)
        {
            foreach (string tag in _customAdded)
                if (tag.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        private static readonly Dictionary<string, FieldInfo> _stateEffectFields = new Dictionary<string, FieldInfo>();

        private static void SetStateEffectField(CombatStateEffectScriptable data, string name, object value)
        {
            FieldInfo f;
            if (!_stateEffectFields.TryGetValue(name, out f))
            {
                f = typeof(CombatStateEffectScriptable).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                _stateEffectFields[name] = f;
            }
            if (f == null) throw new MissingFieldException(typeof(CombatStateEffectScriptable).FullName, name);
            f.SetValue(data, value);
        }

        /// <summary>
        /// 4.29.41：给自制独立技能挂上一条只用于显示的原版状态效果。
        /// 这样人物旁的状态条（词条）或头像图标（助战）、悬停说明都走原版 UI 与排版。
        /// </summary>
        private static IEnumerator DisplayCommandSkills(CombatManager manager)
        {
            foreach (bool left in new[] { true, false })
            {
                var owner = left ? manager.PlayerAction : manager.EnemyAction;
                var build = left ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild);
                foreach (var pair in ArenaData.ActiveCustomSkills(build))
                {
                    var skill = pair.Key;
                    string key = ArenaData.CustomSkillKey(skill.id);
                    if (ArenaData.GetTalent(key)?.Data == null)
                        yield return AttachCustomStateEffect(owner, key, false);
                }
            }
        }

        private static IEnumerator AttachCustomStateEffect(CombatActionController controller, string key, bool support,
            string stackTag = null, int rounds = 0)
        {
            if (controller == null) yield break;
            var skill = ArenaData.IsCustomSkill(key) ? ArenaData.GetCustomSkill(key) : null;
            var def = support ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
            if (def == null && skill == null) yield break;
            try
            {
                var keys = controller.GetEffectKeyList();
                if ((support || skill != null) && keys != null && keys.Contains(key)) yield break;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 读取状态列表失败 " + key + ": " + e.Message);
            }
            CombatStateEffectScriptable data = null;
            try
            {
                data = ScriptableObject.CreateInstance<CombatStateEffectScriptable>();
                data.name = "CricketCustomEffect_" + key;
                SetStateEffectField(data, "_key", key);
                SetStateEffectField(data, "_stateType", support ? CombatStateType.Support : CombatStateType.Buff);
                SetStateEffectField(data, "_buffType", skill != null || support ? CombatBuffStateType.技能 : CombatBuffStateType.特殊);
                // 4.29.45：倒计时由 MOD 维护。用「常駐」作为纯显示载体，避免引擎在挨打时扣次數，
                // 以及使用次數合并 RemainRounds 后多份状态无法逐层到期的问题。
                SetStateEffectField(data, "_type", CombatStateEffectType.常駐);
                SetStateEffectField(data, "_plural", !support);
                SetStateEffectField(data, "_noRepeat", support);
                SetStateEffectField(data, "_desc", skill?.desc ?? def?.desc ?? "");
                SetStateEffectField(data, "_icon", support ? ArenaData.CustomAvatarSprite(def) : null);
                SetStateEffectField(data, "_rounds", -1);
                SetStateEffectField(data, "_show", true);
                SetStateEffectField(data, "_units", new CombatStateEffectUnitScriptable[0]);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 创建显示效果失败 " + key + ": " + e.Message);
                if (data != null) UnityEngine.Object.Destroy(data);
                yield break;
            }
            CombatStateEffect effect = null;
            try
            {
                effect = data.Init(controller.gameObject);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 初始化显示效果失败 " + key + ": " + e.Message);
            }
            if (effect == null)
            {
                UnityEngine.Object.Destroy(data);
                yield break;
            }
            try
            {
                // 常駐不会触发引擎的倒计时分支；自己把显示倒计时设成该层还剩多少回合。
                // -1 在状态条上表示没有回合点/∞（永久），正数会按原版圆点表现成倒计时。
                effect.RemainRounds = rounds > 0 ? rounds : -1;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 设置状态倒计时失败 " + key + ": " + e.Message);
            }
            yield return controller.AddEffect(effect);
            if (!support && !string.IsNullOrEmpty(stackTag))
            {
                bool added = false;
                try
                {
                    var live = controller.GetEffects(key);
                    added = live != null && live.Contains(effect);
                }
                catch { }
                if (added) _customDisplays[stackTag] = effect;
            }
        }

        /// <summary>每回合开始时调用（ArenaRuntime.TickSpecialTriggers / WrapStartRound 之后）。</summary>
        public static void TickCustomSteps()
        {
            if (!_battlePrepared) return;
            bool hadRound = _customStepsRound >= 0;
            var m = CombatManager.Instance;
            if (m == null) return;
            // 4.29.32：同一回合只结算一次（两处调用点都进得来）
            if (_customStepsRound == _arenaRounds) return;
            _customStepsRound = _arenaRounds;
            if (hadRound) TickCustomTimers();   // 首次进入战斗不应立即扣除一回合
            if (hadRound) TickCustomSpecialStacks();
            // 上一回合结束时发放的词条从新回合开始计时。先让旧层到期，再授予新层。
            while (PendingEndGrants.Count > 0) PendingEndGrants.Dequeue()();
            RunCustomSide(m.PlayerAction, LeftBuild, "round");
            RunCustomSide(m.EnemyAction, RightBuild, "round");
            RunSkillRules(m.PlayerAction, LeftBuild, "round");
            RunSkillRules(m.EnemyAction, RightBuild, "round");
        }

        /// <summary>
        /// 4.29.45：每份自制词条各自倒计时。到期只撤掉这一份的授予，其余栈不动
        /// （不再整源 Teardown 后重挂，那会重复触发获得时步骤、抹掉其它层的限时授予）。
        /// </summary>
        private static void TickCustomSpecialStacks()
        {
            if (_customStackRounds.Count == 0) return;
            var m = CombatManager.Instance;
            if (m == null) return;
            var toExpire = new List<string>();
            var sources = new HashSet<string>(StringComparer.Ordinal);
            var keys = new List<string>(_customStackRounds.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string tag = keys[i];
                if (!_customAdded.Contains(tag))
                {
                    _customStackRounds.Remove(tag);
                    continue;
                }
                int left = Mathf.Max(0, _customStackRounds[tag] - 1);
                if (left > 0)
                {
                    _customStackRounds[tag] = left;
                    UpdateCustomStackDisplay(tag, left);
                    continue;
                }
                toExpire.Add(tag);
            }
            for (int i = 0; i < toExpire.Count; i++)
            {
                string tag = toExpire[i];
                if (!_customAdded.Contains(tag)) continue;
                int q = tag.IndexOf('|');
                int p = tag.LastIndexOf('|');
                if (q <= 0 || p <= q) continue;
                string side = tag.Substring(0, q);
                string key = tag.Substring(q + 1, p - q - 1);
                string src = side + "|" + key;
                sources.Add(src);
                ExpireCustomStackTag(tag, false);
            }
            foreach (string src in sources)
            {
                int q = src.IndexOf('|');
                if (q <= 0) continue;
                bool support = src[0] == 'S';
                string side = support ? src.Substring(1, q - 1) : src.Substring(0, q);
                string key = src.Substring(q + 1);
                var ctl = side == "L" ? m.PlayerAction : (side == "R" ? m.EnemyAction : null);
                var def = support ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
                if (ctl == null || def == null) continue;
                int remain = support ? CustomSupportStacks(ctl, key) : CountActiveCustomSpecials(side, key);
                RunCoroutine(ResyncCustomBaseEffects(ctl, key, def, remain, support));
                Plugin.Log.LogInfo("[custom] 回合到期 " + key + " side=" + side + "，剩余 " + remain + " 层");
            }
        }

        private static void UpdateCustomStackDisplay(string tag, int left)
        {
            CombatStateEffect effect;
            if (!_customDisplays.TryGetValue(tag, out effect) || effect == null) return;
            try
            {
                effect.RemainRounds = Mathf.Max(1, left);
                if (effect.UI != null) effect.UI.UpdateEffect();
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 刷新层倒计时失败 " + tag + ": " + e.Message);
            }
        }

        /// <summary>
        /// 4.29.46：只结束一层：回退这一层的数值 / 效果授予，摘掉这一层的显示，不动同源其它层。
        /// 同时支持自制词条（L|@key|i）和自制助战（SL|@sup:key|i）。resyncBase=false 时由调用者
        /// 在同一批层全部摘掉后只同步一次基础效果，避免多条协程交叉删改。
        /// </summary>
        private static void ExpireCustomStackTag(string tag, bool resyncBase = true)
        {
            var m = CombatManager.Instance;
            if (m == null || !_customAdded.Remove(tag)) return;
            ClearStepCooldowns(tag);
            bool support = tag.StartsWith("S", StringComparison.Ordinal);
            int sideStart = support ? 1 : 0;
            int q = tag.IndexOf('|', sideStart);
            int p = tag.LastIndexOf('|');
            if (q <= sideStart || p <= q) return;
            string side = tag.Substring(sideStart, q - sideStart);
            string key = tag.Substring(q + 1, p - q - 1);
            var ctl = side == "L" ? m.PlayerAction : (side == "R" ? m.EnemyAction : null);
            _customStackRounds.Remove(tag);

            List<CustomStatGrant> stats;
            if (_customStatGrants.TryGetValue(tag, out stats))
            {
                _customStatGrants.Remove(tag);
                for (int i = 0; i < stats.Count; i++)
                    AddCustomStatBonus(stats[i].left, stats[i].idx, -stats[i].delta);
            }
            List<CustomEffectGrant> effects;
            if (_customEffectGrants.TryGetValue(tag, out effects))
            {
                _customEffectGrants.Remove(tag);
                for (int i = 0; i < effects.Count; i++)
                {
                    var grant = effects[i];
                    var gc = m != null ? (grant.left ? m.PlayerAction : m.EnemyAction) : null;
                    if (gc == null) continue;
                    if (ArenaData.IsCustomSupport(grant.key))
                    {
                        // 只撤这一层授予的一份，不再把同一来源的其它层一起拆掉。
                        ExpireOneCustomStack(gc, grant.key, true);
                    }
                    else if (ArenaData.IsCustomKey(grant.key))
                    {
                        ExpireOneCustomStack(gc, grant.key, false);
                    }
                    else RunCoroutine(RemoveEffectCopySeq(gc, grant.key));
                }
            }
            for (int i = _customTimers.Count - 1; i >= 0; i--)
                if (_customTimers[i].source == tag) _customTimers.RemoveAt(i);

            CombatStateEffect display;
            if (_customDisplays.TryGetValue(tag, out display))
            {
                _customDisplays.Remove(tag);
                if (ctl != null && display != null) RunCoroutine(RemoveExactCustomEffect(ctl, display));
            }
            int remain = support ? CustomSupportStacks(ctl, key) : CountActiveCustomSpecials(side, key);
            if (support && ctl != null && remain == 0)
            {
                // 助战只显示一条（栈 0 的显示由原版 noRepeat 兜底）；最后一份撤走时才摘掉它。
                RunCoroutine(RemoveEffectCopySeq(ctl, key));
            }
            string tagName;
            if (_customSourceTag.TryGetValue(tag, out tagName))
            {
                _customSourceTag.Remove(tag);
                string src = CustomSourceId(ctl, key, true);
                if (support && remain == 0) _customSourceTag.Remove(src);
                bool stillUsed = false;
                foreach (var kv in _customSourceTag)
                {
                    if (kv.Value == tagName && CustomSourceSide(kv.Key) == side) { stillUsed = true; break; }
                }
                if (!stillUsed)
                {
                    var tags = side == "R" ? CustomTagsR : CustomTagsL;
                    tags.Remove(tagName);
                }
            }
            if (remain == 0)
                _customHoldSince.Remove(CustomSourceId(ctl, key, support));

            if (resyncBase && ctl != null)
            {
                var def = support ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
                if (def != null) RunCoroutine(ResyncCustomBaseEffects(ctl, key, def, remain, support));
            }
            Plugin.Log.LogInfo("[custom] 层到期 " + key + " side=" + side + " support=" + support + "，剩余 " + remain + " 层");
        }

        /// <summary>4.29.46：摘掉一份限时附上的自制词条 / 助战。</summary>
        private static void ExpireOneCustomStack(CombatActionController ctl, string key, bool support)
        {
            if (ctl == null || string.IsNullOrEmpty(key)) return;
            string side = SideOf(ctl);
            string prefix = (support ? "S" : "") + side + "|" + key + "|";
            string pick = null;
            int best = -1;
            foreach (string tag in _customAdded)
            {
                if (!tag.StartsWith(prefix, StringComparison.Ordinal)) continue;
                int cut = tag.LastIndexOf('|');
                int idx;
                if (cut < 0 || !int.TryParse(tag.Substring(cut + 1), out idx)) continue;
                if (idx > best) { best = idx; pick = tag; }
            }
            if (pick != null) ExpireCustomStackTag(pick);
        }

        /// <summary>4.29.46：移除一份同名原版效果。限时步骤只该撤自己那一份，不能删光所有来源的副本。</summary>
        private static IEnumerator RemoveEffectCopySeq(CombatActionController ctl, string key)
        {
            if (ctl == null || string.IsNullOrEmpty(key)) yield break;
            string found = null;
            try
            {
                var keys = ctl.GetEffectKeyList();
                if (keys != null)
                {
                    for (int i = 0; i < keys.Count; i++)
                    {
                        string ak = keys[i];
                        if (ak == key || ak.StartsWith(key + "_", StringComparison.Ordinal)) { found = ak; break; }
                    }
                }
            }
            catch { yield break; }
            if (found != null) yield return ctl.InstantlyRemoveEffectByKey(found, false);
        }

        /// <summary>4.29.45：逐份移除同名原版效果（引擎的 InstantlyRemoveEffectByKey 一次只摘一份）。</summary>
        private static IEnumerator RemoveEffectCopiesSeq(CombatActionController ctl, string key)
        {
            if (ctl == null || string.IsNullOrEmpty(key)) yield break;
            for (int n = 0; n < 256; n++)
            {
                string found = null;
                try
                {
                    var keys = ctl.GetEffectKeyList();
                    if (keys == null) yield break;
                    for (int i = 0; i < keys.Count; i++)
                    {
                        string ak = keys[i];
                        if (ak == key || ak.StartsWith(key + "_", StringComparison.Ordinal)) { found = ak; break; }
                    }
                }
                catch { yield break; }
                if (found == null) yield break;
                yield return ctl.InstantlyRemoveEffectByKey(found, false);
            }
        }

        /// <summary>仅移除这一层对应的显示状态（含原版 UI 条目），不会误删其它层。</summary>
        private static IEnumerator RemoveExactCustomEffect(CombatActionController owner, CombatStateEffect effect)
        {
            if (owner == null || effect == null) yield break;
            IEnumerator remove = null;
            try { remove = effect.Remove(); }
            catch (Exception e) { Plugin.Log.LogWarning("[custom] 结束层显示失败: " + e.Message); }
            if (remove != null) yield return remove;
            try
            {
                if (_ctlEffectsField == null)
                    _ctlEffectsField = typeof(CombatActionController).GetField("_effects", BindingFlags.Instance | BindingFlags.NonPublic);
                if (_ctlEffectsUiField == null)
                    _ctlEffectsUiField = typeof(CombatActionController).GetField("_effectsUI", BindingFlags.Instance | BindingFlags.NonPublic);
                var list = _ctlEffectsField != null ? _ctlEffectsField.GetValue(owner) as IList : null;
                if (list != null && list.Contains(effect)) list.Remove(effect);
                var uis = _ctlEffectsUiField != null ? _ctlEffectsUiField.GetValue(owner) as IList : null;
                if (uis != null)
                {
                    for (int i = uis.Count - 1; i >= 0; i--)
                    {
                        var ui = uis[i] as CombatStateEffectUI;
                        if (ui == null || !ReferenceEquals(ui.Effect, effect)) continue;
                        GameObject root = null;
                        try { root = ui.Root; } catch { }
                        uis.RemoveAt(i);
                        if (root != null) UnityEngine.Object.Destroy(root);
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 清理层显示对象失败: " + e.Message);
            }
        }

        /// <summary>
        /// 4.29.50：把 baseEffects 的 key 解析成实际挂在身上的精确 key。
        /// 原版词条沿用游戏的效果库回退；原版助战按原 key 直接挂载。
        /// </summary>
        private static string ResolveCustomBaseKey(string raw, bool support)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string key = raw.Trim();
            if (key.StartsWith("@", StringComparison.Ordinal)) return null;
            if (support)
            {
                // 助战 baseEffects 直接走 AddStateEffect。游戏资源已经扫描完成时，
                // 先挡住不存在的 key，避免原版控制器收到坏指令。目录为空则延后，
                // 兼容启动阶段资源尚未完成加载的情况。
                bool nativeCatalogReady = false;
                foreach (var info in ArenaData.Supports)
                    if (info != null && !ArenaData.IsCustomSupport(info.Key)) { nativeCatalogReady = true; break; }
                if (nativeCatalogReady && ArenaData.GetSupport(key) == null)
                {
                    Plugin.Log.LogWarning("[custom] 助战 baseEffects 不存在，已跳过: " + key);
                    return null;
                }
                return key;
            }
            CombatStateEffectScriptable eff;
            return ResolveEffectKey(key, out eff);
        }

        private static bool SplitCustomTag(string tag, out bool support, out string side, out string key)
        {
            support = false;
            side = null;
            key = null;
            if (string.IsNullOrEmpty(tag)) return false;
            support = tag.StartsWith("S", StringComparison.Ordinal);
            int start = support ? 1 : 0;
            int q = tag.IndexOf('|', start);
            int p = tag.LastIndexOf('|');
            if (q <= start || p <= q) return false;
            side = tag.Substring(start, q - start);
            key = tag.Substring(q + 1, p - q - 1);
            return side.Length == 1;
        }

        /// <summary>当前仍实际挂着的自制词条/助战里，同一来源最多有几层声明了这个原版 key。</summary>
        private static int CustomBaseDemand(string side, string use)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string tag in _customAdded)
            {
                bool isSupport;
                string tagSide, key;
                if (!SplitCustomTag(tag, out isSupport, out tagSide, out key) || tagSide != side) continue;
                string src = (isSupport ? "S" : "") + tagSide + "|" + key;
                int n;
                counts.TryGetValue(src, out n);
                counts[src] = n + 1;
            }
            int best = 0;
            foreach (var kv in counts)
            {
                bool isSupport = kv.Key.StartsWith("S", StringComparison.Ordinal);
                int bar = kv.Key.IndexOf('|');
                if (bar < 0) continue;
                string key = kv.Key.Substring(bar + 1);
                var def = isSupport ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
                if (def == null || def.baseEffects == null) continue;
                bool uses = false;
                for (int i = 0; i < def.baseEffects.Length; i++)
                {
                    string raw = def.baseEffects[i];
                    if (string.IsNullOrEmpty(raw) || raw.Trim().StartsWith("@", StringComparison.Ordinal)) continue;
                    if (ResolveCustomBaseKey(raw, isSupport) == use) { uses = true; break; }
                }
                if (uses && kv.Value > best) best = kv.Value;
            }
            return best;
        }

        /// <summary>
        /// 4.29.50：单个原版 baseEffect 的对账。记下首次接管前的基数，目标份数取
        /// max(该侧原版基数, 仍需该效果的自制来源最大层数)。到期或 hold 只回退增量，
        /// 不会因为清 baseEffects 把原本就有的同名原版效果删光。
        /// </summary>
        private static IEnumerator ReconcileCustomBaseEffect(CombatActionController ctl, string use, bool support)
        {
            if (ctl == null || string.IsNullOrEmpty(use)) yield break;
            string side = SideOf(ctl);
            string id = side + "|" + use;
            int baseline;
            if (!_customBaseBaseline.TryGetValue(id, out baseline))
            {
                baseline = CountEffectExact(ctl, use);
                _customBaseBaseline[id] = baseline;
            }
            int demand = CustomBaseDemand(side, use);
            int target = Mathf.Max(baseline, demand);
            int have = CountEffectExact(ctl, use);
            if (have < target)
            {
                if (support)
                {
                    for (int i = have; i < target; i++) yield return AddSupport(ctl, use);
                }
                else yield return AddSpecial(ctl, use, target, true);
            }
            else if (have > target)
            {
                // 只按精确 key 撤自制多挂的份数，不用前缀匹配误伤同名变体。
                for (int i = have; i > target; i--) yield return ctl.InstantlyRemoveEffectByKey(use, false);
            }
        }

        /// <summary>一层到期后，把该词条附带原版效果对账到当前仍活跃的层数（不重跑任何自定义获得时步骤）。</summary>
        private static IEnumerator ResyncCustomBaseEffects(CombatActionController ctl, string key,
            CustomSpecialDef def, int stacks, bool support = false)
        {
            if (ctl == null || def == null || def.baseEffects == null) yield break;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < def.baseEffects.Length; i++)
            {
                string raw = def.baseEffects[i];
                string use = ResolveCustomBaseKey(raw, support);
                if (string.IsNullOrEmpty(use) || !seen.Add(use)) continue;
                yield return ReconcileCustomBaseEffect(ctl, use, support);
            }
        }

        /// <summary>挨打 / 打中对面时调用。</summary>
        public static void RunCustomEvent(CombatActionController ctl, FighterBuild build, string when)
        {
            if (!_battlePrepared || ctl == null) return;
            RunCustomSide(ctl, build, when);
            RunSkillRules(ctl, build, when);
        }

        private static bool CustomSourceDeclaredOnSide(string side, string key, bool support)
        {
            var m = CombatManager.Instance;
            if (m == null) return false;
            bool Targets(CombatActionController actor, FighterBuild b)
            {
                if (actor == null || b == null) return false;
                var list = support ? b.Supports : b.Specials;
                if (list == null || !list.Contains(key) || (!support && b.DisabledSpecials?.Contains(key) == true)) return false;
                var holder = support ? SupportTarget(actor, b, key) : SpecialTarget(actor, b, key);
                return holder != null && SideOf(holder) == side;
            }
            return Targets(m.PlayerAction, _effectsL ?? LeftBuild) || Targets(m.EnemyAction, _effectsR ?? RightBuild);
        }

        /// <summary>
        /// 4.29.51：战斗中由规则/步骤动态授予的自制词条或助战不在开战时的 build.Specials/Supports 里。
        /// 让它们也随实际持有者触发 round/hit/hurt/kill/cast 步骤，而不是只挂在身上当数值图标。
        /// </summary>
        private static void RunDynamicCustomSources(CombatActionController ctl, string when)
        {
            var m = CombatManager.Instance;
            if (m == null || ctl == null || string.IsNullOrEmpty(when)) return;
            string ctlSide = SideOf(ctl);
            var tags = new List<string>(_customAdded);
            for (int i = 0; i < tags.Count; i++)
            {
                string tag = tags[i];
                if (string.IsNullOrEmpty(tag)) continue;
                bool support = tag[0] == 'S';
                int sideStart = support ? 1 : 0;
                int q = tag.IndexOf('|', sideStart);
                int p = tag.LastIndexOf('|');
                if (q <= sideStart || p <= q) continue;
                string side = tag.Substring(sideStart, q - sideStart);
                string key = tag.Substring(q + 1, p - q - 1);
                // 双方各收到一次 round/end，伤害时分别收到 hit/hurt。动态层只由实际持有者处理。
                if (side != ctlSide) continue;
                if (support ? !ArenaData.IsCustomSupport(key) : !ArenaData.IsCustomKey(key)) continue;
                if (CustomSourceDeclaredOnSide(side, key, support)) continue;
                var owner = side == "L" ? m.PlayerAction : m.EnemyAction;
                if (owner == null) continue;
                string holderWhen = when;
                if (holderWhen == null) continue;
                if (_customExpired.Contains(CustomSourceId(owner, key, support))) continue;
                if (!CustomSourceActive(owner, key, support)) continue;
                var def = support ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
                if (def == null || def.steps == null || def.steps.Length == 0) continue;
                if (!_customAdded.Contains(tag)) continue;
                ApplyCustomSteps(owner, def, holderWhen, tag);
            }
        }

        private static void RunCustomSide(CombatActionController ctl, FighterBuild build, string when)
        {
            if (ctl == null) return;
            var m = CombatManager.Instance;
            if (m == null) return;
            build = ctl == m.PlayerAction ? (_effectsL ?? build ?? LeftBuild) : (_effectsR ?? build ?? RightBuild);
            if (build == null) return;
            if (build.Specials != null && build.Specials.Count > 0)
            {
                // 词条列表里重复的 key 只是在描述叠加上限；真正已挂上的层由 _customAdded
                // 逐层枚举。以前这里按列表逐项循环、内部又逐层触发，3 份词条会把
                // 每层步骤执行 3 次（合起来 9 次）。只处理不同 key 一次。
                var seenSpecialKeys = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < build.Specials.Count; i++)
                {
                    string key = build.Specials[i];
                    if (!seenSpecialKeys.Add(key)) continue;
                    if (!ArenaData.IsCustomKey(key)) continue;
                    if (build.DisabledSpecials != null && build.DisabledSpecials.Contains(key)) continue;
                    var def = ArenaData.GetCustomSpecial(key);
                    if (def == null || def.steps == null || def.steps.Length == 0) continue;
                    var owner = SpecialTarget(ctl, build, key);
                    // 4.29.48：步骤的 when 相对效果实际持有者 owner；对对方时 hurt/hit 互换。
                    // kill 指配置者的对面倒下；异侧持有者正是配置者的对面，因此保留 kill。
                    string holderWhen = ConditionCore.RelativeHolderEvent(owner == ctl, when);
                    if (holderWhen == null) continue;
                    if (_customExpired.Contains(CustomSourceId(owner, key, false))) continue;
                    // 4.29.43：只让「已经挂上」的自制词条执行步骤。生效条件（触发表达式、hold）
                    // 统一交给原版挂载/移除循环；以前这里又按 raw 判一次，导致条件不满足时
                    // 回合/受击/命中步骤照样生效，而 every/持续 等写法的语义也与原版不一致。
                    if (!CustomSourceActive(owner, key, false)) continue;
                    // 每一层有自己的授予记录，回合/命中/受击步骤也由每一层分别触发。
                    string prefix = SideOf(owner) + "|" + key + "|";
                    var active = new List<string>();
                    foreach (string tag in _customAdded)
                        if (tag.StartsWith(prefix, StringComparison.Ordinal)) active.Add(tag);
                    for (int si = 0; si < active.Count; si++)
                    {
                        // 前面的层执行时可能通过 trigger/remove 让后面的层提前失效。
                        if (!_customAdded.Contains(active[si])) continue;
                        ApplyCustomSteps(owner, def, holderWhen, active[si]);
                    }
                }
            }
            // 4.29.25（P4）：自制助战与自制词条共用同一套步骤，只是条件表换成 SupportTriggers、
            // 勾了「对对方」时步骤按对手那一边算（与引擎里 SupportTarget 的口径一致）。
            if (build.Supports != null && build.Supports.Count > 0)
            {
                var seenSupportKeys = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < build.Supports.Count; i++)
                {
                    string key = build.Supports[i];
                    if (!seenSupportKeys.Add(key)) continue;
                    if (!ArenaData.IsCustomSupport(key)) continue;
                    var def = ArenaData.GetCustomSupport(key);
                    if (def == null || def.steps == null || def.steps.Length == 0) continue;
                    var owner = SupportTarget(ctl, build, key);
                    string holderWhen = ConditionCore.RelativeHolderEvent(owner == ctl, when);
                    if (holderWhen == null) continue;
                    if (_customExpired.Contains(CustomSourceId(owner, key, true))) continue;
                    if (!CustomSourceActive(owner, key, true)) continue;
                    // 与自制词条相同，每一份实际挂上的助战各记各的授予；前面层触发 remove
                    // 让后面层失效时不能继续执行。
                    string prefix = "S" + SideOf(owner) + "|" + key + "|";
                    var active = new List<string>();
                    foreach (string tag in _customAdded)
                        if (tag.StartsWith(prefix, StringComparison.Ordinal)) active.Add(tag);
                    for (int si = 0; si < active.Count; si++)
                    {
                        if (!_customAdded.Contains(active[si])) continue;
                        ApplyCustomSteps(owner, def, holderWhen, active[si]);
                    }
                }
            }
            // 动态授予的自制来源不在 build 列表中，单独按实际持有者补跑步骤。
            RunDynamicCustomSources(ctl, when);
        }

        private static bool ApplyCustomStep(CombatActionController owner, CombatActionController tgt, string defId, CustomStep st, string source)
        {
            string op = (st.op ?? "stat").Trim().ToLowerInvariant();
            string who = SideOf(tgt);
            switch (op)
            {
                case "stat":
                    {
                        string ovKey = (st.key ?? "").Trim().ToLowerInvariant();
                        int idx = ArenaData.StepIndex(ovKey);
                        if (idx < 0)
                        {
                            Plugin.Log.LogWarning("[custom] " + defId + " 的数值键不认识: " + st.key);
                            return false;
                        }
                        var ctl = tgt;
                        if (ctl.Stat == null || ctl.Stat.Data == null) return false;
                        // 4.29.21：加成记在 MOD 自己的数组里，不再写 build.Overrides（否则下一局会当成底值继续叠）。
                        bool left = IsLeftCtl(ctl);
                        int before = CustomStatTotal(left, idx);
                        int amount = StepAmount(left, idx, st, before);
                        int want = Mathf.Clamp(before + amount, 0, 99999);
                        int diff = want - before;
                        AddCustomStatBonus(left, idx, diff);
                        if (diff != 0)
                        {
                            RecordStatGrant(source, left, idx, diff);
                            if (st.duration > 0) ScheduleStatRevert(left, idx, diff, st.duration, source);
                        }
                        Plugin.Log.LogInfo("[custom] " + defId + " " + who + " " + ovKey + " " + before + " -> " + want);
                        return diff != 0;
                    }
                case "heal":
                case "stamina":
                case "damage":
                    {
                        bool health = op != "stamina";
                        int raw = st.value;
                        if (st.pct != 0)
                        {
                            // 4.29.27：按上限的百分比（原版「恢复气血 30%」这类）
                            var dd = tgt.Stat != null ? tgt.Stat.Data : null;
                            if (dd != null)
                            {
                                // 4.29.43：百分比按战斗中的实际上限（含武学/装备/临时增益）计算。
                                int baseMax = health ? dd.MaxHealth : dd.MaxStamina;
                                try
                                {
                                    var item = tgt.Stat != null ? (health ? tgt.Stat.MaxHealth : tgt.Stat.MaxStamina) : null;
                                    if (item != null) baseMax = item.FinalValue;
                                }
                                catch { }
                                int max = Mathf.Max(1, baseMax);
                                raw = Mathf.RoundToInt(max * Mathf.Clamp(st.pct, -1000, 1000) / 100f);
                            }
                        }
                        int delta = (op == "damage") ? -Mathf.Abs(raw) : raw;
                        if (!DeltaCustomCurrent(tgt, delta, health)) return false;
                        Plugin.Log.LogInfo("[custom] " + defId + " " + who + " " + op + " " + delta);
                        return true;
                    }
                case "effect":
                    {
                        string key = (st.key ?? "").Trim();
                        if (key.Length == 0) return false;
                        return ApplyCustomRuleEffect(tgt, defId, key, st.duration, source);
                    }
                default:
                    Plugin.Log.LogWarning("[custom] " + defId + " 的 op 不认识: " + st.op);
                    return false;
            }
        }

        // 4.29.44：技能规则/步骤的 effect 同时支持原版词条、自制词条「@id」和自制助战「@sup:id」。
        private static readonly Queue<Action> PendingEndGrants = new Queue<Action>();

        private static bool ApplyCustomRuleEffect(CombatActionController tgt, string defId, string key, int duration, string source)
        {
            if (tgt == null || string.IsNullOrEmpty(key)) return false;
            if (_endingRound > 0 && source != null && source.StartsWith("K", StringComparison.Ordinal)
                && (ArenaData.IsCustomKey(key) || ArenaData.IsCustomSupport(key)))
            {
                PendingEndGrants.Enqueue(() => ApplyCustomRuleEffect(tgt, defId, key, duration, source));
                return true;
            }
            bool left = IsLeftCtl(tgt);
            string who = SideOf(tgt);
            if (ArenaData.IsCustomSupport(key))
            {
                if (ArenaData.GetCustomSupport(key) == null)
                {
                    Plugin.Log.LogWarning("[custom] " + defId + " 的自制助战 key 不存在: " + key);
                    return false;
                }
                RunCoroutine(AddSupport(tgt, key));
                RecordEffectGrant(source, left, key);
                if (duration > 0) ScheduleEffectRemove(left, key, duration, source, 3);
                Plugin.Log.LogInfo("[custom] " + defId + " " + who + " effect support " + key);
                return true;
            }
            if (ArenaData.IsCustomKey(key))
            {
                if (ArenaData.GetCustomSpecial(key) == null)
                {
                    Plugin.Log.LogWarning("[custom] " + defId + " 的自制词条 key 不存在: " + key);
                    return false;
                }
                RunCoroutine(AddSpecial(tgt, key));
                RecordEffectGrant(source, left, key);
                if (duration > 0) ScheduleEffectRemove(left, key, duration, source, 2);
                Plugin.Log.LogInfo("[custom] " + defId + " " + who + " effect custom " + key);
                return true;
            }
            CombatStateEffectScriptable eff;
            string use = ResolveEffectKey(key, out eff);
            if (eff == null || string.IsNullOrEmpty(use))
            {
                Plugin.Log.LogWarning("[custom] " + defId + " 的词条 key 不存在: " + key);
                return false;
            }
            RunCoroutine(tgt.AddStateEffect(use, 0));
            RecordEffectGrant(source, left, use);
            if (duration > 0) ScheduleEffectRemove(left, use, duration, source);
            Plugin.Log.LogInfo("[custom] " + defId + " " + who + " effect " + use);
            return true;
        }

        /// <summary>4.29.27：这一步到底加多少——固定值 / 当前值的百分之几 / 按另一个数值键折算。</summary>
        private static int StepAmount(bool left, int idx, CustomStep st, int current)
        {
            if (!string.IsNullOrEmpty(st.from))
            {
                int fi = ArenaData.StepIndex(st.from);
                if (fi >= 0)
                {
                    int src = CustomStatTotal(left, fi);
                    return Mathf.RoundToInt(src * Mathf.Clamp(st.ratio, -1000, 1000) / 100f);
                }
                Plugin.Log.LogWarning("[custom] 缩放用的数值键不认识: " + st.from);
            }
            if (st.pct != 0) return Mathf.RoundToInt(current * Mathf.Clamp(st.pct, -1000, 1000) / 100f);
            return st.value;
        }


        private static void ScheduleStatRevert(bool left, int idx, int delta, int rounds, string source)
        {
            _customTimers.Add(new CustomTimer { left = left, kind = 0, idx = idx, delta = delta, rounds = Mathf.Max(1, rounds), source = source });
        }

        private static void ScheduleEffectRemove(bool left, string key, int rounds, string source, int kind = 1)
        {
            if (string.IsNullOrEmpty(key)) return;
            _customTimers.Add(new CustomTimer { left = left, kind = kind, key = key, rounds = Mathf.Max(1, rounds), source = source });
        }

        /// <summary>每回合结算到期的限时步骤：数值反向回退、挂上的原版词条移除。</summary>
        private static void TickCustomTimers()
        {
            if (_customTimers.Count == 0) return;
            var m = CombatManager.Instance;
            var expired = new List<CustomTimer>();
            for (int i = _customTimers.Count - 1; i >= 0; i--)
            {
                var t = _customTimers[i];
                t.rounds--;
                if (t.rounds > 0) continue;
                expired.Add(t);
            }
            // 4.29.46：先完成全部倒计时，再逐条结算。处理前仍要从原表里找到这一条：
            // 前面的计时器可能到期撤掉一个自制词条/助战，而该来源名下的其它计时器
            // （数值、原版效果、嵌套授予）已被一并注销，不能在本轮再结算一次。
            // 先收集后处理还能让下面新产生的计时器从下一回合开始计时，不会漏项。
            for (int i = 0; i < expired.Count; i++)
            {
                var t = expired[i];
                if (!_customTimers.Contains(t)) continue;
                _customTimers.Remove(t);
                if (t.kind == 0)
                {
                    AddCustomStatBonus(t.left, t.idx, -t.delta);
                    RemoveStatGrant(t.source, t.left, t.idx, t.delta);
                    Plugin.Log.LogInfo("[custom] 限时数值到期，回退第 " + t.idx + " 项 " + (-t.delta));
                }
                else if (m != null)
                {
                    var ctl = t.left ? m.PlayerAction : m.EnemyAction;
                    if (ctl != null)
                    {
                        // 4.29.46：限时附加只撤一份词条/助战，不再整套清除同一来源的永久层和其它份。
                        if (t.kind == 2) ExpireOneCustomStack(ctl, t.key, false);
                        else if (t.kind == 3) ExpireOneCustomStack(ctl, t.key, true);
                        else RunCoroutine(RemoveEffectCopySeq(ctl, t.key));
                        RemoveEffectGrant(t.source, t.left, t.key);
                        Plugin.Log.LogInfo("[custom] 限时效果到期，移除一份 " + t.key);
                    }
                }
            }
        }

        private static void RecordStatGrant(string source, bool left, int idx, int delta)
        {
            if (string.IsNullOrEmpty(source) || delta == 0) return;
            List<CustomStatGrant> list;
            if (!_customStatGrants.TryGetValue(source, out list))
            {
                list = new List<CustomStatGrant>();
                _customStatGrants[source] = list;
            }
            list.Add(new CustomStatGrant { left = left, idx = idx, delta = delta });
        }

        private static void RemoveStatGrant(string source, bool left, int idx, int delta)
        {
            List<CustomStatGrant> list;
            if (string.IsNullOrEmpty(source) || !_customStatGrants.TryGetValue(source, out list)) return;
            for (int i = 0; i < list.Count; i++)
            {
                var g = list[i];
                if (g.left != left || g.idx != idx || g.delta != delta) continue;
                list.RemoveAt(i);
                if (list.Count == 0) _customStatGrants.Remove(source);
                return;
            }
        }

        private static void RecordEffectGrant(string source, bool left, string key)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(key)) return;
            List<CustomEffectGrant> list;
            if (!_customEffectGrants.TryGetValue(source, out list))
            {
                list = new List<CustomEffectGrant>();
                _customEffectGrants[source] = list;
            }
            list.Add(new CustomEffectGrant { left = left, key = key });
        }

        private static void RemoveEffectGrant(string source, bool left, string key)
        {
            List<CustomEffectGrant> list;
            if (string.IsNullOrEmpty(source) || !_customEffectGrants.TryGetValue(source, out list)) return;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e.left != left || e.key != key) continue;
                list.RemoveAt(i);
                if (list.Count == 0) _customEffectGrants.Remove(source);
                return;
            }
        }

        /// <summary>
        /// 4.29.40：自制词条 / 助战的失效条件。返回原版失效循环不再处理自定义 key，
        /// 由这里统一判定：获得后 N 回合、受伤、未受伤或与原版一致的指标条件。
        /// </summary>
        private static void CheckCustomExpires(CombatActionController ctl, FighterBuild build, bool hurt)
        {
            if (!_battlePrepared || ctl == null || build == null) return;
            if (build.Specials != null)
            {
                for (int i = 0; i < build.Specials.Count; i++)
                {
                    string key = build.Specials[i];
                    if (!ArenaData.IsCustomKey(key)) continue;
                    if (SpecialBlocked(build, key)) continue;
                    string raw = null;
                    if (build.SpecialExpires != null) build.SpecialExpires.TryGetValue(key, out raw);
                    var def = ArenaData.GetCustomSpecial(key);
                    if (string.IsNullOrWhiteSpace(raw) && def != null) raw = def.expire;
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    var owner = SpecialTarget(ctl, build, key);
                    TryExpireCustomSource(owner, ctl, key, raw, false, hurt, build);
                }
            }
            if (build.Supports != null)
            {
                for (int i = 0; i < build.Supports.Count; i++)
                {
                    string key = build.Supports[i];
                    if (!ArenaData.IsCustomSupport(key)) continue;
                    string raw = null;
                    if (build.SupportExpires != null) build.SupportExpires.TryGetValue(key, out raw);
                    var def = ArenaData.GetCustomSupport(key);
                    if (string.IsNullOrWhiteSpace(raw) && def != null) raw = def.expire;
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    var owner = SupportTarget(ctl, build, key);
                    TryExpireCustomSource(owner, ctl, key, raw, true, hurt, build);
                }
            }
            // 4.29.51：规则/步骤临时授予的 @词条、@助战可能不在原 build 列表里；
            // 同样执行 def.expire（含 afterN/hold 与指标条件），并按实际持有者判断受伤。
            var combatForDynamic = CombatManager.Instance;
            if (combatForDynamic == null) return;
            var tags = new List<string>(_customAdded);
            for (int i = 0; i < tags.Count; i++)
            {
                string tag = tags[i];
                bool support = tag.Length > 0 && tag[0] == 'S';
                int sideStart = support ? 1 : 0;
                int q = tag.IndexOf('|', sideStart);
                int p = tag.LastIndexOf('|');
                if (q <= sideStart || p <= q) continue;
                string side = tag.Substring(sideStart, q - sideStart);
                string key = tag.Substring(q + 1, p - q - 1);
                if (side != "L" && side != "R") continue;
                if (support ? !ArenaData.IsCustomSupport(key) : !ArenaData.IsCustomKey(key)) continue;
                if (CustomSourceDeclaredOnSide(side, key, support)) continue;
                var holderBuild = side == "L" ? (_effectsL ?? LeftBuild) : (_effectsR ?? RightBuild);
                var owner = side == "L" ? combatForDynamic.PlayerAction : combatForDynamic.EnemyAction;
                if (owner == null || holderBuild == null) continue;
                var def = support ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
                if (def == null || string.IsNullOrWhiteSpace(def.expire)) continue;
                bool holderHurt = owner == ctl ? hurt : (side == "L" ? _hurtRoundL : _hurtRoundR);
                TryExpireCustomSource(owner, owner, key, def.expire, support, holderHurt, holderBuild);
            }
        }

        private static void TryExpireCustomSource(CombatActionController owner, CombatActionController sourceCtl,
            string key, string raw, bool support, bool hurt, FighterBuild build)
        {
            if (owner == null) return;
            string src = CustomSourceId(owner, key, support);
            if (_customExpired.Contains(src)) return;
            if (!CustomSourceActive(owner, key, support)) return;
            var triggers = support ? build.SupportTriggers : build.SpecialTriggers;
            string trg;
            if (triggers != null && triggers.TryGetValue(key, out trg) && ParseTrigger(trg).hold) return;
            string text = (raw ?? "").Trim();
            if (text.Length == 0) return;
            // 4.29.43：词条/助战勾了「对对方」时，效果挂在对手身上；失效条件里的受伤判定
            // 必须看效果所在者（owner），不能沿用配置者（sourceCtl）这一拍的受伤状态。
            bool ownerHurt = owner == sourceCtl
                ? hurt
                : (IsLeftCtl(owner) ? _hurtRoundL : _hurtRoundR);
            bool met;
            try
            {
                int after;
                if (ParseAfter(text, out after))
                {
                    int gr = RoundNow();
                    int since;
                    if (!_customHoldSince.TryGetValue(src, out since))
                    {
                        _customHoldSince[src] = gr;
                        return;
                    }
                    met = gr - since >= after;
                }
                else
                {
                    string low = text.ToLowerInvariant();
                    if (low == "safe" || low == "nohurt" || low == "未受伤")
                        met = !(IsLeftCtl(owner) ? _hurtRoundL : _hurtRoundR);
                    else if (low == "hurt" || low == "damaged" || low == "受伤")
                        met = ownerHurt;
                    else
                        met = ConditionMet(owner, text, ownerHurt, sourceCtl);
                }
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("[custom] 失效条件解析失败 " + key + " 「" + raw + "」: " + e.Message);
                return;
            }
            if (!met) return;
            ExpireCustomSource(owner, key, support);
        }

        /// <summary>只摘掉这一条自制来源自己的显示效果，不误伤 key 前缀相同的其它自制条目。</summary>
        private static void RemoveCustomDisplayEffect(CombatActionController owner, string key)
        {
            if (owner == null || string.IsNullOrEmpty(key)) return;
            try
            {
                // 4.29.45：InstantlyRemoveEffectByKey 每次只摘第一份同名状态。逐次等前一次
                // 完成，避免多条协程在同一帧都拿到第一份、漏删最后一层或删错条目。
                bool found = false;
                var keys = owner.GetEffectKeyList();
                if (keys != null)
                    for (int i = 0; i < keys.Count; i++)
                        if (keys[i] == key) { found = true; break; }
                if (found) RunCoroutine(RemoveEffectCopiesSeq(owner, key));
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 移除显示效果失败 " + key + ": " + e.Message);
            }
        }

        /// <summary>是否还有别的、仍有效的自制来源也声明了同一个原版 baseEffect。</summary>
        private static bool OtherActiveCustomUsesBase(string side, string exceptKey, bool exceptSupport, string baseKey)
        {
            foreach (string tag in _customAdded)
            {
                bool isSupport;
                string key;
                string tagSide;
                if (tag.StartsWith("S", StringComparison.Ordinal))
                {
                    int sep = tag.IndexOf('|', 3);
                    if (tag.Length < 6 || sep < 0) continue;
                    isSupport = true;
                    tagSide = tag.Substring(1, 1);
                    key = tag.Substring(3, sep - 3);
                }
                else
                {
                    int p = tag.LastIndexOf('|');
                    if (p < 0 || tag.Length < 2) continue;
                    isSupport = false;
                    tagSide = tag.Substring(0, 1);
                    key = p > 2 ? tag.Substring(2, p - 2) : "";
                }
                if (tagSide != side) continue;
                if (isSupport == exceptSupport && key == exceptKey) continue;
                string otherSrc = (isSupport ? "S" : "") + tagSide + "|" + key;
                if (_customExpired.Contains(otherSrc) || CustomSourceSuppressed(otherSrc)) continue;
                var other = isSupport ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
                if (other == null || other.baseEffects == null) continue;
                for (int i = 0; i < other.baseEffects.Length; i++)
                {
                    string b = other.baseEffects[i];
                    if (!string.IsNullOrEmpty(b) && b.Trim() == baseKey) return true;
                }
            }
            return false;
        }

        /// <summary>hold 条件暂时不满足：整套暂停生效，但本场条件恢复后仍能重新挂上（不写入 _customExpired）。</summary>
        private static void DeactivateCustomSource(CombatActionController owner, string key, bool support)
        {
            if (owner == null) return;
            string src = CustomSourceId(owner, key, support);
            if (_customExpired.Contains(src)) return;
            if (!TeardownCustomSource(owner, key, support, src)) return;
            Plugin.Log.LogInfo("[custom] hold off（暂停生效，条件恢复后可再次挂上） " + key
                + " side=" + SideOf(owner) + " support=" + support);
        }

        /// <summary>
        /// 4.29.40：整条来源失效——本场不再触发，回退它给出的数值、移除它挂上的原版效果与计时器、摘掉标签。
        /// </summary>
        private static void ExpireCustomSource(CombatActionController owner, string key, bool support)
        {
            if (owner == null) return;
            string src = CustomSourceId(owner, key, support);
            if (!_customExpired.Add(src)) return;
            if (TeardownCustomSource(owner, key, support, src))
            {
                string side = SideOf(owner);
                Plugin.Log.LogInfo("[custom] expire " + key + " side=" + side + " support=" + support);
            }
        }

        /// <summary>
        /// 4.29.51：技能规则 remove 的限时压制。立即拆掉这一来源，但在 N 回合内阻止其重新挂上；
        /// duration=0 才是整场永久 Expire。旧实现把 duration>0 也写了 _customExpired，整场再也回不来。
        /// </summary>
        private static void SuppressCustomSource(CombatActionController owner, string key, bool support, int duration)
        {
            if (owner == null) return;
            if (duration <= 0) { ExpireCustomSource(owner, key, support); return; }
            string src = CustomSourceId(owner, key, support);
            int until = RoundNow() + duration;
            int old;
            if (_customSuppressedUntil.TryGetValue(src, out old) && old > until) until = old;
            _customSuppressedUntil[src] = until;
            TeardownCustomSource(owner, key, support, src);
            Plugin.Log.LogInfo("[custom] suppress " + key + " side=" + SideOf(owner)
                + " support=" + support + " until round " + until);
        }

        /// <summary>
        /// 4.29.43：把一条来源从场上完整拆掉——回退数值、清计时器、移除它挂上的效果、清标签和 _customAdded 标记。
        /// 永久失效（Expire）和 hold 暂停（Deactivate）共用；后者不写 _customExpired，所以能再次触发。
        /// </summary>
        private static bool TeardownCustomSource(CombatActionController owner, string key, bool support, string src)
        {
            if (owner == null || string.IsNullOrEmpty(src)) return false;
            string side = SideOf(owner);
            // 先摘掉「在场」标记：后续同步调用检查到它时，这条来源已经不算生效。
            bool wasActive;
            var activeTags = new List<string>();
            if (support)
            {
                wasActive = false;
                string sprefix = "S" + side + "|" + key + "|";
                foreach (string tag in new List<string>(_customAdded))
                    if (tag.StartsWith(sprefix, StringComparison.Ordinal) && _customAdded.Remove(tag)) { wasActive = true; activeTags.Add(tag); }
            }
            else
            {
                wasActive = false;
                string prefix = side + "|" + key + "|";
                foreach (string tag in new List<string>(_customAdded))
                    if (tag.StartsWith(prefix, StringComparison.Ordinal) && _customAdded.Remove(tag)) { wasActive = true; activeTags.Add(tag); }
            }
            if (!wasActive) return false;
            _customHoldSince.Remove(src);
            for (int i = 0; i < activeTags.Count; i++)
            {
                ClearStepCooldowns(activeTags[i]);
                _customStackRounds.Remove(activeTags[i]);
                _customDisplays.Remove(activeTags[i]);
            }
            var grantSources = new List<string>(activeTags);
            if (!grantSources.Contains(src)) grantSources.Add(src);

            for (int gi = 0; gi < grantSources.Count; gi++)
            {
                string gs = grantSources[gi];
                List<CustomStatGrant> grants;
                if (_customStatGrants.TryGetValue(gs, out grants))
                {
                    _customStatGrants.Remove(gs);
                    for (int i = 0; i < grants.Count; i++)
                        AddCustomStatBonus(grants[i].left, grants[i].idx, -grants[i].delta);
                }
            }
            var m = CombatManager.Instance;
            var pendingGrants = new List<CustomEffectGrant>();
            for (int gi = 0; gi < grantSources.Count; gi++)
            {
                string gs = grantSources[gi];
                List<CustomEffectGrant> effects;
                if (!_customEffectGrants.TryGetValue(gs, out effects)) continue;
                _customEffectGrants.Remove(gs);
                pendingGrants.AddRange(effects);
            }
            for (int i = _customTimers.Count - 1; i >= 0; i--)
                if (_customTimers[i].source == src || activeTags.Contains(_customTimers[i].source)) _customTimers.RemoveAt(i);
            var def = support ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
            // 4.29.50：先逐笔摘掉规则临时授予，再对账 baseEffects；放在同一个协程里，
            // 避免前一笔的移除动画还没完成时，后一笔对账又拿旧份数重复删或漏删。
            if (m != null && (pendingGrants.Count > 0 || (def != null && def.baseEffects != null)))
                RunCoroutine(TeardownCustomEffects(m, pendingGrants, owner, def, support));
            RemoveCustomDisplayEffect(owner, key);
            var tags = IsLeftCtl(owner) ? CustomTagsL : CustomTagsR;
            string tagName = null;
            for (int ti = 0; ti < grantSources.Count; ti++)
            {
                string stored;
                if (_customSourceTag.TryGetValue(grantSources[ti], out stored))
                {
                    if (tagName == null) tagName = stored;
                    _customSourceTag.Remove(grantSources[ti]);
                }
            }
            if (!string.IsNullOrEmpty(tagName))
            {
                bool stillUsed = false;
                foreach (var kv in _customSourceTag)
                {
                    if (kv.Value != tagName) continue;
                    if (CustomSourceSide(kv.Key) != side) continue;
                    if (_customExpired.Contains(kv.Key)) continue;
                    stillUsed = true;
                    break;
                }
                if (!stillUsed) tags.Remove(tagName);
            }
            return true;
        }

        private static IEnumerator TeardownCustomEffects(CombatManager m, List<CustomEffectGrant> grants,
            CombatActionController owner, CustomSpecialDef def, bool support)
        {
            if (m == null) yield break;
            for (int i = 0; i < grants.Count; i++)
            {
                var grant = grants[i];
                var ctl = grant.left ? m.PlayerAction : m.EnemyAction;
                if (ctl == null) continue;
                if (ArenaData.IsCustomSupport(grant.key))
                {
                    ExpireOneCustomStack(ctl, grant.key, true);
                    continue;
                }
                if (ArenaData.IsCustomKey(grant.key))
                {
                    ExpireOneCustomStack(ctl, grant.key, false);
                    continue;
                }
                // 4.29.50：一笔原版效果授予只撤一份，不能把同名原版词条整套清空。
                yield return RemoveEffectCopySeq(ctl, grant.key);
            }
            if (owner == null || def == null || def.baseEffects == null) yield break;
            var seenBases = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < def.baseEffects.Length; i++)
            {
                string k = def.baseEffects[i];
                if (string.IsNullOrEmpty(k) || k.Trim().StartsWith("@", StringComparison.Ordinal)) continue;
                string use = ResolveCustomBaseKey(k, support);
                if (string.IsNullOrEmpty(use) || !seenBases.Add(use)) continue;
                yield return ReconcileCustomBaseEffect(owner, use, support);
            }
        }

        private static bool IsLeftCtl(CombatActionController ctl)
        {
            var m = CombatManager.Instance;
            return m != null && ctl != null && ctl == m.PlayerAction;
        }

        /// <summary>改当前血量 / 气力。血量保底 1（不让自定义伤害直接把这一局打死），气力保底 0。</summary>
        private static bool DeltaCustomCurrent(CombatActionController ctl, int delta, bool health)
        {
            if (ctl == null || ctl.Stat == null || ctl.Stat.Data == null) return false;
            var d = ctl.Stat.Data;
            if (health)
            {
                int max = d.MaxHealth;
                try { if (ctl.Stat.MaxHealth != null) max = ctl.Stat.MaxHealth.FinalValue; } catch { }
                max = Mathf.Max(1, max);
                if (d.CurrentHealth <= 0) return false;
                int v = Mathf.Clamp(d.CurrentHealth + delta, 1, max);
                if (v == d.CurrentHealth) return false;
                d.CurrentHealth = v;
            }
            else
            {
                int max = d.MaxStamina;
                try { if (ctl.Stat.MaxStamina != null) max = ctl.Stat.MaxStamina.FinalValue; } catch { }
                max = Mathf.Max(1, max);
                int v = Mathf.Clamp(d.CurrentStamina + delta, 0, max);
                if (v == d.CurrentStamina) return false;
                d.CurrentStamina = v;
            }
            // 4.29.43：不能在这里 SetStat——它会重建所有 CombatStatItem，把引擎战斗中挂上的
            // 攻防/气血上限等 ModifyList 清空。只刷新气血/气力 HUD（UpdateStat 是引擎自带的协程）。
            RunCoroutine(ctl.UpdateStat());
            return true;
        }
    }
}
