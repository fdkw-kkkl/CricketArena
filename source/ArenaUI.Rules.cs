using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CricketArena
{
    public partial class ArenaOverlay
    {
        private static bool _rulesPanel;
        /// <summary>4.29.6：回合上限输入框里的内容（空 = 不限）。</summary>
        private static string _roundLimitText;
        /// <summary>4.29.6：输入框旁边的步进按钮（万一输入框收不到键盘，也能调）。</summary>
        private static void StepRoundLimit(int delta)
        {
            int cur = ArenaRuntime.RoundLimit <= 0 ? 0 : ArenaRuntime.RoundLimit;
            int next = Mathf.Clamp(cur + delta, 0, 999);
            _roundLimitText = next <= 0 ? "" : next.ToString();
            ArenaRuntime.SetRoundLimit(next);
        }

        /// <summary>居中放置窗口（带拖动偏移记忆）。</summary>
        private static Rect PlaceCentered(float vw, float vh, float w, float h, string key)
        {
            return UiTheme.Place(vw, vh, w, h, key);
        }

        /// <summary>玩法与规则面板：出招禁令 + 场地 / 天候 + 一键布置 + 回合上限 + 战报开关。</summary>
        private static void DrawRulesPanel(float vw, float vh)
        {
            float w = Mathf.Min(620f, vw - 40f);
            // 4.29.32：给底部按钮留出空间，太矮时不再把窗口压到装不下正文
            float h = Mathf.Min(640f, Mathf.Max(vh - 30f, 470f));
            var win = PlaceCentered(vw, vh, w, h, "rules");
            GUI.Box(win, "", UiTheme.Window);
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "rules");
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 360f, 36f), "\u2060玩法与规则", UiTheme.Title);
            float x = win.x + 20f;
            float y = win.y + 58f;
            // 4.29.6：第一次打开时把当前上限填进输入框（空代表不限）
            if (_roundLimitText == null)
                _roundLimitText = ArenaRuntime.RoundLimit > 0 ? ArenaRuntime.RoundLimit.ToString() : "";
            else
            {
                // 4.29.32：外部直接改 RoundLimit（预设 / 房主同步）时输入框会停在旧值，跟着同步一次
                int shown;
                int want = ArenaRuntime.RoundLimit;
                bool same = int.TryParse(_roundLimitText, out shown) && shown == want;
                if (!same && !(string.IsNullOrEmpty(_roundLimitText) && want <= 0))
                    _roundLimitText = want > 0 ? want.ToString() : "";
            }

            GUI.Label(new Rect(x, y, win.width - 40f, 22f),
                "\u2060禁令适用于自动出招和联机手操，单机手操与角色强制招式除外", UiTheme.Small);
            y += 28f;
            // 4.29.8：联机时出招禁令 / 回合上限由房主决定，客端只读（改了也会被房主的设定顶回去）
            bool rulesLocked = NetSession.IsClient;
            bool guiWasEnabled = GUI.enabled;
            if (rulesLocked) GUI.enabled = false;
            for (int i = 0; i < ArenaRuntime.RuleList.Length; i++)
            {
                var flag = ArenaRuntime.RuleList[i];
                bool on = (ArenaRuntime.Rules & flag) != 0;
                float col = (win.width - 32f) / 2f;
                var r = new Rect(x + (i % 2) * col, y + (i / 2) * 36f, col - 8f, 32f);
                if (UiTheme.Btn(r, "\u2060" + ArenaRuntime.RuleName(flag), on ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    const ArenaRuleFlags solo = ArenaRuleFlags.OnlyTalk | ArenaRuleFlags.OnlyAttack | ArenaRuleFlags.Rotation;
                    ArenaRuntime.SetRules(on ? ArenaRuntime.Rules & ~flag :
                        ((flag & solo) != 0 ? flag : (ArenaRuntime.Rules & ~solo) | flag));
                }
            }
            y += 4 * 36f + 4f;
            UiTheme.LabelFit(new Rect(x + 150f, y + 5f, win.width - 190f, 22f),
                ArenaRuntime.Rules == ArenaRuleFlags.Rotation
                    ? "每轮禁一类，嘴攻→捅人→备揍→暗器→绝招，循环"
                    : "镜像对打会将一方的整套配置复制给另一方", UiTheme.Small);
            if (UiTheme.Btn(new Rect(x, y, 140f, 32f), "\u2060镜像对打", UiTheme.Button))
                MirrorMatch();
            y += 44f;

            GUI.Label(new Rect(x, y, win.width - 40f, 24f),
                "\u2060" + "回合上限（打到上限还没人倒下，就按剩余血量百分比判胜）：", UiTheme.Small);
            y += 26f;
            // 4.29.6：去掉 20 / 30 / 50 / 100 四颗固定档位，只留「不限」，其余自己填数字（0~999）
            if (UiTheme.Btn(new Rect(x, y, 112f, 32f), "\u2060不限",
                    ArenaRuntime.RoundLimit <= 0 ? UiTheme.ButtonOn : UiTheme.Button))
            {
                _roundLimitText = "";
                ArenaRuntime.SetRoundLimit(0);
            }
            GUI.SetNextControlName("roundLimitField");
            string limitTyped = GUI.TextField(new Rect(x + 122f, y, 82f, 32f), _roundLimitText ?? "", 3, UiTheme.Field);
            // 4.29.8：只收数字（最多 3 位）。以前粘进来非数字会留在框里当乱码、数值却不动；
            // 超过 999 被夹回 999 之后框里也还显示原数，现在统一按实际生效的值回填。
            if (limitTyped != _roundLimitText)
            {
                var digits = new System.Text.StringBuilder(3);
                for (int ci = 0; ci < limitTyped.Length && digits.Length < 3; ci++)
                {
                    char ch = limitTyped[ci];
                    if (ch >= '0' && ch <= '9') digits.Append(ch);
                }
                string clean = digits.ToString();
                int typedLimit;
                if (clean.Length == 0)
                {
                    _roundLimitText = "";
                    ArenaRuntime.SetRoundLimit(0);
                }
                else if (int.TryParse(clean, out typedLimit))
                {
                    ArenaRuntime.SetRoundLimit(typedLimit);   // 超过 999 会被夹回 999
                    _roundLimitText = ArenaRuntime.RoundLimit > 0 ? ArenaRuntime.RoundLimit.ToString() : "";
                }
                else _roundLimitText = clean;
            }
            GUI.Label(new Rect(x + 210f, y + 5f, 46f, 24f), "\u2060回合", UiTheme.Small);
            if (UiTheme.Btn(new Rect(x + 258f, y, 52f, 32f), "\u2060-10", UiTheme.Button)) StepRoundLimit(-10);
            if (UiTheme.Btn(new Rect(x + 316f, y, 52f, 32f), "\u2060-1", UiTheme.Button)) StepRoundLimit(-1);
            if (UiTheme.Btn(new Rect(x + 374f, y, 52f, 32f), "\u2060+1", UiTheme.Button)) StepRoundLimit(1);
            if (UiTheme.Btn(new Rect(x + 432f, y, 52f, 32f), "\u2060+10", UiTheme.Button)) StepRoundLimit(10);
            y += 38f;
            GUI.Label(new Rect(x, y, win.width - 40f, 22f),
                "\u2060当前：" + ArenaRuntime.RoundLimitLabel() + "（自己填数字 1~999；填 0 或留空＝不限）",
                UiTheme.Hint);
            y += 30f;
            if (UiTheme.Btn(new Rect(x, y, 160f, 32f), "\u2060清除全部规则", UiTheme.Button))
            {
                ArenaRuntime.SetRules(ArenaRuleFlags.None);
                // 4.29.8：名字叫「清除全部规则」，回合上限也得一起清掉，输入框跟着清空
                ArenaRuntime.SetRoundLimit(0);
                _roundLimitText = "";
            }
            GUI.enabled = guiWasEnabled;
            if (UiTheme.Btn(new Rect(x + 172f, y, 160f, 32f),
                    ArenaRuntime.ReportEnabled ? "\u2060战报：开" : "\u2060战报：关",
                    ArenaRuntime.ReportEnabled ? UiTheme.ButtonOn : UiTheme.Button))
            {
                ArenaRuntime.ReportEnabled = !ArenaRuntime.ReportEnabled;
                try { UiTheme.SaveSettings(); } catch { }
                ArenaRuntime.ConfigStatus = ArenaRuntime.ReportEnabled ? "战报：开" : "战报：关";
            }
            UiTheme.LabelFit(new Rect(x + 344f, y + 5f, win.width - 380f, 22f),
                "\u2060当前：" + ArenaRuntime.RulesLabel(),
                UiTheme.Small);

            if (rulesLocked)
                UiTheme.LabelFit(new Rect(x, y + 36f, win.width - 40f, 22f),
                    "本房规则和上限由房主决定，离房后恢复本地设置。", UiTheme.Hint);
            // 底部说明贴底两行，先预留高度，避免被窗口下边缘裁掉
            // 4.29.32：窗口矮的时候这块提示会压到上面的「清除全部规则」，索性不画
            if (win.height >= 590f)
                GUI.Label(new Rect(x, win.yMax - 102f, win.width - 40f, 44f),
                    "\u2060战报会写到 BepInEx/plugins/CricketArena/reports/ 里的\nbattle_日期_时间.csv（每回合双方动作与血量气力）。",
                    UiTheme.Hint);
            if (UiTheme.Btn(new Rect(x, win.yMax - 44f, 120f, 32f), "\u2060关闭", UiTheme.Button))
                _rulesPanel = false;
            // 4.23.80：配置体检入口（检查词条 / 助战条件有没有写错、挂在已删效果上）
            if (UiTheme.Btn(new Rect(x + 140f, win.yMax - 44f, 170f, 32f), "\u2060配置体检", UiTheme.Button))
                OpenConditionCheck();
            GUI.Label(new Rect(x + 322f, win.yMax - 40f, win.width - 350f, 26f),
                "\u2060检查条件写没写错",
                UiTheme.Hint);
        }

        // ------------------------------------------------------------------
        //  4.23.45 一键布置：镜像对打
        // ------------------------------------------------------------------

        /// <summary>4.29.8：客端收到房主的回合上限后，把规则面板的输入框一起改过来。</summary>
        public static void SyncRoundLimitBox(int limit)
        {
            _roundLimitText = limit > 0 ? limit.ToString() : "";
        }

        /// <summary>镜像对打：把一侧整套配置复制到另一侧，用来验证数值微调。
        /// 赵活只能待在左侧，所以左侧是赵活时反向复制（右侧 → 左侧）。</summary>
        private static void MirrorMatch()
        {
            var l = ArenaRuntime.LeftBuild;
            var r = ArenaRuntime.RightBuild;
            if (l == null && r == null)
            {
                ArenaRuntime.ConfigStatus = "\u2060镜像对打：左右两侧都还没有人物";
                return;
            }
            bool leftIsPlayer = l != null && l.CharId == ArenaData.PlayerKey;
            if (!leftIsPlayer && l != null)
            {
                ArenaRuntime.RightBuild = l.Clone();
                MarkDirty();
                ArenaRuntime.ConfigStatus = "\u2060镜像对打：右侧已复制左侧整套配置";
            }
            else if (r != null)
            {
                ArenaRuntime.LeftBuild = r.Clone();
                MarkDirty();
                ArenaRuntime.ConfigStatus = "\u2060镜像对打：左侧是赵活、右侧不能放主角，已把右侧配置复制到左侧";
            }
            else
            {
                ArenaRuntime.ConfigStatus = "\u2060镜像对打：左侧是赵活，右侧没有人可以复制";
            }
        }
    }
}
