using System;
using System.Collections.Generic;
using System.Linq;

namespace CricketArena
{
    public enum TournamentFormat
    {
        SingleElim = 0,
        DoubleElim = 1,
        Swiss = 2,
        RoundRobin = 3,
        GroupsKnockout = 4,          // 小组单循环（每组 4 人前 2 出线）→ 单败淘汰
        SwissLadder = 5
    }

    /// <summary>
    /// 一支参赛队。SquadSize = 1 时就是单个角色；大于 1 时按顺序上场。
    /// </summary>
    public class ArenaTeam
    {
        public string Name = "";
        public int Seed;
        public List<FighterBuild> Members = new List<FighterBuild>();
        public FighterBuild Lead { get { return Members.Count > 0 ? Members[0] : null; } }
    }

    /// <summary>
    /// 对阵表中的一场比赛。Bracket: 0 胜者组/单败, 1 败者组, 2 总决赛, 3 循环, 4 瑞士轮/小组, 5 擂台。
    /// （3 原为重赛 / 重置赛，4.15.7 起双败赛不再产生，保留编号只为兼容旧逻辑判断。）
    /// </summary>
    public class BracketMatch
    {
        public int Id;
        public int Bracket;
        public int Round;
        public int Slot;
        public int Stage;
        public int A = -1;
        public int B = -1;
        public int Winner = -1;
        public int Loser = -1;
        public int ScoreA, ScoreB;
        public string PlayedLabel = "", PlayedA = "", PlayedB = "";
        public int WNext = -1;
        public int WSlot;
        public int LNext = -1;
        public int LSlot;

        public bool Ready { get { return A >= 0 && B >= 0 && Winner < 0; } }

        public void Put(int slot, int team)
        {
            if (slot == 0) A = team; else B = team;
        }
    }

    /// <summary>
    /// 锦标赛流程：生成对阵、推进比赛、记录名次。纯数据，不碰 Unity 对象，
    /// 由 ArenaRuntime 负责真正开打，ArenaUI 负责画图。
    /// </summary>
    public class TournamentEngine
    {
        public TournamentFormat Format = TournamentFormat.SingleElim;
        public int Size;
        public int SquadSize = 1;
        public List<ArenaTeam> Teams = new List<ArenaTeam>();
        public List<BracketMatch> Matches = new List<BracketMatch>();

        public int WbRounds;
        public int LbRounds;
        public int SwissRoundsTotal;

        public BracketMatch Current;
        public bool Finished;
        public int Champion = -1;

        public int[] Wins;
        public int[] Losses;
        public List<List<int>> Met = new List<List<int>>();
        public List<List<BracketMatch>> SwissRounds = new List<List<BracketMatch>>();
        public int SwissRound;

        // 小组赛 + 淘汰赛：先打组内单循环（Bracket = 4），出线后转成单败树（Bracket = 0）
        public bool KoPhase;
        public int GroupCount;
        public List<List<int>> Groups = new List<List<int>>();
        /// <summary>配对/流程中的提示（由运行时写入日志）。</summary>
        public string LastWarning = "";

        private int _nextId;
        private int _scoringFinalId = -1;
        public bool IsSwiss => Format == TournamentFormat.Swiss || Format == TournamentFormat.SwissLadder;
        public readonly List<BracketMatch> Ladder = new List<BracketMatch>();
        public readonly List<int> LadderSeeds = new List<int>();
        public readonly List<BracketMatch> Played = new List<BracketMatch>();
        private List<int> _swissOrder;

        // 末轮首次排赛时锁定头名之战，榜首变化不能把第二场也变成决赛。
        private BracketMatch ScoringMatch(BracketMatch match)
        {
            if (_scoringFinalId == -1 && Format != TournamentFormat.SwissLadder && match.Round == SwissRoundsTotal - 1)
            {
                int leader = Standings()[0];
                var game = SwissRounds[match.Round].FirstOrDefault(x => x.A == leader || x.B == leader);
                _scoringFinalId = game == null ? -2 : game.Id;
            }
            return match;
        }

        public bool IsFinal(BracketMatch m)
        {
            if (m == null) return false;
            switch (Format)
            {
                case TournamentFormat.Swiss:
                case TournamentFormat.RoundRobin: return m.Id == _scoringFinalId;
                case TournamentFormat.SwissLadder: return m.Bracket == 5 && m.Round == 2;
                case TournamentFormat.DoubleElim: return m.Bracket == 2;
                default: return m.Bracket == 0 && m.WNext < 0;
            }
        }

