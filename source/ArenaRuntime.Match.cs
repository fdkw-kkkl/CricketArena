using System;
using System.Collections.Generic;
using UnityEngine;
using Mortal.Combat;

namespace CricketArena
{
    /// <summary>
    /// 单场战报：回合数、用时、双方输出／承伤／治疗／最高单次、出招次数、逐回合明细。
    /// 与 CSV 导出（Report.cs）、战绩统计（Stats.cs）互相独立：CSV 关掉也照样统计，
    /// 结算界面的「战报」按钮读的就是这里攒下的 LastMatch。
    /// </summary>
    public static partial class ArenaRuntime
    {
        /// <summary>一个回合的明细行（逐回合表用）。</summary>
        public class MatchRoundRow
        {
            public int Round;
            public int HpL;
            public int HpR;
            public int DmgL;
            public int DmgR;
            public string ActL = "";
            public string ActR = "";
        }

        /// <summary>一局打完的快照。只放内存，不写任何存档。</summary>
        public class MatchReport
        {
            public string Left = "";
            public string Right = "";
            public string Mode = "";
            public string Extra = "";
            public string TimeText = "";
            public string CsvPath = "";
            public bool LeftWon;
            public int Rounds;
            public float Seconds;
            public int DmgL, DmgR;
            public int HealL, HealR;
            public int MaxHitL, MaxHitR;
            public int MaxHitRoundL, MaxHitRoundR;
            public int HpEndL, HpMaxL, HpEndR, HpMaxR;
            public readonly Dictionary<string, int> ActsL = new Dictionary<string, int>();
            public readonly Dictionary<string, int> ActsR = new Dictionary<string, int>();
            public readonly List<MatchRoundRow> Rows = new List<MatchRoundRow>();

            public int TakenL { get { return DmgR; } }
            public int TakenR { get { return DmgL; } }
            public int AvgDmgL { get { return Rounds > 0 ? Mathf.RoundToInt((float)DmgL / Rounds) : DmgL; } }
            public int AvgDmgR { get { return Rounds > 0 ? Mathf.RoundToInt((float)DmgR / Rounds) : DmgR; } }
            public int HpPctL { get { return HpMaxL > 0 ? Mathf.Clamp(Mathf.RoundToInt(100f * HpEndL / HpMaxL), 0, 100) : 0; } }
            public int HpPctR { get { return HpMaxR > 0 ? Mathf.Clamp(Mathf.RoundToInt(100f * HpEndR / HpMaxR), 0, 100) : 0; } }
            public int SecTotal { get { return Mathf.RoundToInt(Seconds); } }
        }

        public static MatchReport LastMatch;
        private static MatchReport _match;
        private static MatchRoundRow _matchRow;
        private static int _matchHpL = -1;
        private static int _matchHpR = -1;
        private static int _matchBaseDmgL;
        private static int _matchBaseDmgR;
        private static int _matchRound;

