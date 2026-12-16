using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 锦标赛「转盘抽人」：手动点选、随机填充之外的第三种选人方式。
    /// 4.23.41 起转盘是透明圆盘（不会再有个跟着转的黑色方块），并且支持保存多个「方案」；
    /// 方案里既能放普通角色，也能放「保存的人物配置」（武学 / 装备 / 数值 / 词条一起带上场）。
    /// 抽中的人写进「目标位置」（默认从第 1 位开始依次往后填），抽完自动跳到下一位。
    /// </summary>
    public partial class ArenaOverlay
    {

        private class WheelScheme
        {
            public string Name = "";
            public readonly List<string> Entries = new List<string>();
        }


        private static bool _wheelOpen;
        private static Texture2D _wheelTex;
        private static string _wheelTexKey;
        private static Texture2D _wheelPointer;

        private static readonly List<WheelItem> _wheelRows = new List<WheelItem>();
        private static readonly List<WheelScheme> _wheelSchemes = new List<WheelScheme>();
        private static int _wheelScheme = -1;   // -1 = 全部角色（不吃方案）
        private static int _wheelTab;            // 0 = 角色，1 = 保存的人物配置
        private static bool _wheelSchemesLoaded;
        private static string _wheelSchemeNameText = "";
        private static int _wheelSchemePage;
        private static readonly Dictionary<string, string> _wheelAlias = new Dictionary<string, string>();
        private static bool _wheelAliasLoaded;
        private static string _wheelRenameEntry;
        private static string _wheelRenameText = "";
        private static bool _wheelShowAll;        // 方案模式下：false = 只看方案里已选的人，true = 列出全部候选
        // 4.23.72：名单显示顺序 —— 已经抽进赛程的人排在前面（按队伍 / 位次升序），没抽的排在后面。
        private static readonly List<WheelItem> _wheelView = new List<WheelItem>();
        private static int _wheelViewSplit;
        // 4.23.77：方案里的「加入 / 移出」只改内存，要写盘必须点「保存方案」；直接关窗就还原。
        private static bool _wheelSchemeDirty;
        // 4.23.78：编队视图 —— 按位次 / 队伍列出整个赛程，空位也能直接当抽签目标。
        private static bool _wheelLineup;

        public static bool WheelOpen { get { return _wheelOpen; } }

        private static string WheelSchemePath
        {
            get { return Path.Combine(Plugin.DataDir, "wheel_schemes.txt"); }
        }

        private static string WheelAliasPath
        {
            get { return Path.Combine(Plugin.DataDir, "wheel_alias.txt"); }
        }

        /// <summary>4.23.43：把名字里的制表符 / 逗号 / 换行压成空格，并截到 max 个字。</summary>
        private static string WheelCleanName(string raw, int max)
        {
            if (raw == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char ch in raw)
            {
                if (ch == 0x09 || ch == 0x0A || ch == 0x0D || ch == 0x2C) sb.Append(" ");
                else sb.Append(ch);
            }
            string s = sb.ToString().Trim();
            if (s.Length > max) s = s.Substring(0, max);
            return s;
        }

        /// <summary>4.23.43：改方案名（空名 = 原名，重名自动补 2）。</summary>
        private static void RenameWheelScheme(string raw)
        {
            var sc = CurrentWheelScheme();
            if (sc == null) return;
            string nm = WheelCleanName(raw, 12);
            if (nm.Length == 0) nm = sc.Name;
            foreach (var other in _wheelSchemes)
            {
                if (other == sc) continue;
                if (other.Name == nm) { nm = nm + "2"; break; }
            }
            sc.Name = nm;
            _wheelSchemeNameText = nm;
            SaveWheelSchemes(true);
            ArenaRuntime.ConfigStatus = "\u2060转盘方案已改名为「" + nm + "」";
            Plugin.Log.LogInfo("[tour] wheel scheme renamed " + nm);
        }

        private static void EnsureWheelAlias()
        {
            if (_wheelAliasLoaded) return;
            _wheelAliasLoaded = true;
            try
            {
                if (!File.Exists(WheelAliasPath)) return;
                foreach (var raw in File.ReadAllLines(WheelAliasPath))
                {
                    if (string.IsNullOrEmpty(raw)) continue;
                    int t = raw.IndexOf((char)9);
                    if (t <= 0) continue;
                    string k = raw.Substring(0, t).Trim();
                    string v = raw.Substring(t + 1).Trim();
                    if (k.Length > 0 && v.Length > 0) _wheelAlias[k] = v;
                }
                Plugin.Log.LogInfo("[tour] wheel aliases loaded " + _wheelAlias.Count);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[tour] 读取转盘改名失败：" + e.Message);
            }
        }

        private static void SaveWheelAlias()
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (var kv in _wheelAlias)
                    sb.Append(kv.Key).Append((char)9).Append(kv.Value).Append((char)10);
                File.WriteAllText(WheelAliasPath, sb.ToString(), new System.Text.UTF8Encoding(false));
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[tour] 保存转盘改名失败：" + e.Message);
            }
        }

        private static string WheelAliasOf(string entry)
        {
            if (string.IsNullOrEmpty(entry)) return "";
            EnsureWheelAlias();
            string v;
            return _wheelAlias.TryGetValue(entry, out v) ? v : "";
        }

        private static string WheelLabelWithAlias(string entry, string baseLabel)
        {
            string a = WheelAliasOf(entry);
            return string.IsNullOrEmpty(a) ? baseLabel : a;
        }

        /// <summary>4.23.43：给转盘上的某个人起显示名（空 = 还原）。</summary>
        private static void SetWheelAlias(string entry, string raw)
        {
            if (string.IsNullOrEmpty(entry)) return;
            EnsureWheelAlias();
            string nm = WheelCleanName(raw, 12);
            if (nm.Length == 0) _wheelAlias.Remove(entry);
            else _wheelAlias[entry] = nm;
            SaveWheelAlias();
            _wheelRenameEntry = null;
            RefreshWheelPool();
            ArenaRuntime.ConfigStatus = "\u2060转盘：" + (nm.Length == 0 ? "已还原原名" : "已改名为「" + nm + "」");
            Plugin.Log.LogInfo("[tour] wheel alias " + entry + " = " + nm);
        }

        private static string WheelEntryLabel(string entry)
        {
            var it = ResolveWheelEntry(entry);
            return it != null ? WheelShown(it) : entry;
        }

        /// <summary>4.23.49：配置在名单／转盘上只显示自定义名（没有自定义名就用配置名），不再拼「角色名 · 配置名」。</summary>
        private static string WheelBuildDisplay(SavedBuild sb, CharacterInfo ch)
        {
            if (sb == null) return "";
            if (!string.IsNullOrEmpty(sb.DisplayName)) return sb.DisplayName;
            if (!string.IsNullOrEmpty(sb.Name)) return sb.Name;
            return ch != null ? ch.Name : sb.CharId;
        }

        /// <summary>4.23.49：真正显示出来的名字 —— 先取 Show（自定义名），再叠玩家在转盘里起的别名。</summary>
        private static string WheelShown(WheelItem it)
        {
            if (it == null) return "";
            string s = string.IsNullOrEmpty(it.Show) ? it.Label : it.Show;
            return WheelLabelWithAlias(WheelEntryOf(it), s);
        }

        // ───────────────────────── 方案读写 ─────────────────────────

        private static void EnsureWheelSchemes()
        {
            if (_wheelSchemesLoaded) return;
            _wheelSchemesLoaded = true;
            try
            {
                if (!File.Exists(WheelSchemePath)) return;
                foreach (var raw in File.ReadAllLines(WheelSchemePath))
                {
                    if (string.IsNullOrEmpty(raw)) continue;
                    var parts = raw.Split('\t');
                    var name = parts[0].Trim();
                    if (name.Length == 0) continue;
                    var sc = new WheelScheme { Name = name };
                    if (parts.Length > 1)
                    {
                        foreach (var e in parts[1].Split(','))
                        {
                            var v = e.Trim();
                            if (v.Length > 0 && !sc.Entries.Contains(v)) sc.Entries.Add(v);
                        }
                    }
                    _wheelSchemes.Add(sc);
                }
                Plugin.Log.LogInfo("[tour] wheel schemes loaded " + _wheelSchemes.Count);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[tour] 读取转盘方案失败：" + e.Message);
            }
        }

        private static void SaveWheelSchemes(bool quiet)
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (var sc in _wheelSchemes)
                {
                    sb.Append(sc.Name).Append('\t');
                    for (int i = 0; i < sc.Entries.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        sb.Append(sc.Entries[i]);
                    }
                    sb.Append('\n');
                }
                File.WriteAllText(WheelSchemePath, sb.ToString(), new System.Text.UTF8Encoding(false));
                _wheelSchemeDirty = false;
                if (!quiet) ArenaRuntime.ConfigStatus = "\u2060转盘方案已保存（" + _wheelSchemes.Count + " 个）";
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[tour] 保存转盘方案失败：" + e.Message);
            }
        }

        /// <summary>4.23.77：从文件重读方案，丢掉内存里没保存的「加入 / 移出」。</summary>
        private static void ReloadWheelSchemes()
        {
            _wheelSchemes.Clear();
            try
            {
                if (File.Exists(WheelSchemePath))
                {
                    foreach (var raw in File.ReadAllLines(WheelSchemePath))
                    {
                        if (string.IsNullOrEmpty(raw)) continue;
                        var parts = raw.Split('\t');
                        var name = parts[0].Trim();
                        if (name.Length == 0) continue;
                        var sc0 = new WheelScheme { Name = name };
                        if (parts.Length > 1)
                        {
                            foreach (var e in parts[1].Split(','))
                            {
                                var v = e.Trim();
                                if (v.Length > 0 && !sc0.Entries.Contains(v)) sc0.Entries.Add(v);
                            }
                        }
                        _wheelSchemes.Add(sc0);
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[tour] 重新读取转盘方案失败：" + e.Message);
            }
            _wheelSchemesLoaded = true;
            _wheelSchemeDirty = false;
            if (_wheelScheme >= _wheelSchemes.Count) _wheelScheme = _wheelSchemes.Count - 1;
            var cur = CurrentWheelScheme();
            _wheelSchemeNameText = cur != null ? cur.Name : "";
            Plugin.Log.LogInfo("[tour] wheel schemes reloaded " + _wheelSchemes.Count);
        }

        private static WheelScheme CurrentWheelScheme()
        {
            EnsureWheelSchemes();
            if (_wheelScheme < 0 || _wheelScheme >= _wheelSchemes.Count) return null;
            return _wheelSchemes[_wheelScheme];
        }

        private static void NewWheelScheme()
        {
            EnsureWheelSchemes();
            _wheelSchemes.Add(new WheelScheme { Name = "方案" + (_wheelSchemes.Count + 1) });
            _wheelScheme = _wheelSchemes.Count - 1;
            _wheelSchemeNameText = _wheelSchemes[_wheelScheme].Name;
            _wheelShowAll = false;
            SaveWheelSchemes(true);
            RefreshWheelPool();
            ArenaRuntime.ConfigStatus = "\u2060已新建转盘方案「" + _wheelSchemes[_wheelScheme].Name + "」，在右侧点「加入」挑人";
        }

        private static void DeleteWheelScheme()
        {
            if (_wheelScheme < 0 || _wheelScheme >= _wheelSchemes.Count) return;
            string nm = _wheelSchemes[_wheelScheme].Name;
            _wheelSchemes.RemoveAt(_wheelScheme);
            _wheelScheme = _wheelSchemes.Count > 0 ? Mathf.Min(_wheelScheme, _wheelSchemes.Count - 1) : -1;
            SaveWheelSchemes(true);
            RefreshWheelPool();
            ArenaRuntime.ConfigStatus = "\u2060已删除转盘方案「" + nm + "」";
        }

        // ───────────────────────── 候选池 ─────────────────────────

        private static bool WheelEligible(CharacterInfo c)
        {
            if (c == null || c.VariantIndex != 0 || c.IsPlayerAsset) return false;
            if (string.IsNullOrEmpty(c.Key) || c.Key == ArenaData.PlayerKey) return false;
            return true;
        }

        /// <summary>4.23.52：转盘的「配置」列表里不放主角（赵活）——主角只能站左侧，抽到也没意义。</summary>
        private static bool WheelBuildEligible(SavedBuild sb)
        {
            if (sb == null || string.IsNullOrEmpty(sb.Name)) return false;
            if (!string.IsNullOrEmpty(ArenaData.PlayerKey) && sb.CharId == ArenaData.PlayerKey) return false;
            return true;
        }

        private static WheelItem ResolveWheelEntry(string entry)
        {
            if (string.IsNullOrEmpty(entry)) return null;
            if (entry.StartsWith("b:", StringComparison.Ordinal))
            {
                string nm = entry.Substring(2);
                int idx = ArenaData.SavedBuilds.FindIndex(x => x != null && x.Name == nm);
                if (idx < 0) return null;
                var sb = ArenaData.SavedBuilds[idx];
                if (!WheelBuildEligible(sb)) return null;
                var ch = ArenaData.GetCharacter(sb.CharId);
                if (ch == null) return null;
                return new WheelItem { IsBuild = true, Key = nm, Label = WheelBuildLabel(sb, ch), Show = WheelBuildDisplay(sb, ch), Char = ch, SavedIndex = idx };
            }
            string key = entry.StartsWith("c:", StringComparison.Ordinal) ? entry.Substring(2) : entry;
            var c = ArenaData.GetCharacter(key);
            if (c == null) return null;
            return new WheelItem { IsBuild = false, Key = key, Label = c.Name, Show = c.Name, Char = c };
        }

        private static string WheelBuildLabel(SavedBuild sb, CharacterInfo ch)
        {
            if (sb == null) return "";
            if (!string.IsNullOrEmpty(sb.DisplayName)) return sb.DisplayName;
            return (ch != null ? ch.Name : sb.CharId) + " · " + sb.Name;
        }


        private static void RefreshWheelPool()
        {
            if (_wheelSpinning)
            {
                CancelWheelSpin();
                _wheelResult = "候选名单已刷新，本次抽取已取消";
            }
            _wheelPool.Clear();
            try
            {
                var sc = CurrentWheelScheme();
                if (sc != null)
                {
                    foreach (var e in sc.Entries)
                    {
                        var it = ResolveWheelEntry(e);
                        if (it != null) _wheelPool.Add(it);
                    }
                }
                else if (_wheelTab == 1)
                {
                    for (int i = 0; i < ArenaData.SavedBuilds.Count; i++)
                    {
                        var sb = ArenaData.SavedBuilds[i];
                        if (!WheelBuildEligible(sb)) continue;
                        var ch = ArenaData.GetCharacter(sb.CharId);
                        if (ch == null) continue;
                        _wheelPool.Add(new WheelItem { IsBuild = true, Key = sb.Name, Label = WheelBuildLabel(sb, ch), Show = WheelBuildDisplay(sb, ch), Char = ch, SavedIndex = i });
                    }
                }
                else
                {
                    foreach (var c in ArenaData.Characters)
                    {
                        if (!WheelEligible(c)) continue;
                        _wheelPool.Add(new WheelItem { IsBuild = false, Key = c.Key, Label = c.Name, Show = c.Name, Char = c });
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[tour] 刷新转盘候选失败：" + e.Message);
            }
            try { _wheelPool.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.Ordinal)); } catch { }
            _wheelTexKey = null;
            _wheelLastPick = -1;
        }

        private static void FillWheelRows()
        {
            _wheelRows.Clear();
            try
            {
                // 4.23.52：选中方案时，名单默认只列这个方案里已经选好的人（顺序与存盘一致）
                var sc = CurrentWheelScheme();
                if (sc != null && !_wheelShowAll)
                {
                    foreach (var e in sc.Entries)
                    {
                        var it = ResolveWheelEntry(e);
                        if (it != null) _wheelRows.Add(it);
                    }
                    return;
                }
                if (_wheelTab == 1)
                {
                    for (int i = 0; i < ArenaData.SavedBuilds.Count; i++)
                    {
                        var sb = ArenaData.SavedBuilds[i];
                        if (!WheelBuildEligible(sb)) continue;
                        var ch = ArenaData.GetCharacter(sb.CharId);
                        if (ch == null) continue;
                        _wheelRows.Add(new WheelItem { IsBuild = true, Key = sb.Name, Label = WheelBuildLabel(sb, ch), Show = WheelBuildDisplay(sb, ch), Char = ch, SavedIndex = i });
                    }
                }
                else
                {
                    foreach (var c in ArenaData.Characters)
                    {
                        if (!WheelEligible(c)) continue;
                        _wheelRows.Add(new WheelItem { IsBuild = false, Key = c.Key, Label = c.Name, Show = c.Name, Char = c });
                    }
                }
            }
            catch { }
            try { _wheelRows.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.Ordinal)); } catch { }
        }

        /// <summary>
        /// 4.23.72：把名单排成「已经抽进赛程的人在前（按队伍 / 位次升序）+ 还没抽的人在后」。
        /// 只改显示顺序，不动 _wheelRows，也不影响转盘候选池与抽签结果。
        /// </summary>
        private static void BuildWheelView()
        {
            _wheelView.Clear();
            _wheelViewSplit = 0;
            int n = _wheelRows.Count;
            if (n == 0) return;
            try
            {
                int[] used = new int[n];
                var placed = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    used[i] = WheelUsedSlot(_wheelRows[i]);
                    if (used[i] >= 0) placed.Add(i);
                }
                if (placed.Count == 0)
                {
                    for (int i = 0; i < n; i++) _wheelView.Add(_wheelRows[i]);
                    return;
                }
                placed.Sort(delegate (int a, int b)
                {
                    int c = used[a].CompareTo(used[b]);
                    return c != 0 ? c : a.CompareTo(b);
                });
                for (int k = 0; k < placed.Count; k++) _wheelView.Add(_wheelRows[placed[k]]);
                for (int i = 0; i < n; i++) if (used[i] < 0) _wheelView.Add(_wheelRows[i]);
                _wheelViewSplit = placed.Count;
            }
            catch
            {
                _wheelView.Clear();
                _wheelViewSplit = 0;
                _wheelView.AddRange(_wheelRows);
            }
        }


        private static void ToggleWheelEntry(WheelItem it)
        {
            var sc = CurrentWheelScheme();
            if (sc == null || it == null) return;
            string e = WheelEntryOf(it);
            if (sc.Entries.Contains(e)) sc.Entries.Remove(e);
            else sc.Entries.Add(e);
            // 4.23.77：只改内存，不立刻落盘 —— 没点「保存方案」就关窗，会还原成上次保存的样子。
            _wheelSchemeDirty = true;
            RefreshWheelPool();
            ArenaRuntime.ConfigStatus = "\u2060方案已修改（还没保存）：点「保存方案」写入文件；直接关窗会还原";
        }

        /// <summary>这个人已经在赛程第几位（-1 = 还不在）。</summary>
        private static int WheelUsedSlot(WheelItem it)
        {
            if (it == null) return -1;
            try
            {
                if (ArenaRuntime.SquadMode && ArenaRuntime.TournamentSetupTeams != null)
                {
                    for (int ti = 0; ti < ArenaRuntime.TournamentSetupTeams.Count; ti++)
                    {
                        var team = ArenaRuntime.TournamentSetupTeams[ti];
                        if (team == null) continue;
                        foreach (var tb in team)
                        {
                            if (tb == null) continue;
                            if (it.IsBuild)
                            {
                                if (!string.IsNullOrEmpty(tb.DisplayName)
                                    && (tb.DisplayName == it.Label || tb.DisplayName == it.Key)) return ti;
                            }
                            else if (tb.CharId == it.Key) return ti;
                        }
                    }
                    return -1;
                }
                for (int i = 0; i < ArenaRuntime.TournamentSetup.Count; i++)
                {
                    if (it.IsBuild)
                    {
                        var b = i < ArenaRuntime.TournamentSetupBuilds.Count ? ArenaRuntime.TournamentSetupBuilds[i] : null;
                        if (b != null && !string.IsNullOrEmpty(b.DisplayName)
                            && (b.DisplayName == it.Label || b.DisplayName == it.Key)) return i;
                    }
                    else
                    {
                        var c = ArenaRuntime.TournamentSetup[i];
                        if (c != null && c.Key == it.Key) return i;
                    }
                }
            }
            catch { }
            return -1;
        }

        // ───────────────────────── 开关与旋转 ─────────────────────────

        private static void OpenTournamentWheel()
        {
            EnsureWheelSchemes();
            // 4.23.77：上次没保存的改动在这里丢掉，重新进窗口看到的一定是文件里的样子。
            if (_wheelSchemeDirty) ReloadWheelSchemes();
            _wheelSchemeNameText = CurrentWheelScheme() != null ? CurrentWheelScheme().Name : "";
            _wheelOpen = true;
            _wheelUndo = null;
            _wheelSpinning = false;
            _wheelAngle = 0f;
            _wheelPick = -1;
            _wheelResult = "";
            _wheelScroll = Vector2.zero;
            if (_wheelSlot < 0 || _wheelSlot >= ArenaRuntime.TournamentSetup.Count) _wheelSlot = 0;
            RefreshWheelPool();
            Plugin.Log.LogInfo("[tour] wheel open, pool=" + _wheelPool.Count + " schemes=" + _wheelSchemes.Count + " slot=" + _wheelSlot);
        }

        private static void CloseTournamentWheel()
        {
            // 4.23.77：没点「保存方案」就关窗 = 放弃这次「加入 / 移出」，还原成文件里的方案。
            if (_wheelSchemeDirty)
            {
                ReloadWheelSchemes();
                RefreshWheelPool();
                ArenaRuntime.ConfigStatus = "\u2060方案没保存，已还原成上次保存的样子";
                Plugin.Log.LogInfo("[tour] wheel scheme revert (unsaved edits dropped)");
            }
            _wheelOpen = false;
            _wheelUndo = null;
            CancelWheelSpin();
        }


        // ───────────────────────── 贴图 ─────────────────────────

        /// <summary>整张饼图：圆外 alpha=0，所以旋转时不会出现方形黑底。</summary>
        /// <summary>4.23.47：饼图按「视觉格」画（人少时一人一格，人多时最多 12 格）。
        /// 以前人一多就变成一百多条发丝细线，转起来会叠成频闪 / 倒转的错觉，看着像动画坏了。
        /// 圆外 alpha=0，所以旋转时不会出现方形黑底。</summary>
        private static Texture2D WheelTexture()
        {
            int n = Mathf.Max(1, _wheelPool.Count);
            int vis = WheelVisualSlices(n);
            int hi = WheelHighlightSlice(n, vis);
            string key = "v" + vis + "h" + hi;
            if (_wheelTex != null && _wheelTexKey == key) return _wheelTex;
            const int size = 384;
            if (_wheelTex == null || _wheelTex.width != size)
                _wheelTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 c1 = new Color32(233, 215, 174, 255);
            Color32 c2 = new Color32(186, 157, 104, 255);
            Color32 pickCol = new Color32(176, 62, 40, 255);
            Color32 rim = new Color32(120, 92, 54, 255);
            Color32 hub = new Color32(64, 52, 34, 255);
            Color32 line = new Color32(146, 116, 74, 255);
            float step = 360f / Mathf.Max(1, vis);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                // 纹理第 0 行画在底部，所以按显示坐标算角度：disp = size-1-y
                float dy = ((size - 1 - y) + 0.5f) - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    int idx = y * size + x;
                    if (dist > half - 1f) { px[idx] = clear; continue; }
                    float r = dist / half;
                    if (r > 0.93f) { px[idx] = rim; continue; }
                    if (r < 0.05f) { px[idx] = hub; continue; }
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;
                    float sliced = ang / step;
                    int slice = Mathf.Clamp((int)sliced, 0, vis - 1);
                    Color32 col = (slice == hi) ? pickCol : ((slice % 2 == 0) ? c1 : c2);
                    if (slice != hi && (sliced - slice) * step < 0.7f) col = line;
                    px[idx] = col;
                }
            }
            _wheelTex.SetPixels32(px);
            _wheelTex.Apply();
            _wheelTexKey = key;
            return _wheelTex;
        }

        /// <summary>4.23.47：视觉格数——人少时一人一格，人多时压到 12 格，转起来才看得出在转。</summary>
        private static int WheelVisualSlices(int n)
        {
            if (n <= 12) return Mathf.Max(1, n);
            return 12;
        }

        /// <summary>4.23.47：中奖者落在哪一格（停下后整格染红，指针正指着这一格）。</summary>
        private static int WheelHighlightSlice(int n, int vis)
        {
            if (_wheelSpinning || _wheelLastPick < 0 || _wheelLastPick >= n) return -1;
            float per = 360f / Mathf.Max(1, n);
            float slot = 360f / Mathf.Max(1, vis);
            float mid = (_wheelLastPick + 0.5f) * per;
            return Mathf.Clamp((int)(mid / slot), 0, vis - 1);
        }

        /// <summary>4.23.47：名字太长就截断，免得压到盘边。</summary>
        private static string WheelShortLabel(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= 12 ? s : s.Substring(0, 11) + "…";
        }

        /// <summary>4.23.47：圆心那块浅色牌子，名字压在饼图上也能看清。</summary>
        private static void DrawWheelCenterPlate(Rect r, string text)
        {
            UiTheme.Fill(r, new Color(0.47f, 0.36f, 0.21f, 0.55f));
            var inner = new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f);
            UiTheme.Fill(inner, new Color(0.98f, 0.96f, 0.90f, 0.97f));
            GUI.Label(inner, "\u2060" + text, UiTheme.Derived(UiTheme.Label, UiTheme.Label.fontSize, TextAnchor.MiddleCenter, "wheelplate", false));
        }
        private static Texture2D WheelPointerTexture()
        {
            if (_wheelPointer != null) return _wheelPointer;
            const int w = 26;
            const int h = 22;
            _wheelPointer = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            Color32 red = new Color32(158, 44, 34, 255);
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < h; y++)
            {
                // 第 0 行画在底部 → 尖端朝下贴着转盘
                float t = 1f - y / (float)(h - 1);
                float halfW = Mathf.Lerp(w * 0.5f, 1f, t);
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Abs(x - w * 0.5f + 0.5f);
                    px[y * w + x] = cx <= halfW ? red : clear;
                }
            }
            _wheelPointer.SetPixels32(px);
            _wheelPointer.Apply();
            return _wheelPointer;
        }

        /// <summary>4.23.78：编队视图要画多少行（单挑 = 位次数，小队 = 队伍数）。</summary>
        private static int WheelLineupCount()
        {
            try
            {
                if (ArenaRuntime.SquadMode && ArenaRuntime.TournamentSetupTeams != null) return ArenaRuntime.TournamentSetupTeams.Count;
                return ArenaRuntime.TournamentSetup != null ? ArenaRuntime.TournamentSetup.Count : 0;
            }
            catch { return 0; }
        }

        /// <summary>4.23.78：编队视图 —— 整个赛程按位次 / 队伍排开，空位也能点。行内容画在滚动视图坐标里。</summary>
        private static void DrawWheelLineup(Rect listRect)
        {
            try
            {
                float rowW = listRect.width - 20f;
                if (ArenaRuntime.SquadMode && ArenaRuntime.TournamentSetupTeams != null)
                {
                    for (int ti = 0; ti < ArenaRuntime.TournamentSetupTeams.Count; ti++)
                    {
                        var team = ArenaRuntime.TournamentSetupTeams[ti];
                        var row = new Rect(0f, ti * 30f, rowW, 28f);
                        bool cur = _wheelSlot == ti;
                        UiTheme.Fill(row, cur ? new Color(0.86f, 0.78f, 0.55f, 0.85f) : new Color(0.98f, 0.97f, 0.93f, 0.42f));
                        string names = "";
                        int cnt = 0;
                        if (team != null)
                        {
                            foreach (var tb in team)
                            {
                                if (tb == null) continue;
                                cnt++;
                                names += (names.Length > 0 ? " / " : "") + ArenaRuntime.NameOfBuild(tb);
                            }
                        }
                        GUI.Label(new Rect(row.x + 8f, row.y + 4f, Mathf.Max(80f, row.width - 200f), 22f),
                            "\u2060第 " + (ti + 1) + " 队　" + (cnt > 0 ? names : "空") + "（" + cnt + " / " + ArenaRuntime.SquadSize + "）", UiTheme.Label);
                        if (UiTheme.Btn(new Rect(row.xMax - 110f, row.y + 2f, 104f, 24f), cur ? "\u2060当前目标" : "\u2060抽到这队", cur ? UiTheme.ButtonOn : UiTheme.Button))
                        {
                            _wheelSlot = ti;
                            ArenaRuntime.ConfigStatus = "\u2060转盘目标：第 " + (ti + 1) + " 队";
                        }
                    }
                    return;
                }
                int size = ArenaRuntime.TournamentSetup != null ? ArenaRuntime.TournamentSetup.Count : 0;
                for (int i = 0; i < size; i++)
                {
                    var c = ArenaRuntime.TournamentSetup[i];
                    var b = i < ArenaRuntime.TournamentSetupBuilds.Count ? ArenaRuntime.TournamentSetupBuilds[i] : null;
                    string nm = b != null && !string.IsNullOrEmpty(b.DisplayName) ? b.DisplayName : (c != null ? c.Name : "");
                    var row = new Rect(0f, i * 30f, rowW, 28f);
                    bool cur = _wheelSlot == i;
                    UiTheme.Fill(row, cur ? new Color(0.86f, 0.78f, 0.55f, 0.85f) : new Color(0.98f, 0.97f, 0.93f, 0.42f));
                    GUI.Label(new Rect(row.x + 8f, row.y + 4f, Mathf.Max(80f, row.width - 200f), 22f),
                        "\u2060位次 " + (i + 1) + "　" + (string.IsNullOrEmpty(nm) ? "空" : nm), UiTheme.Label);
                    if (UiTheme.Btn(new Rect(row.xMax - 110f, row.y + 2f, 104f, 24f), cur ? "\u2060当前目标" : "\u2060抽到这", cur ? UiTheme.ButtonOn : UiTheme.Button))
                    {
                        _wheelSlot = i;
                        ArenaRuntime.ConfigStatus = "\u2060转盘目标：第 " + (i + 1) + " 位";
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[tour] 编队视图绘制失败：" + e.Message); }
        }

        private static bool WheelChip(Rect r, string label, bool on)
        {
            return UiTheme.Btn(r, "\u2060" + label, on ? UiTheme.ButtonOn : UiTheme.Button);
        }

        // ───────────────────────── 窗口 ─────────────────────────

        private static void DrawTournamentWheel(float vw, float vh)
        {
            float w = Mathf.Min(900f, vw - 40f);
            float h = Mathf.Min(760f, vh - 24f);
            var win = UiTheme.Place(vw, vh, w, h, "wheel");
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "wheel");
            UiTheme.Fill(new Rect(0f, 0f, vw, vh), new Color(0.02f, 0.02f, 0.03f, 0.70f));
            GUI.Box(win, "", UiTheme.Window);

            GUI.Label(new Rect(win.x + 20f, win.y + 8f, 430f, 36f),
                _wheelSchemeDirty ? "\u2060转盘抽人（方案有改动未保存）" : "\u2060转盘抽人", UiTheme.Title);
            GUI.Label(new Rect(win.xMax - 320f, win.y + 16f, 300f, 24f),
                "\u2060候选 " + _wheelPool.Count + " 人",
                UiTheme.Derived(UiTheme.Small, UiTheme.Small.fontSize, TextAnchor.MiddleRight, "wheeln", false));

            // 方案一排
            GUI.Label(new Rect(win.x + 20f, win.y + 54f, 44f, 24f), "\u2060方案", UiTheme.Small);
            bool allowEdits = GUI.enabled;
            GUI.enabled = allowEdits && !_wheelSpinning;
            float cx = win.x + 64f;
            if (WheelChip(new Rect(cx, win.y + 50f, 92f, 26f), "全部角色", _wheelScheme < 0))
            {
                _wheelLineup = false;
                _wheelTab = 0;
                _wheelScheme = -1;
                _wheelSchemeNameText = "";
                _wheelShowAll = false;
                RefreshWheelPool();
            }
            cx += 96f;
            int wheelPages = Mathf.Max(1, (_wheelSchemes.Count + 3) / 4);
            if (_wheelSchemePage < 0) _wheelSchemePage = 0;
            if (_wheelSchemePage >= wheelPages) _wheelSchemePage = wheelPages - 1;
            int wheelFirst = _wheelSchemePage * 4;
            int shownSchemes = Mathf.Min(4, Mathf.Max(0, _wheelSchemes.Count - wheelFirst));
            for (int i = 0; i < shownSchemes; i++)
            {
                int idx = wheelFirst + i;
                string nm = _wheelSchemes[idx].Name;
                if (nm.Length > 4) nm = nm.Substring(0, 4) + "…";
                if (WheelChip(new Rect(cx, win.y + 50f, 104f, 26f), nm, _wheelScheme == idx))
                {
                    _wheelScheme = idx;
                    _wheelSchemeNameText = _wheelSchemes[idx].Name;
                    _wheelShowAll = false;
                    RefreshWheelPool();
                }
                cx += 108f;
            }
            if (wheelPages > 1)
            {
                if (UiTheme.Btn(new Rect(cx, win.y + 50f, 30f, 26f), "<", UiTheme.Button))
                    _wheelSchemePage = (_wheelSchemePage + wheelPages - 1) % wheelPages;
                if (UiTheme.Btn(new Rect(cx + 34f, win.y + 50f, 30f, 26f), ">", UiTheme.Button))
                    _wheelSchemePage = (_wheelSchemePage + 1) % wheelPages;
                GUI.Label(new Rect(cx + 68f, win.y + 54f, 120f, 22f), "\u2060" + (_wheelSchemePage + 1) + " / " + wheelPages, UiTheme.Hint);
                cx += 190f;
            }
            if (_wheelSchemes.Count > shownSchemes)
                GUI.Label(new Rect(cx, win.y + 54f, 120f, 22f), "\u2060…共 " + _wheelSchemes.Count + " 个", UiTheme.Hint);

            // 方案操作 + 目标位置
            if (UiTheme.Btn(new Rect(win.x + 20f, win.y + 84f, 96f, 28f), "\u2060新建方案", UiTheme.Button)) NewWheelScheme();
            var sc = CurrentWheelScheme();
            bool prevE = GUI.enabled;
            GUI.enabled = prevE && sc != null;
            if (UiTheme.Btn(new Rect(win.x + 122f, win.y + 84f, 96f, 28f), "\u2060保存方案", _wheelSchemeDirty ? UiTheme.ButtonOn : UiTheme.Button)) SaveWheelSchemes(false);
            if (UiTheme.Btn(new Rect(win.x + 224f, win.y + 84f, 96f, 28f), "\u2060删除方案", UiTheme.Button)) DeleteWheelScheme();
            GUI.enabled = prevE;
            if (sc != null)
            {
                GUI.Label(new Rect(win.x + 20f, win.y + 122f, 56f, 24f), "\u2060方案名", UiTheme.Small);
                _wheelSchemeNameText = GUI.TextField(new Rect(win.x + 80f, win.y + 118f, 200f, 28f), _wheelSchemeNameText ?? "", 12, UiTheme.Field);
                if (UiTheme.Btn(new Rect(win.x + 288f, win.y + 118f, 76f, 28f), "\u2060改名", UiTheme.Button)) RenameWheelScheme(_wheelSchemeNameText);
                if (UiTheme.Btn(new Rect(win.x + 368f, win.y + 118f, 76f, 28f), "\u2060还原", UiTheme.Button))
                {
                    ReloadWheelSchemes();
                    RefreshWheelPool();
                    ArenaRuntime.ConfigStatus = "\u2060已还原成上次保存的方案";
                }
                GUI.Label(new Rect(win.x + 450f, win.y + 122f, Mathf.Max(120f, win.width - 500f), 22f), "\u2060最长 12 个字；改完点「改名」；「还原」丢掉还没保存的加入 / 移出", UiTheme.Hint);
            }

            int size = ArenaRuntime.TournamentSetup.Count;
            if (size > 0)
            {
                if (_wheelSlot < 0 || _wheelSlot >= size) _wheelSlot = 0;
                bool squadWheel = ArenaRuntime.SquadMode;
                if (UiTheme.Btn(new Rect(win.x + 352f, win.y + 84f, 30f, 28f), "-", UiTheme.Button))
                    _wheelSlot = (_wheelSlot + size - 1) % size;
                GUI.Label(new Rect(win.x + 386f, win.y + 88f, 190f, 22f),
                    squadWheel
                        ? "\u2060第 " + (_wheelSlot + 1) + " 队（" + WheelTeamMembers(_wheelSlot) + " / " + ArenaRuntime.SquadSize + " 人）"
                        : "\u2060填入第 " + (_wheelSlot + 1) + " / " + size + " 位", UiTheme.Small);
                if (UiTheme.Btn(new Rect(win.x + 556f, win.y + 84f, 30f, 28f), "+", UiTheme.Button))
                    _wheelSlot = (_wheelSlot + 1) % size;
                if (squadWheel && UiTheme.Btn(new Rect(win.x + 596f, win.y + 84f, 96f, 28f), "\u2060清空本队", UiTheme.Button))
                    ClearWheelTeam(_wheelSlot);
            }
            else
            {
                GUI.Label(new Rect(win.x + 352f, win.y + 88f, 330f, 22f),
                    "\u2060还没有赛程，先选 4 / 8 / 16 强", UiTheme.Hint);
            }

            // 转盘
            GUI.enabled = allowEdits && !_wheelSpinning && _wheelUndo != null;
            if (UiTheme.Btn(new Rect(win.xMax - 152f, win.y + 84f, 128f, 28f), "\u2060撤销上次抽取"))
                UndoWheelPick();
            GUI.enabled = allowEdits;
            float side = Mathf.Min(340f, win.height - 330f);
            side = Mathf.Max(160f, side);
            var box = new Rect(win.x + 26f, win.y + 160f, side, side);
            var tex = WheelTexture();
            if (tex != null)
            {
                // 4.23.47：UI 全局有自己的 GUI.matrix 缩放，RotateAroundPivot 按屏幕坐标转，
                // 传进去的圆心会被再缩一次，整块盘就变成绕着别处公转。这里在当前坐标系里自己绕圆心转。
                var mat = GUI.matrix;
                var pivot = new Vector3(box.center.x, box.center.y, 0f);
                GUI.matrix = mat
                    * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, _wheelAngle), Vector3.one)
                    * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
                GUI.DrawTexture(box, tex, ScaleMode.StretchToFill, true);
                GUI.matrix = mat;
            }
            GUI.DrawTexture(new Rect(box.center.x - 13f, box.y - 22f, 26f, 24f), WheelPointerTexture());
            string center = "抽签";
            if (_wheelSpinning) center = "抽签中…";
            else if (_wheelLastPick >= 0 && _wheelLastPick < _wheelPool.Count) center = WheelShortLabel(WheelShown(_wheelPool[_wheelLastPick]));
            DrawWheelCenterPlate(new Rect(box.center.x - 104f, box.center.y - 17f, 208f, 34f), center);
            if (_wheelPool.Count == 0)
                GUI.Label(new Rect(box.x, box.center.y + 18f, box.width, 22f),
                    "\u2060当前方案里还没有人", UiTheme.Hint);

            // 4.23.43：给这个人起显示名的小面板
            float edY = box.yMax + 14f;
            if (!string.IsNullOrEmpty(_wheelRenameEntry))
            {
                string ren = _wheelRenameEntry;
                GUI.Label(new Rect(win.x + 26f, edY, 344f, 22f), "\u2060给「" + WheelEntryLabel(ren) + "」换个显示名", UiTheme.Small);
                _wheelRenameText = GUI.TextField(new Rect(win.x + 26f, edY + 26f, 190f, 28f), _wheelRenameText ?? "", 12, UiTheme.Field);
                if (UiTheme.Btn(new Rect(win.x + 222f, edY + 26f, 70f, 28f), "\u2060确定", UiTheme.Button)) SetWheelAlias(ren, _wheelRenameText);
                if (UiTheme.Btn(new Rect(win.x + 296f, edY + 26f, 70f, 28f), "\u2060还原", UiTheme.Button)) SetWheelAlias(ren, "");
                GUI.Label(new Rect(win.x + 26f, edY + 58f, 344f, 22f), "\u2060留空 = 用原名；只改转盘上的显示，不影响抽到谁", UiTheme.Hint);
            }
            else
            {
                GUI.Label(new Rect(win.x + 26f, edY, 344f, 22f), "\u2060想给谁换个名字？点右侧名单每行的「改名」", UiTheme.Hint);
            }

            // 底部按钮
            float by = win.yMax - 58f;
            bool prev = GUI.enabled;
            GUI.enabled = prev && !_wheelSpinning;
            if (UiTheme.Btn(new Rect(win.x + 26f, by, 150f, 40f), "\u2060抽一个", UiTheme.ButtonOn)) StartWheelSpin(-1);
            // 4.23.70：重复抽取（同一个人可以反复抽到，点一下清空记录） / 仅抽取一次（抽过的人先排除）
            if (UiTheme.Btn(new Rect(win.x + 184f, by + 4f, 116f, 32f),
                    "\u2060重复抽取", _wheelNoRepeat ? UiTheme.Button : UiTheme.ButtonOn))
            {
                _wheelNoRepeat = false;
                _wheelDrawn.Clear();
                _wheelResult = "重复抽取：同一个人可以反复抽到（已清空已抽记录）";
            }
            if (UiTheme.Btn(new Rect(win.x + 306f, by + 4f, 116f, 32f),
                    "\u2060仅抽一次", _wheelNoRepeat ? UiTheme.ButtonOn : UiTheme.Button))
            {
                _wheelNoRepeat = true;
                _wheelResult = "仅抽一次：抽过的人先排除（已抽 " + _wheelDrawn.Count + " 人）";
            }
            GUI.enabled = prev;
            if (UiTheme.Btn(new Rect(win.x + 428f, by + 4f, 96f, 32f), "\u2060关闭", UiTheme.Button)) CloseTournamentWheel();
            UiTheme.LabelFit(new Rect(win.x + 530f, by + 9f, Mathf.Max(110f, win.width - 566f), 24f),
                string.IsNullOrEmpty(_wheelResult)
                    ? "\u2060提示：先选方案，再把想要的人加进方案"
                    : "\u2060" + _wheelResult,
                UiTheme.Small);

            // 名单
            GUI.enabled = allowEdits && !_wheelSpinning;
            FillWheelRows();
            BuildWheelView();
            float listX = box.xMax + 22f;
            float listW = Mathf.Max(180f, win.xMax - listX - 22f);
            float listTop = win.y + 212f;
            float listBottom = win.yMax - 70f;
            var listRect = new Rect(listX, listTop, listW, Mathf.Max(90f, listBottom - listTop));

            int charCount = 0;
            try { foreach (var c in ArenaData.Characters) if (WheelEligible(c)) charCount++; } catch { }
            int buildCount = 0;
            try { if (ArenaData.SavedBuilds != null) foreach (var sb in ArenaData.SavedBuilds) if (WheelBuildEligible(sb)) buildCount++; } catch { }
            if (WheelChip(new Rect(listX, listTop - 52f, 92f, 26f), "角色 " + charCount, _wheelTab == 0))
            {
                _wheelTab = 0;
                if (CurrentWheelScheme() != null) _wheelShowAll = true;   // 在名册视图点页签 = 去全量列表挑人
                RefreshWheelPool();
            }
            if (WheelChip(new Rect(listX + 96f, listTop - 52f, 92f, 26f), "配置 " + buildCount, _wheelTab == 1))
            {
                _wheelTab = 1;
                if (CurrentWheelScheme() != null) _wheelShowAll = true;   // 在名册视图点页签 = 去全量列表挑人
                RefreshWheelPool();
            }
            if (sc != null)
            {
                if (WheelChip(new Rect(listX + 194f, listTop - 52f, 104f, 26f), _wheelShowAll ? "只看已选" : "全部候选", _wheelShowAll))
                {
                    _wheelShowAll = !_wheelShowAll;
                    FillWheelRows();
                }
                if (WheelChip(new Rect(listX + 302f, listTop - 52f, 92f, 26f), "编队", _wheelLineup))
                {
                    _wheelLineup = !_wheelLineup;
                    FillWheelRows();
                    ArenaRuntime.ConfigStatus = _wheelLineup
                        ? "\u2060编队视图：按位次 / 队伍列出整个赛程，点行尾按钮把抽签目标挪过去"
                        : "";
                }
            }
            // 4.23.54：提示独占一整行（以前只剩 180 左右宽，句子后半截被省略号吃掉）
            UiTheme.LabelFit(new Rect(listX, listTop - 26f, listW, 24f),
                sc == null
                    ? "\u2060全部角色直接抽；想自选先点「新建方案」"
                    : (_wheelShowAll
                        ? "\u2060点「加入」放进方案；点「只看已选」回到名单"
                        : "\u2060下面是这个方案已选的人，点「移出」去掉"),
                UiTheme.Hint);

            // 4.23.72：名单按「已抽进赛程（按队伍 / 位次排）」在前、「还没抽」在后两段显示。
            float rowH = 30f;
            int splitAt = _wheelViewSplit;
            float sepH = splitAt > 0 ? 24f : 0f;
            int lineupRows = _wheelLineup ? Mathf.Max(1, WheelLineupCount()) : _wheelView.Count;
            float contentH = Mathf.Max(listRect.height, lineupRows * rowH + sepH);
            ScrollWheelFallback(listRect, ref _wheelScroll, contentH);
            _wheelScroll = GUI.BeginScrollView(listRect, _wheelScroll, new Rect(0f, 0f, listRect.width - 20f, contentH));
            if (splitAt > 0 && !_wheelLineup)
            {
                float sy = splitAt * rowH;
                UiTheme.Fill(new Rect(0f, sy + 4f, listRect.width - 20f, 1f), new Color(0.55f, 0.50f, 0.42f, 0.55f));
                GUI.Label(new Rect(6f, sy + 6f, listRect.width - 32f, 18f),
                    "\u2060上面是已经抽进赛程的人（按队伍 / 位次排），下面是还没抽的", UiTheme.Hint);
            }
            if (_wheelLineup) DrawWheelLineup(listRect);
            for (int i = 0; i < _wheelView.Count && !_wheelLineup; i++)
            {
                var it = _wheelView[i];
                float ry = i * rowH + (splitAt > 0 && i >= splitAt ? sepH : 0f);
                var row = new Rect(0f, ry, listRect.width - 20f, rowH - 2f);
                bool hl = _wheelLastPick >= 0 && WheelSame(it, _wheelLastPick);
                UiTheme.Fill(row, hl ? new Color(0.86f, 0.78f, 0.55f, 0.85f) : new Color(0.98f, 0.97f, 0.93f, 0.42f));
                float rightPad = (sc != null ? 202f : 130f);
                GUI.Label(new Rect(row.x + 8f, row.y + 4f, Mathf.Max(60f, row.width - rightPad - 70f), 22f),
                    "\u2060" + (it.IsBuild ? "配置：" : "") + WheelShown(it), UiTheme.Label);
                int used = WheelUsedSlot(it);
                if (used >= 0)
                    GUI.Label(new Rect(row.xMax - rightPad - 66f, row.y + 6f, 62f, 20f),
                        ArenaRuntime.SquadMode
                            ? "\u2060第 " + (used + 1) + " 队"
                            : "\u2060第 " + (used + 1) + " 位", UiTheme.Hint);
                bool prev2 = GUI.enabled;
                GUI.enabled = prev2 && !_wheelSpinning;
                if (sc != null)
                {
                    bool has = sc.Entries.Contains(WheelEntryOf(it));
                    if (UiTheme.Btn(new Rect(row.xMax - 138f, row.y + 2f, 70f, 24f), has ? "\u2060移出" : "\u2060加入", UiTheme.Button))
                        ToggleWheelEntry(it);
                }
                if (UiTheme.Btn(new Rect(row.xMax - (sc != null ? 198f : 126f), row.y + 2f, 54f, 24f), "\u2060改名", UiTheme.Button))
                {
                    _wheelRenameEntry = WheelEntryOf(it);
                    _wheelRenameText = WheelAliasOf(_wheelRenameEntry);
                }
                bool drawn = _wheelNoRepeat && _wheelDrawn.Contains(WheelEntryOf(it));
                GUI.enabled = prev2 && !_wheelSpinning && !drawn;
                if (UiTheme.Btn(new Rect(row.xMax - 66f, row.y + 2f, 60f, 24f), drawn ? "\u2060已抽" : "\u2060抽他", UiTheme.Button))
                    StartWheelSpinItem(it);
                GUI.enabled = prev2;
            }
            if (_wheelView.Count == 0 && !_wheelLineup)
                GUI.Label(new Rect(listRect.x + 6f, listRect.y + 6f, listRect.width - 12f, 24f),
                    sc != null && !_wheelShowAll
                        ? "\u2060这个方案里还没选人，点「全部候选」去挑"
                        : (_wheelTab == 1 ? "\u2060还没有保存过人物配置" : "\u2060没有可抽的人物"), UiTheme.Hint);
            GUI.EndScrollView();
            GUI.enabled = allowEdits;
        }
    }
}
