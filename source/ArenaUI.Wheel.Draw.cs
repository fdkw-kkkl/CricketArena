using System;
using System.Collections.Generic;
using UnityEngine;

namespace CricketArena
{
    public partial class ArenaOverlay
    {
        private static Action _wheelUndo;
        private static int _wheelTarget;

        private static void CancelWheelSpin()
        {
            _wheelSpinning = false;
            _wheelPick = -1;
        }

        private static void UndoWheelPick()
        {
            if (_wheelUndo == null || _wheelSpinning) return;
            _wheelUndo();
            _wheelUndo = null;
            _wheelLastPick = -1;
            _wheelResult = "已撤销上次抽取，恢复原阵容";
            ArenaRuntime.ConfigStatus = _wheelResult;
        }

        private class WheelItem
        {
            public bool IsBuild;
            public string Key = "";
            public string Label = "";
            public string Show = "";
            public CharacterInfo Char;
            public int SavedIndex = -1;
        }

        private const float WheelSpinTime = 2.8f;

        private static bool _wheelSpinning;
        private static float _wheelAngle;
        private static float _wheelFromAngle;
        private static float _wheelToAngle;
        private static float _wheelSpinAt;
        private static int _wheelPick = -1;
        private static int _wheelSlot;
        private static string _wheelResult = "";
        private static Vector2 _wheelScroll;

        private static readonly List<WheelItem> _wheelPool = new List<WheelItem>();

        private static int _wheelLastPick = -1;

        private static bool _wheelNoRepeat;                              // 4.23.70：仅抽取一次（抽过的人先排除）
        private static readonly HashSet<string> _wheelDrawn = new HashSet<string>();   // 已抽过的条目（b:/c: 前缀）

        private static string WheelEntryOf(WheelItem it)
        {
            if (it == null) return "";
            return (it.IsBuild ? "b:" : "c:") + it.Key;
        }

        private static bool WheelSame(WheelItem a, WheelItem b)
        {
            return a != null && b != null && a.IsBuild == b.IsBuild && string.Equals(a.Key, b.Key, StringComparison.Ordinal);
        }

        private static bool WheelSame(WheelItem a, int poolIndex)
        {
            if (poolIndex < 0 || poolIndex >= _wheelPool.Count) return false;
            return WheelSame(a, _wheelPool[poolIndex]);
        }

        /// <summary>先定中奖者，再反推角度，让中奖扇区停在正上方（指针位置）。</summary>
        private static void StartWheelSpin(int forcedIndex)
        {
            if (_wheelSpinning) return;
            if (_wheelPool.Count == 0) RefreshWheelPool();
            int n = _wheelPool.Count;
            if (n == 0)
            {
                _wheelResult = "当前方案里还没有人";
                ArenaRuntime.ConfigStatus = "\u2060转盘：" + _wheelResult;
                return;
            }
            if (ArenaRuntime.SquadMode && WheelTeamWithRoom(0) < 0)
            {
                _wheelResult = "所有小队都已满员，请先腾出位置";
                return;
            }
            if (forcedIndex >= 0 && forcedIndex < n)
            {
                if (_wheelNoRepeat && _wheelDrawn.Contains(WheelEntryOf(_wheelPool[forcedIndex])))
                {
                    _wheelResult = "该人选已抽过。可切到重复抽取重置记录";
                    return;
                }
                _wheelPick = forcedIndex;
            }
            else if (_wheelNoRepeat)
            {
                // 4.23.70：仅抽取一次 —— 已抽过的条目不再进候选
                var left = new List<int>();
                for (int i = 0; i < n; i++)
                    if (!_wheelDrawn.Contains(WheelEntryOf(_wheelPool[i]))) left.Add(i);
                if (left.Count == 0)
                {
                    _wheelResult = "这个方案的人已经全抽过一遍了：点「重复抽取」清空记录";
                    ArenaRuntime.ConfigStatus = "\u2060转盘：" + _wheelResult;
                    return;
                }
                _wheelPick = left[UnityEngine.Random.Range(0, left.Count)];
            }
            else
            {
                _wheelPick = UnityEngine.Random.Range(0, n);
            }
            float step = 360f / n;
            float center = _wheelPick * step + step * 0.5f;
            float target = -90f - center;
            while (target < _wheelAngle + 1080f) target += 360f;
            _wheelFromAngle = _wheelAngle;
            _wheelToAngle = target;
            _wheelSpinAt = Time.unscaledTime;
            _wheelTarget = _wheelSlot;
            _wheelSpinning = true;
            _wheelResult = "";
            Plugin.Log.LogInfo("[tour] wheel spin n=" + n + " pick=" + _wheelPool[_wheelPick].Key);
        }

