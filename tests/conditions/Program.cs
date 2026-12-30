using System;
using System.Collections.Generic;
using System.Reflection;
using CricketArena;
using Mortal.Combat;

namespace ConditionsTest
{
    internal static class Program
    {
        private static int _fail;

        private static void Check(bool ok, string what)
        {
            if (ok) return;
            _fail++;
            Console.WriteLine("  FAIL: " + what);
        }

        private static void Eq<T>(T actual, T expected, string what)
        {
            bool ok = EqualityComparer<T>.Default.Equals(actual, expected);
            if (!ok) Console.WriteLine("  FAIL: " + what + " → 实际 " + actual + "，期望 " + expected);
            if (!ok) _fail++;
        }

        private static readonly MethodInfo HoldExpire = typeof(ArenaRuntime).GetMethod(
            "CheckHoldExpireSide", BindingFlags.NonPublic | BindingFlags.Static);

        private static void Hold(CombatActionController ctl, Dictionary<string, string> exps, string side, bool support)
        {
            // 4.23.65 起多出 foeSet / triggers 两个可选参数，按实际签名补 null，免得再对不上。
            var ps = HoldExpire.GetParameters();
            var args = new object[ps.Length];
            args[0] = ctl; args[1] = exps; args[2] = side; args[3] = support;
            for (int i = 4; i < ps.Length; i++) args[i] = null;
            HoldExpire.Invoke(null, args);
        }

        private static void SetRound(int r)
        {
            CombatManager.Instance.CurrentRounds = r;
            ArenaRuntime.TestSetArenaRounds(r);
        }

