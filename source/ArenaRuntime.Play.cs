using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    /// <summary>4.23.46 赛后奖励的一张卡（给可受益的队员都加一份）。</summary>
    public class ArenaReward
    {
        public int Kind;          // 0 武学 1 装备 2 词条 3 助战
        public string Key;
        public string Title = "";
        public string Desc = "";
        public int Value;
    }

    /// <summary>
    /// 4.23.46 锦标赛玩法：赛后奖励 / 冠军墙 / 决赛三局两胜 / 抽签排序。
    /// 全部只在本场算完 CombatStat 之后叠加，不改原版公式，也不碰 Time.timeScale。
    /// </summary>
    public static partial class ArenaRuntime
    {
        // ────────────── 开关（写进 ui.cfg） ──────────────

        /// <summary>胜方从武学、词条和助战中手选或自动领取。</summary>
        public static bool RewardCards = true;
        /// <summary>决赛三局两胜（只对锦标赛的决赛生效；单挑与小队都算）。</summary>
        public static bool FinalBo3;
        public static bool ManualRewards, ProgressiveBooks, RotateLead;
        public static int RewardPicksLeft { get; private set; }
        private static readonly HashSet<string> MatchGifts = new HashSet<string>();

        // ────────────── 4.23.90：奖池（玩法窗口里事先设置，写进 ui.cfg） ──────────────
        /// <summary>奖池里有没有「武学」这类奖励。</summary>
        public static bool RewardPoolBooks = true;
        /// <summary>奖池里有没有「词条」这类奖励。</summary>
        public static bool RewardPoolSpecials = true;
        /// <summary>奖池里有没有「助战」这类奖励。</summary>
        public static bool RewardPoolSupports = true;
        /// <summary>4.23.90：武学书单 —— 只抽这里面的书；空集合 = 全部武学都会抽到。</summary>
        public static readonly HashSet<string> RewardBookFilter = new HashSet<string>();
        /// <summary>4.23.92：词条名单 —— 只抽这里面的词条；空集合 = 全部词条都会抽到。</summary>
        public static readonly HashSet<string> RewardSpecialFilter = new HashSet<string>();
        /// <summary>4.23.92：助战名单 —— 只抽这里面的助战；空集合 = 全部助战都会抽到。</summary>
        public static readonly HashSet<string> RewardSupportFilter = new HashSet<string>();
        /// <summary>4.23.90：同一届里已经发过的卡不再发（抽完一轮自动重置）。</summary>
        public static bool RewardNoRepeat;
        /// <summary>本届已经发出去的卡（kind:key），只在本届有效，换届 / 取消赛事时清空。</summary>
        private static readonly HashSet<string> RewardGiven = new HashSet<string>();

        // ────────────── 4.23.91：奖励档位（玩法窗口里设置，写进 ui.cfg） ──────────────
        /// <summary>胜方每场发几张（1~2）。</summary>
        public static int RewardWinCount = 1;
        /// <summary>败方还有没有安慰奖。</summary>
        public static bool RewardConsolation = true;
        /// <summary>安慰奖是不是也直接给满级（关 = 只升 1 级）。</summary>
        public static bool RewardConsolationFull = true;

        // ────────────── 本场临时状态（不落盘） ──────────────

        private static readonly System.Random PlayRnd = new System.Random();
        private static readonly char[] HonorSep = new char[] { (char)9 };

        // ────────────── 开关 ──────────────

        public static void SetRewardCards(bool on)
        {
            RewardCards = on;
            ConfigStatus = "\u2060赛后奖励：" + (on ? "开" : "关");
            try { UiTheme.SaveSettings(); } catch { }
        }

        public static void SetFinalBo3(bool on)
        {
            FinalBo3 = on;
            ConfigStatus = "\u2060决赛三局两胜：" + (on ? "开" : "关");
            try { UiTheme.SaveSettings(); } catch { }
        }

        // ────────────── 4.23.90：奖池设置 ──────────────

        /// <summary>这一类还在不在奖池里（0 武学 / 2 词条 / 3 助战）。</summary>
        public static bool RewardPoolType(int kind)
        {
            switch (kind)
            {
                case 0: return RewardPoolBooks;
                case 2: return RewardPoolSpecials;
                case 3: return RewardPoolSupports;
            }
            return false;
        }

        public static void SetRewardPoolType(int kind, bool on)
        {
            if (kind == 0) RewardPoolBooks = on;
            else if (kind == 2) RewardPoolSpecials = on;
            else if (kind == 3) RewardPoolSupports = on;
            else return;
            int n = 0;
            if (RewardPoolBooks) n++;
            if (RewardPoolSpecials) n++;
            if (RewardPoolSupports) n++;
            ConfigStatus = "\u2060奖池：" + RewardPoolName(kind) + (on ? " 已放进奖池" : " 已移出奖池") + "（现在 " + n + " 类）";
            try { UiTheme.SaveSettings(); } catch { }
        }

        private static string RewardPoolName(int kind)
        {
            switch (kind)
            {
                case 0: return "武学";
                case 2: return "词条";
                case 3: return "助战";
            }
            return "奖励";
        }

        /// <summary>书单里这本书会不会被抽到（空集合 = 全部都会）。</summary>
        public static bool RewardBookAllowed(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (RewardBookFilter.Count == 0) return true;
            return RewardBookFilter.Contains(id);
        }

        /// <summary>点一下书单里的某一本：勾上 / 取消；全部勾满时回到「全部都会抽到」。</summary>
        public static void ToggleRewardBook(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            var all = ArenaData.Books;
            if (all == null || all.Count == 0) return;
            int total = 0;
            foreach (var b in all) if (b != null && !string.IsNullOrEmpty(b.Id)) total++;
            if (RewardBookFilter.Count == 0)
            {
                // 第一次动手：先把「全部」摊开，再摘掉这一本，语义才不会反。
                foreach (var b in all) if (b != null && !string.IsNullOrEmpty(b.Id)) RewardBookFilter.Add(b.Id);
            }
            if (RewardBookFilter.Contains(id)) RewardBookFilter.Remove(id);
            else RewardBookFilter.Add(id);
            if (RewardBookFilter.Count >= total) RewardBookFilter.Clear();
            ConfigStatus = "\u2060奖池武学：" + (RewardBookFilter.Count == 0 ? "全部 " + total + " 本" : RewardBookFilter.Count + " / " + total + " 本");
            try { UiTheme.SaveSettings(); } catch { }
        }

        /// <summary>把书单恢复成「全部武学」。</summary>
        public static void ResetRewardBooks()
        {
            RewardBookFilter.Clear();
            ConfigStatus = "\u2060奖池武学：全部";
            try { UiTheme.SaveSettings(); } catch { }
        }

        // ────────────── 4.23.92：词条 / 助战也有名单了（和书单同一套语义） ──────────────

        /// <summary>某一类奖池对应的名单集合（0 武学 / 2 词条 / 3 助战）。</summary>
        public static HashSet<string> RewardFilterOf(int kind)
        {
            if (kind == 0) return RewardBookFilter;
            if (kind == 2) return RewardSpecialFilter;
            if (kind == 3) return RewardSupportFilter;
            return null;
        }

        /// <summary>助战在界面上的短名（Desc 里「名字：说明」的前半段）。</summary>
        private static string SupportShortName(SupportInfo info)
        {
            if (info == null) return "";
            string sdesc = (info.Desc ?? "").Replace("\u2060", "").Trim();
            string sname = sdesc;
            int cut = sdesc.IndexOf('：');
            if (cut < 0) cut = sdesc.IndexOf(':');
            if (cut > 0) sname = sdesc.Substring(0, cut);
            if (string.IsNullOrEmpty(sname)) sname = info.Key;
            if (sname.Length > 14) sname = sname.Substring(0, 14) + "…";
            return sname;
        }

        /// <summary>4.23.92：把某一类奖池的所有可选条目摊进 ids / names（玩法窗口的名单列表用）。</summary>
        public static void RewardPoolEntries(int kind, List<string> ids, List<string> names)
        {
            if (ids == null || names == null) return;
            ids.Clear();
            names.Clear();
            if (kind == 0)
            {
                var all = ArenaData.Books;
                if (all == null) return;
                foreach (var b in all)
                {
                    if (b == null || string.IsNullOrEmpty(b.Id) || b.MaxLevel <= 0) continue;
                    ids.Add(b.Id);
                    names.Add(string.IsNullOrEmpty(b.Name) ? b.Id : b.Name);
                }
            }
            else if (kind == 2)
            {
                var all = ArenaData.Specials;
                if (all == null) return;
                foreach (var s in all)
                {
                    if (s == null || string.IsNullOrEmpty(s.Key)) continue;
                    ids.Add(s.Key);
                    names.Add(string.IsNullOrEmpty(s.Name) ? s.Key : s.Name);
                }
            }
            else if (kind == 3)
            {
                var all = ArenaData.Supports;
                if (all == null) return;
                foreach (var s in all)
                {
                    if (s == null || string.IsNullOrEmpty(s.Key)) continue;
                    ids.Add(s.Key);
                    names.Add(SupportShortName(s));
                }
            }
        }

        /// <summary>这一类奖池里这一项会不会被抽到（空集合 = 全部都会）。</summary>
        public static bool RewardPoolAllowed(int kind, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var filter = RewardFilterOf(kind);
            if (filter == null) return false;
            return filter.Count == 0 || filter.Contains(id);
        }

        /// <summary>点一下名单里的某一项：勾上 / 取消；全部勾满时回到「全部都会抽到」。</summary>
        public static void ToggleRewardPoolEntry(int kind, string id)
        {
            var filter = RewardFilterOf(kind);
            if (filter == null || string.IsNullOrEmpty(id)) return;
            var ids = new List<string>();
            var names = new List<string>();
            RewardPoolEntries(kind, ids, names);
            int total = ids.Count;
            if (total <= 0) return;
            if (filter.Count == 0)
            {
                // 第一次动手：先把「全部」摊开，再摘掉这一项，语义才不会反。
                foreach (var one in ids) filter.Add(one);
            }
            if (filter.Contains(id)) filter.Remove(id);
            else filter.Add(id);
            // 4.23.94：「空集合 = 全部」的语义下，取消最后一项会翻转成全部勾上（提示语也变「全部 N 项」）。
            // 这里拦住最后一项，改成保留它并给出提示。
            if (filter.Count == 0)
            {
                filter.Add(id);
                ConfigStatus = "⁠奖池" + RewardPoolName(kind) + "：至少要留一项（现在只剩这一项）";
                try { UiTheme.SaveSettings(); } catch { }
                return;
            }
            if (filter.Count >= total) filter.Clear();
            ConfigStatus = "\u2060奖池" + RewardPoolName(kind) + "："
                + (filter.Count == 0 ? "全部 " + total + " 项" : filter.Count + " / " + total + " 项");
            try { UiTheme.SaveSettings(); } catch { }
        }

        /// <summary>把某一类奖池的名单恢复成「全部」。</summary>
        public static void ResetRewardPoolKind(int kind)
        {
            var filter = RewardFilterOf(kind);
            if (filter == null) return;
            filter.Clear();
            ConfigStatus = "\u2060奖池" + RewardPoolName(kind) + "：全部";
            try { UiTheme.SaveSettings(); } catch { }
        }


        public static void SetRewardNoRepeat(bool on)
        {
            RewardNoRepeat = on;
            if (!on) RewardGiven.Clear();
            ConfigStatus = "\u2060奖池：" + (on ? "可用奖励发完再循环" : "允许重复发同一张卡");
            try { UiTheme.SaveSettings(); } catch { }
        }

        /// <summary>换届 / 取消赛事时把「本届已发过」的记录清掉。</summary>
        public static void ResetRewardPoolGiven()
        {
            RewardGiven.Clear();
        }

        // ────────────── 4.23.91：奖励档位（玩法窗口里设置，写进 ui.cfg） ──────────────
        public static void SetRewardWinCount(int n)
        {
            RewardWinCount = Mathf.Clamp(n, 1, 2);
            ConfigStatus = "\u2060奖励档位：胜方每场 " + RewardWinCount + " 张";
            try { UiTheme.SaveSettings(); } catch { }
        }

        public static void SetRewardConsolation(bool on)
        {
            RewardConsolation = on;
            ConfigStatus = "\u2060奖励档位：败方安慰奖 " + (on ? "开" : "关");
            try { UiTheme.SaveSettings(); } catch { }
        }

        public static void SetRewardConsolationFull(bool on)
        {
            RewardConsolationFull = on;
            ConfigStatus = "\u2060奖励档位：安慰奖 " + (on ? "直接满级" : "只加一级");
            try { UiTheme.SaveSettings(); } catch { }
        }

        /// <summary>4.23.90：按书单筛出的候选（空集合 = 全部武学）。</summary>
        private static List<BookInfo> RewardBookCandidates()
        {
            var list = new List<BookInfo>();
            var all = ArenaData.Books;
            if (all == null) return list;
            foreach (var b in all)
            {
                if (b == null || string.IsNullOrEmpty(b.Id) || b.MaxLevel <= 0) continue;
                if (RewardBookFilter.Count > 0 && !RewardBookFilter.Contains(b.Id)) continue;
                list.Add(b);
            }
            return list;
        }
        private static string RewardTag(ArenaReward c)
        {
            return c == null ? "" : c.Kind + ":" + c.Key;
        }

        // ────────────── 赛后奖励（自动或手选） ──────────────

        public static readonly List<ArenaReward> RewardChoices = new List<ArenaReward>();
        public static bool RewardPending;
        public static int RewardTeam = -1;
        public static string RewardTeamName = "";
        public static string RewardLoserNote = "";
        /// <summary>胜方领取结果。</summary>
        public static string RewardLastNote = "";

        // 4.23.86：结算窗口要显示「这一场谁拿到了什么」，所以把发放结果单独记一份，
        // 一直留到下一场打完（BuildRewards 再清）。
        public static string RewardMatchLabel = "";
        public static string RewardWinLine = "";
        public static string RewardWinGot = "";
        public static string RewardLoseName = "";
        public static string RewardLoseLine = "";
        public static string RewardLoseGot = "";
        /// <summary>4.23.95：败方这场打完就被淘汰了，没发安慰奖（结算窗不写「安慰奖」三个字）。</summary>
        public static bool RewardLoseSkipped;
        public static bool HasRewardInfo
        {
            get { return !string.IsNullOrEmpty(RewardWinLine) || !string.IsNullOrEmpty(RewardLoseLine); }
        }

        /// <summary>离开赛事时把上一场的奖励记录清掉，免得下一届的结算窗口还挂着旧奖励。</summary>
        public static void ClearRewardInfo()
        {
            RewardMatchLabel = "";
            RewardWinLine = "";
            RewardWinGot = "";
            RewardLoseName = "";
            RewardLoseLine = "";
            RewardLoseGot = "";
            RewardLoseSkipped = false;
        }

        /// <summary>一场打完：给胜方抽三张卡，给败方一份安慰奖。只在赛事还没结束时给。</summary>
        public static void BuildRewards(int winnerTeam, int loserTeam)
        {
            BuildRewards(winnerTeam, loserTeam, "");
        }

        /// <summary>4.23.86：带上这一场的标题（谁对谁 + 轮次），结算窗口直接显示。</summary>
        public static void BuildRewards(int winnerTeam, int loserTeam, string matchLabel)
        {
            RewardChoices.Clear();
            RewardPending = false;
            RewardTeam = -1;
            RewardTeamName = "";
            RewardLoserNote = "";
            RewardLastNote = "";
            ClearRewardInfo();
            RewardMatchLabel = matchLabel != null ? matchLabel : "";
            if (!RewardCards) return;
            var e = Bracket;
            if (e == null) return;
            if (winnerTeam < 0 || winnerTeam >= e.Teams.Count) return;
            var winTeam = e.Teams[winnerTeam];
            if (winTeam == null || winTeam.Members.Count == 0) return;
            // 4.23.95：赛后奖励是「留给下一场用的」。已经打完本届最后一场的队伍（被淘汰 / 赛事结束）
            // 再发也用不上 —— 以前淘汰队照样拿安慰奖、冠军场两边照发，看着就像白送。
            bool winHasNext = TeamHasNextMatch(e, winnerTeam);
            bool loseHasNext = loserTeam >= 0 && loserTeam < e.Teams.Count && TeamHasNextMatch(e, loserTeam);
            // 败方安慰：随机一本武学（4.23.89 起直接满级，不至于白打）
            // 4.23.91：安慰奖可以整个关掉，也可以改成只加一级（奖励档位）。
            try
            {
                if (loserTeam >= 0 && loserTeam < e.Teams.Count && !loseHasNext)
                {
                    // 4.23.95：败方已经在本届出局了，安慰奖发了也没有下一场能用。
                    var loseOut = e.Teams[loserTeam];
                    if (loseOut != null)
                    {
                        RewardLoseName = loseOut.Name;
                        RewardLoseLine = "本队已无后续比赛，不再发安慰奖";
                        RewardLoseGot = "";
                        RewardLoseSkipped = true;
                        Plugin.Log.LogInfo("[tour] reward consolation skipped team=" + loseOut.Name + " — 已经出局");
                    }
                }
                else if (!RewardConsolation && loserTeam >= 0 && loserTeam < e.Teams.Count)
                {
                    var loseTeam = e.Teams[loserTeam];
                    if (loseTeam != null)
                    {
                        RewardLoseName = loseTeam.Name;
                        RewardLoseLine = "本场没有安慰奖（玩法窗口里可以打开）";
                        RewardLoseGot = "";
                    }
                }
                else if (loserTeam >= 0 && loserTeam < e.Teams.Count)
                {
                    var loseTeam = e.Teams[loserTeam];
                    var card = MakeBookRewardForTeam(loseTeam, RewardConsolationFull);
                    if (loseTeam != null && card != null)
                    {
                        int lch = 0;
                        var lgot = new List<string>();
                        foreach (var b in loseTeam.Members)
                            if (ApplyRewardTo(b, card)) { lch++; lgot.Add(NameOfBuildShort(b)); }
                        RewardLoseName = loseTeam.Name;
                        RewardLoseLine = card.Title;
                        RewardLoseGot = lch + "/" + loseTeam.Members.Count + " 人"
                            + (lgot.Count > 0 ? "：" + JoinNames(lgot) : "（都已经练到上限，这次没变化）");
                        RewardLoserNote = loseTeam.Name + " 得到安慰：" + card.Title;
                        Plugin.Log.LogInfo("[tour] reward consolation team=" + loseTeam.Name + " card=" + card.Title
                            + " applied=" + lch + "/" + loseTeam.Members.Count);
                    }
                    else if (loseTeam != null)
                    {
                        RewardLoseName = loseTeam.Name;
                        RewardLoseLine = "名单中没有队员可提升的武学";
                    }
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[tour] 安慰奖失败：" + ex.Message); }
            // 4.23.95：冠军赛（或本届最后一场）打完就没有下一场了，胜方同样不发。
            if (!winHasNext)
            {
                RewardTeamName = e.TeamName(winnerTeam);
                RewardWinLine = "本队已无后续比赛，本场不再发赛后奖励";
                RewardWinGot = "";
                RewardLastNote = RewardTeamName + " 已经打完本届最后一场，赛后奖励不发";
                ConfigStatus = "⁠赛后奖励：" + RewardLastNote;
                Plugin.Log.LogInfo("[tour] reward skipped team=" + e.TeamName(winnerTeam) + " — 本届已经没有下一场");
                RewardPending = false;
                return;
            }
            RewardTeamName = e.TeamName(winnerTeam);
            RewardTeam = winnerTeam;
            RewardPicksLeft = Mathf.Clamp(RewardWinCount, 1, 2);
            MatchGifts.Clear();
            try
            {
                OfferRewards(winTeam);
                if (RewardChoices.Count == 0)
                {
                    RewardWinLine = RewardPoolBooks || RewardPoolSpecials || RewardPoolSupports
                        ? "当前奖池没有队员能用的奖励" : "胜方奖池已关闭";
                    CloseReward();
                    return;
                }
                RewardPending = true;
                // 自动与手选共用同一套发放和去重规则。
                while (!ManualRewards && RewardPending) ApplyReward(0);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[tour] 生成奖励失败 " + ex.Message);
                RewardWinLine = "本场未能生成奖励";
                CloseReward();
            }
        }

        private static void OfferRewards(ArenaTeam team)
        {
            var pool = new List<ArenaReward>();
            if (RewardPoolBooks)
                foreach (var book in RewardBookCandidates()) pool.Add(BookRewardOf(book, !ProgressiveBooks));
            if (RewardPoolSpecials)
                foreach (var info in RewardSpecialCandidates())
                    pool.Add(new ArenaReward { Kind = 2, Key = info.Key, Title = "词条「" + info.Name + "」",
                        Desc = string.IsNullOrEmpty(info.Desc) ? "添加词条，跳过已禁用的队员。" : info.Desc });
            if (RewardPoolSupports)
                foreach (var info in RewardSupportCandidates())
                    pool.Add(new ArenaReward { Kind = 3, Key = info.Key, Title = "助战「" + SupportShortName(info) + "」",
                        Desc = (info.Desc ?? "").Replace("\u2060", "").Trim() });

            var seen = new HashSet<string>(MatchGifts);
            pool.RemoveAll(c => !seen.Add(RewardTag(c)) || !TeamMemberHelped(team, c));
            if (RewardNoRepeat && pool.Count > 0)
            {
                if (pool.Exists(c => !RewardGiven.Contains(RewardTag(c))))
                    pool.RemoveAll(c => RewardGiven.Contains(RewardTag(c)));
                else
                    foreach (var c in pool) RewardGiven.Remove(RewardTag(c));
            }

            // 先从不同类别各取一张，单类奖池也可补足三张。
            var kinds = new List<int>();
            while (pool.Count > 0 && RewardChoices.Count < 3)
            {
                if (kinds.Count == 0)
                    foreach (var c in pool) if (!kinds.Contains(c.Kind)) kinds.Add(c.Kind);
                int kind = kinds[PlayRnd.Next(kinds.Count)];
                kinds.Remove(kind);
                var group = pool.FindAll(c => c.Kind == kind);
                var pick = group[PlayRnd.Next(group.Count)];
                pool.Remove(pick);
                RewardChoices.Add(pick);
            }
        }

        /// <summary>4.23.86：结算窗口 / 日志里用的短名字（去掉显示名前面的排版字符）。</summary>
        private static string NameOfBuildShort(FighterBuild b)
        {
            if (b == null) return "?";
            string s = !string.IsNullOrEmpty(b.DisplayName) ? b.DisplayName : ArenaData.BaseNameOf(b.CharId);
            if (string.IsNullOrEmpty(s)) s = "?";
            return s.Replace("\u2060", "").Trim();
        }

        /// <summary>4.23.86：名单最多显示 4 个，剩下的折成「等 N 人」，免得一行放不下。</summary>
        private static string JoinNames(List<string> names)
        {
            if (names == null || names.Count == 0) return "";
            int take = Mathf.Min(names.Count, 4);
            string s = string.Join("、", names.GetRange(0, take).ToArray());
            if (names.Count > take) s += " 等 " + names.Count + " 人";
            return s;
        }
        private static ArenaReward MakeBookRewardForTeam(ArenaTeam team, bool full)
        {
            var eligible = new List<ArenaReward>();
            foreach (var info in RewardBookCandidates())
            {
                var card = BookRewardOf(info, full);
                if (TeamMemberHelped(team, card)) eligible.Add(card);
            }
            return eligible.Count > 0 ? eligible[PlayRnd.Next(eligible.Count)] : null;
        }

        private static ArenaReward BookRewardOf(BookInfo info, bool full)
        {
            // 4.23.94：非满级奖励的 Value 用 -1 当哨兵表示「+1 级」。
            // 以前写成绝对 1 级，队员只要已经会这本书（哪怕才 1 级）就被判「已经练到上限」，
            // 安慰奖实际完全不生效，结算却写「都已经练到上限」。
            int lv = full ? Mathf.Max(1, info.MaxLevel) : -1;
            return new ArenaReward
            {
                Kind = 0,
                Key = info.Id,
                Value = lv,
                Title = full ? ("武学：「" + info.Name + "」练到满级") : ("武学：「" + info.Name + "」升 1 级"),
                Desc = full ? ("可受益的队员都把这本书直接练到满级（" + lv + " 级）") : "可受益的队员把这本书升 1 级"
            };
        }

        private static List<SpecialInfo> RewardSpecialCandidates()
        {
            var list = new List<SpecialInfo>();
            var all = ArenaData.Specials;
            if (all == null) return list;
            foreach (var s in all)
            {
                if (s == null || string.IsNullOrEmpty(s.Key)) continue;
                if (RewardSpecialFilter.Count > 0 && !RewardSpecialFilter.Contains(s.Key)) continue;
                list.Add(s);
            }
            return list;
        }

        /// <summary>4.23.92：助战奖池按名单筛出的候选（空集合 = 全部助战）。</summary>
        private static List<SupportInfo> RewardSupportCandidates()
        {
            var list = new List<SupportInfo>();
            var all = ArenaData.Supports;
            if (all == null) return list;
            foreach (var s in all)
            {
                if (s == null || string.IsNullOrEmpty(s.Key)) continue;
                if (RewardSupportFilter.Count > 0 && !RewardSupportFilter.Contains(s.Key)) continue;
                list.Add(s);
            }
            return list;
        }
        public static string RewardRecipients(ArenaReward card)
        {
            if (!RewardPending || Bracket == null || RewardTeam < 0 || RewardTeam >= Bracket.Teams.Count) return "";
            var names = new List<string>();
            foreach (var b in Bracket.Teams[RewardTeam].Members)
                if (RewardHelpful(b, card)) names.Add(NameOfBuildShort(b));
            return JoinNames(names);
        }

        public static void ApplyReward(int index)
        {
            if (!RewardPending || index < 0 || index >= RewardChoices.Count) return;
            if (Bracket == null || RewardTeam < 0 || RewardTeam >= Bracket.Teams.Count) { CloseReward(); return; }
            var team = Bracket.Teams[RewardTeam];
            var card = RewardChoices[index];
            RewardChoices.RemoveAt(index);
            var got = new List<string>();
            foreach (var b in team.Members)
                if (ApplyRewardTo(b, card)) got.Add(NameOfBuildShort(b));
            if (got.Count > 0)
            {
                MatchGifts.Add(RewardTag(card));
                if (RewardNoRepeat) RewardGiven.Add(RewardTag(card));
                RewardPicksLeft--;
                string sep = RewardWinLine.Length == 0 ? "" : "、";
                RewardWinLine += sep + card.Title;
                RewardWinGot += sep + got.Count + "/" + team.Members.Count + " 人 " + JoinNames(got);
                Plugin.Log.LogInfo("[tour] reward team=" + RewardTeamName + " card=" + card.Title + " members=" + got.Count);
            }
            RewardChoices.RemoveAll(c => !TeamMemberHelped(team, c));
            if (RewardPicksLeft > 0 && got.Count > 0 && RewardChoices.Count == 0) OfferRewards(team);
            if (RewardPicksLeft > 0 && RewardChoices.Count == 0 && MatchGifts.Count > 0)
                RewardWinLine += "（仅有 " + MatchGifts.Count + " 张可用）";
            if (RewardPicksLeft <= 0 || RewardChoices.Count == 0) CloseReward();
        }

        public static void CloseReward()
        {
            if (RewardPending && string.IsNullOrEmpty(RewardWinLine)) RewardWinLine = "放弃本场奖励";
            if (RewardTeam >= 0)
            {
                RewardLastNote = RewardTeamName + " · " + RewardWinLine;
                ConfigStatus = "\u2060赛后奖励 · " + RewardLastNote;
            }
            if (RewardPending && TournamentActive && TPending) TDeadline = Time.realtimeSinceStartup + 3f;
            RewardPending = false;
            RewardPicksLeft = 0;
            RewardTeam = -1;
            RewardChoices.Clear();
        }

        private static bool RewardHelpful(FighterBuild b, ArenaReward card)
        {
            if (b == null || card == null || string.IsNullOrEmpty(card.Key)) return false;
            switch (card.Kind)
            {
                case 0:
                    {
                        int haveBook = 0;
                        if (b.Books != null) b.Books.TryGetValue(card.Key, out haveBook);
                        if (card.Value < 0)
                        {
                            var bi = ArenaData.GetBook(card.Key);
                            int maxLv = bi != null && bi.MaxLevel > 0 ? bi.MaxLevel : 10;
                            return haveBook < maxLv;
                        }
                        return Mathf.Max(1, card.Value) > haveBook;
                    }
                case 1:
                    {
                        int haveEq = 0;
                        if (b.Equips != null) b.Equips.TryGetValue(card.Key, out haveEq);
                        return haveEq < 1;
                    }
                case 2:
                    return (b.DisabledSpecials == null || !b.DisabledSpecials.Contains(card.Key))
                        && MaxSpecials > 0 && (b.Specials == null || (!b.Specials.Contains(card.Key) && b.Specials.Count < MaxSpecials));
                case 3:
                    return MaxSupports > 0 && (b.Supports == null || (!b.Supports.Contains(card.Key) && b.Supports.Count < MaxSupports));
            }
            return false;
        }

        /// <summary>4.23.75：这张卡至少能让队伍里一个人真的变强。</summary>
        private static bool TeamMemberHelped(ArenaTeam team, ArenaReward card)
        {
            if (team == null || card == null) return false;
            foreach (var mb in team.Members) if (RewardHelpful(mb, card)) return true;
            return false;
        }

        /// <summary>返回 true 表示这个人物真的被加强了（已经满了 / 已经会了返回 false）。</summary>
        private static bool ApplyRewardTo(FighterBuild b, ArenaReward card)
        {
            if (!RewardHelpful(b, card)) return false;
            switch (card.Kind)
            {
                case 0:
                    if (b.Books == null) b.Books = new Dictionary<string, int>();
                    // 4.23.64：卡片等级是按队长算的，队员原本练得更高时不能被写低（只升不降）。
                    {
                        int haveBook = 0;
                        b.Books.TryGetValue(card.Key, out haveBook);
                        if (card.Value < 0)
                        {
                            // 4.23.94：安慰奖「只加 1 级」是增量语义，不是把等级设成 1。
                            var bi = ArenaData.GetBook(card.Key);
                            int maxLv = bi != null && bi.MaxLevel > 0 ? bi.MaxLevel : 10;
                            if (haveBook >= maxLv) return false;
                            b.Books[card.Key] = haveBook + 1;
                            return true;
                        }
                        int wantBook = Mathf.Max(1, card.Value);
                        if (wantBook <= haveBook) return false;
                        b.Books[card.Key] = wantBook;
                    }
                    return true;
                case 1:
                    if (b.Equips == null) b.Equips = new Dictionary<string, int>();
                    {
                        int haveEq = 0;
                        b.Equips.TryGetValue(card.Key, out haveEq);
                        int wantEq = Mathf.Max(1, card.Value);
                        if (wantEq <= haveEq) return false;
                        b.Equips[card.Key] = wantEq;
                    }
                    return true;
                case 2:
                    if (b.Specials == null) b.Specials = new List<string>();
                    if (b.Specials.Contains(card.Key) || b.Specials.Count >= MaxSpecials) return false;
                    b.Specials.Add(card.Key);
                    return true;
                case 3:
                    if (b.Supports == null) b.Supports = new List<string>();
                    if (b.Supports.Contains(card.Key) || b.Supports.Count >= MaxSupports) return false;
                    b.Supports.Add(card.Key);
                    return true;
            }
            return false;
        }

        // ────────────── 冠军墙 ──────────────

        /// <summary>冠军墙：每行 date / 赛制 / 规模 / 队伍人数 / 冠军 / 战绩。</summary>
        public static readonly List<string[]> HonorRoom = new List<string[]>();
        private static bool _honorLoaded;

        public static string HonorPath
        {
            get { return Path.Combine(Plugin.DataDir, "champions.txt"); }
        }

        public static void EnsureHonorRoom()
        {
            if (_honorLoaded) return;
            _honorLoaded = true;
            HonorRoom.Clear();
            try
            {
                if (!File.Exists(HonorPath)) return;
                foreach (var line in File.ReadAllLines(HonorPath))
                {
                    if (string.IsNullOrEmpty(line)) continue;
                    var parts = line.Split(HonorSep);
                    if (parts.Length < 6) continue;
                    HonorRoom.Add(parts);
                }
                Plugin.Log.LogInfo("[tour] honor room loaded entries=" + HonorRoom.Count);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[tour] 读冠军墙失败：" + e.Message); }
        }

        public static void AddHonorEntry(string format, int size, int squad, string team, string record)
        {
            EnsureHonorRoom();
            string sep = HonorSep[0].ToString();
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + sep + (format ?? "")
                + sep + size + sep + squad + sep + (team ?? "?") + sep + (record ?? "");
            // 4.23.94：先写盘、写成功才进内存。以前先 Add 再写文件，写失败时界面当次有记录、
            // 重启后消失（下次 EnsureHonorRoom 从文件重读，玩家会以为记录被吞）。
            try
            {
                Directory.CreateDirectory(Plugin.DataDir);
                File.AppendAllText(HonorPath, line + Environment.NewLine, new UTF8Encoding(false));
                HonorRoom.Add(line.Split(HonorSep));
                Plugin.Log.LogInfo("[tour] honor entry " + team + " " + record);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[tour] 写冠军墙失败：" + e.Message); }
        }

        /// <summary>本届打完：把冠军写进冠军墙。</summary>
        public static void WriteChampionHonor()
        {
            try
            {
                var e = Bracket;
                if (e == null || string.IsNullOrEmpty(TChampion)) return;
                if (e.Champion < 0 || e.Champion >= e.Teams.Count) return;
                // 4.23.94：冠军墙记参赛人数，别记小组赛转淘汰后被改小的 Size。
                int entrant = (e.Teams != null && e.Teams.Count > 0) ? e.Teams.Count : e.Size;
                AddHonorEntry(e.FormatLabel, entrant, e.SquadSize, e.TeamName(e.Champion), e.RecordText(e.Champion));
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[tour] 冠军墙写入失败：" + ex.Message); }
        }

        // ────────────── 决赛三局两胜 ──────────────

        /// <summary>当前这场是不是决赛（双败的总决赛、单败 / 小组淘汰赛的最后一轮）。</summary>
        public static bool IsFinalMatch(TournamentEngine e, BracketMatch m)
        {
            return e != null && e.IsFinal(m);
        }

        public static int TournamentBoTarget()
        {
            return FinalBo3 && Bracket != null && Bracket.IsFinal(Bracket.Current) ? 3 : 1;
        }

        public static bool IsSwissFinalMatch(TournamentEngine e, BracketMatch m)
        {
            return e != null && (e.IsSwiss || e.Format == TournamentFormat.RoundRobin) && e.IsFinal(m);
        }

        // 抽签排序
        public static string LotteryLabel(int index)
        {
            if (index < 0 || index >= TournamentSetup.Count) return "?";
            if (SquadMode && TournamentSetupTeams != null && index < TournamentSetupTeams.Count)
            {
                var names = new List<string>();
                var team = TournamentSetupTeams[index];
                if (team != null)
                {
                    foreach (var b in team)
                    {
                        if (b == null) continue;
                        string nm = string.IsNullOrEmpty(b.DisplayName) ? ArenaData.BaseNameOf(b.CharId) : b.DisplayName;
                        if (!string.IsNullOrEmpty(nm)) names.Add(nm);
                    }
                }
                string custom = TeamCustomName(index);
                string body = names.Count > 0 ? string.Join("/", names.ToArray()) : "空队";
                if (!string.IsNullOrEmpty(custom)) return "第 " + (index + 1) + " 队 " + custom + "（" + body + "）";
                return "第 " + (index + 1) + " 队（" + body + "）";
            }
            var build = index < TournamentSetupBuilds.Count ? TournamentSetupBuilds[index] : null;
            if (build != null && !string.IsNullOrEmpty(build.DisplayName)) return build.DisplayName;
            var c = TournamentSetup[index];
            return c != null && !string.IsNullOrEmpty(c.Name) ? c.Name : "?";
        }

        /// <summary>按当前赛制预演首轮，轮空的签位用 -1 标记。</summary>
        public static int[] LotteryOpponents()
        {
            int n = TournamentSetup.Count;
            var engine = new TournamentEngine { Format = TournamentFormat };
            var opponents = new int[n];
            for (int i = 0; i < n; i++)
            {
                engine.Teams.Add(new ArenaTeam { Seed = i });
                opponents[i] = -1;
            }
            engine.Start();
            foreach (var m in engine.Matches)
            {
                if (!m.Ready || m.Round != 0) continue;
                opponents[m.A] = m.B;
                opponents[m.B] = m.A;
            }
            return opponents;
        }

        public static string LotteryResult()
        {
            var opponents = LotteryOpponents();
            if (opponents.Length == 0) return "尚无参赛者";
            int other = opponents[0];
            return "1 号签 " + LotteryLabel(0) + (other < 0 ? " · 首轮轮空" :
                " · 首轮对 " + (other + 1) + " 号签 " + LotteryLabel(other));
        }

        public static Action CaptureLotteryOrder()
        {
            var setup = new List<CharacterInfo>(TournamentSetup);
            var builds = new List<FighterBuild>(TournamentSetupBuilds);
            var names = new List<string>(TournamentSetupTeamNames);
            var teams = TournamentSetupTeams.ConvertAll(team => team == null ? null : new List<FighterBuild>(team));
            return delegate
            {
                TournamentSetup = setup;
                TournamentSetupBuilds = builds;
                TournamentSetupTeamNames = names;
                TournamentSetupTeams = teams;
                ArenaOverlay.MarkPreviewDirty();
                ConfigStatus = "已恢复抽签前的顺序";
            };
        }

        public static void ApplyLotteryOrder(int first)
        {
            int n = TournamentSetup.Count;
            if (n <= 1) return;
            first = ((first % n) + n) % n;
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = (i + first) % n;
            ApplyLotteryPermutation(order);
        }

        public static void ShuffleLotteryOrder(int first = -1, bool shuffleMembers = false)
        {
            int n = TournamentSetup.Count;
            if (n <= 1) return;
            if (first < 0 || first >= n) first = UnityEngine.Random.Range(0, n);
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            order[0] = first;
            order[first] = 0;
            for (int i = n - 1; i > 1; i--)
            {
                int j = UnityEngine.Random.Range(1, i + 1);
                int t = order[i]; order[i] = order[j]; order[j] = t;
            }
            ApplyLotteryPermutation(order, shuffleMembers);
        }

        private static void ApplyLotteryPermutation(int[] order, bool shuffleMembers = false)
        {
            PadLotteryParallel(order.Length);
            TournamentSetup = ReorderList(TournamentSetup, order);
            TournamentSetupTeamNames = ReorderList(TournamentSetupTeamNames, order);
            TournamentSetupBuilds = ReorderList(TournamentSetupBuilds, order);
            TournamentSetupTeams = ReorderList(TournamentSetupTeams, order);
            if (SquadMode)
            {
                if (shuffleMembers) ShuffleSquadOrder();
                SyncSquadLeads();
            }
            ArenaOverlay.MarkPreviewDirty();
            ConfigStatus = LotteryResult();
            Plugin.Log.LogInfo("[tour] lottery " + ConfigStatus);
        }

        private static void PadLotteryParallel(int n)
        {
            if (TournamentSetupTeamNames == null) TournamentSetupTeamNames = new List<string>();
            while (TournamentSetupTeamNames.Count < n) TournamentSetupTeamNames.Add("");
            if (TournamentSetupTeamNames.Count > n) TournamentSetupTeamNames.RemoveRange(n, TournamentSetupTeamNames.Count - n);
            if (TournamentSetupBuilds == null) TournamentSetupBuilds = new List<FighterBuild>();
            while (TournamentSetupBuilds.Count < n) TournamentSetupBuilds.Add(null);
            if (TournamentSetupBuilds.Count > n) TournamentSetupBuilds.RemoveRange(n, TournamentSetupBuilds.Count - n);
            if (TournamentSetupTeams == null) TournamentSetupTeams = new List<List<FighterBuild>>();
            while (TournamentSetupTeams.Count < n) TournamentSetupTeams.Add(new List<FighterBuild>());
            if (TournamentSetupTeams.Count > n) TournamentSetupTeams.RemoveRange(n, TournamentSetupTeams.Count - n);
        }

        /// <summary>按 order 重建一张表（order[i] = 新的第 i 行取原来的第几行）。</summary>
        private static List<T> ReorderList<T>(List<T> list, int[] order)
        {
            var outp = new List<T>(order.Length);
            for (int i = 0; i < order.Length; i++)
            {
                int src = order[i];
                outp.Add(list != null && src >= 0 && src < list.Count ? list[src] : default(T));
            }
            return outp;
        }

        /// <summary>小队模式：让「单人位」的角色跟着队伍第一名成员走，抽签列表 / 回退逻辑才对得上。</summary>
        public static void SyncSquadLeads()
        {
            if (TournamentSetupTeams == null || TournamentSetup == null) return;
            for (int i = 0; i < TournamentSetupTeams.Count && i < TournamentSetup.Count; i++)
            {
                var team = TournamentSetupTeams[i];
                if (team == null) continue;
                CharacterInfo ch = null;
                foreach (var b in team)
                {
                    if (b == null) continue;
                    ch = ArenaData.GetCharacter(b.CharId);
                    if (ch != null) break;
                }
                if (ch != null) TournamentSetup[i] = ch;
            }
        }
    }
}
