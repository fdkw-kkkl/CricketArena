using System;
using System.Collections.Generic;
using UnityEngine;

namespace CricketArena
{
/// <summary>4.23.46：赛前抽签 —— 转一转决定 1 号种子，其余按转盘顺序排。与「转盘抽人」互相独立。</summary>
public partial class ArenaOverlay
{
        private static bool _lotOpen;
        private static bool _lotSpinning;
        private static float _lotAngle;
        private static float _lotFrom;
        private static float _lotTo;
        private static float _lotSpinAt;
        private static int _lotPick = -1;
        private static int _lotLastPick = -1;
        private static string _lotResult = "";
        // 4.23.88：0 = 只抽 1 号种子（其余按转盘顺序）；1 = 整张表随机重排
        private static int _lotMode;
        private static bool _lotShuffleMembers;
        private static Action _lotUndo;
        private static int[] _lotOpponents;
        private static Vector2 _lotScroll;
        private static Texture2D _lotTex;
        private static string _lotTexKey;
        private const float LotSpinTime = 2.4f;

        public static bool LotteryOpen { get { return _lotOpen; } }

        private static void OpenLottery()
        {
            _lotUndo = null;
            _lotShuffleMembers = false;
            _lotOpponents = ArenaRuntime.LotteryOpponents();
            _lotOpen = true;
            _lotSpinning = false;
            _lotPick = -1;
            _lotLastPick = -1;
            _lotAngle = 0f;
            _lotResult = "";
            _lotMode = 0;
            _lotScroll = Vector2.zero;
            Plugin.Log.LogInfo("[tour] lottery open teams=" + ArenaRuntime.TournamentSetup.Count);
        }

        private static void CloseLottery()
        {
            _lotUndo = null;
            _lotOpen = false;
            _lotSpinning = false;
        }

        private static void StartLotterySpin(int forcedIndex)
        {
            StartLotterySpin(forcedIndex, false);
        }

        /// <summary>4.23.88：shuffle = true 时停下来不是「定 1 号种子」，而是把整张表的位次随机重排。</summary>
        private static void StartLotterySpin(int forcedIndex, bool shuffle)
        {
            if (_lotSpinning) return;
            int n = ArenaRuntime.TournamentSetup.Count;
            if (n < 2)
            {
                _lotResult = "至少要 2 支队伍才能抽签";
                return;
            }
            _lotMode = shuffle ? 1 : 0;
            _lotPick = forcedIndex >= 0 && forcedIndex < n ? forcedIndex : UnityEngine.Random.Range(0, n);
            float step = 360f / n;
            float center = _lotPick * step + step * 0.5f;
            float target = -90f - center;
            while (target < _lotAngle + 1080f) target += 360f;
            _lotFrom = _lotAngle;
            _lotTo = target;
            _lotSpinAt = Time.unscaledTime;
            _lotSpinning = true;
            _lotResult = "";
        }

        private static void TickLottery()
        {
            if (!_lotSpinning) return;
            float t = Mathf.Clamp01((Time.unscaledTime - _lotSpinAt) / LotSpinTime);
            float ease = 1f - Mathf.Pow(1f - t, 2f);
            _lotAngle = Mathf.Lerp(_lotFrom, _lotTo, ease);
            if (t >= 1f)
            {
                _lotAngle = Mathf.Repeat(_lotTo, 360f);
                _lotSpinning = false;
                int n = ArenaRuntime.TournamentSetup.Count;
                if (n < 2 || _lotPick < 0 || _lotPick >= n) return;
                _lotUndo = ArenaRuntime.CaptureLotteryOrder();
                if (_lotMode == 1) ArenaRuntime.ShuffleLotteryOrder(_lotPick, _lotShuffleMembers);
                else ArenaRuntime.ApplyLotteryOrder(_lotPick);
                _lotLastPick = 0;
                _lotAngle = Mathf.Repeat(-90f - (360f / n) * 0.5f, 360f);
                _lotResult = ArenaRuntime.ConfigStatus;
                _lotTexKey = null;
                _lotScroll = Vector2.zero;
            }
        }

