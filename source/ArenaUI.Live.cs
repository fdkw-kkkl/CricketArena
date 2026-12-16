using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.23.21 战斗中改词条窗口 + 词条预设 / 存档位窗口。
    /// 4.23.28：战斗中调整窗口扩成三个页签——词条 / 助战 / 数值。
    /// </summary>
    public partial class ArenaOverlay
    {
        private static bool _liveWindow;
        private static int _liveSide;
        private static int _liveTab;
        private static string _liveSearch = "";
        private static Vector2 _liveScroll;
        private static int _liveVersion;

        private static bool _presetWindow;
        private static int _presetTab;
        private static FighterBuild _presetBuild;
        private static string _presetName = "";
        private static Vector2 _presetScroll;
        private static string[] _slotSummary;

        public static bool LiveWindowOpen { get { return _liveWindow; } }
        public static bool PresetWindowOpen { get { return _presetWindow; } }
        public static void CloseLiveWindow() { _liveWindow = false; }
        public static void ClosePresetWindow() { _presetWindow = false; }

        public static void OpenLiveWindow()
        {
            _liveWindow = true;
            _liveSide = 0;
            _liveTab = 0;
            _liveSearch = "";
            _liveScroll = Vector2.zero;
            _liveVersion++;
        }

        public static void OpenPresetWindow(int tab, FighterBuild build)
        {
            _presetWindow = true;
            _presetTab = tab;
            _presetBuild = build;
            _presetScroll = Vector2.zero;
            _slotSummary = null;
        }

        private static FighterBuild LiveBuild()
        {
            return _liveSide == 0 ? ArenaRuntime.LeftBuild : ArenaRuntime.RightBuild;
        }

        private static void DrawLiveWindow(float vw, float vh)
        {
            GUI.enabled = true;
            float w = Mathf.Min(1180f, vw - 24f);
            float h = Mathf.Min(840f, vh - 24f);
            var win = UiTheme.Place(vw, vh, w, h, "livespecials");
            UiTheme.Fill(win, UiTheme.Paper);
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "livespecials");
            GUI.Label(new Rect(win.x + 20f, win.y + 24f, 600f, 32f), "\u2060战斗中调整", UiTheme.Title);
            string hint = _liveTab == 2
                ? "\u2060数值改动立刻生效；点「完成」继续战斗即可。"
                : "\u2060改动先排队；点「继续战斗（应用改动）」后才会同步到场上。被移除的词条不会被条件触发补回来。";
            GUI.Label(new Rect(win.x + 20f, win.y + 60f, win.width - 40f, 20f), hint, UiTheme.Small);

            if (UiTheme.Btn(new Rect(win.x + 20f, win.y + 88f, 110f, 30f), "\u2060左方", _liveSide == 0 ? UiTheme.ButtonOn : UiTheme.Button))
            {
                _liveSide = 0;
                _liveScroll = Vector2.zero;
                _liveVersion++;
            }
            if (UiTheme.Btn(new Rect(win.x + 136f, win.y + 88f, 110f, 30f), "\u2060右方", _liveSide == 1 ? UiTheme.ButtonOn : UiTheme.Button))
            {
                _liveSide = 1;
                _liveScroll = Vector2.zero;
                _liveVersion++;
            }

            if (UiTheme.Btn(new Rect(win.x + 262f, win.y + 88f, 96f, 30f), "\u2060词条", _liveTab == 0 ? UiTheme.TabOn : UiTheme.TabOff))
                SwitchLiveTab(0);
            if (UiTheme.Btn(new Rect(win.x + 362f, win.y + 88f, 96f, 30f), "\u2060助战", _liveTab == 1 ? UiTheme.TabOn : UiTheme.TabOff))
                SwitchLiveTab(1);
            if (UiTheme.Btn(new Rect(win.x + 462f, win.y + 88f, 96f, 30f), "\u2060数值", _liveTab == 2 ? UiTheme.TabOn : UiTheme.TabOff))
                SwitchLiveTab(2);

            if (_liveTab != 2)
            {
                var sr = new Rect(win.x + 574f, win.y + 88f, Mathf.Max(160f, win.width - 594f), 30f);
                _liveSearch = GUI.TextField(sr, _liveSearch ?? "", 40, UiTheme.Field);
                if (string.IsNullOrEmpty(_liveSearch))
                    GUI.Label(new Rect(sr.x + 8f, sr.y + 5f, 300f, 20f),
                        _liveTab == 0 ? "\u2060搜索词条名称 / 说明" : "\u2060搜索助战名称 / 说明", UiTheme.Small);
            }

            var build = LiveBuild();
            if (build == null)
            {
                GUI.Label(new Rect(win.x + 20f, win.y + 140f, win.width - 40f, 24f), "\u2060这一方还没有人物。", UiTheme.Label);
                // 4.29.32：这一支以前直接 return，窗口没有关闭入口，只能等战斗结束
                if (UiTheme.Btn(new Rect(win.xMax - 320f, win.yMax - 58f, 300f, 38f), "\u2060关闭", UiTheme.Button))
                {
                    _liveWindow = false;
                    ArenaRuntime.SetPaused(false);
                }
                return;
            }

            bool left = _liveSide == 0;
            var rect = new Rect(win.x + 20f, win.y + 128f, win.width - 40f, win.height - 128f - 74f);
            if (_liveTab == 0) DrawLiveSpecialTab(rect, build, left);
            else if (_liveTab == 1) DrawLiveSupportTab(rect, build, left);
            else DrawLiveStatTab(rect, build, left);

            float fy = win.yMax - 58f;
            GUI.Label(new Rect(win.x + 20f, fy + 8f, 560f, 24f),
                "\u2060待应用 " + ArenaRuntime.LivePendingCount + " 项" + (ArenaRuntime.LiveApplying ? "（正在应用…）" : ""), UiTheme.Label);
            if (UiTheme.Btn(new Rect(win.xMax - 320f, fy, 300f, 38f), "\u2060继续战斗（应用改动）", UiTheme.ButtonOn))
            {
                _liveWindow = false;
                ArenaRuntime.SetPaused(false);
            }
        }

        private static void SwitchLiveTab(int tab)
        {
            if (_liveTab == tab) return;
            _liveTab = tab;
            _liveScroll = Vector2.zero;
            _liveVersion++;
        }

        private static void DrawLiveSpecialTab(Rect rect, FighterBuild build, bool left)
        {
            var list = ListCached<SpecialInfo>("livespecials", _liveSide + "|" + _liveVersion + "|" + (_liveSearch ?? ""), () =>
            {
                var q = ArenaData.Specials.Where(x => x != null
                    && (string.IsNullOrEmpty(_liveSearch) || Match(x.Name, _liveSearch)
                        || Match(x.Desc, _liveSearch) || Match(x.Key, _liveSearch)));
                return q.OrderByDescending(x => ArenaRuntime.LiveDesiredCopies(left, x.Key) > 0 ? 1 : 0)
                        .ThenBy(x => x.Name, StringComparer.Ordinal)
                        .ToList();
            });

            float rowH = 42f;
            float contentH = Mathf.Max(rect.height, list.Count * rowH + 6f);
            ScrollWheelFallback(rect, ref _liveScroll, contentH);
            _liveScroll = GUI.BeginScrollView(rect, _liveScroll, new Rect(0f, 0f, rect.width - 20f, contentH));
            if (list.Count == 0)
                GUI.Label(new Rect(8f, 10f, rect.width - 40f, 24f), "\u2060没有匹配的词条。", UiTheme.Small);
            else
            {
                int first = Mathf.Max(0, Mathf.FloorToInt(_liveScroll.y / rowH) - 1);
                int last = Mathf.Min(list.Count - 1, first + Mathf.CeilToInt(rect.height / rowH) + 2);
                for (int i = first; i <= last; i++)
                {
                    var sp = list[i];
                    if (sp == null) continue;
                    int want = ArenaRuntime.LiveTargetCopies(left, sp.Key);
                    int desired = ArenaRuntime.LiveDesiredCopies(left, sp.Key);
                    int live = ArenaRuntime.LiveEffectCopies(left, sp.Key);
                    var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                    GUI.Box(r, "", desired > 0 ? UiTheme.Box : UiTheme.BoxDeep);
                    Color old = GUI.color;
                    GUI.color = live == desired ? (desired > 0 ? UiTheme.Green : UiTheme.Ink) : UiTheme.Red;
                    GUI.Label(new Rect(r.x + 8f, r.y + 10f, 152f, 20f), "\u2060" + live + " / " + desired, UiTheme.Small);
                    GUI.color = old;
                    GUI.Label(new Rect(r.x + 166f, r.y + 10f, 220f, 20f), "\u2060" + sp.Name, UiTheme.Label);
                    GUI.Label(new Rect(r.x + 392f, r.y + 10f, Mathf.Max(60f, r.width - 620f), 20f), "\u2060" + Trim(sp.Desc, 90), UiTheme.Small);

                    if (UiTheme.Btn(new Rect(r.xMax - 200f, r.y + 5f, 56f, 30f), "\u2060−1", UiTheme.Button))
                    {
                        int at = build.Specials.LastIndexOf(sp.Key);
                        if (at >= 0) build.Specials.RemoveAt(at);
                        ArenaData.PruneConditions(build);
                        ArenaRuntime.QueueLiveEdit(left, sp.Key);
                        _liveVersion++;
                        break;
                    }
                    if (UiTheme.Btn(new Rect(r.xMax - 138f, r.y + 5f, 56f, 30f), "\u2060＋1", UiTheme.Button))
                    {
                        if (want < Mathf.Clamp(ArenaRuntime.MaxSpecialCopies, 1, 9))
                        {
                            build.Specials.Add(sp.Key);
                            ArenaRuntime.QueueLiveEdit(left, sp.Key);
                        }
                        else ArenaRuntime.ConfigStatus = "\u2060「" + sp.Name + "」最多叠 " + ArenaRuntime.MaxSpecialCopies + " 份";
                        _liveVersion++;
                        break;
                    }
                    if (UiTheme.Btn(new Rect(r.xMax - 76f, r.y + 5f, 68f, 30f), "\u2060移除", UiTheme.Button))
                    {
                        build.Specials.RemoveAll(k => k == sp.Key);
                        ArenaData.PruneConditions(build);
                        ArenaRuntime.QueueLiveEdit(left, sp.Key);
                        _liveVersion++;
                        break;
                    }
                }
            }
            GUI.EndScrollView();
        }

        private static void DrawLiveSupportTab(Rect rect, FighterBuild build, bool left)
        {
            var list = ListCached<SupportInfo>("livesupports", _liveSide + "|" + _liveVersion + "|" + (_liveSearch ?? ""), () =>
            {
                var q = ArenaData.Supports.Where(x => x != null && !string.IsNullOrEmpty(x.Key)
                    && (string.IsNullOrEmpty(_liveSearch) || Match(x.Desc, _liveSearch)
                        || Match(x.Key, _liveSearch) || Match(x.Group, _liveSearch)));
                return q.OrderByDescending(x => ArenaRuntime.LiveHasSupport(left, x.Key) ? 1 : 0)
                        .ThenBy(x => x.Group, StringComparer.Ordinal)
                        .ThenBy(x => x.Key, StringComparer.Ordinal)
                        .ToList();
            });

            float rowH = 42f;
            float contentH = Mathf.Max(rect.height, list.Count * rowH + 6f);
            ScrollWheelFallback(rect, ref _liveScroll, contentH);
            _liveScroll = GUI.BeginScrollView(rect, _liveScroll, new Rect(0f, 0f, rect.width - 20f, contentH));
            if (list.Count == 0)
                GUI.Label(new Rect(8f, 10f, rect.width - 40f, 24f), "\u2060没有匹配的助战。", UiTheme.Small);
            else
            {
                int first = Mathf.Max(0, Mathf.FloorToInt(_liveScroll.y / rowH) - 1);
                int last = Mathf.Min(list.Count - 1, first + Mathf.CeilToInt(rect.height / rowH) + 2);
                for (int i = first; i <= last; i++)
                {
                    var sp = list[i];
                    if (sp == null) continue;
                    bool sel = ArenaRuntime.LiveHasSupport(left, sp.Key);
                    int live = ArenaRuntime.LiveSupportCopies(left, sp.Key);
                    var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                    GUI.Box(r, "", sel ? UiTheme.Box : UiTheme.BoxDeep);
                    Color old = GUI.color;
                    GUI.color = sel == (live > 0) ? (sel ? UiTheme.Green : UiTheme.Ink) : UiTheme.Red;
                    GUI.Label(new Rect(r.x + 8f, r.y + 10f, 120f, 20f),
                        "\u2060" + (sel ? "已选" : "未选") + " · 场上 " + live, UiTheme.Small);
                    GUI.color = old;
                    GUI.Label(new Rect(r.x + 138f, r.y + 2f, Mathf.Max(80f, r.width - 300f), 20f),
                        "\u2060" + Trim(string.IsNullOrEmpty(sp.Desc) ? sp.Key : sp.Desc, 60), UiTheme.Label);
                    GUI.Label(new Rect(r.x + 138f, r.y + 21f, Mathf.Max(80f, r.width - 300f), 16f),
                        "\u2060" + sp.Key + (string.IsNullOrEmpty(sp.Group) ? "" : "　" + sp.Group), UiTheme.Chip);
                    if (UiTheme.Btn(new Rect(r.xMax - 152f, r.y + 5f, 72f, 30f),
                            sel ? "\u2060移除" : "\u2060添加", sel ? UiTheme.Button : UiTheme.ButtonOn))
                    {
                        ArenaRuntime.QueueLiveSupportEdit(left, sp.Key);
                        _liveVersion++;
                        break;
                    }
                }
            }
            GUI.EndScrollView();
        }

        private static void DrawLiveStatTab(Rect rect, FighterBuild build, bool left)
        {
            float rowH = 40f;
            float contentH = Mathf.Max(rect.height, StatRows.Length * rowH + 6f);
            ScrollWheelFallback(rect, ref _liveScroll, contentH);
            _liveScroll = GUI.BeginScrollView(rect, _liveScroll, new Rect(0f, 0f, rect.width - 20f, contentH));
            for (int i = 0; i < StatRows.Length; i++)
            {
                string key = StatRows[i][0];
                string ovKey = key == "yinyang" ? "inner" : key;
                string label = StatRows[i][1];
                var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                int equipVal = ArenaRuntime.LiveEquipEffect(left, ovKey);
                int bookVal = ArenaRuntime.LiveBookEffect(left, ovKey);
                int talentVal = ArenaRuntime.LiveTalentEffect(left, ovKey);
                // 4.23.37：场上 CombatStat 的字段是「自身 + 武学 + 装备」，天赋那层挂在 CombatStatItem 上，
                // 这里补上天赋才是玩家看到的总量（改数值时传回去的也是总量）。
                int cur = ArenaRuntime.LiveStatValue(left, key) + talentVal;
                bool has = ArenaRuntime.LiveHasOverride(left, ovKey, out int ovVal);
                GUI.Box(r, "", has ? UiTheme.Box : UiTheme.BoxDeep);

                GUI.Label(new Rect(r.x + 8f, r.y + 8f, 110f, 22f), label, UiTheme.Label);
                // 4.23.32：符号统一交给 Zh.Sign（武学 / 装备可能是负加成）
                // 4.23.37：天赋被动那一份也一并显示
                GUI.Label(new Rect(r.x + 118f, r.y + 8f, Mathf.Max(150f, r.xMax - 300f - 130f), 22f),
                    has ? cur + "（自身 " + ovVal
                        + (bookVal != 0 ? "　武学 " + Zh.Sign(bookVal) : "")
                        + (equipVal != 0 ? "　装备 " + Zh.Sign(equipVal) : "")
                        + (talentVal != 0 ? "　技能 " + Zh.Sign(talentVal) : "") + "）"
                        : cur + (bookVal != 0 || equipVal != 0 || talentVal != 0
                            ? "（含" + ExtraText(bookVal, equipVal, talentVal) + "）"
                            : ""), UiTheme.Small);

                float bx = r.xMax - 300f;
                if (UiTheme.Btn(new Rect(bx, r.y + 6f, 42f, 26f), "-10", UiTheme.Button))
                {
                    ArenaRuntime.SetLiveOverride(left, ovKey, cur - 10);
                    _liveVersion++;
                    break;
                }
                if (UiTheme.Btn(new Rect(bx + 46f, r.y + 6f, 36f, 26f), "-1", UiTheme.Button))
                {
                    ArenaRuntime.SetLiveOverride(left, ovKey, cur - 1);
                    _liveVersion++;
                    break;
                }
                if (UiTheme.Btn(new Rect(bx + 86f, r.y + 6f, 36f, 26f), "+1", UiTheme.Button))
                {
                    ArenaRuntime.SetLiveOverride(left, ovKey, cur + 1);
                    _liveVersion++;
                    break;
                }
                if (UiTheme.Btn(new Rect(bx + 126f, r.y + 6f, 42f, 26f), "+10", UiTheme.Button))
                {
                    ArenaRuntime.SetLiveOverride(left, ovKey, cur + 10);
                    _liveVersion++;
                    break;
                }
                if (UiTheme.Btn(new Rect(bx + 174f, r.y + 6f, 70f, 26f), "\u2060重置", UiTheme.Button))
                {
                    ArenaRuntime.SetLiveOverride(left, ovKey, -1);
                    _liveVersion++;
                    break;
                }
            }
            GUI.EndScrollView();
        }

        private static void DrawPresetWindow(float vw, float vh)
        {
            GUI.enabled = true;
            ArenaData.EnsurePresetStore();
            float w = Mathf.Min(940f, vw - 24f);
            float h = Mathf.Min(760f, vh - 24f);
            var win = UiTheme.Place(vw, vh, w, h, "presets");
            UiTheme.Fill(win, UiTheme.Paper);
            UiTheme.HandleDrag(UiTheme.TitleBar(win), "presets");
            GUI.Label(new Rect(win.x + 20f, win.y + 24f, 460f, 32f), "\u2060预设 / 存档位", UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.x + 20f, win.y + 64f, 120f, 32f), "\u2060词条预设", _presetTab == 0 ? UiTheme.TabOn : UiTheme.TabOff)) _presetTab = 0;
            if (UiTheme.Btn(new Rect(win.x + 148f, win.y + 64f, 120f, 32f), "\u2060存档位", _presetTab == 1 ? UiTheme.TabOn : UiTheme.TabOff)) _presetTab = 1;
            if (UiTheme.Btn(new Rect(win.xMax - 100f, win.y + 64f, 80f, 32f), "\u2060关闭", UiTheme.Button)) _presetWindow = false;
            if (_presetTab == 0) DrawPresetTab(win);
            else DrawSlotTab(win);
        }

        private static void DrawPresetTab(Rect win)
        {
            var build = _presetBuild ?? ArenaRuntime.LeftBuild;
            GUI.Label(new Rect(win.x + 20f, win.y + 104f, win.width - 40f, 20f),
                "\u2060只保存词条勾选、自带词条开关和这些词条的条件；技能 / 武学 / 装备 / 助战请用「存档位」。", UiTheme.Small);
            if (build == null)
            {
                GUI.Label(new Rect(win.x + 20f, win.y + 136f, win.width - 40f, 24f), "\u2060当前没有可操作的人物。", UiTheme.Label);
                return;
            }
            float top = win.y + 132f;
            var nr = new Rect(win.x + 20f, top, win.width - 200f, 32f);
            _presetName = GUI.TextField(nr, _presetName ?? "", 40, UiTheme.Field);
            if (string.IsNullOrEmpty(_presetName))
                GUI.Label(new Rect(nr.x + 8f, nr.y + 6f, 400f, 20f), "\u2060预设名称（同名覆盖）", UiTheme.Small);
            if (UiTheme.Btn(new Rect(nr.xMax + 8f, top, 150f, 32f), "\u2060保存当前", UiTheme.ButtonOn))
            {
                string name = (_presetName ?? "").Trim();
                if (name.Length == 0) name = string.IsNullOrEmpty(build.DisplayName) ? "未命名" : build.DisplayName;
                if (ArenaData.SavePreset(build, name))
                {
                    _presetName = name;
                    ArenaRuntime.ConfigStatus = "\u2060已保存预设：" + name;
                }
            }

            float listTop = top + 44f;
            var rect = new Rect(win.x + 20f, listTop, win.width - 40f, win.yMax - 20f - listTop);
            var list = ArenaData.SpecialPresets;
            float rowH = 46f;
            float contentH = Mathf.Max(rect.height, list.Count * rowH + 6f);
            ScrollWheelFallback(rect, ref _presetScroll, contentH);
            _presetScroll = GUI.BeginScrollView(rect, _presetScroll, new Rect(0f, 0f, rect.width - 20f, contentH));
            if (list.Count == 0)
                GUI.Label(new Rect(8f, 10f, rect.width - 40f, 24f), "\u2060还没有预设：勾选词条后在上面输入名称保存。", UiTheme.Small);
            else
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var p = list[i];
                    if (p == null) continue;
                    var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                    GUI.Box(r, "", UiTheme.Box);
                    GUI.Label(new Rect(r.x + 10f, r.y + 4f, 360f, 20f), "\u2060" + p.Name, UiTheme.Label);
                    GUI.Label(new Rect(r.x + 10f, r.y + 22f, 480f, 16f),
                        "\u2060词条 " + p.Specials.Count + " 条　自带开关 " + p.Disabled.Count + " 项", UiTheme.Small);
                    if (UiTheme.Btn(new Rect(r.xMax - 190f, r.y + 6f, 86f, 30f), "\u2060套用", UiTheme.ButtonOn))
                    {
                        ArenaData.ApplyPreset(p, build);
                        MarkDirty();
                        ArenaRuntime.ConfigStatus = "\u2060已套用预设：" + p.Name;
                    }
                    if (UiTheme.Btn(new Rect(r.xMax - 96f, r.y + 6f, 86f, 30f), "\u2060删除", UiTheme.Button))
                    {
                        string name = p.Name;
                        if (ArenaData.DeletePreset(name)) ArenaRuntime.ConfigStatus = "\u2060已删除预设：" + name;
                        break;
                    }
                }
            }
            GUI.EndScrollView();
        }

        private static string SlotSummary(int i)
        {
            if (_slotSummary == null)
            {
                _slotSummary = new string[ArenaData.SlotCount];
                for (int k = 0; k < ArenaData.SlotCount; k++)
                {
                    var sb = ArenaData.SlotBuilds[k];
                    if (sb == null)
                    {
                        _slotSummary[k] = "（空）";
                        continue;
                    }
                    try
                    {
                        var b = ArenaData.BuildFromSaved(sb);
                        _slotSummary[k] = (sb.Name ?? "") + "　词条 " + (b.Specials != null ? b.Specials.Count : 0)
                            + "　技能 " + (b.Talents != null ? b.Talents.Count : 0)
                            + "　武学 " + (b.Books != null ? b.Books.Count : 0);
                    }
                    catch { _slotSummary[k] = sb.Name ?? ""; }
                }
            }
            return _slotSummary[i] ?? "（空）";
        }

        /// <summary>4.29.2：连战模式的存档位 —— 一个槽存一整套名单（以前这里只认 LeftBuild / RightBuild，存了读不回名单）。</summary>
        private static void DrawChainSlotTab(Rect win)
        {
            string hint = NetSession.Live
                ? "\u2060连战模式：一个槽存整队名单（最多 12 队），联机时只能存 / 读自己这一队。"
                : "\u2060连战模式：一个槽存整队名单（最多 12 队），左右两队各存各的。";
            GUI.Label(new Rect(win.x + 20f, win.y + 104f, win.width - 40f, 20f), hint, UiTheme.Small);
            float listTop = win.y + 130f;
            var rect = new Rect(win.x + 20f, listTop, win.width - 40f, win.yMax - 20f - listTop);
            float rowH = 46f;
            float contentH = Mathf.Max(rect.height, ArenaData.SlotCount * rowH + 6f);
            ScrollWheelFallback(rect, ref _presetScroll, contentH);
            _presetScroll = GUI.BeginScrollView(rect, _presetScroll, new Rect(0f, 0f, rect.width - 20f, contentH));
            for (int i = 0; i < ArenaData.SlotCount; i++)
            {
                var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                bool used = ArenaData.HasSquadSlot(i);
                GUI.Box(r, "", used ? UiTheme.Box : UiTheme.BoxDeep);
                GUI.Label(new Rect(r.x + 10f, r.y + 12f, 62f, 20f), "\u2060槽 " + (i + 1), UiTheme.Label);
                GUI.Label(new Rect(r.x + 76f, r.y + 6f, Mathf.Max(80f, r.width - 520f), 34f),
                    "\u2060" + ArenaData.SquadSlotSummary(i), UiTheme.Small);
                if (UiTheme.Btn(new Rect(r.xMax - 436f, r.y + 6f, 82f, 30f), "\u2060存我队", UiTheme.Button))
                {
                    if (ArenaData.SaveSquadSlot(i, ArenaRuntime.ChainLeft))
                        ArenaRuntime.ConfigStatus = "\u2060我这一队（" + ArenaRuntime.ChainLeft.Count + " 人）已存入槽 " + (i + 1);
                    else
                        ArenaRuntime.ConfigStatus = "\u2060我这一队还没有人，先加上再存";
                }
                // 联机时右边那一队归对面自己排，存 / 读都锁住
                bool netLockSquad = NetSession.Live;
                bool prevEnA = GUI.enabled;
                if (netLockSquad) GUI.enabled = false;
                if (UiTheme.Btn(new Rect(r.xMax - 348f, r.y + 6f, 82f, 30f), "\u2060存右队", UiTheme.Button))
                {
                    if (ArenaData.SaveSquadSlot(i, ArenaRuntime.ChainRight))
                        ArenaRuntime.ConfigStatus = "\u2060右方这一队（" + ArenaRuntime.ChainRight.Count + " 人）已存入槽 " + (i + 1);
                }
                GUI.enabled = prevEnA;
                if (UiTheme.Btn(new Rect(r.xMax - 258f, r.y + 6f, 76f, 30f), "\u2060读我队", UiTheme.Button))
                {
                    var squad = ArenaData.LoadSquadSlot(i);
                    if (squad.Count > 0)
                    {
                        ArenaRuntime.ChainLeft = squad;
                        ArenaRuntime.OnChainQueueChanged();
                        MarkDirty();
                        ArenaRuntime.ConfigStatus = "\u2060槽 " + (i + 1) + " 的 " + squad.Count + " 人已读给我这一队";
                    }
                    else ArenaRuntime.ConfigStatus = "\u2060槽 " + (i + 1) + " 是空的";
                }
                bool prevEnB = GUI.enabled;
                if (netLockSquad) GUI.enabled = false;
                if (UiTheme.Btn(new Rect(r.xMax - 176f, r.y + 6f, 76f, 30f), "\u2060读右队", UiTheme.Button))
                {
                    var squad = ArenaData.LoadSquadSlot(i);
                    if (squad.Count > 0)
                    {
                        ArenaRuntime.ChainRight = squad;
                        ArenaRuntime.OnChainQueueChanged();
                        MarkDirty();
                        ArenaRuntime.ConfigStatus = "\u2060槽 " + (i + 1) + " 的 " + squad.Count + " 人已读给右方";
                    }
                }
                GUI.enabled = prevEnB;
                if (UiTheme.Btn(new Rect(r.xMax - 94f, r.y + 6f, 84f, 30f), "\u2060清空", UiTheme.Button))
                    ArenaData.ClearSquadSlot(i);
            }
            GUI.EndScrollView();
        }

        private static void DrawSlotTab(Rect win)
        {
            // 4.29.2：连战模式下存档位存的是「整队名单」——以前这里只认 LeftBuild / RightBuild，
            // 连战用的是 ChainLeft / ChainRight，所以存了也读不回名单里。
            if (ArenaRuntime.ChainMode) { DrawChainSlotTab(win); return; }

            // 4.26.9：联机时对面那侧归他自己调，说明文字也跟着变
            string slotHint = NetSession.Live
                ? "\u2060存档位保存整套配置（技能 / 武学 / 装备 / 助战 / 词条），联机时只能存 / 读自己这一侧。"
                : "\u2060存档位保存整套配置（技能 / 武学 / 装备 / 助战 / 词条），随时读回左右任意一侧。";
            GUI.Label(new Rect(win.x + 20f, win.y + 104f, win.width - 40f, 20f), slotHint, UiTheme.Small);
            float listTop = win.y + 130f;
            var rect = new Rect(win.x + 20f, listTop, win.width - 40f, win.yMax - 20f - listTop);
            float rowH = 46f;
            float contentH = Mathf.Max(rect.height, ArenaData.SlotCount * rowH + 6f);
            ScrollWheelFallback(rect, ref _presetScroll, contentH);
            _presetScroll = GUI.BeginScrollView(rect, _presetScroll, new Rect(0f, 0f, rect.width - 20f, contentH));
            for (int i = 0; i < ArenaData.SlotCount; i++)
            {
                var r = new Rect(0f, i * rowH, rect.width - 20f, rowH - 4f);
                bool used = ArenaData.SlotBuilds[i] != null;
                GUI.Box(r, "", used ? UiTheme.Box : UiTheme.BoxDeep);
                GUI.Label(new Rect(r.x + 10f, r.y + 12f, 62f, 20f), "\u2060槽 " + (i + 1), UiTheme.Label);
                GUI.Label(new Rect(r.x + 76f, r.y + 6f, Mathf.Max(80f, r.width - 520f), 34f), "\u2060" + SlotSummary(i), UiTheme.Small);
                if (UiTheme.Btn(new Rect(r.xMax - 436f, r.y + 6f, 82f, 30f), "\u2060存左", UiTheme.Button))
                {
                    if (ArenaRuntime.LeftBuild != null && ArenaData.SaveSlot(i, ArenaRuntime.LeftBuild))
                    {
                        _slotSummary = null;
                        ArenaRuntime.ConfigStatus = "\u2060左方已存入槽 " + (i + 1);
                    }
                }
                // 4.26.9：联机时「存右 / 读右」会改到对面的人物，禁用
                bool netLockR = NetSession.Live;
                bool prevEnR = GUI.enabled;
                if (netLockR) GUI.enabled = false;
                if (UiTheme.Btn(new Rect(r.xMax - 348f, r.y + 6f, 82f, 30f), "\u2060存右", UiTheme.Button))
                {
                    if (ArenaRuntime.RightBuild != null && ArenaData.SaveSlot(i, ArenaRuntime.RightBuild))
                    {
                        _slotSummary = null;
                        ArenaRuntime.ConfigStatus = "\u2060右方已存入槽 " + (i + 1);
                    }
                }
                if (UiTheme.Btn(new Rect(r.xMax - 258f, r.y + 6f, 76f, 30f), "\u2060读左", UiTheme.Button))
                {
                    var b = ArenaData.LoadSlot(i);
                    if (b != null)
                    {
                        ArenaRuntime.LeftBuild = b;
                        MarkDirty();
                        ArenaRuntime.ConfigStatus = "\u2060槽 " + (i + 1) + " 已读给左方";
                    }
                }
                if (UiTheme.Btn(new Rect(r.xMax - 176f, r.y + 6f, 76f, 30f), "\u2060读右", UiTheme.Button))
                {
                    var b = ArenaData.LoadSlot(i);
                    if (b != null)
                    {
                        ArenaRuntime.RightBuild = b;
                        MarkDirty();
                        ArenaRuntime.ConfigStatus = "\u2060槽 " + (i + 1) + " 已读给右方";
                    }
                }
                GUI.enabled = prevEnR;
                if (UiTheme.Btn(new Rect(r.xMax - 94f, r.y + 6f, 84f, 30f), "\u2060清空", UiTheme.Button))
                {
                    ArenaData.ClearSlot(i);
                    _slotSummary = null;
                }
            }
            GUI.EndScrollView();
        }
    }
}
