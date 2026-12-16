using System;
using System.Collections.Generic;
using System.Linq;
using CricketArena;

// 桩：Test 只验证 Tournament.cs 的赛程逻辑，不碰 Unity 侧实现。
namespace CricketArena
{
    public class FighterBuild
    {
        public string CharId = "";
        public string DisplayName;
        public List<string> Specials = new(), Supports = new();
        public Dictionary<string,int> Books = new(), Equips = new();
        public List<string> DisabledSpecials = new();
        public FighterBuild Clone() => new FighterBuild { CharId = CharId, DisplayName = DisplayName,
            Books = new(Books), Equips = new(Equips), DisabledSpecials = new(DisabledSpecials), Specials = new(Specials), Supports = new(Supports) };
    }
}

static class Program
{
    static int failures;

    static void Check(bool cond, string msg)
    {
        if (cond) return;
        failures++;
        Console.WriteLine("  FAIL: " + msg);
    }

    static List<ArenaTeam> MakeTeams(int size)
    {
        var list = new List<ArenaTeam>();
        for (int i = 0; i < size; i++)
        {
            var t = new ArenaTeam { Seed = i, Name = "T" + i };
            t.Members.Add(new FighterBuild { CharId = "c" + i });
            list.Add(t);
        }
        return list;
    }

    static TournamentEngine Run(int size, TournamentFormat format, int seed, out int matches, out int[] losses)
    {
        var rnd = new Random(seed);
        var e = new TournamentEngine
        {
            Format = format,
            Size = size,
            SquadSize = 1,
            Teams = MakeTeams(size)
        };
        e.Start();
        losses = new int[size];
        matches = 0;
        int guard = 0;
        while (!e.Finished && e.Current != null && guard++ < 5000)
        {
            var m = e.Current;
            if (m.A < 0 || m.B < 0) { Check(false, "current match not ready"); break; }
            if (m.A == m.B) { Check(false, "self match"); break; }
            int w = rnd.Next(2) == 0 ? m.A : m.B;
            int l = w == m.A ? m.B : m.A;
            losses[l]++;
            e.Report(w);
            matches++;
        }
        Check(guard < 5000, "match loop guard tripped");
        return e;
    }

    static void Single(int size)
    {
        int log2 = TournamentEngine.Log2(size);
        for (int seed = 0; seed < 200; seed++)
        {
            int matches;
            int[] losses;
            var e = Run(size, TournamentFormat.SingleElim, seed, out matches, out losses);
            Check(e.Finished, "single finished (seed " + seed + ")");
            Check(matches == size - 1, "single match count " + matches + " != " + (size - 1));
            Check(e.Champion >= 0, "single champion");
            Check(losses[e.Champion] == 0, "single champion has loss");
            Check(losses.Where((x, i) => i != e.Champion).All(x => x == 1), "single others 1 loss");
            Check(e.Matches.Count == size - 1, "single bracket size " + e.Matches.Count);
            Check(e.Matches.All(m => m.Winner >= 0), "single all done");
            if (seed == 0)
            {
                var rounds = e.Matches.GroupBy(m => m.Round).OrderBy(g => g.Key).Select(g => g.Count()).ToList();
                Check(rounds.SequenceEqual(Enumerable.Range(0, log2).Select(r => size >> (r + 1))), "single round shape");
            }
        }
    }

