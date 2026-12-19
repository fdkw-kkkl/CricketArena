using System;
using System.IO;
using System.Linq;
using System.Text;
using CricketArena;

internal static partial class SessionTest
{
    // 原有联机测试用“无内容”基线来数条数；显式标记让模板不追加，专门的
    // TutorialExamplesFlow 再覆盖模板初始化、旧配置迁移和删除后不复活。
    private static void ResetCustomContentForCoreTests()
    {
        File.WriteAllText(Plugin.CustomContentPath,
            """{"schema":1,"tutorial_examples_v1":1,"specials":[],"books":[],"supports":[],"skills":[],"equips":[]}""",
            new UTF8Encoding(false));
        ArenaData.LoadCustomContent();
        Check("核心联机测试使用无教程示例的稳定基线", ArenaData.CustomTotal() == 0, ArenaData.CustomTotal().ToString());
    }

    private static void TutorialExamplesFlow()
    {
        string oldDataDir = Plugin.DataDir;
        using var temp = new TempContent();
        string path = Plugin.CustomContentPath;
        Plugin.DataDir = Path.GetDirectoryName(path);
        try
        {
            ArenaData.LoadCustomContent();
            Check("全新配置自动带入六条教程参考对象", ArenaData.CustomTotal() == 6,
                $"{ArenaData.CustomSpecials.Count}/{ArenaData.CustomBooks.Count}/{ArenaData.CustomSupports.Count}/{ArenaData.CustomSkills.Count}/{ArenaData.CustomEquips.Count}");
            Check("五类教程内容全部可读", ArenaData.GetCustomSpecial("@tutorial_qixi") != null
                && ArenaData.GetCustomSpecial("@tutorial_duye") != null
                && ArenaData.GetCustomBook("@book:tutorial_sword") != null
                && ArenaData.GetCustomSupport("@sup:tutorial_support") != null
                && ArenaData.GetCustomSkill("@skill:tutorial_skill") != null
                && ArenaData.GetCustomEquip("@equip:tutorial_armor") != null);

            var qi = ArenaData.GetCustomSpecial("@tutorial_qixi");
            var du = ArenaData.GetCustomSpecial("@tutorial_duye");
            Check("教程词条保留可运行的回合步骤与叠层/计时", qi != null && qi.steps.Length == 2
                && qi.steps.All(v => v.when == "round" && v.every == 2 && v.target == "self")
                && du != null && du.copies == 2 && du.rounds == 3 && du.trigger == "foehp<80"
                && du.steps.Length == 2 && du.steps[0].op == "stat" && du.steps[0].key == "wpoison" && du.steps[0].target == "foe");
            var sword = ArenaData.GetCustomBook("@book:tutorial_sword");
            var skill = ArenaData.GetCustomSkill("@skill:tutorial_skill");
            var sup = ArenaData.GetCustomSupport("@sup:tutorial_support");
            var armor = ArenaData.GetCustomEquip("@equip:tutorial_armor");
            Check("教程武学逐级加值、2级赠技能、满级赠词条", sword != null && sword.maxLevel == 3
                && sword.perLevel["sword"] == 2 && sword.perLevel["str"] == 1
                && sword.atMaxStats["hp"] == 12 && sword.atMaxSpecials.SequenceEqual(new[] { "@tutorial_qixi" })
                && sword.atLevelTalents[2].SequenceEqual(new[] { "@skill:tutorial_skill" }));
            Check("教程技能为独立技能且带两条实际规则", skill != null && skill.borrow == "" && skill.maxLevel == 3
                && skill.perLevel["inner"] == 1 && skill.perLevel["mp"] == 3
                && skill.rules.Length == 2 && skill.rules[0].when == "add" && skill.rules[0].key == "def"
                && skill.rules[1].when == "round" && skill.rules[1].op == "heal" && skill.rules[1].pct == 4);
            Check("教程助战带两份/四回合及实际回复步骤", sup != null && sup.copies == 2 && sup.rounds == 4
                && sup.steps.Length == 1 && sup.steps[0].op == "heal" && sup.steps[0].pct == 3 && sup.steps[0].cond == "hp<100");
            Check("教程装备可读且满级成长正确", armor != null && armor.slot == "防具" && armor.maxLevel == 3
                && armor.perLevel["def"] == 2 && armor.perLevel["hp"] == 8
                && armor.atMaxStats["pres"] == 3 && armor.atMaxStats["pares"] == 3);

            var build = new FighterBuild();
            build.Books["@book:tutorial_sword"] = 1;
            Check("教程武学1级尚未赠技能", !ArenaData.ActiveCustomSkills(build).Any());
            build.Books["@book:tutorial_sword"] = 2;
            Check("教程武学2级确实赠送教程技能", ArenaData.ActiveCustomSkills(build).Any(v => v.Key == skill));
            build.Equips["@equip:tutorial_armor"] = 3;
            var equipDelta = ArenaData.CustomEquipDelta(build);
            Check("教程装备3级实际进入数值计算", equipDelta[8] == 6 && equipDelta[0] == 24
                && equipDelta[16] == 3 && equipDelta[17] == 3,
                string.Join(",", equipDelta.Select(v => v.ToString()).ToArray()));

            uint hash = ArenaData.CustomFingerprint();
            ArenaData.LoadCustomContent();
            Check("教程示例重载后不重复且指纹稳定", ArenaData.CustomTotal() == 6 && hash == ArenaData.CustomFingerprint());

            // 模拟 4.29.50 旧配置升级：不覆盖已有作品，只追加一次示例并保留备份。
            File.WriteAllText(path, """{"schema":1,"specials":[{"id":"mine","name":"我的词条"}],"books":[],"supports":[],"skills":[],"equips":[]}""",
                new UTF8Encoding(false));
            ArenaData.LoadCustomContent();
            Check("旧配置升级保留原作品并追加六条示例", ArenaData.GetCustomSpecial("@mine") != null && ArenaData.CustomTotal() == 7,
                ArenaData.CustomTotal().ToString());
            Check("旧配置迁移留下备份与标记", File.Exists(path + ".before_tutorial.bak")
                && File.ReadAllText(path + ".before_tutorial.bak").Contains("\"mine\"")
                && File.ReadAllText(path).Contains("\"tutorial_examples_v1\""));
            ArenaData.CustomSpecials.Single(v => v.id == "tutorial_qixi").name = "我改过的教程";
            var removed = ArenaData.CustomSpecials.Single(v => v.id == "tutorial_duye");
            ArenaData.CustomSpecials.Remove(removed);
            string serr;
            Check("改/删教程示例可以正常保存", ArenaData.SaveCustomContent(out serr), serr);
            ArenaData.LoadCustomContent();
            Check("玩家改删教程示例后不会再次自动塞回", ArenaData.CustomSpecials.Any(v => v.id == "tutorial_qixi")
                && ArenaData.CustomSpecials.All(v => v.id != "tutorial_duye")
                && ArenaData.CustomSpecials.Single(v => v.id == "tutorial_qixi").name == "我改过的教程");
        }
        finally
        {
            Plugin.DataDir = oldDataDir;
        }
    }
}
