using System;
using System.Collections.Generic;
using Mortal.Core;

// 只替代游戏资产和基础目录，自制配置、技能授予、序列化与指纹全部链接 MOD 源码。
namespace Mortal.Core
{
    public enum UpgradeItemType { 防具, 武器, 平射, 拋射, 陷阱, 毒術, 煉丹 }
    public enum MartialLevelupStatType { 天賦, 角色數值 }
    public class PlayerTalentData { public string Id, CombatSkillKey; }
    public class MartialModifyStat { public MartialStat Stat; public int Value; public int ModifyValue => Value; public bool Center, Martial; public bool IsMartialStat() => Martial; }
    public class Book { public BookLevelStatConvertData[] RelationStatConvert; }
    public class BookLevelStatConvertData
    {
        public MartialStat RelationStat;
        public Func<int,float> Evaluate;
        public string GetNameKey() => RelationStat.Key;
        public float GetResult(int level) => Evaluate(level);
    }
    public class MartialStat { public bool Hidden; public bool IsHiddenStat() => Hidden; public MartialLevelupStatType StatType; public string Key; public PlayerTalentData Talent; public object GetStat() => Talent; public string GetNameKey() => Key; }
}
namespace Mortal.Combat
{
    public class CombatTalentItem { public PlayerTalentData Data; public int Level; }
}
namespace CricketArena
{
    public class TalentInfo
    {
        public string Id, Name, Desc, Origin;
        public PlayerTalentData Data;
        public int MaxLevel, Priority;
        public bool DisplayLevel;
    }
    public class BookInfo
    {
        public string Id, Name, Type, Origin;
        public int MaxLevel;
        public Book Book;
        public List<MartialModifyStat>[] Levels;
        public List<string> GrantedTalents;
    }
    public class SpecialInfo { public string Key, Name, Desc, Origin; public bool Repeatable; }
    public class SupportInfo { public string Key, Group, Desc, Origin; public object Effect; public int Units; }
    public class EquipInfo
    {
        public string Key, Name, Desc, TypeName, Origin;
        public object Data;
        public UpgradeItemType Type;
        public int MaxLevel;
    }
    public static partial class ArenaData
    {
        public static readonly List<TalentInfo> Talents = new();
        public static readonly List<SpecialInfo> Specials = new();
        public static readonly List<SupportInfo> Supports = new();
        public static readonly List<EquipInfo> Equips = new();
        public static readonly List<BookInfo> Books = new();
        public static readonly Dictionary<string,TalentInfo> TalentById = new();
        public static readonly Dictionary<string,SupportInfo> SupportByKey = new();
        public static readonly Dictionary<string,BookInfo> BookById = new();
        public static readonly Dictionary<string,EquipInfo> EquipByKey = new();
        public static TalentInfo GetTalent(string key) => TalentById.GetValueOrDefault(key);
        public static BookInfo GetBook(string key) => BookById.GetValueOrDefault(key);
        public static SpecialInfo GetSpecial(string key) => Specials.Find(s => s.Key == key);
        public static readonly string[] EquipDeltaNames = new string[19];
        private static int BookMartialLevel(object book) => 2;
        public static string Loc(string key, string alt) => alt;
        public static int OverrideIndex(string key) => Array.IndexOf(CustomStatKeys, key, 0, 19);
        public static int StepIndex(string key) => Array.IndexOf(CustomStatKeys, key);
    }
}