        private static void StartWheelSpinItem(WheelItem it)
        {
            if (it == null) return;
            int idx = -1;
            for (int i = 0; i < _wheelPool.Count; i++)
            {
                if (WheelSame(_wheelPool[i], it)) { idx = i; break; }
            }
            if (idx < 0)
            {
                _wheelResult = "「" + WheelShown(it) + "」还不在当前方案里，先点「加入」";
                ArenaRuntime.ConfigStatus = "\u2060转盘：" + _wheelResult;
                return;
            }
            StartWheelSpin(idx);
        }

        private static void TickTournamentWheel()
        {
            if (!_wheelSpinning) return;
            float t = Mathf.Clamp01((Time.unscaledTime - _wheelSpinAt) / WheelSpinTime);
            float ease = 1f - Mathf.Pow(1f - t, 2f);
            _wheelAngle = Mathf.Lerp(_wheelFromAngle, _wheelToAngle, ease);
            if (t >= 1f)
            {
                _wheelSpinning = false;
                _wheelAngle = Mathf.Repeat(_wheelToAngle, 360f);
                ApplyWheelPick();
            }
        }

        /// <summary>抽中的人写进目标位置，并把「目标位置」推到下一位。</summary>
        private static void ApplyWheelPick()
        {
            if (_wheelPick < 0 || _wheelPick >= _wheelPool.Count) return;
            var item = _wheelPool[_wheelPick];
            int size = ArenaRuntime.TournamentSetup.Count;
            if (size <= 0)
            {
                _wheelResult = "还没有赛程，先在上面选 4 / 8 / 16 强";
                ArenaRuntime.ConfigStatus = "\u2060转盘：" + _wheelResult;
                _wheelPick = -1;
                return;
            }
            int slot = Mathf.Clamp(_wheelTarget, 0, size - 1);
            int nextSlot = (slot + 1) % size;
            Action restore = null;
            try
            {
                string err = null;
                var fb = WheelBuildOf(item, out err);
                if (fb == null)
                {
                    _wheelResult = err != null ? err : "写入失败";
                    ArenaRuntime.ConfigStatus = "\u2060转盘：" + _wheelResult;
                    _wheelPick = -1;
                    return;
                }
                restore = ArenaRuntime.CaptureLotteryOrder();
                if (ArenaRuntime.SquadMode)
                {
                    // 4.23.42：小队模式下抽出的人是「队员」，填进还没满的队伍；满了顺延下一队。
                    int team = WheelTeamWithRoom(slot);
                    if (team < 0)
                    {
                        _wheelResult = "所有小队都满员了（每队 " + ArenaRuntime.SquadSize + " 人），先清空一队";
                        ArenaRuntime.ConfigStatus = "\u2060转盘：" + _wheelResult;
                        _wheelPick = -1;
                        return;
                    }
                    EnsureWheelTeams();
                    ArenaRuntime.TournamentSetupTeams[team].Add(fb);
                    ArenaRuntime.SyncSquadLeads();
                    while (ArenaRuntime.TournamentSetupBuilds.Count <= team) ArenaRuntime.TournamentSetupBuilds.Add(null);
                    ArenaRuntime.TournamentSetupBuilds[team] = null;
                    _wheelResult = WheelShown(item) + " → 第 " + (team + 1) + " 队（" + WheelTeamMembers(team) + " / " + ArenaRuntime.SquadSize + " 人）";
                    nextSlot = (team + 1) % size;
                    Plugin.Log.LogInfo("[tour] wheel pick " + item.Key + " build=" + item.IsBuild + " team=" + (team + 1) + " members=" + WheelTeamMembers(team));
                }
                else
                {
                    while (ArenaRuntime.TournamentSetupBuilds.Count <= slot) ArenaRuntime.TournamentSetupBuilds.Add(null);
                    ArenaRuntime.TournamentSetup[slot] = item.Char;
                    ArenaRuntime.TournamentSetupBuilds[slot] = item.IsBuild ? fb : null;
                    _wheelResult = WheelShown(item) + " → 第 " + (slot + 1) + " 位";
                    Plugin.Log.LogInfo("[tour] wheel pick " + item.Key + " build=" + item.IsBuild + " slot=" + slot);
                }
                MarkPreviewDirty();
                string entry = WheelEntryOf(item);
                bool added = _wheelDrawn.Add(entry);
                _wheelUndo = delegate
                {
                    restore();
                    if (added) _wheelDrawn.Remove(entry);
                    _wheelSlot = slot;
                };
                _wheelLastPick = _wheelPick;
                _wheelSlot = nextSlot % size;
                ArenaRuntime.ConfigStatus = "\u2060转盘抽中：" + _wheelResult;
            }
            catch (Exception e)
            {
                if (restore != null) restore();
                _wheelResult = "写入失败：" + e.Message;
                Plugin.Log.LogError("[tour] wheel apply failed: " + e);
            }
            // 4.23.72：抽完名单回到顶部，刚入位的人就排在最上面那一段。
            _wheelScroll = Vector2.zero;
            _wheelPick = -1;
        }

