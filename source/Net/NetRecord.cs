using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CricketArena
{
    /// <summary>
    /// 4.29.0：联机战绩。只记「我」这边的输赢与连胜，存到插件目录的 net_record.txt，
    /// 面板上显示一行；断线、重开游戏都还在。连战里每一场各算一场。
    /// </summary>
    internal static class NetRecord
    {
        public static int Wins;
        public static int Losses;
        public static int Streak;         // >0 连胜，<0 连败
        public static string Last = "";    // 上一场，例如 "2026-12-08 13:40　我 vs 侠客　胜"

        private static bool _loaded;
        // 4.29.5：跟每个对手的历史比分（名字 → [胜, 负]），文件里记成 vs=名字\t胜\t负
        private static readonly Dictionary<string, int[]> _vs = new Dictionary<string, int[]>();

        public static string Short => Wins + "胜" + Losses + "负";

        public static string Summary
        {
            get
            {
                string s = "联机战绩 " + Wins + " 胜 " + Losses + " 负";
                if (Streak > 0) s += "（" + Streak + " 连胜中）";
                else if (Streak < 0) s += "（" + (-Streak) + " 连败中）";
                return s;
            }
        }

        private static string FilePath()
        {
            try
            {
                if (string.IsNullOrEmpty(Plugin.DataDir)) return "";
                return Path.Combine(Plugin.DataDir, "net_record.txt");
            }
            catch { return ""; }
        }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                string p = FilePath();
                if (string.IsNullOrEmpty(p) || !File.Exists(p)) return;
                foreach (string raw in File.ReadAllLines(p, Encoding.UTF8))
                {
                    string line = (raw ?? "").Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    int n;
                    int.TryParse(v, out n);
                    if (k == "wins") Wins = n;
                    else if (k == "losses") Losses = n;
                    else if (k == "streak") Streak = n;
                    else if (k == "last") Last = v;
                    else if (k == "vs") ParseVs(v);
                }
            }
            // 4.29.12：读失败就把标志放回来，下次再试（以前先置 true，文件被占用一次就永远不读）
            catch (Exception e) { _loaded = false; Plugin.Log.LogWarning("[net] 读战绩失败: " + e.Message); }
        }

        /// <summary>一场打完记一笔；iWon 是本机这一侧赢没赢。</summary>
        public static void Record(bool iWon, string peerName, string myName)
        {
            EnsureLoaded();
            if (iWon)
            {
                Wins++;
                Streak = Streak > 0 ? Streak + 1 : 1;
            }
            else
            {
                Losses++;
                Streak = Streak < 0 ? Streak - 1 : -1;
            }
            string peer = string.IsNullOrEmpty(peerName) ? "对面" : peerName;
            string me = string.IsNullOrEmpty(myName) ? "我" : myName;
            // 4.29.5：顺手记一笔「对这个对手」的比分
            // 4.29.14：名字归一化抽成 PeerKey —— 以前记的时候截 16 字，查的时候用完整名字，
            // 对手名字一长（或带制表符）就永远查不到，结果窗那行「对 XX 几胜几负」一直是空的。
            peer = PeerKey(peer);
            if (peer.Length == 0) peer = "对面";
            int[] rec;
            if (!_vs.TryGetValue(peer, out rec)) { rec = new int[2]; _vs[peer] = rec; }
            if (iWon) rec[0]++; else rec[1]++;
            Last = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "　" + me + " vs " + peer + "　" + (iWon ? "胜" : "负");
            Save();
            Plugin.Log.LogInfo("[net] record " + Summary + " last=" + Last);
        }

        private static void Save()
        {
            try
            {
                string p = FilePath();
                if (string.IsNullOrEmpty(p)) return;
                var sb = new StringBuilder();
                sb.AppendLine("wins=" + Wins);
                sb.AppendLine("losses=" + Losses);
                sb.AppendLine("streak=" + Streak);
                sb.AppendLine("last=" + Last);
                foreach (var kv in _vs)
                {
                    if (kv.Key == null || kv.Key.Length == 0 || kv.Value == null) continue;
                    sb.AppendLine("vs=" + kv.Key + "\t" + kv.Value[0] + "\t" + kv.Value[1]);
                }
                // 4.29.12：先写临时文件再换 —— 以前直接写，写到一半崩了整份战绩就成半截
                string tmp = p + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), Encoding.UTF8);
                // 4.29.32：以前是「先删再改名」，两步之间进程被杀就整份战绩没了。能原子替换就原子替换。
                if (File.Exists(p))
                {
                    try { File.Replace(tmp, p, null); }
                    catch { File.Delete(p); File.Move(tmp, p); }
                }
                else File.Move(tmp, p);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[net] 写战绩失败: " + e.Message); }
        }

        /// <summary>4.29.5：跟某个对手的历史比分（没打过返回空串）。</summary>
        public static string VsSummary(string peerName)
        {
            EnsureLoaded();
            string p = PeerKey(peerName);
            if (p.Length == 0) return "";
            int[] rec;
            if (!_vs.TryGetValue(p, out rec)) return "";
            return "对 " + p + " " + rec[0] + " 胜 " + rec[1] + " 负";
        }

        /// <summary>4.29.14：对手名的统一键（去空白 / 去分隔符 / 截 16 字）。记录与查询都必须走这里。</summary>
        private static string PeerKey(string peerName)
        {
            string p = (peerName ?? "").Replace("\t", " ").Replace("=", " ").Trim();
            if (p.Length > 16) p = p.Substring(0, 16).Trim();
            return p;
        }

        private static void ParseVs(string v)
        {
            if (string.IsNullOrEmpty(v)) return;
            string[] f = v.Split('\t');
            if (f.Length < 3) return;
            int w, l;
            if (!int.TryParse(f[1], out w) || !int.TryParse(f[2], out l)) return;
            string name = (f[0] ?? "").Trim();
            if (name.Length == 0) return;
            _vs[name] = new[] { w, l };
        }

        /// <summary>4.29.14：清空战绩（连文件一起清）。以前只清内存，重启游戏又全回来了。</summary>
        public static void Clear()
        {
            Wins = 0;
            Losses = 0;
            Streak = 0;
            Last = "";
            _vs.Clear();
            _loaded = true;
            Save();   // 4.29.14：内存清了，文件也要清，否则重启又读回来
        }
    }
}