        public int EstimatedMatches
        {
            get
            {
                if (IsSwiss) return Teams.Count / 2 * SwissRoundsTotal + (Format == TournamentFormat.SwissLadder ? 3 : 0);
                if (Format == TournamentFormat.GroupsKnockout && !KoPhase) return Matches.Count + 2 * GroupCount - 1;
                return Matches.Count;
            }
        }

        public int TeamCount { get { return Teams.Count; } }

        public static int Log2(int value)
        {
            int k = 0;
            while ((1 << k) < value) k++;
            return k;
        }

        public string TeamName(int index)
        {
            if (index < 0 || index >= Teams.Count) return "待定";
            var t = Teams[index];
            if (t == null) return "待定";
            if (!string.IsNullOrEmpty(t.Name)) return t.Name;
            return "队伍 " + (index + 1);
        }

        public void Start()
        {
            _nextId = 0;
            _scoringFinalId = -1;
            _swissOrder = null;
            Ladder.Clear();
            LadderSeeds.Clear();
            Played.Clear();
            Groups.Clear();
            KoPhase = false;
            Size = Teams.Count;
            SwissRoundsTotal = WbRounds = LbRounds = GroupCount = 0;
            LastWarning = "";
            Matches.Clear();
            SwissRounds.Clear();
            Current = null;
            Finished = false;
            Champion = -1;
            SwissRound = 0;
            Wins = new int[Teams.Count];
            Losses = new int[Teams.Count];
            Met = new List<List<int>>();
            for (int i = 0; i < Teams.Count; i++) Met.Add(new List<int>());

            if (Size < 4 || (Format != TournamentFormat.GroupsKnockout && Format != TournamentFormat.RoundRobin
                && (Size & (Size - 1)) != 0))
            {
                LastWarning = "参赛人数不足或赛制不支持该规模";
                Finished = true;
                return;
            }
            int k = Log2(Size);
            if (Format == TournamentFormat.RoundRobin)
            {
                LbRounds = 0;
                BuildRoundRobin();
                WbRounds = SwissRoundsTotal;
            }
            else if (Format == TournamentFormat.GroupsKnockout)
            {
                LbRounds = 0;
                BuildGroupsKnockout();
                WbRounds = 0;
            }
            else if (IsSwiss)
            {
                SwissRoundsTotal = k;
                WbRounds = k;
                LbRounds = 0;
                BuildSwissRound();
            }
            else
            {
                BuildElim(k);
            }
            Current = Next();
            if (Current == null && Teams.Count > 0)
            {
                Finished = true;
                Champion = 0;
            }
        }

        private BracketMatch Add(int bracket, int round, int slot, int stage)
        {
            var m = new BracketMatch
            {
                Id = _nextId++,
                Bracket = bracket,
                Round = round,
                Slot = slot,
                Stage = stage
            };
            Matches.Add(m);
            return m;
        }

        // ------------------------------------------------------------------
        //  单败 / 双败对阵生成
        // ------------------------------------------------------------------
        private List<List<BracketMatch>> _wb;
        private List<List<BracketMatch>> _lb;

