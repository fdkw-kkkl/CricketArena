using System;
using System.Linq;
using System.Collections.Generic;
using CricketArena;
using Mortal.Core;

internal static partial class SessionTest
{
    private static void PreviewAndGrantTests()
    {
        CheckLocalBookData();
        MartialModifyStat Stat(string name, int delta, bool center=false, bool gate=false) =>
            new MartialModifyStat { Value=delta, Center=center, Martial=gate,
                Stat=new MartialStat {StatType=MartialLevelupStatType.角色數值,Key="PlayerStat/"+name} };
        var skill = new MartialModifyStat { Value=1,
            Stat=new MartialStat {StatType=MartialLevelupStatType.天賦,Talent=ArenaData.GetTalent("101").Data} };
        var book = new BookInfo { Id="classic", MaxLevel=3, Book=new Book(), Levels=new List<MartialModifyStat>[] {
            new() { Stat("体力",5), Stat("性情",4,true) }, new() { Stat("体力",-2), skill },
            new() { Stat("刀剑",6,false,true), Stat("体力",4), skill, null } } };
        BookLevelStatConvertData Curve(string label, Func<int,float> eval, bool hidden=false) =>
            new BookLevelStatConvertData { RelationStat=new MartialStat {Key=label,StatType=MartialLevelupStatType.角色數值, Hidden=hidden}, Evaluate=eval };
        var sword=new BookInfo {Id="2009", MaxLevel=5, Book=new Book {RelationStatConvert=new[] {
            Curve("刀剑",lv=>2*lv),Curve("内力",lv=>lv==5?12:lv),Curve("隐藏",lv=>lv,true) }} };
        var summary=ArenaData.BookPreview(sword,0);
        Check("三五斩妖剑无逐级条目，曲线显示刀剑+10和内力+12",summary[1].Contains("刀剑+10") &&
            summary[1].Contains("内力+12") && !summary[1].Contains("隐藏"));
        Check("中间等级按实际曲线取值",ArenaData.BookPreview(sword,4)[1].Contains("内力+4"));
        book.Book.RelationStatConvert=new[] {Curve("轻功",lv=>-2*lv),
            new BookLevelStatConvertData { RelationStat=skill.Stat, Evaluate=lv=>lv } };
        var full=ArenaData.BookPreview(book,0);
        Check("曲线负值、逐级属性和技能合并且不重复",full[1].Contains("轻功-6") && full[1].Contains("体力+7")
            && full[0].Split("原版").Length==2);
        Check("零级显示满级累计属性与授技等级", full[0].Contains("2级 原版") &&
            full[1].Contains("满级预览") && full[1].Contains("体力+7") && full[1].Contains("刀剑+6（有门槛）"));
        Check("向中心靠拢的属性不误报为固定加值", full[1].Contains("性情趋向50") && !full[1].Contains("性情+4"));
        Check("当前级累计与待解锁", ArenaData.BookPreview(book,1)[0].Contains("待 2级") &&
            ArenaData.BookPreview(book,2)[1].Contains("体力+3") && !ArenaData.BookPreview(book,2)[1].Contains("刀剑"));
        var grants = new Dictionary<string,int>();
        ArenaData.AddBookTalentGrants(book,3,grants);
        Check("原版天赋引用累计到实际等级",grants["101"]==2);
        var custom = ArenaData.GetBook("@book:a");
        Check("自制武学预览和当前累计", ArenaData.BookPreview(custom,0)[1].Contains("体力+10")
            && ArenaData.BookPreview(custom,1)[1].Contains("体力+5"));
        var st=new CustomStep { key="str", from="dex", pct=50 };
        st.ChangeOperation("effect");
        Check("操作切换不沿用属性键", st.key=="" && st.from=="" && st.pct==0);
        var owner=new CustomSpecialDef { steps=new[]{st}, baseEffects=new[]{"base"} };
        Check("为触发步骤选词条不改基础效果",ArenaData.PickStepEffect(owner,st,"G001") && st.key=="G001"
            && owner.baseEffects.Single()=="base" && !ArenaData.PickStepEffect(owner,new CustomStep{op="effect"},"G002"));
        st.ChangeOperation("stat");
        Check("挂词条切回数值步骤有效",st.key=="str");
        var eq=ArenaData.GetCustomEquip("@equip:z");
        Check("旧装备缺省防具",eq.slot=="防具");
        var before=ArenaData.CustomFingerprint();
        eq.slot="抛射";
        ArenaData.AppendCustomEquips();
        Check("自制装备槽与联机指纹", ArenaData.EquipByKey["@equip:z"].Type==UpgradeItemType.拋射 && before!=ArenaData.CustomFingerprint());
        Check("七类槽位可区分",ArenaData.EquipSlotNames.Select(ArenaData.EquipSlotIndex).Distinct().Count()==7);
        eq.atMaxTalents=new[]{"@skill:x"};
        eq.atMaxSpecials=new[]{"@喜"};
        var x=ArenaData.GetCustomSkill("@skill:x");
        x.atMaxTalents=new[]{"101","@skill:x"};
        var actor=new FighterBuild();
        actor.Equips["@equip:z"]=1;
        Check("装备未满没有赠送", ArenaData.ActiveTalents(actor).Count==0 && ArenaData.BattleEffects(actor).Specials.Count==0);
        actor.Equips["@equip:z"]=2;
        var active=ArenaData.ActiveTalents(actor);
        Check("装备赠技、技能再授技、自引用正常终止", active.Count==2 && active.All(p=>p.Value.Level==3));
        Check("共享技能载体只交给原版一次",ArenaData.NativeTalentItems(actor,null).Count==1);
        Check("满级装备和技能重叠词条去重",ArenaData.BattleEffects(actor).Specials.Single()=="@喜");
        actor.DisabledTalents.Add("@skill:x");
        Check("禁用源技能切断赠送，装备独立词条仍在",ArenaData.ActiveTalents(actor).Count==0 &&
            ArenaData.BattleEffects(actor).Specials.Single()=="@喜");
        actor.DisabledTalents.Clear();
        ArenaRuntime.MaxTalentSlots=1;
        Check("连锁赠技遵守槽位",ArenaData.ActiveTalents(actor).Single().Key=="@skill:x");
        ArenaRuntime.MaxTalentSlots=32;
    }