        // ───────────────────────── 小队模式（4.23.42） ─────────────────────────

        /// <summary>保证小队列表长度跟赛程一致、每队都不是 null。</summary>
        private static void EnsureWheelTeams()
        {
            if (ArenaRuntime.TournamentSetupTeams == null)
                ArenaRuntime.TournamentSetupTeams = new List<List<FighterBuild>>();
            int size = ArenaRuntime.TournamentSetup.Count;
            while (ArenaRuntime.TournamentSetupTeams.Count < size)
                ArenaRuntime.TournamentSetupTeams.Add(new List<FighterBuild>());
            for (int i = 0; i < ArenaRuntime.TournamentSetupTeams.Count; i++)
                if (ArenaRuntime.TournamentSetupTeams[i] == null)
                    ArenaRuntime.TournamentSetupTeams[i] = new List<FighterBuild>();
        }

        private static int WheelTeamMembers(int team)
        {
            EnsureWheelTeams();
            if (team < 0 || team >= ArenaRuntime.TournamentSetupTeams.Count) return 0;
            int n = 0;
            foreach (var b in ArenaRuntime.TournamentSetupTeams[team]) if (b != null) n++;
            return n;
        }

        /// <summary>从 start 开始找第一支还没满的小队（-1 = 全都满了）。</summary>
        private static int WheelTeamWithRoom(int start)
        {
            EnsureWheelTeams();
            int size = ArenaRuntime.TournamentSetup.Count;
            int squad = Mathf.Max(2, ArenaRuntime.SquadSize);
            for (int k = 0; k < size; k++)
            {
                int i = (start + k) % size;
                if (WheelTeamMembers(i) < squad) return i;
            }
            return -1;
        }

        /// <summary>候选 → 真正要写进队伍的那份 build（配置类会还原整套数值）。</summary>
        private static FighterBuild WheelBuildOf(WheelItem item, out string err)
        {
            err = null;
            if (item == null) { err = "没有候选人"; return null; }
            if (!item.IsBuild) return ArenaData.NewBuild(item.Key);
            int idx = item.SavedIndex;
            if (idx < 0 || idx >= ArenaData.SavedBuilds.Count || ArenaData.SavedBuilds[idx] == null
                || ArenaData.SavedBuilds[idx].Name != item.Key)
                idx = ArenaData.SavedBuilds.FindIndex(x => x != null && x.Name == item.Key);
            var sb = (idx >= 0 && idx < ArenaData.SavedBuilds.Count) ? ArenaData.SavedBuilds[idx] : null;
            var b = sb != null ? ArenaData.BuildFromSaved(sb) : null;
            if (b == null || item.Char == null || b.CharId != item.Char.Key)
            {
                err = "配置「" + item.Key + "」已变更，请刷新名单";
                return null;
            }
            return b;
        }

        private static void ClearWheelTeam(int team)
        {
            EnsureWheelTeams();
            if (team < 0 || team >= ArenaRuntime.TournamentSetupTeams.Count) return;
            _wheelUndo = null;
            ArenaRuntime.TournamentSetupTeams[team].Clear();
            MarkPreviewDirty();
            while (ArenaRuntime.TournamentSetupBuilds.Count <= team) ArenaRuntime.TournamentSetupBuilds.Add(null);
            ArenaRuntime.TournamentSetupBuilds[team] = null;
            _wheelResult = "已清空第 " + (team + 1) + " 队";
            ArenaRuntime.ConfigStatus = "\u2060转盘：" + _wheelResult;
            Plugin.Log.LogInfo("[tour] wheel clear team=" + (team + 1));
        }
    }
}
