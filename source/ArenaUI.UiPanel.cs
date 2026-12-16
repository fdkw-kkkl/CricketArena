using System;
using UnityEngine;

namespace CricketArena
{
    public partial class ArenaOverlay
    {
        /// <summary>
        /// 界面设置：整体缩放、字体缩放、语言、自动程度、数值上限、快捷键、窗口位置重置。
        /// </summary>
        /// <remarks>
        /// 4.23.22 重做排版：窗口加宽到 640，正文放进滚动区；所有会换行的文本都先用
        /// CalcHeight 按当前字号量出真实高度再排下一行，底部按钮与底部提示固定在窗口
        /// 底边往上量出来的位置。这样字放大、分辨率变小时只会出现滚动条，不会再出现
        /// 文字压字、按钮叠在一起或内容溢出窗口。
        /// </remarks>
        private static void DrawUiPanel(float vw, float vh)
        {
            float w = Mathf.Min(640f, vw - 40f);
            float h = Mathf.Min(880f, vh - 24f);
            var win = UiTheme.Place(vw, vh, w, h, "uisettings");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "uisettings");

            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.55f));
            GUI.Box(win, "", UiTheme.Window);
            UiTheme.Fill(new Rect(win.x, win.y, win.width, 4f), UiTheme.Gold);
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 340f, 36f), "⁠界面设置", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "⁠关闭", UiTheme.Button))
                _uiPanel = false;

            float bx = win.x + 20f;
            float bw = win.width - 40f;

            // 底部固定区：提示行高度按当前字号实测，按钮排在提示上方，两者互不重叠
            string foot = "⁠按住窗口左上角的标题区域可以拖动；字放大后过长文本会被截断，"
                + "要整体变大请用「界面缩放」。窗口放不下时正文可以上下滚动。";
            float footH = HintHeight(foot, bw);
            float btnY = win.yMax - 16f - footH - 10f - 36f;
            if (UiTheme.Btn(new Rect(bx, btnY, 200f, 36f), "⁠恢复所有窗口位置", UiTheme.Button))
            {
                UiTheme.ResetWindowOffsets();
                ArenaRuntime.ConfigStatus = "⁠窗口位置已恢复默认";
            }
            if (UiTheme.Btn(new Rect(bx + 212f, btnY, 160f, 36f), "⁠战绩统计", UiTheme.Button))
            {
                _statsPanel = true;
                _uiPanel = false;
                _statsScroll = Vector2.zero;
            }
            GUI.Label(new Rect(bx, btnY + 46f, bw, footH), foot, UiTheme.Hint);

            // 正文滚动区：先量高度（draw=false 不创建任何控件），再画一遍
            float bodyTop = win.y + 58f;
            float bodyH = btnY - 10f - bodyTop;
            if (bodyH < 60f) return;
            float cw = bw - 22f;
            float contentH = DrawUiPanelBody(false, 0f, 0f, cw) + 6f;
            var rect = new Rect(bx, bodyTop, bw, bodyH);
            ScrollWheelFallback(rect, ref _uiPanelScroll, contentH);
            _uiPanelScroll = GUI.BeginScrollView(rect, _uiPanelScroll, new Rect(0f, 0f, cw, contentH));
            DrawUiPanelBody(true, 0f, 0f, cw);
            GUI.EndScrollView();
        }

        private static Vector2 _uiPanelScroll;

        /// <summary>按 UI 内边距扣掉滚动条宽度后的换行文本高度。</summary>
        private static float HintHeight(string text, float width)
        {
            var st = UiTheme.Hint;
            if (st == null) return 24f;
            return Mathf.Max(24f, st.CalcHeight(new GUIContent(text ?? ""), Mathf.Max(60f, width)));
        }

        /// <summary>画一行换行说明并返回下一行的 y。</summary>
        private static float DrawHint(bool draw, float x, float y, float width, string text)
        {
            float hh = HintHeight(text, width);
            if (draw) GUI.Label(new Rect(x, y, width, hh), text, UiTheme.Hint);
            return y + hh;
        }

        /// <summary>画一行小字（会换行）并返回下一行的 y。</summary>
        private static float DrawSmallLine(bool draw, float x, float y, float width, string text)
        {
            var st = UiTheme.SmallWrap;
            float hh = st != null
                ? Mathf.Max(20f, st.CalcHeight(new GUIContent(text ?? ""), Mathf.Max(60f, width)))
                : 20f;
            if (draw) GUI.Label(new Rect(x, y, width, hh), text, UiTheme.SmallWrap);
            return y + hh;
        }

        /// <summary>「标签 + 减 + 数值 + 加 + 默认」一行，返回下一行的 y。</summary>
        private static float DrawStepper(bool draw, float x, float y, string label, float labelW,
            string value, string defText, Action minus, Action plus, Action reset)
        {
            if (draw) GUI.Label(new Rect(x, y + 5f, labelW, 26f), label, UiTheme.Label);
            if (draw && UiTheme.Btn(new Rect(x + labelW, y, 42f, 34f), "-", UiTheme.Button))
                minus();
            if (draw) GUI.Label(new Rect(x + labelW + 48f, y + 4f, 96f, 26f), value, UiTheme.Center);
            if (draw && UiTheme.Btn(new Rect(x + labelW + 152f, y, 42f, 34f), "+", UiTheme.Button))
                plus();
            if (draw && UiTheme.Btn(new Rect(x + labelW + 204f, y, 120f, 34f), defText, UiTheme.Button))
                reset();
            return y + 34f;
        }

        /// <summary>
        /// 界面设置正文。draw=false 时只按当前字号量高度、不创建控件，
        /// 所以这里每一处 GUI 调用都必须先判 draw。
        /// </summary>
        private static float DrawUiPanelBody(bool draw, float x, float y0, float width)
        {
            float y = y0;
            float gap = 14f;

            // —— 界面缩放：改的是 OnGUI 的整体缩放矩阵 ——
            y = DrawStepper(draw, x, y, "⁠界面缩放", 120f,
                UiTheme.UserScale.ToString("0.0") + " ×", "⁠默认 1.0",
                () => UiTheme.SetUserScale(UiTheme.UserScale - 0.1f),
                () => UiTheme.SetUserScale(UiTheme.UserScale + 0.1f),
                () => UiTheme.SetUserScale(1f));
            y += gap;

            // —— 字体缩放：只放大字，窗口布局跟着量出来的高度走 ——
            y = DrawStepper(draw, x, y, "⁠字体缩放", 120f,
                UiTheme.FontScale.ToString("0.00") + " ×", "⁠默认 1.0",
                () => UiTheme.SetFontScale(UiTheme.FontScale - 0.05f),
                () => UiTheme.SetFontScale(UiTheme.FontScale + 0.05f),
                () => UiTheme.SetFontScale(1f));
            y += gap;

            // —— 界面语言：只换画出来的字，不改存档 / 配置键 / 角色 key ——
            if (draw) GUI.Label(new Rect(x, y + 6f, 100f, 26f), "⁠界面语言", UiTheme.Label);
            if (draw && UiTheme.Btn(new Rect(x + 100f, y, 112f, 34f), "跟随游戏",
                    UiLang.FollowGame ? UiTheme.ButtonOn : UiTheme.Button))
                SetUiFollow();
            if (draw && UiTheme.Btn(new Rect(x + 218f, y, 100f, 34f), "简体中文",
                    !UiLang.FollowGame && !UiLang.Traditional ? UiTheme.ButtonOn : UiTheme.Button))
                SetUiLang(false);
            if (draw && UiTheme.Btn(new Rect(x + 324f, y, 100f, 34f), "繁體中文",
                    !UiLang.FollowGame && UiLang.Traditional ? UiTheme.ButtonOn : UiTheme.Button))
                SetUiLang(true);
            if (draw) GUI.Label(new Rect(x + 430f, y + 6f, Mathf.Max(60f, width - 430f), 26f),
                "⁠当前：" + UiLang.Name, UiTheme.Small);
            y += 44f;

            // —— 自动程度：半自动（出招自动、台词手动）/ 全自动（连台词也自动） ——
            if (draw) GUI.Label(new Rect(x, y + 6f, 100f, 26f), "⁠自动程度", UiTheme.Label);
            if (draw && UiTheme.Btn(new Rect(x + 100f, y, 120f, 34f), "半自动",
                    !ArenaRuntime.FullAuto ? UiTheme.ButtonOn : UiTheme.Button))
                SetAutoMode(false);
            if (draw && UiTheme.Btn(new Rect(x + 228f, y, 120f, 34f), "全自动",
                    ArenaRuntime.FullAuto ? UiTheme.ButtonOn : UiTheme.Button))
                SetAutoMode(true);
            y += 42f;
            y = DrawSmallLine(draw, x + 100f, y, width - 100f,
                "⁠半自动：出招自动，嘴攻台词要点一下；全自动：连台词也自动");
            y += 4f;
            y = DrawSmallLine(draw, x, y, width,
                "⁠实际缩放 " + UiTheme.Scale.ToString("0.00") + " ×（= 分辨率自动缩放 "
                + UiTheme.AutoScale.ToString("0.00") + " × 界面缩放）");
            y += gap + 4f;

            // —— 赵活出招权重 ——
            if (draw) GUI.Label(new Rect(x, y + 4f, 150f, 26f), "赵活出招权重", UiTheme.Label);
            if (draw && UiTheme.Btn(new Rect(x + 150f, y, 210f, 34f),
                    ArenaRuntime.FixStockAutoRates ? "均衡（推荐）" : "原版数据", UiTheme.Button))
            {
                ArenaRuntime.FixStockAutoRates = !ArenaRuntime.FixStockAutoRates;
                UiTheme.SaveSettings();
                ArenaRuntime.ConfigStatus = ArenaRuntime.FixStockAutoRates
                    ? "赵活自动出招：均衡权重"
                    : "赵活自动出招：沿用原版数据";
            }
            y += 38f;
            y = DrawHint(draw, x, y, width,
                "⁠只影响主角赵活：他的出招概率是原版默认值（嘴攻约占一半），"
                + "「均衡」会改成 捅人/暗器/绝招/嘴攻/备揍 在可用动作里均分（约各 20%）；其它角色一律不动。");
            y += gap;

            bool limitsEnabled = GUI.enabled;
            if (NetSession.IsClient) GUI.enabled = false;
            // —— 天赋上限：战斗里实际生效的天赋条数（手选 + 武学授予 + 角色自带一起算） ——
            y = DrawStepper(draw, x, y, "⁠技能上限", 120f,
                ArenaRuntime.MaxTalentSlots + " 项", "⁠默认 32",
                () => ArenaRuntime.SetTalentSlotLimit(ArenaRuntime.MaxTalentSlots - 4),
                () => ArenaRuntime.SetTalentSlotLimit(ArenaRuntime.MaxTalentSlots + 4),
                () => ArenaRuntime.SetTalentSlotLimit(32));
            y += 4f;
            y = DrawHint(draw, x, y, width,
                "⁠战斗里真正生效的技能条数（16~64）：手选技能 + 武学授予的技能 + 角色自带一起算，"
                + "超出部分按「手选 > 武学 > 自带」的优先级截断。");
            y += gap;

            // —— 词条叠加：同一条词条最多选几份 ——
            y = DrawStepper(draw, x, y, "⁠词条叠加", 120f,
                ArenaRuntime.MaxSpecialCopies + " 份", "⁠默认 3",
                () => ArenaRuntime.SetSpecialCopyLimit(ArenaRuntime.MaxSpecialCopies - 1),
                () => ArenaRuntime.SetSpecialCopyLimit(ArenaRuntime.MaxSpecialCopies + 1),
                () => ArenaRuntime.SetSpecialCopyLimit(3));
            GUI.enabled = limitsEnabled;
            y += 4f;
            y = DrawHint(draw, x, y, width,
                "⁠同一条词条最多能选几份（1~9）。只有游戏里标了「可重复」的词条能叠（如「人海战术」"
                + "C301 / C302 / C302_10）；标了「只生效一次」的词条不叠。");
            y += gap;

            // —— 装备页显示范围 ——
            if (draw) GUI.Label(new Rect(x, y + 6f, 180f, 26f), "装备页显示", UiTheme.Label);
            if (draw && UiTheme.Btn(new Rect(x + 180f, y, 150f, 34f),
                    ArenaData.ShowAllEquipTypes ? "全部类型（推荐）" : "仅常用类型",
                    ArenaData.ShowAllEquipTypes ? UiTheme.ButtonOn : UiTheme.Button))
            {
                ArenaData.ShowAllEquipTypes = !ArenaData.ShowAllEquipTypes;
                UiTheme.SaveSettings();
                ArenaRuntime.ConfigStatus = ArenaData.ShowAllEquipTypes
                    ? "装备页：显示全部类型"
                    : "装备页：只显示常用类型";
            }
            y += 38f;
            y = DrawHint(draw, x, y, width,
                "⁠默认显示全部类型（防具/武器/暗器/陷阱/制毒/炼丹）；若只想看常用的防具 + 暗器 + 陷阱，"
                + "可切成「仅常用类型」。");
            y += gap;

            // —— 快捷键：进入竞技场 / 暂停继续，可改成自己喜欢的键位 ——
            if (draw) GUI.Label(new Rect(x, y + 8f, 96f, 26f), "⁠快捷键", UiTheme.Label);
            if (draw) GUI.Label(new Rect(x + 96f, y, 120f, 22f), "⁠进入竞技场", UiTheme.Small);
            if (draw)
                _draftEnterKey = GUI.TextField(new Rect(x + 96f, y + 20f, 120f, 30f),
                    _draftEnterKey ?? UiTheme.KeyEnterArena, 12, UiTheme.Field);
            if (draw) GUI.Label(new Rect(x + 228f, y, 110f, 22f), "⁠暂停 / 继续", UiTheme.Small);
            if (draw)
                _draftPauseKey = GUI.TextField(new Rect(x + 228f, y + 20f, 120f, 30f),
                    _draftPauseKey ?? UiTheme.KeyPause, 12, UiTheme.Field);
            if (draw && UiTheme.Btn(new Rect(x + 362f, y + 18f, 96f, 32f), "⁠应用", UiTheme.Button))
                ApplyHotkeys();
            y += 56f;
            y = DrawSmallLine(draw, x, y, width,
                "⁠例：P / Escape / F5（字母、数字、F1–F12、Esc / Space / Enter 都可以）");
            y += 6f;

            // —— 作者信息（4.23.27） ——
            if (draw) GUI.Label(new Rect(x, y + 4f, 96f, 26f), "⁠作者", UiTheme.Label);
            if (draw) GUI.Label(new Rect(x + 96f, y + 8f, width - 96f, 24f),
                    "B 站：芬达口味的可口可乐　UID：291226379", UiTheme.Small);
            y += 34f;
            if (draw && UiTheme.Btn(new Rect(x + 96f, y, 120f, 32f), "⁠复制 UID", UiTheme.Button))
            {
                GUIUtility.systemCopyBuffer = "291226379";
                ArenaRuntime.ConfigStatus = "作者 UID 已复制：291226379";
            }
            y += 36f;
            y = DrawSmallLine(draw, x, y, width,
                "⁠使用问题、词条条件写错、想要新玩法，都欢迎到 B 站留言。");

            return y - y0;
        }

        private static string _draftEnterKey;
        private static string _draftPauseKey;

        /// <summary>把输入框里的按键名落到 ui.cfg（无效名字保留原值并提示）。</summary>
        private static void ApplyHotkeys()
        {
            UnityEngine.InputSystem.Key k1, k2;
            string a = (_draftEnterKey ?? "").Trim();
            string b = (_draftPauseKey ?? "").Trim();
            if (!UiTheme.TryParseKey(a, out k1))
            {
                ArenaRuntime.ConfigStatus = "进入竞技场的按键无效：" + (a.Length == 0 ? "（空）" : a);
                return;
            }
            if (!UiTheme.TryParseKey(b, out k2))
            {
                ArenaRuntime.ConfigStatus = "暂停键无效：" + (b.Length == 0 ? "（空）" : b);
                return;
            }
            UiTheme.KeyEnterArena = k1.ToString();
            UiTheme.KeyPause = k2.ToString();
            UiTheme.SaveSettings();
            ArenaRuntime.ConfigStatus = "快捷键已保存：进入 " + UiTheme.KeyEnterArena + "，暂停 " + UiTheme.KeyPause;
        }

        /// <summary>切换界面语言（简体 / 繁體）。只影响界面文字，存档与配置键不变。</summary>
        private static void SetUiLang(bool traditional)
        {
            UiLang.SetTraditional(traditional);
            ArenaRuntime.ConfigStatus = traditional ? "界面语言：繁體中文（已关闭跟随游戏）" : "界面语言：简体中文（已关闭跟随游戏）";
        }

        /// <summary>半自动 / 全自动。</summary>
        private static void SetAutoMode(bool full)
        {
            ArenaRuntime.SetFullAuto(full);
            ArenaRuntime.ConfigStatus = full ? "自动程度：全自动（台词也自动）" : "自动程度：半自动（台词手动点）";
        }

        /// <summary>跟随原游戏语言（游戏选繁体，本 MOD 也繁体）。</summary>
        private static void SetUiFollow()
        {
            UiLang.SetFollowGame(true);
            ArenaRuntime.ConfigStatus = "界面语言：跟随游戏（当前 " + UiLang.Name + "）";
        }
    }
}
