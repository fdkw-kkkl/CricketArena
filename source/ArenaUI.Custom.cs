using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.29.23 / 4.29.25：选人界面的「自制」入口——新建 / 编辑 / 删除自制词条、自制武学与自制助战，改完写回
    /// BepInEx/config/lom.cricketarena_custom_content.json（写盘前备份 .before_edit.bak）。
    /// </summary>
    public partial class ArenaOverlay
    {
        private static readonly string[] CustomTabs = { "词条", "武学", "助战", "技能", "装备", "教程" };
        private static readonly string[] DeltaKeys = ArenaData.CustomStatKeys.Where(k => ArenaData.OverrideIndex(k) >= 0).ToArray();
        private static bool _customWindow;
        private static int _customTab;            // 0 = 词条，1 = 武学，2 = 助战，3 = 技能，4 = 装备，5 = 教程
        private static int _customSel;
        private static string _customMsg = "";
        private static float _clearConfirmUntil = -1f;
        private static int _clearVersion;
        private static float _reloadConfirmUntil = -1f;
        private static Vector2 _customListScroll;
        private static Vector2 _customBodyScroll;
        private static Vector2 _customPickScroll;
        private static CustomStep _customStepTarget;
        private static int _customPickMode;       // 0 关，1 选原版词条，2 选词条（自制 / 原版，满级送），3 选内容包，4 选原版助战，5 选原版技能（载体），6 选满级赠技，7 为某一步选择原版词条，8 习得附带，9 头像，10 逐级赠技，11 技能规则目标（词条/助战/技能），12 技能规则要触发的自制技能
        private static string _customPickSearch = "";
        private static int _customTalentLevel = 1;   // 4.29.43：逐级赠技编辑器当前查看的等级

        /// <summary>4.29.33：27 个数值键与中文名统一放在 ArenaData（列表行文案、自制技能说明也用同一份，避免两处名字对不上）。</summary>
        private static readonly string[] CustomStatKeys = ArenaData.CustomStatKeys;
        private static readonly string[] CustomStatNames = ArenaData.CustomStatNames;

        /// <summary>键 → 中文名；不认识的键原样返回。</summary>
        private static string StatName(string key)
        {
            string k = (key ?? "").Trim().ToLowerInvariant();
            int i = Array.IndexOf(CustomStatKeys, k);
            return i >= 0 ? CustomStatNames[i] : k;
        }

        /// <summary>中文名 + 键，例如「血量 hp」——玩家既看得懂，也知道 JSON 里该写什么。</summary>
        private static string StatLabel(string key)
        {
            string k = (key ?? "").Trim().ToLowerInvariant();
            int i = Array.IndexOf(CustomStatKeys, k);
            return i >= 0 ? CustomStatNames[i] + " " + CustomStatKeys[i] : k;
        }

        /// <summary>原版词条 key → 「名字 [key]」。</summary>
        private static string SpecialName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            var sp = ArenaData.GetSpecial(key.Trim());
            if (sp == null) return key;
            return string.IsNullOrEmpty(sp.Name) ? key : (sp.Name + " [" + key + "]");
        }

        /// <summary>原版技能 Id → 「名字 [Id]」。</summary>
        private static string TalentName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            var t = ArenaData.GetTalent(id.Trim());
            if (t == null) return id;
            return string.IsNullOrEmpty(t.Name) ? id : (t.Name + " [" + id + "]");
        }

