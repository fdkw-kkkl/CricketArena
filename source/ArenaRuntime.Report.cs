using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Mortal.Combat;

namespace CricketArena
{
    /// <summary>
    /// 战报导出：每回合记一行（双方动作 + 血量/气力快照），战斗结束后写成 CSV。
    /// 文件落在 BepInEx/plugins/CricketArena/reports/，和游戏存档无关。
    /// </summary>
    public static partial class ArenaRuntime
    {
        /// <summary>是否导出战报（默认开，可在「规则」面板里关）。</summary>
        public static bool ReportEnabled = true;

        private class ReportRow
        {
            public int Round;
            public string LeftAction = "";
            public string RightAction = "";
            public int LeftHp, LeftHpMax, LeftSta, LeftStaMax;
            public int RightHp, RightHpMax, RightSta, RightStaMax;
            public string LeftUsable = "";
            public string RightUsable = "";
        }

        private static readonly List<ReportRow> _reportRows = new List<ReportRow>();
        private static ReportRow _reportPending;
        private static string _reportLeftName = "";
        private static string _reportRightName = "";
        private static string _reportLastFile = "";

        public static string ReportLastFile { get { return _reportLastFile; } }

        /// <summary>战斗开始时清空（准备阶段调用）。</summary>
        public static void ReportReset()
        {
            _reportRows.Clear();
            _reportPending = null;
            _reportLeftName = NameOfBuild(LeftBuild);
            _reportRightName = NameOfBuild(RightBuild);
            _reportLastFile = "";
        }

        // 只在双方动作都确定后记账，包含单机手操、临时改招和联机换招。
        internal static void ReportResolvedRound(int round, CombatActionResult left, CombatActionResult right)
        {
            ReportTick(round);
            if (left != null) ReportAction("L", left.Action);
            if (right != null) ReportAction("R", right.Action);
        }

        /// <summary>某个动作被选中时记录到当前回合。</summary>
        public static void ReportAction(string side, CombatActionType action)
        {
            // 战报的出招统计与 CSV 开关无关（关掉 CSV 也要算）
            MatchNoteAction(side, action);
            if (!ReportEnabled || _reportPending == null) return;
            if (side == "L") _reportPending.LeftAction = ReportedActionName(side, action);
            else _reportPending.RightAction = ReportedActionName(side, action);
        }

        /// <summary>这一回合这个角色能用的动作（已扣除规则禁用与新版动作抑制）。</summary>
        public static string UsableActionsText(CombatActionController ctl)
        {
            if (ctl == null) return "";
            var sb = new StringBuilder();
            if (ActionUsable(ctl, CombatActionType.嘴砲)) sb.Append('嘴');
            if (ActionUsable(ctl, CombatActionType.捅人)) sb.Append('捅');
            if (ActionUsable(ctl, CombatActionType.暗器)) sb.Append('暗');
            if (ActionUsable(ctl, CombatActionType.備揍)) sb.Append('揍');
            try
            {
                var ult = ctl.GetCurrentUltimateLevel();
                if (ActionUsable(ctl, ult)) sb.Append('绝');
            }
            catch { }
            return sb.Length == 0 ? "-" : sb.ToString();
        }

