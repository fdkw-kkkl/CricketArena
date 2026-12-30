using System;
using System.Collections;

// 联机会话测试用的最小桩件：只实现 Net/ 里真正用到的成员。
// 不参与 MOD 构建（只在 tests/net 里编译）。
namespace HarmonyLib
{
    internal class HarmonyPriority : Attribute { public HarmonyPriority(int value) {} }
    internal class HarmonyPatch : Attribute
    {
        public HarmonyPatch() {}
        public HarmonyPatch(Type type, string name) {}
    }
    internal static class AccessTools
    {
        public static System.Reflection.MethodInfo Method(Type type, string name)
            => type.GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    }
}

namespace UnityEngine
{
    public class GameObject { public bool active; public void SetActive(bool state) => active = state; }
    internal static class Random
    {
        private static readonly System.Random Rng = new System.Random(42944);
        public static int Range(int minInclusive, int maxExclusive) { return Rng.Next(minInclusive, maxExclusive); }
        public static float Range(float minInclusive, float maxInclusive) { return minInclusive + (float)Rng.NextDouble() * (maxInclusive - minInclusive); }
        public static float value { get { return (float)Rng.NextDouble(); } }
    }

    internal static class Time
    {
        public static float realtimeSinceStartup;
    }

    internal static class Mathf
    {
        public static int RoundToInt(float v) { return (int)Math.Round(v); }
        public static int CeilToInt(float v) { return (int)Math.Ceiling(v); }   // 4.29.5：招式条倒计时
        public static int Max(int a, int b) { return a > b ? a : b; }
        public static int Min(int a, int b) { return a < b ? a : b; }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static int Abs(int v) { return Math.Abs(v); }
    }
}

namespace Mortal.Combat
{
    public enum CombatActionType { 無動作 = 0, 拳 = 1, 劍 = 2, 嘴砲 = 3, 暗器 = 4, 內功 = 5, 捅人, 備揍, 絕招1, 絕招2, 絕招3 }

    public class CombatActionResult
    {
        public bool IsAttackAction() => Action == CombatActionType.捅人;
        public bool IsWeaponAction() => Action == CombatActionType.暗器;
        public bool IsHit;
        public string Name;
        public CombatActionType Action = CombatActionType.無動作;
    }

    public class CombatStatData
    {
        public int PoisonResist, ParalyzedResist, CurrentPoisonValue, CurrentParalyzedValue;
        public int CurrentHealth = 100;
        public int MaxHealth = 100;
        public int CurrentStamina = 10;
        public int MaxStamina = 10;
    }

    public class StatField { public int FinalValue = 10; }
    public class CombatStat
    {
        public StatField Strength = new(), Stamina = new(), Dexterity = new(), Sword = new(),
            Fist = new(), Defence = new(), MartialWeapon = new(), Talking = new();
        public int MaxHealthValue => Data.MaxHealth;
        public int CurrentHealth => Data.CurrentHealth;
        public int CurrentStamina => Data.CurrentStamina;
        public CombatStatData Data = new CombatStatData();
    }

