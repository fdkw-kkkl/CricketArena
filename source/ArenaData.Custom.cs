using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Mortal.Combat;
using Mortal.Core;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.29.18：自定义词条的一条「效果步骤」。
    /// when=add 开战挂上时执行一次；round 每 N 回合执行；hurt 本回合挨打时执行；hit 本回合打中对面时执行。
    /// </summary>
    [Serializable]
    public class CustomStep
    {
        public string when = "add";
        public int every = 1;
        public string op = "stat";      // stat / heal / stamina / damage / effect / trigger / remove
        public string target = "self";  // self / foe
        public string key = "";         // op=stat 用数值键（hp/mp/str…，4.29.27 起还有 wpoison/hit 等 8 项）；op=effect 用游戏原有词条 key
        public int value = 0;
        // 4.29.27：百分比与「按别的属性缩放」——原版词条里 44% 是百分比、25% 按其他属性折算，这里补上这两种写法。
        public int pct = 0;             // stat：当前值的百分之几；heal/stamina/damage：上限的百分之几（0 = 用 value）
        public string from = "";        // 非空时按这个数值键的当前值折算（覆盖 pct）
        public int ratio = 100;         // from 的百分之几（默认 100 = 一比一）
        internal void ChangeOperation(string next)
        {
            if (next == op) return;
            if (next == "effect" || next == "trigger" || next == "remove") key = "";
            if (next == "stat" && ArenaData.StepIndex(key ?? "") < 0) key = "str";
            op = next;
            if (op != "stat") from = "";
            if (op != "stat") ratio = 100;
            if (op == "effect" || op == "trigger" || op == "remove") pct = 0;
            if (op == "trigger") { value = 0; duration = 0; }
            if (op != "effect" && op != "stat" && op != "remove") duration = 0;
        }

        public int duration = 0;        // 效果持续几回合（0 = 本局一直有效）
        // 4.29.44：技能规则和词条、助战步骤共用。
        public string cond = "";        // 额外条件，写法同现有词条：hp<50 / round>=3+foehp<40
        public int chance = 100;        // 触发概率 0~100
        public int cooldown = 0;        // 冷却回合数：触发后需要等待的完整回合数
    }

    /// <summary>4.29.18：一条自定义词条。id 在文件内唯一，游戏里显示成「@id」。</summary>
    [Serializable]
    public class CustomSpecialDef
    {
        public string id = "";
        public string name = "";
        public string desc = "";
        public CommandBinding command = new CommandBinding();
        public int copies = 1;
        // 每一份持续几回合（0 = 永久；大于 0 时每份独立倒计时，到期后由 MOD 撤回该份效果）。
        public int rounds = 0;
        public string trigger = "";    // 生效条件，写法同现有词条（hp<50 / every3+mp<30 …）
        public string expire = "";     // 失效条件（对自定义步骤不生效，仅记在存档里备用）
        public string[] baseEffects = new string[0];   // 同时挂上的游戏原有词条 key
        public CustomStep[] steps = new CustomStep[0];
        // 4.29.41：自制助战在战斗里显示的人物头像（ArenaData.GetCharacter 的人物 key；空 = 默认图标）
        public string avatar = "";
    }

    /// <summary>
    /// 4.29.21：一条自制武学。原版武学是 Book 资产 + 每级的 MartialModifyStat，凭空造资产要反射塞私有字段、
    /// 还要真实的 GameStat 引用，风险大；这里改走「MOD 自算」：书只出现在列表里，
    /// 每级加的数值在算数值时叠进「武学那一份」，满级再额外给数值与词条。
    /// </summary>
    [Serializable]
    public class CustomBookDef
    {
        public string id = "";
        public string name = "";
        public string desc = "";
        public string type = "";      // 列表里那一栏的分类名（刀劍 / 內功 / 自制 …）
        public int maxLevel = 10;
        public Dictionary<string, int> perLevel = new Dictionary<string, int>();   // 每级加什么，键同数值页
        // 4.29.56：按等级取值的动态曲线。数组下标就是等级，0 项是曲线基准值，
        // 当前等级的值减去 0 级值后计入本次武学/技能/装备效果。
        public Dictionary<string, int[]> curves = new Dictionary<string, int[]>();
        public Dictionary<string, int> atMaxStats = new Dictionary<string, int>(); // 练满再额外加什么
        public string[] atMaxSpecials = new string[0];                             // 练满送的词条（可写 @自制词条）
        // 4.29.30：练满送的原版技能（PlayerTalentData.Id，例如 C301）。
        // 原版武学靠等级表里的「天賦」项送技能，自制武学没有资产，所以单独列一份，
        // 由 AddBookTalentGrants 在「武学 → 技能」这一环补上。
        public string[] atMaxTalents = new string[0];
        // 原版 Book 的 MartialLevelData 每一级都可以授予天赋。自制内容以前只能在满级授予，
        // 这里用 "等级": ["技能 Id"] 表示逐级授予，键从 1 开始。
        public Dictionary<int, string[]> atLevelTalents = new Dictionary<int, string[]>();
    }

    /// <summary>
    /// 独立技能由 MOD 处理数值和授予效果。可选借用原版技能的战斗效果及等级上限。
    /// </summary>
    [Serializable]
    public class CustomSkillDef : CustomBookDef
    {
        public string borrow = "";    // 留空为独立技能，填写原版 PlayerTalentData.Id 可附带其效果
        // 4.29.56：主动技能采用原版动作载体。填写 mouth / stab / throw / block / ultimate1
        // 等动作后，单独选中招式才执行 rules.when=cast。
        public CommandBinding command = new CommandBinding();
        public string activeAction = "";
        public int staminaCost = -1; // -1 沿用原版，0 免费
        public int moveCooldown;
        public string damageFormula = "";
        public int hitChance = 100;
        public int critChance;
        public int critPercent = 150;
        public string counterAction = "", counterSkill = "";
        public int counterPercent = 150;
        public const int MaxHits = 8;
        public List<ExtraHit> extraHits = new List<ExtraHit>();
        [Serializable]
        public class ExtraHit
        {
            public string damageFormula = "";
            public int hitChance = 100, critChance;
        }
        public string animation = ""; // 跟随动作 / attack / weapon / ultimate
        internal bool Direct => !string.IsNullOrWhiteSpace(damageFormula);
        public string[] onLearnSpecials = new string[0];
        // 4.29.44：学会后按战斗事件自动执行的规则。与旧词条 steps 使用同一结构，另支持 trigger / remove。
        public CustomStep[] rules = new CustomStep[0];
    }

    /// <summary>
    /// 4.29.29：一件自制装备。原版装备是 UpgradeItemData 资产（等级 → 旗标 → 战斗数值曲线），凭空造资产不可行，
    /// 所以改走「MOD 自算」：只在装备目录里登记一件 Data = null 的条目，
    /// 每级 / 满级的数值由 CustomEquipDelta 在算数值时叠进「装备那一份」，面板与战斗都跟原版装备同口径。
    /// </summary>
    [Serializable]
    public class CustomEquipDef : CustomBookDef
    {
        public string slot = "防具";
    }

    /// <summary>4.29.18：配置文件根节点（BepInEx/config/lom.cricketarena_custom_content.json）。</summary>
    [Serializable]
    public class CustomContentFile
    {
        public int schema = 1;
        public CustomSpecialDef[] specials = new CustomSpecialDef[0];
    }

    public static partial class ArenaData
    {
        /// <summary>自定义内容的 key 前缀：与游戏原有 key（C301 之类）不会撞。</summary>
        public const string CustomPrefix = "@";
        public const string CustomReportName = "custom_content_report.txt";
        /// <summary>4.29.33：27 个数值键与对应的中文名。列表行文案、技能说明、编辑器都从这里取，避免两处名字对不上。</summary>
        public static readonly string[] CustomStatKeys =
        {
            "hp", "mp", "str", "sta", "dex", "training", "talk", "fate", "def", "karma",
            "disp", "beh", "sword", "fist", "wpn", "inner", "pres", "pares", "mental",
            "wpoison", "wnerve", "stab", "blockcut", "hdmg", "hit", "dice", "atkdice"
        };
        public static readonly string[] CustomStatNames =
        {
            "血量", "气力", "体力", "内力", "轻功", "修养", "嘴力", "命运", "防御", "道德",
            "性情", "处世", "刀剑", "拳掌", "暗器", "内功", "抗毒", "抗麻", "心相",
            "血毒", "神经毒", "捅人", "备揍", "暗器伤害", "命中", "骰子", "攻击骰"
        };

        /// <summary>数值键 → 中文名；不认识的键原样返回。</summary>
        public static string StatDisplayName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string k = key.Trim().ToLowerInvariant();
            int i = Array.IndexOf(CustomStatKeys, k);
            return i >= 0 ? CustomStatNames[i] : k;
        }

        internal static bool PickStepEffect(CustomSpecialDef owner, CustomStep step, string key)
        {
            if (owner?.steps == null || step == null || step.op != "effect" || Array.IndexOf(owner.steps, step) < 0
                || string.IsNullOrWhiteSpace(key) || IsCustomKey(key)) return false;
            step.key = key.Trim();
            return true;
        }

        /// <summary>词条 key → 名字（自制词条与游戏原版都认）；找不到就原样返回 key。</summary>
        public static string SpecialDisplayName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string k = key.Trim();
            if (IsCustomKey(k))
            {
                var cd = GetCustomSpecial(k);
                return cd != null && !string.IsNullOrEmpty(cd.name) ? cd.name : k;
            }
            var sp = GetSpecial(k);
            return sp != null && !string.IsNullOrEmpty(sp.Name) ? sp.Name : k;
        }

        /// <summary>技能 Id → 名字（自制技能与游戏原版都认）；找不到就原样返回 Id。</summary>
        public static string TalentDisplayName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string k = id.Trim();
            if (IsCustomSkill(k))
            {
                var sd = GetCustomSkill(k);
                return sd != null && !string.IsNullOrEmpty(sd.name) ? sd.name : k;
            }
            var t = GetTalent(k);
            return t != null && !string.IsNullOrEmpty(t.Name) ? t.Name : k;
        }

        /// <summary>一串词条 key → 「名字、名字」。</summary>
        public static string SpecialNameList(string[] keys)
        {
            if (keys == null || keys.Length == 0) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < keys.Length; i++)
            {
                string s = (keys[i] ?? "").Trim();
                if (s.Length == 0) continue;
                if (sb.Length > 0) sb.Append('、');
                sb.Append(SpecialDisplayName(s));
            }
            return sb.ToString();
        }

        /// <summary>一串技能 Id → 「名字、名字」。</summary>
        public static string TalentNameList(string[] ids)
        {
            if (ids == null || ids.Length == 0) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < ids.Length; i++)
            {
                string s = (ids[i] ?? "").Trim();
                if (s.Length == 0) continue;
                if (sb.Length > 0) sb.Append('、');
                sb.Append(TalentDisplayName(s));
            }
            return sb.ToString();
        }


        public static readonly List<CustomSpecialDef> CustomSpecials = new List<CustomSpecialDef>();
        private static readonly Dictionary<string, CustomSpecialDef> CustomSpecialByKey = new Dictionary<string, CustomSpecialDef>();

        /// <summary>4.29.21：自制武学在 build.Books 里的键前缀（与游戏原版的 Id 不会撞）。</summary>
        public const string CustomBookPrefix = "@book:";

        public static readonly List<CustomBookDef> CustomBooks = new List<CustomBookDef>();
        private static readonly Dictionary<string, CustomBookDef> CustomBookByKey = new Dictionary<string, CustomBookDef>();

        /// <summary>4.29.25（P4）：自制助战的 key 前缀。与自制词条（@id）、原版助战（C0xx）都不会撞。</summary>
        public const string CustomSupportPrefix = "@sup:";
        public static readonly List<CustomSpecialDef> CustomSupports = new List<CustomSpecialDef>();
        private static readonly Dictionary<string, CustomSpecialDef> CustomSupportByKey = new Dictionary<string, CustomSpecialDef>();

        public static string CustomSupportKey(string id) { return CustomSupportPrefix + (id ?? "").Trim(); }

        public static bool IsCustomSupport(string key)
        {
            return !string.IsNullOrEmpty(key) && key.StartsWith(CustomSupportPrefix, StringComparison.Ordinal);
        }

        public static CustomSpecialDef GetCustomSupport(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            CustomSpecialDef def;
            return CustomSupportByKey.TryGetValue(key.Trim(), out def) ? def : null;
        }

        /// <summary>
        /// 4.29.41：原版战斗状态条 / 悬停提示通过 CombatSkill/Name/&lt;key&gt; 与 CombatSkill/Desc/&lt;key&gt; 取文本。
        /// 这里给自制词条与自制助战返回对应名字和说明，由 LeanLocalizationResolver.GetString 的 Harmony Postfix 调用。
        /// </summary>
        public static bool CustomEffectText(string key, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(key)) return false;
            const string namePrefix = "CombatSkill/Name/";
            const string descPrefix = "CombatSkill/Desc/";
            string k;
            bool desc;
            if (key.StartsWith(namePrefix, StringComparison.Ordinal))
            {
                k = key.Substring(namePrefix.Length);
                desc = false;
            }
            else if (key.StartsWith(descPrefix, StringComparison.Ordinal))
            {
                k = key.Substring(descPrefix.Length);
                desc = true;
            }
            else
            {
                // 原版战斗状态页「技能」栏通过 PlayerTalent/Name|Desc/@skill:id 取自主技能文字。
                const string talentNamePrefix = "PlayerTalent/Name/";
                const string talentDescPrefix = "PlayerTalent/Desc/";
                if (key.StartsWith(talentNamePrefix, StringComparison.Ordinal))
                {
                    k = key.Substring(talentNamePrefix.Length);
                    desc = false;
                }
                else if (key.StartsWith(talentDescPrefix, StringComparison.Ordinal))
                {
                    k = key.Substring(talentDescPrefix.Length);
                    desc = true;
                }
                else return false;
                if (!IsCustomSkill(k)) return false;
                var sk = GetCustomSkill(k);
                if (sk == null) return false;
                string sn = string.IsNullOrEmpty(sk.name) ? sk.id : sk.name;
                if (desc)
                {
                    string body = (sk.desc ?? "").Trim();
                    text = body.Length > 0 ? body : ("自制技能：" + sn + "。 " + CustomSkillSummaryText(k, 1));
                }
                else text = sn;
                if (desc) text += CommandDescription(sk.command, sn, sk.activeAction);
                return true;
            }
            if (IsCustomSkill(k)) return CustomEffectText((desc ? "PlayerTalent/Desc/" : "PlayerTalent/Name/") + k, out text);
            var def = GetCustomSupport(k) ?? GetCustomSpecial(k);
            if (def == null) return false;
            string name = string.IsNullOrEmpty(def.name) ? def.id : def.name;
            if (desc)
            {
                string body = def.desc ?? "";
                text = string.IsNullOrEmpty(body) ? ("自制：" + name) : (name + "：" + body);
                text += CommandDescription(def.command, name);
            }
            else text = name;
            return true;
        }

        /// <summary>把自制助战塞进助战目录：复用自制词条的 steps / baseEffects，列表、存档、条件触发器都不用改。</summary>
        public static void AppendCustomSupports()
        {
            PurgeCustomCatalog(0);
            for (int i = Supports.Count - 1; i >= 0; i--)
            {
                if (Supports[i] != null && IsCustomSupport(Supports[i].Key)) Supports.RemoveAt(i);
            }
            if (CustomSupports.Count == 0) return;
            for (int i = 0; i < CustomSupports.Count; i++)
            {
                var def = CustomSupports[i];
                if (def == null) continue;
                string key = CustomSupportKey(def.id);
                bool dup = false;
                for (int k = 0; k < Supports.Count; k++)
                {
                    if (Supports[k] != null && Supports[k].Key == key) { dup = true; break; }
                }
                if (dup) continue;
                string name = string.IsNullOrEmpty(def.name) ? def.id : def.name;
                string desc = string.IsNullOrEmpty(def.desc) ? ("自制助战：" + name) : (name + "：" + def.desc);
                // 4.29.28：Units 不能是 0，否则助战列表第二行会显示「项目 0」。
                var info = new SupportInfo { Effect = null, Key = key, Desc = desc, Group = "自制",
                    Units = (def.steps?.Length ?? 0) + (def.baseEffects?.Length ?? 0) };
                Supports.Add(info);
                SupportByKey[key] = info;
            }
        }

        // ------------------------------------------------------------------
        // 自制技能和可选的原版载体
        // ------------------------------------------------------------------

        public const string CustomSkillPrefix = "@skill:";
        internal static readonly string[] AnimationKeys = { "", "attack", "weapon", "ultimate" };
        internal static readonly string[] AnimationNames = { "跟随动作", "近战", "暗器", "绝招" };
        internal static readonly string[] MoveKeys = { "", "stab", "mouth", "throw", "block", "ultimate", "ultimate1", "ultimate2", "ultimate3" };
        internal static readonly string[] MoveNames = { "被动技能", "捅人", "嘴攻", "暗器", "备揍", "任意绝招", "绝招一", "绝招二", "绝招三" };
        internal static string MoveLabel(string key)
        {
            int i = Array.IndexOf(MoveKeys, key);
            return i < 0 ? "动作无效" : MoveNames[i];
        }

        public static readonly List<CustomSkillDef> CustomSkills = new List<CustomSkillDef>();
        private static readonly Dictionary<string, CustomSkillDef> CustomSkillByKey = new Dictionary<string, CustomSkillDef>();
        private static readonly HashSet<string> RegisteredSkills = new HashSet<string>();
        private static readonly Dictionary<string, TalentInfo> CustomSkillCarrier = new Dictionary<string, TalentInfo>();

        public static string CustomSkillKey(string id) { return CustomSkillPrefix + (id ?? "").Trim(); }

        public static bool IsCustomSkill(string key)
        {
            return !string.IsNullOrEmpty(key) && key.StartsWith(CustomSkillPrefix, StringComparison.Ordinal);
        }

        public static CustomSkillDef GetCustomSkill(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            CustomSkillDef def;
            return CustomSkillByKey.TryGetValue(key.Trim(), out def) ? def : null;
        }

        public static bool UsableTalent(TalentInfo info)
        {
            return info != null && (info.Data != null || (IsCustomSkill(info.Id) && RegisteredSkills.Contains(info.Id)));
        }

        // 原版目录未加载时仍能登记独立技能，载体只取原版定义。
        public static void AppendCustomSkills()
        {
            for (int i = Talents.Count - 1; i >= 0; i--)
            {
                if (Talents[i] != null && IsCustomSkill(Talents[i].Id)) Talents.RemoveAt(i);
            }
            RegisteredSkills.Clear();
            CustomSkillCarrier.Clear();
            PurgeCustomCatalog(1);
            if (CustomSkills.Count == 0) return;
            for (int i = 0; i < CustomSkills.Count; i++)
            {
                var def = CustomSkills[i];
                if (def == null) continue;
                string key = CustomSkillKey(def.id);
                bool independent = string.IsNullOrWhiteSpace(def.borrow);
                var carrier = independent || IsCustomSkill(def.borrow) ? null : GetTalent(def.borrow.Trim());
                if (!independent && carrier?.Data == null)
                {
                    Plugin.Log.LogWarning("[custom] 自制技能「" + (string.IsNullOrEmpty(def.name) ? def.id : def.name) + "」借用的原版技能「" + (def.borrow ?? "") + "」不存在，先不登记（战斗里也不会生效）。");
                    continue;
                }
                var info = new TalentInfo();
                info.Data = carrier?.Data;
                info.Id = key;
                info.Name = string.IsNullOrEmpty(def.name) ? def.id : def.name;
                string perTxt = CustomDeltaText(def.perLevel);
                string topTxt = CustomDeltaText(def.atMaxStats);
                string tail = (independent ? "（独立技能" : "（借 " + carrier.Name)
                    + (def.onLearnSpecials?.Length > 0 ? "，习得附带 " + SpecialNameList(def.onLearnSpecials) : "")
                    + (perTxt.Length > 0 ? "；每级 " + perTxt : "")
                    + (topTxt.Length > 0 ? "；满级 " + topTxt : "")
                    + (def.atMaxSpecials != null && def.atMaxSpecials.Length > 0 ? "；满级送 " + SpecialNameList(def.atMaxSpecials) : "")
                    + "）";
                info.Desc = (string.IsNullOrEmpty(def.desc) ? "自制技能" : def.desc) + tail;
                if (def.atMaxTalents?.Length > 0) info.Desc += " 满级赠技 " + TalentNameList(def.atMaxTalents);
                if (def.atLevelTalents?.Count > 0) info.Desc += " 逐级赠技 " + LevelTalentText(def.atLevelTalents);
                info.MaxLevel = independent ? Mathf.Clamp(def.maxLevel, 1, 30) : Mathf.Max(1, carrier.MaxLevel);
                info.DisplayLevel = independent ? info.MaxLevel > 1 : carrier.DisplayLevel;
                info.Priority = carrier?.Priority ?? 0;
                Talents.Add(info);
                TalentById[key] = info;
                RegisteredSkills.Add(key);
                if (!independent) CustomSkillCarrier[key] = carrier;
            }
        }

        /// <summary>独立技能使用配置等级，借用技能使用原版上限。</summary>
        public static int CustomSkillMaxLevel(CustomSkillDef def)
        {
            if (def == null) return 1;
            TalentInfo info;
            if (CustomSkillCarrier.TryGetValue(CustomSkillKey(def.id), out info) && info != null) return Mathf.Max(1, info.MaxLevel);
            // 4.29.40：独立技能与登记上限一致（1..30）；以前这里不 clamp，界面能拉到 999 级。
            return Mathf.Clamp(def.maxLevel, 1, 30);
        }

        /// <summary>把这一侧所有自制技能在各自等级下的数值叠加进 delta（19 项，顺序同 EquipDeltaNames）。</summary>
        public static void AddCustomSkillEffect(FighterBuild build, int[] delta)
        {
            if (delta == null) return;
            foreach (var skill in ActiveCustomSkills(build))
            {
                AddCustomDelta(skill.Key.perLevel, skill.Value, delta);
                AddCustomCurveDelta(skill.Key.curves, skill.Value, CustomSkillMaxLevel(skill.Key), delta);
                if (skill.Value >= CustomSkillMaxLevel(skill.Key))
                    AddCustomDelta(skill.Key.atMaxStats, 1, delta);
            }
        }

        public static string CustomSkillSummaryText(string key, int level)
        {
            var def = GetCustomSkill(key);
            if (def == null) return "";
            var parts = new List<string>();
            TalentInfo carrier;
            if (CustomSkillCarrier.TryGetValue(CustomSkillKey(def.id), out carrier) && carrier != null)
                parts.Add("战斗里挂的是原版「" + carrier.Name + "」");
            else if (string.IsNullOrWhiteSpace(def.borrow)) parts.Add("独立技能");
            else parts.Add("载体无效，未登记");
            if (def.onLearnSpecials?.Length > 0) parts.Add("习得附带 " + SpecialNameList(def.onLearnSpecials));
            if (!string.IsNullOrWhiteSpace(def.activeAction)) parts.Add("主动招式 · " + MoveLabel(def.activeAction));
            if (!string.IsNullOrEmpty(def.activeAction))
            {
                if (def.staminaCost >= 0) parts.Add("耗气 " + def.staminaCost);
                if (def.moveCooldown > 0) parts.Add("招式冷却 " + def.moveCooldown);
                if (def.Direct)
                {
                    parts.Add((1 + def.extraHits.Count) + " 段，首段 " + def.damageFormula + " · 命中 " + def.hitChance + "% · 暴击 " + def.critChance + "%");
                    if (def.counterAction.Length > 0) parts.Add("克制" + MoveLabel(def.counterAction) + " × " + def.counterPercent + "%");
                    if (def.counterSkill.Length > 0) parts.Add("克制 " + def.counterSkill + " × " + def.counterPercent + "%");
                }
            }
            int max = CustomSkillMaxLevel(def);
            string per = CustomDeltaText(def.perLevel);
            if (per.Length > 0) parts.Add("每级 " + per);
            string curve = CustomCurveText(def.curves);
            if (curve.Length > 0) parts.Add("动态曲线 " + curve);
            string top = CustomDeltaText(def.atMaxStats);
            if (top.Length > 0) parts.Add("满级 " + top);
            if (def.atMaxSpecials != null && def.atMaxSpecials.Length > 0)
                parts.Add("满级给 " + SpecialNameList(def.atMaxSpecials));
            if (def.atMaxTalents?.Length > 0) parts.Add("满级赠技 " + TalentNameList(def.atMaxTalents));
            if (def.atLevelTalents?.Count > 0) parts.Add("逐级赠技 " + LevelTalentText(def.atLevelTalents));
            if (def.rules != null && def.rules.Length > 0) parts.Add("战斗规则 " + def.rules.Length + " 条");
            // 4.29.40：parts 里始终先放了载体状态，原来的 Count==0 分支永远走不到；改成没有附加效果时补一句说明。
            bool hasEffect = def.command.slot.Length > 0 || (def.onLearnSpecials?.Length ?? 0) > 0 || !string.IsNullOrWhiteSpace(def.activeAction) || per.Length > 0 || curve.Length > 0 || top.Length > 0
                || (def.atMaxSpecials?.Length ?? 0) > 0 || (def.atMaxTalents?.Length ?? 0) > 0
                || (def.atLevelTalents?.Count ?? 0) > 0 || (def.rules?.Length ?? 0) > 0;
            if (!hasEffect) parts.Add("（没有数值效果）");
            if (level <= 0) return "（还没学，最多 " + max + " 级）" + string.Join("　", parts);
            return string.Join("　", parts);
        }

        // ------------------------------------------------------------------
        //  4.29.29：自制装备 —— 复用武学的字段（id / name / desc / type / maxLevel / perLevel / atMaxStats）
        // ------------------------------------------------------------------

        public const string CustomEquipPrefix = "@equip:";
        public static readonly List<CustomEquipDef> CustomEquips = new List<CustomEquipDef>();
        private static readonly Dictionary<string, CustomEquipDef> CustomEquipByKey = new Dictionary<string, CustomEquipDef>();

        public static string CustomEquipKey(string id) { return CustomEquipPrefix + (id ?? "").Trim(); }

        public static bool IsCustomEquip(string key)
        {
            return !string.IsNullOrEmpty(key) && key.StartsWith(CustomEquipPrefix, StringComparison.Ordinal);
        }

        public static CustomEquipDef GetCustomEquip(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            CustomEquipDef def;
            return CustomEquipByKey.TryGetValue(key.Trim(), out def) ? def : null;
        }

        /// <summary>把自制装备塞进装备目录：列表、勾选、存档都不用改。Data = null，游戏自己的装备曲线会被跳过。</summary>
        internal static readonly string[] EquipSlotNames = { "防具", "武器", "平射", "抛射", "陷阱", "制毒", "炼丹" };
        private static readonly UpgradeItemType[] EquipSlots = {
            UpgradeItemType.防具, UpgradeItemType.武器, UpgradeItemType.平射, UpgradeItemType.拋射,
            UpgradeItemType.陷阱, UpgradeItemType.毒術, UpgradeItemType.煉丹
        };
        internal static int EquipSlotIndex(string slot)
        {
            slot = (slot ?? "").Trim();
            if (slot.Length == 0) return 0;
            for (int i = 0; i < EquipSlots.Length; i++)
                if (slot == EquipSlotNames[i] || slot == EquipSlots[i].ToString()) return i;
            return -1;
        }

        public static void AppendCustomEquips()
        {
            for (int i = Equips.Count - 1; i >= 0; i--)
            {
                if (Equips[i] != null && IsCustomEquip(Equips[i].Key)) Equips.RemoveAt(i);
            }
            CustomEquipByKey.Clear();
            PurgeCustomCatalog(2);
            for (int i = 0; i < CustomEquips.Count; i++)
            {
                var def = CustomEquips[i];
                if (def == null) continue;
                string key = CustomEquipKey(def.id);
                int slot = Mathf.Max(0, EquipSlotIndex(def.slot));
                var info = new EquipInfo
                {
                    Data = null,          // 没有原版资产：ApplyEquips 会跳过，数值由 CustomEquipDelta 补
                    Key = key,
                    Name = string.IsNullOrEmpty(def.name) ? def.id : def.name,
                    Desc = string.IsNullOrEmpty(def.desc) ? "自制装备" : def.desc,
                    TypeName = EquipSlotNames[slot] + (string.IsNullOrEmpty(def.type) || def.type == EquipSlotNames[slot] ? "" : "·" + def.type),
                    Type = EquipSlots[slot],
                    MaxLevel = Mathf.Max(1, def.maxLevel),
                };
                Equips.Add(info);
                EquipByKey[key] = info;
                CustomEquipByKey[key] = def;
            }
        }

        /// <summary>这一侧所有自制装备在各自等级下的数值增量（19 项，顺序同 EquipDeltaNames）。</summary>
        public static int[] CustomEquipDelta(FighterBuild build)
        {
            var delta = new int[EquipDeltaNames.Length];
            if (build == null || build.Equips == null || build.Equips.Count == 0) return delta;
            foreach (var kv in build.Equips)
            {
                var def = GetCustomEquip(kv.Key);
                if (def == null) continue;
                int max = Mathf.Max(1, def.maxLevel);
                int level = Mathf.Clamp(kv.Value, 0, max);
                if (level <= 0) continue;
                AddCustomDelta(def.perLevel, level, delta);
                AddCustomCurveDelta(def.curves, level, max, delta);
                if (level >= max) AddCustomDelta(def.atMaxStats, 1, delta);
            }
            return delta;
        }

        /// <summary>装备列表那一行的说明。</summary>
        public static string CustomEquipText(string key, int level)
        {
            var def = GetCustomEquip(key);
            if (def == null) return "";
            int max = Mathf.Max(1, def.maxLevel);
            int lv = Mathf.Clamp(level, 0, max);
            var parts = new List<string>();
            string per = CustomDeltaText(def.perLevel);
            if (per.Length > 0) parts.Add("每级 " + per);
            string curve = CustomCurveText(def.curves);
            if (curve.Length > 0) parts.Add("动态曲线 " + curve);
            string top = CustomDeltaText(def.atMaxStats);
            if (top.Length > 0) parts.Add("满级 " + top);
            if (def.atMaxSpecials?.Length > 0) parts.Add("满级词条 " + SpecialNameList(def.atMaxSpecials));
            if (def.atMaxTalents?.Length > 0) parts.Add("满级技能 " + TalentNameList(def.atMaxTalents));
            if (def.atLevelTalents?.Count > 0) parts.Add("逐级技能 " + LevelTalentText(def.atLevelTalents));
            if (parts.Count == 0) return "";
            if (lv <= 0) return "（还没穿）" + string.Join("　", parts);
            return string.Join("　", parts);
        }

        public static bool CustomContentLoaded { get; private set; }

        /// <summary>4.29.19：配置文件最后一次被读入时的时间戳，用来判断玩家有没有改过文件。</summary>
        private static DateTime _customStamp = DateTime.MinValue;
        private static float _customNextCheck;
        // 上一次成功载入的文件原文，仅在写回前比较，避免覆盖外部编辑或解析失败的文件。
        private static string _customSourceText;
        private static string _customSourcePath;
        /// <summary>4.29.20：报告里那行「文件 N 字；读到 M 条定义」，出问题时一眼看出到底读到没有。</summary>
        private static string _customInfo = "";
        public static uint SavedCustomHash { get; private set; }
        public static bool CustomEdited => CustomVersion > 0 && CustomFingerprint() != SavedCustomHash;
        public static int UnregisteredSkills => Mathf.Max(0, CustomSkills.Count - RegisteredSkills.Count);
        public static int CustomVersion { get; private set; }

        public static string CustomKey(string id)
        {
            return CustomPrefix + (id ?? "").Trim();
        }

        public static bool IsCustomKey(string key)
        {
            if (string.IsNullOrEmpty(key) || key[0] != CustomPrefix[0]) return false;
            // 4.29.26：@sup: / @book: / @skill: 也以 @ 开头，但它们各有自己的目录，不能当自制词条处理。
            return !IsCustomSupport(key) && !IsCustomBook(key) && !IsCustomSkill(key) && !IsCustomEquip(key);
        }

        public static CustomSpecialDef GetCustomSpecial(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            CustomSpecialDef def;
            return CustomSpecialByKey.TryGetValue(key.Trim(), out def) ? def : null;
        }

        /// <summary>把自定义词条塞进词条目录（临时列表），这样列表界面、存档、条件触发器都不用改。</summary>
        public static void AppendCustomSpecials()
        {
            // 4.29.19：先清掉上一次塞进去的自定义条目，改完 JSON 热重载时不会重复、也不会残留已删掉的词条。
            for (int i = Specials.Count - 1; i >= 0; i--)
            {
                if (Specials[i] != null && IsCustomKey(Specials[i].Key)) Specials.RemoveAt(i);
            }
            if (CustomSpecials.Count == 0) return;
            for (int i = 0; i < CustomSpecials.Count; i++)
            {
                var def = CustomSpecials[i];
                if (def == null) continue;
                string key = CustomKey(def.id);
                bool dup = false;
                for (int k = 0; k < Specials.Count; k++)
                {
                    if (Specials[k] != null && Specials[k].Key == key) { dup = true; break; }
                }
                if (dup) continue;
                string name = string.IsNullOrEmpty(def.name) ? def.id : def.name;
                string desc = string.IsNullOrEmpty(def.desc) ? ("自定义词条：" + name) : def.desc;
                Specials.Add(new SpecialInfo
                {
                    Key = key,
                    Name = name,
                    Desc = desc,
                    Repeatable = def.copies > 1
                });
            }
        }

        /// <summary>启动时读一次自定义内容；文件不存在就写一份带示例的模板。</summary>
        public static void LoadCustomContent()
        {
            _customSourceText = null;
            _customSourcePath = null;
            CustomContentLoaded = true;
            string path = Plugin.CustomContentPath;
            if (string.IsNullOrEmpty(path)) return;
            TouchStamp(path);
            var warns = new List<string>();
            try
            {
                if (!File.Exists(path))
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(path, TemplateText(), new UTF8Encoding(false));
                    Plugin.Log.LogInfo("[custom] 已生成模板文件 " + path + "（首次生成的模板当场读入，不用重启游戏）");
                }
                string text = File.ReadAllText(path);
                if (string.IsNullOrEmpty(text) || text.Trim().Length == 0)
                {
                    warns.Add("配置文件是空的，没有可用的自定义词条。");
                    WriteReport(warns, 0);
                    return;
                }
                object root;
                string jerr;
                if (!JsonLite.TryParse(text, out root, out jerr))
                {
                    warns.Add("JSON 语法错误：" + jerr);
                    Plugin.Log.LogError("[custom] JSON 解析失败: " + jerr);
                    _customInfo = "文件 " + text.Length + " 字，JSON 语法错误";
                    WriteReport(warns, 0);
                    return;
                }
                var map = JsonLite.Object(root);
                if (map == null)
                {
                    warns.Add("配置文件的根节点必须是一个 { } 对象，现在读到的是「" + JsonLite.Describe(root) + "」。");
                    _customInfo = "文件 " + text.Length + " 字，根节点不是对象";
                    WriteReport(warns, 0);
                    return;
                }
                foreach (string section in new[] { "specials", "books", "supports", "skills", "equips" })
                {
                    if (map.ContainsKey(section) && JsonLite.Array(map[section]) == null)
                    {
                        warns.Add(section + " 必须是数组。本次未载入，请修正后重试。");
                        _customInfo = section + " 类型错误，保留上次载入内容";
                        WriteReport(warns, CustomSpecials.Count, CustomBooks.Count, CustomSupports.Count, CustomSkills.Count, CustomEquips.Count);
                        return;
                    }
                }
                // 旧格式补空段也要在成功解析之后进行，避免改写玩家尚未保存完整的 JSON。
                text = EnsureSections(path, text, warns);
                object reparsed;
                string rerr;
                if (JsonLite.TryParse(text, out reparsed, out rerr) && JsonLite.Object(reparsed) != null)
                {
                    map = JsonLite.Object(reparsed);
                    text = EnsureTutorialExamples(path, text, map, warns);
                }
                // 4.29.31：确认 JSON 能读通之后再清空内存里的旧内容。
                // 以前一进函数就 Clear，语法写错时内存全空、游戏里词条消失，玩家再点一次「保存」就把空列表写回磁盘。
                CustomSpecials.Clear();
                CustomSpecialByKey.Clear();
                CustomBooks.Clear();
                CustomBookByKey.Clear();
                CustomSupports.Clear();
                CustomSupportByKey.Clear();
                CustomSkills.Clear();
                CustomSkillByKey.Clear();
                RegisteredSkills.Clear();
                CustomSkillCarrier.Clear();
                CustomEquips.Clear();
                CustomEquipByKey.Clear();
                int schema = JsonLite.IntVal(JsonLite.Get(map, "schema"), 0);
                if (schema != 0 && schema != 1)
                    warns.Add("schema = " + schema + "，本版本只认 1，仍按 1 读取。");
                var defs = JsonLite.Array(JsonLite.Get(map, "specials"));
                if (defs == null)
                    warns.Add("没有读到 specials 数组：检查是不是写成了 \"specials\": [ { … } ]。");
                int ok = 0;
                int seen = defs == null ? 0 : defs.Count;
                for (int i = 0; i < seen; i++)
                {
                    var def = ToSpecialDef(defs[i], i, warns);
                    if (def != null && Normalize(def, i, warns)) ok++;
                }
                var bdefs = JsonLite.Array(JsonLite.Get(map, "books"));
                int okBooks = 0;
                int bseen = bdefs == null ? 0 : bdefs.Count;
                for (int i = 0; i < bseen; i++)
                {
                    var bd = ToBookDef(bdefs[i], i, warns);
                    if (bd != null && NormalizeBook(bd, i, warns)) okBooks++;
                }
                // 4.29.25（P4）：自制助战与自制词条共用同一套定义形状（baseEffects + steps），只是登记到助战目录。
                var sdefs = JsonLite.Array(JsonLite.Get(map, "supports"));
                int okSup = 0;
                int sseen = sdefs == null ? 0 : sdefs.Count;
                for (int i = 0; i < sseen; i++)
                {
                    var sd = ToSpecialDef(sdefs[i], i, warns);
                    if (sd != null && Normalize(sd, i, warns, CustomSupports, CustomSupportByKey, CustomSupportPrefix, "助战")) okSup++;
                }
                // 4.29.26（P5）：自制技能形状同自制武学，多一个 borrow（借哪条原版技能当载体）。
                var kdefs = JsonLite.Array(JsonLite.Get(map, "skills"));
                int okSkills = 0;
                int kseen = kdefs == null ? 0 : kdefs.Count;
                for (int i = 0; i < kseen; i++)
                {
                    var kd = ToSkillDef(kdefs[i], i, warns);
                    if (kd != null && NormalizeSkill(kd, i, warns)) okSkills++;
                }
                // 4.29.29：自制装备形状同自制武学。
                var edefs = JsonLite.Array(JsonLite.Get(map, "equips"));
                int okEquips = 0;
                int eseen = edefs == null ? 0 : edefs.Count;
                for (int i = 0; i < eseen; i++)
                {
                    var ed = ToEquipDef(edefs[i], i, warns);
                    if (ed != null && NormalizeEquip(ed, i, warns)) okEquips++;
                }
                // 4.29.33：五类定义都读完了，再统一检查「满级送词条 / 满级学技能」引用的 key。
                ValidateCustomRefs(warns);
                _customInfo = "文件 " + text.Length + " 字；读到 " + seen + " 条词条、" + bseen + " 条武学、" + sseen + " 条助战、" + kseen + " 条技能、" + eseen + " 条装备定义";
                // 4.29.28：早期版本自动写进配置的示例（sample_*）现在全部清掉，示范改用游戏自带内容。
                _customSourceText = text;
                _customSourcePath = path;
                int pruned = PruneSamples();
                if (pruned > 0)
                {
                    warns.Add("已移除早期版本塞进来的示例内容 " + pruned + " 条（id 以 sample_ 开头），示范改用游戏自带内容。");
                    string perr;
                    if (SaveCustomContentRaw(out perr))
                        Plugin.Log.LogInfo("[custom] 已从配置里移除示例内容 " + pruned + " 条");
                    else
                        Plugin.Log.LogWarning("[custom] 清理示例后写回失败: " + perr);
                }
                AppendCustomSpecials();
                AppendCustomBooks();
                AppendCustomSupports();
                AppendCustomSkills();
                AppendCustomEquips();
                // 4.29.28：用目录里的真实条数报数（清理示例后 ok / okBooks 这些会偏大）。
                WriteReport(warns, CustomSpecials.Count, CustomBooks.Count, CustomSupports.Count, CustomSkills.Count, CustomEquips.Count);
                SavedCustomHash = CustomFingerprint();
                CustomVersion++;
                Plugin.Log.LogInfo("[custom] 自定义词条 " + CustomSpecials.Count + " 条、自制武学 " + CustomBooks.Count + " 条、自制助战 " + CustomSupports.Count + " 条、自制技能 " + CustomSkills.Count + " 条、自制装备 " + CustomEquips.Count + " 条（警告 " + warns.Count + " 条）path=" + path);
            }
            catch (Exception e)
            {
                _customSourceText = _customSourcePath = null;
                Plugin.Log.LogError("[custom] 读取自定义内容失败: " + e);
            }
        }

        private static void TouchStamp(string path)
        {
            try { _customStamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue; }
            catch { _customStamp = DateTime.MinValue; }
        }

        /// <summary>
        /// 4.29.19：配置文件被改过就当场重读（1 秒最多查一次），改完 JSON 不用重启游戏。
        /// 返回 true 表示真的重读了，调用方应让自己那层的列表缓存失效。
        /// </summary>
        public static bool ReloadIfChanged()
        {
            string path = Plugin.CustomContentPath;
            if (string.IsNullOrEmpty(path)) return false;
            float now = Time.realtimeSinceStartup;
            if (now < _customNextCheck) return false;
            _customNextCheck = now + 1f;
            DateTime stamp;
            try { stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue; }
            catch { return false; }
            if (stamp == _customStamp || stamp == DateTime.MinValue) return false;
            // 文件变动时保留未保存的游戏内草稿，玩家可以先导出再手动重读。
            if (CustomEdited) return false;
            int previous = CustomVersion;
            LoadCustomContent();
            return previous != CustomVersion;
        }

        private static bool Normalize(CustomSpecialDef def, int index, List<string> warns,
            List<CustomSpecialDef> into = null, Dictionary<string, CustomSpecialDef> indexMap = null, string keyPrefix = null, string kind = "")
        {
            string tag = (string.IsNullOrEmpty(kind) ? "第 " : kind + "第 ") + (index + 1) + " 条";
            string id = (def.id ?? "").Trim();
            if (id.Length == 0) { warns.Add(tag + "没有写 id，已跳过。"); return false; }
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (char.IsWhiteSpace(c) || c == '|' || c == '\r' || c == '\n' || c == '@')
                { warns.Add(tag + "的 id「" + id + "」含空格、竖线、换行或 @，已跳过。"); return false; }
            }
            if (id.Length > 40) warns.Add(tag + "的 id 超过 40 字，存档里可能太长。");
            var list = into ?? CustomSpecials;
            var map = indexMap ?? CustomSpecialByKey;
            string key = (keyPrefix ?? CustomPrefix) + id;
            if (map.ContainsKey(key)) { warns.Add(tag + "的 id「" + id + "」和前面的重复，已跳过。"); return false; }
            def.id = id;
            if (string.IsNullOrEmpty(def.name)) def.name = id;
            def.avatar = (def.avatar ?? "").Trim();
            def.copies = Mathf.Clamp(def.copies <= 0 ? 1 : def.copies, 1, 9);
            def.rounds = Mathf.Clamp(def.rounds, 0, 99);
            if (def.baseEffects == null) def.baseEffects = new string[0];
            if (def.steps == null) def.steps = new CustomStep[0];
            if (def.steps.Length == 0 && def.baseEffects.Length == 0 && def.command.slot.Length == 0 && def.command.move.Length == 0)
            {
                warns.Add(tag + "（" + id + "）既没有 steps 也没有 baseEffects，挂上去不会有任何效果。");
            }
            for (int i = 0; i < def.baseEffects.Length; i++)
            {
                string b = (def.baseEffects[i] ?? "").Trim();
                if (b.Length == 0) { warns.Add(tag + "的 baseEffects 第 " + (i + 1) + " 项是空的，已忽略。"); continue; }
                if (IsCustomKey(b)) warns.Add(tag + "的 baseEffects 里不能引用别的自定义词条（" + b + "），已忽略。");
                def.baseEffects[i] = b;
            }
            for (int i = 0; i < def.steps.Length; i++)
            {
                var st = def.steps[i];
                if (st == null) { warns.Add(tag + "的 steps 第 " + (i + 1) + " 项是 null，已忽略。"); continue; }
                string when = (st.when ?? "add").Trim().ToLowerInvariant();
                if (when == "add" || when == "round" || when == "hurt" || when == "hit" || when == "kill" || when == "end") st.when = when;
                else { warns.Add(tag + "的 steps 第 " + (i + 1) + " 项 when=「" + st.when + "」不认识（只认 add / round / hurt / hit / kill / end），按 add 处理。"); st.when = "add"; }
                string op = (st.op ?? "stat").Trim().ToLowerInvariant();
                if (op != "stat" && op != "heal" && op != "stamina" && op != "damage" && op != "effect")
                { warns.Add(tag + "的 steps 第 " + (i + 1) + " 项 op=「" + st.op + "」不认识（只认 stat / heal / stamina / damage / effect），按 stat 处理。"); op = "stat"; }
                st.op = op;
                string target = (st.target ?? "self").Trim().ToLowerInvariant();
                if (target != "self" && target != "foe") { warns.Add(tag + "的 steps 第 " + (i + 1) + " 项 target 只认 self / foe，按 self 处理。"); target = "self"; }
                st.target = target;
                if (st.every <= 0) st.every = 1;
                if (op == "stat")
                {
                    string k = (st.key ?? "").Trim().ToLowerInvariant();
                    if (StepIndex(k) < 0)
                        warns.Add(tag + "的 steps 第 " + (i + 1) + " 项数值键「" + st.key + "」不认识（可用 " + string.Join(" / ", CustomStatKeys) + "）。");
                    st.key = k;
                }
                else if (op == "effect")
                {
                    string k = (st.key ?? "").Trim();
                    if (k.Length == 0) warns.Add(tag + "的 steps 第 " + (i + 1) + " 项 op=effect 但没写 key（要填游戏原有词条 key，例如 C301）。");
                    st.key = k;
                }
                // 4.29.31：只有 op=stat 才按属性折算，别的 op 写了 from 也白写，这里明确清掉并提示。
                string fromKey = (st.from ?? "").Trim().ToLowerInvariant();
                if (fromKey.Length > 0 && op != "stat")
                {
                    warns.Add(tag + "的 steps 第 " + (i + 1) + " 项 op=" + op + " 不会按属性折算，from 已清空。");
                    fromKey = "";
                }
                else if (fromKey.Length > 0 && StepIndex(fromKey) < 0)
                {
                    warns.Add(tag + "的 steps 第 " + (i + 1) + " 项折算依据「" + st.from + "」不认识（只认数值键），已清空。");
                    fromKey = "";
                }
                st.from = fromKey;
                st.duration = Mathf.Max(0, st.duration);
                // 4.29.54：词条 / 助战步骤也支持 chance。旧配置省略时由解析器填 100，
                // 显式写 0 会稳定跳过，不再把字段当成只供技能规则使用的摆设。
                st.chance = Mathf.Clamp(st.chance, 0, 100);
                st.cooldown = SkillRuleCore.ClampCooldown(st.cooldown);
                if (st.ratio == 0) st.ratio = 100;
            }
            list.Add(def);
            map[key] = def;
            return true;
        }

        /// <summary>4.29.20：把 JSON 里的一条定义映射成 CustomSpecialDef（不再依赖 JsonUtility）。</summary>
        private static CustomSpecialDef ToSpecialDef(object node, int index, List<string> warns)
        {
            string tag = "第 " + (index + 1) + " 条";
            var map = JsonLite.Object(node);
            if (map == null)
            {
                warns.Add(tag + "不是 { } 对象（读到" + JsonLite.Describe(node) + "），已跳过。");
                return null;
            }
            var def = new CustomSpecialDef();
            def.id = JsonLite.Text(JsonLite.Get(map, "id")) ?? "";
            def.name = JsonLite.Text(JsonLite.Get(map, "name")) ?? "";
            def.desc = JsonLite.Text(JsonLite.Get(map, "desc")) ?? "";
            def.copies = JsonLite.IntVal(JsonLite.Get(map, "copies"), 1);
            def.rounds = JsonLite.IntVal(JsonLite.Get(map, "rounds"), 0);
            def.trigger = JsonLite.Text(JsonLite.Get(map, "trigger")) ?? "";
            def.expire = JsonLite.Text(JsonLite.Get(map, "expire")) ?? "";
            def.avatar = JsonLite.Text(JsonLite.Get(map, "avatar")) ?? "";
            def.command = ReadCommand(map, tag, warns);
            def.baseEffects = JsonLite.TextArray(JsonLite.Get(map, "baseEffects"));
            def.steps = ParseSteps(JsonLite.Get(map, "steps"), tag, warns, "steps");
            return def;
        }

        // 4.29.44：旧词条 steps 与技能 rules 共用同一套 JSON 结构，避免两处字段漂移。
        private static CustomStep[] ParseSteps(object raw, string tag, List<string> warns, string field)
        {
            var steps = JsonLite.Array(raw);
            if (steps == null) return new CustomStep[0];
            var list = new List<CustomStep>();
            for (int i = 0; i < steps.Count; i++)
            {
                var sm = JsonLite.Object(steps[i]);
                if (sm == null)
                {
                    warns.Add(tag + "的 " + field + " 第 " + (i + 1) + " 项不是 { } 对象（读到" + JsonLite.Describe(steps[i]) + "），已跳过。");
                    continue;
                }
                var st = new CustomStep();
                st.when = JsonLite.Text(JsonLite.Get(sm, "when")) ?? "add";
                st.every = JsonLite.IntVal(JsonLite.Get(sm, "every"), 1);
                st.op = JsonLite.Text(JsonLite.Get(sm, "op")) ?? "stat";
                st.target = JsonLite.Text(JsonLite.Get(sm, "target")) ?? "self";
                st.key = JsonLite.Text(JsonLite.Get(sm, "key")) ?? "";
                st.value = JsonLite.IntVal(JsonLite.Get(sm, "value"), 0);
                st.pct = JsonLite.IntVal(JsonLite.Get(sm, "pct"), 0);
                st.from = JsonLite.Text(JsonLite.Get(sm, "from")) ?? "";
                st.ratio = JsonLite.IntVal(JsonLite.Get(sm, "ratio"), 100);
                st.duration = JsonLite.IntVal(JsonLite.Get(sm, "duration"), 0);
                st.cond = JsonLite.Text(JsonLite.Get(sm, "cond")) ?? "";
                st.chance = JsonLite.IntVal(JsonLite.Get(sm, "chance"), 100);
                st.cooldown = JsonLite.IntVal(JsonLite.Get(sm, "cooldown"), 0);
                list.Add(st);
            }
            return list.ToArray();
        }

        // ------------------------------------------------------------------
        //  4.29.21：自制武学（P2 第一期）——列表 / 数值 / 满级词条
        // ------------------------------------------------------------------


        /// <summary>4.29.31：从目录字典里删掉所有自制条目（Append 系列随后会把还活着的重新加回去）。
        /// 以前只删列表不动字典，删掉的技能 / 武学 / 助战 / 装备在字典里留着旧对象，
        /// 战斗里 GetTalent 之类照样取得到，「删除」看起来生效、实际还在挂效果。</summary>
        /// <param name="kind">0 = 助战，1 = 技能，2 = 装备，3 = 武学。</param>
        private static void PurgeCustomCatalog(int kind)
        {
            var dead = new List<string>();
            if (kind == 0)
            {
                foreach (var kv in SupportByKey) if (IsCustomSupport(kv.Key)) dead.Add(kv.Key);
                for (int i = 0; i < dead.Count; i++) SupportByKey.Remove(dead[i]);
            }
            else if (kind == 1)
            {
                foreach (var kv in TalentById) if (IsCustomSkill(kv.Key)) dead.Add(kv.Key);
                for (int i = 0; i < dead.Count; i++) TalentById.Remove(dead[i]);
            }
            else if (kind == 2)
            {
                foreach (var kv in EquipByKey) if (IsCustomEquip(kv.Key)) dead.Add(kv.Key);
                for (int i = 0; i < dead.Count; i++) EquipByKey.Remove(dead[i]);
            }
            else
            {
                foreach (var kv in BookById) if (IsCustomBook(kv.Key)) dead.Add(kv.Key);
                for (int i = 0; i < dead.Count; i++) BookById.Remove(dead[i]);
            }
        }

        public static string CustomBookKey(string id) { return CustomBookPrefix + (id ?? "").Trim(); }

        public static bool IsCustomBook(string key)
        {
            return !string.IsNullOrEmpty(key) && key.StartsWith(CustomBookPrefix, StringComparison.Ordinal);
        }

        public static CustomBookDef GetCustomBook(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            CustomBookDef def;
            return CustomBookByKey.TryGetValue(key.Trim(), out def) ? def : null;
        }

        /// <summary>把自制武学塞进武学目录：列表、存档、等级加减都不需要改。</summary>
        public static void AppendCustomBooks()
        {
            for (int i = Books.Count - 1; i >= 0; i--)
            {
                if (Books[i] != null && IsCustomBook(Books[i].Id)) Books.RemoveAt(i);
            }
            CustomBookByKey.Clear();
            PurgeCustomCatalog(3);
            for (int i = 0; i < CustomBooks.Count; i++)
            {
                var def = CustomBooks[i];
                if (def == null) continue;
                string key = CustomBookKey(def.id);
                var info = new BookInfo();
                info.Book = null;            // 没有原版资产：ApplyBooks 会跳过它，数值由 AddCustomBookEffect 补
                info.Id = key;
                info.Name = string.IsNullOrEmpty(def.name) ? def.id : def.name;
                info.Type = string.IsNullOrEmpty(def.type) ? "自制" : def.type;
                info.MaxLevel = Mathf.Max(1, def.maxLevel);
                info.Levels = null;
                info.GrantedTalents = new List<string>();
                Books.Add(info);
                BookById[key] = info;
                CustomBookByKey[key] = def;
            }
        }

        /// <summary>把这一侧所有自制武学在各自等级下的数值叠加进 delta（19 项，顺序同 EquipDeltaNames）。</summary>
        public static void AddCustomBookEffect(FighterBuild build, int[] delta)
        {
            if (build == null || build.Books == null || build.Books.Count == 0 || delta == null) return;
            foreach (var kv in build.Books)
            {
                var def = GetCustomBook(kv.Key);
                if (def == null) continue;
                int max = Mathf.Max(1, def.maxLevel);
                int level = Mathf.Clamp(kv.Value, 0, max);
                if (level <= 0) continue;
                AddCustomDelta(def.perLevel, level, delta);
                AddCustomCurveDelta(def.curves, level, max, delta);
                if (level >= max) AddCustomDelta(def.atMaxStats, 1, delta);
            }
        }

        private static void AddCustomDelta(Dictionary<string, int> map, int times, int[] delta)
        {
            if (map == null || map.Count == 0 || delta == null || times == 0) return;
            foreach (var kv in map)
            {
                int idx = OverrideIndex(kv.Key);
                if (idx < 0 || idx >= delta.Length) continue;
                delta[idx] += kv.Value * times;
            }
        }

        private static int CurveGain(int[] values, int level)
        {
            return values == null || values.Length == 0 || level <= 0 ? 0
                : values[Math.Min(level, values.Length - 1)] - values[0];
        }

        private static void AddCustomCurveDelta(Dictionary<string, int[]> curves, int level, int maxLevel, int[] delta)
        {
            if (curves == null || curves.Count == 0 || delta == null || level <= 0) return;
            foreach (var kv in curves)
            {
                int idx = OverrideIndex(kv.Key);
                if (idx < 0 || idx >= delta.Length || kv.Value == null || kv.Value.Length == 0) continue;
                delta[idx] += CurveGain(kv.Value, Math.Min(level, maxLevel));
            }
        }

        /// <summary>界面那一行的说明：每级加什么、满级额外给什么。</summary>
        public static string CustomBookSummaryText(string key, int level)
        {
            var def = GetCustomBook(key);
            if (def == null) return "";
            int max = Mathf.Max(1, def.maxLevel);
            int lv = Mathf.Clamp(level, 0, max);
            var parts = new List<string>();
            string per = CustomDeltaText(def.perLevel);
            if (per.Length > 0) parts.Add("每级 " + per);
            string curve = CustomCurveText(def.curves);
            if (curve.Length > 0) parts.Add("动态曲线 " + curve);
            string top = CustomDeltaText(def.atMaxStats);
            if (top.Length > 0) parts.Add("满级 " + top);
            if (def.atMaxSpecials != null && def.atMaxSpecials.Length > 0)
                parts.Add("满级给 " + SpecialNameList(def.atMaxSpecials));
            if (def.atMaxTalents != null && def.atMaxTalents.Length > 0)
                parts.Add("满级学 " + TalentNameList(def.atMaxTalents));
            if (parts.Count == 0) return "（这条武学没有数值效果）";
            if (lv <= 0) return "（还没学）" + string.Join("　", parts);
            return string.Join("　", parts);
        }

        private static string CustomDeltaText(Dictionary<string, int> map)
        {
            if (map == null || map.Count == 0) return "";
            var sb = new StringBuilder();
            foreach (var kv in map)
            {
                if (sb.Length > 0) sb.Append('、');
                sb.Append(StatDisplayName(kv.Key)).Append(kv.Value >= 0 ? "+" : "").Append(kv.Value);
            }
            return sb.ToString();
        }

        private static string CustomCurveText(Dictionary<string, int[]> curves)
        {
            if (curves == null || curves.Count == 0) return "";
            var parts = new List<string>();
            foreach (var kv in curves.OrderBy(x => x.Key, StringComparer.Ordinal))
                if (kv.Value != null && kv.Value.Length > 0)
                    parts.Add(StatDisplayName(kv.Key) + "[" + string.Join(",", kv.Value) + "]");
            return string.Join("、", parts);
        }

        private static string LevelTalentText(Dictionary<int, string[]> levels)
        {
            if (levels == null || levels.Count == 0) return "";
            var parts = new List<string>();
            foreach (var kv in levels.OrderBy(x => x.Key))
            {
                string names = TalentNameList(kv.Value);
                if (!string.IsNullOrEmpty(names)) parts.Add("Lv" + kv.Key + " " + names);
            }
            return string.Join("；", parts);
        }

        /// <summary>4.29.21：JSON 里的一条自制武学 → CustomBookDef。</summary>