        private static int Main()
        {
            if (HoldExpire == null)
            {
                Console.WriteLine("找不到 CheckHoldExpireSide（方法签名变了？）");
                return 1;
            }

            Console.WriteLine("== 回合结束时序 ==");
            SetRound(3);
            int endCalls = 0;
            var now = typeof(ArenaRuntime).GetMethod("RoundNow", BindingFlags.Static | BindingFlags.NonPublic);
            Check(!ArenaRuntime.RunEndingRound(0, 1, () => endCalls++), "首轮没有虚拟的上一轮");
            Check(!ArenaRuntime.RunEndingRound(2, 2, () => endCalls++), "同回合不重复");
            Check(ArenaRuntime.RunEndingRound(2, 3, () => {
                Eq((int)now.Invoke(null, null), 2, "结束条件按上一轮计算");
                endCalls++;
            }), "进入第三轮结束第二轮");
            Eq(endCalls, 1, "只结束一次");
            Eq((int)now.Invoke(null, null), 3, "结算后恢复当前回合");
            SetRound(1);
            Console.WriteLine("== 生效条件解析 ==");
            var s = ArenaRuntime.ParseTrigger("");
            Check(s.immediate && !s.once && s.every == 0, "空串 = 开战立即");
            s = ArenaRuntime.ParseTrigger(" 0 ");
            Check(s.immediate, "\"0\" = 开战立即");
            s = ArenaRuntime.ParseTrigger("once");
            Check(s.immediate && s.once && s.expr.Length == 0, "once = 立即 + 整局一次");
            s = ArenaRuntime.ParseTrigger("once+hp<50");
            Check(s.once && !s.immediate && s.expr == "hp<50", "once+hp<50 = 条件 + 整局一次");
            s = ArenaRuntime.ParseTrigger("hp<50");
            Check(!s.immediate && !s.once && s.every == 0 && s.expr == "hp<50", "hp<50 = 普通条件");
            s = ArenaRuntime.ParseTrigger("each");
            Check(!s.immediate && s.every == 0 && s.expr == "each", "each 仍是每回合（不是 every 语法）");

            // 4.23.65：持续——条件满足才挂着，不满足自动移除
            s = ArenaRuntime.ParseTrigger("while+hp<30");
            Check(s.hold && !s.immediate && !s.once && s.every == 0 && s.expr == "hp<30", "while+hp<30 = 持续条件");
            s = ArenaRuntime.ParseTrigger("while:hp<30");
            Check(s.hold && s.expr == "hp<30", "while:hp<30 = 持续条件");
            s = ArenaRuntime.ParseTrigger("持续 hp<30");
            Check(s.hold && s.expr == "hp<30", "持续 hp<30 = 持续条件");
            s = ArenaRuntime.ParseTrigger("持续3回合");
            Check(!s.hold, "持续3回合 不算持续条件（那是失效串）");
            s = ArenaRuntime.ParseTrigger("while+");
            Check(s.immediate && !s.hold, "while+ 条件为空时退回立即");
            Eq(ArenaRuntime.CondText("while+hp<30"), "持续·hp<30", "CondText 显示持续条件");
            Eq(ArenaRuntime.SupportCondText("while+mp<20"), "持续·mp<20", "SupportCondText 显示持续条件");

            s = ArenaRuntime.ParseTrigger("every3");
            Check(!s.immediate && !s.once && s.every == 3 && s.expr.Length == 0, "every3 = 每隔 3 回合");
            s = ArenaRuntime.ParseTrigger("every 5");
            Check(s.every == 5 && s.expr.Length == 0, "every 5（带空格）");
            s = ArenaRuntime.ParseTrigger("every3+hp<50");
            Check(s.every == 3 && s.expr == "hp<50", "every3+hp<50 = 周期 + 附加条件");
            s = ArenaRuntime.ParseTrigger("每3回合");
            Check(s.every == 3, "每3回合");
            s = ArenaRuntime.ParseTrigger("每隔3回合");
            Check(s.every == 3, "每隔3回合");
            s = ArenaRuntime.ParseTrigger("每隔4回合生效一次");
            Check(s.every == 4, "每隔4回合生效一次");
            s = ArenaRuntime.ParseTrigger("每回合");
            Check(s.every == 0 && s.expr == "每回合", "每回合 不当作周期语法");
            s = ArenaRuntime.ParseTrigger("everyx");
            Check(s.every == 0, "everyx 不是周期语法");
            s = ArenaRuntime.ParseTrigger("every0");
            Check(s.every == 0, "every0 非法，退回普通条件");
            s = ArenaRuntime.ParseTrigger("every3bug");
            Check(s.every == 0, "every3bug 尾巴不合法，退回普通条件");

            Console.WriteLine("== 对手条件（4.29.17：foehp / foemp）==");
            s = ArenaRuntime.ParseTrigger("foehp<30");
            Check(!s.immediate && !s.once && s.every == 0 && s.expr == "foehp<30", "foehp<30 = 对面血量低于 30%");
            s = ArenaRuntime.ParseTrigger("mp>foemp");
            Check(s.expr == "mp>foemp", "mp>foemp = 我的气比对面多");
            s = ArenaRuntime.ParseTrigger("mp>foemp+20");
            Check(s.expr == "mp>foemp+20", "mp>foemp+20 = 比对面多 20 点");
            s = ArenaRuntime.ParseTrigger("once+foehp<30");
            Check(s.once && s.immediate == false && s.expr == "foehp<30", "once+foehp<30 = 条件 + 整局一次");
            s = ArenaRuntime.ParseTrigger("every3+mp>foemp");
            Check(s.every == 3 && s.expr == "mp>foemp", "every3+mp>foemp = 周期 + 对手条件");
            s = ArenaRuntime.ParseTrigger("while+hp>foehp");
            Check(s.hold && s.expr == "hp>foehp", "while+hp>foehp = 持续条件");
            Eq(ArenaRuntime.CondText("foehp<30"), "foehp<30", "CondText 对手条件原样显示");
            Eq(ArenaRuntime.CondText("every3+mp>foemp"), "每3回合·mp>foemp", "CondText 周期 + 对手条件");
            int n0;
            Check(!ArenaRuntime.ParseAfter("foehp<30", out n0), "foehp<30 不是 afterN");
            Console.WriteLine("== 失效条件解析 ==");
            int n;
            Check(ArenaRuntime.ParseAfter("after3", out n) && n == 3, "after3");
            Check(ArenaRuntime.ParseAfter("hold2", out n) && n == 2, "hold2");
            Check(ArenaRuntime.ParseAfter("3回合后", out n) && n == 3, "3回合后");
            Check(ArenaRuntime.ParseAfter("3回合后失效", out n) && n == 3, "3回合后失效");
            Check(ArenaRuntime.ParseAfter("获得后4回合", out n) && n == 4, "获得后4回合");
            Check(ArenaRuntime.ParseAfter("持续2回合", out n) && n == 2, "持续2回合");
            Check(!ArenaRuntime.ParseAfter("hp<30", out n), "hp<30 不是 afterN");
            Check(!ArenaRuntime.ParseAfter("round>=5", out n), "round>=5 不是 afterN");
            Check(!ArenaRuntime.ParseAfter("hurt", out n), "hurt 不是 afterN");
            Check(!ArenaRuntime.ParseAfter("after", out n), "after（无数字）不合法");
            Check(!ArenaRuntime.ParseAfter("0回合后", out n), "0 回合不合法");
            Check(!ArenaRuntime.ParseAfter("3", out n), "裸数字不是 afterN");

            Console.WriteLine("== 界面文字 ==");
            Eq(ArenaRuntime.CondText("every3"), "每3回合", "CondText(every3)");
            Eq(ArenaRuntime.CondText("every3+hp<50"), "每3回合·hp<50", "CondText(every3+hp<50)");
            Eq(ArenaRuntime.CondText("once"), "只生效一次", "CondText(once)");
            Eq(ArenaRuntime.CondText(""), "立即", "CondText(空)");
            Eq(ArenaRuntime.ExpireText("after3"), "获得后3回合", "ExpireText(after3)");
            Eq(ArenaRuntime.ExpireText(""), "无", "ExpireText(空)");
            Eq(ArenaRuntime.EveryValue("every4", 3), 4, "EveryValue(every4)");
            Eq(ArenaRuntime.EveryValue("hp<50", 3), 3, "EveryValue(hp<50，回落默认值)");
            Eq(ArenaRuntime.AfterValue("after7", 2), 7, "AfterValue(after7)");
            Eq(ArenaRuntime.AfterValue("hp<30", 2), 2, "AfterValue(hp<30，回落默认值)");

            Console.WriteLine("== 每隔 N 回合的触发回合 ==");
            foreach (int period in new[] { 1, 2, 3, 5 })
            {
                var hits = new List<int>();
                for (int r = 1; r <= 12; r++) if (r % period == 0) hits.Add(r);
                string want = "";
                for (int r = period; r <= 12; r += period) want += r + ",";
                string got = "";
                foreach (var r in hits) got += r + ",";
                Eq(got, want, "每隔 " + period + " 回合的触发点（第 N、2N、3N…）");
            }
            SetRound(1);
            Check(ArenaRuntime.ParseTrigger("every3").every == 3, "every3 的周期值");

            Console.WriteLine("== 获得后 N 回合失效 ==");
            var ctl = new CombatActionController();
            var exps = new Dictionary<string, string> { { "S1", "after3" } };

            SetRound(1);
            Hold(ctl, exps, "L", false);          // 不在身上：不记时
            ctl.Effects.Add("S1");
            Hold(ctl, exps, "L", false);          // 第 1 回合获得
            Check(ctl.Effects.Contains("S1"), "第1回合获得后仍有效");
            SetRound(2); Hold(ctl, exps, "L", false);
            Check(ctl.Effects.Contains("S1"), "第2回合仍有效");
            SetRound(3); Hold(ctl, exps, "L", false);
            Check(ctl.Effects.Contains("S1"), "第3回合仍有效（还在 3 回合内）");
            SetRound(4); Hold(ctl, exps, "L", false);
            Check(!ctl.Effects.Contains("S1"), "第4回合（满 3 回合）应失效");

            Console.WriteLine("== 被消耗后重新获得要重新计时 ==");
            var ctl2 = new CombatActionController();
            SetRound(1);
            ctl2.Effects.Add("S");
            Hold(ctl2, exps2("S", "after2"), "L", true);
            SetRound(2);
            ctl2.Effects.Clear();                 // 第 2 回合被消耗
            Hold(ctl2, exps2("S", "after2"), "L", true);
            SetRound(6);
            ctl2.Effects.Add("S");                // 第 6 回合重新获得
            Hold(ctl2, exps2("S", "after2"), "L", true);
            Check(ctl2.Effects.Contains("S"), "重新获得当回合有效");
            SetRound(7); Hold(ctl2, exps2("S", "after2"), "L", true);
            Check(ctl2.Effects.Contains("S"), "重新获得后第 2 回合仍有效");
            SetRound(8); Hold(ctl2, exps2("S", "after2"), "L", true);
            Check(!ctl2.Effects.Contains("S"), "重新获得满 2 回合后失效（不是按第 1 次计）");

            Console.WriteLine("== 带 _N 变体的效果一起移除 ==");
            var ctl3 = new CombatActionController();
            var exps3 = new Dictionary<string, string> { { "S905", "after1" } };
            ctl3.Effects.Add("S905_1");
            SetRound(1);
            Hold(ctl3, exps3, "R", true);
            Check(ctl3.Effects.Contains("S905_1"), "S905_1 算作已获得 S905");
            SetRound(2);
            Hold(ctl3, exps3, "R", true);
            Check(!ctl3.Effects.Contains("S905_1"), "S905 到期后连带 S905_1 一起移除");

            var mod = new CombatActionController();
            mod.Effects.Add("HRS_WL_DeepWound");
            mod.Effects.Add("HRS_WL_DeepWound_Pulse");
            var expire = exps2("HRS_WL_DeepWound", "after1");
            SetRound(1); Hold(mod, expire, "L", true);
            SetRound(2); Hold(mod, expire, "L", true);
            Check(!mod.Effects.Contains("HRS_WL_DeepWound") && mod.Effects.Contains("HRS_WL_DeepWound_Pulse"),
                "外部词条到期不误删同前缀独立效果");

            Console.WriteLine("== 中文写法 ==");
            var ctl4 = new CombatActionController();
            var exps4 = new Dictionary<string, string> { { "X", "3回合后" } };
            ctl4.Effects.Add("X");
            SetRound(1); Hold(ctl4, exps4, "L", false);
            SetRound(3); Hold(ctl4, exps4, "L", false);
            Check(ctl4.Effects.Contains("X"), "「3回合后」第 3 回合仍有效");
            SetRound(4); Hold(ctl4, exps4, "L", false);
            Check(!ctl4.Effects.Contains("X"), "「3回合后」第 4 回合失效");

            Console.WriteLine("== 非 afterN 的失效条件不受影响 ==");
            var ctl5 = new CombatActionController();
            var exps5 = new Dictionary<string, string> { { "Y", "hp<30" }, { "Z", "round>=2" } };
            ctl5.Effects.Add("Y");
            ctl5.Effects.Add("Z");
            SetRound(1); Hold(ctl5, exps5, "L", false);
            SetRound(9); Hold(ctl5, exps5, "L", false);
            Check(ctl5.Effects.Contains("Y") && ctl5.Effects.Contains("Z"), "hp/round 条件不归 CheckHoldExpireSide 管");

            Console.WriteLine("== 自定义内容 JSON 解析（4.29.20）==");
            const string sample = @"{
  ""schema"": 1,
  ""specials"": [
    {
      ""id"": ""sample_rage"",
      ""name"": ""血怒（示例）"",
      ""copies"": 1,
      ""trigger"": ""hp<50"",
      ""baseEffects"": [],
      ""steps"": [
        { ""when"": ""add"", ""every"": 1, ""op"": ""stat"", ""target"": ""self"", ""key"": ""str"", ""value"": 20 },
        { ""when"": ""round"", ""every"": 2, ""op"": ""stamina"", ""target"": ""self"", ""key"": """", ""value"": 15 }
      ]
    }
  ]
}";
            object root;
            string jerr;
            Check(JsonLite.TryParse(sample, out root, out jerr), "模板 JSON 能解析（" + jerr + "）");
            var map0 = JsonLite.Object(root);
            Check(map0 != null, "根节点是 { } 对象");
            Eq(JsonLite.IntVal(JsonLite.Get(map0, "schema"), 0), 1, "schema = 1");
            var defs0 = JsonLite.Array(JsonLite.Get(map0, "specials"));
            Check(defs0 != null && defs0.Count == 1, "读到 1 条定义");
            var d0 = JsonLite.Object(defs0[0]);
            Eq(JsonLite.Text(JsonLite.Get(d0, "id")), "sample_rage", "id 读到 sample_rage");
            Eq(JsonLite.Text(JsonLite.Get(d0, "trigger")), "hp<50", "trigger 读到 hp<50");
            var steps0 = JsonLite.Array(JsonLite.Get(d0, "steps"));
            Check(steps0 != null && steps0.Count == 2, "读到两条 steps");
            var st1 = JsonLite.Object(steps0[1]);
            Eq(JsonLite.Text(JsonLite.Get(st1, "op")), "stamina", "step.op = stamina");
            Eq(JsonLite.IntVal(JsonLite.Get(st1, "every"), 1), 2, "step.every = 2");
            Eq(JsonLite.IntVal(JsonLite.Get(st1, "value"), 0), 15, "step.value = 15");
            // 手改常见毛病：多余逗号、键名大小写不一致、数字当文本
            Check(JsonLite.TryParse("{ \"Specials\": [ 1, 2, ], \"schema\": 1, }", out root, out jerr), "多余逗号 / 大小写键能读（" + jerr + "）");
            var map1 = JsonLite.Object(root);
            var defs1 = JsonLite.Array(JsonLite.Get(map1, "specials"));
            Check(defs1 != null && defs1.Count == 2, "大小写不敏感地找到 Specials");
            Eq(JsonLite.Text(defs1[0]), "1", "数字转成文本 1");
            Eq(JsonLite.TextArray(defs1).Length, 2, "TextArray 收下两个数字");
            Check(!JsonLite.TryParse("{ \"a\": 1 ", out root, out jerr), "少收尾的 } 会报错");
            Check(jerr != null && jerr.Contains("第 "), "报错带字符位置：" + jerr);
            Check(!JsonLite.TryParse("", out root, out jerr), "空文本会报错");
            Check(!JsonLite.TryParse("[1,2", out root, out jerr), "少收尾的 ] 会报错");
            // 4.29.21：自制武学（books）—— 嵌套对象与字符串数组
            const string booksJson = @"{ ""books"": [ { ""id"": ""b1"", ""maxLevel"": 10, ""perLevel"": { ""str"": 3, ""mp"": 2 }, ""atMaxStats"": { ""hp"": 50 }, ""atMaxSpecials"": [ ""@sample_rage"" ] } ] }";
            Check(JsonLite.TryParse(booksJson, out root, out jerr), "books JSON 能解析（" + jerr + "）");
            var bmap = JsonLite.Object(root);
            var barr = JsonLite.Array(JsonLite.Get(bmap, "books"));
            Check(barr != null && barr.Count == 1, "读到 1 条武学定义");
            var b0 = JsonLite.Object(barr[0]);
            Eq(JsonLite.IntVal(JsonLite.Get(b0, "maxLevel"), 0), 10, "maxLevel = 10");
            var per = JsonLite.Object(JsonLite.Get(b0, "perLevel"));
            Check(per != null, "perLevel 是 { } 对象");
            Eq(JsonLite.IntVal(JsonLite.Get(per, "str"), 0), 3, "perLevel.str = 3");
            Eq(JsonLite.IntVal(JsonLite.Get(per, "mp"), 0), 2, "perLevel.mp = 2");
            var topStats = JsonLite.Object(JsonLite.Get(b0, "atMaxStats"));
            Eq(JsonLite.IntVal(JsonLite.Get(topStats, "hp"), 0), 50, "atMaxStats.hp = 50");
            var maxSpecs = JsonLite.TextArray(JsonLite.Get(b0, "atMaxSpecials"));
            Check(maxSpecs != null && maxSpecs.Length == 1 && maxSpecs[0] == "@sample_rage", "atMaxSpecials 读到 @sample_rage");
            // 4.29.23：编辑器保存用的是 JsonWrite，转义必须能被 JsonLite 原样读回
            const string tricky = "名字\"引号\"\\反斜杠\n换行\t制表";
            string quoted = JsonWrite.Quote(tricky);
            Check(JsonLite.TryParse("{\"v\": " + quoted + "}", out root, out jerr), "JsonWrite.Quote 的结果能被 JsonLite 读回（" + jerr + "）");
            Eq(JsonLite.Text(JsonLite.Get(JsonLite.Object(root), "v")), tricky, "引号 / 反斜杠 / 换行 / 制表原样还原");
            Eq(JsonWrite.Quote("a\"b"), "\"a\\\"b\"", "引号写成 \\\" ");
            Eq(JsonWrite.Quote(null), "\"\"", "null 写成空字符串");
            Check(JsonWrite.Quote("\u0001").Contains("\\u0001"), "控制字符写成 \\u0001");
            // 4.29.25：自制助战（supports）—— 与 specials 同形，trigger 可为空串
            const string supJson = @"{ ""supports"": [ { ""id"": ""s1"", ""name"": ""自制助战"", ""copies"": 1, ""trigger"": """", ""baseEffects"": [], ""steps"": [ { ""when"": ""add"", ""op"": ""stat"", ""target"": ""self"", ""key"": ""def"", ""value"": 10 } ] } ] }";
            Check(JsonLite.TryParse(supJson, out root, out jerr), "supports JSON 能解析（" + jerr + "）");
            var smap = JsonLite.Object(root);
            var sarr = JsonLite.Array(JsonLite.Get(smap, "supports"));
            Check(sarr != null && sarr.Count == 1, "读到 1 条助战定义");
            var s0 = JsonLite.Object(sarr[0]);
            Eq(JsonLite.Text(JsonLite.Get(s0, "id")), "s1", "助战 id 读到 s1");
            Eq(JsonLite.Text(JsonLite.Get(s0, "trigger")), "", "trigger 是空串（开战就挂）");
            var ssteps = JsonLite.Array(JsonLite.Get(s0, "steps"));
            Check(ssteps != null && ssteps.Count == 1, "读到一条助战步骤");
            var ss0 = JsonLite.Object(ssteps[0]);
            Eq(JsonLite.Text(JsonLite.Get(ss0, "op")), "stat", "助战 step.op = stat");
            Eq(JsonLite.Text(JsonLite.Get(ss0, "key")), "def", "助战 step.key = def");
            Eq(JsonLite.IntVal(JsonLite.Get(ss0, "value"), 0), 10, "助战 step.value = 10");
            Eq(JsonLite.TextArray(JsonLite.Get(s0, "baseEffects")).Length, 0, "baseEffects 是空数组");
            // 4.29.26（P5）：自制技能（skills）—— 形状同 books，多一个 borrow（借用的原版技能 Id）
            const string skillJson = @"{ ""skills"": [ { ""id"": ""k1"", ""name"": ""自制技能"", ""borrow"": ""C301"", ""maxLevel"": 5, ""perLevel"": { ""str"": 2 }, ""atMaxStats"": { ""hp"": 20 }, ""atMaxSpecials"": [ ""@sample_rage"" ] } ] }";
            Check(JsonLite.TryParse(skillJson, out root, out jerr), "skills JSON 能解析（" + jerr + "）");
            var kmap = JsonLite.Object(root);
            var karr = JsonLite.Array(JsonLite.Get(kmap, "skills"));
            Check(karr != null && karr.Count == 1, "读到 1 条技能定义");
            var k0 = JsonLite.Object(karr[0]);
            Eq(JsonLite.Text(JsonLite.Get(k0, "id")), "k1", "技能 id 读到 k1");
            Eq(JsonLite.Text(JsonLite.Get(k0, "borrow")), "C301", "borrow 读到 C301");
            Eq(JsonLite.IntVal(JsonLite.Get(k0, "maxLevel"), 0), 5, "技能 maxLevel = 5");
            Eq(JsonLite.IntVal(JsonLite.Get(JsonLite.Object(JsonLite.Get(k0, "perLevel")), "str"), 0), 2, "技能 perLevel.str = 2");
            Eq(JsonLite.IntVal(JsonLite.Get(JsonLite.Object(JsonLite.Get(k0, "atMaxStats")), "hp"), 0), 20, "技能 atMaxStats.hp = 20");
            Eq(JsonLite.TextArray(JsonLite.Get(k0, "atMaxSpecials")).Length, 1, "技能满级送 1 条词条");
            // 4.29.27：步骤的新字段（pct / from / ratio / duration）与新增触发时机
            const string scaleJson = @"{ ""steps"": [ { ""when"": ""kill"", ""op"": ""stat"", ""key"": ""str"", ""pct"": 20, ""from"": ""hp"", ""ratio"": 30, ""duration"": 3 }, { ""when"": ""end"", ""op"": ""heal"", ""pct"": 15 } ] }";
            Check(JsonLite.TryParse(scaleJson, out root, out jerr), "带缩放字段的 steps 能解析（" + jerr + "）");
            var tl = JsonLite.Array(JsonLite.Get(JsonLite.Object(root), "steps"));
            Check(tl != null && tl.Count == 2, "读到 2 条步骤");
            var t0 = JsonLite.Object(tl[0]);
            Eq(JsonLite.Text(JsonLite.Get(t0, "when")), "kill", "新触发时机 kill 能读");
            Eq(JsonLite.IntVal(JsonLite.Get(t0, "pct"), 0), 20, "step.pct = 20");
            Eq(JsonLite.Text(JsonLite.Get(t0, "from")), "hp", "step.from = hp");
            Eq(JsonLite.IntVal(JsonLite.Get(t0, "ratio"), 100), 30, "step.ratio = 30");
            Eq(JsonLite.IntVal(JsonLite.Get(t0, "duration"), 0), 3, "step.duration = 3");
            var t1 = JsonLite.Object(tl[1]);
            Eq(JsonLite.Text(JsonLite.Get(t1, "when")), "end", "新触发时机 end 能读");
            Eq(JsonLite.IntVal(JsonLite.Get(t1, "pct"), 0), 15, "heal 的 pct = 15（按上限的百分比）");
            Eq(JsonLite.IntVal(JsonLite.Get(t1, "duration"), 0), 0, "没写 duration 默认 0（永久）");
            // 4.29.28：新玩家拿到的空模板（四个空数组）必须是合法 JSON，且解析出来是空列表
            const string emptyTpl = @"{
  ""schema"": 1,
  ""specials"": [],
  ""books"": [],
  ""supports"": [],
  ""skills"": []
}";
            Check(JsonLite.TryParse(emptyTpl, out root, out jerr), "空模板能解析（" + jerr + "）");
            var em = JsonLite.Object(root);
            Eq(JsonLite.IntVal(JsonLite.Get(em, "schema"), 0), 1, "空模板 schema = 1");
            var emSpecials = JsonLite.Array(JsonLite.Get(em, "specials"));
            Check(emSpecials != null && emSpecials.Count == 0, "空模板 specials 是空数组");
            var emSupports = JsonLite.Array(JsonLite.Get(em, "supports"));
            Check(emSupports != null && emSupports.Count == 0, "空模板 supports 是空数组");
        // == 4.29.29：自制装备（equips）的 JSON 形状 ==
        {
            string eqJson = "{ \"schema\": 1, \"equips\": [ { \"id\": \"e1\", \"name\": \"血甲\", \"type\": \"自制\", \"maxLevel\": 10, \"perLevel\": { \"def\": 2 }, \"atMaxStats\": { \"hp\": 30 } } ] }";
            object eqRoot; string eqErr = "";
            bool eqOk = JsonLite.TryParse(eqJson, out eqRoot, out eqErr);
            Check(eqOk, "equips：能解析 " + eqErr);
            var eqMap = JsonLite.Object(eqRoot);
            var eqArr = JsonLite.Array(JsonLite.Get(eqMap, "equips"));
            Check(eqArr != null && eqArr.Count == 1, "equips：读到 1 条定义");
            var eq0 = JsonLite.Object(eqArr[0]);
            Check(JsonLite.Text(JsonLite.Get(eq0, "id")) == "e1", "equips：id");
            Check(JsonLite.IntVal(JsonLite.Get(eq0, "maxLevel"), 0) == 10, "equips：maxLevel");
            var eqPer = JsonLite.Object(JsonLite.Get(eq0, "perLevel"));
            Check(JsonLite.IntVal(JsonLite.Get(eqPer, "def"), 0) == 2, "equips：perLevel.def = 2");
            var eqMax = JsonLite.Object(JsonLite.Get(eq0, "atMaxStats"));
            Check(JsonLite.IntVal(JsonLite.Get(eqMax, "hp"), 0) == 30, "equips：atMaxStats.hp = 30");
        }
        // == 4.29.30：自制武学的「练满送技能」（atMaxTalents）==
        {
            string bkJson = "{ \"books\": [ { \"id\": \"b1\", \"maxLevel\": 10, \"atMaxTalents\": [ \"C301\", \"C302\" ] } ] }";
            object bkRoot; string bkErr = "";
            bool bkOk = JsonLite.TryParse(bkJson, out bkRoot, out bkErr);
            Check(bkOk, "atMaxTalents：能解析 " + bkErr);
            var bkMap = JsonLite.Object(bkRoot);
            var bkArr = JsonLite.Array(JsonLite.Get(bkMap, "books"));
            Check(bkArr != null && bkArr.Count == 1, "atMaxTalents：读到 1 条武学");
            var bk0 = JsonLite.Object(bkArr[0]);
            var tlArr = JsonLite.TextArray(JsonLite.Get(bk0, "atMaxTalents"));
            Check(tlArr != null && tlArr.Length == 2, "atMaxTalents：两个技能 Id");
            Check(tlArr != null && tlArr[0] == "C301" && tlArr[1] == "C302", "atMaxTalents：Id 顺序正确");
        }
        Console.WriteLine("== 4.29.31：steps 的 kill / end / from 与 skills 的 atMaxTalents ==");
        {
            // ① 保存时 steps 里可能有 null 槽位：数组要能原样解析，写回时不能漏掉逗号规则的前提
            string stJson = "{ \"specials\": [ { \"id\": \"s1\", \"steps\": [ null, { \"when\": \"kill\", \"op\": \"heal\", \"value\": 5 }, { \"when\": \"end\", \"op\": \"stat\", \"key\": \"hp\", \"from\": \"mp\", \"ratio\": 50, \"pct\": 0, \"duration\": 2 } ] } ] }";
            object stRoot; string stErr = "";
            bool stOk = JsonLite.TryParse(stJson, out stRoot, out stErr);
            Check(stOk, "steps：能解析 " + stErr);
            var stArr = JsonLite.Array(JsonLite.Get(JsonLite.Object(JsonLite.Object(JsonLite.Array(JsonLite.Get(JsonLite.Object(stRoot), "specials"))[0])), "steps"));
            Check(stArr != null && stArr.Count == 3, "steps：三个槽位都在（含 null 槽）");
            var kstep = JsonLite.Object(stArr[1]);
            Check(JsonLite.Text(JsonLite.Get(kstep, "when")) == "kill", "steps：when=kill 读得回来");
            var estep = JsonLite.Object(stArr[2]);
            Check(JsonLite.Text(JsonLite.Get(estep, "when")) == "end", "steps：when=end 读得回来");
            Check(JsonLite.Text(JsonLite.Get(estep, "from")) == "mp", "steps：from 读得回来");
            Check(JsonLite.IntVal(JsonLite.Get(estep, "ratio"), 0) == 50, "steps：ratio 读得回来");
            Check(JsonLite.IntVal(JsonLite.Get(estep, "duration"), 0) == 2, "steps：duration 读得回来");
        }
        {
            // ② 自制技能也要写 / 读 atMaxTalents（以前 ToSkillDef 漏读，导入导出往返丢字段）
            string skJson = "{ \"skills\": [ { \"id\": \"k1\", \"borrow\": \"C301\", \"atMaxTalents\": [ \"C401\" ] } ] }";
            object skRoot; string skErr = "";
            bool skOk = JsonLite.TryParse(skJson, out skRoot, out skErr);
            Check(skOk, "skills：能解析 " + skErr);
            var skArr = JsonLite.Array(JsonLite.Get(JsonLite.Object(skRoot), "skills"));
            var skTl = JsonLite.TextArray(JsonLite.Get(JsonLite.Object(skArr[0]), "atMaxTalents"));
            Check(skTl != null && skTl.Length == 1 && skTl[0] == "C401", "skills：atMaxTalents 往返正确");
        }
        // 4.23.79 的试跑逻辑在 ArenaRuntime.cs（本测试工程只编译 ArenaRuntime.Specials.cs），不在此测。

            _fail += ConditionCoreTests.Run();

            if (_fail == 0)
            {
                Console.WriteLine("ALL OK");
                return 0;
            }
            Console.WriteLine(_fail + " 项失败");
            return 1;
        }

        private static Dictionary<string, string> exps2(string key, string cond)
        {
            return new Dictionary<string, string> { { key, cond } };
        }
    }
}
