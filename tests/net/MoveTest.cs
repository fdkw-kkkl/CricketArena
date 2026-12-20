using System;
using System.Collections.Generic;
using System.IO;
using CricketArena;
using Mortal.Combat;

namespace CricketArena
{
    // 调度、选招、冷却和规则使用正式代码，只模拟游戏控制器及数值写入。
    public static partial class ArenaRuntime
    {
        internal static bool TestRoll(CombatActionController owner, string id)
            => SkillRuleChancePass(50, owner, "skill", id, 0, 1);
        internal static bool ManualMode = true;
        private static bool _battlePrepared = true;
        private static FighterBuild _effectsL = null, _effectsR = null;
        internal static int _arenaRounds = 1;
        internal static readonly HashSet<string> _customAdded = new();
        internal static readonly List<string> Applied = new();
        private static int RoundNow() => CombatManager.Instance.CurrentRounds;
        private static bool ActionPanelVisible() => true;
        private static bool IsLeftCtl(CombatActionController ctl) => ctl == CombatManager.Instance.PlayerAction;
        private static string SideOf(CombatActionController ctl) => IsLeftCtl(ctl) ? "L" : "R";
        private static CombatActionController FoeOf(CombatActionController ctl)
            => IsLeftCtl(ctl) ? CombatManager.Instance.EnemyAction : CombatManager.Instance.PlayerAction;
        private static bool ConditionMet(CombatActionController ctl, string cond, bool hurt, CombatActionController owner)
            => cond == "realm>=2" ? ctl.Stat.Data.CurrentStamina >= 20 : cond != "false";
        private static void SuppressCustomSource(CombatActionController ctl, string key, bool support, int duration) {}
        private static void RemoveEffectGrant(string source, bool left, string key) {}
        private static void RemoveEffectCopies(CombatActionController ctl, string key) {}
        private static bool ApplyCustomRuleEffect(CombatActionController ctl, string id, string key, int duration, string src) => true;
        private static bool DeltaCustomCurrent(CombatActionController ctl, int delta, bool health)
        {
            if (health) throw new InvalidOperationException("意外直接扣血");
            ctl.Stat.Data.CurrentStamina += delta;
            return true;
        }
        private static bool ApplyCustomStep(CombatActionController ctl, CombatActionController tgt, string id, CustomStep step, string tag)
        {
            if (step.value == 0) return false;
            if (step.when.StartsWith("move", StringComparison.Ordinal))
            {
                var data = tgt.Stat.Data;
                if (step.op == "stamina") data.CurrentStamina = Math.Min(data.MaxStamina, data.CurrentStamina + step.value);
                if (step.op == "heal") data.CurrentHealth = Math.Min(data.MaxHealth, data.CurrentHealth + step.value);
                if (step.op == "damage") data.CurrentHealth = Math.Max(1, data.CurrentHealth - step.value);
            }
            Applied.Add(id + SideOf(tgt));
            return true;
        }
        internal static void StepTest(CustomSpecialDef d, string tag)
        {
            _customAdded.Add(tag);
            ApplyCustomSteps(CombatManager.Instance.PlayerAction, d, "hit", tag);
        }
        internal static void ClearLayer(string tag) => ClearStepCooldowns(tag);
    }
}

internal static partial class SessionTest
{
    private static void RunRoutine(System.Collections.IEnumerator it)
    {
        while (it.MoveNext()) if (it.Current is System.Collections.IEnumerator nested) RunRoutine(nested);
    }