        /// <summary>一局开始（PrepareAndApply 里调用）。</summary>
        public static void MatchBegin()
        {
            try
            {
                _match = new MatchReport
                {
                    Left = NameOfBuild(LeftBuild),
                    Right = NameOfBuild(RightBuild),
                    Mode = CurrentModeName(),
                    Extra = MatchExtraText(),
                    TimeText = DateTime.Now.ToString("MM-dd HH:mm")
                };
                _matchRow = null;
                _matchHpL = -1;
                _matchHpR = -1;
                _matchBaseDmgL = DamageL;
                _matchBaseDmgR = DamageR;
                _matchRound = 0;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[match] 建战报失败：" + e.Message); }
        }

        /// <summary>离开竞技场时清掉进行中的战报（LastMatch 保留，方便回看上一局）。</summary>
        public static void MatchClear()
        {
            _match = null;
            _matchRow = null;
            _matchHpL = -1;
            _matchHpR = -1;
            _matchRound = 0;
        }

        private static string MatchExtraText()
        {
            try
            {
                if (TournamentActive)
                {
                    string s = "锦标赛 · " + TournamentFormatLabel + " · " + TRoundName;
                    if (SeriesTarget > 1)
                        s += " · 第 " + (TMatchLeftWins + TMatchRightWins + 1) + " 场";
                    return s;
                }
                if (ChainActive) return "连战";
                if (SeriesTarget > 1) return "系列赛 · " + SeriesLabel;
            }
            catch { }
            return "";
        }

        /// <summary>每帧累加真实战斗时间：暂停 / 查看 / 等枪都不算。</summary>
        public static void MatchClock(float dt)
        {
            if (_match == null) return;
            if (Phase != ArenaPhase.Fighting) return;
            if (Paused || InspectOpen || GunWaiting) return;
            if (dt <= 0f) return;
            // 掉帧或 Alt+Tab 回来时 dt 会很大，按 0.25s 上限算，避免用时虚高
            _match.Seconds += Mathf.Min(dt, 0.25f);
        }

        /// <summary>某个动作被选中时累加次数（左右各一张表）。</summary>
        public static void MatchNoteAction(string side, CombatActionType action)
        {
            var rep = _match;
            if (rep == null) return;
            try
            {
                string name = ReportedActionName(side, action);
                if (string.IsNullOrEmpty(name) || name == "-") return;
                var table = side == "L" ? rep.ActsL : rep.ActsR;
                int n;
                table.TryGetValue(name, out n);
                table[name] = n + 1;
                if (_matchRow != null)
                {
                    if (side == "L") _matchRow.ActL = name;
                    else _matchRow.ActR = name;
                }
            }
            catch { }
        }

        /// <summary>约 0.35s 一次的血量 ping：算治疗、单次最高伤害、逐回合血量。</summary>
        public static void MatchNoteHp(int hpL, int hpR)
        {
            var rep = _match;
            if (rep == null) return;
            try
            {
                if (hpL >= 0 && _matchHpL >= 0)
                {
                    int downL = _matchHpL - hpL;
                    if (downL > rep.MaxHitR) { rep.MaxHitR = downL; rep.MaxHitRoundR = _matchRound; }
                    int upL = hpL - _matchHpL;
                    if (upL > 0) rep.HealL += upL;
                }
                if (hpR >= 0 && _matchHpR >= 0)
                {
                    int downR = _matchHpR - hpR;
                    if (downR > rep.MaxHitL) { rep.MaxHitL = downR; rep.MaxHitRoundL = _matchRound; }
                    int upR = hpR - _matchHpR;
                    if (upR > 0) rep.HealR += upR;
                }
                if (_matchRow != null)
                {
                    if (hpL >= 0) _matchRow.HpL = hpL;
                    if (hpR >= 0) _matchRow.HpR = hpR;
                }
                if (hpL >= 0) _matchHpL = hpL;
                if (hpR >= 0) _matchHpR = hpR;
            }
            catch { }
        }

        /// <summary>回合切换：收尾上一行明细，开新的一行。</summary>
        public static void MatchNoteRound(int round)
        {
            var rep = _match;
            if (rep == null) return;
            try
            {
                CloseMatchRow(rep);
                _matchBaseDmgL = DamageL;
                _matchBaseDmgR = DamageR;
                _matchRound = round;
                _matchRow = new MatchRoundRow { Round = round };
                if (rep.Rounds < round) rep.Rounds = round;
            }
            catch { }
        }

        private static void CloseMatchRow(MatchReport rep)
        {
            if (_matchRow == null) return;
            _matchRow.DmgL = Mathf.Max(0, DamageL - _matchBaseDmgL);
            _matchRow.DmgR = Mathf.Max(0, DamageR - _matchBaseDmgR);
            rep.Rows.Add(_matchRow);
            if (rep.Rows.Count > 400) rep.Rows.RemoveAt(0);
            _matchRow = null;
        }

        /// <summary>战斗结束：把最后一行补上并交给界面（ReportFinish 里调用）。</summary>
        public static void MatchEnd(bool leftWon)
        {
            var rep = _match;
            if (rep == null) return;
            try
            {
                CloseMatchRow(rep);
                var m = CombatManager.Instance;
                if (m != null)
                {
                    if (m.CurrentRounds > rep.Rounds) rep.Rounds = m.CurrentRounds;
                    try
                    {
                        var l = m.PlayerAction != null ? m.PlayerAction.Stat?.Data : null;
                        var r = m.EnemyAction != null ? m.EnemyAction.Stat?.Data : null;
                        if (l != null) { rep.HpEndL = l.CurrentHealth; rep.HpMaxL = l.MaxHealth; }
                        if (r != null) { rep.HpEndR = r.CurrentHealth; rep.HpMaxR = r.MaxHealth; }
                    }
                    catch { }
                }
                rep.DmgL = DamageL;
                rep.DmgR = DamageR;
                rep.LeftWon = leftWon;
                if (rep.Rounds <= 0) rep.Rounds = Mathf.Max(1, rep.Rows.Count);
                StatGuardReport();
                LastMatch = rep;
                _match = null;
                Plugin.Log.LogInfo("[match] 战报 rounds=" + rep.Rounds + " sec=" + rep.Seconds.ToString("0.0")
                    + " dmgL=" + rep.DmgL + " dmgR=" + rep.DmgR + " rows=" + rep.Rows.Count);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[match] 结算战报失败：" + e.Message); }
        }
    }
}