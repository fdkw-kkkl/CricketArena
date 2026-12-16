using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 直接编译赛事运行代码。替代 Unity 时钟、角色库、场景加载、外部奖励和荣誉室，手动注入各场胜负。
namespace Mortal.Combat { }
namespace Mortal.Core { }
namespace UnityEngine.SceneManagement { }
namespace UnityEngine
{
    static class Time { internal static float unscaledTime, realtimeSinceStartup = 10, unscaledDeltaTime = 1; }
    static class Random
    {
        static readonly System.Random Source = new(12);
        internal static int Range(int lo, int hi) => Source.Next(lo, hi);
    }
    static class Mathf
    {
        internal static float Clamp01(float f) => Math.Clamp(f,0,1);
        internal static float Pow(float x,float p) => MathF.Pow(x,p);
        internal static float Lerp(float a,float b,float f) => a + (b-a)*f;
        internal static float Repeat(float x,float n) => x % n;
        internal static int Clamp(int i, int lo, int hi) => Math.Clamp(i,lo,hi);
        internal static int Min(int x, int y) => Math.Min(x,y);
        internal static int Max(int x, int y) => Math.Max(x,y);
        internal static int CeilToInt(float f) => (int)Math.Ceiling(f);
    }
}

namespace CricketArena
{
    public class CharacterInfo { public string Key, Name; public bool IsPlayerAsset; public int VariantIndex; }
    static partial class ArenaData
    {
        internal const string PlayerKey = "player";
        internal static List<CharacterInfo> Characters = new();
        internal static string BaseNameOf(string key) => key;
        internal static FighterBuild NewBuild(string key) => new FighterBuild { CharId = key };
    }
    static class NetSession { internal static bool Live {get; set;} }
    public partial class ArenaOverlay { internal static void MarkPreviewDirty() {} }
    static partial class Plugin
    {
        internal static class Log { internal static void LogError(string s) {throw new Exception(s);} internal static void LogInfo(string s) {} internal static void LogWarning(string s) {} }
    }
    enum ArenaPhase { Configuring, Finished }
    public static partial class ArenaRuntime
    {
        static ArenaPhase Phase = ArenaPhase.Configuring;
        public static TournamentFormat TournamentFormat;
        public static TournamentEngine Bracket;
        public static List<CharacterInfo> TournamentSetup = new();
        public static List<List<FighterBuild>> TournamentSetupTeams = new();
        public static List<string> TournamentSetupTeamNames = new();
        public static List<FighterBuild> TournamentSetupBuilds = new(), ChainLeft = new(), ChainRight = new();
        public static string ConfigStatus, TChampion;
        public static FighterBuild LeftBuild, RightBuild;
        public static int TournamentSize, SquadSize = 1, TMatchLeftWins, TMatchRightWins, TMatchBuildId, LeftWins, RightWins;
        public static int SquadMatchTeamA, SquadMatchTeamB, _squadViewL, _squadViewR;
        public static bool TournamentActive, TPending, TMatchSeries, TMatchStarted, SquadPreview, SquadMatchActive,
            ChainMode, ChainActive, SeriesPending, SeriesOver, SceneVeil, SkipConfigNext,
            _leaveRequested, _rematchPending, _autoStart, _startRequested, _battlePrepared;
        public static float TDeadline, VeilUntil;
        static int reloads;
        public static bool SquadMode => SquadSize > 1;
        static void SetCharactersVisible(bool on) {}
        static void ReloadCombat() { reloads++; Phase = ArenaPhase.Configuring; }
        static void SetTimeScale(float speed) {}
        static void LeaveArena() {}
        static void BeginChain() {}
        static void RequestStart() {}
        static void PersistSquadOrder() {}

        internal static void TestTournamentFlow(Action<bool,string> check)
        {
            Console.WriteLine("== squad setup / delayed progression / final BO3 ==");
            ArenaData.Characters.Add(new CharacterInfo { Key = "player", IsPlayerAsset = true });
            for (int i = 0; i < 5; i++) ArenaData.Characters.Add(new CharacterInfo { Key = "c"+i });
            PrepareTournamentSetup(4);
            SetSquadSize(3);
            StartConfiguredTournament();
            check(!TournamentActive && TournamentSetupError.Length > 0, "incomplete squads stay in setup");
            for (int i = 5; i < 90; i++) ArenaData.Characters.Add(new CharacterInfo { Key = "c"+i });
            foreach (var f in Enum.GetValues<TournamentFormat>())
            {
                CancelTournament();
                TournamentFormat = f;
                PrepareTournamentSetup(8);
                SetSquadSize(3);
                ChainMode = true;
                EnsureHonorRoom();
                HonorRoom.Clear();
                FinalBo3 = true;
                RewardCards = false;
                RotateLead = true;
                StartConfiguredTournament();
                var e = Bracket;
                check(!ChainMode && TournamentActive && SquadPreview && e.Teams.All(t =>
                    t.Members.Count == 3 && t.Members.All(b => b.CharId != ArenaData.PlayerKey)), "valid squads");
                int guard = 0, finals = 0;
                while (TournamentActive && guard++ < 100)
                {
                    var match = e.Current;
                    var beforeA = e.Teams[match.A].Members.ToArray();
                    var beforeB = e.Teams[match.B].Members.ToArray();
                    bool final = e.IsFinal(match);
                    bool left = !final || TMatchLeftWins == 0 && TMatchRightWins == 0;
                    Phase = ArenaPhase.Finished;
                    int played = e.Played.Count;
                    if (!TrySquadBo3(left))
                    {
                        FinishSquadMatch(left);
                        foreach (var (slot, order) in new[] { (match.A, beforeA), (match.B, beforeB) })
                            check(e.Teams[slot].Lead == order[e.HasPendingMatch(slot) ? 1 : 0], "rotate eligible squads only");
                        check(e.Played.Count == played + 1 && e.Played.Last() == match, "completed match registered");
                        if (final)
                        {
                            finals++;
                            check(match.ScoreA == 1 && match.ScoreB == 2 && match.Winner == match.B, "squad 1:2 score");
                        }
                        ReportTournamentResult(match.Winner);
                        check(e.Played.Count == played + 1 && RewardMatchLabel.Length > 0, "no duplicate settling");
                    }
                    else check(e.Current == match && e.Played.Count == played && beforeA[0] == e.Teams[match.A].Lead && beforeB[0] == e.Teams[match.B].Lead, "no early advancement in BO3");
                    if (!TournamentActive) break;
                    int before = reloads, seconds = SecondsToNext;
                    for (int i = 0; i < 15; i++)
                    {
                        Time.realtimeSinceStartup++;
                        TPaused = i < 7;
                        ContinueTournamentIfDue(!TPaused);
                    }
                    check(TPending && SecondsToNext == seconds && reloads == before, "pause / report protects timer");
                    AdvanceTournamentNow();
                    ContinueTournamentIfDue();
                    check(reloads == before + 1 && TMatchStarted && SquadPreview, "advance on request");
                }
                check(guard < 100 && finals == 1 && HonorRoom.Count == 1 && e.Finished && TChampion == e.TeamName(e.Champion)
                    && e.Played.Count == e.EstimatedMatches, "finished squads " + f);
            }
            CancelTournament();
        }
    }
}