/// <summary>4.29.33：词条 key → 「名字 [key]」，自制词条与原版词条都认。</summary>
        private static string AnySpecialName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string k = key.Trim();
            if (ArenaData.IsCustomKey(k))
            {
                var d = ArenaData.GetCustomSpecial(k);
                return d != null && !string.IsNullOrEmpty(d.name) ? (d.name + " [" + k + "]") : k;
            }
            return SpecialName(k);
        }

        // 4.29.27：加上「对面倒下时」（kill）与「本回合结束时」（end）
        private static readonly string[] CustomWhenKeys = { "add", "round", "hurt", "hit", "kill", "end" };
        private static readonly string[] CustomWhenNames = { "开战一次", "每N回合", "挨打时", "打中时", "对面倒下时", "本回合结束时" };
        private static readonly string[] CustomOpKeys = { "stat", "heal", "stamina", "damage", "effect" };
        private static readonly string[] CustomOpNames = { "加数值", "回血", "回气", "扣血", "挂原版词条" };
        private static readonly string[] CustomTargetKeys = { "self", "foe" };
        private static readonly string[] CustomTargetNames = { "自己", "对面" };
        private const float SkillRuleCardH = 252f;
        private const float SkillRuleCardGap = 8f;
        // 4.29.49：规范条件的快捷入口属于「自制内容」编辑器（境界、毒麻、绝对值、攻防等），不再挤在通用条件弹窗里。
        private static readonly string[] CustomCondQuickLabels =
        {
            "境界一", "境界二", "境界三", "中毒", "麻痹", "当前血量<500", "血量<50%", "当前气力<50", "气力<30%",
            "第3回合起", "攻击≥150", "防御≥80", "暗器伤害≥30", "绝招伤害≥50", "受伤时", "未受伤", "对手血<50%", "对手境界二+"
        };
        private static readonly string[] CustomCondQuickValues =
        {
            "realm>=1", "realm>=2", "realm>=3", "poison>0", "para>0", "hpv<500", "hp<50", "mpv<50", "mp<30",
            "round>=3", "atk>=150", "def>=80", "wdmg>=30", "udmg>=50", "hurt", "safe", "foehp<50", "foerealm>=2"
        };

        private static float CustomCondQuickHeight(float width)
        {
            return 20f + CondChipRows(width, CustomCondQuickLabels) * 34f;
        }

        private static bool CustomCondHasClause(string current, string clause)
        {
            if (string.IsNullOrEmpty(current) || string.IsNullOrEmpty(clause)) return false;
            string[] parts = current.Split(new[] { '&', '|', '+', ';', ',', '，', '、', ':', '#', '＃' },
                StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
                if (string.Equals(parts[i].Trim(), clause, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>在自制词条/助战/技能规则的条件输入框下追加规范条件；返回绘制后的 y。</summary>
        private static float DrawCustomCondQuick(float x, float y, float width, string current, Action<string> changed)
        {
            GUI.Label(new Rect(x, y, width, 18f), "快捷追加条件（点一下接到现有条件后；再点相同项不会重复）", UiTheme.Small);
            y += 20f;
            int rows = DrawCondChips(x, y, width, 0f, 1f, CustomCondQuickLabels, CustomCondQuickValues, current,
                delegate (string v)
                {
                    if (!CustomCondHasClause(current, v))
                        changed(CondAppend(current, v));
                });
            return y + rows * 34f;
        }

        private static void OpenCustomWindow(int tab)
        {
            _exampleTab = -1;
            _customWindow = true;
            _customTab = Mathf.Clamp(tab, 0, 5);
            _customSel = -1;
            _customMsg = "";
            _clearConfirmUntil = _reloadConfirmUntil = -1f;
            _customPickMode = 0;
            _customTalentLevel = 1;
            // 4.29.32：重开时滚动位置与选择器搜索词也要归零，否则列表停在旧位置、选择器带着旧过滤词
            _customListScroll = Vector2.zero;
            _customBodyScroll = Vector2.zero;
            _customPickScroll = Vector2.zero;
            _customPickSearch = "";
            _customTutorialPage = 0;
            _customTutorialSynced = -1;
            _customTutorialScroll = Vector2.zero;
            ArenaData.ReloadIfChanged();
        }

        private static int CustomCount
        {
            get
            {
                if (_customTab == 0) return ArenaData.CustomSpecials.Count;
                if (_customTab == 1) return ArenaData.CustomBooks.Count;
                if (_customTab == 3) return ArenaData.CustomSkills.Count;
                if (_customTab == 4) return ArenaData.CustomEquips.Count;   // 4.29.29：自制装备
                if (_customTab == 5) return 0;
                return ArenaData.CustomSupports.Count;
            }
        }

        private static CustomSpecialDef CustomSpecialDefAt(int i)
        {
            if (i < 0 || i >= ArenaData.CustomSpecials.Count) return null;
            return ArenaData.CustomSpecials[i];
        }

        private static CustomBookDef CustomBookDefAt(int i)
        {
            // 4.29.26：技能与武学同一种定义结构（CustomSkillDef : CustomBookDef），编辑器主体直接复用。
            if (_customTab == 3)
            {
                if (i < 0 || i >= ArenaData.CustomSkills.Count) return null;
                return ArenaData.CustomSkills[i];
            }
            // 4.29.29：自制装备也是「等级 × 每级数值」的形状，编辑器主体直接复用武学那一套。
            if (_customTab == 4)
            {
                if (i < 0 || i >= ArenaData.CustomEquips.Count) return null;
                return ArenaData.CustomEquips[i];
            }
            if (i < 0 || i >= ArenaData.CustomBooks.Count) return null;
            return ArenaData.CustomBooks[i];
        }

        /// <summary>4.29.25：自制助战与自制词条同一种定义结构（baseEffects + steps）。</summary>
        private static CustomSpecialDef CustomSupportDefAt(int i)
        {
            if (i < 0 || i >= ArenaData.CustomSupports.Count) return null;
            return ArenaData.CustomSupports[i];
        }

        private static string CustomItemName(int i)
        {
            if (_customTab == 0)
            {
                var d = CustomSpecialDefAt(i);
                if (d == null) return "";
                return string.IsNullOrEmpty(d.name) ? d.id : d.name;
            }
            if (_customTab == 2)
            {
                var s = CustomSupportDefAt(i);
                if (s == null) return "";
                return string.IsNullOrEmpty(s.name) ? s.id : s.name;
            }
            var b = CustomBookDefAt(i);
            if (b == null) return "";
            return string.IsNullOrEmpty(b.name) ? b.id : b.name;
        }

        private static string CustomItemId(int i)
        {
            if (_customTab == 0) { var d = CustomSpecialDefAt(i); return d == null ? "" : d.id; }
            if (_customTab == 2) { var s = CustomSupportDefAt(i); return s == null ? "" : s.id; }
            var b = CustomBookDefAt(i);
            return b == null ? "" : b.id;
        }

        private static void DrawCustomWindow(float vw, float vh)
        {
            float w = Mathf.Min(940f, vw - 40f);
            float h = Mathf.Min(660f, vh - 30f);
            var win = UiTheme.Place(vw, vh, w, h, "customedit");
            // 4.29.26（需求②）：这里原本没有画底板，窗口背后还是能点到下面的按钮（误触）。补一层和别的弹层一样的底。
            GUI.Box(win, "", UiTheme.Window);
            // 4.29.29（需求②）：先把自己这一层的控件关掉。选择器是后画的、盖在上面，
            // 但 IMGUI 里先画的按钮仍然吃得到点击——关掉 GUI.enabled 才真的点不到。
            GUI.enabled = _customPickMode == 0 && _customTab != 5;
            GUI.Label(new Rect(win.x + 24f, win.y + 14f, 120f, 30f), "自制内容", UiTheme.Title);
            bool editing = _customTab != 5 && _customPickMode == 0;
            UiTheme.LabelFit(new Rect(win.x + 150f, win.y + 20f, Mathf.Max(0f, w - 564f), 22f),
                _customTab == 5 ? "先看「第一次做」，再按需查阅" : "我的" + CustomTabs[_customTab] + "  " + CustomCount + " 条", UiTheme.Small);
            GUI.enabled = _customPickMode == 0;
            if (UiTheme.Btn(new Rect(win.xMax - 106f, win.y + 16f, 82f, 30f), "关闭", UiTheme.Button))
            {
                GUI.enabled = true;
                _customWindow = false;
                _customPickMode = 0;
                return;
            }
            GUI.enabled = _customPickMode == 0 && _customTab != 5;
            if (UiTheme.Btn(new Rect(win.xMax - 206f, win.y + 16f, 92f, 30f), "保存全部", UiTheme.ButtonOn))
            {
                string err;
                if (ArenaData.SaveCustomContent(out err))
                {
                    MarkDirty();   // 4.29.28：保存后列表缓存要失效，否则助战 / 词条列表还是保存前那一份
                    _customSel = Mathf.Clamp(_customSel, -1, CustomCount - 1);
                    _customMsg = "已保存全部作品。返回选人界面，把新内容加给角色后再试战。";
                    if (ArenaData.UnregisteredSkills > 0)
                        _customMsg = "已保存。还有 " + ArenaData.UnregisteredSkills + " 条技能载体无效，请更换或点「独立技能」清空。";
                }
                else _customMsg = "保存失败：" + err;
            }
            GUI.enabled = editing && _customSel >= 0 && _customSel < CustomCount;
            if (UiTheme.Btn(new Rect(win.xMax - 306f, win.y + 16f, 92f, 30f), "删除所选", UiTheme.Button))
                DeleteCustomSelected();
            GUI.enabled = editing;
            if (UiTheme.Btn(new Rect(win.xMax - 406f, win.y + 16f, 92f, 30f), "新建", UiTheme.Button))
            {
                AddCustomBlank();
                _customListScroll.y = (_customSel + 1) * 50f;
            }
            // 右侧给内容包按钮留足空间，其余宽度平分给五个页签。
            bool host = NetSession.IsHost && NetSession.State == NetState.Lobby;
            float gap = 5f;
            float packW = Mathf.Min(92f, (w - 48f) / 8f - gap);
            float packX = win.xMax - 24f - (host ? 3 : 2) * (packW + gap) + gap;
            float step = (packX - win.x - 24f) / CustomTabs.Length;
            GUI.enabled = _customPickMode == 0;
            for (int tab = 0; tab < CustomTabs.Length; tab++)
            {
                if (UiTheme.Btn(new Rect(win.x + 24f + tab * step, win.y + 52f, step - gap, 30f),
                    CustomTabs[tab], _customTab == tab ? UiTheme.TabOn : UiTheme.TabOff))
                { _customTab = tab; _customSel = -1; _clearConfirmUntil = _reloadConfirmUntil = -1f; _customBodyScroll = _customListScroll = Vector2.zero; }
            }
            if (host)
            {
                if (UiTheme.Btn(new Rect(packX, win.y + 52f, packW, 30f), "发给对面", UiTheme.Button))
                {
                    NetSession.SendCustomPack();
                    _customMsg = NetSession.Status;
                }
                packX += packW + gap;
            }
            if (UiTheme.Btn(new Rect(packX, win.y + 52f, packW, 30f), "导入包", UiTheme.Button))
            {
                _customPickMode = 3;
                _customPickSearch = "";
            }
            if (UiTheme.Btn(new Rect(packX + packW + gap, win.y + 52f, packW, 30f), "导出包", UiTheme.Button))
            {
                string path, err;
                if (ArenaData.ExportPackAuto(out path, out err)) _customMsg = "已导出内容包：" + path;
                else _customMsg = "导出失败：" + err;
            }

            GUI.enabled = _customPickMode == 0;
            var listRect = new Rect(win.x + 24f, win.y + 92f, 260f, win.height - 92f - 54f);
            var bodyRect = new Rect(win.x + 296f, win.y + 92f, win.width - 320f, win.height - 92f - 54f);
            if (_customTab == 5) DrawCustomTutorial(new Rect(win.x + 24f, win.y + 92f, win.width - 48f, win.height - 92f - 54f));
            else { DrawCustomList(listRect); DrawCustomBody(bodyRect); }

            bool canClear = editing && ArenaData.CustomTotal() > 0 && !NetSession.InBattle && !NetSession.StartAsked;
            bool clearing = canClear && _clearVersion == ArenaData.CustomVersion && Time.realtimeSinceStartup < _clearConfirmUntil;
            if (canClear && UiTheme.Btn(new Rect(win.x + 24f, win.yMax - 44f, 130f, 30f),
                clearing ? "确认全部清空" : "备份并清空", UiTheme.Button))
            {
                _reloadConfirmUntil = -1f;
                _clearConfirmUntil = -1f;
                if (ArenaData.CustomEdited) _customMsg = "有未保存的作品，请先保存全部或重读。";
                else if (!clearing)
                {
                    _clearVersion = ArenaData.CustomVersion;
                    _clearConfirmUntil = Time.realtimeSinceStartup + 5f;
                }
                else if (ArenaData.ArchiveCustomContent(out string archive, out string error))
                {
                    MarkDirty();
                    _customSel = -1;
                    _customBodyScroll = _customListScroll = Vector2.zero;
                    _customMsg = "已清空五类作品。点「导入包」恢复 " + Path.GetFileName(archive);
                }
                else _customMsg = "操作未完成 · " + error;
            }
            bool confirming = Time.realtimeSinceStartup < _reloadConfirmUntil;
            if (UiTheme.Btn(new Rect(win.xMax - 122f, win.yMax - 44f, 98f, 30f),
                confirming ? "确认重读" : "重读", UiTheme.Button))
            {
                _clearConfirmUntil = -1f;
                if (!confirming)
                {
                    _reloadConfirmUntil = Time.realtimeSinceStartup + 5f;
                }
                else
                {
                    _reloadConfirmUntil = -1f;
                    int previous = ArenaData.CustomVersion;
                    if (System.IO.File.Exists(Plugin.CustomContentPath)) ArenaData.LoadCustomContent();
                    if (previous == ArenaData.CustomVersion) _customMsg = "重读失败，请检查配置文件和报告。";
                    else
                    {
                        _customSel = -1;
                        _customBodyScroll = _customListScroll = Vector2.zero;
                        MarkDirty();
                        _customMsg = "已从磁盘重新载入。";
                    }
                }
            }
            float offset = canClear ? 144f : 0f;
            UiTheme.LabelFit(new Rect(win.x + 24f + offset, win.yMax - 42f, win.width - 154f - offset, 26f),
                Time.realtimeSinceStartup < _reloadConfirmUntil ? "重读会放弃未保存的修改。5 秒内再次点击确认。"
                : canClear && _clearVersion == ArenaData.CustomVersion && Time.realtimeSinceStartup < _clearConfirmUntil
                    ? "将备份并移出五类作品共 " + ArenaData.CustomTotal() + " 条。5 秒内再次点击确认。"
                    : _customMsg ?? "", UiTheme.Small);
            // 4.29.29（需求②）：轮到自己画选择器时再打开，选择器里的按钮才点得动。
            GUI.enabled = true;
            if (_customPickMode != 0) DrawCustomPicker(vw, vh);
        }

        private static void DrawCustomList(Rect rect)
        {
            GUI.Box(rect, "", UiTheme.Box);
            float rowH = 50f;
            int n = CustomCount;
            float contentH = Mathf.Max(rect.height, (n + 1) * rowH + 6f);
            ScrollWheelFallback(rect, ref _customListScroll, contentH);
            _customListScroll = GUI.BeginScrollView(rect, _customListScroll, new Rect(0f, 0f, rect.width - 20f, contentH));
            for (int i = -1; i < n; i++)
            {
                var r = new Rect(4f, 4f + (i + 1) * rowH, rect.width - 28f, rowH - 4f);
                if (UiTheme.Btn(r, "", i == _customSel ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    _customSel = i;
                    _customBodyScroll = Vector2.zero;
                }
                if (i < 0)
                {
                    var example = OriginalExample();
                    UiTheme.LabelFit(new Rect(r.x + 10f, r.y + 3f, r.width - 20f, 21f), example.Title, UiTheme.Label);
                    UiTheme.LabelFit(new Rect(r.x + 10f, r.y + 24f, r.width - 20f, 19f), "原版示例  ·  只读  " + example.Id, UiTheme.Small);
                    continue;
                }
                string label = CustomItemName(i);
                if (_customTab == 3)
                {
                    string borrow = ArenaData.CustomSkills[i].borrow;
                    label = (string.IsNullOrWhiteSpace(borrow) ? "【独立】" : ValidCarrier(borrow) ? "【借用】" : "【载体无效】") + label;
                }
                UiTheme.LabelFit(new Rect(r.x + 8f, r.y + 3f, r.width - 16f, 20f), label, UiTheme.Small);
                string idPrefix = _customTab == 2 ? "@sup:" : (_customTab == 3 ? "@skill:" : (_customTab == 1 ? "@book:" : (_customTab == 4 ? "@equip:" : "@")));
                UiTheme.LabelFit(new Rect(r.x + 8f, r.y + 23f, r.width - 16f, 19f), idPrefix + CustomItemId(i), UiTheme.Small);
            }
            GUI.EndScrollView();
        }

        private static void DrawCustomPicker(float vw, float vh)
        {
            float w = Mathf.Min(560f, vw - 60f);
            float h = Mathf.Min(520f, vh - 60f);
            var win = UiTheme.Place(vw, vh, w, h, "custompick");
            // 4.29.29（需求②）：这个选择器原来漏画底板，背后的按钮全透出来（截图里就是这么误触的）。
            GUI.Box(win, "", UiTheme.Window);
            bool pickBase = _customPickMode == 1 || _customPickMode == 7;
            bool pickPack = _customPickMode == 3;
            bool pickBaseSup = _customPickMode == 4;
            bool pickSkill = _customPickMode == 5;   // 4.29.26：选一条原版技能当自制技能的载体
            bool pickTalent = _customPickMode == 6;  // 4.29.30 / 4.29.33：选一条技能（自制或原版）当「武学练满时送的技能」
            bool pickLevelTalent = _customPickMode == 10;   // 4.29.43：为某一级选「练到该级就学会」的技能
            bool pickAvatar = _customPickMode == 9;  // 4.29.41：自制助战的人物头像
            bool pickRuleEffect = _customPickMode == 11;    // 4.29.44：技能规则 effect / remove 的 key
            bool pickRuleTrigger = _customPickMode == 12;   // 4.29.44：技能规则 trigger 的目标自制技能
            string pickTitle;
            if (pickRuleTrigger) pickTitle = "选择要触发的自制技能";
            else if (pickRuleEffect) pickTitle = (_customStepTarget != null && SkillRuleCore.NormalizeOp(_customStepTarget.op) == "remove")
                ? "选择要移除的词条 / 助战 / 封印的技能" : "选择要附加的词条 / 助战";
            else if (pickAvatar) pickTitle = "选择助战头像（人物）";
            else if (pickPack) pickTitle = "选一个内容包导入";
            else if (pickLevelTalent) pickTitle = "选择第 " + _customTalentLevel + " 级赠送的技能";
            else if (pickTalent) pickTitle = "选择满级赠送的技能";
            else if (_customPickMode == 8) pickTitle = "选择习得时附带的词条";
            else if (pickSkill) pickTitle = "选一条原版技能当载体";
            else if (_customPickMode == 7) pickTitle = "为当前步骤选择原版词条";
            else if (pickBase) pickTitle = "选一条原版词条挂上去";
            else if (pickBaseSup) pickTitle = "选一条原版助战挂上去";
            else pickTitle = "选一条词条（自制 / 原版，满级送）";
            GUI.Label(new Rect(win.x + 20f, win.y + 14f, 380f, 28f), pickTitle, UiTheme.Title);
            if (UiTheme.Btn(new Rect(win.xMax - 90f, win.y + 14f, 70f, 28f), "关闭", UiTheme.Button)) { _customPickMode = 0; return; }
            _customPickSearch = GUI.TextField(new Rect(win.x + 20f, win.y + 50f, win.width - 40f, 28f), _customPickSearch ?? "", UiTheme.Field);
            if (string.IsNullOrEmpty(_customPickSearch))
                GUI.Label(new Rect(win.x + 28f, win.y + 54f, 240f, 20f), "搜索…", UiTheme.Small);
            string search = (_customPickSearch ?? "").Trim();
            var keys = new List<string>();
            var names = new List<string>();
            if (pickRuleTrigger)
            {
                string selfId = CustomBookDefAt(_customSel)?.id;
                for (int i = 0; i < ArenaData.CustomSkills.Count; i++)
                {
                    var d = ArenaData.CustomSkills[i];
                    if (d == null || SkillRuleCore.IsSelfTrigger(selfId, d.id)) continue;
                    if (search.Length > 0 && !Match(d.name, search) && !Match(d.id, search)) continue;
                    keys.Add(SkillRuleCore.SkillKey(d.id));
                    names.Add((string.IsNullOrEmpty(d.name) ? d.id : d.name) + "  [@skill:" + d.id + "]");
                }
            }
            else if (pickRuleEffect)
            {
                bool allowSkill = _customStepTarget != null && SkillRuleCore.NormalizeOp(_customStepTarget.op) == "remove";
                if (allowSkill)
                {
                    string selfId = CustomBookDefAt(_customSel)?.id;
                    for (int i = 0; i < ArenaData.CustomSkills.Count; i++)
                    {
                        var d = ArenaData.CustomSkills[i];
                        if (d == null || SkillRuleCore.IsSelfTrigger(selfId, d.id)) continue;
                        if (search.Length > 0 && !Match(d.name, search) && !Match(d.id, search)) continue;
                        keys.Add(SkillRuleCore.SkillKey(d.id));
                        names.Add("技能封印  " + (string.IsNullOrEmpty(d.name) ? d.id : d.name) + "  [@skill:" + d.id + "]");
                    }
                }
                for (int i = 0; i < ArenaData.CustomSupports.Count; i++)
                {
                    var d = ArenaData.CustomSupports[i];
                    if (d == null) continue;
                    string k = ArenaData.CustomSupportKey(d.id);
                    if (search.Length > 0 && !Match(d.name, search) && !Match(d.id, search)) continue;
                    keys.Add(k);
                    names.Add("自制助战  " + (string.IsNullOrEmpty(d.name) ? d.id : d.name) + "  [" + k + "]");
                }
                for (int i = 0; i < ArenaData.CustomSpecials.Count; i++)
                {
                    var d = ArenaData.CustomSpecials[i];
                    if (d == null) continue;
                    string k = ArenaData.CustomKey(d.id);
                    if (search.Length > 0 && !Match(d.name, search) && !Match(d.id, search)) continue;
                    keys.Add(k);
                    names.Add("自制词条  " + (string.IsNullOrEmpty(d.name) ? d.id : d.name) + "  [" + k + "]");
                }
                for (int i = 0; i < ArenaData.Supports.Count; i++)
                {
                    var sp = ArenaData.Supports[i];
                    if (sp == null || ArenaData.IsCustomSupport(sp.Key)) continue;
                    if (search.Length > 0 && !Match(sp.Desc, search) && !Match(sp.Key, search)) continue;
                    keys.Add(sp.Key);
                    names.Add("原版助战  " + Trim(sp.Desc, 40) + "  [" + sp.Key + "]");
                }
                for (int i = 0; i < ArenaData.Specials.Count; i++)
                {
                    var sp = ArenaData.Specials[i];
                    if (sp == null || ArenaData.IsCustomKey(sp.Key)) continue;
                    if (search.Length > 0 && !Match(sp.Name, search) && !Match(sp.Key, search) && !Match(sp.Desc, search)) continue;
                    keys.Add(sp.Key);
                    names.Add("原版词条  " + (string.IsNullOrEmpty(sp.Name) ? sp.Key : sp.Name) + "  [" + sp.Key + "]");
                }
            }
            else if (pickPack)
            {
                var packs = ArenaData.ListPacks();
                for (int i = 0; i < packs.Length; i++)
                {
                    string f = packs[i];
                    string nm = Path.GetFileNameWithoutExtension(f);
                    if (nm == "zhuling_4_29_59") nm = "逐翎令 · 指令替换 · " + nm;
                    if (nm == "liuxing_4_29_58") nm = "流星三叠 · " + nm;
                    if (nm == "luoxing_4_29_57") nm = "落星式 · " + nm;
                    if (nm == "yunbu_4_29_56") nm = "云步诀与回风刺 · " + nm;
                    if (search.Length > 0 && !Match(nm, search)) continue;
                    keys.Add(f);
                    names.Add(nm);
                }
            }
            else if (pickSkill || pickTalent || pickLevelTalent)
            {
                for (int i = 0; i < ArenaData.Talents.Count; i++)
                {
                    var ti = ArenaData.Talents[i];
                    if (!ArenaData.UsableTalent(ti)) continue;
                    if (pickSkill && ArenaData.IsCustomSkill(ti.Id)) continue;
                    if ((pickTalent || pickLevelTalent) && _customTab == 3 &&
                        ti.Id == ArenaData.CustomSkillKey(CustomBookDefAt(_customSel)?.id)) continue;
                    // 自制技能没有原版招式的 CombatSkillKey，但可以作为赠技；
                    // 原版天赋（没有对应招式）则不能选来当赠技。
                    if ((pickSkill || !ArenaData.IsCustomSkill(ti.Id)) && string.IsNullOrEmpty(ti.Data?.CombatSkillKey)) continue;
                    if (search.Length > 0 && !Match(ti.Name, search) && !Match(ti.Id, search)) continue;
                    keys.Add(ti.Id);
                    names.Add((string.IsNullOrEmpty(ti.Name) ? ti.Id : ti.Name) + "  [" + ti.Id + "]");
                }
            }
            else if (pickBaseSup)
            {
                for (int i = 0; i < ArenaData.Supports.Count; i++)
                {
                    var sp = ArenaData.Supports[i];
                    if (sp == null || ArenaData.IsCustomSupport(sp.Key)) continue;
                    if (search.Length > 0 && !Match(sp.Desc, search) && !Match(sp.Key, search)) continue;
                    keys.Add(sp.Key);
                    names.Add(Trim(sp.Desc, 40) + "  [" + sp.Key + "]");
                }
            }
            else if (pickBase)
            {
                for (int i = 0; i < ArenaData.Specials.Count; i++)
                {
                    var sp = ArenaData.Specials[i];
                    if (sp == null || ArenaData.IsCustomKey(sp.Key)) continue;
                    if (search.Length > 0 && !Match(sp.Name, search) && !Match(sp.Key, search) && !Match(sp.Desc, search)) continue;
                    keys.Add(sp.Key);
                    names.Add((string.IsNullOrEmpty(sp.Name) ? sp.Key : sp.Name) + "  [" + sp.Key + "]");
                }
            }
            else if (pickAvatar)
            {
                for (int i = 0; i < ArenaData.Characters.Count; i++)
                {
                    var ch = ArenaData.Characters[i];
                    if (ch == null) continue;
                    if (search.Length > 0 && !Match(ch.Name, search) && !Match(ch.Key, search) && !Match(ch.Id, search)) continue;
                    keys.Add(ch.Key);
                    names.Add((string.IsNullOrEmpty(ch.Name) ? ch.Key : ch.Name) + "  [" + ch.Key + "]");
                }
            }
            else
            {
                // 4.29.33：满级送的词条既能挑自制词条，也能挑游戏原版词条（战斗侧 AddSpecial 两边都挂得上）。
                for (int i = 0; i < ArenaData.CustomSpecials.Count; i++)
                {
                    var d = ArenaData.CustomSpecials[i];
                    if (d == null) continue;
                    if (search.Length > 0 && !Match(d.name, search) && !Match(d.id, search)) continue;
                    keys.Add(ArenaData.CustomKey(d.id));
                    names.Add((string.IsNullOrEmpty(d.name) ? d.id : d.name) + "  [@" + d.id + "]");
                }
                for (int i = 0; i < ArenaData.Specials.Count; i++)
                {
                    var sp = ArenaData.Specials[i];
                    if (sp == null || ArenaData.IsCustomKey(sp.Key)) continue;
                    if (search.Length > 0 && !Match(sp.Name, search) && !Match(sp.Key, search)) continue;
                    keys.Add(sp.Key);
                    names.Add((string.IsNullOrEmpty(sp.Name) ? sp.Key : sp.Name) + "  [" + sp.Key + "]");
                }
            }
            var area = new Rect(win.x + 20f, win.y + 86f, win.width - 40f, win.height - 86f - 20f);
            float rowH = 34f;
            float contentH = Mathf.Max(area.height, keys.Count * rowH + 4f);
            ScrollWheelFallback(area, ref _customPickScroll, contentH);
            _customPickScroll = GUI.BeginScrollView(area, _customPickScroll, new Rect(0f, 0f, area.width - 20f, contentH));
            int chose = -1;
            for (int i = 0; i < keys.Count; i++)
            {
                if (UiTheme.Btn(new Rect(0f, i * rowH, area.width - 24f, rowH - 4f), names[i], UiTheme.Button)) chose = i;
            }
            if (keys.Count == 0)
            {
                string emptyMsg;
                if (pickRuleTrigger) emptyMsg = "没有别的自制技能可以触发；先新建一条自制技能，并给它配置「被其他技能触发」的规则。";
                else if (pickRuleEffect) emptyMsg = "没有可选的词条、助战或技能。";
                else if (pickPack) emptyMsg = "packs 目录里还没有内容包，先点「导出包」做一个。";
                else if (pickAvatar) emptyMsg = "没有匹配的人物。";
                else if (pickSkill || pickTalent || pickLevelTalent) emptyMsg = "没有匹配的技能。";
                else if (pickBase) emptyMsg = "没有匹配的原版词条。";
                else if (pickBaseSup) emptyMsg = "没有匹配的原版助战。";
                else emptyMsg = "还没有可用的词条（自制词条和游戏原版词条都没有匹配的）。";
                GUI.Label(new Rect(6f, 8f, area.width - 40f, 30f), emptyMsg, UiTheme.Small);
            }
            GUI.EndScrollView();
            if (chose >= 0)
            {
                if (pickPack) ImportPackFile(keys[chose]);
                else AddPickedKey(keys[chose]);
                _customPickMode = 0;
            }
        }

        /// <summary>4.29.24：把 packs 目录里的包并进当前配置（导入后当场生效）。</summary>
        private static void ImportPackFile(string path)
        {
            try
            {
                string text = File.ReadAllText(path);
                string report;
                bool ok = ArenaData.ImportPackText(text, out report);
                if (ok) MarkDirty();
                _customSel = ok && CustomCount > 0 ? 0 : -1;
                _customListScroll = _customBodyScroll = Vector2.zero;
                _customMsg = ok ? (Path.GetFileName(path) + ": " + report)
                                : ("导入失败（" + Path.GetFileName(path) + "）: " + report);
            }
            catch (Exception e)
            {
                _customMsg = "读包失败: " + e.Message;
            }
        }

        private static void AddPickedKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (_customPickMode == 11 || _customPickMode == 12)
            {
                var st = _customStepTarget;
                if (st == null) return;
                if (_customPickMode == 12)
                {
                    string tid = SkillRuleCore.NormalizeSkillId(key);
                    st.key = SkillRuleCore.SkillKey(tid);
                    _customMsg = "将触发自制技能「" + ArenaData.TalentDisplayName(tid) + "」。目标技能需有「被其他技能触发」规则，点保存后生效";
                }
                else
                {
                    st.key = key.Trim();
                    bool remove = SkillRuleCore.NormalizeOp(st.op) == "remove";
                    _customMsg = (remove ? "将移除 / 封印「" : "将附加「") + SkillRuleKeyName(st.key) + "」，点保存后生效";
                }
                _customStepTarget = null;
                return;
            }
            if (_customPickMode == 9)
            {
                var sd = CustomSupportDefAt(_customSel);
                if (sd == null) return;
                sd.avatar = key;
                _customMsg = "助战头像已选「" + (ArenaData.GetCharacter(key)?.Name ?? key) + "」（点保存才写进配置）";
                return;
            }
            if (_customPickMode == 8)
            {
                var def = CustomBookDefAt(_customSel) as CustomSkillDef;
                if (def == null) return;
                var keys = new List<string>(def.onLearnSpecials ?? new string[0]);
                if (!keys.Contains(key)) keys.Add(key);
                def.onLearnSpecials = keys.ToArray();
                _customMsg = "习得时附带「" + AnySpecialName(key) + "」，保存后生效";
                return;
            }
            if (_customPickMode == 7)
            {
                var owner = _customTab == 2 ? CustomSupportDefAt(_customSel) : CustomSpecialDefAt(_customSel);
                _customMsg = ArenaData.PickStepEffect(owner, _customStepTarget, key)
                    ? "已将「" + SpecialName(key) + "」填入当前步骤" : "步骤已变更，请重新选择";
                _customStepTarget = null;
                return;
            }
            if (_customPickMode == 5)
            {
                var sk = CustomBookDefAt(_customSel) as CustomSkillDef;
                if (sk == null) return;
                sk.borrow = key;
                _customMsg = "这条自制技能现在借「" + TalentName(key) + "」当载体（点保存才写进配置）";
                return;
            }
            // 4.29.30：武学练满时送的技能 —— 与「武学 → 技能 → 词条」这条链对齐
            if (_customPickMode == 6)
            {
                var bk = CustomBookDefAt(_customSel);
                if (bk == null) return;
                var tlist = new List<string>(bk.atMaxTalents ?? new string[0]);
                if (!tlist.Contains(key)) tlist.Add(key);
                bk.atMaxTalents = tlist.ToArray();
                _customMsg = "练满会学会「" + TalentName(key) + "」这条技能（点保存才写进配置）";
                return;
            }
            if (_customPickMode == 10)
            {
                var lb = CustomBookDefAt(_customSel);
                if (lb == null) return;
                if (lb.atLevelTalents == null) lb.atLevelTalents = new Dictionary<int, string[]>();
                int lv = Mathf.Clamp(_customTalentLevel, 1, Mathf.Max(1, lb.maxLevel));
                var llist = new List<string>(lb.atLevelTalents.ContainsKey(lv) ? lb.atLevelTalents[lv] : new string[0]);
                if (!llist.Contains(key)) llist.Add(key);
                lb.atLevelTalents[lv] = llist.ToArray();
                _customMsg = "练到 " + lv + " 级会学会「" + TalentName(key) + "」（点保存才写进配置）";
                return;
            }
            if (_customTab == 0 || _customTab == 2)
            {
                var d = _customTab == 2 ? CustomSupportDefAt(_customSel) : CustomSpecialDefAt(_customSel);
                if (d == null) return;
                var list = new List<string>(d.baseEffects ?? new string[0]);
                if (!list.Contains(key)) list.Add(key);
                d.baseEffects = list.ToArray();
                _customMsg = "已把原版 " + (_customTab == 2 ? "助战 " : "词条 ") + SpecialName(key) + " 挂到这条自制" + (_customTab == 2 ? "助战" : "词条") + "上 —— 战斗里会像原版一样显示在人物旁边（点保存才写进配置）";
            }
            else
            {
                var b = CustomBookDefAt(_customSel);
                if (b == null) return;
                var list = new List<string>(b.atMaxSpecials ?? new string[0]);
                if (!list.Contains(key)) list.Add(key);
                b.atMaxSpecials = list.ToArray();
                _customMsg = "满级会送 " + AnySpecialName(key) + "（点保存才写进配置）";
            }
        }

        private static string SkillRuleKeyName(string key)
        {
            string k = (key ?? "").Trim();
            if (k.Length == 0) return "";
            if (k.StartsWith("@skill:", StringComparison.OrdinalIgnoreCase)) return ArenaData.TalentDisplayName(SkillRuleCore.NormalizeSkillId(k)) + " [" + SkillRuleCore.SkillKey(k) + "]";
            if (ArenaData.IsCustomSupport(k))
            {
                var sd = ArenaData.GetCustomSupport(k);
                return sd != null && !string.IsNullOrEmpty(sd.name) ? sd.name + " [" + k + "]" : k;
            }
            if (ArenaData.IsCustomKey(k)) return AnySpecialName(k);
            var sp = ArenaData.GetSpecial(k);
            if (sp != null) return SpecialName(k);
            var sup = ArenaData.Supports.FirstOrDefault(v => v != null && v.Key == k);
            if (sup != null) return Trim(sup.Desc, 24) + " [" + k + "]";
            return k;
        }

        private static void DrawCustomBody(Rect rect)
        {
            GUI.Box(rect, "", UiTheme.Box);
            int n = CustomCount;
            if (n == 0 || _customSel < 0)
            {
                _customSel = -1;
                DrawOriginalExample(rect);
                return;
            }
            _customSel = Mathf.Clamp(_customSel, 0, n - 1);
            var area = new Rect(0f, 0f, rect.width - 26f, 0f);
            float contentH;
            // 4.29.29：装备页和武学 / 技能同形（等级 × 每级数值），一起走 DrawBookBody。
            if (_customTab == 1 || _customTab == 3 || _customTab == 4)
            {
                var book = CustomBookDefAt(_customSel);
                // 4.29.41：向上取整，修正条目数不是列数整数倍时少算一行、最后一行被裁掉。
                int colsSpec = Mathf.Max(1, (int)((area.width - 12f) / 160f));
                int colsTal = Mathf.Max(1, (int)((area.width - 12f) / 210f));
                int giftRows = RowsFor(book?.atMaxSpecials?.Length ?? 0, colsSpec)
                    + RowsFor(book?.atMaxTalents?.Length ?? 0, colsTal);
                if (book is CustomSkillDef skillDef)
                    giftRows += RowsFor(skillDef.onLearnSpecials?.Length ?? 0, colsSpec);
                int lookLevel = Mathf.Clamp(_customTalentLevel, 1, Mathf.Max(1, book?.maxLevel ?? 1));
                int levelTalents = 0;
                if (book?.atLevelTalents != null)
                {
                    string[] arr;
                    if (book.atLevelTalents.TryGetValue(lookLevel, out arr) && arr != null) levelTalents = arr.Length;
                }
                int levelRows = RowsFor(levelTalents, colsTal);
                contentH = (_customTab == 3 ? 900f : 742f) + DictionaryRowsHeight(book) + giftRows * 32f
                    + 132f + levelRows * 32f;
                if (book is CustomSkillDef skillForHeight)
                    contentH += 810f + skillForHeight.extraHits.Count * 100f + (skillForHeight.rules?.Length ?? 0)
                        * (SkillRuleCardH + 8f + CustomCondQuickHeight(area.width - 12f - 58f) + SkillRuleCardGap);
            }
            else
            {
                var sd = _customTab == 2 ? CustomSupportDefAt(_customSel) : CustomSpecialDefAt(_customSel);
                int colsBase = Mathf.Max(1, (int)((area.width - 12f) / 150f));
                int baseRows = RowsFor(sd?.baseEffects?.Length ?? 0, colsBase);
                // 词条页比旧版多「持续回合」一行（32）和一行口径提示（18）；滚动高度必须一起加，否则底部按钮会被裁掉。
                contentH = 770f + (_customTab == 2 ? 32f : 248f) + (sd?.steps?.Length ?? 0) * 258f + baseRows * 32f
                    + CustomCondQuickHeight(area.width - 12f);
            }
            ScrollWheelFallback(rect, ref _customBodyScroll, contentH);
            _customBodyScroll = GUI.BeginScrollView(rect, _customBodyScroll, new Rect(0f, 0f, rect.width - 26f, contentH));
            float y = 8f;
            if (_customTab == 1 || _customTab == 3 || _customTab == 4) y = DrawBookBody(area, y);
            else y = DrawSpecialBody(area, y);
            GUI.EndScrollView();
        }

        private static float DictionaryRowsHeight(CustomBookDef b)
        {
            if (b == null) return 0f;
            int a = b.perLevel == null ? 0 : b.perLevel.Count;
            int c = b.atMaxStats == null ? 0 : b.atMaxStats.Count;
            int curves = b.curves == null ? 0 : b.curves.Count;
            return (a + c) * 30f + curves * 56f + 96f + 40f;
        }

        private static int RowsFor(int count, int cols)
        {
            if (count <= 0) return 0;
            return (count + Mathf.Max(1, cols) - 1) / Mathf.Max(1, cols);
        }

        private static float DrawSpecialBody(Rect area, float y)
        {
            var d = _customTab == 2 ? CustomSupportDefAt(_customSel) : CustomSpecialDefAt(_customSel);
            if (d == null) return y;
            float x = area.x + 6f;
            float w = area.width - 12f;
            y = Labeled(area, y, "名字", d.name, delegate (string v) { d.name = v; });
            y = Labeled(area, y, "id", d.id, delegate (string v) { d.id = v; });
            GUI.Label(new Rect(x + 96f, y - 2f, w - 96f, 18f), "id 只用字母数字下划线，游戏里显示成 @id", UiTheme.Small);
            y += 18f;
            if (_customTab == 0) y = DrawCommandEditor(area, y, d.command, null);
            if (_customTab == 2)
            {
                // 4.29.41：自制助战选择战斗助战栏显示的人物头像
                GUI.Label(new Rect(x, y + 3f, 90f, 22f), "头像", UiTheme.Small);
                var avatarChar = string.IsNullOrEmpty(d.avatar) ? null : ArenaData.GetCharacter(d.avatar);
                string avatarLabel = string.IsNullOrEmpty(d.avatar)
                    ? "默认图标"
                    : ((avatarChar != null && !string.IsNullOrEmpty(avatarChar.Name) ? avatarChar.Name : d.avatar) + "  [" + d.avatar + "]");
                if (UiTheme.Btn(new Rect(x + 100f, y, Mathf.Min(260f, w - 100f), 26f), avatarLabel, UiTheme.Button))
                {
                    _customPickSearch = "";
                    _customPickScroll = Vector2.zero;
                    _customPickMode = 9;
                }
                if (!string.IsNullOrEmpty(d.avatar)
                    && UiTheme.Btn(new Rect(x + 368f, y, 72f, 26f), "清空", UiTheme.Button))
                {
                    d.avatar = "";
                    _customMsg = "已清空助战头像（点保存才写进配置）";
                }
                y += 32f;
            }
            y = Labeled(area, y, "说明", d.desc, delegate (string v) { d.desc = v; });
            if (_customTab == 0) y = IntRow(area, y, "叠加上限", d.copies, 1, 1, 9, delegate (int v) { d.copies = v; });
            if (_customTab == 0)
            {
                y = IntRow(area, y, "持续回合", d.rounds, 1, 0, 99, delegate (int v) { d.rounds = v; });
                GUI.Label(new Rect(x + 96f, y - 4f, w - 96f, 18f), "每份独立计时；0＝永久，大于 0 时到期各自移除，不清掉其它份", UiTheme.Small);
                y += 18f;
            }
            y = Labeled(area, y, "生效条件", d.trigger, delegate (string v) { d.trigger = v; });
            // 4.29.49：快捷入口放回自制编辑器（境界一二三、毒麻、绝对值、攻防、对手指标都在这里）。
            GUI.Label(new Rect(x + 96f, y - 4f, w - 96f, 18f), "例：realm>=2、hp<50、poison>=3；对手加 foe；留空＝一直有效", UiTheme.Small);
            y += 22f;
            y = DrawCustomCondQuick(x, y, w, d.trigger, delegate (string v) { d.trigger = v; });
            y += 4f;
            UiTheme.LabelFit(new Rect(x, y, w, 20f), _customTab == 2
                ? "可选 · 附带原版助战及其效果" : "可选 · 附带原版词条及其效果", UiTheme.Small);
            y += 20f;
            // 4.29.29（需求①）：同一句太长也会被裁（截图断在「下面的步」），拆两行。
            UiTheme.LabelFit(new Rect(x + 12f, y, w - 12f, 18f), "留空时只执行自制步骤，不需要原版图标。", UiTheme.Small);
            UiTheme.LabelFit(new Rect(x + 12f, y + 18f, w - 12f, 18f), "选择原版内容会同时继承其实际效果。", UiTheme.Small);
            y += 42f;
            var be = d.baseEffects ?? new string[0];
            float cx = x;
            int removed = -1;
            for (int i = 0; i < be.Length; i++)
            {
                if (cx + 150f > x + w) { cx = x; y += 32f; }
                if (UiTheme.Btn(new Rect(cx, y, 144f, 28f), be[i] + "  ×", UiTheme.ButtonOn)) removed = i;
                cx += 150f;
            }
            if (be.Length > 0) y += 34f;
            if (removed >= 0)
            {
                var list = new List<string>(be);
                list.RemoveAt(removed);
                d.baseEffects = list.ToArray();
            }
            if (UiTheme.Btn(new Rect(x, y, 200f, 28f), _customTab == 2 ? "＋ 挂一条原版助战" : "＋ 挂一条原版词条", UiTheme.Button)) _customPickMode = _customTab == 2 ? 4 : 1;
            y += 38f;
            var steps = d.steps ?? new CustomStep[0];
            GUI.Label(new Rect(x, y, w, 20f), "效果步骤（共 " + steps.Length + " 步）", UiTheme.Small);
            y += 22f;
            int delStep = -1;
            for (int i = 0; i < steps.Length; i++)
            {
                var st = steps[i];
                if (st == null) continue;
                UiTheme.Fill(new Rect(x, y, w, 250f), new Color(0.93f, 0.91f, 0.85f, 0.55f));
                if (UiTheme.Btn(new Rect(x + w - 34f, y + 6f, 28f, 26f), "×", UiTheme.Button)) delStep = i;
                CycleAt(new Rect(x + 8f, y + 6f, 138f, 26f), CustomWhenKeys, CustomWhenNames, st.when, delegate (string v) { st.when = v; });
                if ((st.when ?? "add") == "round")
                {
                    GUI.Label(new Rect(x + 152f, y + 9f, 26f, 20f), "每", UiTheme.Small);
                    if (UiTheme.Btn(new Rect(x + 174f, y + 6f, 26f, 26f), "-", UiTheme.Button)) st.every = Mathf.Max(1, st.every - 1);
                    GUI.Label(new Rect(x + 202f, y + 9f, 30f, 20f), st.every.ToString(), UiTheme.Small);
                    if (UiTheme.Btn(new Rect(x + 230f, y + 6f, 26f, 26f), "+", UiTheme.Button)) st.every = Mathf.Min(9, st.every + 1);
                }
                CycleAt(new Rect(x + 262f, y + 6f, 112f, 26f), CustomTargetKeys, CustomTargetNames, st.target, delegate (string v) { st.target = v; });
                CycleAt(new Rect(x + 382f, y + 6f, 132f, 26f), CustomOpKeys, CustomOpNames, st.op, delegate (string v) { st.ChangeOperation(v); });
                string op = st.op ?? "stat";
                if (op == "stat")
                {
                    int ki = Math.Max(0, Array.IndexOf(CustomStatKeys, (st.key ?? "").Trim().ToLowerInvariant()));
                    if (UiTheme.Btn(new Rect(x + 8f, y + 44f, 150f, 26f), "数值：" + CustomStatNames[ki], UiTheme.Button))
                        st.key = CustomStatKeys[(ki + 1) % CustomStatKeys.Length];
                    GUI.Label(new Rect(x + 162f, y + 47f, 42f, 20f), "加多少", UiTheme.Small);
                    ValueCtl(new Rect(x + 208f, y + 44f, 200f, 26f), st.value, delegate (int v) { st.value = v; });
                }
                else if (op == "effect")
                {
                    st.key = GUI.TextField(new Rect(x + 8f, y + 44f, w - 128f, 26f), st.key ?? "", UiTheme.Field);
                    if (string.IsNullOrEmpty(st.key))
                        GUI.Label(new Rect(x + 14f, y + 48f, 300f, 20f), "填原版词条编号，例如 C301", UiTheme.Small);
                    if (UiTheme.Btn(new Rect(x + w - 116f, y + 44f, 108f, 26f), "选原版词条", UiTheme.Button))
                    {
                        _customStepTarget = st;
                        _customPickSearch = "";
                        _customPickMode = 7;
                    }
                }
                else
                {
                    GUI.Label(new Rect(x + 8f, y + 47f, 44f, 20f), "数值", UiTheme.Small);
                    ValueCtl(new Rect(x + 56f, y + 44f, 200f, 26f), st.value, delegate (int v) { st.value = v; });
                    GUI.Label(new Rect(x + 264f, y + 47f, w - 270f, 20f), op == "damage" ? "扣目标的血（填正数）" : (op == "heal" ? "回血（填正数）" : "回气（填正数）"), UiTheme.Small);
                }
                // 4.29.27：百分比 / 按别的属性折算 / 持续回合
                // 4.29.29（需求①）：这一排原来是「按% + 折算按钮 + 折算比例 + 持续」挤在一行，
                // ValueCtl 固定占 188 宽（rect 的 width 参数没用上），右端直接伸出卡片外。
                // 现在拆成两行：第一行按% + 折算开关，第二行折算比例 + 持续。
                if (op != "effect" && (op != "stat" || string.IsNullOrEmpty(st.from)))
                {
                    GUI.Label(new Rect(x + 8f, y + 89f, 30f, 20f), "按%", UiTheme.Small);
                    ValueCtl(new Rect(x + 40f, y + 86f, 188f, 26f), st.pct, delegate (int v) { st.pct = Mathf.Clamp(v, -1000, 1000); });
                }
                string fromKey = (st.from ?? "").Trim();
                int fi = fromKey.Length == 0 ? -1 : Array.IndexOf(CustomStatKeys, fromKey);
                string fromLabel = fromKey.Length == 0 ? "不按属性折算" : ("按 " + StatName(fromKey) + " 折算");
                if (op == "stat" && UiTheme.Btn(new Rect(x + 236f, y + 86f, 150f, 26f), fromLabel, UiTheme.Button))
                    st.from = (fi + 1 >= CustomStatKeys.Length) ? "" : CustomStatKeys[fi + 1];
                if (op == "stat" && !string.IsNullOrEmpty(fromKey))
                {
                    GUI.Label(new Rect(x + 8f, y + 123f, 40f, 20f), "折算", UiTheme.Small);
                    ValueCtl(new Rect(x + 50f, y + 120f, 188f, 26f), st.ratio, delegate (int v) { st.ratio = v; });
                }
                // 4.29.32：这一组按卡片右边贴，窗口窄的时候不会跑出卡片外（ValueCtl 固定占 188 宽）
                if (op == "stat" || op == "effect")
                {
                    float dx = Mathf.Max(246f, w - 236f);
                    GUI.Label(new Rect(x + dx, y + 123f, 36f, 20f), "持续", UiTheme.Small);
                    ValueCtl(new Rect(x + dx + 40f, y + 120f, 188f, 26f), st.duration,
                        delegate (int v) { st.duration = Mathf.Max(0, v); });
                }
                GUI.Label(new Rect(x + 8f, y + 154f, 38f, 20f), "概率", UiTheme.Small);
                ValueCtl(new Rect(x + 46f, y + 150f, 188f, 26f), SkillRuleCore.ClampChance(st.chance),
                    delegate (int v) { st.chance = SkillRuleCore.ClampChance(v); });
                GUI.Label(new Rect(x + 244f, y + 154f, 42f, 20f), "条件", UiTheme.Small);
                st.cond = GUI.TextField(new Rect(x + 284f, y + 150f, w - 294f, 26f), st.cond ?? "", UiTheme.Field);
                GUI.Label(new Rect(x + 8f, y + 186f, 38f, 20f), "冷却", UiTheme.Small);
                ValueCtl(new Rect(x + 46f, y + 182f, 188f, 26f), SkillRuleCore.ClampCooldown(st.cooldown),
                    delegate (int v) { st.cooldown = SkillRuleCore.ClampCooldown(v); });
                GUI.Label(new Rect(x + 244f, y + 186f, w - 254f, 20f), "触发后等待的完整回合数，0 表示不冷却", UiTheme.Small);
                GUI.Label(new Rect(x + 8f, y + 218f, w - 16f, 20f), "这一步：" + StepText(st), UiTheme.Small);
                y += 258f;
            }
            if (delStep >= 0)
            {
                var list = new List<CustomStep>(steps);
                list.RemoveAt(delStep);
                d.steps = list.ToArray();
            }
            if (UiTheme.Btn(new Rect(x, y, 200f, 28f), "＋ 加一步", UiTheme.Button))
            {
                var list = new List<CustomStep>(d.steps ?? new CustomStep[0]);
                var st = new CustomStep();
                st.when = "round";
                st.every = 3;
                st.op = "stat";
                st.target = "self";
                st.key = "str";
                st.value = 5;
                list.Add(st);
                d.steps = list.ToArray();
            }
            y += 40f;
            return y;
        }

        private static string StepText(CustomStep st)
        {
            string w = (st.when ?? "add").Trim().ToLowerInvariant();
            string when = w == "round" ? ("每 " + Mathf.Max(1, st.every) + " 回合")
                : (w == "hurt" ? "本回合挨打时"
                : (w == "hit" ? "本回合打中对面时"
                : (w == "kill" ? "对面倒下时"
                : (w == "end" ? "本回合结束时" : "开战挂上时"))));
            string who = (st.target ?? "self") == "foe" ? "对面" : "自己";
            string op = st.op ?? "stat";
            string tail;
            if (op == "stat")
            {
                tail = who + "的 " + StatName(st.key) + " ";
                if (!string.IsNullOrEmpty(st.from)) tail += "按 " + StatName(st.from) + " 的 " + (st.ratio == 0 ? 100 : st.ratio) + "% 折算";
                else if (st.pct != 0) tail += "当前值的 " + st.pct + "%";
                else tail += (st.value >= 0 ? "+" : "") + st.value;
            }
            else if (op == "effect") tail = "给" + who + "挂原版词条 " + (string.IsNullOrEmpty(st.key) ? "（还没选）" : SpecialName(st.key));
            else
            {
                string amount = st.pct != 0 ? (Mathf.Abs(st.pct) + "% 上限") : Mathf.Abs(st.value).ToString();
                tail = who + (op == "damage" ? ("扣血 " + amount) : (op == "heal" ? ("回血 " + amount) : ("回气 " + amount)));
            }
            if (st.duration > 0 && (op == "effect" || op == "stat")) tail += "（持续 " + st.duration + " 回合）";
            if (st.chance < 100) tail += " · 概率 " + st.chance + "%";
            if (st.cooldown > 0) tail += " · 冷却 " + st.cooldown + " 回合";
            return when + "，" + tail;
        }

        /// <summary>4.29.44：技能战斗规则卡片底部的一句话摘要。</summary>
        private static string SkillRuleText(CustomStep st)
        {
            string w = SkillRuleCore.NormalizeWhen(st.when);
            int wi = Array.IndexOf(SkillRuleCore.WhenKeys, w);
            string when = w == "round" ? ("每 " + Mathf.Max(1, st.every) + " 回合")
                : (w == "cast" ? "施放或被触发时" : (wi >= 0 ? SkillRuleCore.WhenNames[wi] : w));
            string who = SkillRuleCore.NormalizeTarget(st.target) == "foe" ? "对手" : "自己";
            string op = SkillRuleCore.NormalizeOp(st.op);
            string tail;
            if (op == "stat")
            {
                tail = who + "的 " + StatName(st.key) + " ";
                if (!string.IsNullOrWhiteSpace(st.from)) tail += "按 " + StatName(st.from) + " 的 " + (st.ratio == 0 ? 100 : st.ratio) + "% 折算";
                else if (st.pct != 0) tail += "当前值的 " + st.pct + "%";
                else tail += (st.value >= 0 ? "+" : "") + st.value;
                if (st.duration > 0) tail += "（持续 " + st.duration + " 回合）";
            }
            else if (op == "effect")
            {
                string key = (st.key ?? "").Trim();
                tail = "给" + who + "附加 " + (key.Length == 0 ? "（还没选词条/助战）" : SkillRuleKeyName(key));
                if (st.duration > 0) tail += "（持续 " + st.duration + " 回合）";
            }
            else if (op == "trigger")
            {
                string id = SkillRuleCore.NormalizeSkillId(st.key);
                tail = who + "释放技能「" + (id.Length == 0 ? "（还没选技能）" : ArenaData.TalentDisplayName(id)) + "」的触发规则";
            }
            else if (op == "remove")
            {
                string key = (st.key ?? "").Trim();
                if (IsSkillRuleSealKey(key))
                    tail = "封印" + who + "的技能「" + SkillRuleCoreKeyName(key) + "」"
                        + (st.duration > 0 ? "（持续 " + st.duration + " 回合）" : "（整场）");
                else tail = who + "移除 " + (key.Length == 0 ? "（还没选目标）" : SkillRuleKeyName(key)) + "（本场不再出现）";
            }
            else
            {
                string amount = st.pct != 0 ? (Mathf.Abs(st.pct) + "% 上限") : st.value.ToString();
                tail = who + (op == "damage" ? ("受到伤害 " + amount) : (op == "heal" ? ("回复气血 " + amount) : ("回复气力 " + amount)));
            }
            string extra = "";
            if (!string.IsNullOrWhiteSpace(st.cond)) extra += "；条件 " + st.cond.Trim();
            int chance = SkillRuleCore.ClampChance(st.chance);
            if (chance < 100) extra += "；概率 " + chance + "%";
            int cd = SkillRuleCore.ClampCooldown(st.cooldown);
            if (cd > 0) extra += "；冷却 " + cd + " 回合";
            return when + "：" + tail + extra;
        }

        private static string SkillRuleCoreKeyName(string key)
        {
            string id = SkillRuleCore.NormalizeSkillId(key);
            return ArenaData.TalentDisplayName(id);
        }

        private static bool IsSkillRuleSealKey(string key)
        {
            key = (key ?? "").Trim();
            return key.StartsWith("@skill:", StringComparison.OrdinalIgnoreCase) || ArenaData.IsCustomSkill(key);
        }

        /// <summary>4.29.44：技能页的「战斗规则」编辑器。每条规则是一张卡片，可设事件、条件、概率、冷却与效果。</summary>
        private static float DrawSkillRulesEditor(Rect area, float y, CustomSkillDef skill)
        {
            float x = area.x + 6f;
            float w = area.width - 12f;
            if (skill.rules == null) skill.rules = new CustomStep[0];
            GUI.Label(new Rect(x, y, w, 22f), "战斗规则（共 " + skill.rules.Length + " 条）· 选「本招每段命中」可设置命中后的附加效果", UiTheme.Small);
            y += 22f;
            UiTheme.LabelFit(new Rect(x, y, w, 20f),
                "条件示例：hp<50 / realm>=2 / poison>=3 / atk>=100 / foehp<30；& 表示且，| 表示或。留空 = 总是满足。", UiTheme.Small);
            y += 20f;
            UiTheme.LabelFit(new Rect(x, y, w, 20f),
                "「触发其他技能」只执行目标技能里 when=cast 的规则；self 表示由自己施放，foe 表示由对手施放。冷却、持续的单位为回合。", UiTheme.Small);
            y += 26f;
            if (UiTheme.Btn(new Rect(x, y, 210f, 28f), "＋ 添加战斗规则", UiTheme.Button))
            {
                var list = new List<CustomStep>(skill.rules);
                var st = new CustomStep();
                st.when = string.IsNullOrEmpty(skill.activeAction) ? "round" : skill.Direct ? "movehit" : "cast";
                st.every = 1;
                st.op = "stat";
                st.target = "self";
                st.key = "str";
                st.value = 3;
                st.chance = 100;
                st.cooldown = 0;
                st.cond = "";
                list.Add(st);
                skill.rules = list.ToArray();
                _customMsg = "已添加一条战斗规则（点保存才写进配置）";
            }
            y += 36f;
            int removeRule = -1;
            for (int i = 0; i < skill.rules.Length; i++)
            {
                var st = skill.rules[i];
                if (st == null) continue;
                float quickH = CustomCondQuickHeight(w - 58f);
                float ruleShift = 8f + quickH;
                float ruleCardH = SkillRuleCardH + ruleShift;
                UiTheme.Fill(new Rect(x, y, w, ruleCardH), new Color(0.93f, 0.91f, 0.85f, 0.55f));
                if (UiTheme.Btn(new Rect(x + w - 34f, y + 6f, 28f, 26f), "×", UiTheme.Button)) removeRule = i;
                string when = SkillRuleCore.NormalizeWhen(st.when);
                CycleAt(new Rect(x + 8f, y + 6f, 148f, 26f), SkillRuleCore.WhenKeys, SkillRuleCore.WhenNames, when,
                    delegate (string v) { st.when = v; });
                if (when == "round")
                {
                    GUI.Label(new Rect(x + 160f, y + 9f, 20f, 20f), "每", UiTheme.Small);
                    if (UiTheme.Btn(new Rect(x + 180f, y + 6f, 26f, 26f), "-", UiTheme.Button)) st.every = Mathf.Max(1, st.every - 1);
                    GUI.Label(new Rect(x + 208f, y + 9f, 28f, 20f), Mathf.Max(1, st.every).ToString(), UiTheme.Small);
                    if (UiTheme.Btn(new Rect(x + 236f, y + 6f, 26f, 26f), "+", UiTheme.Button)) st.every = Mathf.Min(99, st.every + 1);
                }
                string target = SkillRuleCore.NormalizeTarget(st.target);
                CycleAt(new Rect(x + 268f, y + 6f, 98f, 26f), SkillRuleCore.TargetKeys, SkillRuleCore.TargetNames, target,
                    delegate (string v) { st.target = v; });
                string op = SkillRuleCore.NormalizeOp(st.op);
                CycleAt(new Rect(x + 374f, y + 6f, 170f, 26f), SkillRuleCore.OpKeys, SkillRuleCore.OpNames, op,
                    delegate (string v) { st.ChangeOperation(v); });

                // 额外条件
                GUI.Label(new Rect(x + 8f, y + 45f, 44f, 20f), "条件", UiTheme.Small);
                st.cond = GUI.TextField(new Rect(x + 50f, y + 40f, w - 58f, 26f), st.cond ?? "", UiTheme.Field);
                if (string.IsNullOrEmpty(st.cond))
                    GUI.Label(new Rect(x + 56f, y + 44f, w - 74f, 20f), "留空或 hp<50 / foehp<30 / round>=3（&且，|或）", UiTheme.Small);
                DrawCustomCondQuick(x + 50f, y + 70f, w - 58f, st.cond, delegate (string v) { st.cond = v; });

                // 概率与冷却
                GUI.Label(new Rect(x + 8f, y + 78f + ruleShift, 52f, 20f), "概率%", UiTheme.Small);
                ValueCtl(new Rect(x + 62f, y + 74f + ruleShift, 188f, 26f), SkillRuleCore.ClampChance(st.chance),
                    delegate (int v) { st.chance = SkillRuleCore.ClampChance(v); });
                GUI.Label(new Rect(x + 256f, y + 78f + ruleShift, 38f, 20f), "冷却", UiTheme.Small);
                ValueCtl(new Rect(x + 296f, y + 74f + ruleShift, 188f, 26f), SkillRuleCore.ClampCooldown(st.cooldown),
                    delegate (int v) { st.cooldown = SkillRuleCore.ClampCooldown(v); });
                GUI.Label(new Rect(x + 486f, y + 78f + ruleShift, 36f, 20f), "回合", UiTheme.Small);

                // 主效果（随 op 变化）
                if (op == "stat")
                {
                    int ki = Math.Max(0, Array.IndexOf(CustomStatKeys, (st.key ?? "").Trim().ToLowerInvariant()));
                    if (UiTheme.Btn(new Rect(x + 8f, y + 112f + ruleShift, 150f, 26f), "数值：" + CustomStatNames[ki], UiTheme.Button))
                        st.key = CustomStatKeys[(ki + 1) % CustomStatKeys.Length];
                    GUI.Label(new Rect(x + 166f, y + 115f + ruleShift, 54f, 20f), "加多少", UiTheme.Small);
                    ValueCtl(new Rect(x + 222f, y + 112f + ruleShift, 188f, 26f), st.value,
                        delegate (int v) { st.value = Mathf.Clamp(v, -9999, 9999); });
                }
                else if (op == "heal" || op == "stamina" || op == "damage")
                {
                    GUI.Label(new Rect(x + 8f, y + 115f + ruleShift, 44f, 20f), "数值", UiTheme.Small);
                    ValueCtl(new Rect(x + 58f, y + 112f + ruleShift, 188f, 26f), st.value,
                        delegate (int v) { st.value = Mathf.Clamp(op == "damage" ? Mathf.Abs(v) : v, 0, 9999); });
                    GUI.Label(new Rect(x + 258f, y + 115f + ruleShift, w - 266f, 20f), op == "damage" ? "扣目标气血（正数）" : (op == "heal" ? "回复气血（正数）" : "回复气力（正数）"), UiTheme.Small);
                }
                else
                {
                    st.key = GUI.TextField(new Rect(x + 8f, y + 112f + ruleShift, w - 158f, 26f), st.key ?? "", UiTheme.Field);
                    if (string.IsNullOrEmpty(st.key))
                        GUI.Label(new Rect(x + 14f, y + 116f + ruleShift, w - 176f, 20f),
                            op == "trigger" ? "@skill:技能id，或点右边选择" : (op == "remove" ? "词条/助战编号，或 @skill:技能id" : "如 C301、@我的词条、@sup:我的助战"),
                            UiTheme.Small);
                    string pickLabel = op == "trigger" ? "选择技能…" : (op == "effect" ? "选择词条/助战" : "选择目标…");
                    if (UiTheme.Btn(new Rect(x + w - 144f, y + 112f + ruleShift, 136f, 26f), pickLabel, UiTheme.Button))
                    {
                        _customStepTarget = st;
                        _customPickSearch = "";
                        _customPickScroll = Vector2.zero;
                        _customPickMode = op == "trigger" ? 12 : 11;
                    }
                }

                // 第二排：百分比 / 持续 / 说明
                if (op == "stat")
                {
                    GUI.Label(new Rect(x + 8f, y + 152f + ruleShift, 40f, 20f), "按%", UiTheme.Small);
                    ValueCtl(new Rect(x + 50f, y + 148f + ruleShift, 188f, 26f), st.pct,
                        delegate (int v) { st.pct = Mathf.Clamp(v, -1000, 1000); });
                    GUI.Label(new Rect(x + 252f, y + 152f + ruleShift, 40f, 20f), "持续", UiTheme.Small);
                    ValueCtl(new Rect(x + 290f, y + 148f + ruleShift, 188f, 26f), Mathf.Max(0, st.duration),
                        delegate (int v) { st.duration = Mathf.Clamp(v, 0, 99); });
                    GUI.Label(new Rect(x + 482f, y + 152f + ruleShift, 40f, 20f), "回合", UiTheme.Small);
                }
                else if (op == "heal" || op == "stamina" || op == "damage")
                {
                    GUI.Label(new Rect(x + 8f, y + 152f + ruleShift, 40f, 20f), "按%", UiTheme.Small);
                    ValueCtl(new Rect(x + 50f, y + 148f + ruleShift, 188f, 26f), st.pct,
                        delegate (int v) { st.pct = Mathf.Clamp(v, -1000, 1000); });
                    UiTheme.LabelFit(new Rect(x + 250f, y + 151f + ruleShift, w - 258f, 20f), "0 = 用左侧数值；非 0 = 按目标上限的百分比", UiTheme.Small);
                }
                else if (op == "effect" || (op == "remove" && IsSkillRuleSealKey(st.key)))
                {
                    GUI.Label(new Rect(x + 8f, y + 152f + ruleShift, 40f, 20f), "持续", UiTheme.Small);
                    ValueCtl(new Rect(x + 50f, y + 148f + ruleShift, 188f, 26f), Mathf.Max(0, st.duration),
                        delegate (int v) { st.duration = Mathf.Clamp(v, 0, 99); });
                    UiTheme.LabelFit(new Rect(x + 250f, y + 151f + ruleShift, w - 258f, 20f),
                        op == "effect" ? "回合（0 = 本场一直保留）" : "回合（0 = 整场封印；到期后恢复）", UiTheme.Small);
                }
                else if (op == "remove")
                {
                    UiTheme.LabelFit(new Rect(x + 8f, y + 151f + ruleShift, w - 16f, 20f),
                        "词条 / 助战会立即被移除，且本场不再出现；选「技能封印」可让它暂时失效。", UiTheme.Small);
                }
                else
                {
                    UiTheme.LabelFit(new Rect(x + 8f, y + 151f + ruleShift, w - 16f, 20f), "目标技能要有一条 when=施放或被触发（cast）的规则，才会响应这次触发。", UiTheme.Small);
                }

                // 一句话摘要（换行时自动缩小 / 省略）
                UiTheme.LabelFit(new Rect(x + 8f, y + 188f + ruleShift, w - 16f, 44f), "摘要：" + SkillRuleText(st), UiTheme.SmallWrap);
                y += ruleCardH + SkillRuleCardGap;
            }
            if (removeRule >= 0)
            {
                var list = new List<CustomStep>(skill.rules);
                list.RemoveAt(removeRule);
                skill.rules = list.ToArray();
                _customStepTarget = null;
                _customMsg = "已删除一条战斗规则（点保存才写进配置）";
            }
            y += 2f;
            return y;
        }
        private static bool ValidCarrier(string key) => !ArenaData.IsCustomSkill(key) && ArenaData.GetTalent(key)?.Data != null;

        private static readonly string[] CommandSlots = { "不替换", "W 捅人", "Q 嘴攻", "R 暗器", "E 备揍", "S 任意绝招", "S 绝招一", "S 绝招二", "S 绝招三" };

        private static float DrawCommandEditor(Rect area, float y, CommandBinding c, CustomSkillDef skill)
        {
            float x = area.x + 6f, w = area.width - 12f;
            bool active = !string.IsNullOrEmpty(skill?.activeAction);
            if (skill == null)
            {
                var choices = ArenaData.CustomSkills.Where(d => !string.IsNullOrEmpty(d.activeAction)).OrderBy(d => d.id, StringComparer.Ordinal).ToList();
                int index = choices.FindIndex(d => d.id == c.move);
                string title = c.move.Length == 0 ? "不授招" : index < 0 ? "无效 · " + c.move : choices[index].name + " [" + c.move + "]";
                GUI.Label(new Rect(x, y + 3f, 96f, 22f), "词条授招", UiTheme.Small);
                if (UiTheme.Btn(new Rect(x + 94f, y, w - 94f, 26f), title))
                    c.move = index + 1 < choices.Count ? choices[index + 1].id : "";
                y += 32f;
            }
            if (active)
            {
                if (UiTheme.Btn(new Rect(x, y, 178f, 26f), c.separate ? "仅备选招式" : "替换原版指令", UiTheme.ButtonOn))
                    c.separate = !c.separate;
            }
            else if (skill == null && c.move.Length > 0)
                GUI.Label(new Rect(x, y + 3f, 180f, 22f), "使用所授招式的动作", UiTheme.Small);
            else
                CycleAt(new Rect(x, y, 178f, 26f), ArenaData.MoveKeys, CommandSlots, c.slot, v => c.slot = v);
            GUI.Label(new Rect(x + 194f, y + 3f, 70f, 22f), "优先级", UiTheme.Small);
            ValueCtl(new Rect(x + 270f, y, 188f, 26f), c.priority, v => c.priority = Mathf.Clamp(v, -99, 99));
            y += 32f;
            y = Labeled(area, y, "指令名", c.label, v => c.label = v);
            y = Labeled(area, y, "指令条件", c.cond, v => c.cond = v);
            UiTheme.LabelFit(new Rect(x, y, w, 22f), "如 realm>=2，留空始终生效。名称留空用招式或来源名，优先级高者先用。", UiTheme.Small);
            y += 23f;
            UiTheme.LabelFit(new Rect(x, y, w, 22f), active ? "冷却或气力不足时回退。手操点「备选指令」可选择原招。"
                : skill == null ? "授招仅在词条生效时可用。不授招时可只改指令名，保留原版效果。"
                : "被动技能可只改指令名。要改变出招效果，请在上方选择主动动作。", UiTheme.Small);
            return y + 28f;
        }

        private static float DrawMoveOptions(Rect area, float y, CustomSkillDef sk)
        {
            float x = area.x + 6f, w = area.width - 12f;
            if (UiTheme.Btn(new Rect(x, y, 128f, 26f), sk.staminaCost < 0 ? "气耗 · 原版" : "气耗 · 固定"))
                sk.staminaCost = sk.staminaCost < 0 ? 0 : -1;
            if (sk.staminaCost >= 0)
                ValueCtl(new Rect(x + 136f, y, 188f, 26f), sk.staminaCost, v => sk.staminaCost = Mathf.Clamp(v, 0, 99999));
            UiTheme.LabelFit(new Rect(x + 332f, y + 3f, w - 334f, 22f), "固定 0 为免费，施放即扣气", UiTheme.Small);
            y += 32f;
            GUI.Label(new Rect(x, y + 3f, 128f, 22f), "招式独立冷却", UiTheme.Small);
            ValueCtl(new Rect(x + 136f, y, 188f, 26f), sk.moveCooldown, v => sk.moveCooldown = SkillRuleCore.ClampCooldown(v));
            UiTheme.LabelFit(new Rect(x + 332f, y + 3f, w - 334f, 22f), "完整回合，未命中也计入", UiTheme.Small);
            y += 32f;
            if (UiTheme.Btn(new Rect(x, y, 128f, 26f), sk.Direct ? "关闭公式攻击" : "启用公式攻击"))
            {
                sk.damageFormula = sk.Direct ? "" : "10 + str + lv * 2 - foedef";
                _editingFormula = sk.Direct ? sk : null;
            }
            UiTheme.LabelFit(new Rect(x + 136f, y + 3f, w - 138f, 22f),
                "替换原版打击。施放规则独立执行，另加扣血规则会叠加。", UiTheme.Small);
            y += 32f;
            if (!sk.Direct && sk.damageFormula != "") sk.damageFormula = "";
            if (sk.Direct || _editingFormula == sk)
            {
                _editingFormula = sk;
                y = Labeled(area, y, "首段公式", sk.damageFormula, v => sk.damageFormula = v);
                UiTheme.LabelFit(new Rect(x, y, w, 22f), MoveFormula.Valid(sk.damageFormula)
                    ? "支持 + - * / ( ) 和小数，最终伤害取整并限制在 0～99999。"
                    : "公式为空或无效，请检查属性名、括号与除数。", UiTheme.Small);
                y += 22f;
                UiTheme.LabelFit(new Rect(x, y, w, 22f), "lv 等级，str sta dex sword fist wpn talk def hp mp，对手属性加 foe 前缀。", UiTheme.Small);
                y += 26f;
                GUI.Label(new Rect(x, y + 3f, 128f, 22f), "命中率 %", UiTheme.Small);
                ValueCtl(new Rect(x + 136f, y, 188f, 26f), sk.hitChance, v => sk.hitChance = SkillRuleCore.ClampChance(v));
                GUI.Label(new Rect(x + 338f, y + 3f, 46f, 22f), "动画", UiTheme.Small);
                CycleAt(new Rect(x + 388f, y, 118f, 26f), ArenaData.AnimationKeys, ArenaData.AnimationNames,
                    sk.animation, v => sk.animation = v);
                y += 34f;
                void Rates(string label, int first, Action<int> setFirst, string other, int second, Action<int> setSecond)
                {
                    GUI.Label(new Rect(x, y + 3f, 90f, 22f), label, UiTheme.Small);
                    ValueCtl(new Rect(x + 87f, y, 188f, 26f), first, setFirst);
                    GUI.Label(new Rect(x + 282f, y + 3f, 88f, 22f), other, UiTheme.Small);
                    ValueCtl(new Rect(x + 368f, y, 188f, 26f), second, setSecond);
                    y += 32f;
                }
                Rates("首段暴击%", sk.critChance, v => sk.critChance = SkillRuleCore.ClampChance(v),
                    "暴伤倍率%", sk.critPercent, v => sk.critPercent = Mathf.Clamp(v, 100, 1000));
                GUI.Label(new Rect(x, y + 3f, 90f, 22f), "克制动作", UiTheme.Small);
                CycleAt(new Rect(x + 87f, y, 187f, 26f), ArenaData.MoveKeys, CounterNames,
                    sk.counterAction, v => sk.counterAction = v);
                GUI.Label(new Rect(x + 282f, y + 3f, 88f, 22f), "克制倍率%", UiTheme.Small);
                ValueCtl(new Rect(x + 368f, y, 188f, 26f), sk.counterPercent, v => sk.counterPercent = Mathf.Clamp(v, 100, 1000));
                y += 32f;
                y = Labeled(area, y, "克制招式 id", sk.counterSkill, v => sk.counterSkill = v);
                UiTheme.LabelFit(new Rect(x, y, w, 22f), "动作或招式编号匹配时加成一次，可叠加暴击。倍率对所有段生效。", UiTheme.Small);
                y += 26f;
                int remove = -1;
                for (int i = 0; i < sk.extraHits.Count; i++)
                {
                    var part = sk.extraHits[i];
                    y = Labeled(area, y, "第 " + (i + 2) + " 段公式", part.damageFormula, v => part.damageFormula = v);
                    Rates("命中率%", part.hitChance, v => part.hitChance = SkillRuleCore.ClampChance(v),
                        "暴击率%", part.critChance, v => part.critChance = SkillRuleCore.ClampChance(v));
                    if (UiTheme.Btn(new Rect(x, y, 120f, 26f), "删除第 " + (i + 2) + " 段")) remove = i;
                    if (!MoveFormula.Valid(part.damageFormula))
                        GUI.Label(new Rect(x + 132f, y, w - 132f, 24f), "公式无效，整招不可用", UiTheme.Small);
                    y += 34f;
                }
                if (remove >= 0) sk.extraHits.RemoveAt(remove);
                if (sk.extraHits.Count < CustomSkillDef.MaxHits - 1 && UiTheme.Btn(new Rect(x, y, 120f, 28f), "添加一段", UiTheme.ButtonOn))
                    sk.extraHits.Add(new CustomSkillDef.ExtraHit { damageFormula = sk.damageFormula, hitChance = sk.hitChance, critChance = sk.critChance });
                UiTheme.LabelFit(new Rect(x + 130f, y + 3f, w - 130f, 22f), "最多 8 段。在战斗规则中选择「本招每段命中 / 暴击 / 克制命中」。", UiTheme.Small);
                y += 36f;
            }
            return y;
        }
        private static readonly string[] CounterNames = { "不克制动作", "捅人", "嘴攻", "暗器", "备揍", "任意绝招", "绝招一", "绝招二", "绝招三" };
        private static CustomSkillDef _editingFormula;

        private static float DrawBookBody(Rect area, float y)
        {
            var b = CustomBookDefAt(_customSel);
            if (b == null) return y;
            float x = area.x + 6f;
            float w = area.width - 12f;
            if (_customTab == 3)
            {
                var sk = b as CustomSkillDef;
                if (sk == null) return y;
                bool standalone = string.IsNullOrWhiteSpace(sk.borrow);
                UiTheme.LabelFit(new Rect(x, y, w, 20f), standalone
                    ? "独立技能使用自定数值和词条，等级上限可调。"
                    : "借用时同时继承原版效果。点「独立技能」可以清空载体。", UiTheme.Small);
                y += 24f;
                if (UiTheme.Btn(new Rect(x, y, 136f, 28f), "独立技能", standalone ? UiTheme.ButtonOn : UiTheme.Button))
                {
                    sk.borrow = "";
                    _customMsg = "已改为独立技能，原版效果随保存移除。";
                }
                string bn = standalone ? "借用原版技能…" : "借用 · " + TalentName(sk.borrow) + " [" + sk.borrow + "]";
                if (UiTheme.Btn(new Rect(x + 144f, y, w - 144f, 28f), bn, standalone ? UiTheme.Button : UiTheme.ButtonOn))
                {
                    _customPickSearch = "";
                    _customPickScroll = Vector2.zero;
                    _customPickMode = 5;
                }
                y += 38f;
                GUI.Label(new Rect(x, y + 3f, 90f, 22f), "主动动作", UiTheme.Small);
                CycleAt(new Rect(x + 100f, y, 144f, 26f), ArenaData.MoveKeys, ArenaData.MoveNames,
                    sk.activeAction, v => sk.activeAction = v);
                UiTheme.LabelFit(new Rect(x + 252f, y, w - 254f, 26f), "点击切换动作，保留原版出手资格判定", UiTheme.Small);
                UiTheme.LabelFit(new Rect(x, y + 29f, w, 20f),
                    string.IsNullOrEmpty(sk.activeAction) ? "选择动作即可创建手操招式，原有被动规则保留。"
                    : sk.Direct || SkillRuleCore.HasRunnableRule(sk.rules, "cast", 1)
                        ? "可直接使用原版指令。点「备选指令」可选原招和其他招式。"
                        : "请启用公式攻击或添加「施放或被触发」规则。", UiTheme.Small);
                y += 52f;
                y = DrawCommandEditor(area, y, sk.command, sk);
                if (!string.IsNullOrEmpty(sk.activeAction)) y = DrawMoveOptions(area, y, sk);
            }
            y = Labeled(area, y, "名字", b.name, delegate (string v) { b.name = v; });
            y = Labeled(area, y, "id", b.id, delegate (string v) { b.id = v; });
            y = Labeled(area, y, "说明", b.desc, delegate (string v) { b.desc = v; });
            y = Labeled(area, y, "分类", b.type, delegate (string v) { b.type = v; });
            if (b is CustomEquipDef equip)
            {
                GUI.Label(new Rect(x, y, w, 22f), "装备槽 · 会替换同槽的原版或自制装备", UiTheme.Small);
                y += 25f;
                float cell = (w + 4f) / 4f;
                var choices = ArenaData.EquipSlotNames;
                for (int i = 0; i < choices.Length; i++)
                    if (UiTheme.Btn(new Rect(x + i % 4 * cell, y + i / 4 * 32f, cell - 4f, 28f),
                        choices[i], equip.slot == choices[i] ? UiTheme.ButtonOn : UiTheme.Button))
                        equip.slot = choices[i];
                y += 70f;
            }
            if (b is CustomSkillDef skill && !string.IsNullOrWhiteSpace(skill.borrow))
            {
                string cap = ValidCarrier(skill.borrow) ? "随载体练到 " + ArenaData.GetTalent(skill.borrow).MaxLevel + " 级"
                    : "载体无效，请更换或切回独立技能。";
                UiTheme.LabelFit(new Rect(x, y, w, 26f), cap, UiTheme.Small);
                y += 32f;
            }
            else y = IntRow(area, y, "满级", b.maxLevel, 1, 1, 30, delegate (int v) { b.maxLevel = v; });
            GUI.Label(new Rect(x, y, w, 20f), "每级都加的数值（练到几级就乘几级）", UiTheme.Small);
            y += 24f;
            if (b.perLevel == null) b.perLevel = new Dictionary<string, int>();
            y = DrawDeltaRows(area, y, b.perLevel);
            y = DrawCurveRows(area, y, b);
            y += 8f;
            GUI.Label(new Rect(x, y, w, 20f), "练满之后再额外加的数值", UiTheme.Small);
            y += 24f;
            if (b.atMaxStats == null) b.atMaxStats = new Dictionary<string, int>();
            y = DrawDeltaRows(area, y, b.atMaxStats);
            y += 8f;
            if (b is CustomSkillDef learned)
            {
                UiTheme.LabelFit(new Rect(x, y, w, 22f), "习得附带词条 · 技能入槽后从 1 级起生效，重复赠送只算一次", UiTheme.Small);
                y += 25f;
                var keys = learned.onLearnSpecials ?? new string[0];
                float xx = x;
                int remove = -1;
                for (int i = 0; i < keys.Length; i++)
                {
                    if (xx + 160f > x + w) { xx = x; y += 32f; }
                    if (UiTheme.Btn(new Rect(xx, y, 154f, 28f), ArenaData.SpecialDisplayName(keys[i]) + "  ×", UiTheme.ButtonOn)) remove = i;
                    xx += 160f;
                }
                if (keys.Length > 0) y += 34f;
                if (remove >= 0)
                {
                    var keep = new List<string>(keys);
                    keep.RemoveAt(remove);
                    learned.onLearnSpecials = keep.ToArray();
                }
                if (UiTheme.Btn(new Rect(x, y, 220f, 28f), "＋ 选择习得附带词条"))
                {
                    _customPickMode = 8;
                    _customPickSearch = "";
                    _customPickScroll = Vector2.zero;
                }
                y += 40f;
            }
            {
                bool isSkillBook = _customTab == 3;
                GUI.Label(new Rect(x, y, w, 20f), isSkillBook ? "技能满级附带词条（自制 / 原版）" : "满级赠送词条（自制 / 原版）", UiTheme.Small);
                y += 24f;
                var ms = b.atMaxSpecials ?? new string[0];
                float cx = x;
                int removed = -1;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (cx + 160f > x + w) { cx = x; y += 32f; }
                    if (UiTheme.Btn(new Rect(cx, y, 154f, 28f), ArenaData.SpecialDisplayName(ms[i]) + "  ×", UiTheme.ButtonOn)) removed = i;
                    cx += 160f;
                }
                if (ms.Length > 0) y += 34f;
                if (removed >= 0)
                {
                    var list = new List<string>(ms);
                    list.RemoveAt(removed);
                    b.atMaxSpecials = list.ToArray();
                }
                if (UiTheme.Btn(new Rect(x, y, 220f, 28f), isSkillBook ? "＋ 选技能附带词条" : "＋ 选一条词条（自制 / 原版）", UiTheme.Button)) _customPickMode = 2;
                y += 40f;

                {
                    GUI.Label(new Rect(x, y, w, 20f), isSkillBook ? "技能满级再授技能（占用技能槽，重复授予取较高等级）" : "满级赠送技能（占用技能槽，重复授予取较高等级）", UiTheme.Small);
                    y += 24f;
                    var ts = b.atMaxTalents ?? new string[0];
                    float tx = x;
                    int tdel = -1;
                    for (int i = 0; i < ts.Length; i++)
                    {
                        if (tx + 210f > x + w) { tx = x; y += 32f; }
                        if (UiTheme.Btn(new Rect(tx, y, 204f, 28f), ArenaData.TalentDisplayName(ts[i]) + "  ×", UiTheme.ButtonOn)) tdel = i;
                        tx += 210f;
                    }
                    if (ts.Length > 0) y += 34f;
                    if (tdel >= 0)
                    {
                        var list = new List<string>(ts);
                        list.RemoveAt(tdel);
                        b.atMaxTalents = list.ToArray();
                    }
                    if (UiTheme.Btn(new Rect(x, y, 220f, 28f), isSkillBook ? "＋ 选技能再授一条技能" : "＋ 选一条技能（自制 / 原版）", UiTheme.Button)) _customPickMode = 6;
                    y += 40f;
                }

                // 4.29.43：逐级赠技——JSON 里的 atLevelTalents 之前只有解析和生效逻辑，界面完全没入口。
                {
                    GUI.Label(new Rect(x, y, w, 20f), isSkillBook ? "逐级赠送技能 · 技能练到该级就学会（占用技能槽，重复授予取较高等级）" : "逐级赠送技能 · 武学/装备练到该级就学会（占用技能槽，重复授予取较高等级）", UiTheme.Small);
                    y += 24f;
                    int maxLv = Mathf.Max(1, b.maxLevel);
                    _customTalentLevel = Mathf.Clamp(_customTalentLevel, 1, maxLv);
                    if (UiTheme.Btn(new Rect(x, y, 34f, 26f), "◀", UiTheme.Button))
                        _customTalentLevel = _customTalentLevel <= 1 ? maxLv : _customTalentLevel - 1;
                    GUI.Label(new Rect(x + 42f, y + 4f, 90f, 22f), "第 " + _customTalentLevel + " 级", UiTheme.Small);
                    if (UiTheme.Btn(new Rect(x + 138f, y, 34f, 26f), "▶", UiTheme.Button))
                        _customTalentLevel = _customTalentLevel >= maxLv ? 1 : _customTalentLevel + 1;
                    GUI.Label(new Rect(x + 184f, y + 4f, w - 184f, 22f), "当前满级 " + b.maxLevel + "；高于满级的条目不会生效", UiTheme.Small);
                    y += 34f;
                    if (b.atLevelTalents == null) b.atLevelTalents = new Dictionary<int, string[]>();
                    string[] lvTalents;
                    if (!b.atLevelTalents.TryGetValue(_customTalentLevel, out lvTalents) || lvTalents == null) lvTalents = new string[0];
                    float lx = x;
                    int ldel = -1;
                    for (int i = 0; i < lvTalents.Length; i++)
                    {
                        if (lx + 210f > x + w) { lx = x; y += 32f; }
                        if (UiTheme.Btn(new Rect(lx, y, 204f, 28f), ArenaData.TalentDisplayName(lvTalents[i]) + "  ×", UiTheme.ButtonOn)) ldel = i;
                        lx += 210f;
                    }
                    if (lvTalents.Length > 0) y += 34f;
                    if (ldel >= 0)
                    {
                        var llist = new List<string>(lvTalents);
                        llist.RemoveAt(ldel);
                        if (llist.Count > 0) b.atLevelTalents[_customTalentLevel] = llist.ToArray();
                        else b.atLevelTalents.Remove(_customTalentLevel);
                    }
                    if (UiTheme.Btn(new Rect(x, y, 260f, 28f), "＋ 为第 " + _customTalentLevel + " 级选一条技能（自制 / 原版）", UiTheme.Button))
                    {
                        _customPickSearch = "";
                        _customPickScroll = Vector2.zero;
                        _customPickMode = 10;
                    }
                    y += 40f;
                }
            }
            if (b is CustomSkillDef ruled) y = DrawSkillRulesEditor(area, y, ruled);
            return y;
        }

        private static float Labeled(Rect area, float y, string label, string val, Action<string> set)
        {
            GUI.Label(new Rect(area.x + 6f, y + 3f, 90f, 22f), label, UiTheme.Small);
            set(GUI.TextField(new Rect(area.x + 100f, y, Mathf.Max(80f, area.width - 112f), 26f), val ?? "", UiTheme.Field));
            return y + 32f;
        }

        private static float IntRow(Rect area, float y, string label, int v, int step, int min, int max, Action<int> set)
        {
            GUI.Label(new Rect(area.x + 6f, y + 3f, 90f, 22f), label, UiTheme.Small);
            float x = area.x + 100f;
            if (UiTheme.Btn(new Rect(x, y, 30f, 26f), "-", UiTheme.Button)) set(Mathf.Clamp(v - step, min, max));
            GUI.Label(new Rect(x + 34f, y + 4f, 60f, 22f), v.ToString(), UiTheme.Small);
            if (UiTheme.Btn(new Rect(x + 96f, y, 30f, 26f), "+", UiTheme.Button)) set(Mathf.Clamp(v + step, min, max));
            return y + 32f;
        }

        private static void CycleAt(Rect r, string[] keys, string[] names, string cur, Action<string> set)
        {
            int idx = 0;
            string c = (cur ?? "").Trim().ToLowerInvariant();
            for (int i = 0; i < keys.Length; i++) { if (keys[i] == c) { idx = i; break; } }
            if (UiTheme.Btn(r, names[idx], UiTheme.Button)) set(keys[(idx + 1) % keys.Length]);
        }

        private static void ValueCtl(Rect r, int v, Action<int> set)
        {
            if (UiTheme.Btn(new Rect(r.x, r.y, 34f, 26f), "-10", UiTheme.Button)) set(v - 10);
            if (UiTheme.Btn(new Rect(r.x + 36f, r.y, 26f, 26f), "-", UiTheme.Button)) set(v - 1);
            GUI.Label(new Rect(r.x + 66f, r.y + 4f, 56f, 22f), v.ToString(), UiTheme.Small);
            if (UiTheme.Btn(new Rect(r.x + 124f, r.y, 26f, 26f), "+", UiTheme.Button)) set(v + 1);
            if (UiTheme.Btn(new Rect(r.x + 154f, r.y, 34f, 26f), "+10", UiTheme.Button)) set(v + 10);
        }

        private static float DrawDeltaRows(Rect area, float y, Dictionary<string, int> map)
        {
            float x = area.x + 6f;
            var keys = new List<string>(map.Keys);
            string remove = null;
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                int v = map[k];
                int ki = Math.Max(0, Array.IndexOf(DeltaKeys, k));
                if (UiTheme.Btn(new Rect(x, y, 130f, 26f), StatLabel(k), UiTheme.Button))
                {
                    for (int offset = 1; offset < DeltaKeys.Length; offset++)
                    {
                        string nk = DeltaKeys[(ki + offset) % DeltaKeys.Length];
                        if (map.ContainsKey(nk)) continue;
                        map.Remove(k); map[nk] = v;
                        break;
                    }
                }
                if (UiTheme.Btn(new Rect(x + 134f, y, 30f, 26f), "-", UiTheme.Button)) map[k] = Mathf.Clamp(v - 1, -999, 999);
                GUI.Label(new Rect(x + 168f, y + 4f, 28f, 22f), v.ToString(), UiTheme.Small);
                if (UiTheme.Btn(new Rect(x + 200f, y, 30f, 26f), "+", UiTheme.Button)) map[k] = Mathf.Clamp(v + 1, -999, 999);
                if (UiTheme.Btn(new Rect(x + 234f, y, 30f, 26f), "×", UiTheme.Button)) remove = k;
                y += 30f;
            }
            if (remove != null) map.Remove(remove);
            if (UiTheme.Btn(new Rect(x, y, 150f, 26f), "＋ 加一项", UiTheme.Button))
            {
                for (int i = 0; i < DeltaKeys.Length; i++)
                {
                    if (!map.ContainsKey(DeltaKeys[i])) { map[DeltaKeys[i]] = 1; break; }
                }
            }
            return y + 32f;
        }

        private static int _curveLevel = 1;
        private static float DrawCurveRows(Rect area, float y, CustomBookDef book)
        {
            if (book.curves == null) book.curves = new Dictionary<string, int[]>();
            float x = area.x + 6f;
            GUI.Label(new Rect(x, y, area.width - 12f, 20f), "动态曲线 · 数组下标对应等级，0 级值只作基准，当前值减去 0 级值后生效", UiTheme.Small);
            y += 24f;
            int cap = book is CustomSkillDef sk && ValidCarrier(sk.borrow) ? ArenaData.GetTalent(sk.borrow).MaxLevel : book.maxLevel;
            cap = Mathf.Clamp(cap, 1, 30);
            _curveLevel = Mathf.Clamp(_curveLevel, 0, cap);
            if (UiTheme.Btn(new Rect(x, y, 36f, 26f), "◀")) _curveLevel = _curveLevel == 0 ? cap : _curveLevel - 1;
            GUI.Label(new Rect(x + 44f, y + 3f, 96f, 22f), "编辑 " + _curveLevel + " 级", UiTheme.Small);
            if (UiTheme.Btn(new Rect(x + 142f, y, 36f, 26f), "▶")) _curveLevel = (_curveLevel + 1) % (cap + 1);
            UiTheme.LabelFit(new Rect(x + 190f, y, area.width - 208f, 26f), "没有填写的后续等级沿用最后一项", UiTheme.Small);
            y += 32f;
            var keys = new List<string>(book.curves.Keys);
            string remove = null;
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                int[] values = book.curves[key] ?? new int[] { 0 };
                int ki = Math.Max(0, Array.IndexOf(DeltaKeys, key));
                if (UiTheme.Btn(new Rect(x, y, 130f, 26f), StatLabel(key), UiTheme.Button))
                {
                    for (int offset = 1; offset < DeltaKeys.Length; offset++)
                    {
                        string nk = DeltaKeys[(ki + offset) % DeltaKeys.Length];
                        if (book.curves.ContainsKey(nk)) continue;
                        book.curves.Remove(key); book.curves[nk] = values; key = nk;
                        break;
                    }
                }
                int at = values[Math.Min(_curveLevel, values.Length - 1)];
                ValueCtl(new Rect(x + 136f, y, 188f, 26f), at, v =>
                {
                    var next = Enumerable.Repeat(values[values.Length - 1], Math.Max(values.Length, _curveLevel + 1)).ToArray();
                    Array.Copy(values, next, values.Length);
                    next[_curveLevel] = Mathf.Clamp(v, -99999, 99999);
                    book.curves[key] = next;
                });
                GUI.Label(new Rect(x + 334f, y + 3f, 130f, 22f), "净增 " + (at - values[0]), UiTheme.Small);
                if (UiTheme.Btn(new Rect(x + area.width - 50f, y, 30f, 26f), "×", UiTheme.Button)) remove = key;
                UiTheme.LabelFit(new Rect(x, y + 29f, area.width - 18f, 22f), "0 级起  " + string.Join("，", values), UiTheme.Small);
                y += 56f;
            }
            if (remove != null) book.curves.Remove(remove);
            if (UiTheme.Btn(new Rect(x, y, 150f, 26f), "＋ 加一条曲线", UiTheme.Button))
            {
                for (int i = 0; i < DeltaKeys.Length; i++)
                    if (!book.curves.ContainsKey(DeltaKeys[i])) { book.curves[DeltaKeys[i]] = new[] { 0, 1 }; break; }
            }
            return y + 32f;
        }

        private static void AddCustomBlank()
        {
            _customBodyScroll = Vector2.zero;   // 4.29.32：新建后正文从顶部显示
            if (_customTab == 3)
            {
                var k = new CustomSkillDef();
                k.id = ArenaData.NewCustomSkillId();
                k.name = "自制技能";
                k.desc = "";
                k.type = "自制";
                k.borrow = "";
                k.maxLevel = 10;
                k.perLevel = new Dictionary<string, int>();
                k.perLevel["str"] = 2;
                k.atMaxStats = new Dictionary<string, int>();
                k.atMaxSpecials = new string[0];
                ArenaData.CustomSkills.Add(k);
                _customSel = ArenaData.CustomSkills.Count - 1;
                _customMsg = "新建独立技能 " + k.id + "，保存即可选用，也可以附带原版技能。";
                return;
            }
            if (_customTab == 2)
            {
                var s = new CustomSpecialDef();
                s.id = ArenaData.NewCustomSupportId();
                s.name = "自制助战";
                s.desc = "";
                s.copies = 1;
                var st = new CustomStep();
                st.when = "add";
                st.op = "stat";
                st.target = "self";
                st.key = "def";
                st.value = 10;
                s.steps = new CustomStep[] { st };
                ArenaData.CustomSupports.Add(s);
                _customSel = ArenaData.CustomSupports.Count - 1;
                _customMsg = "新建了 " + s.id + "：改完点「保存」才会写进配置、出现在助战列表里";
                return;
            }
            // 4.29.29：自制装备（练到几级就乘几级，满级再加一份）
            if (_customTab == 4)
            {
                var eq = new CustomEquipDef();
                eq.id = ArenaData.NewCustomEquipId();
                eq.name = "自制装备";
                eq.desc = "";
                eq.type = "自制";
                eq.maxLevel = 10;
                eq.perLevel = new Dictionary<string, int>();
                eq.perLevel["def"] = 2;
                eq.atMaxStats = new Dictionary<string, int>();
                eq.atMaxStats["hp"] = 30;
                eq.atMaxSpecials = new string[0];
                ArenaData.CustomEquips.Add(eq);
                _customSel = ArenaData.CustomEquips.Count - 1;
                _customMsg = "新建了 " + eq.id + "：改完点「保存」才会写进配置、出现在装备列表里";
                return;
            }
            if (_customTab == 0)
            {
                var d = new CustomSpecialDef();
                d.id = ArenaData.NewCustomSpecialId();
                d.name = "自制词条";
                d.desc = "";
                d.copies = 1;
                var st = new CustomStep();
                st.when = "add";
                st.op = "stat";
                st.target = "self";
                st.key = "str";
                st.value = 10;
                d.steps = new CustomStep[] { st };
                ArenaData.CustomSpecials.Add(d);
                _customSel = ArenaData.CustomSpecials.Count - 1;
                _customMsg = "新建了 " + d.id + "：改完点「保存」才会写进配置、出现在词条列表里";
            }
            else
            {
                var b = new CustomBookDef();
                b.id = ArenaData.NewCustomBookId();
                b.name = "自制武学";
                b.desc = "";
                b.type = "自制";
                b.maxLevel = 10;
                b.perLevel = new Dictionary<string, int>();
                b.perLevel["str"] = 3;
                b.atMaxStats = new Dictionary<string, int>();
                b.atMaxStats["hp"] = 50;
                b.atMaxSpecials = new string[0];
                ArenaData.CustomBooks.Add(b);
                _customSel = ArenaData.CustomBooks.Count - 1;
                _customMsg = "新建了 " + b.id + "：改完点「保存」才会写进配置、出现在武学列表里";
            }
        }

        private static void DeleteCustomSelected()
        {
            if (_customSel < 0 || _customSel >= CustomCount) return;
            _customBodyScroll = Vector2.zero;   // 4.29.32：删掉后正文别停在上一条的位置
            if (_customTab == 3)
            {
                var k = CustomBookDefAt(_customSel) as CustomSkillDef;
                if (k == null) return;
                ArenaData.CustomSkills.Remove(k);
                _customMsg = "已从列表删掉 @skill:" + k.id + "（点「保存」才写回配置）";
                _customSel = Mathf.Clamp(_customSel, -1, CustomCount - 1);
                return;
            }
            if (_customTab == 2)
            {
                var s = CustomSupportDefAt(_customSel);
                if (s == null) return;
                ArenaData.CustomSupports.Remove(s);
                _customMsg = "已从列表删掉 @sup:" + s.id + "（点「保存」才写回配置）";
                _customSel = Mathf.Clamp(_customSel, -1, CustomCount - 1);
                return;
            }
            // 4.29.29：装备页
            if (_customTab == 4)
            {
                var eq = CustomBookDefAt(_customSel);
                if (eq == null) return;
                var list = ArenaData.CustomEquips;
                for (int i = 0; i < list.Count; i++)
                {
                    if (ReferenceEquals(list[i], eq)) { list.RemoveAt(i); break; }
                }
                _customMsg = "已从列表删掉 @equip:" + eq.id + "（点「保存」才写回配置）";
                _customSel = Mathf.Clamp(_customSel, -1, CustomCount - 1);
                return;
            }
            if (_customTab == 0)
            {
                var d = CustomSpecialDefAt(_customSel);
                if (d == null) return;
                ArenaData.CustomSpecials.Remove(d);
                _customMsg = "已从列表删掉 @" + d.id + "（点「保存」才写回配置）";
            }
            else
            {
                var b = CustomBookDefAt(_customSel);
                if (b == null) return;
                ArenaData.CustomBooks.Remove(b);
                _customMsg = "已从列表删掉 @" + b.id + "（点「保存」才写回配置）";
            }
            _customSel = Mathf.Clamp(_customSel, -1, CustomCount - 1);
        }
    }
}