    public class CombatActionButtonPanel
    {
        private string GetActionTip(CombatActionType action) => "原说明";
    }
    public class CombatActionButton
    {
        public string name, info, tip;
        public int count, cost;
        public bool active;
        public void SetName(string text, int n) { name = text; count = n; }
        public void SetCost(int value) => cost = value;
        public void SetTipText(string text) => tip = text;
        public void SetInfoText(string text) => info = text;
        public void Active(bool value) => active = value;
        public void SetActionInfoText(string text) => info = text;
    }
    public class CombatStatPreviewBar
    {
        public UnityEngine.GameObject gameObject = new();
        public int cost;
        public void Setup(int current, int max, int value) => cost = value;
    }
    public class CombatActionItem
    {
        public string Name, Source;
        public int OverrideCount, Cost;
        public bool HasNameOverride(string key) => key==Source;
        public void RefreshPrimary(int stamina) {}
    }
    public class CombatActionController
    {
        public CombatActionButton ActionInfo = new();
        private readonly System.Collections.Generic.Dictionary<CombatActionType, CombatActionItem> Actions = new();
        public CombatActionItem GetActionItem(CombatActionType action) =>
            Actions.TryGetValue(action, out var item) ? item : Actions[action]=new CombatActionItem { Name=action.ToString() };
        public void ResetActionName(CombatActionType a, string k) => GetActionItem(a).Source=null;
        public void RemoveActionCostOverride(CombatActionType a, string k) => GetActionItem(a).Cost=0;
        public void SetActionName(CombatActionType a, CombatStateEffect e, string k, int p, bool exclusive) => GetActionItem(a).Source=e.Key;
        public void SetActionCostOverride(CombatActionType a, CombatStateEffect e, int cost, bool all) => GetActionItem(a).Cost=cost;
        public bool IsPrimaryVariant(CombatActionType a, string k) => GetActionItem(a).Source==k;
        public bool IsActionSuppressed(CombatActionType a, string k) => false;
        public int Realm;
        public int GetStaminaLevel() => Realm;
        public int CurrentTotalDamage => Damage;
        public IEnumerator AddStateEffect(string k, int n) { Effects[k]=new CombatStateEffect { Key=k }; yield break; }
        public IEnumerator InstantlyRemoveEffectByKey(string k) { Effects.Remove(k); yield break; }
        public string name = "";
        public CombatStatController Stat = new();
        public readonly System.Collections.Generic.Dictionary<string, CombatStateEffect> Effects = new();
        public CombatStateEffect GetEffect(string key) => Effects.TryGetValue(key, out var effect) ? effect : null;
        public int Poison { get => Stat.Data.CurrentPoisonValue; set => Stat.Data.CurrentPoisonValue=value; }
        public int Paralysis { get => Stat.Data.CurrentParalyzedValue; set => Stat.Data.CurrentParalyzedValue=value; }
        public CombatStatUI UI = new();
        public IEnumerator ResetPoisonValue() { Poison=0; yield break; }
        public IEnumerator ResetParalyzedValue() { Paralysis=0; yield break; }
        public IEnumerator ModifyStamina(int delta) { Stat.Data.CurrentStamina += delta; yield break; }
        public IEnumerator ModifyPoisonValue(int delta)
        {
            CricketArena.Patch_ArenaPoison.Prefix(Stat, ref delta);
            Poison += delta;
            yield break;
        }
        public IEnumerator ModifyParalyzedValue(int delta) { Paralysis += delta; yield break; }
        public CombatActionResult CurrentActionResult = new();
        public int NativeCost;
        public int Damage;
        public void SetCurrentTotalDamage(int amount) => Damage = amount;
        public CombatActionController Character => this;
        public string Animation;
        public int Animations;
        public IEnumerator TriggerEffectAfterAttacked() { yield break; }
        public IEnumerator Attack(int[] dmg, bool hit, string anim) => Play("attack", dmg[0], hit);
        public IEnumerator Weapon(int dmg, bool hit, string anim) => Play("weapon", dmg, hit);
        public IEnumerator Ultimate(int[] dmg, bool hit, string anim) => Play("ultimate", dmg[0], hit);
        private IEnumerator Play(string name, int delta, bool hit)
        {
            CombatManager.Instance.AnimationOrder += name;
            Animation = name;
            Animations++;
            var m = CombatManager.Instance;
            var other = this == m.PlayerAction ? m.EnemyAction : m.PlayerAction;
            if (hit) other.Stat.Data.CurrentHealth += delta;
            yield break;
        }
        public bool IsDead => Stat.CurrentHealth <= 0;
        public IEnumerator ModifyHealth(int amount) { Stat.Data.CurrentHealth += amount; yield break; }
        public void StartCoroutine(IEnumerator e) { while(e.MoveNext()) {} }
        public bool CanAct = true;
        public CombatActionType UltimateLevel = CombatActionType.絕招1;
        public CombatActionType GetCurrentUltimateLevel() => UltimateLevel;
        public bool CanUseAnyAction() { return CanAct; }
        // 4.29.2：人物被游戏限定出招（愤怒 / 疯狂只准某一招，或整回合 CanAction 关掉）
        public bool ForcedMode;
        public CombatActionType ForcedAct = CombatActionType.無動作;
        public bool IsAutoAction() { return ForcedMode; }
        public CombatActionResult AutoAction() { return new CombatActionResult { Action = ForcedAct }; }
    }