/// <summary>4.29.33：五类定义都读完之后，统一检查「满级送词条 / 满级学技能」引用的 key 到底存不存在。
        /// 以前是边读边查，可自制技能排在武学后面解析，于是武学引用自制技能会被误报「不是游戏自带的技能 Id」。</summary>
        private static void ValidateCustomRefs(List<string> warns)
        {
            for (int i = 0; i < CustomBooks.Count; i++)
            {
                var d = CustomBooks[i];
                if (d != null)
                {
                    d.atMaxSpecials = CleanSpecialRefs(d.id, d.atMaxSpecials, warns, "books", i + 1, "atMaxSpecials", true);
                    d.atMaxTalents = CleanTalentRefs(d.id, d.atMaxTalents, warns, "books", i + 1, "atMaxTalents");
                    CleanTalentLevels(d.id, d.atLevelTalents, warns, "books", i + 1);
                    CheckAtMaxRefs(d.id, d.atMaxSpecials, d.atMaxTalents, i + 1, "books", warns);
                    CheckLevelTalentRefs(d.id, d.atLevelTalents, i + 1, "books", warns);
                }
            }
            for (int i = 0; i < CustomSkills.Count; i++)
            {
                var d = CustomSkills[i];
                if (d == null) continue;
                d.onLearnSpecials = CleanSpecialRefs(d.id, d.onLearnSpecials, warns, "skills", i + 1, "onLearnSpecials", true);
                d.atMaxSpecials = CleanSpecialRefs(d.id, d.atMaxSpecials, warns, "skills", i + 1, "atMaxSpecials", true);
                d.atMaxTalents = CleanTalentRefs(d.id, d.atMaxTalents, warns, "skills", i + 1, "atMaxTalents");
                CleanTalentLevels(d.id, d.atLevelTalents, warns, "skills", i + 1);
                CheckAtMaxRefs(d.id, d.atMaxSpecials, d.atMaxTalents, i + 1, "skills", warns);
                CheckLevelTalentRefs(d.id, d.atLevelTalents, i + 1, "skills", warns);
                CheckAtMaxRefs(d.id, d.onLearnSpecials, null, i + 1, "skills", warns, "onLearnSpecials");
            }
            for (int i = 0; i < CustomEquips.Count; i++)
            {
                var d = CustomEquips[i];
                if (d != null)
                {
                    d.atMaxSpecials = CleanSpecialRefs(d.id, d.atMaxSpecials, warns, "equips", i + 1, "atMaxSpecials", true);
                    d.atMaxTalents = CleanTalentRefs(d.id, d.atMaxTalents, warns, "equips", i + 1, "atMaxTalents");
                    CleanTalentLevels(d.id, d.atLevelTalents, warns, "equips", i + 1);
                    CheckAtMaxRefs(d.id, d.atMaxSpecials, d.atMaxTalents, i + 1, "equips", warns);
                    CheckLevelTalentRefs(d.id, d.atLevelTalents, i + 1, "equips", warns);
                }
            }
            // baseEffects 是直接交给原版状态系统的引用。坏 key 若继续保留，
            // 战斗中会进入 AddStateEffect，表现为“指令出错”或双方状态不一致。
            for (int i = 0; i < CustomSpecials.Count; i++)
                if (CustomSpecials[i] != null)
                    CustomSpecials[i].baseEffects = CleanBaseEffects(CustomSpecials[i].id, CustomSpecials[i].baseEffects, false, warns, "specials", i + 1);
            for (int i = 0; i < CustomSupports.Count; i++)
                if (CustomSupports[i] != null)
                    CustomSupports[i].baseEffects = CleanBaseEffects(CustomSupports[i].id, CustomSupports[i].baseEffects, true, warns, "supports", i + 1);
            // 4.29.44：技能规则可能引用排在自己后面的技能；等全部技能登记完再检查指向是否有效。
            for (int i = 0; i < CustomSkills.Count; i++)
            {
                var d = CustomSkills[i];
                if (d == null || d.rules == null) continue;
                for (int r = 0; r < d.rules.Length; r++)
                {
                    var st = d.rules[r];
                    if (st == null || st.op != "trigger") continue;
                    string sid = SkillRuleCore.NormalizeSkillId(st.key);
                    if (sid.Length > 0 && !SkillRuleTargetExists(sid))
                        warns.Add("skills 第 " + (i + 1) + " 条（" + d.id + "）的 rules 第 " + (r + 1) + " 项要触发的自制技能「" + sid + "」不存在，id 可能写错。");
                }
            }
        }

        private static string[] CleanBaseEffects(string id, string[] values, bool support, List<string> warns, string section, int no)
        {
            var result = new List<string>();
            foreach (string raw in values ?? new string[0])
            {
                string key = (raw ?? "").Trim();
                if (key.Length == 0) continue;
                // 测试环境或游戏尚未完成资源扫描时目录可能为空。此时保留原文，
                // 等资源目录建立后由运行时的 Resolve* 再做最终检查，避免误删玩家配置。
                bool nativeCatalogReady = support
                    ? SupportByKey.Keys.Any(k => !IsCustomSupport(k))
                    : Specials.Any(s => s != null && !IsCustomKey(s.Key));
                bool valid = !key.StartsWith("@", StringComparison.Ordinal)
                    && (!nativeCatalogReady || (support ? SupportByKey.ContainsKey(key) : GetSpecial(key) != null));
                if (!valid)
                {
                    warns.Add(section + " 第 " + no + " 条（" + id + "）的 baseEffects 引用「" + key + "」不存在，已移除。" );
                    continue;
                }
                if (!result.Contains(key)) result.Add(key);
            }
            return result.ToArray();
        }

        // 只加载过一轮自制定义也会使目录非空。此时不能判定尚未扫描的原版赠技/词条已失效。
        private static bool HasNativeTalents => Talents.Any(t => t != null && !string.IsNullOrEmpty(t.Id) && !IsCustomSkill(t.Id));
        private static bool HasNativeSpecials => Specials.Any(t => t != null && !string.IsNullOrEmpty(t.Key) && !IsCustomKey(t.Key));

        private static string[] CleanSpecialRefs(string id, string[] values, List<string> warns,
            string section, int no, string field, bool allowCustom)
        {
            var result = new List<string>();
            foreach (string raw in values ?? new string[0])
            {
                string key = (raw ?? "").Trim();
                if (key.Length == 0) continue;
                bool valid;
                if (IsCustomKey(key)) valid = allowCustom && GetCustomSpecial(key) != null;
                else valid = !IsCustomSupport(key) && !IsCustomBook(key) && !IsCustomSkill(key) && !IsCustomEquip(key)
                    && (!HasNativeSpecials || GetSpecial(key) != null);
                if (!valid)
                {
                    warns.Add(section + " 第 " + no + " 条（" + id + "）的 " + field + " 引用「" + key + "」不存在，已移除。" );
                    continue;
                }
                if (!result.Contains(key)) result.Add(key);
            }
            return result.ToArray();
        }

        private static string[] CleanTalentRefs(string id, string[] values, List<string> warns,
            string section, int no, string field)
        {
            var result = new List<string>();
            foreach (string raw in values ?? new string[0])
            {
                string key = (raw ?? "").Trim();
                if (key.Length == 0) continue;
                bool valid;
                if (IsCustomSkill(key)) valid = GetCustomSkill(key) != null;
                else valid = !IsCustomKey(key) && !IsCustomSupport(key) && !IsCustomBook(key) && !IsCustomEquip(key)
                    && (!HasNativeTalents || GetTalent(key) != null);
                if (!valid)
                {
                    warns.Add(section + " 第 " + no + " 条（" + id + "）的 " + field + " 引用「" + key + "」不存在，已移除。" );
                    continue;
                }
                if (!result.Contains(key)) result.Add(key);
            }
            return result.ToArray();
        }

        private static void CleanTalentLevels(string id, Dictionary<int, string[]> levels, List<string> warns,
            string section, int no)
        {
            if (levels == null) return;
            var keys = levels.Keys.ToArray();
            foreach (int level in keys)
                levels[level] = CleanTalentRefs(id, levels[level], warns, section, no, "atLevelTalents[" + level + "]");
        }

        // 4.29.44：规则里的技能引用与运行时一样不区分大小写；只有真正的 id 重复才会被 NormalizeSkill 拒绝。
        private static bool SkillRuleTargetExists(string id)
        {
            for (int i = 0; i < CustomSkills.Count; i++)
            {
                var d = CustomSkills[i];
                if (d != null && SkillRuleCore.IsSelfTrigger(d.id, id)) return true;
            }
            return false;
        }

        private static void CheckLevelTalentRefs(string id, Dictionary<int, string[]> levels, int no, string section, List<string> warns)
        {
            if (levels == null) return;
            foreach (var row in levels.OrderBy(x => x.Key))
                CheckAtMaxRefs(id, null, row.Value, no, section, warns, "atLevelTalents[" + row.Key + "]");
        }

        private static void CheckAtMaxRefs(string id, string[] specials, string[] talents, int no, string section, List<string> warns, string field = "atMaxSpecials")
        {
            string tag = section + " 第 " + no + " 条（" + id + "）";
            if (specials != null)
            {
                for (int i = 0; i < specials.Length; i++)
                {
                    string s = (specials[i] ?? "").Trim();
                    if (s.Length == 0) continue;
                    if (IsCustomKey(s))
                    {
                        if (GetCustomSpecial(s) == null)
                            warns.Add(tag + "的 " + field + " 里的「" + s + "」找不到对应的自制词条，战斗里会挂空。");
                        continue;
                    }
                    if (IsCustomSupport(s) || IsCustomBook(s) || IsCustomSkill(s) || IsCustomEquip(s))
                    {
                        warns.Add(tag + "的 " + field + " 里的「" + s + "」不是词条（@sup: / @book: / @skill: / @equip: 不能当词条挂）。");
                        continue;
                    }
                    if (Specials.Count > 0 && GetSpecial(s) == null)
                        warns.Add(tag + "的 " + field + " 里的「" + s + "」游戏里没有这个词条 key，战斗里会挂空。");
                }
            }
            if (talents != null)
            {
                for (int i = 0; i < talents.Length; i++)
                {
                    string s = (talents[i] ?? "").Trim();
                    if (s.Length == 0) continue;
                    if (IsCustomSkill(s))
                    {
                        if (GetCustomSkill(s) == null)
                            warns.Add(tag + "的 " + field + " 里的「" + s + "」找不到对应的自制技能，战斗里学不到。");
                        continue;
                    }
                    if (IsCustomKey(s) || IsCustomSupport(s) || IsCustomBook(s) || IsCustomEquip(s))
                    {
                        warns.Add(tag + "的 " + field + " 里的「" + s + "」不是技能（词条 / 助战 / 武学 / 装备不能当技能学）。");
                        continue;
                    }
                    if (HasNativeTalents && GetTalent(s) == null)
                        warns.Add(tag + "的 " + field + " 里的「" + s + "」不是游戏自带的技能 Id，战斗里学不到（编辑器里挑一条最省事）。");
                }
            }
        }

        private static CustomBookDef ToBookDef(object node, int index, List<string> warns)
        {
            string tag = "books 第 " + (index + 1) + " 条";
            var map = JsonLite.Object(node);
            if (map == null)
            {
                warns.Add(tag + "不是 { } 对象（读到" + JsonLite.Describe(node) + "），已跳过。");
                return null;
            }
            var def = new CustomBookDef();
            def.id = JsonLite.Text(JsonLite.Get(map, "id")) ?? "";
            def.name = JsonLite.Text(JsonLite.Get(map, "name")) ?? "";
            def.desc = JsonLite.Text(JsonLite.Get(map, "desc")) ?? "";
            def.type = JsonLite.Text(JsonLite.Get(map, "type")) ?? "";
            def.maxLevel = JsonLite.IntVal(JsonLite.Get(map, "maxLevel"), 10);
            def.perLevel = ToDeltaMap(JsonLite.Get(map, "perLevel"), tag + "的 perLevel", warns);
            def.curves = ToCurveMap(JsonLite.Get(map, "curves"), tag + "的 curves", warns);
            def.atMaxStats = ToDeltaMap(JsonLite.Get(map, "atMaxStats"), tag + "的 atMaxStats", warns);
            def.atMaxSpecials = JsonLite.TextArray(JsonLite.Get(map, "atMaxSpecials"));
            def.atMaxTalents = JsonLite.TextArray(JsonLite.Get(map, "atMaxTalents"));
            def.atLevelTalents = ToTalentLevels(JsonLite.Get(map, "atLevelTalents"), tag + "的 atLevelTalents", warns);
            return def;
        }

        private static Dictionary<string, int> ToDeltaMap(object node, string tag, List<string> warns)
        {
            var res = new Dictionary<string, int>();
            if (node == null) return res;
            var map = JsonLite.Object(node);
            if (map == null)
            {
                warns.Add(tag + "必须是 { } 对象，例如 { \"str\": 3 }（读到" + JsonLite.Describe(node) + "），已忽略。");
                return res;
            }
            foreach (var kv in map)
            {
                string k = (kv.Key ?? "").Trim().ToLowerInvariant();
                if (k.Length == 0) continue;
                res[k] = JsonLite.IntVal(kv.Value, 0);
            }
            return res;
        }

        private static Dictionary<string, int[]> ToCurveMap(object node, string tag, List<string> warns)
        {
            var res = new Dictionary<string, int[]>();
            if (node == null) return res;
            var map = JsonLite.Object(node);
            if (map == null)
            {
                warns.Add(tag + "必须是 { \"str\": [0, 2, 5] } 对象，已忽略。");
                return res;
            }
            foreach (var kv in map)
            {
                string k = (kv.Key ?? "").Trim().ToLowerInvariant();
                if (k.Length == 0) continue;
                var arr = JsonLite.Array(kv.Value);
                if (OverrideIndex(k) < 0 || arr == null || arr.Count < 2 || arr.Count > 31)
                {
                    warns.Add(tag + "的「" + k + "」须使用基础属性和 2 到 31 个整数，已忽略。");
                    continue;
                }
                var values = new int[arr.Count];
                for (int i = 0; i < arr.Count; i++)
                {
                    if (!(arr[i] is double v) || v < -99999 || v > 99999 || v != Math.Truncate(v))
                    {
                        warns.Add(tag + "的「" + k + "」第 " + i + " 级须填写 -99999 到 99999 的整数，已忽略此曲线。");
                        values = null;
                        break;
                    }
                    values[i] = (int)v;
                }
                if (values != null) res[k] = values;
            }
            return res;
        }

        private static Dictionary<int, string[]> ToTalentLevels(object node, string tag, List<string> warns)
        {
            var res = new Dictionary<int, string[]>();
            if (node == null) return res;
            var map = JsonLite.Object(node);
            if (map == null)
            {
                warns.Add(tag + "必须是 { \"1\": [\"技能Id\"] } 对象，已忽略。");
                return res;
            }
            foreach (var kv in map)
            {
                int level;
                if (!int.TryParse(kv.Key, out level) || level < 1 || level > 30)
                {
                    warns.Add(tag + "的等级键「" + kv.Key + "」必须是 1 到 30 的整数，已忽略。");
                    continue;
                }
                var arr = JsonLite.TextArray(kv.Value) ?? new string[0];
                var clean = new List<string>();
                foreach (var raw in arr)
                {
                    string id = (raw ?? "").Trim();
                    if (id.Length > 0 && !clean.Contains(id)) clean.Add(id);
                }
                if (clean.Count > 0) res[level] = clean.ToArray();
            }
            return res;
        }

        private static bool NormalizeBook(CustomBookDef def, int index, List<string> warns)
        {
            string tag = "books 第 " + (index + 1) + " 条";
            string id = (def.id ?? "").Trim();
            if (id.Length == 0) { warns.Add(tag + "没有写 id，已跳过。"); return false; }
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (char.IsWhiteSpace(c) || c == '|' || c == '@' || c == '\r' || c == '\n')
                { warns.Add(tag + "的 id「" + id + "」含空格、竖线、换行或 @，已跳过。"); return false; }
            }
            if (id.Length > 40) warns.Add(tag + "的 id 超过 40 字，存档里可能太长。");
            string key = CustomBookKey(id);
            if (CustomBookByKey.ContainsKey(key)) { warns.Add(tag + "的 id「" + id + "」和前面的重复，已跳过。"); return false; }
            def.id = id;
            if (string.IsNullOrEmpty(def.name)) def.name = id;
            def.maxLevel = Mathf.Clamp(def.maxLevel <= 0 ? 10 : def.maxLevel, 1, 30);
            if (def.perLevel == null) def.perLevel = new Dictionary<string, int>();
            if (def.atMaxStats == null) def.atMaxStats = new Dictionary<string, int>();
            if (def.atMaxSpecials == null) def.atMaxSpecials = new string[0];
            if (def.atMaxTalents == null) def.atMaxTalents = new string[0];
            if (def.atLevelTalents == null) def.atLevelTalents = new Dictionary<int, string[]>();
            CheckDeltaKeys(def.perLevel, tag + "（" + id + "）的 perLevel", warns);
            CheckDeltaKeys(def.atMaxStats, tag + "（" + id + "）的 atMaxStats", warns);
            for (int i = 0; i < def.atMaxSpecials.Length; i++)
            {
                string s = (def.atMaxSpecials[i] ?? "").Trim();
                if (s.Length == 0) { warns.Add(tag + "的 atMaxSpecials 第 " + (i + 1) + " 项是空的，已忽略。"); continue; }
                def.atMaxSpecials[i] = s;
            }
            // 4.29.30：满级送的技能 —— 存的必须是游戏自带的技能 Id，写错就等于什么都没送
            for (int i = 0; i < def.atMaxTalents.Length; i++)
            {
                string s = (def.atMaxTalents[i] ?? "").Trim();
                if (s.Length == 0) { warns.Add(tag + "的 atMaxTalents 第 " + (i + 1) + " 项是空的，已忽略。"); continue; }
                def.atMaxTalents[i] = s;
                // 4.29.33：引用是否有效放到全部读完之后统一查（ValidateCustomRefs），这里只做去空白。
            }
            if (def.perLevel.Count == 0 && def.curves.Count == 0 && def.atMaxStats.Count == 0 && def.atMaxSpecials.Length == 0 && def.atMaxTalents.Length == 0 && def.atLevelTalents.Count == 0)
                warns.Add(tag + "（" + id + "）没有任何每级 / 满级效果，学会也不会有变化。");
            CustomBooks.Add(def);
            CustomBookByKey[key] = def;
            return true;
        }

        private static void CheckDeltaKeys(Dictionary<string, int> map, string tag, List<string> warns)
        {
            if (map == null || map.Count == 0) return;
            var bad = new List<string>();
            foreach (var kv in map) { if (OverrideIndex(kv.Key) < 0) bad.Add(kv.Key); }
            for (int i = 0; i < bad.Count; i++)
            {
                warns.Add(tag + "里的「" + bad[i] + "」不认识，已忽略（可用 hp / mp / str / sta / dex / training / talk / fate / def / karma / disp / beh / sword / fist / wpn / inner / pres / pares / mental）。");
                map.Remove(bad[i]);
            }
        }

        /// <summary>4.29.26：JSON 里的一条自制技能 → CustomSkillDef（字段同武学 + borrow）。</summary>
        private static CustomSkillDef ToSkillDef(object node, int index, List<string> warns)
        {
            string tag = "skills 第 " + (index + 1) + " 条";
            var map = JsonLite.Object(node);
            if (map == null)
            {
                warns.Add(tag + "不是 { } 对象（读到" + JsonLite.Describe(node) + "），已跳过。");
                return null;
            }
            var def = new CustomSkillDef();
            def.id = JsonLite.Text(JsonLite.Get(map, "id")) ?? "";
            def.name = JsonLite.Text(JsonLite.Get(map, "name")) ?? "";
            def.desc = JsonLite.Text(JsonLite.Get(map, "desc")) ?? "";
            def.type = JsonLite.Text(JsonLite.Get(map, "type")) ?? "";
            def.borrow = JsonLite.Text(JsonLite.Get(map, "borrow")) ?? "";
            def.command = ReadCommand(map, tag, warns);
            def.activeAction = JsonLite.Text(JsonLite.Get(map, "activeAction")) ?? "";
            def.staminaCost = Mathf.Clamp(JsonLite.IntVal(JsonLite.Get(map, "staminaCost"), -1), -1, 99999);
            def.moveCooldown = SkillRuleCore.ClampCooldown(JsonLite.IntVal(JsonLite.Get(map, "moveCooldown"), 0));
            def.hitChance = SkillRuleCore.ClampChance(JsonLite.IntVal(JsonLite.Get(map, "hitChance"), 100));
            def.damageFormula = (JsonLite.Text(JsonLite.Get(map, "damageFormula")) ?? "").Trim();
            def.critChance = SkillRuleCore.ClampChance(JsonLite.IntVal(JsonLite.Get(map, "critChance"), 0));
            def.critPercent = Mathf.Clamp(JsonLite.IntVal(JsonLite.Get(map, "critPercent"), 150), 100, 1000);
            def.counterAction = (JsonLite.Text(JsonLite.Get(map, "counterAction")) ?? "").Trim().ToLowerInvariant();
            if (!MoveKeys.Contains(def.counterAction))
            {
                warns.Add(tag + "的克制动作无效，已忽略。");
                def.counterAction = "";
            }
            def.counterSkill = SkillRuleCore.NormalizeSkillId(JsonLite.Text(JsonLite.Get(map, "counterSkill")));
            def.counterPercent = Mathf.Clamp(JsonLite.IntVal(JsonLite.Get(map, "counterPercent"), 150), 100, 1000);
            var extra = JsonLite.Array(JsonLite.Get(map, "extraHits"));
            if (extra != null)
            {
                if (extra.Count >= CustomSkillDef.MaxHits) warns.Add(tag + "超过 8 段，已截断。");
                foreach (var nodeHit in extra.Take(CustomSkillDef.MaxHits - 1))
                {
                    var row = JsonLite.Object(nodeHit);
                    var part = new CustomSkillDef.ExtraHit {
                        damageFormula = (JsonLite.Text(JsonLite.Get(row, "damageFormula")) ?? "").Trim(),
                        hitChance = SkillRuleCore.ClampChance(JsonLite.IntVal(JsonLite.Get(row, "hitChance"), 100)),
                        critChance = SkillRuleCore.ClampChance(JsonLite.IntVal(JsonLite.Get(row, "critChance"), 0))
                    };
                    if (!MoveFormula.Valid(part.damageFormula)) warns.Add(tag + "第 " + (2 + def.extraHits.Count) + " 段公式无效，招式不可用。");
                    def.extraHits.Add(part);
                }
            }
            def.animation = (JsonLite.Text(JsonLite.Get(map, "animation")) ?? "").Trim().ToLowerInvariant();
            if (!AnimationKeys.Contains(def.animation))
            {
                warns.Add(tag + "的动画无效，改为跟随动作。");
                def.animation = "";
            }
            def.onLearnSpecials = JsonLite.TextArray(JsonLite.Get(map, "onLearnSpecials"));
            def.rules = ParseSteps(JsonLite.Get(map, "rules"), tag, warns, "rules");
            def.maxLevel = JsonLite.IntVal(JsonLite.Get(map, "maxLevel"), 10);
            def.perLevel = ToDeltaMap(JsonLite.Get(map, "perLevel"), tag + "的 perLevel", warns);
            def.curves = ToCurveMap(JsonLite.Get(map, "curves"), tag + "的 curves", warns);
            def.atMaxStats = ToDeltaMap(JsonLite.Get(map, "atMaxStats"), tag + "的 atMaxStats", warns);
            def.atMaxSpecials = JsonLite.TextArray(JsonLite.Get(map, "atMaxSpecials"));
            def.atMaxTalents = JsonLite.TextArray(JsonLite.Get(map, "atMaxTalents"));
            def.atLevelTalents = ToTalentLevels(JsonLite.Get(map, "atLevelTalents"), tag + "的 atLevelTalents", warns);
            return def;
        }

        // 示例随 DLL 分发，用户不需要手工复制 packs。只补缺少的技能，不改同 ID 的作品。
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

        private static bool NormalizeSkill(CustomSkillDef def, int index, List<string> warns)
        {
            string tag = "skills 第 " + (index + 1) + " 条";
            string id = (def.id ?? "").Trim();
            if (id.Length == 0) { warns.Add(tag + "没有写 id，已跳过。"); return false; }
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (char.IsWhiteSpace(c) || c == '|' || c == '@' || c == '\r' || c == '\n')
                { warns.Add(tag + "的 id「" + id + "」含空格、竖线、换行或 @，已跳过。"); return false; }
            }
            if (id.Length > 40) warns.Add(tag + "的 id 超过 40 字，存档里可能太长。");
            string key = CustomSkillKey(id);
            if (CustomSkillByKey.ContainsKey(key)) { warns.Add(tag + "的 id「" + id + "」和前面的重复，已跳过。"); return false; }
            def.id = id;
            if (string.IsNullOrEmpty(def.name)) def.name = id;
            def.borrow = (def.borrow ?? "").Trim();
            def.activeAction = (def.activeAction ?? "").Trim().ToLowerInvariant();
            if (IsCustomSkill(def.borrow))
                warns.Add(tag + "（" + id + "）的 borrow 填的是自制技能，不能拿自制技能当载体，这里会当作不存在。");
            else if (def.borrow.Length > 0 && HasNativeTalents && GetTalent(def.borrow)?.Data == null)
                warns.Add(tag + "（" + id + "）的原版载体不存在，请重新选择。");
            def.maxLevel = Mathf.Clamp(def.maxLevel <= 0 ? 10 : def.maxLevel, 1, 30);
            if (def.perLevel == null) def.perLevel = new Dictionary<string, int>();
            if (def.atMaxStats == null) def.atMaxStats = new Dictionary<string, int>();
            if (def.atMaxSpecials == null) def.atMaxSpecials = new string[0];
            if (def.atMaxTalents == null) def.atMaxTalents = new string[0];
            if (def.atLevelTalents == null) def.atLevelTalents = new Dictionary<int, string[]>();
            CheckDeltaKeys(def.perLevel, tag + "（" + id + "）的 perLevel", warns);
            CheckDeltaKeys(def.atMaxStats, tag + "（" + id + "）的 atMaxStats", warns);
            for (int i = 0; i < def.atMaxSpecials.Length; i++)
            {
                string s = (def.atMaxSpecials[i] ?? "").Trim();
                if (s.Length == 0) { warns.Add(tag + "的 atMaxSpecials 第 " + (i + 1) + " 项是空的，已忽略。"); continue; }
                def.atMaxSpecials[i] = s;
            }
            def.onLearnSpecials = Array.ConvertAll(def.onLearnSpecials ?? new string[0], x => (x ?? "").Trim());
            NormalizeSkillRules(def, tag, warns);
            if (def.activeAction.Length > 0 && def.id.Length > 256)
                warns.Add(tag + "主动招式编号超过 256 字，无法选用。");
            if (def.activeAction.Length > 0 && (!MoveKeys.Contains(def.activeAction)
                || (!def.Direct && !SkillRuleCore.HasRunnableRule(def.rules, "cast", 1))))
                warns.Add(tag + "（" + id + "）主动招式需要有效动作和伤害公式或非零概率的 cast 规则。");
            if (def.Direct && !MoveFormula.Valid(def.damageFormula))
                warns.Add(tag + "（" + id + "）伤害公式无效，该招式不可用。");
            if (def.perLevel.Count == 0 && def.curves.Count == 0 && def.atMaxStats.Count == 0 && def.atMaxSpecials.Length == 0
                && def.atMaxTalents.Length == 0 && def.atLevelTalents.Count == 0 && def.onLearnSpecials.Length == 0 && def.borrow.Length == 0
                && (def.rules?.Length ?? 0) == 0 && def.activeAction.Length == 0 && def.command.slot.Length == 0)
                warns.Add(tag + "（" + id + "）独立技能尚未配置数值或赠送效果。");
            CustomSkills.Add(def);
            CustomSkillByKey[key] = def;
            return true;
        }

        /// <summary>4.29.44：清理技能规则的字段、提示无效引用。未知的 op / 触发时机保留原值，运行时不会执行它，
        /// 让用户能看出导入文件里有拼写问题，而不是悄悄变成另一条规则。</summary>
        private static void NormalizeSkillRules(CustomSkillDef def, string tag, List<string> warns)
        {
            if (def.rules == null) { def.rules = new CustomStep[0]; return; }
            var cleaned = new List<CustomStep>();
            for (int i = 0; i < def.rules.Length; i++)
            {
                var st = def.rules[i];
                if (st == null) continue;
                string rt = tag + "（" + def.id + "）的 rules 第 " + (i + 1) + " 项";
                string op = (st.op ?? "").Trim().ToLowerInvariant();
                string when = (st.when ?? "").Trim().ToLowerInvariant();
                if (!SkillRuleCore.IsRuleOp(op)) { warns.Add(rt + "的 op「" + op + "」不认识，运行时将忽略这条规则。"); st.op = op; }
                else st.op = op;
                if (!SkillRuleCore.IsRuleWhen(when)) { warns.Add(rt + "的 when「" + when + "」不认识，运行时将忽略这条规则。"); st.when = when; }
                else st.when = when;
                st.target = SkillRuleCore.NormalizeTarget(st.target);
                st.key = (st.key ?? "").Trim();
                st.cond = (st.cond ?? "").Trim();
                st.every = Mathf.Max(1, st.every <= 0 ? 1 : st.every);
                st.duration = Mathf.Max(0, st.duration);
                st.chance = SkillRuleCore.ClampChance(st.chance);
                st.cooldown = SkillRuleCore.ClampCooldown(st.cooldown);
                if (st.op == "stat")
                {
                    st.key = (st.key ?? "").Trim().ToLowerInvariant();
                    if (ArenaData.StepIndex(st.key) < 0)
                    {
                        warns.Add(rt + "的数值键「" + st.key + "」不认识，改为 str。");
                        st.key = "str";
                    }
                    if (st.ratio == 0) st.ratio = 100;
                }
                else if (st.op == "trigger")
                {
                    string id = SkillRuleCore.NormalizeSkillId(st.key);
                    if (id.Length == 0) warns.Add(rt + "是触发技能，但没有填写目标技能 id。");
                    if (SkillRuleCore.IsSelfTrigger(def.id, id)) warns.Add(rt + "触发的是技能自身，将受递归上限限制。");
                    st.key = SkillRuleCore.SkillKey(id);
                    st.value = 0; st.pct = 0; st.from = ""; st.ratio = 100; st.duration = 0;
                }
                else if (st.op == "remove")
                {
                    if (st.key.Length == 0) warns.Add(rt + "是移除效果，但没有填写词条 / 助战 / 技能 key。");
                    if (st.key.StartsWith("@skill:", StringComparison.OrdinalIgnoreCase))
                    {
                        string sid = SkillRuleCore.NormalizeSkillId(st.key);
                        st.key = SkillRuleCore.SkillKey(sid);
                        if (SkillRuleCore.IsSelfTrigger(def.id, sid))
                            warns.Add(rt + "会封印技能自身，之后的规则将不再触发。");
                    }
                    st.value = 0; st.pct = 0; st.from = ""; st.ratio = 100;
                }
                else if (st.op == "effect")
                {
                    if (st.key.StartsWith("@skill:", StringComparison.OrdinalIgnoreCase) || st.key.StartsWith("@book:", StringComparison.OrdinalIgnoreCase)
                        || st.key.StartsWith("@equip:", StringComparison.OrdinalIgnoreCase))
                        warns.Add(rt + "的 effect 不能附加技能 / 武学 / 装备，请改用对应的规则类型。");
                    st.from = ""; st.ratio = 100;
                }
                else
                {
                    st.from = st.from ?? "";
                    if (st.ratio == 0) st.ratio = 100;
                }
                cleaned.Add(st);
            }
            def.rules = cleaned.ToArray();
        }

        /// <summary>4.29.29：JSON 里的一条自制装备 → CustomEquipDef（字段同自制武学，不认 atMaxSpecials）。</summary>
        private static CustomEquipDef ToEquipDef(object node, int index, List<string> warns)
        {
            string tag = "equips 第 " + (index + 1) + " 条";
            var map = JsonLite.Object(node);
            if (map == null)
            {
                warns.Add(tag + "不是 { } 对象（读到" + JsonLite.Describe(node) + "），已跳过。");
                return null;
            }
            var def = new CustomEquipDef();
            def.id = JsonLite.Text(JsonLite.Get(map, "id")) ?? "";
            def.name = JsonLite.Text(JsonLite.Get(map, "name")) ?? "";
            def.desc = JsonLite.Text(JsonLite.Get(map, "desc")) ?? "";
            def.type = JsonLite.Text(JsonLite.Get(map, "type")) ?? "";
            def.maxLevel = JsonLite.IntVal(JsonLite.Get(map, "maxLevel"), 10);
            def.perLevel = ToDeltaMap(JsonLite.Get(map, "perLevel"), tag + "的 perLevel", warns);
            def.curves = ToCurveMap(JsonLite.Get(map, "curves"), tag + "的 curves", warns);
            def.atMaxStats = ToDeltaMap(JsonLite.Get(map, "atMaxStats"), tag + "的 atMaxStats", warns);
            def.slot = JsonLite.Text(JsonLite.Get(map, "slot")) ?? "防具";
            def.atMaxSpecials = JsonLite.TextArray(JsonLite.Get(map, "atMaxSpecials"));
            def.atMaxTalents = JsonLite.TextArray(JsonLite.Get(map, "atMaxTalents"));
            def.atLevelTalents = ToTalentLevels(JsonLite.Get(map, "atLevelTalents"), tag + "的 atLevelTalents", warns);
            return def;
        }

        private static bool NormalizeEquip(CustomEquipDef def, int index, List<string> warns)
        {
            string tag = "equips 第 " + (index + 1) + " 条";
            string id = (def.id ?? "").Trim();
            if (id.Length == 0) { warns.Add(tag + "没有写 id，已跳过。"); return false; }
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (char.IsWhiteSpace(c) || c == '|' || c == '@' || c == '\r' || c == '\n')
                { warns.Add(tag + "的 id「" + id + "」含空格、竖线、换行或 @，已跳过。"); return false; }
            }
            if (id.Length > 40) warns.Add(tag + "的 id 超过 40 字，存档里可能太长。");
            string key = CustomEquipKey(id);
            if (CustomEquipByKey.ContainsKey(key)) { warns.Add(tag + "的 id「" + id + "」和前面的重复，已跳过。"); return false; }
            def.id = id;
            if (string.IsNullOrEmpty(def.name)) def.name = id;
            if (string.IsNullOrEmpty(def.type)) def.type = "自制";
            def.maxLevel = Mathf.Clamp(def.maxLevel <= 0 ? 10 : def.maxLevel, 1, 30);
            if (def.perLevel == null) def.perLevel = new Dictionary<string, int>();
            if (def.atMaxStats == null) def.atMaxStats = new Dictionary<string, int>();
            int slot = EquipSlotIndex(def.slot);
            if (slot < 0) warns.Add(tag + "的槽位「" + def.slot + "」不存在，按防具处理。");
            def.slot = EquipSlotNames[Mathf.Max(0, slot)];
            if (def.atMaxSpecials == null) def.atMaxSpecials = new string[0];
            if (def.atMaxTalents == null) def.atMaxTalents = new string[0];
            if (def.atLevelTalents == null) def.atLevelTalents = new Dictionary<int, string[]>();
            CheckDeltaKeys(def.perLevel, tag + "（" + id + "）的 perLevel", warns);
            CheckDeltaKeys(def.atMaxStats, tag + "（" + id + "）的 atMaxStats", warns);
            if (def.perLevel.Count == 0 && def.curves.Count == 0 && def.atMaxStats.Count == 0 && def.atMaxSpecials.Length == 0 && def.atMaxTalents.Length == 0 && def.atLevelTalents.Count == 0)
            {
                warns.Add(tag + "（" + id + "）没有任何每级 / 满级数值，穿上也看不出变化。");
            }
            CustomEquips.Add(def);
            CustomEquipByKey[key] = def;
            return true;
        }

        private static void WriteReport(List<string> warns, int ok, int okBooks = -1, int okSupports = -1, int okSkills = -1, int okEquips = -1)
        {
            try
            {
                if (string.IsNullOrEmpty(Plugin.DataDir)) return;
                var sb = new StringBuilder();
                sb.AppendLine("CricketArena 自定义内容报告 (" + Plugin.Version + ")");
                sb.AppendLine("配置文件：" + (Plugin.CustomContentPath ?? "(未设置)"));
                sb.AppendLine("读取时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("可用词条：" + ok + " 条；警告：" + warns.Count + " 条");
                if (okBooks >= 0) sb.AppendLine("可用武学：" + okBooks + " 条");
                if (okSupports >= 0) sb.AppendLine("可用助战：" + okSupports + " 条");
                if (okSkills >= 0) sb.AppendLine("技能定义 " + okSkills + " 条，空载体为独立技能。无效载体请在编辑器里更换或清空。");
                if (okEquips >= 0) sb.AppendLine("可用装备 " + okEquips + " 条，同槽同时只能穿一件。未指定 slot 时默认防具。");
                if (!string.IsNullOrEmpty(_customInfo)) sb.AppendLine(_customInfo);
                sb.AppendLine();
                if (warns.Count == 0) sb.AppendLine("没有警告。");
                for (int i = 0; i < warns.Count; i++) sb.AppendLine("- " + warns[i]);
                sb.AppendLine();
                sb.AppendLine("写法：steps.when = add（开战挂上时一次）/ round（每 every 回合）/ hurt（挨打）/ hit（打中对面）/ kill（对面倒下时）/ end（回合结束时）");
                sb.AppendLine("      steps.op   = stat（改数值上限）/ heal（回血）/ stamina（回气）/ damage（扣血）/ effect（挂游戏原有词条）");
                sb.AppendLine("      steps.target = self（自己）/ foe（对面）；stat 的 key 用数值页覆盖键，例如 str +20 = 武力上限 +20");
                sb.AppendLine("curves 支持武学、技能、装备。第 0 项为基准，后续等级缺省沿用最后一项。");
                sb.AppendLine("词条与助战每层的 steps 各自计算 cooldown。主动技能设置 activeAction 并配置伤害公式或 cast 规则。command 可设置指令条件、名称和优先级。");
                sb.AppendLine("武学：books 里的 perLevel 每一级加一次、atMaxStats 只在满级加，atLevelTalents 用等级键逐级授予技能，键同上；atMaxSpecials 填原版词条 key 或 @编号，atMaxTalents 填原版技能 Id 或 @skill:编号。");
                sb.AppendLine("助战：supports 的写法与 specials 完全一样；trigger 留空＝开战就挂上，写 hp<50 之类＝条件满足才挂上。");
                sb.AppendLine("技能可留空 borrow，独立技能等级为 1 至 30。借用原版时填技能 Id，等级上限跟随载体。onLearnSpecials 在习得时附带词条。");
                sb.AppendLine("装备：equips 的写法与 books 完全一样（id / name / type / maxLevel / perLevel / atMaxStats），不要写 atMaxSpecials。");
                string spKey = "";
                string supKey = "";
                for (int i = 0; i < Specials.Count && spKey.Length == 0; i++)
                {
                    if (Specials[i] != null && !IsCustomKey(Specials[i].Key)) spKey = Specials[i].Key;
                }
                for (int i = 0; i < Supports.Count && supKey.Length == 0; i++)
                {
                    if (Supports[i] != null && !IsCustomSupport(Supports[i].Key)) supKey = Supports[i].Key;
                }
                sb.AppendLine("示范（都用游戏自带内容）：specials / supports 的 baseEffects 填一条原版词条 / 原版助战的 key（例如 " + (spKey.Length > 0 ? spKey : "??") + " / " + (supKey.Length > 0 ? supKey : "??") + "），");
                sb.AppendLine("      战斗里就会像其他词条一样挂在人物旁边（名字、图标都来自原版）；steps 只用来改数值，不会自己出现在那一列。");
                File.WriteAllText(Path.Combine(Plugin.DataDir, CustomReportName), sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[custom] 写报告失败: " + e.Message); }
        }

        /// <summary>4.29.28：早期模板自动塞进配置的三条示例 id（只认这三个，
        /// 玩家自己起 sample_ 开头的 id 不会被误删）。</summary>
        private static readonly string[] SampleIds = { "sample_rage", "sample_book", "sample_guard" };

        private static bool IsSampleId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            string t = id.Trim();
            for (int i = 0; i < SampleIds.Length; i++)
            {
                if (string.Equals(t, SampleIds[i], StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>4.29.28：把早期版本塞进来的示例条目从内存里删掉（连带索引表），返回删掉的条数。
        /// 示范改用游戏自带内容，配置里不再留挂不上的假条目。</summary>
        private static int PruneSamples()
        {
            int n = 0;
            for (int i = CustomSpecials.Count - 1; i >= 0; i--)
            {
                var d = CustomSpecials[i];
                if (d == null || !IsSampleId(d.id)) continue;
                CustomSpecialByKey.Remove(CustomKey(d.id));
                CustomSpecials.RemoveAt(i);
                n++;
            }
            for (int i = CustomBooks.Count - 1; i >= 0; i--)
            {
                var d = CustomBooks[i];
                if (d == null || !IsSampleId(d.id)) continue;
                CustomBookByKey.Remove(CustomBookKey(d.id));
                CustomBooks.RemoveAt(i);
                n++;
            }
            for (int i = CustomSupports.Count - 1; i >= 0; i--)
            {
                var d = CustomSupports[i];
                if (d == null || !IsSampleId(d.id)) continue;
                CustomSupportByKey.Remove(CustomSupportKey(d.id));
                CustomSupports.RemoveAt(i);
                n++;
            }
            for (int i = CustomSkills.Count - 1; i >= 0; i--)
            {
                var d = CustomSkills[i];
                if (d == null || !IsSampleId(d.id)) continue;
                CustomSkillByKey.Remove(CustomSkillKey(d.id));
                CustomSkills.RemoveAt(i);
                n++;
            }
            for (int i = CustomEquips.Count - 1; i >= 0; i--)
            {
                var d = CustomEquips[i];
                if (d == null || !IsSampleId(d.id)) continue;
                CustomEquipByKey.Remove(CustomEquipKey(d.id));
                CustomEquips.RemoveAt(i);
                n++;
            }
            return n;
        }

        /// <summary>4.29.22：老配置文件里没有 books 段时，直接把这一段补进去（先备份），
        /// 不然升级后「自制武学」永远是 0 条、列表里也看不到示例武学。</summary>
        private static readonly string[] TemplateBooksMember =
        {
            "  \"books\": []",
        };

        /// <summary>4.29.25（P4）：示例助战 —— 和 books 一起在老配置里补上。</summary>
        private static readonly string[] TemplateSupportsMember =
        {
            "  \"supports\": []",
        };

        /// <summary>未定义的技能段补空数组。</summary>
        private static readonly string[] TemplateSkillsMember =
        {
            "  \"skills\": []",
        };

        /// <summary>4.29.29：示例装备段 —— 和 books 一起在老配置里补上。</summary>
        private static readonly string[] TemplateEquipsMember =
        {
            "  \"equips\": []",
        };

        /// <summary>4.29.22 / 4.29.25 / 4.29.26：老配置里缺 books / supports / skills 段就补一段进去（备份原文 → 在最后一个 } 前插入）。</summary>
        private static string EnsureSections(string path, string text, List<string> warns)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var members = new List<string>();
            var names = new List<string>();
            if (text.IndexOf("\"books\"", StringComparison.OrdinalIgnoreCase) < 0)
            {
                members.Add(string.Join("\n", TemplateBooksMember));
                names.Add("books");
            }
            if (text.IndexOf("\"supports\"", StringComparison.OrdinalIgnoreCase) < 0)
            {
                members.Add(string.Join("\n", TemplateSupportsMember));
                names.Add("supports");
            }
            if (text.IndexOf("\"skills\"", StringComparison.OrdinalIgnoreCase) < 0)
            {
                members.Add(string.Join("\n", TemplateSkillsMember));
                names.Add("skills");
            }
            if (text.IndexOf("\"equips\"", StringComparison.OrdinalIgnoreCase) < 0)
            {
                members.Add(string.Join("\n", TemplateEquipsMember));
                names.Add("equips");
            }
            if (members.Count == 0) return text;
            int close = text.LastIndexOf('}');
            if (close <= 0) return text;
            string head = text.Substring(0, close).TrimEnd();
            if (head.Length == 0) return text;
            char last = head[head.Length - 1];
            string comma = (last == '{' || last == ',') ? "" : ",";
            string merged = head + comma + "\n" + string.Join(",\n", members.ToArray()) + "\n}\n";
            string label = string.Join(" / ", names.ToArray());
            try
            {
                string bak = path + ".before_sections.bak";
                if (File.ReadAllText(path) != text) return text;
                string tmp = path + ".sections.tmp";
                File.WriteAllText(tmp, merged, new UTF8Encoding(false));
                File.Replace(tmp, path, bak);
                warns.Add("配置文件里原来没有 " + label + " 段，已自动补上空段（示范改用游戏自带内容；原文备份在 " + Path.GetFileName(bak) + "）。");
                Plugin.Log.LogInfo("[custom] 配置文件缺 " + label + " 段，已补上示例并备份: " + bak);
                TouchStamp(path);
                return merged;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[custom] 补段失败（不改文件，照样读）: " + e.Message);
                return text;
            }
        }

        /// <summary>4.29.51：新玩家拿到可运行的五类教程示例；旧配置由 EnsureTutorialExamples 无损追加一次。</summary>
        private static string TemplateText()
        {
            return TutorialTemplateText();
        }
    }
}
