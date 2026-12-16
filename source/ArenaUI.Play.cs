using System;
using System.Collections.Generic;
using UnityEngine;

namespace CricketArena
{
    /// <summary>锦标赛对战规则、赛后成长、奖池名单与选牌窗口。</summary>
    public partial class ArenaOverlay
    {
        private static bool _playPanel;

        private static void OpenPlayPanel()
        {
            _playPanel = true;
            _playBookScroll = Vector2.zero;
            _playRuleScroll = Vector2.zero;
            _poolSearch = "";
        }

        private static void ClosePlayPanel()
        {
            _playPanel = false;
        }

        // ──────────────── 4.23.86：结算窗口里的「这一场发了什么」 ────────────────
        /// <summary>胜方 / 败方这一场各自拿到了什么（没发奖励时整块不画）。</summary>
        private static void DrawRewardSummary(Rect r)
        {
            if (!ArenaRuntime.HasRewardInfo || r.height < 40f) return;
            // 4.23.87 修：原来这块是深色底 + 墨色字（Ink / InkSoft），深底上深字几乎看不见，
            // 结算窗口里只剩一条黑带。改成纸色底、金色左条、墨色字，跟窗口其它地方一致。
            UiTheme.Fill(r, UiTheme.PaperLight);
            UiTheme.Fill(new Rect(r.x, r.y, 4f, r.height), UiTheme.Gold);
            UiTheme.Fill(new Rect(r.x + 4f, r.y, Mathf.Max(1f, r.width - 4f), 1f), UiTheme.PaperDeep);
            UiTheme.Fill(new Rect(r.x + 4f, r.yMax - 1f, Mathf.Max(1f, r.width - 4f), 1f), UiTheme.PaperDeep);
            float y = r.y + 6f;
            float tw = Mathf.Max(40f, r.width - 30f);
            string head = "赛后奖励";
            if (!string.IsNullOrEmpty(ArenaRuntime.RewardMatchLabel)) head += " · " + ArenaRuntime.RewardMatchLabel;
            GUI.Label(new Rect(r.x + 14f, y, tw, 22f), "\u2060" + head, UiTheme.Label);
            y += 24f;
            // 两行奖励各占一半剩余高度，窗口矮的时候也不会被挤出框外。
            float avail = Mathf.Max(16f, r.yMax - 8f - y);
            float lineH = Mathf.Clamp(avail * 0.5f - 2f, 16f, 26f);
            if (!string.IsNullOrEmpty(ArenaRuntime.RewardWinLine))
            {
                string line = "胜方 " + ArenaRuntime.RewardTeamName + "：" + ArenaRuntime.RewardWinLine
                    + (string.IsNullOrEmpty(ArenaRuntime.RewardWinGot) ? "" : "（" + ArenaRuntime.RewardWinGot + "）");
                UiTheme.LabelFit(new Rect(r.x + 14f, y, tw, lineH), "\u2060" + line, UiTheme.Small);
                y += lineH;
            }
            if (!string.IsNullOrEmpty(ArenaRuntime.RewardLoseLine))
            {
                // 4.23.95：败方出局时写明「不再发安慰奖」，别让人以为是漏发。
                string line = "败方 " + ArenaRuntime.RewardLoseName
                    + (ArenaRuntime.RewardLoseSkipped ? "：" : "（安慰奖）：") + ArenaRuntime.RewardLoseLine
                    + (string.IsNullOrEmpty(ArenaRuntime.RewardLoseGot) ? "" : "（" + ArenaRuntime.RewardLoseGot + "）");
                UiTheme.LabelFit(new Rect(r.x + 14f, y, tw, lineH), "\u2060" + line, UiTheme.Small);
            }
        }

        // 4.23.90：奖池书单的滚动位置（只记在内存里，重开面板会回到顶部）。
        private static Vector2 _playBookScroll;
        // 4.23.92：奖励名单当前看的是哪一类（0 武学 / 2 词条 / 3 助战）。
        private static int _poolPickKind;