    public class CombatManager
    {
        public static CombatManager Instance;
        public void DisplayPoison(int delta, CombatActionController victim) {}
        public string AnimationOrder = "";
        private IEnumerator ActionCost(CombatActionController actor, CombatActionType action, float rate)
        {
            IEnumerator cost = null;
            if (CricketArena.Patch_MoveCost.Prefix(actor, ref cost)) actor.Stat.Data.CurrentStamina -= actor.NativeCost;
            else yield return cost;
        }
        private IEnumerator SimpleActionHandle(CombatActionController actor, CombatActionController other,
            CombatActionResult own, CombatActionResult foe)
        {
            yield return actor.Attack(new[] { -1 }, true, "");
        }
        public CombatActionType Submitted;
        public void Action(CombatActionType action) { Submitted = action; }
        private CombatActionResult _enemyActionResult;
        public int CurrentRounds = 1;
        public CombatActionController PlayerAction = new CombatActionController { name = "L" };
        public CombatActionController EnemyAction = new CombatActionController { name = "R" };

        public CombatActionResult EnemyActionSeen()
        {
            return (CombatActionResult)typeof(CombatManager)
                .GetField("_enemyActionResult", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(this);
        }
    }
}

namespace CricketArena
{
    public sealed class FighterBuild
    {
        public System.Collections.Generic.Dictionary<string,int> Books = new(), Talents = new(), Equips = new();
        public System.Collections.Generic.List<string> DisabledTalents = new();
        public System.Collections.Generic.List<string> Specials = new(), Supports = new(), DisabledSpecials = new();
        public System.Collections.Generic.Dictionary<string,string> SpecialTriggers = new(), SupportTriggers = new();
        public System.Collections.Generic.Dictionary<string,string> SpecialExpires = new(), SupportExpires = new();
        public FighterBuild Clone() => new FighterBuild {
            Books = new(Books), Talents = new(Talents), Specials = new(Specials), Supports = new(Supports),
            SpecialTriggers = new(SpecialTriggers), SupportTriggers = new(SupportTriggers),
            SpecialExpires = new(SpecialExpires), SupportExpires = new(SupportExpires)
        };
        public string CharId = "";
        public string DisplayName = "";
    }

    internal sealed class FakeLog
    {
        public void LogInfo(string s) { Console.WriteLine("   [log] " + s); }
        public void LogWarning(string s) { Console.WriteLine("   [warn] " + s); }
        public void LogError(string s) { Console.WriteLine("   [err] " + s); }
    }

    internal static class Plugin
    {
        public const string Version = "4.29.67";
        public static string CustomContentPath;
        public static string DataDir = "";   // 4.29.0：联机战绩写文件用，测试里留空就不落盘
        public static readonly FakeLog Log = new FakeLog();
    }

    // 4.29.11：NetSession 的自动再战要判「是不是停在配置界面」，测试桩只给这几个值
    public enum ArenaPhase { None = 0, Configuring = 1, Preparing = 2, Fighting = 3, Finished = 4 }

