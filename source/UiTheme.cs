using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace CricketArena
{
    internal static class UiTheme
    {
        /// <summary>自动缩放（按分辨率算出来的基准）。</summary>
        public static float AutoScale = 1f;
        /// <summary>用户调整的界面缩放（0.6~1.8）。</summary>
        public static float UserScale = 1f;
        /// <summary>用户调整的字体缩放（0.8~1.6）。</summary>
        public static float FontScale = 1f;
        /// <summary>最终缩放 = AutoScale * UserScale，OnGUI 用它设 GUI.matrix。</summary>
        public static float Scale = 1f;
        public static Font Font;

        public static GUIStyle Window;
        public static GUIStyle Title;
        public static GUIStyle SubTitle;
        public static GUIStyle Label;
        public static GUIStyle LabelWrap;
        public static GUIStyle Small;
        public static GUIStyle Wrap;
        public static GUIStyle SmallWrap;
        /// <summary>说明文字：13px 小字 + 自动换行（缓存复用，别在 OnGUI 里 new）。</summary>
        /// <summary>全自动（连战斗对话框也自动跳过）。与 ArenaRuntime.FullAuto 同步。</summary>
        public static bool FullAuto;

        public static GUIStyle Hint;
        public static GUIStyle Button;
        public static GUIStyle ButtonOn;
        public static GUIStyle TabOn;
        public static GUIStyle TabOff;
        public static GUIStyle Box;
        public static GUIStyle BoxDeep;
        public static GUIStyle Field;
        public static GUIStyle Center;
        public static GUIStyle Right;
        public static GUIStyle SmallRight;
        public static GUIStyle Chip;

        public static readonly Color Paper = new Color(0.94f, 0.91f, 0.84f, 1f);
        public static readonly Color PaperDeep = new Color(0.86f, 0.82f, 0.73f, 1f);
        public static readonly Color PaperLight = new Color(0.97f, 0.95f, 0.90f, 1f);
        public static readonly Color Ink = new Color(0.15f, 0.13f, 0.11f, 1f);
        public static readonly Color InkSoft = new Color(0.32f, 0.28f, 0.23f, 1f);
        public static readonly Color Red = new Color(0.60f, 0.18f, 0.13f, 1f);
        public static readonly Color Gold = new Color(0.70f, 0.55f, 0.22f, 1f);
        public static readonly Color Green = new Color(0.20f, 0.42f, 0.24f, 1f);
        public static readonly Color Blue = new Color(0.20f, 0.33f, 0.50f, 1f);

        private static Texture2D _paper;
        private static Texture2D _paperDeep;
        private static Texture2D _paperLight;
        private static Texture2D _ink;
        private static Texture2D _red;
        private static Texture2D _gold;
        private static Texture2D _green;
        private static Texture2D _blue;
        private static float _builtScale = -1f;
        private static float _builtFontScale = -1f;
        private static Font _builtFont;
        private static bool _fontTraditional;
        private static string _fontLogged;

        // ---- 窗口位置（拖动） ----
        private static readonly Dictionary<string, Vector2> _offsets = new Dictionary<string, Vector2>();
        private static string _dragKey;
        private static Vector2 _dragStartPos;
        private static Vector2 _dragStartOffset;
        // 4.23.58：标题栏按下先记候选（不吞事件），真拖动超过 6 像素才进入拖动状态，
        // 这样标题栏覆盖到的按钮（选曲窗口的「静音」等）也能正常点到。
        private static string _dragPending;
        private static Vector2 _dragPressPos;
        private static Vector2 _dragPressOffset;
        private static bool _loaded;

        public static void Ensure()
        {
            if (!_loaded) LoadSettings();
            UiLang.SyncFollowGame();
            float auto = Mathf.Clamp(Mathf.Min(Screen.width / 1920f, Screen.height / 1080f), 0.55f, 1.8f);
            float s = Mathf.Clamp(auto * UserScale, 0.35f, 2.6f);
            // 字体只在「语言真的切换了」时重选（由 UiLang 调 SetLanguage 触发）：
            // 每帧比较 UiLang.Traditional 会在某些情况下反复重选字体 + 重建样式，字形也会闪。
            if (Font == null)
            {
                Font = PickFont(_fontTraditional);
            }
            if (Mathf.Abs(s - Scale) > 0.001f || Mathf.Abs(FontScale - _builtFontScale) > 0.001f
                || Font != _builtFont || _builtScale < 0f)
            {
                AutoScale = auto;
                Scale = s;
                Build();
            }
        }

        /// <summary>切换界面语言时调用：重选字体并重建样式（只在语言真的变了时生效）。</summary>
        public static void SetLanguage(bool traditional)
        {
            if (Font != null && _fontTraditional == traditional) return;
            _fontTraditional = traditional;
            Font = PickFont(traditional);
            _builtFont = null;      // 强制下一次 Ensure 走 Build()
        }

        /// <summary>字体基准尺寸乘上用户字体缩放。</summary>
        private static int Fs(int baseSize)
        {
            return Mathf.Clamp(Mathf.RoundToInt(baseSize * FontScale), 8, 64);
        }

        // ------------------------------------------------------------------
        //  快捷键（ui.cfg 可改；用 Input System 的 Key 名字，如 P / Escape / F2）
        // ------------------------------------------------------------------
        public static string KeyEnterArena = "P";
        public static string KeyPause = "Escape";

        /// <summary>把配置里的名字解析成 Input System 的 Key（支持 Esc/Space/字母/数字/F1-F12）。</summary>
        public static bool TryParseKey(string name, out UnityEngine.InputSystem.Key key)
        {
            key = UnityEngine.InputSystem.Key.None;
            if (string.IsNullOrEmpty(name)) return false;
            string s = name.Trim();
            if (s.Length == 0) return false;
            string low = s.ToLowerInvariant();
            if (low == "esc" || low == "escape") { key = UnityEngine.InputSystem.Key.Escape; return true; }
            if (low == "space" || low == "spacebar") { key = UnityEngine.InputSystem.Key.Space; return true; }
            if (low == "enter" || low == "return") { key = UnityEngine.InputSystem.Key.Enter; return true; }
            if (low == "tab") { key = UnityEngine.InputSystem.Key.Tab; return true; }
            if (low == "`" || low == "tilde") { key = UnityEngine.InputSystem.Key.Backquote; return true; }
            s = char.ToUpperInvariant(s[0]) + (s.Length > 1 ? s.Substring(1).ToLowerInvariant() : "");
            try
            {
                key = (UnityEngine.InputSystem.Key)System.Enum.Parse(typeof(UnityEngine.InputSystem.Key), s, true);
                return key != UnityEngine.InputSystem.Key.None;
            }
            catch { return false; }
        }

        /// <summary>这一帧有没有按到配置的键（只认 Input System，配置错就当作没按）。</summary>
        public static bool KeyPressed(string name)
        {
            try
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb == null) return false;
                UnityEngine.InputSystem.Key k;
                if (!TryParseKey(name, out k)) return false;
                // 4.23.94：IMGUI 里有输入框在收键盘时不吃快捷键。
                // 以前竞技场里 24 个 TextField（保存方案名、对局名、队名、条件、网络地址…）里
                // 按 Esc 会直接关窗/切暂停，输入白写。GetNameOfFocusedControl 在 OnGUI 外返回 ""，安全。
                if (!string.IsNullOrEmpty(GUI.GetNameOfFocusedControl())) return false;
                return kb[k].wasPressedThisFrame;
            }
            catch { return false; }
        }

        // ------------------------------------------------------------------
        //  设置持久化（ui.cfg，放在插件目录）
        // ------------------------------------------------------------------
        private static string SettingsPath
        {
            get
            {
                try
                {
                    string dir = Plugin.DataDir;
                    if (string.IsNullOrEmpty(dir)) return null;
                    return Path.Combine(dir, "ui.cfg");
                }
                catch { return null; }
            }
        }

        private static void LoadSettings()
        {
            _loaded = true;
            try
            {
                string p = SettingsPath;
                if (p == null || !File.Exists(p)) return;
                // 4.23.8 起多写一个 langmode 键：老档没有这个键，一律升级成「跟随游戏」
                bool sawLangMode = false;
                foreach (var raw in File.ReadAllLines(p))
                {
                    string line = (raw ?? "").Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "scale")
                    {
                        if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
                            UserScale = Mathf.Clamp(f, 0.6f, 1.8f);
                    }
                    else if (k == "font")
                    {
                        if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
                            FontScale = Mathf.Clamp(f, 0.8f, 1.15f);
                    }
                    else if (k == "autofix")
                    {
                        // 自动出招权重：1 = 未调过概率的角色用均衡权重，0 = 完全沿用原版角色数据
                        ArenaRuntime.FixStockAutoRates = v != "0";
                    }
                    else if (k == "equipall")
                    {
                        // 装备页是否显示全部类型（默认全部）
                        ArenaData.ShowAllEquipTypes = v != "0";
                    }
                    else if (k == "rules")
                    {
                        int n;
                        if (int.TryParse(v, out n)) ArenaRuntime.Rules = (ArenaRuleFlags)n;
                    }
                    else if (k == "autofull")
                    {
                        ArenaRuntime.FullAuto = v != "0";
                        FullAuto = ArenaRuntime.FullAuto;
                    }
                    else if (k == "report")
                    {
                        ArenaRuntime.ReportEnabled = v != "0";
                    }
                    else if (k == "specialcopies")
                    {
                        // 可叠加词条同一条最多选几份（1~9，默认 3）
                        int copies;
                        if (int.TryParse(v, out copies)) ArenaRuntime.MaxSpecialCopies = Mathf.Clamp(copies, 1, 9);
                    }
                    else if (k == "musicmute")
                    {
                        // 4.23.28：战斗音乐静音（选人界面与战斗场景都不放音乐）
                        ArenaRuntime.MusicMuted = v != "0";
                    }
                    else if (k == "musicrandom")
                    {
                        // 4.23.54：战斗音乐随机（每场开打前从曲库里抽一首）
                        ArenaRuntime.MusicRandom = v != "0";
                    }
                    else if (k == "scenerandom")
                    {
                        // 4.23.55：对战背景随机（每场开打前重抽一个场景）
                        ArenaRuntime.SceneRandom = v != "0";
                    }
                    else if (k == "musicpoolall")
                    {
                        // 4.23.59：随机曲目池（关掉后只抽 music_pool.txt 里的）
                        ArenaRuntime.MusicPoolAll = v != "0";
                    }
                    else if (k == "scenepoolall")
                    {
                        // 4.23.59：随机背景池（关掉后只抽 scene_pool.txt 里的）
                        ArenaRuntime.ScenePoolAll = v != "0";
                    }
                    else if (k == "roundlimit")
                    {
                        // 4.23.40：回合上限（0 = 不限），到点按剩余血量百分比判胜
                        int lim;
                        if (int.TryParse(v, out lim)) ArenaRuntime.RoundLimit = Mathf.Clamp(lim, 0, 999);
                    }
                    else if (k == "rewardcards")
                    {
                        // 4.23.46：赛后三选一奖励
                        ArenaRuntime.RewardCards = v != "0";
                    }
                    else if (k == "manualrewards") ArenaRuntime.ManualRewards = v == "1";
                    else if (k == "progressivebooks") ArenaRuntime.ProgressiveBooks = v == "1";
                    else if (k == "rotatelead") ArenaRuntime.RotateLead = v == "1";
                    else if (k == "finalbo3")
                    {
                        // 4.23.46：决赛三局两胜
                        ArenaRuntime.FinalBo3 = v != "0";
                    }
                    else if (k == "rewardpoolbooks")
                    {
                        // 4.23.90：奖池里要不要「武学」这一类
                        ArenaRuntime.RewardPoolBooks = v != "0";
                    }
                    else if (k == "rewardpoolspecials")
                    {
                        // 4.23.90：奖池里要不要「词条」这一类
                        ArenaRuntime.RewardPoolSpecials = v != "0";
                    }
                    else if (k == "rewardpoolsupports")
                    {
                        // 4.23.90：奖池里要不要「助战」这一类
                        ArenaRuntime.RewardPoolSupports = v != "0";
                    }
                    else if (k == "rewardnorepeat")
                    {
                        // 4.23.90：同一届里已经发过的卡不再发
                        ArenaRuntime.RewardNoRepeat = v != "0";
                    }
                    // 4.23.91：奖励档位 + 两场之间回血
                    else if (k == "rewardwincount")
                    {
                        int n = 1;
                        int.TryParse(v, out n);
                        ArenaRuntime.RewardWinCount = Mathf.Clamp(n, 1, 2);
                    }
                    else if (k == "rewardconsolation")
                    {
                        ArenaRuntime.RewardConsolation = v != "0";
                    }
                    else if (k == "rewardconsolationfull")
                    {
                        ArenaRuntime.RewardConsolationFull = v != "0";
                    }
                    else if (k == "chainheal")
                    {
                        int chp = 0;
                        int.TryParse(v, out chp);
                        ArenaRuntime.ChainHeal = Mathf.Clamp(chp, 0, 100);
                    }
                    else if (k == "rewardbooks")
                    {
                        // 4.23.90：武学书单（逗号分隔的 Id；空 = 全部武学）
                        ArenaRuntime.RewardBookFilter.Clear();
                        foreach (var bid in v.Split(','))
                        {
                            string one = bid.Trim();
                            if (one.Length > 0) ArenaRuntime.RewardBookFilter.Add(one);
                        }
                    }
                    else if (k == "rewardspecials")
                    {
                        // 4.23.92：词条名单（逗号分隔的 Key；空 = 全部词条）
                        ArenaRuntime.RewardSpecialFilter.Clear();
                        foreach (var sid in v.Split(','))
                        {
                            string one = sid.Trim();
                            if (one.Length > 0) ArenaRuntime.RewardSpecialFilter.Add(one);
                        }
                    }
                    else if (k == "rewardsupports")
                    {
                        // 4.23.92：助战名单（逗号分隔的 Key；空 = 全部助战）
                        ArenaRuntime.RewardSupportFilter.Clear();
                        foreach (var kid in v.Split(','))
                        {
                            string one = kid.Trim();
                            if (one.Length > 0) ArenaRuntime.RewardSupportFilter.Add(one);
                        }
                    }
                    else if (k == "talentslots")
                    {
                        // 战斗生效的天赋上限（16~64）
                        int slots;
                        if (int.TryParse(v, out slots)) ArenaRuntime.MaxTalentSlots = Mathf.Clamp(slots, 16, 64);
                    }
                    else if (k == "key.enter")
                    {
                        // 标题画面「进竞技场」快捷键（默认 P）
                        UnityEngine.InputSystem.Key dummy;
                        if (TryParseKey(v, out dummy)) KeyEnterArena = v;
                    }
                    else if (k == "key.pause")
                    {
                        // 战斗中「暂停/继续」快捷键（默认 Esc）
                        UnityEngine.InputSystem.Key dummy;
                        if (TryParseKey(v, out dummy)) KeyPause = v;
                    }
                    else if (k == "lang")
                    {
                        // 界面语言：auto = 跟随游戏（4.23.8 起的默认），t = 繁體中文，s = 简体中文
                        UiLang.SetByName(v);
                    }
                    else if (k == "langmode")
                    {
                        sawLangMode = true;
                        UiLang.SetByName(v);
                    }
                    else if (k.StartsWith("off."))
                    {
                        var parts = v.Split(',');
                        if (parts.Length == 2
                            && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                            && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                            _offsets[k.Substring(4)] = new Vector2(x, y);
                    }
                }
                ArenaRuntime.FullAuto = FullAuto;

                if (!sawLangMode)
                {
                    // 4.23.8 之前的 ui.cfg 只有 lang=t/s（那是老版本自己写的默认值，不一定是玩家的选择），
                    // 升级后统一改成「跟随游戏」，否则游戏切繁体时本 MOD 仍然显示简体。
                    UiLang.FollowGame = true;
                    UiLang.SyncFollowGame();
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[ui] load settings failed: " + e.Message); }
        }

        public static void SaveSettings()
        {
            try
            {
                string p = SettingsPath;
                if (p == null) return;
                var lines = new List<string>
                {
                    "# 电子斗蛐蛐 界面设置（自动生成）",
                    "scale=" + UserScale.ToString("0.###", CultureInfo.InvariantCulture),
                    "font=" + FontScale.ToString("0.###", CultureInfo.InvariantCulture),
                    "autofix=" + (ArenaRuntime.FixStockAutoRates ? "1" : "0"),
                    "talentslots=" + ArenaRuntime.Local.MaxTalentSlots,
                    "specialcopies=" + ArenaRuntime.Local.MaxSpecialCopies,
                    "musicmute=" + (ArenaRuntime.MusicMuted ? "1" : "0"),
                    "musicrandom=" + (ArenaRuntime.MusicRandom ? "1" : "0"),
                    "scenerandom=" + (ArenaRuntime.SceneRandom ? "1" : "0"),
                    "musicpoolall=" + (ArenaRuntime.MusicPoolAll ? "1" : "0"),
                    "scenepoolall=" + (ArenaRuntime.ScenePoolAll ? "1" : "0"),
                    "roundlimit=" + ArenaRuntime.Local.RoundLimit,
                    "rewardcards=" + (ArenaRuntime.RewardCards ? "1" : "0"),
                    "manualrewards=" + (ArenaRuntime.ManualRewards ? "1" : "0"),
                    "progressivebooks=" + (ArenaRuntime.ProgressiveBooks ? "1" : "0"),
                    "rotatelead=" + (ArenaRuntime.RotateLead ? "1" : "0"),
                    "finalbo3=" + (ArenaRuntime.FinalBo3 ? "1" : "0"),
                    "rewardpoolbooks=" + (ArenaRuntime.RewardPoolBooks ? "1" : "0"),
                    "rewardpoolspecials=" + (ArenaRuntime.RewardPoolSpecials ? "1" : "0"),
                    "rewardpoolsupports=" + (ArenaRuntime.RewardPoolSupports ? "1" : "0"),
                    "rewardbooks=" + string.Join(",", new List<string>(ArenaRuntime.RewardBookFilter).ToArray()),
                    "rewardspecials=" + string.Join(",", new List<string>(ArenaRuntime.RewardSpecialFilter).ToArray()),
                    "rewardsupports=" + string.Join(",", new List<string>(ArenaRuntime.RewardSupportFilter).ToArray()),
                    "rewardnorepeat=" + (ArenaRuntime.RewardNoRepeat ? "1" : "0"),
                    "rewardwincount=" + ArenaRuntime.RewardWinCount,
                    "rewardconsolation=" + (ArenaRuntime.RewardConsolation ? "1" : "0"),
                    "rewardconsolationfull=" + (ArenaRuntime.RewardConsolationFull ? "1" : "0"),
                    "chainheal=" + ArenaRuntime.Local.ChainHeal,
                    "equipall=" + (ArenaData.ShowAllEquipTypes ? "1" : "0"),
                    "rules=" + (int)ArenaRuntime.Local.Rules,
                    "report=" + (ArenaRuntime.ReportEnabled ? "1" : "0"),
                    "autofull=" + (ArenaRuntime.FullAuto ? "1" : "0"),
                    "lang=" + UiLang.ToCfg(),
                    "langmode=" + UiLang.ToCfg(),
                    "key.enter=" + KeyEnterArena,
                    "key.pause=" + KeyPause
                };
                foreach (var kv in _offsets)
                    lines.Add("off." + kv.Key + "="
                        + kv.Value.x.ToString("0.#", CultureInfo.InvariantCulture) + ","
                        + kv.Value.y.ToString("0.#", CultureInfo.InvariantCulture));
                File.WriteAllLines(p, lines.ToArray());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[ui] save settings failed: " + e.Message); }
        }

        public static void SetUserScale(float v)
        {
            UserScale = Mathf.Clamp(v, 0.6f, 1.8f);
            _builtScale = -1f;
            SaveSettings();
        }

        public static void SetFontScale(float v)
        {
            FontScale = Mathf.Clamp(v, 0.8f, 1.15f);
            _builtScale = -1f;
            SaveSettings();
        }

        public static void ResetWindowOffsets()
        {
            _offsets.Clear();
            SaveSettings();
        }

        // ------------------------------------------------------------------
        //  窗口位置与拖动
        // ------------------------------------------------------------------
        /// <summary>窗口居中 + 用户拖动偏移，并限制在屏幕内。</summary>
        public static Rect Place(float vw, float vh, float w, float h, string key)
        {
            string k = key ?? "";
            Vector2 off;
            _offsets.TryGetValue(k, out off);
            if (k.Length > 0)
            {
                // keep window fully visible (avoid dead zone after edge dragging)
                off = new Vector2(
                    Mathf.Clamp(off.x, -(vw - w) / 2f, (vw - w) / 2f),
                    Mathf.Clamp(off.y, -(vh - h) / 2f, (vh - h) / 2f));
                _offsets[k] = off;
            }
            float x = Mathf.Clamp((vw - w) / 2f + off.x, 0f, Mathf.Max(0f, vw - w));
            float y = Mathf.Clamp((vh - h) / 2f + off.y, 0f, Mathf.Max(0f, vh - h));
            return new Rect(x, y, w, h);
        }

        /// <summary>标题栏拖动区域（避开右上角按钮）。</summary>
        public static Rect TitleBar(Rect win, float width = 340f)
        {
            return new Rect(win.x + 6f, win.y + 6f, Mathf.Clamp(win.width - 24f, 80f, width), 38f);
        }

        /// <summary>在标题栏上按下/拖动来移动窗口。请在绘制按钮之前调用。</summary>
        public static void HandleDrag(Rect bar, string key)
        {
            var e = Event.current;
            if (e == null || string.IsNullOrEmpty(key)) return;
            // 被禁用的窗口不吃鼠标事件：否则选人/添队弹层打开时，
            // 点到背景窗口的标题栏仍会拖动它（GUI.enabled 对其他控件有效，这里必须自己判）。
            if (!GUI.enabled) return;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button == 0 && bar.Contains(e.mousePosition))
                    {
                        // 4.23.58：按下时只记候选，不吞事件。标题栏（默认 340 宽）会盖住右上角的按钮
                        // （选曲窗口的「静音」就在 x+264，正好落在栏里），以前 e.Use() 一吞点击就永远按不动。
                        _dragPending = key;
                        _dragPressPos = e.mousePosition;
                        _offsets.TryGetValue(key, out _dragPressOffset);
                    }
                    break;
                case EventType.MouseDrag:
                    if (_dragPending == key && _dragKey == null)
                    {
                        Vector2 pending = e.mousePosition - _dragPressPos;
                        if (pending.sqrMagnitude > 36f)
                        {
                            _dragKey = key;
                            _dragStartPos = _dragPressPos;
                            _dragStartOffset = _dragPressOffset;
                            _dragPending = null;
                        }
                    }
                    if (_dragKey == key)
                    {
                        Vector2 d = e.mousePosition - _dragStartPos;
                        _offsets[key] = _dragStartOffset + d;
                        e.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (_dragPending == key) _dragPending = null;
                    if (_dragKey == key)
                    {
                        _dragKey = null;
                        SaveSettings();
                        e.Use();
                    }
                    break;
            }
        }

        public static bool IsDragging(string key)
        {
            return _dragKey == key;
        }

        private static MethodInfo _hasChar;
        private static bool _hasCharProbed;

        private static bool HasChar(Font f, char c)
        {
            if (f == null) return false;
            try
            {
                if (!_hasCharProbed)
                {
                    _hasCharProbed = true;
                    _hasChar = typeof(Font).GetMethod("HasCharacter", new[] { typeof(char) });
                }
                if (_hasChar == null) return true;   // 老版本没有这个 API：判断不了，当有字处理
                return (bool)_hasChar.Invoke(f, new object[] { c });
            }
            catch { return true; }
        }

        /// <summary>sample 里的字这款字体能不能全部画出来（⁠ 这类零宽字符不算）。</summary>
        public static bool Covers(Font f, string sample)
        {
            if (f == null) return false;
            if (string.IsNullOrEmpty(sample)) return true;
            for (int i = 0; i < sample.Length; i++)
            {
                char c = sample[i];
                if (c < 0x80 || char.IsWhiteSpace(c) || c == '\u2060' || c == '\uFEFF') continue;
                if (!HasChar(f, c)) return false;
            }
            return true;
        }

        private static string MissingChars(Font f, string sample)
        {
            if (f == null || string.IsNullOrEmpty(sample)) return "";
            var sb = new System.Text.StringBuilder();
            int n = 0;
            var seen = new HashSet<char>();
            for (int i = 0; i < sample.Length && n < 16; i++)
            {
                char c = sample[i];
                if (c < 0x80 || char.IsWhiteSpace(c) || c == '\u2060' || c == '\uFEFF') continue;
                if (seen.Contains(c) || HasChar(f, c)) continue;
                seen.Add(c);
                sb.Append(c);
                n++;
            }
            return sb.ToString();
        }

        private static int FontScore(Font f)
        {
            if (f == null) return -1;
            string n = f.name ?? "";
            int score = 0;
            if (n.IndexOf("SourceHanSerifTC", StringComparison.OrdinalIgnoreCase) >= 0) score += 6;
            if (n.IndexOf("SourceHanSerif", StringComparison.OrdinalIgnoreCase) >= 0) score += 5;
            if (n.IndexOf("TC", StringComparison.OrdinalIgnoreCase) >= 0) score += 2;
            if (n.IndexOf("DFT", StringComparison.OrdinalIgnoreCase) >= 0) score += 3;
            if (n.IndexOf("Han", StringComparison.OrdinalIgnoreCase) >= 0) score += 2;
            return score;
        }

        /// <summary>
        /// 选一款「要画的字都画得出来」的字体：先试游戏自带字体（按名称打分），
        /// 全都不行就退回系统动态字体。字体缺字时 Unity 会把字画成空白，看起来像「文字丢失」。
        /// </summary>
        private static Font PickFont(bool traditional)
        {
            string sample = null;
            try { sample = UiLang.ProbeChars(); } catch { sample = null; }

            var list = new List<Font>();
            try
            {
                foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                    if (f != null) list.Add(f);
            }
            catch { }
            list.Sort((a, b) => FontScore(b).CompareTo(FontScore(a)));

            for (int i = 0; i < list.Count; i++)
            {
                if (!Covers(list[i], sample)) continue;
                LogFont(list[i], sample, traditional);
                return list[i];
            }

            try
            {
                Font os = Font.CreateDynamicFontFromOSFont(
                    new[] { "PMingLiU", "MingLiU", "Microsoft JhengHei UI", "Microsoft JhengHei",
                        "MingLiU_HKSCS", "Microsoft YaHei", "SimHei", "SimSun", "Arial Unicode MS" }, 16);
                if (os != null)
                {
                    LogFont(os, sample, traditional);
                    // 系统动态字体能把任何它有的字画出来：繁体模式下即使 HasCharacter 判不出来也用它兜底
                    if (Covers(os, sample) || traditional) return os;
                }
            }
            catch { }

            Font fallback = FindFont();
            LogFont(fallback, sample, traditional);
            return fallback;
        }

        private static void LogFont(Font f, string sample, bool traditional)
        {
            try
            {
                string name = f == null ? "<null>" : f.name;
                string key = name + "|" + (traditional ? "t" : "s");
                if (_fontLogged == key) return;
                _fontLogged = key;
                string miss = MissingChars(f, sample);
                if (string.IsNullOrEmpty(miss))
                    Plugin.Log.LogInfo("[lang] 界面字体 = " + name + "（" + (traditional ? "繁體" : "简体") + "，无缺字）");
                else
                    Plugin.Log.LogWarning("[lang] 界面字体 = " + name + "（" + (traditional ? "繁體" : "简体") + "）缺字：" + miss);
            }
            catch { }
        }

        private static Font FindFont()
        {
            try
            {
                Font best = null;
                foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                {
                    if (f == null) continue;
                    string n = f.name;
                    if (n.IndexOf("SourceHanSerifTC", StringComparison.OrdinalIgnoreCase) >= 0) return f;
                    if (best == null && (n.IndexOf("DFT", StringComparison.OrdinalIgnoreCase) >= 0
                        || n.IndexOf("Han", StringComparison.OrdinalIgnoreCase) >= 0)) best = f;
                }
                if (best != null) return best;
            }
            catch
            {
            }
            try
            {
                return Font.CreateDynamicFontFromOSFont(
                    new[] { "PMingLiU", "MingLiU", "Microsoft JhengHei UI", "Microsoft JhengHei",
                        "Microsoft YaHei", "SimHei", "SimSun", "Arial Unicode MS" }, 16);
            }
            catch
            {
                return null;
            }
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            t.hideFlags = HideFlags.DontSave;
            return t;
        }

        /// <summary>Style() 每次重建都会 new 一张 1x1 底图，不回收就会随缩放/字体切换一直泄漏（4.23.19）。</summary>
        private static readonly List<Texture2D> _styleTextures = new List<Texture2D>();

        private static void ReleaseTextures()
        {
            Texture2D[] all = { _paper, _paperDeep, _paperLight, _ink, _red, _gold, _green, _blue };
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                try { UnityEngine.Object.Destroy(all[i]); } catch { }
            }
            for (int i = 0; i < _styleTextures.Count; i++)
            {
                var t = _styleTextures[i];
                if (t == null) continue;
                try { UnityEngine.Object.Destroy(t); } catch { }
            }
            _styleTextures.Clear();
        }
        /// <summary>
        /// 派生样式缓存：`new GUIStyle(base) { fontSize = ..., alignment = ... }` 在 IMGUI 里是每帧分配，
        /// 对阵图/结果页每帧要几十个。这里按 (tag, 字号, 对齐) 复用，样式重建时清空。
        /// </summary>
        private static readonly Dictionary<string, GUIStyle> _derived = new Dictionary<string, GUIStyle>();

        public static GUIStyle Derived(GUIStyle baseStyle, int fontSize, TextAnchor align, string tag, bool clip = true)
        {
            if (baseStyle == null) return null;
            string key = (tag ?? "") + "|" + fontSize + "|" + (int)align + "|" + (clip ? 1 : 0);
            GUIStyle s;
            if (_derived.TryGetValue(key, out s) && s != null) return s;
            s = new GUIStyle(baseStyle)
            {
                fontSize = fontSize,
                alignment = align,
                clipping = clip ? TextClipping.Clip : TextClipping.Overflow
            };
            _derived[key] = s;
            return s;
        }

        // ------------------------------------------------------------------
        //  按钮自适应：文字放不下时先缩小字号，再换行，最后才截断
        // ------------------------------------------------------------------
        private static readonly Dictionary<string, GUIStyle> _btnFit = new Dictionary<string, GUIStyle>();
        // 4.29.30：紧贴边距的按钮样式 —— 26 像素宽的小按钮（＋ / － / × / -10）用默认 8 像素内边距时，
        // 可用文字宽只剩 10，连一个汉字都排不下，最后被 Ellipsize 压成一个「…」。
        private static readonly Dictionary<string, GUIStyle> _btnTight = new Dictionary<string, GUIStyle>();

        private static GUIStyle BtnTightStyle(GUIStyle baseStyle, int fontSize)
        {
            string key = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(baseStyle) + "|t" + fontSize;
            GUIStyle s;
            if (_btnTight.TryGetValue(key, out s) && s != null) return s;
            s = new GUIStyle(baseStyle)
            {
                fontSize = fontSize,
                wordWrap = false,
                clipping = TextClipping.Clip,
                alignment = baseStyle.alignment,
                padding = new RectOffset(2, 2, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _btnTight[key] = s;
            return s;
        }

        private static GUIStyle BtnFitStyle(GUIStyle baseStyle, int fontSize, bool wrap)
        {
            string key = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(baseStyle) + "|" + fontSize + "|" + (wrap ? 1 : 0);
            GUIStyle s;
            if (_btnFit.TryGetValue(key, out s) && s != null) return s;
            s = new GUIStyle(baseStyle)
            {
                fontSize = fontSize,
                wordWrap = wrap,
                clipping = TextClipping.Clip,
                alignment = wrap ? TextAnchor.MiddleCenter : baseStyle.alignment
            };
            _btnFit[key] = s;
            return s;
        }

        private static float TextWidth(GUIStyle style, string text)
        {
            return style != null ? style.CalcSize(new GUIContent(text ?? "")).x : 0f;
        }

        private static string Ellipsize(string text, GUIStyle style, float avail)
        {
            if (string.IsNullOrEmpty(text) || TextWidth(style, text) <= avail) return text ?? "";
            int lo = 0, hi = text.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (TextWidth(style, text.Substring(0, mid) + "…") <= avail) lo = mid;
                else hi = mid - 1;
            }
            return lo <= 0 ? "…" : text.Substring(0, lo) + "…";
        }

        /// <summary>
        /// 画一个按钮，文字保证在按钮内完整可见：
        /// 1) 放得下就用原样式；2) 放不下就逐级缩小字号（最低约 60%）；
        /// 3) 仍然放不下且按钮够高（能排两行）就换成自动换行样式；
        /// 4) 最后才退化成「前面若干字 + …」。
        /// 以前所有样式统一 Clipping.Clip，字号一调大或名字一长，按钮上就只剩半句话。
        /// </summary>
        public static bool Btn(Rect r, string text)
        {
            return Btn(r, text, Button);
        }

        public static bool Btn(Rect r, string text, GUIStyle style)
        {
            if (style == null) style = Button != null ? Button : GUI.skin.button;
            string s = text ?? "";
            float avail = r.width - style.padding.left - style.padding.right;
            if (avail < 8f) avail = Mathf.Max(8f, r.width - 6f);
            if (TextWidth(style, s) <= avail) return GUI.Button(r, s, style);

            int fs0 = style.fontSize > 0 ? style.fontSize : 12;
            int fsMin = Mathf.Max(9, Mathf.RoundToInt(fs0 * 0.6f));
            for (int fs = fs0 - 1; fs >= fsMin; fs--)
            {
                var st = BtnFitStyle(style, fs, false);
                if (TextWidth(st, s) <= avail) return GUI.Button(r, s, st);
            }
            var small = BtnFitStyle(style, fsMin, false);
            if (r.height >= fsMin * 2.15f + 2f)
            {
                var wrap = BtnFitStyle(style, fsMin, true);
                if (TextWidth(wrap, s) <= avail * 2f) return GUI.Button(r, s, wrap);
            }
            // 4.29.30：小按钮（＋ / － / × / -10）缩到最小字号后仍然挤，先换紧贴边距的样式再量一次；
            // 一两个字符的按钮宁可压着边框把字显示全，也不要显示成一个省略号（截图里整排小按钮都成了「…」）。
            var tight = BtnTightStyle(style, fsMin);
            float tightAvail = r.width - tight.padding.left - tight.padding.right;
            if (TextWidth(tight, s) <= tightAvail) return GUI.Button(r, s, tight);
            if (s.Trim().Length <= 3) return GUI.Button(r, s, tight);
            return GUI.Button(r, Ellipsize(s, small, avail), small);
        }

        /// <summary>
        /// 画一行文字，保证整句读得完：放得下就用原样式；放不下按比例缩小字号（最低约 72%）；
        /// 仍然放不下才退化成「前面若干字 + …」。
        /// 4.23.53：转盘名册提示、玩法说明这类单行标签以前用的是固定宽 + Clipping.Clip，
        /// 文案稍长后半句就直接被裁掉（用户截图里只剩「上面是这个方案已选的人，点『」）。
        /// </summary>
        public static void LabelFit(Rect r, string text, GUIStyle style)
        {
            if (style == null) style = Label != null ? Label : GUI.skin.label;
            string s = text ?? "";
            float avail = r.width - style.padding.left - style.padding.right;
            if (avail < 8f) avail = Mathf.Max(8f, r.width - 4f);
            if (TextWidth(style, s) <= avail)
            {
                GUI.Label(r, s, style);
                return;
            }
            int fs0 = style.fontSize > 0 ? style.fontSize : 12;
            int fsMin = Mathf.Max(9, Mathf.RoundToInt(fs0 * 0.72f));
            for (int fs = fs0 - 1; fs >= fsMin; fs--)
            {
                var st = BtnFitStyle(style, fs, false);
                if (TextWidth(st, s) <= avail)
                {
                    GUI.Label(r, s, st);
                    return;
                }
            }
            var tiny = BtnFitStyle(style, fsMin, false);
            GUI.Label(r, Ellipsize(s, tiny, avail), tiny);
        }

        private static void Build()
        {
            _builtScale = Scale;
            _builtFontScale = FontScale;
            _builtFont = Font;

            ReleaseTextures();
            _derived.Clear();      // 派生样式引用旧的基础样式/字体，重建时一并丢弃
            _btnFit.Clear();       // 按钮自适应样式同样引用旧的基础样式，一并丢弃
            _btnTight.Clear();     // 4.29.30：紧贴边距的小按钮样式同样引用旧的基础样式

            _paper = Solid(Paper);
            _paperDeep = Solid(PaperDeep);
            _paperLight = Solid(PaperLight);
            _ink = Solid(Ink);
            _red = Solid(Red);
            _gold = Solid(Gold);
            _green = Solid(Green);
            _blue = Solid(Blue);

            Window = Style(new Color(0.98f, 0.96f, 0.91f, 0.98f), 0);
            Window.padding = new RectOffset(10, 10, 8, 8);

            Title = new GUIStyle { font = Font, fontSize = Fs(26), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Ink } };
            SubTitle = new GUIStyle { font = Font, fontSize = Fs(18), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Ink } };
            Label = new GUIStyle { font = Font, fontSize = Fs(16), alignment = TextAnchor.MiddleLeft, normal = { textColor = Ink }, wordWrap = false };
            LabelWrap = new GUIStyle(Label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            Small = new GUIStyle { font = Font, fontSize = Fs(13), alignment = TextAnchor.MiddleLeft, normal = { textColor = InkSoft }, wordWrap = false };
            Wrap = new GUIStyle { font = Font, fontSize = Fs(15), alignment = TextAnchor.UpperLeft, normal = { textColor = Ink }, wordWrap = true };
            SmallWrap = new GUIStyle { font = Font, fontSize = Fs(12), alignment = TextAnchor.UpperLeft, normal = { textColor = InkSoft }, wordWrap = true };
            Hint = new GUIStyle(Small) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            Center = new GUIStyle { font = Font, fontSize = Fs(16), alignment = TextAnchor.MiddleCenter, normal = { textColor = Ink } };
            Right = new GUIStyle { font = Font, fontSize = Fs(16), alignment = TextAnchor.MiddleRight, normal = { textColor = Ink } };
            SmallRight = new GUIStyle(Small) { alignment = TextAnchor.MiddleRight };

            Box = Style(PaperLight, 8);
            BoxDeep = Style(PaperDeep, 8);
            BoxDeep.margin = new RectOffset(2, 2, 2, 2);

            Button = Style(PaperDeep, 8);
            Button.hover = new GUIStyleState { background = _paperLight, textColor = Ink };
            Button.active = new GUIStyleState { background = _gold, textColor = Ink };
            Button.font = Font;
            Button.fontSize = Fs(15);
            Button.alignment = TextAnchor.MiddleCenter;
            Button.normal.textColor = Ink;
            Button.padding = new RectOffset(8, 8, 4, 4);

            ButtonOn = new GUIStyle(Button);
            ButtonOn.normal = new GUIStyleState { background = _gold, textColor = Ink };
            ButtonOn.hover = new GUIStyleState { background = _gold, textColor = Ink };

            TabOn = new GUIStyle(Button);
            TabOn.normal = new GUIStyleState { background = _red, textColor = PaperLight };
            TabOn.hover = new GUIStyleState { background = _red, textColor = PaperLight };
            TabOn.fontStyle = FontStyle.Bold;

            TabOff = new GUIStyle(Button);

            Field = new GUIStyle(GUI.skin != null ? GUI.skin.textField : new GUIStyle());
            Field.font = Font;
            Field.fontSize = Fs(15);
            Field.padding = new RectOffset(6, 6, 4, 4);
            Field.normal.background = _paperLight;
            Field.normal.textColor = Ink;
            Field.focused.background = _paperLight;
            Field.focused.textColor = Ink;

            Chip = new GUIStyle { font = Font, fontSize = Fs(12), alignment = TextAnchor.MiddleCenter, normal = { textColor = InkSoft } };

            // 统一开启裁剪：字体放大后长文本只会被截断，不会压到相邻控件上
            FixClipping();
        }

        /// <summary>
        /// 所有样式统一裁剪：字体放大后长文本只会被截断，不会溢出压到相邻控件（避免文字重叠）。
        /// </summary>
        private static void FixClipping()
        {
            GUIStyle[] all =
            {
                Window, Title, SubTitle, Label, LabelWrap, Small, Wrap, SmallWrap, Hint,
                Button, ButtonOn, TabOn, TabOff, Box, BoxDeep, Field, Center, Right, SmallRight, Chip
            };
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                all[i].clipping = TextClipping.Clip;
            }
        }
        private static GUIStyle Style(Color bg, int border)
        {
            var t = Solid(bg);
            _styleTextures.Add(t);
            var s = new GUIStyle
            {
                normal = { background = t, textColor = Ink },
                hover = { background = t, textColor = Ink },
                active = { background = t, textColor = Ink },
                border = new RectOffset(border, border, border, border),
                padding = new RectOffset(8, 8, 6, 6),
                margin = new RectOffset(0, 0, 0, 0),
                font = Font,
                fontSize = Fs(15)
            };
            return s;
        }

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _paper != null ? _paper : Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Sprite(Rect r, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            var tex = sprite.texture;
            Rect tr = sprite.textureRect;
            if (tr.width <= 0 || tr.height <= 0) tr = sprite.rect;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            GUI.DrawTextureWithTexCoords(r, tex, uv, true);
        }

        public static void Line(Rect r, Color c)
        {
            Fill(new Rect(r.x, r.y, r.width, 1f), c);
        }
    }
}