        private void BuildElim(int k)
        {
            WbRounds = k;
            _wb = new List<List<BracketMatch>>();
            for (int r = 0; r < k; r++)
            {
                int count = Size >> (r + 1);
                var list = new List<BracketMatch>();
                for (int s = 0; s < count; s++)
                    list.Add(Add(0, r, s, r * 2));
                _wb.Add(list);
            }
            // 首轮直接放队伍，其余轮由上一轮胜者填充
            var first = _wb[0];
            for (int s = 0; s < first.Count; s++)
            {
                first[s].A = s * 2;
                first[s].B = s * 2 + 1;
            }
            for (int r = 1; r < k; r++)
            {
                var prev = _wb[r - 1];
                var cur = _wb[r];
                for (int s = 0; s < cur.Count; s++)
                {
                    var a = prev[s * 2];
                    var b = prev[s * 2 + 1];
                    a.WNext = cur[s].Id; a.WSlot = 0;
                    b.WNext = cur[s].Id; b.WSlot = 1;
                }
            }

            if (Format == TournamentFormat.SingleElim) return;

            // ---- 败者组 ----
            LbRounds = 2 * k - 2;
            _lb = new List<List<BracketMatch>>();
            for (int L = 0; L < LbRounds; L++)
            {
                int count = L == 0 ? Size / 4 : Size >> (L / 2 + 2);
                int stage = L == 0 ? 1 : L + 2;
                var list = new List<BracketMatch>();
                for (int s = 0; s < count; s++)
                    list.Add(Add(1, L, s, stage));
                _lb.Add(list);
            }
            for (int L = 0; L < LbRounds; L++)
            {
                var cur = _lb[L];
                if (L == 0)
                {
                    var wb0 = _wb[0];
                    for (int s = 0; s < cur.Count; s++)
                    {
                        wb0[s * 2].LNext = cur[s].Id; wb0[s * 2].LSlot = 0;
                        wb0[s * 2 + 1].LNext = cur[s].Id; wb0[s * 2 + 1].LSlot = 1;
                    }
                }
                else if (L % 2 == 1)
                {
                    int wbRound = (L - 1) / 2 + 1;
                    var prevLb = _lb[L - 1];
                    var wbRoundMatches = _wb[wbRound];
                    for (int s = 0; s < cur.Count && s < prevLb.Count && s < wbRoundMatches.Count; s++)
                    {
                        prevLb[s].WNext = cur[s].Id; prevLb[s].WSlot = 0;
                        // 交叉落入败者组，避免同分区队伍立即重赛。
                        var dropped = wbRoundMatches[wbRoundMatches.Count - 1 - s];
                        dropped.LNext = cur[s].Id; dropped.LSlot = 1;
                    }
                }
                else
                {
                    var prevLb = _lb[L - 1];
                    for (int s = 0; s < cur.Count; s++)
                    {
                        if (s * 2 + 1 >= prevLb.Count) break;
                        prevLb[s * 2].WNext = cur[s].Id; prevLb[s * 2].WSlot = 0;
                        prevLb[s * 2 + 1].WNext = cur[s].Id; prevLb[s * 2 + 1].WSlot = 1;
                    }
                }
            }

            // ---- 总决赛（没有重置赛：总决赛谁赢谁是冠军）----
            var gf = Add(2, 0, 0, 100);
            var wbFinal = _wb[k - 1][0];
            var lbFinal = _lb[LbRounds - 1][0];
            wbFinal.WNext = gf.Id; wbFinal.WSlot = 0;
            lbFinal.WNext = gf.Id; lbFinal.WSlot = 1;
        }

        // ------------------------------------------------------------------
        //  小组赛 + 淘汰赛
        // ------------------------------------------------------------------
        /// <summary>按蛇形分配把队伍分进 2~4 个小组，组内单循环，前 2 名出线进单败淘汰。</summary>
        private void BuildGroupsKnockout()
        {
            int n = Teams.Count;
            KoPhase = false;
            Groups.Clear();
            SwissRounds.Clear();
            GroupCount = MathfClamp(n / 4, 1, 4);
            for (int g = 0; g < GroupCount; g++) Groups.Add(new List<int>());
            for (int i = 0; i < n; i++)
            {
                int row = i / GroupCount;
                int col = i % GroupCount;
                int g = row % 2 == 0 ? col : GroupCount - 1 - col;
                Groups[g].Add(i);
            }

            int rounds = 0;
            for (int g = 0; g < GroupCount; g++)
            {
                var ids = new List<int>(Groups[g]);
                if (ids.Count <= 1) continue;
                if (ids.Count % 2 == 1) ids.Add(-1);
                int m = ids.Count, half = m / 2, rr = m - 1;
                if (rr > rounds) rounds = rr;
                for (int r = 0; r < rr; r++)
                {
                    while (SwissRounds.Count <= r) SwissRounds.Add(new List<BracketMatch>());
                    for (int i = 0; i < half; i++)
                    {
                        int a = ids[i], b = ids[m - 1 - i];
                        if (a < 0 || b < 0) continue;
                        var match = Add(4, r, SwissRounds[r].Count, r);
                        match.A = a;
                        match.B = b;
                        SwissRounds[r].Add(match);
                    }
                    int last = ids[m - 1];
                    ids.RemoveAt(m - 1);
                    ids.Insert(1, last);
                }
            }
            SwissRoundsTotal = MathfClamp(rounds, 1, 99);
        }

