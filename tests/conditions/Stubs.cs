using System.Collections;
using System.Collections.Generic;
using Mortal.Combat;

// ---------------------------------------------------------------------------
// 只为了让 ArenaRuntime.Specials.cs 能脱离 Unity / 游戏本体编译的最小桩件。
// 这些桩件只在测试工程里生效，不会被编进 MOD。
// ---------------------------------------------------------------------------

namespace UnityEngine
{
    public static class Mathf
    {
        public static int Max(int a, int b) { return a > b ? a : b; }
        public static int Min(int a, int b) { return a < b ? a : b; }
        public static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
    }
}

namespace Mortal.Combat
{
    public class CombatActionController
    {
        public readonly List<string> Effects = new List<string>();

        public List<string> GetEffectKeyList() { return new List<string>(Effects); }

        public IEnumerator InstantlyRemoveEffectByKey(string key, bool notify = false)
        {
            Effects.Remove(key);
            yield break;
        }
    }

    public class CombatManager
    {
        public static CombatManager Instance = new CombatManager();

        public int CurrentRounds;
        public readonly List<IEnumerator> Started = new List<IEnumerator>();

        // 4.23.94：一次性词条的归属探测会读这两边
        public CombatActionController PlayerAction;
        public CombatActionController EnemyAction;

        public void StartCoroutine(IEnumerator e)
        {
            if (e == null) return;
            Started.Add(e);
            while (e.MoveNext()) { }   // 测试里直接跑完，不模拟帧
        }
    }
}

namespace CricketArena
{
    public class Logger
    {
        public readonly List<string> Info = new List<string>();
        public readonly List<string> Warn = new List<string>();
        public void LogInfo(string s) { Info.Add(s); }
        public void LogWarning(string s) { Warn.Add(s); }
        public void LogError(string s) { Warn.Add(s); }
    }

    public static class Plugin
    {
        public static Logger Log = new Logger();
    }

    // 4.29.40：条件测试只编 ArenaRuntime.Specials.cs，这里给出自制 key 的最小判定桩，
    // 保证 CheckHoldExpireSide 跳过自制词条时能通过编译。
    public static class ArenaData
    {
        public static bool IsCustomKey(string key) { return !string.IsNullOrEmpty(key) && key.StartsWith("@"); }
        public static bool IsCustomSupport(string key) { return !string.IsNullOrEmpty(key) && key.StartsWith("@sup:"); }
    }

    public class FighterBuild
    {
        public string CharId;
        // 4.23.94：CheckOnceTriggered 要按「对对方」判断词条挂在哪一侧，桩件里给个空列表即可
        public List<string> SpecialFoe = new List<string>();
    }

    public static partial class ArenaRuntime
    {
        private static int _arenaRounds = 1;

        // 4.23.94：CheckOnceTriggered 用 ReferenceEquals(build, LeftBuild) 分辨自己是对面哪一边
#pragma warning disable CS0649, CS0169
        private static FighterBuild LeftBuild;
#pragma warning restore CS0649, CS0169
        private static FighterBuild RightBuild;

        public static void TestSetArenaRounds(int r) { _arenaRounds = r; }
        public static int TestArenaRounds() { return _arenaRounds; }

        // 4.23.60 起 ArenaRuntime.Specials.cs 会调 FoeOf；桩件里没有真对手，原样返回。
        public static CombatActionController FoeOf(CombatActionController ctl) { return ctl; }

        // 4.29.18：ResetOnceSpecials / BeginOnceBattle 会清自制词条的运行时缓存，桩件里空实现。
        public static void ResetCustomRuntime() { }

        // 与游戏里一致：S905_2 与 S905 视为同一个基底
        private static string KeyBase(string key)
        {
            if (string.IsNullOrEmpty(key)) return key;
            int i = key.LastIndexOf('_');
            return i > 0 ? key.Substring(0, i) : key;
        }

        private static bool HasEffectBase(CombatActionController c, string key)
        {
            if (c == null || key == null) return false;
            string b = KeyBase(key);
            foreach (var e in c.GetEffectKeyList())
                if (KeyBase(e) == b) return true;
            return false;
        }

        private static IEnumerator AddSpecial(CombatActionController c, string key, int copies = 1, bool exact = false)
        {
            if (c != null && !string.IsNullOrEmpty(key)) c.Effects.Add(key);
            yield break;
        }

        private static IEnumerator AddSupport(CombatActionController c, string key)
        {
            return AddSpecial(c, key, 1, false);
        }

        // 与游戏侧同名辅助：Specials.cs 里统一走 RunCoroutine(安全启动协程)
        private static void RunCoroutine(IEnumerator routine)
        {
            if (routine == null) return;
            var m = CombatManager.Instance;
            if (m == null) return;
            m.StartCoroutine(routine);
        }
    }
}