    static void Double(int size)
    {
        int log2 = TournamentEngine.Log2(size);
        for (int seed = 0; seed < 200; seed++)
        {
            int matches;
            int[] losses;
            var e = Run(size, TournamentFormat.DoubleElim, seed, out matches, out losses);
            Check(e.Finished, "double finished (seed " + seed + ")");
            Check(e.Champion >= 0, "double champion (seed " + seed + ")");
            if (e.Champion < 0) return;
            Check(losses[e.Champion] <= 1, "double champion losses " + losses[e.Champion]);
            // 4.15.7 起双败赛不再打重置赛：除冠军外至少 1 负、最多 2 负（败者组冠军夺冠时亚军只有 1 负）
            Check(losses.Where((x, i) => i != e.Champion).All(x => x >= 1 && x <= 2),
                "double others 1~2 losses: " + string.Join(",", losses));
            int bracketMatches = e.Matches.Count(m => m.Bracket <= 2);
            Check(bracketMatches == 2 * size - 2, "double bracket size " + bracketMatches + " != " + (2 * size - 2));
            Check(e.Matches.All(m => m.Bracket != 3), "double has no reset match");
            Check(matches == bracketMatches, "double played " + matches);
            Check(e.Matches.Where(m => m.Bracket <= 2).All(m => m.Winner >= 0), "double bracket all done");
            var gf = e.Matches.FirstOrDefault(m => m.Bracket == 2);
            Check(gf != null && gf.Winner == e.Champion, "champion is the grand final winner");
            if (seed == 0)
            {
                var lb = e.Matches.Where(m => m.Bracket == 1).GroupBy(m => m.Round).OrderBy(g => g.Key).Select(g => g.Count()).ToList();
                var expect = new List<int>();
                for (int L = 0; L < 2 * log2 - 2; L++) expect.Add(L == 0 ? size / 4 : size >> (L / 2 + 2));
                Check(lb.SequenceEqual(expect), "double LB shape " + string.Join(",", lb) + " vs " + string.Join(",", expect));
            }
        }
    }

    static void Swiss(int size)
    {
        int rounds = TournamentEngine.Log2(size);
        for (int seed = 0; seed < 200; seed++)
        {
            int matches;
            int[] losses;
            var e = Run(size, TournamentFormat.Swiss, seed, out matches, out losses);
            Check(e.Finished, "swiss finished");
            Check(matches == size * rounds / 2, "swiss matches " + matches + " != " + (size * rounds / 2));
            Check(e.Champion >= 0, "swiss champion");
            Check(e.SwissRounds.Count == rounds, "swiss rounds " + e.SwissRounds.Count);
            foreach (var r in e.SwissRounds)
            {
                Check(r.Count == size / 2, "swiss round size " + r.Count);
                var seen = new HashSet<int>();
                foreach (var m in r)
                {
                    Check(seen.Add(m.A), "swiss dup A");
                    Check(seen.Add(m.B), "swiss dup B");
                }
            }
            for (int t = 0; t < size; t++)
            {
                Check(e.Met[t].Count == rounds, "swiss games per team");
                Check(e.Met[t].Distinct().Count() == e.Met[t].Count, "swiss rematch at seed " + seed);
            }
            var order = e.Standings();
            Check(order.Count == size, "standing count");
            Check(order[0] == e.Champion, "champion is top of standings");
            // standings must be sorted by wins desc then buchholz desc
            for (int i = 1; i < order.Count; i++)
            {
                int a = order[i - 1], b = order[i];
                bool ok = e.Wins[a] > e.Wins[b] || (e.Wins[a] == e.Wins[b] && e.Buchholz(a) >= e.Buchholz(b));
                Check(ok, "standings order");
            }
        }
    }

    static void RoundRobin(int size)
    {
        int expect = size * (size - 1) / 2;
        for (int seed = 0; seed < 50; seed++)
        {
            int matches;
            int[] losses;
            var e = Run(size, TournamentFormat.RoundRobin, seed, out matches, out losses);
            Check(e.Finished, "rr finished");
            Check(matches == expect, "rr matches " + matches + " != " + expect);
            Check(e.Matches.Count == expect, "rr schedule size " + e.Matches.Count);
            Check(e.Matches.All(m => m.Winner >= 0), "rr all done");
            Check(e.Champion >= 0, "rr champion");
            for (int t = 0; t < size; t++)
            {
                Check(e.Met[t].Count == size - 1, "rr games per team " + e.Met[t].Count);
                Check(e.Met[t].Distinct().Count() == e.Met[t].Count, "rr each pair once");
            }
            var order = e.Standings();
            Check(order[0] == e.Champion, "rr champion is top of standings");
            Check(e.Wins.Sum() == expect, "rr total wins");
        }
    }