    // 可选本机验收。只使用提取到临时目录的等级条目和曲线端点，测试工程不分发游戏数据。
    private static void CheckLocalBookData()
    {
        string path = Environment.GetEnvironmentVariable("CRICKET_BOOK_TEST_DATA");
        if (string.IsNullOrEmpty(path)) return;
        using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(path));
        var root = doc.RootElement;
        var hidden = root.GetProperty("hidden").EnumerateArray().Select(v=>v.GetString()).ToHashSet();
        int count=0, levels=0, curves=0;
        MartialStat Reference(int kind, string name) => new MartialStat {
            StatType = kind==1 ? MartialLevelupStatType.角色數值 : MartialLevelupStatType.天賦,
            Key=name, Hidden=hidden.Contains(name), Talent=kind==3 ? new PlayerTalentData { Id=name } : null };
        foreach (var source in root.GetProperty("books").EnumerateArray())
        {
            string id=source.GetProperty("name").GetString();
            var book=new BookInfo { Id=id, Book=new Book() };
            book.Levels=source.GetProperty("levels").EnumerateArray().Select(level=>level.EnumerateArray().Select(
                m=>new MartialModifyStat { Stat=Reference(m[0].GetInt32(),m[1].GetString()),
                    Value=m[2].GetInt32(), Center=m[3].GetInt32()!=0 }).ToList()).ToArray();
            book.MaxLevel=book.Levels.Length;
            book.Book.RelationStatConvert=source.GetProperty("curves").EnumerateArray().Select(c =>
                new BookLevelStatConvertData { RelationStat=Reference(c[0].GetInt32(),c[1].GetString()),
                    Evaluate=lv=>lv==0?c[2].GetSingle():lv==book.MaxLevel?c[3].GetSingle():throw new Exception("unexpected level") }).ToArray();
            var preview=ArenaData.BookPreview(book,0);
            var learnt=ArenaData.BookPreview(book,book.MaxLevel);
            var statNames=preview[1].Split("  ",2)[1].Split('　');
            if (preview[1].Contains("无法读取") || !learnt[1].EndsWith(preview[1].Split("  ",2)[1])) throw new Exception(id);
            foreach (var stat in source.GetProperty("stats").EnumerateObject())
            {
                int delta=stat.Value.GetInt32();
                if (!statNames.Contains(stat.Name+(delta>0?"+":"")+delta)) throw new Exception(id+" "+stat.Name);
            }
            foreach (var talent in source.GetProperty("talents").EnumerateArray())
                if (!preview[0].Contains(talent.GetString())) throw new Exception(id+" "+talent.GetString());
            count++;
            levels+=book.MaxLevel;
            curves+=book.Book.RelationStatConvert.Length;
        }
        Check($"本机武学数据核对 {count} 本，{levels} 级，{curves} 条关联曲线",count>0 && curves>0);
    }
}