        /// <summary>小组赛打完：每组积分前 2 进单败树。</summary>
        // 循环赛同胜场时比较同分队之间的胜场，仍平再用原签位。淘汰赛不改变小组名次。
        private List<int> LeagueOrder(IEnumerable<int> teams)
        {
            var points = new int[Teams.Count];
            var direct = new int[Teams.Count];
            foreach (var m in Played)
                if (m.Bracket == 3 || m.Bracket == 4) points[m.Winner]++;
            foreach (var m in Played)
                if ((m.Bracket == 3 || m.Bracket == 4) && points[m.Winner] == points[m.Loser])
                    direct[m.Winner]++;
            return teams.OrderByDescending(x => points[x]).ThenByDescending(x => direct[x])
                .ThenBy(x => Teams[x].Seed).ThenBy(x => x).ToList();
        }

        public List<int> GroupOrder(int group) => LeagueOrder(Groups[group]);

        private void BuildKoPhase()
        {
            KoPhase = true;
            var ranks = Enumerable.Range(0, GroupCount).Select(GroupOrder).ToList();
            WbRounds = Log2(2 * GroupCount);
            var opening = new List<BracketMatch>();
            void Pair(int a, int b)
            {
                var match = Add(0, 0, opening.Count, 100);
                match.A = a;
                match.B = b;
                opening.Add(match);
            }
            if (GroupCount == 1) Pair(ranks[0][0], ranks[0][1]);
            else if (GroupCount == 3)
            {
                // 兼容 12 队：六队全部出线，成绩最好的两名组首轮空。
                ranks = ranks.OrderByDescending(r => Wins[r[0]]).ThenBy(r => Teams[r[0]].Seed).ToList();
                Pair(ranks[1][1], ranks[2][1]);
                Pair(ranks[2][0], ranks[0][1]);
            }
            else
            {
                // 16 队上下半区分别为 A1-B2、C1-D2 和 B1-A2、D1-C2。
                for (int parity = 0; parity < 2; parity++)
                    for (int g = parity; g < GroupCount; g += 2)
                        Pair(ranks[g][0], ranks[g ^ 1][1]);
            }
            var previous = opening;
            for (int r = 1; r < WbRounds; r++)
            {
                var next = new List<BracketMatch>();
                bool byes = GroupCount == 3 && r == 1;
                for (int i = 0; i < previous.Count; i++)
                {
                    if (byes || i % 2 == 0) next.Add(Add(0, r, next.Count, 100 + r));
                    var target = next[next.Count - 1];
                    if (byes) target.A = ranks[i][0];
                    previous[i].WNext = target.Id;
                    previous[i].WSlot = byes ? 1 : i % 2;
                }
                previous = next;
            }
            LastWarning = "小组赛结束，出线 " + (2 * GroupCount) + " 队进入淘汰赛";
        }

        private void BuildLadder()
        {
            _swissOrder = Standings();
            LadderSeeds.AddRange(_swissOrder.Take(4));
            for (int r = 0; r < 3; r++)
            {
                var match = Add(5, r, 0, 100 + r);
                match.A = LadderSeeds[2 - r];
                if (r == 0) match.B = LadderSeeds[3];
                else
                {
                    Ladder[r - 1].WNext = match.Id;
                    Ladder[r - 1].WSlot = 1;
                }
                Ladder.Add(match);
            }
        }

        private void BuildRoundRobin()
        {
            int n = Teams.Count;
            SwissRoundsTotal = 0;
            SwissRounds.Clear();
            if (n <= 1) return;
            var ids = Enumerable.Range(0, n).ToList();
            if (n % 2 == 1) ids.Add(-1);           // 奇数人数补一个轮空
            int m = ids.Count;
            int half = m / 2;
            int rounds = m - 1;
            for (int r = 0; r < rounds; r++)
            {
                var list = new List<BracketMatch>();
                int slot = 0;
                for (int i = 0; i < half; i++)
                {
                    int a = ids[i];
                    int b = ids[m - 1 - i];
                    if (a < 0 || b < 0) continue;  // 轮空
                    var match = Add(3, r, slot, r);
                    match.A = a;
                    match.B = b;
                    list.Add(match);
                    slot++;
                }
                if (list.Count > 0) SwissRounds.Add(list);
                // circle 轮转：最后一个挪到第二位
                int last = ids[m - 1];
                ids.RemoveAt(m - 1);
                ids.Insert(1, last);
            }
            SwissRoundsTotal = MathfClamp(SwissRounds.Count, 1, 99);
        }