        private static int _playPage;
        private static Vector2 _playRuleScroll;
        private static string _poolSearch = "";
        private static readonly string[] PlayPages = { "对战规则", "赛后成长", "奖池名单" };
        private static readonly int[] PoolKinds = { 0, 2, 3 };
        private static readonly List<string> PoolIds = new List<string>(), PoolNames = new List<string>();
        private static readonly List<int> PoolVisible = new List<int>();

        private static bool PlayOption(float width, float y, string label, bool on, string description)
        {
            float bw = Mathf.Min(220f, width * 0.39f);
            GUI.Label(new Rect(bw + 14f, y, width - bw - 18f, 50f), "\u2060" + description, UiTheme.SmallWrap);
            return UiTheme.Btn(new Rect(0f, y + 5f, bw, 36f), "\u2060" + label + (on ? " · 开" : " · 关"),
                on ? UiTheme.ButtonOn : UiTheme.Button);
        }

        private static void DrawPlayPanel(float vw, float vh)
        {
            var win = UiTheme.Place(vw, vh, Mathf.Min(850f, vw - 32f), Mathf.Min(568f, vh - 24f), "play");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "play");
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.02f, 0.02f, 0.03f, 0.70f));
            GUI.Box(win, "", UiTheme.Window);
            float x = win.x + 22f, width = win.width - 44f;
            GUI.Label(new Rect(x, win.y + 10f, width - 110f, 36f), "\u2060锦标赛玩法", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 110f, win.y + 12f, 88f, 32f), "\u2060关闭"))
            {
                ClosePlayPanel();
                return;
            }
            float step = (width + 8f) / 3f;
            for (int i = 0; i < PlayPages.Length; i++)
                if (UiTheme.Btn(new Rect(x + step * i, win.y + 58f, step - 8f, 34f), "\u2060" + PlayPages[i],
                    _playPage == i ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    _playPage = i;
                    _playRuleScroll = Vector2.zero;
                    GUI.FocusControl(null);
                }
            var area = new Rect(x, win.y + 106f, width, win.height - 158f);
            if (_playPage == 2) DrawPlayPool(area);
            else
            {
                float h = Mathf.Max(area.height, _playPage == 0 ? 318f : 380f);
                float w = width - 22f;
                ScrollWheelFallback(area, ref _playRuleScroll, h);
                _playRuleScroll = GUI.BeginScrollView(area, _playRuleScroll, new Rect(0, 0, w, h));
                if (_playPage == 0) DrawPlayRules(w);
                else DrawPlayGrowth(w);
                GUI.EndScrollView();
            }
            bool empty = !ArenaRuntime.RewardPoolBooks && !ArenaRuntime.RewardPoolSpecials && !ArenaRuntime.RewardPoolSupports;
            string note = !ArenaRuntime.RewardCards ? "赛后奖励已关，可在「赛后成长」开启。"
                : empty ? "胜方奖池已关，可在「奖池名单」开启至少一类。"
                : "胜方每场最多 " + ArenaRuntime.RewardWinCount + " 张 · " + (ArenaRuntime.ManualRewards ? "手动选牌" : "自动发放")
                    + " · " + (ArenaRuntime.ProgressiveBooks ? "武学升一级" : "武学练满");
            UiTheme.Fill(new Rect(x, win.yMax - 46f, width, 1f), UiTheme.PaperDeep);
            UiTheme.LabelFit(new Rect(x, win.yMax - 42f, width, 30f), "\u2060" + note + "    成长只在本届有效。", UiTheme.Hint);
        }

        private static void DrawPlayRules(float w)
        {
            if (PlayOption(w, 0, "决赛三局两胜", ArenaRuntime.FinalBo3,
                "淘汰决赛、擂台最后一战或积分赛末轮头名之战，先赢两局获胜。"))
                ArenaRuntime.SetFinalBo3(!ArenaRuntime.FinalBo3);
            if (PlayOption(w, 62, "轮换首发", ArenaRuntime.RotateLead,
                "小队打完一整场后，双方首发移到队尾。三局两胜期间不轮换。"))
            {
                ArenaRuntime.RotateLead = !ArenaRuntime.RotateLead;
                UiTheme.SaveSettings();
            }
            bool prev = GUI.enabled;
            GUI.enabled = prev && !NetSession.IsClient;
            UiTheme.LabelFit(new Rect(0, 132f, w, 28f), "\u2060回合上限 · 到时按剩余血量百分比判胜", UiTheme.Label);
            var lims = ArenaRuntime.RoundLimitList;
            float bw = (w + 8f) / lims.Length;
            for (int i = 0; i < lims.Length; i++)
                if (UiTheme.Btn(new Rect(i * bw, 168, bw - 8f, 34f), lims[i] <= 0 ? "\u2060不限" : "\u2060" + lims[i] + " 回合",
                    ArenaRuntime.RoundLimit == lims[i] ? UiTheme.ButtonOn : UiTheme.Button))
                    ArenaRuntime.SetRoundLimit(lims[i]);
            UiTheme.LabelFit(new Rect(0, 228f, w, 28f), "\u2060小队连战 · 留场队员迎战下一人时恢复的血量", UiTheme.Label);
            bw = (w + 8f) / 3f;
            for (int i = 0; i < 3; i++)
                if (UiTheme.Btn(new Rect(i * bw, 264, bw - 8f, 34f), i == 0 ? "\u2060不回血" : i == 1 ? "\u2060回一半" : "\u2060回满",
                    ArenaRuntime.ChainHeal == i * 50 ? UiTheme.ButtonOn : UiTheme.Button))
                    ArenaRuntime.SetChainHeal(i * 50);
            GUI.enabled = prev;
        }

        private static void DrawPlayGrowth(float w)
        {
            if (PlayOption(w, 0, "赛后奖励", ArenaRuntime.RewardCards, "只奖励本届还有比赛的队伍。每张牌都发给能用它的队员。"))
                ArenaRuntime.SetRewardCards(!ArenaRuntime.RewardCards);
            bool prev = GUI.enabled;
            GUI.enabled = prev && ArenaRuntime.RewardCards;
            if (PlayOption(w, 54, "胜方选牌", ArenaRuntime.ManualRewards, "从最多三张牌中挑选，也能放弃。选牌时暂停倒计时，关掉此选项则自动发牌。"))
            {
                ArenaRuntime.ManualRewards = !ArenaRuntime.ManualRewards;
                UiTheme.SaveSettings();
            }
            if (PlayOption(w, 108, "逐级修炼", ArenaRuntime.ProgressiveBooks, "胜方每次获得武学只升一级，未学从一级开始。关闭时直接练满。"))
            {
                ArenaRuntime.ProgressiveBooks = !ArenaRuntime.ProgressiveBooks;
                UiTheme.SaveSettings();
            }
            if (PlayOption(w, 162, "胜方奖励去重", ArenaRuntime.RewardNoRepeat, "优先发本届没领过的牌。当前队伍可用的牌发完后才循环。"))
                ArenaRuntime.SetRewardNoRepeat(!ArenaRuntime.RewardNoRepeat);
            if (PlayOption(w, 216, "败方安慰奖", ArenaRuntime.RewardConsolation, "败方随机获得一本武学。沿用武学名单，独立于胜方类别开关和去重。"))
                ArenaRuntime.SetRewardConsolation(!ArenaRuntime.RewardConsolation);
            float bw = (w + 8f) / 4f;
            for (int i = 0; i < 2; i++)
                if (UiTheme.Btn(new Rect(i * bw, 292, bw - 8f, 36f), "\u2060胜方 " + (i + 1) + " 张",
                    ArenaRuntime.RewardWinCount == i + 1 ? UiTheme.ButtonOn : UiTheme.Button))
                    ArenaRuntime.SetRewardWinCount(i + 1);
            GUI.enabled = GUI.enabled && ArenaRuntime.RewardConsolation;
            for (int i = 0; i < 2; i++)
                if (UiTheme.Btn(new Rect((i + 2) * bw, 292, bw - 8f, 36f), i == 0 ? "\u2060败方升一级" : "\u2060败方练满",
                    ArenaRuntime.RewardConsolationFull == (i == 1) ? UiTheme.ButtonOn : UiTheme.Button))
                    ArenaRuntime.SetRewardConsolationFull(i == 1);
            GUI.enabled = prev;
        }

        private static void DrawPlayPool(Rect area)
        {
            float x = area.x, y = area.y, w = area.width, step = (w + 8f) / 3f;
            for (int i = 0; i < PoolKinds.Length; i++)
            {
                int k = PoolKinds[i];
                bool on = ArenaRuntime.RewardPoolType(k);
                if (UiTheme.Btn(new Rect(x + i * step, y, step - 8f, 32f), "\u2060" + KindName(k) + (on ? " · 已入池" : " · 已关闭"),
                    _poolPickKind == k ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    _poolPickKind = k;
                    _playBookScroll = Vector2.zero;
                    _poolSearch = "";
                }
            }
            int kind = _poolPickKind;
            bool active = ArenaRuntime.RewardPoolType(kind);
            if (UiTheme.Btn(new Rect(x, y + 42f, 134f, 30f), (active ? "\u2060移出" : "\u2060加入") + "胜方奖池"))
                ArenaRuntime.SetRewardPoolType(kind, !active);
            if (UiTheme.Btn(new Rect(x + 142, y + 42f, 106f, 30f), "\u2060恢复全选")) ArenaRuntime.ResetRewardPoolKind(kind);
            GUI.Label(new Rect(x + 256, y + 44, 54, 26), "\u2060搜索", UiTheme.Small);
            string search = GUI.TextField(new Rect(x + 310, y + 42, w - 310, 30), _poolSearch, 40, UiTheme.Field);
            if (search != _poolSearch) { _poolSearch = search; _playBookScroll = Vector2.zero; }
            ArenaRuntime.RewardPoolEntries(kind, PoolIds, PoolNames);
            PoolVisible.Clear();
            int selected = 0;
            for (int i = 0; i < PoolIds.Count; i++)
            {
                if (ArenaRuntime.RewardPoolAllowed(kind, PoolIds[i])) selected++;
                if (PoolNames[i].IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    PoolIds[i].IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) PoolVisible.Add(i);
            }
            UiTheme.LabelFit(new Rect(x, y + 78, w, 26), "\u2060" + KindName(kind) + "已选 " + selected + "/" + PoolIds.Count
                + "    匹配 " + PoolVisible.Count + " 项    点击条目切换，至少保留一项。", UiTheme.Hint);
            var list = new Rect(x, y + 110f, w, Mathf.Max(32f, area.height - 110f));
            int cols = w >= 690 ? 3 : 2;
            float cell = (w - 22f) / cols;
            float h = Mathf.Max(list.height, ((PoolVisible.Count + cols - 1) / cols) * 36f);
            ScrollWheelFallback(list, ref _playBookScroll, h);
            _playBookScroll = GUI.BeginScrollView(list, _playBookScroll, new Rect(0, 0, w - 20, h));
            int start = Mathf.Max(0, (int)(_playBookScroll.y / 36f) * cols);
            int end = Mathf.Min(PoolVisible.Count, start + (Mathf.CeilToInt(list.height / 36f) + 1) * cols);
            for (int j = start; j < end; j++)
            {
                int i = PoolVisible[j];
                bool on = ArenaRuntime.RewardPoolAllowed(kind, PoolIds[i]);
                if (UiTheme.Btn(new Rect(j % cols * cell, j / cols * 36f, cell - 5f, 31f),
                    (on ? "\u2060已选 · " : "\u2060") + PoolNames[i], on ? UiTheme.ButtonOn : UiTheme.Button))
                    ArenaRuntime.ToggleRewardPoolEntry(kind, PoolIds[i]);
            }
            if (PoolVisible.Count == 0) GUI.Label(new Rect(0, 0, w - 24, 30), "\u2060没有匹配的条目", UiTheme.Hint);
            GUI.EndScrollView();
        }

        private static void DrawRewardPopup(float vw, float vh)
        {
            if (!ArenaRuntime.RewardPending) return;
            if (!ArenaRuntime.TournamentActive)
            {
                ArenaRuntime.CloseReward();
                return;
            }
            int n = ArenaRuntime.RewardChoices.Count;
            if (n == 0)
            {
                ArenaRuntime.CloseReward();
                return;
            }
            float w = Mathf.Min(900f, vw - 60f);
            float h = Mathf.Min(470f, vh - 60f);
            var win = UiTheme.Place(vw, vh, w, h, "reward");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "reward");
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.02f, 0.02f, 0.03f, 0.70f));
            GUI.Box(win, "", UiTheme.Window);

            UiTheme.LabelFit(new Rect(win.x + 20f, win.y + 10f, win.width - 40f, 34f),
                "\u2060胜方选牌 · " + ArenaRuntime.RewardTeamName + " · 还可选 " + ArenaRuntime.RewardPicksLeft + " 张", UiTheme.Title);
            UiTheme.LabelFit(new Rect(win.x + 22f, win.y + 46f, win.width - 44f, 24f),
                "\u2060" + (ArenaRuntime.RewardWinLine.Length > 0 ? "已获得 " + ArenaRuntime.RewardWinLine : ArenaRuntime.RewardLoserNote), UiTheme.Hint);

            float gap = 14f;
            float cardW = (win.width - 44f - gap * (n - 1)) / Mathf.Max(1, n);
            float cardH = Mathf.Min(302f, win.height - 154f);
            float cy = win.y + 82f;
            // 4.23.54：标题按换行画，长名字不会被卡片裁掉
            var titleStyle = UiTheme.Derived(UiTheme.Label, UiTheme.Label.fontSize, TextAnchor.UpperLeft, "rewtitle", true);
            for (int i = 0; i < n; i++)
            {
                var card = ArenaRuntime.RewardChoices[i];
                var r = new Rect(win.x + 22f + i * (cardW + gap), cy, cardW, cardH);
                GUI.Box(r, "", UiTheme.Box);
                GUI.Label(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, 30f), "\u2060" + KindName(card.Kind), UiTheme.Chip);
                GUI.Label(new Rect(r.x + 10f, r.y + 42f, r.width - 20f, 56f), "\u2060" + card.Title, titleStyle);
                // 4.23.54：说明给足高度（以前只有 54 高，还会被「选这个」按钮压住）
                float descH = Mathf.Max(15f, r.height - 179f);
                string desc = (card.Desc ?? "").Replace("\n", " ").Replace("\r", "").Trim();
                if (desc.Length > 64) desc = desc.Substring(0, 63) + "…";
                GUI.Label(new Rect(r.x + 10f, r.y + 94f, r.width - 20f, descH), "\u2060" + desc, UiTheme.SmallWrap);
                UiTheme.LabelFit(new Rect(r.x + 10, r.yMax - 78, r.width - 20, 26),
                    "\u2060受益 · " + ArenaRuntime.RewardRecipients(card), UiTheme.Small);
                if (UiTheme.Btn(new Rect(r.x + 10f, r.yMax - 44f, r.width - 20f, 34f), "\u2060选这个", UiTheme.ButtonOn))
                {
                    ArenaRuntime.ApplyReward(i);
                    return;
                }
            }
            if (UiTheme.Btn(new Rect(win.x + 22f, win.yMax - 54f, 140f, 34f), "\u2060放弃余牌", UiTheme.Button))
                ArenaRuntime.CloseReward();
            UiTheme.LabelFit(new Rect(win.x + 176f, win.yMax - 48f, win.width - 200f, 24f),
                "\u2060选牌期间暂停计时。结束后倒计时 3 秒，已选奖励保留。", UiTheme.Hint);
        }

        private static string KindName(int kind)
        {
            switch (kind)
            {
                case 0: return "武学";
                case 1: return "装备";
                case 2: return "词条";
                case 3: return "助战";
            }
            return "奖励";
        }
}
}