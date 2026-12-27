using System;
using System.Collections.Generic;
using System.Linq;
using Mortal.Combat;
using Mortal.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace CricketArena
{
    public partial class ArenaOverlay : MonoBehaviour
    {
        public static ArenaOverlay Instance;
        private static bool _textHooked;
        private static bool _pickerFocused;
        private static string _pickerSortKey;
        private static bool _saveNameFocusRequest;
        private GameObject _blocker;
        private void Awake() { Instance = this; CreateBlocker(); }
        private void CreateBlocker()
        {
            try
            {
                var go = new GameObject("CricketArenaClickBlocker");
                var canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32760;
                go.AddComponent<GraphicRaycaster>();
                var imgGo = new GameObject("block");
                imgGo.transform.SetParent(go.transform, false);
                var img = imgGo.AddComponent<Image>();
                img.raycastTarget = true;
                img.color = new Color(0f, 0f, 0f, 0.001f);
                var rt = img.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                UnityEngine.Object.DontDestroyOnLoad(go);
                _blocker = go;
                go.SetActive(false);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[ui] blocker failed " + e.Message); }
        }
        private void OnEnable()
        {
            if (_textHooked) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null) { kb.onTextInput += OnTextInput; _textHooked = true; }
        }
        private void OnTextInput(char c)
        {
            if (!_pickerFocused || _pickerSide < 0) return;
            if (c == '\n' || c == '\r' || c == '\t') return;
            if (_pickerSearch == null) _pickerSearch = "";
            if (_pickerSearch.Length < 24) _pickerSearch += c;
        }
        private class SideView
        {
            public bool BookSkillsOnly;
            public int Tab;
            public string Search = "";
            public int Filter;
            public Vector2 Scroll;
        }

        private class Preview
        {
            public int Hp, Stamina, Strength, StaminaAttr, Dex, Talk, Fate, Def, Karma, Disp, Beh;
            public int Sword, Fist, Weapon, Internal, PoisonRes, ParaRes, Training, Mental;
            public int TalentCount;
            /// <summary>4.23.30：本项数值里属于装备的那一份（19 项，顺序同 ArenaData.EquipDeltaNames）。</summary>
            public int[] Equip;
            /// <summary>4.23.31：武学（秘笈）给的那一份（19 项，顺序同 ArenaData.EquipDeltaNames）。</summary>
            public int[] Book;
            /// <summary>4.23.37：天赋被动给的那一份（ExtCount 项，下标同 ArenaData.ExtPoison 那套）。</summary>
            public int[] Talent;
            /// <summary>4.23.35：原版面板那六项决斗数值（攻击 / 防御 / 绝招 / 爆发 / 暗器威力 / 暗器爆发）。</summary>
            public int Attack, Defence, Ultimate, Burst, WeaponDamage, WeaponBurst;
            /// <summary>4.23.36：战斗内的毒药 / 麻痹（基础值 + 数值加成，与状态栏同一口径）。</summary>
            public int Poison, Para;
        }

        private static SideView _leftView = new SideView();
        private static SideView _rightView = new SideView();
        private static int _pickerSide = -1;
        private static string _pickerSearch = "";
        private static Vector2 _pickerScroll;
        private static Preview _leftPreview;
        private static Preview _rightPreview;
        private static float _nextPreviewTime;
        private static bool _previewDirty = true;

        public static void MarkPreviewDirty() { _previewDirty = true; }

        /// <summary>
        /// IMGUI 的滚动视图在弹窗/重叠列表里经常收不到滚轮事件（事件被下层控件吃掉），
        /// 这里在 EndScrollView 之后兜底：只有当滚轮事件仍未被使用时才自己滚。
        /// </summary>
        private static void ScrollWheelFallback(Rect area, ref Vector2 scroll, float contentH)
        {
            var ev = Event.current;
            if (ev == null || ev.type != EventType.ScrollWheel) return;
            if (!GUI.enabled) return;         // 弹窗打开时背景被禁用，别跟着一起滚
            if (!area.Contains(ev.mousePosition)) return;
            float max = Mathf.Max(0f, contentH - area.height);
            if (max <= 0f) return;

            // 方向以新输入系统为准（本作使用 InputSystem.Package）；向上为正 → 滚动条要减小。
            float raw = ev.delta.y;
            var ms = UnityEngine.InputSystem.Mouse.current;
            if (ms != null)
            {
                float s = ms.scroll.ReadValue().y;
                if (Mathf.Abs(s) > 0.01f) raw = -s;
            }
            float dir = raw > 0f ? 1f : (raw < 0f ? -1f : 0f);
            if (dir == 0f) return;
            float step = Mathf.Max(28f, area.height * 0.12f);
            scroll.y = Mathf.Clamp(scroll.y + dir * step, 0f, max);
            ev.Use();
        }

        /// <summary>
        /// 使用锦标赛设置里已排好的阵容开赛；配置不完整时才退回随机 8 人。
        /// </summary>
        private static void StartTournamentFromSetup()
        {
            ArenaRuntime.StartConfiguredTournament();
            if (!ArenaRuntime.TournamentActive) return;
            _tournamentSetup = false;
            _musicPicker = false;
            _tourHistory = _tourReview = false;
            _tourHistoryScroll = Vector2.zero;
        }
        private static bool _blocked;
        private static int _confirmIndex = -1;
        private static float _confirmTime;
        private static float _nextDump;
        private static bool _uiPanel;
        private static bool _musicPicker;
        private static Vector2 _musicScroll;
        private static string _musicSchemeName = "";   // 4.23.70：随机曲目方案的输入框
        private static bool _scenePicker;
        private static Vector2 _sceneScroll;
        private static Vector2 _inspectScrollL;
        private static Vector2 _inspectScrollR;
        private static bool _statSide;
        private static bool _sceneThumbsRequested;
        private static bool _enterStarted;
        private static Vector2 _expandPos;
        private static bool _draggingExpand;
        private static Vector2 _expandLastMouse;
        private static bool _expandMoved;
        private static float _lastFeedAt;
        private static float _lastPromptClick;
        private static float _battleGuardUntil;
        private static bool _configMusicApplied;
        private static float _enterAt;
        private static float _catalogRefreshNext;
        private static float _catalogRefreshUntil;
        private static bool _detailOpen;
        private static string _detailTitle = "";
        private static string _detailText = "";
        private static Vector2 _detailScroll;
        private static bool _exitConfirm;
        private static bool _tournamentSetup;
        private static float _overlayClosedAt = -1f;   // 子弹层刚关闭的时刻：0.2s 内不响应背景按钮，避免同一次点击穿透
        private static bool _overlayWasOpen;           // 上一帧是否有弹层打开（用来检测「刚关闭」）
        private static float _cfgModalClosedAt = -1f;  // 4.26.2：配置界面的弹层刚关闭的时刻（0.2s 内背景控件不响应，防同一次点击穿透）
        private static bool _cfgModalWasOpen;          // 4.26.2：上一帧配置界面是否有弹层打开
        private static int _tourSlot = -1;

        private static readonly float[] Speeds = { 1f, 2f };

        private void Update()
        {
            // 战报用时：只累加真正在打的时间（暂停 / 查看 / 等枪都不算）
            ArenaRuntime.MatchClock(Time.unscaledDeltaTime);
            if (_wheelOpen) TickTournamentWheel();
            if (_lotOpen) TickLottery();
            // Fallback: if the arena pushed timeScale to 0 and we are no longer in the arena
            // (exception / external scene change), restore it. The flag is only set by us,
            // so the vanilla pause / cut-scenes are never touched.
            if (ArenaRuntime.TimeScaleOwned && !ArenaRuntime.Enabled && Time.timeScale <= 0.0001f)
                ArenaRuntime.SetTimeScale(1f);
            Plugin.TryLomCompat();
            var scene = SceneManager.GetActiveScene();
            // HaRyeongSeoEnhanced 等 MOD 可能在本 MOD 首次打开配置页后才完成资源登记。
            // 启动后的短窗口内增量补扫，不重建当前配置，也不会在每帧扫描 Resources。
            if (ArenaData.Ready && _catalogRefreshUntil <= 0f)
                _catalogRefreshUntil = Time.realtimeSinceStartup + 30f;
            if (ArenaData.Ready && Time.realtimeSinceStartup < _catalogRefreshUntil
                && Time.realtimeSinceStartup >= _catalogRefreshNext)
            {
                _catalogRefreshNext = Time.realtimeSinceStartup + 2f;
                try { if (ArenaData.RefreshExternalCatalogs(CombatManager.Instance)) _listCache.Clear(); }
                catch (Exception ex) { Plugin.Log.LogWarning("[arena] 外部目录刷新失败：" + ex.Message); }
            }
            var kb = Keyboard.current;
            if (_saveNameFor != null && kb != null)
            {
                // 4.23.48：退格交给 GUI.TextField 自己处理；这里再删一次会「删一个字掉两个字」，
                // 输入法里删拼音字母时也会把已上屏的字一起删掉。回车只在没有输入法候选时才算保存。
                if (kb.enterKey.wasPressedThisFrame && UnityEngine.Input.compositionString.Length == 0)
                {
                    string nmSave = (_saveNameText ?? "").Trim();
                    // 4.23.64：同名会覆盖，先记下来再明确告诉玩家，别静默丢旧配置。
                    bool dupSave = nmSave.Length > 0 && ArenaData.SavedBuilds.Exists(x => x != null && x.Name == nmSave);
                    bool ok = ArenaData.SaveCustomBuild(_saveNameFor, _saveNameText);
                    ArenaRuntime.ConfigStatus = ok
                        ? (dupSave ? "⁠已覆盖同名配置「" + nmSave + "」" : "⁠已保存人物设置")
                        : "⁠保存失败：名称为空或已达 100 个自定义配置";
                    _saveNameFor = null;
                    UnityEngine.Input.imeCompositionMode = UnityEngine.IMECompositionMode.Off;
                }
                if (kb.escapeKey.wasPressedThisFrame) _saveNameFor = null;
            }
            if (_queueTarget >= 0 && kb != null && kb.escapeKey.wasPressedThisFrame) _queueTarget = -1;
            if (_detailOpen && kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                _detailOpen = false;
                _detailScroll = Vector2.zero;
            }
            // 4.23.64：配置界面的弹层也吃 Esc（原来只能一层层点「关闭」）。
            if (!_tournamentSetup && kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (_condBuild != null) _condBuild = null;
                else if (_checkOpen) _checkOpen = false;
                else if (_scenePicker) _scenePicker = false;
                else if (_musicPicker) _musicPicker = false;
                else if (_pickerSide >= 0) _pickerSide = -1;
                else if (_squadTeam >= 0) _squadTeam = -1;
            }
            if (ArenaRuntime.Phase != ArenaPhase.Configuring) { _queueTarget = -1; _matchupWindow = false; }
            if (NetSession.Live) _matchupWindow = false;   // 方案会同时改两边，联机时候场直接收起
            if (NetSession.Live && _presetWindow && _presetTab == 1) _presetWindow = false;   // 联机时存档位按钮已锁，窗口也收起
            if (NetSession.Live && _queueTarget == 1) _queueTarget = -1;   // 4.28.1：对面那侧的连战名单归对面自己排，编辑器不在这儿开
            if (_tournamentSetup && kb != null)
            {
                // 数字键 1/2/3 曾经用来切规模（4/8/16），容易误触，已取消；规模请在面板上点按钮。
                // 4.23.94：设置在打字（队名 / 搜索 / 方案名）时，r 和回车必须让路 ——
                // 以前打拼音带 r 就重建阵容，按回车直接开赛。
                bool setupShortcut = !TextInputFocused() && !_wheelOpen && _pickerSide < 0 && _squadTeam < 0
                    && _queueTarget < 0 && _condBuild == null && !_playPanel && !_lotOpen && !_honorPanel
                    && !_musicPicker && _saveNameFor == null;
                if (setupShortcut && kb.rKey.wasPressedThisFrame) ArenaRuntime.PrepareTournamentSetup(ArenaRuntime.TournamentSize);
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    // 4.23.64：按弹层从外到里退；关窗口时把子面板一起清干净，
                    // 否则下次打开锦标赛设置，荣誉室 / 玩法面板会自己冒出来。
                    if (_condBuild != null) _condBuild = null;
                    else if (_musicPicker) _musicPicker = false;
                    else if (_honorPanel) CloseHonorPanel();
                    else if (_playPanel) ClosePlayPanel();
                    else if (_lotOpen) CloseLottery();
                    else if (_wheelOpen) CloseTournamentWheel();
                    else
                    {
                        _tournamentSetup = false;
                        _tourSlot = -1;
                        _squadTeam = -1;
                        _pickerSide = -1;
                        _queueTarget = -1;
                        _scenePicker = false;
                        _musicPicker = false;
                        CloseTournamentWheel();
                        CloseLottery();
                        CloseHonorPanel();
                        ClosePlayPanel();
                    }
                }
                if (setupShortcut && !kb.escapeKey.wasPressedThisFrame && kb.enterKey.wasPressedThisFrame) StartTournamentFromSetup();
            }
            if (ArenaRuntime.Phase == ArenaPhase.Configuring && Plugin.DebugMode)
            {
                string startFlag = System.IO.Path.Combine(Plugin.DataDir, "start.flag");
                if (System.IO.File.Exists(startFlag))
                {
                    try { System.IO.File.Delete(startFlag); } catch { }
                    if (ArenaRuntime.ChainMode && ArenaRuntime.ChainLeft.Count > 0 && ArenaRuntime.ChainRight.Count > 0)
                        ArenaRuntime.BeginChain();
                    ArenaRuntime.RequestStart();
                }
                string leaveFlag = System.IO.Path.Combine(Plugin.DataDir, "leave.flag");
                if (System.IO.File.Exists(leaveFlag))
                {
                    try { System.IO.File.Delete(leaveFlag); } catch { }
                    ArenaRuntime.RequestLeave();
                }
            }
            if (Plugin.DebugMode)
            {
                string tabFile = System.IO.Path.Combine(Plugin.DataDir, "tab.txt");
                if (System.IO.File.Exists(tabFile))
                {
                    try { int t = int.Parse(System.IO.File.ReadAllText(tabFile).Trim()); _leftView.Tab = t; _rightView.Tab = t; } catch { }
                    try { System.IO.File.Delete(tabFile); } catch { }
                }
                string sceneOpen = System.IO.Path.Combine(Plugin.DataDir, "sceneopen.flag");
                if (System.IO.File.Exists(sceneOpen))
                {
                    try { System.IO.File.Delete(sceneOpen); } catch { }
                    _scenePicker = true; _musicPicker = false; _pickerSide = -1; _sceneScroll = Vector2.zero; _sceneThumbsRequested = false;
                }
                string musicOpen = System.IO.Path.Combine(Plugin.DataDir, "musicopen.flag");
                if (System.IO.File.Exists(musicOpen))
                {
                    try { System.IO.File.Delete(musicOpen); } catch { }
                    _musicPicker = true; _scenePicker = false; _pickerSide = -1; _musicScroll = Vector2.zero;
                }
            }
            if (!_textHooked && UnityEngine.InputSystem.Keyboard.current != null)
            {
                UnityEngine.InputSystem.Keyboard.current.onTextInput += OnTextInput;
                _textHooked = true;
            }
            if (_pickerFocused && UnityEngine.InputSystem.Keyboard.current != null)
            {
                var kb2 = UnityEngine.InputSystem.Keyboard.current;
                if (kb2.backspaceKey.wasPressedThisFrame && !string.IsNullOrEmpty(_pickerSearch))
                    _pickerSearch = _pickerSearch.Substring(0, _pickerSearch.Length - 1);
                if (kb2.escapeKey.wasPressedThisFrame) _pickerFocused = false;
            }
            if (Plugin.DebugMode)
            {
                string tf = System.IO.Path.Combine(Plugin.DataDir, "tournament.flag");
                if (System.IO.File.Exists(tf)) { try { System.IO.File.Delete(tf); } catch { } ArenaRuntime.StartTournament(); }
                string bf = System.IO.Path.Combine(Plugin.DataDir, "bo3.flag");
                if (System.IO.File.Exists(bf)) { try { System.IO.File.Delete(bf); } catch { } ArenaRuntime.SeriesTarget = 3; }
            }
            if (Plugin.DebugMode && ArenaRuntime.Fighting)
            {
                string inspectFlag = System.IO.Path.Combine(Plugin.DataDir, "inspect.flag");
                if (System.IO.File.Exists(inspectFlag))
                {
                    try { System.IO.File.Delete(inspectFlag); } catch { }
                    ArenaRuntime.SetInspect(true);
                }
            }
            if (ArenaRuntime.Enabled && ArenaRuntime.Phase == ArenaPhase.Configuring)
            {
                if (!ArenaData.Ready)
                {
                    var mgr = CombatManager.Instance;
                    if (mgr != null && mgr.PlayerAction != null)
                    {
                        try { ArenaData.Build(mgr); }
                        catch (Exception ex) { Plugin.Log.LogError("[arena] early catalog failed: " + ex); }
                    }
                }
                if (ArenaData.Ready)
                {
                    ArenaRuntime.ApplyDefaults();
                    if (ArenaRuntime.LeftBuild == null) ArenaRuntime.LeftBuild = ArenaData.NewBuild(ArenaRuntime.DefaultLeftId());
                    if (ArenaRuntime.RightBuild == null) ArenaRuntime.RightBuild = ArenaData.NewBuild(ArenaRuntime.DefaultRightId());
                    if (!ArenaRuntime.StartRequested && !ArenaRuntime.AutoStart) ArenaRuntime.SetTimeScale(0f);
                    if (_leftPreview == null || _rightPreview == null) MarkDirty();
                }
            }
            if (ArenaRuntime.Enabled)
            {
                ArenaRuntime.ContinueSeriesIfDue();
                ArenaRuntime.ContinueTournamentIfDue(_matchReportOpen || _tourHistory);
                ArenaRuntime.TickTournamentWatchdog();
            }
            if (!ArenaRuntime.StartRequested && !ArenaRuntime.AutoStart) _enterStarted = false;
            if (ArenaRuntime.Phase == ArenaPhase.Configuring && !_configMusicApplied)
            {
                _configMusicApplied = true;
                ArenaRuntime.PlaySelectedMusic();
            }
            if (ArenaRuntime.Fighting) _configMusicApplied = false;
            if (!ArenaRuntime.Enabled) _configMusicApplied = false;
            if (ArenaRuntime.Fighting && _battleGuardUntil <= 0f)
                _battleGuardUntil = Time.realtimeSinceStartup + 0.6f;
            if (!ArenaRuntime.Fighting && ArenaRuntime.Phase != ArenaPhase.Preparing)
                _battleGuardUntil = 0f;
            if (ArenaRuntime.Fighting && ArenaRuntime.LastActionAt <= 0f)
                ArenaRuntime.LastActionAt = Time.realtimeSinceStartup;
            if (ArenaRuntime.Fighting && !ArenaRuntime.ManualMode && ArenaRuntime.TempoRunning && ArenaRuntime.TempoGateOpen
                && Time.realtimeSinceStartup - _lastPromptClick > 0.4f)
            {
                _lastPromptClick = Time.realtimeSinceStartup;
                AutoClickPrompt();
            }
            if (ArenaRuntime.Fighting && !ArenaRuntime.ManualMode && ArenaRuntime.TempoRunning && ArenaRuntime.TempoGateOpen
                && Time.realtimeSinceStartup - _lastFeedAt > 1.2f)
            {
                bool waiting = false;
                // 4.23.26：用「进入次数 − 退出次数」判断是否真的在等输入。协程被 StopCoroutine /
                // 卸载场景杀掉时 finally 不会执行，按 Active 列表判断会失真（还会跨场残留）。
                try { waiting = CoroLog.WaitingNextInput; } catch { }
                if (waiting)
                {
                    bool dlgUp = false;
                    try
                    {
                        var mm = CombatManager.Instance;
                        if (mm != null)
                            foreach (var ctl in new[] { mm.PlayerAction, mm.EnemyAction })
                            {
                                var d = ArenaData.AccessTools_Field(typeof(CombatActionController), "_dialog")?.GetValue(ctl) as CombatDialogUI;
                                if (d != null)
                                {
                                    var cg = d.GetComponent<CanvasGroup>();
                                    if (cg != null && cg.alpha > 0.1f) { dlgUp = true; break; }
                                }
                            }
                    }
                    catch { }
                    if (!dlgUp)
                    {
                        _lastFeedAt = Time.realtimeSinceStartup;
                        try
                        {
                            var f = ArenaData.AccessTools_Field(typeof(CombatManager), "_triggerNextInput");
                            if (f != null) { f.SetValue(CombatManager.Instance, true); ArenaRuntime.FeedCount++; ArenaRuntime.DiagTrace("silent wait fed"); }
                        }
                        catch { }
                    }
                }
            }
            if (ArenaRuntime.Fighting)
            {
                ArenaRuntime.CaptureHp();
                ArenaRuntime.TryAuto();
            }
            // 联机：每帧收发包、量延迟。放在战斗之外也要跑，配置界面里才能握手
            NetGlue.Tick();
            if (_blocker != null)
            {
                bool block = ArenaRuntime.Enabled && (ArenaRuntime.Phase != ArenaPhase.Fighting
                    || ArenaRuntime.Paused || ArenaRuntime.InspectOpen
                    || _scenePicker || _musicPicker || _pickerSide >= 0 || ArenaRuntime.GunWaiting || _netPanel) && !_tournamentSetup;
                _blocker.SetActive(block);
            }
            if (ArenaRuntime.Enabled
                && (ArenaRuntime.Phase == ArenaPhase.Configuring || ArenaRuntime.Phase == ArenaPhase.Preparing)
                && ArenaRuntime.LeaveRequested)
                ArenaRuntime.LeaveArena();
            if (kb != null && UiTheme.KeyPressed(UiTheme.KeyPause))
            {
                // 弹出窗口优先吃掉 Esc：先关窗口，不要让一按 Esc 直接从暂停回到战斗
                if (_matchReportOpen) CloseMatchReport();   // 4.23.64：战报优先，别同时再切暂停
                else if (_netPanel) CloseNetPanel();
                else if (_presetWindow) _presetWindow = false;
                else if (_liveWindow) _liveWindow = false;
                else if (ArenaRuntime.Fighting)
                {
                    if (ArenaRuntime.InspectOpen) ArenaRuntime.SetInspect(false);
                    else ArenaRuntime.SetPaused(!ArenaRuntime.Paused);
                }
            }
            if (_matchReportOpen && ArenaRuntime.Phase != ArenaPhase.Finished) CloseMatchReport();
            // 战斗已经恢复（例如外部代码 SetPaused(false)）时窗口也跟着关，别留在屏幕上
            if (_liveWindow && !ArenaRuntime.Paused) _liveWindow = false;
            if ((ArenaRuntime.Paused || ArenaRuntime.InspectOpen) && Time.timeScale != 0f) ArenaRuntime.SetTimeScale(0f);
            if (ArenaRuntime.GunWaiting && !ArenaRuntime.Paused && !ArenaRuntime.InspectOpen && Time.timeScale != 0f) ArenaRuntime.SetTimeScale(0f);
            if (Plugin.DebugMode && ArenaRuntime.Fighting && Time.realtimeSinceStartup > _nextDump)
            {
                _nextDump = Time.realtimeSinceStartup + 4f;
                ArenaRuntime.DumpCurrent();
            }
            if (scene.name == "Title" && ArenaRuntime.Phase == ArenaPhase.None)
            {
                if (kb != null && UiTheme.KeyPressed(UiTheme.KeyEnterArena)) ArenaRuntime.EnterArena();

                // automation hook used while developing the mod
                string flag = System.IO.Path.Combine(Plugin.DataDir, "autoentry.flag");
                if (Plugin.DebugMode && System.IO.File.Exists(flag))
                {
                    try { System.IO.File.Delete(flag); } catch { }
                    ArenaRuntime.EnterArena();
                }
            }
        }

        public static void ResetInspectScroll()
        {
            _inspectScrollL = Vector2.zero;
            _inspectScrollR = Vector2.zero;
        }

        public static void ResetConfirm()
        {
            _confirmIndex = -1;
            _exitConfirm = false;
        }

        private void OnGUI()
        {
            // GUI.depth / matrix / color / enabled 都是静态全局状态：
            // 不还原本帧会影响同一帧里其他 MOD（或游戏自己）的 IMGUI。
            int prevDepth = GUI.depth;
            Matrix4x4 prevMatrix = GUI.matrix;
            Color prevColor = GUI.color;
            bool prevEnabled = GUI.enabled;
            bool prevLangActive = UiLang.Active;
            try
            {
                // 只在画本 MOD 自己的界面期间打开：GUI 补丁（UiLang.Patch.cs）据此转换文字，
                // 不影响同帧其它 MOD 或游戏自己的 IMGUI。
                UiLang.Active = true;
                // 只在竞技场内改输入法状态，避免把别的 MOD 的输入框锁成英文
                if (ArenaRuntime.Enabled)
                    UnityEngine.Input.imeCompositionMode = (ArenaRuntime.Phase == ArenaPhase.Configuring || _pickerSide >= 0)
                        ? UnityEngine.IMECompositionMode.On : UnityEngine.IMECompositionMode.Off;
                GUI.enabled = true;
                GUI.depth = -2000;
                UiTheme.Ensure();
                float s = UiTheme.Scale;
                GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
                float vw = Screen.width / s;
                float vh = Screen.height / s;

                GUI.color = Color.white;

                var scene = SceneManager.GetActiveScene();
                if (!ArenaRuntime.Enabled)
                {
                    SetBlocked(false);
                    if (scene.name == "Title") DrawTitleEntry(vw, vh);
                    return;
                }
                if (_detailOpen)
                {
                    SetBlocked(true);
                    DrawDetailModal(vw, vh);
                    return;
                }

                // 遮罩：准备阶段必须等一切就绪（数值、血条、立绘、场景、音乐都设好）才露出战斗场景。
                // 之前只按固定 1.5 秒解除，准备工作稍慢就会提前露出半成品画面。
                if (ArenaRuntime.SceneVeil)
                {
                    // 由准备流程自己在「数值/血条/立绘/场景/音乐都设好」之后解除；
                    // 这里只做兜底，避免异常时一直黑屏。
                    bool timeout = ArenaRuntime.VeilUntil > 0f
                        && Time.realtimeSinceStartup > ArenaRuntime.VeilUntil;
                    if (timeout)
                    {
                        ArenaRuntime.SceneVeil = false;
                        ArenaRuntime.VeilUntil = 0f;
                        Plugin.Log.LogWarning("[arena] 场景遮罩兜底解除（准备流程可能没走到收尾，phase="
                            + ArenaRuntime.Phase + "）");
                    }
                }

                if (ArenaRuntime.SceneVeil)
                {
                    UiTheme.Fill(new Rect(0f, 0f, vw, vh), Color.black);
                    // 4.29.1：正在准备第几局也写在黑屏上，别让人以为卡死了
                    string serHint = ArenaRuntime.SeriesHint();
                    if (!string.IsNullOrEmpty(serHint))
                        GUI.Label(new Rect(0f, vh * 0.5f + 24f, vw, 30f), "\u2060" + serHint, UiTheme.Center);
                    GUI.Label(new Rect(0f, vh * 0.5f - 18f, vw, 36f), "\u2060战斗准备中…", UiTheme.Center);
                    return;
                }

                switch (ArenaRuntime.Phase)
                {
                    case ArenaPhase.Configuring:
                        SetBlocked(true);
                        DrawConfig(vw, vh);
                        NetChat.DrawChat(vw, vh);   // 4.28.3：候场简易聊天（连上才出现，可拖动 / 可收起）
                        break;
                    case ArenaPhase.Preparing:
                        SetBlocked(false);
                        break;
                    case ArenaPhase.Finished:
                        SetBlocked(true);
                        if (ArenaRuntime.RewardPending && !ArenaRuntime.NetResult) DrawRewardPopup(vw, vh);
                        else if (_matchReportOpen)
                        {
                            // 战报窗口压在上面：这帧结算界面不可点，避免透点
                            bool repPrev = GUI.enabled;
                            GUI.enabled = false;
                            DrawResult(vw, vh);
                            GUI.enabled = repPrev;
                            DrawMatchReport(vw, vh);
                        }
                        else
                        {
                            DrawResult(vw, vh);
                        }
                        break;
                    case ArenaPhase.Fighting:
                        if (ArenaRuntime.GunWaiting && !ArenaRuntime.Paused && !ArenaRuntime.InspectOpen)
                        {
                            DrawStartGun(vw, vh);
                            break;
                        }
                        if (ArenaRuntime.InspectOpen)
                        {
                            SetBlocked(true);
                            DrawInspect(vw, vh);
                        }
                        else if (ArenaRuntime.Paused)
                        {
                            SetBlocked(true);
                            if (_liveWindow) DrawLiveWindow(vw, vh);
                            else DrawPause(vw, vh);
                        }
                        else
                        {
                            SetBlocked(false);
                            // 4.27.1：联机对局里不显示控制条（暂停 / 改速度 / 换人 / 重打都会和对面不同步）
                            if (!NetSession.InBattle) DrawBattleBar(vw, vh);
                            DrawActiveMoves(vw, vh);
                            NetPickUI.DrawNetPickBar(vw, vh);   // 4.26.5：联机手操的招式条（也可点游戏原版按钮）
                        }
                        break;
                    default:
                        SetBlocked(false);
                        break;
                }
                NetChat.DrawToast(vw, vh);   // 4.29.4：画面顶上的联机提示（战斗中收到的话、掉线、重连）
                if (_detailOpen) DrawDetailModal(vw, vh);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[ui] " + e);
            }
            finally
            {
                GUI.depth = prevDepth;
                GUI.matrix = prevMatrix;
                GUI.color = prevColor;
                GUI.enabled = prevEnabled;
                UiLang.Active = prevLangActive;
            }
        }

        private static void SetBlocked(bool block)
        {
            // Never disable the game's EventSystem: doing so breaks mouse input for
            // the speed buttons, manual commands and every other uGUI control.
            _blocked = block;
            // 只有竞技场里才需要把 EventSystem 拉回来，原版场景不要去改它的开关状态
            if (!ArenaRuntime.Enabled) return;
            var es = EventSystem.current;
            if (es != null && !es.enabled) es.enabled = true;
        }

        private static void DrawTitleEntry(float vw, float vh)
        {
            // 标题界面沿用原版纵向菜单的书法式无框按钮，位置固定在「归隐山林」上方。
            // 入口仍保留 P 快捷键，分辨率变化时只按标题菜单比例移动，不再漂到右下角。
            var style = UiTheme.Derived(UiTheme.Title, 25, TextAnchor.MiddleCenter, "titleentry-calligraphy");
            style.fontStyle = FontStyle.Normal;
            style.wordWrap = false;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            style.normal.background = null;
            style.hover.background = null;
            style.active.background = null;
            style.normal.textColor = UiTheme.Ink;
            style.hover.textColor = UiTheme.Gold;
            style.active.textColor = UiTheme.Red;
            // 标题界面的原版选项通常是 Unity UI.Text。能找到时直接复用它的字体和字号，
            // 这样会跟随游戏当前语言和书法字体，而不是另造一套字形。
            try
            {
                foreach (var text in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Text>())
                {
                    if (text == null || !text.gameObject.activeInHierarchy || !text.gameObject.scene.IsValid()
                        || string.IsNullOrEmpty(text.text) || !text.text.Contains("归隐山林")) continue;
                    if (text.font != null) style.font = text.font;
                    if (text.fontSize > 0) style.fontSize = Mathf.Clamp(text.fontSize, 18, 48);
                    style.fontStyle = text.fontStyle;
                    style.normal.textColor = text.color;
                    style.hover.textColor = UiTheme.Gold;
                    break;
                }
            }
            catch { }
            float menuX;
            float menuY;
            if (!TryGetTitleRetreatAnchor(vw, vh, out menuX, out menuY))
            {
                // 原版不同分辨率下菜单仍在画面偏右的纵向列，不能再使用左侧旧坐标。
                menuX = vw * 0.67f;
                menuY = vh * 0.715f;
            }
            var r = new Rect(menuX - 190f, menuY - 26f, 380f, 54f);
            if (GUI.Button(r, "\u2060电子斗蛐蛐", style))
            {
                ArenaRuntime.EnterArena();
            }
            var hint = UiTheme.Derived(UiTheme.Small, 12, TextAnchor.MiddleCenter, "titleentry-hint");
            hint.normal.textColor = UiTheme.InkSoft;
            GUI.Label(new Rect(r.x, r.yMax + 2f, r.width, 18f), "\u2060快捷键 P", hint);
        }

        /// <summary>读取原版「归隐山林」文字或按钮的位置。坐标转换到本 MOD 的缩放后 IMGUI 空间。</summary>
        private static bool TryGetTitleRetreatAnchor(float vw, float vh, out float x, out float y)
        {
            x = y = 0f;
            try
            {
                float scale = Screen.width > 0 ? Screen.width / vw : 1f;
                foreach (var text in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Text>())
                {
                    if (text == null || string.IsNullOrEmpty(text.text) || !text.text.Contains("归隐山林")) continue;
                    var rt = text.rectTransform;
                    if (rt == null) continue;
                    var p = RectTransformUtility.WorldToScreenPoint(null, rt.position);
                    x = p.x / scale;
                    y = (Screen.height - p.y) / scale;
                    return true;
                }
                foreach (var button in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Button>())
                {
                    if (button == null || !button.gameObject.activeInHierarchy || !button.gameObject.scene.IsValid()
                        || button.transform == null) continue;
                    foreach (var child in button.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                    {
                        if (child == null || string.IsNullOrEmpty(child.text) || !child.text.Contains("归隐山林")) continue;
                        var rt = button.GetComponent<RectTransform>();
                        if (rt == null) continue;
                        var p = RectTransformUtility.WorldToScreenPoint(null, rt.position);
                        x = p.x / scale;
                        y = (Screen.height - p.y) / scale;
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static void OpenDetail(string title, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _detailTitle = title ?? "详细信息";
            _detailText = text;
            _detailScroll = Vector2.zero;
            _detailOpen = true;
        }

        /// <summary>让被截断的行可以点击查看全文。信息较短时不增加按钮，避免界面变拥挤。</summary>
        private static void DetailHotspot(Rect area, string title, string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length < 28) return;
            var more = new Rect(area.xMax - 78f, area.yMax - 19f, 74f, 18f);
            GUI.Label(more, "点击展开", UiTheme.Chip);
            if (Event.current != null && Event.current.type == EventType.MouseUp && area.Contains(Event.current.mousePosition))
            {
                OpenDetail(title, text);
                Event.current.Use();
            }
        }

        private static void DrawDetailModal(float vw, float vh)
        {
            bool old = GUI.enabled;
            GUI.enabled = true;
            var shade = new Rect(0f, 0f, vw, vh);
            UiTheme.Fill(shade, new Color(0f, 0f, 0f, 0.48f));
            float w = Mathf.Min(920f, vw - 80f);
            float h = Mathf.Min(620f, vh - 80f);
            var box = new Rect((vw - w) * 0.5f, (vh - h) * 0.5f, w, h);
            GUI.Box(box, "", UiTheme.Window);
            GUI.Label(new Rect(box.x + 24f, box.y + 18f, box.width - 150f, 32f), _detailTitle, UiTheme.Title);
            if (UiTheme.Btn(new Rect(box.xMax - 108f, box.y + 18f, 84f, 30f), "关闭", UiTheme.Button))
            {
                _detailOpen = false;
                _detailScroll = Vector2.zero;
            }
            var area = new Rect(box.x + 22f, box.y + 62f, box.width - 44f, box.height - 82f);
            float charsPerLine = Mathf.Max(12f, (area.width - 34f) / 15f);
            float lineCount = Mathf.Ceil((_detailText ?? "").Length / charsPerLine) + 2f;
            var content = new Rect(0f, 0f, area.width - 18f, Mathf.Max(area.height, lineCount * 23f + 20f));
            _detailScroll = GUI.BeginScrollView(area, _detailScroll, content);
            GUI.Label(new Rect(8f, 8f, content.width - 16f, content.height - 16f), _detailText ?? "", UiTheme.Wrap);
            GUI.EndScrollView();
            GUI.enabled = old;
        }

        // ------------------------------------------------------------------
        //  Configuration window
        // ------------------------------------------------------------------
        private static void AutoClickPrompt()
        {
            try
            {
                if (ArenaRuntime.ActionPanelVisible()) return;
                bool dlgVisible = false;
                var mm = CombatManager.Instance;
                if (mm != null)
                {
                    foreach (var ctl in new[] { mm.PlayerAction, mm.EnemyAction })
                    {
                        var d = ArenaData.AccessTools_Field(typeof(CombatActionController), "_dialog")?.GetValue(ctl) as CombatDialogUI;
                        if (d != null)
                        {
                            var cg = d.GetComponent<CanvasGroup>();
                            if (cg != null && cg.alpha > 0.1f) { dlgVisible = true; break; }
                        }
                    }
                }
                if (!dlgVisible) return;
                foreach (var b in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Button>())
                {
                    if (b == null || !b.gameObject.activeInHierarchy || !b.interactable) continue;
                    string txt = "";
                    foreach (var c in b.GetComponentsInChildren<Component>())
                    {
                        if (c == null) continue;
                        var pi = c.GetType().GetProperty("text");
                        if (pi != null) { txt = pi.GetValue(c) as string; if (!string.IsNullOrEmpty(txt)) break; }
                    }
                    if (string.IsNullOrEmpty(txt)) continue;
                    if (txt.Contains("追击") || txt.Contains("追擊") || txt.Contains("追击!"))
                    {
                        b.onClick.Invoke();
                        break;
                    }
                }
                if (false && ArenaRuntime.Fighting && Time.realtimeSinceStartup - ArenaRuntime.LastActionAt > 2f)
                {
                    var es = UnityEngine.EventSystems.EventSystem.current;
                    if (es != null)
                    {
                        var ped = new UnityEngine.EventSystems.PointerEventData(es)
                        {
                            position = new Vector2(Screen.width / 2f, Screen.height / 2f)
                        };
                        var results = new List<UnityEngine.EventSystems.RaycastResult>();
                        es.RaycastAll(ped, results);
                        foreach (var r in results)
                        {
                            UnityEngine.EventSystems.ExecuteEvents.Execute(r.gameObject, ped,
                                UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                        }
                        ArenaRuntime.CenterClickCount++;
                        ArenaRuntime.DiagTrace("center click results=" + results.Count);
                    }
                    var m = CombatManager.Instance;
                    if (m != null)
                    {
                        try { m.PlayerAction.HideDialog(); } catch { }
                        try { m.EnemyAction.HideDialog(); } catch { }
                        ArenaRuntime.ForceHideCount++;
                        ArenaRuntime.DiagTrace("forced hide dialogs");
                    }
                }
            }
            catch { }
        }

        private static void DrawConfig(float vw, float vh)
        {
            // 4.23.80：进配置界面时跑一次配置体检，有问题先提示（只提示，不挡操作）
            if (!_auditDone)
            {
                _auditDone = true;
                try
                {
                    var probs = ArenaRuntime.AuditConditions();
                    if (probs.Count > 0)
                    {
                        ArenaRuntime.ConfigStatus = "\u2060配置体检：发现 " + probs.Count + " 处可疑条件，点「规则 → 配置体检」看详情";
                        Plugin.Log.LogWarning("[cond] audit found " + probs.Count + " problem(s)");
                    }
                }
                catch { }
            }
            if (_matchupWindow)
            {
                GUI.enabled = true;
                DrawMatchupWindow(vw, vh);
                return;
            }
            if (_queueTarget >= 0)
            {
                GUI.enabled = true;
                DrawQueueEditor(vw, vh);
                return;
            }
            if (_condBuild != null)
            {
                GUI.enabled = true;
                DrawCondEditor(vw, vh);
                return;
            }
            if (_checkOpen)
            {
                GUI.enabled = true;
                DrawConditionCheck(vw, vh);
                return;
            }
            if (_tournamentSetup)
            {
                GUI.enabled = true;
                DrawTournamentSetup(vw, vh);
                GUI.enabled = true;
                if (_wheelOpen) DrawTournamentWheel(vw, vh);
                if (_lotOpen) DrawLotteryWindow(vw, vh);
                if (_honorPanel) DrawHonorPanel(vw, vh);
                if (_playPanel) DrawPlayPanel(vw, vh);
                return;
            }
            if (_saveNameFor != null)
            {
                GUI.enabled = true;
                DrawSaveNameDialog(vw, vh);
                return;
            }
            if (_netPanel)
            {
                GUI.enabled = true;
                DrawNetPanel(vw, vh);
                return;
            }
            // 规则面板也是模态面板：打开时禁用下面的选人界面，避免点击穿透误触
            bool modalOpen = _radarOpen || _pickerSide >= 0 || _musicPicker || _scenePicker || _tournamentSetup || _uiPanel
                || _rulesPanel || _statsPanel || _presetWindow || _customWindow || _netPanel;   // 4.23.94：预设窗也是模态，开着时背景不该能点/拖
            // 4.26.2：弹层刚关掉的 0.2s 内继续禁用背景控件，并吞掉这一次鼠标抬起 ——
            // 选人窗口是在「同一次鼠标抬起」时关闭的，抬起事件很容易落到同位置的底栏按钮上
            // （开战 / 场景 / 音乐 / 规则…），表现就是「关掉选人界面时顺手触发了别的按钮」。
            if (!modalOpen && _cfgModalWasOpen) _cfgModalClosedAt = Time.unscaledTime;
            if (modalOpen) _cfgModalClosedAt = -1f;
            _cfgModalWasOpen = modalOpen;
            bool modalSwallow = _cfgModalClosedAt >= 0f && Time.unscaledTime - _cfgModalClosedAt < 0.2f;
            if (modalSwallow && Event.current != null && Event.current.type == EventType.MouseUp) Event.current.Use();
            bool prevEnabled = GUI.enabled;
            GUI.enabled = !modalOpen && !modalSwallow && !NetChat.CapturesMouse(vw, vh);   // 4.28.4：鼠标压在聊天窗上时，别让背后的按钮也吃到这一下
            float w = Mathf.Min(1740f, vw - 24f);
            float h = Mathf.Min(980f, vh - 24f);
            var win = UiTheme.Place(vw, vh, w, h, "config");
            if (!modalOpen) UiTheme.HandleDrag(UiTheme.TitleBar(win), "config");

            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0.07f, 0.07f, 0.08f, 1f));
            if (!ArenaData.Ready)
            {
                GUI.Label(new Rect(0f, vh / 2f - 60f, vw, 60f), "\u2060正在载入角色与对战背景…",
                    UiTheme.Derived(UiTheme.Title, 30, TextAnchor.MiddleCenter, "u1", false));
                GUI.Label(new Rect(0f, vh / 2f, vw, 30f), "\u2060首次进入需要几秒钟，请稍候",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u2", false));
                return;
            }
            if (ArenaRuntime.StartRequested || ArenaRuntime.AutoStart || ArenaRuntime.SkipConfigNext || ArenaRuntime.ChainActive)
            {
                _presetWindow = false;
                _liveWindow = false;
                if (!_enterStarted) { _enterStarted = true; _enterAt = Time.realtimeSinceStartup; }
                float prog = Mathf.Clamp01((Time.realtimeSinceStartup - _enterAt) / 1.6f);
                if (prog > 0.95f) prog = 0.95f;
                var li = ArenaData.GetCharacter(ArenaRuntime.LeftBuild?.CharId);
                var ri = ArenaData.GetCharacter(ArenaRuntime.RightBuild?.CharId);
                var ls = ArenaData.GetAvatar(li);
                var rs = ArenaData.GetAvatar(ri);
                if (ls != null)
                {
                    var lr = new Rect(vw / 2f - 790f, vh / 2f - 280f, 380f, 560f);
                    UiTheme.Sprite(lr, ls);
                    GUI.Label(new Rect(lr.x, lr.yMax + 4f, lr.width, 40f), ArenaRuntime.NameOfBuild(ArenaRuntime.LeftBuild),
                        new GUIStyle(UiTheme.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 34,
                            normal = { textColor = new Color(1f, 0.92f, 0.65f) } });
                }
                if (rs != null)
                {
                    var rr = new Rect(vw / 2f + 410f, vh / 2f - 280f, 380f, 560f);
                    UiTheme.Sprite(rr, rs);
                    GUI.Label(new Rect(rr.x, rr.yMax + 4f, rr.width, 40f), ArenaRuntime.NameOfBuild(ArenaRuntime.RightBuild),
                        new GUIStyle(UiTheme.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 34,
                            normal = { textColor = new Color(1f, 0.92f, 0.65f) } });
                }
                GUI.Label(new Rect(0f, vh / 2f - 50f, vw, 50f), "\u2060正在进入战斗…",
                    UiTheme.Derived(UiTheme.Title, 30, TextAnchor.MiddleCenter, "u3", false));
                GUI.Label(new Rect(0f, vh / 2f + 6f, vw, 28f), "\u2060正在显示双方立绘与配置",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u4", false));
                var bg = new Rect(vw / 2f - 320f, vh / 2f + 46f, 640f, 18f);
                UiTheme.Fill(bg, new Color(0.2f, 0.2f, 0.2f, 0.8f));
                UiTheme.Fill(new Rect(bg.x, bg.y, bg.width * prog, bg.height), UiTheme.Gold);
                GUI.Label(new Rect(bg.x, bg.yMax + 4f, bg.width, 20f),
                    "\u2060" + Mathf.RoundToInt(prog * 100f) + "%",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u5", false));
                return;
            }
            GUI.Box(win, "", UiTheme.Window);
            UiTheme.Fill(new Rect(win.x, win.y, win.width, 4f), UiTheme.Red);

            // 联机候场：会改整局流程的开关也锁住（发令枪 / 锦标赛）；连战 4.28.1 起联机可用
            bool netLockTop = NetSession.Live;
            bool guiPrevTop = GUI.enabled;
            if (UiTheme.Btn(new Rect(win.xMax - 968f, win.y + 14f, 180f, 32f),
                    "\u2060联机", _netPanel ? UiTheme.ButtonOn : UiTheme.Button))
                OpenNetPanel();
            if (netLockTop) GUI.enabled = false;
            if (UiTheme.Btn(new Rect(win.xMax - 776f, win.y + 14f, 180f, 32f),
                    ArenaRuntime.StartGun ? "⁠发令枪：开" : "⁠发令枪：关",
                    ArenaRuntime.StartGun ? UiTheme.ButtonOn : UiTheme.Button))
                ArenaRuntime.SetStartGun(!ArenaRuntime.StartGun);
            GUI.enabled = guiPrevTop;
            // 4.28.1：联机也能开连战 —— 两边各排自己的名单，候场时互相报过去
            // 4.28.2：联机时连战开关由房主定（房主一开，客端跟着开），客端这颗只显示状态
            bool chainLock = ArenaRuntime.TournamentActive || (NetSession.Live && NetSession.IsClient);
            if (chainLock) GUI.enabled = false;
            if (UiTheme.Btn(new Rect(win.xMax - 584f, win.y + 14f, 180f, 32f),
                    ArenaRuntime.ChainMode ? "⁠连战：开" : "⁠连战：关",
                    ArenaRuntime.ChainMode ? UiTheme.ButtonOn : UiTheme.Button))
            {
                ArenaRuntime.ChainMode = !ArenaRuntime.ChainMode;
                if (ArenaRuntime.ChainMode)
                {
                    // 4.26.1：赵活只能在左侧。混进右队之后，右侧选人列表根本不列出他，
                    // 界面上就没有那一行可以点「移出连战」，只能靠这里兜底清掉。
                    int bad = ArenaRuntime.ChainRight.RemoveAll(x => x != null && x.CharId == ArenaData.PlayerKey);
                    if (bad > 0) ArenaRuntime.ConfigStatus = "⁠赵活只能放在左侧，已从右方连战队列移出";
                    ArenaRuntime.OnChainQueueChanged();
                }
            }
            GUI.enabled = guiPrevTop;
            if (netLockTop && !ArenaRuntime.TournamentActive) GUI.enabled = false;   // 锦标赛进行中「退出锦标赛」要留着能点
            if (ArenaRuntime.TournamentActive)
            {
                if (UiTheme.Btn(new Rect(win.xMax - 392f, win.y + 14f, 180f, 32f), "⁠退出锦标赛", UiTheme.Button))
                    ArenaRuntime.ExitTournament();
            }
            else if (UiTheme.Btn(new Rect(win.xMax - 392f, win.y + 14f, 180f, 32f), "\u2060锦标赛", UiTheme.ButtonOn))
            {
                if (NetSession.Live)
                {
                    ArenaRuntime.ConfigStatus = "⁠联机时不能开锦标赛，先关掉房间";
                }
                else
                {
                    _tournamentSetup = true;
                    _scenePicker = false;
                    _musicPicker = false;
                    _musicScroll = Vector2.zero;
                    ArenaRuntime.PrepareTournamentSetup(ArenaRuntime.TournamentSize);
                }
            }
            GUI.enabled = guiPrevTop;
            // 4.29.7：房主在候场里随时能改赛制（改了会广播给客端并清零比分），客端仍然只读
            if (netLockTop && !(NetSession.IsHost && NetSession.State == NetState.Lobby)) GUI.enabled = false;
            if (UiTheme.Btn(new Rect(win.xMax - 200f, win.y + 14f, 180f, 32f),
                    "\u2060赛制：" + ArenaRuntime.SeriesLabel, UiTheme.Button))
            {
                if (NetSession.IsClient && NetSession.Live)
                    ArenaRuntime.ConfigStatus = "⁠联机时赛制由房主决定";
                else
                    ArenaRuntime.CycleSeries();
            }
            GUI.enabled = guiPrevTop;
            var header = new Rect(win.x + 20f, win.y + 10f, win.width - 340f, 46f);
            GUI.Label(header, "\u2060电子斗蛐蛐．武林竞技场", UiTheme.Title);
            GUI.Label(new Rect(header.x + 350f, header.y + 12f, 900f, 24f),
                "\u2060任选两位角色，配置技能、武学与助战，双方自动对战。", UiTheme.Small);

            float colW = (win.width - 60f) / 2f;
            float top = win.y + 62f;
            float bottom = win.y + win.height - 92f;   // 底部按钮行 + 状态提示行各占一条，避免文字压在控件上
            var leftRect = new Rect(win.x + 20f, top, colW, bottom - top);
            var rightRect = new Rect(win.x + 40f + colW, top, colW, bottom - top);

            DrawSide(leftRect, true, 0);
            DrawSide(rightRect, false, 1);

            // bottom bar
            float by = win.y + win.height - 86f;
            float bx = win.x + 20f;
            // 锦标赛进行中且没有正在打的对局时，这个按钮就是「把当前配置写进这一场并开打」，
            // 中途换人 / 加词条 / 换助战之后靠它续赛（不再依赖定时器）。
            bool tourNext = ArenaRuntime.TournamentActive && !ArenaRuntime.TMatchStarted && !ArenaRuntime.SquadMatchActive;
            bool netLobby = NetSession.State == NetState.Lobby;
            // 4.29.11：房主已经发出请求时，这颗按钮变成「取消开战请求」（以前点了就只能干等对面点同意）
            string netStart = NetSession.IsHost
                ? (NetSession.StartAsked ? "⁠取消开战请求" : "⁠请求开战")
                : (NetSession.PeerAskedStart ? "⁠同意开战" : "⁠等房主开战");
            if (UiTheme.Btn(new Rect(bx, by, 180f, 42f),
                    netLobby ? netStart
                        : (tourNext ? "⁠继续锦标赛"
                            : (ArenaRuntime.AdjustingSeries ? "⁠继续比赛" : "⁠开  战")), UiTheme.ButtonOn))
            {
                if (netLobby)
                {
                    // 联机：两边都同意才开打（房主请求 -> 客端同意 -> 房主收到回执才发开局包）
                    if (NetSession.IsHost)
                    {
                        if (NetSession.StartAsked)
                        {
                            // 4.29.11：再点一次就撤回请求（对面还没点同意之前随时能取消）
                            NetSession.CancelAskStart();
                            ArenaRuntime.ConfigStatus = "⁠已取消开战请求，改完再点一次「请求开战」";
                        }
                        else if (NetSession.AskStart())
                            ArenaRuntime.ConfigStatus = "⁠已请求开战，等对方点「同意开战」（再点一次可取消）";
                        else
                            ArenaRuntime.ConfigStatus = "⁠开不了：" + (NetSession.Status ?? "对面还没准备好");
                    }
                    else if (NetSession.PeerAskedStart)
                    {
                        NetSession.SendStartOk(true);
                        ArenaRuntime.ConfigStatus = "⁠已同意，等房主开局…";
                    }
                    else
                    {
                        ArenaRuntime.ConfigStatus = "⁠等房主先点「请求开战」，两边都同意才开打";
                    }
                }
                else if (tourNext)
                {
                    ArenaRuntime.ResumeTournamentWithCurrentBuilds();
                }
                else if (ArenaRuntime.ChainMode && ArenaRuntime.ChainLeft.Count > 0 && ArenaRuntime.ChainRight.Count > 0)
                {
                    ArenaRuntime.BeginChain();
                    ArenaRuntime.RequestStart();
                }
                else if (ArenaRuntime.ChainMode)
                {
                    ArenaRuntime.ConfigStatus = "⁠连战：请先为左右两侧各选择至少 1 人";
                }
                else
                {
                    ArenaRuntime.RequestStart();
                }
            }
            bx += 190f;
            // 联机候场：会同时改到两边人物的按钮一律锁住（各自只能调自己那侧）
            bool netLockCfg = NetSession.Live;
            bool guiPrevCfg = GUI.enabled;
            if (netLockCfg) GUI.enabled = false;
            // 4.29.11：客端收到房主的开战请求时，这个位置换成「先等等」—— 以前只能被迫同意，
            // 又不好意思直接答应。联机候场本来就把「随机配置」锁掉了，换掉不影响排版。
            bool showWaitAsk = netLobby && NetSession.IsClient && NetSession.PeerAskedStart;
            if (showWaitAsk)
            {
                GUI.enabled = true;
                if (UiTheme.Btn(new Rect(bx, by, 110f, 42f), "\u2060先等等", UiTheme.Button))
                {
                    NetSession.SendStartOk(false);
                    ArenaRuntime.ConfigStatus = "⁠已回复房主：先等等，我还没准备好";
                }
                GUI.enabled = guiPrevCfg;
            }
            else if (UiTheme.Btn(new Rect(bx, by, 110f, 42f), "\u2060随机配置", UiTheme.Button))
            {
                if (NetSession.Live)
                    ArenaRuntime.ConfigStatus = "⁠联机时不能一键随机，请各自调自己那侧";
                else
                    RandomizeBuilds();
            }
            GUI.enabled = guiPrevCfg;
            bx += 120f;
            if (netLockCfg) GUI.enabled = false;
            if (UiTheme.Btn(new Rect(bx, by, 110f, 42f), "\u2060交换左右", UiTheme.Button))
            {
                if (NetSession.Live)
                {
                    ArenaRuntime.ConfigStatus = "⁠联机时不能交换左右（对面那侧由对方决定）";
                }
                else
                {
                    // 赵活暂时只能放左侧：交换会把主角送到右边，直接拒绝
                    bool hasZhao = (ArenaRuntime.LeftBuild != null && ArenaRuntime.LeftBuild.CharId == ArenaData.PlayerKey)
                        || (ArenaRuntime.RightBuild != null && ArenaRuntime.RightBuild.CharId == ArenaData.PlayerKey);
                    if (hasZhao)
                    {
                        ArenaRuntime.ConfigStatus = "⁠赵活只能放左侧，已取消交换";
                    }
                    else
                    {
                        var t = ArenaRuntime.LeftBuild;
                        ArenaRuntime.LeftBuild = ArenaRuntime.RightBuild;
                        ArenaRuntime.RightBuild = t;
                        _previewDirty = true;
                    }
                }
            }
            GUI.enabled = guiPrevCfg;
            bx += 120f;
            if (UiTheme.Btn(new Rect(bx, by, 90f, 42f), "\u2060返回", UiTheme.Button))
            {
                ArenaRuntime.RequestLeave();
            }
            bx += 100f;
            if (netLockCfg) GUI.enabled = false;
            if (UiTheme.Btn(new Rect(bx, by, 80f, 42f), "⁠方案", _matchupWindow ? UiTheme.ButtonOn : UiTheme.Button))
            {
                if (NetSession.Live)
                    ArenaRuntime.ConfigStatus = "⁠联机时不能用方案（会同时改两边的人物）";
                else
                    _matchupWindow = true;
            }
            GUI.enabled = guiPrevCfg;
            bx += 90f;

            var scene = ArenaData.GetScene(ArenaRuntime.SceneLevelName);
            string sceneLabel = ArenaRuntime.SceneRandom
                ? "\u2060对战场景：随机"
                : (scene == null ? "\u2060对战背景：默认" : "\u2060对战场景：" + Trim(string.IsNullOrEmpty(scene.Desc) ? scene.Name : scene.Desc, 10));
            if (UiTheme.Btn(new Rect(bx, by, 200f, 42f), sceneLabel, _scenePicker ? UiTheme.ButtonOn : UiTheme.Button))
            {
                if (NetSession.IsClient && NetSession.Live)
                {
                    ArenaRuntime.ConfigStatus = "⁠联机时对战场景由房主决定（开局前他会同步过来）";
                }
                else
                {
                    _scenePicker = !_scenePicker;
                    _musicPicker = false;
                    _pickerSide = -1;
                    _sceneScroll = Vector2.zero;
                    _sceneThumbsRequested = false;
                }
            }
            bx += 210f;

            string musicLabel = "\u2060战斗音乐：" + ArenaRuntime.MusicPickLabel();
            if (UiTheme.Btn(new Rect(bx, by, 290f, 42f), musicLabel, _musicPicker ? UiTheme.ButtonOn : UiTheme.Button))
            {
                if (NetSession.IsClient && NetSession.Live)
                {
                    ArenaRuntime.ConfigStatus = "⁠联机时战斗音乐由房主决定（开局前他会同步过来）";
                }
                else
                {
                    _musicPicker = !_musicPicker;
                    _scenePicker = false;
                    _pickerSide = -1;
                    _musicScroll = Vector2.zero;
                }
            }
            bx += 300f;

            // 右边两个按钮（规则/界面）占 xMax-260 起，窄窗口时把「助战上限」整体左移，避免叠字
            float supRight = win.xMax - 266f;
            if (bx + 160f > supRight) bx = Mathf.Max(win.x + 20f, supRight - 160f);
            GUI.Label(new Rect(bx, by + 10f, 64f, 24f), "\u2060助战上限", UiTheme.Small);
            if (NetSession.IsClient) GUI.enabled = false;
            if (UiTheme.Btn(new Rect(bx + 58f, by + 8f, 30f, 28f), "-", UiTheme.Button))
                SetSupportLimit(ArenaRuntime.MaxSupports - 1);
            GUI.Label(new Rect(bx + 90f, by + 10f, 30f, 24f), ArenaRuntime.MaxSupports.ToString(), UiTheme.Center);
            if (UiTheme.Btn(new Rect(bx + 122f, by + 8f, 30f, 28f), "+", UiTheme.Button))
                SetSupportLimit(ArenaRuntime.MaxSupports + 1);
            if (netLockCfg) GUI.enabled = false;
            if (UiTheme.Btn(new Rect(bx + 170f, by + 4f, 84f, 34f),
                    "⁠存档位", _presetWindow && _presetTab == 1 ? UiTheme.ButtonOn : UiTheme.Button))
                OpenPresetWindow(1, null);
            GUI.enabled = guiPrevCfg;   // 联机时存档位只开窗口；窗口里「存右/读右」也另锁

            if (UiTheme.Btn(new Rect(win.x + win.width - 240f, by + 4f, 96f, 34f),
                    "\u2060规则", _rulesPanel ? UiTheme.ButtonOn : UiTheme.Button))
            {
                _rulesPanel = !_rulesPanel;
                _uiPanel = false;
                _scenePicker = false;
                _musicPicker = false;
                _pickerSide = -1;
            }
            if (UiTheme.Btn(new Rect(win.x + win.width - 140f, by + 4f, 120f, 34f),
                    "\u2060\u754C\u9762", _uiPanel ? UiTheme.ButtonOn : UiTheme.Button))
            {
                _uiPanel = !_uiPanel;
                _rulesPanel = false;
            }
            // 状态提示单独一行（横跨整个窗口）：放在按钮行里会和「助战上限」等控件叠字
            string footCfg = ArenaRuntime.ConfigStatus;
            if (string.IsNullOrEmpty(footCfg) && NetSession.Live)
                footCfg = "\u2060联机中：随机配置 / 交换左右 / 方案 / 存档位 / 发令枪 / 连战 / 锦标赛 已锁定，各自只调自己这侧";
            UiTheme.LabelFit(new Rect(win.x + 20f, win.y + win.height - 34f, win.width - 40f, 26f),
                footCfg ?? "", UiTheme.Small);

            GUI.enabled = true;
            if (_scenePicker) DrawScenePicker(vw, vh);
            else if (_musicPicker) DrawMusicPicker(vw, vh);
            else if (_radarOpen) DrawRadarWindow(vw, vh);
            else if (_pickerSide >= 0) DrawCharacterPicker(vw, vh);
            else if (_rulesPanel) DrawRulesPanel(vw, vh);
            else if (_uiPanel) DrawUiPanel(vw, vh);
            else if (_statsPanel) DrawStatsPanel(vw, vh);
            else if (_presetWindow) DrawPresetWindow(vw, vh);
            else if (_customWindow) DrawCustomWindow(vw, vh);
        }

        private static void DrawSide(Rect rect, bool isLeft, int side)
        {
            var build = isLeft ? ArenaRuntime.LeftShown : ArenaRuntime.RightShown;
            var view = isLeft ? _leftView : _rightView;
            bool netLive = NetSession.Live;
            bool netPeer = netLive && !isLeft;      // 联机候场：对面那侧只能看不能改
            GUI.Box(rect, "", UiTheme.Box);

            float x = rect.x + 10f;
            float w = rect.width - 20f;

            // ---- character card ----
            var card = new Rect(x, rect.y + 8f, w, 92f);
            GUI.Box(card, "", UiTheme.BoxDeep);
            var info = build != null ? ArenaData.GetCharacter(build.CharId) : null;
            var head = new Rect(card.x + 8f, card.y + 8f, 76f, 76f);
            UiTheme.Fill(head, new Color(0.80f, 0.76f, 0.68f, 1f));
            if (info?.Stat != null) UiTheme.Sprite(head, info.Stat.HeadImage);

            GUI.Label(new Rect(card.x + 94f, card.y + 6f, card.width - 104f, 32f),
                (build != null && !string.IsNullOrEmpty(build.DisplayName) ? build.DisplayName
                    : (info != null ? info.Name : "⁠（未选择人物）")), UiTheme.SubTitle);
            string sideTitle = ArenaRuntime.SquadPreview
                ? ArenaRuntime.SquadPreviewText(isLeft) + "　（点「开战」开始）"
                : (info != null ? (info.Title ?? "") : "");
            if (ArenaRuntime.ChainMode)
            {
                var cq = isLeft ? ArenaRuntime.ChainLeft : ArenaRuntime.ChainRight;
                sideTitle = cq.Count <= 0
                    ? "⁠连战队列为空：点「更换人物」加人"
                    : "⁠连战队列 " + cq.Count + " 人（正在看第 " + (ArenaRuntime.ChainViewIndex(isLeft) + 1) + " 位）";
            }
            if (netLive)
                sideTitle = (string.IsNullOrEmpty(sideTitle) ? "" : sideTitle + "　·　")
                    + (isLeft ? (NetSession.IsHost ? "你（房主）" : "你（客人）")
                              : (NetSession.IsHost ? "对方（客人）" : "对方（房主）"));
            GUI.Label(new Rect(card.x + 94f, card.y + 36f, card.width - 104f, 22f), sideTitle, UiTheme.Small);

            if (netPeer)
            {
                GUI.Label(new Rect(card.x + 94f, card.y + 60f, 176f, 26f),
                    "⁠对面的人物，只能由他自己改", UiTheme.Small);
                // 4.29.10：主选人界面也放一颗「镜像对面」（以前只有联机面板里有，很多人根本找不到）
                bool mirrorHere = netLive && !ArenaRuntime.Fighting
                    && (NetSession.PeerBuild != null || !string.IsNullOrEmpty(NetSession.PeerFighter)
                        || (ArenaRuntime.ChainMode && NetBattle.PeerQueue.Count > 0));
                if (mirrorHere && UiTheme.Btn(new Rect(card.x + 274f, card.y + 60f, 138f, 26f),
                        (ArenaRuntime.ChainMode && NetBattle.PeerQueue.Count > 0) ? "⁠镜像对面名单" : "⁠镜像对面",
                        UiTheme.Button))
                {
                    string mm;
                    NetBattle.MirrorPeerTeam(out mm);
                    ArenaRuntime.ConfigStatus = "⁠" + mm;
                    Plugin.Log.LogInfo("[net] mirror peer: " + mm);
                }
            }
            else if (!ArenaRuntime.ChainMode && (ArenaRuntime.AdjustingSeries || ArenaRuntime.SquadPreview))
            {
                GUI.Label(new Rect(card.x + 94f, card.y + 60f, 130f, 26f),
                    ArenaRuntime.SquadPreview ? "⁠小队（已锁定）" : "⁠人物已锁定",
                    UiTheme.Small);
            }
            else if (UiTheme.Btn(new Rect(card.x + 94f, card.y + 60f, 130f, 26f), "⁠更换人物", UiTheme.Button))
            {
                _tourSlot = -1;
                _pickerSide = side;
                _pickerSearch = "";
                _pickerScroll = Vector2.zero;
            }
            if (!netPeer && build != null && UiTheme.Btn(new Rect(card.x + 232f, card.y + 60f, 120f, 26f), "\u2060保存人物设置", UiTheme.Button))
            {
                _saveNameFor = build;
                _saveNameFocusRequest = true;
                UnityEngine.Input.imeCompositionMode = UnityEngine.IMECompositionMode.On;
                _saveNameText = ArenaRuntime.BaseDisplayName(build.CharId);
            }
            if (ArenaRuntime.SquadPreview)
            {
                var sq = isLeft ? ArenaRuntime.ChainLeft : ArenaRuntime.ChainRight;
                if (sq.Count > 1 && UiTheme.Btn(new Rect(card.x + 358f, card.y + 60f, 84f, 26f),
                        "⁠切换", UiTheme.Button))
                    ArenaRuntime.CycleSquadPreview(isLeft);
                if (sq.Count > 1 && UiTheme.Btn(new Rect(card.x + 446f, card.y + 60f, 74f, 26f),
                        "⁠排序", UiTheme.Button))
                    _queueTarget = isLeft ? 0 : 1;
            }
            else if (ArenaRuntime.ChainMode)
            {
                var q = isLeft ? ArenaRuntime.ChainLeft : ArenaRuntime.ChainRight;
                if (q.Count > 1 && UiTheme.Btn(new Rect(card.x + 358f, card.y + 60f, 84f, 26f),
                        "⁠切换", UiTheme.Button))
                    ArenaRuntime.CycleChainPreview(isLeft);
                // 4.26.1：只剩 1 个人时也要能进队列编辑器 ——「移除」入口就在那里，
                // 以前要求 q.Count > 1 才给按钮，只剩一个人就等于出不掉这个队。
                // 4.28.1：联机时对面那侧的名单归对面自己排，这边只能看。
                bool queueLock = NetSession.Live && !isLeft;
                bool queuePrev = GUI.enabled;
                if (queueLock) GUI.enabled = false;
                if (q.Count > 0 && UiTheme.Btn(new Rect(card.x + 446f, card.y + 60f, 74f, 26f),
                        "⁠排序", UiTheme.Button))
                    _queueTarget = isLeft ? 0 : 1;
                GUI.enabled = queuePrev;
            }

            // ---- stats ----
            // 4.23.36：高度按字号算（5 行数值 + 2 行决斗数值），字号调大也不会把最后一行截掉
            float statRowH = Mathf.Max(20f, UiTheme.Label.fontSize + 5f);
            float statsH = 22f + 8f + 5f * statRowH + 6f + 2f * statRowH + 8f;
            var statsRect = new Rect(x, card.yMax + 8f, w, statsH);
            GUI.Box(statsRect, "", UiTheme.BoxDeep);
            // 人物配置摘要放在数值框头部，横向空间足够，不会再被卡片边缘截断
            GUI.Label(new Rect(statsRect.x + 12f, statsRect.y + 4f, statsRect.width - 24f, 18f),
                BuildSummary(build), UiTheme.Small);
            DrawStats(new Rect(statsRect.x, statsRect.y + 22f, statsRect.width, statsRect.height - 22f), isLeft);

            // ---- tabs ----
            float ty = statsRect.yMax + 8f;
            string[] tabs = { "\u2060技能", "\u2060武学", "\u2060装备", "\u2060助战", "\u2060数值", "\u2060词条" };
            float tw = (w - 54f) / 6f;   // 6 个页签 + 5 段间隔，别让最后一个超出卡片
            for (int i = 0; i < 6; i++)
            {
                var tr = new Rect(x + i * (tw + 6f), ty, tw, 32f);
                if (UiTheme.Btn(tr, tabs[i], view.Tab == i ? UiTheme.TabOn : UiTheme.TabOff)) view.Tab = i;
            }

            // ---- search ----
            float listTop;
            if (view.Tab != 4)
            {
                // 词条页多一个「预设」按钮，搜索框按按钮宽度收窄，避免和粘贴/筛选叠在一起
                // 4.29.23 / 4.29.25：词条页、武学页、助战页各多一个「自制…」按钮，搜索框按按钮宽度收窄
                float searchW = view.Tab == 5 || view.Tab == 1 ? w - 364f : w - 270f;
                var sr = new Rect(x, ty + 38f, searchW, 28f);
                view.Search = GUI.TextField(sr, view.Search ?? "", UiTheme.Field);
                if (!netPeer && UiTheme.Btn(new Rect(sr.xMax + 6f, sr.y, 70f, 28f), "⁠粘贴", UiTheme.Button))
                    view.Search = GUIUtility.systemCopyBuffer ?? "";
                if (!netPeer && UiTheme.Btn(new Rect(sr.xMax + 82f, sr.y, 88f, 28f),
                        view.Filter == 1 ? "⁠筛选：已选" : "⁠筛选：全部",
                        view.Filter == 1 ? UiTheme.ButtonOn : UiTheme.Button))
                    view.Filter = view.Filter == 1 ? 0 : 1;
                if (!netPeer && view.Tab == 5 && UiTheme.Btn(new Rect(sr.xMax + 176f, sr.y, 88f, 28f),
                        _presetWindow ? "⁠预设…" : "⁠预设", UiTheme.Button))
                    OpenPresetWindow(0, isLeft ? ArenaRuntime.LeftBuild : ArenaRuntime.RightBuild);
                if (view.Tab == 5 && UiTheme.Btn(new Rect(sr.xMax + 270f, sr.y, 88f, 28f), "自制…", _customWindow ? UiTheme.ButtonOn : UiTheme.Button))
                    OpenCustomWindow(0);
                if (view.Tab == 1 && UiTheme.Btn(new Rect(sr.xMax + 176f, sr.y, 88f, 28f),
                        view.BookSkillsOnly ? "\u2060只看技能" : "\u2060技能属性", view.BookSkillsOnly ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    // 两侧独立切换，尽量维持第一本可见武学的位置。
                    view.Scroll.y *= view.BookSkillsOnly ? 73f / 50f : 50f / 73f;
                    view.BookSkillsOnly = !view.BookSkillsOnly;
                }
                if (view.Tab == 1 && UiTheme.Btn(new Rect(sr.xMax + 270f, sr.y, 88f, 28f), "自制…", _customWindow ? UiTheme.ButtonOn : UiTheme.Button))
                    OpenCustomWindow(1);
                if (view.Tab == 3 && UiTheme.Btn(new Rect(sr.xMax + 176f, sr.y, 88f, 28f), "自制…", _customWindow ? UiTheme.ButtonOn : UiTheme.Button))
                    OpenCustomWindow(2);
                // 4.29.26（P5）：技能页也开一个「自制…」入口
                if (view.Tab == 0 && UiTheme.Btn(new Rect(sr.xMax + 176f, sr.y, 88f, 28f), "自制…", _customWindow ? UiTheme.ButtonOn : UiTheme.Button))
                    OpenCustomWindow(3);
                // 4.29.29：装备页也开一个「自制…」入口
                if (view.Tab == 2 && UiTheme.Btn(new Rect(sr.xMax + 176f, sr.y, 88f, 28f), "自制…", _customWindow ? UiTheme.ButtonOn : UiTheme.Button))
                    OpenCustomWindow(4);
                if (string.IsNullOrEmpty(view.Search))
                    GUI.Label(new Rect(sr.x + 8f, sr.y + 4f, 240f, 20f), "\u2060搜索…", UiTheme.Small);
                listTop = sr.yMax + 6f;
            }
            else
            {
                listTop = ty + 40f;
            }

            // ---- list ----
            float footerH = 30f;
            var listRect = new Rect(x, listTop, w, rect.yMax - 12f - footerH - listTop);
            // 4.26.2：这里必须「保存 → 改动 → 还原」，不能无条件置 true。
            // 弹层（选人 / 规则 / 界面 / 统计 / 预设 / 场景 / 音乐）打开时，外层已经把背景控件禁用了；
            // 以前这里直接 GUI.enabled = true，导致之后画的底栏按钮（开战 / 随机配置 / 场景 / 音乐 / 规则…）
            // 重新变成可点 —— 选人窗口盖在它们上面，点选人列表下半部分就会误触这些按钮。
            bool listEnabled = GUI.enabled;
            if (netPeer) GUI.enabled = false;
            DrawList(listRect, build, view, isLeft);
            GUI.enabled = listEnabled;

            GUI.Label(new Rect(x, rect.yMax - 24f, w, 20f),
                build == null ? "" : $"\u2060技能 {build.Talents.Count}/{ArenaRuntime.MaxTalentSlots} 项　武学 {build.Books.Count} 门／{build.TotalBookLevels()} 级　助战 {build.Supports.Count}/{ArenaRuntime.MaxSupports} 项　装备 {build.Equips.Count} 件",
                UiTheme.Small);
        }

        private static string BuildSummary(FighterBuild build)
        {
            if (build == null) return "";
            int talents = build.Talents.Count;
            int books = build.Books.Count;
            int specials = build.Specials.Count;
            try
            {
                var cdef = ArenaData.GetCharacter(build.CharId);
                if (cdef?.DefaultSpecials != null) specials += cdef.DefaultSpecials.Count;
            }
            catch { }
            return $"⁠武学 {books} 门・装备 {build.Equips.Count} 件・技能 {talents} 项・助战 {build.Supports.Count} 个・词条 {specials} 条";
        }

        private static void DrawStats(Rect rect, bool isLeft)
        {
            var p = isLeft ? _leftPreview : _rightPreview;
            if (p == null)
            {
                bool emptyChain = ArenaRuntime.ChainMode
                    && ((isLeft ? ArenaRuntime.ChainLeft : ArenaRuntime.ChainRight)?.Count ?? 0) == 0;
                GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, 22f),
                    emptyChain ? "\u2060连战队列为空" : "\u2060数值计算中…", UiTheme.Small);
                return;
            }

            if (UiTheme.Btn(new Rect(rect.xMax - 96f, rect.y + 4f, 88f, 24f), "⁠六维图",
                    _radarOpen && _radarSideLeft == isLeft ? UiTheme.ButtonOn : UiTheme.Button))
                ToggleRadar(isLeft);

            float rowH = Mathf.Max(20f, UiTheme.Label.fontSize + 5f);
            float x = rect.x + 12f;
            float y = rect.y + 8f;
            float cw = (rect.width - 34f) / 2f;
            var lb = isLeft ? ArenaRuntime.LeftBuild : ArenaRuntime.RightBuild;
            int supportCount = lb?.Supports?.Count ?? 0;
            int specialCount = (lb?.Specials?.Count ?? 0)
                + (ArenaData.GetCharacter(lb?.CharId)?.DefaultSpecials?.Count ?? 0);
            // 4.23.36：左列「自身六维 + 心相阴阳」，右列「心性 + 抗性 + 毒麻 + 决斗计数」，
            // 每行最多三项，字号放大也不会顶出卡片；抗毒/抗麻 与 毒药/麻痹 相邻两行。
            string[] leftLines =
            {
                $"⁠血量 {p.Hp}　气力 {p.Stamina}",
                $"⁠体力 {p.Strength}　内力 {p.StaminaAttr}　轻功 {p.Dex}",
                $"⁠嘴力 {p.Talk}　防御加成 {p.Def}",
                $"⁠刀剑 {p.Sword}　拳掌 {p.Fist}　暗器 {p.Weapon}",
                $"⁠心相 {p.Mental}　阴阳 {p.Internal}{TierSuffix(GameStatType.陰陽內功, p.Internal)}",
            };
            string[] rightLines =
            {
                $"⁠道德 {p.Karma}{TierSuffix(GameStatType.道德, p.Karma)}　性情 {p.Disp}{TierSuffix(GameStatType.性情, p.Disp)}",
                $"⁠处世 {p.Beh}{TierSuffix(GameStatType.處世, p.Beh)}　修养 {p.Training}{TierSuffix(GameStatType.修養, p.Training)}",
                $"⁠抗毒 {p.PoisonRes}　抗麻 {p.ParaRes}",
                $"⁠毒药 {p.Poison}　麻痹 {p.Para}",
                $"⁠助战 {supportCount} 个　词条 {specialCount} 条　技能 {p.TalentCount} 项",
            };
            for (int i = 0; i < leftLines.Length; i++)
                GUI.Label(new Rect(x, y + i * rowH, cw, rowH), leftLines[i], UiTheme.Label);
            for (int i = 0; i < rightLines.Length; i++)
                GUI.Label(new Rect(x + cw + 10f, y + i * rowH, cw, rowH), rightLines[i], UiTheme.Label);
            // 4.23.35：原版面板那六项决斗数值（改任何数值都会跟着变）；4.23.36 拆成两行，不再顶到卡片边缘
            float dy = y + 5f * rowH + 6f;
            GUI.Label(new Rect(x, dy, rect.width - 24f, rowH),
                "⁠攻击 " + p.Attack + "　防御总值 " + p.Defence + "　绝招 " + p.Ultimate, UiTheme.Label);
            GUI.Label(new Rect(x, dy + rowH, rect.width - 24f, rowH),
                "⁠爆发 " + p.Burst + "　暗器威力 " + p.WeaponDamage + "　暗器爆发 " + p.WeaponBurst, UiTheme.Label);
        }

        private static string TierSuffix(GameStatType type, int value)
        {
            try
            {
                var psm = PlayerStatManagerData.Instance;
                var st = psm?.Stats?.Get(type);
                if (st == null || st.LevelLength <= 0) return "";
                int lv = GameStatUtils.GetGameStatLevel(value, Mathf.Max(1, st.Max), st.LevelLength);
                lv = Mathf.Clamp(lv, 0, st.LevelLength - 1);
                string key = st.LevelText != null && lv < st.LevelText.Length ? st.LevelText[lv] : null;
                string text = string.IsNullOrEmpty(key) ? "" : ArenaData.Loc("StatLevel/" + key, "");
                return string.IsNullOrEmpty(text) ? "" : "（" + text + "）";
            }
            catch { return ""; }
        }

        private static void DrawList(Rect rect, FighterBuild build, SideView view, bool isLeft)
        {
            if (build == null) return;
            string search = (view.Search ?? "").Trim();

            if (view.Tab == 0) DrawTalentList(rect, build, view, search);
            else if (view.Tab == 1) DrawBookList(rect, build, view, search);
            else if (view.Tab == 2) DrawEquipList(rect, build, view, search);
            else if (view.Tab == 3) DrawSupportList(rect, build, view, search);
            else if (view.Tab == 5) DrawSpecialList(rect, build, view, search);
            else
            {
                var reset = new Rect(rect.x, rect.yMax - 36f, rect.width - 20f, 32f);
                if (UiTheme.Btn(reset, "⁠恢复自动数值（清除全部覆盖）", UiTheme.Button))
                {
                    build.Overrides.Clear();
                    MarkDirty();
                    Event.current.Use();
                }
                // 让分/公平：两侧按较低一方取齐
                // 4.26.9：联机时「让分」会同时改对面那侧的人物，不能点
                if (UiTheme.Btn(new Rect(rect.x, rect.y, 92f, 28f), "⁠同血量", UiTheme.Button))
                {
                    if (NetSession.Live) ArenaRuntime.ConfigStatus = "⁠联机时不能一键让分（会同时改两边的人物）";
                    else Equalize("hp");
                }
                if (UiTheme.Btn(new Rect(rect.x + 96f, rect.y, 92f, 28f), "⁠同气力", UiTheme.Button))
                {
                    if (NetSession.Live) ArenaRuntime.ConfigStatus = "⁠联机时不能一键让分（会同时改两边的人物）";
                    else Equalize("mp");
                }
                GUI.Label(new Rect(rect.x + 196f, rect.y + 4f, rect.width - 216f, 24f),
                    "⁠让分：两侧按较低一方取齐", UiTheme.Small);
                _statSide = isLeft;
                DrawStatList(new Rect(rect.x, rect.y + 34f, rect.width, rect.height - 76f), build, isLeft);
            }
        }

        private static void DrawTalentList(Rect rect, FighterBuild build, SideView view, string search)
        {
            var granted = CachedGrantedTalents(build);
            var defaultIds = new HashSet<string>();
            var cinfo = ArenaData.GetCharacter(build.CharId);
            if (cinfo?.Stat?.TalentItems != null)
                foreach (var it in cinfo.Stat.TalentItems)
                    if (it?.Data != null) defaultIds.Add(it.Data.Id);
            var list = ListCached<TalentInfo>("talents", BuildCacheId(build) + "|" + search + "|" + view.Filter + "|" + ArenaRuntime.MaxTalentSlots, () =>
                ArenaData.Talents.Where(t =>
                    (string.IsNullOrEmpty(search) || Match(t.Name, search) || Match(t.Id, search) || Match(t.Desc, search))
                    && (view.Filter == 0 || build.Talents.ContainsKey(t.Id) || (granted.ContainsKey(t.Id) && granted[t.Id] > 0)))
                .OrderBy(t => (build.Talents.ContainsKey(t.Id) || (granted.ContainsKey(t.Id) && granted[t.Id] > 0)) ? 0
                    : (defaultIds.Contains(t.Id) ? 1 : 2))
                .ThenBy(t => t.Name, System.StringComparer.Ordinal)
                .ToList());

            float rowH = 50f;
            float contentH = Mathf.Max(rect.height, list.Count * rowH + 4f);
            ScrollWheelFallback(rect, ref view.Scroll, contentH);
            view.Scroll = GUI.BeginScrollView(rect, view.Scroll, new Rect(0, 0, rect.width - 20f, contentH));

            int first = Mathf.Max(0, Mathf.FloorToInt(view.Scroll.y / rowH) - 1);
            int last = Mathf.Min(list.Count - 1, first + Mathf.CeilToInt(rect.height / rowH) + 2);
            for (int i = first; i <= last; i++)
            {
                var t = list[i];
                var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                build.Talents.TryGetValue(t.Id, out int lv);
                bool isGranted = granted.ContainsKey(t.Id) && granted[t.Id] > 0;
                if (lv > 0 || isGranted) UiTheme.Fill(r, new Color(0.93f, 0.86f, 0.68f, 0.55f));
                else UiTheme.Fill(r, new Color(0.98f, 0.97f, 0.93f, 0.35f));

                string name = ArenaData.OriginTag(t.Origin) + " " + t.Name + (isGranted ? "\u2060　•赠送" : "");
                GUI.Label(new Rect(r.x + 8f, r.y + 4f, 250f, 20f), name, UiTheme.Label);
                GUI.Label(new Rect(r.x + 8f, r.y + 24f, r.width - 200f, 18f),
                    Trim(t.Desc, Mathf.Max(20, Mathf.FloorToInt((r.width - 210f) / 13f))), UiTheme.Small);
                DetailHotspot(new Rect(r.x + 8f, r.y + 4f, r.width - 200f, 38f),
                    ArenaData.OriginTag(t.Origin) + " " + t.Name, t.Desc);

                float bx = r.xMax - 176f;
                int glv = isGranted ? granted[t.Id] : 0;
                string lvText = isGranted
                    ? "Lv " + Mathf.Max(lv, glv) + "/" + t.MaxLevel
                    : "Lv " + lv + "/" + t.MaxLevel;
                UiTheme.LabelFit(new Rect(bx, r.y + 12f, 74f, 22f), lvText, UiTheme.Center);
                if (UiTheme.Btn(new Rect(bx + 76f, r.y + 12f, 30f, 26f), "−", UiTheme.Button)) SetTalent(build, t, lv - 1);
                if (UiTheme.Btn(new Rect(bx + 110f, r.y + 12f, 30f, 26f), "+", UiTheme.Button)) SetTalent(build, t, lv + 1);
                if (UiTheme.Btn(new Rect(bx + 144f, r.y + 12f, 30f, 26f), "×", UiTheme.Button)) SetTalent(build, t, 0);
            }
            GUI.EndScrollView();
        }

        private static void DrawBookList(Rect rect, FighterBuild build, SideView view, string search)
        {
            var list = ListCached<BookInfo>("books", BuildCacheId(build) + "|" + search + "|" + view.Filter, () =>
                ArenaData.Books.Where(b =>
                    (string.IsNullOrEmpty(search) || Match(b.Name, search) || Match(b.Id, search) || Match(b.Type, search))
                    && (view.Filter == 0 || build.Books.ContainsKey(b.Id)))
                .OrderBy(b => build.Books.ContainsKey(b.Id) ? 0 : 1)
                .ThenBy(b => b.Name, System.StringComparer.Ordinal)
                .ToList());

            float rowH = view.BookSkillsOnly ? 50f : 73f;
            float contentH = Mathf.Max(rect.height, list.Count * rowH + 4f);
            ScrollWheelFallback(rect, ref view.Scroll, contentH);
            view.Scroll = GUI.BeginScrollView(rect, view.Scroll, new Rect(0, 0, rect.width - 20f, contentH));

            int first = Mathf.Max(0, Mathf.FloorToInt(view.Scroll.y / rowH) - 1);
            int last = Mathf.Min(list.Count - 1, first + Mathf.CeilToInt(rect.height / rowH) + 2);
            for (int i = first; i <= last; i++)
            {
                var b = list[i];
                var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                build.Books.TryGetValue(b.Id, out int lv);
                if (lv > 0) UiTheme.Fill(r, new Color(0.93f, 0.86f, 0.68f, 0.55f));
                else UiTheme.Fill(r, new Color(0.98f, 0.97f, 0.93f, 0.35f));

                var lines = BookPreviewLines(b, lv);
                UiTheme.LabelFit(new Rect(r.x + 8f, r.y + 3f, Mathf.Min(240f, r.width - 272f), 21f), ArenaData.OriginTag(b.Origin) + " " + b.Name, UiTheme.Label);
                UiTheme.LabelFit(new Rect(r.x + Mathf.Min(252f, r.width - 256f), r.y + 4f, 72f, 20f), b.Type, UiTheme.Chip);
                UiTheme.LabelFit(new Rect(r.x + 8f, r.y + 24f, r.width - 194f, 20f), "\u2060" + lines[0], UiTheme.Small);
                if (!view.BookSkillsOnly)
                    UiTheme.LabelFit(new Rect(r.x + 8f, r.y + 45f, r.width - 16f, 21f), "\u2060" + lines[1], UiTheme.Small);
                DetailHotspot(new Rect(r.x + 8f, r.y + 3f, r.width - 194f, rowH - 8f),
                    ArenaData.OriginTag(b.Origin) + " " + b.Name, string.Join("\n", lines));

                float bx = r.xMax - 176f;
                GUI.Label(new Rect(bx, r.y + 12f, 74f, 22f), $"Lv {lv}/{b.MaxLevel}", UiTheme.Center);
                if (UiTheme.Btn(new Rect(bx + 76f, r.y + 12f, 30f, 26f), "−", UiTheme.Button)) SetBook(build, b, lv - 1);
                if (UiTheme.Btn(new Rect(bx + 110f, r.y + 12f, 30f, 26f), "+", UiTheme.Button)) SetBook(build, b, lv + 1);
                if (UiTheme.Btn(new Rect(bx + 144f, r.y + 12f, 30f, 26f), "×", UiTheme.Button)) SetBook(build, b, 0);
            }
            GUI.EndScrollView();
        }

        private static void DrawEquipList(Rect rect, FighterBuild build, SideView view, string search)
        {
            ArenaData.EnsureEquipCatalog();   // 从标题进来时资产可能还没加载完，这里补一次
            var list = ListCached<EquipInfo>("equips", BuildCacheId(build) + "|" + search + "|" + view.Filter, () =>
                ArenaData.Equips.Where(e =>
                    // 只列「决斗里有数值效果」的装备：暗器/陷阱/纯外观类在原版决斗里靠武器预制体起作用，
                    // 竞技场里改了也不会生效，列出来只会误导（过滤放在这里，避免构造目录时逐件求值拖慢进入界面）
                    // 4.29.29：自制装备的 Data 一定是 null（没有原版资产），过滤与效果文字都走 CustomEquipText
                    (ArenaData.IsCustomEquip(e.Key)
                        || ((ArenaData.ShowAllEquipTypes
                                || e.Type == UpgradeItemType.防具
                                || e.Type == UpgradeItemType.平射
                                || e.Type == UpgradeItemType.拋射
                                || e.Type == UpgradeItemType.陷阱) &&
                            !string.IsNullOrEmpty(ArenaData.EquipEffectText(e.Data, Mathf.Max(1, e.MaxLevel))))) &&
                    (string.IsNullOrEmpty(search) || Match(e.Name, search) || Match(e.Key, search)
                        || Match(e.TypeName, search) || Match(e.Desc, search))
                    && (view.Filter == 0 || build.Equips.ContainsKey(e.Key)))
                .OrderBy(e => build.Equips.ContainsKey(e.Key) ? 0 : 1)
                .ThenBy(e => e.Type)
                .ThenBy(e => e.Name, System.StringComparer.Ordinal)
                .ToList());

            if (list.Count == 0)
            {
                GUI.Label(new Rect(rect.x + 10f, rect.y + 10f, rect.width - 20f, 40f),
                    "\u2060没有可用的装备：装备资产还没加载，或没有任何一件在决斗里有数值效果。", UiTheme.Small);
                return;
            }
            float rowH = 52f;
            float contentH = Mathf.Max(rect.height, list.Count * rowH + 4f);
            ScrollWheelFallback(rect, ref view.Scroll, contentH);
            view.Scroll = GUI.BeginScrollView(rect, view.Scroll, new Rect(0, 0, rect.width - 20f, contentH));

            int first = Mathf.Max(0, Mathf.FloorToInt(view.Scroll.y / rowH) - 1);
            int last = Mathf.Min(list.Count - 1, first + Mathf.CeilToInt(rect.height / rowH) + 2);
            for (int i = first; i <= last; i++)
            {
                var e = list[i];
                var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                build.Equips.TryGetValue(e.Key, out int lv);
                bool on = lv > 0;
                if (on) UiTheme.Fill(r, new Color(0.93f, 0.86f, 0.68f, 0.55f));
                else UiTheme.Fill(r, new Color(0.98f, 0.97f, 0.93f, 0.35f));

                GUI.Label(new Rect(r.x + 8f, r.y + 4f, 250f, 20f), ArenaData.OriginTag(e.Origin) + " " + e.Name, UiTheme.Label);
                UiTheme.LabelFit(new Rect(r.x + 260f, r.y + 6f, 96f, 18f), e.TypeName, UiTheme.Chip);

                // 第二行：这件装备「选上后会加什么」——直接用它自己的决斗关联数值按当前/满级换算
                int showLevel = lv > 0 ? lv : Mathf.Max(1, e.MaxLevel);
                string effect = ArenaData.IsCustomEquip(e.Key)
                    ? ArenaData.CustomEquipText(e.Key, showLevel)
                    : ArenaData.EquipEffectText(e.Data, showLevel);
                string line2 = string.IsNullOrEmpty(effect) ? "（无决斗数值效果）" : "效果：" + effect;
                GUI.Label(new Rect(r.x + 8f, r.y + 24f, r.width - 210f, 18f),
                    Trim(line2, Mathf.Max(16, Mathf.FloorToInt((r.width - 220f) / 13f))), UiTheme.Small);
                DetailHotspot(new Rect(r.x + 8f, r.y + 4f, r.width - 210f, 38f),
                    ArenaData.OriginTag(e.Origin) + " " + e.Name, (e.Desc ?? "") + "\n" + line2);

                float bx = r.xMax - 176f;
                GUI.Label(new Rect(bx, r.y + 12f, 74f, 22f), "Lv " + lv + "/" + e.MaxLevel, UiTheme.Center);
                if (UiTheme.Btn(new Rect(bx + 76f, r.y + 12f, 30f, 26f), "−", UiTheme.Button))
                    SetEquip(build, e, lv - 1);
                if (UiTheme.Btn(new Rect(bx + 110f, r.y + 12f, 30f, 26f), "+", UiTheme.Button))
                    SetEquip(build, e, lv + 1);
                if (UiTheme.Btn(new Rect(bx + 144f, r.y + 12f, 30f, 26f), on ? "×" : "选", on ? UiTheme.ButtonOn : UiTheme.Button))
                    SetEquip(build, e, on ? 0 : Mathf.Max(1, e.MaxLevel));
            }
            GUI.EndScrollView();
        }

        /// <summary>
        /// 选/换/卸装备：原版每种类型只有一个槽位（防具、近战武器、平射、抛射、陷阱、制毒、炼丹各一），
        /// 所以选新装备时会自动顶掉同类型的旧装备；选上时默认拉到满级，之后可用 −/+ 调等级。
        /// </summary>
        private static void SetEquip(FighterBuild build, EquipInfo info, int level)
        {
            if (build == null || info == null) return;
            int max = Mathf.Max(1, info.MaxLevel);
            level = Mathf.Clamp(level, 0, max);
            if (level <= 0)
            {
                build.Equips.Remove(info.Key);
            }
            else
            {
                var sameType = new List<string>();
                foreach (var kv in build.Equips)
                {
                    var other = ArenaData.GetEquip(kv.Key);
                    if (other != null && other.Type == info.Type && other.Key != info.Key) sameType.Add(kv.Key);
                }
                foreach (var k in sameType) build.Equips.Remove(k);
                build.Equips[info.Key] = level;
            }
            MarkDirty();
        }


        private static void DrawSupportList(Rect rect, FighterBuild build, SideView view, string search)
        {
            var list = ListCached<SupportInfo>("supports", BuildCacheId(build) + "|" + search + "|" + view.Filter, () =>
                ArenaData.Supports.Where(s =>
                    (string.IsNullOrEmpty(search) || Match(s.Desc, search) || Match(s.Key, search))
                    && (view.Filter == 0 || build.Supports.Contains(s.Key)))
                .OrderBy(s => build.Supports.Contains(s.Key) ? 0 : 1)
                .ThenBy(s => s.Key, System.StringComparer.Ordinal)
                .ToList());

            float rowH = 44f;
            float contentH = Mathf.Max(rect.height, list.Count * rowH + 4f);
            ScrollWheelFallback(rect, ref view.Scroll, contentH);
            view.Scroll = GUI.BeginScrollView(rect, view.Scroll, new Rect(0, 0, rect.width - 20f, contentH));

            int first = Mathf.Max(0, Mathf.FloorToInt(view.Scroll.y / rowH) - 1);
            int last = Mathf.Min(list.Count - 1, first + Mathf.CeilToInt(rect.height / rowH) + 2);
            for (int i = first; i <= last; i++)
            {
                var s = list[i];
                var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                bool on = build.Supports.Contains(s.Key);
                if (on) UiTheme.Fill(r, new Color(0.93f, 0.86f, 0.68f, 0.55f));
                else UiTheme.Fill(r, new Color(0.98f, 0.97f, 0.93f, 0.35f));

                if (UiTheme.Btn(new Rect(r.x + 6f, r.y + 8f, 46f, 24f), on ? "\u2060已选" : "\u2060选择", on ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    if (on) build.Supports.Remove(s.Key);
                    else if (build.Supports.Count < ArenaRuntime.MaxSupports) build.Supports.Add(s.Key);
                    ArenaData.PruneConditions(build);
                    MarkDirty();
                }
                GUI.Label(new Rect(r.x + 60f, r.y + 4f, r.width - (on ? 290f : 80f), 18f),
                    ArenaData.OriginTag(s.Origin) + " " + Trim(s.Desc, Mathf.Max(16, Mathf.FloorToInt((r.width - (on ? 310f : 100f)) / 13f))), UiTheme.Small);
                GUI.Label(new Rect(r.x + 60f, r.y + 22f, 240f, 16f), s.Key + "\u2060　项目 " + s.Units, UiTheme.Chip);
                DetailHotspot(new Rect(r.x + 60f, r.y + 4f, r.width - (on ? 290f : 80f), 36f),
                    ArenaData.OriginTag(s.Origin) + " " + s.Key, s.Desc);
                if (on)
                {
                    build.SupportTriggers.TryGetValue(s.Key, out var scv);
                    build.SupportExpires.TryGetValue(s.Key, out var sev);
                    // 4.23.61：「对对方」必须单独可见，否则留空条件（立即挂给对方）时界面上完全看不出状态。
                    bool sfoe = build.SupportFoe != null && build.SupportFoe.Contains(s.Key);
                    string scond = (!string.IsNullOrEmpty(scv) || !string.IsNullOrEmpty(sev))
                        ? "条件：" + ArenaRuntime.SupportCondText(scv) + (string.IsNullOrEmpty(sev) ? "" : " / " + ArenaRuntime.ExpireText(sev))
                        : null;
                    string slabel = sfoe ? "对对方 · " + (scond == null ? "立即挂上" : scond) : (scond ?? "条件设置");
                    if (UiTheme.Btn(new Rect(r.xMax - 200f, r.y + 8f, 188f, 26f), slabel, UiTheme.Button))
                    {
                        _condBuild = build;
                        _condKey = s.Key;
                        _condKind = "p";
                        _condTrigger = scv ?? "";
                        _condExpire = sev ?? "";
                        _condEveryX = ArenaRuntime.EveryValue(scv, 3).ToString();
                        _condAfterX = ArenaRuntime.AfterValue(sev, 2).ToString();
                        _condFoe = build.SupportFoe != null && build.SupportFoe.Contains(s.Key);
                        _condHelpScroll = Vector2.zero;
                        // 4.23.65：持续条件在输入框里只显示条件本身，勾选状态单独记。
                        var sSpec = ArenaRuntime.ParseTrigger(scv);
                        _condHold = sSpec.hold;
                        _condTrigger = sSpec.hold ? (sSpec.expr ?? "") : (scv ?? "");
                    }
                }
            }
            GUI.EndScrollView();
        }

        private static string TriggerLabel(int v)
        {
            if (v == 0) return "条件：立即";
            if (v >= 200) return "条件：气力≤" + (v - 200) + "%";
            if (v > 0) return "条件：血量≤" + v + "%";
            return "条件：第" + (-v) + "回合";
        }

        private static int NextTrigger(int v)
        {
            switch (v)
            {
                case 0: return 75;
                case 75: return 50;
                case 50: return 30;
                case 30: return 25;
                case 25: return 10;
                case 10: return 250;
                case 250: return 230;
                case 230: return -1;
                case -1: return -2;
                case -2: return -3;
                case -3: return -4;
                case -4: return -5;
                case -5: return -6;
                case -6: return -8;
                default: return 0;
            }
        }

        /// <summary>4.23.82：预设按钮按文字长度量宽 —— 写死 96 宽时「气力&lt;50%」这类按钮会被挤掉或压住别人。</summary>
        /// <summary>4.29.17：判断当前条件是不是「纯触发词」（once / each / every3 / hold / 每3回合），
        /// 是的话新条件要用 + 接，否则用 & 接。</summary>
        private static bool IsCondPrefix(string c)
        {
            string s = (c ?? "").Trim().ToLowerInvariant();
            if (s.Length == 0) return false;
            if (s == "once" || s == "each") return true;
            if (s == "只生效一次" || s == "一次性" || s == "持续" || s == "每回合") return true;
            if (s.StartsWith("every") || s.StartsWith("hold") || s.StartsWith("while") || s.StartsWith("keep")) return true;
            if (s.StartsWith("每隔")) return true;
            return false;
        }

        /// <summary>4.29.17：把新条件接到已有条件后面（点「对手条件」按钮用）。</summary>
        private static string CondAppend(string cur, string add)
        {
            string c = (cur ?? "").Trim();
            if (add == null) add = "";
            add = add.Trim();
            if (add.Length == 0) return c;
            if (c.Length == 0) return add;
            if (IsCondPrefix(c)) return c + "+" + add;
            return c + "&" + add;
        }

        private static float CondChipW(string s)
        {
            float w = 26f;
            if (s == null) return w;
            for (int i = 0; i < s.Length; i++) w += (s[i] < 128 ? 7f : 14f);
            return Mathf.Clamp(w, 64f, 180f);
        }

        /// <summary>4.23.82：一组预设按钮要占几行（宽度不够就换行）。</summary>
        private static int CondChipRows(float width, string[] labels)
        {
            if (labels == null || labels.Length == 0) return 0;
            int rows = 1;
            float x = 0f;
            for (int i = 0; i < labels.Length; i++)
            {
                float cw = CondChipW(labels[i]);
                if (x > 0f && x + cw > width) { rows++; x = 0f; }
                x += cw + 6f;
            }
            return rows;
        }

        /// <summary>4.23.82：画一组预设按钮（自动换行），返回占用的行数；当前值对应的按钮高亮。</summary>
        private static int DrawCondChips(float x0, float baseY, float width, float winY, float k,
            string[] labels, string[] vals, string cur, System.Action<string> set)
        {
            if (labels == null || vals == null) return 0;
            int rows = 1;
            int row = 0;
            float x = 0f;
            for (int i = 0; i < labels.Length && i < vals.Length; i++)
            {
                float cw = CondChipW(labels[i]);
                if (x > 0f && x + cw > width) { row++; rows++; x = 0f; }
                bool on = (cur ?? "") == (vals[i] ?? "");
                if (UiTheme.Btn(new Rect(x0 + x, winY + (baseY + row * 34f) * k, cw, 28f), labels[i],
                    on ? UiTheme.ButtonOn : UiTheme.Button) && set != null)
                    set(vals[i]);
                x += cw + 6f;
            }
            return rows;
        }

        private static void DrawCondEditor(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.07f, 0.07f, 0.08f, 1f));
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.35f));
            float w = Mathf.Min(1000f, Mathf.Max(480f, vw - 60f));
            float h = Mathf.Min(850f, Mathf.Max(420f, vh - 40f));
            var win = UiTheme.Place(vw, vh, w, h, "cond");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "cond");
            GUI.Box(win, "", UiTheme.Window);

            GUI.Label(new Rect(win.x + 24f, win.y + 12f, win.width - 360f, 32f),
                _condKind == "p" ? "助战条件设置" : "词条条件设置", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 300f, win.y + 14f, 276f, 28f),
                _condFoe ? "生效对象：对方（自己不受影响）" : "生效对象：自己",
                _condFoe ? UiTheme.ButtonOn : UiTheme.Button))
                _condFoe = !_condFoe;

            string cn = _condKind == "p" ? "助战" : "词条";
            UiTheme.LabelFit(new Rect(win.x + 24f, win.y + 50f, win.width - 48f, 24f),
                _condFoe
                    ? "什么时候把这个" + cn + "挂到【对方】身上？（留空＝开战立即挂给对方，自己不会获得）"
                    : "什么时候让这个" + cn + "生效？（留空＝开战立即生效）", UiTheme.Small);
            UiTheme.Fill(new Rect(win.x + 24f, win.y + 82f, win.width - 48f, 1f), new Color(0.35f, 0.28f, 0.20f, 0.35f));

            // 旧 4.29.47 误把「境界 / 中毒 / 麻痹」快捷按钮放进了这个通用条件弹窗。
            // 这些是自制编辑器的新条件入口：放回「自制内容」窗口；这里恢复原来的精简预设。
            string[] tpres = { "立即", "血量<50%", "血量<30%", "气力<50%", "气力<30%", "气力<20%", "第3回合", "第5回合", "每回合", "未受伤", "只生效一次", "只一次+血量<50%", "只一次+气力<50%" };
            string[] tvals = { "", "hp<50", "hp<30", "mp<50", "mp<30", "mp<20", "round>=3", "round>=5", "each", "safe", "once", "once+hp<50", "once+mp<50" };
            string[] fpres = { "我方气>对面", "我方血>对面", "对面血<50%", "对面血<30%", "对面气<30%", "对面境界二+" };
            string[] fvals = { "mp>foemp", "hp>foehp", "foehp<50", "foehp<30", "foemp<30", "foerealm>=2" };
            string[] epres = { "不失效", "血量<30%", "血量<10%", "气力<30%", "气力<10%", "第5回合", "第8回合", "受伤时", "对面血<30%", "对面气<30%" };
            string[] evals = { "", "hp<30", "hp<10", "mp<30", "mp<10", "round>=5", "round>=8", "hurt", "foehp<30", "foemp<30" };

            float btnY = win.yMax - 56f;
            float bodyTop = win.y + 94f;
            Rect body = new Rect(win.x + 12f, bodyTop, win.width - 24f, Mathf.Max(80f, btnY - 12f - bodyTop));
            float scrollW = 24f;
            float viewW = body.width - scrollW;
            float pad = 20f;
            float cw = Mathf.Max(200f, viewW - pad * 2f);
            int rT = CondChipRows(cw, tpres);
            int rF = CondChipRows(cw, fpres);
            int rE = CondChipRows(cw, epres);
            string quick = "英文速查：hp=血量% · mp=气力% · hpv/mpv=当前绝对值 · maxhp/maxmp=上限 · realm=境界 · round=回合\n"
                + "hurt=本回合受伤 · safe=本回合未受伤 · poison=中毒值 · para=麻痹值 · atk=攻击 · def=防御 · wdmg=暗器伤害 · udmg=绝招伤害\n"
                + "foehp/foemp/foerealm=对手血量%/气力%/境界；其它指标前加 foe 即看对手。\n"
                + "比较：< 小于，> 大于，>= 至少，<= 至多，= 或 == 相等。且用 & 或 &&；或用 | 或 ||；先 & 后 |，不支持括号和取反。\n"
                + "触发：once=只一次 · every3=每3回合 · while+条件=持续生效（不满足就移除）。失效：after3 / hold3=获得后3回合。\n"
                + "例：hp<50&round>=3|hurt、mp>foemp、once+hp<30、every3+hp<50。完整词典见「自制… → 教程」。";
            float quickH = UiTheme.SmallWrap.CalcHeight(new GUIContent(quick), cw - 24f);
            float contentH = 12f + 30f + 22f + 40f + rT * 34f + 6f + 24f + rF * 34f + 6f + 36f + 36f + 46f
                + 18f + 30f + 22f + 40f + rE * 34f + 30f + 36f + 28f + 18f + 30f + quickH + 24f + 18f;

            _condHelpScroll = GUI.BeginScrollView(body, _condHelpScroll, new Rect(0f, 0f, viewW, contentH));
            float y = 12f;

            // ① 生效条件：固定间距和层级，内容超出时可整体滚动，不再互相压住。
            GUI.Label(new Rect(pad, y, cw, 28f), "① 什么时候生效", UiTheme.SubTitle);
            y += 30f;
            GUI.Label(new Rect(pad, y, cw, 22f), "留空＝开战立即生效；填条件＝条件成立时才挂上。点下方预设可快速填入，也可直接手写。", UiTheme.Small);
            y += 22f;
            _condTrigger = GUI.TextField(new Rect(pad, y, cw, 34f), _condTrigger ?? "", UiTheme.Field);
            y += 40f;
            DrawCondChips(pad, y, cw, 0f, 1f, tpres, tvals, _condTrigger,
                delegate (string v) { _condTrigger = v; });
            y += rT * 34f + 6f;

            GUI.Label(new Rect(pad, y, cw, 22f), "对手条件（点一下追加；已有条件自动用 & 连接）", UiTheme.Small);
            y += 24f;
            DrawCondChips(pad, y, cw, 0f, 1f, fpres, fvals, "",
                delegate (string v)
                {
                    if ((_condTrigger ?? "").IndexOf(v, StringComparison.Ordinal) < 0)
                        _condTrigger = CondAppend(_condTrigger, v);
                });
            y += rF * 34f + 6f;

            if (UiTheme.Btn(new Rect(pad, y, cw, 30f),
                _condHold ? "持续生效：开（条件不满足就移除）" : "持续生效：关（只在那一时刻挂一次）",
                _condHold ? UiTheme.ButtonOn : UiTheme.Button))
                _condHold = !_condHold;
            y += 36f;

            float smallBtnW = Mathf.Min(250f, Mathf.Max(150f, cw * 0.38f));
            float everyLabelW = Mathf.Max(80f, cw - 58f - smallBtnW - 14f);
            GUI.Label(new Rect(pad, y + 4f, 44f, 22f), "每隔", UiTheme.Small);
            _condEveryX = GUI.TextField(new Rect(pad + 44f, y, 54f, 30f), _condEveryX ?? "", UiTheme.Field);
            GUI.Label(new Rect(pad + 106f, y + 4f, everyLabelW, 22f),
                _condKind == "p" ? "回合再补一个（叠加）" : "回合重新生效一次", UiTheme.Small);
            if (UiTheme.Btn(new Rect(pad + cw - smallBtnW, y, smallBtnW, 30f),
                _condKind == "p" ? "设为每X回合补一个" : "设为每隔X回合生效", UiTheme.Button))
                _condTrigger = "every" + CondX(_condEveryX, 3);
            y += 36f;
            GUI.Label(new Rect(pad, y, cw, 40f),
                _condKind == "p"
                    ? "every3＝第3、6、9…回合各补一份（可叠加，最多9份）；也可写 every3+条件。"
                    : "every3＝第3、6、9…回合重新生效一次（已在身上则跳过）；也可写 every3+hp<50。", UiTheme.SmallWrap);
            y += 46f;

            UiTheme.Fill(new Rect(pad, y, cw, 1f), new Color(0.35f, 0.28f, 0.20f, 0.25f));
            y += 18f;

            // ② 失效条件。
            GUI.Label(new Rect(pad, y, cw, 28f), "② 什么时候失效（可选）", UiTheme.SubTitle);
            y += 30f;
            GUI.Label(new Rect(pad, y, cw, 22f), "满足条件后自动移除；留空＝不因条件失效。也可用下方「获得后X回合」设置定时失效。", UiTheme.Small);
            y += 22f;
            _condExpire = GUI.TextField(new Rect(pad, y, cw, 34f), _condExpire ?? "", UiTheme.Field);
            y += 40f;
            DrawCondChips(pad, y, cw, 0f, 1f, epres, evals, _condExpire,
                delegate (string v) { _condExpire = v; });
            y += rE * 34f + 6f;
            GUI.Label(new Rect(pad, y, cw, 24f), "「获得后X回合」从第一次获得算起；已存在的每一份分别计时。", UiTheme.Small);
            y += 30f;

            GUI.Label(new Rect(pad, y + 4f, 56f, 22f), "获得后", UiTheme.Small);
            _condAfterX = GUI.TextField(new Rect(pad + 56f, y, 54f, 30f), _condAfterX ?? "", UiTheme.Field);
            GUI.Label(new Rect(pad + 118f, y + 4f, 120f, 22f), "回合自动失效", UiTheme.Small);
            if (UiTheme.Btn(new Rect(pad + 246f, y, Mathf.Min(240f, cw - 246f), 30f), "设为获得后X回合失效", UiTheme.Button))
                _condExpire = "after" + CondX(_condAfterX, 2);
            y += 36f;
            GUI.Label(new Rect(pad, y, cw, 24f), "也可直接输入 after3 / hold3 / 3回合后；期间被消耗或移除后重新计时（连战每场重算）。", UiTheme.Small);
            y += 28f;

            UiTheme.Fill(new Rect(pad, y, cw, 1f), new Color(0.35f, 0.28f, 0.20f, 0.25f));
            y += 18f;
            GUI.Label(new Rect(pad, y, cw, 28f), "③ 英文与写法速查", UiTheme.SubTitle);
            y += 30f;
            UiTheme.Fill(new Rect(pad, y, cw, quickH + 24f), new Color(0.2f, 0.15f, 0.10f, 0.08f));
            GUI.Label(new Rect(pad + 12f, y + 12f, cw - 24f, quickH), quick, UiTheme.SmallWrap);
            y += quickH + 24f + 18f;

            GUI.EndScrollView();
            ScrollWheelFallback(body, ref _condHelpScroll, contentH);

            // 底部操作栏固定在滚动区域外；各处宽度由窗口宽度算出，不重叠。
            float saveW = 200f;
            float cancelW = 140f;
            Rect saveR = new Rect(win.x + 24f, btnY, saveW, 42f);
            Rect cancelR = new Rect(win.xMax - 24f - cancelW, btnY, cancelW, 42f);
            float midX = saveR.xMax + 12f;
            float midW = Mathf.Max(110f, (cancelR.x - 12f - midX - 12f) * 0.5f);
            Rect teamR = new Rect(midX, btnY, midW, 42f);
            Rect copyR = new Rect(midX + midW + 12f, btnY, midW, 42f);
            if (UiTheme.Btn(saveR, "保存", UiTheme.ButtonOn))
            {
                // 4.23.80：把「持续生效」折算逻辑抽到 NormCondTrigger，套用到全队时用同一套规则
                string tr = NormCondTrigger();
                string ex = (_condExpire ?? "").Trim();
                // 4.23.81：以前 trigs / exps 为 null 时一律回落到词条词典，助战条件会被写到词条那一侧。
                var trigs = _condKind == "p" ? _condBuild.SupportTriggers : _condBuild.SpecialTriggers;
                var exps = _condKind == "p" ? _condBuild.SupportExpires : _condBuild.SpecialExpires;
                if (trigs == null)
                {
                    trigs = new Dictionary<string, string>();
                    if (_condKind == "p") _condBuild.SupportTriggers = trigs; else _condBuild.SpecialTriggers = trigs;
                }
                if (exps == null)
                {
                    exps = new Dictionary<string, string>();
                    if (_condKind == "p") _condBuild.SupportExpires = exps; else _condBuild.SpecialExpires = exps;
                }
                if (!string.IsNullOrEmpty(_condKey))
                {
                    if (string.IsNullOrWhiteSpace(tr)) trigs.Remove(_condKey);
                    else trigs[_condKey] = tr;
                    if (string.IsNullOrWhiteSpace(ex)) exps.Remove(_condKey);
                    else exps[_condKey] = ex;
                    // 4.23.60：记下这条效果挂给谁（对方 / 自己）。
                    var foes = _condKind == "p" ? _condBuild.SupportFoe : _condBuild.SpecialFoe;
                    if (foes != null)
                    {
                        // 4.23.61：留空＝开战立即挂给对方，也是合法配置，不能因为条件为空就丢掉这个标记。
                        if (_condFoe) foes.Add(_condKey);
                        else foes.Remove(_condKey);
                    }
                }
                _condBuild = null;
                MarkDirty();
            }
            if (UiTheme.Btn(cancelR, "取消", UiTheme.Button))
                _condBuild = null;
            if (UiTheme.Btn(teamR, "\u2060套用到全队", UiTheme.Button))
            {
                ApplyCondToTeam();
                ArenaRuntime.ConfigStatus = "条件已写进全队（还在内存里；把队伍存成预设 / 槽位后才会写进文件）";
            }
            if (UiTheme.Btn(copyR, _condKind == "p" ? "\u2060复制到词条" : "\u2060复制到助战", UiTheme.Button))
            {
                CopyCondToOtherKind();
                ArenaRuntime.ConfigStatus = "条件已复制到另一个位置（记得把这个角色存成预设 / 槽位，才会写进文件）";
            }
        }

        // ------------------------------------------------------------------
        //  4.23.80：配置体检窗口
        // ------------------------------------------------------------------

        /// <summary>4.23.80：跑一遍体检并打开窗口。</summary>
        private static void OpenConditionCheck()
        {
            _checkLines = ArenaRuntime.AuditConditions();
            BuildCheckRows();
            _checkOpen = true;
            _checkScroll = Vector2.zero;
            ArenaRuntime.ConfigStatus = _checkLines.Count == 0
                ? "\u2060配置体检：没发现问题（词条 / 助战的条件都认得）"
                : "\u2060配置体检：发现 " + _checkLines.Count + " 处可疑设置";
            if (_checkLines.Count > 0)
                Plugin.Log.LogWarning("[cond] audit found " + _checkLines.Count + " problem(s)");
            else
                Plugin.Log.LogInfo("[cond] audit clean");
        }

        /// <summary>4.23.80：把长句按 40 字切行，避免窗口里换行把行高挤乱。</summary>
        private static void BuildCheckRows()
        {
            _checkRows.Clear();
            for (int i = 0; i < _checkLines.Count; i++)
            {
                string s = (i + 1) + ". " + (_checkLines[i] ?? "");
                while (s.Length > 40)
                {
                    _checkRows.Add(s.Substring(0, 40));
                    s = "   " + s.Substring(40);
                }
                _checkRows.Add(s);
                _checkRows.Add("");
            }
        }

        private static void DrawConditionCheck(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.07f, 0.07f, 0.08f, 1f));
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.35f));
            float w = Mathf.Min(700f, vw - 60f);
            float h = Mathf.Min(520f, vh - 40f);
            var win = UiTheme.Place(vw, vh, w, h, "condcheck");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "condcheck");
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 10f, win.width - 40f, 34f), "配置体检", UiTheme.Title);
            UiTheme.LabelFit(new Rect(win.x + 20f, win.y + 48f, win.width - 40f, 24f),
                _checkLines.Count == 0
                    ? "没发现问题：词条 / 助战的条件写法都认得。"
                    : "发现 " + _checkLines.Count + " 处可疑设置（只提示，不会自动改配置）：",
                UiTheme.SubTitle);
            Rect box = new Rect(win.x + 20f, win.y + 78f, win.width - 40f, h - 78f - 70f);
            UiTheme.Fill(box, new Color(0f, 0f, 0f, 0.26f));
            if (_checkLines.Count == 0)
            {
                UiTheme.LabelFit(new Rect(box.x + 8f, box.y + 8f, box.width - 16f, 22f),
                    "条件、失效写法都认得，也没有挂在已删效果上的条件。", UiTheme.Hint);
            }
            else
            {
                var view = new Rect(0f, 0f, box.width - 18f, Mathf.Max(box.height, _checkRows.Count * 16f + 6f));
                _checkScroll = GUI.BeginScrollView(box, _checkScroll, view);
                for (int i = 0; i < _checkRows.Count; i++)
                    GUI.Label(new Rect(4f, i * 16f + 2f, view.width - 8f, 16f), _checkRows[i], UiTheme.Small);
                GUI.EndScrollView();
            }
            if (UiTheme.Btn(new Rect(win.x + 20f, win.yMax - 50f, 150f, 34f), "重新检查", UiTheme.Button))
                OpenConditionCheck();
            if (UiTheme.Btn(new Rect(win.xMax - 170f, win.yMax - 50f, 150f, 34f), "关闭", UiTheme.Button))
                _checkOpen = false;
        }
        // ------------------------------------------------------------------
        //  4.23.80：条件「套用到全队 / 复制到另一个位置」
        // ------------------------------------------------------------------

        /// <summary>4.23.80：把「持续生效」开关折算成实际触发写法（与保存时同一套规则）。</summary>
        private static string NormCondTrigger()
        {
            string tr = (_condTrigger ?? "").Trim();
            if (_condHold)
            {
                string lowTr = tr.ToLowerInvariant();
                bool plain = tr.Length > 0 && !lowTr.StartsWith("once") && !lowTr.StartsWith("every");
                if (plain && !ArenaRuntime.ParseTrigger(tr).hold) tr = "while+" + tr;
            }
            else
            {
                if (ArenaRuntime.ParseTrigger(tr).hold) tr = (ArenaRuntime.ParseTrigger(tr).expr ?? "").Trim();
            }
            return tr;
        }

        /// <summary>4.23.80：这个角色身上有没有这个效果（词条含角色自带词条）。</summary>
        private static bool HasEffect(FighterBuild t, string key, bool support)
        {
            if (t == null || string.IsNullOrEmpty(key)) return false;
            if (support) return t.Supports != null && t.Supports.Contains(key);
            if (t.Specials != null && t.Specials.Contains(key)) return true;
            var ch = ArenaData.GetCharacter(t.CharId);
            return ch != null && ch.DefaultSpecials != null && ch.DefaultSpecials.Contains(key);
        }

        /// <summary>4.23.80：把一条条件写进指定角色（空字符串 = 清掉）。</summary>
        private static void WriteCondTo(FighterBuild t, string key, bool support, string tr, string ex, bool foe)
        {
            if (t == null || string.IsNullOrEmpty(key)) return;
            var trigs = support ? t.SupportTriggers : t.SpecialTriggers;
            var exps = support ? t.SupportExpires : t.SpecialExpires;
            var foes = support ? t.SupportFoe : t.SpecialFoe;
            if (trigs == null) { trigs = new Dictionary<string, string>(); if (support) t.SupportTriggers = trigs; else t.SpecialTriggers = trigs; }
            if (exps == null) { exps = new Dictionary<string, string>(); if (support) t.SupportExpires = exps; else t.SpecialExpires = exps; }
            if (foes == null) { foes = new HashSet<string>(); if (support) t.SupportFoe = foes; else t.SpecialFoe = foes; }
            if (tr.Length > 0) trigs[key] = tr; else trigs.Remove(key);
            if (ex.Length > 0) exps[key] = ex; else exps.Remove(key);
            // 4.23.81：与「保存」保持一致 —— 条件留空但选了「挂给对方」也要保留标记，否则套用到全队会把这家的对挂标记清掉
            if (foe) foes.Add(key); else foes.Remove(key);
        }

        /// <summary>4.23.80：这个角色属于哪一队（没有编队时返回 null）。</summary>
        private static List<FighterBuild> LineOf(FighterBuild b)
        {
            if (b == null) return null;
            var l = ArenaRuntime.ChainLeft;
            if (l != null && l.Contains(b)) return l;
            var r = ArenaRuntime.ChainRight;
            if (r != null && r.Contains(b)) return r;
            return null;
        }

        /// <summary>4.23.80：把当前填的条件套用到这个角色所在队伍里所有带该效果的人。</summary>
        private static void ApplyCondToTeam()
        {
            var b = _condBuild;
            if (b == null) return;
            string key = _condKey ?? "";
            bool support = _condKind == "p";
            if (!HasEffect(b, key, support))
            {
                ArenaRuntime.ConfigStatus = "\u2060先给这个角色装上「" + key + "」再套用到全队";
                return;
            }
            string tr = NormCondTrigger();
            string ex = (_condExpire ?? "").Trim();
            var line = LineOf(b);
            int n = 0;
            int skip = 0;
            if (line != null)
            {
                for (int i = 0; i < line.Count; i++)
                {
                    var t = line[i];
                    if (t == null) continue;
                    if (!HasEffect(t, key, support)) { skip++; continue; }
                    WriteCondTo(t, key, support, tr, ex, _condFoe);
                    n++;
                }
            }
            if (n == 0)
            {
                WriteCondTo(b, key, support, tr, ex, _condFoe);
                n = 1;
            }
            MarkDirty();
            ArenaRuntime.ConfigStatus = "\u2060已套用到全队：" + n + " 人写上了「" + (tr.Length > 0 ? tr : "无条件") + (ex.Length > 0 ? " / " + ex : "") + "」"
                + (skip > 0 ? "；" + skip + " 人身上没这个效果，跳过" : "");
            Plugin.Log.LogInfo("[cond] apply team key=" + key + " support=" + support + " hit=" + n + " skip=" + skip + " tr=" + tr + " ex=" + ex);
        }

        /// <summary>4.23.80：把当前填的条件复制到本角色的「词条 / 助战」另一侧（同名效果）。</summary>
        private static void CopyCondToOtherKind()
        {
            var b = _condBuild;
            if (b == null) return;
            string key = _condKey ?? "";
            bool fromSupport = _condKind == "p";
            bool toSupport = !fromSupport;
            if (!HasEffect(b, key, toSupport))
            {
                ArenaRuntime.ConfigStatus = "\u2060这个角色身上没有对应的" + (toSupport ? "助战" : "词条") + "「" + key + "」，先装上再复制";
                return;
            }
            string tr = NormCondTrigger();
            string ex = (_condExpire ?? "").Trim();
            WriteCondTo(b, key, toSupport, tr, ex, _condFoe);
            MarkDirty();
            ArenaRuntime.ConfigStatus = "\u2060已复制到本角色的" + (toSupport ? "助战" : "词条") + "「" + key + "」（已经写在内存里）";
            Plugin.Log.LogInfo("[cond] copy key=" + key + " -> " + (toSupport ? "support" : "special") + " tr=" + tr + " ex=" + ex);
        }

        /// <summary>读取「每隔 / 获得后」输入框里的回合数（1~99，非法时用默认值）。</summary>
        private static int CondX(string text, int dflt)
        {
            int v;
            if (!int.TryParse((text ?? "").Trim(), out v)) v = dflt;
            return Mathf.Clamp(v, 1, 99);
        }

        private static string ExpireLabel(int v)
        {
            if (v == 0) return "失效：无";
            if (v >= 200) return "失效：气力≤" + (v - 200) + "%";
            if (v > 0) return "失效：血量≤" + v + "%";
            return "失效：第" + (-v) + "回合";
        }

        private static int NextExpire(int v)
        {
            switch (v)
            {
                case 0: return 50;
                case 50: return 25;
                case 25: return 10;
                case 10: return 230;
                case 230: return -3;
                case -3: return -5;
                case -5: return -8;
                default: return 0;
            }
        }

        private static void DrawSpecialList(Rect rect, FighterBuild build, SideView view, string search)
        {
            // 4.29.19：改完自定义内容 JSON 回来，这里当场重读一遍并让列表缓存失效（不用重启游戏）。
            if (ArenaData.ReloadIfChanged()) MarkDirty();
            var cdef = ArenaData.GetCharacter(build.CharId)?.DefaultSpecials ?? new List<string>();
            var list = ListCached<SpecialInfo>("specials", BuildCacheId(build) + "|" + search + "|" + view.Filter, () =>
                ArenaData.Specials.Where(x =>
                    (string.IsNullOrEmpty(search) || Match(x.Name, search) || Match(x.Desc, search) || Match(x.Key, search))
                    && (view.Filter == 0 || build.Specials.Contains(x.Key) || cdef.Contains(x.Key)))
                .OrderBy(x => build.Specials.Contains(x.Key) ? 0 : (cdef.Contains(x.Key) ? 1 : 2))
                .ThenBy(x => x.Name, System.StringComparer.Ordinal)
                .ToList());
            float rowH = 46f;
            float contentH = Mathf.Max(rect.height, list.Count * rowH + 4f);
            ScrollWheelFallback(rect, ref view.Scroll, contentH);
            view.Scroll = GUI.BeginScrollView(rect, view.Scroll, new Rect(0, 0, rect.width - 20f, contentH));
            int first = Mathf.Max(0, Mathf.FloorToInt(view.Scroll.y / rowH) - 1);
            int last = Mathf.Min(list.Count - 1, first + Mathf.CeilToInt(rect.height / rowH) + 2);
            for (int i = first; i <= last; i++)
            {
                var sp = list[i];
                var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                bool on = build.Specials.Contains(sp.Key);
                bool isDefault = cdef.Contains(sp.Key);
                bool defaultOn = isDefault && !build.DisabledSpecials.Contains(sp.Key);
                bool selected = on || defaultOn;
                int selCount = 0;
                foreach (var k0 in build.Specials) if (k0 == sp.Key) selCount++;
                UiTheme.Fill(r, selected ? new Color(0.93f, 0.86f, 0.68f, 0.55f) : new Color(0.98f, 0.97f, 0.93f, 0.35f));
                // 控件从左往右顺排：自带先给「移除 / 恢复」，可叠加的再给「＋1 / −」，
                // 这样「自带」的词条也能再叠一份（旧版自带行只有移除按钮，叠不了）。
                float ctlEnd = r.x + 6f;
                if (isDefault)
                {
                    if (UiTheme.Btn(new Rect(ctlEnd, r.y + 8f, 50f, 26f), defaultOn ? "⁠移除" : "⁠恢复",
                            defaultOn ? UiTheme.Button : UiTheme.ButtonOn))
                    {
                        if (defaultOn) { if (!build.DisabledSpecials.Contains(sp.Key)) build.DisabledSpecials.Add(sp.Key); }
                        else build.DisabledSpecials.Remove(sp.Key);
                    ArenaData.PruneConditions(build);
                        MarkDirty();
                    }
                    ctlEnd += 56f;
                }
                int total = selCount + (defaultOn ? 1 : 0);
                if (sp.Repeatable)
                {
                    // 可叠加词条：手选几份就加几份，「−」退一份
                    int copyLimit = ArenaData.SpecialCopyLimit(sp.Key);
                    string label = selCount <= 0 ? (isDefault ? "＋1" : "选择")
                        : (selCount >= copyLimit ? "已满 ×" + total : "＋1 ×" + total);
                    if (UiTheme.Btn(new Rect(ctlEnd, r.y + 8f, 66f, 26f), label,
                            (selCount > 0 || isDefault) ? UiTheme.ButtonOn : UiTheme.Button))
                    {
                        if (selCount >= copyLimit)
                            ArenaRuntime.ConfigStatus = "「" + sp.Name + "」最多 " + copyLimit + " 份";
                        else if (build.Specials.Count < ArenaRuntime.MaxSpecials) build.Specials.Add(sp.Key);
                        else ArenaRuntime.ConfigStatus = "词条已达上限（" + ArenaRuntime.MaxSpecials + " 条）";
                    ArenaData.PruneConditions(build);
                        MarkDirty();
                    }
                    ctlEnd += 72f;
                    if (selCount > 0 && UiTheme.Btn(new Rect(ctlEnd, r.y + 8f, 26f, 26f), "⁠−", UiTheme.Button))
                    {
                        build.Specials.Remove(sp.Key);
                    ArenaData.PruneConditions(build);
                        MarkDirty();
                    }
                    if (selCount > 0) ctlEnd += 32f;
                }
                else if (!isDefault)
                {
                    if (UiTheme.Btn(new Rect(ctlEnd, r.y + 8f, 66f, 26f), on ? "⁠已选" : "⁠选择", on ? UiTheme.ButtonOn : UiTheme.Button))
                    {
                        if (on) build.Specials.Remove(sp.Key);
                        else if (build.Specials.Count < ArenaRuntime.MaxSpecials) build.Specials.Add(sp.Key);
                        else ArenaRuntime.ConfigStatus = "词条已达上限（" + ArenaRuntime.MaxSpecials + " 条）";
                    ArenaData.PruneConditions(build);
                        MarkDirty();
                    }
                    ctlEnd += 72f;
                }
                string nameText = ArenaData.OriginTag(sp.Origin) + " " + sp.Name;
                if (isDefault) nameText += "⁠　•自带";
                if (total > 1) nameText += "⁠　×" + total + " 份";
                if (sp.Repeatable) nameText += "⁠　•可叠加";
                float lx = ctlEnd + 4f;
                float lw = Mathf.Max(80f, r.xMax - 206f - 4f - lx);
                GUI.Label(new Rect(lx, r.y + 4f, lw, 20f), nameText, UiTheme.Label);
                GUI.Label(new Rect(lx, r.y + 23f, lw, 18f),
                    Trim(sp.Desc, Mathf.Max(20, Mathf.FloorToInt((lw - 20f) / 13f))), UiTheme.Small);
                DetailHotspot(new Rect(lx, r.y + 4f, lw, 38f), nameText, sp.Desc);
                if (isDefault ? defaultOn : on)
                {
                    build.SpecialTriggers.TryGetValue(sp.Key, out var cv);
                    build.SpecialExpires.TryGetValue(sp.Key, out var ev);
                    bool cfoe = build.SpecialFoe != null && build.SpecialFoe.Contains(sp.Key);
                    string ccond = (!string.IsNullOrEmpty(cv) || !string.IsNullOrEmpty(ev))
                        ? "条件：" + ArenaRuntime.CondText(cv) + (string.IsNullOrEmpty(ev) ? "" : " / " + ArenaRuntime.ExpireText(ev))
                        : null;
                    string clabel = cfoe ? "对对方 · " + (ccond == null ? "立即挂上" : ccond) : (ccond ?? "条件设置");
                    if (UiTheme.Btn(new Rect(r.xMax - 200f, r.y + 8f, 188f, 26f), clabel, UiTheme.Button))
                    {
                        _condBuild = build;
                        _condKind = "s";
                        _condKey = sp.Key;
                        _condTrigger = cv ?? "";
                        _condExpire = ev ?? "";
                        _condEveryX = ArenaRuntime.EveryValue(cv, 3).ToString();
                        _condAfterX = ArenaRuntime.AfterValue(ev, 2).ToString();
                        _condFoe = build.SpecialFoe != null && build.SpecialFoe.Contains(sp.Key);
                        _condHelpScroll = Vector2.zero;
                        // 4.23.65：持续条件在输入框里只显示条件本身，勾选状态单独记。
                        var cSpec = ArenaRuntime.ParseTrigger(cv);
                        _condHold = cSpec.hold;
                        _condTrigger = cSpec.hold ? (cSpec.expr ?? "") : (cv ?? "");
                    }
                }
            }
            GUI.EndScrollView();
        }

        private static readonly Dictionary<BookInfo, Dictionary<int, string[]>> BookLines =
            new Dictionary<BookInfo, Dictionary<int, string[]>>();
        private static int _bookDataVersion = -1;

        private static string[] BookPreviewLines(BookInfo book, int level)
        {
            if (_bookDataVersion != ArenaData.CustomVersion || BookLines.Count > 512)
            {
                BookLines.Clear();
                _bookDataVersion = ArenaData.CustomVersion;
            }
            if (!BookLines.TryGetValue(book, out var levels))
                BookLines[book] = levels = new Dictionary<int, string[]>();
            if (!levels.TryGetValue(level, out var lines))
                levels[level] = lines = ArenaData.BookPreview(book, level);
            return lines;
        }

        // 4.29.32：以前只留一个槽，左右两栏交替调用时每帧都重算两次 —— 改成按 build 分槽
        private static readonly Dictionary<string, Dictionary<string, int>> _grantedCache
            = new Dictionary<string, Dictionary<string, int>>();

        /// <summary>书本授予的天赋（含等级）：按「配置版本号 + build 实例」缓存，避免每帧重算。</summary>
        private static Dictionary<string, int> CachedGrantedTalents(FighterBuild build)
        {
            string key = _uiVersion + "|" + ArenaData.CustomVersion + "|" + ArenaRuntime.MaxTalentSlots + "|"
                + (build == null ? "-" : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(build).ToString());
            Dictionary<string, int> hit;
            if (_grantedCache.TryGetValue(key, out hit) && hit != null) return hit;
            var made = GrantedTalents(build);
            if (_grantedCache.Count > 8) _grantedCache.Clear();
            _grantedCache[key] = made;
            return made;
        }

        private static Dictionary<string, int> GrantedTalents(FighterBuild build)
        {
            var gifts = new Dictionary<string, int>();
            ArenaData.ActiveTalents(build, null, gifts);
            return gifts;
        }

                private static void SetTalent(FighterBuild build, TalentInfo t, int level)
        {
            // 4.23.94：与 SetBook 一致地钳住上限，否则「+」能点到 Lv 4/3。
            if (t != null && t.MaxLevel > 0) level = Mathf.Clamp(level, 0, t.MaxLevel);
            else if (level < 0) level = 0;
            bool isDefault = ArenaData.GetCharacter(build.CharId)?.Stat?.TalentItems?.Any(x => x?.Data != null && x.Data.Id == t.Id) ?? false;
            if (level <= 0)
            {
                build.Talents.Remove(t.Id);
                if ((isDefault || CachedGrantedTalents(build).ContainsKey(t.Id)) && !build.DisabledTalents.Contains(t.Id)) build.DisabledTalents.Add(t.Id);
            }
            else
            {
                build.Talents[t.Id] = level;
                build.DisabledTalents.Remove(t.Id);
            }
            MarkDirty();
        }

        private static void SetBook(FighterBuild build, BookInfo b, int level)
        {
            level = Mathf.Clamp(level, 0, b.MaxLevel);
            if (level <= 0) build.Books.Remove(b.Id);
            else build.Books[b.Id] = level;
            MarkDirty();
        }

        // 列表缓存：OnGUI 每帧都会重新筛选/排序，天赋/秘笈/助战/词条各有上百条，
        // 用 (版本号 + 角色 + 搜索词 + 筛选) 做键，编辑时 MarkDirty() 会推进版本号。
        // 4.29.32：以前只按 kind 留一个槽，左右两栏同页签时签名来回交替、缓存永远 miss。
        // 改成按完整键（kind|版本号|签名）分槽，槽数超过上限就整体清空。
        private static readonly Dictionary<string, object> _listCache = new Dictionary<string, object>();

        /// <summary>4.23.94：列表缓存的签名要带 build 身份 —— 左右同一个人物时，
        /// 只拼 CharId 会让右侧列表直接命中左侧的缓存（显示对方的数据）。</summary>
        private static string BuildCacheId(FighterBuild build)
        {
            if (build == null) return "-";
            return build.CharId + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(build);
        }

        private static List<T> ListCached<T>(string kind, string signature, Func<List<T>> make) where T : class
        {
            string key = kind + "|" + _uiVersion + "|" + ArenaData.CustomVersion + "|" + (signature ?? "");
            object cached;
            if (_listCache.TryGetValue(key, out cached) && cached is List<T> hit) return hit;
            var list = make();
            if (_listCache.Count > 32) _listCache.Clear();
            _listCache[key] = list;
            return list;
        }

        /// <summary>4.23.94：当前是否有输入框占着键盘（输入法还在拼 / TextField 有焦点）。
        /// 快捷键要先让路，否则打字会误触「重建阵容」「回车开赛」。</summary>
        private static bool TextInputFocused()
        {
            if (NetChat.Typing) return true;   // 4.29.3：聊天框正在打字，快捷键让路
            if (UnityEngine.Input.compositionString.Length > 0) return true;
            return GUIUtility.keyboardControl != 0;
        }

        public static void MarkDirty()
        {
            _previewDirty = true;
            _nextPreviewTime = 0f;
            _uiVersion++;          // 列表缓存（筛选/排序结果）失效
        }

        private static int _uiVersion;

        /// <summary>
        /// 进出竞技场时复位全部界面状态：搜索词、滚动位置、弹窗开关、条件编辑目标等。
        /// 否则上次留下的搜索词/弹窗会带到下一场，看起来像「列表空了」或「窗口打不开」。
        /// </summary>
        public static void ResetUiState()
        {
            _uiPanel = false;
            _statsPanel = false; _statsScroll = Vector2.zero;
            _matchReportOpen = false; _matchReportScroll = Vector2.zero;
            _musicPicker = false; _musicScroll = Vector2.zero;
            _scenePicker = false; _sceneScroll = Vector2.zero;
            _inspectScrollL = Vector2.zero; _inspectScrollR = Vector2.zero;
            _statSide = false;
            _sceneThumbsRequested = false;
            _exitConfirm = false;
            _tournamentSetup = false;
            _tourSlot = -1;
            _teamScroll = Vector2.zero;
            _squadTeam = -1;
            _setupTreeView = false;
            _previewEngine = null;
            _previewSig = "";
            _queueTarget = -1; _queueScroll = Vector2.zero;
            _matchupWindow = false; _matchupName = ""; _matchupScroll = Vector2.zero;
            _savedScroll = Vector2.zero;
            _pickerSide = -1;
            _overlayClosedAt = -1f;
            _overlayWasOpen = false;
            _cfgModalClosedAt = -1f;
            _cfgModalWasOpen = false;
            _pickerSearch = "";
            _pickerScroll = Vector2.zero;
            _pickerFocused = false;
            _pickerSortKey = null;
            _condBuild = null;
            _condKey = null;
            _condTrigger = "";
            _condExpire = "";
            _condEveryX = "3";
            _condAfterX = "2";
            _condFoe = false;
            _condHold = false;
            _checkOpen = false;
            _checkScroll = Vector2.zero;
            _checkLines.Clear();
            _checkRows.Clear();
            _auditDone = false;
            _saveNameFor = null;
            _saveNameText = "";
            // 4.23.94：预设窗 / 规则面板 / 雷达窗也是界面状态，进场不复位会「自己冒出来」。
            _presetWindow = false;
            _presetTab = 0;
            _customWindow = false;   // 4.29.23：自制编辑器也是界面状态
            _customPickMode = 0;
            _rulesPanel = false;
            _radarOpen = false;
            _netPanel = false;
            NetGlue.PauseBrowse();
            _confirmIndex = -1;
            _confirmTime = 0f;
            _draggingBar = false;
            _draggingExpand = false;
            _draggingPauseWidget = false;
            _hoverSide = -1;
            _leftView = new SideView();
            _rightView = new SideView();
            _uiVersion++;
        }

        private static void RandomizeBuilds()
        {
            var rnd = new System.Random();
            ArenaRuntime.LeftBuild = RandomBuild(rnd);
            ArenaRuntime.RightBuild = RandomBuild(rnd);
            MarkDirty();
        }

        private static FighterBuild RandomBuild(System.Random rnd)
        {
            var pool = ArenaData.Characters.Where(c => c.Key != ArenaData.PlayerKey).ToList();
            if (pool.Count == 0) pool = ArenaData.Characters;
            if (pool.Count == 0) return null;
            var pick = pool[rnd.Next(pool.Count)];
            var build = ArenaData.NewBuild(pick.Key);
            int books = rnd.Next(0, 4);
            for (int i = 0; i < books; i++)
            {
                var b = ArenaData.Books[rnd.Next(ArenaData.Books.Count)];
                if (b.MaxLevel > 0) build.Books[b.Id] = rnd.Next(1, b.MaxLevel + 1);
            }
            int talents = rnd.Next(0, 4);
            for (int i = 0; i < talents; i++)
            {
                var t = ArenaData.Talents[rnd.Next(ArenaData.Talents.Count)];
                build.Talents[t.Id] = rnd.Next(1, t.MaxLevel + 1);
            }
            int supp = rnd.Next(0, 3);
            for (int i = 0; i < supp; i++)
            {
                var s = ArenaData.Supports[rnd.Next(ArenaData.Supports.Count)];
                if (!build.Supports.Contains(s.Key)) build.Supports.Add(s.Key);
            }
            return build;
        }

        // ------------------------------------------------------------------
        //  Character picker
        // ------------------------------------------------------------------
        private static string TournamentName(CharacterInfo c)
        {
            if (c == null) return "⁠（空）";
            return c.Name;
        }

        private static void DrawSaveNameDialog(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0.015f, 0.015f, 0.02f, 1f));
            var win = UiTheme.Place(vw, vh, 520f, 220f, "savename"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "savename");
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 16f, win.width - 40f, 36f), "⁠保存自定义人物", UiTheme.Title);
            GUI.Label(new Rect(win.x + 20f, win.y + 70f, 120f, 24f), "⁠名称", UiTheme.Label);
            var nameRect = new Rect(win.x + 90f, win.y + 68f, win.width - 220f, 30f);
            GUI.SetNextControlName("saveNameField");
            _saveNameText = GUI.TextField(nameRect, _saveNameText ?? "", UiTheme.Field);
            if (_saveNameFocusRequest)
            {
                GUI.FocusControl("saveNameField");
                _saveNameFocusRequest = false;
            }
            if (UiTheme.Btn(new Rect(win.x + win.width - 120f, win.y + 68f, 100f, 30f), "⁠粘贴", UiTheme.Button))
                _saveNameText = GUIUtility.systemCopyBuffer ?? "";
            if (UiTheme.Btn(new Rect(win.x + 90f, win.y + 150f, 150f, 40f), "⁠保存", UiTheme.ButtonOn))
            {
                bool ok = ArenaData.SaveCustomBuild(_saveNameFor, _saveNameText);
                ArenaRuntime.ConfigStatus = ok ? "⁠已保存人物设置"
                    : "⁠保存失败：名称为空或已达 100 个自定义配置";
                _saveNameFor = null;
                UnityEngine.Input.imeCompositionMode = UnityEngine.IMECompositionMode.Off;
            }
            if (UiTheme.Btn(new Rect(win.x + 270f, win.y + 150f, 150f, 40f), "⁠取消", UiTheme.Button))
            {
                _saveNameFor = null;
                UnityEngine.Input.imeCompositionMode = UnityEngine.IMECompositionMode.Off;
            }
        }

        private static Vector2 _teamScroll;
        private static int _squadTeam = -1;
        private static bool _setupTreeView;
        private static TournamentEngine _previewEngine;
        private static string _previewSig;
        private static int _queueTarget = -1;
        private static Vector2 _queueScroll;
        private static bool _matchupWindow;
        private static string _matchupName = "";
        private static Vector2 _matchupScroll;

        /// <summary>整场配置方案：保存/载入左右双方 + 场景/音乐/赛制/规模。</summary>
        private static void DrawMatchupWindow(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.07f, 0.07f, 0.08f, 1f));
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.35f));
            float w = Mathf.Min(720f, vw - 60f);
            float h = Mathf.Min(600f, vh - 60f);
            var win = UiTheme.Place(vw, vh, w, h, "matchup"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "matchup");
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, w - 140f, 34f), "⁠整场配置方案", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "⁠关闭", UiTheme.Button))
            {
                _matchupWindow = false;
                return;
            }

            GUI.Label(new Rect(win.x + 20f, win.y + 62f, 60f, 24f), "⁠名称", UiTheme.Small);
            _matchupName = GUI.TextField(new Rect(win.x + 78f, win.y + 58f, w - 350f, 28f), _matchupName ?? "", UiTheme.Field);
            if (UiTheme.Btn(new Rect(win.xMax - 262f, win.y + 58f, 110f, 30f), "⁠保存当前", UiTheme.ButtonOn))
                SaveCurrentMatchup();
            if (UiTheme.Btn(new Rect(win.xMax - 144f, win.y + 58f, 120f, 30f), "⁠清空名字", UiTheme.Button))
                _matchupName = "";
            if (UiTheme.Btn(new Rect(win.xMax - 262f, win.y + 92f, 110f, 28f), "⁠导出文本", UiTheme.Button))
                ExportMatchupText();
            if (UiTheme.Btn(new Rect(win.xMax - 144f, win.y + 92f, 120f, 28f), "⁠从剪贴板导入", UiTheme.Button))
                ImportMatchupText();

            // 4.23.2：头部两排按钮（名称/保存/清空 + 导出/导入）都要露出来，列表从 y+132 开始，底部留出说明文字
            var area = new Rect(win.x + 20f, win.y + 132f, w - 40f, h - 214f);
            float rowH = 66f;
            float contentH = Mathf.Max(area.height, ArenaData.Matchups.Count * rowH + 4f);
            ScrollWheelFallback(area, ref _matchupScroll, contentH);
            _matchupScroll = GUI.BeginScrollView(area, _matchupScroll, new Rect(0, 0, area.width - 20f, contentH));

            int loadIdx = -1, delIdx = -1;
            for (int i = 0; i < ArenaData.Matchups.Count; i++)
            {
                var mp = ArenaData.Matchups[i];
                if (mp == null) continue;
                var r = new Rect(0f, i * rowH, area.width - 20f, rowH - 4f);
                UiTheme.Fill(r, new Color(0.98f, 0.97f, 0.93f, 0.45f));
                GUI.Label(new Rect(r.x + 8f, r.y + 4f, r.width - 200f, 22f), "⁠" + mp.Name, UiTheme.SubTitle);
                GUI.Label(new Rect(r.x + 8f, r.y + 24f, r.width - 200f, 18f),
                    "⁠" + ArenaRuntime.NameOfBuild(mp.Left) + " vs " + ArenaRuntime.NameOfBuild(mp.Right),
                    UiTheme.Small);
                string fmt = mp.Format == 1 ? "双败"
                    : mp.Format == 2 ? "瑞士"
                    : mp.Format == 3 ? "循环"
                    : mp.Format == 4 ? "小组+淘汰" : "单败";
                string line3 = "⁠场景 " + MatchupSceneLabel(mp.Scene)
                    + "　音乐 " + MatchupMusicLabel(mp.MusicKey)
                    + "　" + MatchupSeriesLabel(mp.Series)
                    + "　" + fmt + "・" + mp.Size + " 强"
                    + (mp.Squad > 1 ? "・" + mp.Squad + "v" + mp.Squad : "");
                GUI.Label(new Rect(r.x + 8f, r.y + 42f, r.width - 200f, 18f), Trim(line3, 60), UiTheme.Chip);

                float btnY = r.y + (r.height - 30f) / 2f;
                if (UiTheme.Btn(new Rect(r.xMax - 176f, btnY, 76f, 30f), "⁠载入", UiTheme.ButtonOn)) loadIdx = i;
                if (UiTheme.Btn(new Rect(r.xMax - 92f, btnY, 76f, 30f), "⁠删除", UiTheme.Button)) delIdx = i;
            }
            GUI.EndScrollView();

            if (loadIdx >= 0 && loadIdx < ArenaData.Matchups.Count) ApplyMatchup(ArenaData.Matchups[loadIdx]);
            if (delIdx >= 0 && delIdx < ArenaData.Matchups.Count)
            {
                ArenaData.Matchups.RemoveAt(delIdx);
                ArenaData.PersistMatchups();
            }

            GUI.Label(new Rect(win.x + 20f, win.yMax - 66f, w - 40f, 44f),
                "⁠保存「左右双方配置 + 场景 + 音乐 + 赛制/规模」，下次一键切回来。",
                UiTheme.Hint);
        }

        private static string MatchupSceneLabel(string name)
        {
            var s = ArenaData.GetScene(name);
            if (s == null) return "默认";
            return Trim(string.IsNullOrEmpty(s.Desc) ? s.Name : s.Desc, 8);
        }

        private static string MatchupMusicLabel(string key)
        {
            if (string.IsNullOrEmpty(key)) return "关卡默认";
            var m = ArenaData.Musics.FirstOrDefault(x => x.Key == key);
            return m != null ? Trim(m.Name, 10) : key;
        }

        private static string MatchupSeriesLabel(int n)
        {
            if (n <= 1) return "单局";
            return n == 3 ? "三局两胜" : "五局三胜";
        }

        private static void SaveCurrentMatchup()
        {
            var mu = ArenaData.GetMusic(ArenaRuntime.MusicIndex);
            bool ok = ArenaData.SaveMatchup(_matchupName, ArenaRuntime.LeftBuild, ArenaRuntime.RightBuild,
                ArenaRuntime.SceneLevelName, mu != null ? mu.Key : "",
                ArenaRuntime.SeriesTarget, (int)ArenaRuntime.TournamentFormat,
                ArenaRuntime.SquadSize, ArenaRuntime.TournamentSize);
            ArenaRuntime.ConfigStatus = ok ? "⁠方案已保存" : "⁠方案保存失败（名字为空或已达上限）";
            if (ok) _matchupName = "";
            MarkDirty();
        }

        /// <summary>把当前整场配置写成文本放进剪贴板（可以发给别人或存到记事本）。</summary>
        private static void ExportMatchupText()
        {
            try
            {
                var mu = ArenaData.GetMusic(ArenaRuntime.MusicIndex);
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("CA1");
                sb.AppendLine("scene=" + (ArenaRuntime.SceneLevelName ?? ""));
                sb.AppendLine("music=" + (mu != null ? mu.Key : ""));
                sb.AppendLine("series=" + ArenaRuntime.SeriesTarget);
                sb.AppendLine("format=" + (int)ArenaRuntime.TournamentFormat);
                sb.AppendLine("squad=" + ArenaRuntime.SquadSize);
                sb.AppendLine("size=" + ArenaRuntime.TournamentSize);
                sb.AppendLine("left=" + ArenaData.BuildToLine(ArenaRuntime.LeftBuild));
                sb.AppendLine("right=" + ArenaData.BuildToLine(ArenaRuntime.RightBuild));
                GUIUtility.systemCopyBuffer = sb.ToString();
                ArenaRuntime.ConfigStatus = "⁠配置已复制到剪贴板（可粘贴保存或发给别人）";
            }
            catch (Exception e)
            {
                ArenaRuntime.ConfigStatus = "⁠导出失败：" + e.Message;
            }
        }

        /// <summary>从剪贴板读回配置文本并应用（CA1 头 + key=value）。</summary>
        private static void ImportMatchupText()
        {
            try
            {
                string text = GUIUtility.systemCopyBuffer;
                if (string.IsNullOrEmpty(text) || text.IndexOf("CA1", StringComparison.Ordinal) < 0)
                {
                    ArenaRuntime.ConfigStatus = "⁠剪贴板里没有配置文本（先复制别人发的或自己导出的内容）";
                    return;
                }
                string scene = null, music = null, leftLine = null, rightLine = null;
                int series = 0, format = -1, squad = 0, size = 0;
                foreach (var raw in text.Replace("\r", "").Split('\n'))
                {
                    string line = (raw ?? "").Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq);
                    string v = line.Substring(eq + 1);
                    if (k == "scene") scene = v;
                    else if (k == "music") music = v;
                    else if (k == "series") int.TryParse(v, out series);
                    else if (k == "format") int.TryParse(v, out format);
                    else if (k == "squad") int.TryParse(v, out squad);
                    else if (k == "size") int.TryParse(v, out size);
                    else if (k == "left") leftLine = v;
                    else if (k == "right") rightLine = v;
                }
                if (string.IsNullOrEmpty(leftLine) || string.IsNullOrEmpty(rightLine))
                {
                    ArenaRuntime.ConfigStatus = "⁠配置文本缺少 left/right 行，导入中止";
                    return;
                }
                var lb = ArenaData.BuildFromLine(leftLine);
                var rb = ArenaData.BuildFromLine(rightLine);
                if (lb == null || rb == null)
                {
                    ArenaRuntime.ConfigStatus = "⁠配置文本里的角色无法解析（可能是别的版本或角色已删）";
                    return;
                }
                ArenaRuntime.LeftBuild = lb;
                if (rb.CharId == ArenaData.PlayerKey)
                {
                    var alt = ArenaData.Characters.FirstOrDefault(c => c.Key != ArenaData.PlayerKey);
                    if (alt != null) rb = ArenaData.NewBuild(alt.Key);
                }
                ArenaRuntime.RightBuild = rb;
                ArenaRuntime.SceneLevelName = string.IsNullOrEmpty(scene) ? null : scene;
                ArenaRuntime.MusicIndex = string.IsNullOrEmpty(music)
                    ? -1 : ArenaData.Musics.FindIndex(x => x.Key == music);
                if (series > 0) ArenaRuntime.SeriesTarget = series;
                if (format >= 0 && format <= 4) ArenaRuntime.SetTournamentFormat((TournamentFormat)format);
                if (squad > 0) ArenaRuntime.SetSquadSize(Mathf.Clamp(squad, 1, 5));
                if (size == 4 || size == 8 || size == 16) ArenaRuntime.TournamentSize = size;
                MarkDirty();
                _matchupWindow = false;
                ArenaRuntime.ConfigStatus = "⁠已从剪贴板导入配置";
                try { _configMusicApplied = false; } catch { }
                try { ArenaRuntime.PlaySelectedMusic(); } catch { }
            }
            catch (Exception e)
            {
                ArenaRuntime.ConfigStatus = "⁠导入失败：" + e.Message;
            }
        }

        private static void ApplyMatchup(ArenaData.MatchupPreset mp)
        {
            if (mp == null) return;
            if (mp.Left != null) ArenaRuntime.LeftBuild = mp.Left.Clone();
            if (mp.Right != null)
            {
                // 「我的角色」暂不支持右方，旧方案里若存在则回退到默认右方角色
                var rb = mp.Right.Clone();
                if (rb.CharId == ArenaData.PlayerKey)
                {
                    var alt = ArenaData.Characters.FirstOrDefault(c => c.Key != ArenaData.PlayerKey);
                    if (alt != null) rb = ArenaData.NewBuild(alt.Key);
                }
                ArenaRuntime.RightBuild = rb;
            }
            ArenaRuntime.SceneLevelName = string.IsNullOrEmpty(mp.Scene) ? null : mp.Scene;
            ArenaRuntime.MusicIndex = string.IsNullOrEmpty(mp.MusicKey)
                ? -1 : ArenaData.Musics.FindIndex(x => x.Key == mp.MusicKey);
            ArenaRuntime.SeriesTarget = mp.Series <= 0 ? 1 : mp.Series;
            ArenaRuntime.SetTournamentFormat((TournamentFormat)Mathf.Clamp(mp.Format, 0, 4));
            if (mp.Size == 4 || mp.Size == 8 || mp.Size == 16) ArenaRuntime.TournamentSize = mp.Size;
            ArenaRuntime.SetSquadSize(Mathf.Clamp(mp.Squad, 1, 5));
            MarkDirty();
            _matchupWindow = false;
            ArenaRuntime.ConfigStatus = "⁠已载入方案：" + mp.Name;

            // 真正切换背景与音乐（之前只改了索引，所以载入后音乐/背景没变）
            try { _configMusicApplied = false; } catch { }
            try { ArenaRuntime.PlaySelectedMusic(); }
            catch (Exception e) { Plugin.Log.LogWarning("[matchup] apply music failed: " + e.Message); }
            try
            {
                var m = CombatManager.Instance;
                if (m != null) ArenaRuntime.ApplySceneVisuals(m);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[matchup] apply scene failed: " + e.Message); }
        }

        /// <summary>队列编辑：0 左连胜、1 右连胜、2+i 第 i 支小队。</summary>
        private static List<FighterBuild> QueueList(int target)
        {
            if (target == 0) return ArenaRuntime.ChainLeft;
            if (target == 1) return ArenaRuntime.ChainRight;
            int ti = target - 2;
            if (ti >= 0 && ti < ArenaRuntime.TournamentSetupTeams.Count) return ArenaRuntime.TournamentSetupTeams[ti];
            return null;
        }

        private static string QueueTitle(int target)
        {
            if (target == 0) return "左方连战队列";
            if (target == 1) return "右方连战队列";
            return "第 " + (target - 1) + " 队出场顺序";
        }

        private static void DrawQueueEditor(float vw, float vh)
        {
            // 不透明背景：避免透出背后的战斗场景
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.07f, 0.07f, 0.08f, 1f));
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.35f));
            float w = Mathf.Min(580f, vw - 60f);
            float h = Mathf.Min(520f, vh - 60f);
            var win = UiTheme.Place(vw, vh, w, h, "queue"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "queue");
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, w - 150f, 34f), "⁠" + QueueTitle(_queueTarget), UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "⁠关闭", UiTheme.Button))
            {
                _queueTarget = -1;
                return;
            }

            var list = QueueList(_queueTarget);
            if (list == null)
            {
                _queueTarget = -1;
                return;
            }
            float rowH = 44f;
            var area = new Rect(win.x + 20f, win.y + 58f, w - 40f, h - 126f);
            float contentH = Mathf.Max(area.height, list.Count * rowH + 4f);
            ScrollWheelFallback(area, ref _queueScroll, contentH);
            _queueScroll = GUI.BeginScrollView(area, _queueScroll, new Rect(0, 0, area.width - 20f, contentH));

            int moveFrom = -1, moveTo = -1, removeAt = -1;
            for (int i = 0; i < list.Count; i++)
            {
                var b = list[i];
                var r = new Rect(0f, i * rowH, area.width - 20f, rowH - 4f);
                UiTheme.Fill(r, new Color(0.98f, 0.97f, 0.93f, 0.45f));
                GUI.Label(new Rect(r.x + 8f, r.y + 8f, 40f, 24f), (i + 1) + ".", UiTheme.Chip);
                GUI.Label(new Rect(r.x + 48f, r.y + 8f, r.width - 250f, 24f),
                    "⁠" + (b != null ? ArenaRuntime.NameOfBuild(b) : "（空）"), UiTheme.SubTitle);
                if (i > 0 && UiTheme.Btn(new Rect(r.xMax - 176f, r.y + 6f, 44f, 28f), "↑", UiTheme.Button))
                { moveFrom = i; moveTo = i - 1; }
                if (i + 1 < list.Count && UiTheme.Btn(new Rect(r.xMax - 128f, r.y + 6f, 44f, 28f), "↓", UiTheme.Button))
                { moveFrom = i; moveTo = i + 1; }
                if (UiTheme.Btn(new Rect(r.xMax - 80f, r.y + 6f, 72f, 28f), "⁠移除", UiTheme.Button))
                    removeAt = i;
            }
            GUI.EndScrollView();

            if (moveFrom >= 0 && moveTo >= 0 && moveTo < list.Count)
            {
                var t = list[moveFrom];
                list[moveFrom] = list[moveTo];
                list[moveTo] = t;
                if (_queueTarget <= 1) ArenaRuntime.OnChainQueueChanged(); else MarkPreviewDirty();
            }
            if (removeAt >= 0 && removeAt < list.Count)
            {
                list.RemoveAt(removeAt);
                // 连战队列：夹回预览下标，否则删到最后一位卡片还挂着被删的人
                if (_queueTarget <= 1) ArenaRuntime.OnChainQueueChanged(); else MarkPreviewDirty();
            }

            GUI.Label(new Rect(win.x + 20f, win.yMax - 58f, w - 40f, 40f),
                "⁠越靠前越先上场：连战按此顺序轮换，小队模式也按此顺序派兵。",
                UiTheme.Hint);
        }

        /// <summary>配置页的对阵图：赛事进行中用实时数据，否则按当前配置生成预演图。</summary>
        private static TournamentEngine LiveOrPreviewEngine()
        {
            if (ArenaRuntime.TournamentActive && ArenaRuntime.Bracket != null) return ArenaRuntime.Bracket;
            string sig = ArenaRuntime.TeamSignature();
            if (_previewEngine != null && _previewSig == sig) return _previewEngine;
            _previewSig = sig;
            var teams = ArenaRuntime.BuildTeams(false);
            if (teams == null || teams.Count < ArenaRuntime.TournamentSize)
            {
                _previewEngine = null;
                return null;
            }
            var e = new TournamentEngine
            {
                Format = ArenaRuntime.TournamentFormat,
                Size = ArenaRuntime.TournamentSize,
                SquadSize = ArenaRuntime.SquadSize,
                Teams = teams
            };
            e.Start();
            _previewEngine = e;
            return e;
        }

        private static string SetupHint()
        {
            switch (ArenaRuntime.TournamentFormat)
            {
                case TournamentFormat.DoubleElim:
                    return "双败淘汰　初败进入败者组，败者组再负出局。两组冠军打总决赛，胜者直接夺冠。";
                case TournamentFormat.GroupsKnockout:
                    return "每组四队单循环，前二出线。同胜场比同分队之间的胜场，再比签位。同组只能在决赛重逢。";
                case TournamentFormat.SwissLadder:
                    return "瑞士轮前四晋级。第三与第四先战，胜者依次挑战第二和榜首。仅最后一场适用决赛三局两胜。";
                case TournamentFormat.RoundRobin:
                    return "循环赛　每对交手一次，按胜场排名。同分先比相互交锋胜场，再比签位。";
                case TournamentFormat.Swiss:
                    return "瑞士轮：按积分配对，打满 " + Mathf.Max(1, Mathf.RoundToInt(Mathf.Log(ArenaRuntime.TournamentSize, 2f)))
                        + " 轮后按积分/小分排名";
                default:
                    return "单败淘汰：输一场即出局；每场自动进行，冠军产生后结束";
            }
        }

        private static void DrawTournamentSetup(float vw, float vh)
        {
            // 有弹出层（选人 / 添加队员 / 改名）时禁用背景窗口的控件：
            // 两个窗口的「关闭」按钮位置重叠，否则一次点击会把设置窗口也关掉。
            bool overlayOpen = _wheelOpen || _pickerSide >= 0 || _squadTeam >= 0 || _saveNameFor != null
                || _queueTarget >= 0 || _condBuild != null || _playPanel || _lotOpen || _honorPanel
                || _musicPicker;   // 4.23.53：锦标赛窗口里也能挑战斗音乐，弹出时同样禁掉背景控件
            if (!overlayOpen && _overlayWasOpen) _overlayClosedAt = Time.unscaledTime;
            if (overlayOpen) _overlayClosedAt = -1f;
            _overlayWasOpen = overlayOpen;
            // 弹层刚关掉的 0.2s 内继续禁用背景控件，并吞掉这一次鼠标抬起：
            // 选人窗口是在「同一次鼠标抬起」时关闭的，抬起事件很容易落到同位置的设置按钮上。
            bool swallow = _overlayClosedAt >= 0f && Time.unscaledTime - _overlayClosedAt < 0.2f;
            if (swallow && Event.current != null && Event.current.type == EventType.MouseUp) Event.current.Use();
            bool prevEnabled = GUI.enabled;
            GUI.enabled = !overlayOpen && !swallow;
            if (_queueTarget >= 0)
            {
                GUI.enabled = true;
                DrawQueueEditor(vw, vh);
                GUI.enabled = prevEnabled;
                return;
            }
            float w = Mathf.Min(1020f, vw - 40f);
            float h = Mathf.Min(800f, vh - 40f);
            var win = UiTheme.Place(vw, vh, w, h, "tour"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "tour");
            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0.015f, 0.015f, 0.02f, 1f));
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 520f, 38f), "⁠锦标赛设置", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "⁠关闭", UiTheme.Button))
            {
                _tournamentSetup = false;
                _tourSlot = -1;
                _squadTeam = -1;
                _pickerSide = -1;
                _queueTarget = -1;
                CloseTournamentWheel();
                CloseLottery();
                CloseHonorPanel();
                ClosePlayPanel();
                _musicPicker = false;
            }

            // ---- 规模 ----
            int[] sizes = { 4, 8, 16 };
            float bx = win.x + 20f;
            foreach (int sz in sizes)
            {
                if (UiTheme.Btn(new Rect(bx, win.y + 56f, 92f, 30f), "⁠" + sz + " 强",
                        ArenaRuntime.TournamentSize == sz ? UiTheme.ButtonOn : UiTheme.Button))
                    ArenaRuntime.PrepareTournamentSetup(sz);
                bx += 100f;
            }
            if (UiTheme.Btn(new Rect(bx + 10f, win.y + 56f, 120f, 30f), "⁠随机填充", UiTheme.Button))
                ArenaRuntime.RandomizeTournamentSetup();
            if (ArenaRuntime.SquadMode)
            {
                if (UiTheme.Btn(new Rect(bx + 270f, win.y + 56f, 132f, 30f), "\u2060队内随机排列", UiTheme.Button))
                    ArenaRuntime.ShuffleSquadOrder();
            }
            if (UiTheme.Btn(new Rect(bx + 140f, win.y + 56f, 120f, 30f), "\u2060" + "转盘抽人", UiTheme.Button))
                OpenTournamentWheel();
            // 4.23.46：抽签（决定 1 号种子）与冠军名人堂
            if (UiTheme.Btn(new Rect(win.x + 730f, win.y + 56f, 110f, 30f), "\u2060抽签", UiTheme.Button))
                OpenLottery();
            if (UiTheme.Btn(new Rect(win.x + 848f, win.y + 56f, 120f, 30f), "\u2060荣誉室", UiTheme.Button))
                OpenHonorPanel();

            // ---- 赛制 ----
            GUI.Label(new Rect(win.x + 20f, win.y + 97f, 70f, 24f), "⁠赛制", UiTheme.Small);
            float fx = win.x + 86f;
            var formats = new[] { TournamentFormat.SingleElim, TournamentFormat.DoubleElim, TournamentFormat.Swiss, TournamentFormat.RoundRobin, TournamentFormat.GroupsKnockout, TournamentFormat.SwissLadder };
            float formatStep = (win.width - 220f) / formats.Length;
            foreach (var f in formats)
            {
                bool on = ArenaRuntime.TournamentFormat == f;
                if (UiTheme.Btn(new Rect(fx, win.y + 92f, formatStep - 5f, 30f), "⁠" + ArenaRuntime.FormatName(f),
                        on ? UiTheme.ButtonOn : UiTheme.Button))
                    ArenaRuntime.SetTournamentFormat(f);
                fx += formatStep;
            }
            if (UiTheme.Btn(new Rect(win.xMax - 130f, win.y + 92f, 110f, 30f), "\u2060玩法", _playPanel ? UiTheme.ButtonOn : UiTheme.Button))
                OpenPlayPanel();

            // ---- 小队 ----
            bool squad = ArenaRuntime.SquadMode;
            if (UiTheme.Btn(new Rect(win.x + 20f, win.y + 132f, 170f, 30f), squad ? "⁠小队模式：开" : "⁠小队模式：关",
                    squad ? UiTheme.ButtonOn : UiTheme.Button))
                ArenaRuntime.SetSquadSize(squad ? 1 : 3);
            GUI.Label(new Rect(win.x + 200f, win.y + 137f, 90f, 24f), "⁠每队人数", UiTheme.Small);
            if (UiTheme.Btn(new Rect(win.x + 286f, win.y + 134f, 30f, 28f), "-", UiTheme.Button))
                ArenaRuntime.SetSquadSize(ArenaRuntime.SquadSize - 1);
            GUI.Label(new Rect(win.x + 318f, win.y + 137f, 52f, 24f),
                ArenaRuntime.SquadSize + " 人", UiTheme.Center);
            if (UiTheme.Btn(new Rect(win.x + 374f, win.y + 134f, 30f, 28f), "+", UiTheme.Button))
                ArenaRuntime.SetSquadSize(ArenaRuntime.SquadSize + 1);
            GUI.Label(new Rect(win.x + 418f, win.y + 137f, win.width - 638f, 24f),
                "⁠" + ArenaRuntime.TournamentFormatLabel + "・" + (squad ? "小队对战（连战制）" : "单挑"), UiTheme.Small);
            // 单败单挑时，配置视图本身就是可点击的树状图，无需再切换
            bool treeToggle = squad || ArenaRuntime.TournamentFormat != TournamentFormat.SingleElim;
            if (treeToggle && UiTheme.Btn(new Rect(win.xMax - 190f, win.y + 134f, 170f, 28f),
                    _setupTreeView ? "⁠返回配置编辑" : "⁠查看对阵图",
                    _setupTreeView ? UiTheme.ButtonOn : UiTheme.Button))
                _setupTreeView = !_setupTreeView;
            bool treeView = treeToggle && _setupTreeView;

            var body = new Rect(win.x + 24f, win.y + 176f, win.width - 48f, win.height - 304f);
            bool modalOpen = _pickerSide >= 0 || _squadTeam >= 0;
            if (!modalOpen)
            {
                if (treeView)
                {
                    var pe = LiveOrPreviewEngine();
                    if (pe != null) DrawTournamentBracket(pe, body, true);
                    else DrawSetupEntries(body, squad);
                }
                else if (!squad && ArenaRuntime.TournamentFormat == TournamentFormat.SingleElim)
                    DrawSetupBracket(body);
                else
                    DrawSetupEntries(body, squad);
            }

            if (UiTheme.Btn(new Rect(win.x + 20f, win.yMax - 70f, 200f, 44f), "⁠开始比赛", UiTheme.ButtonOn))
            {
                StartTournamentFromSetup();
            }
            // 4.23.53：锦标赛设置窗口也能挑战斗背景音乐（以前只有主配置界面有这个按钮）
            // 4.23.54：静音开关从这里撤掉（选曲窗里已有），只留一个选曲入口
            string tMusicLabel = "战斗音乐：" + ArenaRuntime.MusicPickLabel();
            float mux = Mathf.Max(win.x + 448f, win.xMax - 572f);
            if (UiTheme.Btn(new Rect(mux, win.yMax - 70f, 250f, 44f), tMusicLabel,
                    _musicPicker ? UiTheme.ButtonOn : UiTheme.Button))
            {
                _musicPicker = !_musicPicker;
                _scenePicker = false;
                _pickerSide = -1;
                _musicScroll = Vector2.zero;
            }
            if (UiTheme.Btn(new Rect(win.x + 232f, win.yMax - 70f, 200f, 44f), "⁠退出锦标赛", UiTheme.Button))
            {
                _tournamentSetup = false;
                _squadTeam = -1;
                _tourSlot = -1;
                ArenaRuntime.CancelTournament();
            }
            // 提示文字单独占一整行并自动换行，避免像之前那样溢出窗口右边界
            var hintStyle = UiTheme.Hint;
            GUI.Label(new Rect(win.x + 20f, win.yMax - 120f, win.width - 40f, 44f),
                !string.IsNullOrEmpty(ArenaRuntime.TournamentSetupError) ? ArenaRuntime.TournamentSetupError :
                "⁠" + SetupHint() + (treeView ? "（当前为对阵图预览，开赛后按胜负推进）" : "")
               , hintStyle);

            // 恢复交互后再画弹出层（选人窗口自己要能点）
            GUI.enabled = prevEnabled;
            if (_musicPicker) DrawMusicPicker(vw, vh);
            else if (_pickerSide >= 0 || _squadTeam >= 0) DrawCharacterPicker(vw, vh);
        }

        /// <summary>1v1 单败时的赛前树状预览：首轮可点击换人。</summary>
        private static void DrawSetupBracket(Rect listRect)
        {
            int tn = ArenaRuntime.TournamentSize;
            int levels = Mathf.Max(1, Mathf.RoundToInt(Mathf.Log(tn, 2f)));
            int cols = levels + 1;
            float gap = 18f;
            float colW = (listRect.width - gap * (cols - 1)) / cols;
            float rowH = listRect.height / tn;
            var lineCol = new Color(0.55f, 0.50f, 0.42f, 1f);
            for (int r = 0; r < cols; r++)
            {
                int count = Mathf.Max(1, tn >> r);
                float cx = listRect.x + r * (colW + gap);
                for (int m = 0; m < count; m++)
                {
                    float cy = listRect.y + rowH * ((m + 0.5f) * (1 << r));
                    float bh = Mathf.Clamp(rowH * 0.78f, 18f, 28f);
                    var box = new Rect(cx + 2f, cy - bh / 2f, colW - 6f, bh);
                    if (r == 0)
                    {
                        string nm = m < ArenaRuntime.TournamentSetup.Count ? TournamentName(ArenaRuntime.TournamentSetup[m]) : "⁠（空）";
                        if (m < ArenaRuntime.TournamentSetupBuilds.Count && ArenaRuntime.TournamentSetupBuilds[m] != null
                            && !string.IsNullOrEmpty(ArenaRuntime.TournamentSetupBuilds[m].DisplayName))
                            nm = ArenaRuntime.TournamentSetupBuilds[m].DisplayName;
                        if (UiTheme.Btn(box, "⁠" + nm, UiTheme.Button))
                        {
                            _squadTeam = -1;
                            _tourSlot = m;
                            _pickerSide = 0;
                            _pickerSearch = "";
                            _pickerFocused = false;
                            _pickerScroll = Vector2.zero;
                        }
                    }
                    else
                    {
                        UiTheme.Fill(box, new Color(0.98f, 0.97f, 0.93f, 0.7f));
                        GUI.Label(new Rect(box.x + 3f, box.y, box.width - 6f, box.height), "⁠待定",
                            UiTheme.Derived(UiTheme.Chip, UiTheme.Chip.fontSize, TextAnchor.MiddleCenter, "u6", false));
                    }
                }
                if (r < cols - 1)
                {
                    int parents = Mathf.Max(1, count / 2);
                    float edge = cx + colW - 4f;
                    float nextX = cx + colW + gap + 2f;
                    float midX = (edge + nextX) * 0.5f;
                    for (int p = 0; p < parents; p++)
                    {
                        float y1 = listRect.y + rowH * (((p * 2) + 0.5f) * (1 << r));
                        float y2 = listRect.y + rowH * (((p * 2) + 1 + 0.5f) * (1 << r));
                        float yp = listRect.y + rowH * ((p + 0.5f) * (1 << (r + 1)));
                        UiTheme.Fill(new Rect(edge, y1, midX - edge, 1f), lineCol);
                        UiTheme.Fill(new Rect(edge, y2, midX - edge, 1f), lineCol);
                        UiTheme.Fill(new Rect(midX, y1, 1f, y2 - y1), lineCol);
                        UiTheme.Fill(new Rect(midX, yp, nextX - midX, 1f), lineCol);
                    }
                }
            }
        }

        /// <summary>名单式编辑：双败/瑞士轮或小队模式用（树状预览对它们没有意义）。</summary>
        private static void DrawSetupEntries(Rect area, bool squad)
        {
            int n = ArenaRuntime.TournamentSize;
            float rowH = squad ? 78f : 46f;
            float contentH = Mathf.Max(area.height, n * rowH + 6f);
            ScrollWheelFallback(area, ref _teamScroll, contentH);
            _teamScroll = GUI.BeginScrollView(area, _teamScroll, new Rect(0, 0, area.width - 20f, contentH));
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(0f, i * rowH, area.width - 20f, rowH - 6f);
                UiTheme.Fill(r, new Color(0.98f, 0.97f, 0.93f, 0.4f));
                GUI.Label(new Rect(r.x + 8f, r.y + 8f, 52f, 24f), (i + 1) + ".", UiTheme.Chip);

                if (!squad)
                {
                    string nm = i < ArenaRuntime.TournamentSetup.Count ? TournamentName(ArenaRuntime.TournamentSetup[i]) : "（空）";
                    if (i < ArenaRuntime.TournamentSetupBuilds.Count && ArenaRuntime.TournamentSetupBuilds[i] != null
                        && !string.IsNullOrEmpty(ArenaRuntime.TournamentSetupBuilds[i].DisplayName))
                        nm = ArenaRuntime.TournamentSetupBuilds[i].DisplayName;
                    GUI.Label(new Rect(r.x + 56f, r.y + 8f, r.width - 260f, 26f), "⁠" + nm, UiTheme.SubTitle);
                    if (UiTheme.Btn(new Rect(r.xMax - 130f, r.y + 8f, 120f, 30f), "⁠更换", UiTheme.Button))
                    {
                        _squadTeam = -1;
                        _tourSlot = i;
                        _pickerSide = 0;
                        _pickerSearch = "";
                        _pickerFocused = false;
                        _pickerScroll = Vector2.zero;
                    }
                }
                else
                {
                    var team = i < ArenaRuntime.TournamentSetupTeams.Count ? ArenaRuntime.TournamentSetupTeams[i] : null;
                    GUI.Label(new Rect(r.x + 56f, r.y + 6f, 80f, 24f), "⁠第 " + (i + 1) + " 队", UiTheme.SubTitle);
                    GUI.Label(new Rect(r.x + 140f, r.y + 8f, 40f, 22f), "⁠队名", UiTheme.Small);
                    string curName = ArenaRuntime.TeamCustomName(i);
                    string edited = GUI.TextField(new Rect(r.x + 180f, r.y + 4f, 190f, 26f), curName, UiTheme.Field);
                    if (edited != curName) ArenaRuntime.SetTeamCustomName(i, edited);
                    float mx = r.x + 176f;
                    int removed = -1;
                    if (team != null)
                    {
                        for (int m = 0; m < team.Count; m++)
                        {
                            var mem = team[m];
                            if (mem == null) continue;
                            string mn = Trim(ArenaRuntime.NameOfBuild(mem), 8) + " ×";
                            if (UiTheme.Btn(new Rect(mx, r.y + 30f, 104f, 28f), "⁠" + mn, UiTheme.Button))
                                removed = m;
                            mx += 108f;
                        }
                    }
                    if (removed >= 0 && team != null) team.RemoveAt(removed);
                    if (team != null && team.Count < ArenaRuntime.SquadSize
                        && UiTheme.Btn(new Rect(mx, r.y + 30f, 96f, 28f), "⁠＋添加", UiTheme.Button))
                    {
                        _tourSlot = -1;
                        _squadTeam = i;
                        _pickerSide = 0;
                        _pickerSearch = "";
                        _pickerFocused = false;
                        _pickerScroll = Vector2.zero;
                    }
                    if (team != null && team.Count > 1
                        && UiTheme.Btn(new Rect(r.xMax - 176f, r.y + 6f, 74f, 26f), "⁠排序", UiTheme.Button))
                        _queueTarget = 2 + i;
                    if (team != null && team.Count > 0
                        && UiTheme.Btn(new Rect(r.xMax - 96f, r.y + 6f, 86f, 26f), "⁠清空", UiTheme.Button))
                        team.Clear();
                }
            }
            GUI.EndScrollView();
        }

        private static Vector2 _savedScroll;
        private static FighterBuild _saveNameFor;

        /// <summary>4.28.4：候选场里有没有模态面板开着（联机 / 换人 / 规则 / 存档位 / 方案…）。
        /// 候场聊天框据此让位，免得浮在面板上面。</summary>
        internal static bool UiModalOpen
        {
            get
            {
                return _radarOpen || _pickerSide >= 0 || _musicPicker || _scenePicker || _tournamentSetup
                    || _uiPanel || _rulesPanel || _statsPanel || _presetWindow || _netPanel
                    || _matchupWindow || _matchReportOpen || _wheelOpen || _lotOpen
                    || _honorPanel || _playPanel || _queueTarget >= 0 || _saveNameFor != null || _customWindow;
            }
        }
        private static FighterBuild _condBuild;
        private static string _condKey;
        private static string _condKind = "s";   // s=词条，p=助战
        private static string _condTrigger = "";
        private static string _condExpire = "";
        private static string _condEveryX = "3";   // 条件编辑器里「每隔 X 回合」的输入值
        private static string _condAfterX = "2";   // 条件编辑器里「获得后 X 回合失效」的输入值
        private static bool _condFoe;             // 4.23.60：这条条件效果挂给对方而不是自己
        private static bool _condHold;
        private static Vector2 _condHelpScroll;
        // 4.23.80：配置体检（列出看不懂的条件 / 挂在已删效果上的条件）
        private static bool _checkOpen;
        private static bool _auditDone;
        private static List<string> _checkLines = new List<string>();
        private static List<string> _checkRows = new List<string>();
        private static Vector2 _checkScroll;

        private static string _saveNameText = "";

        private static void DrawCharacterPicker(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.55f));
            float w = Mathf.Min(980f, vw - 60f);
            float h = Mathf.Min(820f, vh - 60f);
            var win = UiTheme.Place(vw, vh, w, h, "picker"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "picker");
            GUI.Box(win, "", UiTheme.Window);

            string pickerTitle = _squadTeam >= 0
                ? "⁠为第 " + (_squadTeam + 1) + " 队添加成员（最多 " + ArenaRuntime.SquadSize + " 人）"
                : (_tourSlot >= 0 ? "⁠选择参赛者" : (_pickerSide == 0 ? "\u2060选择左方人物" : "\u2060选择右方人物"));
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 700f, 38f), pickerTitle, UiTheme.Title);

            var close = new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f);
            if (UiTheme.Btn(close, "\u2060关闭", UiTheme.Button)) { _pickerSide = -1; _tourSlot = -1; _squadTeam = -1; }

            var sf = new Rect(win.x + 20f, win.y + 58f, win.width - 150f, 30f);
            _pickerSearch = GUI.TextField(sf, _pickerSearch ?? "", UiTheme.Field);
            if (UiTheme.Btn(new Rect(sf.xMax + 8f, sf.y, 100f, 30f), "⁠粘贴", UiTheme.Button))
                _pickerSearch = GUIUtility.systemCopyBuffer ?? "";
            if (string.IsNullOrEmpty(_pickerSearch))
                GUI.Label(new Rect(sf.x + 8f, sf.y + 5f, 240f, 20f), "\u2060搜索人物名称或编号…", UiTheme.Small);

            float listTop = sf.yMax + 8f;
            if (ArenaData.SavedBuilds.Count > 0)
            {
                GUI.Label(new Rect(win.x + 20f, listTop, 400f, 20f), "⁠我的捏人（保存的人物设置）", UiTheme.SubTitle);
                listTop += 24f;
                int shown = Mathf.Min(100, ArenaData.SavedBuilds.Count);
                float savedH = Mathf.Min(168f, shown * 42f);
                var srect = new Rect(win.x + 20f, listTop, win.width - 40f, savedH);
                ScrollWheelFallback(srect, ref _savedScroll, shown * 42f);
                _savedScroll = GUI.BeginScrollView(srect, _savedScroll, new Rect(0f, 0f, srect.width - 20f, shown * 42f));
                for (int i = 0; i < shown; i++)
                {
                    var sb = ArenaData.SavedBuilds[i];
                    var row = new Rect(0f, i * 42f, srect.width - 20f, 40f);
                    UiTheme.Fill(row, new Color(0.98f, 0.97f, 0.93f, 0.55f));
                    GUI.Label(new Rect(row.x + 8f, row.y + 8f, row.width - 180f, 22f), "⁠" + sb.Name, UiTheme.Label);
                    string sbWantName = string.IsNullOrEmpty(sb.DisplayName) ? (sb.Name ?? "") : sb.DisplayName;
                    bool sbQueued = ArenaRuntime.ChainMode && _squadTeam < 0 && _tourSlot < 0
                        && (_pickerSide == 0 ? ArenaRuntime.ChainLeft : ArenaRuntime.ChainRight)
                            .Exists(x => x != null && x.CharId == sb.CharId
                                && ((x.DisplayName ?? "") == sbWantName || (x.DisplayName ?? "") == (sb.Name ?? "")));
                    // 4.28.1：联机时「我的捏人」也只能往自己这侧加人
                    bool savedLock = ArenaRuntime.ChainMode && NetSession.Live && _pickerSide == 1;
                    bool savedPrev = GUI.enabled;
                    if (savedLock) GUI.enabled = false;
                    if (UiTheme.Btn(new Rect(row.xMax - 160f, row.y + 4f, 76f, 30f),
                            _squadTeam >= 0
                                ? "⁠加入"
                                : (ArenaRuntime.ChainMode
                                    ? (sbQueued ? "⁠移出连战" : "⁠加入连战")
                                    : "⁠使用"), UiTheme.ButtonOn))
                    {
                        if (_squadTeam >= 0)
                        {
                            var qteam = _squadTeam < ArenaRuntime.TournamentSetupTeams.Count ? ArenaRuntime.TournamentSetupTeams[_squadTeam] : null;
                            if (qteam != null && qteam.Count < ArenaRuntime.SquadSize)
                            {
                                var qb = ArenaData.BuildFromSaved(sb);
                                if (qb != null)
                                {
                                    qb.DisplayName = sb.Name;
                                    qteam.Add(qb);
                                    ArenaRuntime.ConfigStatus = "⁠已加入第 " + (_squadTeam + 1) + " 队";
                                }
                            }
                            GUI.enabled = savedPrev;   // 4.29.32：这条 continue 以前跳过还原，后面整片控件变灰
                            continue;
                        }
                        if (_tourSlot >= ArenaRuntime.TournamentSetup.Count) _tourSlot = -1;
                        if (_tourSlot >= 0)
                        {
                            var tc = ArenaData.GetCharacter(sb.CharId);
                            if (tc != null)
                            {
                                ArenaRuntime.TournamentSetup[_tourSlot] = tc;
                                while (ArenaRuntime.TournamentSetupBuilds.Count <= _tourSlot)
                                    ArenaRuntime.TournamentSetupBuilds.Add(null);
                                var tb = ArenaData.BuildFromSaved(sb);
                                if (tb != null) tb.DisplayName = sb.Name;
                                ArenaRuntime.TournamentSetupBuilds[_tourSlot] = tb;
                                _tourSlot = -1;
                                _pickerSide = -1;
                            }
                            GUI.enabled = savedPrev;   // 4.29.32：同上
                            continue;
                        }
                        var b = ArenaData.BuildFromSaved(sb);
                        if (ArenaRuntime.ChainMode)
                        {
                            // 4.26.1：以前只按 sb.Name 比 DisplayName。从人物列表加进队列的默认配置没有名字，
                            // 永远判成「不在队里」→ 只能一直加，怎么点都移不掉。现在按「角色 + 名字」认人。
                            var q2 = _pickerSide == 0 ? ArenaRuntime.ChainLeft : ArenaRuntime.ChainRight;
                            string wantName = (b != null && !string.IsNullOrEmpty(b.DisplayName)) ? b.DisplayName : (sb.Name ?? "");
                            int at = ArenaRuntime.ChainIndexOf(_pickerSide == 0, sb.CharId, wantName);
                            if (at < 0) at = ArenaRuntime.ChainIndexOf(_pickerSide == 0, sb.CharId, sb.Name ?? "");
                            if (at < 0)
                                at = q2.FindIndex(x => x != null && x.CharId == sb.CharId && (x.DisplayName ?? "") == "");
                            if (at >= 0 && at < q2.Count)
                            {
                                q2.RemoveAt(at);
                                ArenaRuntime.OnChainQueueChanged();
                                ArenaRuntime.ConfigStatus = "⁠已移出连战：" + sb.Name;
                            }
                            else if (b != null && ArenaRuntime.ChainEnqueue(_pickerSide == 0, b))
                            {
                                ArenaRuntime.ConfigStatus = "⁠已加入连战：" + sb.Name;
                            }
                            else
                            {
                                ArenaRuntime.ConfigStatus = (_pickerSide != 0 && sb.CharId == ArenaData.PlayerKey)
                                    ? "⁠赵活只能放在左侧"
                                    : "⁠这个人已经在连战队列里了";
                            }
                            Plugin.Log.LogInfo("[chain] saved " + sb.CharId + " L=" + ArenaRuntime.ChainLeft.Count + " R=" + ArenaRuntime.ChainRight.Count);
                        }
                        else
                        {
                            if (_pickerSide == 0) ArenaRuntime.LeftBuild = b;
                            else ArenaRuntime.RightBuild = b;
                            b.DisplayName = sb.Name;
                            _pickerSide = -1;
                            MarkDirty();
                        }
                    }
                    GUI.enabled = savedPrev;
                    if (UiTheme.Btn(new Rect(row.xMax - 78f, row.y + 4f, 70f, 30f), "⁠删除", UiTheme.Button))
                    {
                        ArenaData.SavedBuilds.RemoveAt(i);
                        ArenaData.PersistSavedBuilds();
                        break;
                    }
                }
                GUI.EndScrollView();
                listTop += savedH + 8f;
            }
            if (ArenaRuntime.ChainMode && _squadTeam < 0)
            {
                int qn = _pickerSide == 0 ? ArenaRuntime.ChainLeft.Count : ArenaRuntime.ChainRight.Count;
                GUI.Label(new Rect(win.x + 20f, listTop, win.width - 40f, 20f),
                    "⁠连战：当前" + (_pickerSide == 0 ? "左" : "右") + "方已加入 " + qn + " 人（可继续选择）", UiTheme.Small);
                listTop += 22f;
            }
            if (_squadTeam >= 0)
            {
                var qteam = _squadTeam < ArenaRuntime.TournamentSetupTeams.Count ? ArenaRuntime.TournamentSetupTeams[_squadTeam] : null;
                int have = qteam != null ? qteam.Count : 0;
                GUI.Label(new Rect(win.x + 20f, listTop, win.width - 40f, 20f),
                    "⁠第 " + (_squadTeam + 1) + " 队：" + have + " / " + ArenaRuntime.SquadSize + " 人（可继续添加）", UiTheme.Small);
                listTop += 22f;
            }
            // 4.29.32：小窗口下这个高度会算成负数，人物列表整块消失
            float listH = Mathf.Max(120f, win.height - 112f - (listTop - (sf.yMax + 8f)));
            var listRect = new Rect(win.x + 20f, listTop, win.width - 40f, listH);
            string curKey = _tourSlot >= 0 && _tourSlot < ArenaRuntime.TournamentSetup.Count && ArenaRuntime.TournamentSetup[_tourSlot] != null
                ? ArenaRuntime.TournamentSetup[_tourSlot].Key
                : (_pickerSide == 0 ? ArenaRuntime.LeftBuild?.CharId : ArenaRuntime.RightBuild?.CharId);
            var chars = ArenaData.Characters.Where(c => (string.IsNullOrEmpty(_pickerSearch)
                || Match(c.Name, _pickerSearch) || Match(c.Id, _pickerSearch) || Match(c.Key, _pickerSearch) || Match(c.Title, _pickerSearch))
                && !(c.Key == ArenaData.PlayerKey && (_pickerSide == 1 || _tourSlot >= 0 || _squadTeam >= 0)))
                .OrderBy(c => _pickerSortKey != null && c.Key == _pickerSortKey ? 0 : 1)
                .ThenBy(c => c.Name, System.StringComparer.CurrentCulture)
                .ToList();

            float rowH = 62f;
            float contentH = Mathf.Max(listRect.height, chars.Count * rowH + 4f);
            ScrollWheelFallback(listRect, ref _pickerScroll, contentH);
            _pickerScroll = GUI.BeginScrollView(listRect, _pickerScroll, new Rect(0, 0, listRect.width - 20f, contentH));

            int first = Mathf.Max(0, Mathf.FloorToInt(_pickerScroll.y / rowH) - 1);
            int last = Mathf.Min(chars.Count - 1, first + Mathf.CeilToInt(listRect.height / rowH) + 2);
            for (int i = first; i <= last; i++)
            {
                var c = chars[i];
                var r = new Rect(0f, i * rowH, listRect.width - 20f, rowH - 4f);
                UiTheme.Fill(r, new Color(0.98f, 0.97f, 0.93f, 0.55f));
                var hr = new Rect(r.x + 6f, r.y + 5f, 50f, 50f);
                UiTheme.Fill(hr, new Color(0.80f, 0.76f, 0.68f, 1f));
                UiTheme.Sprite(hr, c.Stat.HeadImage);

                GUI.Label(new Rect(r.x + 64f, r.y + 4f, 300f, 24f), Trim(c.Name, 16), UiTheme.SubTitle);
                GUI.Label(new Rect(r.x + 64f, r.y + 30f, 300f, 20f), Trim(c.Title ?? "", 22), UiTheme.Small);
                var st = c.Stat;
                GUI.Label(new Rect(r.x + 380f, r.y + 6f, 420f, 20f),
                    $"\u2060体力 {st.Strength}　内力 {st.Stamina}　轻功 {st.Dexterity}　嘴力 {st.Talking}", UiTheme.Small);
                GUI.Label(new Rect(r.x + 380f, r.y + 28f, 420f, 20f),
                    $"\u2060刀剑 {st.Sword}　拳掌 {st.Fist}　暗器 {st.MartialWeapon}　血量 {st.MaxHealth}", UiTheme.Small);

                bool squadPick = _squadTeam >= 0 && _squadTeam < ArenaRuntime.TournamentSetupTeams.Count;
                bool chainRow = ArenaRuntime.ChainMode && !squadPick && _tourSlot < 0;
                // 4.28.1：联机时对面那侧的名单由对面自己排，这边只显示、不给改
                bool chainLock = chainRow && NetSession.Live && _pickerSide == 1;
                bool chainPrev = GUI.enabled;
                if (chainLock) GUI.enabled = false;
                if (chainRow)
                {
                    // 4.26.1：连战下每行只留一颗按钮（加入 / 移出）。以前还有一颗「选择」也会往队列里加，
                    // 同一个人点两下就进两份，看着就像「选了却移不掉」。
                    var q = _pickerSide == 0 ? ArenaRuntime.ChainLeft : ArenaRuntime.ChainRight;
                    bool queued = q.Exists(x => x != null && x.CharId == c.Key);
                    if (UiTheme.Btn(new Rect(r.xMax - 190f, r.y + 14f, 180f, 30f),
                            queued ? "⁠移出连战" : "⁠加入连战", queued ? UiTheme.ButtonOn : UiTheme.Button))
                    {
                        if (queued)
                        {
                            q.RemoveAll(x => x != null && x.CharId == c.Key);
                            ArenaRuntime.OnChainQueueChanged();
                            ArenaRuntime.ConfigStatus = "⁠已移出连战：" + Trim(c.Name, 12);
                        }
                        else if (ArenaRuntime.ChainEnqueue(_pickerSide == 0, ArenaData.NewBuild(c.Key)))
                        {
                            ArenaRuntime.ConfigStatus = "⁠已加入连战：" + Trim(c.Name, 12);
                        }
                        else if (_pickerSide != 0 && c.Key == ArenaData.PlayerKey)
                        {
                            ArenaRuntime.ConfigStatus = "⁠赵活只能放在左侧";
                        }
                        else
                        {
                            ArenaRuntime.ConfigStatus = "⁠这个人已经在连战队列里了";
                        }
                        Plugin.Log.LogInfo("[chain] toggle " + c.Key + " L=" + ArenaRuntime.ChainLeft.Count + " R=" + ArenaRuntime.ChainRight.Count);
                    }
                    GUI.enabled = chainPrev;
                }
                else if (UiTheme.Btn(new Rect(r.xMax - 96f, r.y + 14f, 86f, 30f), squadPick ? "⁠加入" : "\u2060选择", UiTheme.ButtonOn))
                {
                    if (squadPick)
                    {
                        var qteam = ArenaRuntime.TournamentSetupTeams[_squadTeam];
                        if (qteam.Count >= ArenaRuntime.SquadSize)
                            ArenaRuntime.ConfigStatus = "⁠第 " + (_squadTeam + 1) + " 队已满（" + ArenaRuntime.SquadSize + " 人）";
                        else if (qteam.Exists(x => x != null && x.CharId == c.Key))
                            ArenaRuntime.ConfigStatus = "⁠该人物已在此队中";
                        else
                        {
                            qteam.Add(ArenaData.NewBuild(c.Key));
                            ArenaRuntime.ConfigStatus = "⁠已加入第 " + (_squadTeam + 1) + " 队（" + qteam.Count + "/" + ArenaRuntime.SquadSize + "）";
                        }
                    }
                    else if (_tourSlot >= 0 && _tourSlot < ArenaRuntime.TournamentSetup.Count)
                    {
                        ArenaRuntime.TournamentSetup[_tourSlot] = c;
                        while (ArenaRuntime.TournamentSetupBuilds.Count <= _tourSlot)
                            ArenaRuntime.TournamentSetupBuilds.Add(null);
                        ArenaRuntime.TournamentSetupBuilds[_tourSlot] = null;
                        _tourSlot = -1;
                        _pickerSide = -1;
                    }
                    else
                    {
                        if (ArenaRuntime.ChainMode)
                        {
                            // 连战模式下这颗按钮已经藏起来了，留个兜底：只加、不重复加
                            if (ArenaRuntime.ChainEnqueue(_pickerSide == 0, ArenaData.NewBuild(c.Key)))
                                Plugin.Log.LogInfo("[chain] added " + c.Key + " L=" + ArenaRuntime.ChainLeft.Count + " R=" + ArenaRuntime.ChainRight.Count);
                        }
                        else
                        {
                        var build = ArenaData.NewBuild(c.Key);
                        _pickerSortKey = c.Key;
                        if (_pickerSide == 0) ArenaRuntime.LeftBuild = build;
                        else ArenaRuntime.RightBuild = build;
                        _pickerSide = -1;
                        MarkDirty();
                        }
                    }
                }
            }
            GUI.EndScrollView();
        }

        // ------------------------------------------------------------------
        //  Battle bar & result
        // ------------------------------------------------------------------
        private static Vector2 _barPos;
        private static bool _draggingBar;
        private static Vector2 _lastMouseScreen;
        private static int _hoverSide = -1;
        private static float _hoverSince;

        private static Vector2 MouseTopLeft()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m == null) return new Vector2(-1f, -1f);
            Vector2 v = m.position.ReadValue();
            return new Vector2(v.x, Screen.height - v.y);
        }

        /// <summary>当前的 GUI 空间鼠标位置（与绘制用的 Rect 同一坐标系，含 GUI.matrix 的缩放）。</summary>
        private static Vector2 MouseGui()
        {
            var ev = Event.current;
            return ev != null ? ev.mousePosition : new Vector2(-1f, -1f);
        }

        /// <summary>左键是否仍按住（InputSystem 轮询，用来给拖动状态兜底）。</summary>
        private static bool MouseLeftPressed()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            return m != null && m.leftButton.isPressed;
        }

        /// <summary>拖动开始时间：给「松开兜底」留 0.2s 宽限，避免 InputSystem 与 IMGUI 事件同帧顺序差异误判成松开。</summary>
        private static float _dragStartAt;

        private static bool DragReleasedByPolling()
        {
            return Time.realtimeSinceStartup - _dragStartAt > 0.2f && !MouseLeftPressed();
        }

        private static bool _hitDiagLogged;

        /// <summary>
        /// 点是否落在某个「GUI 空间的矩形」里。
        /// 不同 Unity 版本 / 是否设置 GUI.matrix，`GUIUtility.GUIToScreenPoint` 的原点约定并不一致，
        /// 之前只按一种约定换算，结果战斗控制条收起后点不到（无法展开/拖动）。
        /// 这里同时接受两种解释：GUI 空间直接比较（标准 IMGUI 语义）+ 换算到屏幕左上原点的比较。
        /// </summary>
        private static bool HitGui(Rect guiRect, Vector2 topLeftMouse)
        {
            // 1) 标准 IMGUI 语义：Event.mousePosition 与绘制用的 Rect 同一坐标系（含 GUI.matrix 缩放）。
            if (guiRect.Contains(MouseGui())) return true;
            // 2) 兼容旧行为：换算到屏幕坐标后直接与「左上原点」的鼠标比较（4.15.x 及以前就是这么判断的）。
            var scr = ToScreenRect(guiRect);
            bool hit = scr.Contains(topLeftMouse);
            if (Plugin.DebugMode && !_hitDiagLogged)
            {
                _hitDiagLogged = true;
                Plugin.Log.LogInfo("[ui] hit diag gui=" + MouseGui() + " screenTL=" + topLeftMouse
                    + " rect=" + guiRect + " rectScr=" + scr + " scale=" + UiTheme.Scale + " hitScreen=" + hit);
            }
            return hit;
        }

        /// <summary>
        /// 判断鼠标落在某个 GUI 矩形的左半（0）还是右半（1），不在里面返回 -1。
        /// 关键：判定与「左右」必须用同一套坐标系，不能一半 GUI 空间、一半屏幕空间，
        /// 否则会出现「悬停右边却显示左边的提示」这种错位。
        /// </summary>
        private static int HoverSide(Rect bar, Vector2 topLeftMouse)
        {
            Vector2 g = MouseGui();
            if (bar.Contains(g)) return g.x < bar.center.x ? 0 : 1;
            var scr = ToScreenRect(bar);
            if (scr.Contains(topLeftMouse)) return topLeftMouse.x < scr.center.x ? 0 : 1;
            return -1;
        }

        private static Rect ToScreenRect(Rect r)
        {
            Vector2 a = GUIUtility.GUIToScreenPoint(new Vector2(r.xMin, r.yMin));
            Vector2 b = GUIUtility.GUIToScreenPoint(new Vector2(r.xMax, r.yMax));
            // 不要翻转：这版 Unity 的 GUIToScreenPoint 与 MouseTopLeft() 已经是同一个「左上原点」空间，
            // 4.16.0 曾经在这里加过一次 `Screen.height - y`，结果战斗条收起后点不到（无法展开/拖动）。
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        // 4.29.28：删掉了 4.29.22 的米色头顶标签 —— 自制词条现在借原版效果资产，
        // 游戏自己会在人物旁边画出那一列，不需要 MOD 再贴一层。
        private static void DrawBattleBar(float vw, float vh)
        {
            if (ArenaRuntime.BarHidden)
            {
                if (_expandPos == Vector2.zero) _expandPos = new Vector2(14f, 60f);
                var er = new Rect(_expandPos.x, _expandPos.y, 170f, 34f);
                GUI.Box(er, "", UiTheme.Button);
                GUI.Label(new Rect(er.x + 6f, er.y + 4f, 160f, 26f), "⁠≡ 展开控制条", UiTheme.Label);
                var me = MouseTopLeft();
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && HitGui(er, me))
                {
                    _draggingExpand = true; _expandLastMouse = me; _expandMoved = false;
                    _dragStartAt = Time.realtimeSinceStartup;
                }
                if (_draggingExpand)
                {
                    if (Event.current.type == EventType.MouseDrag || Event.current.type == EventType.MouseMove)
                    {
                        Vector2 d = me - _expandLastMouse;
                        if (d.sqrMagnitude > 2f) { _expandMoved = true; _expandPos += d / Mathf.Max(0.1f, UiTheme.Scale); _expandLastMouse = me; }
                        _expandPos.x = Mathf.Clamp(_expandPos.x, 0f, Mathf.Max(0f, vw - 170f));
                        _expandPos.y = Mathf.Clamp(_expandPos.y, 0f, Mathf.Max(0f, vh - 34f));
                        Event.current.Use();
                    }
                    // 兜底：鼠标在别处松开（事件被 uGUI 吃掉 / 换场景）时，别让「正在拖动」永远挂住，
                    // 否则收起后的控制条会彻底点不动（既不能展开也不能拖）。
                    if (Event.current.type == EventType.MouseUp || DragReleasedByPolling())
                    {
                        if (!_expandMoved) ArenaRuntime.SetBarHidden(false);
                        _draggingExpand = false;
                    }
                }
                return;
            }
            bool resumeGuard = Time.realtimeSinceStartup < ArenaRuntime.ResumeGuardUntil;
            bool prevEnabled = GUI.enabled;
            if (resumeGuard) GUI.enabled = false;
            var m = CombatManager.Instance;
            float w = 990f;
            if (_barPos == Vector2.zero) _barPos = new Vector2((vw - w) / 2f, 10f);

            var mouse = MouseTopLeft();
            var barRect = new Rect(_barPos.x, _barPos.y, w, 46f);
            var handle = new Rect(_barPos.x, _barPos.y, 195f, 46f);
            bool startDrag = (Event.current.type == EventType.MouseDown)
                && ((Event.current.button == 0 && HitGui(handle, mouse))
                    || (Event.current.button == 1 && HitGui(barRect, mouse)));
            if (startDrag)
            {
                _draggingBar = true;
                _dragStartAt = Time.realtimeSinceStartup;
                _lastMouseScreen = mouse;
                Event.current.Use();
            }
            if (_draggingBar)
            {
                if (Event.current.type == EventType.MouseDrag || Event.current.type == EventType.MouseMove)
                {
                    Vector2 delta = mouse - _lastMouseScreen;
                    if (delta.sqrMagnitude > 0.01f)
                    {
                        _barPos += delta / Mathf.Max(0.1f, UiTheme.Scale);
                        _lastMouseScreen = mouse;
                    }
                    Event.current.Use();
                }
                else if (Event.current.type == EventType.MouseUp || DragReleasedByPolling())
                {
                    _draggingBar = false;
                    Event.current.Use();
                }
            }
            _barPos.x = Mathf.Clamp(_barPos.x, 0f, Mathf.Max(0f, vw - w));
            _barPos.y = Mathf.Clamp(_barPos.y, 0f, Mathf.Max(0f, vh - 110f));

            var r = new Rect(_barPos.x, _barPos.y, w, 46f);
            GUI.Box(r, "", UiTheme.Box);
            var grip = UiTheme.Derived(UiTheme.Center, 18, TextAnchor.MiddleLeft, "u7", false);
            GUI.Label(new Rect(r.x + 2f, r.y + 8f, 24f, 30f), "\u2060≡", grip);
            if (m != null && ArenaRuntime.Rules == ArenaRuleFlags.Rotation)
            {
                int round = Mathf.Max(1, m.CurrentRounds);
                UiTheme.LabelFit(new Rect(r.x + 30f, r.y + 2f, 154f, 22f),
                    "第 " + round + " 回合 · " + ArenaRuntime.RuleName(ArenaRuntime.BanAtRound(round)), UiTheme.Small);
                UiTheme.LabelFit(new Rect(r.x + 30f, r.y + 23f, 154f, 21f),
                    "下轮" + ArenaRuntime.RuleName(ArenaRuntime.BanAtRound(round + 1)), UiTheme.Hint);
            }
            else GUI.Label(new Rect(r.x + 30f, r.y + 8f, 150f, 30f),
                m != null ? $"\u2060第 {m.CurrentRounds} 回合" : "\u2060观战中", UiTheme.SubTitle);

            float bx = r.x + 190f;
            if (UiTheme.Btn(new Rect(bx, r.y + 8f, 82f, 30f), "\u2060换人", UiTheme.Button))
                ArenaRuntime.ChangeBuild();
            if (UiTheme.Btn(new Rect(bx + 86f, r.y + 8f, 82f, 30f), "\u2060返回", UiTheme.Button))
                ArenaRuntime.LeaveArena();
            if (UiTheme.Btn(new Rect(bx + 172f, r.y + 8f, 82f, 30f), "\u2060暂停", UiTheme.Button))
                ArenaRuntime.SetPaused(true);
            if (UiTheme.Btn(new Rect(bx + 258f, r.y + 8f, 82f, 30f), "\u2060资料", UiTheme.Button))
                ArenaRuntime.SetInspect(true);
            bool manual = ArenaRuntime.ManualMode;
            if (UiTheme.Btn(new Rect(bx + 344f, r.y + 8f, 104f, 30f),
                    manual ? "\u2060手操：开" : "\u2060手操：关", manual ? UiTheme.ButtonOn : UiTheme.Button))
                ArenaRuntime.SetManual(!manual);
            if (UiTheme.Btn(new Rect(bx + 452f, r.y + 8f, 78f, 30f), "\u2060翻转", UiTheme.Button))
                ArenaRuntime.ToggleFlipNow();
            if (UiTheme.Btn(new Rect(bx + 534f, r.y + 8f, 78f, 30f), "⁠重打", UiTheme.Button))
                ArenaRuntime.Rematch();
            if (UiTheme.Btn(new Rect(bx + 616f, r.y + 8f, 78f, 30f), "⁠收起", UiTheme.Button))
                ArenaRuntime.SetBarHidden(true);
            if (UiTheme.Btn(new Rect(bx + 700f, r.y + 8f, 90f, 30f),
                    "⁠速度 " + ArenaRuntime.Speed.ToString("0") + "×", UiTheme.Button))
                ArenaRuntime.CycleSpeed();

            var pr = new Rect(r.x, r.yMax + 6f, r.width, 30f);
            if (m != null)
            {
                var p = m.PlayerAction;
                var e = m.EnemyAction;
                GUI.Box(pr, "", UiTheme.Box);
                string lq = ArenaRuntime.SquadMatchActive ? "　余 " + ArenaRuntime.ChainLeft.Count : "";
                string rq = ArenaRuntime.SquadMatchActive ? "　余 " + ArenaRuntime.ChainRight.Count : "";
                GUI.Label(new Rect(pr.x + 8f, pr.y + 4f, 160f, 22f), $"\u2060左 {ArenaRuntime.HpPct(p) * 100f:0}%{lq}", UiTheme.Small);
                GUI.Label(new Rect(pr.xMax - 190f, pr.y + 4f, 178f, 22f), $"\u2060右 {ArenaRuntime.HpPct(e) * 100f:0}%{rq}", UiTheme.SmallRight);
                UiTheme.Fill(new Rect(pr.x + 172f, pr.y + 10f, pr.width - 358f, 8f), new Color(0.2f, 0.2f, 0.2f, 0.5f));
                UiTheme.Fill(new Rect(pr.x + 172f, pr.y + 10f, (pr.width - 358f) * ArenaRuntime.HpPct(p), 8f), UiTheme.Red);

                int side = HoverSide(pr, mouse);
                if (side != _hoverSide)
                {
                    _hoverSide = side;
                    _hoverSince = Time.realtimeSinceStartup;
                }
                if (side >= 0 && Time.realtimeSinceStartup - _hoverSince > 0.35f)
                    DrawHoverTip(side, pr, vw, vh);
            }
            else
            {
                _hoverSide = -1;
            }
            // 4.23.78：回合节奏可视化 —— 一眼看出在动画 / 等闸门 / 可以出招，点按钮切换出招间隔。
            var pace = new Rect(r.x, pr.yMax + 4f, r.width, 24f);
            GUI.Box(pace, "", UiTheme.Box);
            string stage = ArenaRuntime.PacingStage();
            float sinceAct = ArenaRuntime.SinceLastAction;
            string stageTxt = "\u2060节奏：" + stage;
            if (sinceAct >= 0f) stageTxt += "　上一招 " + sinceAct.ToString("0.0") + "s 前";
            GUI.Label(new Rect(pace.x + 8f, pace.y + 3f, 320f, 18f), stageTxt, UiTheme.Small);
            float paceFill = sinceAct >= 0f ? Mathf.Clamp01(sinceAct / Mathf.Max(0.1f, ArenaRuntime.MinActionGap)) : 0f;
            var paceBar = new Rect(pace.x + 330f, pace.y + 9f, Mathf.Max(60f, pace.width - 540f), 6f);
            UiTheme.Fill(paceBar, new Color(0.18f, 0.18f, 0.18f, 0.6f));
            Color paceCol = stage == "可以出招" ? new Color(0.45f, 0.78f, 0.45f, 0.95f)
                : (stage == "动画中" ? new Color(0.55f, 0.62f, 0.80f, 0.95f) : new Color(0.88f, 0.62f, 0.28f, 0.95f));
            UiTheme.Fill(new Rect(paceBar.x, paceBar.y, paceBar.width * paceFill, paceBar.height), paceCol);
            if (UiTheme.Btn(new Rect(pace.xMax - 196f, pace.y + 2f, 188f, 20f),
                    "\u2060出招间隔 " + ArenaRuntime.MinActionGap.ToString("0.0") + "s（点我切换）", UiTheme.Button))
                ArenaRuntime.CycleActionGap();
            // 连战/小队：提示下一位出场的人
            if (ArenaRuntime.ChainActive && (ArenaRuntime.ChainLeft.Count > 1 || ArenaRuntime.ChainRight.Count > 1))
            {
                var qr = new Rect(r.x, pr.yMax + 30f, r.width, 22f);
                GUI.Box(qr, "", UiTheme.Box);
                string ql = ArenaRuntime.ChainLeft.Count > 1 ? ArenaRuntime.NameOfBuild(ArenaRuntime.ChainLeft[1]) : "—";
                string qrr = ArenaRuntime.ChainRight.Count > 1 ? ArenaRuntime.NameOfBuild(ArenaRuntime.ChainRight[1]) : "—";
                GUI.Label(new Rect(qr.x + 8f, qr.y + 2f, qr.width - 16f, 18f),
                    "⁠下一位　左：" + ql + "　右：" + qrr, UiTheme.Small);
            }
            if (resumeGuard) GUI.enabled = prevEnabled;
        }

        private static void DrawHoverTip(int side, Rect barRect, float vw, float vh)
        {
            var m = CombatManager.Instance;
            if (m == null) return;
            var build = side == 0 ? ArenaRuntime.LeftBuild : ArenaRuntime.RightBuild;
            var stat = (side == 0 ? m.PlayerAction : m.EnemyAction)?.Stat?.Data;
            if (build == null || stat == null) return;

            var lines = new System.Collections.Generic.List<string>();
            lines.Add((side == 0 ? "\u2060【左方】" : "\u2060【右方】") + ArenaData.Loc(stat.GetNameKey(), stat.Name));
            lines.Add($"\u2060血量 {stat.MaxHealth}　气力 {stat.MaxStamina}　刀剑 {stat.Sword}　拳掌 {stat.Fist}　暗器 {stat.MartialWeapon}　内功 {stat.Internal}");

            var talents = new System.Collections.Generic.List<string>();
            foreach (var entry in ArenaData.ActiveTalents(build, ArenaData.GetCharacter(build.CharId)?.Stat?.TalentItems))
            {
                var t = ArenaData.GetTalent(entry.Key);
                talents.Add((t?.Name ?? entry.Key) + " Lv" + entry.Value.Level);
            }
            lines.Add("\u2060技能（" + talents.Count + "）：" + (talents.Count > 0 ? string.Join("、", talents.GetRange(0, Mathf.Min(8, talents.Count))) + (talents.Count > 8 ? "…" : "") : "无"));

            if (build.Supports != null && build.Supports.Count > 0)
            {
                foreach (var key in build.Supports)
                {
                    var sp = ArenaData.GetSupport(key);
                    lines.Add("\u2060助战：" + Trim(sp != null ? sp.Desc : key, 46));
                }
            }
            else
            {
                lines.Add("\u2060助战：无");
            }
            lines.Add("\u2060武学：" + build.Books.Count + " 门　（点击“资料”查看全部）");

            float width = 560f;
            float height = 12f + lines.Count * 22f;
            // 按悬停的那一半贴边显示：左半 → 贴左边；右半 → 右对齐贴右边
            // （以前两半都固定在 barRect.x，导致悬停右侧时提示跑到屏幕左边）
            float x = side == 0 ? barRect.x : barRect.xMax - width;
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, vw - width));
            float y = barRect.yMax + 4f;
            if (y + height > vh) y = Mathf.Max(0f, barRect.y - height - 6f);
            var box = new Rect(x, y, width, height);
            GUI.Box(box, "", UiTheme.Box);
            for (int i = 0; i < lines.Count; i++)
                GUI.Label(new Rect(box.x + 10f, box.y + 6f + i * 22f, box.width - 20f, 20f), lines[i],
                    i == 0 ? UiTheme.SubTitle : UiTheme.Small);
        }

        private static readonly string[][] StatRows =
        {
            new[] { "hp", "\u2060血量" }, new[] { "mp", "\u2060气力上限" }, new[] { "str", "\u2060体力" },
            new[] { "sta", "\u2060内力" }, new[] { "dex", "\u2060轻功" }, new[] { "talk", "\u2060嘴力" },
            new[] { "def", "\u2060防御加成" }, new[] { "sword", "\u2060刀剑" },
            new[] { "fist", "\u2060拳掌" }, new[] { "wpn", "\u2060暗器" }, 
            new[] { "yinyang", "⁠阴阳" },
            new[] { "pres", "\u2060抗毒" }, new[] { "pares", "\u2060抗麻" },
            new[] { "karma", "\u2060道德" }, new[] { "disp", "\u2060性情" }, new[] { "beh", "\u2060处世" },
            new[] { "training", "\u2060修养" },
            new[] { "mental", "⁠心相" }
        };

        private static void SetSupportLimit(int value)
        {
            if (NetSession.IsClient) return;
            ArenaRuntime.MaxSupports = Mathf.Clamp(value, 0, 8);
            ArenaRuntime.TrimSupports(ArenaRuntime.LeftBuild);
            ArenaRuntime.TrimSupports(ArenaRuntime.RightBuild);
            MarkDirty();
        }

        /// <summary>让分：把两侧的血量/气力按较低一方取齐（写入数值覆盖）。</summary>
        /// <summary>4.23.30：某项数值里属于装备的那一份（数值页键）。</summary>
        private static int EquipValue(Preview p, string ovKey)
        {
            if (p == null || p.Equip == null || string.IsNullOrEmpty(ovKey)) return 0;
            int idx = ArenaData.OverrideIndex(ovKey);
            return (idx >= 0 && idx < p.Equip.Length) ? p.Equip[idx] : 0;
        }

        /// <summary>4.23.31：某项数值里属于武学（秘笈）的那一份（数值页键）。</summary>
        private static int BookValue(Preview p, string ovKey)
        {
            if (p == null || p.Book == null || string.IsNullOrEmpty(ovKey)) return 0;
            int idx = ArenaData.OverrideIndex(ovKey);
            return (idx >= 0 && idx < p.Book.Length) ? p.Book[idx] : 0;
        }

        /// <summary>4.23.37：某项数值里属于天赋被动的那一份（数值页键）。</summary>
        private static int TalentValue(Preview p, string ovKey)
        {
            if (p == null || p.Talent == null || string.IsNullOrEmpty(ovKey)) return 0;
            int idx = ArenaData.OverrideIndex(ovKey);
            return (idx >= 0 && idx < p.Talent.Length) ? p.Talent[idx] : 0;
        }

        /// <summary>「含 武学／装备／天赋」那一段的可选文字（符号统一交给 Zh.Sign）。</summary>
        private static string ExtraText(int bookVal, int equipVal, int talentVal)
        {
            string s = "";
            if (bookVal != 0) s += "武学 " + Zh.Sign(bookVal);
            if (equipVal != 0) s += (s.Length > 0 ? "／" : "") + "装备 " + Zh.Sign(equipVal);
            if (talentVal != 0) s += (s.Length > 0 ? "／" : "") + "技能 " + Zh.Sign(talentVal);
            return s;
        }

        private static void Equalize(string key)
        {
            if (_leftPreview == null || _rightPreview == null) return;
            int lv = key == "hp" ? _leftPreview.Hp : _leftPreview.Stamina;
            int rv = key == "hp" ? _rightPreview.Hp : _rightPreview.Stamina;
            if (lv <= 0 || rv <= 0) return;
            int v = Mathf.Max(1, Mathf.Min(lv, rv));
            // 4.23.31：让的是「总量」，覆盖里存自身数值，所以两侧各自减掉自己的武学 + 装备那两份
            int eqL = EquipValue(_leftPreview, key) + BookValue(_leftPreview, key) + TalentValue(_leftPreview, key);
            int eqR = EquipValue(_rightPreview, key) + BookValue(_rightPreview, key) + TalentValue(_rightPreview, key);
            if (ArenaRuntime.LeftBuild != null) ArenaRuntime.LeftBuild.Overrides[key] = Mathf.Max(1, v - eqL);
            if (ArenaRuntime.RightBuild != null) ArenaRuntime.RightBuild.Overrides[key] = Mathf.Max(1, v - eqR);
            ArenaRuntime.ConfigStatus = "⁠已让分：" + (key == "hp" ? "血量" : "气力") + " " + v;
            MarkDirty();
        }

        private static int PreviewValue(Preview p, string key)
        {
            if (p == null) return 0;
            switch (key)
            {
                case "hp": return p.Hp;
                case "mp": return p.Stamina;
                case "str": return p.Strength;
                case "sta": return p.StaminaAttr;
                case "dex": return p.Dex;
                case "talk": return p.Talk;
                case "fate": return p.Fate;
                case "def": return p.Def;
                case "sword": return p.Sword;
                case "fist": return p.Fist;
                case "wpn": return p.Weapon;
                case "inner": return p.Internal;
                case "yinyang": return p.Internal;
                case "pres": return p.PoisonRes;
                case "pares": return p.ParaRes;
                case "training": return p.Training;
                case "karma": return p.Karma;
                case "disp": return p.Disp;
                case "beh": return p.Beh;
                case "mental": return p.Mental;
                default: return 0;
            }
        }

        private static void DrawStatList(Rect rect, FighterBuild build, bool isLeft)
        {
            if (build == null) return;
            var preview = isLeft ? _leftPreview : _rightPreview;
            float rowH = 36f;
            float contentH = StatRows.Length * rowH + 4f;
            var view = isLeft ? _leftView : _rightView;
            ScrollWheelFallback(rect, ref view.Scroll, contentH);
            view.Scroll = GUI.BeginScrollView(rect, view.Scroll, new Rect(0, 0, rect.width - 20f, contentH));

            for (int i = 0; i < StatRows.Length; i++)
            {
                string key = StatRows[i][0];
                string label = StatRows[i][1];
                string ovKey = key == "yinyang" ? "inner" : key;
                var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                int baseValue = PreviewValue(preview, key);
                bool has = build.Overrides.TryGetValue(ovKey, out int val);
                int equipVal = EquipValue(preview, ovKey);
                int bookVal = BookValue(preview, ovKey);
                int talentVal = TalentValue(preview, ovKey);
                if (has) UiTheme.Fill(r, new Color(0.93f, 0.86f, 0.68f, 0.55f));

                GUI.Label(new Rect(r.x + 8f, r.y + 6f, 110f, 22f), label, UiTheme.Label);
                // 4.23.31：显示的还是总量；改过的行把「自身 + 武学 + 装备」拆开写，一眼能看出谁被吞了
                // 4.23.32：武学 / 装备可能是负加成，符号统一交给 Zh.Sign（以前会拼成「武学 +-30」）
                string extra = ExtraText(bookVal, equipVal, talentVal);
                string valueText = has
                    ? (val + bookVal + equipVal + talentVal) + "（已改：自身 " + val
                        + (bookVal != 0 ? "　武学 " + Zh.Sign(bookVal) : "")
                        + (equipVal != 0 ? "　装备 " + Zh.Sign(equipVal) : "")
                        + (talentVal != 0 ? "　技能 " + Zh.Sign(talentVal) : "") + "）"
                    : baseValue + (extra.Length > 0 ? "（含" + extra + "）" : "");
                GUI.Label(new Rect(r.x + 118f, r.y + 6f, Mathf.Max(120f, r.xMax - 300f - 130f), 22f), valueText, UiTheme.Small);

                float bx = r.xMax - 300f;
                if (UiTheme.Btn(new Rect(bx, r.y + 4f, 42f, 26f), "-10", UiTheme.Button)) Delta(key, -10, baseValue);
                if (UiTheme.Btn(new Rect(bx + 46f, r.y + 4f, 36f, 26f), "-1", UiTheme.Button)) Delta(key, -1, baseValue);
                if (UiTheme.Btn(new Rect(bx + 86f, r.y + 4f, 36f, 26f), "+1", UiTheme.Button)) Delta(key, 1, baseValue);
                if (UiTheme.Btn(new Rect(bx + 126f, r.y + 4f, 42f, 26f), "+10", UiTheme.Button)) Delta(key, 10, baseValue);
                if (UiTheme.Btn(new Rect(bx + 174f, r.y + 4f, 70f, 26f), "\u2060重置", UiTheme.Button))
                {
                    build.Overrides.Remove(ovKey);
                    MarkDirty();
                }
            }
            GUI.EndScrollView();
        }

        private static void Delta(string key, int delta, int baseValue)
        {
            var build = _statSide ? ArenaRuntime.LeftBuild : ArenaRuntime.RightBuild;
            if (build == null) return;
            string ovKey = key == "yinyang" ? "inner" : key;
            // 4.23.31：baseValue 是「总量」，先减掉武学 + 装备那两份，自身数值才是加减的起点
            if (!build.Overrides.TryGetValue(ovKey, out int cur))
            {
                var pv = _statSide ? _leftPreview : _rightPreview;
                cur = Mathf.Max(0, baseValue - BookValue(pv, ovKey) - EquipValue(pv, ovKey) - TalentValue(pv, ovKey));
            }
            build.Overrides[ovKey] = Mathf.Clamp(cur + delta, (ovKey == "hp" || ovKey == "mp") ? 1 : 0, 99999);
            MarkDirty();
        }

        private static void DrawScenePicker(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.55f));
            float w = Mathf.Min(920f, vw - 60f);
            float h = Mathf.Min(760f, vh - 60f);
            var win = UiTheme.Place(vw, vh, w, h, "scene"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "scene");
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 500f, 38f), "\u2060选择对战背景", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 620f, win.y + 14f, 140f, 32f),
                    ArenaRuntime.SceneRandom ? "\u2060随机：开" : "\u2060随机：关",
                    ArenaRuntime.SceneRandom ? UiTheme.ButtonOn : UiTheme.Button))
                ArenaRuntime.SetSceneRandom(!ArenaRuntime.SceneRandom);
            if (UiTheme.Btn(new Rect(win.xMax - 470f, win.y + 14f, 210f, 32f),
                    ArenaRuntime.AutoNextScene ? "\u2060自动下一项：开" : "\u2060自动下一项：关",
                    ArenaRuntime.AutoNextScene ? UiTheme.ButtonOn : UiTheme.Button))
                ArenaRuntime.AutoNextScene = !ArenaRuntime.AutoNextScene;
            if (UiTheme.Btn(new Rect(win.xMax - 250f, win.y + 14f, 130f, 32f), "\u2060保存设置", UiTheme.ButtonOn))
            {
                ArenaRuntime.SaveCurrentAsDefault();
                ArenaRuntime.ConfigStatus = "\u2060已保存，下次启动生效";
            }
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "\u2060关闭", UiTheme.Button))
                _scenePicker = false;

            // 4.23.62：随机池范围（点背景右侧「加入池 / 移出池」调整）
            string scenePoolHint = "随机池：" + ArenaRuntime.ScenePoolSizeLabel()
                + (ArenaRuntime.SceneRandom ? "　池默认是全部；点右侧「移出池」缩小范围，点「加入池」放回来" : "　随机：关 时按手选那个放；点右侧「移出池」缩小范围、点「加入池」放回来");
            UiTheme.LabelFit(new Rect(win.x + 20f, win.y + 58f, win.width - 200f, 22f), scenePoolHint, UiTheme.Hint);
            if (UiTheme.Btn(new Rect(win.xMax - 170f, win.y + 56f, 150f, 26f), "\u2060随机池：全部", UiTheme.Button))
                ArenaRuntime.ResetScenePool();
            var listRect = new Rect(win.x + 20f, win.y + 86f, win.width - 40f, win.height - 106f);
            var rows = ArenaData.Scenes.Where(x => x.AddressKey == null).ToList();
            if (!_sceneThumbsRequested)
            {
                _sceneThumbsRequested = true;
                foreach (var sc in ArenaData.Scenes)
                    if (sc.Back == null && sc.AddressKey != null)
                        ArenaData.EnsureBack(sc, null);
            }
            float rowH = 92f;
            float contentH = Mathf.Max(listRect.height, (rows.Count + 1) * rowH + 4f);
            ScrollWheelFallback(listRect, ref _sceneScroll, contentH);
            _sceneScroll = GUI.BeginScrollView(listRect, _sceneScroll, new Rect(0, 0, listRect.width - 20f, contentH));

            var defRect = new Rect(0f, 0f, listRect.width - 20f, rowH - 6f);
            if (UiTheme.Btn(defRect, "\u2060使用默认背景", (ArenaRuntime.SceneRandom || ArenaRuntime.SceneLevelName != null) ? UiTheme.Button : UiTheme.ButtonOn))
            {
                string def = ArenaRuntime.DefaultBackgroundName;
                ArenaRuntime.SceneRandom = false;
                ArenaRuntime.SceneLevelName = (!string.IsNullOrEmpty(def) && ArenaData.GetScene(def) != null) ? def : null;
                _scenePicker = false;
            }

            for (int i = 0; i < rows.Count; i++)
            {
                var sc = rows[i];
                var r = new Rect(0f, (i + 1) * rowH, listRect.width - 20f, rowH - 6f);
                bool on = !ArenaRuntime.SceneRandom && ArenaRuntime.SceneLevelName == sc.Name;
                UiTheme.Fill(r, on ? new Color(0.93f, 0.86f, 0.68f, 0.55f) : new Color(0.98f, 0.97f, 0.93f, 0.35f));
                // 4.23.62：整行按钮缩到池按钮左侧，否则右侧「加入池 / 移出池」永远点不到。
                if (UiTheme.Btn(new Rect(r.x, r.y, r.width - 146f, r.height), "", on ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    ArenaRuntime.SceneRandom = false;
                    if (string.IsNullOrEmpty(sc.Name))
                    {
                        string def = ArenaRuntime.DefaultBackgroundName;
                        ArenaRuntime.SceneLevelName = (!string.IsNullOrEmpty(def) && ArenaData.GetScene(def) != null) ? def : null;
                    }
                    else
                    {
                        ArenaRuntime.SceneLevelName = sc.Name;
                    }
                    ArenaRuntime.ApplySceneVisuals(CombatManager.Instance);
                }
                var thumb = new Rect(r.x + 8f, r.y + 6f, 150f, 80f);
                if (sc.Back != null) UiTheme.Sprite(thumb, sc.Back);
                else
                {
                    UiTheme.Fill(thumb, new Color(0.80f, 0.76f, 0.68f, 1f));
                    GUI.Label(thumb, "⁠背景", UiTheme.Chip);
                }
                GUI.Label(new Rect(r.x + 168f, r.y + 8f, r.width - 420f, 24f),
                    string.IsNullOrEmpty(sc.Desc) ? sc.Name : sc.Desc, UiTheme.SubTitle);
                GUI.Label(new Rect(r.x + 168f, r.y + 34f, r.width - 420f, 18f),
                    sc.AddressKey != null ? "⁠内置背景" : sc.Name, UiTheme.Chip);
                if (!string.IsNullOrEmpty(sc.Name))
                {
                    bool sceneInPool = ArenaRuntime.ScenePoolAllows(sc.Name);
                    if (UiTheme.Btn(new Rect(r.xMax - 128f, r.y + 26f, 118f, 32f),
                            sceneInPool ? "\u2060移出池" : "\u2060加入池", sceneInPool ? UiTheme.ButtonOn : UiTheme.Button))
                    {
                        var allNames = new List<string>();
                        for (int k = 0; k < rows.Count; k++)
                            if (rows[k] != null && !string.IsNullOrEmpty(rows[k].Name)) allNames.Add(rows[k].Name);
                        ArenaRuntime.ToggleScenePool(sc.Name, allNames);
                    }
                }
            }
            GUI.EndScrollView();
        }

        private static void DrawInspect(float vw, float vh)
        {
            float w = Mathf.Min(1480f, vw - 40f);
            float h = Mathf.Min(840f, vh - 40f);
            var win = UiTheme.Place(vw, vh, w, h, "inspect"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "inspect");
            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.55f));
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 600f, 38f), "\u2060对战资料（技能 / 助战 / 武学）", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 150f, win.y + 14f, 130f, 32f), "\u2060继续战斗", UiTheme.ButtonOn))
                ArenaRuntime.SetInspect(false);

            float colW = (win.width - 60f) / 2f;
            var left = new Rect(win.x + 20f, win.y + 60f, colW, win.height - 80f);
            var right = new Rect(win.x + 40f + colW, win.y + 60f, colW, win.height - 80f);
            DrawInspectSide(left, true, ref _inspectScrollL);
            DrawInspectSide(right, false, ref _inspectScrollR);
        }

        private static void DrawInspectSide(Rect rect, bool isLeft, ref Vector2 scroll)
        {
            var m = CombatManager.Instance;
            if (m == null) return;
            var action = isLeft ? m.PlayerAction : m.EnemyAction;
            var build = isLeft ? ArenaRuntime.LeftShown : ArenaRuntime.RightShown;
            var stat = action?.Stat?.Data;

            GUI.Box(rect, "", UiTheme.Box);
            // GUILayout 的滚动区收不到滚轮事件，这里补一个兜底（与 ScrollWheelFallback 一致）
            if (Event.current.type == EventType.ScrollWheel && rect.Contains(Event.current.mousePosition))
            {
                scroll.y = Mathf.Max(0f, scroll.y + Event.current.delta.y * 30f);
                Event.current.Use();
            }
            GUILayout.BeginArea(new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, rect.height - 16f));
            scroll = GUILayout.BeginScrollView(scroll);

            string who = stat != null ? ArenaData.Loc(stat.GetNameKey(), stat.Name) : "";
            GUILayout.Label((isLeft ? "\u2060【左方】" : "\u2060【右方】") + who, UiTheme.SubTitle);
            if (stat != null)
            {
                GUILayout.Label("\u2060血量 " + stat.MaxHealth + "　气力 " + stat.MaxStamina + "　体力 " + stat.Strength + "　内力 " + stat.Stamina + "　轻功 " + stat.Dexterity, UiTheme.Small);
                GUILayout.Label("\u2060刀剑 " + stat.Sword + "　拳掌 " + stat.Fist + "　暗器 " + stat.MartialWeapon + "　内功 " + stat.Internal + "　防御加成 " + stat.Defence, UiTheme.Small);
            }

            GUILayout.Space(6f);
            GUILayout.Label("\u2060—— 技能 ——", UiTheme.SubTitle);
            if (build != null)
            {
                foreach (var entry in ArenaData.ActiveTalents(build, ArenaData.GetCharacter(build.CharId)?.Stat?.TalentItems))
                {
                    var t = ArenaData.GetTalent(entry.Key);
                    GUILayout.Label((t?.Name ?? entry.Key) + "  Lv " + entry.Value.Level, UiTheme.Label);
                    if (!string.IsNullOrEmpty(t?.Desc)) GUILayout.Label(t.Desc, UiTheme.SmallWrap);
                }
                build = ArenaData.BattleEffects(build);
            }

            GUILayout.Space(6f);
            GUILayout.Label("\u2060—— 助战 ——", UiTheme.SubTitle);
            if (build?.Supports != null && build.Supports.Count > 0)
            {
                foreach (var key in build.Supports)
                {
                    var sp = ArenaData.GetSupport(key);
                    GUILayout.Label(sp != null ? sp.Desc : key, UiTheme.SmallWrap);
                }
            }
            else
            {
                GUILayout.Label("\u2060（未选择助战）", UiTheme.Small);
            }

            GUILayout.Space(6f);
            GUILayout.Label("\u2060—— 武学 ——", UiTheme.SubTitle);
            if (build?.Books != null && build.Books.Count > 0)
            {
                foreach (var kv in build.Books)
                {
                    var b = ArenaData.GetBook(kv.Key);
                    GUILayout.Label((b != null ? b.Name : kv.Key) + "  Lv " + kv.Value, UiTheme.Label);
                }
            }
            else
            {
                GUILayout.Label("\u2060（未选择武学）", UiTheme.Small);
            }

            GUILayout.Space(6f);
            GUILayout.Label("⁠—— 词条 ——", UiTheme.SubTitle);
            if (build?.Specials != null && build.Specials.Count > 0)
            {
                // 可叠加词条会重复出现，摘要里合并成「名称 ×N」
                var seenKeys = new List<string>();
                foreach (var key in build.Specials)
                {
                    if (string.IsNullOrEmpty(key) || seenKeys.Contains(key)) continue;
                    seenKeys.Add(key);
                    int n = 0;
                    foreach (var k0 in build.Specials) if (k0 == key) n++;
                    var sp = ArenaData.GetSpecial(key);
                    string nm = sp != null ? sp.Name : key;
                    GUILayout.Label(n > 1 ? nm + " ×" + n : nm, UiTheme.Label);
                    if (sp != null && !string.IsNullOrEmpty(sp.Desc))
                        GUILayout.Label("⁠[决斗] " + sp.Desc, UiTheme.Small);
                }
            }
            else
            {
                GUILayout.Label("⁠（未选择词条）", UiTheme.Small);
            }
            
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static Vector2 _pauseWidgetPos;
        private static bool _draggingPauseWidget;
        private static Vector2 _pauseLastMouse;
        private static void DrawStartGun(float vw, float vh)
        {
            float w = 620f, h = 240f;
            var win = UiTheme.Place(vw, vh, w, h, "gun"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "gun");
            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.45f));
            GUI.Box(win, "", UiTheme.Window);
            UiTheme.Fill(new Rect(win.x, win.y, win.width, 5f), UiTheme.Gold);
            GUI.Label(new Rect(win.x, win.y + 28f, win.width, 60f), "⁠发令枪",
                UiTheme.Derived(UiTheme.Title, 34, TextAnchor.MiddleCenter, "u8", false));
            GUI.Label(new Rect(win.x, win.y + 92f, win.width, 24f), "⁠对战已就绪，点击开始后自动战斗才会启动",
                UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u9", false));
            if (UiTheme.Btn(new Rect(win.x + 90f, win.y + 150f, 220f, 50f), "⁠开始对战", UiTheme.ButtonOn))
                ArenaRuntime.FireStartGun();
            if (UiTheme.Btn(new Rect(win.x + 330f, win.y + 150f, 200f, 50f), "⁠关闭发令枪", UiTheme.Button))
            {
                ArenaRuntime.SetStartGun(false);
            }
        }

        private static void DrawPause(float vw, float vh)
        {
            if (ArenaRuntime.PauseHidden)
            {
                float ww = 400f, wh = 136f;
                if (_pauseWidgetPos == Vector2.zero) _pauseWidgetPos = new Vector2((vw - ww) / 2f, 16f);
                _pauseWidgetPos.x = Mathf.Clamp(_pauseWidgetPos.x, 0f, Mathf.Max(0f, vw - ww));
                _pauseWidgetPos.y = Mathf.Clamp(_pauseWidgetPos.y, 0f, Mathf.Max(0f, vh - wh));
                var wr = new Rect(_pauseWidgetPos.x, _pauseWidgetPos.y, ww, wh);
                GUI.Box(wr, "", UiTheme.Box);
                // drag by the title grip
                var mouse = MouseTopLeft();
                var grip = new Rect(wr.x, wr.y, wr.width, 28f);
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && HitGui(grip, mouse))
                {
                    _draggingPauseWidget = true;
                    _dragStartAt = Time.realtimeSinceStartup;
                    _pauseLastMouse = mouse;
                    Event.current.Use();
                }
                if (_draggingPauseWidget)
                {
                    if (Event.current.type == EventType.MouseDrag || Event.current.type == EventType.MouseMove)
                    {
                        Vector2 d = mouse - _pauseLastMouse;
                        if (d.sqrMagnitude > 0.01f)
                        {
                            _pauseWidgetPos += d / Mathf.Max(0.1f, UiTheme.Scale);
                            _pauseLastMouse = mouse;
                        }
                        Event.current.Use();
                    }
                    else if (Event.current.type == EventType.MouseUp || DragReleasedByPolling())
                    {
                        _draggingPauseWidget = false;
                        Event.current.Use();
                    }
                }
                GUI.Label(new Rect(wr.x + 10f, wr.y + 4f, wr.width - 20f, 22f), "⁠≡ 暂停中（按住此栏拖动）", UiTheme.SubTitle);
                if (UiTheme.Btn(new Rect(wr.x + 10f, wr.y + 32f, wr.width - 20f, 44f), "⁠继续战斗", UiTheme.ButtonOn))
                {
                    _liveWindow = false;
                    ArenaRuntime.SetPaused(false);
                    Event.current.Use();
                }
                if (UiTheme.Btn(new Rect(wr.x + 10f, wr.y + 84f, 180f, 38f), "⁠展开菜单", UiTheme.Button))
                    ArenaRuntime.SetPauseHidden(false);
                GUI.Label(new Rect(wr.x + 200f, wr.y + 90f, wr.width - 210f, 26f), "⁠Esc 直接继续", UiTheme.Small);
                return;
            }
            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.55f));
            // 4 个按钮一排（继续 / 返回 / 导出诊断 / 战斗调整），窗口加宽到 700
            float w = 700f;
            float h = 230f;
            var win = UiTheme.Place(vw, vh, w, h, "pause"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "pause");
            GUI.Box(win, "", UiTheme.Window);
            UiTheme.Fill(new Rect(win.x, win.y, win.width, 5f), UiTheme.Gold);
            GUI.Label(new Rect(win.x, win.y + 24f, win.width, 60f), "⁠已暂停",
                UiTheme.Derived(UiTheme.Title, 34, TextAnchor.MiddleCenter, "u10", false));
            GUI.Label(new Rect(win.x, win.y + 86f, win.width, 24f), "⁠按 Esc 恢复战斗",
                UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u11", false));

            float by = win.y + win.height - 72f;
            if (UiTheme.Btn(new Rect(win.x + 50f, by, 140f, 44f), "⁠继续", UiTheme.ButtonOn))
            {
                _liveWindow = false;
                ArenaRuntime.SetPaused(false);
            }
            if (UiTheme.Btn(new Rect(win.x + 208f, by, 140f, 44f), "⁠返回", UiTheme.Button))
            {
                _liveWindow = false;
                ArenaRuntime.SetPaused(false);
                ArenaRuntime.LeaveArena();
            }
            if (UiTheme.Btn(new Rect(win.x + 366f, by, 150f, 44f), "⁠导出诊断", UiTheme.Button))
                ArenaRuntime.ExportDiagnostics();
            if (UiTheme.Btn(new Rect(win.x + 524f, by, 150f, 44f), "⁠战斗调整", _liveWindow ? UiTheme.ButtonOn : UiTheme.Button))
                OpenLiveWindow();
        }

        private static void DrawMusicPicker(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.55f));
            float w = Mathf.Min(860f, vw - 60f);
            float h = Mathf.Min(720f, vh - 60f);
            var win = UiTheme.Place(vw, vh, w, h, "music"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "music");
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 240f, 38f), "\u2060选择战斗音乐", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.x + 264f, win.y + 14f, 96f, 32f),
                    ArenaRuntime.MusicMuted ? "\u2060静音：开" : "\u2060静音：关",
                    ArenaRuntime.MusicMuted ? UiTheme.ButtonOn : UiTheme.Button))
            {
                // 4.23.28：静音后选人界面与战斗场景都不再放音乐
                ArenaRuntime.SetMusicMuted(!ArenaRuntime.MusicMuted);
            }
            // 4.23.54：随机曲目开关（每场开打前从曲库里重新抽一首）
            if (UiTheme.Btn(new Rect(win.x + 366f, win.y + 14f, 96f, 32f),
                    ArenaRuntime.MusicRandom ? "⁠随机：开" : "⁠随机：关",
                    ArenaRuntime.MusicRandom ? UiTheme.ButtonOn : UiTheme.Button))
                ArenaRuntime.SetMusicRandom(!ArenaRuntime.MusicRandom);
            if (UiTheme.Btn(new Rect(win.x + 468f, win.y + 14f, 152f, 32f),
                    ArenaRuntime.AutoNextMusic ? "\u2060自动下一项：开" : "\u2060自动下一项：关",
                    ArenaRuntime.AutoNextMusic ? UiTheme.ButtonOn : UiTheme.Button))
                ArenaRuntime.AutoNextMusic = !ArenaRuntime.AutoNextMusic;
            if (UiTheme.Btn(new Rect(win.xMax - 220f, win.y + 14f, 120f, 32f), "\u2060保存设置", UiTheme.ButtonOn))
            {
                ArenaRuntime.SaveCurrentAsDefault();
                ArenaRuntime.ConfigStatus = "\u2060已保存，下次启动生效";
            }
            if (UiTheme.Btn(new Rect(win.xMax - 90f, win.y + 14f, 70f, 32f), "\u2060关闭", UiTheme.Button))
                _musicPicker = false;

            // 4.23.59：随机池范围（点曲目右侧「入池 / 出池」调整）
            string musicPoolHint = "随机池：" + ArenaRuntime.MusicPoolSizeLabel()
                + (ArenaRuntime.MusicRandom ? "　池默认是全部；点右侧「移出池」缩小范围，点「加入池」放回来" : "　随机：关 时按手选那首放；点右侧「移出池」缩小范围、点「加入池」放回来");
            UiTheme.LabelFit(new Rect(win.x + 20f, win.y + 58f, win.width - 200f, 22f), musicPoolHint, UiTheme.Hint);
            if (UiTheme.Btn(new Rect(win.xMax - 170f, win.y + 56f, 150f, 26f), "\u2060随机池：全部", UiTheme.Button))
            {
                ArenaRuntime.ResetMusicPool();
                ArenaRuntime.MusicSchemeIndex = -1;
            }

            // 4.23.70：随机曲目「方案」——把当前池存成一套，点 chip 直接套用
            ArenaRuntime.EnsureMusicSchemes();
            GUI.Label(new Rect(win.x + 20f, win.y + 88f, 46f, 26f), "\u2060方案", UiTheme.Small);
            _musicSchemeName = GUI.TextField(new Rect(win.x + 66f, win.y + 86f, 132f, 28f), _musicSchemeName ?? "", 12, UiTheme.Field);
            if (UiTheme.Btn(new Rect(win.x + 204f, win.y + 86f, 96f, 28f), "\u2060存为方案", UiTheme.Button))
            {
                ArenaRuntime.SaveMusicScheme(_musicSchemeName);
                _musicSchemeName = "";
            }
            float scChipX = win.x + 306f;
            for (int si = 0; si < ArenaRuntime.MusicSchemes.Count; si++)
            {
                if (scChipX + 94f > win.xMax - 96f) break;
                var scheme = ArenaRuntime.MusicSchemes[si];
                if (UiTheme.Btn(new Rect(scChipX, win.y + 86f, 90f, 28f), scheme.Name,
                        ArenaRuntime.MusicSchemeIndex == si ? UiTheme.ButtonOn : UiTheme.Button))
                    ArenaRuntime.ApplyMusicScheme(si);
                scChipX += 94f;
            }
            if (ArenaRuntime.MusicSchemes.Count > 0
                && UiTheme.Btn(new Rect(win.xMax - 90f, win.y + 86f, 70f, 28f), "\u2060删方案", UiTheme.Button))
                ArenaRuntime.DeleteMusicScheme(ArenaRuntime.MusicSchemeIndex);
            var listRect = new Rect(win.x + 20f, win.y + 120f, win.width - 40f, win.height - 140f);
            var rows = ArenaData.Musics.ToList();
            float rowH = 46f;
            float contentH = Mathf.Max(listRect.height, (rows.Count + 1) * rowH + 4f);
            ScrollWheelFallback(listRect, ref _musicScroll, contentH);
            _musicScroll = GUI.BeginScrollView(listRect, _musicScroll, new Rect(0, 0, listRect.width - 20f, contentH));

            var defRect = new Rect(0f, 0f, listRect.width - 20f, rowH - 4f);
            if (UiTheme.Btn(defRect, "\u2060使用关卡默认音乐", ArenaRuntime.MusicIndex < 0 ? UiTheme.ButtonOn : UiTheme.Button))
            {
                ArenaRuntime.MusicIndex = -1;
                ArenaRuntime.MusicRandom = false;
                _musicPicker = false;
            }

            for (int i = 0; i < rows.Count; i++)
            {
                var mu = rows[i];
                int index = ArenaData.Musics.IndexOf(mu);
                var r = new Rect(0f, (i + 1) * rowH, listRect.width - 20f, rowH - 4f);
                bool on = ArenaRuntime.MusicIndex == index;
                if (on) UiTheme.Fill(r, new Color(0.93f, 0.86f, 0.68f, 0.55f));
                // 4.23.62：整行按钮不能压住右侧「加入池 / 移出池」——IMGUI 里先画的控件先吃掉点击，后面的点不到。
                if (UiTheme.Btn(new Rect(r.x, r.y, r.width - 116f, r.height), "", on ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    ArenaRuntime.MusicIndex = index;
                    ArenaRuntime.MusicRandom = false;
                    if (ArenaRuntime.MusicMuted) ArenaRuntime.ConfigStatus = "⁠已静音：先把「静音：开」关掉才能试听";
                    ArenaRuntime.PlaySelectedMusic();
                }
                bool musicInPool = ArenaRuntime.MusicPoolAllows(mu.Key);
                if (UiTheme.Btn(new Rect(r.xMax - 106f, r.y + 8f, 96f, r.height - 16f),
                        musicInPool ? "\u2060移出池" : "\u2060加入池", musicInPool ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    var allKeys = new List<string>();
                    for (int k = 0; k < rows.Count; k++) if (rows[k] != null) allKeys.Add(rows[k].Key);
                    ArenaRuntime.ToggleMusicPool(mu.Key, allKeys);
                    ArenaRuntime.MusicSchemeIndex = -1;   // 手动改池 = 退出方案
                }
                GUI.Label(new Rect(r.x + 8f, r.y + 4f, r.width - 130f, 22f), mu.Name, UiTheme.Label);
                GUI.Label(new Rect(r.x + 8f, r.y + 24f, r.width - 130f, 16f), mu.Key, UiTheme.Chip);
            }
            GUI.EndScrollView();
        }

        /// <summary>
        /// 4.26.9：联机对局打完这一局的过场 —— 不弹带按钮的结算窗。
        /// 以前那个窗上的「再战 / 更换配置 / 返回」都会改本机配置或直接离场，
        /// 一按就走 LeaveArena → SendBye，两边立刻断线。这里只报一句结果，
        /// 2.5 秒后由 ArenaRuntime.ReturnToLobbyAfterBattle() 自动回到选人界面。
        /// </summary>
        private static void DrawNetResult(float vw, float vh)
        {
            var m = CombatManager.Instance;
            float w = Mathf.Min(580f, vw - 40f);
            bool inResult = NetSession.InResult;
            // 4.29.11：底下多了「再战 / 调整」按钮和一行投票状态；4.29.12：再加一行「不等了」
            float h = inResult ? 352f : 320f;
            var win = UiTheme.Place(vw, vh, w, h, "netresult");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "netresult");
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.3f));
            GUI.Box(win, "", UiTheme.Window);
            UiTheme.Fill(new Rect(win.x, win.y, win.width, 5f), ArenaRuntime.LeftWon ? UiTheme.Gold : UiTheme.Blue);
            GUI.Label(new Rect(win.x, win.y + 32f, win.width, 42f),
                "\u2060" + (ArenaRuntime.LeftWon ? "这一局你赢了" : "这一局你输了"),
                UiTheme.Derived(UiTheme.Title, 28, TextAnchor.MiddleCenter, "nr1", false));
            if (m != null)
                GUI.Label(new Rect(win.x, win.y + 78f, win.width, 24f),
                    "\u2060" + m.CurrentRounds + " 回合",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr2", false));
            // 4.29.7：系列赛（三局两胜 / 五局三胜）打到第几局、比分多少
            string serRows = ArenaRuntime.SeriesStatus();
            if (!string.IsNullOrEmpty(serRows))
                GUI.Label(new Rect(win.x, win.y + 100f, win.width, 24f),
                    "\u2060" + serRows,
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr7", false));
            // 4.29.4：这一局刚记完战绩，结算界面顺手亮出来
            NetRecord.EnsureLoaded();
            GUI.Label(new Rect(win.x, win.y + 126f, win.width, 24f),
                "\u2060" + NetRecord.Summary,
                UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr4", false));
            // 4.29.5：顺手报一下对这个人总共打了多少
            string vs = string.IsNullOrEmpty(NetSession.PeerName) ? "" : NetRecord.VsSummary(NetSession.PeerName);
            if (vs.Length > 0)
                GUI.Label(new Rect(win.x, win.y + 150f, win.width, 24f),
                    "\u2060" + vs,
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr6", false));
            if (!string.IsNullOrEmpty(NetRecord.Last))
                GUI.Label(new Rect(win.x, win.y + 174f, win.width, 24f),
                    "\u2060上一场：" + NetRecord.Last,
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr5", false));
            // 4.29.11：打完一局不再自动弹回选人界面 —— 两边各自选「再战 / 调整」，选同一样才继续
            string mine = NetSession.WantNext == 1 ? "再战" : (NetSession.WantNext == 0 ? "调整" : "还没选");
            string his = NetSession.PeerWantNext == 1 ? "再战" : (NetSession.PeerWantNext == 0 ? "调整" : "还没选");
            GUI.Label(new Rect(win.x, win.y + 200f, win.width, 24f),
                "\u2060你选了 " + mine + "　·　对面选了 " + his,
                UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr8", false));
            if (inResult && NetSession.Live)
            {
                float bw = 150f;
                float gap = 20f;
                float bx0 = win.x + (win.width - (bw * 2f + gap)) * 0.5f;
                if (UiTheme.Btn(new Rect(bx0, win.y + 228f, bw, 44f), "\u2060再 战",
                        NetSession.WantNext == 1 ? UiTheme.ButtonOn : UiTheme.Button))
                    NetSession.SendNextWant(1);
                if (UiTheme.Btn(new Rect(bx0 + bw + gap, win.y + 228f, bw, 44f), "\u2060调 整",
                        NetSession.WantNext == 0 ? UiTheme.ButtonOn : UiTheme.Button))
                    NetSession.SendNextWant(0);
                GUI.Label(new Rect(win.x, win.y + 274f, win.width, 24f),
                    "\u2060两边选一样才继续：都选「再战」直接再打一局，都选「调整」回选人界面",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr9", false));
                // 4.29.12：不能无限等下去 —— 对面走开了也得能回选人界面（60 秒后也会自己回）
                int left = Mathf.CeilToInt(NetSession.ResultSecondsLeft);
                if (UiTheme.Btn(new Rect(win.x + (win.width - 220f) * 0.5f, win.y + 304f, 220f, 36f),
                        "\u2060不等了，回选人界面（" + left + " 秒）", UiTheme.Button))
                    NetSession.LeaveResult("不想等了，先回选人界面：要再打一局，再点一次「请求开战」");
            }
            else if (!NetSession.Live)
            {
                // 4.29.11：对面在这个窗口里掉线了 —— 已经没人能再投票，留一个手动回选人界面的口子
                float ew = 200f;
                if (UiTheme.Btn(new Rect(win.x + (win.width - ew) * 0.5f, win.y + 232f, ew, 44f),
                        "\u2060返回选人界面", UiTheme.ButtonOn))
                {
                    // 4.29.15：结果窗还没关的话要走 LeaveResult，把 InResult / 投票一起清掉
                    if (NetSession.InResult) NetSession.LeaveResult("对面已经断线，这一局就到这里：要打再重新开房 / 进房");
                    else ArenaRuntime.NetAfterResult(false);
                }
                GUI.Label(new Rect(win.x, win.y + 282f, win.width, 26f),
                    "\u2060对面已经断线，这一局就到这里",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr0", false));
            }
            else if (NetBattle.ChainOn)
            {
                GUI.Label(new Rect(win.x, win.y + 236f, win.width, 26f),
                    "\u2060连战进行中：马上换人接着打…",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr3", false));
            }
            else
            {
                // 4.29.15：兜底出口。以前这里只有一句「马上回到选人界面」、一个按钮都没有 ——
                // 重连之后（或者结算流程被打断）结果窗就永久停在这一格，谁也回不去选人界面。
                float ew = 200f;
                if (UiTheme.Btn(new Rect(win.x + (win.width - ew) * 0.5f, win.y + 232f, ew, 44f),
                        "\u2060回到选人界面", UiTheme.ButtonOn))
                    ArenaRuntime.NetAfterResult(false);
                GUI.Label(new Rect(win.x, win.y + 282f, win.width, 26f),
                    "\u2060这一局已经结算完：点上面回选人界面",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "nr3", false));
            }
        }

        private static void DrawResult(float vw, float vh)
        {
            // 联机对局：走另一套「不弹按钮」的过场
            if (ArenaRuntime.NetResult)
            {
                DrawNetResult(vw, vh);
                return;
            }
            var m = CombatManager.Instance;
            float w = Mathf.Min(900f, vw - 40f);
            // 4.23.86：结算窗口多了一块「胜方 / 败方拿到什么」，所以窗口按内容长高。
            bool champion = !string.IsNullOrEmpty(ArenaRuntime.TChampion) && ArenaRuntime.Bracket != null && ArenaRuntime.Bracket.Finished;
            bool review = champion && _tourReview;
            float h = Mathf.Min(ArenaRuntime.TournamentActive || review ? 720f : (ArenaRuntime.HasRewardInfo ? 470f : 360f), vh - 40f);
            var win = UiTheme.Place(vw, vh, w, h, "result"); UiTheme.HandleDrag(UiTheme.TitleBar(win), "result");
            UiTheme.Fill(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.6f));
            GUI.Box(win, "", UiTheme.Window);
            UiTheme.Fill(new Rect(win.x, win.y, win.width, 5f), ArenaRuntime.LeftWon ? UiTheme.Gold : UiTheme.Blue);

            if (ArenaRuntime.TournamentActive || review)
            {
                DrawTournamentResult(win, review);
                return;
            }
            if (champion)
            {
                UiTheme.LabelFit(new Rect(win.x + 20f, win.y + 222f, win.width - 40f, 34f),
                    ArenaRuntime.TournamentChampionLabel + "　" + ArenaRuntime.TChampion + "　" + ArenaRuntime.Bracket.RecordText(ArenaRuntime.Bracket.Champion),
                    UiTheme.Derived(UiTheme.SubTitle, 22, TextAnchor.MiddleCenter, "u15", false));
                if (UiTheme.Btn(new Rect(win.xMax - 156f, win.y + 18f, 136f, 34f), "赛程回顾", UiTheme.Button))
                {
                    _tourReview = true;
                    _tourHistory = true;
                    _tourHistoryScroll = Vector2.zero;
                }
            }
            if (ArenaRuntime.SeriesPending)
            {
                GUI.Label(new Rect(win.x, win.y + 40f, win.width, 50f),
                    "\u2060第 " + (ArenaRuntime.LeftWins + ArenaRuntime.RightWins) + " 局结束",
                    UiTheme.Derived(UiTheme.Title, 30, TextAnchor.MiddleCenter, "u16", false));
                GUI.Label(new Rect(win.x, win.y + 110f, win.width, 44f),
                    "\u2060" + ArenaRuntime.SeriesScore + "　" + ArenaRuntime.SeriesLabel,
                    UiTheme.Derived(UiTheme.SubTitle, 26, TextAnchor.MiddleCenter, "u17", false));
                GUI.Label(new Rect(win.x, win.y + 170f, win.width, 30f),
                    "\u2060下一局即将开始…", UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u18", false));
                if (UiTheme.Btn(new Rect(win.x + 100f, win.y + 220f, 220f, 48f), "⁠再  战", UiTheme.ButtonOn))
                    ArenaRuntime.ContinueSeriesNow();
                if (UiTheme.Btn(new Rect(win.x + win.width / 2f - 100f, win.y + 220f, 200f, 48f), "⁠战  报", UiTheme.Button))
                    OpenMatchReport();
                if (UiTheme.Btn(new Rect(win.xMax - 320f, win.y + 220f, 220f, 48f), "⁠调  整", UiTheme.Button))
                    ArenaRuntime.AdjustSeries();
                return;
            }
            string winner = ArenaRuntime.LeftWon ? "\u2060左方胜利" : "\u2060右方胜利";
            if (champion) winner = "末场 · " + winner;
            string name = ArenaRuntime.NameOfBuild(ArenaRuntime.LeftWon ? ArenaRuntime.LeftBuild : ArenaRuntime.RightBuild);
            GUI.Label(new Rect(win.x, win.y + 40f, win.width, 60f), winner, UiTheme.Derived(UiTheme.Title, 40, TextAnchor.MiddleCenter, "u19", false));
            GUI.Label(new Rect(win.x, win.y + 110f, win.width, 36f), name, UiTheme.Derived(UiTheme.SubTitle, UiTheme.SubTitle.fontSize, TextAnchor.MiddleCenter, "u20", false));

            if (m != null)
            {
                GUI.Label(new Rect(win.x, win.y + 170f, win.width, 26f),
                    $"\u2060左：{ArenaRuntime.NameOf(ArenaRuntime.LeftBuild?.CharId)}　剩余 {ArenaRuntime.HpPct(m.PlayerAction) * 100f:0}%　"
                    + $"\u2060右：{ArenaRuntime.NameOf(ArenaRuntime.RightBuild?.CharId)}　剩余 {ArenaRuntime.HpPct(m.EnemyAction) * 100f:0}%",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u21", false));
                GUI.Label(new Rect(win.x, win.y + 196f, win.width, 24f),
                    "\u2060本局共 " + m.CurrentRounds + " 回合　｜　伤害输出 左 " + ArenaRuntime.DamageL + " / 右 " + ArenaRuntime.DamageR,
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u22", false));
            }

            // 4.23.86：非锦标赛的结算窗（含赛事已结束的冠军场）也把奖励写出来。
            if (ArenaRuntime.HasRewardInfo)
            {
                float rwY = ArenaRuntime.SeriesPending ? win.y + 286f
                    : (string.IsNullOrEmpty(ArenaRuntime.TChampion) ? win.y + 210f : win.y + 262f);
                float rwH = Mathf.Min(96f, win.y + win.height - 106f - rwY);
                if (rwH > 40f) DrawRewardSummary(new Rect(win.x + 24f, rwY, win.width - 48f, rwH));
            }
            float by = win.y + win.height - 90f;
            bool armed = Time.realtimeSinceStartup - ArenaRuntime.ResultShownAt > 0.8f && Application.isFocused;
            // 4.29.32：四颗按钮按窗口宽均分 —— 以前写死 x=74/268/462/656，窄窗口时「返回」落在窗口外
            float bslot = (win.width - 40f) / 4f;
            float bwide = Mathf.Max(120f, bslot - 18f);
            bool b1 = UiTheme.Btn(new Rect(win.x + 20f + bslot * 0f, by, bwide, 48f), "\u2060再  战", UiTheme.ButtonOn);
            bool b2 = UiTheme.Btn(new Rect(win.x + 20f + bslot * 1f, by, bwide, 48f), "\u2060更换配置", UiTheme.Button);
            bool bRep = UiTheme.Btn(new Rect(win.x + 20f + bslot * 2f, by, bwide, 48f), "\u2060战  报", UiTheme.Button);
            bool b3 = UiTheme.Btn(new Rect(win.x + 20f + bslot * 3f, by, bwide, 48f), "\u2060返回", UiTheme.Button);
            int clicked = b1 ? 0 : (b2 ? 1 : (b3 ? 2 : -1));
            if (armed && bRep) OpenMatchReport();
            if (armed && clicked >= 0)
            {
                if (clicked == 2)
                {
                    _exitConfirm = true;
                }
                else if (_confirmIndex == clicked && Time.realtimeSinceStartup - _confirmTime < 2.5f)
                {
                    _confirmIndex = -1;
                    if (clicked == 0) ArenaRuntime.Rematch();
                    else ArenaRuntime.ChangeBuild();
                }
                else
                {
                    _confirmIndex = clicked;
                    _confirmTime = Time.realtimeSinceStartup;
                }
            }

            if (_exitConfirm)
            {
                var cw = new Rect(win.x + win.width / 2f - 240f, win.y + win.height / 2f - 90f, 480f, 180f);
                GUI.Box(cw, "", UiTheme.Window);
                GUI.Label(new Rect(cw.x, cw.y + 24f, cw.width, 40f), "\u2060确定离开竞技场？",
                    UiTheme.Derived(UiTheme.Title, 26, TextAnchor.MiddleCenter, "u23", false));
                GUI.Label(new Rect(cw.x, cw.y + 70f, cw.width, 24f), "\u2060离开后将返回标题画面",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u24", false));
                if (UiTheme.Btn(new Rect(cw.x + 50f, cw.y + 110f, 170f, 44f), "\u2060确定返回", UiTheme.Button))
                    ArenaRuntime.LeaveArena();
                if (UiTheme.Btn(new Rect(cw.x + 260f, cw.y + 110f, 170f, 44f), "\u2060取消", UiTheme.ButtonOn))
                    _exitConfirm = false;
            }
            if (_confirmIndex >= 0 && Time.realtimeSinceStartup - _confirmTime < 2.5f)
            {
                string label = _confirmIndex == 0 ? "\u2060再战" : (_confirmIndex == 1 ? "\u2060更换配置" : "\u2060返回");
                GUI.Label(new Rect(win.x, by + 54f, win.width, 24f),
                    "\u2060再按一次「" + label + "\u2060」确认", UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "u25", false));
            }
        }

        // ------------------------------------------------------------------
        //  Preview
        // ------------------------------------------------------------------
        private static void UpdatePreviews()
        {
            if (!_previewDirty || Time.realtimeSinceStartup < _nextPreviewTime) return;
            var m = CombatManager.Instance;
            if (m == null || !ArenaData.Ready) return;
            _nextPreviewTime = Time.realtimeSinceStartup + 0.35f;
            _previewDirty = false;
            try
            {
                _leftPreview = BuildPreview(m, ArenaRuntime.LeftShown);
                _rightPreview = BuildPreview(m, ArenaRuntime.RightShown);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[arena] preview failed: " + e);
            }
        }

        private static Preview BuildPreview(CombatManager m, FighterBuild build)
        {
            if (build == null) return null;
            var c = ArenaData.GetCharacter(build.CharId);
            if (c == null) return null;
            var stat = ArenaData.Compute(m, build);
            if (stat == null) return null;
            // 4.23.30：把「装备带来的那一份」一起留住，数值页才能显示 自身 / 装备 的拆分
            int[] equip = ArenaData.LastEquipEffect != null ? (int[])ArenaData.LastEquipEffect.Clone() : null;
            // 4.23.31：同样留住「武学给的那一份」，数值页要把 自身 / 武学 / 装备 拆开显示
            int[] book = ArenaData.LastBookEffect != null ? (int[])ArenaData.LastBookEffect.Clone() : null;
            // 4.23.35：决斗数值（攻击 / 防御 / 绝招 / 爆发 / 暗器威力 / 暗器爆发）
            int[] derived = ArenaData.LastDerived != null ? (int[])ArenaData.LastDerived.Clone() : null;
            // 4.23.37：天赋被动投影（显示值 19 项 + 增量 28 项），面板口径 = 自身 + 武学 + 装备 + 天赋
            int[] talent = ArenaData.LastTalentEffect != null ? (int[])ArenaData.LastTalentEffect.Clone() : null;
            int[] disp = ArenaData.LastDisplayStats;
            try
            {
            var p = new Preview
            {
                Hp = ArenaData.Pick(disp, 0, stat.MaxHealth),
                Stamina = ArenaData.Pick(disp, 1, stat.MaxStamina),
                Strength = ArenaData.Pick(disp, 2, stat.Strength),
                StaminaAttr = ArenaData.Pick(disp, 3, stat.Stamina),
                Dex = ArenaData.Pick(disp, 4, stat.Dexterity),
                Talk = ArenaData.Pick(disp, 6, stat.Talking),
                Fate = ArenaData.Pick(disp, 7, stat.Fate),
                Def = ArenaData.Pick(disp, 8, stat.Defence),
                Karma = ArenaData.Pick(disp, 9, stat.Karma),
                Disp = ArenaData.Pick(disp, 10, stat.Disposition),
                Beh = ArenaData.Pick(disp, 11, stat.Behaviour),
                Sword = ArenaData.Pick(disp, 12, stat.Sword),
                Fist = ArenaData.Pick(disp, 13, stat.Fist),
                Weapon = ArenaData.Pick(disp, 14, stat.MartialWeapon),
                Internal = ArenaData.Pick(disp, 15, stat.Internal),
                PoisonRes = ArenaData.Pick(disp, 16, stat.PoisonResist),
                ParaRes = ArenaData.Pick(disp, 17, stat.ParalyzedResist),
                // 4.23.36：毒药 / 麻痹 = 基础值 + 数值加成（和 CombatManager.SetPlayerStat 写进去的那份一致）
                // 4.23.37：再叠上天赋被动那一份
                Poison = stat.WeaponPoisonValue + ArenaData.LastWeaponPoisonAddition + ArenaData.Pick(talent, ArenaData.ExtPoison, 0),
                Para = stat.WeaponParalyzedValue + ArenaData.LastWeaponParalyzedAddition + ArenaData.Pick(talent, ArenaData.ExtPara, 0),
                Training = ArenaData.Pick(disp, 5, stat.Training),
                Mental = ArenaData.Pick(disp, 18, stat.Mental),
                    TalentCount = ArenaData.ActiveTalents(build, c.Stat?.TalentItems).Count,
                Equip = equip,
                Book = book,
                Talent = talent,
                Attack = derived != null && derived.Length > 0 ? derived[0] : 0,
                Defence = derived != null && derived.Length > 1 ? derived[1] : 0,
                Ultimate = derived != null && derived.Length > 2 ? derived[2] : 0,
                Burst = derived != null && derived.Length > 3 ? derived[3] : 0,
                WeaponDamage = derived != null && derived.Length > 4 ? derived[4] : 0,
                WeaponBurst = derived != null && derived.Length > 5 ? derived[5] : 0
            };
            return p;
            }
            finally { UnityEngine.Object.Destroy(stat); }
        }

        private void LateUpdate()
        {
            if (ArenaRuntime.Phase == ArenaPhase.Configuring)
            {
                UpdatePreviews();
            }
        }

        private static bool Match(string text, string search)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string Trim(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.Replace("\r", " ").Replace("\n", " ");
            if (text.Length <= max) return text;
            return text.Substring(0, Mathf.Max(0, max)) + "…";
        }
    }
}