        // ------------------------------------------------------------------
        //  瑞士轮
        // ------------------------------------------------------------------
        private void BuildSwissRound()
        {
            int n = Teams.Count;
            var order = Standings();
            var used = new bool[n];
            var pairs = new List<int[]>();
            int budget = 200000;
            if (!PairRec(order, used, pairs, ref budget))
            {
                // 极端情况下无法完全避开重复对手：退化为按名次顺序配对
                pairs.Clear();
                Array.Clear(used, 0, used.Length);
                for (int i = 0; i < order.Count; i++)
                {
                    int a = order[i];
                    if (used[a]) continue;
                    for (int j = i + 1; j < order.Count; j++)
                    {
                        int b = order[j];
                        if (used[b]) continue;
                        used[a] = true;
                        used[b] = true;
                        pairs.Add(new[] { a, b });
                        break;
                    }
                }
                LastWarning = "瑞士轮第 " + (SwissRound + 1) + " 轮出现不可避免的重复对手";
            }

            var list = new List<BracketMatch>();
            int slot = 0;
            foreach (var p in pairs)
            {
                var m = Add(4, SwissRound, slot, slot);
                m.A = p[0];
                m.B = p[1];
                list.Add(m);
                slot++;
            }
            SwissRounds.Add(list);
            SwissRound++;
        }

        /// <summary>按名次顺序回搜配对，尽量不重复交手。</summary>
        private bool PairRec(List<int> order, bool[] used, List<int[]> pairs, ref int budget)
        {
            if (--budget <= 0) return false;
            int a = -1;
            foreach (var t in order)
                if (!used[t]) { a = t; break; }
            if (a < 0) return true;
            used[a] = true;
            foreach (var b in order)
            {
                if (b == a || used[b]) continue;
                if (Met[a].Contains(b)) continue;
                used[b] = true;
                pairs.Add(new[] { a, b });
                if (PairRec(order, used, pairs, ref budget)) return true;
                pairs.RemoveAt(pairs.Count - 1);
                used[b] = false;
            }
            used[a] = false;
            return false;
        }

        public int Buchholz(int team)
        {
            int sum = 0;
            if (team < 0 || team >= Met.Count) return 0;
            foreach (var opp in Met[team])
                if (opp >= 0 && opp < Wins.Length) sum += Wins[opp];
            return sum;
        }

        /// <summary>按 胜场 → 布霍尔茨 → 种子 排序的名次。</summary>
        public List<int> Standings()
        {
            var list = Enumerable.Range(0, Teams.Count).ToList();
            if (Wins == null) return list;
            if (_swissOrder != null) return new List<int>(_swissOrder);
            if (Format == TournamentFormat.RoundRobin) return LeagueOrder(list);
            if (Format == TournamentFormat.GroupsKnockout)
                return Enumerable.Range(0, GroupCount).SelectMany(GroupOrder).ToList();
            list.Sort((a, b) =>
            {
                int c = Wins[b].CompareTo(Wins[a]);
                if (c != 0) return c;
                c = Buchholz(b).CompareTo(Buchholz(a));
                if (c != 0) return c;
                return Teams[a].Seed.CompareTo(Teams[b].Seed);
            });
            return list;
        }

        // ------------------------------------------------------------------
        //  推进
        // ------------------------------------------------------------------
        public BracketMatch Next()
        {
            if (Format == TournamentFormat.GroupsKnockout)
            {
                foreach (var round in SwissRounds)
                {
                    var pendingGroup = round
                        .Where(m => m.Winner < 0 && m.A >= 0 && m.B >= 0)
                        .OrderBy(m => m.Slot)
                        .FirstOrDefault();
                    if (pendingGroup != null) return pendingGroup;
                }
                if (!KoPhase) BuildKoPhase();
                return Matches
                    .Where(m => m.Winner < 0 && m.A >= 0 && m.B >= 0 && m.Bracket == 0)
                    .OrderBy(m => m.Stage)
                    .ThenBy(m => m.Round)
                    .ThenBy(m => m.Slot)
                    .FirstOrDefault();
            }
            if (IsSwiss || Format == TournamentFormat.RoundRobin)
            {
                foreach (var round in SwissRounds)
                {
                    var pending = round
                        .Where(m => m.Winner < 0 && m.A >= 0 && m.B >= 0)
                        .OrderBy(m => m.Slot)
                        .FirstOrDefault();
                    if (pending != null) return ScoringMatch(pending);
                }
                return Ladder.FirstOrDefault(m => m.Ready);
            }
            return Matches
                .Where(m => m.Winner < 0 && m.A >= 0 && m.B >= 0)
                .OrderBy(m => m.Stage)
                .ThenBy(m => m.Bracket)
                .ThenBy(m => m.Round)
                .ThenBy(m => m.Slot)
                .FirstOrDefault();
        }