        /// <summary>每回合开始调用：先把上一回合落盘到内存列表，再开新的一行。</summary>
        public static void ReportTick(int round)
        {
            if (!ReportEnabled) return;
            try
            {
                if (!KeyActive) return;
                FlushReportRow();
                var m = CombatManager.Instance;
                if (m == null) return;
                var row = new ReportRow { Round = round };
                var l = m.PlayerAction != null ? m.PlayerAction.Stat?.Data : null;
                var r = m.EnemyAction != null ? m.EnemyAction.Stat?.Data : null;
                if (l != null)
                {
                    row.LeftHp = l.CurrentHealth; row.LeftHpMax = l.MaxHealth;
                    row.LeftSta = l.CurrentStamina; row.LeftStaMax = l.MaxStamina;
                }
                if (r != null)
                {
                    row.RightHp = r.CurrentHealth; row.RightHpMax = r.MaxHealth;
                    row.RightSta = r.CurrentStamina; row.RightStaMax = r.MaxStamina;
                }
                try
                {
                    row.LeftUsable = UsableActionsText(m.PlayerAction);
                    row.RightUsable = UsableActionsText(m.EnemyAction);
                }
                catch { }
                _reportPending = row;
                if (string.IsNullOrEmpty(_reportLeftName)) _reportLeftName = NameOfBuild(LeftBuild);
                if (string.IsNullOrEmpty(_reportRightName)) _reportRightName = NameOfBuild(RightBuild);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[report] 记录回合失败：" + e.Message); }
        }

        private static void FlushReportRow()
        {
            if (_reportPending == null) return;
            _reportRows.Add(_reportPending);
            _reportPending = null;
        }

        private static string ActionName(CombatActionType a)
        {
            switch (a)
            {
                case CombatActionType.嘴砲: return "嘴攻";
                case CombatActionType.捅人: return "捅人";
                case CombatActionType.暗器: return "暗器";
                case CombatActionType.備揍: return "备揍";
                case CombatActionType.無動作: return "闲置";
                default: return "绝招";
            }
        }

        /// <summary>战斗结束：把最后一行补上并写出 CSV。</summary>
        public static void ReportFinish(bool leftWon)
        {
            // 结算界面的「战报」窗口读这里，同样和 CSV 开关无关
            try { MatchEnd(leftWon); } catch { }
            // 战绩统计和战报开关无关：关掉 CSV 也要记（否则「战绩统计」永远是空的）
            if (!ReportEnabled)
            {
                StatsAdd(leftWon, 0);
                return;
            }
            // 4.29.32：战绩记账与清行不能挂在「写盘成功」路径上 —— 以前写盘抛异常时这一场直接不记，
            // 残留的行还会被下一次成功导出写进新文件里。现在先记账，清行放 finally。
            try { FlushReportRow(); }
            catch (Exception e) { Plugin.Log.LogWarning("[report] 战报整理失败：" + e.Message); }
            StatsAdd(leftWon, _reportRows.Count);
            try
            {
                if (_reportRows.Count == 0) return;
                string dir = Path.Combine(Plugin.DataDir, "reports");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "battle_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
                var sb = new StringBuilder();
                sb.AppendLine("回合," + Csv(_reportLeftName) + "动作," + Csv(_reportLeftName) + "血量,"
                    + Csv(_reportLeftName) + "气力," + Csv(_reportLeftName) + "可用动作,"
                    + Csv(_reportRightName) + "动作," + Csv(_reportRightName) + "血量,"
                    + Csv(_reportRightName) + "气力," + Csv(_reportRightName) + "可用动作,结果");
                for (int i = 0; i < _reportRows.Count; i++)
                {
                    var r = _reportRows[i];
                    sb.AppendLine(r.Round + ","
                        + Csv(r.LeftAction) + "," + r.LeftHp + "/" + r.LeftHpMax + "," + r.LeftSta + "/" + r.LeftStaMax + ","
                        + Csv(r.LeftUsable) + ","
                        + Csv(r.RightAction) + "," + r.RightHp + "/" + r.RightHpMax + "," + r.RightSta + "/" + r.RightStaMax + ","
                        + Csv(r.RightUsable) + ","
                        + (i == _reportRows.Count - 1 ? (leftWon ? "左胜" : "右胜") : ""));
                }
                File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
                _reportLastFile = file;
                if (LastMatch != null) LastMatch.CsvPath = file;
                Plugin.Log.LogInfo("[report] 战报已导出：" + file);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[report] 导出战报失败：" + e.Message);
            }
            finally
            {
                _reportRows.Clear();
            }
        }

        private static string Csv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
    }
}
