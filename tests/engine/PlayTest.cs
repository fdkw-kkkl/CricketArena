using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CricketArena
{
    static partial class Plugin
    {
        public static string DataDir = System.IO.Path.Combine(AppContext.BaseDirectory,"simulated-save");
    }
    static class UiTheme { public static void SaveSettings() {} }
    class BookInfo { public string Id, Name; public int MaxLevel; }
    class SupportInfo { public string Key, Desc; }
    class SpecialInfo { public string Key, Name, Desc; }
    static partial class ArenaData
    {
        public static List<BookInfo> Books = new();
        public static List<SpecialInfo> Specials = new();
        public static List<SupportInfo> Supports = new();
        public static BookInfo GetBook(string id) => Books.Find(x => x.Id == id);
        public static CharacterInfo GetCharacter(string key) => Characters.Find(x => x.Key == key);
    }
    public static partial class ArenaRuntime
    {
        static int MaxSpecials = 30, MaxSupports = 3;
        internal static void TestPlay(Action<bool,string> check)
        {
            Console.WriteLine("== lottery / undo / first round / six formats ==");
            SquadSize = 1;
            foreach (var f in Enum.GetValues<TournamentFormat>())
            foreach (int n in new[] { 4,8,16,32 })
            {
                TournamentFormat = f;
                TournamentSize = n;
                TournamentSetup = ArenaData.Characters.Skip(1).Take(n).ToList();
                TournamentSetupBuilds = TournamentSetup.ConvertAll(c => ArenaData.NewBuild(c.Key));
                TournamentSetupTeamNames = TournamentSetup.ConvertAll(c => c.Key);
                TournamentSetupTeams = TournamentSetup.ConvertAll(c => new List<FighterBuild> {ArenaData.NewBuild("c50")});
                var old = TournamentSetup.ToArray();
                var restore = CaptureLotteryOrder();
                ShuffleLotteryOrder(n-1);
                check(TournamentSetup[0] == old[n-1] && TournamentSetup.Distinct().Count() == n, "selected slot becomes first " + f);
                check(Enumerable.Range(0,n).All(i => TournamentSetup[i].Key == TournamentSetupBuilds[i].CharId &&
                    TournamentSetup[i].Key == TournamentSetupTeamNames[i]), "parallel lists stay aligned");
                int[] opponents = LotteryOpponents();
                var engine = new TournamentEngine { Format = f, Teams = BuildTeams(true) };
                engine.Start();
                check(opponents.All(i => i >= 0), "first round all entrants " + f + n);
                for (int i = 0; i < n/2; i++)
                {
                    var m = engine.Current;
                    check(m != null && opponents[m.A] == m.B && opponents[m.B] == m.A, "preview matches actual " + f);
                    engine.Report(m.A);
                }
                restore();
                check(TournamentSetup.SequenceEqual(old),"undo restores entrants");
                ApplyLotteryOrder(2);
                check(TournamentSetup[0] == old[2] && TournamentSetup[n-1] == old[1],"single spin order");
            }
            CancelTournament();
            PrepareTournamentSetup(8);
            SetSquadSize(3);
            FillTeamsRandom();
            var lineups = TournamentSetupTeams.Select(t => t.ToArray()).ToArray();
            var undo = CaptureLotteryOrder();
            ShuffleLotteryOrder(3);
            check(TournamentSetupTeams[0].SequenceEqual(lineups[3]), "shuffle keeps squad order");
            ShuffleLotteryOrder(4,true);
            undo();
            check(Enumerable.Range(0,8).All(i=>TournamentSetupTeams[i].SequenceEqual(lineups[i])), "undo restores squad order");
            Console.WriteLine("== reward draft / pause / progression / filters / cycle ==");
            TournamentFormat = TournamentFormat.RoundRobin;
            RewardCards = ManualRewards = ProgressiveBooks = RewardNoRepeat = true;
            RewardWinCount = 2;
            RewardConsolation = false;
            StartConfiguredTournament();
            Phase = ArenaPhase.Finished;
            var current = Bracket.Current;
            int a = current.A, b = current.B;
            var team = Bracket.Teams[a];
            var member = team.Members[1];
            for (int i = 0; i < 60; i++)
            {
                string id = "book"+i;
                ArenaData.Books.Add(new BookInfo { Id=id, Name=id, MaxLevel=4 });
                foreach (var mb in team.Members) mb.Books[id]=4;
            }
            member.Books["book59"]=2;
            ArenaData.Specials.Add(new SpecialInfo {Key="S",Name="special",Desc="test"});
            ArenaData.Supports.Add(new SupportInfo {Key="A",Desc="help"});
            team.Lead.Specials.Add("S");
            team.Members[2].DisabledSpecials.Add("S");
            var blocked = team.Members[2];
            FinishSquadMatch(true);
            check(RewardPending && RewardChoices.Count==3 && RewardChoices.Any(c=>c.Key=="book59"), "find rare useful reward");
            check(RewardRecipients(RewardChoices.Find(c=>c.Kind==2)) == member.CharId, "per-member eligibility");
            var next = Bracket.Current;
            Time.realtimeSinceStartup += 1000;
            AdvanceTournamentNow();
            ContinueTournamentIfDue();
            check(TPending && Bracket.Current == next && RewardPending, "draft blocks timer and manual advance");
            ApplyReward(-1);
            ApplyReward(RewardChoices.FindIndex(c=>c.Kind==2));
            check(RewardPending && RewardPicksLeft==1 && member.Specials.Contains("S") && !blocked.Specials.Contains("S"), "disabled special stays disabled");
            ApplyReward(RewardChoices.FindIndex(c=>c.Kind==0));
            check(!RewardPending && SecondsToNext==3 && member.Books["book59"]==3 && RewardWinLine.Contains("special"), "manual two, plus one and resume");
            ApplyReward(0);
            BuildRewards(a,b);
            check(RewardChoices.Count==1 && RewardChoices[0].Kind==3, "unclaimed support before cycling");
            CloseReward();
            check(!RewardPending && member.Supports.Count==0 && !RewardGiven.Contains("3:A"),"skip costs nothing");
            RewardNoRepeat = false;
            BuildRewards(a,b);
            ApplyReward(RewardChoices.FindIndex(c=>c.Kind==3));
            CloseReward();
            check(RewardWinLine.Contains("help") && member.Supports.Count==1 && member.Books["book59"]==3, "keep first on skip");
            ManualRewards = ProgressiveBooks = false;
            RewardBookFilter.Add("book1");
            BuildRewards(a,b);
            check(!RewardPending && member.Books["book59"]==3,"filter enforced");
            RewardBookFilter.Clear();
            BuildRewards(a,b);
            check(!RewardPending && member.Books["book59"]==4 && RewardWinLine.Contains("book59"),"automatic full-level");
            foreach(var mb in team.Members) mb.Books.Clear();
            ManualRewards = true;
            BuildRewards(a,b);
            check(RewardChoices.Count==3 && RewardChoices.Select(c=>c.Key).Distinct().Count()==3,"single category offers distinct choices");
            CancelTournament();
            check(!RewardPending && !HasRewardInfo && RewardChoices.Count==0,"cancel clears draft");
        }
    }
}
