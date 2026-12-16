using System;
using System.Collections.Generic;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.28.3：联机候场（选人界面）的简易聊天框。
    /// 走 NetProto.MsgChat（这个号一直留着没用，老版本对端没有这个分支，收到会静默忽略，
    /// 所以握手和开局都不受影响）。只在自己这边连上、且停在选人界面时出现；
    /// 下面一排快捷短语（先暂停 / 等我一下 …）点一下就能发，省得打字。
    /// </summary>
    internal static class NetChat
    {
        private const int MaxLines = 60;
        private const int ShowLines = 7;   // 4.29.14：一屏多看两行，配合下面的滚动条
        private static readonly List<string> _log = new List<string>();
        private static readonly List<bool> _mine = new List<bool>();
        private static string _text = "";
        private static bool _open = true;
        private static Vector2 _scroll = Vector2.zero;
        // 4.29.14：以前只画最后 5 行、内容高度也按 5 行算，滚动条其实是死的；
        // 现在整份记录都能滚，_stick 表示「还贴在最新一条」（用户往上翻时自动松开）。
        private static bool _stick = true;
        private static Vector2 _pos;
        private static bool _hasPos;
        private static bool _dragging;
        private static Vector2 _grab;
        private static bool _dragMoved;   // 4.29.10：小球刚被拖过，就别再当成「点一下展开」
        // 4.28.4：上一帧画出来的那块（聊天窗或「联机聊天」小球），用来判断鼠标是不是压在上面
        private static Rect _lastRect;
        private static bool _hasRect;
        // 4.29.3：聊天框的键盘自己接管 —— 这游戏的 IMGUI 输入框经常收不到打字
        // （新输入系统下 GUI.TextField 打不进字，选人搜索框当初也是自己收字符的）。
        private static bool _typing;                 // 点进输入框后为真，此时字符从 onTextInput 收
        private static bool _keysHooked;
        private static UnityEngine.InputSystem.Keyboard _kb;
        private static float _caretAt;               // 光标闪烁用
        private const int TextMax = 90;
        // 4.29.4：战斗中 / 掉线时没法打开聊天窗，改成在画面顶上浮一条 4.5 秒的提示
        private static string _toast = "";
        private static float _toastAt = -99f;

        /// <summary>快捷短语：候场时最常说的几句。</summary>
        internal static readonly string[] Quick =
        {
            "先暂停", "等我一下", "马上开始", "换个人物",
            "开打吧", "打得漂亮", "还差一点", "GG"
        };

        /// <summary>断线 / 关房时清空（下一场重新开始聊）。</summary>
        internal static void Reset()
        {
            _log.Clear();
            _mine.Clear();
            _text = "";
            _scroll = Vector2.zero;
            _stick = true;
            _open = true;
            _typing = false;
            UnhookKeys();   // 4.29.16：断开就把键盘订阅退掉，下次连上按当前键盘重新挂
        }

        internal static void OnReceive(string who, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            text = OneLine(text);
            if (text.Length == 0) return;
            Add((string.IsNullOrEmpty(who) ? "对方" : who) + "：" + text, false);
            // 4.29.4：不在候场（打起来了 / 已结算）看不到聊天窗，改成浮一条提示
            if (ArenaRuntime.Phase != ArenaPhase.Configuring) Notify((string.IsNullOrEmpty(who) ? "对方" : who) + "：" + text);
        }

        private static string OneLine(string s)
        {
            s = (s ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (s.Length > 90) s = s.Substring(0, 90);
            return s;
        }

        private static void Add(string line, bool mine)
        {
            _log.Add(line);
            _mine.Add(mine);
            while (_log.Count > MaxLines)
            {
                _log.RemoveAt(0);
                _mine.RemoveAt(0);
            }
            // 4.29.15：这里不再强行贴底 —— 对面来一句话就把正在翻旧记录的人拽回最新，什么都看不清。
            // 只有自己发出去的话（下面 Send）才滚到底。
        }

        /// <summary>发一句：连上了才发得出去；发出去的话也记在本地面板上。</summary>
        internal static bool Send(string text)
        {
            text = OneLine(text);
            if (text.Length == 0) return false;
            if (!NetSession.SendChat(text))
            {
                ArenaRuntime.ConfigStatus = "\u2060还没连上（或对面已经走了），这句没发出去";
                return false;
            }
            Add("我：" + text, true);
            _stick = true;   // 自己发的话要看得见
            return true;
        }

        internal static void DrawChat(float vw, float vh)
        {
            if (!NetSession.Live)
            {
                // 断开 / 还没连：复位，下次连上还能看见聊天框
                _open = true;
                _text = "";
                _hasPos = false;
                _dragging = false;
                _hasRect = false;
                _typing = false;
                return;
            }
            if (ArenaRuntime.Phase != ArenaPhase.Configuring)
            {
                _hasRect = false;
                _typing = false;   // 4.29.4：离开候场就别再吃键盘了
                return;
            }
            // 4.28.4：别的模态面板（联机 / 换人 / 规则 / 存档位…）开着时不画聊天框，
            // 否则它会浮在面板上面，点聊天还会穿到面板背后的技能列表里
            if (ArenaOverlay.UiModalOpen)
            {
                _hasRect = false;
                _typing = false;   // 4.29.4：模态面板盖上来时交出键盘，否则打完字回来快捷键一直失灵
                return;
            }

            // 4.29.10：鼠标压到聊天框上时 ArenaUI 会把 GUI.enabled 关掉（免得点穿背后的按钮），
            // 聊天框是最后画的一层，得在这里自己打开 —— 否则收起成小球以后既点不开也拖不动。
            bool guiPrev = GUI.enabled;
            GUI.enabled = true;

            if (!_open)
            {
                _typing = false;
                float cw = 112f;
                float chh = 32f;
                var def = UiTheme.Place(vw, vh, cw, chh, "netchatbtn");
                float cx = Mathf.Clamp(_hasPos ? _pos.x : def.x, 0f, Mathf.Max(0f, vw - cw));
                float cy = Mathf.Clamp(_hasPos ? _pos.y : def.y, 0f, Mathf.Max(0f, vh - chh));
                var chip = new Rect(cx, cy, cw, chh);
                // 4.29.10：收起成小球以后也能按住拖走（以前只有展开时才处理拖动）
                var cev = Event.current;
                if (cev != null)
                {
                    if (cev.type == EventType.MouseDown && cev.button == 0 && chip.Contains(cev.mousePosition))
                    {
                        _dragging = true;
                        _dragMoved = false;
                        _grab = cev.mousePosition - new Vector2(chip.x, chip.y);
                    }
                    else if (cev.type == EventType.MouseDrag && _dragging)
                    {
                        _pos = cev.mousePosition - _grab;
                        _pos.x = Mathf.Clamp(_pos.x, 0f, Mathf.Max(0f, vw - cw));
                        _pos.y = Mathf.Clamp(_pos.y, 0f, Mathf.Max(0f, vh - chh));
                        _hasPos = true;
                        _dragMoved = true;
                        chip.x = _pos.x;
                        chip.y = _pos.y;
                        cev.Use();
                    }
                    else if (cev.type == EventType.MouseUp && _dragging)
                    {
                        _dragging = false;
                        if (_dragMoved) cev.Use();   // 刚拖过就不算一次点击
                    }
                }
                _lastRect = chip;
                _hasRect = true;
                if (UiTheme.Btn(chip, "\u2060联机聊天", UiTheme.ButtonOn) && !_dragMoved)
                {
                    _open = true;
                }
                GUI.enabled = guiPrev;
                return;
            }

            float w = Mathf.Min(372f, vw - 40f);
            float h = 290f;   // 4.29.14：记录区 5 行 → 7 行
            // 默认停在屏幕右下（不压住左右两侧的人物面板）；按住标题可以拖到顺眼的地方
            float x = _hasPos ? _pos.x : Mathf.Max(12f, vw - w - 24f);
            float y = _hasPos ? _pos.y : Mathf.Max(12f, vh - h - 96f);
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, vw - w));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, vh - h));
            var win = new Rect(x, y, w, h);
            var dragBar = new Rect(win.x, win.y, Mathf.Max(60f, win.width - 92f), 34f);
            var ev = Event.current;
            if (ev != null)   // 4.29.10：不再看 GUI.enabled（聊天框自己把它打开了）
            {
                if (ev.type == EventType.MouseDown && ev.button == 0 && dragBar.Contains(ev.mousePosition))
                {
                    _dragging = true;
                    _grab = ev.mousePosition - new Vector2(win.x, win.y);
                }
                else if (ev.type == EventType.MouseDrag && _dragging)
                {
                    _pos = ev.mousePosition - _grab;
                    _pos.x = Mathf.Clamp(_pos.x, 0f, Mathf.Max(0f, vw - w));
                    _pos.y = Mathf.Clamp(_pos.y, 0f, Mathf.Max(0f, vh - h));
                    _hasPos = true;
                    win.x = _pos.x;
                    win.y = _pos.y;
                    ev.Use();
                }
                else if (ev.type == EventType.MouseUp && _dragging)
                {
                    _dragging = false;
                    ev.Use();
                }
            }
            _lastRect = win;
            _hasRect = true;
            GUI.Box(win, "", UiTheme.Window);
            GUI.Label(new Rect(win.x + 14f, win.y + 8f, w - 108f, 28f), "\u2060联机聊天（回车发）", UiTheme.SubTitle);
            if (UiTheme.Btn(new Rect(win.xMax - 88f, win.y + 8f, 74f, 26f), "\u2060收起", UiTheme.Button))
            {
                _open = false;
                _typing = false;
                GUI.FocusControl(null);
                GUI.enabled = guiPrev;
                return;
            }

            float innerW = w - 28f;
            float listTop = win.y + 40f;
            float listH = ShowLines * 19f + 4f;
            var listRect = new Rect(win.x + 14f, listTop, innerW, listH);
            UiTheme.Fill(listRect, new Color(0.96f, 0.95f, 0.9f, 0.55f));
            if (_log.Count == 0)
            {
                GUI.Label(new Rect(listRect.x + 8f, listRect.y + 6f, listRect.width - 16f, 40f),
                    "\u2060还没人说话：点下面的短语，或者打字按回车。", UiTheme.SmallWrap);
            }
            else
            {
                // 4.29.14：整份记录都排进去（以前只排最后 ShowLines 行，所以滚动条拖不动、旧话也看不到）
                float contentH = _log.Count * 19f + 2f;
                float maxY = Mathf.Max(0f, contentH - listH);
                var content = new Rect(0f, 0f, listRect.width - 18f, contentH);
                if (_stick) _scroll.y = maxY;
                _scroll = GUI.BeginScrollView(listRect, _scroll, content);
                for (int i = 0; i < _log.Count; i++)
                {
                    var c = GUI.contentColor;
                    if (_mine[i]) GUI.contentColor = new Color(0.70f, 0.50f, 0.16f, 1f);
                    GUI.Label(new Rect(2f, i * 19f + 1f, content.width, 19f), "\u2060" + _log[i], UiTheme.Small);
                    GUI.contentColor = c;
                }
                GUI.EndScrollView();
                // 拉到最底就重新贴上（之后来新话继续跟着走）
                _stick = _scroll.y >= maxY - 2f;
            }

            float qbw = (innerW - 18f) / 4f;
            float qy = listTop + listH + 6f;
            for (int i = 0; i < Quick.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;
                var r = new Rect(win.x + 14f + col * (qbw + 6f), qy + row * 30f, qbw, 26f);
                if (UiTheme.Btn(r, "\u2060" + Quick[i], UiTheme.Button)) Send(Quick[i]);
            }

            float iy = qy + 2f * 30f + 4f;
            // 4.29.3：不再用 GUI.TextField（这游戏里它收不到键盘，只能点短语）。
            // 输入框自己画，点一下开始打字：字符来自 Keyboard.onTextInput，
            // 退格 / 回车（发）/ Esc（收键盘）每帧轮询；旁边再给一颗「粘贴」兜底。
            var fieldRect = new Rect(win.x + 14f, iy, innerW - 130f, 28f);
            if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
            {
                // 4.29.15：点到聊天窗外面就交出键盘。以前只有点在窗内才会改 _typing，
                // 去点技能 / 底栏按钮它还一直吃着按键，回车会把半截话发出去。
                _typing = win.Contains(ev.mousePosition) && fieldRect.Contains(ev.mousePosition);
            }
            if (_typing)
            {
                HookKeys();
                TickTyping();
            }
            GUI.Box(fieldRect, "", UiTheme.Field);
            string shown = _text ?? "";
            if (_typing && Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f) shown += "|";
            if (string.IsNullOrEmpty(shown)) shown = _typing ? "|" : "点这里打字";
            GUI.Label(new Rect(fieldRect.x + 6f, fieldRect.y + 4f, fieldRect.width - 12f, 22f),
                "\u2060" + shown, UiTheme.Small);
            if (UiTheme.Btn(new Rect(fieldRect.xMax + 6f, iy, 58f, 28f), "\u2060发送", UiTheme.ButtonOn))
            {
                if (!string.IsNullOrEmpty(_text) && Send(_text)) _text = "";
                _typing = true;
            }
            if (UiTheme.Btn(new Rect(fieldRect.xMax + 70f, iy, 58f, 28f), "\u2060粘贴", UiTheme.Button))
            {
                try { _text = OneLine(GUIUtility.systemCopyBuffer ?? ""); } catch { }
                _typing = true;
            }
            GUI.enabled = guiPrev;
        }

        /// <summary>4.29.3：输入框是不是正在打字（选人界面的快捷键要在这时候让路，
        /// 免得打出来的 r / 回车被当成「重建阵容」「开赛」）。</summary>
        internal static bool Typing
        {
            get
            {
                if (!_typing) return false;
                if (!NetSession.Live) return false;
                if (ArenaRuntime.Phase != ArenaPhase.Configuring) return false;
                if (ArenaOverlay.UiModalOpen) return false;
                return _open;
            }
        }

        /// <summary>4.29.4：浮一条提示（战斗中收到的话、掉线、重连都用它）。</summary>
        internal static void Notify(string msg)
        {
            msg = OneLine(msg);
            if (msg.Length == 0) return;
            _toast = msg;
            _toastAt = Time.unscaledTime;
        }

        /// <summary>4.29.4：画面顶上那条提示，4.5 秒后淡出；任何阶段都能画。</summary>
        internal static void DrawToast(float vw, float vh)
        {
            if (string.IsNullOrEmpty(_toast)) return;
            float age = Time.unscaledTime - _toastAt;
            if (age > 4.5f) { _toast = ""; return; }
            float a = age > 3.6f ? Mathf.Clamp01((4.5f - age) / 0.9f) : 1f;
            float w = Mathf.Min(620f, vw - 60f);
            var rect = new Rect((vw - w) * 0.5f, vh * 0.05f + 10f, w, 34f);
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            UiTheme.Fill(rect, new Color(0.10f, 0.09f, 0.07f, 0.78f * a));
            GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 24f), "⁠" + _toast, UiTheme.Center);
            GUI.color = prev;
        }

        private static void HookKeys()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            // 4.29.16：以前只挂一次（_keysHooked 直接 return）。键盘对象换了（手柄 / 蓝牙键盘断线重连、
            // InputSystem 重新枚举设备）之后，字符还往旧键盘的事件上送 —— 新键盘打不进字，聊天框像卡死。
            // 现在发现键盘换了就退订重挂。
            if (_keysHooked && _kb == kb) return;
            UnhookKeys();
            kb.onTextInput += OnChar;
            _kb = kb;
            _keysHooked = true;
        }

        /// <summary>4.29.16：把键盘订阅退掉（Reset / 换键盘 / 退出时用），免得事件一直挂在旧键盘上。</summary>
        private static void UnhookKeys()
        {
            if (!_keysHooked) return;
            try { if (_kb != null) _kb.onTextInput -= OnChar; } catch { }
            _kb = null;
            _keysHooked = false;
        }

        private static void OnChar(char c)
        {
            if (!_typing) return;
            if (c == '\n' || c == '\r' || c == '\t') return;
            if (char.IsControl(c)) return;
            if (_text == null) _text = "";
            if (_text.Length >= TextMax) return;
            _text += c;
            _caretAt = Time.unscaledTime;
        }

        private static void TickTyping()
        {
            var kb = _kb != null ? _kb : UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.backspaceKey.wasPressedThisFrame && !string.IsNullOrEmpty(_text))
            {
                _text = _text.Substring(0, _text.Length - 1);
                _caretAt = Time.unscaledTime;
            }
            if (kb.escapeKey.wasPressedThisFrame) { _typing = false; return; }
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                // 4.29.16：中文输入法还在组字（拼音没选字）时，回车是给输入法选字的，不是发送 ——
                // 以前这一下会把半截拼音 / 英文原样发出去。
                if (ImeComposing()) return;
                if (!string.IsNullOrEmpty(_text) && Send(_text)) _text = "";
            }
        }

        /// <summary>4.29.16：输入法是不是正在组字（选人界面的搜索框早有这个判断，聊天框以前漏了）。</summary>
        private static bool ImeComposing()
        {
            try
            {
                if (UnityEngine.Input.imeCompositionMode != UnityEngine.IMECompositionMode.Off
                    && !string.IsNullOrEmpty(UnityEngine.Input.compositionString)) return true;
            }
            catch { }
            return false;
        }

        /// <summary>4.28.4：鼠标是不是压在聊天框上。压在上面时把背后选人界面的按钮全禁掉，
        /// 免得点聊天窗顺带把背后的技能 / 词条 / 底栏按钮也点中（IMGUI 是按绘制顺序逐个处理事件的）。</summary>
        internal static bool CapturesMouse(float vw, float vh)
        {
            if (!_hasRect) return false;
            if (!NetSession.Live) return false;
            if (ArenaRuntime.Phase != ArenaPhase.Configuring) return false;
            if (ArenaOverlay.UiModalOpen) return false;
            var ev = Event.current;
            if (ev == null) return false;
            return _lastRect.Contains(ev.mousePosition);
        }
    }
}
