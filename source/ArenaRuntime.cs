using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mortal.Combat;
using Mortal.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CricketArena
{
    public enum ArenaPhase
    {
        None,
        Configuring,
        Preparing,
        Fighting,
        Finished
    }

    public static partial class ArenaRuntime
    {
        public const string SceneKey = "CricketArena";
        public const string LevelName = "CL_CricketArena";

        public static bool Enabled;
        public static ArenaPhase Phase = ArenaPhase.None;
        public static FighterBuild LeftBuild;
        public static FighterBuild RightBuild;
        public static bool LeftWon;
        public static float Speed = 1f;
        public static float ResultShownAt;
        public static int MusicIndex = -1;
        // 4.23.54：战斗音乐「随机」——每场开打前从曲库里重新抽一首（不改 MusicIndex 本身）
        public static bool MusicRandom;
        private static int _musicRandPick = -1;
        // 4.23.55：对战背景随机（每场重抽一个），与 SceneLevelName 分开存，关掉随机就回到手选的那个
        public static bool SceneRandom;
        private static string _sceneRandPick;
        // 4.23.59：随机池。MusicPoolAll / ScenePoolAll = 全部参与；关掉后只抽池子里的
        public static bool MusicPoolAll = true;
        public static bool ScenePoolAll = true;
        public static readonly List<string> MusicPoolKeys = new List<string>();
        public static readonly List<string> ScenePoolKeys = new List<string>();
        private static bool _poolsLoaded;
        public static bool Paused;
        public static bool PauseHidden;
        public static bool StartGun;
        public static bool GunWaiting;
        public static bool BarHidden;
        public static Transform LeftWrapper;
        public static float TalkUntil;
        public static string TalkText;

        public static void NoteTalk(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            TalkText = text;
            TalkUntil = Time.realtimeSinceStartup + 1.5f;
        }
        public static CombatCharacterController LeftCharacter;

        public static void ToggleFlipNow()
        {
            if (LeftBuild == null) return;
            LeftBuild.FlipFacing = !LeftBuild.FlipFacing;
            if (LeftWrapper != null)
            {
                var sc = LeftWrapper.localScale;
                sc.x = -sc.x;
                LeftWrapper.localScale = sc;
            }
            Plugin.Log.LogInfo("[arena] flip now=" + LeftBuild.FlipFacing);
        }

        public static void ForceStartBattle()
        {
            Phase = ArenaPhase.Fighting;
            _roundAt = Time.realtimeSinceStartup;
            SetTimeScale(1f);
            Plugin.Log.LogWarning("[arena] force start (prep timeout)");
        }

        public static void SetBarHidden(bool hidden)
        {
            BarHidden = hidden;
        }
        public static float ResumeGuardUntil;

        public static void SetStartGun(bool on)
        {
            StartGun = on;
            if (!on) FireStartGun();
        }

        public static void FireStartGun()
        {
            GunWaiting = false;
            if (Fighting && !Frozen) SetTimeScale(Speed);
        }
        public static bool InspectOpen;


        /// <summary>调整战斗生效的天赋上限（16~64），并写进 ui.cfg。</summary>
        public static void SetTalentSlotLimit(int value)
        {
            if (NetSession.IsClient) return;
            MaxTalentSlots = Mathf.Clamp(value, 16, 64);
            ConfigStatus = "技能上限：" + MaxTalentSlots + " 项";
            try { UiTheme.SaveSettings(); } catch { }
            Plugin.Log.LogInfo("[arena] 技能上限 = " + MaxTalentSlots);
        }
        /// <summary>每个角色可添加的词条上限（默认 30）。</summary>
        public static int MaxSpecials = 30;


        /// <summary>调整可叠加词条的份数上限（1~9），并写进 ui.cfg。</summary>
        public static void SetSpecialCopyLimit(int value)
        {
            if (NetSession.IsClient) return;
            MaxSpecialCopies = Mathf.Clamp(value, 1, 9);
            ConfigStatus = "词条叠加：" + MaxSpecialCopies + " 份";
            try { UiTheme.SaveSettings(); } catch { }
            Plugin.Log.LogInfo("[arena] 词条叠加上限 = " + MaxSpecialCopies);
        }
        public static string SceneLevelName;

        public static bool Frozen => Paused || InspectOpen;

        /// <summary>
        /// 是否处于竞技场战斗场景。先看 Enabled 再看场景键：
        /// 原版战斗里 Enabled 恒为 false，这里就不会去碰 PlayerStatManagerData.Instance
        /// （它的懒加载会 Resources.FindObjectsOfTypeAll，并且找不到时每帧刷错误日志）。
        /// </summary>
        public static bool KeyActive
        {
            get
            {
                // 原版战斗里会话标记与 Enabled 都是 false，这里直接返回，
                // 不会去碰 PlayerStatManagerData.Instance（它的懒加载会全场景扫描并刷错误日志）。
                if (!_inArenaSession && !Enabled) return false;
                var psm = _psmRef;
                if (psm == null) psm = _psmRef = PlayerStatManagerData.Instance;
                return psm != null && psm.CurrentSceneKey == SceneKey;
            }
        }

        private static PlayerStatManagerData _psmRef;
        /// <summary>从按下 P 进入竞技场到离开竞技场的整个会话。</summary>
        private static bool _inArenaSession;

        public static bool MusicLocked;
        /// <summary>4.23.28：战斗音乐静音（选人界面与战斗场景都不放音乐）。</summary>
        public static bool MusicMuted;
        private static bool _defaultsApplied;
        public static bool AllowMusicChange;
        public static string ConfigStatus = "";

        private static CombatLevel _placeholder;
        private static string _savedSceneKey = "";
        private static string _savedNextScene = "";
        private static bool _autoStart;
        private static bool _rematchPending;
        public static bool SkipConfigNext;
        private static bool _battlePrepared;
        private static bool _startRequested;
        private static bool _leaveRequested;
        private static bool _allowAction;
        private static FieldInfo _speedField;
        private static FieldInfo _baseSpeedField;
        private static FieldInfo _actionPanelField;
        private static FieldInfo _canvasGroupField;

        public static bool Fighting => Enabled && Phase == ArenaPhase.Fighting;
        public static bool AllowAction => _allowAction;
        public static bool ManualMode;
        private static bool _autoRunning;

        private static void AdvanceAutoNext()
        {
            if (AutoNextScene && !SceneRandom && ArenaData.Scenes.Count > 0)
            {
                int idx = ArenaData.Scenes.FindIndex(x => x.Name == SceneLevelName);
                SceneLevelName = ArenaData.Scenes[(idx + 1 + ArenaData.Scenes.Count) % ArenaData.Scenes.Count].Name;
            }
            if (AutoNextMusic && !MusicRandom && ArenaData.Musics.Count > 0)
                MusicIndex = (MusicIndex + 1 + ArenaData.Musics.Count) % ArenaData.Musics.Count;
        }

        private static int _lastActionRound = int.MinValue;
        private static int _blockStreak;
        private static float _traceAt;
        private static readonly HashSet<string> _triggerDone = new HashSet<string>();
        private static readonly HashSet<string> _expireDone = new HashSet<string>();
        private static float _triggerNextAt;
        private static int _arenaRounds;
        private static int _lastGameRound;
        private static int _lastHpL = -1;
        private static int _lastHpR = -1;
        private static bool _hurtRoundL;
        private static bool _hurtRoundR;

        public static void TickSpecialTriggers()
        {
            if (!Fighting || CombatManager.Instance == null) return;
            int gr = CombatManager.Instance.CurrentRounds;
            if (gr > _lastGameRound)
            {
                bool hadPrevious = RunEndingRound(_lastGameRound, gr, () =>
                {
                    var cm = CombatManager.Instance;
                    EachCombatSide(cm, (ctl, build, left) => RunCustomEvent(ctl, build, "end"));
                });
                _lastGameRound = _arenaRounds = gr;
                // 4.23.26：记下这一回合开始的时刻（节奏闸门用），并顺手算出与上一回合的真实间隔 d=
                float nowRound = Time.realtimeSinceStartup;
                string gapText = _roundAt <= 0f ? "-" : (nowRound - _roundAt).ToString("0.00");
                _roundAt = nowRound;
                // 4.23.73：d= 现在量的是「上一回合开始到这一回合开始」的真实秒数（以前被闸门抢着清零，恒为 0.00）
                Plugin.Log.LogInfo("[arena] game round=" + gr + " arena round=" + _arenaRounds
                    + " ts=" + Time.timeScale.ToString("0.00") + " speed=" + Speed.ToString("0.00")
                    + " d=" + gapText
                    + " act=" + (_lastActAt <= 0f ? "-" : (nowRound - _lastActAt).ToString("0.00")));
                MatchNoteRound(gr);
                CheckRoundLimit(gr);
                bool lSafe = !_hurtRoundL;
                bool rSafe = !_hurtRoundR;
                _hurtRoundL = false;
                _hurtRoundR = false;
                EvaluateRoundConditions();
                if (hadPrevious) EvaluateSafeConditions(lSafe, rSafe);
                TickCustomSteps();   // 4.29.18：自制词条的「每 N 回合」步骤
            }
            if (Time.realtimeSinceStartup < _triggerNextAt) return;
            _triggerNextAt = Time.realtimeSinceStartup + 0.35f;
            var m = CombatManager.Instance;
            int lhp = m.PlayerAction?.Stat?.CurrentHealth ?? -1;
            int rhp = m.EnemyAction?.Stat?.CurrentHealth ?? -1;
            bool lhurt = _lastHpL >= 0 && lhp >= 0 && lhp < _lastHpL;
            bool rhurt = _lastHpR >= 0 && rhp >= 0 && rhp < _lastHpR;
            if (lhurt) { _hurtRoundL = true; DamageR += _lastHpL - lhp; }
            if (rhurt) { _hurtRoundR = true; DamageL += _lastHpR - rhp; }
            // 4.29.18：自制词条的受击 / 命中步骤（lhurt = 我方挨打，rhurt = 对面挨打 = 我方打中）
            if (lhurt || rhurt)
            {
                EachCombatSide(m, (ctl, build, left) => { if (left ? lhurt : rhurt) RunCustomEvent(ctl, build, "hurt"); });
                EachCombatSide(m, (ctl, build, left) => { if (left ? rhurt : lhurt) RunCustomEvent(ctl, build, "hit"); });
                EachCombatSide(m, (ctl, build, left) =>
                {
                    if (left ? rhurt && rhp <= 0 : lhurt && lhp <= 0) RunCustomEvent(ctl, build, "kill");
                });
            }
            MatchNoteHp(lhp, rhp);
            _lastHpL = lhp;
            _lastHpR = rhp;
            EachCombatSide(m, (ctl, build, left) => CheckSupportTriggers(ctl, (left ? _effectsL : _effectsR) ?? build,
                left ? "L" : "R", left ? lhurt : rhurt));
            EachCombatSide(m, (ctl, build, left) => CheckOnceTriggered(ctl, build, OnceOwner(build, left ? "L" : "R")));
            EachCombatSide(m, (ctl, build, left) => CheckHoldExpireSide(ctl, build?.SpecialExpires, left ? "L" : "R",
                false, build?.SpecialFoe, build?.SpecialTriggers));
            EachCombatSide(m, (ctl, build, left) => CheckHoldExpireSide(ctl, build?.SupportExpires, left ? "L" : "R",
                true, build?.SupportFoe, build?.SupportTriggers));
            EachCombatSide(m, (ctl, build, left) => CheckTriggers(ctl, (left ? _effectsL : _effectsR) ?? build,
                left ? "L" : "R", left ? lhurt : rhurt));
            EachCombatSide(m, (ctl, build, left) => CheckCustomExpires(ctl, (left ? _effectsL : _effectsR) ?? build, left ? lhurt : rhurt));
        }

        private static void EvaluateSafeConditions(bool lSafe, bool rSafe)
        {
            if (!_battlePrepared) return;
            var m = CombatManager.Instance;
            if (m == null) return;
            EachCombatSide(m, (ctl, build, left) => EvaluateSafeSide(ctl, (left ? _effectsL : _effectsR) ?? build,
                left ? "L" : "R", left ? lSafe : rSafe, left ? rSafe : lSafe));
        }

        /// <summary>4.23.60：条件效果要挂到「对方」时用的目标控制器（找不到对手就退回自己）。</summary>
        private static CombatActionController FoeOf(CombatActionController ctl)
        {
            var m = CombatManager.Instance;
            if (ctl == null || m == null) return ctl;
            if (ctl == m.PlayerAction) return m.EnemyAction != null ? m.EnemyAction : ctl;
            if (ctl == m.EnemyAction) return m.PlayerAction != null ? m.PlayerAction : ctl;
            return ctl;
        }

        /// <summary>4.23.61：日志用，标出效果挂在哪一侧（L = 玩家，R = 对手）。</summary>
        private static string SideOf(CombatActionController c)
        {
            var m = CombatManager.Instance;
            if (c == null || m == null) return "?";
            if (c == m.PlayerAction) return "L";
            if (c == m.EnemyAction) return "R";
            return "?";
        }

        /// <summary>4.23.60：这条词条条件达标后挂到谁身上（勾了「对对方」就挂对手）。</summary>
        private static CombatActionController SpecialTarget(CombatActionController ctl, FighterBuild build, string key)
        {
            if (ctl == null || build == null || build.SpecialFoe == null) return ctl;
            if (string.IsNullOrEmpty(key) || !build.SpecialFoe.Contains(key)) return ctl;
            return FoeOf(ctl);
        }

        /// <summary>4.23.60：助战版的目标解析。</summary>
        private static CombatActionController SupportTarget(CombatActionController ctl, FighterBuild build, string key)
        {
            if (ctl == null || build == null || build.SupportFoe == null) return ctl;
            if (string.IsNullOrEmpty(key) || !build.SupportFoe.Contains(key)) return ctl;
            return FoeOf(ctl);
        }

        private static void EvaluateSafeSide(CombatActionController ctl, FighterBuild build, string side, bool lSafe, bool rSafe)
        {
            if (ctl == null || build?.SpecialTriggers == null) return;
            foreach (var kv in build.SpecialTriggers)
            {
                if (SpecialBlocked(build, kv.Key)) continue;
                var spec = ParseTrigger(kv.Value);
                string e = (spec.once ? spec.expr : kv.Value).Trim().ToLowerInvariant();
                if (e != "safe" && e != "nohurt" && e != "未受伤") continue;
                // 战斗中的触发只补 1 份：份数只在开战瞬间 / 「战斗改词条」里生效，
                // 否则「每回合」「每次受伤」这类条件会每回合再补一遍，份数越滚越多。
                // 4.23.60：勾了「对对方」的词条，条件按对手判定、效果也挂到对手身上。
                var tgt = SpecialTarget(ctl, build, kv.Key);
                // safe 是配置侧刚才的快照；条件属于实际目标时，要取目标那一侧的未受伤状态。
                bool targetSafe = IsLeftCtl(tgt) ? lSafe : rSafe;
                if (!targetSafe) continue;
                if (!NeedMoreCopies(tgt, kv.Key, 1)) continue;
                string doneKey = side + ":" + kv.Key + "@" + _arenaRounds;
                if (_triggerDone.Contains(doneKey)) continue;
                if (spec.once && OnceUsed(OnceOwner(build, side), kv.Key)) continue;
                _triggerDone.Add(doneKey);
                Plugin.Log.LogInfo("[arena] safe trigger " + kv.Key + " side=" + side + " round=" + _arenaRounds);
                if (spec.once) RunCoroutine(AddOnceSpecial(tgt, kv.Key, OnceOwner(build, side)));
                else RunCoroutine(AddSpecial(tgt, kv.Key));
            }
        }

        private static void EvaluateRoundConditions()
        {
            if (!_battlePrepared) return;
            var m = CombatManager.Instance;
            if (m == null) return;
            EachCombatSide(m, (ctl, build, left) => EvaluateRoundSide(ctl, (left ? _effectsL : _effectsR) ?? build,
                left ? "L" : "R"));
        }

        private static void EvaluateRoundSide(CombatActionController ctl, FighterBuild build, string side)
        {
            if (ctl == null || build == null) return;
            if (build.SpecialTriggers != null)
            {
                foreach (var kv in build.SpecialTriggers)
                {
                    if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                    if (SpecialBlocked(build, kv.Key)) continue;
                    var spec = ParseTrigger(kv.Value);
                    string e = (spec.once ? spec.expr : kv.Value).Trim().ToLowerInvariant();
                    if (!e.StartsWith("round")) continue;
                    string doneKey = side + ":" + kv.Key;
                    if (_triggerDone.Contains(doneKey)) continue;
                    if (spec.once && OnceUsed(OnceOwner(build, side), kv.Key)) continue;
                    // 4.23.60：「对对方」的词条按对手判定条件，生效也挂到对手身上。
                    var tgt = SpecialTarget(ctl, build, kv.Key);
                    if (!ConditionMet(tgt, e, false, ctl)) continue;
                    _triggerDone.Add(doneKey);
                    Plugin.Log.LogInfo("[arena] round trigger " + kv.Key + " side=" + side + " cond=" + e + " round=" + _arenaRounds);
                    if (spec.once) RunCoroutine(AddOnceSpecial(tgt, kv.Key, OnceOwner(build, side)));
                    else RunCoroutine(AddSpecial(tgt, kv.Key));
                }
            }
            if (build.SpecialExpires != null)
            {
                foreach (var kv in build.SpecialExpires)
                {
                    if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                    if (ArenaData.IsCustomKey(kv.Key) || ArenaData.IsCustomSupport(kv.Key)) continue;
                    if (SpecialBlocked(build, kv.Key)) continue;
                    string e = kv.Value.Trim().ToLowerInvariant();
                    if (!e.StartsWith("round")) continue;
                    string doneKey = side + ":" + kv.Key;
                    if (_expireDone.Contains(doneKey)) continue;
                    // 4.23.60：失效条件也按「效果实际挂在谁身上」判定与移除。
                    var etgt = SpecialTarget(ctl, build, kv.Key);
                    if (!ConditionMet(etgt, e, false, ctl)) continue;
                    var keys = new List<string>(etgt.GetEffectKeyList());
                    foreach (var ak in keys)
                        if (ak == kv.Key || ak.StartsWith(kv.Key + "_"))
                        {
                            _expireDone.Add(doneKey);
                            Plugin.Log.LogInfo("[arena] round expire " + ak + " side=" + side + " cond=" + e + " round=" + _arenaRounds);
                            RunCoroutine(etgt.InstantlyRemoveEffectByKey(ak, notify: false));
                        }
                }
            }
        }

        private static void CheckTriggers(CombatActionController ctl, FighterBuild build, string side, bool hurt = false)
        {
            if (ctl == null || build == null) return;
            if (build.SpecialTriggers != null)
            {
                foreach (var kv in build.SpecialTriggers)
                {
                    if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                    if (SpecialBlocked(build, kv.Key)) continue;
                    string doneKey = side + ":" + kv.Key;
                    var spec = ParseTrigger(kv.Value);
                    if (spec.once && spec.immediate) continue;
                    if (spec.once && OnceUsed(OnceOwner(build, side), kv.Key)) continue;
                    // 4.23.60：勾了「对对方」的词条，条件按对手判定、效果挂到对手身上。
                    var tgt = SpecialTarget(ctl, build, kv.Key);
                    // 4.23.65：持续——条件满足时挂着（份数按配置），不满足自动移除。
                    if (spec.hold)
                    {
                        string wk = side + ":" + kv.Key;
                        string wcond = (spec.expr ?? "").Trim();
                        // 4.29.43：hold 条件也要带上这一拍是否挨打，否则「持续：受伤/血量低于…」永远不成立。
                        bool met = wcond.Length == 0 || ConditionMet(tgt, wcond, hurt, ctl);
                        int wwant = Mathf.Max(1, DesiredCopies(build, kv.Key));
                        int whave = CountEffectExact(tgt, kv.Key);
                        // 4.29.43：自制词条的份数由 _customAdded 记账（场上只挂一条显示效果）。
                        // 否则 wwant>1 时每个 tick 都会重起补挂协程；失活后也永远补不回来。
                        bool customWhile = ArenaData.IsCustomKey(kv.Key);
                        if (customWhile)
                            whave = CustomSourceActive(tgt, kv.Key, false) ? wwant : 0;
                        if (met)
                        {
                            _whilePurging.Remove(wk);
                            // 4.29.32：上一份还在补（协程跨帧）就别再起一个，否则会叠超份数
                            if (whave < wwant && _whilePending.Add(wk))
                                RunCoroutine(AddSpecialTracked(wk, tgt, kv.Key, wwant, true));
                            if (_whileHold.Add(wk))
                                Plugin.Log.LogInfo("[arena] hold special on " + kv.Key + " side=" + side
                                    + " cond=" + wcond + " want=" + wwant + " have=" + whave);
                        }
                        else if (whave > 0)
                        {
                            if (!_whilePurging.Contains(wk))
                            {
                                _whilePurging.Add(wk);
                                _whilePending.Remove(wk);   // 4.29.32：条件没了就不再补
                                if (_whileHold.Remove(wk))
                                    Plugin.Log.LogInfo("[arena] hold special off " + kv.Key + " side=" + side);
                                // 4.29.43：自制词条的「持续」不能只摘显示效果，必须整套失活，
                                // 否则 _customAdded 还留着，条件恢复后永远挂不回来。
                                if (customWhile) DeactivateCustomSource(tgt, kv.Key, false);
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
                    if (kv.Value.Trim().ToLowerInvariant() == "each")
                    {
                        string eachKey = doneKey + "@" + CombatManager.Instance.CurrentRounds;
                        if (_triggerDone.Contains(eachKey)) continue;
                        _triggerDone.Add(eachKey);
                        if (NeedMoreCopies(tgt, kv.Key, 1))
                        {
                            Plugin.Log.LogInfo("[arena] trigger special each round " + kv.Key + " side=" + side);
                            RunCoroutine(AddSpecial(tgt, kv.Key));
                        }
                        continue;
                    }
                    if (spec.every > 0)
                    {
                        // 「每隔 N 回合生效一次」：第 N、2N、3N… 回合补一次，已在身上就跳过。
                        int r = RoundNow();
                        if (r <= 0 || r % spec.every != 0) continue;
                        string everyKey = doneKey + "@" + r;
                        if (_triggerDone.Contains(everyKey)) continue;
                        string extra = (spec.expr ?? "").Trim();
                        if (extra.Length > 0 && !ConditionMet(tgt, extra, false, ctl)) continue;
                        _triggerDone.Add(everyKey);
                        if (!NeedMoreCopies(tgt, kv.Key, 1)) continue;
                        Plugin.Log.LogInfo("[arena] trigger special every " + spec.every + " rounds " + kv.Key
                            + " side=" + side + " round=" + r + (extra.Length > 0 ? " cond=" + extra : ""));
                        if (spec.once) RunCoroutine(AddOnceSpecial(tgt, kv.Key, OnceOwner(build, side)));
                        else RunCoroutine(AddSpecial(tgt, kv.Key));
                        continue;
                    }
                    if (_triggerDone.Contains(doneKey)) continue;
                    if (!ConditionMet(tgt, spec.once ? spec.expr : kv.Value, hurt, ctl)) continue;
                    _triggerDone.Add(doneKey);
                    Plugin.Log.LogInfo("[arena] trigger special " + kv.Key + " side=" + side + " cond=" + kv.Value);
                    if (spec.once) RunCoroutine(AddOnceSpecial(tgt, kv.Key, OnceOwner(build, side)));
                    else RunCoroutine(AddSpecial(tgt, kv.Key));
                }
            }
            if (build.SpecialExpires != null)
            {
                foreach (var kv in build.SpecialExpires)
                {
                    if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                    if (ArenaData.IsCustomKey(kv.Key) || ArenaData.IsCustomSupport(kv.Key)) continue;
                    if (SpecialBlocked(build, kv.Key)) continue;
                    // 4.23.65：持续生效那条由条件自己接管，别再被失效串移除。
                    string trgHold;
                    if (build.SpecialTriggers != null && build.SpecialTriggers.TryGetValue(kv.Key, out trgHold)
                        && ParseTrigger(trgHold).hold) continue;
                    int holdRounds;
                    if (ParseAfter(kv.Value, out holdRounds)) continue;   // 「获得后 N 回合失效」由 CheckHoldExpireSide 处理
                    string expr = kv.Value.Trim().ToLowerInvariant();
                    bool repeat = expr == "hurt" || expr == "damaged" || expr == "受伤";
                    string doneKey = repeat ? side + ":" + kv.Key + "@" + _arenaRounds : side + ":" + kv.Key;
                    if (_expireDone.Contains(doneKey)) continue;
                    // 4.23.60：失效按效果实际挂在谁身上判定与移除。
                    var etgt = SpecialTarget(ctl, build, kv.Key);
                    if (!ConditionMet(etgt, kv.Value, hurt, ctl)) continue;
                    var keys = new List<string>(etgt.GetEffectKeyList());
                    foreach (var ak in keys)
                        if (ak == kv.Key || ak.StartsWith(kv.Key + "_"))
                        {
                            _expireDone.Add(doneKey);
                            Plugin.Log.LogInfo("[arena] expire special " + ak + " side=" + side + " cond=" + kv.Value);
                            RunCoroutine(etgt.InstantlyRemoveEffectByKey(ak, notify: false));
                        }
                }
            }
        }

        private static bool ConditionMet(CombatActionController ctl, string expr, bool hurt = false, CombatActionController owner = null)
        {
            if (string.IsNullOrWhiteSpace(expr)) return false;
            // 4.29.47：实战与试跑 / 体检共用 ConditionCore，避免两套解析器对安全、新指标等产生分歧。
            // ctl 是当前被判定的一方； foe 指标始终取被判定者对面的状态。
            // 4.29.48：旧实现用配置者 owner 推导相反侧；「对对方」步骤的 owner 与实际被判定者相对时，
            // self 与 foe 会变成同一边。现在只以 ctl 为准，owner 仅为兼容调用签名保留。
            var self = ControllerConditionFacts(ctl);
            // 受伤状态也必须属于实际被判定者，不能沿用配置者传进来的 hurt。
            // _hurtRoundL/R 在本回合首次掉血时置位，下回合重置；条件 core 的 hurt 即「本回合受过伤」。
            self.Hurt = IsLeftCtl(ctl) ? _hurtRoundL : _hurtRoundR;
            var foeFacts = ControllerConditionFacts(FoeOf(ctl));
            foeFacts.Hurt = IsLeftCtl(FoeOf(ctl)) ? _hurtRoundL : _hurtRoundR;
            bool met;
            List<string> lines;
            return ConditionCore.TryEvaluateExpr(expr, self, foeFacts, out met, out lines) && met;
        }

        /// <summary>4.23.79：按「或」「且」把一段条件拆成若干段（空段丢掉）。</summary>
        private static List<string> SplitCond(string s, bool or)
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
                    {
                        hit = sp;
                        break;
                    }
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

        private static bool ConditionClause(CombatActionController ctl, string expr, bool hurt, CombatActionController owner)
        {
            string expanded;
            if (ConditionCore.TryExpandShorthand(expr, out expanded)) expr = expanded;
            if (expr == "hurt" || expr == "damaged" || expr == "受伤") return hurt;
            int v;
            if (int.TryParse(expr, out v)) return ConditionMet(ctl, v);
            int op = expr.IndexOfAny(new[] { '<', '>', '=' });
            if (op <= 0) return false;
            int numStart = op + 1;
            if (numStart < expr.Length && expr[numStart] == '=') numStart++;
            string name = expr.Substring(0, op);
            float cur;
            if (!MetricPct(ctl, name, owner, out cur)) return false;
            // 4.29.17：右边可以写数字，也可以写另一个指标：mp>foemp、hp<foemp-10、mp>foemp+20。
            float val;
            if (!TryCondValue(expr.Substring(numStart), ctl, owner, out val)) return false;
            bool ge = numStart > op + 1;
            if (expr[op] == '<') return ge ? cur <= val : cur < val;
            if (expr[op] == '>') return ge ? cur >= val : cur > val;
            return Mathf.Abs(cur - val) < 0.01f;
        }

        /// <summary>4.29.17：气力百分比（原版 MaxStamina 不可用时按 0 算）。</summary>
        private static float StaminaPct(CombatActionController c)
        {
            if (c == null || c.Stat == null) return 0f;
            if (c.Stat.MaxStamina == null || c.Stat.MaxStamina.FinalValue <= 0f) return 0f;
            return c.Stat.CurrentStamina * 100f / c.Stat.MaxStamina.FinalValue;
        }

        /// <summary>
        /// 4.29.17：条件里的数值指标；4.29.47 起支持更多指标（见 ConditionCore）。
        ///   hp / mp      —— 判定对象自己的血量 / 气力（勾了「对对方」时，判定对象就是对面）
        ///   foehp / foemp —— 判定对象「对面那一边」的血量 / 气力（foe 等价 foehp）
        ///   round        —— 回合数
        ///   realm / hpv / mpv / poison / para / atk / def / wdmg / udmg —— 境界与战斗数值
        ///   foe + 指标名 / 对方+中文指标 —— 对手的同名指标（foehp/foemp 保持兼容）
        /// owner 是这条词条 / 助战主人所在的那一边，用来算 foe 指标（不传就按 ctl 自己算）。
        /// </summary>
        private static bool MetricPct(CombatActionController ctl, string name, CombatActionController owner, out float v)
        {
            v = 0f;
            if (ctl == null || ctl.Stat == null) return false;
            string core;
            bool foe;
            if (!ConditionCore.TryResolveMetric(name, out core, out foe)) return false;
            var target = foe ? FoeOf(owner != null ? owner : ctl) : ctl;
            if (target == null || target.Stat == null) return false;
            return ConditionCore.TryGetMetric(ControllerConditionFacts(target), core, out v);
        }

        /// <summary>4.29.47：把当前控制器可读取的战斗数值做成条件快照（只读，不改任何状态）。</summary>
        private static ConditionFacts ControllerConditionFacts(CombatActionController c)
        {
            var f = new ConditionFacts();
            if (c == null || c.Stat == null) { f.Missing = true; return f; }
            var s = c.Stat;
            f.HpPct = s.CurrentHealthPct;
            f.HpValue = s.CurrentHealth;
            if (s.MaxHealth != null) f.MaxHp = s.MaxHealth.FinalValue;
            f.MpPct = StaminaPct(c);
            f.MpValue = s.CurrentStamina;
            if (s.MaxStamina != null) f.MaxMp = s.MaxStamina.FinalValue;
            try { f.Realm = c.GetStaminaLevel(); } catch { f.Realm = 0f; }
            try
            {
                if (s.Data != null)
                {
                    f.Poison = s.Data.CurrentPoisonValue;
                    f.Paralyzed = s.Data.CurrentParalyzedValue;
                }
            }
            catch { }
            // 这几个 getter 是原版面板/伤害计算使用的纯读取接口；极早期初始化不完整时按 0 处理，避免拖垮整个条件。
            try { f.Attack = c.GetAttackBaseDamage(); } catch { }
            try { f.Defence = c.GetDefence(); } catch { }
            try { f.WeaponDamage = c.GetWeaponBaseDamage(); } catch { }
            try { f.UltimateDamage = c.GetUltimateBaseDamage(); } catch { }
            f.Round = RoundNow();
            return f;
        }

        /// <summary>4.29.17：条件右边的值 —— 纯数字，或「指标 + 偏移」（foemp、foemp+20、foehp-10）。</summary>
        private static bool TryCondValue(string rhs, CombatActionController ctl, CombatActionController owner, out float val)
        {
            val = 0f;
            string s = (rhs ?? "").Trim();
            if (s.Length == 0) return false;
            if (float.TryParse(s, out val)) return true;
            int cut = -1;
            for (int i = 1; i < s.Length; i++)
                if (s[i] == '+' || s[i] == '-') { cut = i; break; }
            string mn = cut > 0 ? s.Substring(0, cut) : s;
            float baseVal;
            if (!MetricPct(ctl, mn, owner, out baseVal)) return false;
            if (cut > 0)
            {
                float off;
                if (!float.TryParse(s.Substring(cut), out off)) return false;
                baseVal += off;
            }
            val = baseVal;
            return true;
        }

        private static bool ConditionMet(CombatActionController ctl, int v)
        {
            if (v >= 200)
            {
                float sp = ctl.Stat.MaxStamina != null && ctl.Stat.MaxStamina.FinalValue > 0
                    ? ctl.Stat.CurrentStamina * 100f / ctl.Stat.MaxStamina.FinalValue : 0f;
                return sp <= v - 200;
            }
            if (v > 0) return ctl.Stat.CurrentHealthPct <= v;
            if (v < 0) return RoundNow() >= -v;
            return false;
        }

        /// <summary>4.23.79：条件试跑 —— 用给定血量 / 气力 / 回合数算一遍，逐条列出依据，不碰战斗状态。</summary>
        public static string PreviewCondition(string raw, float hpPct, float mpPct, int round, bool hurt)
        {
            string tr = (raw ?? "").Trim();
            if (tr.Length == 0) return "留空 = 无条件（开战立即生效）";
            var spec = ParseTrigger(tr);
            string expr = (spec.expr ?? "").Trim();
            string note = "";
            if (spec.hold) note += "（持续：不满足就移除）";
            if (spec.once) note += "（只生效一次）";
            if (expr.Length == 0)
            {
                if (spec.every > 0) return "每 " + spec.every + " 回合调度一次，不看血量 / 回合条件" + note;
                return "无条件" + note;
            }
            bool met;
            List<string> lines;
            if (!TryEvalExpr(expr, hpPct, mpPct, round, hurt, out met, out lines))
                return "看不懂这个条件：" + expr + "（可用 hp / hpv / mp / mpv / realm / round / poison / para / atk / def / wdmg / udmg / hurt / safe，例如境界二、realm>=2、中毒>=3；对手用 foe 前缀，如 foehp<30、foemp>50；同时满足用 & 连，满足其一用 | 连）";
            var outp = new List<string>();
            string head = spec.every > 0 ? "每 " + spec.every + " 回合检查一次" : "";
            outp.Add(head + (met ? "会生效" : "不会生效") + note);
            for (int i = 0; i < lines.Count; i++) outp.Add("  " + lines[i]);
            if (spec.every > 0)
            {
                int r = round <= 0 ? 1 : round;
                if (r % spec.every != 0)
                    outp.Add("  · 第 " + r + " 回合不是 " + spec.every + " 的倍数：本回合不检查，下一轮到第 " + ((r / spec.every + 1) * spec.every) + " 回合");
                else
                    outp.Add("  · 第 " + r + " 回合正好是 " + spec.every + " 的倍数：本回合会检查");
            }
            return string.Join("\n", outp.ToArray());
        }

        private static bool TryEvalClause(string expr, float hpPct, float mpPct, int round, bool hurt, out bool met, out string why)
        {
            return ConditionCore.TryEvaluateClause(expr, ConditionCore.PreviewFacts(hpPct, mpPct, round, hurt), out met, out why);
        }

        /// <summary>4.23.79：把条件拆成「或」组、组内「且」条，逐条算并给出依据；一条都看不懂就返回 false。</summary>
        private static bool TryEvalExpr(string expr, float hpPct, float mpPct, int round, bool hurt, out bool met, out List<string> lines)
        {
            return ConditionCore.TryEvaluateExpr(expr, ConditionCore.PreviewFacts(hpPct, mpPct, round, hurt), out met, out lines);
        }

        /// <summary>4.23.79：失效条件试跑 —— 认「获得后 N 回合」与普通条件两种写法。</summary>
        public static string PreviewExpire(string raw, float hpPct, float mpPct, int round, bool hurt)
        {
            string tr = (raw ?? "").Trim();
            if (tr.Length == 0) return "留空 = 不失效（会一直挂着）";
            int n;
            if (ParseAfter(tr, out n)) return "获得后 " + n + " 回合自动失效（之后不再看血量 / 回合；连战每场重算）";
            bool met;
            List<string> lines;
            if (!TryEvalExpr(tr, hpPct, mpPct, round, hurt, out met, out lines))
                return "看不懂这个失效条件：" + tr + "（可用 hp<30 / realm>=2 / round>=5 / hurt / after3；完整指标见条件说明）";
            var outp = new List<string>();
            outp.Add(met ? "现在就会失效" : "现在还不失效");
            for (int i = 0; i < lines.Count; i++) outp.Add("  " + lines[i]);
            outp.Add("  · 条件成立时移除这个效果，不成立就一直挂着");
            return string.Join("\n", outp.ToArray());
        }

        /// <summary>4.23.80：配置体检 —— 扫一遍当前阵容里所有词条 / 助战的条件，找出看不懂的写法与已经失效的引用。</summary>
        public static List<string> AuditConditions()
        {
            var problems = new List<string>();
            var builds = new List<FighterBuild>();
            AddAuditBuild(builds, LeftBuild);
            AddAuditBuild(builds, RightBuild);
            if (ChainLeft != null) for (int i = 0; i < ChainLeft.Count; i++) AddAuditBuild(builds, ChainLeft[i]);
            if (ChainRight != null) for (int i = 0; i < ChainRight.Count; i++) AddAuditBuild(builds, ChainRight[i]);
            for (int i = 0; i < builds.Count; i++)
            {
                var b = builds[i];
                if (b == null) continue;
                string who = string.IsNullOrEmpty(b.DisplayName) ? ArenaData.BaseNameOf(b.CharId) : b.DisplayName;
                var cdef = ArenaData.GetCharacter(b.CharId);
                var dflt = cdef != null && cdef.DefaultSpecials != null ? cdef.DefaultSpecials : new List<string>();
                AuditCustomConds(problems, who, b);
                AuditCondSide(problems, who, b, true, dflt);
                AuditCondSide(problems, who, b, false, dflt);
            }
            return problems;
        }

        /// <summary>4.29.47：体检补齐技能 rules[].cond 与自制词条/助战 steps[].cond。</summary>
        private static void AuditCustomConds(List<string> problems, string who, FighterBuild b)
        {
            // 用本场生效阵容体检：会包含满级赠送、习得词条，以及下面从技能规则里收集的限时赠送。
            var effective = ArenaData.BattleEffects(b);
            var supportKeys = new Queue<string>();
            var specialKeys = new Queue<string>();
            foreach (var pair in ArenaData.ActiveCustomSkills(b))
            {
                var skill = pair.Key;
                if (skill == null || skill.rules == null) continue;
                AuditCommand(problems, who, "技能「" + skill.id + "」", skill.command);
                for (int i = 0; i < skill.rules.Length; i++)
                {
                    var rule = skill.rules[i];
                    if (rule == null) continue;
                    string cond = (rule.cond ?? "").Trim();
                    var bad = UnknownClauses(cond);
                    if (bad.Count > 0)
                        problems.Add(who + " · 技能「" + skill.id + "」第 " + (i + 1) + " 条规则条件「" + cond
                            + "」里看不懂 " + string.Join("、", bad.ToArray()));
                    // op=effect 可以临时挂上未预装在阵容里的自制词条 / 助战，它们的步骤条件也要体检。
                    if (string.Equals((rule.op ?? "").Trim(), "effect", StringComparison.OrdinalIgnoreCase))
                    {
                        string key = (rule.key ?? "").Trim();
                        if (ArenaData.IsCustomSupport(key)) supportKeys.Enqueue(key);
                        else if (ArenaData.IsCustomKey(key)) specialKeys.Enqueue(key);
                    }
                }
            }
            if (effective != null)
            {
                if (effective.Specials != null) foreach (string key in effective.Specials) specialKeys.Enqueue(key);
                if (effective.Supports != null) foreach (string key in effective.Supports) supportKeys.Enqueue(key);
            }
            var seen = new HashSet<string>(StringComparer.Ordinal);
            while (specialKeys.Count > 0)
            {
                string key = specialKeys.Dequeue();
                if (!seen.Add("S|" + key) || !ArenaData.IsCustomKey(key)) continue;
                AuditCustomStepConds(problems, who, "词条「" + key + "」", ArenaData.GetCustomSpecial(key));
            }
            while (supportKeys.Count > 0)
            {
                string key = supportKeys.Dequeue();
                if (!seen.Add("P|" + key) || !ArenaData.IsCustomSupport(key)) continue;
                AuditCustomStepConds(problems, who, "助战「" + key + "」", ArenaData.GetCustomSupport(key));
            }
        }

        private static void AuditCommand(List<string> problems, string who, string label, CommandBinding command)
        {
            var bad = UnknownClauses(command.cond);
            if (bad.Count > 0) problems.Add(who + " · " + label + "指令条件无法识别 " + string.Join("、", bad.ToArray()));
            if (command.move.Length > 0 && string.IsNullOrEmpty(ArenaData.GetCustomSkill(ArenaData.CustomSkillKey(command.move))?.activeAction))
                problems.Add(who + " · " + label + "授予的主动招式不存在或为被动技能 " + command.move);
        }

        private static void AuditCustomStepConds(List<string> problems, string who, string label, CustomSpecialDef def)
        {
            if (def == null || def.steps == null) return;
            AuditCommand(problems, who, label, def.command);
            for (int i = 0; i < def.steps.Length; i++)
            {
                var step = def.steps[i];
                if (step == null) continue;
                string cond = (step.cond ?? "").Trim();
                if (cond.Length == 0) continue;
                var bad = UnknownClauses(cond);
                if (bad.Count > 0)
                    problems.Add(who + " · " + label + " 第 " + (i + 1) + " 步条件「" + cond
                        + "」里看不懂 " + string.Join("、", bad.ToArray()));
            }
        }

        private static void AddAuditBuild(List<FighterBuild> list, FighterBuild b)
        {
            if (b == null) return;
            for (int i = 0; i < list.Count; i++) if (object.ReferenceEquals(list[i], b)) return;
            list.Add(b);
        }

        private static void AuditCondSide(List<string> problems, string who, FighterBuild b, bool support, List<string> dflt)
        {
            var trigs = support ? b.SupportTriggers : b.SpecialTriggers;
            var exps = support ? b.SupportExpires : b.SpecialExpires;
            var foes = support ? b.SupportFoe : b.SpecialFoe;
            string kind = support ? "助战" : "词条";
            var keys = new List<string>();
            if (trigs != null) foreach (var k in trigs.Keys) if (!keys.Contains(k)) keys.Add(k);
            if (exps != null) foreach (var k in exps.Keys) if (!keys.Contains(k)) keys.Add(k);
            if (foes != null) foreach (var k in foes) if (!keys.Contains(k)) keys.Add(k);
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                bool owns = support
                    ? (b.Supports != null && b.Supports.Contains(k))
                    : ((b.Specials != null && b.Specials.Contains(k)) || dflt.Contains(k));
                string tr = null, ex = null;
                if (trigs != null) trigs.TryGetValue(k, out tr);
                if (exps != null) exps.TryGetValue(k, out ex);
                bool foe = foes != null && foes.Contains(k);
                string tag = who + " · " + kind + "「" + k + "」";
                if (!owns)
                    problems.Add(tag + "：条件挂在身上已经没有的效果上（只在列表里占位，打起来不会生效）");
                if (tr != null && tr.Trim().Length > 0)
                {
                    string expr = (ParseTrigger(tr).expr ?? "").Trim();
                    var bad = UnknownClauses(expr);
                    if (bad.Count > 0)
                        problems.Add(tag + "：" + (foe ? "挂给对方" : "生效") + "条件「" + tr + "」里看不懂 " + string.Join("、", bad.ToArray())
                            + "（可用 hp / hpv / mp / mpv / realm / round / poison / para / atk / def / wdmg / udmg / hurt / safe；对手加 foe 前缀；同时满足用 &，满足其一用 |）");
                }
                if (ex != null && ex.Trim().Length > 0)
                {
                    int an;
                    if (!ParseAfter(ex, out an))
                    {
                        var bad2 = UnknownClauses(ex);
                        if (bad2.Count > 0)
                            problems.Add(tag + "：失效条件「" + ex + "」里看不懂 " + string.Join("、", bad2.ToArray()));
                    }
                }
            }
        }

        /// <summary>4.23.80：列出条件里看不懂的条目（空 = 全部认识）。</summary>
        private static List<string> UnknownClauses(string expr)
        {
            return ConditionCore.UnknownClauses(expr);
        }

        /// <summary>4.23.78：节奏可视化 —— 当前处在哪一段。</summary>
        public static string PacingStage()
        {
            if (Paused || Frozen) return "暂停";
            if (!TempoRunning) return "停表";
            if (ActionPanelVisible()) return TempoGateOpen ? "可以出招" : "等节奏闸门";
            return "动画中";
        }

        /// <summary>4.23.78：距上一回合出招多少秒（负数 = 还没出过招）。</summary>
        public static float SinceLastAction { get { return _lastActAt <= 0f ? -1f : Time.realtimeSinceStartup - _lastActAt; } }

        /// <summary>4.23.78：点节奏条切换出招间隔（本次运行有效）。</summary>
        public static void CycleActionGap()
        {
            float[] steps = { 1.2f, 1.6f, 2.0f, 2.5f, 3.0f };
            int idx = 0;
            for (int i = 0; i < steps.Length; i++)
                if (Mathf.Abs(MinActionGap - steps[i]) < 0.05f) idx = i;
            MinActionGap = steps[(idx + 1) % steps.Length];
            ConfigStatus = "\u2060出招间隔：" + MinActionGap.ToString("0.0") + " 秒（本次运行有效）";
        }

        // 战斗进行中 timeScale 被意外置 0 的起始时刻（看门狗用）

        public static void TryAuto()
        {
            if (NetSession.IsClient && Fighting && NetSession.InBattle && NetBattle.SettleReady && NetBattle.HostEnded)
            {
                // 收包发生在场景切换、弹窗或上一协程被中断时，由主循环补做一次结算。
                if (!NetResult && ArenaOverlay.Instance != null)
                    ArenaOverlay.Instance.StartCoroutine(OnGameOver(!NetBattle.SettleLeftWon));
                return;
            }
            // 原版换回合时可能先改回合号，晚几帧才恢复气力和显示按钮。
            bool preparing = NetSession.InBattle && NetBattle.Active
                && !NetBattle.CanPickRound(CombatManager.Instance?.CurrentRounds ?? -2);
            if (!preparing) TickSpecialTriggers();
            TickAutoTimeScale();
            StatGuardTick();
            TickFullAutoDialog();
            if (Time.realtimeSinceStartup - _traceAt > 1f)
            {
                _traceAt = Time.realtimeSinceStartup;
                var mm = CombatManager.Instance;
                DiagTrace("tryauto phase=" + Phase + " run=" + _autoRunning + " manual=" + ManualMode
                    + " panel=" + ActionPanelVisible() + " round=" + (mm != null ? mm.CurrentRounds : -1)
                    + " aL=" + (mm != null && mm.PlayerAction.CurrentActionResult != null ? mm.PlayerAction.CurrentActionResult.Action + "/" + mm.PlayerAction.CurrentActionResult.ResultType : "-")
                    + " aR=" + (mm != null && mm.EnemyAction.CurrentActionResult != null ? mm.EnemyAction.CurrentActionResult.Action + "/" + mm.EnemyAction.CurrentActionResult.ResultType : "-"));
            }
            if (preparing || !Fighting || ManualMode || _autoRunning || Frozen) return;
            var m = CombatManager.Instance;
            if (m == null || m.PlayerAction.IsDead || m.EnemyAction.IsDead) return;
            bool panelOk = ActionPanelVisible();
            if (!panelOk && NetBattle.Active && NetSession.InBattle)
            {
                // 4.26.9：联机手操时，某一方整回合只有「闲置」可点，原版出招面板根本不会出现。
                // 以前这里直接 return —— 本机永远不出招，对面每回合干等，看着就是战斗卡死。
                // 面板 1.5 秒还没出来就先往下走，让 Exchange 走「无法行动自动继续」那条路。
                if (_netPanelWait < 0f) _netPanelWait = Time.realtimeSinceStartup;
                else if (Time.realtimeSinceStartup - _netPanelWait > 1.5f) panelOk = true;
            }
            else _netPanelWait = -1f;
            if (!panelOk) return;
            // 4.23.73：同一个引擎回合只自动出一次招（_lastActionRound 以前只写不读，出招异常时会在
            // 同一回合连着再选一次，回合会突然连跳）。4.23.74：放行窗口从 6 秒收到 1.2 秒 —— 6 秒会把
            // 短动画回合之后的正常出招一起挡住，看着就是「停住不动、然后突然跳一下」的卡顿。
            if (_lastActionRound == m.CurrentRounds)
            {
                // 4.28.2：联机手操时同一回合绝不再提交第二次 —— 上面「面板 1.5 秒兜底」比这里 1.2 秒的
                // 去重窗口长，漏过去就会和正在结算的那一回合并行再提交一次：回合跳号、动作成对播放、
                // 还会把一包过期的出招发给对面，战斗画面直接乱掉
                if (NetBattle.Active) return;
                if (Time.realtimeSinceStartup - LastActionAt < 1.2f) return;
            }
            if (ArenaOverlay.Instance == null) return;
            ArenaOverlay.Instance.StartCoroutine(AutoPick());
        }
        public static bool TournamentActive;
        public static int TournamentSize = 8;
        public static bool AutoNextScene;
        public static bool AutoNextMusic;
        public static List<CharacterInfo> TournamentSetup = new List<CharacterInfo>();
        public static List<FighterBuild> TournamentSetupBuilds = new List<FighterBuild>();
        /// <summary>小队模式下的每队成员（索引 = 队伍序号）。</summary>
        public static List<List<FighterBuild>> TournamentSetupTeams = new List<List<FighterBuild>>();
        /// <summary>小队模式下玩家给队伍起的名字（空 = 用“第 N 队”）。</summary>
        public static List<string> TournamentSetupTeamNames = new List<string>();
        public static TournamentFormat TournamentFormat = TournamentFormat.SingleElim;
        public static int SquadSize = 1;
        public static bool SquadMode => SquadSize > 1;
        /// <summary>正在进行的比赛是否为小队（连战）模式。</summary>
        public static bool SquadMatchActive;
        /// <summary>小队对战前的配置界面：可调背景/音乐、查看阵容，点「开战」才开打。</summary>
        public static bool SquadPreview;
        /// <summary>当前小队比赛对应的两支队伍在引擎里的下标（用于把排序/配置写回）。</summary>
        public static int SquadMatchTeamA = -1;
        public static int SquadMatchTeamB = -1;

        /// <summary>配置界面上显示的小队阵容文字（左/右）。</summary>
        public static string SquadPreviewText(bool left)
        {
            var q = left ? ChainLeft : ChainRight;
            if (q == null || q.Count == 0) return "";
            var names = new List<string>();
            for (int i = 0; i < q.Count && i < 6; i++)
                names.Add(q[i] != null ? ArenaData.BaseNameOf(q[i].CharId) : "?");
            string s = "小队 " + q.Count + " 人：" + string.Join(" / ", names);
            if (q.Count > 6) s += " …";
            return s + "（第 " + (SquadViewIndex(left) + 1) + " 位）";
        }
        public static TournamentEngine Bracket;
        public static int TMatchLeftWins;
        public static int TMatchRightWins;
        public static bool TMatchStarted;
        /// <summary>4.29.1：当前这一场是「多局制」（决赛三局两胜）且比分还有效。
        /// 以前用 TMatchStarted 兼顾「比分有效」，配置界面里点「继续锦标赛」/ 换配置把它一清，
        /// 比分就被清零，决赛会在同一对队伍之间一轮轮重来（看起来就是卡死打不完）。</summary>
        public static bool TMatchSeries;
        /// <summary>4.23.76：LeftBuild / RightBuild 属于哪一场（Bracket.Current.Id）。
        /// 用来避免把上一场结束时的旧配置写回下一场，把刚发的赛后奖励覆盖掉。</summary>
        public static int TMatchBuildId = -1;

        public static string TEntrantName(int i)
        {
            if (Bracket == null) return "待定";
            return Bracket.TeamName(i);
        }
        public static string TChampion;
        public static bool TPending;
        private static float TDeadline;
        public static string TRoundName => Bracket != null ? Bracket.RoundLabel : "锦标赛";

        public static string TournamentChampionLabel
        {
            get
            {
                if (Bracket != null) return Bracket.ChampionLabel;
                if (TournamentSize >= 16) return "十六强冠军";
                if (TournamentSize >= 8) return "八强冠军";
                if (TournamentSize >= 4) return "四强冠军";
                return "冠军";
            }
        }
        public static string TournamentFormatLabel => Bracket != null ? Bracket.FormatLabel : FormatName(TournamentFormat);

        public static string FormatName(TournamentFormat f)
        {
            switch (f)
            {
                case TournamentFormat.DoubleElim: return "双败淘汰";
                case TournamentFormat.Swiss: return "瑞士轮";
                case TournamentFormat.SwissLadder: return "瑞士轮擂台";
                case TournamentFormat.RoundRobin: return "循环赛";
                case TournamentFormat.GroupsKnockout: return "小组赛+淘汰";
                default: return "单败淘汰";
            }
        }
        public static int SeriesTarget = 1;
        public static int LeftWins;
        public static int RightWins;
        public static bool SeriesPending;
        /// <summary>4.26.9：这一局是联机对局 —— 结算时不要弹那个带按钮的结算窗（一按就断线）。</summary>
        public static bool NetResult;
        private static float _netPanelWait = -1f;
        public static bool SeriesOver;
        public static bool AdjustingSeries;
        public static bool ChainMode;
        public static int DialogToken;
        public static int FeedCount, CenterClickCount, ForceHideCount, AutoActionCount;
        private static readonly List<string> _diagTrace = new List<string>();
        public static void DiagTrace(string msg)
        {
            try
            {
                _diagTrace.Add(Time.realtimeSinceStartup.ToString("0.00") + " " + msg);
                if (_diagTrace.Count > 300) _diagTrace.RemoveAt(0);
            }
            catch { }
        }
        public static float LastActionAt;
        private static int _chainShowLeft;
        private static int _chainShowRight;
        public static FighterBuild LeftShown => ShownBuild(true);
        public static FighterBuild RightShown => ShownBuild(false);

        private static FighterBuild ShownBuild(bool left)
        {
            if (SquadPreview) return SquadShown(left);
            if (ChainMode)
            {
                var q = left ? ChainLeft : ChainRight;
                if (q.Count > 0) return q[ChainViewIndex(left)];
                // 4.26.1：队列清空了就别再显示上一场的旧人物，否则刚移出去的人还挂在卡片上，
                // 玩家会以为「移不掉」。返回 null，卡片改显示「连战队列为空」。
                return null;
            }
            return left ? LeftBuild : RightBuild;
        }

        /// <summary>连战队列当前在看第几位（0 基，越界会夹回范围）。</summary>
        public static int ChainViewIndex(bool left)
        {
            var q = left ? ChainLeft : ChainRight;
            if (q == null || q.Count == 0) return 0;
            return Mathf.Clamp(left ? _chainShowLeft : _chainShowRight, 0, q.Count - 1);
        }

        /// <summary>一个人在两份连战队列里的身份 = 角色 + 自定义名字（同名同角色只算一份）。
        /// 从人物列表加进来的默认配置没有自定义名字，按空串比。</summary>
        public static int ChainIndexOf(bool left, string charId, string displayName)
        {
            var q = left ? ChainLeft : ChainRight;
            if (q == null || string.IsNullOrEmpty(charId)) return -1;
            string wantName = displayName ?? "";
            for (int i = 0; i < q.Count; i++)
            {
                var b = q[i];
                if (b == null || b.CharId != charId) continue;
                if ((b.DisplayName ?? "") == wantName) return i;
            }
            return -1;
        }

        /// <summary>加入连战队列（已经在队里就不重复加）。返回 true = 真的加进去了。</summary>
        public static bool ChainEnqueue(bool left, FighterBuild build)
        {
            if (build == null) return false;
            // 赵活只能在左侧。进了右队之后，右侧选人列表根本不列出他，等于再也移不掉。
            if (!left && build.CharId == ArenaData.PlayerKey) return false;
            if (ChainIndexOf(left, build.CharId, build.DisplayName) >= 0) return false;
            var q = left ? ChainLeft : ChainRight;
            q.Add(build);
            OnChainQueueChanged();
            return true;
        }

        /// <summary>连战队列有任何增删/换序之后都要调这个：预览下标夹回范围，并让数值重算。</summary>
        public static void OnChainQueueChanged()
        {
            if (ChainLeft != null && ChainLeft.Count > 0)
                _chainShowLeft = Mathf.Clamp(_chainShowLeft, 0, ChainLeft.Count - 1);
            else _chainShowLeft = 0;
            if (ChainRight != null && ChainRight.Count > 0)
                _chainShowRight = Mathf.Clamp(_chainShowRight, 0, ChainRight.Count - 1);
            else _chainShowRight = 0;
            try { ArenaOverlay.MarkPreviewDirty(); } catch { }
        }

        /// <summary>小队赛前配置：当前正在查看的队员（索引由「切换」按钮轮换）。</summary>
        public static FighterBuild SquadShown(bool left)
        {
            var q = left ? ChainLeft : ChainRight;
            if (q == null || q.Count == 0) return left ? LeftBuild : RightBuild;
            int i = Mathf.Clamp(left ? _squadViewL : _squadViewR, 0, q.Count - 1);
            return q[i];
        }

        public static int SquadViewIndex(bool left)
        {
            var q = left ? ChainLeft : ChainRight;
            return Mathf.Clamp(left ? _squadViewL : _squadViewR, 0, Mathf.Max(0, q.Count - 1));
        }

        /// <summary>把小队赛前调整过的出场顺序写回锦标赛队伍，后续比赛沿用。</summary>
        private static void PersistSquadOrder()
        {
            var e = Bracket;
            if (e == null) return;
            try
            {
                // 4.23.89：以前拿「队列」回写，但队列在比赛里会被消耗 —— 每输一场就把当场的队员出队，
                // 打到最后只剩残阵。回写之后整支队伍就被截成 1~2 人：下一场退化成「单人 vs 小队」，
                // 赛后奖励也只发得给这一个人。BeginChain 时拍下的快照才是这一场真正上场的完整阵容。
                var la = LineupOf(ChainLeft, _chainLeftSnapshot);
                var ra = LineupOf(ChainRight, _chainRightSnapshot);
                if (la.Count > 0 && SquadMatchTeamA >= 0 && SquadMatchTeamA < e.Teams.Count)
                    e.Teams[SquadMatchTeamA].Members = la;
                if (ra.Count > 0 && SquadMatchTeamB >= 0 && SquadMatchTeamB < e.Teams.Count)
                    e.Teams[SquadMatchTeamB].Members = ra;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[tour] persist squad order failed: " + ex.Message); }
        }

        /// <summary>4.23.89：取这一场完整的出场阵容 —— 有快照用快照，没快照才退回队列（队列可能已被消耗）。</summary>
        private static List<FighterBuild> LineupOf(List<FighterBuild> live, List<FighterBuild> snapshot)
        {
            var src = (snapshot != null && snapshot.Exists(x => x != null)) ? snapshot : live;
            var outp = new List<FighterBuild>();
            if (src == null) return outp;
            foreach (var b in src) if (b != null) outp.Add(b.Clone());
            return outp;
        }

        private static string ChainOrderText(List<FighterBuild> q)
        {
            var names = new List<string>();
            for (int i = 0; i < q.Count && i < 8; i++)
                names.Add(q[i] != null ? ArenaData.BaseNameOf(q[i].CharId) : "?");
            return string.Join(">", names);
        }

        public static void CycleSquadPreview(bool left)
        {
            var q = left ? ChainLeft : ChainRight;
            if (q.Count <= 1) return;
            if (left) _squadViewL = (_squadViewL + 1) % q.Count;
            else _squadViewR = (_squadViewR + 1) % q.Count;
            try { ArenaOverlay.MarkPreviewDirty(); } catch { }
            Plugin.Log.LogInfo("[tour] squad view " + (left ? "L" : "R") + "="
                + (SquadViewIndex(left) + 1) + "/" + q.Count);
        }

        private static int _squadViewL;
        private static int _squadViewR;
        public static void CycleChainPreview(bool left)
        {
            var q = left ? ChainLeft : ChainRight;
            if (q == null || q.Count == 0) return;
            // 从「当前实际看到的那一位」往后走：队列缩短过之后 _chainShowX 可能还停在越界值上
            int next = (ChainViewIndex(left) + 1) % q.Count;
            if (left) _chainShowLeft = next;
            else _chainShowRight = next;
            try { ArenaOverlay.MarkPreviewDirty(); } catch { }
        }
        public static bool ChainActive;
        public static int LastLeftHp = -1;
        public static int LastRightHp = -1;
        private static int ChainBattleId;
        private static int _resolvedBattleId;
        // 一场只结算一次：GameOver 可能被重复触发（连战分支原本就有守卫，锦标赛/系列赛没有），
        // 重复结算会多记一胜、提前推进对阵表（4.16.0）。
        private static int _battleSeq;
        private static bool _settled;
        private static float _settledAt;
        public static List<FighterBuild> ChainLeft = new List<FighterBuild>();
        public static List<FighterBuild> ChainRight = new List<FighterBuild>();
        private static List<FighterBuild> _chainLeftSnapshot;
        private static List<FighterBuild> _chainRightSnapshot;
        private static int _chainLeftPos;
        private static int _chainRightPos;
        private static float _seriesDeadline;
        public static string SeriesLabel => SeriesTarget <= 1 ? "单局" : (SeriesTarget == 3 ? "三局两胜" : "五局三胜");
        public static string SeriesScore => LeftWins + " : " + RightWins;

        /// <summary>4.29.7：候场 / 结算时给一句系列赛比分（单局、或还没开打时返回空串）。</summary>
        public static string SeriesStatus()
        {
            if (SeriesTarget <= 1) return "";
            int need = SeriesTarget / 2 + 1;
            if (SeriesOver) return "系列赛结束 " + SeriesScore + "（" + SeriesLabel + "）";
            if (LeftWins == 0 && RightWins == 0) return "";
            return "系列赛 " + SeriesScore + "（" + SeriesLabel + "，还差 "
                + (need - Mathf.Max(LeftWins, RightWins)) + " 局）";
        }
        public static bool StartRequested => _startRequested;
        public static bool AutoStart => _autoStart;
        public static bool LeaveRequested => _leaveRequested;

        public static void Init()
        {
            _speedField = ArenaData.AccessTools_Field(typeof(CombatManager), "_currentSpeedTime");
            _baseSpeedField = ArenaData.AccessTools_Field(typeof(CombatManager), "_speedTime");
            _actionPanelField = ArenaData.AccessTools_Field(typeof(CombatUIManager), "_actionPanel");
            _canvasGroupField = ArenaData.AccessTools_Field(typeof(CombatActionButtonPanel), "_canvasGroup");
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private static bool IsOutsideScene(string name)
        {
            switch (name)
            {
                case "Title":
                case "Story":
                case "Free":
                case "Battle":
                case "GameOver":
                case "End":
                case "DemoEnd":
                case "Pinball":
                case "Break":
                    return true;
                default:
                    return false;
            }
        }

        private static void OnSceneChanged(Scene oldScene, Scene newScene)
        {
            if (newScene.name == "Combat" && PlayerStatManagerData.Instance != null
                && PlayerStatManagerData.Instance.CurrentSceneKey == SceneKey)
            {
                Enabled = true;
                if (_rematchPending) { _autoStart = true; _rematchPending = false; }
                // 幂等：确保竞技场期间 GameOver 由我们接管（普通战斗不挂）
                Plugin.SetGameOverHook(true);
                Phase = ArenaPhase.Configuring;
                _battlePrepared = false;
                // 刚换完场的这一小段用遮罩盖住（防止露一帧空场景）；
                // 之后配置界面必须能看见，所以这里的时限很短 —— 真正的准备遮罩在 WrapStartRound 里重新打开。
                if (SceneVeil) VeilUntil = Time.realtimeSinceStartup + 1f;
                _startRequested = false;
                _leaveRequested = false;
                SetTimeScale(0f);
                DestroyPlaceholder();
                ArenaData.DestroyClones();
                ArenaData.Clear();
                LeftWon = false;
                SetTimeScale(1f);
                Plugin.Log.LogInfo("[arena] entered combat scene");
                // 4.29.11：通知联机会话「场景已经换回来」—— 自动再战必须等这一刻之后再请求开战，
                // 否则下面 _startRequested = false 会把刚发出去的请求吞掉。
                try { NetSession.OnArenaSceneReady(); } catch (Exception e2) { Plugin.Log.LogWarning("[net] scene ready: " + e2.Message); }
            }
            else if (Enabled && (IsOutsideScene(newScene.name)
                     || (PlayerStatManagerData.Instance != null
                         && PlayerStatManagerData.Instance.CurrentSceneKey != SceneKey)))
            {
                // 除了标题/剧情等已知场景，只要场景键不再是竞技场（例如别的 MOD 直接读档/换场景）
                // 也按“离开竞技场”处理，避免 timeScale=0 或禁用音乐等状态残留到原版游戏。
                Enabled = false;
                Phase = ArenaPhase.None;
                _battlePrepared = false;
                _inArenaSession = false;
                // 4.23.94：异常离场也要把场景键还原（正常离场在 LeaveArena 里有这一段），
                // 否则 PlayerStatManagerData.CurrentSceneKey 永久停在 "CricketArena"，
                // 下次正常进场还会把这个脏键当成「原场景」存下来。
                try
                {
                    var psmOut = PlayerStatManagerData.Instance;
                    if (psmOut != null)
                    {
                        psmOut.SetSceneKey(_savedSceneKey ?? "");
                        psmOut.SetNextScene(string.IsNullOrEmpty(_savedNextScene) ? "Title" : _savedNextScene);
                    }
                }
                catch { }
                // 4.23.19：异常离场（别的 MOD 换场景/读档/抛异常）也要把连战、锦标赛、
                // 小队、暂停这些会话级状态清干净，否则下次进竞技场会带着残留跳过配置界面。
                ResetSessionFlags();
                ArenaData.ReleaseSpriteHandles();
                DestroyPlaceholder();
                MusicLocked = false;
                // 兜底：万一不是走 LeaveArena 离开的，也要把 GameOver 还给原版
                Plugin.SetGameOverHook(false);
                Plugin.SetSaveGuard(false);
                LeftCharacter = null;
                LeftWrapper = null;
                try { Patch_SmokeAlign.ResetCache(); } catch { }
                ArenaData.DestroyClones();
                ArenaData.Clear();
                SetTimeScale(1f);
            }
        }

        /// <summary>
        /// 清空「一次会话」级别的运行时状态：连战、锦标赛、小队、暂停、一次性词条。
        /// 正常离场（LeaveArena）与异常离场（别的 MOD 换场景/读档/抛异常）共用一份，
        /// 否则残留的 ChainActive/TournamentActive 会让下次进场在 WrapStartRound 里
        /// 直接 _startRequested = true，跳过配置界面（4.23.19 修）。
        /// </summary>
        private static void ResetSessionFlags()
        {
            Paused = false;
            InspectOpen = false;
            GunWaiting = false;
            ChainActive = false;
            SquadMatchActive = false;
            SquadPreview = false;
            SquadMatchTeamA = -1;
            SquadMatchTeamB = -1;
            TournamentActive = false;
            TPending = false;
            TChampion = null;
            _autoRunning = false;
            _settled = false;
            // 4.23.94：3 局 2 胜的续场窗口也是会话状态。残留的 SeriesPending 配着早已过期的
            // _seriesDeadline，会让下次进场后 ContinueSeriesIfDue 立刻强开下一场。
            SeriesPending = false;
            SeriesOver = false;
            _seriesDeadline = 0f;
            // 4.23.94：离场时把共享特效资产改回原样（补丁本身在离场后再也进不来）
            try { Patch_SmokeLeftPrefab.RestoreAll(); } catch { }
            ResetOnceSpecials();
            // 残留的 SkipConfigNext 会让下次进场直接开打、跳过配置界面（同 #8）
            SkipConfigNext = false;
            _startRequested = false;
            // 战斗内改词条的待应用队列也不许跨场残留
            _liveEdits.Clear();
            // 进行中的战报也不带出场（LastMatch 保留，回看上一局仍可用）
            MatchClear();
            _roundAt = 0f;
            StatGuardDisarm();
        }

        public static void EnterArena()
        {
            // 4.23.94：重入保护。EnterArena 末尾把 Phase 置回 None，而 LoadNewScene 还要几帧才生效，
            // 这段窗口里标题页仍满足「Title + Phase==None」，再按一次 P 或点标题页按钮就会第二次进来，
            // 把 _savedSceneKey 覆写成 "CricketArena"，原场景键从此永久丢失。
            if (Enabled || _inArenaSession) return;
            var psm = PlayerStatManagerData.Instance;
            if (psm == null) return;
            if (!Plugin.LomEntryReady())
            {
                ConfigStatus = "\u2060咖啡伴侣正在进行启动兼容检查，请稍候几秒再进入竞技场。";
                return;
            }
            // 只在竞技场期间接管 GameOver，避免和咖啡伴侣的 AI 陪伴补丁互相顶掉
            Plugin.SetGameOverHook(true);
            Plugin.SetSaveGuard(true);
            _inArenaSession = true;
            ResetOnceSpecials();
            // 4.23.94：这里以前写的是 NaN，于是离场「还原进场前倍速」那段永远是死代码、恒回 1×，
            // 把原版战斗加速设置吞掉。记下真实值（0 已由离场分支兜成 1f）。
            _heldTimeScale = Time.timeScale;
            ArenaUI_ResetUiState();
            _savedSceneKey = psm.CurrentSceneKey;
            _savedNextScene = psm.CurrentNextScene;
            _autoStart = false;
            _battlePrepared = false;
            LeftBuild = null;
            RightBuild = null;
            Phase = ArenaPhase.None;
            psm.SetSceneKey(SceneKey);
            psm.SetNextScene("Title");
            SceneController.Instance.LoadNewScene("Combat");
        }

        /// <summary>
        /// True while the arena itself pushed Time.timeScale to 0.
        /// Used to recover from an abnormal exit (exception / external scene change) without
        /// touching the vanilla game's own pause or cut-scene timeScale.
        /// </summary>
        public static bool TimeScaleOwned;
        /// <summary>进入竞技场之前的 Time.timeScale（离开时还原，NaN = 没记录）。</summary>
        private static float _heldTimeScale = float.NaN;

        public static void SetTimeScale(float value)
        {
            try { Time.timeScale = value; } catch { }
            TimeScaleOwned = value <= 0.0001f;
            // 4.23.16：游戏本体自己也会写 Time.timeScale = _currentSpeedTime（开/关面板、开战、角色面板），
            // 只改 timeScale 会被它改回去 —— 表现就是「2 倍速忽然掉回 1 倍」或「忽然超快」。
            // 两边一起写，谁后写都是同一个值，就不会打架。
            // 4.23.24：原版还有第二层 —— EnableSpeedTime(true) 用的是 _speedTime（默认 2f），
            // 所以两个字段都要写，否则原版加速开关一触发就直接变成硬编码的 2 倍。
            if (value > 0.0001f) SetVanillaSpeed(value);
        }

        /// <summary>
        /// 4.23.24：把原版的「当前倍速 _currentSpeedTime」和「加速目标值 _speedTime」一起写成 value。
        /// 只写前一个的话，原版一旦走到 EnableSpeedTime(true)（战斗加速开关每场战斗开始时按 PlayerPrefs
        /// 里持久保存的 System_CombatSpeedup 打开），就会拿 _speedTime 的 2f 覆盖回来 ——
        /// 这就是「打着打着忽然变快」的现成触发源。
        /// </summary>
        internal static void SetVanillaSpeed(float value)
        {
            var cm = CombatManager.Instance;
            if (cm == null) return;
            try { if (_speedField != null) _speedField.SetValue(cm, value); } catch { }
            try { if (_baseSpeedField != null) _baseSpeedField.SetValue(cm, value); } catch { }
        }

        public static void SilenceMusic()
        {
            try { if (SoundManager.Instance != null) SoundManager.Instance.StopMusic(); }
            catch { }
            MusicLocked = false;
        }

        /// <summary>
        /// 4.23.28：战斗音乐静音开关。选人界面与战斗场景都走 PlaySelectedMusic，
        /// 所以静音只需要在这里拦住播放（并且在打开静音的瞬间把正在放的停掉）。
        /// </summary>
        public static void SetMusicMuted(bool muted)
        {
            MusicMuted = muted;
            try { UiTheme.SaveSettings(); } catch { }
            if (muted)
            {
                SilenceMusic();
                Plugin.Log.LogInfo("[arena] music muted");
                ConfigStatus = "⁠战斗音乐：静音";
            }
            else
            {
                Plugin.Log.LogInfo("[arena] music unmuted");
                PlaySelectedMusic();
                ConfigStatus = "⁠战斗音乐：开启";
            }
        }

        private static void ClearArenaBackground()
        {
            try
            {
                var m = CombatManager.Instance;
                if (m == null) return;
                var bs = ArenaData.AccessTools_Field(typeof(CombatManager), "_backSprite")?.GetValue(m) as SpriteRenderer;
                var bi = ArenaData.AccessTools_Field(typeof(CombatManager), "_backImage")?.GetValue(m) as UnityEngine.UI.Image;
                if (bs != null) bs.sprite = null;
                if (bi != null) bi.sprite = null;
                if (LeftWrapper != null) LeftWrapper.gameObject.SetActive(false);
                if (m.PlayerAction?.Character != null) m.PlayerAction.Character.gameObject.SetActive(false);
                if (m.EnemyAction?.Character != null) m.EnemyAction.Character.gameObject.SetActive(false);
            }
            catch { }
        }

        public static void LeaveArena()
        {
            SceneVeil = false;
            NetGlue.OnLeaveArena();
            Plugin.SetGameOverHook(false);
            Plugin.SetSaveGuard(false);
            if (!Enabled && Phase == ArenaPhase.None) return;
            _leaveRequested = false;
            var psm = PlayerStatManagerData.Instance;
            if (psm != null)
            {
                psm.SetSceneKey(_savedSceneKey ?? "");
                psm.SetNextScene(string.IsNullOrEmpty(_savedNextScene) ? "Title" : _savedNextScene);
            }
            Enabled = false;
            Phase = ArenaPhase.None;
            _inArenaSession = false;
            ResetSessionFlags();
            ArenaUI_ResetUiState();
            MusicLocked = false;
            if (!float.IsNaN(_heldTimeScale))
            {
                // 还原进竞技场前的倍速；但原版暂停（0）不还原，避免离开后卡在冻结状态
                float back = _heldTimeScale > 0.0001f ? _heldTimeScale : 1f;
                _heldTimeScale = float.NaN;
                SetTimeScale(back);
            }
            else SetTimeScale(1f);
            LeftCharacter = null;
            LeftWrapper = null;
            DestroyPlaceholder();
            ArenaData.ReleaseSpriteHandles();
            try { Patch_SmokeAlign.ResetCache(); } catch { }
            // 离开时把输入法关掉，避免影响原版/其他 MOD 的文本框
            try { UnityEngine.Input.imeCompositionMode = UnityEngine.IMECompositionMode.Off; } catch { }
            SilenceMusic();
            ClearArenaBackground();
            try
            {
                if (Plugin.Instance != null) Plugin.Instance.StartCoroutine(LeaveToTitle());
                else SceneController.Instance.LoadNewScene("Title");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] leave to title failed: " + e.Message);
                try { SceneController.Instance.LoadNewScene("Title"); } catch { }
            }
        }

        /// <summary>
        /// 离开竞技场回标题：先把残留的 Loading1/Loading 场景卸掉再切场景（4.21.3）。
        /// 原版 LoadScene("Title") 又会叠加一个 Loading1，而 TitleManager.Start() 的
        /// UnloadLoading() 只按名字卸一个副本；一旦同时存在两份 Loading1，就会剩下一份
        /// 把标题画面永久盖在「讀取中」上。
        /// </summary>
        private static IEnumerator LeaveToTitle()
        {
            yield return CleanupLoadingScenes("before-title");
            try { SceneController.Instance.LoadNewScene("Title"); }
            catch (Exception e) { Plugin.Log.LogWarning("[arena] load title failed: " + e.Message); }
            // TitleManager.Start() 自己会 UnloadLoading()；等它跑完，再把仍残留的副本清掉。
            for (int i = 0; i < 4; i++) yield return new WaitForSecondsRealtime(0.35f);
            yield return CleanupLoadingScenes("after-title");
        }

        private static IEnumerator CleanupLoadingScenes(string tag)
        {
            // 注意：不能在带 catch 的 try 里 yield（CS1626），所以先收集再逐个卸。
            var targets = new System.Collections.Generic.List<UnityEngine.SceneManagement.Scene>();
            try
            {
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    var sc = SceneManager.GetSceneAt(i);
                    if (sc.name == "Loading1" || sc.name == "Loading") targets.Add(sc);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] cleanup loading failed (" + tag + "): " + e.Message);
                yield break;
            }
            foreach (var sc in targets)
            {
                Plugin.Log.LogInfo("[arena] unload leftover " + sc.name + " (" + tag + ")");
                yield return SceneManager.UnloadSceneAsync(sc, UnloadSceneOptions.UnloadAllEmbeddedSceneObjects);
            }
            try
            {
                var lf = ArenaData.AccessTools_Field(typeof(SceneController), "_currentLoadingScene");
                if (lf != null) lf.SetValue(SceneController.Instance, "");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[arena] reset loading field failed (" + tag + "): " + e.Message); }
            if (targets.Count > 0) Plugin.Log.LogInfo("[arena] 清理 Loading 场景 " + targets.Count + " 个（" + tag + "）");
        }

        /// <summary>释放竞技场用的关卡占位实例（每次进入都会新建一个）。</summary>
        private static void DestroyPlaceholder()
        {
            try
            {
                if (_placeholder != null) UnityEngine.Object.Destroy(_placeholder);
            }
            catch { }
            _placeholder = null;
        }

        public static void CaptureHp()
        {
            try
            {
                var m = CombatManager.Instance;
                if (m == null) return;
                if (m.PlayerAction?.Stat?.Data != null && m.PlayerAction.Stat.Data.CurrentHealth > 0)
                    LastLeftHp = m.PlayerAction.Stat.Data.CurrentHealth;
                if (m.EnemyAction?.Stat?.Data != null && m.EnemyAction.Stat.Data.CurrentHealth > 0)
                    LastRightHp = m.EnemyAction.Stat.Data.CurrentHealth;
            }
            catch { }
        }

        public static void BeginChain()
        {
            if (ChainLeft.Count == 0 || ChainRight.Count == 0) return;
            ChainActive = true;
            ChainBattleId++;
            _resolvedBattleId = 0;
            foreach (var b in ChainLeft) { b.CarryHealth = -1; b.CarryStamina = -1; }
            foreach (var b in ChainRight) { b.CarryHealth = -1; b.CarryStamina = -1; }
            LastLeftHp = -1;
            LastRightHp = -1;
            _chainLeftSnapshot = ChainLeft.ConvertAll(x => x != null ? x.Clone() : null);
            _chainRightSnapshot = ChainRight.ConvertAll(x => x != null ? x.Clone() : null);
            _chainLeftPos = 0;
            _chainRightPos = 0;
            LeftBuild = ChainLeft[0];
            RightBuild = ChainRight[0];
        }

        /// <summary>
        /// 锦标赛中途改了人物 / 天赋 / 词条 / 助战时，把当前两边配置写回对阵表，
        /// 让这些改动带进后面几场（否则 Bracket.Teams 里还是开局那份配置）。
        /// </summary>
        private static void SyncTournamentBuildsIfNeeded()
        {
            try
            {
                if (!TournamentActive || Bracket == null || Bracket.Current == null) return;
                // 注意：锦标赛每场开始前 TMatchStarted 就会被置 true（BeginTournamentMatch 里），
                // 所以这里不能拿它当「比赛已开打」的判据 —— 否则配置界面里改的天赋/词条永远写不回去，
                // 晋级下一轮时就退回开局那份配置（4.23.1 修）。
                if (SquadMatchActive || SquadPreview) return;   // 小队模式有自己的排序逻辑，不掺和
                SyncMatchBuilds(Bracket, Bracket.Current);
                Plugin.Log.LogInfo("[tour] 已把当前配置写回对阵表：" + Bracket.TeamName(Bracket.Current.A)
                    + " vs " + Bracket.TeamName(Bracket.Current.B));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[tour] sync build failed: " + e.Message); }
        }

        public static void RequestStart()
        {
            _startRequested = true;
            if (!NetSession.Live) SyncTournamentBuildsIfNeeded();
            BarHidden = false;
            // 4.29.1：点了「开战」没反应时，看这一行日志就知道停在哪个状态。
            if (TournamentActive)
                Plugin.Log.LogInfo("[tour] start request: phase=" + Phase + " squadPreview=" + SquadPreview
                    + " chainMode=" + ChainMode + " pending=" + TPending + " started=" + TMatchStarted
                    + " series=" + TMatchSeries + " score=" + TMatchLeftWins + ":" + TMatchRightWins);
            // 小队对战前的配置界面：点「开战」才真正开始连战（首战用配置里可能改过的第一名）
            if (SquadPreview)
            {
                if (TournamentActive && Bracket != null && Bracket.Current != null
                    && (ChainLeft == null || ChainLeft.Count == 0 || ChainRight == null || ChainRight.Count == 0))
                {
                    // 4.29.1：名单被上一局的收尾清空时别拿空队列开打，照对阵表重新装一遍再点。
                    Plugin.Log.LogWarning("[tour] 开战时小队名单是空的，按对阵表重新装这一场");
                    BeginTournamentMatch();
                    return;
                }
                SquadPreview = false;
                // 预览里的改动（含「排序」）直接写在队列成员上，这里不再回写首名，
                // 否则排序后的第一位会被预览前的旧引用覆盖。
                BeginChain();
                PersistSquadOrder();
                Plugin.Log.LogInfo("[tour] squad start L=" + ChainLeft.Count + " R=" + ChainRight.Count
                    + " 顺序：" + ChainOrderText(ChainLeft) + " vs " + ChainOrderText(ChainRight));
            }
            // 赵活只能放左侧：万一从旧方案/旧配置里带进来了，开战前纠正
            if (RightBuild != null && RightBuild.CharId == ArenaData.PlayerKey && !NetSession.Live)
            {
                var alt = ArenaData.Characters.FirstOrDefault(c => c.Key != ArenaData.PlayerKey);
                if (alt != null)
                {
                    RightBuild = ArenaData.NewBuild(alt.Key);
                    Plugin.Log.LogInfo("[arena] 赵活被纠正回左侧（右方换成 " + alt.Name + "）");
                }
            }
            bool seriesInProgress = SeriesTarget > 1 && !SeriesOver && (LeftWins > 0 || RightWins > 0);
            Plugin.Log.LogInfo("[arena] start series target=" + SeriesTarget + " L=" + LeftWins + " R=" + RightWins + " over=" + SeriesOver);
            if (AdjustingSeries || seriesInProgress)
            {
                AdjustingSeries = false;
                SeriesPending = false;
                SeriesOver = false;
                Plugin.Log.LogInfo("[arena] resume series target=" + SeriesTarget + " L=" + LeftWins + " R=" + RightWins);
                SetTimeScale(1f);
                return;
            }
            LeftWins = 0;
            RightWins = 0;
            SeriesPending = false;
            SeriesOver = false;
            SetTimeScale(1f);
        }

        public static void ContinueSeriesNow()
        {
            SeriesPending = false;
            _autoStart = true;
            SkipConfigNext = true;
            _rematchPending = true;
            _battlePrepared = false;
            ReloadCombat();
            _autoStart = true;
            SkipConfigNext = true;
            _rematchPending = true;
        }

        public static void AdjustSeries()
        {
            SeriesPending = false;
            AdjustingSeries = true;
            _autoStart = false;
            SkipConfigNext = false;
            _battlePrepared = false;
            Phase = ArenaPhase.None;
            ReloadCombat();
        }

        public static void RequestLeave()
        {
            _leaveRequested = true;
        }

        public static void Rematch()
        {
            if (!TournamentActive) TChampion = null;
            Plugin.Log.LogInfo("[arena] rematch");
            _autoStart = true;
            SkipConfigNext = true;
            _rematchPending = true;
            _battlePrepared = false;
            ReloadCombat();
            _autoStart = true;
            SkipConfigNext = true;
            _rematchPending = true;
        }

        public static void ChangeBuild()
        {
            if (!TournamentActive) TChampion = null;
            // 4.29.19：回到配置界面时顺手看一眼自定义内容有没有改过。
            ArenaData.ReloadIfChanged();
            // 锦标赛进行中：暂停「几秒后自动开下一场」，否则玩家正在换人 / 加词条 / 换助战时
            // 会被强制拉进下一场（界面停在旧状态、赛事看起来卡死）。改完按「继续锦标赛」即可。
            if (TournamentActive)
            {
                TPending = false;
                Plugin.Log.LogInfo("[tour] 配置界面打开，暂停自动开下一场");
            }
            ChainActive = false;
            // 4.29.1：锦标赛小队赛打到一半时换配置，不能把 SquadMatchActive 清掉 ——
            // 清掉之后这一场打完没人认领结果（TrySquadBo3 / FinishSquadMatch 都不走），
            // 赛事就停在这两支队伍上再也推进不下去。
            if (!(TournamentActive && SquadMatchActive)) SquadMatchActive = false;
            SquadPreview = false;
            _chainLeftSnapshot = null;
            _chainRightSnapshot = null;
            _autoStart = false;
            _battlePrepared = false;
            NetResult = false;
            Phase = ArenaPhase.Configuring;
            ReloadCombat();
        }

        /// <summary>4.29.11：两边在结果窗里选了同一样之后往下走（由 NetSession.TryNextAgree 调用）。
        /// again=true：回配置界面后自动再请求一次开战；false：回配置界面等玩家自己改完再点。</summary>
        public static void NetAfterResult(bool again)
        {
            Plugin.Log.LogInfo("[net] after result -> " + (again ? "rematch" : "config"));
            NetResult = false;
            _settled = false;
            _autoStart = false;
            _battlePrepared = false;
            try
            {
                if (again) ConfigStatus = "\u2060两边都同意再战：正在重开一局…";
                else ConfigStatus = "\u2060两边都同意调整：换个人物、改改数值，再点「请求开战」";
            }
            catch { }
            ChangeBuild();
        }

        public static void ChangeBuildOld()
        {
            Plugin.Log.LogInfo("[arena] change build requested");
            _autoStart = false;
            _battlePrepared = false;
            ReloadCombat();
        }

        private static void ReloadCombat()
        {
            Phase = ArenaPhase.None;
            Paused = false;
            InspectOpen = false;
            GunWaiting = false;
            MusicLocked = false;
            _autoRunning = false;
            SetTimeScale(1f);
            var psm = PlayerStatManagerData.Instance;
            if (psm == null)
            {
                Plugin.Log.LogError("[arena] 换场失败：PlayerStatManagerData 不可用");
                return;
            }
            psm.SetSceneKey(SceneKey);
            psm.SetNextScene("Title");
            if (SceneController.Instance == null)
            {
                Plugin.Log.LogError("[arena] 换场失败：SceneController 不可用");
                return;
            }
            SceneController.Instance.LoadNewScene("Combat");
        }

        /// <summary>4.23.54：当前会放哪首（给界面显示用）。</summary>
        public static string MusicPickLabel()
        {
            if (MusicMuted) return "静音";
            if (MusicRandom) return "随机";
            var m = ArenaData.GetMusic(MusicIndex);
            return m != null ? m.Name : "关卡默认";
        }

        /// <summary>4.23.54：随机曲目开关；打开后每场开打前重新抽一首。</summary>
        public static void SetMusicRandom(bool on)
        {
            MusicRandom = on;
            _musicRandPick = -1;
            try { UiTheme.SaveSettings(); } catch { }
            try { PlaySelectedMusic(); } catch { }
            ConfigStatus = "\u2060战斗音乐：" + MusicPickLabel();
            Plugin.Log.LogInfo("[arena] music random = " + (on ? "on" : "off"));
        }

        /// <summary>4.23.54：下一场重新抽（每场开打时调）。</summary>
        public static void RerollMusicRandom()
        {
            _musicRandPick = -1;
        }

        private static string MusicPoolPath => System.IO.Path.Combine(Plugin.DataDir, "music_pool.txt");
        private static string ScenePoolPath => System.IO.Path.Combine(Plugin.DataDir, "scene_pool.txt");

        /// <summary>4.23.59：随机池只在第一次用到时读盘（文件不存在 = 全部参与）。</summary>
        public static void EnsurePoolsLoaded()
        {
            if (_poolsLoaded) return;
            _poolsLoaded = true;
            LoadPool(MusicPoolPath, MusicPoolKeys);
            LoadPool(ScenePoolPath, ScenePoolKeys);
        }

        private static void LoadPool(string path, List<string> into)
        {
            into.Clear();
            try
            {
                if (!System.IO.File.Exists(path)) return;
                foreach (var line in System.IO.File.ReadAllLines(path))
                {
                    string s = (line ?? "").Trim();
                    if (s.Length > 0 && !into.Contains(s)) into.Add(s);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] pool read failed " + path + ": " + e.Message);
            }
        }

        private static void SavePool(string path, List<string> keys)
        {
            try
            {
                System.IO.Directory.CreateDirectory(Plugin.DataDir);
                System.IO.File.WriteAllLines(path, keys.ToArray());
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] pool write failed " + path + ": " + e.Message);
            }
        }

        /// <summary>4.23.70：随机曲目「方案」——把当前随机池存成有名字的一套。</summary>
        public sealed class MusicPoolScheme
        {
            public string Name = "";
            public readonly List<string> Keys = new List<string>();
        }

        public static readonly List<MusicPoolScheme> MusicSchemes = new List<MusicPoolScheme>();
        public static int MusicSchemeIndex = -1;   // -1 = 手动池（不吃方案）
        private static bool _musicSchemesLoaded;

        private static string MusicSchemePath => System.IO.Path.Combine(Plugin.DataDir, "music_schemes.txt");

        public static void EnsureMusicSchemes()
        {
            if (_musicSchemesLoaded) return;
            _musicSchemesLoaded = true;
            MusicSchemes.Clear();
            try
            {
                if (!System.IO.File.Exists(MusicSchemePath)) return;
                foreach (var line in System.IO.File.ReadAllLines(MusicSchemePath))
                {
                    string raw = (line ?? "").Trim();
                    if (raw.Length == 0) continue;
                    int tab = raw.IndexOf('\t');
                    string nm = tab < 0 ? raw : raw.Substring(0, tab);
                    string rest = tab < 0 ? "" : raw.Substring(tab + 1);
                    var sc = new MusicPoolScheme { Name = nm.Trim() };
                    foreach (var k in rest.Split(','))
                    {
                        string key = (k ?? "").Trim();
                        if (key.Length > 0 && !sc.Keys.Contains(key)) sc.Keys.Add(key);
                    }
                    MusicSchemes.Add(sc);
                }
                Plugin.Log.LogInfo("[arena] music schemes loaded " + MusicSchemes.Count);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[arena] music schemes read failed: " + e.Message); }
        }

        public static void SaveMusicSchemes()
        {
            try
            {
                System.IO.Directory.CreateDirectory(Plugin.DataDir);
                var lines = new List<string>();
                foreach (var sc in MusicSchemes)
                    lines.Add(sc.Name + "\t" + string.Join(",", sc.Keys.ToArray()));
                System.IO.File.WriteAllLines(MusicSchemePath, lines.ToArray());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[arena] music schemes write failed: " + e.Message); }
        }

        /// <summary>把当前随机池存成方案；池是「全部」时按全量曲目存。</summary>
        public static void SaveMusicScheme(string name)
        {
            EnsureMusicSchemes();
            string nm = (name ?? "").Trim();
            if (nm.Length == 0) nm = "方案" + (MusicSchemes.Count + 1);
            var keys = new List<string>();
            if (MusicPoolAll)
            {
                foreach (var m in ArenaData.Musics) if (m != null) keys.Add(m.Key);
            }
            else keys.AddRange(MusicPoolKeys);
            int idx = MusicSchemes.FindIndex(x => x != null && x.Name == nm);
            if (idx >= 0)
            {
                MusicSchemes[idx].Keys.Clear();
                MusicSchemes[idx].Keys.AddRange(keys);
            }
            else
            {
                var sc = new MusicPoolScheme { Name = nm };
                sc.Keys.AddRange(keys);
                MusicSchemes.Add(sc);
                idx = MusicSchemes.Count - 1;
            }
            MusicSchemeIndex = idx;
            SaveMusicSchemes();
            ConfigStatus = "\u2060随机曲目方案「" + nm + "」已保存（" + keys.Count + " 首）";
            Plugin.Log.LogInfo("[arena] music scheme saved " + nm + " keys=" + keys.Count);
        }

        /// <summary>套用方案：把方案里的曲目写进随机池（并关掉「全部」）。</summary>
        public static void ApplyMusicScheme(int idx)
        {
            EnsureMusicSchemes();
            if (idx < 0 || idx >= MusicSchemes.Count) return;
            var sc = MusicSchemes[idx];
            MusicSchemeIndex = idx;
            MusicPoolKeys.Clear();
            MusicPoolKeys.AddRange(sc.Keys);
            MusicPoolAll = MusicPoolKeys.Count == 0;
            SavePool(MusicPoolPath, MusicPoolKeys);
            ConfigStatus = "\u2060已套用随机曲目方案「" + sc.Name + "」：" + MusicPoolSizeLabel();
            Plugin.Log.LogInfo("[arena] music scheme apply " + sc.Name + " size=" + MusicPoolKeys.Count);
        }

        public static void DeleteMusicScheme(int idx)
        {
            EnsureMusicSchemes();
            if (idx < 0 || idx >= MusicSchemes.Count)
            {
                ConfigStatus = "\u2060先点一个方案，再点「删方案」";
                return;
            }
            string nm = MusicSchemes[idx].Name;
            MusicSchemes.RemoveAt(idx);
            if (MusicSchemeIndex >= MusicSchemes.Count) MusicSchemeIndex = MusicSchemes.Count - 1;
            SaveMusicSchemes();
            ConfigStatus = "\u2060已删除随机曲目方案「" + nm + "」（随机池没变）";
            Plugin.Log.LogInfo("[arena] music scheme deleted " + nm);
        }

        public static bool MusicPoolAllows(string key)
        {
            EnsurePoolsLoaded();
            if (MusicPoolAll) return true;
            return !string.IsNullOrEmpty(key) && MusicPoolKeys.Contains(key);
        }

        public static bool ScenePoolAllows(string name)
        {
            EnsurePoolsLoaded();
            if (ScenePoolAll) return true;
            return !string.IsNullOrEmpty(name) && ScenePoolKeys.Contains(name);
        }

        /// <summary>4.23.59：把一首曲踢出 / 放回随机池（allKeys = 曲库里所有 Key）。</summary>
        public static void ToggleMusicPool(string key, List<string> allKeys)
        {
            EnsurePoolsLoaded();
            if (string.IsNullOrEmpty(key) || allKeys == null || allKeys.Count == 0) return;
            if (MusicPoolAll)
            {
                MusicPoolAll = false;
                MusicPoolKeys.Clear();
                MusicPoolKeys.AddRange(allKeys);
            }
            if (MusicPoolKeys.Contains(key)) MusicPoolKeys.Remove(key);
            else MusicPoolKeys.Add(key);
            int have = 0;
            for (int i = 0; i < allKeys.Count; i++) if (MusicPoolKeys.Contains(allKeys[i])) have++;
            if (have >= allKeys.Count)
            {
                MusicPoolAll = true;
                MusicPoolKeys.Clear();
            }
            SavePool(MusicPoolPath, MusicPoolKeys);
            _musicRandPick = -1;
            try { UiTheme.SaveSettings(); } catch { }
            ConfigStatus = "\u2060随机曲目池：" + MusicPoolSizeLabel();
            Plugin.Log.LogInfo("[arena] music pool all=" + (MusicPoolAll ? "1" : "0") + " size=" + MusicPoolKeys.Count);
        }

        /// <summary>4.23.59：把一个背景踢出 / 放回随机池。</summary>
        public static void ToggleScenePool(string name, List<string> allNames)
        {
            EnsurePoolsLoaded();
            if (string.IsNullOrEmpty(name) || allNames == null || allNames.Count == 0) return;
            if (ScenePoolAll)
            {
                ScenePoolAll = false;
                ScenePoolKeys.Clear();
                ScenePoolKeys.AddRange(allNames);
            }
            if (ScenePoolKeys.Contains(name)) ScenePoolKeys.Remove(name);
            else ScenePoolKeys.Add(name);
            int have = 0;
            for (int i = 0; i < allNames.Count; i++) if (ScenePoolKeys.Contains(allNames[i])) have++;
            if (have >= allNames.Count)
            {
                ScenePoolAll = true;
                ScenePoolKeys.Clear();
            }
            SavePool(ScenePoolPath, ScenePoolKeys);
            _sceneRandPick = null;
            if (SceneRandom) RerollSceneRandom();
            try { UiTheme.SaveSettings(); } catch { }
            ConfigStatus = "\u2060随机背景池：" + ScenePoolSizeLabel();
            Plugin.Log.LogInfo("[arena] scene pool all=" + (ScenePoolAll ? "1" : "0") + " size=" + ScenePoolKeys.Count);
            if (!Fighting) ApplySceneVisuals(CombatManager.Instance);
        }

        public static void ResetMusicPool()
        {
            EnsurePoolsLoaded();
            MusicPoolAll = true;
            MusicPoolKeys.Clear();
            SavePool(MusicPoolPath, MusicPoolKeys);
            _musicRandPick = -1;
            try { UiTheme.SaveSettings(); } catch { }
            ConfigStatus = "\u2060随机曲目池：全部 " + ArenaData.Musics.Count + " 首";
            Plugin.Log.LogInfo("[arena] music pool reset to all");
        }

        public static void ResetScenePool()
        {
            EnsurePoolsLoaded();
            ScenePoolAll = true;
            ScenePoolKeys.Clear();
            SavePool(ScenePoolPath, ScenePoolKeys);
            _sceneRandPick = null;
            if (SceneRandom) RerollSceneRandom();
            try { UiTheme.SaveSettings(); } catch { }
            ConfigStatus = "\u2060随机背景池：全部背景";
            Plugin.Log.LogInfo("[arena] scene pool reset to all");
            if (!Fighting) ApplySceneVisuals(CombatManager.Instance);
        }

        public static string MusicPoolSizeLabel()
        {
            int total = ArenaData.Musics.Count;
            if (MusicPoolAll) return "全部 " + total + " 首";
            int on = 0;
            for (int i = 0; i < total; i++)
            {
                var m = ArenaData.Musics[i];
                if (m != null && MusicPoolAllows(m.Key)) on++;
            }
            return on + " / " + total + " 首";
        }

        public static string ScenePoolSizeLabel()
        {
            int total = 0, on = 0;
            foreach (var s in ArenaData.Scenes)
            {
                if (s == null || s.AddressKey != null || string.IsNullOrEmpty(s.Name)) continue;
                total++;
                if (ScenePoolAllows(s.Name)) on++;
            }
            if (ScenePoolAll) return "全部 " + total + " 个";
            return on + " / " + total + " 个";
        }

        /// <summary>4.23.59：随机曲目候选（池子空了就退回全部，避免一首都不放）。</summary>
        private static List<int> MusicPoolCandidates()
        {
            var all = new List<int>();
            var pick = new List<int>();
            for (int i = 0; i < ArenaData.Musics.Count; i++)
            {
                var m = ArenaData.Musics[i];
                if (m == null) continue;
                all.Add(i);
                if (MusicPoolAllows(m.Key)) pick.Add(i);
            }
            return pick.Count > 0 ? pick : all;
        }

        /// <summary>4.23.55：本场实际用的背景名（随机时用抽到的那个）。</summary>
        public static string EffectiveSceneName()
        {
            if (SceneRandom && !string.IsNullOrEmpty(_sceneRandPick)) return _sceneRandPick;
            return SceneLevelName;
        }

        /// <summary>4.23.55：当前会放哪个背景（给界面显示用）。</summary>
        public static string ScenePickLabel()
        {
            if (SceneRandom) return "随机";
            var sc = ArenaData.GetScene(SceneLevelName);
            if (sc == null) return "默认";
            return string.IsNullOrEmpty(sc.Desc) ? sc.Name : sc.Desc;
        }

        /// <summary>4.23.55：随机背景开关；打开后每场开打前重新抽一个。</summary>
        public static void SetSceneRandom(bool on)
        {
            SceneRandom = on;
            _sceneRandPick = null;
            try { UiTheme.SaveSettings(); } catch { }
            if (on) RerollSceneRandom();
            ConfigStatus = "\u2060对战背景：" + (on ? "随机（每场重抽一个）" : ScenePickLabel());
            Plugin.Log.LogInfo("[arena] scene random = " + (on ? "on" : "off"));
            if (!Fighting) ApplySceneVisuals(CombatManager.Instance);
        }

        /// <summary>4.23.55：抽一个背景（每场开打时调）。</summary>
        public static void RerollSceneRandom()
        {
            _sceneRandPick = null;
            if (!SceneRandom) return;
            var all = new List<string>();
            var pool = new List<string>();
            foreach (var s in ArenaData.Scenes)
            {
                if (s == null || s.AddressKey != null || string.IsNullOrEmpty(s.Name)) continue;
                all.Add(s.Name);
                if (ScenePoolAllows(s.Name)) pool.Add(s.Name);
            }
            if (pool.Count == 0) pool = all;
            if (pool.Count == 0) return;
            _sceneRandPick = pool[UnityEngine.Random.Range(0, pool.Count)];
            Plugin.Log.LogInfo("[arena] scene random pick = " + _sceneRandPick + " pool=" + pool.Count + "/" + all.Count);
        }

        public static void PlaySelectedMusic()
        {
            if (MusicMuted)
            {
                // 4.23.28：静音时连「关卡默认音乐」也不放，避免进战斗又被原版拉起来
                SilenceMusic();
                return;
            }
            try
            {
                AllowMusicChange = true;
                try
                {
                    int playIndex = MusicIndex;
                    if (MusicRandom && ArenaData.Musics.Count > 0)
                    {
                        // 4.23.59：只在随机池里抽；池子空了退回全部
                        var cand = MusicPoolCandidates();
                        bool ok = _musicRandPick >= 0 && _musicRandPick < ArenaData.Musics.Count && cand.Contains(_musicRandPick);
                        if (!ok) _musicRandPick = cand.Count > 0 ? cand[UnityEngine.Random.Range(0, cand.Count)] : -1;
                        if (_musicRandPick >= 0) playIndex = _musicRandPick;
                    }
                    var music = ArenaData.GetMusic(playIndex);
                    if (music != null && SoundManager.Instance != null)
                    {
                        SoundManager.Instance.PlayMusic(music.Key);
                        Plugin.Log.LogInfo("[arena] music -> " + music.Key + " (" + music.Name + ")");
                        return;
                    }
                    var scene = ArenaData.GetScene(EffectiveSceneName());
                    if (scene?.Level?.MusicData != null && SoundManager.Instance != null)
                        SoundManager.Instance.PlayMusic(scene.Level.MusicData.Key);
                }
                finally
                {
                    AllowMusicChange = false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] music failed: " + e.Message);
            }
        }

        public static void CycleVariant(bool isLeft)
        {
            var build = isLeft ? LeftBuild : RightBuild;
            var info = ArenaData.GetCharacter(build?.CharId);
            if (info == null || info.VariantCount <= 1) return;
            var group = new List<CharacterInfo>();
            foreach (var c in ArenaData.Characters)
                if (c.BaseName == info.BaseName) group.Add(c);
            group.Sort((a, b) => a.VariantIndex.CompareTo(b.VariantIndex));
            int idx = group.FindIndex(c => c.Key == info.Key);
            var next = group[(idx + 1) % group.Count];
            if (isLeft) LeftBuild = ArenaData.NewBuild(next.Key);
            else RightBuild = ArenaData.NewBuild(next.Key);
            ArenaOverlay.MarkDirty();
            Plugin.Log.LogInfo("[arena] variant -> " + next.Key);
        }

        public static void ApplyDefaults()
        {
            if (_defaultsApplied) return;
            _defaultsApplied = true;
            try
            {
                string bg = Plugin.DefaultBackground?.Value;
                if (!string.IsNullOrEmpty(bg) && ArenaData.GetScene(bg) != null) SceneLevelName = bg;
                string mus = Plugin.DefaultMusic?.Value;
                if (!string.IsNullOrEmpty(mus))
                {
                    int idx = ArenaData.Musics.FindIndex(x => x.Key == mus);
                    if (idx >= 0) MusicIndex = idx;
                }
                Plugin.Log.LogInfo($"[arena] defaults bg={SceneLevelName} music={MusicIndex}");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[arena] defaults failed " + e.Message); }
        }

        public static void SaveCurrentAsDefault()
        {
            try
            {
                Plugin.DefaultBackground.Value = SceneLevelName ?? "";
                var m = ArenaData.GetMusic(MusicIndex);
                Plugin.DefaultMusic.Value = m != null ? m.Key : "";
                Plugin.Instance.Config.Save();
                Plugin.Log.LogInfo("[arena] saved defaults bg=" + Plugin.DefaultBackground.Value + " music=" + Plugin.DefaultMusic.Value);
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("[arena] save defaults failed " + e.Message); }
        }

        public static void SetDefaultBackground(string name)
        {
            if (Plugin.DefaultBackground == null) return;
            Plugin.DefaultBackground.Value = name ?? "";
            Plugin.Instance.Config.Save();
            Plugin.Log.LogInfo("[arena] default background -> " + name);
        }

        public static void SetDefaultMusic(int index)
        {
            if (Plugin.DefaultMusic == null) return;
            var m = ArenaData.GetMusic(index);
            Plugin.DefaultMusic.Value = m != null ? m.Key : "";
            Plugin.Instance.Config.Save();
            Plugin.Log.LogInfo("[arena] default music -> " + (m?.Key ?? ""));
        }

        public static string DefaultBackgroundName => Plugin.DefaultBackground?.Value ?? "";

        public static string DefaultMusicKey => Plugin.DefaultMusic?.Value ?? "";

        public static int DefaultMusicIndex
        {
            get
            {
                string key = DefaultMusicKey;
                if (string.IsNullOrEmpty(key)) return -1;
                return ArenaData.Musics.FindIndex(x => x.Key == key);
            }
        }

        public class WeaponFxProbe : MonoBehaviour
        {
            private float _next;
            private float _until;
            private void LateUpdate()
            {
                try
                {
                    if (!ArenaRuntime.KeyActive || !ArenaRuntime.Fighting) return;
                    var m = CombatManager.Instance;
                    if (m?.PlayerAction == null) return;
                    var ar = m.PlayerAction.CurrentActionResult;
                    if (ar != null && ar.Action == CombatActionType.暗器) _until = Time.realtimeSinceStartup + 3f;
                    if (Time.realtimeSinceStartup > _until) return;
                    if (Time.realtimeSinceStartup < _next) return;
                    _next = Time.realtimeSinceStartup + 0.1f;
                    DiagTrace("fxprobe begin " + ar.ResultType);
                    int n = 0;
                    foreach (var t in GetComponentsInChildren<Transform>(true))
                    {
                        var sr = t.GetComponent<SpriteRenderer>();
                        var ps = t.GetComponent<ParticleSystem>();
                        if (sr == null && ps == null) continue;
                        DiagTrace("fx " + t.name + " active=" + t.gameObject.activeInHierarchy
                            + " lp=" + t.localPosition.ToString("0.00")
                            + " ls=" + t.localScale.ToString("0.00")
                            + " sr=" + (sr != null) + " ps=" + (ps != null)
                            + " sprite=" + (sr?.sprite != null ? sr.sprite.name : "-"));
                        if (++n >= 40) break;
                    }
                }
                catch { }
            }
        }

        public class MirrorWeaponFx : MonoBehaviour
        {
            private float _nextLog;
            private void LateUpdate()
            {
                if (!ArenaRuntime.KeyActive || !ArenaRuntime.Fighting) return;
                foreach (var t in GetComponentsInChildren<Transform>(true))
                {
                    if (t == transform) continue;
                    string n = t.name.ToLowerInvariant();
                    if (!(n.Contains("weapon") || n.Contains("knife") || n.Contains("dagger") || n.Contains("fly") || n.Contains("trail"))) continue;
                    var lp = t.localPosition;
                    t.localPosition = new Vector3(-lp.x, -lp.y, lp.z);
                    var sc = t.localScale;
                    sc.x = -Mathf.Abs(sc.x);
                    t.localScale = sc;
                    if (Time.realtimeSinceStartup > _nextLog)
                    {
                        _nextLog = Time.realtimeSinceStartup + 2f;
                        Plugin.Log.LogInfo("[mirrorfx] " + t.name + " lp=" + lp);
                    }
                }
            }
        }

        private static void TryPlayerWeaponAnim(CombatCharacterController left, CombatCharacterController right)
        {
            try
            {
                if (left == null) return;
                if (left is CombatPlayerController || left is CombatPlayerRootController) return;
                AnimationClip playerClip = null;
                foreach (var c in Resources.FindObjectsOfTypeAll<AnimationClip>())
                    if (c != null && c.name == "CombatPlayer_Weapon_1") { playerClip = c; break; }
                if (playerClip == null) { Plugin.Log.LogInfo("[anim] player weapon clip not loaded"); return; }
                var an = left.GetComponentInChildren<Animator>();
                if (an == null || an.runtimeAnimatorController == null) return;
                var src = an.runtimeAnimatorController;
                var ov = new AnimatorOverrideController(src);
                int n = 0;
                foreach (var c in src.animationClips)
                    if (c != null && c.name.IndexOf("Weapon", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    { ov[c.name] = playerClip; n++; }
                if (n > 0)
                {
                    an.runtimeAnimatorController = ov;
                    Plugin.Log.LogInfo("[anim] left weapon clips overridden=" + n);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[anim] override failed " + e.Message); }
        }

        private static void SetRightPosition(CombatCharacterController left, CombatCharacterController right)
        {
            try
            {
                var f = ArenaData.AccessTools_Field(typeof(CombatCharacterController), "_rightPosition");
                if (f == null) return;
                if (left != null) f.SetValue(left, false);
                if (right != null) f.SetValue(right, true);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[vfx] rightPosition " + e.Message); }
        }

        public static void SetCharactersVisible(bool on)
        {
            try
            {
                var m = CombatManager.Instance;
                if (m == null) return;
                foreach (var ctl in new[] { m.PlayerAction, m.EnemyAction })
                {
                    var ch = ctl?.Character;
                    if (ch == null) continue;
                    foreach (var sr in ch.GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = on;
                }
            }
            catch { }
        }

        public static void ApplySceneVisuals(CombatManager manager)
        {
            try
            {
                var scene = ArenaData.GetScene(EffectiveSceneName());
                if (scene == null)
                {
                    Plugin.Log.LogInfo("[arena] scene request=" + SceneLevelName + " (none)");
                    return;
                }
                if (scene.Back != null)
                {
                    ApplyBack(manager, scene.Back);
                    Plugin.Log.LogInfo("[arena] scene -> " + scene.Name + " (" + scene.Desc + ")");
                    return;
                }
                string want = scene.Name;
                ArenaData.EnsureBack(scene, sp =>
                {
                    // 4.23.94：异步背景可能晚到，还可能晚于换场景 —— 只给当前场景上背景。
                    if (sp == null || !Enabled) return;
                    if (EffectiveSceneName() != want) return;
                    ApplyBack(CombatManager.Instance, sp);
                });
                Plugin.Log.LogInfo("[arena] scene loading -> " + scene.Name + " (" + scene.Desc + ")");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] scene visuals failed: " + e.Message);
            }
        }

        private static void ApplyBack(CombatManager manager, Sprite sprite)
        {
            if (manager == null || sprite == null) return;
            var backSprite = ArenaData.AccessTools_Field(typeof(CombatManager), "_backSprite")?.GetValue(manager) as SpriteRenderer;
            var backImage = ArenaData.AccessTools_Field(typeof(CombatManager), "_backImage")?.GetValue(manager) as UnityEngine.UI.Image;
            if (backSprite != null) backSprite.sprite = sprite;
            if (backImage != null) backImage.sprite = sprite;
        }

        public static void SetInspect(bool open)
        {
            InspectOpen = open;
            if (open)
            {
                try { ArenaOverlay.ResetInspectScroll(); } catch { }
            }
            var m = CombatManager.Instance;
            if (m != null) SetTimeScale(Frozen ? 0f : (Phase == ArenaPhase.Fighting ? Speed : 1f));
            Plugin.Log.LogInfo("[arena] inspect=" + open);
        }

        public static void TrimSupports(FighterBuild build)
        {
            if (build?.Supports == null) return;
            int limit = Mathf.Clamp(MaxSupports, 0, 8);
            while (build.Supports.Count > limit) build.Supports.RemoveAt(build.Supports.Count - 1);
        }

        public static void SetPauseHidden(bool hidden)
        {
            PauseHidden = hidden;
        }

        public static void SetPaused(bool paused)
        {
            Paused = paused;
            if (!paused)
            {
                PauseHidden = false;
                ResumeGuardUntil = Time.realtimeSinceStartup + 0.35f;
            }
            var m = CombatManager.Instance;
            if (m != null) SetTimeScale(Frozen ? 0f : Speed);
            // 恢复时间流之后才应用暂停期间排队的词条改动（timeScale=0 时协程的等待不会推进）
            if (!paused && _liveEdits.Count > 0) FlushLiveEdits();
            Plugin.Log.LogInfo("[arena] paused=" + paused);
        }

        public static void CycleSeries()
        {
            if (SeriesTarget <= 1) SeriesTarget = 3;
            else if (SeriesTarget == 3) SeriesTarget = 5;
            else SeriesTarget = 1;
            LeftWins = 0;
            RightWins = 0;
            SeriesPending = false;
            SeriesOver = false;
            // 4.29.7：房主在候场里随时能换赛制（换完比分归零，边上那句提示要说清楚）
            ConfigStatus = SeriesTarget <= 1
                ? "⁠赛制换成单局，比分已清零"
                : "⁠赛制换成" + SeriesLabel + "，比分已清零（联机时对面会跟着换）";
            Plugin.Log.LogInfo("[arena] series target -> " + SeriesTarget);
        }

        public static void ContinueSeriesIfDue()
        {
            if (!SeriesPending || Phase != ArenaPhase.Finished) return;
            if (Time.realtimeSinceStartup < _seriesDeadline) return;
            ContinueSeriesNow();
        }

        private static object FVal(object o, string name)
        {
            try
            {
                if (o == null) return null;
                var f = ArenaData.AccessTools_Field(o.GetType(), name);
                return f != null ? f.GetValue(o) : null;
            }
            catch { return null; }
        }

        public static string ExportDiagnostics()
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("CricketArena diagnostics " + Plugin.Version + " " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("phase=" + Phase + " enabled=" + Enabled + " timeScale=" + Time.timeScale
                    + " paused=" + Paused + " manual=" + ManualMode + " gun=" + GunWaiting
                    + " chain=" + ChainActive + " series=" + SeriesTarget + " L=" + LeftWins + " R=" + RightWins
                    + " tour=" + TournamentActive + " startReq=" + StartRequested + " auto=" + AutoStart
                    + " skipCfg=" + SkipConfigNext + " frame=" + Time.frameCount
                    + " dt=" + Time.deltaTime.ToString("0.000") + " udt=" + Time.unscaledDeltaTime.ToString("0.000"));
                sb.AppendLine("screen=" + Screen.width + "x" + Screen.height + " targetFps=" + Application.targetFrameRate
                    + " realtime=" + Time.realtimeSinceStartup.ToString("0.0"));
                sb.AppendLine("left=" + NameOfBuild(LeftBuild) + " right=" + NameOfBuild(RightBuild));
                var m = CombatManager.Instance;
                if (m != null)
                {
                    sb.AppendLine("round=" + m.CurrentRounds + " triggerNext=" + FVal(m, "_triggerNextInput")
                        + " roundField=" + FVal(m, "_round") + " enemyResult=" + FVal(m, "_enemyActionResult"));
                    try { sb.AppendLine("hotkey=" + m.EnableHotKey); } catch { }
                    sb.AppendLine("speeds ts=" + Time.timeScale.ToString("0.00") + " arenaSpeed=" + Speed.ToString("0.00")
                        + " currentSpeedTime=" + FVal(m, "_currentSpeedTime") + " speedTime=" + FVal(m, "_speedTime"));
                    var ui = CombatUIManager.Instance;
                    if (ui != null)
                    {
                        foreach (var nm in new[] { "_actionPanel", "_menuButtonToggle", "_speedButtonToggle" })
                            sb.AppendLine("ui." + nm + "=" + FVal(ui, nm));
                    }
                    sb.AppendLine("player hp=" + m.PlayerAction.Stat.Data.CurrentHealth + "/" + m.PlayerAction.Stat.Data.MaxHealth
                        + " st=" + m.PlayerAction.Stat.Data.CurrentStamina + "/" + m.PlayerAction.Stat.Data.MaxStamina
                        + " canAction=" + m.PlayerAction.Stat.CanAction
                        + " action=" + (m.PlayerAction.CurrentActionResult != null ? m.PlayerAction.CurrentActionResult.Action.ToString() : "-")
                        + " type=" + (m.PlayerAction.CurrentActionResult != null ? m.PlayerAction.CurrentActionResult.ResultType.ToString() : "-")
                        + " dead=" + m.PlayerAction.IsDead);
                    sb.AppendLine("enemy hp=" + m.EnemyAction.Stat.Data.CurrentHealth + "/" + m.EnemyAction.Stat.Data.MaxHealth
                        + " st=" + m.EnemyAction.Stat.Data.CurrentStamina + "/" + m.EnemyAction.Stat.Data.MaxStamina
                        + " canAction=" + m.EnemyAction.Stat.CanAction
                        + " action=" + (m.EnemyAction.CurrentActionResult != null ? m.EnemyAction.CurrentActionResult.Action.ToString() : "-")
                        + " type=" + (m.EnemyAction.CurrentActionResult != null ? m.EnemyAction.CurrentActionResult.ResultType.ToString() : "-")
                        + " dead=" + m.EnemyAction.IsDead);
                    sb.AppendLine("costs L: 嘴=" + m.PlayerAction.GetActionCost(CombatActionType.嘴砲) + " 捅=" + m.PlayerAction.GetActionCost(CombatActionType.捅人)
                        + " 暗=" + m.PlayerAction.GetActionCost(CombatActionType.暗器) + " 備=" + m.PlayerAction.GetActionCost(CombatActionType.備揍)
                        + " 絕=" + m.PlayerAction.GetActionCost(CombatActionType.絕招1));
                    sb.AppendLine("effects L=" + string.Join(",", m.PlayerAction.GetEffectKeyList()));
                    sb.AppendLine("effects R=" + string.Join(",", m.EnemyAction.GetEffectKeyList()));
                    sb.AppendLine("scenes=" + SceneManager.sceneCount);
                    for (int i = 0; i < SceneManager.sceneCount; i++) sb.AppendLine("  scene=" + SceneManager.GetSceneAt(i).name);
                }
                else sb.AppendLine("manager=null");
                try
                {
                    var ap = FVal(CombatUIManager.Instance, "_actionPanel");
                    if (ap is CombatActionButtonPanel bp)
                    {
                        var cg = bp.GetComponent<CanvasGroup>();
                        sb.AppendLine("panel active=" + bp.gameObject.activeInHierarchy + " alpha=" + (cg != null ? cg.alpha : -1)
                            + " interactable=" + (cg != null ? cg.interactable : false) + " blocks=" + (cg != null ? cg.blocksRaycasts : false));
                        foreach (var nm in new[] { "_attackButton", "_talkingButton", "_blockButton", "_weaponButton", "_ultimateButton" })
                        {
                            var btn = FVal(bp, nm) as CombatActionButton;
                            if (btn != null) sb.AppendLine("  btn." + nm + " active=" + btn.gameObject.activeInHierarchy);
                        }
                    }
                    var m2 = CombatManager.Instance;
                    if (m2 != null)
                    {
                        var pl = m2.PlayerAction.CurrentActionResult;
                        var en = m2.EnemyAction.CurrentActionResult;
                        sb.AppendLine("player result name=" + (pl != null ? pl.Name : "-") + " hit=" + (pl != null ? pl.IsHit.ToString() : "-") + " success=" + (pl != null ? pl.IsSuccess.ToString() : "-"));
                        sb.AppendLine("enemy result name=" + (en != null ? en.Name : "-") + " hit=" + (en != null ? en.IsHit.ToString() : "-") + " success=" + (en != null ? en.IsSuccess.ToString() : "-"));
                        sb.AppendLine("player dialog active=" + (FVal(m2.PlayerAction, "_dialog") is Component dc1 ? dc1.gameObject.activeInHierarchy.ToString() : "-"));
                        sb.AppendLine("enemy dialog active=" + (FVal(m2.EnemyAction, "_dialog") is Component dc2 ? dc2.gameObject.activeInHierarchy.ToString() : "-"));
                    }
                    foreach (var pair in new[] { new[] { "L", "player" }, new[] { "R", "enemy" } })
                    {
                        var ctl = pair[1] == "player" ? m2.PlayerAction : m2.EnemyAction;
                        var ch = ctl.Character;
                        if (ch == null) continue;
                        var an = ch.GetComponentInChildren<Animator>();
                        sb.AppendLine("anim " + pair[0] + " obj=" + ch.gameObject.name + " active=" + ch.gameObject.activeInHierarchy
                            + " pos=" + ch.transform.position + " scale=" + ch.transform.localScale);
                        if (an != null)
                        {
                            sb.AppendLine("anim " + pair[0] + " enabled=" + an.enabled + " speed=" + an.speed
                                + " updateMode=" + an.updateMode + " culling=" + an.cullingMode);
                            var st = an.GetCurrentAnimatorStateInfo(0);
                            sb.AppendLine("anim " + pair[0] + " stateHash=" + st.fullPathHash + " norm=" + st.normalizedTime
                                + " len=" + st.length + " loop=" + st.loop + " speed=" + st.speed);
                            var clips = an.GetCurrentAnimatorClipInfo(0);
                            for (int ci = 0; ci < clips.Length && ci < 3; ci++)
                                sb.AppendLine("anim " + pair[0] + " clip=" + (clips[ci].clip != null ? clips[ci].clip.name : "-"));
                        }
                        sb.AppendLine("anim " + pair[0] + " rightDir=" + FVal(ch, "_rightDirection"));
                    }
                    try { sb.AppendLine("activeCoro=" + string.Join(",", CoroLog.Active)); } catch { }
                    try
                    {
                        var act = new Dictionary<string, int>();
                        foreach (var a in CoroLog.Active) act[a] = act.TryGetValue(a, out var c0) ? c0 + 1 : 1;
                        sb.AppendLine("activeCoroCount=" + string.Join(",", act.Select(kv => kv.Key + "x" + kv.Value)));
                        sb.AppendLine("coroTotal enter=" + CoroLog.TotalEnter + " exit=" + CoroLog.TotalExit
                            + " feed=" + FeedCount + " click=" + CenterClickCount + " hide=" + ForceHideCount
                            + " autoAction=" + AutoActionCount);
                        sb.AppendLine("feedFlag=" + (FVal(CombatManager.Instance, "_triggerNextInput")?.ToString())
                            + " lastActionAge=" + (Time.realtimeSinceStartup - LastActionAt).ToString("0.00"));
                        foreach (var kv in CoroLog.Entered)
                            sb.AppendLine("coroCount " + kv.Key + " enter=" + kv.Value + " exit=" + (CoroLog.Exited.TryGetValue(kv.Key, out var ex) ? ex : 0)
                                + " active=" + (act.TryGetValue(kv.Key, out var ac) ? ac : 0));
                    }
                    catch { }
                    foreach (var pair in new[] { new[] { "L", "player" }, new[] { "R", "enemy" } })
                    {
                        var ctl = pair[1] == "player" ? m2.PlayerAction : m2.EnemyAction;
                        try { sb.AppendLine("talk " + pair[0] + " ignoreDebuff=" + ctl.Stat.IgnoreTalkDebuff); } catch { }
                        try
                        {
                            var mi = ctl.GetType().GetMethod("IsAngry");
                            if (mi != null) sb.AppendLine("talk " + pair[0] + " angry=" + mi.Invoke(ctl, new object[] { (m2.PlayerAction.Stat.Talking.FinalValue) }));
                        } catch (Exception e) { sb.AppendLine("talk " + pair[0] + " angryErr=" + e.InnerException?.Message); }
                        try
                        {
                            var mi = ctl.GetType().GetMethod("GetCurseSideEffect");
                            if (mi != null) sb.AppendLine("talk " + pair[0] + " curseId=" + mi.Invoke(ctl, null));
                        } catch (Exception e) { sb.AppendLine("talk " + pair[0] + " curseErr=" + e.InnerException?.Message); }
                        try
                        {
                            var dlg = FVal(ctl, "_dialog") as CombatDialogUI;
                            if (dlg != null)
                            {
                                var cg = dlg.GetComponent<CanvasGroup>();
                                sb.AppendLine("dialog " + pair[0] + " active=" + dlg.gameObject.activeInHierarchy + " alpha=" + (cg != null ? cg.alpha : -1));
                                sb.AppendLine("dialog " + pair[0] + " name='" + (FVal(dlg, "_nameText") as UnityEngine.UI.Text)?.text + "'");
                                sb.AppendLine("dialog " + pair[0] + " text='" + (FVal(dlg, "_text") as UnityEngine.UI.Text)?.text + "'");
                            }
                        } catch { }
                        try
                        {
                            var mi = ctl.Stat.GetType().GetMethod("GetTalkAttackedDialog");
                            if (mi != null) sb.AppendLine("talk " + pair[0] + " attackedDlgLen=" + ((string)mi.Invoke(ctl.Stat, null))?.Length);
                        } catch { }
                    }
                    try { sb.AppendLine("actionCalls=" + Patch_ActionPublic.Calls + " lastActionCall=" + Patch_ActionPublic.LastStack); } catch { }
                    try { sb.AppendLine("lastSimple=" + CoroLog.LastSimple); } catch { }
                    try { sb.AppendLine("roundStartStack=" + CoroLog.RoundStartStack); } catch { }
                    try { sb.AppendLine("stopCount=" + Patch_StopCalls.StopCount + " lastStop=" + Patch_StopCalls.LastStop); } catch { }
                    try
                    {
                        var talks = Resources.FindObjectsOfTypeAll<CombatTalkingDialog>();
                        sb.AppendLine("talkingAssets=" + talks.Length);
                        foreach (var td in talks)
                        {
                            if (td == null) continue;
                            string nm = td.name + ":" + (td.NormalTalk?.Length ?? -1) + "/" + (td.StopTalk?.Length ?? -1)
                                + "/" + (td.TalkAttacked?.Length ?? -1) + "/" + (td.StopAction?.Length ?? -1);
                            sb.AppendLine("talking " + nm + " sample=" + (td.StopTalk != null && td.StopTalk.Length > 0 ? td.StopTalk[0] : ""));
                        }
                    }
                    catch (Exception e) { sb.AppendLine("talking dump err " + e.Message); }
                    try
                    {
                        foreach (var pair in new[] { new[] { "L", "player" }, new[] { "R", "enemy" } })
                        {
                            var ctl = pair[1] == "player" ? m2.PlayerAction : m2.EnemyAction;
                            var ch = ctl?.Character;
                            if (ch == null) continue;
                            var wf = ArenaData.AccessTools_Field(typeof(CombatCharacterController), "_weaponEffectItem");
                            var arr = wf?.GetValue(ch) as System.Collections.IList;
                            if (arr == null) { sb.AppendLine("weaponVfx " + pair[0] + " none"); continue; }
                            foreach (var item in arr)
                            {
                                if (item == null) continue;
                                var pf = item.GetType().GetField("Prefab");
                                var ef = item.GetType().GetField("EnemyPrefab");
                                var go = pf?.GetValue(item) as GameObject;
                                var eGo = ef?.GetValue(item) as GameObject;
                                sb.AppendLine("weaponVfx " + pair[0] + " prefab=" + (go != null ? go.name : "null")
                                    + " enemyPrefab=" + (eGo != null ? eGo.name : "null")
                                    + " type=" + ch.GetType().Name);
                                foreach (var g in new[] { go, eGo })
                                {
                                    if (g == null) continue;
                                    sb.AppendLine("  go " + g.name + " ps=" + g.GetComponentsInChildren<ParticleSystem>(true).Length
                                        + " animator=" + g.GetComponentsInChildren<Animator>(true).Length
                                        + " sprite=" + g.GetComponentsInChildren<SpriteRenderer>(true).Length
                                        + " anim=" + g.GetComponentsInChildren<Animation>(true).Length);
                                    foreach (var ps in g.GetComponentsInChildren<ParticleSystem>(true))
                                        sb.AppendLine("    ps " + ps.name + " space=" + ps.main.simulationSpace + " startRot=" + ps.main.startRotation.constant);
                                }
                            }
                        }
                    }
                    catch (Exception e) { sb.AppendLine("weaponVfx err " + e.Message); }
                    sb.AppendLine("---- state trace ----");
                    for (int i = Mathf.Max(0, _diagTrace.Count - 250); i < _diagTrace.Count; i++) sb.AppendLine(_diagTrace[i]);
                }
                catch (Exception te) { sb.AppendLine("state dump failed: " + te.Message); }
                try
                {
                    string root = System.IO.Path.GetDirectoryName(Application.dataPath);
                    string log = System.IO.Path.Combine(root, "BepInEx", "LogOutput.log");
                    if (System.IO.File.Exists(log))
                    {
                        var lines = new List<string>();
                        using (var fs = new System.IO.FileStream(log, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite))
                        using (var sr = new System.IO.StreamReader(fs))
                        {
                            string ln;
                            while ((ln = sr.ReadLine()) != null) lines.Add(ln);
                        }
                        int st = Mathf.Max(0, lines.Count - 300);
                        sb.AppendLine("---- LogOutput tail (" + (lines.Count - st) + " lines) ----");
                        for (int i = st; i < lines.Count; i++) sb.AppendLine(lines[i]);
                    }
                }
                catch (Exception e) { sb.AppendLine("log read failed: " + e.Message); }
                string path = System.IO.Path.Combine(Plugin.DataDir, "diag_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt");
                System.IO.File.WriteAllText(path, sb.ToString());
                Plugin.Log.LogInfo("[arena] diagnostics -> " + path);
                try { GUIUtility.systemCopyBuffer = path; } catch { }
                return path;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[arena] diag failed " + e); return null; }
        }

        public static void SetManual(bool on)
        {
            // 联机对战靠「两边同回合交换出招」保持同步，手操会让回合对不上（对面会干等 6 秒），
            // 所以联机期间一律自动出招。
            if (on && NetSession.InBattle)
            {
                ConfigStatus = "联机对战的手操由房主在联机面板里选模式（自动 / 房主手操 / 客端手操 / 双方手操），开局后不用再点这个按钮";
                on = false;
            }
            ManualMode = on;
            _allowAction = on;
            Plugin.Log.LogInfo("[arena] manual=" + on);
        }

        public static void SetSpeed(float speed)
        {
            Speed = speed;
            var m = CombatManager.Instance;
            if (m != null)
            {
                try { if (_speedField != null) _speedField.SetValue(m, speed); } catch { }
                try { if (_baseSpeedField != null) _baseSpeedField.SetValue(m, speed); } catch { }
            }
            if (Enabled && Phase != ArenaPhase.Configuring && !Frozen) SetTimeScale(speed);
        }

        /// <summary>控制条上的倍速切换：1× → 2× → 1×（4× 已移除，太快容易卡住）。</summary>
        public static void CycleSpeed()
        {
            int i = Array.IndexOf(SpeedSteps, Speed);
            Speed = SpeedSteps[(i + 1) % SpeedSteps.Length];
            SetSpeed(Speed);
            Plugin.Log.LogInfo("[arena] speed=" + Speed);
        }

        public static readonly float[] SpeedSteps = { 1f, 2f };

        /// <summary>本场双方造成的总伤害（按 0.35s 采样掉血累计，用于战报）。</summary>
        public static int DamageL;
        public static int DamageR;

        // ------------------------------------------------------------------
        // Level placeholder
        // ------------------------------------------------------------------
        public static CombatLevel GetPlaceholderLevel(CombatLevelConfig config)
        {
            if (_placeholder != null) return _placeholder;
            CombatLevel src = null;
            if (config?.List != null)
                src = config.List.FirstOrDefault(l => l != null && l.EnemyStat != null);
            if (src == null) return null;

            _placeholder = UnityEngine.Object.Instantiate(src);
            _placeholder.name = LevelName;
            SetPrivate(_placeholder, "_winResult", null);
            SetPrivate(_placeholder, "_loseResult", null);
            SetPrivate(_placeholder, "_conditionResult", null);
            SetPrivate(_placeholder, "_talkingEvent", null);
            SetPrivate(_placeholder, "_deadEnd", false);
            if (_placeholder.Events != null) _placeholder.Events.Clear();
            return _placeholder;
        }

        private static void SetPrivate(object obj, string field, object value)
        {
            ArenaData.AccessTools_Field(obj.GetType(), field)?.SetValue(obj, value);
        }

        public static bool IsArenaLevel(string name)
        {
            return name == LevelName;
        }

        // ------------------------------------------------------------------
        // Round flow
        // ------------------------------------------------------------------
        public static bool BattlePrepared => _battlePrepared;

        public static void BeginArenaFromRound(CombatManager manager)
        {
            if (manager == null) return;
            if (!ArenaData.Ready) ArenaData.Build(manager);
            if (LeftBuild == null) LeftBuild = ArenaData.NewBuild(DefaultLeftId());
            if (RightBuild == null) RightBuild = ArenaData.NewBuild(DefaultRightId());
            Phase = ArenaPhase.Preparing;
            manager.StartCoroutine(PrepareFromRound(manager));
        }

        private static IEnumerator PrepareFromRound(CombatManager manager)
        {
            yield return PrepareAndApply(manager);
            if (!_leaveRequested && Enabled) yield return DisplayCommandSkills(manager);
            Phase = ArenaPhase.Fighting;
            _roundAt = Time.realtimeSinceStartup;
            _battlePrepared = true;
            RunSkillRulesOnPrepared();
            SetSpeed(Speed);
        }

        public static IEnumerator PrepareLate(CombatManager manager)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            if (_battlePrepared || manager == null) yield break;
            if (!ArenaData.Ready) ArenaData.Build(manager);
            if (!Enabled) yield break;
            if (LeftBuild == null) LeftBuild = ArenaData.NewBuild(DefaultLeftId());
            if (RightBuild == null) RightBuild = ArenaData.NewBuild(DefaultRightId());
            Phase = ArenaPhase.Preparing;
            yield return PrepareAndApply(manager);
            if (!_leaveRequested && Enabled) yield return DisplayCommandSkills(manager);
            Phase = ArenaPhase.Fighting;
            _roundAt = Time.realtimeSinceStartup;
            _battlePrepared = true;
            RunSkillRulesOnPrepared();
            SetSpeed(Speed);
        }

        public static IEnumerator WrapStartRound(CombatManager manager, IEnumerator inner)
        {
            int startingRound = manager != null ? manager.CurrentRounds : -1;
            bool online = NetSession.InBattle && NetBattle.Active;
            if (_battlePrepared)
            {
                // ActionRoundHandle 后还有回合末效果。空过、剧情等路径也必须在这里发送上一轮状态。
                if (online && startingRound > 1)
                {
                    if (NetSession.IsHost) NetBattle.OnRoundResolved(startingRound - 1);
                    else yield return NetBattle.WaitForAuthoritativeState(manager, startingRound);
                }
                if (!Enabled || (online && (!NetBattle.Active || NetBattle.HostEnded || !NetSession.InBattle))) yield break;
                TickSpecialTriggers();
            }
            if (!_battlePrepared)
            {
                if (SkipConfigNext || ChainActive) _startRequested = true;
                if (!ArenaData.Ready) ArenaData.Build(manager);
                if (!NetSession.Live)
                {
                    TrimSupports(LeftBuild);
                    TrimSupports(RightBuild);
                }

                // The stock flow sometimes leaves the Loading1 scene alive when combat
                // is entered outside of the story; it covers the arena and can freeze
                // the scene. Unload any leftover copies before we take over.
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    var sc = SceneManager.GetSceneAt(i);
                    if (sc.name == "Loading1" || sc.name == "Loading")
                    {
                        Plugin.Log.LogInfo("[arena] unloading leftover " + sc.name);
                        yield return SceneManager.UnloadSceneAsync(sc, UnloadSceneOptions.UnloadAllEmbeddedSceneObjects);
                    }
                }
                var loadingField = ArenaData.AccessTools_Field(typeof(SceneController), "_currentLoadingScene");
                if (loadingField != null) loadingField.SetValue(SceneController.Instance, "");

                var names = new List<string>();
                for (int i = 0; i < SceneManager.sceneCount; i++) names.Add(SceneManager.GetSceneAt(i).name);
                Plugin.Log.LogInfo("[arena] scenes: " + string.Join(",", names) + " scale=" + Time.timeScale);
                SetCharactersVisible(false);
                if (LeftBuild == null) LeftBuild = ArenaData.NewBuild(DefaultLeftId());
                if (RightBuild == null) RightBuild = ArenaData.NewBuild(DefaultRightId());
                ApplyDebugCharOverride();

                if (_autoStart)
                {
                    _autoStart = false;
                }
                else if (Phase == ArenaPhase.Configuring && !_startRequested && !SkipConfigNext)
                {
                    SetTimeScale(0f);
                    Plugin.Log.LogInfo("[arena] config waiting");
                    while (!_startRequested && !_leaveRequested)
                        yield return null;
                }
                if (_leaveRequested || !Enabled)
                {
                    LeaveArena();
                    yield break;
                }

                // 准备阶段单独标记为 Preparing：ArenaUI 的「配置界面未开战就暂停」只认 Configuring，
                // 否则准备协程跨的每一帧都会被它把 timeScale 拉回 0，
                // 血条动画（Time.deltaTime 驱动）与 WaitForSeconds 全部停住 → 卡在战斗准备界面。
                Phase = ArenaPhase.Preparing;
                // 准备阶段全程盖住战斗画面：数值/血条/立绘/场景/音乐都设好后才露出，
                // 时限只是保险（准备异常时最多黑屏 15 秒）。
                SceneVeil = true;
                VeilUntil = Time.realtimeSinceStartup + 15f;
                SetTimeScale(1f);
                yield return PrepareAndApply(manager);
                if (!_leaveRequested && Enabled) yield return DisplayCommandSkills(manager);
                if (_leaveRequested || !Enabled)
                {
                    // 数值建立失败等异常会在这里请求离场，不能再往下把 Phase 推到 Fighting
                    LeaveArena();
                    yield break;
                }
                SkipConfigNext = false;
                Phase = ArenaPhase.Fighting;
                _roundAt = Time.realtimeSinceStartup;
                _battlePrepared = true;
                RunSkillRulesOnPrepared();
                SetSpeed(Speed);
                if (StartGun)
                {
                    GunWaiting = true;
                    SetTimeScale(0f);
                }
                // The stock ready sequence may (re)apply its own background/music and
                // show a default portrait for one frame. Re-apply ours once the fight
                // is actually on screen.
                yield return new WaitForSecondsRealtime(0.15f);
                ApplySceneVisuals(manager);
                SetCharactersVisible(true);
                SceneVeil = false;
                VeilUntil = 0f;
                PlaySelectedMusic();
            }

            yield return inner;
            RestoreTalkingDialogs(manager);
            if (NetSession.InBattle && NetBattle.Active && manager != null && manager.CurrentRounds == startingRound)
                yield return NetBattle.OpenRound(manager);
        }

        public static bool SceneVeil;
        /// <summary>遮罩的兜底解除时刻；0 表示由战斗准备流程负责解除。</summary>
        public static float VeilUntil;

        private static void RefreshNetBars(CombatActionController actor)
        {
            if (actor == null || actor.UI == null || !actor.gameObject.activeInHierarchy) return;
            // 直接同步 Stat.Data 并不会通知原版血条和气力条。Setup 的首帧写数值，动画独立运行。
            actor.StartCoroutine(actor.UI.UpdateHealth());
            actor.StartCoroutine(actor.UI.UpdateStamina());
            actor.UI.SetLevelText(actor.GetStaminaLevel());
        }

        internal static void RefreshNetButtons()
        {
            try
            {
                var m = CombatManager.Instance;
                if (m != null)
                {
                    RefreshNetBars(m.PlayerAction);
                    RefreshNetBars(m.EnemyAction);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] refresh bars: " + e.Message); }
            try
            {
                var ui = CombatUIManager.Instance;
                if (ui != null && _actionPanelField?.GetValue(ui) is CombatActionButtonPanel panel)
                    panel.UpdateButtonState();
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] refresh buttons: " + e.Message); }
        }

        public static bool ActionPanelVisible()
        {
            try
            {
                var ui = CombatUIManager.Instance;
                if (ui == null || _actionPanelField == null) return false;
                var panel = _actionPanelField.GetValue(ui) as CombatActionButtonPanel;
                if (panel == null || _canvasGroupField == null) return false;
                var group = _canvasGroupField.GetValue(panel) as CanvasGroup;
                return group != null && group.alpha > 0.5f;
            }
            catch
            {
                return false;
            }
        }

        // ------------------------------------------------------------------
        //  自动出招权重（4.15.8）
        //  原版 CombatStat 的默认概率是：嘴攻 0.9 / 捅人 0.25 / 暗器 0.25 / 绝招 0.25 / 备揍 0.5。
        //  玩家角色（赵活）的战斗预制体没调过这组值，GetActionByStat 采样下来嘴攻占了接近一半，
        //  所以自动出招时赵活一直在嘴攻。这里对「仍是原版默认概率」的角色改用一组均衡权重；
        //  被单独调过概率的角色（大多数 NPC）保持原版手感不变。
        // ------------------------------------------------------------------
        // 赵活的「均衡」权重：五种可用动作等概率（4.17.3 起由 33/17/17/12/21% 改为各 20%）。
        // 实际比例会被「能不能用」限制（没气力不能绝招、没暗器不能暗器），所以是「在可用动作里均分」。
        // 想微调就改这五个数（相对值即可，不要求加起来等于 1）。
        private const float RateAttack = 1f;     // 捅人
        private const float RateWeapon = 1f;     // 暗器
        private const float RateUltimate = 1f;   // 绝招
        private const float RateTalk = 1f;       // 嘴攻
        private const float RateBlock = 1f;      // 备揍

        /// <summary>是否把「原版默认出招概率」的角色换成 MOD 均衡权重（界面设置可切换，存 ui.cfg）。</summary>
        public static bool FixStockAutoRates = true;
        private static bool _rebalanceLogged;

        /// <summary>出招概率是否还是原版默认（0.9/0.25/0.25/0.25/0.5 → 说明这个角色没被单独调过）。</summary>
        private static bool UsesStockActionRates(CombatActionController ctl)
        {
            try
            {
                var d = ctl?.Stat?.Data;
                if (d == null) return false;
                return Mathf.Approximately(d.TalkRate, 0.9f)
                    && Mathf.Approximately(d.AttackRate, 0.25f)
                    && Mathf.Approximately(d.WeaponkRate, 0.25f)
                    && Mathf.Approximately(d.UltimateRate, 0.25f)
                    && Mathf.Approximately(d.BlockRate, 0.5f);
            }
            catch { return false; }
        }

        /// <summary>4.29.3：这一回合这个人还能不能行动（扰乱 / 虛脫 会把 CanActionCount 压成负数）。</summary>
        public static bool CanAct(CombatActionController ctl)
        {
            if (ctl == null) return false;
            try { return ctl.Stat == null || ctl.Stat.CanAction; }
            catch { return true; }
        }

        /// <summary>
        /// 新版游戏的动作抑制（琴魔/封脉之类会临时禁用某个动作）。
        /// 老版本没有这个方法，反射不到就当作没被抑制。
        /// </summary>
        public static bool IsSuppressed(CombatActionController ctl, CombatActionType action)
        {
            if (ctl == null) return false;
            try { return ctl.IsActionSuppressed(action, null); }
            catch { return false; }
        }

        /// <summary>动作这一回合能不能用：界面可用 + 没被规则禁用 + 没被新版抑制。</summary>
        public static bool ActionUsable(CombatActionController ctl, CombatActionType action)
        {
            if (ctl == null) return false;
            // 4.29.3：扰乱 / 虛脫 这类状态把整回合的「还能不能行动」关掉时（Stat.CanAction = false），
            // CanUseXxx 仍然会说能用（它们只看 CrazyMode / Block / 气力，不看 CanAction），
            // 以前招式条就照样放行，点出去的招和原版算出来的结果对不上。
            if (action != CombatActionType.無動作 && !CanAct(ctl)) return false;
            if (IsActionBanned(action)) return false;
            if (IsSuppressed(ctl, action)) return false;
            try
            {
                switch (action)
                {
                    case CombatActionType.嘴砲: return ctl.CanUseTalkAction();
                    case CombatActionType.捅人: return ctl.CanUseAttackAction();
                    case CombatActionType.暗器: return ctl.CanUseWeaponAction();
                    case CombatActionType.備揍: return ctl.CanUseBlockAction();
                    case CombatActionType.無動作: return false;
                    default: return ctl.CanUseUltimateAction() && ctl.GetCurrentUltimateLevel() == action;
                }
            }
            catch { return false; }
        }

        internal static CombatActionType AlternativeToBlock(CombatActionController ctl)
        {
            var choices = new List<CombatActionType>();
            foreach (var action in new[] { CombatActionType.捅人, CombatActionType.暗器, CombatActionType.嘴砲 })
                if (ActionUsable(ctl, action)) choices.Add(action);
            if (ctl.CanUseUltimateAction() && ActionUsable(ctl, ctl.GetCurrentUltimateLevel()))
                choices.Add(ctl.GetCurrentUltimateLevel());
            return choices.Count == 0 ? CombatActionType.備揍 : choices[UnityEngine.Random.Range(0, choices.Count)];
        }

        /// <summary>按 MOD 权重抽一个当前可用的动作；没有任何可用动作时返回 null。</summary>
        private static CombatActionResult PickWeightedAction(CombatActionController ctl)
        {
            if (ctl == null) return null;
            var acts = new List<CombatActionType>();
            var weights = new List<float>();
            if (ctl.CanUseUltimateAction() && !IsActionBanned(ctl.GetCurrentUltimateLevel())
                && !IsSuppressed(ctl, ctl.GetCurrentUltimateLevel())) { acts.Add(ctl.GetCurrentUltimateLevel()); weights.Add(RateUltimate); }
            if (ctl.CanUseWeaponAction() && !IsActionBanned(CombatActionType.暗器)
                && !IsSuppressed(ctl, CombatActionType.暗器)) { acts.Add(CombatActionType.暗器); weights.Add(RateWeapon); }
            if (ctl.CanUseAttackAction() && !IsActionBanned(CombatActionType.捅人)
                && !IsSuppressed(ctl, CombatActionType.捅人)) { acts.Add(CombatActionType.捅人); weights.Add(RateAttack); }
            if (ctl.CanUseTalkAction() && !IsActionBanned(CombatActionType.嘴砲)
                && !IsSuppressed(ctl, CombatActionType.嘴砲)) { acts.Add(CombatActionType.嘴砲); weights.Add(RateTalk); }
            if (ctl.CanUseBlockAction() && !IsActionBanned(CombatActionType.備揍)
                && !IsSuppressed(ctl, CombatActionType.備揍)) { acts.Add(CombatActionType.備揍); weights.Add(RateBlock); }
            float sum = 0f;
            for (int i = 0; i < weights.Count; i++) sum += weights[i];
            if (sum <= 0f) return null;
            float r = UnityEngine.Random.Range(0f, sum);
            int pick = acts.Count - 1;
            for (int i = 0; i < acts.Count; i++)
            {
                if (r < weights[i]) { pick = i; break; }
                r -= weights[i];
            }
            return new CombatActionResult { Action = acts[pick] };
        }

        /// <summary>这个配置是不是主角赵活（#player）。自动出招权重只对赵活生效。</summary>
        private static bool IsPlayerBuild(FighterBuild build)
        {
            return build != null && build.CharId == ArenaData.PlayerKey;
        }

        /// <summary>
        /// 只有「赵活 + 出招概率仍是原版默认值」才换成 MOD 权重，返回是否替换了结果。
        /// 4.17.2 起限定为赵活本人：其它角色（哪怕概率也是原版默认）一律保持原版行为，
        /// 免得玩家配好的 NPC 手感被悄悄改掉。
        /// </summary>
        public static bool RebalanceStockAction(ref CombatActionResult result, CombatActionController ctl,
            FighterBuild build, string side)
        {
            if (!FixStockAutoRates || ctl == null) return false;
            if (!IsPlayerBuild(build)) return false;
            if (!UsesStockActionRates(ctl)) return false;
            var pick = PickWeightedAction(ctl);
            if (pick == null) return false;
            result = pick;
            if (!_rebalanceLogged)
            {
                _rebalanceLogged = true;
                var d = ctl.Stat != null ? ctl.Stat.Data : null;
                string origin = d != null
                    ? "（嘴" + d.TalkRate + "/捅" + d.AttackRate + "/暗" + d.WeaponkRate
                        + "/絕" + d.UltimateRate + "/揍" + d.BlockRate + "）"
                    : "";
                Plugin.Log.LogInfo("[arena] 赵活的出招概率是原版默认值" + origin + " → 改用均衡权重"
                    + "（在可用动作里均分：" + WeightPct() + "）" + " side=" + side);
            }
            else
            {
                DiagTrace("rebalance side=" + side + " -> " + pick.Action);
            }
            return true;
        }

        /// <summary>把五个权重换算成百分比文字（日志/界面提示用）。</summary>
        private static string WeightPct()
        {
            float sum = RateAttack + RateWeapon + RateUltimate + RateTalk + RateBlock;
            if (sum <= 0f) return "0/0/0/0/0";
            Func<float, string> p = w => (w * 100f / sum).ToString("0");
            return "捅" + p(RateAttack) + "%/暗" + p(RateWeapon) + "%/絕" + p(RateUltimate)
                + "%/嘴" + p(RateTalk) + "%/揍" + p(RateBlock) + "%";
        }

        /// <summary>debug.flag 下打印双方的出招概率，方便核对谁用的是原版默认值。</summary>
        private static void LogActionRates(string side, CombatActionController ctl, FighterBuild build)
        {
            try
            {
                var d = ctl?.Stat?.Data;
                if (d == null) return;
                bool stock = UsesStockActionRates(ctl);
                string note = stock
                    ? (IsPlayerBuild(build) ? "（赵活·原版默认 → 均衡权重）" : "（原版默认，但不调整：只改赵活）")
                    : "（角色专用）";
                Plugin.Log.LogInfo("[arena] rates " + side
                    + " 嘴=" + d.TalkRate + " 捅=" + d.AttackRate + " 暗=" + d.WeaponkRate
                    + " 絕=" + d.UltimateRate + " 揍=" + d.BlockRate + note);
            }
            catch { }
        }

        /// <summary>
        /// StartCoroutine 的安全版本：CombatManager 结算/换场后可能已被销毁，
        /// 直接用 Instance.StartCoroutine 会在 tick 里抛 NRE 并中断后续所有条件检查。
        /// </summary>
        private static void RunCoroutine(IEnumerator routine)
        {
            if (routine == null) return;
            var m = CombatManager.Instance;
            if (m == null) return;
            try { m.StartCoroutine(routine); }
            catch (Exception e) { Plugin.Log.LogWarning("[arena] coroutine 启动失败：" + e.Message); }
        }

        private static IEnumerator AutoPick()
        {
            if (_autoRunning) yield break;
            _autoRunning = true;
            bool online = NetSession.InBattle && NetBattle.Active;
            int match = NetSession.MatchId, fight = NetSession.FightId;
            bool StillOnline() => NetSession.InBattle && NetBattle.Active && !NetBattle.HostEnded
                && match == NetSession.MatchId && fight == NetSession.FightId;
            try
            {
                while (GunWaiting && Fighting) yield return null;
                Plugin.Log.LogInfo("[arena] autopick enter");
                DiagTrace("autopick enter phase=" + Phase + " round=" + (CombatManager.Instance != null ? CombatManager.Instance.CurrentRounds : -1));
                yield return new WaitForSecondsRealtime(0.35f);
                while (Frozen && Fighting) yield return null;
                if (!Fighting) { _autoRunning = false; yield break; }
                var m = CombatManager.Instance;
                if (m == null) { _autoRunning = false; yield break; }
                if (m.PlayerAction.IsDead || m.EnemyAction.IsDead) { _autoRunning = false; yield break; }
                int round0 = m.CurrentRounds;

                if (ManualMode)
                {
                    _allowAction = true;
                    _autoRunning = false;
                    yield break;
                }

                bool forced = false;
                CombatActionResult result = null;
                if (online && (!StillOnline() || !NetBattle.CanPickRound(round0))) yield break;
                if (!online && NetSession.InBattle) yield break;
                bool manualNet = online && NetBattle.LocalManualSide;
                bool skipAi = manualNet || (online && !NetBattle.GameCanAct(m.PlayerAction));
                if (!skipAi) try { forced = m.PlayerAction.IsAutoAction(); } catch { }
                if (skipAi) result = new CombatActionResult { Action = CombatActionType.無動作 };
                else if (forced)
                {
                    // 4.29.2：人物被游戏限定了出招（愤怒 / 疯狂只准某一招，或者整回合 CanAction 关掉）时，
                    // 原版敌方 AI 走的就是 AutoAction()；而 GetActionByStat() 只按「哪些招能用」随机，
                    // 申屠龙这类「锁定指令、只准揍狗拳」的角色一个可用招都抽不到，回来的是「無動作」，
                    // 自动出招看着就是一直不进攻。
                    try { result = m.PlayerAction.AutoAction(); } catch { }
                    if (result != null) Plugin.Log.LogInfo("[arena] forced action " + result.Action + "（这一回合人物被限定出招）");
                }
                else result = m.PlayerAction.GetActionByStat();
                if (!skipAi && (result == null || result.Action == CombatActionType.無動作))
                {
                    if (!forced && m.PlayerAction.CanUseUltimateAction())
                    {
                        result = new CombatActionResult { Action = m.PlayerAction.GetCurrentUltimateLevel() };
                        Plugin.Log.LogInfo("[arena] fallback ultimate " + result.Action);
                    }
                }
                if (result == null) { _autoRunning = false; yield break; }
                if (!skipAi && !forced) RebalanceStockAction(ref result, m.PlayerAction, LeftBuild, "L");
                if (!skipAi && !forced) result = ApplyRules(result, m.PlayerAction, "L");

                if (NetSession.InBattle)
                {
                    // 联机：把这回合的出招发给对面、等对面出招，再照常提交；
                    // 手操模式下 result.Action 会被换成玩家点的招，所以统计放在交换之后
                    yield return NetBattle.Exchange(m, result);
                    if (!StillOnline() || !Fighting
                        || !NetBattle.RoundCommitReady(round0)) { _autoRunning = false; yield break; }
                }
                // 4.28.2：等招期间回合已经往前走了（多半是另一次提交在并行结算）—— 这一下作废，
                // 否则会对已经开始的下一回合再提交一次。
                if (NetSession.InBattle && m.CurrentRounds != round0) { _autoRunning = false; yield break; }
                if (result.Action == CombatActionType.備揍) _blockStreak++;
                else _blockStreak = 0;
                if (_blockStreak >= 2)
                {
                    try
                    {
                        DiagTrace("blockstate any=" + m.PlayerAction.CanUseAnyAction()
                            + " talk=" + m.PlayerAction.CanUseTalkAction()
                            + " atk=" + m.PlayerAction.CanUseAttackAction()
                            + " wpn=" + m.PlayerAction.CanUseWeaponAction()
                            + " ult=" + m.PlayerAction.CanUseUltimateAction()
                            + " st=" + m.PlayerAction.Stat.CurrentStamina + "/" + m.PlayerAction.Stat.Data.MaxStamina);
                    }
                    catch { }
                }
                bool isRuisheng = false;
                try
                {
                    var lc = ArenaData.GetCharacter(LeftBuild?.CharId);
                    isRuisheng = lc != null && !string.IsNullOrEmpty(lc.Name) && lc.Name.Contains("瑞笙");
                }
                catch { }
                if (!online && !forced && _blockStreak >= 2 && isRuisheng && m.PlayerAction.CanUseAnyAction() && !(NetBattle.Active && NetBattle.LocalManualSide))
                {
                    var pick = AlternativeToBlock(m.PlayerAction);
                    if (pick != CombatActionType.備揍)
                    {
                        result = new CombatActionResult { Action = pick };
                        _blockStreak = 0;
                        Plugin.Log.LogInfo("[arena] break block streak -> " + pick);
                    }
                }
                try { if (m != null) _lastActionRound = m.CurrentRounds; } catch { }
                Plugin.Log.LogInfo("[arena] auto action " + result.Action);
                AutoActionCount++;
                DiagTrace("action=" + result.Action + " round=" + m.CurrentRounds + " panel=" + ActionPanelVisible());
                // 4.23.73：节奏地板 —— 上一回合出招到这一回合出招至少隔 MinActionGap 秒，
                // 而且不比上一回合快太多。短动画回合（備揍 / 嘴攻）不会再连着闪过去，看起来像突然加速。
                float gapWant = MinActionGap;
                float gapLeft = gapWant - (Time.realtimeSinceStartup - _lastActAt);
                // 4.23.74：不再按「上一回合的比例」补时长（8 秒的慢回合之后会干等 6 秒，那就是卡顿）；
                // 现在只补到「本回合至少 MinActionGap 秒」，而且最多补 MaxPacingWait 秒。
                if (gapLeft > MaxPacingWait) gapLeft = MaxPacingWait;
                // 4.26.4：联机手操本来就已经等过对面出招，节奏地板纯属白等 —— 跳过，
                // 免得每回合多停一两秒，玩家会觉得战斗「卡」。
                if (_lastActAt > 0f && gapLeft > 0.02f && !(NetBattle.Active && NetBattle.LocalManualSide))
                {
                    DiagTrace("pacing wait=" + gapLeft.ToString("0.00") + " want=" + gapWant.ToString("0.00")
                        + " prev=" + _prevRoundSeconds.ToString("0.00"));
                    Plugin.Log.LogInfo("[arena] pacing wait " + gapLeft.ToString("0.00") + "s prev="
                        + _prevRoundSeconds.ToString("0.00") + " round=" + m.CurrentRounds);
                    while (gapLeft > 0f && Fighting)
                    {
                        yield return new WaitForSecondsRealtime(Mathf.Min(gapLeft, 0.2f));
                        gapLeft -= 0.2f;
                    }
                    if (!Fighting || Paused) { _autoRunning = false; yield break; }
                    if (!ActionPanelVisible()) { _autoRunning = false; yield break; }
                }
                if (online && (!StillOnline() || m.CurrentRounds != round0 || !NetBattle.RoundCommitReady(round0))) yield break;
                var act = result.Action;
                _prevRoundSeconds = _lastActAt > 0f ? Time.realtimeSinceStartup - _lastActAt : 0f;
                _lastActAt = Time.realtimeSinceStartup;
                LastActionAt = _lastActAt;
                _allowAction = true;
                if (online) NetBattle.ArmSubmit();   // 联机手操：这一下是本方提交已选好的招，别再被拦
                try
                {
                    m.Action(act);
                }
                finally
                {
                    if (online) NetBattle.DisarmSubmit();
                    _allowAction = false;
                    if (!online) _autoRunning = false;
                    if (result.Action == CombatActionType.嘴砲) NoteTalk(result.Action.ToString());
                }
                // 联机手操：这一下只是把玩家选好的招交给原版流程，不用再挂 1.5 秒的空等
                if (!online) yield return new WaitForSecondsRealtime(1.5f);
            }
            finally
            {
                // 协程中途抛异常也不能把 _autoRunning 永久留在 true，否则自动出招再也起不来
                _autoRunning = false;
            }
        }

        private static IEnumerator FreezeTalk()
        {
            yield return new WaitForSecondsRealtime(0.45f);
            SetTimeScale(0f);
            yield return new WaitForSecondsRealtime(8.0f);
            if (!Paused && !InspectOpen) SetTimeScale(Speed);
        }

        private static IEnumerator PrepareAndApply(CombatManager manager)
        {
            ResetRoundLimit();
            ReportReset();
            _triggerDone.Clear();
            _expireDone.Clear();
            _arenaRounds = 1;
            _lastActionRound = int.MinValue;   // 4.28.2：新一场从第 1 回合重新算（连战第二场的回合号会回到 1）
            _netPanelWait = -1f;
            // 4.23.94：连续備揍计数不能带进下一场（瑞笙的那次随机替换会跨场误触发）
            _blockStreak = 0;
            _rebalanceLogged = false;
            _autoRunning = false;
            _battleSeq++;
            _settled = false;
            ArenaData.Computing = false;      // 兜底：上一次计算若异常中断，不让全局事件一直被静默
            _lastGameRound = 0;
            _lastHpL = -1;
            _lastHpR = -1;
            DamageL = DamageR = 0;
            MatchBegin();
            ResetBattleTempo();
            _hurtRoundL = false;
            _hurtRoundR = false;
            ConfigStatus = "\u2060建立角色数值…";
            yield return null;

            CombatStat left = null;
            CombatStat right = null;
            // 4.23.27：毒麻加成是控制器上的属性，不随 CombatStat 克隆走，必须按左右分开取。
            int leftAddPoison = 0, leftAddParalyzed = 0, rightAddPoison = 0, rightAddParalyzed = 0;
            try
            {
                left = ArenaData.Compute(manager, LeftBuild);
                leftAddPoison = ArenaData.LastWeaponPoisonAddition;
                leftAddParalyzed = ArenaData.LastWeaponParalyzedAddition;
                // 4.23.30：记下这一侧「自身底值 + 装备增量」，战斗里改数值要靠它拆分
                LeftOwnStats = ArenaData.LastOwnStats;
                LeftEquipEffect = ArenaData.LastEquipEffect;
                LeftBookEffect = ArenaData.LastBookEffect;
                LeftTalentEffect = ArenaData.LastTalentEffect;
                LeftCustomSkillEffect = ArenaData.LastCustomSkillEffect;
                right = ArenaData.Compute(manager, RightBuild);
                rightAddPoison = ArenaData.LastWeaponPoisonAddition;
                rightAddParalyzed = ArenaData.LastWeaponParalyzedAddition;
                RightOwnStats = ArenaData.LastOwnStats;
                RightEquipEffect = ArenaData.LastEquipEffect;
                RightBookEffect = ArenaData.LastBookEffect;
                RightTalentEffect = ArenaData.LastTalentEffect;
                RightCustomSkillEffect = ArenaData.LastCustomSkillEffect;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[arena] compute failed: " + e);
            }


            if (left != null && right != null && Plugin.DebugMode && System.IO.File.Exists(System.IO.Path.Combine(Plugin.DataDir, "testhp.flag")))
            {
                left.MaxHealth = left.DefaultHealth = left.CurrentHealth = 1;
                right.MaxHealth = right.DefaultHealth = right.CurrentHealth = 1;
            }

            if (left == null || right == null)
            {
                ConfigStatus = "\u2060数值建立失败，已退出竞技场";
                // 4.23.19：以前只 yield break，WrapStartRound 仍会把 Phase 推到 Fighting，
                // 结果是「说要换原始角色，战场却永远不开始」的软锁。这里直接请求离场。
                Plugin.Log.LogError("[arena] compute returned null, leaving arena");
                RequestLeave();
                yield break;
            }

            yield return ApplyFighters(manager, left, right, leftAddPoison, leftAddParalyzed, rightAddPoison, rightAddParalyzed);
            RerollSceneRandom();   // 4.23.55：随机背景每场重抽
            ApplySceneVisuals(manager);
            RerollMusicRandom();   // 4.23.54：随机曲目每场重抽
            PlaySelectedMusic();
            MusicLocked = true;
            ConfigStatus = "";
        }

        // 4.23.27：applyPoison* / applyParalyzed* 是各自 build 算出来的血毒 / 麻毒加成。
        // 原版 SetPlayerStat 只会给「玩家（左侧）」写这两个属性，而且写的是最后一次 Compute 的值，
        // 所以必须在这里按左右各自覆盖，否则玩家的毒麻会跟着对手的制毒数值走。
        public static IEnumerator ApplyFighters(CombatManager manager, CombatStat left, CombatStat right,
            int applyPoisonL, int applyParalyzedL, int applyPoisonR, int applyParalyzedR)
        {
            var p = manager.PlayerAction;
            var e = manager.EnemyAction;

            Plugin.Log.LogInfo("[arena] apply: set stats");
            try
            {
                p.Stat.WeaponPoisonValueAddition = applyPoisonL;
                p.Stat.WeaponParalyzedValueAddition = applyParalyzedL;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[arena] 写入左方毒麻加成失败：" + ex.Message); }
            p.SetStat(left);
            p.Stat.ResetData();
            if (LeftBuild.CarryHealth > 0) p.Stat.Data.CurrentHealth = Mathf.Min(LeftBuild.CarryHealth, p.Stat.Data.MaxHealth);
            if (LeftBuild.CarryStamina >= 0) p.Stat.Data.CurrentStamina = Mathf.Min(LeftBuild.CarryStamina, p.Stat.Data.MaxStamina);
            try
            {
                var lvl = ArenaData.AccessTools_Field(typeof(CombatManager), "_combatLevel")?.GetValue(manager) as CombatLevel;
                var li = ArenaData.GetCharacter(LeftBuild?.CharId);
                if (li?.TalkingDialog != null) p.Stat.SetTalkingDialog(li.TalkingDialog);
                else if (lvl != null && lvl.EnemyTalking != null) p.Stat.SetTalkingDialog(lvl.EnemyTalking);
                else p.Stat.SetTalkingDialog(EmptyTalkDialog());
                EnsureDialogArrays(p.Stat);
            }
            catch { }
            try
            {
                e.Stat.WeaponPoisonValueAddition = applyPoisonR;
                e.Stat.WeaponParalyzedValueAddition = applyParalyzedR;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[arena] 写入右方毒麻加成失败：" + ex.Message); }
            e.SetStat(right);
            e.Stat.ResetData();
            if (RightBuild.CarryHealth > 0) e.Stat.Data.CurrentHealth = Mathf.Min(RightBuild.CarryHealth, e.Stat.Data.MaxHealth);
            if (RightBuild.CarryStamina >= 0) e.Stat.Data.CurrentStamina = Mathf.Min(RightBuild.CarryStamina, e.Stat.Data.MaxStamina);
            try
            {
                var ri = ArenaData.GetCharacter(RightBuild?.CharId);
                if (ri?.TalkingDialog != null) e.Stat.SetTalkingDialog(ri.TalkingDialog);
                else e.Stat.SetTalkingDialog(EmptyTalkDialog());
                EnsureDialogArrays(e.Stat);
            }
            catch { }

            Plugin.Log.LogInfo("[arena] apply: setup controllers");
            float leftGround = BoundsMinY(p.Character.transform);
            float rightGround = BoundsMinY(e.Character.transform);

            p.Setup(e);
            e.Setup(p);

            p.Character.Setup(p, e, p.Stat.Data);
            e.Character.Setup(e, p, e.Stat.Data);
            Plugin.Log.LogInfo("[arena] apply: set data");
            yield return p.Character.SetData();
            yield return e.Character.SetData();

            bool leftAuthoredRight = IsRightFacingName(LeftBuild) || IsAuthoredFacingRight(p.Character);
            bool rightAuthoredRight = IsRightFacingName(RightBuild) || IsAuthoredFacingRight(e.Character);
            LeftCharacter = p.Character;
            try
            {
                var rf = typeof(CombatCharacterController).GetField("_rightPosition", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (rf != null) { rf.SetValue(p.Character, false); rf.SetValue(e.Character, true); }
            }
            catch { }
            // 赵活（玩家本尊）的预制体是按「玩家槽位」做的，本身就在左侧、尺寸也正常：
            // 不要套用 NPC 的包裹/缩放/贴地逻辑，否则会被放大到离谱。只保留「过大」兜底。
            bool leftIsPlayerBuild = LeftBuild != null && LeftBuild.CharId == ArenaData.PlayerKey;
            Transform leftWrap;
            if (leftIsPlayerBuild) leftWrap = p.Character.transform;
            else leftWrap = WrapCharacter(p);
            LeftWrapper = leftWrap;
            var rightWrap = WrapCharacter(e);
            SetRightPosition(p.Character, e.Character);
            FitSides(p, e, leftWrap, rightWrap, leftGround, rightGround, leftAuthoredRight, rightAuthoredRight,
                LeftBuild != null && LeftBuild.FlipFacing, RightBuild != null && RightBuild.FlipFacing,
                leftIsPlayerBuild);

            if (Plugin.DebugMode)
            {
                DumpChar("left", p);
                DumpChar("right", e);
            }

            Plugin.Log.LogInfo("[arena] apply: status ui");
            yield return p.SetupStatusUI();
            yield return e.SetupStatusUI();

            Plugin.Log.LogInfo("[arena] apply: talents (base+build only)");
            yield return AddTalents(p, TalentsForBuild(LeftBuild));
            yield return AddTalents(e, TalentsForBuild(RightBuild));

            BeginOnceBattle();
            BeginSupportBattle();
            CaptureExtraBase(true, p?.Stat?.Data);
            CaptureExtraBase(false, e?.Stat?.Data);
            var leftEffects = _effectsL = ArenaData.BattleEffects(LeftBuild);
            var rightEffects = _effectsR = ArenaData.BattleEffects(RightBuild);
            yield return ApplySupports(p, leftEffects, "L");
            yield return ApplySupports(e, rightEffects, "R");
            // NOTE: specials are state-effect scripts with their own trigger conditions;
            // applying them directly made conditional entries (e.g. 烈火禅) fire unconditionally.
            yield return AddDefaultSpecials(p, leftEffects, "L");
            yield return AddDefaultSpecials(e, rightEffects, "R");
            if (leftEffects?.Specials != null)
            {
                var seenL = new HashSet<string>();
                foreach (var key in leftEffects.Specials)
                {
                    if (string.IsNullOrEmpty(key) || SpecialBlocked(leftEffects, key) || !seenL.Add(key)) continue;   // 同 key 的多份只处理一次，份数交给 AddSpecial
                    int copiesL = DesiredCopies(leftEffects, key);
                    string condL = null;
                    if (leftEffects.SpecialTriggers != null) leftEffects.SpecialTriggers.TryGetValue(key, out condL);
                    var specL = ParseTrigger(condL);
                    if (!specL.immediate) continue;
                    // 4.23.60：勾了「对对方」的词条直接挂到对手身上，自己不会获得。
                    var ctlL = (leftEffects.SpecialFoe != null && leftEffects.SpecialFoe.Contains(key)) ? e : p;
                    if (specL.once && OnceUsed(OnceOwner(leftEffects, "L"), key)) { Plugin.Log.LogInfo("[special] 跳过一次性词条(已用过) " + key); continue; }
                    if (specL.once) { yield return AddOnceSpecial(ctlL, key, OnceOwner(leftEffects, "L")); }
                    else yield return AddSpecial(ctlL, key, copiesL, true);
                }
            }
            if (rightEffects?.Specials != null)
            {
                var seenR = new HashSet<string>();
                foreach (var key in rightEffects.Specials)
                {
                    if (string.IsNullOrEmpty(key) || SpecialBlocked(rightEffects, key) || !seenR.Add(key)) continue;
                    int copiesR = DesiredCopies(rightEffects, key);
                    string condR = null;
                    if (rightEffects.SpecialTriggers != null) rightEffects.SpecialTriggers.TryGetValue(key, out condR);
                    var specR = ParseTrigger(condR);
                    if (!specR.immediate) continue;
                    // 4.23.60：勾了「对对方」的词条直接挂到对手身上，自己不会获得。
                    var ctlR = (rightEffects.SpecialFoe != null && rightEffects.SpecialFoe.Contains(key)) ? p : e;
                    if (specR.once && OnceUsed(OnceOwner(rightEffects, "R"), key)) { Plugin.Log.LogInfo("[special] 跳过一次性词条(已用过) " + key); continue; }
                    if (specR.once) { yield return AddOnceSpecial(ctlR, key, OnceOwner(rightEffects, "R")); }
                    else yield return AddSpecial(ctlR, key, copiesR, true);
                }
            }
            try
            {
                string fl = (leftEffects?.SpecialFoe != null && leftEffects.SpecialFoe.Count > 0) ? string.Join(",", leftEffects.SpecialFoe) : "-";
                string fr = (rightEffects?.SpecialFoe != null && rightEffects.SpecialFoe.Count > 0) ? string.Join(",", rightEffects.SpecialFoe) : "-";
                if (fl != "-" || fr != "-") Plugin.Log.LogInfo("[arena] foe specials L=[" + fl + "] R=[" + fr + "]");
            }
            catch { }
            // 4.23.61：对手的禁用列表不能把「从左/右挂到对面」的效果一起删掉。
            yield return RemoveDisabledSpecials(p, LeftBuild, RightBuild?.SpecialFoe);
            yield return ApplyPianZhi(p, LeftBuild, RightBuild);
            yield return RemoveDisabledSpecials(e, RightBuild, LeftBuild?.SpecialFoe);
            yield return ApplyPianZhi(e, RightBuild, LeftBuild);
            Plugin.Log.LogInfo($"[arena] apply supports left={p.GetSupportCount()} right={e.GetSupportCount()} effects={p.GetEffectKeyList().Count}");
            if (Plugin.DebugMode)
            {
                LogActionRates("L", p, LeftBuild);
                LogActionRates("R", e, RightBuild);
            }
            try
            {
                if (LeftBuild?.SpecialTriggers != null && LeftBuild.SpecialTriggers.Count > 0)
                    Plugin.Log.LogInfo("[arena] triggers L=" + string.Join(",", LeftBuild.SpecialTriggers.Select(kv => kv.Key + ":" + kv.Value)));
                if (RightBuild?.SpecialTriggers != null && RightBuild.SpecialTriggers.Count > 0)
                    Plugin.Log.LogInfo("[arena] triggers R=" + string.Join(",", RightBuild.SpecialTriggers.Select(kv => kv.Key + ":" + kv.Value)));
            }
            catch { }
            if (Plugin.DebugMode)
                Plugin.Log.LogInfo("[arena] effect keys L=" + string.Join(",", p.GetEffectKeyList()) + " R=" + string.Join(",", e.GetEffectKeyList()));
            Plugin.Log.LogInfo("[arena] apply: update stat");
            // 天赋 / 词条 / 装备可能把「气血上限 / 气力上限」加成为 0 甚至负数。
            // 血条刷新用的是 value / max，分母为 0 会得到 +∞，动画 while 循环永远追不上，
            // 于是整个准备流程停在这里（日志停在 apply: update stat，不报错）。
            GuardBarValues(p.Stat, "左");
            GuardBarValues(e.Stat, "右");
            StatGuardArm(p, e);
            try
            {
                Plugin.Log.LogInfo("[arena] bars L " + (p.Stat?.Data?.CurrentHealth ?? -1) + "/" + (p.Stat?.MaxHealth?.FinalValue ?? -1)
                    + " mp " + (p.Stat?.Data?.CurrentStamina ?? -1) + "/" + (p.Stat?.MaxStamina?.FinalValue ?? -1)
                    + "  R " + (e.Stat?.Data?.CurrentHealth ?? -1) + "/" + (e.Stat?.MaxHealth?.FinalValue ?? -1)
                    + " mp " + (e.Stat?.Data?.CurrentStamina ?? -1) + "/" + (e.Stat?.MaxStamina?.FinalValue ?? -1));
            }
            catch { }
            yield return WaitStatUi(p, "左");
            yield return WaitStatUi(e, "右");
            if (LeftBuild != null && LeftBuild.CarryHealth > 0)
                p.Stat.Data.CurrentHealth = Mathf.Clamp(LeftBuild.CarryHealth, 1, p.Stat.Data.MaxHealth);
            if (RightBuild != null && RightBuild.CarryHealth > 0)
                e.Stat.Data.CurrentHealth = Mathf.Clamp(RightBuild.CarryHealth, 1, e.Stat.Data.MaxHealth);
            Plugin.Log.LogInfo("[arena] apply: done");
        }

        /// <summary>
        /// 血条 / 气力条的分母兜底：CombatStatUI 用 (当前值 / 上限) 算填充比例，
        /// 上限来自 CombatStatItem.FinalValue（BaseValue + 各种修正）。
        /// 天赋 / 词条把上限减到 0 时会产生 +∞，血条动画永远走不完 → 准备流程卡死。
        /// </summary>
        private static void GuardBarValues(CombatStatController c, string tag)
        {
            if (c == null || c.Data == null) return;
            try
            {
                if (c.Data.MaxHealth < 1) c.Data.MaxHealth = 1;
                if (c.Data.MaxStamina < 1) c.Data.MaxStamina = 1;

                int hp = c.MaxHealth != null ? c.MaxHealth.FinalValue : c.Data.MaxHealth;
                if (c.MaxHealth != null && hp < 1)
                {
                    c.MaxHealth.SetBaseValue(1 - c.MaxHealth.ModifyValue);
                    c.MaxHealth.UpdateFinalValue();
                    Plugin.Log.LogWarning("[arena] " + tag + " 气血上限 = " + hp + "（被技能/词条减过头），兜底为 " + c.MaxHealth.FinalValue);
                }

                int mp = c.MaxStamina != null ? c.MaxStamina.FinalValue : c.Data.MaxStamina;
                if (c.MaxStamina != null && mp < 1)
                {
                    c.MaxStamina.SetBaseValue(1 - c.MaxStamina.ModifyValue);
                    c.MaxStamina.UpdateFinalValue();
                    Plugin.Log.LogWarning("[arena] " + tag + " 气力上限 = " + mp + "（被技能/词条减过头），兜底为 " + c.MaxStamina.FinalValue);
                }

                // 血条/气力条的比例是 (当前值 / FinalValue)，不是 / Data.MaxHealth。
                // 天赋、词条把上限压低后，当前值仍按原上限设置 → 比例 > 1 →
                // 血条动画（fillAmount 被 Unity 夹在 0~1）永远追不上，准备流程卡死。
                int hpCap = Mathf.Max(1, c.MaxHealth != null ? c.MaxHealth.FinalValue : c.Data.MaxHealth);
                int mpCap = Mathf.Max(1, c.MaxStamina != null ? c.MaxStamina.FinalValue : c.Data.MaxStamina);
                if (c.Data.CurrentHealth > hpCap)
                {
                    if (Plugin.DebugMode)
                        Plugin.Log.LogInfo("[arena] " + tag + " 当前气血 " + c.Data.CurrentHealth + " > 上限 " + hpCap + "，夹到上限");
                    c.Data.CurrentHealth = hpCap;
                }
                if (c.Data.CurrentStamina > mpCap)
                {
                    if (Plugin.DebugMode)
                        Plugin.Log.LogInfo("[arena] " + tag + " 当前气力 " + c.Data.CurrentStamina + " > 上限 " + mpCap + "，夹到上限");
                    c.Data.CurrentStamina = mpCap;
                }
                if (c.Data.CurrentHealth < 0) c.Data.CurrentHealth = 0;
                if (c.Data.CurrentStamina < 0) c.Data.CurrentStamina = 0;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[arena] guard bars failed: " + ex.Message);
            }
        }

        /// <summary>
        /// UpdateStat() 靠血条动画推进，异常时不会返回。这里限时等待，超时就跳过，
        /// 保证准备流程能继续（否则整个战斗卡在准备界面）。
        /// </summary>
        private static IEnumerator WaitStatUi(CombatActionController ctl, string tag, float seconds = 2f)
        {
            if (ctl == null) yield break;
            var inst = Plugin.Instance;
            if (inst == null)
            {
                yield return ctl.UpdateStat();
                yield break;
            }

            bool done = false;
            Coroutine co = null;
            try { co = inst.StartCoroutine(WrapStatUi(ctl, delegate { done = true; })); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] stat ui start failed: " + e.Message);
                yield break;
            }

            float waited = 0f;
            while (!done && waited < seconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (!done)
            {
                try { inst.StopCoroutine(co); } catch { }
                Plugin.Log.LogWarning("[arena] " + tag + " 血条刷新超时（" + seconds.ToString("0.0") + " 秒，timeScale=" + Time.timeScale.ToString("0.00") + "），强制推到目标比例后继续准备");
                // 游戏自己的 CombatManager.StartRound 也在等同一个 UpdateStat，
                // 只停我们这层包装协程没用 → 直接把 fillAmount 设成目标比例，
                // 让它的 while 循环条件立刻不成立，动画协程下一帧自然结束。
                ForceBarInstant(ctl, tag);
            }
        }

        private static IEnumerator WrapStatUi(CombatActionController ctl, System.Action onDone)
        {
            yield return ctl.UpdateStat();
            if (onDone != null) onDone();
        }

        /// <summary>把血条/气力条的填充比例直接设成目标值，绕过 timeScale=0 时不推进的动画协程。</summary>
        private static void ForceBarInstant(CombatActionController c, string tag)
        {
            try
            {
                var ui = c != null ? c.UI : null;
                var st = c != null ? c.Stat : null;
                if (ui == null || st == null) return;
                int hpMax = st.MaxHealth != null ? st.MaxHealth.FinalValue : (st.Data != null ? st.Data.MaxHealth : 0);
                int mpMax = st.MaxStamina != null ? st.MaxStamina.FinalValue : (st.Data != null ? st.Data.MaxStamina : 0);
                int hpCur = st.Data != null ? st.Data.CurrentHealth : 0;
                int mpCur = st.Data != null ? st.Data.CurrentStamina : 0;
                SetBarFill(ui, "_hpBar", hpCur, hpMax);
                SetBarFill(ui, "_mpBar", mpCur, mpMax);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] " + tag + " 血条兜底失败：" + e.Message);
            }
        }

        private static void SetBarFill(object ui, string fieldName, int value, int max)
        {
            var barField = ArenaData.AccessTools_Field(typeof(CombatStatUI), fieldName);
            object bar = barField != null ? barField.GetValue(ui) : null;
            if (bar == null) return;
            float fill = max > 0 ? Mathf.Clamp01((float)value / max) : (value > 0 ? 1f : 0f);
            var normalField = ArenaData.AccessTools_Field(typeof(CombatStatBar), "_normalImage");
            var backField = ArenaData.AccessTools_Field(typeof(CombatStatBar), "_backImage");
            SetImageFill(normalField != null ? normalField.GetValue(bar) : null, fill);
            SetImageFill(backField != null ? backField.GetValue(bar) : null, fill);
        }

        private static void SetImageFill(object image, float fill)
        {
            if (image == null) return;
            var prop = image.GetType().GetProperty("fillAmount");
            if (prop != null && prop.CanWrite) prop.SetValue(image, fill, null);
        }

        // 4.23.24：timeScale 被外部改乱时的限频告警时刻
        private static float _tsLastWarn;

        /// <summary>
        /// 竞技场开着的时候 timeScale 一律由我们定，防止被外部改乱：
        /// ①目标值 = 暂停 / 查看 / 等出枪 ? 0 : 设定倍速；实际值比目标值高就当帧压回。
        /// ②4.23.26 起不再只管 Fighting：准备阶段游戏本体也会把 ts 写成 _speedTime（默认 2 倍），
        ///   那一段跑成 2 倍同样会让人觉得「这一局变快了」，所以提前到整段战斗流程。
        /// ③4.23.34：ts=0 一律不抢（原版暂停 / 属性面板也是 0），不再自动恢复。
        /// 告警每 1 秒最多一条，避免刷屏。
        /// </summary>
        private static void TickAutoTimeScale()
        {
            if (!Enabled || Phase == ArenaPhase.None || Phase == ArenaPhase.Configuring
                || Phase == ArenaPhase.Finished)
            {
                return;
            }
            float want = (Paused || InspectOpen || GunWaiting) ? 0f : Speed;
            float ts = Time.timeScale;
            if (ts > want + 0.001f)
            {
                SetTimeScale(want);
                WarnTimeScale("超过", ts);
                return;
            }
            if (want <= 0.0001f)
            {
                return;
            }
            // 4.23.57：原版自己的加速开关（每场开打会走 EnableSpeedTime）会把 _currentSpeedTime /
            // _speedTime 改回 PlayerPrefs 里存的值（默认 2f）。timeScale 已经被我们压回，但回合
            // 动画与出招间隔读的是这两个字段 —— 表现就是「打着打着忽然变快」。每次核对，漂了就写回。
            EnforceVanillaSpeed(want);
            if (!Fighting)
            {
                return;
            }
            // 4.23.34：ts=0 不再自动「救回来」。原版自己暂停战斗（属性面板 / 暂停菜单）就是把
            // timeScale 设成 0，以前这里 1.5 秒后强行改回 Speed，等于把原版的暂停顶掉、自动战斗
            // 继续跑。现在只要不是我们自己的暂停，就老实等着；要恢复请用本 MOD 的暂停按钮或
            // 原版面板自己的「继续」。
        }

        /// <summary>4.23.57：把原版的当前倍速 / 目标倍速重新对齐到 want（漂移就写回，限频告警）。</summary>
        private static void EnforceVanillaSpeed(float want)
        {
            var cm = CombatManager.Instance;
            if (cm == null || _speedField == null) return;
            float cur;
            try { cur = Convert.ToSingle(_speedField.GetValue(cm)); }
            catch { return; }
            float bas = 0f;
            try { if (_baseSpeedField != null) bas = Convert.ToSingle(_baseSpeedField.GetValue(cm)); }
            catch { }
            if (Mathf.Abs(cur - want) <= 0.01f && Mathf.Abs(bas - want) <= 0.01f) return;
            SetVanillaSpeed(want);
            WarnTimeScale("原版倍速字段 " + cur.ToString("0.##") + " / " + bas.ToString("0.##"), cur);
        }

        /// <summary>4.23.24：倍速被外部改动的限频告警（每 1 秒最多一条，带当前回合数）。</summary>
        private static void WarnTimeScale(string what, float ts)
        {
            float now = Time.realtimeSinceStartup;
            if (now - _tsLastWarn < 1f) return;
            _tsLastWarn = now;
            int rd = 0;
            try { if (CombatManager.Instance != null) rd = CombatManager.Instance.CurrentRounds; } catch { }
            Plugin.Log.LogWarning("[arena] timeScale=" + ts.ToString("0.00") + " " + what + "设定 "
                + Speed.ToString("0.00") + "，已纠正（round=" + rd + "）");
        }

        // ------------------------------------------------------------------
        //  4.23.26：回合节奏闸门
        //  「倍速忽然加快」在有日志的版本里已经证明不是 Time.timeScale（逐回合日志的 ts 恒等于设定值），
        //  那把这局变快的就只剩「回合被提前推进」——自动喂输入有三条来源（协程包装 / 1.2 秒兜底 /
        //  全自动 0.6 秒），任何一条抢在玩家看清之前开火，观感都是忽然变快。
        //  这里给每回合加一个最小停留时间，三条来源都必须等它过去。
        // ------------------------------------------------------------------
        /// <summary>4.23.34：游戏是否在真的往前走（timeScale 被原版面板压成 0 时不算）。</summary>
        public static bool TempoRunning { get { return Time.timeScale > 0.001f; } }

        /// <summary>
        /// 4.23.34：原版自己在暂停（属性面板 / 暂停菜单都会把 timeScale 设成 0）。
        /// 这时自动战斗必须跟着停：不喂输入，也不要把 0 当成「卡死」再捞回来。
        /// </summary>
        public static bool VanillaPaused
        {
            get
            {
                if (!Fighting || Paused || InspectOpen || GunWaiting || Frozen) return false;
                return Time.timeScale <= 0.001f;
            }
        }

        /// <summary>每回合至少停留的真实秒数（自动推进要等这么久之后才允许）。</summary>
        public static float MinRoundSeconds = 0.45f;

        /// <summary>最近一次检出新回合的真实时刻（0 = 还没开始）。</summary>
        private static float _roundAt;

        /// <summary>4.23.73：节奏闸门自己的计时（以前和 _roundAt 共用，谁先看到新回合谁清零，日志里的 d= 恒为 0.00）。</summary>
        private static float _gateAt;

        /// <summary>4.23.73：上一回合出招到这一回合出招至少隔这么久（秒），短动画的回合不会再连着一闪而过。
        /// 4.23.74 从 2.5 秒降到 1.6 秒：只保留「一拍」的停顿，不再有长时间干等。</summary>
        public static float MinActionGap = 1.6f;

        /// <summary>4.23.74：节奏补时长最多补这么多秒，避免慢回合之后卡住不动。</summary>
        private const float MaxPacingWait = 1.2f;

        /// <summary>上一回合真正出招的时刻（0 = 本场还没出过招）。</summary>
        private static float _lastActAt;

        /// <summary>上一回合从出招到下一次出招实际花了多少秒。</summary>
        private static float _prevRoundSeconds;

        /// <summary>4.23.57：闸门自同步用的游戏回合号（-1 = 还没看过）。</summary>
        private static int _gateRound = -1;

        /// <summary>True 表示这一回合已经停留够久，允许自动推进。</summary>
        public static bool TempoGateOpen
        {
            get
            {
                if (!Fighting) return true;
                // 4.23.57：回合已经推进、但 TickSpecialTriggers 还没跑到的那几帧里，_roundAt 还停在
                // 上一回合 —— 闸门这时会提前放行，两回合几乎连着过（日志里 d=0.13 那种）。
                // 这里按游戏回合号自同步：看到新回合就把停留计时归零，等够 MinRoundSeconds 再放。
                var mm = CombatManager.Instance;
                int gr = mm != null ? mm.CurrentRounds : -1;
                if (gr != _gateRound)
                {
                    _gateRound = gr;
                    _gateAt = Time.realtimeSinceStartup;
                    return false;
                }
                if (_gateAt <= 0f) return true;
                return Time.realtimeSinceStartup - _gateAt >= MinRoundSeconds;
            }
        }

        /// <summary>4.23.26：开新一场时复位节奏闸门与协程计数（避免上一场残留把闸门 / 等待判断带歪）。</summary>
        private static void ResetBattleTempo()
        {
            ResetRoundLimit();
            _roundAt = 0f;
            _gateAt = 0f;
            _gateRound = -1;
            _lastActAt = 0f;
            _prevRoundSeconds = 0f;
            _tsLastWarn = 0f;
            _nextInputAt = 0f;
            try { CoroLog.ClearStale(); } catch { }
        }

        // ------------------------------------------------------------------
        //  4.23.16：半自动 / 全自动
        //  半自动（默认）= 出招自动，但嘴攻台词、旁白这类对话框仍要玩家点一下；
        //  全自动 = 连这些对话框也替玩家点掉。
        // ------------------------------------------------------------------
        public static bool FullAuto;
        private static FieldInfo _nextInputField;
        private static float _nextInputAt;

        public static void SetFullAuto(bool on)
        {
            FullAuto = on;
            UiTheme.FullAuto = on;
            try { UiTheme.SaveSettings(); } catch { }
            Plugin.Log.LogInfo("[arena] fullauto=" + on);
        }

        /// <summary>全自动时替玩家点掉「继续」：游戏用 CombatManager._triggerNextInput 判定 WaitNextInput。</summary>
        private static void TickFullAutoDialog()
        {
            if (!FullAuto || !Fighting || Paused || Frozen) return;
            var m = CombatManager.Instance;
            if (m == null) return;
            if (_nextInputField == null)
            {
                _nextInputField = ArenaData.AccessTools_Field(typeof(CombatManager), "_triggerNextInput");
                if (_nextInputField == null) return;
            }
            if (!TempoRunning || !TempoGateOpen) return;
            if (Time.realtimeSinceStartup - _nextInputAt < 0.6f) return;
            _nextInputAt = Time.realtimeSinceStartup;
            try { _nextInputField.SetValue(m, true); } catch { }
        }

        private static void ApplyDebugCharOverride()
        {
            try
            {
                foreach (var pair in new[] { new[] { "leftchar.txt", "L" }, new[] { "rightchar.txt", "R" } })
                {
                    string path = System.IO.Path.Combine(Plugin.DataDir, pair[0]);
                    if (!System.IO.File.Exists(path)) continue;
                    string name = System.IO.File.ReadAllText(path).Trim();
                    var c = ArenaData.Characters.FirstOrDefault(x => x.Name == name || x.BaseName == name || x.Id == name
                    || x.Name.Contains(name) || (x.BaseName != null && x.BaseName.Contains(name)));
                    if (c == null) continue;
                    var build = ArenaData.NewBuild(c.Id);
                    if (pair[1] == "L") LeftBuild = build; else RightBuild = build;
                }
                string scenePath = System.IO.Path.Combine(Plugin.DataDir, "scene.txt");
                if (System.IO.File.Exists(scenePath))
                {
                    string want = System.IO.File.ReadAllText(scenePath).Trim();
                    SceneLevelName = want == "default" ? null : want;
                }
                string supPath = System.IO.Path.Combine(Plugin.DataDir, "supports.txt");
                if (System.IO.File.Exists(supPath) && int.TryParse(System.IO.File.ReadAllText(supPath).Trim(), out int sup))
                    MaxSupports = Mathf.Clamp(sup, 0, 8);
                LoadDebugOverrides(LeftBuild, "stats_left.txt");
                LoadDebugOverrides(RightBuild, "stats_right.txt");
                if (!NetSession.Live)
                {
                    TrimSupports(LeftBuild);
                    TrimSupports(RightBuild);
                }

                string musicPath = System.IO.Path.Combine(Plugin.DataDir, "music.txt");
                if (System.IO.File.Exists(musicPath))
                {
                    string want = System.IO.File.ReadAllText(musicPath).Trim();
                    for (int i = 0; i < ArenaData.Musics.Count; i++)
                    {
                        var mu = ArenaData.Musics[i];
                        if (mu.Key == want || mu.Name == want) { MusicIndex = i; break; }
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] debug char override failed: " + e.Message);
            }
        }

        public static void DumpCurrent()
        {
            var m = CombatManager.Instance;
            if (m == null) return;
            DumpChar("live-left", m.PlayerAction);
            DumpChar("live-right", m.EnemyAction);
        }

        private static void LoadDebugOverrides(FighterBuild build, string file)
        {
            if (build == null) return;
            try
            {
                string path = System.IO.Path.Combine(Plugin.DataDir, file);
                if (!System.IO.File.Exists(path)) return;
                foreach (var line in System.IO.File.ReadAllLines(path))
                {
                    var parts = line.Split('=');
                    if (parts.Length != 2) continue;
                    if (int.TryParse(parts[1].Trim(), out int v)) build.Overrides[parts[0].Trim()] = v;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] debug overrides failed: " + e.Message);
            }
        }

        private static void DumpChar(string side, CombatActionController a)
        {
            try
            {
                var c = a.Character;
                if (c == null) { Plugin.Log.LogInfo($"[xform] {side}: no character"); return; }
                Transform t = c.transform;
                var sb = new System.Text.StringBuilder();
                sb.Append($"[xform] {side} name={t.name} lp={t.localPosition} ls={t.localScale} wp={t.position} parent={t.parent?.name} pwp={t.parent?.position}");
                var cam = Camera.main;
                if (cam != null)
                {
                    Vector3 vp = cam.WorldToViewportPoint(t.position);
                    sb.Append($" viewport={vp}");
                }
                foreach (var sr in t.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sb.Append($" | SR:{sr.name} en={sr.enabled} act={sr.gameObject.activeInHierarchy} vis={sr.isVisible} a={sr.color.a} b={sr.bounds.center}/{sr.bounds.size} order={sr.sortingOrder}");
                }
                foreach (var an in t.GetComponentsInChildren<Animator>(true))
                    sb.Append($" | Anim:{an.name} en={an.enabled} speed={an.speed}");
                Plugin.Log.LogInfo(sb.ToString());
                foreach (var cc in UnityEngine.Object.FindObjectsOfType<CombatCharacterController>())
                {
                    Plugin.Log.LogInfo($"[chars] {side}-scan {cc.name} active={cc.gameObject.activeInHierarchy} pos={cc.transform.position} lossy={cc.transform.lossyScale} parent={cc.transform.parent?.name} isLeft={cc == a.Character}");
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[xform] dump failed: " + e.Message);
            }
        }

        private static void DumpTree(Transform t, int depth, string side)
        {
            if (depth > 4) return;
            Plugin.Log.LogInfo($"[tree] {side} {new string(' ', depth * 2)}{t.name} ls={t.localScale} lossy={t.lossyScale}");
            foreach (Transform c in t) DumpTree(c, depth + 1, side);
        }

        private static Transform WrapCharacter(CombatActionController a)
        {
            try
            {
                var c = a.Character.transform;
                var parent = c.parent;
                var wrapper = new GameObject("ArenaRoot").transform;
                wrapper.SetParent(parent, false);
                wrapper.localPosition = Vector3.zero;
                wrapper.localRotation = Quaternion.identity;
                wrapper.localScale = Vector3.one;
                c.SetParent(wrapper, true);
                return wrapper;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[arena] wrap failed: " + ex.Message);
                return a.Character.transform;
            }
        }

        private static bool IsRightFacingName(FighterBuild build)
        {
            return false;
        }

        private static bool IsAuthoredFacingRight(CombatCharacterController controller)
        {
            try
            {
                if (controller == null) return false;
                var t = controller.transform;
                float sx = t.localScale.x;
                var srs = t.GetComponentsInChildren<SpriteRenderer>(true);
                SpriteRenderer main = null;
                foreach (var sr in srs)
                {
                    if (sr == null) continue;
                    if (sr.name.IndexOf("Idle", System.StringComparison.OrdinalIgnoreCase) >= 0) { main = sr; break; }
                    if (main == null && sr.enabled) main = sr;
                }
                if (main == null && srs.Length > 0) main = srs[0];
                bool flip = main != null && main.flipX;
                return (sx < 0f) ^ flip;
            }
            catch
            {
                return false;
            }
        }

        private static void FitSides(CombatActionController p, CombatActionController e, Transform leftWrap, Transform rightWrap, float leftGround, float rightGround, bool leftAuthoredRight, bool rightAuthoredRight, bool leftFlip, bool rightFlip, bool skipLeft = false)
        {
            float enemyContainer = 1f;
            try
            {
                if (e?.Character?.transform?.parent != null)
                    enemyContainer = Mathf.Abs(e.Character.transform.parent.lossyScale.x);
            }
            catch
            {
            }
            if (enemyContainer < 0.01f) enemyContainer = 1f;

            bool leftIsPlayer = ArenaData.PlayerCharacterId != null
                && LeftBuild != null && LeftBuild.CharId == ArenaData.PlayerCharacterId;

            // 赵活（玩家本尊）不参与 NPC 的缩放/贴地：他的预制体本来就在左槽且尺寸正常
            if (!skipLeft)
                FitSide(leftWrap, p.Character, true, enemyContainer, "left", leftGround, leftAuthoredRight, leftFlip);
            FitSide(rightWrap, e.Character, false, enemyContainer, "right", rightGround, rightAuthoredRight, rightFlip);

            // NPC battle prefabs are authored for the enemy slot (order 0), while the
            // player's own prefab carries explicit sorting orders (idle = 5). On the
            // left slot the background then covers order-0 sprites, so lift them.
            if (!leftIsPlayer && !skipLeft) AddSortingOrder(leftWrap, 10);

            // 4.23.71：立绘「过大」兜底只对群像素材（武林盟群侠 / 崆峒弟子众）生效。
            // 其他人物本来比例就正常，之前统一压会把正常立绘也缩小，所以这里先判角色。
            if (FitGroupChar(LeftBuild))
            {
                NormalizeOversized(leftWrap, rightWrap, leftGround, rightGround);

                // 开战后原版会重设一次角色缩放/位置，把压好的比例顶掉；
                // 隔几秒复核，被顶回来就再压回去（复核本身也会打 [fit] 日志）。
                _fitL = leftWrap;
                _fitR = rightWrap;
                _fitLG = leftGround;
                _fitRG = rightGround;
                RunCoroutine(RefitLater());
            }
            else
            {
                _fitL = null;
                _fitR = null;
            }
        }

        /// <summary>当前可见 Sprite 的包围盒高度（世界单位）。</summary>
        private static float BoundsHeight(Transform t)
        {
            float min = float.NaN, max = float.NaN;
            foreach (var sr in t.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!sr.enabled || sr.sprite == null) continue;
                float lo = sr.bounds.min.y, hi = sr.bounds.max.y;
                if (float.IsNaN(min) || lo < min) min = lo;
                if (float.IsNaN(max) || hi > max) max = hi;
            }
            return float.IsNaN(min) || float.IsNaN(max) ? 0f : max - min;
        }

        private static void FitSide(Transform wrapper, CombatCharacterController controller, bool isLeft, float targetWorldScale, string tag, float groundY, bool authoredRight, bool flip)
        {
            try
            {
                if (wrapper == null || controller == null) return;
                var parent = wrapper.parent;
                if (parent == null || Mathf.Abs(parent.lossyScale.x) < 0.0001f) return;

                float beforeMinY = BoundsMinY(wrapper);
                if (float.IsNaN(groundY)) groundY = beforeMinY;
                Vector3 pl = parent.lossyScale;
                float sx = targetWorldScale / Mathf.Abs(pl.x);
                float sy = targetWorldScale / Mathf.Abs(pl.y);
                // Desired: left side faces right, right side faces left.
                // Mirror only when the prefab's authored facing already differs.
                bool needMirror = (authoredRight != isLeft) ^ flip;
                wrapper.localScale = new Vector3((needMirror ? -1f : 1f) * Mathf.Abs(sx), Mathf.Abs(sy), 1f);

                float afterMinY = BoundsMinY(wrapper);
                if (!float.IsNaN(groundY) && !float.IsNaN(afterMinY))
                    wrapper.position += new Vector3(0f, groundY - afterMinY, 0f);

                if (Plugin.DebugMode)
                    Plugin.Log.LogInfo($"[fit] {tag} target={targetWorldScale} parent={pl} local={wrapper.localScale} ground={groundY} minY={BoundsMinY(wrapper)} rightPos={controller.RightPosition} type={controller.GetType().Name}");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[arena] fit side failed: " + ex.Message);
            }
        }

        private static Transform _fitL;
        private static Transform _fitR;
        private static float _fitLG;
        private static float _fitRG;

        // 4.23.71：只有这两张「一张图里挤了好几个人的」群像素材才参与缩放，其余人物保持原尺寸。
        private static readonly string[] FitGroupNames = { "武林盟群侠", "崆峒弟子众" };

        /// <summary>4.23.71：左侧角色是不是需要压的群像素材（按显示名 / 角色名 / 基础名 判）。</summary>
        private static bool FitGroupChar(FighterBuild build)
        {
            if (build == null) return false;
            string[] cand = new string[3];
            cand[0] = build.DisplayName;
            try
            {
                var info = ArenaData.GetCharacter(build.CharId);
                if (info != null)
                {
                    cand[1] = info.Name;
                    cand[2] = info.BaseName;
                }
            }
            catch
            {
            }
            for (int i = 0; i < cand.Length; i++)
            {
                string nm = cand[i];
                if (string.IsNullOrEmpty(nm)) continue;
                for (int j = 0; j < FitGroupNames.Length; j++)
                    if (nm.IndexOf(FitGroupNames[j], System.StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        /// <summary>
        /// 4.23.71：立绘过大兜底，只处理左侧（玩家侧），且只对群像素材生效。
        /// 右侧是敌方，群像素材放在右边时原尺寸本来就合适，之前左右对称地压会把右边也缩小。
        /// 判据以「可见高度」为主：超过对手 1.15 倍就压到和对手一样高；
        /// 群像图宽度天然是单人的两三倍，宽度只在宽到对手 3 倍以上时才兜底收到 2.8 倍。
        /// </summary>
        private static void NormalizeOversized(Transform leftWrap, Transform rightWrap, float leftGround, float rightGround)
        {
            try
            {
                float wL, hL, wR, hR;
                BoundsBox(leftWrap, out wL, out hL);
                BoundsBox(rightWrap, out wR, out hR);
                if (hL < 0.01f || hR < 0.01f) return;
                const float maxRatio = 1.15f;  // 超过对手 1.15 倍算「过大」
                const float fitRatio = 1f;     // 压回到和对手一样高
                // 4.23.71：只压左侧（玩家侧），且只压群像素材。
                float kL = FitFactor(wL, hL, wR, hR, maxRatio, fitRatio);
                if (kL >= 1f) return;
                if (!FitGroupChar(LeftBuild))
                {
                    Plugin.Log.LogInfo("[fit] left 不缩放（只对群像生效）char=" + (LeftBuild != null ? LeftBuild.CharId : "?") + " k=" + kL.ToString("0.00"));
                    return;
                }
                ShrinkTo(leftWrap, kL, leftGround, "left", wL, hL, wR, hR);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[fit] normalize failed: " + ex.Message); }
        }

        /// <summary>
        /// 返回要乘到 localScale 上的系数（1 = 不用动）。高度是主判据；
        /// 宽度只在「宽到对手 3 倍以上」时兜底收到 2.8 倍，正常群像不会被按宽度压。
        /// </summary>
        private static float FitFactor(float wSelf, float hSelf, float wFoe, float hFoe, float maxRatio, float fitRatio)
        {
            float k = 1f;
            if (hFoe > 0.01f && hSelf > hFoe * maxRatio) k = Mathf.Min(k, (hFoe * fitRatio) / hSelf);
            if (wFoe > 0.01f && wSelf > wFoe * 3f) k = Mathf.Min(k, (wFoe * 2.8f) / wSelf);
            return k;
        }

        /// <summary>4.23.67：开战后原版会重设角色缩放，隔几秒复核，被顶回来就再压回去。</summary>
        private static IEnumerator RefitLater()
        {
            float[] waits = { 0.6f, 1.6f, 3.2f };
            for (int i = 0; i < waits.Length; i++)
            {
                yield return new WaitForSecondsRealtime(waits[i]);
                if (!KeyActive) yield break;
                if (_fitL == null || _fitR == null) yield break;
                NormalizeOversized(_fitL, _fitR, _fitLG, _fitRG);
            }
        }

        private static void ShrinkTo(Transform t, float k, float ground, string tag, float wSelf, float hSelf, float wFoe, float hFoe)
        {
            if (t == null) return;
            k = Mathf.Clamp(k, 0.05f, 1f);
            if (k > 0.99f) return;
            var sc = t.localScale;
            t.localScale = new Vector3(sc.x * k, sc.y * k, sc.z);
            float minY = BoundsMinY(t);
            if (!float.IsNaN(ground) && !float.IsNaN(minY)) t.position += new Vector3(0f, ground - minY, 0f);
            Plugin.Log.LogInfo("[fit] " + tag + " 立绘过大 x" + k.ToString("0.00")
                + " (L=" + wSelf.ToString("0") + "x" + hSelf.ToString("0")
                + " R=" + wFoe.ToString("0") + "x" + hFoe.ToString("0") + ")");
        }

        /// <summary>可见 Sprite 的世界包围盒（宽 × 高）。</summary>
        private static void BoundsBox(Transform t, out float w, out float h)
        {
            w = 0f;
            h = 0f;
            if (t == null) return;
            float minX = float.NaN, maxX = float.NaN, minY = float.NaN, maxY = float.NaN;
            foreach (var sr in t.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!sr.enabled || sr.sprite == null) continue;
                var b = sr.bounds;
                if (float.IsNaN(minX) || b.min.x < minX) minX = b.min.x;
                if (float.IsNaN(maxX) || b.max.x > maxX) maxX = b.max.x;
                if (float.IsNaN(minY) || b.min.y < minY) minY = b.min.y;
                if (float.IsNaN(maxY) || b.max.y > maxY) maxY = b.max.y;
            }
            if (float.IsNaN(minX) || float.IsNaN(maxX) || float.IsNaN(minY) || float.IsNaN(maxY)) return;
            w = maxX - minX;
            h = maxY - minY;
        }

        private static void AddSortingOrder(Transform t, int delta)
        {
            try
            {
                foreach (var sr in t.GetComponentsInChildren<SpriteRenderer>(true))
                    sr.sortingOrder += delta;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] sorting offset failed: " + e.Message);
            }
        }

        private static float BoundsMinY(Transform t)
        {
            float min = float.NaN;
            foreach (var sr in t.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!sr.enabled || sr.sprite == null) continue;
                float y = sr.bounds.min.y;
                if (float.IsNaN(min) || y < min) min = y;
            }
            return min;
        }

        private static string KeyBase(string key)
        {
            if (string.IsNullOrEmpty(key)) return key;
            int i = key.LastIndexOf('_');
            return i > 0 ? key.Substring(0, i) : key;
        }

        private static bool HasEffectBase(CombatActionController c, string key)
        {
            try
            {
                // 4.29.43：自制 key（@...，例如 @sup:my_support_1）常以 _数字 结尾，
                // KeyBase 会把 _1 当成份数后缀，导致不同自制条目的“已挂上”判断互相串。
                if (key.StartsWith("@", StringComparison.Ordinal)) return CountEffectExact(c, key) > 0;
                string b = KeyBase(key);
                foreach (var e in c.GetEffectKeyList())
                    if (KeyBase(e) == b) return true;
            }
            catch { }
            return false;
        }

        /// <summary>身上指定 key 的效果个数（精确匹配，不把同 base 的变体算进来）。</summary>
        private static int CountEffectExact(CombatActionController c, string key)
        {
            if (c == null || string.IsNullOrEmpty(key)) return 0;
            try
            {
                int n = 0;
                foreach (var e in c.GetEffectKeyList()) if (e == key) n++;
                return n;
            }
            catch { return 0; }
        }

        /// <summary>这条词条在当前配置里被选了几份（未选 / 自带返回 1，最多 MaxSpecialCopies）。</summary>
        /// <summary>
        /// 这个词条最终该在场上挂几份：手选几份算几份，角色自带且没被关掉再加 1 份。
        /// 开战瞬间与「战斗改词条」共用这一套算法，避免两边口径不一致。
        /// </summary>
        public static int DesiredCopies(FighterBuild build, string key)
        {
            if (build == null || string.IsNullOrEmpty(key)) return 0;
            int n = 0;
            if (build.Specials != null)
                for (int i = 0; i < build.Specials.Count; i++)
                    if (build.Specials[i] == key) n++;
            try
            {
                var ch = ArenaData.GetCharacter(build.CharId);
                if (ch != null && ch.DefaultSpecials != null && ch.DefaultSpecials.Contains(key)
                    && (build.DisabledSpecials == null || !build.DisabledSpecials.Contains(key)))
                    n++;
            }
            catch { }
            if (n <= 0) return 0;
            return Mathf.Clamp(n, 1, ArenaData.SpecialCopyLimit(key));
        }

        /// <summary>是否还需要再补挂：多份按精确 key 计数，单份沿用「同 base 即已存在」的去重。</summary>
        private static bool NeedMoreCopies(CombatActionController c, string key, int copies)
        {
            return copies > 1 ? CountEffectExact(c, key) < copies : !HasEffectBase(c, key);
        }

        private static bool HasEffect(CombatActionController c, string key)
        {
            try { return c.GetEffect(key) != null; } catch { return false; }
        }

        private static List<CombatTalentItem> TalentsForBuild(FighterBuild build)
        {
            var innate = ArenaData.GetCharacter(build?.CharId)?.Stat?.TalentItems;
            var list = ArenaData.NativeTalentItems(build, innate);
            return list;
        }

        private static IEnumerator AddTalents(CombatActionController controller, List<CombatTalentItem> items)
        {
            if (items == null) yield break;
            foreach (var item in items.OrderBy(x => x?.Data != null ? x.Data.Priority : 0))
            {
                if (item?.Data == null) continue;
                string key = item.Data.CombatSkillKey;
                if (string.IsNullOrEmpty(key)) continue;
                if (item.Data.DisplayLevel) key += "_" + item.Level;
                if (HasEffectBase(controller, key)) continue;
                yield return controller.AddStateEffect(key, 0);
            }
        }

        public static void RestoreTalkingDialogs(CombatManager m)
        {
            try
            {
                if (m == null) return;
                var lc = ArenaData.GetCharacter(LeftBuild?.CharId);
                var rc = ArenaData.GetCharacter(RightBuild?.CharId);
                if (m.PlayerAction?.Stat != null)
                {
                    m.PlayerAction.Stat.SetTalkingDialog(lc?.TalkingDialog ?? EmptyTalkDialog());
                    EnsureDialogArrays(m.PlayerAction.Stat);
                }
                if (m.EnemyAction?.Stat != null)
                {
                    m.EnemyAction.Stat.SetTalkingDialog(rc?.TalkingDialog ?? EmptyTalkDialog());
                    EnsureDialogArrays(m.EnemyAction.Stat);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[talk] restore failed " + e.Message); }
        }

        public static void EnsureDialogArrays(CombatStatController stat)
        {
            try
            {
                var f = ArenaData.AccessTools_Field(typeof(CombatStatController), "_talkingDialog");
                var d = f?.GetValue(stat) as CombatTalkingDialog;
                if (d == null) return;
                foreach (var fi in typeof(CombatTalkingDialog).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                    if (fi.FieldType == typeof(string[]) && fi.GetValue(d) == null) fi.SetValue(d, new string[0]);
            }
            catch { }
        }

        private static CombatTalkingDialog _emptyTalk;
        private static CombatTalkingDialog EmptyTalkDialog()
        {
            // One shared instance: creating a fresh ScriptableObject on every battle
            // left a clone behind each time (and the game only reads from it).
            if (_emptyTalk != null) return _emptyTalk;
            var d = ScriptableObject.CreateInstance<CombatTalkingDialog>();
            d.NormalTalk = new string[0];
            d.GoodTalk = new string[0];
            d.BadTalk = new string[0];
            d.StopAction = new string[0];
            d.StopTalk = new string[0];
            d.TalkAttacked = new string[0];
            d.Coward = new string[0];
            d.AutoAttack = new string[0];
            d.NoAction = new string[0];
            foreach (var f in typeof(CombatTalkingDialog).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                if (f.FieldType == typeof(string[])) f.SetValue(d, new string[0]);
            _emptyTalk = d;
            return d;
        }

        /// <summary>
        /// 人物自带词条：4.15.7 起也可以配条件。
        /// 没有条件（或条件为空）→ 开战直接挂上；带条件 → 非「立即」的交给
        /// TickSpecialTriggers / 周期分支，这里只处理「立即」与「立即 + 整局一次」。
        /// </summary>
        private static IEnumerator AddDefaultSpecials(CombatActionController controller, FighterBuild build, string side)
        {
            if (controller == null || build == null) yield break;
            var info = ArenaData.GetCharacter(build.CharId);
            if (info?.DefaultSpecials == null) yield break;
            foreach (var key in info.DefaultSpecials)
            {
                if (string.IsNullOrEmpty(key)) continue;
                if (build.DisabledSpecials != null && build.DisabledSpecials.Contains(key)) continue;
                if (build.Specials != null && build.Specials.Contains(key)) continue;   // 选人列表里已按条件处理过
                string cond = null;
                if (build.SpecialTriggers != null) build.SpecialTriggers.TryGetValue(key, out cond);
                var spec = ParseTrigger(cond);
                if (!spec.immediate) continue;                 // 有条件：等 CheckTriggers / 周期分支
                // 4.23.60：勾了「对对方」的自带词条挂到对手身上。
                var tgt = SpecialTarget(controller, build, key);
                if (HasEffectBase(tgt, key)) continue;
                if (spec.once && OnceUsed(OnceOwner(build, side), key))
                {
                    Plugin.Log.LogInfo("[special] 跳过一次性自带词条(已用过) " + key);
                    continue;
                }
                if (spec.once) yield return AddOnceSpecial(tgt, key, OnceOwner(build, side));
                else yield return AddSpecial(tgt, key);
            }
        }

        // 4.23.61：skip 里是「由对手挂到本控制器身上」的 key，不能被本侧的禁用列表顺手删掉。
        private static IEnumerator RemoveDisabledSpecials(CombatActionController controller, FighterBuild build, HashSet<string> skip = null)
        {
            if (controller == null || build?.DisabledSpecials == null) yield break;
            foreach (var key in build.DisabledSpecials)
            {
                if (string.IsNullOrEmpty(key)) continue;
                if (skip != null && skip.Contains(key)) continue;
                var actual = new List<string>(controller.GetEffectKeyList());
                foreach (var ak in actual)
                {
                    if (ak == key || ak.StartsWith(key + "_"))
                        yield return controller.InstantlyRemoveEffectByKey(ak, notify: false);
                }
            }
        }

        /// <summary>把界面里的 key 解析成效果库里真正的 key（含 base / _1.._9 变体回退）。</summary>
        private static string ResolveEffectKey(string key, out CombatStateEffectScriptable eff)
        {
            eff = null;
            if (string.IsNullOrEmpty(key)) return key;
            var db = CombatManager.Instance != null ? CombatManager.Instance.EffectDatabase : null;
            if (db == null) return key;
            string use = key;
            if (db.GetByKey(use) == null)
            {
                int us = key.LastIndexOf('_');
                if (us > 0)
                {
                    string bas = key.Substring(0, us);
                    if (db.GetByKey(bas) != null) use = bas;
                }
            }
            if (db.GetByKey(use) == null)
            {
                for (int i = 1; i <= 9; i++)
                {
                    string cand = key + "_" + i;
                    if (db.GetByKey(cand) != null) { use = cand; break; }
                }
            }
            eff = db.GetByKey(use);
            return use;
        }

        /// <summary>
        /// 挂上一条词条效果。copies &gt; 1 时按「精确 key」计数，
        /// 允许同名词条（C301 / C302 / C302_10 人海战术）与同一 key 的多份副本共存；
        /// copies == 1 时沿用原来的「同 base 即视为已存在」去重。
        /// </summary>
        private static IEnumerator AddSpecial(CombatActionController controller, string key, int copies = 1, bool exact = false)
        {
            if (string.IsNullOrEmpty(key)) yield break;
            if (ArenaData.IsCustomKey(key))
            {
                yield return AddCustomSpecial(controller, key, copies);
                yield break;
            }
            CombatStateEffectScriptable eff;
            string use = ResolveEffectKey(key, out eff);
            if (eff == null)
            {
                Plugin.Log.LogWarning("[arena] special missing: " + key);
                yield break;
            }
            Plugin.Log.LogInfo("[arena] special " + use + " type=" + eff.Type + " rounds=" + eff.Rounds
                + (copies > 1 ? " copies=" + copies : "") + " -> " + SideOf(controller));
            if (exact || copies > 1)
            {
                if (CountEffectExact(controller, use) >= Mathf.Max(1, copies)) yield break;
            }
            else if (HasEffectBase(controller, use)) yield break;
            int want = Mathf.Clamp(copies, 1, Mathf.Max(1, MaxSpecialCopies));
            int have = (exact || copies > 1) ? CountEffectExact(controller, use) : 0;
            for (int ci = Mathf.Max(0, have); ci < want; ci++)
            {
                int before = CountEffectExact(controller, use);
                yield return controller.AddStateEffect(use, 0);
                try
                {
                    var ge = controller.GetEffect(use);
                    if (ge != null)
                    {
                        // 只在次数没写进去时补：无条件改写会把「次數」型词条的累加抹平，
                        // 这正是 4.23.20「人海战术 ×N 不生效」的根因。
                        if (use == "S905" || use.StartsWith("S905_")) ge.RemainRounds = 1;
                        else if (eff.Rounds > 0 && ge.RemainRounds <= 0) ge.RemainRounds = eff.Rounds;
                    }
                }
                catch { }
                int after = CountEffectExact(controller, use);
                if (after <= before) break;
            }
            // 4.23.61：挂完还不在身上就记一条，方便从日志判断「没生效」是挂不上还是被后续流程删掉。
            if (!HasEffectBase(controller, use))
                Plugin.Log.LogWarning("[arena] special not applied " + use + " side=" + SideOf(controller));
            if (want > 1)
            {
                // 「次數」型效果游戏侧只留一条、用次数累加，所以按份数把次数写足
                try
                {
                    var ge = controller.GetEffect(use);
                    if (ge != null && CountEffectExact(controller, use) < want
                        && eff.Rounds > 0 && ge.Type == CombatStateEffectType.次數)
                        ge.RemainRounds = eff.Rounds * want;
                }
                catch { }
            }
        }

        private static IEnumerator AddSupport(CombatActionController controller, string key)
        {
            if (string.IsNullOrEmpty(key)) yield break;
            // 4.29.25（P4）：自制助战没有原版效果资产，挂载与步骤全部由 MOD 自算。
            if (ArenaData.IsCustomSupport(key))
            {
                yield return AddCustomSupport(controller, key);
                yield break;
            }
            Plugin.Log.LogInfo("[arena] support " + key + " -> " + SideOf(controller));
            yield return controller.AddStateEffect(key, 0);
        }

        public static IEnumerator OnGameOver(bool win)
        {
            // 同一场只结算一次；隔了很久的重复调用仍然放行（防止极端情况下漏结算）
            // 客机等待结算的旧协程可能已被场景切换打断。此时房主结果已到，允许主循环补一次结算；
            // 若旧协程仍在，它恢复后会看到 NetResult 已写入而退出，不会重复结算。
            bool recoverClientResult = NetSession.IsClient && NetSession.InBattle && NetBattle.SettleReady
                && NetBattle.HostEnded && Phase == ArenaPhase.Fighting && !NetResult;
            if (_settled && !recoverClientResult
                && (NetSession.InBattle || NetBattle.SettleReady || Time.realtimeSinceStartup - _settledAt < 6f))
            {
                Plugin.Log.LogInfo("[arena] 忽略重复的 GameOver（本场已结算）");
                yield break;
            }
            _settled = true;
            _settledAt = Time.realtimeSinceStartup;
            bool netBattle = NetSession.InBattle || NetBattle.Active;
            if (NetSession.InBattle)
            {
                if (NetSession.IsHost)
                {
                    NetBattle.HostFinish(win);
                }
                else if (!NetBattle.SettleReady)
                {
                    // 客机不能自行宣布胜负。保持等待，超时双方退出同步，禁止继续按单机结算。
                    int match = NetSession.MatchId, fight = NetSession.FightId;
                    float deadline = Time.realtimeSinceStartup + 30f;
                    while (!NetBattle.SettleReady && NetSession.InBattle && NetBattle.Active && match == NetSession.MatchId
                        && fight == NetSession.FightId && Time.realtimeSinceStartup < deadline)
                        yield return null;
                    if (!NetSession.InBattle || match != NetSession.MatchId) yield break;
                    if (!NetBattle.SettleReady)
                    {
                        if (NetBattle.Active && fight == NetSession.FightId) NetBattle.AbortSync("未收到房主的胜负判定");
                        yield break;
                    }
                    // 等待期间可能已由 TryAuto 的兜底调用完成结算，旧协程不得重复写战报或开启下一场。
                    if (NetResult || Phase == ArenaPhase.Finished) yield break;
                }
                if (NetSession.IsClient) win = !NetBattle.SettleLeftWon;
            }
            NetResult = netBattle;   // 联机对局：结算时不弹带按钮的结算窗
            Phase = ArenaPhase.Finished;
            Paused = false;
            InspectOpen = false;
            MusicLocked = false;
            try
            {
                CheckOnceTriggered(CombatManager.Instance != null ? CombatManager.Instance.PlayerAction : null,
                    LeftBuild, OnceOwner(LeftBuild, "L"));
                CheckOnceTriggered(CombatManager.Instance != null ? CombatManager.Instance.EnemyAction : null,
                    RightBuild, OnceOwner(RightBuild, "R"));
            }
            catch { }
            LeftWon = win;
            ResultShownAt = Time.realtimeSinceStartup;
            // 「自动下一项」（场景/音乐）以前只在普通单场结束时推进，
            // 连战/小队/锦标赛都会提前 return，所以那些模式下开关无效（4.19.3 修复）。
            // 每场只推进一次，放在结算最前面，保证所有模式一致。
            AdvanceAutoNext();
            try { ReportFinish(win); } catch { }
            ArenaUI_ResetConfirm();
            SetTimeScale(1f);
            ConfigStatus = "";
            Plugin.Log.LogInfo("[arena] battle finished, left won=" + win);
            if (netBattle && NetBattle.ChainOn && NetBattle.NextReady && !NetBattle.ChainOver)
            {
                // 4.28.1 联机连战：这一场打完，原地换人接着打下一场（不回候场、不断线）
                try
                {
                    if (ArenaOverlay.Instance != null)
                        ArenaOverlay.Instance.StartCoroutine(NetChainNextRound());
                    else
                        Plugin.Log.LogWarning("[net] 界面不在，没法接着打连战");
                }
                catch (Exception e) { Plugin.Log.LogWarning("[net] schedule chain round failed: " + e.Message); }
            }
            else if (netBattle)
            {
                // 4.29.11：联机单场打完**不再**自动弹回选人界面 —— 结果窗留着，两边各自选
                // 「再战 / 调整」，选同一样才往下走（见 NetSession.SendNextWant / TryNextAgree）。
                // 4.29.12：连战打完（有一边没人了）也走同一套「再战 / 调整」投票，不再直接弹回候场
                if (NetBattle.ChainOn) ConfigStatus = "\u2060连战结束：有一边没人了";
                try { NetSession.BeginResult(); } catch { }
                NetResult = true;
                Plugin.Log.LogInfo("[net] 结果窗停住，等两边各自选「再战 / 调整」");
            }
            if (ChainActive)
            {
                if (_resolvedBattleId == ChainBattleId) yield break;
                // ChainBattleId 已去重。极速对战可能在一秒内完成下一局，仍需结算。
                _resolvedBattleId = ChainBattleId;
                if (ChainLeft.Count == 0 || ChainRight.Count == 0)
                {
                    ChainActive = false;
                    if (!SquadMatchActive) ChainMode = false;
                    // 4.23.75：小队赛也要能打三局两胜，先问 TrySquadBo3 要不要重开本场。
                    if (SquadMatchActive && !TrySquadBo3(LeftWon)) FinishSquadMatch(LeftWon);
                    yield break;
                }
                if (_chainRightSnapshot != null && _chainRightSnapshot.Count == 1 && _chainLeftSnapshot != null && _chainLeftSnapshot.Count > 1)
                {
                    if (LeftWon)
                    {
                        ChainActive = false;
                        ChainMode = false;
                        yield break;
                    }
                    _chainLeftPos++;
                    if (_chainLeftPos >= _chainLeftSnapshot.Count)
                    {
                        ChainActive = false;
                        ChainMode = false;
                        yield break;
                    }
                    LeftBuild = _chainLeftSnapshot[_chainLeftPos].Clone();
                    RightBuild = _chainRightSnapshot[0].Clone();
                    LeftBuild.CarryHealth = -1;
                    var cm1 = CombatManager.Instance;
                    int rhp = LastRightHp;
                    int rmax = cm1?.EnemyAction?.Stat?.Data != null ? cm1.EnemyAction.Stat.Data.MaxHealth : 0;
                    if (rhp <= 0 && cm1?.EnemyAction?.Stat?.Data != null) rhp = cm1.EnemyAction.Stat.Data.CurrentHealth;
                    if (rmax <= 0) rmax = rhp;
                    // 4.23.91：两场之间回血（0 = 保持残血，与旧版一致）
                    RightBuild.CarryHealth = ChainHealHp(rhp, rmax);
                    if (cm1?.EnemyAction?.Stat?.Data != null)
                        RightBuild.CarryStamina = cm1.EnemyAction.Stat.Data.CurrentStamina;
                    _autoStart = true;
                    SkipConfigNext = true;
                    _rematchPending = true;
                    _battlePrepared = false;
                    ChainBattleId++;
                    ReloadCombat();
                    yield break;
                }
                if (_chainLeftSnapshot != null && _chainLeftSnapshot.Count == 1 && _chainRightSnapshot != null && _chainRightSnapshot.Count > 1)
                {
                    if (!LeftWon)
                    {
                        ChainActive = false;
                        ChainMode = false;
                        yield break;
                    }
                    _chainRightPos++;
                    if (_chainRightPos >= _chainRightSnapshot.Count)
                    {
                        ChainActive = false;
                        ChainMode = false;
                        yield break;
                    }
                    LeftBuild = _chainLeftSnapshot[0].Clone();
                    RightBuild = _chainRightSnapshot[_chainRightPos].Clone();
                    var cm2 = CombatManager.Instance;
                    int lhp = LastLeftHp;
                    int lmax = cm2?.PlayerAction?.Stat?.Data != null ? cm2.PlayerAction.Stat.Data.MaxHealth : 0;
                    if (lhp <= 0 && cm2?.PlayerAction?.Stat?.Data != null) lhp = cm2.PlayerAction.Stat.Data.CurrentHealth;
                    if (lmax <= 0) lmax = lhp;
                    // 4.23.91：两场之间回血（0 = 保持残血，与旧版一致）
                    LeftBuild.CarryHealth = ChainHealHp(lhp, lmax);
                    if (cm2?.PlayerAction?.Stat?.Data != null)
                        LeftBuild.CarryStamina = cm2.PlayerAction.Stat.Data.CurrentStamina;
                    RightBuild.CarryHealth = -1;
                    _autoStart = true;
                    SkipConfigNext = true;
                    _rematchPending = true;
                    _battlePrepared = false;
                    ChainBattleId++;
                    ReloadCombat();
                    yield break;
                }
                var m = CombatManager.Instance;
                if (m == null)
                {
                    Plugin.Log.LogError("[arena] 连战结算失败：CombatManager 已销毁");
                    ChainActive = false;
                    if (SquadMatchActive && !TrySquadBo3(LeftWon)) FinishSquadMatch(LeftWon);
                    yield break;
                }
                var winner = LeftWon ? LeftBuild : RightBuild;
                var wstat = (LeftWon ? m.PlayerAction : m.EnemyAction)?.Stat?.Data;
                if (winner != null)
                {
                    int hp = LeftWon ? LastLeftHp : LastRightHp;
                    if (hp <= 0 && wstat != null) hp = wstat.CurrentHealth;
                    // 4.23.91：两场之间回血（0 = 保持残血，与旧版一致）
                    winner.CarryHealth = ChainHealHp(hp, wstat != null ? wstat.MaxHealth : 0);
                    if (wstat != null) winner.CarryStamina = wstat.CurrentStamina;
                }
                if (LeftWon) ChainRight.RemoveAt(0);
                else ChainLeft.RemoveAt(0);
                Plugin.Log.LogInfo("[chain] advance L=" + ChainLeft.Count + " R=" + ChainRight.Count + " won=" + LeftWon);
                if (ChainLeft.Count == 0 || ChainRight.Count == 0)
                {
                    ChainActive = false;
                    if (!SquadMatchActive) ChainMode = false;
                    foreach (var b in ChainLeft) { b.CarryHealth = -1; b.CarryStamina = -1; }
                    foreach (var b in ChainRight) { b.CarryHealth = -1; b.CarryStamina = -1; }
                    // 4.23.75：同第一处，小队赛的三局两胜在这里判定。
                    if (SquadMatchActive && !TrySquadBo3(LeftWon)) FinishSquadMatch(LeftWon);
                    yield break;
                }
                LeftBuild = ChainLeft[0];
                RightBuild = ChainRight[0];
                _autoStart = true;
                SkipConfigNext = true;
                _rematchPending = true;
                _battlePrepared = false;
                ChainBattleId++;
                ReloadCombat();
                _autoStart = true;
                SkipConfigNext = true;
                _rematchPending = true;
                yield break;
            }
            if (TournamentActive && !SquadMatchActive && TMatchStarted)
            {
                // 4.23.46：锦标赛的局数跟着「决赛三局两胜」开关走，不再借用全局连战设置。
                int tbo = TournamentBoTarget();
                int tneed = tbo <= 1 ? 1 : 2;
                if (win) TMatchLeftWins++; else TMatchRightWins++;
                if (tbo > 1 && TMatchLeftWins < tneed && TMatchRightWins < tneed)
                {
                    // 4.29.1：这一场还没分出胜负，比分要留住（换配置 / 继续锦标赛都不能清零）
                    TMatchSeries = true;
                    TPending = true;
                    TDeadline = Time.realtimeSinceStartup + 8f;
                    ConfigStatus = "\u2060决赛三局两胜：目前 " + TMatchLeftWins + " : " + TMatchRightWins + "，接着打下一局";
                    yield break;
                }
                var e = Bracket;
                int winnerTeam = -1;
                if (e != null && e.Current != null)
                    // 4.29.9：单局场次（非决赛，或中途把「决赛三局两胜」关掉）要按这一局的输赢定胜负，
                    // 不能拿累计比分去比 —— 1:0 之后关掉开关、对面赢下这一局时会判反。
                    winnerTeam = tbo <= 1 ? (win ? e.Current.A : e.Current.B)
                        : (TMatchLeftWins > TMatchRightWins ? e.Current.A : e.Current.B);
                TMatchStarted = false;
                TMatchSeries = false;
                if (winnerTeam >= 0) ReportTournamentResult(winnerTeam);
                yield break;
            }
            // 4.29.7：连战本身已经是多局制，不再掺进「三局两胜」的比分里，否则两套计分互相污染。
            bool netChain = netBattle && NetBattle.ChainOn;
            int need = SeriesTarget <= 1 ? 1 : (SeriesTarget / 2 + 1);
            if (netChain)
            {
                SeriesPending = false;
                _seriesDeadline = 0f;
            }
            else
            {
                if (win) LeftWins++; else RightWins++;
                bool decided = SeriesTarget <= 1 || LeftWins >= need || RightWins >= need;
                // 4.28.1：联机不靠这里的「三局两胜」续场（单场回候场、连战原地换人）。
                // 否则残留的 SeriesPending 会在 15 秒后把下一场强开起来，和联机流程打架。
                if (!netBattle && !decided)
                {
                    SeriesPending = true;
                    _seriesDeadline = Time.realtimeSinceStartup + 15f;
                }
                else if (!netBattle)
                {
                    SeriesPending = false;
                    SeriesOver = true;
                }
                else
                {
                    // 4.29.7：联机也要真的判出系列赛胜负 —— 到点由房主在聊天里报一声，比分跨局保留。
                    SeriesPending = false;
                    _seriesDeadline = 0f;
                    SeriesOver = decided;
                    if (decided && SeriesTarget > 1)
                    {
                        // 4.29.8：LeftWins 记的是「本机左侧」的胜场，客端的左侧就是自己，写「房主 : 客端」在客端是反的
            string line = "系列赛结束：" + SeriesLabel + "　比分 " + SeriesScore + "（我方 : 对面）";
                        ConfigStatus = "⁠" + line + "，回候场可以再开一轮";
                        Plugin.Log.LogInfo("[net] " + line);
                        if (NetSession.IsHost) NetChat.Send(line + "（回候场可以再开一轮）");
                    }
                    else if (!decided)
                    {
                        ConfigStatus = "⁠系列赛 " + SeriesScore + "，还差 "
                            + (need - Mathf.Max(LeftWins, RightWins)) + " 局，回候场接着打";
                    }
                }
            }
            // 锦标赛进行中，但这一场不是对阵表里的比赛（玩家自己在配置界面开的一场）：
            // 不能写进对阵表，但打完后要把赛事续上，否则赛事就停在这里了。
            if (TournamentActive && !SquadMatchActive && !TMatchStarted && !TPending)
            {
                TPending = true;
                TDeadline = Time.realtimeSinceStartup + 3f;
                Plugin.Log.LogInfo("[tour] 非赛事对局结束，3 秒后续上锦标赛");
            }
            yield break;
        }

        /// <summary>
        /// 4.28.1：联机连战，一场打完原地接着打下一场。
        /// 下一场两边上谁、各带多少残血都由房主算好（客端是收来的），这里只把配置换上、
        /// 重载战斗场景并自动开打，房间和名单都不动。
        /// </summary>
        private static IEnumerator NetChainNextRound()
        {
            int match = NetSession.MatchId, fight = NetSession.FightId;
            yield return new WaitForSecondsRealtime(2.5f);
            while (Enabled && NetSession.AwaitingResultAck && NetSession.MatchId == match && NetSession.FightId == fight)
                yield return null;
            if (NetSession.MatchId != match || NetSession.FightId != fight) yield break;
            if (!Enabled || !NetSession.InBattle || !NetBattle.ChainOn || !NetBattle.NextReady) yield break;
            var mine = ArenaData.BuildFromLine(NetBattle.NextOwnLine);
            var theirs = ArenaData.BuildFromLine(NetBattle.NextPeerLine);
            if (mine == null || theirs == null)
            {
                Plugin.Log.LogWarning("[net] 连战下一场的配置读不出来，先回候场");
                try { NetSession.EndBattleToLobby(); } catch { }
                _settled = false;
                _autoStart = false;
                _battlePrepared = false;
                ChangeBuild();
                yield break;
            }
            // 赢的那位带着残血；输的那位已经下场，新上来的按满血打
            mine.CarryHealth = NetBattle.NextOwnHp;
            mine.CarryStamina = NetBattle.NextOwnSt;
            theirs.CarryHealth = NetBattle.NextPeerHp;
            theirs.CarryStamina = NetBattle.NextPeerSt;
            LeftBuild = mine;
            RightBuild = theirs;
            RebuildChainQueues();
            NetBattle.BeginNextFight();
            ChainMode = true;
            ChainActive = false;      // 联机连战由 NetBattle 推进，不走单机那条结算分支
            NetResult = false;
            _settled = false;
            _settledAt = 0f;
            _autoStart = true;
            SkipConfigNext = true;
            _rematchPending = true;
            _battlePrepared = false;
            // 连战是自动接着打的，「发令枪」那种双方各自点一下才开始的流程会卡在这儿
            if (StartGun) SetStartGun(false);
            Plugin.Log.LogInfo("[net] 连战第 " + NetBattle.ChainRound + " 场：L=" + (mine.CharId ?? "?") + " hp=" + mine.CarryHealth
                + " R=" + (theirs.CharId ?? "?") + " hp=" + theirs.CarryHealth);
            ReloadCombat();
        }

        /// <summary>按两边的名单重建左右队列，卡片与候场里看到的就是下一场的顺序。</summary>
        private static void RebuildChainQueues()
        {
            try
            {
                ChainLeft.Clear();
                foreach (var line in NetBattle.MyQueue)
                {
                    var b = ArenaData.BuildFromLine(line);
                    if (b != null) ChainLeft.Add(b);
                }
                ChainRight.Clear();
                foreach (var line in NetBattle.PeerQueue)
                {
                    var b = ArenaData.BuildFromLine(line);
                    if (b != null) ChainRight.Add(b);
                }
                OnChainQueueChanged();
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] rebuild chain queues: " + e.Message); }
        }

        /// <summary>
        /// 4.26.4：联机一局打完，停几秒让双方看清结果，然后自动回到选人界面。
        /// 走的是界面「更换配置」同一条路（重载战斗场景），不碰 NetSession，
        /// 所以回来之后还在同一个房间，可以直接换人、改数值，再点「请求开战」。
        /// </summary>
        private static IEnumerator ReturnToLobbyAfterBattle()
        {
            yield return new WaitForSecondsRealtime(2.5f);
            if (!Enabled || Phase == ArenaPhase.Configuring) yield break;
            if (NetSession.State != NetState.Lobby) yield break;   // 已经关房 / 掉线：交给原流程
            Plugin.Log.LogInfo("[net] 自动回到选人界面（" + (NetSession.IsHost ? "房主" : "客端") + "）");
            _settled = false;
            _autoStart = false;
            _battlePrepared = false;
            ChangeBuild();
            try { NetSession.Status = "本局结束：换个人物、改改数值，再点「请求开战」"; } catch { }
        }

        public static string DefaultLeftId()
        {
            if (ArenaData.Characters.Count == 0) return null;
            return ArenaData.Characters[0].Key;
        }

        public static string DefaultRightId()
        {
            if (ArenaData.Characters.Count == 0) return null;
            string left = LeftBuild?.CharId ?? DefaultLeftId();
            var c = ArenaData.Characters.FirstOrDefault(x => x.Key != left && x.Key != ArenaData.PlayerKey);
            return c?.Key ?? ArenaData.Characters[0].Key;
        }

        private static void ArenaUI_ResetConfirm()
        {
            try { ArenaOverlay.ResetConfirm(); } catch { }
        }

        private static void ArenaUI_ResetUiState()
        {
            try { ArenaOverlay.ResetUiState(); } catch { }
        }

        public static string BaseDisplayName(string charId)
        {
            string n = NameOf(charId);
            if (string.IsNullOrEmpty(n)) return n;
            int p = n.IndexOf('（');
            if (p < 0) p = n.IndexOf('(');
            return p > 0 ? n.Substring(0, p) : n;
        }

        public static string NameOfBuild(FighterBuild b)
        {
            if (b == null) return "";
            if (!string.IsNullOrEmpty(b.DisplayName)) return b.DisplayName;
            return NameOf(b.CharId);
        }

        public static string NameOf(string charId)
        {
            var c = ArenaData.GetCharacter(charId);
            return c?.Name ?? charId ?? "?";
        }

        public static float HpPct(CombatActionController c)
        {
            if (c == null || c.Stat == null) return 0f;
            return Mathf.Clamp01(c.Stat.Data.CurrentHealth / Mathf.Max(1f, c.Stat.Data.MaxHealth));
        }

        /// <summary>4.23.79：气力百分比（0~100），条件试跑「读当前战斗」用。</summary>
        public static float MpPct(CombatActionController c)
        {
            if (c == null || c.Stat == null) return 0f;
            return c.Stat.MaxStamina != null && c.Stat.MaxStamina.FinalValue > 0
                ? c.Stat.CurrentStamina * 100f / c.Stat.MaxStamina.FinalValue : 0f;
        }

        /// <summary>4.23.79：给界面用的回合数（与 round&gt;=N 条件同一计数）。</summary>
        public static int RoundNowForUi()
        {
            return RoundNow();
        }

        /// <summary>4.23.79：自己这一回合是否挨过打（条件试跑「受伤」用）。</summary>
        public static bool LeftHurtThisRound
        {
            get { return _hurtRoundL; }
        }
    }
}
