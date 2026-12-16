using System;
using System.Collections.Generic;
using System.IO;

namespace CricketArena
{
    /// <summary>
    /// 词条预设与编号存档位（4.23.21）。
    /// 预设只接管「词条」相关的部分：词条清单、自带词条的开关、以及这些词条的条件。
    /// 存档位存整套人物配置（天赋 / 武学 / 装备 / 助战 / 词条 / 数值），最多 12 个槽。
    /// </summary>
    public static partial class ArenaData
    {
        public const int SlotCount = 12;
        public const int MaxPresets = 40;

        public class SpecialPreset
        {
            public string Name = "";
            public List<string> Specials = new List<string>();
            public List<string> Disabled = new List<string>();
            public List<SavedEntry> Triggers = new List<SavedEntry>();
            public List<SavedEntry> Expires = new List<SavedEntry>();
            public List<string> Foes = new List<string>();
        }

        public static readonly List<SpecialPreset> SpecialPresets = new List<SpecialPreset>();
        public static readonly SavedBuild[] SlotBuilds = new SavedBuild[SlotCount];

        private static bool _presetLoaded;
        private static bool _presetLoadFailed;
        private static bool _slotLoaded;
        private static bool _slotLoadFailed;

        public static string PresetsPath
        {
            get { return Path.Combine(Plugin.DataDir, "special_presets.txt"); }
        }

        public static string SlotsPath
        {
            get { return Path.Combine(Plugin.DataDir, "slots.txt"); }
        }

        /// <summary>首次访问时读盘（读失败只记日志，不抛到界面）。</summary>
        public static void EnsurePresetStore()
        {
            if (!_presetLoaded)
            {
                _presetLoaded = true;
                LoadPresets();
            }
            if (!_slotLoaded)
            {
                _slotLoaded = true;
                LoadSlots();
            }
        }

