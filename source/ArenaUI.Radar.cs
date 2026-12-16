using System;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.23.34：选人界面的六维图（仿原版属性面板的雷达图）+ 全部数值一览。
    /// 只读展示，不参与任何数值计算。
    /// </summary>
    public partial class ArenaOverlay
    {
        private static bool _radarOpen;
        private static bool _radarSideLeft = true;
        private static Texture2D _radarTex;
        private static int _radarTexKey = int.MinValue;

        /// <summary>六维顺序（与原版属性面板一致）：上 → 右上 → 右下 → 下 → 左下 → 左上。</summary>
        private static readonly string[] RadarLabels = { "体力", "内力", "拳掌", "暗器", "刀剑", "轻功" };

        private static Preview RadarPreview(bool left) { return left ? _leftPreview : _rightPreview; }

        private static int[] RadarValues(Preview p)
        {
            if (p == null) return new int[6];
            return new[] { p.Strength, p.StaminaAttr, p.Fist, p.Weapon, p.Sword, p.Dex };
        }

        private static void ToggleRadar(bool left)
        {
            if (_radarOpen && _radarSideLeft == left) { _radarOpen = false; return; }
            _radarOpen = true;
            _radarSideLeft = left;
            _musicPicker = false;
            _scenePicker = false;
            _pickerSide = -1;
        }

        private static float Cross2(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross2(p - a, b - a);
            float d2 = Cross2(p - b, c - b);
            float d3 = Cross2(p - c, a - c);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }

        private static Vector2 HexPoint(int i, float cx, float cy, float r)
        {
            float ang = (90f - i * 60f) * Mathf.Deg2Rad;
            return new Vector2(cx + Mathf.Cos(ang) * r, cy - Mathf.Sin(ang) * r);
        }

        private static void PlotLine(Color32[] px, int size, Vector2 a, Vector2 b, Color c, int w)
        {
            float len = Vector2.Distance(a, b);
            int steps = Mathf.Max(2, Mathf.CeilToInt(len * 1.5f));
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                float x = Mathf.Lerp(a.x, b.x, t);
                float y = Mathf.Lerp(a.y, b.y, t);
                for (int ox = -w; ox <= w; ox++)
                    for (int oy = -w; oy <= w; oy++)
                    {
                        int ix = Mathf.RoundToInt(x) + ox;
                        int iy = Mathf.RoundToInt(y) + oy;
                        if (ix < 0 || iy < 0 || ix >= size || iy >= size) continue;
                        // 4.23.37：纹理第 0 行是底部，屏幕坐标要翻转，否则画出来上下镜像
                        int idx = (size - 1 - iy) * size + ix;
                        // 不透明覆盖（网格线半透明叠加到底色上）
                        var bgc = px[idx];
                        px[idx] = Color32.Lerp(bgc, c, c.a);
                    }
            }
        }

        private static Texture2D BuildRadarTexture(int[] vals, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.filterMode = FilterMode.Bilinear;

            var px = new Color32[size * size];
            var paper = new Color(0.97f, 0.95f, 0.90f, 1f);
            for (int i = 0; i < px.Length; i++) px[i] = paper;

            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rMax = size * 0.40f;
            var grid = new Color(0.32f, 0.28f, 0.23f, 0.22f);
            var axis = new Color(0.32f, 0.28f, 0.23f, 0.16f);

            // 网格：4 圈六边形
            for (int ring = 1; ring <= 4; ring++)
            {
                float r = rMax * ring / 4f;
                for (int i = 0; i < 6; i++)
                    PlotLine(px, size, HexPoint(i, cx, cy, r), HexPoint((i + 1) % 6, cx, cy, r), grid, 0);
            }
            // 轴线
            for (int i = 0; i < 6; i++)
                PlotLine(px, size, new Vector2(cx, cy), HexPoint(i, cx, cy, rMax), axis, 0);

            // 数据多边形
            var pts = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float t = Mathf.Clamp01(vals[i] / 100f);
                pts[i] = HexPoint(i, cx, cy, rMax * Mathf.Max(0.04f, t));
            }
            var fill = new Color(0.60f, 0.18f, 0.13f, 0.30f);
            var center = new Vector2(cx, cy);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var pt = new Vector2(x + 0.5f, y + 0.5f);
                    for (int i = 0; i < 6; i++)
                    {
                        if (!InTriangle(pt, center, pts[i], pts[(i + 1) % 6])) continue;
                        // 4.23.37：同上，填充也要翻转行号
                        int idx = (size - 1 - y) * size + x;
                        px[idx] = Color32.Lerp(px[idx], fill, fill.a);
                        break;
                    }
                }
            var edge = new Color(0.60f, 0.18f, 0.13f, 0.95f);
            for (int i = 0; i < 6; i++)
                PlotLine(px, size, pts[i], pts[(i + 1) % 6], edge, 1);

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D RadarTexture(int[] vals, int size)
        {
            int key = size;
            for (int i = 0; i < vals.Length && i < 6; i++) key = key * 397 + vals[i];
            if (_radarTex != null && _radarTexKey == key) return _radarTex;
            if (_radarTex != null) { UnityEngine.Object.Destroy(_radarTex); _radarTex = null; }
            _radarTex = BuildRadarTexture(vals, size);
            _radarTexKey = key;
            return _radarTex;
        }

        private static void DrawRadarChart(Rect area, int[] vals)
        {
            int size = 256;
            var tex = RadarTexture(vals, size);
            GUI.DrawTexture(area, tex, ScaleMode.StretchToFill, true);
            float cx = area.x + area.width * 0.5f;
            float cy = area.y + area.height * 0.5f;
            float rMax = area.width * 0.40f;
            for (int i = 0; i < 6; i++)
            {
                float ang = (90f - i * 60f) * Mathf.Deg2Rad;
                float lx = cx + Mathf.Cos(ang) * (rMax + 18f);
                float ly = cy - Mathf.Sin(ang) * (rMax + 18f);
                var lr = new Rect(lx - 52f, ly - 12f, 104f, 24f);
                GUI.Label(lr, "\u2060" + RadarLabels[i] + " " + vals[i], UiTheme.Center);
            }
        }

        private static void DrawRadarWindow(float vw, float vh)
        {
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.55f));
            float w = Mathf.Min(900f, vw - 60f);
            float h = Mathf.Min(660f, vh - 60f);
            var win = UiTheme.Place(vw, vh, w, h, "radar");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "radar");
            GUI.Box(win, "", UiTheme.Window);

            bool isLeft = _radarSideLeft;
            var p = RadarPreview(isLeft);
            string who = isLeft
                ? (ArenaRuntime.LeftBuild != null ? ArenaRuntime.LeftBuild.DisplayName : "左侧")
                : (ArenaRuntime.RightBuild != null ? ArenaRuntime.RightBuild.DisplayName : "右侧");

            GUI.Label(new Rect(win.x + 20f, win.y + 12f, 420f, 38f), "\u2060六维图 · " + who, UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 330f, win.y + 14f, 100f, 32f), "\u2060左侧", isLeft ? UiTheme.ButtonOn : UiTheme.Button))
            {
                _radarSideLeft = true;
            }
            if (UiTheme.Btn(new Rect(win.xMax - 226f, win.y + 14f, 100f, 32f), "\u2060右侧", !isLeft ? UiTheme.ButtonOn : UiTheme.Button))
            {
                _radarSideLeft = false;
            }
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 14f, 90f, 32f), "\u2060关闭", UiTheme.Button))
                _radarOpen = false;

            if (p == null)
            {
                GUI.Label(new Rect(win.x + 24f, win.y + 80f, 400f, 24f), "\u2060数值计算中…", UiTheme.Small);
                return;
            }

            var vals = RadarValues(p);
            // 4.23.37：雷达图必须正方形，否则六边形被拉长、多边形跟着变形
            float lx0 = win.x + Mathf.Min(410f, win.width * 0.45f);
            float chartSide = Mathf.Min(360f, Mathf.Min(win.width * 0.42f, win.height - 110f));
            // 4.29.32：雷达图右边要给数值列留位置，窄窗口时不能压过去
            chartSide = Mathf.Max(120f, Mathf.Min(chartSide, lx0 - win.x - 40f));
            var chart = new Rect(win.x + 30f, win.y + 74f, chartSide, chartSide);
            DrawRadarChart(chart, vals);

            // 右侧：全部数值一览（两列）
            var rows = new[]
            {
                new[] { "⁠攻击", p.Attack.ToString(), "⁠防御总值", p.Defence.ToString() },
                new[] { "⁠绝招", p.Ultimate.ToString(), "⁠爆发", p.Burst.ToString() },
                new[] { "⁠暗器威力", p.WeaponDamage.ToString(), "⁠暗器爆发", p.WeaponBurst.ToString() },
                new[] { "\u2060血量", p.Hp.ToString(), "\u2060刀剑", p.Sword.ToString() },
                new[] { "\u2060气力上限", p.Stamina.ToString(), "\u2060拳掌", p.Fist.ToString() },
                new[] { "\u2060体力", p.Strength.ToString(), "\u2060暗器", p.Weapon.ToString() },
                new[] { "\u2060内力", p.StaminaAttr.ToString(), "\u2060抗毒", p.PoisonRes.ToString() },
                new[] { "\u2060轻功", p.Dex.ToString(), "\u2060抗麻", p.ParaRes.ToString() },
                new[] { "\u2060毒药", p.Poison.ToString(), "\u2060麻痹", p.Para.ToString() },
                new[] { "\u2060嘴力", p.Talk.ToString(), "\u2060防御加成", p.Def.ToString() },
                new[] { "\u2060阴阳", p.Internal.ToString(), "\u2060修养", p.Training.ToString() },
                new[] { "\u2060道德", p.Karma.ToString(), "\u2060性情", p.Disp.ToString() },
                new[] { "\u2060处世", p.Beh.ToString(), "\u2060心相", p.Mental.ToString() },
                new[] { "\u2060命运", p.Fate.ToString(), "\u2060技能", p.TalentCount.ToString() + " 项" },
            };
            float colW = Mathf.Max(150f, (win.xMax - 24f - lx0) / 2f);
            for (int i = 0; i < rows.Length; i++)
            {
                float y = win.y + 80f + i * 26f;
                GUI.Label(new Rect(lx0, y, colW, 24f), rows[i][0] + " " + rows[i][1], UiTheme.Label);
                GUI.Label(new Rect(lx0 + colW, y, colW, 24f), rows[i][2] + " " + rows[i][3], UiTheme.Label);
            }

            float hintY = win.yMax - 64f;
            GUI.Label(new Rect(win.x + 20f, hintY, win.width - 40f, 44f),
                "\u2060六维图按 0～100 缩放（体力 / 内力 / 轻功 / 刀剑 / 拳掌 / 暗器）；攻击 / 防御总值 / 绝招 / 爆发 / 暗器威力 / 暗器爆发 / 毒药 / 麻痹 走原版公式（含武学、装备、技能），改动任何数值都会立刻重算。\n「防御加成」是数值列表里直接加到防御上的一项；「防御总值」= 体力/拳掌换算 + 防御加成，就是原版面板上的那个防御。",
                UiTheme.Small);
        }
    }
}
