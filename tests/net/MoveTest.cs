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
            => cond != "false";
        private static void SuppressCustomSource(CombatActionController ctl, string key, bool support, int duration) {}
        private static void RemoveEffectGrant(string source, bool left, string key) {}
        private static void RemoveEffectCopies(CombatActionController ctl, string key) {}
        private static bool ApplyCustomRuleEffect(CombatActionController ctl, string id, string key, int duration, string src) => true;
        private static bool ApplyCustomStep(CombatActionController ctl, CombatActionController tgt, string id, CustomStep step, string tag)
        {
            if (step.value == 0) return false;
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
    private static void MoveTests()
    {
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
        CombatManager.Instance = prev;
        ArenaRuntime.LeftBuild = oldL;
        ArenaRuntime.RightBuild = oldR;
        ArenaRuntime.Rules = oldRules;
    }
}
