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
    public partial class ArenaOverlay
    {
        // ------------------------------------------------------------------
        //  对阵图（单败 / 双败 / 瑞士轮）
        // ------------------------------------------------------------------
        private static bool _tourHistory, _tourReview;
        private static Vector2 _tourHistoryScroll;

        private static void DrawTournamentResult(Rect win, bool review)
        {
            var e = ArenaRuntime.Bracket;
            if (e == null) return;
            string title = e.FormatLabel + "　" + (review ? e.ChampionLabel + " · " + e.TeamName(e.Champion) : e.RoundLabel);
            var full = new Rect(win.x + 22f, win.y + 12f, win.width - 44f, 36f);
            UiTheme.LabelFit(full, title, UiTheme.Derived(UiTheme.Title, 24, TextAnchor.MiddleCenter, "tour-title", false));
            string pair = e.Current == null ? e.RecordText(e.Champion) : e.TeamName(e.Current.A) + "  vs  " + e.TeamName(e.Current.B);
            string series = ArenaRuntime.SeriesHint();
            if (!string.IsNullOrEmpty(series)) pair += "　" + series;
            else if (e.SquadSize > 1) pair += "　每队 " + e.SquadSize + " 人";
            UiTheme.LabelFit(new Rect(full.x, win.y + 49f, full.width, 26f), pair, UiTheme.Center);

            int total = Mathf.Max(1, e.EstimatedMatches);
            var track = new Rect(full.x, win.y + 81f, full.width, 4f);
            UiTheme.Fill(track, new Color(0.4f, 0.36f, 0.28f, 0.32f));
            UiTheme.Fill(new Rect(track.x, track.y, track.width * e.Played.Count / total, track.height), UiTheme.Gold);
            bool rewards = !review && ArenaRuntime.HasRewardInfo && win.height >= 555f;
            var body = new Rect(full.x, win.y + 98f, full.width, win.height - (rewards ? 280f : 204f));
            if (_tourHistory) DrawTournamentHistory(body, e);
            else DrawTournamentBracket(e, body, false);
            if (rewards) DrawRewardSummary(new Rect(full.x, win.yMax - 176f, full.width, 72f));

            string status = "已完成 " + e.Played.Count + " / " + total + " 场";
            if (!review && ArenaRuntime.TPending)
            {
                if (ArenaRuntime.RewardPending) status += "　等待选择奖励";
                else if (ArenaRuntime.TPaused || _tourHistory || _matchReportOpen) status += "　赛程已暂停";
                else status += "　" + ArenaRuntime.SecondsToNext + " 秒后继续";
            }
            GUI.Label(new Rect(full.x, win.yMax - 86f, full.width, 26f), status, UiTheme.Center);
            float step = (full.width + 8f) / (review ? 2 : 5);
            Rect ButtonAt(int i) => new Rect(full.x + step * i, win.yMax - 54f, step - 8f, 36f);
            if (UiTheme.Btn(ButtonAt(0), _tourHistory ? "查看对阵图" : "赛程回顾", UiTheme.Button))
            {
                _tourHistory = !_tourHistory;
                _tourHistoryScroll = Vector2.zero;
            }
            if (review)
            {
                if (UiTheme.Btn(ButtonAt(1), "返回结算", UiTheme.ButtonOn)) _tourReview = _tourHistory = false;
                return;
            }
            if (UiTheme.Btn(ButtonAt(1), "本局战报", UiTheme.Button)) OpenMatchReport();
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && ArenaRuntime.TPending && !ArenaRuntime.RewardPending;
            if (UiTheme.Btn(ButtonAt(2), ArenaRuntime.TPaused || _tourHistory ? "恢复倒计时" : "暂停倒计时", UiTheme.Button))
            {
                ArenaRuntime.TPaused = !(ArenaRuntime.TPaused || _tourHistory);
                _tourHistory = false;
            }
            if (UiTheme.Btn(ButtonAt(3), "立即继续", UiTheme.ButtonOn))
            {
                _tourHistory = false;
                ArenaRuntime.AdvanceTournamentNow();
            }
            GUI.enabled = enabled;
            if (UiTheme.Btn(ButtonAt(4), "退出锦标赛", UiTheme.Button)) ArenaRuntime.ExitTournament();
        }

        private static void DrawTournamentHistory(Rect body, TournamentEngine e)
        {
            if (e.Played.Count == 0)
            {
                GUI.Label(body, "本场尚未分出胜负，完整比分将在对阵结束后显示", UiTheme.Center);
                return;
            }
            const float row = 35f;
            float width = body.width - 22f, height = Mathf.Max(row * e.Played.Count, body.height);
            ScrollWheelFallback(body, ref _tourHistoryScroll, height);
            _tourHistoryScroll = GUI.BeginScrollView(body, _tourHistoryScroll, new Rect(0, 0, width, height));
            for (int i = 0; i < e.Played.Count; i++)
            {
                float y = i * row;
                if (y + row < _tourHistoryScroll.y || y > _tourHistoryScroll.y + body.height) continue;
                int no = e.Played.Count - i;
                var m = e.Played[no - 1];
                if ((i & 1) == 0) UiTheme.Fill(new Rect(0, y, width, row), new Color(0.85f, 0.76f, 0.58f, 0.16f));
                UiTheme.LabelFit(new Rect(6f, y + 3f, width * .31f - 10f, 28f), "#" + no + "　" + m.PlayedLabel, UiTheme.Small);
                UiTheme.LabelFit(new Rect(width * .31f, y + 3f, width * .27f, 28f), (m.Winner == m.A ? "胜 · " : "") + m.PlayedA, UiTheme.Center);
                GUI.Label(new Rect(width * .58f, y + 3f, width * .14f, 28f), m.ScoreA + " : " + m.ScoreB, UiTheme.Center);
                UiTheme.LabelFit(new Rect(width * .72f, y + 3f, width * .27f, 28f), (m.Winner == m.B ? "胜 · " : "") + m.PlayedB, UiTheme.Center);
            }
            GUI.EndScrollView();
        }

        private static void DrawLadder(Rect area, TournamentEngine e)
        {
            if (e.Ladder.Count == 0)
            {
                UiTheme.LabelFit(new Rect(area.x, area.y, area.width, 24f), "前四晋级　第三对第四　→　挑战第二　→　挑战榜首", UiTheme.Center);
                DrawSwissTable(new Rect(area.x, area.y + 30f, area.width, area.height - 30f), e);
                return;
            }
            float step = area.height / 3f;
            for (int i = 0; i < 3; i++)
            {
                var m = e.Ladder[i];
                var box = new Rect(area.x + i * area.width * .055f, area.y + i * step + 3f, area.width * .88f, step - 6f);
                UiTheme.Fill(box, m == e.Current ? new Color(.85f, .63f, .27f, .38f) : new Color(.72f, .68f, .57f, .18f));
                string label = i == 0 ? "首战" : (i == 1 ? "次战" : "决赛");
                string a = "第 " + (3 - i) + " 名 · " + e.TeamName(m.A);
                string b = i == 0 ? "第 4 名 · " + e.TeamName(m.B) : m.B < 0 ? "上场胜者" : e.TeamName(m.B);
                string middle = m.Winner < 0 ? "VS" : m.ScoreA + " : " + m.ScoreB;
                float y = box.center.y - 15f;
                GUI.Label(new Rect(box.x, y, box.width * .14f, 30f), label, UiTheme.Center);
                UiTheme.LabelFit(new Rect(box.x + box.width * .14f, y, box.width * .35f, 30f), (m.Winner == m.A ? "胜 · " : "") + a, UiTheme.Center);
                GUI.Label(new Rect(box.x + box.width * .49f, y, box.width * .14f, 30f), middle, UiTheme.Center);
                UiTheme.LabelFit(new Rect(box.x + box.width * .63f, y, box.width * .36f, 30f), (m.Winner >= 0 && m.Winner == m.B ? "胜 · " : "") + b, UiTheme.Center);
            }
        }

        private static void DrawTournamentBracket(TournamentEngine e, Rect area, bool preview)
        {
            if (e == null || e.Teams.Count == 0)
            {
                GUI.Label(area, preview ? "⁠按当前配置无法生成对阵图（人数不足）" : "⁠对阵表准备中…",
                    UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleCenter, "b1", false));
                return;
            }
            switch (e.Format)
            {
                case TournamentFormat.DoubleElim:
                    DrawDoubleBracket(area, e);
                    break;
                case TournamentFormat.SwissLadder:
                    DrawLadder(area, e);
                    break;
                case TournamentFormat.Swiss:
                case TournamentFormat.RoundRobin:
                    DrawSwissTable(area, e);
                    break;
                case TournamentFormat.GroupsKnockout:
                    if (e.KoPhase) DrawTreeSide(area, e, 0, Mathf.Max(1, e.WbRounds), false);
                    else DrawSwissTable(area, e);
                    break;
                default:
                    DrawSingleBracket(area, e);
                    break;
            }
        }

        /// <summary>紧凑标签：小队模式附带人数，如「第2队[3]」。</summary>
        private static string TeamLabel(TournamentEngine e, int index)
        {
            string n = e.TeamName(index);
            if (index >= 0 && index < e.Teams.Count && e.SquadSize > 1)
                n += "[" + e.Teams[index].Members.Count + "]";
            return n;
        }

        private static string NullableName(TournamentEngine e, int index)
        {
            if (e == null || index < 0 || index >= e.Teams.Count) return "待定";
            return TeamLabel(e, index);
        }

        private static void DrawSingleBracket(Rect area, TournamentEngine e)
        {
            int total = e.Size;
            int rounds = e.WbRounds;
            if (total < 2 || rounds < 1) return;
            float colW = area.width / (rounds + 1);
            float slotH = area.height / total;
            var boxStyle = UiTheme.Derived(UiTheme.Chip, total >= 16 ? 11 : 13, TextAnchor.MiddleCenter, "b2");
            var lineCol = new Color(0.55f, 0.48f, 0.36f, 0.75f);

            for (int r = 0; r <= rounds; r++)
            {
                int cnt = Mathf.Max(1, total >> r);
                float cx = area.x + r * colW;
                for (int i = 0; i < cnt; i++)
                {
                    float cy = area.y + slotH * ((i + 0.5f) * (1 << r));
                    float bh = Mathf.Clamp(slotH * 1.2f, 18f, 30f);
                    var box = new Rect(cx + 4f, cy - bh / 2f, colW - 10f, bh);
                    string nm;
                    if (r == 0) nm = TeamLabel(e, i);
                    else
                    {
                        var m = e.Matches.FirstOrDefault(x => x.Bracket == 0 && x.Round == r - 1 && x.Slot == i);
                        nm = m != null && m.Winner >= 0 ? TeamLabel(e, m.Winner) : "待定";
                    }
                    bool champion = r == rounds && nm != "待定";
                    if (champion) UiTheme.Fill(box, new Color(0.93f, 0.86f, 0.68f, 0.55f));
                    GUI.Box(box, "", champion ? UiTheme.ButtonOn : UiTheme.Chip);
                    GUI.Label(new Rect(box.x + 2f, box.y, box.width - 4f, box.height), "⁠" + nm, boxStyle);
                }
                if (r < rounds)
                {
                    int pairs = cnt / 2;
                    float edge = cx + colW - 6f;
                    float nextX = cx + colW + 4f;
                    float midX = (edge + nextX) * 0.5f;
                    for (int i = 0; i < pairs; i++)
                    {
                        float y1 = area.y + slotH * ((i * 2 + 0.5f) * (1 << r));
                        float y2 = area.y + slotH * ((i * 2 + 1 + 0.5f) * (1 << r));
                        float ym = (y1 + y2) * 0.5f;
                        UiTheme.Fill(new Rect(edge, y1, midX - edge, 1f), lineCol);
                        UiTheme.Fill(new Rect(edge, y2, midX - edge, 1f), lineCol);
                        UiTheme.Fill(new Rect(midX, y1, 1f, y2 - y1), lineCol);
                        UiTheme.Fill(new Rect(midX, ym, nextX - midX, 1f), lineCol);
                    }
                }
            }
        }

        /// <summary>
        /// 双败图：左＝胜者组（从左往右），右＝败者组（从右往左，镜像），
        /// 中间是两组冠军会师的总决赛与冠军栏（4.15.7 起没有重置赛）。
        /// 每场比赛画成「上下两格」的胶囊，分别是对阵双方。
        /// </summary>
        private static void DrawDoubleBracket(Rect area, TournamentEngine e)
        {
            var head = UiTheme.Derived(UiTheme.Chip, 11, TextAnchor.MiddleLeft, "b3", false);
            float centerW = Mathf.Clamp(area.width * 0.18f, 118f, 168f);
            float sideW = (area.width - centerW) / 2f;
            var wbArea = new Rect(area.x, area.y, sideW, area.height);
            var lbArea = new Rect(area.x + sideW + centerW, area.y, sideW, area.height);
            var midArea = new Rect(area.x + sideW, area.y, centerW, area.height);

            GUI.Label(new Rect(wbArea.x + 2f, wbArea.y, 160f, 16f), "⁠胜者组", head);
            GUI.Label(new Rect(lbArea.xMax - 162f, lbArea.y, 160f, 16f), "⁠败者组",
                UiTheme.Derived(head, head.fontSize, TextAnchor.MiddleRight, "brkR", false));   // 4.29.32：别再每帧 new GUIStyle

            DrawTreeSide(wbArea, e, 0, e.WbRounds, false);
            DrawTreeSide(lbArea, e, 1, e.LbRounds, true);
            DrawFinalsColumn(midArea, e);
        }

        private static void DrawTreeSide(Rect area, TournamentEngine e, int bracket, int rounds, bool mirror)
        {
            if (rounds < 1) return;
            var body = new Rect(area.x, area.y + 18f, area.width, area.height - 38f);
            float colW = body.width / rounds;
            var lineCol = new Color(0.55f, 0.48f, 0.36f, 0.8f);
            var roundLabel = UiTheme.Derived(UiTheme.Chip, 9, TextAnchor.MiddleCenter, "b4", false);

            var lists = new List<List<BracketMatch>>();
            var rects = new List<List<Rect>>();
            for (int r = 0; r < rounds; r++)
            {
                var list = e.Matches.Where(m => m.Bracket == bracket && m.Round == r)
                    .OrderBy(m => m.Slot).ToList();
                lists.Add(list);
                var row = new List<Rect>();
                float cx = mirror ? body.xMax - (r + 1) * colW : body.x + r * colW;
                float slotH = list.Count > 0 ? body.height / list.Count : body.height;
                for (int i = 0; i < list.Count; i++)
                {
                    float cy = body.y + slotH * (i + 0.5f);
                    float bh = Mathf.Clamp(slotH * 0.66f, 20f, 34f);
                    row.Add(new Rect(cx + 4f, cy - bh / 2f, colW - 10f, bh));
                }
                rects.Add(row);
            }

            // 先画连线，再画方块（方块压住线头更干净）
            for (int r = 0; r + 1 < rounds; r++)
            {
                var from = rects[r];
                var to = rects[r + 1];
                if (from.Count == 0 || to.Count == 0) continue;
                bool half = to.Count * 2 == from.Count;
                bool same = to.Count == from.Count;
                if (!half && !same) continue;
                for (int i = 0; i < to.Count; i++)
                {
                    int c1 = half ? i * 2 : i;
                    int c2 = half ? i * 2 + 1 : i;
                    if (c2 >= from.Count) continue;
                    float y1 = from[c1].center.y;
                    float y2 = from[c2].center.y;
                    float yp = to[i].center.y;
                    float edge = mirror ? from[c1].xMin : from[c1].xMax;
                    float nextEdge = mirror ? to[i].xMax : to[i].xMin;
                    float mid = (edge + nextEdge) * 0.5f;
                    UiTheme.Fill(new Rect(Mathf.Min(edge, mid), y1, Mathf.Abs(mid - edge), 1f), lineCol);
                    if (half || Mathf.Abs(y2 - y1) > 1f)
                        UiTheme.Fill(new Rect(Mathf.Min(edge, mid), y2, Mathf.Abs(mid - edge), 1f), lineCol);
                    if (half)
                        UiTheme.Fill(new Rect(mid, Mathf.Min(y1, y2), 1f, Mathf.Abs(y2 - y1)), lineCol);
                    UiTheme.Fill(new Rect(Mathf.Min(mid, nextEdge), yp, Mathf.Abs(nextEdge - mid), 1f), lineCol);
                }
            }

            for (int r = 0; r < rounds; r++)
            {
                for (int i = 0; i < rects[r].Count; i++)
                    DrawCapsule(rects[r][i], e, lists[r][i]);
                if (rects[r].Count > 0)
                {
                    var last = rects[r][rects[r].Count - 1];
                    GUI.Label(new Rect(last.x, body.yMax + 2f, last.width, 12f), "⁠" + (r + 1), roundLabel);
                }
            }
        }

        private static void DrawFinalsColumn(Rect area, TournamentEngine e)
        {
            var head = UiTheme.Derived(UiTheme.Chip, 10, TextAnchor.MiddleCenter, "b5", false);
            var champName = new GUIStyle(head) { fontSize = 12, clipping = TextClipping.Clip };
            var gf = e.Matches.FirstOrDefault(m => m.Bracket == 2);
            bool hasChampion = e.Finished && e.Champion >= 0;
            float bw = area.width - 16f;

            // 竖直居中：整块（标题 + 总决赛 + 冠军）与两侧树的中轴对齐
            float blockH = 16f + 20f + 36f + 18f + 54f;
            float y = area.y + Mathf.Max(8f, (area.height - blockH) / 2f);
            GUI.Label(new Rect(area.x, y, area.width, 16f), "⁠两组冠军对决", head);
            var gfBox = new Rect(area.x + 8f, y + 20f, bw, 36f);
            DrawCapsule(gfBox, e, gf);

            var champBox = new Rect(area.x + 8f, gfBox.yMax + 18f, bw, 54f);
            UiTheme.Fill(champBox, hasChampion ? new Color(0.93f, 0.86f, 0.68f, 0.60f) : new Color(0f, 0f, 0f, 0.12f));
            GUI.Box(champBox, "", hasChampion ? UiTheme.ButtonOn : UiTheme.Chip);
            GUI.Label(new Rect(champBox.x, champBox.y + 5f, champBox.width, 18f), "⁠冠军", head);
            GUI.Label(new Rect(champBox.x + 2f, champBox.y + 24f, champBox.width - 4f, 24f),
                "⁠" + (hasChampion ? e.TeamName(e.Champion) : "待定"), champName);
        }

        /// <summary>一场比赛画成上下两格的胶囊：上＝A，下＝B。</summary>
        private static void DrawCapsule(Rect box, TournamentEngine e, BracketMatch m)
        {
            bool decided = m != null && m.Winner >= 0;
            UiTheme.Fill(box, decided ? new Color(0.93f, 0.86f, 0.68f, 0.45f) : new Color(0.98f, 0.97f, 0.93f, 0.40f));
            GUI.Box(box, "", UiTheme.Chip);
            var st = UiTheme.Derived(UiTheme.Chip, 9, TextAnchor.MiddleCenter, "b6");
            float hh = box.height / 2f;
            string a = m != null ? NullableName(e, m.A) : "待定";
            string b = m != null ? NullableName(e, m.B) : "待定";
            if (decided)
            {
                if (m.Winner == m.A) a = "胜 · " + a;
                else b = "胜 · " + b;
            }
            GUI.Label(new Rect(box.x + 2f, box.y + 1f, box.width - 4f, hh - 1f), "⁠" + a, st);
            GUI.Label(new Rect(box.x + 2f, box.y + hh - 1f, box.width - 4f, hh - 1f), "⁠" + b, st);
        }

        private static void DrawSwissTable(Rect area, TournamentEngine e)
        {
            var order = e.Standings();
            int rounds = Mathf.Max(1, e.SwissRoundsTotal);
            float rowH = Mathf.Min(26f, area.height / Mathf.Max(1, order.Count + 1));
            float colR = 52f;
            bool groups = e.Format == TournamentFormat.GroupsKnockout;
            float colT = Mathf.Min(190f, area.width * .22f);
            float colS = e.IsSwiss ? 112f : 80f;
            float colW = (area.width - colR - colT - colS) / rounds;
            var head = UiTheme.Derived(UiTheme.Chip, 11, TextAnchor.MiddleCenter, "b7", false);
            var cell = UiTheme.Derived(UiTheme.Chip, 10, TextAnchor.MiddleCenter, "b8");
            var nameStyle = UiTheme.Derived(UiTheme.Label, 12, TextAnchor.MiddleLeft, "b9");

            float y0 = area.y;
            GUI.Label(new Rect(area.x + 4f, y0, colR, rowH), "⁠名次", head);
            GUI.Label(new Rect(area.x + colR, y0, colT, rowH), "⁠队伍", head);
            GUI.Label(new Rect(area.x + colR + colT, y0, colS, rowH), e.IsSwiss ? "胜负 / 对手分" : "战绩", head);
            for (int r = 0; r < rounds; r++)
                GUI.Label(new Rect(area.x + colR + colT + colS + r * colW, y0, colW, rowH), "⁠第" + (r + 1) + "轮", head);

            for (int i = 0; i < order.Count; i++)
            {
                int t = order[i];
                float y = y0 + rowH * (i + 1);
                if (i % 2 == 0) UiTheme.Fill(new Rect(area.x, y, area.width, rowH), new Color(0.98f, 0.97f, 0.93f, 0.16f));
                string rank = (i + 1).ToString();
                if (groups)
                {
                    int group = e.Groups.FindIndex(g => g.Contains(t));
                    rank = ((char)('A' + group)).ToString() + (i % e.Groups[group].Count + 1);
                    if (i % e.Groups[group].Count == 0)
                        UiTheme.Fill(new Rect(area.x, y, area.width, 1f), UiTheme.Gold);
                }
                if (e.Current != null && (t == e.Current.A || t == e.Current.B))
                    UiTheme.Fill(new Rect(area.x, y, area.width, rowH), new Color(.86f, .65f, .25f, .24f));
                GUI.Label(new Rect(area.x + 4f, y, colR, rowH), rank, cell);
                UiTheme.LabelFit(new Rect(area.x + colR, y, colT, rowH), "⁠" + e.TeamName(t), nameStyle);
                GUI.Label(new Rect(area.x + colR + colT, y, colS, rowH), "⁠" + e.RecordText(t) + (e.IsSwiss ? " / " + e.Buchholz(t) : ""), cell);
                for (int r = 0; r < rounds; r++)
                {
                    BracketMatch m = null;
                    if (r < e.SwissRounds.Count)
                        m = e.SwissRounds[r].FirstOrDefault(x => x.A == t || x.B == t);
                    string text = "-";
                    if (m != null)
                    {
                        int opp = m.A == t ? m.B : m.A;
                        string on = e.TeamName(opp);
                        if (m.Winner == t) text = "胜 " + on;
                        else if (m.Winner >= 0) text = "负 " + on;
                        else text = "vs " + on;
                    }
                    UiTheme.LabelFit(new Rect(area.x + colR + colT + colS + r * colW, y, colW, rowH), "⁠" + Trim(text, 9), cell);
                }
            }
        }

    }
}