    static void GroupsKnockout(int size)
    {
        for (int seed = 0; seed < 100; seed++)
        {
            int matches;
            int[] losses;
            var e = Run(size, TournamentFormat.GroupsKnockout, seed, out matches, out losses);
            Check(e.Finished, "gk finished (seed " + seed + ")");
            Check(e.Champion >= 0, "gk champion (seed " + seed + ")");
            Check(e.KoPhase, "gk reached knockout phase");
            Check(e.GroupCount == size / 4 && e.Groups.All(g => g.Count == 4), "groups of four");
            Check(e.Size == size, "keep registration size");
            Check(e.Matches.All(m => m.Winner >= 0), "gk all done");
            // 小组赛：每组 n 人单循环 = n(n-1)/2 场；淘汰赛：出线人数 - 1
            int expectGroup = e.Groups.Sum(g => g.Count * (g.Count - 1) / 2);
            int groupMatches = e.Matches.Count(m => m.Bracket == 4);
            Check(groupMatches == expectGroup, "gk group matches " + groupMatches + " != " + expectGroup);
            int koSize = e.GroupCount * 2;
            int koMatches = e.Matches.Count(m => m.Bracket == 0);
            Check(koMatches == koSize - 1, "gk ko matches " + koMatches + " != " + (koSize - 1));
            Check(e.Matches.Count == groupMatches + koMatches, "gk total matches");
            // 出线者必须是各组前二
            foreach (var g in e.Groups)
            {
                // 只能用小组赛战绩排：e.Wins / e.Losses 到淘汰赛打完已经累加了淘汰赛场次。
                var gw = new Dictionary<int, int>();
                var gl = new Dictionary<int, int>();
                foreach (var t in g) { gw[t] = 0; gl[t] = 0; }
                foreach (var m in e.Matches)
                {
                    if (m.Bracket != 4 || m.Winner < 0) continue;
                    int loser = m.Winner == m.A ? m.B : m.A;
                    if (gw.ContainsKey(m.Winner)) gw[m.Winner] = gw[m.Winner] + 1;
                    if (gl.ContainsKey(loser)) gl[loser] = gl[loser] + 1;
                }
                var order = g.OrderByDescending(t => gw[t]).ThenByDescending(t =>
                e.Matches.Count(m => m.Bracket == 4 && m.Winner == t && gw[m.Loser] == gw[t])).ThenBy(t => t).ToList();
            Check(order.SequenceEqual(e.GroupOrder(e.Groups.IndexOf(g))), "group standings stable");
            if (size > 4)
            {
                var first = e.Matches.Single(m => m.Bracket == 0 && m.Round == 0 && m.A == order[0]);
                var second = e.Matches.Single(m => m.Bracket == 0 && m.Round == 0 && m.B == order[1]);
                int half = e.GroupCount / 2;
                Check(first.Slot / half != second.Slot / half, "group teams on opposite halves");
            }
                Check(order.Take(2).All(t => e.Matches.Any(m => m.Bracket == 0 && (m.A == t || m.B == t))),
                    "gk qualifiers from group " + string.Join(",", g) + " order=" + string.Join(",", order));
            }
            Check(e.Matches.Count(m => m.Bracket == 0 && m.Round == 0) == koSize / 2, "gk first ko round");
        }
    }

    static void SquadShape()
    {
        // 小队模式只影响运行时，这里确认引擎字段与展示文本
        var e = new TournamentEngine { Format = TournamentFormat.SingleElim, Size = 4, SquadSize = 3, Teams = MakeTeams(4) };
        e.Start();
        Check(e.SquadLabel == "3 人", "squad label");
        Check(e.Current != null, "squad current");
        Check(e.TeamName(0) == "T0", "team name");
        Check(e.TeamName(99) == "待定", "team name bounds");
    }

