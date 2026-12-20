using System;
using System.Linq;
using UnityEngine;

namespace CricketArena
{
    public partial class ArenaOverlay
    {
        private sealed class OriginalCard
        {
            public string Title, Id, Details, Steps;
            public OriginalCard(string name, string id, string details, string steps)
            {
                Title = name;
                Id = id;
                Details = details;
                Steps = steps;
            }
        }

        private static int _exampleTab = -1;
        private static OriginalCard _example;

        // 只读取游戏目录。示例没有自制 ID，不注册进角色、内容包或联机指纹。
        private static OriginalCard OriginalExample()
        {
            if (_exampleTab == _customTab && _example != null) return _example;
            _exampleTab = _customTab;
            _example = null;
            bool Native(string key) => !string.IsNullOrWhiteSpace(key) && !key.StartsWith("@", StringComparison.Ordinal);
            switch (_customTab)
            {
                case 0:
                    var specials = ArenaData.Specials.Where(x => Native(x.Key) && !string.IsNullOrEmpty(x.Name) && !string.IsNullOrEmpty(x.Desc));
                    var sp = specials.FirstOrDefault(x => x.Key == "C301") ?? specials.FirstOrDefault();
                    if (sp != null) _example = new OriginalCard(sp.Name, sp.Key, sp.Desc + (sp.Repeatable ? "\n可叠加" : "\n不可重复"),
                        "① 点「新建」，取一个容易搜索的名字。\n② 想沿用上面的效果，选「挂一条原版词条」，按编号找到 " + sp.Key + "。删掉新建时预填的加属性步骤，就只保留原效果。\n③ 保存全部，给角色选上词条。若只想改指令名，设置指令位置和名称，保持「不授招」。");
                    break;
                case 1:
                    var books = ArenaData.Books.Where(x => Native(x.Id) && x.Book != null && x.MaxLevel > 1 && x.Levels != null);
                    var b = books.FirstOrDefault(x => x.GrantedTalents?.Count > 0) ?? books.FirstOrDefault();
                    if (b != null) _example = new OriginalCard(b.Name, b.Id, b.Type + "  ·  满级 " + b.MaxLevel + " 级\n"
                        + ArenaData.BookPreview(b, 1)[1] + "\n" + string.Join("\n", ArenaData.BookPreview(b, 0)),
                        "① 新建武学，满级设为 " + b.MaxLevel + "。对照上面的第 1 级和满级累计值。\n② 每级固定增加的属性填「每级」。例如每级加 2，练到 3 级共加 6。增长不均匀时用动态曲线，同一份加成只填一处。\n③ 按等级添加赠送技能。保存后给角色学武学，切换等级核对预览。");
                    break;
                case 2:
                    var a = ArenaData.Supports.FirstOrDefault(x => Native(x.Key) && x.Effect != null && x.Units > 0 && !string.IsNullOrEmpty(x.Desc) && x.Desc != x.Key);
                    if (a != null) _example = new OriginalCard(a.Desc.Split('\n')[0], a.Key, a.Desc + "\n原版效果共 " + a.Units + " 项",
                        "① 新建助战，点「挂一条原版助战」，搜索 " + a.Key + "。\n② 只想沿用原效果时，移除预填的防御加成。若还想每回合回血，再加一步，选每回合、自己、回血，数值填 5。\n③ 保存后到角色的助战页选中它。先不设触发条件，受伤后观察血量变化。");
                    break;
                case 3:
                    var talents = ArenaData.Talents.Where(x => Native(x.Id) && x.Data != null && !string.IsNullOrEmpty(x.Desc));
                    var t = talents.FirstOrDefault(x => x.Id == "3118" || x.Name == "不动禅") ?? talents.FirstOrDefault();
                    if (t != null) _example = new OriginalCard(t.Name, t.Id, t.Desc + "\n最高等级  " + t.MaxLevel,
                        "① 新建技能，想沿用原版能力就点「借用原版技能」，选择「" + t.Name + "」。不需要额外加成时清掉预填属性。\n② 想自己决定伤害，改用独立技能，选主动动作、气力和命中率，再选「替换原版指令」。\n③ 保存后让角色学会它，进入手操对战查看对应指令。冷却或气力不足时会回到原指令。");
                    break;
                case 4:
                    var e = ArenaData.Equips.FirstOrDefault(x => Native(x.Key) && x.Data != null && x.MaxLevel > 0 && ArenaData.IsCombatEquipType(x.Type));
                    if (e != null) _example = new OriginalCard(e.Name, e.Key, e.TypeName + "  ·  满级 " + e.MaxLevel + " 级\n" + e.Desc
                        + "\n" + ArenaData.EquipEffectText(e.Data, e.MaxLevel),
                        "① 新建装备，按原版类别选择装备部位和等级上限。\n② 把固定成长填进「每级」，只在最后一级获得的属性填进「满级」。例如每级防御加 2，满级再加 30 血。\n③ 保存后给角色穿上，在 1 级和满级分别看属性变化。");
                    break;
            }
            return _example ?? new OriginalCard("原版" + CustomTabs[_customTab], "", "暂未读取到原版资料。", "可先点「新建」制作自己的内容，或在「教程」查看步骤。");
        }

        private static void DrawOriginalExample(Rect rect)
        {
            var card = OriginalExample();
            float w = rect.width - 52f;
            var style = new GUIStyle(UiTheme.Label) { wordWrap = true, alignment = TextAnchor.UpperLeft, fontSize = 16 };
            string summary = "原版" + CustomTabs[_customTab] + "  ·  " + card.Id + "\n" + card.Details;
            float details = style.CalcHeight(new GUIContent(summary), w) + 12f;
            float steps = style.CalcHeight(new GUIContent(card.Steps), w) + 16f;
            float height = Mathf.Max(rect.height, 116f + details + steps);
            ScrollWheelFallback(rect, ref _customBodyScroll, height);
            _customBodyScroll = GUI.BeginScrollView(rect, _customBodyScroll, new Rect(0, 0, rect.width - 22f, height));
            UiTheme.LabelFit(new Rect(16, 12, w, 32), card.Title, UiTheme.Title);
            GUI.Label(new Rect(16, 54, w, details), summary, style);
            GUI.Label(new Rect(16, 60 + details, w, 30), "跟着做", UiTheme.Title);
            GUI.Label(new Rect(16, 100 + details, w, steps), card.Steps, style);
            GUI.EndScrollView();
        }
    }
}
