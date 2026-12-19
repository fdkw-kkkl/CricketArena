using System.Collections.Generic;
using CricketArena;

namespace ConditionsTest
{
    /// <summary>4.29.47：条件核心的独立测试（境界、绝对值、战斗数值、别名与旧语法兼容）。</summary>
    internal static class ConditionCoreTests
    {
        private static int _fail;

        private static void Ok(bool condition, string what)
        {
            if (condition) return;
            _fail++;
            System.Console.WriteLine("  FAIL: " + what);
        }

        private static bool Hit(string expr, ConditionFacts f)
        {
            return Hit(expr, f, f);
        }

        private static bool Hit(string expr, ConditionFacts self, ConditionFacts foe)
        {
            bool met;
            List<string> lines;
            bool known = ConditionCore.TryEvaluateExpr(expr, self, foe, out met, out lines);
            return known && met;
        }

        public static int Run()
        {
            _fail = 0;
            System.Console.WriteLine("== 4.29.47：扩展条件核心 ==");
            var f = ConditionCore.PreviewFacts(40f, 70f, 4, true);
            f.Realm = 1f;

            // 旧写法和数字码不能变。
            Ok(Hit("hp<50", f), "旧 hp<50");
            Ok(!Hit("hp<=30", f), "旧比较不成立");
            Ok(Hit("50", f), "旧数字码 50：血量≤50");
            Ok(!Hit("30", f), "旧数字码 30：血量不≤30");
            Ok(Hit("270", f), "旧数字码 270：气力≤70");
            Ok(!Hit("230", f), "旧数字码 230：气力不≤30");
            Ok(Hit("-4", f), "旧数字码 -4：回合≥4");
            Ok(Hit("hurt", f), "旧 hurt");
            Ok(!Hit("safe", f), "旧 safe");
            Ok(Hit("hp<50|mp<10", f), "旧或组");
            Ok(Hit("hp<50&mp>60", f), "旧且组");
            Ok(!Hit("hp<50&mp<60", f), "旧且组一条不成立");

            // 境界：至少解释，并兼容常见口写形式。
            foreach (string expr in new[] { "realm>=1", "realm>0", "境界一", "境界1", "一境", "realm1", "境界一及以上", "境界至少一" })
                Ok(Hit(expr, f), "境界一可识别：" + expr);
            Ok(!Hit("realm>=2", f), "realm>=2 在境界0时成立？不应");
            Ok(!Hit("境界二", f), "境界二在境界0时不成立");
            Ok(Hit("境界二", new ConditionFacts { Realm = 2f }), "境界二在境界2成立");
            Ok(Hit("境界三", new ConditionFacts { Realm = 3f }), "境界三在境界3成立");
            Ok(Hit("境界三及以上", new ConditionFacts { Realm = 3f }), "境界三及以上在境界3成立");
            Ok(Hit("回 合 >= 3", new ConditionFacts { Round = 3 }), "空白不影响");
            Ok(Hit("realm<2", new ConditionFacts { Realm = 1f }), "境界也能向下比较");

            // 绝对血量、气力、上限。
            var g = new ConditionFacts { HpValue = 350, MaxHp = 1400, HpPct = 25f, MpValue = 80, MaxMp = 120, MpPct = 66.666f };
            Ok(Hit("hpv<400", g), "当前血量 hpv");
            Ok(Hit("当前血量<=350", g), "当前血量 中文别名与闭区间");
            Ok(Hit("maxhp>=1400", g), "最大血量 maxhp");
            Ok(Hit("血量上限=1400", g), "血量上限中文与相等");
            Ok(Hit("mpv<100", g), "当前气力 mpv");
            Ok(Hit("最大气力>=120", g), "最大气力中文");

            // 毒、麻、攻防与基础伤害。
            var h = new ConditionFacts { Poison = 15, Paralyzed = 3, Attack = 194, Defence = 51, WeaponDamage = 17, UltimateDamage = 424, Round = 6 };
            Ok(Hit("poison>=15", h), "poison 中毒值");
            Ok(Hit("中毒>=10", h), "中毒中文");
            Ok(Hit("poisoned", h), "poisoned 简写");
            Ok(!Hit("poisoned", f), "poisoned 零毒不成立");
            Ok(Hit("麻痹>=3", h), "麻痹 中文");
            Ok(Hit("paralyzed", h), "paralyzed 简写");
            Ok(Hit("atk>150", h), "攻击 atk");
            Ok(Hit("攻击力>=194", h), "攻击力中文");
            Ok(Hit("def<=60", h), "防御 def");
            Ok(Hit("防御力>50", h), "防御力中文");
            Ok(Hit("wdmg>=17", h), "暗器伤害 wdmg");
            Ok(Hit("暗器基础伤害=17", h), "暗器基础伤害中文");
            Ok(Hit("udmg>400", h), "绝招伤害 udmg");
            Ok(Hit("绝招基础伤害>=424", h), "绝招基础伤害中文");
            Ok(Hit("满血", new ConditionFacts { HpPct = 100f }), "满血简写");
            Ok(!Hit("满血", f), "非满血不成立");

            // 预览没有真实对手，所以 foe 指标用同一份样本；只验证写法被认得。
            var p = new ConditionFacts { HpPct = 55, MpPct = 40, Attack = 100 };
            Ok(Hit("atk>foemp-70", p), "右侧带负偏移");
            Ok(Hit("攻击>foemp-80", p), "中文指标右侧带偏移");
            Ok(Hit("mp<foehp+10", p), "mp<foehp+10");
            Ok(Hit("foehp>=50", p), "旧 foehp 可识别");
            Ok(Hit("foemp>30", p), "旧 foemp 可识别");
            Ok(Hit("foe>=40", p), "旧裸 foe 仍取血量");
            Ok(Hit("对方攻击>=100", p), "对方+中文指标");
            Ok(Hit("对手最大气力<200", p), "对手+中文指标");

            // 真实战斗传入自己 / 对手两份快照：foe 只能读对手，不能误读自己。
            var ally = new ConditionFacts { HpPct = 80, HpValue = 800, MaxHp = 1000, MpPct = 70, MpValue = 70, MaxMp = 100, Attack = 300, Defence = 80, WeaponDamage = 40, UltimateDamage = 500, Poison = 1, Paralyzed = 1, Realm = 3 };
            var enemy = new ConditionFacts { HpPct = 20, HpValue = 200, MaxHp = 1000, MpPct = 30, MpValue = 30, MaxMp = 100, Attack = 50, Defence = 10, WeaponDamage = 2, UltimateDamage = 4, Poison = 5, Paralyzed = 2, Realm = 1 };
            Ok(Hit("foehp<30", ally, enemy), "敌人血量低：foehp 读对手");
            Ok(!Hit("foehp<30", enemy, ally), "自己血量低不等于 foehp");
            Ok(Hit("foev<300", ally, enemy), "文档简写 foev 读取对手当前血量绝对值");
            Ok(Hit("foev>100&foev<300", ally, enemy), "foev 可作左右值并参与且组");
            Ok(Hit("v<900", ally, enemy), "hpv 的 v 简写读取自身当前血量绝对值");
            Ok(Hit("foehp<foemp", ally, enemy), "右侧 foe 指标读对手");
            Ok(Hit("mp>foemp", ally, enemy), "左右分别读自己与对手");
            Ok(Hit("atk>foeatk", ally, enemy), "foeatk 读对手攻击");
            Ok(!Hit("atk>foeatk", enemy, ally), "反过来不成立");
            Ok(Hit("foeatk>=50&def>foedef", ally, enemy), "对手多项指标");
            Ok(Hit("对手最大气力=100", ally, enemy), "对手上限绝对值");
            Ok(Hit("foepoison>=3", ally, enemy), "对手毒");
            Ok(Hit("自己中毒=1", ally, enemy) == false, "不存在的“自己”前缀不应被误认");
            Ok(Hit("敌人麻痹>=2&foeudmg<10", ally, enemy), "对手中文前缀与 foe 英文可混用");
            Ok(Hit("hpv>400&foe hpv<300", ally, enemy), "空格不影响双快照");
            Ok(!Hit("foehp<30&hpv>400", ally, new ConditionFacts { Missing = true }), "对手快照缺失时 foe 条件不成立");
            Ok(Hit("hpv>400", ally, new ConditionFacts { Missing = true }), "对手快照缺失不影响纯自身条件");
            Ok(Hit("safe", new ConditionFacts { Hurt = false }, enemy), "safe 可直接由核心求值");
            Ok(!Hit("safe", new ConditionFacts { Hurt = true }, enemy), "受伤时 safe 不成立");
            Ok(Hit("nohurt", new ConditionFacts { Hurt = false }, enemy), "nohurt 快捷写法由核心求值");
            Ok(!Hit("nohurt", new ConditionFacts { Hurt = true }, enemy), "受伤时 nohurt 不成立");

            // 中文/英文别名解析与标签。
            string core; bool foe;
            Ok(ConditionCore.TryResolveMetric("foeudmg", out core, out foe) && core == "udmg" && foe, "foe+指标");
            Ok(ConditionCore.TryResolveMetric("对方中毒", out core, out foe) && core == "poison" && foe, "对方中毒");
            Ok(ConditionCore.TryResolveMetric("foev", out core, out foe) && core == "hpv" && foe, "foev 走 hpv 的 v 简写");
            Ok(!ConditionCore.TryResolveMetric("mana", out core, out foe), "未知指标拒绝");

            // 预览说明确实包含指标名与判定，不只是 boolean。
            bool met; List<string> lines;
            Ok(ConditionCore.TryEvaluateExpr("境界二&中毒>=3", new ConditionFacts { Realm = 2, Poison = 5 }, out met, out lines) && met, "且组新指标成立");
            Ok(lines.Exists(x => x.Contains("境界")) && lines.Exists(x => x.Contains("中毒值")), "试跑输出写出指标名");
            Ok(!ConditionCore.TryEvaluateExpr("hp<50&mana<10", f, out met, out lines), "组合中有未知指标则整体不认识");
            Ok(lines.Exists(x => x.Contains("mana")), "未知项被列出来");
            bool foeAware;
            Ok(ConditionCore.TryEvaluateExpr("foeatk>=150", ally, enemy, out foeAware, out lines) && !foeAware, "对手攻击 50 不满足 >=150");
            enemy.Attack = 160;
            Ok(ConditionCore.TryEvaluateExpr("foeatk>=150", ally, enemy, out foeAware, out lines) && foeAware, "对手攻击 160 满足 >=150");
            var bad = ConditionCore.UnknownClauses("realm>=1&poison>0|atk<100|mana<3");
            Ok(bad.Count == 1 && bad[0] == "mana<3", "体检只报告未知子句");
            Ok(ConditionCore.UnknownClauses("境界二&敌人麻痹>0").Count == 0, "合法新条件不被体检误报");
            Ok(ConditionCore.UnknownClauses("foev<300&hpv>100").Count == 0, "foev 不再被体检误报为未知");

            // 4.29.49：自制编辑器的 18 个快捷追加条件必须全部能被条件核心识别并成立。
            string[] quick = {
                "realm>=1", "realm>=2", "realm>=3", "poison>0", "para>0", "hpv<500", "hp<50",
                "mpv<50", "mp<30", "round>=3", "atk>=150", "def>=80", "wdmg>=30", "udmg>=50",
                "hurt", "safe", "foehp<50", "foerealm>=2"
            };
            var quickFacts = new ConditionFacts
            {
                Realm = 3f, Poison = 1, Paralyzed = 1, HpValue = 499, MaxHp = 1000, HpPct = 49.9f,
                MpValue = 49, MaxMp = 100, MpPct = 29.9f, Round = 3, Attack = 150, Defence = 80,
                WeaponDamage = 30, UltimateDamage = 50, Hurt = true
            };
            foreach (string expr in quick)
                Ok(ConditionCore.UnknownClauses(expr).Count == 0, "4.29.49 快捷条件可识别：" + expr);
            foreach (string expr in quick)
            {
                if (expr == "safe") continue;
                Ok(Hit(expr, quickFacts), "4.29.49 快捷条件在边界值成立：" + expr);
            }
            Ok(Hit("safe", new ConditionFacts { Hurt = false }), "4.29.49 safe 在未受伤时成立");

            // 4.29.48：对对方效果的事件视角必须按实际持有者换算。
            Ok(ConditionCore.RelativeHolderEvent(true, "hurt") == "hurt", "同侧 hurt 不变");
            Ok(ConditionCore.RelativeHolderEvent(true, "hit") == "hit", "同侧 hit 不变");
            Ok(ConditionCore.RelativeHolderEvent(true, "kill") == "kill", "同侧 kill 指对面倒下");
            Ok(ConditionCore.RelativeHolderEvent(false, "hurt") == "hit", "对对方：配置者挨打即持有者命中");
            Ok(ConditionCore.RelativeHolderEvent(false, "hit") == "hurt", "对对方：配置者命中即持有者挨打");
            Ok(ConditionCore.RelativeHolderEvent(false, "kill") == "kill", "对对方：配置者对面（持有者）倒下仍触发 kill");
            Ok(ConditionCore.RelativeHolderEvent(false, "round") == "round", "对对方 round 不换向");
            Ok(ConditionCore.RelativeHolderEvent(false, "end") == "end", "对对方 end 不换向");

            if (_fail == 0) System.Console.WriteLine("ALL OK");
            return _fail;
        }
    }
}
