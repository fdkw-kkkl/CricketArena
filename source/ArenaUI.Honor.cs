using System;
using System.Collections.Generic;
using UnityEngine;

namespace CricketArena
{
/// <summary>4.23.46：冠军名人堂（读 Plugin.DataDir/champions.txt）。</summary>
public partial class ArenaOverlay
{
        private static bool _honorPanel;
        private static Vector2 _honorScroll;

        private static void OpenHonorPanel()
        {
            ArenaRuntime.EnsureHonorRoom();
            _honorPanel = true;
            _honorScroll = Vector2.zero;
        }

        private static void CloseHonorPanel()
        {
            _honorPanel = false;
        }

        private static void DrawHonorPanel(float vw, float vh)
        {
            ArenaRuntime.EnsureHonorRoom();
            float w = Mathf.Min(940f, vw - 40f);
            float h = Mathf.Min(680f, vh - 40f);
            var win = UiTheme.Place(vw, vh, w, h, "honor");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "honor");
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.02f, 0.02f, 0.03f, 0.70f));
            GUI.Box(win, "", UiTheme.Window);

            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 460f, 36f), "\u2060冠军名人堂", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "\u2060关闭", UiTheme.Button))
            {
                CloseHonorPanel();
                return;
            }
            var list = ArenaRuntime.HonorRoom;
            GUI.Label(new Rect(win.x + 22f, win.y + 52f, win.width - 44f, 24f),
                "\u2060共 " + list.Count + " 届。文件：" + ArenaRuntime.HonorPath, UiTheme.Hint);

            var head = new Rect(win.x + 22f, win.y + 84f, win.width - 44f, 24f);
            GUI.Label(new Rect(head.x, head.y, 150f, 24f), "\u2060时间", UiTheme.Small);
            GUI.Label(new Rect(head.x + 156f, head.y, 150f, 24f), "\u2060赛制", UiTheme.Small);
            GUI.Label(new Rect(head.x + 316f, head.y, 70f, 24f), "\u2060规模", UiTheme.Small);
            GUI.Label(new Rect(head.x + 394f, head.y, 90f, 24f), "\u2060队伍", UiTheme.Small);
            GUI.Label(new Rect(head.x + 492f, head.y, 200f, 24f), "\u2060冠军", UiTheme.Small);
            GUI.Label(new Rect(head.x + 700f, head.y, 180f, 24f), "\u2060战绩", UiTheme.Small);

            var area = new Rect(win.x + 22f, win.y + 112f, win.width - 44f, win.height - 160f);
            if (list.Count == 0)
            {
                GUI.Label(new Rect(area.x, area.y + 40f, area.width, 30f),
                    "\u2060还没有冠军记录：打完一届锦标赛，冠军会自动写进来。", UiTheme.Hint);
            }
            else
            {
                float rowH = 30f;
                float contentH = list.Count * rowH + 8f;
                _honorScroll = GUI.BeginScrollView(area, _honorScroll, new Rect(0f, 0f, area.width - 20f, contentH));
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var e = list[i];
                    float ry = (list.Count - 1 - i) * rowH;
                    if (i % 2 == 0) UiTheme.Fill(new Rect(0f, ry, area.width - 20f, rowH), new Color(1f, 1f, 1f, 0.03f));
                    GUI.Label(new Rect(6f, ry + 3f, 150f, 24f), "\u2060" + HonorAt(e, 0), UiTheme.Small);
                    GUI.Label(new Rect(162f, ry + 3f, 150f, 24f), "\u2060" + HonorAt(e, 1), UiTheme.Small);
                    GUI.Label(new Rect(322f, ry + 3f, 66f, 24f), "\u2060" + HonorAt(e, 2) + " 强", UiTheme.Small);
                    GUI.Label(new Rect(400f, ry + 3f, 86f, 24f), "\u2060" + HonorAt(e, 3) + " 人", UiTheme.Small);
                    GUI.Label(new Rect(498f, ry + 3f, 196f, 24f), "\u2060" + HonorAt(e, 4), UiTheme.Label);
                    GUI.Label(new Rect(706f, ry + 3f, 180f, 24f), "\u2060" + HonorAt(e, 5), UiTheme.Small);
                }
                GUI.EndScrollView();
            }
            GUI.Label(new Rect(win.x + 22f, win.yMax - 40f, win.width - 44f, 24f),
                "\u2060按时间倒序。想清空就删掉 champions.txt（关游戏后删）。", UiTheme.Hint);
        }

        private static string HonorAt(string[] e, int idx)
        {
            if (e == null || idx < 0 || idx >= e.Length) return "";
            return e[idx] ?? "";
        }
}
}
