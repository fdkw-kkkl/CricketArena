using System;
using System.Collections.Generic;

namespace CricketArena
{
    // MOD 的下划线常用于命名空间和人物编号。只有原版短编号和明确声明等级的技能允许按等级归组。
    internal static class EffectKeys
    {
        private static readonly HashSet<string> Levels = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, List<int>> Ranks = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        internal static void Reset()
        {
            Levels.Clear();
            Ranks.Clear();
        }

        internal static void Register(string key, int maxLevel, HashSet<string> available)
        {
            if (string.IsNullOrEmpty(key) || key[0] == '@') return;
            Levels.Add(key);
            if (available == null) return;
            // 部分外部技能只发布了几个等级，如巫灵教暗器仅有 3、5、7。
            // 从资源表索引，不按存档中可能过大的等级逐级探测。
            var ranks = new List<int>();
            string prefix = key + "_";
            foreach (string asset in available)
                if (asset != null && asset.StartsWith(prefix, StringComparison.Ordinal)
                    && Digits(asset, prefix.Length) && int.TryParse(asset.Substring(prefix.Length), out int n)
                    && n > 0 && n <= maxLevel && asset == prefix + n) ranks.Add(n);
            if (ranks.Count == 0 || ranks.Count == maxLevel || available.Contains(key)) return;
            ranks.Sort();
            Ranks[key] = ranks;
        }

        // 已保存的空档等级取不超过所选等级的最高档。低于首档的正等级按首档处理，零仍是卸下。
        internal static int Rank(string key, int level)
        {
            if (level <= 0 || key == null || !Ranks.TryGetValue(key, out var ranks)) return level;
            int i = ranks.BinarySearch(level);
            return i >= 0 ? level : ranks[Math.Max(0, ~i - 1)];
        }

        internal static int Step(string key, int level, int delta)
        {
            if (key == null || !Ranks.TryGetValue(key, out var ranks)) return level + delta;
            int i = level <= 0 ? -1 : ranks.BinarySearch(Rank(key, level));
            i += delta;
            return i < 0 ? 0 : ranks[Math.Min(i, ranks.Count - 1)];
        }

        private static bool HasVariants(string key)
        {
            if (string.IsNullOrEmpty(key) || key[0] == '@') return false;
            if (Levels.Contains(key)) return true;
            int i = 0;
            while (i < key.Length && key[i] >= 'A' && key[i] <= 'Z') i++;
            return i > 0 && Digits(key, i);
        }

        private static bool Digits(string key, int start)
        {
            if (start >= key.Length) return false;
            for (int i = start; i < key.Length; i++)
                if (key[i] < '0' || key[i] > '9') return false;
            return true;
        }

        internal static string Family(string key)
        {
            if (string.IsNullOrEmpty(key) || key[0] == '@' || Levels.Contains(key)) return key;
            int cut = key.LastIndexOf('_');
            if (cut <= 0 || !Digits(key, cut + 1)) return key;
            string root = key.Substring(0, cut);
            return HasVariants(root) ? root : key;
        }

        // 解除指定等级时不扩大到同系列其他等级。
        internal static bool Matches(string actual, string requested)
            => actual == requested || Family(actual) == requested;

        internal static string Resolve(string key, Func<string, bool> exists)
        {
            if (string.IsNullOrEmpty(key) || exists(key)) return key;
            string root = Family(key);
            if (root != key && exists(root)) return root;
            if (Ranks.TryGetValue(key, out var ranks)) return key + "_" + ranks[0];
            if (HasVariants(key))
                for (int i = 1; i <= 9; i++)
                    if (exists(key + "_" + i)) return key + "_" + i;
            return key;
        }

        internal static string Talent(string key, bool displayLevel, int level, Func<string, bool> exists)
        {
            if (displayLevel)
            {
                string ranked = key + "_" + Rank(key, level);
                if (exists(ranked) || !exists(key)) return ranked;
                return key;
            }
            if (exists(key)) return key;
            string variant = key + "_" + level;
            return exists(variant) ? variant : key;
        }
    }
}
