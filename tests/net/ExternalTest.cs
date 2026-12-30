using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CricketArena;
using Mortal.Combat;
using Mortal.Core;

namespace Mortal.Combat
{
    public class CombatStatController : CombatStat
    {
        public int AttackComboCount;
        public StatField MaxHealth = new(), WeaponParalyzedValue = new();
    }
    public class CombatStatUI
    {
        public int Poison, Paralysis;
        public void SetPoisonLevel(int v) => Poison=v;
        public void SetParalyzedLevel(int v) => Paralysis=v;
    }
    public class CombatStateEffect
    {
        public string Key;
        public bool Disable, IsRemove;
        public CombatStateEffectUI UI;
    }
    public class CombatStateEffectUI
    {
        public IEnumerator Cast() { yield break; }
        public IEnumerator CastFinish() { yield break; }
    }
    public class D_Health_001 {}
    public enum CombatCharacterType { 我方, 敵方 }
    public class CombatStateEffectParameter
    {
        public CombatManager CombatManager;
        public CombatActionController Source, Target;
        public CombatStateEffect Effect;
    }
}

internal static class ExternalTest
{
    private static IEnumerator Empty() { yield break; }
    private static void Drain(IEnumerator routine)
    {
        while (routine.MoveNext()) if (routine.Current is IEnumerator child) Drain(child);
    }

