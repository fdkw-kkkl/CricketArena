using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CricketArena
{
    public partial class ArenaOverlay
    {
        private static bool _matchReportOpen;
        private static Vector2 _matchReportScroll;

        private static void OpenMatchReport()
        {
            _matchReportOpen = true;
            _matchReportScroll = Vector2.zero;
        }

        private static void CloseMatchReport()
        {
            _matchReportOpen = false;
        }

        private static string SecText(int seconds)
        {
            int s = Mathf.Max(0, seconds);
            return (s / 60) + " 分 " + (s % 60).ToString("00") + " 秒";
        }

        private static string ActsText(Dictionary<string, int> t)
        {
            if (t == null || t.Count == 0) return "无";
            var sb = new StringBuilder();
            foreach (var kv in t)
            {
                if (sb.Length > 0) sb.Append("　");
                sb.Append(kv.Key).Append(" ").Append(kv.Value);
            }
            return sb.ToString();
        }

        /// <summary>结算界面的「战报」窗口：一局的回合数、用时、伤害、出招与逐回合明细。</summary>
        private static void DrawMatchReport(float vw, float vh)
        {
            var rep = ArenaRuntime.LastMatch;
            float w = Mathf.Min(1020f, vw - 40f);
            float h = Mathf.Min(780f, vh - 40f);
            var win = UiTheme.Place(vw, vh, w, h, "matchreport");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "matchreport");
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.66f));
            GUI.Box(win, "", UiTheme.Window);
            UiTheme.Fill(new Rect(win.x, win.y, win.width, 4f), UiTheme.Gold);

            string title = "战报";
            if (rep != null && !string.IsNullOrEmpty(rep.Mode)) title += " · " + rep.Mode;
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, win.width - 170f, 36f), "\u2060" + title, UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "\u2060关闭", UiTheme.Button))
            {
                CloseMatchReport();
                return;
            }

            if (rep == null)
            {
                GUI.Label(new Rect(win.x + 24f, win.y + 80f, win.width - 48f, 30f),
                    "\u2060还没有战报：打完一局、回到结算界面后再点「战报」。", UiTheme.Label);
                return;
            }

            float bw = win.width - 48f;
            var area = new Rect(win.x + 24f, win.y + 60f, bw, win.height - 84f);
            float rowH = 22f;
            float contentH = 276f + Mathf.Max(1, rep.Rows.Count) * rowH + 40f;
            _matchReportScroll = GUI.BeginScrollView(area, _matchReportScroll, new Rect(0f, 0f, area.width - 20f, contentH));
            try
            {
                DrawMatchReportBody(rep, area.width - 20f, rowH);
            }
            finally { GUI.EndScrollView(); }
            ScrollWheelFallback(area, ref _matchReportScroll, contentH);
        }

        private static Rect Col(float x, float w, float y, float h, float s)
        {
            return new Rect(x * s, y, w * s, h);
        }

        private static void DrawMatchReportBody(ArenaRuntime.MatchReport rep, float width, float rowH)
        {
            float y = 6f;
            string sideL = rep.Left + (rep.LeftWon ? "（胜）" : "（负）");
            string sideR = rep.Right + (rep.LeftWon ? "（负）" : "（胜）");
            GUI.Label(new Rect(0f, y, width, 26f), "\u2060" + sideL + "　vs　" + sideR, UiTheme.Label);
            y += 28f;

            string extra = string.IsNullOrEmpty(rep.Extra) ? "" : ("　｜　" + rep.Extra);
            GUI.Label(new Rect(0f, y, width, 24f),
                "\u2060共 " + rep.Rounds + " 回合　｜　用时 " + SecText(rep.SecTotal)
                + "　｜　开始 " + rep.TimeText + extra, UiTheme.Small);
            y += 28f;
            UiTheme.Fill(new Rect(0f, y, width, 1f), new Color(0f, 0f, 0f, 0.18f));
            y += 10f;

            GUI.Label(new Rect(0f, y, width, 24f),
                "\u2060伤害输出　左 " + rep.DmgL + "　右 " + rep.DmgR
                + "　｜　承受伤害　左 " + rep.TakenL + "　右 " + rep.TakenR, UiTheme.Small);
            y += 24f;
            GUI.Label(new Rect(0f, y, width, 24f),
                "\u2060治疗／回血　左 " + rep.HealL + "　右 " + rep.HealR
                + "　｜　最高单次　左 " + rep.MaxHitL + (rep.MaxHitRoundL > 0 ? "（第 " + rep.MaxHitRoundL + " 回合）" : "")
                + "　右 " + rep.MaxHitR + (rep.MaxHitRoundR > 0 ? "（第 " + rep.MaxHitRoundR + " 回合）" : ""), UiTheme.Small);
            y += 24f;
            GUI.Label(new Rect(0f, y, width, 24f),
                "\u2060平均每回合　左 " + rep.AvgDmgL + "　右 " + rep.AvgDmgR
                + "　｜　结束血量　左 " + rep.HpEndL + "/" + rep.HpMaxL + "（" + rep.HpPctL + "%）"
                + "　右 " + rep.HpEndR + "/" + rep.HpMaxR + "（" + rep.HpPctR + "%）", UiTheme.Small);
            y += 24f;
            GUI.Label(new Rect(0f, y, width, 24f),
                "\u2060出招次数　左：" + ActsText(rep.ActsL) + "　｜　右：" + ActsText(rep.ActsR), UiTheme.Small);
            y += 24f;
            if (!string.IsNullOrEmpty(rep.CsvPath))
            {
                GUI.Label(new Rect(0f, y, width, 22f), "\u2060逐回合 CSV：" + rep.CsvPath, UiTheme.Hint);
                y += 22f;
            }
            y += 8f;
            UiTheme.Fill(new Rect(0f, y, width, 1f), new Color(0f, 0f, 0f, 0.18f));
            y += 10f;

            // 4.29.32：明细列原来写死到 x=880，窗口窄了「右出招」就被裁掉 —— 按可用宽等比缩放
            float cs = Mathf.Min(1f, width / 880f);
            GUI.Label(Col(0f, 70f, y, rowH, cs), "\u2060回合", UiTheme.Small);
            GUI.Label(Col(76f, 120f, y, rowH, cs), "\u2060左血量", UiTheme.Small);
            GUI.Label(Col(200f, 120f, y, rowH, cs), "\u2060右血量", UiTheme.Small);
            GUI.Label(Col(324f, 110f, y, rowH, cs), "\u2060左输出", UiTheme.Small);
            GUI.Label(Col(438f, 110f, y, rowH, cs), "\u2060右输出", UiTheme.Small);
            GUI.Label(Col(556f, 160f, y, rowH, cs), "\u2060左出招", UiTheme.Small);
            GUI.Label(Col(720f, 160f, y, rowH, cs), "\u2060右出招", UiTheme.Small);
            y += rowH;

            int n = rep.Rows.Count;
            for (int i = 0; i < n; i++)
            {
                var r = rep.Rows[i];
                GUI.Label(Col(0f, 70f, y, rowH, cs), "\u2060" + r.Round, UiTheme.Small);
                GUI.Label(Col(76f, 120f, y, rowH, cs), "\u2060" + r.HpL, UiTheme.Small);
                GUI.Label(Col(200f, 120f, y, rowH, cs), "\u2060" + r.HpR, UiTheme.Small);
                GUI.Label(Col(324f, 110f, y, rowH, cs), "\u2060" + r.DmgL, UiTheme.Small);
                GUI.Label(Col(438f, 110f, y, rowH, cs), "\u2060" + r.DmgR, UiTheme.Small);
                GUI.Label(Col(556f, 160f, y, rowH, cs), "\u2060" + (string.IsNullOrEmpty(r.ActL) ? "-" : r.ActL), UiTheme.Small);
                GUI.Label(Col(720f, 160f, y, rowH, cs), "\u2060" + (string.IsNullOrEmpty(r.ActR) ? "-" : r.ActR), UiTheme.Small);
                y += rowH;
            }
            if (n == 0)
                GUI.Label(new Rect(0f, y, width, rowH), "\u2060这一局没有记录到逐回合明细。", UiTheme.Hint);
        }
    }
}