        /// <summary>4.23.95：这支队伍还有没有没打的比赛（被淘汰 / 赛事已经结束 → false）。
        /// 赛后奖励只发给「还要上场」的人 —— 发给出局的队伍没有下一场能用。</summary>
        public bool HasPendingMatch(int team)
        {
            if (team < 0 || team >= Teams.Count || Matches == null || Finished) return false;
            if (IsSwiss && SwissRound < SwissRoundsTotal) return true;
            if (Format == TournamentFormat.SwissLadder && Ladder.Count == 0) return true;
            if (Format == TournamentFormat.GroupsKnockout && !KoPhase) return true;
            for (int i = 0; i < Matches.Count; i++)
            {
                var m = Matches[i];
                if (m != null && m.Winner < 0 && (m.A == team || m.B == team)) return true;
            }
            return false;
        }

        public void Report(int winnerTeam, int scoreA = 0, int scoreB = 0)
        {
            var m = Current;
            if (m == null || m.Winner >= 0) return;
            if (winnerTeam != m.A && winnerTeam != m.B) return;
            int loser = winnerTeam == m.A ? m.B : m.A;
            m.PlayedLabel = RoundLabel;
            m.PlayedA = TeamName(m.A);
            m.PlayedB = TeamName(m.B);
            bool validSeries = IsFinal(m) && Math.Max(scoreA, scoreB) == 2 && Math.Min(scoreA, scoreB) >= 0
                && Math.Min(scoreA, scoreB) < 2 && (scoreA > scoreB) == (m.A == winnerTeam);
            m.ScoreA = validSeries ? scoreA : (m.A == winnerTeam ? 1 : 0);
            m.ScoreB = validSeries ? scoreB : (m.B == winnerTeam ? 1 : 0);
            m.Winner = winnerTeam;
            m.Loser = loser;
            Played.Add(m);

            // 4.23.64：胜负对任何赛制都要记。原来只有瑞士轮 / 循环赛 / 小组赛的小组轮记，
            // 单败、双败和小组赛的淘汰段全记成 0 胜 0 负，冠军墙上一直是「0 胜 0 负」。
            if (winnerTeam >= 0 && winnerTeam < Wins.Length) Wins[winnerTeam]++;
            if (loser >= 0 && loser < Losses.Length) Losses[loser]++;
            bool groupMatch = Format == TournamentFormat.GroupsKnockout && m.Bracket == 4;
            if ((IsSwiss && m.Bracket == 4) || Format == TournamentFormat.RoundRobin || groupMatch)
            {
                if (winnerTeam >= 0 && winnerTeam < Met.Count) Met[winnerTeam].Add(loser);
                if (loser >= 0 && loser < Met.Count) Met[loser].Add(winnerTeam);

                Current = Next();
                if (Current == null && IsSwiss && SwissRound < SwissRoundsTotal)
                {
                    BuildSwissRound();
                    Current = Next();
                }
                if (Current == null && Format == TournamentFormat.SwissLadder && Ladder.Count == 0)
                {
                    BuildLadder();
                    Current = Next();
                }
                if (Current == null)
                {
                    Finished = true;
                    var order = Standings();
                    Champion = order.Count > 0 ? order[0] : -1;
                }
                return;
            }

            if (m.WNext >= 0) Matches[m.WNext].Put(m.WSlot, winnerTeam);
            if (m.LNext >= 0) Matches[m.LNext].Put(m.LSlot, loser);

            Current = Next();
            if (Current == null)
            {
                Finished = true;
                // 总决赛/决赛的胜者就是冠军（双败赛不再有重置赛补赛）
                Champion = m.Winner;
            }
        }