    private static void MoveTests()
    {
        Check("公式四则运算、括号、负值、小数和敌方属性", MoveFormula.Evaluate("-(lv - 3)* 2.5 + str / 2 - foedef",
            k => k == "lv" ? 2 : k == "str" ? 20 : 3, out var amount) && amount == 10);
        Check("公式非法输入和除零拒绝，负数归零，过高封顶", !MoveFormula.Valid("str+foo") && !MoveFormula.Valid("10/0")
            && !MoveFormula.Valid("1 + (2") && !MoveFormula.Valid("str.ToString()") && !MoveFormula.Valid(new string('-', 80) + "1")
            && MoveFormula.Evaluate("-1", null, out var low) && low == 0
            && MoveFormula.Evaluate("99999*5", null, out var high) && high == 99999);
        Check("变量除数在实战取值时验证", MoveFormula.Valid("100/(str-foedef)")
            && !MoveFormula.Evaluate("100/(str-foedef)", k => 1, out _));
        Check("拒绝未知招式", !ArenaRuntime.ValidOutcome("missing", null));
        Check("拒绝未绑定的伤害和越界值", !ArenaRuntime.ValidOutcome("", new[] { new MoveStrike(12) }) && !ArenaRuntime.ValidOutcome("missing", new[] { new MoveStrike(-3) }));
        bool Bad(int n, int damage, byte flags)
        {
            var w = new NetWriter();
            w.U8((byte)n); w.I32(damage); w.U8(flags);
            return !NetSession.ReadStrikes(new NetReader(w.ToArray()), out _);
        }
        Check("多段包拒绝过长、截断、无效标记、未命中暴击和越界伤害", Bad(9, 0, 0) && Bad(2, 10, 0)
            && Bad(1, 10, 4) && Bad(1, -2, 1) && Bad(1, 100000, 0) && Bad(1, -1, 0));
        var prev = CombatManager.Instance;
        var oldL = ArenaRuntime.LeftBuild;
        var oldR = ArenaRuntime.RightBuild;
        var oldRules = ArenaRuntime.Rules;
        ArenaRuntime.Rules = ArenaRuleFlags.None;
        var m = CombatManager.Instance = new CombatManager();
        ArenaRuntime.LeftBuild = new FighterBuild();
        ArenaRuntime.RightBuild = new FighterBuild();
        File.WriteAllText(Plugin.CustomContentPath, """
        {"schema":1,"tutorial_examples_v1":1,
         "skills":[{"id":"b","activeAction":"stab","rules":[{"when":"cast","op":"damage","target":"foe","value":5,"cooldown":1}]},
                   {"id":"a","activeAction":"stab","rules":[{"when":"cast","op":"heal","value":3}]}],
         "books":[{"id":"curve","maxLevel":3,"curves":{"str":[7,4,15],"bad":[0,9],"hp":[0,null]},"perLevel":{"str":2},"atMaxStats":{"str":1}}],
         "specials":[{"id":"p","steps":[{"when":"hit","op":"heal","cooldown":1,"value":1}]}],
         "supports":[{"id":"q","steps":[{"when":"hit","op":"heal","cooldown":1000,"value":1}]}]}
        """);
        ArenaData.LoadCustomContent();
        var b = ArenaRuntime.LeftBuild;
        var move = ArenaData.GetCustomSkill("@skill:b");
        b.Talents["@skill:b"] = b.Talents["@skill:a"] = 1;
        var action = CombatActionType.捅人;
        var hit = new CombatActionResult { Action = action };
        var calls = ArenaRuntime.Applied;
        ArenaRuntime.ResetSkillRulesRuntime();
        Check("手操普通动作不附带招式", ArenaRuntime.SelectMove(m.PlayerAction, true, action, 1, true, "") == "");
        Check("相同动作的自动招式按编号只选一条", ArenaRuntime.SelectMove(m.PlayerAction, true, action, 1, false, "") == "a");
        Check("拒绝错招和未学招式", ArenaRuntime.SelectMove(m.PlayerAction, true, CombatActionType.暗器, 1, true, "b") == ""
            && ArenaRuntime.SelectMove(m.EnemyAction, false, action, 1, true, "b") == "");
        m.PlayerAction.ForcedMode = true;
        Check("强制行动禁止主动招式", !ArenaRuntime.MoveReady(m.PlayerAction, move, 1));
        m.PlayerAction.ForcedMode = false;
        ArenaRuntime.ChooseLocalMove(m, move);
        ArenaRuntime.ResolveActiveMoves(m, hit, null);
        ArenaRuntime.ResolveActiveMoves(m, hit, null);
        Check("首次可用且只触发所选招式一次", m.Submitted == action && calls.Count == 1 && calls[0] == "bR");
        Check("战报记录所选招式", ArenaRuntime.ReportedActionName("L",action) == "捅人·b");
        Check("主动招式完整回合冷却", !ArenaRuntime.MoveReady(m.PlayerAction, move, 2) && ArenaRuntime.MoveReady(m.PlayerAction, move, 3));
        ArenaRuntime.ResetSkillRulesRuntime();
        Check("新局重置技能冷却", ArenaRuntime.MoveReady(m.PlayerAction, move, 1));
        calls.Clear();
        var sp = ArenaData.GetCustomSpecial("@p");
        var sup = ArenaData.GetCustomSupport("@sup:q");
        void Fire(string tag) => ArenaRuntime.StepTest(sp,tag);
        Fire("L|@p|0"); Fire("L|@p|0"); Fire("L|@p|1");
        ArenaRuntime.StepTest(sup,"SL|@sup:q|0"); ArenaRuntime.StepTest(sup,"SL|@sup:q|0");
        Check("词条每层和助战各自冷却", calls.Count == 3 && sup.steps[0].cooldown == 99);
        m.CurrentRounds = 2; Fire("L|@p|0");
        m.CurrentRounds = 3; Fire("L|@p|0");
        Check("词条隔一整轮恢复", calls.Count == 4);
        ArenaRuntime.ClearLayer("L|@p|0");
        sp.steps[0].chance = 0; Fire("L|@p|0");
        sp.steps[0].chance = 100; sp.steps[0].value = 0; Fire("L|@p|0");
        sp.steps[0].value = 1; Fire("L|@p|0");
        Check("层重挂后无旧冷却，概率失败与无效步骤不计冷却", calls.Count == 5);
        b.Books["@book:curve"] = 3;
        var stats = new int[19];
        ArenaData.AddCustomBookEffect(b, stats);
        Check("非零基准、短曲线和满级叠加，过滤坏值", stats[2] == 15 && ArenaData.GetCustomBook("@book:curve").curves.Count == 1);
        var hash = ArenaData.CustomFingerprint();
        move.activeAction = "throw";
        Check("动作变更影响联机指纹", hash != ArenaData.CustomFingerprint());
        move.activeAction = "stab";
        ArenaData.GetCustomBook("@book:curve").curves["str"][1]++;
        Check("曲线变更影响联机指纹", hash != ArenaData.CustomFingerprint());
        ArenaRuntime.ResetSkillRulesRuntime();
        move.damageFormula = "str + mp + lv * 2 - foedef";
        move.staminaCost = 0;
        move.hitChance = 100;
        move.moveCooldown = 2;
        move.animation = "attack";
        move.rules = Array.Empty<CustomStep>();
        m.PlayerAction.NativeCost = 11;
        Check("免费招式独立于原版气耗，普通动作不被污染", ArenaRuntime.MoveReady(m.PlayerAction, move, 3)
            && !ArenaRuntime.ActionUsable(m.PlayerAction, action));
        move.staminaCost = 11;
        Check("气力不足不可选", !ArenaRuntime.MoveReady(m.PlayerAction, move, 3));
        move.staminaCost = 10;
        ArenaRuntime.ChooseLocalMove(m, move);
        m.PlayerAction.CurrentActionResult = hit;
        ArenaRuntime.ResolveActiveMoves(m, hit, null);
        ArenaRuntime.ResolveActiveMoves(m, hit, null);
        System.Collections.IEnumerator strike = null;
        Check("公式单招替换原版打击", !Patch_MoveSingle.Prefix(m.PlayerAction, m.EnemyAction, ref strike));
        RunRoutine(strike);
        RunRoutine(ArenaRuntime.PlayStrike(m.PlayerAction, m.EnemyAction));
        Check("公式取施放前快照，只扣一次气，单段动画只扣一次血", m.PlayerAction.Stat.Data.CurrentStamina == 0
            && m.EnemyAction.Stat.Data.CurrentHealth == 88 && hit.IsHit && m.PlayerAction.Animations == 1 && m.PlayerAction.Animation == "attack");
        m.PlayerAction.Stat.Data.CurrentStamina = 10;
        Check("招式独立冷却完整两回合", !ArenaRuntime.MoveReady(m.PlayerAction, move, 5) && ArenaRuntime.MoveReady(m.PlayerAction, move, 6));
        Check("拒绝缺失的公式伤害和越界伤害", !ArenaRuntime.ValidOutcome("b", new[] { new MoveStrike(-1) }) && !ArenaRuntime.ValidOutcome("b", new[] { new MoveStrike(100000) }));
        uint original = ArenaData.CustomFingerprint();
        Check("公式配置写盘重读指纹不变", ArenaData.SaveCustomContent(out var err) && ArenaData.CustomFingerprint() == original, err);
        ArenaRuntime.ResetSkillRulesRuntime();
        m.PlayerAction.NativeCost = 0;
        var example = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "yunbu.json"));
        Check("云步诀示例导入", ArenaData.ImportPackText(example, out var msg), msg);
        var demo = new FighterBuild();
        demo.Books["@book:yb56_book"] = 3;
        var gain = new int[19];
        ArenaData.AddCustomBookEffect(demo, gain);
        ArenaRuntime.LeftBuild = demo;
        Check("满级曲线、赠送主动招式与助战冷却", gain[4] == 9
            && ArenaRuntime.SelectMove(m.PlayerAction, true, action, 3, true, "yb56_move") == "yb56_move"
            && ArenaData.GetCustomSupport("@sup:yb56_aid").steps[0].cooldown == 2);
        example = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "luoxing.json"));
        Check("落星式示例导入", ArenaData.ImportPackText(example, out msg), msg);
        var star = ArenaData.GetCustomSkill("@skill:lx57_move");
        demo.Talents["@skill:lx57_move"] = 3;
        Check("落星式无施放规则也可用，五项参数完整", star != null && star.Direct && star.staminaCost == 8
            && star.moveCooldown == 2 && star.animation == "ultimate" && star.hitChance == 85
            && star.damageFormula == "12 + str * 0.8 + lv * 3 - foedef * 0.5" && ArenaRuntime.MoveReady(m.PlayerAction, star, 4));
        Check("客端核对技能归属及动作", ArenaRuntime.MatchesMove(true, star.id, action)
            && !ArenaRuntime.MatchesMove(false, star.id, action) && !ArenaRuntime.MatchesMove(true, star.id, CombatActionType.嘴砲));
        original = ArenaData.CustomFingerprint();
        Check("落星式写盘重读参数指纹一致", ArenaData.SaveCustomContent(out err) && ArenaData.CustomFingerprint() == original, err);
        star = ArenaData.GetCustomSkill("@skill:lx57_move");
        star.hitChance = 100;
        m.CurrentRounds = 4;
        m.AnimationOrder = "";
        m.EnemyAction.CurrentActionResult = new CombatActionResult { Action = action };
        m.EnemyAction.NativeCost = 2;
        ArenaRuntime.ChooseLocalMove(m, star);
        ArenaRuntime.ResolveActiveMoves(m, hit, m.EnemyAction.CurrentActionResult);
        Check("混合对招替换原版拼招", !Patch_MovePair.Prefix(m, m.PlayerAction, m.EnemyAction, ref strike));
        RunRoutine(strike);
        Check("偶数回合右先，普通动作与公式攻击各扣费一次", m.AnimationOrder == "attackultimate"
            && m.PlayerAction.Stat.Data.CurrentStamina == 2 && m.EnemyAction.Stat.Data.CurrentStamina == 8
            && m.PlayerAction.Stat.Data.CurrentHealth == 99 && m.EnemyAction.Stat.Data.CurrentHealth == 64);
        m.CurrentRounds = 7;
        m.PlayerAction.Stat.Data.CurrentStamina = 10;
        m.EnemyAction.Stat.Data.CurrentHealth = 1;
        m.AnimationOrder = "";
        ArenaRuntime.ChooseLocalMove(m, star);
        ArenaRuntime.ResolveActiveMoves(m, hit, m.EnemyAction.CurrentActionResult);
        Check("击杀回合接管对招", !Patch_MovePair.Prefix(m, m.PlayerAction, m.EnemyAction, ref strike));
        RunRoutine(strike);
        Check("奇数回合左先，先手击杀不再反击", m.EnemyAction.IsDead && m.AnimationOrder == "ultimate");
        int index = ArenaData.ShowExampleMoves(out int added);
        Check("内置示例无需 packs，保留已编辑的同编号作品", index >= 0 && added == 4
            && ArenaData.CustomSkills[index].id == "lx58_combo" && star.hitChance == 100
            && ArenaData.ShowExampleMoves(out int again) == index && again == 0);
        Check("三段示例保存后可读", ArenaData.SaveCustomContent(out err), err);
        var combo = ArenaData.GetCustomSkill("@skill:lx58_combo");
        Check("三段独立参数与命中规则完整", combo.extraHits.Count == 2 && combo.critChance == 10
            && combo.extraHits[0].hitChance == 85 && combo.extraHits[1].critChance == 40
            && combo.critPercent == 175 && combo.counterPercent == 125 && combo.counterAction == "stab"
            && combo.rules[0].when == "movehit" && combo.rules[1].when == "movecrit");
        original = ArenaData.CustomFingerprint();
        combo.extraHits[0].critChance++;
        Check("逐段参数变更影响联机指纹", original != ArenaData.CustomFingerprint());
        demo.Talents["@skill:lx58_combo"] = 2;
        combo.extraHits[1].damageFormula = "1 / (lv - 2)";
        m.PlayerAction.Stat.Data.CurrentStamina = 10;
        Check("后续段除零阻止整招施放", !ArenaRuntime.MoveReady(m.PlayerAction, combo, 8));
        combo.extraHits[1].damageFormula = "1";
        combo.critChance = 100;
        combo.damageFormula = "99999";
        combo.counterSkill = "guest";
        var rolls = ArenaRuntime.MoveOutcome(m.PlayerAction, combo.id, 23, true, action, "guest");
        Check("克制暴击封顶并校验段数、克制类型", rolls[0].Damage == 99999 && rolls[0].Critical && rolls[0].Counter
            && ArenaRuntime.ValidOutcome(combo.id, rolls, action, "guest") && !ArenaRuntime.ValidOutcome(combo.id, rolls)
            && !ArenaRuntime.ValidOutcome(combo.id, new[] { rolls[0] }, action, "guest"));
        m.CurrentRounds = 8;
        m.EnemyAction.Stat.Data.CurrentHealth = 5;
        m.AnimationOrder = "";
        ArenaRuntime.ChooseLocalMove(m, combo);
        ArenaRuntime.ResolveActiveMoves(m, hit, null);
        RunRoutine(ArenaRuntime.PlayStrike(m.PlayerAction, m.EnemyAction));
        Check("首段击杀停止余段，只扣一次气并触发命中回气", m.AnimationOrder == "attack" && m.PlayerAction.Stat.Data.CurrentStamina == 3
            && ArenaRuntime.StrikeNotice == "");
        CommandTests(m);
        File.WriteAllText(Plugin.CustomContentPath, """
        {"schema":1,"tutorial_examples_v1":1,"skills":[{"id":"local","perLevel":{"str":1}}],
          "specials":[{"id":"buff","steps":[{"key":"str","value":1}]}],
          "books":[{"id":"nativegift","maxLevel":5,"atLevelTalents":{"5":["3118"]},"atMaxSpecials":["G004_2"]}]}
        """);
        ArenaData.LoadCustomContent();
        ArenaData.LoadCustomContent();
        var gifts = ArenaData.GetCustomBook("@book:nativegift");
        Check("只有自制目录时反复重载保留原版逐级赠技和满级词条", gifts.atLevelTalents.ContainsKey(5)
            && gifts.atLevelTalents[5][0] == "3118" && gifts.atMaxSpecials.Length == 1 && gifts.atMaxSpecials[0] == "G004_2");
        CombatManager.Instance = prev;
        ArenaRuntime.LeftBuild = oldL;
        ArenaRuntime.RightBuild = oldR;
        ArenaRuntime.Rules = oldRules;
    }

    private static void CommandTests(CombatManager m)
    {
        ArenaRuntime.ResetSkillRulesRuntime();
        var old = ArenaRuntime.LeftBuild;
        var build = ArenaRuntime.LeftBuild = new FighterBuild();
        Check("内置指令示例包含词条和技能", ArenaData.GetCustomSpecial("@zl59_order")?.command.move == "zl59_flight"
            && ArenaData.GetCustomSkill("@skill:zl59_guard")?.command.slot == "block");
        var example = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "zhuling.json"));
        Check("指令示例导入", ArenaData.ImportPackText(example, out var msg), msg);
        var guard = ArenaData.GetCustomSkill("@skill:zl59_guard");
        var flight = ArenaData.GetCustomSkill("@skill:zl59_flight");
        var grant = ArenaData.GetCustomSpecial("@zl59_order");
        build.Talents["@skill:zl59_guard"] = 1;
        var ctl = m.PlayerAction;
        ctl.Stat.Data.CurrentHealth = m.EnemyAction.Stat.Data.CurrentHealth = 100;
        ctl.Stat.Data.MaxStamina = 60;
        ctl.Stat.Data.CurrentStamina = 19;
        ctl.NativeCost = 40;
        var attack = CombatActionType.暗器;
        var panel = new CombatActionButtonPanel();
        var block = new CombatActionButton();
        var weapon = new CombatActionButton();
        void Refresh() => Patch_CommandPanel.Postfix(panel, ctl, null, null, block, weapon, null);
        m.CurrentRounds = 9;
        Refresh();
        Check("被动技能改名保留原指令，未挂载的词条不授招", block.name == "抱元式" && weapon.name == "暗器"
            && !ArenaRuntime.MatchesMove(true, flight.id, attack));
        const string tag = "L|@zl59_order|0";
        ArenaRuntime._customAdded.Add(tag);
        Refresh();
        Check("不满足境界时不替换且不可通过备选绕过", weapon.name == "暗器" && !ArenaRuntime.MoveReady(ctl, flight, 9));
        ctl.Stat.Data.CurrentStamina = 24;
        ArenaRuntime._customAdded.Add("L|@zl59_order|1");
        Refresh();
        Check("同词条多层只替换一次，显示气耗、命中和来源", weapon.name == "追风双翎" && weapon.count == 1
            && weapon.active && weapon.cost == -12 && weapon.tip.Contains("逐翎令") && weapon.info.Contains("95%"));
        var preview = new CombatStatPreviewBar();
        Check("原版气力预览采用自制固定耗气", !Patch_CommandPreview.Prefix(attack, ctl, new UnityEngine.GameObject(), preview)
            && preview.cost == -12 && preview.gameObject.active);
        Check("临时授招战斗侧栏名称与条件", ArenaData.CustomEffectText("CombatSkill/Name/@skill:zl59_flight", out var n)
            && n == "追风双翎" && ArenaData.CustomEffectText("CombatSkill/Desc/@zl59_order", out var d) && d.Contains("realm>=2"));
        build.Talents["@skill:zl59_flight"] = 1;
        flight.command.priority = 30;
        flight.command.label = "优先指令";
        Refresh();
        Check("同槽按优先级切换", weapon.name == "优先指令" && weapon.count == 2);
        flight.command.separate = true;
        Refresh();
        Check("仅备选模式不占据原生指令", weapon.name == "追风双翎");
        build.Talents.Remove("@skill:zl59_flight");
        flight.command.separate = false;
        flight.hitChance = flight.extraHits[0].hitChance = 100;
        ArenaRuntime._customAdded.Remove("L|@zl59_order|1");
        Check("原版按钮提交已绑定的词条招式", ArenaRuntime.RouteCommand(m, ref attack));
        Check("同一回合多次点击原生按钮只提交一次", !ArenaRuntime.RouteCommand(m, ref attack));
        var result = ctl.CurrentActionResult = new CombatActionResult { Action = attack };
        ArenaRuntime.ResolveActiveMoves(m, result, null);
        Patch_CommandResult.Postfix(ctl);
        Patch_CommandInfo.Postfix(ctl);
        Check("扣气跨境界仍显示选中招式，按一级使用且不永久写入", result.Name == "追风双翎" && ctl.Stat.Data.CurrentStamina == 12
            && ctl.ActionInfo.info.Contains("2段") && !build.Talents.ContainsKey("@skill:zl59_flight"));
        RunRoutine(ArenaRuntime.PlayStrike(ctl, m.EnemyAction));
        Check("词条授招命中规则逐段生效", ctl.Stat.Data.CurrentStamina == 14);
        ctl.Stat.Data.CurrentStamina = 24;
        m.CurrentRounds = 10;
        Refresh();
        Check("冷却恢复原版名称与提示", weapon.name == "暗器" && weapon.tip == "原说明");
        m.CurrentRounds = 11;
        Refresh();
        Check("冷却结束再次接管", weapon.name == "追风双翎");
        ArenaRuntime._customAdded.Remove(tag);
        Refresh();
        Check("末层词条撤销立即还原且拒绝过期报文", weapon.name == "暗器" && !ArenaRuntime.MatchesMove(true, flight.id, attack));
        uint hash = ArenaData.CustomFingerprint();
        grant.command.priority++;
        Check("指令优先级进入联机指纹", hash != ArenaData.CustomFingerprint());
        ArenaRuntime.LeftBuild = old;
        ArenaRuntime.ResetSkillRulesRuntime();
    }
}
