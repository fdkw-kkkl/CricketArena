using System;
using System.IO;
using System.Linq;
using CricketArena;
using Mortal.Core;

internal static partial class SessionTest
{
    private sealed class TempContent : IDisposable
    {
        private readonly DirectoryInfo dir = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "cricket-tests-" + Guid.NewGuid().ToString("N")));
        public TempContent() { Plugin.CustomContentPath = Path.Combine(dir.FullName, "content.json"); }
        public void Dispose() { dir.Delete(true); }
    }

    private static void CustomFlow()
    {
        MoveTests();
        var carrier = new TalentInfo { Id = "101", Name = "原版", MaxLevel = 3, Data = new PlayerTalentData { Id = "101" } };
        ArenaData.TalentById.Add(carrier.Id, carrier);
        ArenaData.Talents.Add(carrier);
        string path = Plugin.CustomContentPath;
        File.WriteAllText(path, """
        {"schema":1,"tutorial_examples_v1":1,
          "books":[{"id":"a","maxLevel":2,"perLevel":{"str":5},"curves":{"dex":[0,3,9]},"atMaxTalents":["@skill:x","@skill:missing"]},{"id":"b","atMaxTalents":["@skill:x"]}],
          "skills":[{"id":"x","borrow":"101","activeAction":"stab","perLevel":{"str":2},"atMaxStats":{"hp":12},"atMaxSpecials":["@喜"]},
                    {"id":"invalid","borrow":"@skill:x","perLevel":{"str":99}},
                    {"id":"solo","name":"独立技","borrow":"","maxLevel":3,"perLevel":{"dex":3},"atMaxStats":{"hp":7},"onLearnSpecials":["@喜"]}],
          "specials":[{"id":"喜","copies":3,"rounds":2,"trigger":"every3","expire":"after2","steps":[{"key":"hit","value":5,"when":"end","chance":37,"cooldown":4}]}],
          "supports":[{"id":"y","trigger":"hp<50","expire":"after1","baseEffects":["C001"],"avatar":"阿猪","steps":[{"when":"round","op":"heal","value":2,"cooldown":3}]}],
          "equips":[{"id":"z","maxLevel":2,"perLevel":{"def":4}}]}
        """);
        ArenaData.LoadCustomContent();
        Check("技能说明显示载体名字", ArenaData.CustomSkillSummaryText("@skill:x", 1).Contains("原版「原版」"));
        Check("五类内容读入，禁止自制技能作载体", ArenaData.CustomTotal() == 8 && ArenaData.UnregisteredSkills == 1);
        var soloInfo = ArenaData.GetTalent("@skill:solo");
        Check("独立技能无需原版载体仍可登记", soloInfo != null && soloInfo.Data == null && ArenaData.UsableTalent(soloInfo));
        Check("词条保留扩展属性", ArenaData.GetCustomSpecial("@喜")?.steps[0].key == "hit");
        Check("词条步骤概率字段被读取", ArenaData.GetCustomSpecial("@喜")?.steps[0].chance == 37);
        Check("词条步骤冷却字段被读取", ArenaData.GetCustomSpecial("@喜")?.steps[0].cooldown == 4);
        Check("武学动态曲线字段被读取", ArenaData.GetCustomBook("@book:a")?.curves["dex"].SequenceEqual(new[] { 0, 3, 9 }) == true);
        Check("技能主动动作字段被读取", ArenaData.GetCustomSkill("@skill:x")?.activeAction == "stab");
        Check("4.29.45：词条每份持续回合与叠加上限被读入", ArenaData.GetCustomSpecial("@喜")?.rounds == 2
            && ArenaData.GetCustomSpecial("@喜")?.copies == 3);
        Check("无效赠技引用在载入时移除", ArenaData.GetCustomBook("@book:a")?.atMaxTalents.SequenceEqual(new[] { "@skill:x" }) == true);
        Check("助战目录、条件、效果", ArenaData.SupportByKey.ContainsKey("@sup:y") && ArenaData.GetCustomSupport("@sup:y").trigger == "hp<50"
            && ArenaData.GetCustomSupport("@sup:y").baseEffects[0] == "C001");
        Check("助战头像读写保留", ArenaData.GetCustomSupport("@sup:y").avatar == "阿猪");
        Check("自制状态名字和说明可被本地化取到",
            ArenaData.CustomEffectText("CombatSkill/Name/@sup:y", out var cName) && cName == "y"
            && ArenaData.CustomEffectText("CombatSkill/Desc/@喜", out var cDesc) && cDesc.Contains("喜"));
        var build = new FighterBuild();
        build.Equips["@equip:z"] = 2;
        Check("装备加成", ArenaData.CustomEquipDelta(build)[8] == 8);
        build.Books["@book:a"] = 1;
        var bookDelta = new int[19];
        ArenaData.AddCustomBookEffect(build, bookDelta);
        Check("武学动态曲线按当前等级取值", bookDelta[4] == 3);
        Check("武学曲线预览与战斗一致", ArenaData.BookPreview(ArenaData.GetBook("@book:a"), 1)[1].Contains("轻功+3"));
        Check("武学未满不赠技能", !ArenaData.ActiveCustomSkills(build).Any());
        build.Books["@book:a"] = 2;
        var delta = new int[19];
        ArenaData.AddCustomSkillEffect(build, delta);
        Check("满级武学赠自制技能，按载体等级加属性", delta[2] == 6 && delta[0] == 12);
        var skill = ArenaData.ActiveCustomSkills(build).Single();
        Check("技能满级送自制词条", skill.Value == 3 && skill.Key.atMaxSpecials.Single() == "@喜");
        var soloBuild = new FighterBuild();
        soloBuild.Talents["@skill:solo"] = 3;
        var soloDelta = new int[19];
        ArenaData.AddCustomSkillEffect(soloBuild, soloDelta);
        Check("独立技能等级和满级属性正常", soloDelta[4] == 9 && soloDelta[0] == 7);
        Check("独立技能可附带自制词条", ArenaData.ActiveCustomSkills(soloBuild).Single().Key.onLearnSpecials.Single() == "@喜");
        build.Supports.Add("@sup:y");
        var effects = ArenaData.BattleEffects(build);
        Check("赠送词条参与后续事件且保留条件", effects.Specials.Single() == "@喜" && effects.SpecialTriggers["@喜"] == "every3");
        Check("助战生效条件仅作用于本场", effects.SupportTriggers["@sup:y"] == "hp<50"
            && build.SupportTriggers.Count == 0 && build.Specials.Count == 0);
        Check("词条 / 助战默认失效条件只作用于本场", effects.SpecialExpires["@喜"] == "after2"
            && effects.SupportExpires["@sup:y"] == "after1" && build.SpecialExpires.Count == 0 && build.SupportExpires.Count == 0);
        build.SupportTriggers["@sup:y"] = "mp<30";
        Check("角色单独设定优先于助战默认条件", ArenaData.BattleEffects(build).SupportTriggers["@sup:y"] == "mp<30");
        build.SpecialExpires["@喜"] = "after9";
        Check("角色单独设定的失效条件优先于词条默认值", ArenaData.BattleEffects(build).SpecialExpires["@喜"] == "after9");
        build.SpecialExpires.Clear();
        build.DisabledSpecials.Add("@喜");
        Check("禁用的赠送词条不生效", ArenaData.BattleEffects(build).Specials.Count == 0);
        build.DisabledSpecials.Clear();
        build.Books["@book:b"] = 10;
        Check("重复赠送不重复触发", ArenaData.BattleEffects(build).Specials.Count == 1);
        build.Talents["@skill:x"] = 1;
        Check("手选与两本武学赠送取最高等级，只生效一次", ArenaData.ActiveCustomSkills(build).Single().Value == 3);
        build.DisabledTalents.Add("@skill:x");
        Check("禁用武学赠送，仍保留手选等级", ArenaData.ActiveCustomSkills(build).Single().Value == 1);
        build.Talents.Clear();
        Check("禁用后不额外加成", !ArenaData.ActiveCustomSkills(build).Any());
        build.DisabledTalents.Clear();
        build.Talents["101"] = 1;
        ArenaRuntime.MaxTalentSlots = 1;
        Check("槽位不足时不计算未入选的赠送技能", !ArenaData.ActiveCustomSkills(build).Any());
        ArenaRuntime.MaxTalentSlots = 32;
        PreviewAndGrantTests();
        uint hash = ArenaData.CustomFingerprint();
        string pack = ArenaData.BuildPackJson("测试");
        Check("打包导出带上头像与动态字段", pack.Contains("\"avatar\"") && pack.Contains("阿猪") && pack.Contains("\"curves\"") && pack.Contains("activeAction"));
        ArenaData.CustomBooks.Reverse();
        Check("目录顺序不同仍能匹配", hash == ArenaData.CustomFingerprint());
        Check("五类整包导入再读回", ArenaData.ImportPackText(pack, out var msg) && hash == ArenaData.CustomFingerprint(), msg);
        Check("写盘留下原配置备份", File.Exists(path + ".before_edit.bak"));
        Check("4.29.45：每份持续回合写入磁盘且读回不丢", File.ReadAllText(path).Contains("\"rounds\": 2")
            && ArenaData.GetCustomSpecial("@喜")?.rounds == 2);
        Plugin.CustomContentPath = Path.Combine(path, "cannot-write.json");
        Check("导入写盘失败不改内存", !ArenaData.ImportPackText("""{"books":[{"id":"new"}]}""", out msg)
            && hash == ArenaData.CustomFingerprint() && ArenaData.GetCustomBook("@book:new") == null);
        Plugin.CustomContentPath = path;
        string original = File.ReadAllText(path);
        File.WriteAllText(path, """{"skills":{}}""");
        ArenaData.LoadCustomContent();
        Check("热重载拒绝类型错误，保留已生效的定义和文件原文",
            ArenaData.CustomFingerprint() == hash && File.ReadAllText(path) == """{"skills":{}}""");
        Check("坏配置不能被旧目录保存或导入包覆盖", !ArenaData.SaveCustomContent(out msg)
            && !ArenaData.ImportPackText(pack, out msg) && File.ReadAllText(path) == """{"skills":{}}""");
        File.WriteAllText(path, original);
        ArenaData.LoadCustomContent();
        ArenaData.CustomBooks[0].name = "草稿";
        File.WriteAllText(path, original + " ");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(10));
        UnityEngine.Time.realtimeSinceStartup += 2;
        Check("外部变更不能热重载覆盖草稿", !ArenaData.ReloadIfChanged() && ArenaData.CustomBooks[0].name == "草稿");
        Check("保存和导入前检查外部变更，仍可导出", !ArenaData.SaveCustomContent(out msg)
            && !ArenaData.ImportPackText(pack, out msg) && File.ReadAllText(path) == original + " "
            && ArenaData.BuildPackJson("另存").Contains("草稿"));
        File.WriteAllText(path, original);
        ArenaData.LoadCustomContent();
        var b = new CustomBookDef { id = ArenaData.NewCustomBookId() };
        ArenaData.CustomBooks.Add(b);
        Check("连续新建不重号", b.id != ArenaData.NewCustomBookId());
        b.id = "a";
        Check("重复编号不覆盖旧文件", !ArenaData.SaveCustomContent(out msg) && File.ReadAllText(path) == original);
        b.id = "a,b";
        Check("拒绝会破坏队伍配置的编号", !ArenaData.SaveCustomContent(out msg));
        ArenaData.LoadCustomContent();
        Check("导入包重复编号不覆盖", !ArenaData.ImportPackText("""{"books":[{"id":"a"},{"id":"a"}]}""", out msg)
            && File.ReadAllText(path) == original);
        var native = new TalentInfo { Id = "3118", MaxLevel = 1, Data = new PlayerTalentData { Id = "3118" } };
        ArenaData.Talents.Add(native);
        ArenaData.TalentById.Add(native.Id, native);
        var sample = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "songfeng.json"));
        Check("随包示例可合并且保留本地作品", ArenaData.ImportPackText(sample, out msg) && ArenaData.CustomTotal() == 13, msg);
        var demo = new FighterBuild();
        demo.Books["@book:sf34_book"] = 3;
        demo.Equips["@equip:sf34_coat"] = 2;
        demo.Supports.Add("@sup:sf34_aid");
        ArenaRuntime.MaxSupports = 0;
        Check("零助战规则只限制战斗，不删除原配置", ArenaData.BattleEffects(demo).Supports.Count == 0 && demo.Supports.Count == 1);
        ArenaRuntime.MaxSupports = 3;
        var fight = ArenaData.BattleEffects(demo);
        var add = ArenaData.CustomEquipDelta(demo);
        ArenaData.AddCustomBookEffect(demo, add);
        ArenaData.AddCustomSkillEffect(demo, add);
        Check("松风示例满级加成与生效条件", add[2] == 6 && add[8] == 4 && add[0] == 12
            && fight.Specials.Single() == "@sf34_huixi" && fight.SupportTriggers["@sup:sf34_aid"] == "hp<50");
        File.WriteAllText(path, """{"schema":1,"tutorial_examples_v1":1,"skills":[{"id":"bare","borrow":"","maxLevel":99}]}""");
        ArenaData.LoadCustomContent();
        var bareDef = ArenaData.GetCustomSkill("@skill:bare");
        Check("独立技能登记上限与计算上限一致（1..30）", ArenaData.GetTalent("@skill:bare").MaxLevel == 30
            && bareDef != null && ArenaData.CustomSkillMaxLevel(bareDef) == 30);
        Check("没有数值效果的技能带说明", ArenaData.CustomSkillSummaryText("@skill:bare", 1).Contains("（没有数值效果）"));
    }
}