    internal static class UiTheme { public static void SaveSettings() {} }
    public static partial class ArenaRuntime
    {
        public static bool KeyActive = true;
        public static bool BattlePrepared => _battlePrepared;
        public static int ReportedRounds;
        public sealed class TestMatch { public string CsvPath; }
        public static TestMatch LastMatch = new();
        public static void MatchEnd(bool won) {}
        public static void MatchNoteAction(string side, Mortal.Combat.CombatActionType action) {}
        public static void StatsAdd(bool won, int rounds) { ReportedRounds = rounds; }
        public static string ConfigStatus;
        private static void DiagTrace(string msg) {}
        private static Mortal.Combat.CombatActionResult PickWeightedAction(Mortal.Combat.CombatActionController ctl) => null;
        public static FighterBuild LeftBuild = new FighterBuild { CharId = "hero", DisplayName = "我" };
        public static bool ChainMode;
        public static readonly System.Collections.Generic.List<FighterBuild> ChainLeft = new System.Collections.Generic.List<FighterBuild>();
        public static readonly System.Collections.Generic.List<FighterBuild> ChainRight = new System.Collections.Generic.List<FighterBuild>();
        public static int LastLeftHp = -1;
        public static int LastRightHp = -1;
        public static void OnChainQueueChanged() { }
        public static FighterBuild RightBuild;
        public static bool Fighting = true;
        public static int RefreshCount;
        public static void RefreshNetButtons() { RefreshCount++; }
        // 4.29.2：招式条按这个判「这一颗能不能点」（桩只验证禁令）
        public static bool ActionUsable(Mortal.Combat.CombatActionController ctl, Mortal.Combat.CombatActionType act) { return !IsActionBanned(act) && (ctl == null || ctl.Stat.Data.CurrentStamina >= -ProbedCost(ctl, act, -ctl.NativeCost)); }
        // 4.29.10：GameCanAct 的 catch 兜底用
        public static bool CanAct(Mortal.Combat.CombatActionController ctl) { return ctl == null || ctl.CanAct; }
        public static string SceneLevelName;
        public static int MusicIndex = -1;
        public static int SeriesTarget = 1;
        public static int LeftWins;
        public static int RightWins;
        public static bool SeriesOver;
        public static string SeriesLabel { get { return SeriesTarget <= 1 ? "单局" : (SeriesTarget == 3 ? "三局两胜" : "五局三胜"); } }
        public static string SeriesScore { get { return LeftWins + " : " + RightWins; } }
        public static string SeriesStatus()
        {
            if (SeriesTarget <= 1) return "";
            int need = SeriesTarget / 2 + 1;
            if (SeriesOver) return "系列赛结束 " + SeriesScore + "（" + SeriesLabel + "）";
            if (LeftWins == 0 && RightWins == 0) return "";
            int left = need - System.Math.Max(LeftWins, RightWins);
            return "系列赛 " + SeriesScore + "（" + SeriesLabel + "，还差 " + left + " 局）";
        }
        public static bool TournamentActive;
        public static bool ChainActive;
        public static int StartRequests;

        public static string NameOf(string key) { return key == "hero" ? "我" : key; }
        public static string NameOfBuild(FighterBuild b) { return b == null ? "" : (b.DisplayName ?? b.CharId ?? ""); }
        public static void RequestStart() { StartRequests++; }
        public static void SetManual(bool on) { }
        public static IEnumerator OnGameOver(bool win) { yield break; }
        // 4.29.11：结果窗里两边选完之后的落地（测试桩只记次数 / 选了什么）
        public static ArenaPhase Phase = ArenaPhase.Configuring;
        public static int AfterResultCalls;
        public static bool AfterResultAgain;
        // 4.29.15：NetSession 重连后收掉旧结果窗要用
        public static bool NetResult;
        // 真代码里 NetAfterResult 会先把 NetResult 置假（关掉结果窗），桩也照着来
        public static void NetAfterResult(bool again) { AfterResultCalls++; AfterResultAgain = again; NetResult = false; }
    }

    public static partial class ArenaData
    {
        public static string BuildToLine(FighterBuild b)
        {
            if (b == null) return "";
            return (b.CharId ?? "") + "|" + (b.DisplayName ?? "");
        }

        public static FighterBuild BuildFromLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            var f = line.Split('|');
            return new FighterBuild { CharId = f[0], DisplayName = f.Length > 1 ? f[1] : f[0] };
        }

    }

    internal class ArenaOverlay
    {
        public static int Refreshes;
        public static void MarkDirty() { Refreshes++; }
        public static ArenaOverlay Instance = null;
        public static bool NetPanelOpen = false;
        public static void CloseNetPanel() { NetPanelOpen = false; }
        internal static void ApplyPeerBuild(FighterBuild b) { LastPeer = b; }
        internal static void MarkPreviewDirty() { }
        internal static void ApplyPeerRules(string scene, int music, int series) { LastRules = scene + "|" + music + "|" + series; }
        internal static void SyncRoundLimitBox(int limit) { LastRoundLimitBox = limit; }
        public static int LastRoundLimitBox = -1;
        public static FighterBuild LastPeer;
        public static string LastRules;
        public void StartCoroutine(IEnumerator e) { }
    }

    internal static class NetGlue
    {
        public static void OnBattleReturned() { }
    }

    // 4.28.3：真身是联机候场聊天框（只画 UI），测试里只留「收到什么」这一句
    internal static class NetChat
    {
        public static string LastIn;
        public static string LastToast;   // 4.29.4：掉线 / 战斗中的提示，也留一句方便断言
        public static void Reset() { LastIn = null; LastToast = null; }
        public static void OnReceive(string who, string text) { LastIn = who + "|" + text; }
        public static void Notify(string msg) { LastToast = msg; }
    }

    internal static class NetSessionExtensions { }
}
