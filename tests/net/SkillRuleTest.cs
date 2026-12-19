using System;
using System.IO;
using CricketArena;

internal static partial class SessionTest
{
    // 4.29.44：技能战斗规则的纯逻辑、JSON 往返与向后兼容。
    private static void SkillRuleTests()
    {
        Check("技能规则：认识全部触发时机", SkillRuleCore.IsRuleWhen("add") && SkillRuleCore.IsRuleWhen("round")
            && SkillRuleCore.IsRuleWhen("hurt") && SkillRuleCore.IsRuleWhen("hit") && SkillRuleCore.IsRuleWhen("kill")
            && SkillRuleCore.IsRuleWhen("end") && SkillRuleCore.IsRuleWhen("cast") && !SkillRuleCore.IsRuleWhen("bogus"));
        Check("技能规则：认识全部操作", SkillRuleCore.IsRuleOp("stat") && SkillRuleCore.IsRuleOp("heal")
            && SkillRuleCore.IsRuleOp("stamina") && SkillRuleCore.IsRuleOp("damage") && SkillRuleCore.IsRuleOp("effect")
            && SkillRuleCore.IsRuleOp("trigger") && SkillRuleCore.IsRuleOp("remove") && !SkillRuleCore.IsRuleOp("explode"));
        Check("技能规则：每 N 回合不把第 0 回合算进去", !SkillRuleCore.EveryReady(0, 1) && SkillRuleCore.EveryReady(1, 1)
            && !SkillRuleCore.EveryReady(3, 2) && SkillRuleCore.EveryReady(4, 2) && SkillRuleCore.EveryReady(1, 0));
        Check("技能规则：概率 0/100 与边界", SkillRuleCore.ChancePass(100, 0) && !SkillRuleCore.ChancePass(0, 0)
            && SkillRuleCore.ChancePass(35, 0) && SkillRuleCore.ChancePass(35, 34) && !SkillRuleCore.ChancePass(35, 35)
            && SkillRuleCore.ClampChance(-3) == 0 && SkillRuleCore.ClampChance(120) == 100);
        Check("技能规则：冷却按完整回合计算", SkillRuleCore.CooldownReady(-1, 1, 3) && SkillRuleCore.CooldownReady(2, 2, 0)
            && !SkillRuleCore.CooldownReady(2, 3, 3) && !SkillRuleCore.CooldownReady(2, 5, 3) && SkillRuleCore.CooldownReady(2, 6, 3)
            && SkillRuleCore.ClampCooldown(-1) == 0 && SkillRuleCore.ClampCooldown(200) == 99);
        Check("技能规则：递归上限与 id 规范化", SkillRuleCore.CanDescend(0) && SkillRuleCore.CanDescend(7) && !SkillRuleCore.CanDescend(8)
            && SkillRuleCore.NormalizeSkillId(" @skill:Alpha ") == "Alpha" && SkillRuleCore.SkillKey("Alpha") == "@skill:Alpha"
            && SkillRuleCore.IsSelfTrigger("@skill:Alpha", "alpha") && !SkillRuleCore.IsSelfTrigger("Alpha", "beta"));
        Check("技能规则：冷却前先确认 trigger 目标可执行", SkillRuleCore.TriggerReady(0, "finisher", true, true, false)
            && !SkillRuleCore.TriggerReady(8, "finisher", true, true, false)
            && !SkillRuleCore.TriggerReady(0, "", true, true, false)
            && !SkillRuleCore.TriggerReady(0, "missing", true, false, false)
            && !SkillRuleCore.TriggerReady(0, "sealed", true, true, true)
            && !SkillRuleCore.TriggerReady(0, "finisher", false, true, false));
        var castRule = new CustomStep { when = "cast", op = "heal", value = 5, chance = 100 };
        var roundRule = new CustomStep { when = "round", every = 2, op = "heal", value = 5, chance = 100 };
        var noChance = new CustomStep { when = "cast", op = "heal", value = 5, chance = 0 };
        var badRule = new CustomStep { when = "bogus", op = "explode", chance = 100 };
        Check("技能规则：只有对应时机且概率非零的规则才可被触发", SkillRuleCore.HasRunnableRule(new[] { castRule }, "cast", 1)
            && !SkillRuleCore.HasRunnableRule(new[] { roundRule }, "cast", 2)
            && !SkillRuleCore.HasRunnableRule(new[] { noChance }, "cast", 1)
            && !SkillRuleCore.HasRunnableRule(new[] { badRule }, "cast", 1)
            && !SkillRuleCore.HasRunnableRule(new CustomStep[0], "cast", 1)
            && !SkillRuleCore.HasRunnableRule(null, "cast", 1)
            && SkillRuleCore.HasRunnableRule(new[] { roundRule }, "round", 2)
            && !SkillRuleCore.HasRunnableRule(new[] { roundRule }, "round", 3));

        using var temp = new TempContent();
        string path = Plugin.CustomContentPath;
        string oldDataDir = Plugin.DataDir;
        Plugin.DataDir = Path.GetDirectoryName(path);
        try
        {
            File.WriteAllText(path, """
            {
              "schema": 1,
              "tutorial_examples_v1": 1,
              "specials": [{ "id": "mark", "name": "印记" }],
              "skills": [
                { "id": "opener", "name": "起势", "borrow": "", "maxLevel": 3, "rules": [
                  { "when": "round", "every": 2, "op": "trigger", "target": "self", "key": "@skill:finisher", "cond": "hp<50", "chance": 150, "cooldown": -4 },
                  { "when": "hurt", "op": "effect", "target": "self", "key": "@mark", "duration": -3 },
                  { "when": "hit", "op": "remove", "target": "foe", "key": "@skill:finisher" },
                  { "when": "bogus", "op": "explode", "key": "x" }
                ] },
                { "id": "finisher", "borrow": "", "rules": [
                  { "when": "cast", "op": "stat", "key": "str", "value": 5, "pct": 20, "ratio": 0 }
                ] },
                { "id": "forward-remove", "rules": [
                  { "when": "kill", "op": "remove", "target": "foe", "key": "@skill:later" }
                ] },
                { "id": "later", "rules": [
                  { "when": "cast", "op": "heal", "value": 12, "pct": 50 }
                ] }
              ]
            }
            """);
            ArenaData.LoadCustomContent();
            string report = File.ReadAllText(Path.Combine(Plugin.DataDir, ArenaData.CustomReportName));
            var opener = ArenaData.GetCustomSkill("@skill:opener");
            var finisher = ArenaData.GetCustomSkill("@skill:finisher");
            var later = ArenaData.GetCustomSkill("@skill:later");
            Check("技能规则：随技能读入而非变成普通词条", opener != null && opener.rules.Length == 4 && ArenaData.CustomSpecials.Count == 1);
            var trig = opener.rules[0];
            Check("技能规则：trigger 保留条件并夹紧概率/冷却/重置无关字段", trig.when == "round" && trig.every == 2 && trig.op == "trigger"
                && trig.target == "self" && trig.key == "@skill:finisher" && trig.cond == "hp<50" && trig.chance == 100 && trig.cooldown == 0
                && trig.value == 0 && trig.pct == 0 && trig.duration == 0 && trig.ratio == 100);
            Check("技能规则：effect 支持自制词条并接受默认概率", opener.rules[1].key == "@mark" && opener.rules[1].duration == 0 && opener.rules[1].chance == 100);
            Check("技能规则：remove 保留目标技能 key", opener.rules[2].key == "@skill:finisher" && opener.rules[2].target == "foe");
            Check("技能规则：未知 when/op 保留原值供用户排错", opener.rules[3].when == "bogus" && opener.rules[3].op == "explode" && opener.rules[3].key == "x");
            Check("技能规则：stat 的零倍率归一为 100", finisher != null && finisher.rules.Length == 1 && finisher.rules[0].ratio == 100 && finisher.rules[0].value == 5 && finisher.rules[0].pct == 20);
            Check("技能规则：heal 默认目标自己、默认概率 100", later != null && later.rules[0].target == "self" && later.rules[0].chance == 100 && later.rules[0].value == 12);
            string cleanReportLine = "要触发的自制技能「finisher」不存在";
            string cleanReportLine2 = "要触发的自制技能「later」不存在";
            Check("技能规则：前向引用不误报（引用排在技能列表后面也能识别）", !report.Contains(cleanReportLine) && !report.Contains(cleanReportLine2)
                && !report.Contains("「finisher」尚未定义") && !report.Contains("「later」尚未定义"));
            Check("技能规则：未知写法给出可定位警告", report.Contains("op「explode」不认识") && report.Contains("when「bogus」不认识"));
            Check("技能规则：技能说明显示规则数量", ArenaData.CustomSkillSummaryText("@skill:opener", 1).Contains("战斗规则 4 条"));
            string pack = ArenaData.BuildPackJson("技能规则测试");
            Check("技能规则：导出内容包包含 rules 与条件/概率/冷却", pack.Contains("\"rules\"") && pack.Contains("\"cond\": \"hp<50\"")
                && pack.Contains("\"chance\": 100") && pack.Contains("\"cooldown\": 0") && pack.Contains("\"op\": \"trigger\""));

            string err;
            bool saved = ArenaData.SaveCustomContent(out err);
            string disk = File.ReadAllText(path);
            Check("技能规则：保存磁盘写回 rules", saved && disk.Contains("\"rules\"") && disk.Contains("\"cond\": \"hp<50\"")
                && disk.Contains("\"chance\": 100") && disk.Contains("\"cooldown\": 0") && disk.Contains("\"op\": \"explode\""), err);
            ArenaData.LoadCustomContent();
            var reread = ArenaData.GetCustomSkill("@skill:opener");
            var rereadFoe = ArenaData.GetCustomSkill("@skill:finisher");
            Check("技能规则：保存再读回字段不丢", reread != null && reread.rules.Length == 4 && reread.rules[0].cond == "hp<50"
                && reread.rules[0].key == "@skill:finisher" && reread.rules[0].every == 2 && reread.rules[1].key == "@mark"
                && reread.rules[2].op == "remove" && reread.rules[3].op == "explode" && rereadFoe.rules[0].value == 5);

            File.WriteAllText(path, """{"schema":1,"tutorial_examples_v1":1,"skills":[{"id":"legacy","borrow":"","maxLevel":2,"perLevel":{"str":1},"rules":null}]}""");
            ArenaData.LoadCustomContent();
            var legacy = ArenaData.GetCustomSkill("@skill:legacy");
            Check("技能规则：旧版无 rules / 显式 null 均兼容", legacy != null && legacy.rules != null && legacy.rules.Length == 0 && legacy.perLevel["str"] == 1);
        }
        finally
        {
            Plugin.DataDir = oldDataDir;
        }
    }
}