        // ------------------------------------------------------------------
        //  展示文字
        // ------------------------------------------------------------------
        public string FormatLabel
        {
            get
            {
                switch (Format)
                {
                    case TournamentFormat.DoubleElim: return "双败淘汰";
                    case TournamentFormat.Swiss: return "瑞士轮";
                    case TournamentFormat.SwissLadder: return "瑞士轮擂台";
                    case TournamentFormat.RoundRobin: return "循环赛";
                    case TournamentFormat.GroupsKnockout: return "小组赛+淘汰";
                    default: return "单败淘汰";
                }
            }
        }

        public string SizeLabel(int teams)
        {
            if (teams >= 16) return "十六强";
            if (teams >= 8) return "八强";
            if (teams >= 4) return "四强";
            if (teams >= 2) return "决赛";
            return "冠军";
        }

        public string RoundLabel
        {
            get
            {
                if (Current == null)
                    return Finished ? "已结束" : "准备中";
                switch (Format)
                {
                    case TournamentFormat.SwissLadder:
                        if (Current.Bracket == 5)
                            return Current.Round == 0 ? "擂台首战 · 三四名交锋" : (Current.Round == 1 ? "擂台次战 · 挑战第二名" : "擂台决赛 · 挑战榜首");
                        goto case TournamentFormat.Swiss;
                    case TournamentFormat.Swiss:
                        return "第 " + MathfClamp(SwissRound, 1, SwissRoundsTotal) + " / " + SwissRoundsTotal + " 轮";
                    case TournamentFormat.RoundRobin:
                        // 4.23.94：循环赛的轮次一次性排好，SwissRound 恒为 0，以前每场都显示「第 1 / N 轮」。
                        return "第 " + MathfClamp(Current.Round + 1, 1, SwissRoundsTotal) + " / " + SwissRoundsTotal + " 轮";
                    case TournamentFormat.GroupsKnockout:
                        if (Current.Bracket == 4)
                        {
                            int gr = SwissRoundsTotal > 0 ? SwissRoundsTotal : 1;
                            return "小组赛 第 " + MathfClamp(Current.Round + 1, 1, gr) + " / " + gr + " 轮";
                        }
                        {
                            int remain = (1 << WbRounds) >> Current.Round;
                            return remain <= 2 ? "淘汰赛决赛" : "淘汰赛" + SizeLabel(remain);
                        }
                    case TournamentFormat.DoubleElim:
                        if (Current.Bracket == 2) return "总决赛";
                        if (Current.Bracket == 1) return "败者组 第 " + (Current.Round + 1) + " 轮";
                        {
                            int remain = Size >> Current.Round;
                            string wbLab = SizeLabel(remain);
                            return remain <= 2 ? "胜者组决赛" : "胜者组 " + wbLab + "赛";
                        }
                    default:
                        {
                            int remain = Size >> Current.Round;
                            string lab = SizeLabel(remain);
                            return remain <= 2 ? "决赛" : lab + "赛";
                        }
                }
            }
        }

        private static int MathfClamp(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public string ChampionLabel
        {
            get
            {
                if (Format == TournamentFormat.SwissLadder) return "擂台冠军";
                if (Format == TournamentFormat.Swiss) return "瑞士轮冠军";
                if (Format == TournamentFormat.RoundRobin) return "循环赛冠军";
                if (Format == TournamentFormat.DoubleElim) return "双败赛冠军";
                // 4.23.94：小组赛转淘汰后 Size 被改成出线人数（16 人赛事变 8），
                // 冠军标题 / 冠军墙就记成了「八强冠军」。展示口径按参赛队伍数算。
                int entrant = (Teams != null && Teams.Count > 0) ? Teams.Count : Size;
                if (entrant >= 16) return "十六强冠军";
                if (entrant >= 8) return "八强冠军";
                if (entrant >= 4) return "四强冠军";
                return "冠军";
            }
        }

        public string SquadLabel
        {
            get { return SquadSize > 1 ? SquadSize + " 人" : "单挑"; }
        }

        /// <summary>某支队伍在本届赛事中的战绩文字，如「3胜1负」。</summary>
        public string RecordText(int team)
        {
            if (Wins == null || team < 0 || team >= Wins.Length) return "";
            int w = Wins[team];
            int l = Losses != null && team < Losses.Length ? Losses[team] : 0;
            return w + " 胜 " + l + " 负";
        }
    }
}
