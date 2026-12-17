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
        private static readonly Dictionary<string, string> _customSourceTag = new Dictionary<string, string>();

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
            _customExpired.Clear();
            _customHoldSince.Clear();
            _customStatGrants.Clear();
            _customEffectGrants.Clear();
            _customSourceTag.Clear();
            CustomTagsL.Clear();
            CustomTagsR.Clear();
            if (_customStatL != null) Array.Clear(_customStatL, 0, _customStatL.Length);
            if (_customStatR != null) Array.Clear(_customStatR, 0, _customStatR.Length);
            _extraBaseL = null;
            _extraBaseR = null;
            _customTimers.Clear();
            _customStepsRound = -1;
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
            string side = SideOf(owner);
            return _customAdded.Contains(support ? "S" + side + "|" + key : side + "|" + key + "|0");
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
        public static IEnumerator AddCustomSpecial(CombatActionController controller, string key, int copies = 1)
        {
            if (controller == null) yield break;
            var def = ArenaData.GetCustomSpecial(key);
            if (def == null) { Plugin.Log.LogWarning("[custom] 没有这条自定义词条: " + key); yield break; }
            if (_customExpired.Contains(CustomSourceId(controller, key, false))) yield break;
            string side = SideOf(controller);
            var tags = side == "R" ? CustomTagsR : CustomTagsL;
            string tagName = string.IsNullOrEmpty(def.name) ? key : def.name;
            _customSourceTag[CustomSourceId(controller, key, false)] = tagName;
            if (!tags.Contains(tagName)) tags.Add(tagName);
            int want = Mathf.Clamp(copies, 1, ArenaData.SpecialCopyLimit(key));
            for (int ci = 0; ci < want; ci++)
            {
                string tag = side + "|" + key + "|" + ci;
                if (!_customAdded.Add(tag)) continue;
                if (def.baseEffects != null)
                {
                    for (int i = 0; i < def.baseEffects.Length; i++)
                    {
                        string k = def.baseEffects[i];
                        if (string.IsNullOrEmpty(k) || k.Trim().StartsWith("@", StringComparison.Ordinal)) continue;
                        yield return AddSpecial(controller, k.Trim(), 1, true);
                    }
                }
                if (ci == 0)
                {
                    yield return AttachCustomStateEffect(controller, key, false);
                    ApplyCustomSteps(controller, def, "add", CustomSourceId(controller, key, false));
                }
            }
        }

        /// <summary>4.29.25（P4）：自制助战挂上时走这里——先按 baseEffects 挂原版助战，再执行 when=add 的步骤。</summary>
        public static IEnumerator AddCustomSupport(CombatActionController controller, string key)
        {
            if (controller == null) yield break;
            var def = ArenaData.GetCustomSupport(key);
            if (def == null) { Plugin.Log.LogWarning("[custom] 没有这条自制助战: " + key); yield break; }
            if (_customExpired.Contains(CustomSourceId(controller, key, true))) yield break;
            string side = SideOf(controller);
            var tags = side == "R" ? CustomTagsR : CustomTagsL;
            string tagName = string.IsNullOrEmpty(def.name) ? key : def.name;
            _customSourceTag[CustomSourceId(controller, key, true)] = tagName;
            if (!tags.Contains(tagName)) tags.Add(tagName);
            string tag = "S" + side + "|" + key;
            if (!_customAdded.Add(tag)) yield break;
            if (def.baseEffects != null)
            {
                for (int i = 0; i < def.baseEffects.Length; i++)
                {
                    string k = def.baseEffects[i];
                    if (string.IsNullOrEmpty(k) || k.Trim().StartsWith("@", StringComparison.Ordinal)) continue;
                    yield return AddSupport(controller, k.Trim());
                }
            }
            yield return AttachCustomStateEffect(controller, key, true);
            ApplyCustomSteps(controller, def, "add", CustomSourceId(controller, key, true));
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
        /// 4.29.41：给自制词条 / 自制助战挂上一条只用于显示的原版状态效果。
        /// 这样人物旁的状态条（词条）或头像图标（助战）、悬停说明都走原版 UI 与排版。
        /// </summary>
        private static IEnumerator AttachCustomStateEffect(CombatActionController controller, string key, bool support)
        {
            if (controller == null) yield break;
            var def = support ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
            if (def == null) yield break;
            try
            {
                var keys = controller.GetEffectKeyList();
                if (keys != null && keys.Contains(key)) yield break;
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
                SetStateEffectField(data, "_buffType", CombatBuffStateType.技能);
                SetStateEffectField(data, "_type", CombatStateEffectType.常駐);
                SetStateEffectField(data, "_plural", false);
                SetStateEffectField(data, "_noRepeat", true);
                SetStateEffectField(data, "_desc", def.desc ?? "");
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
            yield return controller.AddEffect(effect);
            if (support)
                yield return RefreshCustomSupportIcon(effect, def);
        }

        private static IEnumerator RefreshCustomSupportIcon(CombatStateEffect effect, CustomSpecialDef def)
        {
            if (effect == null || def == null) yield break;
            // 人物立绘是 Addressables 异步资源。AddEffect 首帧只能拿到 HeadImage 的低分辨率回退，
            // 等资源完成后重新写入原版 UI，避免助战栏永久停留在小头像。
            Sprite applied = null;
            bool uiApplied = false;
            for (int i = 0; i < 120; i++)
            {
                Sprite sprite = ArenaData.CustomAvatarSprite(def);
                if (sprite != null && (sprite != applied || !uiApplied))
                {
                    try
                    {
                        var dataField = typeof(CombatStateEffect).GetField("_data", BindingFlags.Instance | BindingFlags.NonPublic);
                        var data = dataField?.GetValue(effect) as CombatStateEffectScriptable;
                        if (data != null) SetStateEffectField(data, "_icon", sprite);
                        var ui = effect.UI;
                        if (ui != null)
                        {
                            var setter = ui.GetType().GetMethod("SetIcon", BindingFlags.Instance | BindingFlags.NonPublic);
                            setter?.Invoke(ui, null);
                            var images = ui.GetComponentsInChildren<Image>(true);
                            Image chosen = null;
                            for (int n = 0; n < images.Length; n++)
                            {
                                if (images[n] != null && images[n].sprite != null) { chosen = images[n]; break; }
                            }
                            if (chosen != null)
                            {
                                chosen.preserveAspect = true;
                                chosen.transform.localScale = Vector3.one * 1.35f;
                            }
                            uiApplied = true;
                        }
                        applied = sprite;
                    }
                    catch (Exception e) { Plugin.Log.LogWarning("[custom] 刷新助战头像失败: " + e.Message); }
                    if (ArenaData.GetCharacter(def.avatar)?.AvatarSprite != null) yield break;
                }
                yield return null;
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
            RunCustomSide(m.PlayerAction, LeftBuild, "round");
            RunCustomSide(m.EnemyAction, RightBuild, "round");
        }

        /// <summary>挨打 / 打中对面时调用。</summary>
        public static void RunCustomEvent(CombatActionController ctl, FighterBuild build, string when)
        {
            if (!_battlePrepared || ctl == null) return;
            RunCustomSide(ctl, build, when);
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
                for (int i = 0; i < build.Specials.Count; i++)
                {
                    string key = build.Specials[i];
                    if (!ArenaData.IsCustomKey(key)) continue;
                    if (build.DisabledSpecials != null && build.DisabledSpecials.Contains(key)) continue;
                    var def = ArenaData.GetCustomSpecial(key);
                    if (def == null || def.steps == null || def.steps.Length == 0) continue;
                    string raw = null;
                    if (build.SpecialTriggers != null) build.SpecialTriggers.TryGetValue(key, out raw);
                    var owner = SpecialTarget(ctl, build, key);
                    if (_customExpired.Contains(CustomSourceId(owner, key, false))) continue;
                    if (!CustomTriggerOk(owner, ctl, raw, key, when)) continue;
                    ApplyCustomSteps(owner, def, when, CustomSourceId(owner, key, false));
                }
            }
            // 4.29.25（P4）：自制助战与自制词条共用同一套步骤，只是条件表换成 SupportTriggers、
            // 勾了「对对方」时步骤按对手那一边算（与引擎里 SupportTarget 的口径一致）。
            if (build.Supports != null && build.Supports.Count > 0)
            {
                for (int i = 0; i < build.Supports.Count; i++)
                {
                    string key = build.Supports[i];
                    if (!ArenaData.IsCustomSupport(key)) continue;
                    var def = ArenaData.GetCustomSupport(key);
                    if (def == null || def.steps == null || def.steps.Length == 0) continue;
                    string raw = null;
                    if (build.SupportTriggers != null) build.SupportTriggers.TryGetValue(key, out raw);
                    var owner = SupportTarget(ctl, build, key);
                    if (_customExpired.Contains(CustomSourceId(owner, key, true))) continue;
                    if (!CustomTriggerOk(owner, ctl, raw, key, when)) continue;
                    ApplyCustomSteps(owner, def, when, CustomSourceId(owner, key, true));
                }
            }
        }

        /// <summary>自定义词条同样吃「生效条件」：写了条件就按条件判定，没写就一直有效。</summary>
        private static bool CustomTriggerOk(CombatActionController target, CombatActionController source, string raw, string key, string when)
        {
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    var spec = ParseTrigger(raw);
                    if (spec.every > 0 && (RoundNow() <= 0 || RoundNow() % spec.every != 0)) return false;
                    if (spec.expr == "safe" || spec.expr == "nohurt" || spec.expr == "未受伤")
                        return !(IsLeftCtl(target) ? _hurtRoundL : _hurtRoundR);
                    if (!string.IsNullOrEmpty(spec.expr) && spec.expr != "each")
                        return ConditionMet(target, spec.expr, when == "hurt", source);
                }
                catch (System.Exception e)
                {
                    Plugin.Log.LogWarning("[custom] 条件解析失败 " + key + " 「" + raw + "」: " + e.Message);
                    return false;
                }
            }
            return true;
        }

        private static void ApplyCustomSteps(CombatActionController owner, CustomSpecialDef def, string when, string source)
        {
            if (def == null || def.steps == null) return;
            for (int i = 0; i < def.steps.Length; i++)
            {
                var st = def.steps[i];
                if (st == null) continue;
                string w = (st.when ?? "add").Trim().ToLowerInvariant();
                if (w != when) continue;
                if (when == "round")
                {
                    int every = Mathf.Max(1, st.every);
                    if (_arenaRounds <= 0 || _arenaRounds % every != 0) continue;
                }
                var tgt = ResolveCustomTarget(owner, st.target);
                if (tgt == null) continue;
                ApplyCustomStep(owner, tgt, def, st, source);
            }
        }

        private static CombatActionController ResolveCustomTarget(CombatActionController owner, string target)
        {
            string t = (target ?? "self").Trim().ToLowerInvariant();
            if (t == "foe") return FoeOf(owner);
            return owner;
        }

        private static void ApplyCustomStep(CombatActionController owner, CombatActionController tgt, CustomSpecialDef def, CustomStep st, string source)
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
                            Plugin.Log.LogWarning("[custom] " + def.id + " 的数值键不认识: " + st.key);
                            return;
                        }
                        var ctl = tgt;
                        if (ctl.Stat == null || ctl.Stat.Data == null) return;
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
                        Plugin.Log.LogInfo("[custom] " + def.id + " " + who + " " + ovKey + " " + before + " -> " + want);
                        break;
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
                                int max = Mathf.Max(1, health ? dd.MaxHealth : dd.MaxStamina);
                                raw = Mathf.RoundToInt(max * Mathf.Clamp(st.pct, -1000, 1000) / 100f);
                            }
                        }
                        int delta = (op == "damage") ? -Mathf.Abs(raw) : raw;
                        if (DeltaCustomCurrent(tgt, delta, health))
                            Plugin.Log.LogInfo("[custom] " + def.id + " " + who + " " + op + " " + delta);
                        break;
                    }
                case "effect":
                    {
                        string key = (st.key ?? "").Trim();
                        if (key.Length == 0) return;
                        CombatStateEffectScriptable eff;
                        string use = ResolveEffectKey(key, out eff);
                        if (eff == null || string.IsNullOrEmpty(use))
                        {
                            Plugin.Log.LogWarning("[custom] " + def.id + " 的词条 key 不存在: " + key);
                            return;
                        }
                        RunCoroutine(tgt.AddStateEffect(use, 0));
                        RecordEffectGrant(source, IsLeftCtl(tgt), use);
                        if (st.duration > 0) ScheduleEffectRemove(IsLeftCtl(tgt), use, st.duration, source);
                        Plugin.Log.LogInfo("[custom] " + def.id + " " + who + " effect " + use);
                        break;
                    }
                default:
                    Plugin.Log.LogWarning("[custom] " + def.id + " 的 op 不认识: " + st.op);
                    break;
            }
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

        private static void ScheduleEffectRemove(bool left, string key, int rounds, string source)
        {
            if (string.IsNullOrEmpty(key)) return;
            _customTimers.Add(new CustomTimer { left = left, kind = 1, key = key, rounds = Mathf.Max(1, rounds), source = source });
        }

        /// <summary>每回合结算到期的限时步骤：数值反向回退、挂上的原版词条移除。</summary>
        private static void TickCustomTimers()
        {
            if (_customTimers.Count == 0) return;
            var m = CombatManager.Instance;
            for (int i = _customTimers.Count - 1; i >= 0; i--)
            {
                var t = _customTimers[i];
                t.rounds--;
                if (t.rounds > 0) continue;
                _customTimers.RemoveAt(i);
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
                        RemoveEffectCopies(ctl, t.key);
                        RemoveEffectGrant(t.source, t.left, t.key);
                        Plugin.Log.LogInfo("[custom] 限时词条到期，移除 " + t.key);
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
                        met = hurt;
                    else
                        met = ConditionMet(owner, text, hurt, sourceCtl);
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

        /// <summary>
        /// 4.29.40：整条来源失效——本场不再触发，回退它给出的数值、移除它挂上的原版效果与计时器、摘掉标签。
        /// </summary>
        private static void ExpireCustomSource(CombatActionController owner, string key, bool support)
        {
            if (owner == null) return;
            string src = CustomSourceId(owner, key, support);
            if (!_customExpired.Add(src)) return;
            List<CustomStatGrant> grants;
            if (_customStatGrants.TryGetValue(src, out grants))
            {
                for (int i = 0; i < grants.Count; i++)
                    AddCustomStatBonus(grants[i].left, grants[i].idx, -grants[i].delta);
                _customStatGrants.Remove(src);
            }
            var m = CombatManager.Instance;
            List<CustomEffectGrant> effects;
            if (_customEffectGrants.TryGetValue(src, out effects))
            {
                for (int i = 0; i < effects.Count; i++)
                {
                    var ctl = effects[i].left ? (m != null ? m.PlayerAction : null) : (m != null ? m.EnemyAction : null);
                    if (ctl != null) RemoveEffectCopies(ctl, effects[i].key);
                }
                _customEffectGrants.Remove(src);
            }
            for (int i = _customTimers.Count - 1; i >= 0; i--)
                if (_customTimers[i].source == src) _customTimers.RemoveAt(i);
            var def = support ? ArenaData.GetCustomSupport(key) : ArenaData.GetCustomSpecial(key);
            if (def != null && def.baseEffects != null)
            {
                for (int i = 0; i < def.baseEffects.Length; i++)
                {
                    string k = def.baseEffects[i];
                    if (string.IsNullOrEmpty(k) || k.Trim().StartsWith("@", StringComparison.Ordinal)) continue;
                    RemoveEffectCopies(owner, k.Trim());
                }
            }
            RemoveEffectCopies(owner, key);
            var tags = IsLeftCtl(owner) ? CustomTagsL : CustomTagsR;
            string tagName;
            if (_customSourceTag.TryGetValue(src, out tagName) && !string.IsNullOrEmpty(tagName))
            {
                bool stillUsed = false;
                foreach (var kv in _customSourceTag)
                {
                    if (kv.Key == src || kv.Value != tagName) continue;
                    if (CustomSourceSide(kv.Key) != SideOf(owner)) continue;
                    if (_customExpired.Contains(kv.Key)) continue;
                    stillUsed = true;
                    break;
                }
                _customSourceTag.Remove(src);
                if (!stillUsed) tags.Remove(tagName);
            }
            Plugin.Log.LogInfo("[custom] expire " + key + " side=" + SideOf(owner) + " support=" + support);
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
                int max = Mathf.Max(1, d.MaxHealth);
                if (d.CurrentHealth <= 0) return false;
                int v = Mathf.Clamp(d.CurrentHealth + delta, 1, max);
                if (v == d.CurrentHealth) return false;
                d.CurrentHealth = v;
            }
            else
            {
                int max = Mathf.Max(1, d.MaxStamina);
                int v = Mathf.Clamp(d.CurrentStamina + delta, 0, max);
                if (v == d.CurrentStamina) return false;
                d.CurrentStamina = v;
            }
            try { ctl.SetStat(d); } catch { }
            return true;
        }
    }
}
