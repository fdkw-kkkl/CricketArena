using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CricketArena;
using Mortal.Combat;
using Face = CricketArena.HrsYosa.Face;

internal static class YosaTest
{
    private static void Drain(IEnumerator routine)
    {
        while (routine.MoveNext()) if (routine.Current is IEnumerator child) Drain(child);
    }

    private static IEnumerator Empty() { yield break; }
    private static IEnumerator Init(CombatActionController actor)
    {
        IEnumerator result = Empty();
        Patch_YosaRound.Postfix(actor, ref result);
        return result;
    }

    private static string Icon(CombatActionController actor)
        => actor.Effects.Keys.SingleOrDefault(k => k.StartsWith("HRS_Y3M_Face_"));

    internal static void Run(Action<string, bool> check)
    {
        var old = CombatManager.Instance;
        var oldRole = NetSession.Role;
        var oldState = NetSession.State;
        bool wasActive = ArenaRuntime.KeyActive;
        try
        {
            ArenaRuntime.KeyActive = true;
            var m = CombatManager.Instance = new CombatManager();
            var left = m.PlayerAction;
            var right = m.EnemyAction;
            HrsYosa.Reset();
            Drain(right.AddStateEffect(HrsYosa.Dream, 0));
            bool ready = false;
            IEnumerator InitCommands()
            {
                ready = Icon(right) != null;
                yield break;
            }
            IEnumerator original = InitCommands();
            Patch_YosaRound.Postfix(left, ref original);
            Drain(original);
            check("右侧幻相在任一方初始化指令前已结算", ready);
            string key = Icon(right);
            var icon = right.GetEffect(key);
            Drain(Init(right));
            Drain(Init(left));
            check("右侧梦境版每轮只触发一次", icon != null && icon == right.GetEffect(key) &&
                !key.EndsWith("Janhon") && Icon(left) == null);
            m.CurrentRounds++;
            Drain(Init(left));
            check("新回合替换上轮幻相",Icon(right) != null && icon != right.GetEffect(Icon(right)));
            right.Effects.Clear();
            Drain(left.AddStateEffect(HrsYosa.Normal, 0));
            m.CurrentRounds++;
            left.GetEffect(HrsYosa.Normal).Disable=true;
            Drain(Init(left));
            check("禁用词条不施放",Icon(left)==null);
            left.GetEffect(HrsYosa.Normal).Disable=false;
            m.CurrentRounds++;
            var stale = Init(left);
            HrsYosa.Reset();
            Drain(stale);
            check("再战不会执行上场残留回调", Icon(left)==null);
            ArenaRuntime.KeyActive=false;
            Drain(Init(left));
            check("剧情战斗不改动",Icon(left)==null);
            ArenaRuntime.KeyActive=true;
            Drain(Init(left));
            check("左侧五相版本也能触发",Icon(left)!=null);

            m = CombatManager.Instance = new CombatManager();
            left = m.PlayerAction;
            right = m.EnemyAction;
            HrsYosa.Reset();
            void Apply(Face face) => Drain(HrsYosa.Battle.Apply(face,right,left,m.CurrentRounds));
            left.Stat.Data.CurrentStamina=80;
            left.Stat.AttackComboCount=4;
            Patch_YosaCombo.Prefix(left);
            left.Stat.AttackComboCount=0;
            m.CurrentRounds++;
            Apply(Face.Tancheon);
            check("吞天吸元记住对手清零前四连击，扣四十气且伤害倍率封顶",left.Stat.CurrentStamina==40 &&
                right.GetEffect("HRS_Y3M_Tancheon_3")!=null);
            m.CurrentRounds++;
            Apply(Face.Tancheon);
            check("缺少上回合连击时不沿用旧值",left.Stat.CurrentStamina==40);
            Apply(Face.Janhon);
            check("残魂摇动令自己力竭",right.GetEffect("D019")!=null && left.GetEffect("D019")==null);
            right.Poison=40;
            right.Paralysis=60;
            Drain(right.AddStateEffect("D102",0));
            Drain(right.AddStateEffect("D203",0));
            Apply(Face.Geumseom);
            check("金蟾解壳清毒麻、重置显示、按清除总量加成",right.Poison==0 && right.Paralysis==0 &&
                right.UI.Poison==1 && right.UI.Paralysis==1 && right.GetEffect("D102")==null &&
                right.GetEffect("D203")==null && right.GetEffect("HRS_Y3M_Geumseom_5")!=null);
            right.Poison=300;
            Apply(Face.Geumseom);
            check("金蟾增益只保留新档且十档封顶",right.GetEffect("HRS_Y3M_Geumseom_5")==null &&
                right.GetEffect("HRS_Y3M_Geumseom_10")!=null);
            for (int i=0;i<11;i++) Apply(Face.Wangryak);
            check("西夏王略独立累计至九级且不叠旧档",right.GetEffect("HRS_Y3M_Wangryak_9")!=null &&
                right.Effects.Keys.Count(k=>k.StartsWith("HRS_Y3M_Wangryak_"))==1);
            Apply(Face.Donghon);
            check("同魂金蛇给对手增加四十麻痹",left.Paralysis==40 && right.Paralysis==0);
            HrsYosa.Reset();
            right.Effects.Clear();
            Apply(Face.Wangryak);
            check("再战清空战术等级",right.GetEffect("HRS_Y3M_Wangryak_1")!=null);

            NetSession.State=NetState.InBattle;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            foreach (string who in new[]{"Local","Host"})
            {
                typeof(NetSession).GetField("_has"+who+"RuleSeed",flags).SetValue(null,true);
                string name = who=="Local" ? "_localRuleSeed" : "_hostRuleSeed";
                typeof(NetSession).GetField(name,flags).SetValue(null,912345);
            }
            var normal = new HashSet<Face>();
            var dream = new HashSet<Face>();
            for (int round=1;round<=256;round++)
            {
                NetSession.Role = NetRole.Host;
                normal.Add(HrsYosa.Pick(false,true,round));
                dream.Add(HrsYosa.Pick(true,false,round));
            }
            check("普通版含五相，梦境版只排除残魂摇动",normal.Count==5 && dream.Count==4 && !dream.Contains(Face.Janhon));
            // 右侧银蛇公子在回合前产生的毒麻，应计入左侧随后发动的金蟾解壳。
            m = CombatManager.Instance = new CombatManager();
            HrsYosa.Reset();
            Patch_ArenaSilver.Reset();
            left = m.PlayerAction;
            right = m.EnemyAction;
            Drain(right.AddStateEffect("HRS_Support_902", 0));
            Drain(left.AddStateEffect(HrsYosa.Normal, 0));
            Drain(left.AddStateEffect(HrsYosa.Dream, 0));
            int shed = Enumerable.Range(3, 256).First(i => HrsYosa.Pick(false,true,i)==Face.Geumseom
                && HrsYosa.Pick(true,true,i)!=Face.Geumseom);
            for (int i=shed-2; i<=shed; i++)
            {
                m.CurrentRounds=i;
                IEnumerator silver = Empty();
                Patch_ArenaSilver.Postfix(left,ref silver);
                Drain(silver);
                Drain(Init(left));
                Drain(Init(right));
            }
            check("两版同装只抽五相，金蟾解壳计入银蛇公子当回合毒麻",Icon(left)=="HRS_Y3M_Face_Geumseom"
                && left.Poison==0 && left.Paralysis==0 && left.GetEffect("HRS_Y3M_Geumseom_4")!=null);
            Patch_ArenaSilver.Reset();

            string Simulate(NetRole role)
            {
                NetSession.Role=role;
                var sim=CombatManager.Instance=new CombatManager();
                HrsYosa.Reset();
                var host=role==NetRole.Host?sim.PlayerAction:sim.EnemyAction;
                var guest=role==NetRole.Host?sim.EnemyAction:sim.PlayerAction;
                Drain(host.AddStateEffect(HrsYosa.Normal,0));
                Drain(guest.AddStateEffect(HrsYosa.Dream,0));
                host.Stat.Data.CurrentStamina=guest.Stat.Data.CurrentStamina=600;
                var history=new List<string>();
                for (int round=1;round<=20;round++)
                {
                    sim.CurrentRounds=round;
                    Drain(Init(sim.PlayerAction));
                    Drain(Init(sim.EnemyAction));
                    history.Add(Icon(host)+"/"+Icon(guest)+"/"+host.Paralysis+"/"+guest.Paralysis
                        +"/"+host.Stat.CurrentStamina+"/"+guest.Stat.CurrentStamina);
                    host.Stat.AttackComboCount=round%5;
                    guest.Stat.AttackComboCount=round%3;
                    Patch_YosaCombo.Prefix(sim.PlayerAction);
                    Patch_YosaCombo.Prefix(sim.EnemyAction);
                }
                return string.Join("|",history);
            }
            check("房主、客机左右镜像，连续二十回合双方变招、气力和麻痹一致",Simulate(NetRole.Host)==Simulate(NetRole.Client));
        }
        finally
        {
            NetSession.ResetRuleSeed();
            NetSession.Role=oldRole;
            NetSession.State=oldState;
            ArenaRuntime.KeyActive=wasActive;
            CombatManager.Instance=old;
            HrsYosa.Reset();
        }
    }
}
