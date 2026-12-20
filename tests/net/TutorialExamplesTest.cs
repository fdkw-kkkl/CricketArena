using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using System.Text;
using CricketArena;

internal static partial class SessionTest
{
    private static void ResetCustomContentForCoreTests()
    {
        File.WriteAllText(Plugin.CustomContentPath,
            """{"schema":1,"specials":[],"books":[],"supports":[],"skills":[],"equips":[]}""",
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
            Check("全新配置没有任何预装作品", ArenaData.CustomTotal() == 0 && !File.ReadAllText(path).Contains("tutorial_"));
            File.WriteAllText(path, """{"schema":1,"specials":[{"id":"mine","name":"我的词条"}],"books":[],"supports":[],"skills":[],"equips":[]}""");
            string own = File.ReadAllText(path);
            ArenaData.LoadCustomContent();
            Check("旧配置不注入示例也不改写", ArenaData.CustomTotal() == 1 && File.ReadAllText(path) == own);
            var item = ArenaData.CustomSpecials[0];
            item.name = "草稿";
            Check("拒绝清空未保存作品", !ArenaData.ArchiveCustomContent(out _, out _) && File.ReadAllText(path) == own);
            item.name = "我的词条";
            File.AppendAllText(path, " ");
            Check("外部文件被修改时阻止清空", !ArenaData.ArchiveCustomContent(out _, out _) && ArenaData.CustomTotal() == 1);
            ArenaData.LoadCustomContent();
            Check("清空前备份原文并验证", ArenaData.ArchiveCustomContent(out var archive, out var err)
                && File.ReadAllText(archive) == own + " " && ArenaData.CustomTotal() == 0, err);
            Check("归档可导入恢复", ArenaData.ImportPackText(File.ReadAllText(archive), out err)
                && ArenaData.GetCustomSpecial("@mine")?.name == "我的词条", err);
            // 旧版包仍然能主动导入并编辑。
            File.WriteAllText(path, """{"schema":1,"tutorial_examples_v1":1,"specials":[{"id":"tutorial_qixi","name":"教程词条·调息","desc":"示例：每两个回合回复 5% 最大气血与 4% 最大气力。","copies":1,"rounds":0,"trigger":"","expire":"","baseEffects":[],"steps":[{"when":"round","every":2,"op":"heal","target":"self","pct":5},{"when":"round","every":2,"op":"stamina","target":"self","pct":4}]},{"id":"tutorial_duye","name":"教程词条·蚀脉","desc":"示例：对手血量低于 80% 后获得，最多两份；每份独立持续 3 回合，每两回合给对手叠加 4 点血毒与 2 点神经毒。","copies":2,"rounds":3,"trigger":"foehp<80","expire":"","baseEffects":[],"steps":[{"when":"round","every":2,"op":"stat","target":"foe","key":"wpoison","value":4},{"when":"round","every":2,"op":"stat","target":"foe","key":"wnerve","value":2}]}],"books":[{"id":"tutorial_sword","name":"教程武学·松风剑诀","desc":"示例：每级加 2 刀剑、1 体力；2 级学会教程技能，满级加 12 血上限并赠教程词条·调息。","type":"刀剑","maxLevel":3,"perLevel":{"sword":2,"str":1},"atMaxStats":{"hp":12},"atMaxSpecials":["@tutorial_qixi"],"atMaxTalents":[],"atLevelTalents":{"2":["@skill:tutorial_skill"]}}],"supports":[{"id":"tutorial_support","name":"教程助战·青囊随行","desc":"示例：开战获得两份，每份独立持续 4 回合；每回合在气血未满时回复 3% 最大气血。","copies":2,"rounds":4,"trigger":"","expire":"","baseEffects":[],"steps":[{"when":"round","every":1,"op":"heal","target":"self","pct":3,"cond":"hp<100"}]}],"skills":[{"id":"tutorial_skill","name":"教程技能·回风心法","desc":"示例：每级加 1 内功、3 气力上限；开战时防御 +2、学会即附带教程词条·调息；每两回合在气血低于 70% 时回复 4% 最大气血。","type":"内功","maxLevel":3,"borrow":"","perLevel":{"inner":1,"mp":3},"atMaxStats":{"hp":18},"onLearnSpecials":["@tutorial_qixi"],"rules":[{"when":"add","every":1,"op":"stat","target":"self","key":"def","value":2,"cond":"","chance":100,"cooldown":0},{"when":"round","every":2,"op":"heal","target":"self","pct":4,"cond":"hp<70","chance":100,"cooldown":0}]}],"equips":[{"id":"tutorial_armor","name":"教程装备·护心软甲","desc":"示例：防具；每级加 2 防御、8 血量上限，满级额外加 3 抗毒与 3 抗麻。","type":"防具","slot":"防具","maxLevel":3,"perLevel":{"def":2,"hp":8},"atMaxStats":{"pres":3,"pares":3}}]}""");
            ArenaData.LoadCustomContent();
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

namespace CricketArena
{
    public static partial class ArenaData
    {
        // 旧包只嵌入测试程序集，验证旧版多段招式仍可结算。
        internal static int ShowExampleMoves(out int added)
        {
            added = 0;
            int first = -1;
            foreach (var name in new[] { "liuxing", "luoxing", "yunbu", "zhuling" })
            {
                using var stream = typeof(ArenaData).Assembly.GetManifestResourceStream("CricketArena." + name + ".json");
                if (stream == null) continue;
                using var reader = new StreamReader(stream, Encoding.UTF8);
                if (!JsonLite.TryParse(reader.ReadToEnd(), out var root, out _)) continue;
                var entries = JsonLite.Object(root);
                if (name == "zhuling")
                {
                    var specials = JsonLite.Array(JsonLite.Get(entries, "specials"));
                    if (specials != null)
                    foreach (var node in specials)
                    {
                        var special = ToSpecialDef(node, 0, new List<string>());
                        if (special == null || CustomSpecials.Any(x => string.Equals(x.id, special.id, StringComparison.OrdinalIgnoreCase))) continue;
                        CustomSpecials.Add(special);
                        added++;
                    }
                }
                var rows = JsonLite.Array(JsonLite.Get(entries, "skills"));
                if (rows == null) continue;
                foreach (var node in rows)
                {
                    var def = ToSkillDef(node, 0, new List<string>());
                    if (def == null) continue;
                    int index = CustomSkills.FindIndex(d => string.Equals(d.id, def.id, StringComparison.OrdinalIgnoreCase));
                    if (index < 0)
                    {
                        index = CustomSkills.Count;
                        CustomSkills.Add(def);
                        added++;
                    }
                    if (first < 0) first = index;
                }
            }
            return first;
        }

    }
}
