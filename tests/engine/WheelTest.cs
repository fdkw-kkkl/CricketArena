using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CricketArena.ArenaRuntime;

namespace UnityEngine
{
    struct Vector2 { public static Vector2 zero => default; }
}
namespace CricketArena
{
    class SavedBuild { public string Name, CharId; }
    static partial class ArenaData
    {
        public static List<SavedBuild> SavedBuilds = new();
        public static FighterBuild BuildFromSaved(SavedBuild b) => new FighterBuild { CharId=b.CharId, DisplayName=b.Name };
    }
    public partial class ArenaOverlay
    {
        static string WheelShown(WheelItem w) => w.Label;
        static void RefreshWheelPool() {}
        static void SettleWheel()
        {
            Time.unscaledTime += 4;
            TickTournamentWheel();
        }
        internal static void TestWheel(Action<bool,string> check)
        {
            Console.WriteLine("== wheel cancel / full / undo / no repeat / build order ==");
            SquadSize = 1;
            PrepareTournamentSetup(4);
            var old = TournamentSetup.ToArray();
            var ch = ArenaData.GetCharacter("c55");
            var pick = new WheelItem { Char=ch, Key=ch.Key, Label="test" };
            _wheelPool.Add(pick);
            _wheelNoRepeat = true;
            _wheelSlot = 2;
            StartWheelSpin(-1);
            check(_wheelSpinning && _wheelDrawn.Count==0,"pending spin consumes nothing");
            CancelWheelSpin();
            SettleWheel();
            check(_wheelDrawn.Count==0 && TournamentSetup.SequenceEqual(old),"cancelled spin");
            StartWheelSpinItem(pick);
            _wheelSlot = 1;
            SettleWheel();
            check(_wheelDrawn.Count==1 && _wheelSlot==3 && TournamentSetup[2]==ch,"lock destination before spinning");
            StartWheelSpinItem(pick);
            check(!_wheelSpinning,"forced no repeat");
            StartWheelSpin(-1);
            check(!_wheelSpinning,"random no repeat");
            UndoWheelPick();
            check(_wheelDrawn.Count==0 && _wheelSlot==2 && TournamentSetup.SequenceEqual(old),"wheel undo");
            var saved = new WheelItem { Char=ch, IsBuild=true, Key="my build", Label="custom", SavedIndex=0 };
            _wheelPool.Add(saved);
            StartWheelSpinItem(saved);
            SettleWheel();
            check(_wheelDrawn.Count==0 && _wheelSlot==2,"missing build keeps slot");
            ArenaData.SavedBuilds.Add(new SavedBuild {Name="moved",CharId="c2"});
            ArenaData.SavedBuilds.Add(new SavedBuild {Name=saved.Key,CharId=ch.Key});
            StartWheelSpinItem(saved);
            SettleWheel();
            check(TournamentSetupBuilds[2]?.DisplayName==saved.Key && TournamentSetup[2]==ch,"saved build re-resolved by name");
            UndoWheelPick();
            SetSquadSize(2);
            FillTeamsRandom();
            StartWheelSpin(-1);
            check(!_wheelSpinning && _wheelDrawn.Count==0,"all teams full");
            TournamentSetupTeams[3].RemoveAt(1);
            var first = TournamentSetupTeams[3][0];
            StartWheelSpinItem(pick);
            SettleWheel();
            check(TournamentSetupTeams[3].Count==2 && TournamentSetup[3].Key==first.CharId &&
                TournamentSetupTeams[3][1].CharId==ch.Key,"skip full team and preserve first member");
            UndoWheelPick();
            check(_wheelDrawn.Count==0 && TournamentSetupTeams[3].Count==1,"undo squad assignment");
            CancelTournament();
        }
    }
}
