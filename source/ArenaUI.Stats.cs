using System;
using System.Collections.Generic;
using UnityEngine;

namespace CricketArena
{
    public partial class ArenaOverlay
    {
        private static bool _statsPanel;
        private static Vector2 _statsScroll;

        /// <summary>战绩统计：总计 + 最近 30 场。数据来自 plugins/CricketArena/stats.txt。</summary>
        private static void DrawStatsPanel(float vw, float vh)
        {
            float w = Mathf.Min(760f, vw - 40f);
            float h = Mathf.Min(620f, vh - 40f);
            var win = UiTheme.Place(vw, vh, w, h, "stats");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "stats");

            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.6f));
            GUI.Box(win, "", UiTheme.Window);
            UiTheme.Fill(new Rect(win.x, win.y, win.width, 4f), UiTheme.Gold);
            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 360f, 36f), "\u2060战绩统计", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "\u2060关闭", UiTheme.Button))
                _statsPanel = false;

            ArenaRuntime.StatsLoad();
            var recs = ArenaRuntime.StatsRecords;
            int total = recs.Count, lwin = 0, rounds = 0;
            for (int i = 0; i < total; i++) { if (recs[i].LeftWon) lwin++; rounds += recs[i].Rounds; }
            float rate = total > 0 ? (float)lwin / total * 100f : 0f;
            float avgRounds = total > 0 ? (float)rounds / total : 0f;

            float bx = win.x + 20f;
            float y = win.y + 64f;

            if (total == 0)
            {
                GUI.Label(new Rect(bx, y, win.width - 40f, 30f),
                    "\u2060还没有战绩。打完任意一场（单场 / 连战 / 小队 / 锦标赛）就会记一笔。", UiTheme.Label);
                GUI.Label(new Rect(bx, y + 36f, win.width - 40f, 26f),
                    "\u2060数据保存在 BepInEx/plugins/CricketArena/stats.txt（独立文件，不写游戏存档）。", UiTheme.Hint);
                return;
            }

            GUI.Label(new Rect(bx, y, 300f, 26f), "\u2060总场次：" + total, UiTheme.Label);
            GUI.Label(new Rect(bx + 300f, y, 300f, 26f),
                "\u2060左侧胜 " + lwin + "（" + rate.ToString("0.0") + "%）", UiTheme.Label);
            GUI.Label(new Rect(bx, y + 30f, 300f, 26f), "\u2060平均回合：" + avgRounds.ToString("0.0"), UiTheme.Small);
            GUI.Label(new Rect(bx + 300f, y + 30f, 380f, 26f),
                "\u2060只保留最近 500 场 · 文件：plugins/CricketArena/stats.txt", UiTheme.Small);

            y += 66f;

            // 表头
            float colTime = bx, colLeft = bx + 92f, colRes = bx + 268f, colRight = bx + 320f, colRounds = bx + 500f, colMode = bx + 574f;
            GUI.Label(new Rect(colTime, y, 90f, 22f), "\u2060时间", UiTheme.Small);
            GUI.Label(new Rect(colLeft, y, 170f, 22f), "\u2060左侧", UiTheme.Small);
            GUI.Label(new Rect(colRes, y, 50f, 22f), "\u2060结果", UiTheme.Small);
            GUI.Label(new Rect(colRight, y, 170f, 22f), "\u2060右侧", UiTheme.Small);
            GUI.Label(new Rect(colRounds, y, 70f, 22f), "\u2060回合", UiTheme.Small);
            GUI.Label(new Rect(colMode, y, 120f, 22f), "\u2060模式", UiTheme.Small);
            UiTheme.Fill(new Rect(bx, y + 24f, win.width - 40f, 1f), new Color(0f, 0f, 0f, 0.18f));

            float listTop = y + 32f;
            float listH = win.height - (listTop - win.y) - 78f;
            var area = new Rect(bx, listTop, win.width - 40f, Mathf.Max(80f, listH));
            int shown = Mathf.Min(30, recs.Count);
            float rowH = 26f;
            var content = new Rect(0f, 0f, area.width - 20f, shown * rowH + 6f);
            _statsScroll = GUI.BeginScrollView(area, _statsScroll, content);
            try
            {
                for (int i = 0; i < shown; i++)
                {
                    var r = recs[recs.Count - 1 - i];
                    float ry = i * rowH;
                    GUI.Label(new Rect(colTime - area.x, ry, 90f, 22f), "\u2060" + r.Time, UiTheme.Small);
                    GUI.Label(new Rect(colLeft - area.x, ry, 170f, 22f), "\u2060" + r.Left, UiTheme.Small);
                    GUI.Label(new Rect(colRes - area.x, ry, 50f, 22f),
                        "\u2060" + (r.LeftWon ? "胜" : "负"), UiTheme.Small);
                    GUI.Label(new Rect(colRight - area.x, ry, 170f, 22f), "\u2060" + r.Right, UiTheme.Small);
                    GUI.Label(new Rect(colRounds - area.x, ry, 70f, 22f), "\u2060" + r.Rounds, UiTheme.Small);
                    GUI.Label(new Rect(colMode - area.x, ry, 120f, 22f), "\u2060" + (r.Mode ?? ""), UiTheme.Small);
                }
            }
            finally { GUI.EndScrollView(); }
            ScrollWheelFallback(area, ref _statsScroll, content.height);

            if (UiTheme.Btn(new Rect(bx, win.yMax - 54f, 170f, 34f), "\u2060清空战绩", UiTheme.Button))
            {
                ArenaRuntime.StatsClear();
                ArenaRuntime.ConfigStatus = "战绩已清空";
                _statsScroll = Vector2.zero;
            }
            GUI.Label(new Rect(bx + 182f, win.yMax - 50f, win.width - 240f, 26f),
                "\u2060清空只删本地统计，不影响存档与配置。", UiTheme.Hint);
        }
    }
}