    /// <summary>4.23.95：赛后奖励只看「还有没有下一场」—— 出局的队伍必须立刻没有待打的比赛。</summary>
    static void PendingMatch(int size)
    {
        foreach (var fmt in new[] { TournamentFormat.SingleElim, TournamentFormat.DoubleElim })
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var rnd = new Random(seed * 31 + (int)fmt);
                var e = new TournamentEngine { Format = fmt, Size = size, SquadSize = 1, Teams = MakeTeams(size) };
                e.Start();
                int[] losses = new int[size];
                int guard = 0;
                while (!e.Finished && e.Current != null && guard++ < 5000)
                {
                    var m = e.Current;
                    int w = rnd.Next(2) == 0 ? m.A : m.B;
                    int l = w == m.A ? m.B : m.A;
                    e.Report(w);
                    losses[l]++;
                    string tag = "pending " + fmt + " size " + size + " seed " + seed;
                    if (e.Finished)
                    {
                        Check(!e.HasPendingMatch(w), tag + ": champion still scheduled");
                        Check(!e.HasPendingMatch(l), tag + ": final loser still scheduled");
                        break;
                    }
                    if (fmt == TournamentFormat.SingleElim)
                    {
                        Check(!e.HasPendingMatch(l), tag + ": loser " + l + " still scheduled");
                        Check(e.HasPendingMatch(w), tag + ": winner " + w + " lost its next match");
                    }
                    else
                    {
                        bool alive = losses[l] < 2;
                        Check(e.HasPendingMatch(l) == alive,
                            tag + ": loser " + l + " losses=" + losses[l] + " pending=" + e.HasPendingMatch(l));
                        Check(e.HasPendingMatch(w), tag + ": winner " + w + " lost its next match");
                    }
                }
                Check(guard < 5000, "pending guard tripped");
            }
        }
    }

    /// <summary>4.29.9：轮次标签 —— 不再出现「决赛赛」叠字；小组赛段显示「小组赛 第 N / M 轮」，淘汰段不再混叫。</summary>
    static void Labels()
    {
        foreach (int size in new[] { 4, 8, 16 })
        {
            foreach (var fmt in new[] { TournamentFormat.SingleElim, TournamentFormat.DoubleElim, TournamentFormat.Swiss,
                                        TournamentFormat.RoundRobin, TournamentFormat.GroupsKnockout })
            {
                var rnd = new Random(size * 7 + (int)fmt);
                var e = new TournamentEngine { Format = fmt, Size = size, SquadSize = 1, Teams = MakeTeams(size) };
                e.Start();
                var seen = new HashSet<string>();
                int guard = 0;
                while (!e.Finished && e.Current != null && guard++ < 5000)
                {
                    var m = e.Current;
                    string lab = e.RoundLabel;
                    seen.Add(lab);
                    Check(!string.IsNullOrEmpty(lab), "label empty " + fmt + " " + size);
                    Check(lab != null && !lab.Contains("赛赛"), "label doubled " + fmt + " " + size + ": " + lab);
                    if (fmt == TournamentFormat.GroupsKnockout)
                    {
                        if (m.Bracket == 4) Check(lab != null && lab.StartsWith("小组赛 第 "), "group label " + size + ": " + lab);
                        else Check(lab != null && !lab.Contains("小组赛"), "ko label " + size + ": " + lab);
                    }
                    e.Report(rnd.Next(2) == 0 ? m.A : m.B);
                }
                Check(e.Finished, "labels finished " + fmt + " " + size);
                if (fmt == TournamentFormat.DoubleElim)
                {
                    Check(seen.Contains("胜者组决赛"), "double elim missing 胜者组决赛 " + size);
                    Check(seen.Contains("总决赛"), "double elim missing 总决赛 " + size);
                }
            }
        }
    }

    /// <summary>4.29.9：出线人数不是 2 的幂时（3 组 12 人 → 6 人出线），淘汰树砍到 4 人也要能打完。</summary>
    static void ThreeGroups()
    {
        var e = Run(12, TournamentFormat.GroupsKnockout, 7, out int matches, out int[] losses);
        Check(e.Finished && matches == 23 && e.Champion >= 0, "12 teams, two byes");
        Check(e.Matches.Where(m => m.Bracket == 0).SelectMany(m => new[] {m.A,m.B}).Distinct().Count() == 6, "all six advance");
    }

    static void LadderAndFinals(int size)
    {
        for (int seed = 0; seed < 100; seed++)
        {
            var rnd = new Random(seed);
            foreach (TournamentFormat format in Enum.GetValues(typeof(TournamentFormat)))
            {
                var e = new TournamentEngine { Teams = MakeTeams(size), Size = size, Format = format };
                e.Start();
                int expected = e.EstimatedMatches;
                int finals = 0;
                int[] top = null;
                int previousWinner = -1;
                while (e.Current != null && e.Played.Count <= expected)
                {
                    var m = e.Current;
                    Check(m.Ready && m.A != m.B && m.A < size && m.B < size, "valid opponents");
                    Check(e.EstimatedMatches == expected, "stable match total");
                    if (e.IsFinal(m)) finals++;
                    if (e.IsSwiss && e.SwissRound < e.SwissRoundsTotal)
                        Check(e.HasPendingMatch(0), "unscheduled Swiss match");
                    if (m.Bracket == 5)
                    {
                        if (top == null)
                        {
                            top = Enumerable.Range(0, size).OrderByDescending(i => e.Wins[i])
                                .ThenByDescending(i => e.Buchholz(i)).ThenBy(i => i).Take(4).ToArray();
                            Check(e.LadderSeeds.SequenceEqual(top), "ladder based on Swiss standings");
                            for (int team = 0; team < size; team++)
                                Check(e.HasPendingMatch(team) == top.Contains(team), "exact four qualifiers");
                        }
                        Check(m.A == top[2 - m.Round] && m.B == (m.Round == 0 ? top[3] : previousWinner), "ladder order");
                        Check(e.IsFinal(m) == (m.Round == 2), "only title match BO3");
                        Check(e.Standings().Take(4).SequenceEqual(top), "Swiss order frozen");
                    }
                    e.Report(-1);
                    Check(e.Current == m && m.Winner < 0, "invalid result ignored");
                    int winner = m.Bracket == 5 && seed == 0 ? m.B : (rnd.Next(2) == 0 ? m.A : m.B);
                    bool series = e.IsFinal(m);
                    int scoreA = winner == m.A ? 2 : 1, scoreB = 3 - scoreA;
                    e.Report(winner, scoreA, scoreB);
                    Check(m.ScoreA + m.ScoreB == (series ? 3 : 1) && (m.ScoreA > m.ScoreB) == (winner == m.A)
                        && m.PlayedLabel.Length > 0 && m.PlayedA == e.TeamName(m.A) && m.PlayedB == e.TeamName(m.B) && e.Played.Last() == m, "history and final score");
                    previousWinner = winner;
                }
                Check(e.Finished && e.Played.Count == expected && e.Champion >= 0 && finals == 1, "one final " + format);
                Check(e.Wins.Sum() == expected && e.Losses.Sum() == expected, "accounting " + format);
                if (format == TournamentFormat.SwissLadder)
                {
                    Check(expected == size / 2 * TournamentEngine.Log2(size) + 3 && e.Ladder.Count == 3, "3 extra games");
                    Check(e.Champion == previousWinner && (seed != 0 || e.Champion == top[3]), "fourth seed can win");
                }
                e.Start();
                Check(e.Played.Count == 0 && e.Ladder.Count == 0 && !e.Finished && !e.KoPhase && e.EstimatedMatches == expected, "clean restart");
            }
        }
    }

    static void HeadToHead()
    {
        foreach (var format in new[] {TournamentFormat.RoundRobin, TournamentFormat.GroupsKnockout})
        {
            var e = new TournamentEngine { Teams = MakeTeams(4), Format = format };
            e.Start();
            // 0 和 1 各两胜，1 赢了直接交锋。2 和 3 各一胜。
            while (e.Current != null && !e.KoPhase)
            {
                int a = Math.Min(e.Current.A, e.Current.B), b = Math.Max(e.Current.A, e.Current.B);
                e.Report((a == 0 && b == 1) || (a == 1 && b == 3) ? b : a);
            }
            Check(e.Standings()[0] == 1 && e.Wins[0] == e.Wins[1], "head to head beats seed");
            if (e.KoPhase) Check(e.Current.A == 1 && e.Current.B == 0, "group rematch for title");
        }
    }

    static void Main()
    {
        foreach (int size in new[] { 4, 8, 16 })
        {
            Console.WriteLine("== size " + size + " ==");
            Single(size);
            Double(size);
            Swiss(size);
            RoundRobin(size);
            GroupsKnockout(size);
            LadderAndFinals(size);
            PendingMatch(size);
            Console.WriteLine("  done, failures=" + failures);
        }
        Labels();
        ThreeGroups();
        HeadToHead();
        SquadShape();
        ArenaRuntime.TestTournamentFlow(Check);
        ArenaRuntime.TestPlay(Check);
        ArenaOverlay.TestWheel(Check);
        Console.WriteLine(failures == 0 ? "ALL OK" : ("FAILURES: " + failures));
        Environment.Exit(failures == 0 ? 0 : 1);
    }
}