        private static Texture2D LotteryTexture()
        {
            int n = Mathf.Max(1, ArenaRuntime.TournamentSetup.Count);
            int vis = WheelVisualSlices(n);
            int hi = LotHighlightSlice(n, vis);
            string key = "v" + vis + "h" + hi;
            if (_lotTex != null && _lotTexKey == key) return _lotTex;
            const int size = 384;
            if (_lotTex == null || _lotTex.width != size)
                _lotTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 c1 = new Color32(216, 226, 214, 255);
            Color32 c2 = new Color32(154, 179, 150, 255);
            Color32 pickCol = new Color32(52, 118, 84, 255);
            Color32 rim = new Color32(92, 112, 88, 255);
            Color32 hub = new Color32(52, 64, 50, 255);
            Color32 line = new Color32(120, 142, 116, 255);
            float step = 360f / Mathf.Max(1, vis);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = ((size - 1 - y) + 0.5f) - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    int idx = y * size + x;
                    if (dist > half - 1f) { px[idx] = clear; continue; }
                    float r = dist / half;
                    if (r > 0.93f) { px[idx] = rim; continue; }
                    if (r < 0.05f) { px[idx] = hub; continue; }
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;
                    float sliced = ang / step;
                    int slice = Mathf.Clamp((int)sliced, 0, vis - 1);
                    Color32 col = (slice == hi) ? pickCol : ((slice % 2 == 0) ? c1 : c2);
                    if (slice != hi && (sliced - slice) * step < 0.7f) col = line;
                    px[idx] = col;
                }
            }
            _lotTex.SetPixels32(px);
            _lotTex.Apply();
            _lotTexKey = key;
            return _lotTex;
        }

        /// <summary>4.23.47：抽签盘同上，视觉格最多 12 格。</summary>
        private static int LotHighlightSlice(int n, int vis)
        {
            if (_lotSpinning || _lotLastPick < 0 || _lotLastPick >= n) return -1;
            float per = 360f / Mathf.Max(1, n);
            float slot = 360f / Mathf.Max(1, vis);
            float mid = (_lotLastPick + 0.5f) * per;
            return Mathf.Clamp((int)(mid / slot), 0, vis - 1);
        }
        private static void DrawLotteryWindow(float vw, float vh)
        {
            int n = ArenaRuntime.TournamentSetup.Count;
            float w = Mathf.Min(900f, vw - 40f);
            float h = Mathf.Min(760f, vh - 24f);
            var win = UiTheme.Place(vw, vh, w, h, "lottery");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "lottery");
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.02f, 0.02f, 0.03f, 0.70f));
            GUI.Box(win, "", UiTheme.Window);

            GUI.Label(new Rect(win.x + 20f, win.y + 8f, 420f, 36f), "\u2060抽签排位", UiTheme.Title);
            GUI.Label(new Rect(win.xMax - 320f, win.y + 16f, 300f, 24f),
                "\u2060参赛 " + n + " 支",
                UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleRight, "lotn", false));
            GUI.Label(new Rect(win.x + 22f, win.y + 50f, win.width - 44f, 24f),
                "\u2060抽一个按原顺序顺延，全部随机会重排其余签位。指针选中的队伍拿 1 号签。", UiTheme.Hint);

            // 4.29.32：小窗口下高度会变负，右侧历史区整块消失
            float side = Mathf.Clamp(win.height - 266f, 100f, Mathf.Min(360f, win.width * 0.42f));
            var box = new Rect(win.x + 26f, win.y + 92f, side, side);
            if (n >= 2)
            {
                // 4.23.47：同上，按当前坐标系绕圆心转（不要用按屏幕坐标的 RotateAroundPivot）。
                var mat = GUI.matrix;
                var pivot = new Vector3(box.center.x, box.center.y, 0f);
                GUI.matrix = mat
                    * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, _lotAngle), Vector3.one)
                    * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
                GUI.DrawTexture(box, LotteryTexture(), ScaleMode.StretchToFill, true);
                GUI.matrix = mat;
                GUI.DrawTexture(new Rect(box.center.x - 13f, box.y - 22f, 26f, 24f), WheelPointerTexture());
                string mid = _lotLastPick >= 0 && !_lotSpinning ? WheelShortLabel(ArenaRuntime.LotteryLabel(_lotLastPick)) : "抽签";
                DrawWheelCenterPlate(new Rect(box.center.x - 104f, box.center.y - 17f, 208f, 34f), mid);
            }
            else
            {
                GUI.Label(new Rect(box.x, box.y + side * 0.4f, box.width, 30f),
                    "\u2060至少要有 2 支队伍", UiTheme.Hint);
            }

            // 右侧当前顺序
            float listX = box.xMax + 24f;
            var head = new Rect(listX, win.y + 92f, win.xMax - listX - 26f, 24f);
            GUI.Label(head, "\u2060签位与首轮对手", UiTheme.Small);
            var listRect = new Rect(listX, head.yMax + 4f, head.width, box.yMax - head.yMax - 8f);
            float rowH = 30f;
            float contentH = Mathf.Max(listRect.height, n * rowH + 6f);
            ScrollWheelFallback(listRect, ref _lotScroll, contentH);
            _lotScroll = GUI.BeginScrollView(listRect, _lotScroll, new Rect(0f, 0f, listRect.width - 20f, contentH));
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(0f, i * rowH, listRect.width - 20f, rowH - 2f);
                if (i == 0) UiTheme.Fill(r, new Color(0.30f, 0.55f, 0.36f, 0.30f));
                int opp = i < _lotOpponents.Length ? _lotOpponents[i] : -1;
                UiTheme.LabelFit(new Rect(6f, r.y + 2f, r.width - 90f, 24f),
                    "\u2060" + (i + 1) + ". " + ArenaRuntime.LotteryLabel(i), UiTheme.Small);
                GUI.Label(new Rect(r.xMax - 80f, r.y + 2f, 80f, 24f),
                    opp < 0 ? "\u2060轮空" : "\u2060对 " + (opp + 1) + " 号", UiTheme.Hint);
            }
            GUI.EndScrollView();

            float x = win.x + 24f, y = win.yMax - 58f, width = win.width - 48f;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !_lotSpinning;
            if (ArenaRuntime.SquadMode && UiTheme.Btn(new Rect(x, y - 82f, 230f, 32f),
                    _lotShuffleMembers ? "\u2060全部随机 · 同时打乱队内" : "\u2060全部随机 · 保留队内顺序",
                    _lotShuffleMembers ? UiTheme.ButtonOn : UiTheme.Button))
                _lotShuffleMembers = !_lotShuffleMembers;
            float step = (width + 8f) / 4f;
            if (UiTheme.Btn(new Rect(x, y, step - 8f, 38f), "\u2060抽一个", UiTheme.ButtonOn)) StartLotterySpin(-1);
            if (UiTheme.Btn(new Rect(x + step, y, step - 8f, 38f), "\u2060全部随机", UiTheme.Button)) StartLotterySpin(-1, true);
            GUI.enabled = enabled && !_lotSpinning && _lotUndo != null;
            if (UiTheme.Btn(new Rect(x + step * 2, y, step - 8f, 38f), "\u2060撤销上次抽签", UiTheme.Button))
            {
                _lotUndo();
                _lotUndo = null;
                _lotAngle = 0;
                _lotLastPick = -1;
                _lotResult = ArenaRuntime.ConfigStatus;
                _lotScroll = Vector2.zero;
            }
            GUI.enabled = enabled;
            if (UiTheme.Btn(new Rect(x + step * 3, y, step - 8f, 38f), "\u2060关闭", UiTheme.Button)) CloseLottery();
            UiTheme.LabelFit(new Rect(x, y - 43f, width, 32f), "\u2060" + (_lotSpinning ? "抽签中…" : _lotResult), UiTheme.Label);
        }
}
}
