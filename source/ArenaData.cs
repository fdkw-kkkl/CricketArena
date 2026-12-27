using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mortal.Combat;
using Mortal.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace CricketArena
{
    public class CharacterInfo
    {
        public string Key;
        public string Id;
        public string BaseName;
        public CombatStat Stat;
        public string Name;
        public string Title;
        public bool IsPlayerAsset;
        public int VariantIndex;
        public int VariantCount;
        public List<string> DefaultSpecials = new List<string>();
        public Sprite AvatarSprite;
        public bool AvatarLoading;
        public CombatTalkingDialog TalkingDialog;
    }

    [System.Serializable]
    public class SavedEntry
    {
        public string key;
        public int value;
        public string text;
    }

    [System.Serializable]
    public class SavedBuild
    {
        public string Name;
        public string CharId;
        public string DisplayName;
        public bool FlipFacing;
        public int CarryHealth = -1;
        public int CarryStamina = -1;
        public List<string> DisabledTalents = new List<string>();
        public List<string> DisabledSpecials = new List<string>();
        public List<SavedEntry> SpecialTriggers = new List<SavedEntry>();
        public List<SavedEntry> SpecialExpires = new List<SavedEntry>();
        public List<SavedEntry> SupportTriggers = new List<SavedEntry>();
        public List<SavedEntry> SupportExpires = new List<SavedEntry>();
        public List<SavedEntry> Talents = new List<SavedEntry>();
        public List<SavedEntry> Books = new List<SavedEntry>();
        public List<SavedEntry> Equips = new List<SavedEntry>();   // 4.18.0 装备（key → 等级）
        public List<SavedEntry> Overrides = new List<SavedEntry>();
        public List<string> Supports = new List<string>();
        public List<string> Specials = new List<string>();
        public List<string> SpecialFoe = new List<string>();    // 4.23.60 词条：挂到对方身上的条件键
        public List<string> SupportFoe = new List<string>();   // 4.23.60 助战：挂到对方身上的条件键
    }

    [System.Serializable]
    public class SavedBuildList
    {
        public List<SavedBuild> items = new List<SavedBuild>();
    }

    public class TalentInfo
    {
        public PlayerTalentData Data;
        public string Id;
        public string Name;
        public string Desc;
        /// <summary>目录来源，用于把原版、自制和其它 MOD 的内容明确分开。</summary>
        public string Origin;
        public int MaxLevel;
        public bool DisplayLevel;
        public int Priority;
    }

    public class BookInfo
    {
        public Book Book;
        public string Id;
        public string Name;
        public string Type;
        public int MaxLevel;
        public List<MartialModifyStat>[] Levels;
        public List<string> GrantedTalents;
        public string Origin;
    }

    /// <summary>开发装备（锻冶场/炼丹房的防具、武器、暗器等），可在选人界面临时装备。</summary>
    public class EquipInfo
    {
        public UpgradeItemData Data;
        public string Key;
        public string Name;
        public string Desc;
        public string TypeName;
        public int MaxLevel;
        public UpgradeItemType Type;
        public string Origin;
    }

    public class SceneInfo
    {
        public CombatLevel Level;
        public string Name;
        public string Desc;
        public Sprite Back;
        public string AddressKey;
    }

    public class MusicInfo
    {
        public MusicData Data;
        public string Name;
        public string Key;
    }

    public class SpecialInfo
    {
        public string Key;
        public string Name;
        public string Desc;
        /// <summary>游戏数据里没有标 NoRepeat 的词条可以同时存在多份（如「人海战术」C301/C302/C302_10）。</summary>
        public bool Repeatable;
        public string Origin;
    }

    public class SupportInfo
    {
        public CombatStateEffectScriptable Effect;
        public string Key;
        public string Desc;
        public string Group;
        public int Units;
        public string Origin;
    }

    public class FighterBuild
    {
        public string CharId;
        public string DisplayName;
        public Dictionary<string, int> Books = new Dictionary<string, int>();
        public Dictionary<string, int> Equips = new Dictionary<string, int>();   // 开发装备 key → 等级（每种类型一件）
        public Dictionary<string, int> Talents = new Dictionary<string, int>();
        public List<string> Supports = new List<string>();
        public List<string> Specials = new List<string>();
        public List<string> DisabledSpecials = new List<string>();
        public Dictionary<string, string> SpecialTriggers = new Dictionary<string, string>();
        public Dictionary<string, string> SpecialExpires = new Dictionary<string, string>();
        public Dictionary<string, string> SupportTriggers = new Dictionary<string, string>();
        public Dictionary<string, string> SupportExpires = new Dictionary<string, string>();
        public Dictionary<string, int> Overrides = new Dictionary<string, int>();
        public List<string> AutoTalents = new List<string>();
        public bool FlipFacing;
        public int CarryHealth = -1;
        public int CarryStamina = -1;
        public List<string> DisabledTalents = new List<string>();
        // 4.23.60：条件效果的目标改成「对方」的键集合（不在集合里 = 挂自己，老存档默认空）。
        public HashSet<string> SpecialFoe = new HashSet<string>();
        public HashSet<string> SupportFoe = new HashSet<string>();

        public FighterBuild Clone()
        {
            var c = new FighterBuild
            {
                CharId = CharId,
                DisplayName = DisplayName,
                Books = new Dictionary<string, int>(Books),
                Equips = new Dictionary<string, int>(Equips),
                Talents = new Dictionary<string, int>(Talents),
                Supports = new List<string>(Supports),
                Specials = new List<string>(Specials),
                DisabledSpecials = new List<string>(DisabledSpecials),
                SpecialTriggers = new Dictionary<string, string>(SpecialTriggers),
                SpecialExpires = new Dictionary<string, string>(SpecialExpires),
                SupportTriggers = new Dictionary<string, string>(SupportTriggers),
                SupportExpires = new Dictionary<string, string>(SupportExpires),
                Overrides = new Dictionary<string, int>(Overrides),
                AutoTalents = new List<string>(AutoTalents),
                FlipFacing = FlipFacing,
                CarryHealth = CarryHealth,
                CarryStamina = CarryStamina,
                DisabledTalents = new List<string>(DisabledTalents),
                SpecialFoe = new HashSet<string>(SpecialFoe),
                SupportFoe = new HashSet<string>(SupportFoe)
            };
            return c;
        }

        public int TotalBookLevels()
        {
            return Books.Values.Sum();
        }
    }

    public static partial class ArenaData
    {
        public static readonly List<CharacterInfo> Characters = new List<CharacterInfo>();
        public static readonly List<TalentInfo> Talents = new List<TalentInfo>();
        public static readonly Dictionary<string, string> SpecialTalentMap = new Dictionary<string, string>();

        public static string TalentForSpecial(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string v;
            if (SpecialTalentMap.TryGetValue(key, out v)) return v;
            int i = key.LastIndexOf('_');
            if (i > 0 && SpecialTalentMap.TryGetValue(key.Substring(0, i), out v)) return v;
            return null;
        }
        public static readonly List<BookInfo> Books = new List<BookInfo>();
        public static readonly List<EquipInfo> Equips = new List<EquipInfo>();

        /// <summary>装备页是否显示全部类型（默认显示全部；关掉时只显示 防具 + 暗器·平射/抛射 + 陷阱）。</summary>
        public static bool ShowAllEquipTypes = true;
        private static readonly Dictionary<string, EquipInfo> EquipByKey = new Dictionary<string, EquipInfo>();
        public static readonly List<SupportInfo> Supports = new List<SupportInfo>();
        public static readonly List<SpecialInfo> Specials = new List<SpecialInfo>();
        public static List<SavedBuild> SavedBuilds = new List<SavedBuild>();
        public static readonly List<MusicInfo> Musics = new List<MusicInfo>();
        public static readonly List<SceneInfo> Scenes = new List<SceneInfo>();

        private static readonly Dictionary<string, CharacterInfo> CharById = new Dictionary<string, CharacterInfo>();
        private static readonly Dictionary<string, TalentInfo> TalentById = new Dictionary<string, TalentInfo>();
        private static readonly Dictionary<string, BookInfo> BookById = new Dictionary<string, BookInfo>();
        private static readonly Dictionary<string, SupportInfo> SupportByKey = new Dictionary<string, SupportInfo>();

        private static MethodInfo _setPlayerStat;
        private static FieldInfo _playerActionField;
        private static FieldInfo _statDataField;
        private static FieldInfo _talentMaxLevel;
        private static FieldInfo _talentLevelField;

        public static bool Ready { get; private set; }

        /// <summary>目录里展示的来源标签。HRS 使用的资源通常带有自己的 ID 或资源名，
        /// 没有明显前缀时仍按原版处理，避免误把原版内容标成其它 MOD。</summary>
        public static string OriginLabel(string key, string name = null, UnityEngine.Object asset = null)
        {
            string k = ((key ?? "") + " " + (name ?? "")).ToLowerInvariant();
            if (k.StartsWith("@")) return "本 MOD";
            if (k.Contains("haryeongseo") || k.Contains("wuling") || k.Contains("hrs.")
                || k.Contains("hrs_") || k.Contains("hrs-") || k.Contains("july")) return "其它 MOD";
            try
            {
                string asm = asset != null && asset.GetType().Assembly != null
                    ? (asset.GetType().Assembly.GetName().Name ?? "").ToLowerInvariant() : "";
                if (asm.Contains("haryeongseo") || asm.Contains("wuling")) return "其它 MOD";
            }
            catch { }
            return "原版";
        }

        public static string OriginTag(string origin)
        {
            return string.IsNullOrEmpty(origin) ? "［原版］" : "［" + origin + "］";
        }

        public static int CatalogVersion { get; private set; }

        public static string PlayerCharacterId { get; private set; }

        /// <summary>玩家本尊在选人列表里的特殊 Key。</summary>
        public const string PlayerKey = "#player";

        /// <summary>
        /// Addressables sprite handles loaded for backgrounds / avatars.
        /// Released when the arena session ends, so repeated entries do not leak references.
        /// </summary>
        private static readonly List<UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<Sprite>> SpriteHandles =
            new List<UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<Sprite>>();

        private static void TrackSpriteHandle(UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<Sprite> h)
        {
            try { if (h.IsValid()) SpriteHandles.Add(h); } catch { }
        }

        /// <summary>4.23.94：精灵句柄世代号。释放一次就 +1，异步回调靠它判断自己是不是过期请求。</summary>
        private static int _spriteGen;

        /// <summary>Release every Addressables sprite handle held by the arena (call when leaving).</summary>
        public static void ReleaseSpriteHandles()
        {
            // 4.23.94：先递增世代，让所有在途的异步加载回调失效 ——
            // 否则释放之后才完成的回调会把已释放的 Sprite 写回 scene.Back，整场用坏图。
            _spriteGen++;
            for (int i = 0; i < SpriteHandles.Count; i++)
            {
                try
                {
                    var h = SpriteHandles[i];
                    if (h.IsValid()) Addressables.Release(h);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[res] release failed: " + e.Message); }
            }
            SpriteHandles.Clear();
            // Drop dangling references so a released sprite is never drawn again
            for (int i = 0; i < Characters.Count; i++) { var c = Characters[i]; if (c != null) c.AvatarSprite = null; }
            for (int i = 0; i < Scenes.Count; i++) { var sc = Scenes[i]; if (sc != null) sc.Back = null; }
        }

        private static readonly List<CombatStat> Clones = new List<CombatStat>();

        public static void TrackClone(CombatStat stat)
        {
            if (stat != null && !Clones.Contains(stat)) Clones.Add(stat);
        }

        public static void DestroyClones()
        {
            foreach (var c in Clones)
                if (c != null) UnityEngine.Object.Destroy(c);
            Clones.Clear();
        }

        private static bool IsRuntimeClone(CombatStat stat)
        {
            if (stat == null) return true;
            if (Clones.Contains(stat)) return true;
            string n = stat.name ?? "";
            return n.EndsWith("_scratch", StringComparison.Ordinal) || n.EndsWith("_arena", StringComparison.Ordinal);
        }

        public static void Clear()
        {
            Ready = false;
            Characters.Clear();
            Talents.Clear();
            Books.Clear();
            // 装备目录刻意保留：Resources.FindObjectsOfTypeAll 扫一遍要几百毫秒，
            // 每次进战斗都重扫会让「进战斗」明显卡顿。Unity 资产被卸载后 Data 会变成 null，
            // EnsureEquipCatalog() 会检测到并重建。
            Supports.Clear();
            Specials.Clear();
            Musics.Clear();
            Scenes.Clear();
            CharById.Clear();
            TalentById.Clear();
            BookById.Clear();
            SupportByKey.Clear();
        }

        public static void Build(CombatManager manager)
        {
            Clear();
            var psm = PlayerStatManagerData.Instance;
            if (psm == null || manager == null) return;

            _playerActionField = AccessTools_Field(typeof(CombatManager), "_playerAction");
            _statDataField = AccessTools_Field(typeof(CombatStatController), "_statData");
            _setPlayerStat = typeof(CombatManager).GetMethod("SetPlayerStat",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            _talentMaxLevel = AccessTools_Field(typeof(PlayerTalentData), "_maxLevel");
            _talentLevelField = AccessTools_Field(typeof(PlayerTalentData), "_level");

            // ---- characters (with variants) ----
            var playerStat = manager.PlayerAction != null ? manager.PlayerAction.Stat.Data : null;
            var byId = new Dictionary<string, List<CombatStat>>();
            foreach (var s in Resources.FindObjectsOfTypeAll<CombatStat>())
            {
                if (s == null || string.IsNullOrEmpty(s.Name)) continue;
                if (IsRuntimeClone(s)) continue;
                if (s == playerStat) continue; // 主角不进入选人列表
                if (!byId.TryGetValue(s.Name, out var list))
                {
                    list = new List<CombatStat>();
                    byId[s.Name] = list;
                }
                list.Add(s);
            }

            foreach (var kv in byId)
            {
                var list = kv.Value;
                // de-duplicate identical variants (same art + same numbers + same talents)
                var unique = new List<CombatStat>();
                var sigs = new HashSet<string>();
                foreach (var s in list)
                {
                    string tal = s.TalentItems == null ? "" : string.Join(",", s.TalentItems
                        .Where(t => t?.Data != null)
                        .Select(t => t.Data.Id + ":" + t.Level)
                        .OrderBy(x => x, System.StringComparer.Ordinal));
                    string sig = string.Join("|", new[] {
                        (s.HeadImage != null ? s.HeadImage.name : "-"),
                        s.MaxHealth.ToString(), s.Strength.ToString(), s.Stamina.ToString(), s.Dexterity.ToString(),
                        s.Talking.ToString(), s.Fate.ToString(), s.Defence.ToString(), s.Sword.ToString(),
                        s.Fist.ToString(), s.MartialWeapon.ToString(), s.Internal.ToString(),
                        s.PoisonResist.ToString(), s.ParalyzedResist.ToString(), s.Training.ToString(),
                        s.Karma.ToString(), s.Disposition.ToString(), s.Behaviour.ToString(), s.Mental.ToString(),
                        tal
                    });
                    if (sigs.Add(sig)) unique.Add(s);
                }
                unique.Sort((a, b) =>
                {
                    int c = b.MaxHealth.CompareTo(a.MaxHealth);
                    if (c != 0) return c;
                    c = (b.TalentItems?.Count ?? 0).CompareTo(a.TalentItems?.Count ?? 0);
                    if (c != 0) return c;
                    return string.CompareOrdinal(a.name, b.name);
                });
                string baseName = Loc(unique[0].GetNameKey(), unique[0].Name);
                string title = Loc(unique[0].GetTitleKey(), "");
                for (int i = 0; i < unique.Count; i++)
                {
                    var s = unique[i];
                    string display = unique.Count > 1 ? baseName + "（形态 " + (i + 1) + "）" : baseName;
                    Characters.Add(new CharacterInfo
                    {
                        Key = s.Name + "#" + i,
                        Id = s.Name,
                        BaseName = baseName,
                        Stat = s,
                        Name = display,
                        Title = title,
                        IsPlayerAsset = false,
                        VariantIndex = i,
                        VariantCount = unique.Count
                    });
                }
            }

            // ---- 赵活（主角，可自由配置）----
            if (playerStat != null)
            {
                // 用真实数值当基线，但清空自带天赋，避免“偷偷带着存档天赋”上场
                CombatStat zhao = playerStat;
                try
                {
                    var cloneZ = UnityEngine.Object.Instantiate(playerStat);
                    cloneZ.name = playerStat.name + "_zhaohuo";
                    if (cloneZ.TalentItems != null) cloneZ.TalentItems.Clear();
                    TrackClone(cloneZ);
                    zhao = cloneZ;
                }
                catch (Exception e) { Plugin.Log.LogWarning("[player] base clone failed: " + e.Message); }
                // 赵活的嘴攻台词用「原游戏主角自带」的那套：直接取关卡里的 PlayerTalking
                CombatTalkingDialog playerTalk = null;
                try
                {
                    var lvl = AccessTools_Field(typeof(CombatManager), "_combatLevel")?.GetValue(manager) as CombatLevel;
                    playerTalk = lvl?.PlayerTalking;
                }
                catch { }
                Characters.Add(new CharacterInfo
                {
                    Key = PlayerKey,
                    Id = PlayerKey,
                    BaseName = "赵活",
                    Stat = zhao,
                    Name = "赵活",
                    Title = "主角（初始属性）：技能·武学·数值·词条自由配置",
                    IsPlayerAsset = true,
                    VariantIndex = 0,
                    VariantCount = 1,
                    TalkingDialog = playerTalk
                });
            }

            Characters.Sort((a, b) =>
            {
                int c = string.CompareOrdinal(a.BaseName, b.BaseName);
                if (c != 0) return c;
                return a.VariantIndex.CompareTo(b.VariantIndex);
            });
            PlayerCharacterId = playerStat != null ? PlayerKey : null;
            Plugin.Log.LogInfo($"[arena] roster variants={Characters.Count} names={byId.Count} clones={Clones.Count}");
            try
            {
                var talkMap = new Dictionary<string, CombatTalkingDialog>();
                foreach (var td in Resources.FindObjectsOfTypeAll<CombatTalkingDialog>())
                {
                    if (td == null || string.IsNullOrEmpty(td.name) || !td.name.StartsWith("Talk_")) continue;
                    string body = td.name.Substring(5);
                    int cut = body.LastIndexOf('_');
                    if (cut > 0) body = body.Substring(0, cut);
                    string simp = Zh.Key(body).Replace("⁠", "");
                    if (!talkMap.ContainsKey(simp)) talkMap[simp] = td;
                    int us = simp.IndexOf('_');
                    if (us > 0)
                    {
                        string head = simp.Substring(0, us);
                        if (!talkMap.ContainsKey(head)) talkMap[head] = td;
                    }
                }
                foreach (var c in Characters)
                {
                    string key = (c.BaseName ?? c.Name ?? "").Replace("⁠", "");
                    if (talkMap.TryGetValue(key, out var td)) { c.TalkingDialog = td; continue; }
                    // faction fallback (e.g. 唐惟元 -> 唐門弟子)
                    string[] factionNames = { "唐門弟子", "丐幫", "全真弟子", "峨嵋", "青城", "少林" };
                    if (!string.IsNullOrEmpty(key))
                    {
                        foreach (var fn in factionNames)
                        {
                            if (talkMap.TryGetValue(fn, out var ft) && (key.Contains(fn.Substring(0, 1))))
                            {
                                c.TalkingDialog = ft;
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[talk] map failed " + e.Message); }

            // 玩家本尊的台词表：用角色名去找（BaseName 是“我”，匹配不到）
            try
            {
                var me = GetCharacter(PlayerKey);
                if (me != null && playerStat != null)
                {
                    string pk = Zh.Key(playerStat.Name ?? "").Replace("⁠", "");
                    var dlg = Resources.FindObjectsOfTypeAll<CombatTalkingDialog>()
                        .FirstOrDefault(t => t != null && t.name == "Talk_" + pk);
                    if (dlg != null) me.TalkingDialog = dlg;
                }
            }
            catch { }

            foreach (var c in Characters) BuildTalkingDialog(c);
            LogUnmatchedTalkOverrides();
            LogLangTableStats();

            foreach (var c in Characters) CharById[c.Key] = c;

            // ---- talents ----
            if (psm.Talents != null && psm.Talents.List != null)
            {
                foreach (var t in psm.Talents.List)
                {
                    if (t == null || !t.CombatSkill || t.Id == "6006") continue;
                    int max = _talentMaxLevel != null ? (int)_talentMaxLevel.GetValue(t) : 1;
                    Talents.Add(new TalentInfo
                    {
                        Data = t,
                        Id = t.Id,
                        Name = Loc(t.GetIdKey(), t.Id),
                        Desc = Loc(t.GetDescKey(), ""),
                        Origin = OriginLabel(t.Id, t.name, t),
                        MaxLevel = Mathf.Max(1, max),
                        DisplayLevel = t.DisplayLevel,
                        Priority = t.Priority
                    });
                }
            }
            // Include combat talents that are not in the player's current list
            // (book-granted / hidden talents such as 绝世, 千变万化, 焚心大火印).
            var seenTalent = new HashSet<string>(Talents.Select(x => x.Id));
            foreach (var t in Resources.FindObjectsOfTypeAll<PlayerTalentData>())
            {
                if (t == null || string.IsNullOrEmpty(t.Id) || t.Id == "6006") continue;
                if (!seenTalent.Add(t.Id)) continue;
                string name = Loc(t.GetIdKey(), t.Id);
                string desc = Loc(t.GetDescKey(), "");
                int max = _talentMaxLevel != null ? (int)_talentMaxLevel.GetValue(t) : 1;
                Talents.Add(new TalentInfo
                {
                    Data = t,
                    Id = t.Id,
                    Name = name,
                    Desc = desc,
                    Origin = OriginLabel(t.Id, name, t),
                    MaxLevel = Mathf.Max(1, max),
                    DisplayLevel = t.DisplayLevel,
                    Priority = t.Priority
                });
            }
            if (Plugin.DebugMode)
            {
                try
                {
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(Plugin.DataDir, "specials_dump.txt"),
                        Specials.Select(x => x.Name + "	" + x.Key + "	" + x.Desc).ToArray());
                }
                catch { }
                try
                {
                    var lines2 = new List<string>();
                    foreach (var c in Characters)
                        lines2.Add(c.Key + "	" + c.Id + "	" + c.Name + "	" + (c.Stat != null ? c.Stat.name : "") + "	" + (c.Stat != null ? c.Stat.Name : ""));
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(Plugin.DataDir, "char_ids_dump.txt"), lines2.ToArray());
                }
                catch { }
                try
                {
                    var lines = new List<string>();
                    foreach (var t in Resources.FindObjectsOfTypeAll<PlayerTalentData>())
                        if (t != null && !string.IsNullOrEmpty(t.Id))
                            lines.Add(t.Id + "|" + Loc(t.GetIdKey(), t.Id) + "|" + Loc(t.GetDescKey(), "") + "|" + t.CombatSkill);
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(Plugin.DataDir, "talents_dump.txt"), lines);
                }
                catch (Exception ex) { Plugin.Log.LogWarning("[talentdump] " + ex.Message); }
                var probe = Talents.Where(x => x.Name.Contains("绝世") || x.Name.Contains("千变") || x.Name.Contains("焚心") || x.Name.Contains("达摩") || x.Name.Contains("身经")).Select(x => x.Id + ":" + x.Name);
                Plugin.Log.LogInfo("[arena] probe talents: " + string.Join(" | ", probe));
            }
            Talents.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            foreach (var t in Talents) TalentById[t.Id] = t;

            // ---- books ----
            var db = ItemDatabase.Instance;
            if (db != null && db.Books != null && db.Books.List != null)
            {
                foreach (var item in db.Books.List)
                {
                    var book = item as Book;
                    if (book == null || !book.IsMartial) continue;
                    var info = new BookInfo
                    {
                        Book = book,
                        Id = book.Id,
                        Name = Loc(book.GetNameKey(), book.Id),
                        Type = book.MartialType.ToString(),
                        MaxLevel = book.LevelData != null ? book.LevelData.Length : 0,
                        Levels = new List<MartialModifyStat>[book.LevelData != null ? book.LevelData.Length : 0],
                        GrantedTalents = new List<string>(),
                        Origin = OriginLabel(book.Id, Loc(book.GetNameKey(), book.Id), book)
                    };
                    if (book.LevelData != null)
                    {
                        for (int i = 0; i < book.LevelData.Length; i++)
                        {
                            var lv = book.LevelData[i];
                            info.Levels[i] = lv?.LevelUpStat != null
                                ? new List<MartialModifyStat>(lv.LevelUpStat)
                                : new List<MartialModifyStat>();
                            foreach (var mod in info.Levels[i])
                            {
                                if (mod?.Stat == null) continue;
                                if (mod.Stat.StatType == MartialLevelupStatType.天賦)
                                {
                                    string tid = BookTalentId(mod);
                                    if (!string.IsNullOrEmpty(tid) && mod.ModifyValue > 0 && !info.GrantedTalents.Contains(tid))
                                        info.GrantedTalents.Add(tid);
                                }
                            }
                        }
                    }
                    Books.Add(info);
                }
            }
            Books.Sort((a, b) => string.CompareOrdinal(a.Type, b.Type) != 0
                ? string.CompareOrdinal(a.Type, b.Type)
                : string.CompareOrdinal(a.Name, b.Name));
            foreach (var b in Books) BookById[b.Id] = b;
            // 4.29.21：自定义内容里的自制武学也进目录（热重载时 AppendCustomBooks 会先删旧条目）。
            AppendCustomBooks();
            // 4.29.26（P5）：自制技能也进技能目录（必须在 TalentById 填好之后，载体要用原版那条技能的数据）。
            AppendCustomSkills();

            if (Plugin.DebugMode)
            {
                try
                {
                    var lines = new List<string>();
                    var arr0 = AccessTools_Field(typeof(CombatStateEffectDatabase), "_items")?.GetValue(manager.EffectDatabase) as Array;
                    if (arr0 != null)
                        foreach (var o in arr0)
                        {
                            var e = o as CombatStateEffectScriptable;
                            if (e == null) continue;
                            lines.Add(e.Key + "|" + e.StateType + "|" + e.Type + "|" + Loc("CombatSkill/Desc/" + e.Key, ""));
                        }
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(Plugin.DataDir, "effects_dump.txt"), lines);
                }
                catch (Exception ex) { Plugin.Log.LogWarning("[effectdump] " + ex.Message); }
            }

            // ---- supports ----
            var effects = manager.EffectDatabase;
            var items = AccessTools_Field(typeof(CombatStateEffectDatabase), "_items")?.GetValue(effects) as Array;
            if (items != null)
            {
                foreach (var o in items)
                {
                    var e = o as CombatStateEffectScriptable;
                    if (e == null || e.StateType != CombatStateType.Support) continue;
                    string group = e.Key;
                    int us = group.IndexOf('_');
                    if (us > 0) group = group.Substring(0, us);
                    Supports.Add(new SupportInfo
                    {
                        Effect = e,
                        Key = e.Key,
                        Desc = Loc("CombatSkill/Desc/" + e.Key, e.Key),
                        Group = group,
                        Units = e.Units != null ? e.Units.Length : 0,
                        Origin = OriginLabel(e.Key, e.name, e)
                    });
                }
            }
            Supports.Sort((a, b) => string.CompareOrdinal(a.Group, b.Group) != 0
                ? string.CompareOrdinal(a.Group, b.Group)
                : string.CompareOrdinal(a.Key, b.Key));
            foreach (var s in Supports) SupportByKey[s.Key] = s;

            // ---- special entries (buff/debuff state effects shown as 特殊) ----
            if (items != null)
            {
                var seenSpecial = new HashSet<string>();
                foreach (var o in items)
                {
                    var e = o as CombatStateEffectScriptable;
                    if (e == null || e.StateType == CombatStateType.Support) continue;
                    if (!seenSpecial.Add(e.Key)) continue;
                    string desc = Loc("CombatSkill/Desc/" + e.Key, "");
                    if (string.IsNullOrEmpty(desc)) continue;
                    string name = desc;
                    int cut = desc.IndexOf('：');
                    if (cut < 0) cut = desc.IndexOf(':');
                    if (cut > 0) name = desc.Substring(0, cut);
                    name = (name ?? "").Replace("⁠", "");
                    Specials.Add(new SpecialInfo { Key = e.Key, Name = name, Desc = desc, Repeatable = !e.NoRepeat,
                        Origin = OriginLabel(e.Key, name, e) });
                }
                Specials.Sort((a, b) => string.Compare(a.Name, b.Name, System.StringComparison.CurrentCulture));
                AppendCustomSpecials();   // 4.29.18：把配置里的自制词条塞进目录（列表 / 存档 / 条件都复用现成流程）
                AppendCustomSupports();   // 4.29.28：目录重建后自制助战也要重新塞回去（否则助战列表里找不到）
                AppendCustomEquips();     // 4.29.29：自制装备同理
                if (Plugin.DebugMode) { try { System.IO.File.WriteAllLines(System.IO.Path.Combine(Plugin.DataDir, "specials_dump.txt"), Specials.Select(x => x.Name + "	" + x.Key + "	" + x.Desc).ToArray()); } catch { } }
                SpecialTalentMap.Clear();
                foreach (var t in Talents)
                {
                    if (t?.Data == null) continue;
                    string ck = t.Data.CombatSkillKey;
                    if (string.IsNullOrEmpty(ck)) continue;
                    if (!SpecialTalentMap.ContainsKey(ck)) SpecialTalentMap[ck] = t.Id;
                    int us = ck.LastIndexOf('_');
                    if (us > 0)
                    {
                        string bas = ck.Substring(0, us);
                        if (!SpecialTalentMap.ContainsKey(bas)) SpecialTalentMap[bas] = t.Id;
                    }
                }
                var specialKeys = new HashSet<string>(Specials.Select(x => x.Key));
                foreach (var c in Characters)
                {
                    c.DefaultSpecials = new List<string>();
                    if (c.Stat?.TalentItems == null) continue;
                    foreach (var item in c.Stat.TalentItems)
                    {
                        var ti = item?.Data != null ? GetTalent(item.Data.Id) : null;
                        string key = ti?.Data != null ? ti.Data.CombatSkillKey : null;
                        if (string.IsNullOrEmpty(key)) continue;
                        if (specialKeys.Contains(key) && !c.DefaultSpecials.Contains(key))
                            c.DefaultSpecials.Add(key);
                        string suffixed = key + "_" + item.Level;
                        if (specialKeys.Contains(suffixed) && !c.DefaultSpecials.Contains(suffixed))
                            c.DefaultSpecials.Add(suffixed);
                    }
                }
            }

            // ---- battle stages ----
            try
            {
                var config = AccessTools_Field(typeof(CombatManager), "_levelConfig")?.GetValue(manager) as CombatLevelConfig;
                if (config?.List != null)
                {
                    var seenBack = new HashSet<string>();
                    foreach (var level in config.List)
                    {
                        if (level == null || level.BackImage == null) continue;
                        string lname = level.Desc ?? "";
                        if (lname.Contains("童大虫") || lname.Contains("崆峒神威")) continue;
                        if (!seenBack.Add(level.BackImage.name)) continue;
                        Scenes.Add(new SceneInfo
                        {
                            Level = level,
                            Name = level.name,
                            Desc = Zh.S(level.Desc ?? ""),
                            Back = level.BackImage
                        });
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[arena] scene catalog failed: " + e.Message);
            }

            AddCuratedScenes();
            for (int i = 0; i < Scenes.Count && i < BgNames.Length; i++) Scenes[i].Desc = BgNames[i];
            foreach (var sc in Scenes)
                if (SceneNameOverrides.TryGetValue(sc.Name, out var fixedName)) sc.Desc = fixedName;
            Scenes.Sort((a, b) => string.Compare(a.Desc, b.Desc, System.StringComparison.CurrentCulture));

            // ---- battle music ----
            Musics.Clear();
            AddMusicCatalog();

            if (Plugin.DebugMode)
            {
                try
                {
                    var td = Resources.FindObjectsOfTypeAll<CombatTalkingDialog>();
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(Plugin.DataDir, "talkdialogs_dump.txt"),
                        td.Where(x => x != null).Select(x => x.name).ToArray());
                }
                catch { }
                try
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var s in Resources.FindObjectsOfTypeAll<CombatStat>())
                    {
                        if (s == null || string.IsNullOrEmpty(s.Name)) continue;
                        var tl = new List<string>();
                        int tn = 0;
                        if (s.TalentItems != null)
                        {
                            tn = s.TalentItems.Count;
                            foreach (var it in s.TalentItems)
                                if (it?.Data != null) tl.Add(it.Data.Id + ":" + it.Level);
                        }
                        string ctrl = "";
                        string ci = "";
                        try
                        {
                            var prefab = s.CharacterPrefab;
                            if (prefab != null)
                            {
                                var c = prefab.GetComponent<CombatCharacterController>();
                                if (c != null)
                                {
                                    ctrl = c.GetType().Name + ":rightPos=" + c.RightPosition;
                                    ci = "";
                                }
                            }
                        }
                        catch { }
                        sb.AppendLine(string.Join("|", new[] {
                            Loc(s.GetNameKey(), s.Name).Replace("⁠", ""), s.Name, (s.CharacterPrefab != null ? s.CharacterPrefab.name : "-"),
                            "hp=" + s.MaxHealth, "str=" + s.Strength, "sta=" + s.Stamina, "dex=" + s.Dexterity,
                            "talk=" + s.Talking, "fate=" + s.Fate, "def=" + s.Defence,
                            "sword=" + s.Sword, "fist=" + s.Fist, "wpn=" + s.MartialWeapon,
                            "inner=" + s.Internal, "pres=" + s.PoisonResist, "pares=" + s.ParalyzedResist,
                            "train=" + s.Training, "karma=" + s.Karma, "disp=" + s.Disposition, "beh=" + s.Behaviour,
                            "mental=" + s.Mental, "total=" + s.TotalMartial,
                            "talents=" + tn + "[" + string.Join(";", tl) + "]",
                            ctrl, ci,
                        }));
                    }
                    System.IO.File.WriteAllText(System.IO.Path.Combine(Plugin.DataDir, "assets_dump.txt"), sb.ToString());
                }
                catch (Exception ex) { Plugin.Log.LogWarning("[dump] " + ex.Message); }
                var withBack = Scenes.Where(x => x.Back != null).Take(6).Select(x => x.Name + ":" + x.Desc);
                Plugin.Log.LogInfo("[arena] scenes with back: " + string.Join(" | ", withBack));
            }
            BuildEquipCatalog();
            Ready = true;
            Plugin.Log.LogInfo($"[arena] catalog chars={Characters.Count} talents={Talents.Count} books={Books.Count} equips={Equips.Count} supports={Supports.Count} music={Musics.Count} scenes={Scenes.Count}");
        }

        private static void AddMusicCatalog()
        {
            AddCatalog("Danger2", "仙侣宫 哪吒令 龙游浅水");
            AddCatalog("Danger3", "敕召乾坤英雄令");
            AddCatalog("Combat1", "好戏开场");
            AddCatalog("Combat2", "千里不留行");
            AddCatalog("Hopeless1", "传说之下");
            AddCatalog("Boss1", "吾往矣");
            AddCatalog("Boss2", "晚钟声千灯行");
            AddCatalog("Boss3", "恐怖君临");
            AddCatalog("Boss4", "君所愿兮江湖行，最是轻狂不愿醒");
            AddCatalog("Serious1", "唐门薪火自古如今");
            AddCatalog("Intro", "正心而后知己");
            AddCatalog("Serious3", "斩破昙天");
            AddCatalog("Theme1", "某人的传说");
            AddCatalog("Legend1", "子夜寄君书");
            AddCatalog("Legend2", "历劫知侠气");
            AddCatalog("Danger1", "战令堂");
            AddCatalog("Quirky1", "每天都欢似过年");
            AddCatalog("Quirky2", "猜猜无猜心");
            AddCatalog("Old1", "金光裂重云，指天唤霹雳");
            AddCatalog("Hope1", "愿言配德兮，执子协行");
            AddCatalog("Happy1", "春暖花开搓圆圆");
            AddCatalog("Funny1", "得意须尽欢");
            AddCatalog("Happy2", "青山新歌谣");
            AddCatalog("Battle1", "黄沙起云飞扬");
            AddCatalog("Battle2", "最崎岖的路");
            AddCatalog("Normal1", "山中好岁月");
            AddCatalog("Normal2", "青山旧歌谣");
            AddCatalog("Normal3", "雨后松林香");
            AddCatalog("Normal4", "鼎沸烟火气");
            AddCatalog("Normal5", "春以花佐酒，夏邀月同游");
            AddCatalog("Warm1", "余生可庆");
            AddCatalog("Warm2", "帐中梦守人");
            AddCatalog("Dawn1", "一呼百诺西武林");
            AddCatalog("Mystery1", "方外执棋手");
            AddCatalog("Cool1", "龙卷疯");
            AddCatalog("Mall1", "锦绣织岁，玄烛照心");
            AddCatalog("Gloomy1", "窗影灯深处");
            AddCatalog("Gloomy2", "鬼门开");
            AddCatalog("Sad1", "谢幕时分雨花零落");
        }

        private static void AddCatalog(string key, string name)
        {
            Musics.Add(new MusicInfo { Key = key, Name = Zh.S(name), Data = null });
        }

        private static void AddMusic(MusicData m, HashSet<string> seen)
        {
            if (m == null || string.IsNullOrEmpty(m.Key)) return;
            if (!seen.Add(m.Key)) return;
            if (m.Key == "GameOver1" || m.Key == "Victory2" || m.Key == "Victory1") return;
            string n = string.IsNullOrEmpty(m.name) ? m.Key : m.name;
            if (m.Key == "Victory1" || n.Contains("胜利_001")) return;
            if (MusicDisplayNames.TryGetValue(m.Key, out var dn) && !string.IsNullOrEmpty(dn)) n = dn;
            Musics.Add(new MusicInfo { Data = m, Name = Zh.S(n), Key = m.Key });
        }

        private static readonly Dictionary<string, string> MusicDisplayNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Serious1"] = "唐门薪火自古如今",
            ["Intro"] = "正心而后知己",
            ["Serious3"] = "斩破昙天",
            ["Themel"] = "某人的传说",
            ["Theme1"] = "某人的传说",
            ["Legend1"] = "子夜寄君书",
            ["Legend2"] = "历劫知侠气",
            ["Danger1"] = "战令堂",
            ["Danger2"] = "仙侣宫 哪吒令 龙游浅水",
            ["Danger3"] = "敕召乾坤英雄令",
            ["Quirky1"] = "每天都欢似过年",
            ["Quirky2"] = "猜猜无猜心",
            ["Old1"] = "金光裂重云，指天唤霹雳",
            ["Hope1"] = "愿言配德兮，执子协行",
            ["Happ1"] = "春暖花开搓圆圆",
            ["Funny1"] = "得意须尽欢",
            ["Happ2"] = "青山新歌谣",
            ["Battle1"] = "黄沙起云飞扬",
            ["Battle2"] = "最崎岖的路",
            ["Combat1"] = "好戏开场",
            ["Combat2"] = "千里不留行",
            ["Normal1"] = "山中好岁月",
            ["Normal2"] = "青山旧歌谣",
            ["Normal3"] = "雨后松林香",
            ["Normal4"] = "鼎沸烟火气",
            ["Normal5"] = "春以花佐酒，夏邀月同游",
            ["Warm1"] = "余生可庆",
            ["Warm2"] = "帐中梦守人",
            ["Dawn1"] = "一呼百诺西武林",
            ["Mystery1"] = "方外执棋手",
            ["Hopeless1"] = "传说之下",
            ["Cool1"] = "龙卷疯",
            ["Mall1"] = "锦绣织岁，玄烛照心",
            ["Gloomy1"] = "窗影灯深处",
            ["Gloomy2"] = "鬼门开",
            ["Sad1"] = "谢幕时分雨花零落",
            ["Boss1"] = "吾往矣",
            ["Boss2"] = "晚钟声千灯行",
            ["Boss3"] = "恐怖君临",
            ["Boss4"] = "君所愿兮江湖行，最是轻狂不愿醒"
        };

        private static readonly Dictionary<string, string> SceneNameOverrides = new Dictionary<string, string>
        {
            { "CL_S2901_03_04", "大街 夜晚" },
            { "CL_0002", "唐门后山" },
            { "CL_S0208_02_01", "唐门栈道 夜晚" },
            { "CL_S0603_01", "客栈门口 白天" },
            { "CL_S2901_03_03", "客栈门口 夜晚" },
            { "CL_S2502_01", "雪山" },
            { "CL_S0208_05_01", "黑暗环境" },
            { "CL_S2300_01", "唐门栈道 白天" },
            { "CL_S2321_02", "襄阳" },
            { "CL_1513_01", "崆峒1 夜晚" },
        };

        private static readonly string[] BgNames =
        {
            "崆峒1 夜晚", "大街 白天", "树林1 白天", "后山", "树林2 白天", "客栈", "崆峒1 白天", "唐门操场 白天", "峨嵋", "唐门操场 夜晚", "树林1 夜晚", "唐门炼丹房", "青城", "唐门地牢", "唐门屋顶", "黑暗环境", "夕阳", "眉山之巅", "崆峒2 夜晚", "崆峒2 白天", "唐门练功塔", "唐门吊桥 夜晚", "客栈门口 白天", "唐门吊桥 白天", "襄阳", "雪山", "客栈门口 夜晚", "大街 夜晚"
        };

        private static void AddCuratedScenes()
        {
            string[][] defs =
            {
                new[] { "Combat/back_combat_section_01_center_day", "战斗背景·白天" },
                new[] { "Combat/back_combat_section_01_center_night", "战斗背景·夜晚" },
            };
            var curated = new System.Collections.Generic.List<SceneInfo>();
            var seen = new HashSet<string>(Scenes.Where(x => x.Back != null && x.Back.name != null).Select(x => x.Back.name));
            foreach (var d in defs)
            {
                string shortName = d[0].Substring(d[0].LastIndexOf('/') + 1);
                if (seen.Contains(shortName)) continue;
                curated.Add(new SceneInfo
                {
                    Name = "BG:" + d[0],
                    Desc = d[1],
                    AddressKey = "Assets/__Project/Images/Background/" + d[0] + ".png"
                });
            }
            Scenes.InsertRange(0, curated);
        }

        public static void EnsureBack(SceneInfo scene, Action<Sprite> done)
        {
            if (scene == null) return;
            if (scene.Back != null)
            {
                done?.Invoke(scene.Back);
                return;
            }
            if (string.IsNullOrEmpty(scene.AddressKey)) return;
            try
            {
                int gen = _spriteGen;
                var op = Addressables.LoadAssetAsync<Sprite>(scene.AddressKey);
                TrackSpriteHandle(op);
                op.Completed += o =>
                {
                    // 4.23.94：期间已经离场/换场景（ReleaseSpriteHandles 会 +1）→ 这张图不要了，
                    // 既不能写回 scene.Back，也不能再回调给已经过期的界面。
                    if (gen != _spriteGen)
                    {
                        Plugin.Log.LogInfo("[bg] stale load ignored " + scene.AddressKey);
                        return;
                    }
                    if (o.Status == AsyncOperationStatus.Succeeded && o.Result != null)
                    {
                        scene.Back = o.Result;
                        done?.Invoke(o.Result);
                    }
                    else
                    {
                        Plugin.Log.LogWarning("[bg] load failed " + scene.AddressKey + " " + o.Status);
                    }
                };
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[bg] load exception " + e.Message);
            }
        }

        public static SceneInfo GetScene(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return Scenes.FirstOrDefault(x => x.Name == name) ?? Scenes.FirstOrDefault(x => x.Desc == name);
        }

        public static MusicInfo GetMusic(int index)
        {
            return index >= 0 && index < Musics.Count ? Musics[index] : null;
        }

        public static Sprite GetAvatar(CharacterInfo c)
        {
            if (c == null) return null;
            if (c.AvatarSprite != null) return c.AvatarSprite;
            if (!c.AvatarLoading && c.Stat != null && !string.IsNullOrEmpty(c.Stat.AvatarAddressKey))
            {
                c.AvatarLoading = true;
                try
                {
                    var op = Addressables.LoadAssetAsync<Sprite>(c.Stat.AvatarAddressKey);
                    TrackSpriteHandle(op);
                    op.Completed += o => { if (o.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded) c.AvatarSprite = o.Result; c.AvatarLoading = false; };
                }
                catch { c.AvatarLoading = false; }
            }
            return c.Stat != null ? c.Stat.HeadImage : null;
        }

        /// <summary>4.29.43：自制助战沿用原版助战栏的人物头像（HeadImage）。不再异步替换成状态立绘或改 UI 缩放；未选或人物找不到时返回 null（回退默认图标）。</summary>
        public static Sprite CustomAvatarSprite(CustomSpecialDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.avatar)) return null;
            var ch = GetCharacter(def.avatar.Trim());
            return ch == null || ch.Stat == null ? null : ch.Stat.HeadImage;
        }

        private static Dictionary<string, List<string>> _talkKeys = new Dictionary<string, List<string>>();
        public static string TalkLineFor(string charId)
        {
            try
            {
                if (string.IsNullOrEmpty(charId)) return null;
                var c = GetCharacter(charId);
                string id = c != null ? c.Id : charId;
                string cap = char.ToUpperInvariant(id[0]) + id.Substring(1);
                var cands = new List<string> { cap, id };
                if (id.StartsWith("brother")) cands.Add("Brother" + id.Substring(7));
                if (id.StartsWith("girl")) cands.Add("Girl" + id.Substring(4));
                if (id.StartsWith("special"))
                {
                    string num = id.Substring(7);
                    cands.Add("Special" + num);
                    int n; if (int.TryParse(num, out n)) { cands.Add("Special" + n.ToString("000")); cands.Add("Special" + n.ToString("00")); }
                }
                string nm = c?.Name ?? "";
                var fac = new (string k, string p)[] { ("唐门","Trainee1"),("嵩山","Trainee2"),("点苍","Trainee3"),("全真","Trainee4"),("青城","Trainee5"),("飞天","Trainee6"),("夺魄","Trainee7"),("铁拳","Trainee8"),("玄功","Trainee9"),("南宫","Trainee10"),("锦香","Trainee11"),("丐帮","Trainee12") };
                foreach (var f in fac) if (nm.Contains(f.k)) cands.Add(f.p);
                foreach (var cand in cands)
                {
                    if (!HasTalkKey(cand)) continue;
                    List<string> keys;
                    if (!_talkKeys.TryGetValue(cand, out keys))
                    {
                        keys = new List<string>();
                        for (int i = 1; i <= 30; i++)
                        {
                            string k = cand + "_" + i.ToString("000");
                            string full = "CombatTalking/" + k;
                            string t = LocalizationManager.Instance?.LocaleResolver?.GetString(full);
                            if (!string.IsNullOrEmpty(t) && t != full) keys.Add(k);
                        }
                        _talkKeys[cand] = keys;
                    }
                    if (keys.Count == 0) continue;
                    string line = Loc("CombatTalking/" + keys[UnityEngine.Random.Range(0, keys.Count)], "");
                    if (!string.IsNullOrEmpty(line) && !line.Contains("未知") && !line.StartsWith("[")) return line;
                }
            }
            catch { }
            return null;
        }

        private static bool HasTalkKey(string prefix)
        {
            try
            {
                var lm = LocalizationManager.Instance;
                if (lm?.LocaleResolver == null) return false;
                string full = "CombatTalking/" + prefix + "_001";
                string t = lm.LocaleResolver.GetString(full);
                return !string.IsNullOrEmpty(t) && t != full;
            }
            catch { return false; }
        }

        private static readonly Dictionary<string, (string[] normal, string[] stop, string[] attacked)> ScriptedTalk =
            new Dictionary<string, (string[], string[], string[])>
        {
            ["唐布衣"] = (
                new[] {
                    "噗哈哈，抱歉，我看到你的脸就想笑，先休战一下，呼——呼——好了。",
                    "师弟，和人比武的时候表情庄重点，不要再无缘无故长那么奇怪害人想笑了。",
                    "注意啦，金钱镖要打你坛中穴——！被～骗～哈哈哈哈！",
                    "你的钱包掉了……啊，抱歉我看错了。不是钱包，是你的脑子掉出来了。",
                    "师弟，留心了喔～",
                    "金钱镖，打你胸口坛中、后脑风池。",
                    "脱手镖，射你脚底。",
                    "哎小心呐，我在地上撒了似草针，我还以为你看到了。",
                    "全弹发射！哈哈哈哈哈！",
                    "飞燕！流星──金钱镖！被骗～哈哈哈哈！"
                },
                new[] { "师弟我跟你讲噢噢噢噢！！你竟然趁我讲话暗算我！" },
                new[] { "呵～有意思！", "哈哈哈！", "还真会说啊！" }),
            ["唐铮"] = (
                new[] {
                    "窝囊的废物，去死。",
                    "碍眼的杂碎，滚开。",
                    "无能到这种地步，真让我连骂你都词穷。",
                    "我想到你的用处了──你的尸体可以拿来种花吧。",
                    "你呼出的气比毒烟更毒，别靠近我。"
                },
                new string[0], new string[0]),
            ["唐升"] = (
                new[] {
                    "施诸已而不愿，亦勿施于人。师弟，你好自为之。否则唐门便容得下你，老天也怕不容。",
                    "君子坦荡荡，小人长戚戚！师弟，你若胸怀坦荡，天下无事可愁。反之时时心怀忧患，畏惧天谴，如何抬头挺胸做人？",
                    "好学近乎知，力行近乎仁，知耻近乎勇乎。师弟，你无知不仁又不知耻……唉，不知道怎么说你。",
                    "凡事豫则立，不豫则废，故天下之人莫若汝废。",
                    "君子周而不比，小人比而不周。师弟，你既不比又不周，做人太过失败。",
                    "君子喻于义，小人喻于利。师弟，你可不要迷失本心！",
                    "朽木不可雕也！",
                    "是可忍也，孰不可忍也？",
                    "师弟，看我袖底扇！",
                    "小不忍则乱大谋，我可是有后着扣在手里的，师弟你得留心了。",
                    "那招才不是这样使的，你别乱用教坏其他师弟妹！",
                    "师弟留心！我可不留手啦！",
                    "我这一记折扇下去，你可能会死。",
                    "汝待我以横逆，则君子必自反也！",
                    "汝与禽兽奚择哉？吾于禽兽又何难焉！",
                    "呜呼！人头畜鸣！"
                },
                new[] { "我、我还在说话，师弟你干甚么！" },
                new[] { "不学诗，无以言，师弟你还是说人话吧。", "人而无仪，不死何为？" }),
            ["唐默铃"] = (
                new[] { "我讨厌你。", "走开。", "气。" },
                new string[0], new string[0]),
            ["万里鹏程"] = (
                new[] {
                    "我要打死你！",
                    "我要把你揉成蹴鞠！",
                    "吼噢噢噢——！！",
                    "老子今日要把你给活活打死！",
                    "小心啦，我这鹰爪手连枪头都拧得下来！",
                    "妖邪，伏诛吧！",
                    "阿弥陀佛，老夫这就超度你这可怜东西！"
                },
                new[] { "唔，好样的，瞧准了我换气的空档吗？" },
                new[] { "打就打，废话恁地多！" }),
            ["唐惟元"] = (
                new[] {
                    "给我一百钱，我就少打你一拳。",
                    "给我五百钱，我就假装让你打一拳。",
                    "给我三千钱，我就假装输给你。",
                    "把钱交出来！把钱交出来！看我肥龙探囊手！",
                    "胜者去搜刮败者身上的钱包并缴获道具是合情合理的，对吧？",
                    "我赌一百文钱，你会输。",
                    "可是我赔医药费的喔！"
                },
                new[] { "钱……咿啊！" },
                new[] { "你就猖狂啊，等下我连本带利讨回。", "你想让我气到中风，想得倒美！" }),
            ["江湖少侠"] = (
                new[] {
                    "小爷我一出手，你就只能倒下变尸体！",
                    "像你这种江湖杂鱼臭虾，本来小爷都不屑动手！",
                    "你怎么还没死？太不识趣了！",
                    "再挣扎也没用，只会让你死得更难看而已！"
                },
                new string[0], new string[0]),
            ["袁无宪"] = (
                new[] {
                    "小爷我一出手，你就只能倒下变尸体！",
                    "像你这种江湖杂鱼臭虾，本来小爷都不屑动手！",
                    "你怎么还没死？太不识趣了！",
                    "再挣扎也没用，只会让你死得更难看而已！"
                },
                new string[0], new string[0]),
            ["丹霞子"] = (
                new[] { "火龙仙法，天眼开！哦哦……我看见了！你的真身……就是大粪修练成的妖精，大便精！" },
                new string[0], new string[0]),
            ["南宫已"] = (
                new[] {
                    "你不过是唐门养的狗，一只长得特丑的杂种狗！",
                    "你只管得意吧，你这种废物一辈子也不会有出息！",
                    "哈，不痛不痒，你是娘们吗？使点劲吧没卵的！",
                    "我不用出手都能活活震死你这蝼蚁呀！",
                    "狐假虎威的杂鱼，有种的一刀杀了我呀～不敢是吧？懦夫。"
                },
                new string[0], new string[0]),
            ["听海生"] = (
                new[] {
                    "唐门妖人，你们心中一点正气也无，就让我来替天行道！",
                    "人剑合一！杀！",
                    "听见了吗？我的剑在对我说：你数息之间就会死！",
                    "点苍侠影飞神剑，破虏定邦撼中原！",
                    "我今日就要拿你鲜血，为我宝剑开锋！"
                },
                new string[0], new string[0]),
            ["颜疆"] = (
                new[] {
                    "丑八怪去死，看我飞天脚把你一脚踹进地府！",
                    "我都还没有出脚，你就已经面目全非了！",
                    "火龙仙法，天眼开！哦哦……我看见了！" + "\n" + "你的真身……就是大粪修练成的妖精，大便精！"
                },
                new string[0], new string[0]),
            ["余麟"] = (
                new[] {
                    "鬼门还没开，你个丑鬼就急不可耐窜出头来！",
                    "看我以夺魄爪将你拘回阴曹地府去受刑！",
                    "我要钩出你的肠子当跳绳！"
                },
                new string[0], new string[0]),
            ["童大虫"] = (
                new[] {
                    "看什么看，信不信老子打扁你！",
                    "打到你脑浆流出来！",
                    "像你这种没吃饭的，一搥子下去就死！",
                    "一搥敲烂你的头盖骨！"
                },
                new string[0], new string[0]),
            ["鞠冬音"] = (
                new[] {
                    "拂尘就是专门用来扫除脏东西的，看招！",
                    "秽物！去！",
                    "你怎配与我动手，认输……不，自裁吧。"
                },
                new string[0], new string[0]),
            ["蛇"] = (
                new[] { "嘶嘶" },
                new string[0], new[] { "……。" }),
            ["狼"] = (
                new[] { "呼噜噜﹍" },
                new string[0], new[] { "……。" }),
            ["野猪"] = (
                new[] { "呼噜噜﹍" },
                new string[0], new[] { "……。" }),
            ["火闪电"] = (
                new string[0],
                new string[0], new[] { "……。" }),
        };

        private static readonly string[] CommonTalk =
        {
            "你这家伙光是活着，就拉低我宋人的平均质量！",
            "为了大家好，你应该去死才对。\n你凭什么活着伤害大家的眼睛？",
            "你娘真不是个东西，见你长这么丑，生下来就应该掐死。\n你以为被生下来就有资格活吗！真不要脸！",
            "我给你一个机会，自裁。我不想被你的臭血弄脏双手。",
            "甭跟我说啥善恶，你光是长这尊容，就罪该万死！",
            "我有一个疑问：你凭什么活到现在没被人打死？\n我见了你就一股杀意涌上心头。",
            "好了啦杂鱼，命到底是有多便宜，收钱替唐门这种武林之耻跟人厮拼。",
            "唐门的就没一个好东西，尤其是你！又弱又丑学人家混什么江湖！",
            "吃屎啦你！",
            "人可以不好看，甚至可以丑，但是丑也不能逾越人的范畴吧。\n你不能长成这德行，自称是人。",
            "让你这种人活着，会带起歪风，必须立刻肃清你！",
            "你这是丑吗？你这是纯纯恶心人！你要不要脸啊你，还学人家混江湖！",
            "因为你长太丑了，妨害风化，所以我要去号召武林群侠，抵制唐门！",
            "唐门怎么收了你这么个货色，可见江湖传闻，唐门式微不假！",
            "第一眼就不讨喜，根本懒得看你内在有多好了。\n直接砍死，还管你人品能多正直。"
        };

        // 4.23.11：ScriptedTalk 里写死的中文台词，在官方表 CombatTalking_zh-cn 里对应的 key。
        // 取台词时先按键查当前语言（繁体走 zh-tw 官方原文），表里没有才用写死的中文兜底。
        // null = 这句没有对应 key（自己编的台词，或与官方文案有出入）。
        private static readonly Dictionary<string, (string[] normal, string[] stop, string[] attacked)> ScriptedTalkKeys =
            new Dictionary<string, (string[] normal, string[] stop, string[] attacked)>
        {
            ["唐布衣"] = (new string[] { null, null, null, null, "Brother1_104", "Brother1_105", "Brother1_106", null, "Brother1_108", "Brother1_109" }, new string[] { null }, new string[] { "F002", "F003", "F004" }),
            ["唐铮"] = (new string[] { "Brother2_001", "Brother2_002", "Brother2_003", "Brother2_004", "Brother2_005" }, null, null),
            ["唐升"] = (new string[] { null, null, null, "Brother3_004", "Brother3_005", "Brother3_006", "Brother3_007", "Brother3_201", "Brother3_202", "Brother3_203", "Brother3_204", "Brother3_100", "Brother3_101", "Brother3_102", "Brother3_103", "Brother3_105" }, new string[] { "E007" }, new string[] { "F014", "F015" }),
            ["唐默铃"] = (new string[] { "Sister_101", "Sister_102", "Sister_103" }, null, null),
            ["万里鹏程"] = (new string[] { "Special_101", null, "Special_103", "Special_104", "Special_105", "Special_106", null }, new string[] { "E006" }, new string[] { "F012" }),
            ["唐惟元"] = (new string[] { "Brother4_001", "Brother4_002", "Brother4_003", "Brother4_004", "Brother4_100", "Brother4_101", null }, new string[] { "E003" }, new string[] { "F005", "F006" }),
            ["江湖少侠"] = (new string[] { "Ranger1_001", "Ranger1_002", "Ranger1_003", "Ranger1_004" }, null, null),
            ["袁无宪"] = (new string[] { "Ranger1_001", "Ranger1_002", "Ranger1_003", "Ranger1_004" }, null, null),
            ["丹霞子"] = (new string[] { null }, null, null),
            ["南宫已"] = (new string[] { "Special835_001", "Special835_002", "Special835_003", "Special835_004", "Special835_005" }, null, null),
            ["听海生"] = (new string[] { "Trainee3_001", "Trainee3_002", "Trainee3_003", "Trainee3_004", "Trainee3_005" }, null, null),
            ["颜疆"] = (new string[] { "Trainee6_001", "Trainee6_002", null, null, null }, null, null),
            ["余麟"] = (new string[] { "Trainee7_001", "Trainee7_002", "Trainee7_003" }, null, null),
            ["童大虫"] = (new string[] { "Trainee8_001", "Trainee8_002", "Trainee8_003", "Trainee8_004" }, null, null),
            ["鞠冬音"] = (new string[] { "Trainee9_001", "Trainee9_002", "Trainee9_003" }, null, null),
            ["蛇"] = (new string[] { "P002" }, new string[] { "F010" }, null),
            ["狼"] = (new string[] { "P001" }, new string[] { "F010" }, null),
            ["野猪"] = (new string[] { "P001" }, new string[] { "F010" }, null),
            ["火闪电"] = (new string[] { "F010" }, null, null),
        };

        public static string CommonLine()
        {
            return CommonTalk[UnityEngine.Random.Range(0, CommonTalk.Length)];
        }

        public static bool IsScriptedName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var kv in ScriptedTalk) if (name.Contains(kv.Key)) return true;
            return false;
        }

        public static string ScriptedAutoLine(string name)
        {
            if (string.IsNullOrEmpty(name) || !name.Contains("万里鹏程")) return null;
            // 4.23.11：优先用官方台词的 G008（繁体自动走 zh-tw），表里没有才用写死的中文
            string official = Zh.Table("CombatTalking/G008");
            return string.IsNullOrEmpty(official) ? "佛也发火！" : official;
        }

        public static string ScriptedLine(string name, int kind)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var kv in ScriptedTalk)
            {
                if (!name.Contains(kv.Key)) continue;
                string[] arr = kind == 0 ? kv.Value.normal : (kind == 1 ? kv.Value.stop : kv.Value.attacked);
                if (arr == null || arr.Length == 0) return null;
                int pick = UnityEngine.Random.Range(0, arr.Length);
                // 4.23.11：写死的台词也有官方 key，先按键取当前语言（繁体 = zh-tw 原文），取不到才用中文兜底
                if (ScriptedTalkKeys.TryGetValue(kv.Key, out var ks))
                {
                    string[] karr = kind == 0 ? ks.normal : (kind == 1 ? ks.stop : ks.attacked);
                    if (karr != null && pick < karr.Length && !string.IsNullOrEmpty(karr[pick]))
                    {
                        string official = Zh.Table("CombatTalking/" + karr[pick]);
                        if (!string.IsNullOrEmpty(official)) return official;
                    }
                }
                return arr[pick];
            }
            return null;
        }

        // ------------------------------------------------------------------
        //  台词覆盖（4.23.2）：按人物名把「嘴攻 / 嘴功被中断 / 被嘴攻」换成原游戏现成的台词键。
        //  Normal = null → 不动嘴攻台词；Normal 为空数组 → 移除嘴攻台词（不再喊话）；
        //  Stop / Attacked = null → 不动；否则固定用这几句里的随机一句。
        //  键名是本地化键去掉「CombatTalking/」前缀的形式，例如 Trainee1_001。
        //  优先级高于 ScriptedTalk（脚本台词是写死的中文，这里要换成原游戏台词）。
        // ------------------------------------------------------------------
        internal sealed class TalkOverride
        {
            public string[] Normal;
            public string[] Stop;
            public string[] Attacked;
            public string[] Auto;        // 愤怒时自动攻击的台词
            // true：这个人的被嘴攻 / 嘴功被打断保持原版，不吃 4.23.3 的全局默认
            public bool KeepOriginal;
        }

        private static readonly HashSet<string> _talkOverrideHit = new HashSet<string>();

        // 没在表里单独指定的「被嘴攻 / 嘴功被中断」：大部分人物统一用这两句
        private static readonly string[] TalkDefaultAttacked = K("F001");   // 呜……
        private static readonly string[] TalkDefaultStop = K("E001");       // 看我的……呜挖！！

        private static TalkOverride Ov(string[] normal, string[] stop, string[] attacked, string[] auto = null)
        {
            return new TalkOverride { Normal = normal, Stop = stop, Attacked = attacked, Auto = auto };
        }

        /// <summary>只改嘴攻，被嘴攻 / 被打断保持原版（不吃全局默认）。</summary>
        private static TalkOverride OvKeep(string[] normal)
        {
            return new TalkOverride { Normal = normal, KeepOriginal = true };
        }

        private static string[] K(params string[] keys) { return keys; }

        private static Dictionary<string, TalkOverride> _talkOverrides;

        private static Dictionary<string, TalkOverride> TalkOverrides
        {
            get
            {
                if (_talkOverrides != null) return _talkOverrides;
                var d = new Dictionary<string, TalkOverride>(StringComparer.Ordinal);
                // 动物：不喊嘴攻台词，只用叫声
                d["狼"] = Ov(new string[0], K("P001"), K("P001"));
                d["野猪"] = Ov(new string[0], K("P001"), K("P001"));
                d["蛇"] = Ov(new string[0], K("P002"), K("P002"));
                // 火闪电：嘴攻 / 被中断 / 被嘴攻 都用叫声
                d["火闪电"] = Ov(K("FireBird_001"), K("FireBird_001"), K("FireBird_001"));
                // 唐门弟子系
                d["唐大鲸"] = Ov(K("Trainee1_001", "Trainee1_002", "Trainee1_003", "Trainee1_004"), null, null);
                d["唐娇娇"] = Ov(K("Trainee1_001", "Trainee1_002", "Trainee1_003", "Trainee1_004"), null, null);
                d["唐衫"] = Ov(K("Trainee1_001", "Trainee1_002", "Trainee1_003", "Trainee1_004"), null, null);
                // 4.23.17：唐门女弟子 / 唐芳 也走 Trainee1 的一套嘴攻
                d["唐门女弟子"] = Ov(K("Trainee1_001", "Trainee1_002", "Trainee1_003", "Trainee1_004"), null, null);
                d["唐芳"] = Ov(K("Trainee1_001", "Trainee1_002", "Trainee1_003", "Trainee1_004"), null, null);
                d["狄傲"] = Ov(K("Trainee1_001", "Trainee1_002", "Trainee1_003", "Trainee1_004"), null, null);
                d["许大鲸"] = Ov(K("Trainee13_001", "Trainee13_002", "Trainee13_003"), null, null);
                // 唐铮（二师兄）：嘴攻 Brother2_001~005，被嘴攻 F005，被打断 E005（4.23.13）
                d["唐铮"] = Ov(K("Brother2_001", "Brother2_002", "Brother2_003", "Brother2_004", "Brother2_005"),
                    K("E005"), K("F005"));
                d["唐默铃"] = Ov(K("S100", "S101", "S102"), K("E005"), K("F010", "F011"));
                d["龙渊"] = Ov(K("C001", "A008", "C010", "C012", "C007"), null, null);
                // 名字显示成「？？？」的神秘人：同样的龙渊那套台词
                d["？？？"] = Ov(K("C001", "A008", "C010", "C012", "C007"), null, null);
                d["???"] = Ov(K("C001", "A008", "C010", "C012", "C007"), null, null);
                // 火龙仙君 / 颜疆 / 丹霞子 / 飞天弟子：飞天脚那套（4.23.14 补 颜疆、飞天弟子）
                d["火龙仙君"] = Ov(K("Trainee6_001", "Trainee6_002", "Trainee6_003"), null, null);
                d["颜疆"] = Ov(K("Trainee6_001", "Trainee6_002", "Trainee6_003"), null, null);
                d["丹霞子"] = Ov(K("Trainee6_001", "Trainee6_002", "Trainee6_003"), null, null);
                d["飞天弟子"] = Ov(K("Trainee6_001", "Trainee6_002", "Trainee6_003"), null, null);
                // 万里鹏程：嘴攻 Special_105~107，被嘴攻 F012/F013，被打断 E006，愤怒自动攻击 G008（4.23.6）
                d["万里鹏程"] = Ov(K("Special_105", "Special_106", "Special_107"),
                    K("E006"), K("F012", "F013"), K("G008"));
                d["石公远"] = Ov(K("Special_101", "Special_102", "Special_103", "Special_104"),
                    K("E004"), K("F007", "F008", "F009"));
                // 铁拳弟子 / 铁拳老弟子（4.23.14 补 铁拳弟子）
                d["铁拳弟子"] = Ov(K("Trainee8_001", "Trainee8_002", "Trainee8_003", "Trainee8_004"), null, null);
                d["铁拳老弟子"] = Ov(K("Trainee8_001", "Trainee8_002", "Trainee8_003", "Trainee8_004"), null, null);
                // 丐帮弟子 / 丐帮长老（4.23.14）
                d["丐帮弟子"] = Ov(K("Trainee12_001", "Trainee12_002", "Trainee12_003", "Trainee12_004", "Trainee12_005"), null, null);
                d["丐帮长老"] = Ov(K("Trainee12_001", "Trainee12_002", "Trainee12_003", "Trainee12_004", "Trainee12_005"), null, null);
                // 袁无宪 / 江湖少侠（4.23.14）
                d["袁无宪"] = Ov(K("Ranger1_001", "Ranger1_002", "Ranger1_003", "Ranger1_004"), null, null);
                d["江湖少侠"] = Ov(K("Ranger1_001", "Ranger1_002", "Ranger1_003", "Ranger1_004"), null, null);

                // ==== 4.23.15：各门派弟子 / 长老 ====
                // 夺魄门
                d["夺魄弟子"] = Ov(K("Trainee7_001", "Trainee7_002", "Trainee7_003"), null, null);
                d["余麟"] = Ov(K("Trainee7_001", "Trainee7_002", "Trainee7_003"), null, null);
                d["第三香"] = Ov(K("Trainee7_001", "Trainee7_002", "Trainee7_003"), null, null);
                // 玄功门
                d["玄功弟子"] = Ov(K("Trainee9_001", "Trainee9_002", "Trainee9_003"), null, null);
                d["鞠冬音"] = Ov(K("Trainee9_001", "Trainee9_002", "Trainee9_003"), null, null);
                // 嵩山派
                d["嵩山弟子"] = Ov(K("Trainee2_001", "Trainee2_002", "Trainee2_003", "Trainee2_004"), null, null);
                // 青城派
                d["青城弟子"] = Ov(K("Trainee5_001", "Trainee5_002", "Trainee5_003", "Trainee5_004"), null, null);
                // 点苍派
                d["点苍弟子"] = Ov(K("Trainee3_001", "Trainee3_002", "Trainee3_003", "Trainee3_004", "Trainee3_005"), null, null);
                d["听海生"] = Ov(K("Trainee3_001", "Trainee3_002", "Trainee3_003", "Trainee3_004", "Trainee3_005"), null, null);
                // 全真教
                d["全真弟子"] = Ov(K("Trainee4_001", "Trainee4_002", "Trainee4_003"), null, null);
                d["全真长老"] = Ov(K("Trainee4_001", "Trainee4_002", "Trainee4_003"), null, null);
                // 南宫家
                d["南宫家丁"] = Ov(K("Trainee10_001", "Trainee10_002", "Trainee10_003", "Trainee10_004", "Trainee10_005"), null, null);
                d["南宫己"] = Ov(K("Special835_001", "Special835_002", "Special835_003", "Special835_004", "Special835_005"), null, null);
                // 锦香宫
                d["锦香弟子"] = Ov(K("Trainee11_001", "Trainee11_002", "Trainee11_003", "Trainee11_004"), null, null);
                // 唐布衣（大师兄）：嘴攻 Brother1_100~109，被嘴攻 F003/F004，被打断 E002（4.23.13）
                d["唐布衣"] = Ov(K("Brother1_100", "Brother1_101", "Brother1_102", "Brother1_103",
                        "Brother1_104", "Brother1_105", "Brother1_106", "Brother1_107",
                        "Brother1_108", "Brother1_109"),
                    K("E002"), K("F003", "F004"));
                // 唐升（三师兄）：嘴攻 Brother3_001~007 / 201~204 / 100~105，被嘴攻 F014/F015，被打断 E007（4.23.13）
                d["唐升"] = Ov(K("Brother3_001", "Brother3_002", "Brother3_003", "Brother3_004",
                        "Brother3_005", "Brother3_006", "Brother3_007",
                        "Brother3_201", "Brother3_202", "Brother3_203", "Brother3_204",
                        "Brother3_100", "Brother3_101", "Brother3_102",
                        "Brother3_103", "Brother3_104", "Brother3_105"),
                    K("E007"), K("F014", "F015"));
                // 唐惟元（四师兄）：嘴攻 Brother4_001~004 / 100~102，被嘴攻 F005/F006，被打断 E003（4.23.13）
                d["唐惟元"] = Ov(K("Brother4_001", "Brother4_002", "Brother4_003", "Brother4_004",
                        "Brother4_100", "Brother4_101", "Brother4_102"),
                    K("E003"), K("F005", "F006"));
                _talkOverrides = d;
                return d;
            }
        }

        /// <summary>按人物名找台词覆盖：先精确匹配，再找名字里包含的最长键。</summary>
        internal static TalkOverride FindTalkOverride(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var d = TalkOverrides;
            TalkOverride ov;
            string plain = name.Replace("\u2060", "");
            if (d.TryGetValue(plain, out ov)) return ov;
            // 4.23.13：繁中模式里名字可能是「唐陞」这类官方繁体写法，先转回简体再匹配
            string simp = Zh.Key(plain);
            if (simp != plain)
            {
                if (d.TryGetValue(simp, out ov)) return ov;
                plain = simp;
            }
            string best = null;
            TalkOverride found = null;
            foreach (var kv in d)
            {
                if (!plain.Contains(kv.Key)) continue;
                if (best != null && kv.Key.Length <= best.Length) continue;
                best = kv.Key;
                found = kv.Value;
            }
            return found;
        }

        /// <summary>该人物是否被要求「不再喊嘴攻台词」。</summary>
        public static bool TalkOverrideSilent(string name)
        {
            var ov = FindTalkOverride(name);
            return ov != null && ov.Normal != null && ov.Normal.Length == 0;
        }

        /// <summary>把覆盖里的台词键翻成本地化文本；kind：0 嘴攻 / 1 嘴功被中断 / 2 被嘴攻。</summary>
        public static string TalkOverrideLine(string name, int kind)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var ov = FindTalkOverride(name);
            if (ov != null && ov.KeepOriginal && kind != 0) return null;   // 回调成原版
            string[] keys = ov == null ? null
                : (kind == 0 ? ov.Normal : (kind == 1 ? ov.Stop : ov.Attacked));
            // 嘴攻只按表来；被中断 / 被嘴攻没单独指定时用「大部分人物」的默认台词
            if (keys == null && kind != 0) keys = kind == 1 ? TalkDefaultStop : TalkDefaultAttacked;
            if (keys == null || keys.Length == 0) return null;
            string key = keys[UnityEngine.Random.Range(0, keys.Length)];
            string full = "CombatTalking/" + key;
            string line = Loc(full, "");
            if (string.IsNullOrEmpty(line) || line == full) return null;
            return line;
        }

        /// <summary>愤怒时自动攻击的台词（覆盖表里指定过才有）。</summary>
        public static string TalkOverrideAuto(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var ov = FindTalkOverride(name);
            if (ov == null || ov.Auto == null || ov.Auto.Length == 0) return null;
            string key = ov.Auto[UnityEngine.Random.Range(0, ov.Auto.Length)];
            string full = "CombatTalking/" + key;
            string line = Loc(full, "");
            if (string.IsNullOrEmpty(line) || line == full) return null;
            return line;
        }

        /// <summary>这个人的被嘴攻 / 被打断是否保持原版（不走覆盖表也不走全局默认）。</summary>
        public static bool TalkKeepOriginal(string name)
        {
            var ov = FindTalkOverride(name);
            return ov != null && ov.KeepOriginal;
        }

        /// <summary>按覆盖表造一份自己的台词资产（不改共享资源）。</summary>
        private static void ApplyTalkOverride(CharacterInfo c)
        {
            if (c == null) return;
            if (c.Key == PlayerKey) return;   // 赵活用原版台词
            var ov = FindTalkOverride(c.Name ?? "");
            var src = c.TalkingDialog;
            var d = ScriptableObject.CreateInstance<CombatTalkingDialog>();
            d.NormalTalk = src != null && src.NormalTalk != null ? src.NormalTalk : new string[0];
            d.GoodTalk = src != null && src.GoodTalk != null ? src.GoodTalk : new string[0];
            d.BadTalk = src != null && src.BadTalk != null ? src.BadTalk : new string[0];
            d.StopAction = src != null && src.StopAction != null ? src.StopAction : new string[0];
            d.StopTalk = src != null && src.StopTalk != null ? src.StopTalk : new string[0];
            d.TalkAttacked = src != null && src.TalkAttacked != null ? src.TalkAttacked : new string[0];
            d.Coward = src != null && src.Coward != null ? src.Coward : new string[0];
            d.AutoAttack = src != null && src.AutoAttack != null ? src.AutoAttack : new string[0];
            d.NoAction = src != null && src.NoAction != null ? src.NoAction : new string[0];
            if (ov != null && ov.Normal != null)
            {
                d.NormalTalk = ov.Normal;
                d.GoodTalk = ov.Normal;
                d.BadTalk = ov.Normal;
            }
            if (ov == null || !ov.KeepOriginal)
            {
                d.StopTalk = ov != null && ov.Stop != null ? ov.Stop : TalkDefaultStop;
                d.TalkAttacked = ov != null && ov.Attacked != null ? ov.Attacked : TalkDefaultAttacked;
            }
            if (ov != null && ov.Auto != null && ov.Auto.Length > 0) d.AutoAttack = ov.Auto;
            c.TalkingDialog = d;
            if (ov == null) return;   // 只吃默认，不刷日志
            _talkOverrideHit.Add(c.Name ?? "");

            var missing = new List<string>();
            foreach (var arr in new[] { ov.Normal, ov.Stop, ov.Attacked })
            {
                if (arr == null) continue;
                foreach (var key in arr)
                {
                    string full = "CombatTalking/" + key;
                    string line = Loc(full, "");
                    if (string.IsNullOrEmpty(line) || line == full) missing.Add(key);
                }
            }
            Plugin.Log.LogInfo("[talk] 覆盖 " + c.Name + "：嘴攻 "
                + (ov.Normal == null ? "不改" : (ov.Normal.Length == 0 ? "移除" : ov.Normal.Length + " 句"))
                + "，被中断 " + (ov.Stop == null ? "不改" : ov.Stop[0])
                + "，被嘴攻 " + (ov.Attacked == null ? "不改" : ov.Attacked[0])
                + (missing.Count > 0 ? "（缺键：" + string.Join(",", missing.ToArray()) + "）" : ""));
        }

        /// <summary>把一条都没匹配上的台词设定打出来（方便发现名字写错 / 这版没有这个角色）。</summary>
        /// <summary>打一条本地化表命中统计，方便确认繁体（zh-tw）表是否真的读到了。</summary>
        /// <summary>4.23.11：切换界面语言后，按 key 重新取一遍目录里的名字与说明（词条 / 天赋 / 武学 / 装备）。</summary>
        public static void Relocalize()
        {
            try
            {
                foreach (var t in Talents)
                {
                    if (t == null || t.Data == null) continue;
                    // 4.29.32：自制技能的 Data 是借来的原版载体资产，GetIdKey()/GetDescKey() 取到的是
                    // 载体的名字与说明，照抄会把自制技能改名成载体名，把自制说明整个覆盖掉。
                    if (IsCustomSkill(t.Id)) continue;
                    try
                    {
                        t.Name = Loc(t.Data.GetIdKey(), t.Id);
                        t.Desc = Loc(t.Data.GetDescKey(), "");
                    }
                    catch { }
                }
                foreach (var b in Books)
                {
                    if (b == null || b.Book == null) continue;
                    try { b.Name = Loc(b.Book.GetNameKey(), b.Id); } catch { }
                }
                foreach (var e in Equips)
                {
                    if (e == null || e.Data == null) continue;
                    try
                    {
                        e.Name = Loc(e.Data.GetNameKey(), e.Key);
                        e.Desc = Loc(e.Data.GetDescKey(), "");
                    }
                    catch { }
                }
                foreach (var s in Specials)
                {
                    if (s == null || string.IsNullOrEmpty(s.Key)) continue;
                    try
                    {
                        string desc = Loc("CombatSkill/Desc/" + s.Key, "");
                        if (string.IsNullOrEmpty(desc)) continue;
                        int cut = desc.IndexOf('：');
                        if (cut < 0) cut = desc.IndexOf(':');
                        s.Desc = desc;
                        s.Name = cut > 0 ? desc.Substring(0, cut) : desc;
                    }
                    catch { }
                }
                _equipEffectCache.Clear();
                if (Plugin.DebugMode) Plugin.Log.LogInfo("[lang] 目录已按新语言重新取词");
            }
            catch (System.Exception ex) { Plugin.Log.LogWarning("[lang] 重新取词失败：" + ex.Message); }
        }

        public static void LogLangTableStats()
        {
            try
            {
                Plugin.Log.LogInfo("[lang] 本地化表查询：" + Zh.TableLanguage + " 命中 " + Zh.TableHits
                    + " 条，缺失 " + Zh.TableMisses + " 条（缺失的退回游戏当前语言 + 简繁转换），内置官方台词表 "
                    + ArenaTalkTable.Count + " 条");
            }
            catch { }
        }

        public static void LogUnmatchedTalkOverrides()
        {
            var missing = new List<string>();
            foreach (var kv in TalkOverrides)
            {
                // 4.29.8：同一个角色登记了「？？？」和 ASCII「???」两种写法，能对上人物的只有全角那条，
                // ASCII 别名永远匹配不到，以前每次进战斗都刷一条「台词设定没匹配到人物：???」。
                if (IsPureAsciiAlias(kv.Key)) continue;
                bool hit = false;
                foreach (var n in _talkOverrideHit)
                {
                    if (n == kv.Key || n.Contains(kv.Key)) { hit = true; break; }
                }
                if (!hit) missing.Add(kv.Key);
            }
            if (missing.Count > 0)
                Plugin.Log.LogWarning("[talk] 台词设定没匹配到人物：" + string.Join("、", missing.ToArray()));
        }

        /// <summary>纯 ASCII 问号组成的键（"???"）只是「？？？」的别名，不参与「没匹配到」的统计。</summary>
        private static bool IsPureAsciiAlias(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            foreach (char ch in key)
                if (ch != '?') return false;
            return true;
        }

        private static void BuildTalkingDialog(CharacterInfo c)
        {
            BuildTalkingDialogCore(c);
            if (c != null) ApplyTalkOverride(c);   // 4.23.2：覆盖优先（原游戏台词键）
        }

        private static void BuildTalkingDialogCore(CharacterInfo c)
        {
            if (c != null)
            {
                string snm = c.Name ?? "";
                foreach (var kv in ScriptedTalk)
                {
                    string sid = (c.Id ?? "").ToLowerInvariant();
                    bool idMatch = (kv.Key == "唐布衣" && sid.StartsWith("brother1"))
                        || (kv.Key == "唐铮" && sid.StartsWith("brother2"))
                        || (kv.Key == "唐升" && sid.StartsWith("brother3"));
                    if (idMatch || snm.Contains(kv.Key))
                    {
                        var sd = ScriptableObject.CreateInstance<CombatTalkingDialog>();
                        sd.NormalTalk = kv.Value.normal;
                        sd.GoodTalk = kv.Value.normal;
                        sd.BadTalk = kv.Value.normal;
                        sd.StopTalk = kv.Value.stop;
                        sd.TalkAttacked = kv.Value.attacked;
                        sd.StopAction = new string[0];
                        sd.Coward = new string[0];
                        sd.AutoAttack = new string[0];
                        sd.NoAction = new string[0];
                        c.TalkingDialog = sd;
                        return;
                    }
                }
            }
            if (c == null || string.IsNullOrEmpty(c.Id)) return;
            string id = c.Id;
            string cap = char.ToUpperInvariant(id[0]) + id.Substring(1);
            var cands = new List<string> { cap, id };
            if (id.StartsWith("brother")) cands.Add("Brother" + id.Substring(7));
            if (id.StartsWith("girl")) cands.Add("Girl" + id.Substring(4));
            if (id.StartsWith("special"))
            {
                string num = id.Substring(7);
                cands.Add("Special" + num);
                int n;
                if (int.TryParse(num, out n))
                {
                    cands.Add("Special" + n.ToString("000"));
                    cands.Add("Special" + n.ToString("00"));
                }
            }
            string nm = c.Name ?? "";
            var faction = new (string key, string prefix)[]
            {
                ("唐门","Trainee1"),("嵩山","Trainee2"),("点苍","Trainee3"),("全真","Trainee4"),
                ("青城","Trainee5"),("飞天","Trainee6"),("夺魄","Trainee7"),("铁拳","Trainee8"),
                ("玄功","Trainee9"),("南宫","Trainee10"),("锦香","Trainee11"),("丐帮","Trainee12")
            };
            foreach (var f in faction) if (nm.Contains(f.key)) cands.Add(f.prefix);
            string use = null;
            foreach (var cand in cands) if (HasTalkKey(cand)) { use = cand; break; }
            if (use == null) return;
            var list = new List<string>();
            for (int i = 1; i <= 30; i++)
            {
                string key = use + "_" + i.ToString("000");
                try
                {
                    string full = "CombatTalking/" + key;
                    var lm = LocalizationManager.Instance;
                    string t = lm?.LocaleResolver != null ? lm.LocaleResolver.GetString(full) : null;
                    if (!string.IsNullOrEmpty(t) && t != full) list.Add(key);
                }
                catch { }
            }
            if (list.Count == 0) return;
            var d = ScriptableObject.CreateInstance<CombatTalkingDialog>();
            d.NormalTalk = list.ToArray();
            d.GoodTalk = list.ToArray();
            d.BadTalk = list.ToArray();
            c.TalkingDialog = d;
        }

        public static CharacterInfo GetCharacter(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (CharById.TryGetValue(key, out var info)) return info;
            return Characters.FirstOrDefault(c => c.Id == key)
                ?? Characters.FirstOrDefault(c => c.Name == key)
                ?? Characters.FirstOrDefault(c => c.BaseName == key);
        }

        public static TalentInfo GetTalent(string id)
        {
            return id != null && TalentById.TryGetValue(id, out var t) ? t : null;
        }

        public static BookInfo GetBook(string id)
        {
            return id != null && BookById.TryGetValue(id, out var b) ? b : null;
        }

        // ------------------------------------------------------------------
        //  开发装备（锻冶场/炼丹房的防具、武器、暗器等）
        //  原版的装备是 UpgradeItemData 资产：等级会被战斗数值的转换曲线读到，
        //  「当前装备」字段则被暗器/陷阱的 WeaponReferenceData 用来找发射物。
        //  这里把它们列出来供选人界面临时装备（Compute 里换完就还原，不写存档）。
        // ------------------------------------------------------------------

        public static EquipInfo GetEquip(string key)
        {
            return key != null && EquipByKey.TryGetValue(key, out var e) ? e : null;
        }

        private static readonly FieldInfo _relationConvertField =
            AccessTools_Field(typeof(UpgradeRelationItem), "_statConvert");
        private static readonly Dictionary<string, string> _equipEffectCache = new Dictionary<string, string>();

        /// <summary>
        /// 某件装备在 level 级时的「决斗关联效果」文字（例如「防禦 +12」）。
        /// 数据来自装备自己的 CombatRelationItem：每项用 UpgradeItemStatConvertData 按等级求值，再套本地化模板。
        /// 这就是原版装备面板里显示的那几行，选装备前先看一眼就知道会加什么。
        /// </summary>
        public static string EquipEffectText(UpgradeItemData item, int level)
        {
            if (item == null) return "";
            string cacheKey = item.Key + "@" + level;
            string cached;
            if (_equipEffectCache.TryGetValue(cacheKey, out cached)) return cached;
            var parts = new List<string>();
            try
            {
                var rels = item.CombatRelationItem;
                if (rels != null)
                {
                    foreach (var rel in rels)
                    {
                        if (rel == null) continue;
                        var converts = _relationConvertField?.GetValue(rel) as UpgradeItemStatConvertData[];
                        if (converts == null || converts.Length == 0) continue;
                        var values = new object[converts.Length];
                        bool any = false;
                        for (int i = 0; i < converts.Length; i++)
                        {
                            float v = 0f;
                            try { v = converts[i].GetResult(level); } catch { }
                            if (v > 0f) any = true;
                            values[i] = Mathf.RoundToInt(v);
                        }
                        if (!any) continue;
                        string fmt = Loc(rel.GetDescKey(), "");
                        if (string.IsNullOrEmpty(fmt)) continue;
                        try { parts.Add(string.Format(fmt, values)); } catch { }
                    }
                }
            }
            catch { }
            string text = string.Join("、", parts);
            _equipEffectCache[cacheKey] = text;
            return text;
        }

        /// <summary>这个类型是不是战斗里能用的装备（7 类：制毒/炼丹/平射/抛射/陷阱/武器/防具）。</summary>
        public static bool IsCombatEquipType(UpgradeItemType t)
        {
            switch (t)
            {
                case UpgradeItemType.毒術:
                case UpgradeItemType.煉丹:
                case UpgradeItemType.平射:
                case UpgradeItemType.拋射:
                case UpgradeItemType.陷阱:
                case UpgradeItemType.武器:
                case UpgradeItemType.防具:
                    return true;
                default:
                    return false;
            }
        }

        public static string EquipTypeName(UpgradeItemType t)
        {
            switch (t)
            {
                case UpgradeItemType.毒術: return "制毒";
                case UpgradeItemType.煉丹: return "炼丹";
                case UpgradeItemType.平射: return "暗器·平射";
                case UpgradeItemType.拋射: return "暗器·抛射";
                case UpgradeItemType.陷阱: return "陷阱";
                case UpgradeItemType.武器: return "近战武器";
                case UpgradeItemType.防具: return "防具";
                default: return t.ToString();
            }
        }

        /// <summary>目录为空时补一次（从标题进竞技场时，装备资产可能晚于 Build 才加载）。</summary>
        private static float _equipCatalogRetryAt;
        private static int _equipCatalogTries;

        /// <summary>
        /// 目录为空时补扫（从标题进竞技场时装备资产可能还没加载）。
        /// **必须限流**：OnGUI 里每帧调用，若一直是空就会每帧全量扫描 Resources 导致卡死。
        /// </summary>
        public static void EnsureEquipCatalog()
        {
            if (Equips.Count > 0)
            {
                // 目录可能来自上一次战斗（缓存复用）：只要资产还在就直接用
                // 4.29.29：自制装备的 Data 一定是 null，所以不能只看 Equips[0]，
                // 否则自制装备排在第一位时整张装备表会被清掉，装备页里就再也找不到它。
                bool anyReal = false;
                for (int i = 0; i < Equips.Count; i++)
                {
                    if (Equips[i] != null && Equips[i].Data != null) { anyReal = true; break; }
                }
                if (anyReal) { AppendCustomEquips(); return; }
                Equips.Clear();
                EquipByKey.Clear();
                _equipCatalogTries = 0;
            }
            if (_equipCatalogTries >= 3) { AppendCustomEquips(); return; }
            if (Time.realtimeSinceStartup < _equipCatalogRetryAt) return;
            _equipCatalogRetryAt = Time.realtimeSinceStartup + 2f;
            _equipCatalogTries++;
            BuildEquipCatalog();
            AppendCustomEquips();   // 4.29.29：自制装备没有资产，扫描不会带出来，每轮补回去
        }

        /// <summary>
        /// 外部 MOD 可能在本 MOD 首次进入配置页之后才把资源登记到游戏目录。
        /// 只补齐新增项目，不重建角色和当前配置，避免热刷新时把玩家正在编辑的内容清掉。
        /// </summary>
        public static bool RefreshExternalCatalogs(CombatManager manager)
        {
            if (!Ready || manager == null) return false;
            int added = 0;
            try
            {
                var psm = PlayerStatManagerData.Instance;
                var knownTalents = new HashSet<string>(Talents.Where(x => x != null).Select(x => x.Id));
                var talentSources = new List<PlayerTalentData>();
                if (psm?.Talents?.List != null) talentSources.AddRange(psm.Talents.List);
                talentSources.AddRange(Resources.FindObjectsOfTypeAll<PlayerTalentData>());
                foreach (var t in talentSources)
                {
                    if (t == null || string.IsNullOrEmpty(t.Id) || t.Id == "6006" || !t.CombatSkill || !knownTalents.Add(t.Id)) continue;
                    int max = _talentMaxLevel != null ? (int)_talentMaxLevel.GetValue(t) : 1;
                    string name = Loc(t.GetIdKey(), t.Id);
                    var info = new TalentInfo { Data = t, Id = t.Id, Name = name,
                        Desc = Loc(t.GetDescKey(), ""), MaxLevel = Mathf.Max(1, max),
                        DisplayLevel = t.DisplayLevel, Priority = t.Priority,
                        Origin = OriginLabel(t.Id, name, t) };
                    Talents.Add(info); TalentById[info.Id] = info; added++;
                }

                var db = ItemDatabase.Instance;
                var knownBooks = new HashSet<string>(Books.Where(x => x != null).Select(x => x.Id));
                if (db?.Books?.List != null)
                {
                    foreach (var book in db.Books.List)
                    {
                        var bookAsset = book as Book;
                        if (bookAsset == null || !bookAsset.IsMartial || string.IsNullOrEmpty(bookAsset.Id) || !knownBooks.Add(bookAsset.Id)) continue;
                        var info = new BookInfo { Book = bookAsset, Id = bookAsset.Id,
                            Name = Loc(bookAsset.GetNameKey(), bookAsset.Id), Type = bookAsset.MartialType.ToString(),
                            MaxLevel = bookAsset.LevelData != null ? bookAsset.LevelData.Length : 0,
                            Levels = new List<MartialModifyStat>[bookAsset.LevelData != null ? bookAsset.LevelData.Length : 0],
                            GrantedTalents = new List<string>(), Origin = OriginLabel(bookAsset.Id, Loc(bookAsset.GetNameKey(), bookAsset.Id), bookAsset) };
                        if (bookAsset.LevelData != null)
                            for (int li = 0; li < bookAsset.LevelData.Length; li++)
                                info.Levels[li] = bookAsset.LevelData[li]?.LevelUpStat != null
                                    ? new List<MartialModifyStat>(bookAsset.LevelData[li].LevelUpStat)
                                    : new List<MartialModifyStat>();
                        Books.Add(info); BookById[info.Id] = info; added++;
                    }
                }

                var items = AccessTools_Field(typeof(CombatStateEffectDatabase), "_items")?.GetValue(manager.EffectDatabase) as Array;
                var knownSupports = new HashSet<string>(Supports.Where(x => x != null).Select(x => x.Key));
                var knownSpecials = new HashSet<string>(Specials.Where(x => x != null).Select(x => x.Key));
                if (items != null)
                {
                    foreach (var obj in items)
                    {
                        var e = obj as CombatStateEffectScriptable;
                        if (e == null || string.IsNullOrEmpty(e.Key)) continue;
                        string origin = OriginLabel(e.Key, e.name, e);
                        if (e.StateType == CombatStateType.Support)
                        {
                            if (!knownSupports.Add(e.Key)) continue;
                            string group = e.Key; int us = group.IndexOf('_');
                            if (us > 0) group = group.Substring(0, us);
                            var si = new SupportInfo { Effect = e, Key = e.Key,
                                Desc = Loc("CombatSkill/Desc/" + e.Key, e.Key), Group = group,
                                Units = e.Units != null ? e.Units.Length : 0, Origin = origin };
                            Supports.Add(si); SupportByKey[si.Key] = si; added++;
                        }
                        else if (knownSpecials.Add(e.Key))
                        {
                            string desc = Loc("CombatSkill/Desc/" + e.Key, "");
                            if (string.IsNullOrEmpty(desc)) { knownSpecials.Remove(e.Key); continue; }
                            string name = desc; int cut = desc.IndexOf('：');
                            if (cut < 0) cut = desc.IndexOf(':');
                            if (cut > 0) name = desc.Substring(0, cut);
                            var sp = new SpecialInfo { Key = e.Key, Name = (name ?? "").Replace("⁠", ""),
                                Desc = desc, Repeatable = !e.NoRepeat, Origin = origin };
                            Specials.Add(sp); added++;
                        }
                    }
                }
                int equipBefore = Equips.Count;
                BuildEquipCatalog();
                added += Mathf.Max(0, Equips.Count - equipBefore);
                if (added > 0)
                {
                    Talents.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
                    Books.Sort((a, b) => string.CompareOrdinal(a.Type, b.Type) != 0
                        ? string.CompareOrdinal(a.Type, b.Type) : string.CompareOrdinal(a.Name, b.Name));
                    Supports.Sort((a, b) => string.CompareOrdinal(a.Group, b.Group) != 0
                        ? string.CompareOrdinal(a.Group, b.Group) : string.CompareOrdinal(a.Key, b.Key));
                    Specials.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
                    AppendCustomBooks(); AppendCustomSkills(); AppendCustomSpecials(); AppendCustomSupports(); AppendCustomEquips();
                    CatalogVersion++;
                    Plugin.Log.LogInfo("[arena] 外部 MOD 目录补齐：新增 " + added + " 项，版本 " + CatalogVersion);
                    return true;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[arena] 外部 MOD 目录补齐失败：" + e.Message); }
            return false;
        }

        /// <summary>扫描游戏里所有开发装备资产，建目录（复用 Resources 扫描，和天赋/秘笈同一套做法）。</summary>
        private static void BuildEquipCatalog()
        {
            try
            {
                var list = new List<EquipInfo>();
                var seen = new HashSet<string>();
                foreach (var old in Equips) if (old != null && old.Key != null) seen.Add(old.Key);
                foreach (var u in Resources.FindObjectsOfTypeAll<UpgradeItemData>())
                {
                    if (u == null || string.IsNullOrEmpty(u.Key)) continue;
                    if (!IsCombatEquipType(u.ItemType)) continue;
                    if (!seen.Add(u.Key)) continue;
                    string name = Loc(u.GetNameKey(), u.Key);
                    string desc = "";
                    try { desc = Loc(u.GetDescKey(), ""); } catch { }

                    list.Add(new EquipInfo
                    {
                        Data = u,
                        Key = u.Key,
                        Name = name,
                        Desc = desc,
                        Type = u.ItemType,
                        TypeName = EquipTypeName(u.ItemType),
                        MaxLevel = Mathf.Max(0, u.LevelCounts),
                        Origin = OriginLabel(u.Key, name, u)
                    });
                }
                list.Sort((a, b) =>
                {
                    int c = a.Type.CompareTo(b.Type);
                    if (c != 0) return c;
                    return string.CompareOrdinal(a.Name, b.Name);
                });
                foreach (var e in list)
                {
                    Equips.Add(e);
                    EquipByKey[e.Key] = e;
                }
                if (list.Count > 0 || Equips.Count > 0)
                    Plugin.Log.LogInfo("[equip] 装备目录：" + Equips.Count + " 件（新增 " + list.Count + "）");
                else
                    Plugin.Log.LogWarning("[equip] 没有扫描到任何开发装备资产（可能还没加载），进竞技场或打开装备页时会重试");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[equip] 装备目录构建失败：" + e.Message);
            }
        }

        // ------------------------------------------------------------------
        //  武学授予技能和槽位规则见 ArenaData.Grants.cs。
        // ------------------------------------------------------------------

        public static SpecialInfo GetSpecial(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            return Specials.FirstOrDefault(x => x.Key == key);
        }

        public static SupportInfo GetSupport(string key)
        {
            return key != null && SupportByKey.TryGetValue(key, out var s) ? s : null;
        }

        private static string Enc(string v)
        {
            return System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(v ?? ""));
        }

        private static string Dec(string v)
        {
            try { return System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(v ?? "")); }
            catch { return ""; }
        }

        private static string Entries(List<SavedEntry> list)
        {
            if (list == null) return "";
            return string.Join(",", list.FindAll(e => e != null && !string.IsNullOrEmpty(e.key)).ConvertAll(e => e.key + ":" + e.value));
        }

        private static List<SavedEntry> ParseEntries(string s)
        {
            var r = new List<SavedEntry>();
            if (string.IsNullOrEmpty(s)) return r;
            foreach (var part in s.Split(','))
            {
                int c = part.LastIndexOf(':');
                if (c <= 0) continue;
                int v = 0;
                int.TryParse(part.Substring(c + 1), out v);
                r.Add(new SavedEntry { key = part.Substring(0, c), value = v });
            }
            return r;
        }

        private static string EntriesText(List<SavedEntry> list)
        {
            if (list == null) return "";
            return string.Join(",", list.FindAll(e => e != null && !string.IsNullOrEmpty(e.key))
                .ConvertAll(e => e.key + ":" + Enc(e.text ?? "")));
        }

        private static List<SavedEntry> ParseText(string s)
        {
            var r = new List<SavedEntry>();
            if (string.IsNullOrEmpty(s)) return r;
            foreach (var part in s.Split(','))
            {
                int c = part.LastIndexOf(':');
                if (c <= 0) continue;
                r.Add(new SavedEntry { key = part.Substring(0, c), text = Dec(part.Substring(c + 1)) });
            }
            return r;
        }

        // ------------------------------------------------------------------
        //  配置写盘保护（4.16.0）
        //  1) 读失败时先把原文件备份成 *.bad<时间戳>，绝不静默清空；
        //  2) 写盘走 tmp → File.Replace(tmp, path, path.bak)，崩溃也不会留半截文件；
        //  3) 内容没变就不写，减少无谓 IO。
        // ------------------------------------------------------------------
        private static bool _savedBuildsLoadFailed;
        private static bool _matchupsLoadFailed;

        private static void BackupBrokenFile(string path, string why)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return;
                string bak = path + ".bad" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                System.IO.File.Copy(path, bak, true);
                Plugin.Log.LogError("[saved] 原文件已备份到 " + bak + "（原因：" + why + "）");
            }
            catch (Exception be) { Plugin.Log.LogError("[saved] 备份失败：" + be.Message); }
        }

        private static void WriteFileAtomic(string path, string text)
        {
            string tmp = path + ".tmp";
            System.IO.File.WriteAllText(tmp, text);
            if (System.IO.File.Exists(path))
            {
                string bak = path + ".bak";
                try { System.IO.File.Replace(tmp, path, bak); }
                catch
                {
                    System.IO.File.Copy(tmp, path, true);
                    try { System.IO.File.Delete(tmp); } catch { }
                }
            }
            else System.IO.File.Move(tmp, path);
        }

        public static void LoadSavedBuilds()
        {
            try
            {
                string path = Plugin.CustomBuildsPath ?? System.IO.Path.Combine(Plugin.DataDir, "custom_builds.json");
                string old = System.IO.Path.Combine(Plugin.DataDir, "custom_builds.json");
                if (!System.IO.File.Exists(path) && System.IO.File.Exists(old)) path = old;
                if (!System.IO.File.Exists(path)) return;
                string text = System.IO.File.ReadAllText(path);
                var loaded = new List<SavedBuild>();
                if (text.TrimStart().StartsWith("{"))
                {
                    var data = JsonUtility.FromJson<SavedBuildList>(text);
                    if (data?.items != null) loaded = data.items;
                    SavedBuilds = loaded;
                    return;
                }
                // 版本头：只认识 v1（无头）/ v2；更高版本说明是更新版 MOD 写的，别覆盖它
                foreach (var raw in text.Split(new[] { (char)10, (char)13 }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    var t = raw.Trim();
                    if (!t.StartsWith("#v=")) continue;
                    int ver;
                    if (int.TryParse(t.Substring(3).Trim(), out ver) && ver > 2)
                    {
                        _savedBuildsLoadFailed = true;
                        Plugin.Log.LogError("[saved] 配置版本 v" + ver + " 高于本 MOD 支持的 v2，本次不读取也不覆盖");
                        BackupBrokenFile(path, "版本更高");
                        return;
                    }
                    break;
                }
                int dropped = 0;
                foreach (var line in text.Split(new[] { (char)10, (char)13 }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    if (line.TrimStart().StartsWith("#")) continue;   // 版本头 / 注释
                    var parsed = ParseSavedLine(line);
                    if (parsed != null) loaded.Add(parsed);
                    else dropped++;
                }
                // 4.23.94：有行解析不出来时，内存里已经不是磁盘内容的完整副本，
                // 这时再写盘会把坏行连同它的内容一起抹掉 —— 一律锁住写盘并备份原文件。
                SavedBuilds = loaded;
                if (dropped > 0)
                {
                    _savedBuildsLoadFailed = true;
                    Plugin.Log.LogError("[saved] " + dropped + " 条自定义配置无法解析，已备份原文件、本次不覆盖");
                    BackupBrokenFile(path, dropped + " 条无法解析");
                }
                Plugin.Log.LogInfo("[saved] loaded " + SavedBuilds.Count + " custom builds");
            }
            catch (Exception e)
            {
                _savedBuildsLoadFailed = true;
                Plugin.Log.LogError("[saved] 自定义配置读取失败，已备份原文件、本次不覆盖：" + e.Message);
                try { BackupBrokenFile(Plugin.CustomBuildsPath, e.Message); } catch { }
            }
        }

        // ------------------------------------------------------------------
        //  整场配置方案（matchup preset）
        // ------------------------------------------------------------------
        public class MatchupPreset
        {
            public string Name = "";
            public FighterBuild Left;
            public FighterBuild Right;
            public string Scene = "";
            public string MusicKey = "";
            public int Series = 1;
            public int Format;
            public int Squad = 1;
            public int Size = 8;
        }

        public static List<MatchupPreset> Matchups = new List<MatchupPreset>();

        public static void LoadMatchups()
        {
            try
            {
                string path = Plugin.MatchupsPath;
                if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return;
                var text = System.IO.File.ReadAllText(path);
                var loaded = new List<MatchupPreset>();
                MatchupPreset cur = null;
                foreach (var raw in text.Split(new[] { (char)10, (char)13 }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    if (line == "[M]") { cur = new MatchupPreset(); loaded.Add(cur); continue; }
                    if (cur == null) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    try
                    {
                        switch (k)
                        {
                            case "name": cur.Name = Dec(v); break;
                            case "left": cur.Left = BuildFromSaved(ParseSavedLine(Dec(v))); break;
                            case "right": cur.Right = BuildFromSaved(ParseSavedLine(Dec(v))); break;
                            case "scene": cur.Scene = Dec(v); break;
                            case "music": cur.MusicKey = Dec(v); break;
                            case "series": int.TryParse(v, out cur.Series); break;
                            case "format": int.TryParse(v, out cur.Format); break;
                            case "squad": int.TryParse(v, out cur.Squad); break;
                            case "size": int.TryParse(v, out cur.Size); break;
                        }
                    }
                    catch { }
                }
                int before = loaded.Count;
                loaded.RemoveAll(m => m == null || m.Left == null || m.Right == null);
                Matchups = loaded;
                int dropped = before - Matchups.Count;
                if (dropped > 0)
                {
                    _matchupsLoadFailed = true;
                    Plugin.Log.LogError("[matchup] " + dropped + " 个方案不完整，已备份原文件、本次不覆盖");
                    BackupBrokenFile(path, dropped + " 个方案不完整");
                }
                Plugin.Log.LogInfo("[matchup] loaded " + Matchups.Count);
            }
            catch (Exception e)
            {
                _matchupsLoadFailed = true;
                Plugin.Log.LogError("[matchup] 方案读取失败，已备份原文件、本次不覆盖：" + e.Message);
                try { BackupBrokenFile(Plugin.MatchupsPath, e.Message); } catch { }
            }
        }

        public static bool PersistMatchups()
        {
            try
            {
                string path = Plugin.MatchupsPath;
                if (string.IsNullOrEmpty(path)) return false;
                if (_matchupsLoadFailed)
                {
                    Plugin.Log.LogWarning("[matchup] 本次读取失败过，为保护原文件暂不写盘");
                    return false;
                }
                var sb = new System.Text.StringBuilder("#v=2\n");
                foreach (var m in Matchups)
                {
                    if (m == null || m.Left == null || m.Right == null) continue;
                    sb.AppendLine("[M]");
                    sb.AppendLine("name=" + Enc(m.Name ?? ""));
                    sb.AppendLine("left=" + Enc(SavedLine(ToSaved(m.Left, m.Name ?? ""))));
                    sb.AppendLine("right=" + Enc(SavedLine(ToSaved(m.Right, (m.Name ?? "") + " R"))));
                    sb.AppendLine("scene=" + Enc(m.Scene ?? ""));
                    sb.AppendLine("music=" + Enc(m.MusicKey ?? ""));
                    sb.AppendLine("series=" + m.Series);
                    sb.AppendLine("format=" + m.Format);
                    sb.AppendLine("squad=" + m.Squad);
                    sb.AppendLine("size=" + m.Size);
                }
                string mtxt = sb.ToString();
                if (System.IO.File.Exists(path) && System.IO.File.ReadAllText(path) == mtxt) return true;
                WriteFileAtomic(path, mtxt);
                Plugin.Log.LogInfo("[matchup] persisted " + Matchups.Count);
                return true;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[matchup] write failed: " + e.Message); return false; }
        }

        public static bool SaveMatchup(string name, FighterBuild left, FighterBuild right,
            string scene, string musicKey, int series, int format, int squad, int size)
        {
            if (left == null || right == null) return false;
            string nm = string.IsNullOrWhiteSpace(name) ? ("方案 " + (Matchups.Count + 1)) : name.Trim();
            var m = new MatchupPreset
            {
                Name = nm,
                Left = left.Clone(),
                Right = right.Clone(),
                Scene = scene ?? "",
                MusicKey = musicKey ?? "",
                Series = series,
                Format = format,
                Squad = squad,
                Size = size
            };
            int exist = Matchups.FindIndex(x => x != null && x.Name == nm);
            MatchupPreset prev = exist >= 0 ? Matchups[exist] : null;
            if (exist >= 0) Matchups[exist] = m;
            else
            {
                if (Matchups.Count >= 60) return false;
                Matchups.Add(m);
            }
            if (!PersistMatchups())
            {
                if (exist >= 0) Matchups[exist] = prev;
                else Matchups.Remove(m);
                return false;
            }
            return true;
        }

        public static bool PersistSavedBuilds()
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (var b in SavedBuilds)
                {
                    if (b == null) continue;
                    sb.AppendLine(SavedLine(b));
                }
                string path = Plugin.CustomBuildsPath ?? System.IO.Path.Combine(Plugin.DataDir, "custom_builds.json");
                // 第一行写格式版本，方便以后迁移；旧文件没有这一行也能读
                string text = "#v=2" + Environment.NewLine + sb;
                if (_savedBuildsLoadFailed)
                {
                    Plugin.Log.LogWarning("[saved] 本次读取失败过，为保护原文件暂不写盘");
                    return false;
                }
                if (System.IO.File.Exists(path) && System.IO.File.ReadAllText(path) == text) return true;
                WriteFileAtomic(path, text);
                Plugin.Log.LogInfo("[saved] persisted " + SavedBuilds.Count + " builds");
                return true;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[saved] write failed " + e.Message); return false; }
        }

        /// <summary>4.23.62：词条 / 助战取消勾选后，之前为它存的条件（触发 / 失效 / 对对方）自动作废。</summary>
        public static void PruneConditions(FighterBuild build)
        {
            if (build == null) return;
            var cdef = GetCharacter(build.CharId)?.DefaultSpecials;
            bool changed = false;
            changed |= PruneKeys(build.SpecialTriggers, k => SpecialKept(build, cdef, k));
            changed |= PruneKeys(build.SpecialExpires, k => SpecialKept(build, cdef, k));
            changed |= PruneSet(build.SpecialFoe, k => SpecialKept(build, cdef, k));
            changed |= PruneKeys(build.SupportTriggers, k => SupportKept(build, k));
            changed |= PruneKeys(build.SupportExpires, k => SupportKept(build, k));
            changed |= PruneSet(build.SupportFoe, k => SupportKept(build, k));
            if (changed) Plugin.Log.LogInfo("[arena] stale conditions removed for " + (build.CharId ?? "?"));
        }

        /// <summary>词条还在不在：手选的，或角色自带且没被「移除」的。</summary>
        private static bool SpecialKept(FighterBuild build, List<string> defaults, string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (build.Specials != null && build.Specials.Contains(key)) return true;
            if (defaults == null || !defaults.Contains(key)) return false;
            return build.DisabledSpecials == null || !build.DisabledSpecials.Contains(key);
        }

        private static bool SupportKept(FighterBuild build, string key)
        {
            return !string.IsNullOrEmpty(key) && build.Supports != null && build.Supports.Contains(key);
        }

        private static bool PruneKeys(Dictionary<string, string> map, System.Func<string, bool> keep)
        {
            if (map == null || map.Count == 0) return false;
            var dead = new List<string>();
            foreach (var kv in map) if (!keep(kv.Key)) dead.Add(kv.Key);
            for (int i = 0; i < dead.Count; i++) map.Remove(dead[i]);
            return dead.Count > 0;
        }

        private static bool PruneSet(HashSet<string> set, System.Func<string, bool> keep)
        {
            if (set == null || set.Count == 0) return false;
            var dead = new List<string>();
            foreach (var k in set) if (!keep(k)) dead.Add(k);
            for (int i = 0; i < dead.Count; i++) set.Remove(dead[i]);
            return dead.Count > 0;
        }

        private static SavedBuild ToSaved(FighterBuild build, string name)
        {
            PruneConditions(build);
            var sb = new SavedBuild
            {
                Name = name,
                CharId = build.CharId,
                FlipFacing = build.FlipFacing,
                DisplayName = build.DisplayName ?? "",
                DisabledTalents = new List<string>(build.DisabledTalents ?? new List<string>()),
                Supports = new List<string>(build.Supports),
                Specials = new List<string>(build.Specials),
                DisabledSpecials = new List<string>(build.DisabledSpecials),
                SpecialFoe = new List<string>(build.SpecialFoe),
                SupportFoe = new List<string>(build.SupportFoe),
            };
                {
                }
            foreach (var kv in build.SpecialTriggers)
                if (!string.IsNullOrEmpty(kv.Key))
                    sb.SpecialTriggers.Add(new SavedEntry { key = kv.Key, text = kv.Value });
            foreach (var kv in build.SpecialExpires)
                if (!string.IsNullOrEmpty(kv.Key))
                    sb.SpecialExpires.Add(new SavedEntry { key = kv.Key, text = kv.Value });
            foreach (var kv in build.SupportTriggers)
                if (!string.IsNullOrEmpty(kv.Key))
                    sb.SupportTriggers.Add(new SavedEntry { key = kv.Key, text = kv.Value });
            foreach (var kv in build.SupportExpires)
                if (!string.IsNullOrEmpty(kv.Key))
                    sb.SupportExpires.Add(new SavedEntry { key = kv.Key, text = kv.Value });
            foreach (var kv in build.Talents) sb.Talents.Add(new SavedEntry { key = kv.Key, value = kv.Value });
            foreach (var kv in build.Books) sb.Books.Add(new SavedEntry { key = kv.Key, value = kv.Value });
            foreach (var kv in build.Equips) sb.Equips.Add(new SavedEntry { key = kv.Key, value = kv.Value });
            foreach (var kv in build.Overrides) sb.Overrides.Add(new SavedEntry { key = kv.Key, value = kv.Value });
            return sb;
        }

        /// <summary>把一个人物配置序列化成一行（独立存档 / 配置导出用）。</summary>
        public static string BuildToLine(FighterBuild b)
        {
            try { return b == null ? "" : SavedLine(ToSaved(b, "tower")); }
            catch { return ""; }
        }

        /// <summary>从一行配置还原人物（解析失败返回 null）。</summary>
        public static FighterBuild BuildFromLine(string line)
        {
            try { return string.IsNullOrEmpty(line) ? null : BuildFromSaved(ParseSavedLine(line)); }
            catch { return null; }
        }

        private static string SavedLine(SavedBuild b)
        {
            return string.Join("|", new[] {
                Enc(b.Name), Enc(b.CharId), b.FlipFacing ? "1" : "0",
                Entries(b.Talents), Entries(b.Books), Entries(b.Overrides),
                string.Join(";", b.Supports ?? new List<string>()),
                string.Join(";", b.Specials ?? new List<string>()),
                string.Join(";", b.DisabledSpecials ?? new List<string>()),
                EntriesText(b.SpecialTriggers), EntriesText(b.SpecialExpires),
                EntriesText(b.SupportTriggers), EntriesText(b.SupportExpires),
                Entries(b.Equips ?? new List<SavedEntry>()),
                string.Join(";", b.SpecialFoe ?? new List<string>()),
                string.Join(";", b.SupportFoe ?? new List<string>()),
                // 4.23.94：这两项以前没进存档行 —— 存过自定义配置 / 存档位 / 整场方案再读回时，
                // 被禁用的自带天赋会「复活」并挤掉手选天赋（Compute.cs:434/459、ArenaRuntime.cs:4181/4199 都看它）。
                // CarryHealth / CarryStamina 是延续赛制的运行时状态（ArenaRuntime.cs:4492-4535），故意不入档。
                string.Join(";", b.DisabledTalents ?? new List<string>()),
                Enc(b.DisplayName ?? ""),
            });
        }

        private static SavedBuild ParseSavedLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;
            var f = line.Split('|');
            if (f.Length < 8) return null;
            return new SavedBuild
            {
                Name = Dec(f[0]),
                CharId = Dec(f[1]),
                FlipFacing = f[2] == "1",
                Supports = new List<string>((f[6] ?? "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries)),
                Specials = new List<string>((f[7] ?? "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries)),
                DisabledSpecials = f.Length > 8
                    ? new List<string>((f[8] ?? "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries))
                    : new List<string>(),
                Talents = ParseEntries(f[3]),
                Books = ParseEntries(f[4]),
                Overrides = ParseEntries(f[5]),
                SpecialTriggers = f.Length > 9 ? ParseText(f[9]) : new List<SavedEntry>(),
                SpecialExpires = f.Length > 10 ? ParseText(f[10]) : new List<SavedEntry>(),
                SupportTriggers = f.Length > 11 ? ParseText(f[11]) : new List<SavedEntry>(),
                SupportExpires = f.Length > 12 ? ParseText(f[12]) : new List<SavedEntry>(),
                Equips = f.Length > 13 ? ParseEntries(f[13]) : new List<SavedEntry>(),
                SpecialFoe = f.Length > 14 ? new List<string>((f[14] ?? "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries)) : new List<string>(),
                SupportFoe = f.Length > 15 ? new List<string>((f[15] ?? "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries)) : new List<string>(),
                DisabledTalents = f.Length > 16 ? new List<string>((f[16] ?? "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries)) : new List<string>(),
                DisplayName = f.Length > 17 ? Dec(f[17]) : "",
            };
        }

        public static bool SaveCustomBuild(FighterBuild build, string name = null)
        {
            if (build == null) return false;
            string nm = string.IsNullOrEmpty(name)
                ? (ArenaRuntime.NameOf(build.CharId) + " 配置 " + (SavedBuilds.Count + 1))
                : name.Trim();
            if (string.IsNullOrEmpty(nm)) return false;
            var sb = ToSaved(build, nm);
            // 同名配置直接覆盖，避免列表里出现重复名字的条目。
            int exist = SavedBuilds.FindIndex(x => x != null && x.Name == nm);
            SavedBuild prev = exist >= 0 ? SavedBuilds[exist] : null;
            if (exist >= 0) SavedBuilds[exist] = sb;
            else
            {
                if (SavedBuilds.Count >= 100) return false;
                SavedBuilds.Add(sb);
            }
            // 4.23.94：写盘失败就回滚内存，别让界面报「已保存」而磁盘没有。
            if (!PersistSavedBuilds())
            {
                if (exist >= 0) SavedBuilds[exist] = prev;
                else SavedBuilds.Remove(sb);
                return false;
            }
            return true;
        }

        public static FighterBuild BuildFromSaved(SavedBuild sb)
        {
            if (sb == null) return null;
            var b = new FighterBuild { CharId = sb.CharId, FlipFacing = sb.FlipFacing, DisplayName = string.IsNullOrEmpty(sb.DisplayName) ? sb.Name : sb.DisplayName };
            foreach (var e in sb.Talents) if (e != null) b.Talents[e.key] = e.value;
            foreach (var e in sb.Books) if (e != null) b.Books[e.key] = e.value;
            foreach (var e in sb.Equips ?? new List<SavedEntry>()) if (e != null && !string.IsNullOrEmpty(e.key)) b.Equips[e.key] = e.value;
            foreach (var e in sb.Overrides) if (e != null) b.Overrides[e.key] = e.value;
            b.Supports = new List<string>(sb.Supports ?? new List<string>());
            b.Specials = new List<string>(sb.Specials ?? new List<string>());
            b.DisabledSpecials = new List<string>(sb.DisabledSpecials ?? new List<string>());
            b.DisabledTalents = new List<string>(sb.DisabledTalents ?? new List<string>());
            foreach (var e in sb.SpecialTriggers ?? new List<SavedEntry>())
                if (e != null && !string.IsNullOrEmpty(e.key))
                    b.SpecialTriggers[e.key] = string.IsNullOrEmpty(e.text) ? e.value.ToString() : e.text;
            foreach (var e in sb.SupportTriggers ?? new List<SavedEntry>())
                if (e != null && !string.IsNullOrEmpty(e.key))
                    b.SupportTriggers[e.key] = string.IsNullOrEmpty(e.text) ? e.value.ToString() : e.text;
            foreach (var e in sb.SupportExpires ?? new List<SavedEntry>())
                if (e != null && !string.IsNullOrEmpty(e.key))
                    b.SupportExpires[e.key] = string.IsNullOrEmpty(e.text) ? e.value.ToString() : e.text;
            foreach (var e in sb.SpecialExpires ?? new List<SavedEntry>())
                if (e != null && !string.IsNullOrEmpty(e.key))
                    b.SpecialExpires[e.key] = string.IsNullOrEmpty(e.text) ? e.value.ToString() : e.text;
            if (sb.SpecialFoe != null) foreach (var k in sb.SpecialFoe) if (!string.IsNullOrEmpty(k)) b.SpecialFoe.Add(k);
            if (sb.SupportFoe != null) foreach (var k in sb.SupportFoe) if (!string.IsNullOrEmpty(k)) b.SupportFoe.Add(k);
            PruneConditions(b);
            return b;
        }

        public static string BaseNameOf(string charId)
        {
            var c = GetCharacter(charId);
            string n = c != null ? c.Name : charId;
            if (string.IsNullOrEmpty(n)) return n;
            int p = n.IndexOf('（');
            if (p < 0) p = n.IndexOf('(');
            return p > 0 ? n.Substring(0, p) : n;
        }

        public static FighterBuild NewBuild(string charId)
        {
            var build = new FighterBuild { CharId = charId };
            // 4.23.50：自定义名字只属于「保存下来的配置」（SavedBuild.Name），
            // 默认人物一律用角色本名，不再按 CharId 把配置名回灌成角色名。

            if (charId == PlayerKey)
            {
                // 赵活：完全自由配置（不读取存档的天赋/武学）
                return build;
            }
            var c = GetCharacter(charId);
            if (c?.Stat?.TalentItems != null)
            {
                foreach (var item in c.Stat.TalentItems)
                {
                    if (item?.Data == null || !item.Data.CombatSkill) continue;
                    if (item.Level > 0) build.Talents[item.Data.Id] = item.Level;
                }
                if (Plugin.DebugMode && System.IO.File.Exists(System.IO.Path.Combine(Plugin.DataDir, "preset.flag")))
                {
                    build.Books["1000"] = 10;
                    build.Books["2001"] = 10;
                    build.Books["1020"] = 10;
                    build.Supports.Add("C001");
                    build.Supports.Add("C006");
                }
            }
            return build;
        }

        // ------------------------------------------------------------------
        //  Compute: emulate the game's own pipeline that turns global stats +
        //  book levels + talent levels into the values used by CombatStat.
        // ------------------------------------------------------------------
        /// <summary>计算期间为 true：用于屏蔽 GameStat / 武学事件回调，避免临时改写全局数值时触发游戏逻辑。</summary>
        public static bool Computing;

    }
}
