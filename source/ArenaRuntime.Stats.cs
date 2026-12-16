using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 战绩统计：每场打完追加一行到 plugins/CricketArena/stats.txt，界面里按角色聚合显示。
    /// 独立文件，和游戏存档无关。
    /// </summary>
    public static partial class ArenaRuntime
    {
        public class BattleRecord
        {
            public string Time = "";
            public string Left = "";
            public string Right = "";
            public string Mode = "";
            public bool LeftWon;
            public int Rounds;
        }

        public static readonly List<BattleRecord> StatsRecords = new List<BattleRecord>();
        private static bool _statsLoaded;

        public static string StatsPath
        {
            get
            {
                try
                {
                    string dir = Plugin.DataDir;
                    if (string.IsNullOrEmpty(dir)) return null;
                    return Path.Combine(dir, "stats.txt");
                }
                catch { return null; }
            }
        }

        public static void StatsLoad()
        {
            if (_statsLoaded) return;
            _statsLoaded = true;
            try
            {
                string p = StatsPath;
                if (p == null || !File.Exists(p)) return;
                foreach (var raw in File.ReadAllLines(p))
                {
                    string line = (raw ?? "").Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] f = line.Split('|');
                    if (f.Length < 5) continue;
                    int rounds;
                    int.TryParse(f[4], out rounds);
                    StatsRecords.Add(new BattleRecord
                    {
                        Time = f[0],
                        Left = f[1],
                        Right = f[2],
                        LeftWon = f[3] == "1",
                        Rounds = rounds,
                        Mode = f.Length > 5 ? f[5] : ""
                    });
                }
                Plugin.Log.LogInfo("[stats] 载入战绩 " + StatsRecords.Count + " 条");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[stats] 读取失败：" + e.Message); }
        }

        private static string CurrentModeName()
        {
            if (TournamentActive) return "锦标赛";
            // 4.29.32：单机连战只有 ChainActive 为真（ChainMode 只有联机连战会置），以前单机连战全记成「单场」。
            if (ChainActive || ChainMode) return "连战";
            if (SquadMatchActive || SquadPreview) return "小队";
            return "单场";
        }

        /// <summary>一场打完记一笔（ReportFinish 里调用）。</summary>
        public static void StatsAdd(bool leftWon, int rounds)
        {
            try
            {
                StatsLoad();
                if (rounds <= 0)
                {
                    // 战报关掉时外面拿不到回合数，直接问战斗管理器（结算时它还在）
                    try { rounds = CombatManager.Instance != null ? CombatManager.Instance.CurrentRounds : 0; } catch { }
                }
                StatsRecords.Add(new BattleRecord
                {
                    Time = DateTime.Now.ToString("MM-dd HH:mm"),
                    Left = NameOfBuild(LeftBuild),
                    Right = NameOfBuild(RightBuild),
                    LeftWon = leftWon,
                    Rounds = Mathf.Max(0, rounds),
                    Mode = CurrentModeName()
                });
                if (StatsRecords.Count > 500) StatsRecords.RemoveRange(0, StatsRecords.Count - 500);
                string p = StatsPath;
                if (p == null) return;
                var sb = new StringBuilder();
                sb.AppendLine("# 电子斗蛐蛐 战绩（时间|左|右|左胜1/0|回合数|模式）");
                for (int i = 0; i < StatsRecords.Count; i++)
                {
                    BattleRecord r = StatsRecords[i];
                    sb.AppendLine(r.Time + "|" + Clean(r.Left) + "|" + Clean(r.Right) + "|"
                        + (r.LeftWon ? "1" : "0") + "|" + r.Rounds + "|" + Clean(r.Mode));
                }
                File.WriteAllText(p, sb.ToString(), new UTF8Encoding(true));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[stats] 写入失败：" + e.Message); }
        }

        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("|", "／").Replace("\n", " ").Replace("\r", " ");
        }

        public static void StatsClear()
        {
            try
            {
                StatsRecords.Clear();
                _statsLoaded = true;
                string p = StatsPath;
                if (p != null && File.Exists(p)) File.Delete(p);
                Plugin.Log.LogInfo("[stats] 战绩已清空");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[stats] 清空失败：" + e.Message); }
        }

        /// <summary>某个角色（任一侧）的场次与胜场。</summary>
        public static void StatsFor(string name, out int games, out int wins)
        {
            games = 0; wins = 0;
            if (string.IsNullOrEmpty(name)) return;
            for (int i = 0; i < StatsRecords.Count; i++)
            {
                BattleRecord r = StatsRecords[i];
                if (r.Left == name) { games++; if (r.LeftWon) wins++; }
                else if (r.Right == name) { games++; if (!r.LeftWon) wins++; }
            }
        }
    }
}