        private static List<string> SplitKeys(string s)
        {
            var r = new List<string>();
            foreach (var p in (s ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string k = p.Trim();
                if (k.Length > 0) r.Add(k);
            }
            return r;
        }

        // ---------------- 词条预设 ----------------

        public static SpecialPreset CapturePreset(FighterBuild build, string name)
        {
            if (build == null) return null;
            string nm = (name ?? "").Trim();
            if (nm.Length == 0) return null;
            if (nm.Length > 24) nm = nm.Substring(0, 24);
            var p = new SpecialPreset { Name = nm };
            p.Specials.AddRange(build.Specials);
            p.Disabled.AddRange(build.DisabledSpecials);
            // 条件只带走「本次选中的词条」的：角色自带词条的条件属于角色，不该跟着预设跑到别人身上
            foreach (var kv in build.SpecialTriggers)
                if (!string.IsNullOrEmpty(kv.Key) && build.Specials.Contains(kv.Key))
                    p.Triggers.Add(new SavedEntry { key = kv.Key, text = kv.Value });
            foreach (var kv in build.SpecialExpires)
                if (!string.IsNullOrEmpty(kv.Key) && build.Specials.Contains(kv.Key))
                    p.Expires.Add(new SavedEntry { key = kv.Key, text = kv.Value });
            // 4.23.64：「对对方」标记也要跟着预设走，否则一存一取就丢了。
            if (build.SpecialFoe != null)
                foreach (var k in build.SpecialFoe)
                    if (!string.IsNullOrEmpty(k) && build.Specials.Contains(k)) p.Foes.Add(k);
                {
                }
            return p;
        }

        public static void ApplyPreset(SpecialPreset p, FighterBuild build)
        {
            if (p == null || build == null) return;
            // 只清预设接管的 key，角色自带词条的条件与开关保持原样
            foreach (var k in build.Specials)
            {
                build.SpecialTriggers.Remove(k);
                build.SpecialExpires.Remove(k);
                build.SpecialFoe.Remove(k);
            }
            build.Specials.Clear();
            foreach (var k in p.Specials)
                if (!string.IsNullOrEmpty(k)) build.Specials.Add(k);
            while (build.Specials.Count > ArenaRuntime.MaxSpecials)
                build.Specials.RemoveAt(build.Specials.Count - 1);
            build.DisabledSpecials.Clear();
            foreach (var k in p.Disabled)
                if (!string.IsNullOrEmpty(k) && !build.DisabledSpecials.Contains(k)) build.DisabledSpecials.Add(k);
            foreach (var e in p.Triggers)
                if (e != null && !string.IsNullOrEmpty(e.key)) build.SpecialTriggers[e.key] = e.text ?? "";
            foreach (var e in p.Expires)
                if (e != null && !string.IsNullOrEmpty(e.key)) build.SpecialExpires[e.key] = e.text ?? "";
            foreach (var k in p.Foes)
                if (!string.IsNullOrEmpty(k) && build.Specials.Contains(k)) build.SpecialFoe.Add(k);
        }

        public static bool SavePreset(FighterBuild build, string name)
        {
            if (build == null) return false;
            EnsurePresetStore();
            var p = CapturePreset(build, name);
            if (p == null) return false;
            int idx = SpecialPresets.FindIndex(x => x != null && x.Name == p.Name);
            SpecialPreset prev = idx >= 0 ? SpecialPresets[idx] : null;
            if (idx >= 0) SpecialPresets[idx] = p;
            else
            {
                if (SpecialPresets.Count >= MaxPresets) return false;
                SpecialPresets.Add(p);
            }
            // 4.23.94：写盘失败就回滚内存，别让界面报「已保存」而磁盘没有。
            if (!PersistPresets())
            {
                if (idx >= 0) SpecialPresets[idx] = prev;
                else SpecialPresets.Remove(p);
                return false;
            }
            return true;
        }

        public static bool DeletePreset(string name)
        {
            EnsurePresetStore();
            int idx = SpecialPresets.FindIndex(x => x != null && x.Name == name);
            if (idx < 0) return false;
            SpecialPreset prev = SpecialPresets[idx];
            SpecialPresets.RemoveAt(idx);
            if (!PersistPresets())
            {
                SpecialPresets.Insert(idx, prev);
                return false;
            }
            return true;
        }

        private static void LoadPresets()
        {
            var loaded = new List<SpecialPreset>();
            try
            {
                string path = PresetsPath;
                if (!File.Exists(path)) return;
                int dropped = 0;
                foreach (var raw in File.ReadAllLines(path))
                {
                    if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#")) continue;
                    var f = raw.Split('|');
                    if (f.Length < 5) { dropped++; continue; }
                    var p = new SpecialPreset
                    {
                        Name = Dec(f[0]),
                        Triggers = ParseText(f[1]),
                        Expires = ParseText(f[2]),
                        Specials = SplitKeys(f[3]),
                        Disabled = SplitKeys(f[4]),
                        Foes = f.Length > 5 ? SplitKeys(f[5]) : new List<string>(),
                    };
                    if (!string.IsNullOrEmpty(p.Name)) loaded.Add(p);
                    else dropped++;
                }
                SpecialPresets.Clear();
                SpecialPresets.AddRange(loaded);
                if (dropped > 0)
                {
                    _presetLoadFailed = true;
                    Plugin.Log.LogError("[preset] " + dropped + " 条预设无法解析，已备份原文件、本次不覆盖");
                    BackupBrokenFile(PresetsPath, dropped + " 条无法解析");
                }
                Plugin.Log.LogInfo("[preset] loaded " + SpecialPresets.Count + " presets");
            }
            catch (Exception e)
            {
                _presetLoadFailed = true;
                Plugin.Log.LogWarning("[preset] load failed " + e.Message);
            }
        }

        public static bool PersistPresets()
        {
            try
            {
                if (_presetLoadFailed)
                {
                    Plugin.Log.LogWarning("[preset] 读取失败过，为保护原文件暂不写盘");
                    return false;
                }
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("#v=1");
                foreach (var p in SpecialPresets)
                {
                    if (p == null || string.IsNullOrEmpty(p.Name)) continue;
                    sb.AppendLine(string.Join("|", new[] {
                        Enc(p.Name), EntriesText(p.Triggers), EntriesText(p.Expires),
                        string.Join(";", p.Specials), string.Join(";", p.Disabled), string.Join(";", p.Foes),
                    }));
                }
                string path = PresetsPath;
                string text = sb.ToString();
                if (File.Exists(path) && File.ReadAllText(path) == text) return true;
                WriteFileAtomic(path, text);
                Plugin.Log.LogInfo("[preset] persisted " + SpecialPresets.Count + " presets");
                return true;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[preset] write failed " + e.Message); return false; }
        }

        // ---------------- 编号存档位 ----------------

        public static bool SaveSlot(int index, FighterBuild build)
        {
            if (build == null || index < 0 || index >= SlotCount) return false;
            EnsurePresetStore();
            SavedBuild prev = SlotBuilds[index];
            SlotBuilds[index] = ToSaved(build, "槽 " + (index + 1));
            if (!PersistSlots())
            {
                SlotBuilds[index] = prev;
                return false;
            }
            return true;
        }

        public static FighterBuild LoadSlot(int index)
        {
            EnsurePresetStore();
            if (index < 0 || index >= SlotCount) return null;
            var sb = SlotBuilds[index];
            if (sb == null) return null;
            try { return BuildFromSaved(sb); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[slot] load failed " + e.Message);
                return null;
            }
        }

        public static bool ClearSlot(int index)
        {
            EnsurePresetStore();
            if (index < 0 || index >= SlotCount) return false;
            SavedBuild prev = SlotBuilds[index];
            SlotBuilds[index] = null;
            if (!PersistSlots())
            {
                SlotBuilds[index] = prev;
                return false;
            }
            return true;
        }

        private static void LoadSlots()
        {
            for (int i = 0; i < SlotCount; i++) SlotBuilds[i] = null;
            try
            {
                string path = SlotsPath;
                if (!File.Exists(path)) return;
                // 4.23.94：写端（PersistSlots）对空槽写的是空行，读端必须让空行占掉一个槽号。
                // 以前空行被 continue 跳过且不推进 i2，导致空槽后面的槽整体前移（槽 3 读进槽 1），存回去就错位了。
                int i2 = 0;
                int dropped = 0;
                foreach (var raw in File.ReadAllLines(path))
                {
                    if (raw.StartsWith("#")) continue;
                    if (i2 >= SlotCount) break;
                    if (string.IsNullOrWhiteSpace(raw)) { i2++; continue; }   // 空行 = 空槽占位
                    SavedBuild parsed = null;
                    try { parsed = ParseSavedLine(raw); }
                    catch (Exception e) { Plugin.Log.LogWarning("[slot] parse failed " + e.Message); }
                    if (parsed == null) dropped++; else SlotBuilds[i2] = parsed;
                    i2++;
                }
                if (dropped > 0)
                {
                    _slotLoadFailed = true;
                    Plugin.Log.LogError("[slot] " + dropped + " 个存档位无法解析，已备份原文件、本次不覆盖");
                    BackupBrokenFile(path, dropped + " 个存档位无法解析");
                }
                Plugin.Log.LogInfo("[slot] loaded");
            }
            catch (Exception e)
            {
                _slotLoadFailed = true;
                Plugin.Log.LogWarning("[slot] load failed " + e.Message);
            }
        }

        // ---------------- 连战整队存档位（4.29.2） ----------------

        /// <summary>连战整队存档位：每个槽存一队人，每人一条配置行（和联机同步名单用的是同一种行格式）。</summary>
        private static readonly List<string>[] SquadLines = new List<string>[SlotCount];
        private static bool _squadLoaded;
        private static bool _squadWriteBlocked;
        private const char SquadSep = '\u0001';

        public static string SquadSlotsPath
        {
            get { return Path.Combine(Plugin.DataDir, "squad_slots.txt"); }
        }

        private static void EnsureSquadStore()
        {
            if (_squadLoaded) return;
            _squadLoaded = true;
            LoadSquadSlots();
        }

        public static bool HasSquadSlot(int index)
        {
            EnsureSquadStore();
            return index >= 0 && index < SlotCount && SquadLines[index] != null && SquadLines[index].Count > 0;
        }

        public static int SquadSlotCount(int index)
        {
            EnsureSquadStore();
            if (index < 0 || index >= SlotCount || SquadLines[index] == null) return 0;
            return SquadLines[index].Count;
        }

        /// <summary>槽位里那一队人（读不出来时返回空表）。</summary>
        public static List<FighterBuild> LoadSquadSlot(int index)
        {
            EnsureSquadStore();
            var list = new List<FighterBuild>();
            if (index < 0 || index >= SlotCount || SquadLines[index] == null) return list;
            foreach (var line in SquadLines[index])
            {
                try
                {
                    var b = BuildFromLine(line);
                    if (b != null) list.Add(b);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[slot] squad member failed " + e.Message); }
            }
            return list;
        }

        public static bool SaveSquadSlot(int index, List<FighterBuild> squad)
        {
            if (index < 0 || index >= SlotCount || squad == null) return false;
            EnsureSquadStore();
            var lines = new List<string>();
            foreach (var b in squad)
            {
                if (b == null) continue;
                try
                {
                    string line = BuildToLine(b);
                    if (!string.IsNullOrEmpty(line)) lines.Add(line);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[slot] squad save failed " + e.Message); }
            }
            if (lines.Count == 0) return false;
            var prev = SquadLines[index];
            SquadLines[index] = lines;
            if (!PersistSquadSlots()) { SquadLines[index] = prev; return false; }
            return true;
        }

        public static bool ClearSquadSlot(int index)
        {
            EnsureSquadStore();
            if (index < 0 || index >= SlotCount) return false;
            var prev = SquadLines[index];
            SquadLines[index] = null;
            if (!PersistSquadSlots()) { SquadLines[index] = prev; return false; }
            return true;
        }

        public static string SquadSlotSummary(int index)
        {
            EnsureSquadStore();
            if (index < 0 || index >= SlotCount || SquadLines[index] == null || SquadLines[index].Count == 0) return "（空）";
            var names = new List<string>();
            foreach (var line in SquadLines[index])
            {
                string nm = "";
                try
                {
                    var b = BuildFromLine(line);
                    if (b != null) nm = b.DisplayName ?? b.CharId ?? "";
                }
                catch { }
                names.Add(string.IsNullOrEmpty(nm) ? "?" : nm);
                if (names.Count >= 4) break;
            }
            string joined = string.Join(" / ", names.ToArray());
            if (SquadLines[index].Count > names.Count) joined += " …";
            return "整队 " + SquadLines[index].Count + " 人：" + joined;
        }

        private static void LoadSquadSlots()
        {
            for (int i = 0; i < SlotCount; i++) SquadLines[i] = null;
            try
            {
                string path = SquadSlotsPath;
                if (!File.Exists(path)) return;
                int i2 = 0;
                foreach (var raw in File.ReadAllLines(path))
                {
                    if (raw.StartsWith("#")) continue;
                    if (i2 >= SlotCount) break;
                    if (string.IsNullOrWhiteSpace(raw)) { i2++; continue; }
                    var list = new List<string>();
                    foreach (var one in raw.Split(SquadSep))
                    {
                        string t = (one ?? "").Trim();
                        if (t.Length > 0) list.Add(t);
                    }
                    SquadLines[i2] = list.Count > 0 ? list : null;
                    i2++;
                }
                Plugin.Log.LogInfo("[slot] squad slots loaded");
            }
            catch (Exception e)
            {
                _squadWriteBlocked = true;
                Plugin.Log.LogWarning("[slot] squad load failed " + e.Message);
            }
        }

        public static bool PersistSquadSlots()
        {
            try
            {
                if (_squadWriteBlocked)
                {
                    Plugin.Log.LogWarning("[slot] 连战存档位读取失败过，为保护原文件暂不写盘");
                    return false;
                }
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("#v=1");
                for (int i = 0; i < SlotCount; i++)
                {
                    var l = SquadLines[i];
                    if (l == null || l.Count == 0) { sb.AppendLine(""); continue; }
                    sb.AppendLine(string.Join(SquadSep.ToString(), l.ToArray()));
                }
                string path = SquadSlotsPath;
                string text = sb.ToString();
                if (File.Exists(path) && File.ReadAllText(path) == text) return true;
                WriteFileAtomic(path, text);
                return true;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[slot] squad write failed " + e.Message); return false; }
        }

        public static bool PersistSlots()
        {
            try
            {
                if (_slotLoadFailed)
                {
                    Plugin.Log.LogWarning("[slot] 读取失败过，为保护原文件暂不写盘");
                    return false;
                }
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("#v=1");
                for (int i = 0; i < SlotCount; i++)
                {
                    var b = SlotBuilds[i];
                    sb.AppendLine(b == null ? "" : SavedLine(b));
                }
                string path = SlotsPath;
                string text = sb.ToString();
                if (File.Exists(path) && File.ReadAllText(path) == text) return true;
                WriteFileAtomic(path, text);
                return true;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[slot] write failed " + e.Message); return false; }
        }
    }
}