    internal static void Run(Action<string, bool> check)
    {
        const string monster = "HRS_WL_ArtificialMonster", gold = "HRS_WL_Goldblood_1";
        const string mercy = "HRS_WL_Mercy", silver = "HRS_Support_902", fist = "HRS_WL_FistGu";
        EffectKeys.Register(fist, 3, new HashSet<string> { fist+"_1", fist+"_2", fist+"_3" });
        const string dart = "HRS_WulingDart";
        var available = new HashSet<string> { dart+"_3", dart+"_5", dart+"_7", dart+"_Ready" };
        EffectKeys.Register(dart, 9, available);
        check("缺档技能加减只切换可用等级",EffectKeys.Step(dart,0,1)==3 && EffectKeys.Step(dart,3,1)==5
            && EffectKeys.Step(dart,5,-1)==3 && EffectKeys.Step(dart,3,-1)==0 && EffectKeys.Step(dart,7,1)==7);
        check("旧配置断档就近回落，零级不生效",EffectKeys.Talent(dart,true,9,available.Contains)==dart+"_7"
            && EffectKeys.Rank(dart,6)==5 && EffectKeys.Rank(dart,1)==3 && EffectKeys.Rank(dart,0)==0);
        check("不同 MOD 状态不按共同前缀去重", EffectKeys.Family(monster) != EffectKeys.Family(mercy));
        check("不同助战编号独立", EffectKeys.Family(silver) != EffectKeys.Family("HRS_Support_825")
            && !EffectKeys.Matches("HRS_WL_Cave_Guard_2", "HRS_WL_Cave_Guard"));
        check("解除词条不误删派生效果", !EffectKeys.Matches("HRS_WL_DeepWound_Pulse", "HRS_WL_DeepWound")
            && !EffectKeys.Matches("B9001_Ready", "B9001") && !EffectKeys.Matches("@a_1","@a"));
        check("原版和声明等级的 MOD 保留等级匹配", EffectKeys.Matches("B006_3","B006")
            && EffectKeys.Matches(fist+"_3",fist) && !EffectKeys.Matches(fist+"_3",fist+"_2"));
        var db = new HashSet<string> { gold, "HRS_WL", fist+"_1", "B006_1", "OtherPassive" };
        check("缺失效果不回退成同前缀其他条目", EffectKeys.Resolve(monster, db.Contains) == monster
            && EffectKeys.Resolve("B006", db.Contains) == "B006_1");
        check("技能兼容固定编号和无分级资源",EffectKeys.Talent(gold,false,1,db.Contains)==gold
            && EffectKeys.Talent("OtherPassive",true,1,db.Contains)=="OtherPassive");
        var talent = new PlayerTalentData { Id="825216" };
        ArenaData.TalentById[talent.Id] = new TalentInfo { Id=talent.Id, Data=talent, MaxLevel=3 };
        var levels = Enumerable.Range(0,10).Select(i=>new List<MartialModifyStat>()).ToArray();
        foreach (int i in new[]{3,6,9}) levels[i].Add(new MartialModifyStat { Value=1, Stat=new MartialStat {
            StatType=MartialLevelupStatType.天賦, Talent=talent } });
        ArenaData.BookById["825201"] = new BookInfo { Id="825201", MaxLevel=10, Levels=levels };
        var build = new FighterBuild();
        build.Books["825201"]=3;
        check("外部武学未达到授技等级", ArenaData.NativeTalentItems(build,null).Count==0);
        build.Books["825201"]=7;
        check("外部武学四级和七级的赠技累加",ArenaData.NativeTalentItems(build,null).Single().Level==2);
        build.Books["825201"]=10;
        db.Add(fist+"_3");
        var item = ArenaData.NativeTalentItems(build,null).Single();
        check("外部武学授技进入战斗并选中对应等级",item.Data==talent
            && EffectKeys.Talent(fist,true,item.Level,db.Contains)==fist+"_3");
        ArenaData.BookById.Remove("825201");
        ArenaData.TalentById.Remove(talent.Id);
        EffectKeys.Reset();

        var old = CombatManager.Instance;
        var m = CombatManager.Instance = new CombatManager();
        var l=m.PlayerAction;
        var r=m.EnemyAction;
        IEnumerator routine = null;
        foreach (var actor in new[]{l,r})
        {
            var e = actor.Effects[monster] = new CombatStateEffect();
            Drain(actor.ModifyPoisonValue(40));
            check(actor.name+" 人造怪物阻止毒积累和直接中毒", actor.Poison==0 &&
                new[]{"D101","D102","D103"}.All(k=>!Patch_ArenaPoisonState.Prefix(actor,k,ref routine)
                    && routine!=null && !routine.MoveNext()));
            int delta=-40;
            Patch_ArenaPoison.Prefix(actor.Stat,ref delta);
            check("免毒保留解毒及麻痹",delta==-40 && Patch_ArenaPoisonState.Prefix(actor,"D203",ref routine));
            e.Disable=true;
            check("禁用立即失效",!ArenaHrs.Immune(actor));
            e.Disable=false;
            e.IsRemove=true;
            check("移除中不生效",!ArenaHrs.Immune(actor));
            e.IsRemove=false;
            ArenaRuntime.KeyActive=false;
            check("不影响剧情战斗",!ArenaHrs.Immune(actor));
            ArenaRuntime.KeyActive=true;
            actor.Effects.Clear();
        }
        r.Effects[gold]=new CombatStateEffect();
        l.Stat.MaxHealth.FinalValue=200;
        var param = new CombatStateEffectParameter { CombatManager=m, Source=l, Target=r,
            Effect=new CombatStateEffect { Key="D102" } };
        bool native=Patch_ArenaGoldblood.Prefix(param, CombatCharacterType.我方,0.1f,ref routine);
        if (!native) Drain(routine);
        check("右侧金血使左侧按最大体力扣毒伤",!native && l.Stat.CurrentHealth==80 && ArenaHrs.Immune(r));
        param.Effect.Key="Other";
        check("金血不改无关持续伤害",Patch_ArenaGoldblood.Prefix(param,CombatCharacterType.我方,0.1f,ref routine));
        r.Effects[mercy]=new CombatStateEffect();
        int Damage(CombatActionType move)
        {
            r.CurrentActionResult.Action=move;
            int damage=50;
            Patch_ArenaHrsDamage.Postfix(r,l,ref damage);
            return damage;
        }
        check("留手只约束捅人和暗器",Damage(CombatActionType.捅人)==1 && Damage(CombatActionType.暗器)==1
            && Damage(CombatActionType.絕招1)==50);
        r.Effects[silver]=new CombatStateEffect();
        l.Effects[silver]=new CombatStateEffect();
        l.Stat.Data.CurrentStamina=60;
        void Round(int round)
        {
            m.CurrentRounds=round;
            foreach (var actor in new[]{l,r})
            {
                IEnumerator original=Empty();
                Patch_ArenaSilver.Postfix(actor,ref original);
                Drain(original);
            }
        }
        Patch_ArenaSilver.Reset();
        Round(1); Round(1); Round(2);
        check("同一回合重复回调只计一次",l.Poison==0 && l.Stat.CurrentStamina==60);
        Round(3);
        check("银蛇公子右侧每三回合生效，左侧交原插件",l.Poison==40 && l.Paralysis==40 &&
            l.Stat.CurrentStamina==40 && r.Paralysis==0);
        Round(4); Round(5);
        Patch_ArenaSilver.Reset();
        Round(1);
        check("换局清空助战计数",l.Poison==40);
        r.Effects.Clear();
        var state = HrsActions.Battle = new HrsActions();
        const string dragon = "HRS_WL_Dragon_2";
        r.Effects[dragon]=new CombatStateEffect { Key=dragon };
        r.Effects[HrsActions.Fog]=new CombatStateEffect { Key=HrsActions.Fog };
        var weapon = CombatActionType.暗器;
        var block = CombatActionType.備揍;
        r.Realm=1;
        state.Refresh(r,weapon);
        check("境界不足保留原招",r.GetActionItem(weapon).Source==null);
        r.Realm=2;
        state.Refresh(r,weapon);
        state.Refresh(r,block);
        check("龙飞天闪和蚩尤雾只在对应指令改耗气",r.GetActionItem(weapon).Cost==-10
            && r.GetActionItem(block).Cost==-20 && r.GetActionItem(CombatActionType.捅人).Cost==0);
        r.CurrentActionResult.Action=weapon;
        r.CurrentActionResult.IsHit=true;
        r.Stat.WeaponParalyzedValue.FinalValue=10;
        IEnumerator Strike()
        {
            int value=Damage(weapon);
            r.Damage=-value;
            if (value>0) yield return l.ModifyParalyzedValue(10);
        }
        IEnumerator Weapon() { yield return state.Hit(r,l,Strike()); }
        l.Paralysis=0;
        Drain(state.Round(m,r.CurrentActionResult,Weapon()));
        check("龙飞天闪二级伤害归零，麻痹三倍",r.Damage==0 && l.Paralysis==30);
        l.Effects["D203"]=new CombatStateEffect();
        Drain(state.Round(m,r.CurrentActionResult,Weapon()));
        check("已麻痹三阶保留伤害，扣除原版已加麻痹",r.Damage==-50 && l.Paralysis==60);
        r.CurrentActionResult.Action=block;
        Drain(state.Round(m,r.CurrentActionResult,Empty()));
        Drain(state.Round(m,r.CurrentActionResult,Empty()));
        check("蚩尤雾只降低对方抗性且可叠加",state.Cut(l)==60 && state.Cut(r)==0);
        l.CurrentActionResult.IsHit=true;
        Drain(state.Hit(l,r,Empty()));
        check("命中清雾",state.Cut(l)==0 && l.GetEffect(HrsActions.Debuff)==null);
        r.Realm=1;
        state.Refresh(r,weapon);
        state.Refresh(r,block);
        check("境界下降撤销耗气覆盖",r.GetActionItem(weapon).Cost==0 && r.GetActionItem(block).Cost==0);
        CombatManager.Instance=old;
    }
}
