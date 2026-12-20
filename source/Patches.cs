using System;
using System.Reflection;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using HarmonyLib;
using Mortal.Combat;
using Mortal.Core;
using UnityEngine.UI;

namespace CricketArena
{
    [HarmonyPatch(typeof(CombatLevelConfig), "Get")]
    public static class Patch_LevelConfigGet
    {
        private static bool Prefix(CombatLevelConfig __instance, string name, ref CombatLevel __result)
        {
            if (!ArenaRuntime.IsArenaLevel(name)) return true;
            __result = ArenaRuntime.GetPlaceholderLevel(__instance);
            return __result == null;
        }
    }

    [HarmonyPatch(typeof(CombatManager), "StartRound")]
    public static class Patch_StartRound
    {
        private static bool Prefix(CombatManager __instance, ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive || ArenaRuntime.BattlePrepared) return true;
            // 4.29.32：反射造不出原版协程时别吞掉它 —— 以前把 null 交给包装协程，
            // 结果是「原版没跑、包装也空转」，整场回合逻辑静默停摆。
            var inner = Routines.Create(__instance, "StartRound");
            if (inner == null) return true;
            __result = ArenaRuntime.WrapStartRound(__instance, inner);
            return false;
        }
    }

    [HarmonyPatch(typeof(CombatManager), "Start")]
    public static class Patch_CombatStart
    {
        private static void Prefix(CombatManager __instance)
        {
            if (PlayerStatManagerData.Instance == null
                || PlayerStatManagerData.Instance.CurrentSceneKey != ArenaRuntime.SceneKey) return;
            var combat = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Combat");
            if (combat.IsValid() && combat.isLoaded)
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(combat);
        }
    }

    [HarmonyPatch(typeof(CombatActionController), "InitSkill")]
    public static class Patch_InitSkill
    {
        private static bool Prefix()
        {
            return !ArenaRuntime.KeyActive;
        }
    }

    internal static class CoroLog
    {
        public static string LastSimple = "";
        public static string RoundStartStack = "";
        public static IEnumerator WrapWait(IEnumerator inner)
        {
            Plugin.Log.LogInfo("[coro] WaitNextInput enter");
            ArenaRuntime.DiagTrace("coro WaitNextInput enter");
            Active.Add("WaitNextInput");
            Entered["WaitNextInput"] = Entered.TryGetValue("WaitNextInput", out var en) ? en + 1 : 1;
            TotalEnter++;
            bool fed = false;
            try
            {
                while (inner != null && inner.MoveNext())
                {
                    if (!fed)
                    {
                        fed = true;
                        // 4.23.26：先等回合节奏闸门。新回合刚开始的 0.45 秒内不推进，
                        // 否则台词 / 旁白会在玩家看清之前就被点掉，整体观感就是「忽然变快」。
                        while (!ArenaRuntime.TempoRunning || !ArenaRuntime.TempoGateOpen) yield return null;
                        try
                        {
                            var f = ArenaData.AccessTools_Field(typeof(CombatManager), "_triggerNextInput");
                            if (f != null) { f.SetValue(CombatManager.Instance, true); ArenaRuntime.FeedCount++; ArenaRuntime.DiagTrace("wait fed once"); }
                        }
                        catch { }
                    }
                    yield return inner.Current;
                }
            }
            finally
            {
                Active.Remove("WaitNextInput");
                Exited["WaitNextInput"] = Exited.TryGetValue("WaitNextInput", out var ex) ? ex + 1 : 1;
                TotalExit++;
                Plugin.Log.LogInfo("[coro] WaitNextInput exit");
                ArenaRuntime.DiagTrace("coro WaitNextInput exit");
            }
        }

        public static readonly List<string> Active = new List<string>();
        public static readonly Dictionary<string, int> Entered = new Dictionary<string, int>();
        public static readonly Dictionary<string, int> Exited = new Dictionary<string, int>();
        public static int TotalEnter, TotalExit;

        /// <summary>4.23.26：真的有一个 WaitNextInput 在等输入（进入次数 − 退出次数）。</summary>
        public static bool WaitingNextInput
        {
            get
            {
                Entered.TryGetValue("WaitNextInput", out var en);
                Exited.TryGetValue("WaitNextInput", out var ex);
                return en - ex > 0;
            }
        }

        /// <summary>4.23.26：清掉跨场残留的协程记录（被杀掉的协程不会走 finally）。</summary>
        public static void ClearStale()
        {
            Active.Clear();
            Entered.Clear();
            Exited.Clear();
        }
        public static IEnumerator Wrap(IEnumerator inner, string tag)
        {
            Plugin.Log.LogInfo("[coro] " + tag + " enter");
            ArenaRuntime.DiagTrace("coro " + tag + " enter");
            Active.Add(tag);
            Entered[tag] = Entered.TryGetValue(tag, out var en) ? en + 1 : 1;
            TotalEnter++;
            try
            {
                while (inner != null && inner.MoveNext()) yield return inner.Current;
            }
            finally
            {
                Active.Remove(tag);
                Exited[tag] = Exited.TryGetValue(tag, out var ex) ? ex + 1 : 1;
                TotalExit++;
                Plugin.Log.LogInfo("[coro] " + tag + " exit");
                ArenaRuntime.DiagTrace("coro " + tag + " exit");
            }
        }
    }

    [HarmonyPatch(typeof(CombatManager), "ActionRoundHandle")]
    public static class Patch_RoundArgs
    {
        private static void Prefix(CombatActionResult __0, CombatActionResult __1)
        {
            if (ArenaRuntime.KeyActive)
            {
                try
                {
                    var cm = CombatManager.Instance;
                    ArenaRuntime.ResolveActiveMoves(cm, __0, __1);
                    ArenaRuntime.ReportResolvedRound(cm != null ? cm.CurrentRounds : 0, __0, __1);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[arena] 回合记录或主动招式失败 " + e); }
            }
            // 只在竞技场内做调用栈诊断：普通战斗里每回合都会走到这里，
            // 全局抓 StackTrace 会拖慢原版战斗并刷日志。
            if (!ArenaRuntime.KeyActive) return;
            try
            {
                var st = new System.Diagnostics.StackTrace(1, false);
                string s2 = "";
                for (int i = 0; i < st.FrameCount && i < 5; i++)
                {
                    var m = st.GetFrame(i).GetMethod();
                    if (m != null) s2 += (s2.Length > 0 ? "<" : "") + m.DeclaringType?.Name + "." + m.Name;
                }
                CoroLog.RoundStartStack = s2;
                ArenaRuntime.DiagTrace("RoundStart caller " + s2);
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(CombatManager), "ActionRoundHandle")]
    public static class Patch_CoroRoundHandle
    {
        private static void Postfix(ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive || __result == null) return;
            if (NetSession.InBattle && NetBattle.Active)
            {
                int round = -1;
                try { round = CombatManager.Instance != null ? CombatManager.Instance.CurrentRounds : -1; } catch { }
                __result = NetBattle.WrapRoundResolution(__result, round);
            }
            __result = CoroLog.Wrap(__result, "ActionRoundHandle");
        }
    }

    [HarmonyPatch(typeof(CombatManager), "StartRound")]
    public static class Patch_CoroStartRound
    {
        private static void Postfix(CombatManager __instance, ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive || __result == null) return;
            // 首回合由 Patch_StartRound 的 Prefix 负责准备场景。后续回合原版会直接
            // 返回协程，因此这里单独包住客户端入口，保证上一回合的房主状态先落地。
            if (ArenaRuntime.BattlePrepared && NetSession.InBattle && NetSession.IsClient && NetBattle.Active)
                __result = ArenaRuntime.WrapStartRound(__instance, __result);
            __result = CoroLog.Wrap(__result, "StartRound");
        }
    }

    [HarmonyPatch(typeof(CombatManager), "SimpleActionHandle")]
    public static class Patch_SimpleArgs
    {
        private static void Prefix(CombatActionController attacker, CombatActionController target,
            CombatActionResult attackerActionResult, CombatActionResult targetActionResult)
        {
            if (!ArenaRuntime.KeyActive) return;
            try
            {
                CoroLog.LastSimple = (attacker != null ? attacker.CharacterName : "?") + " -> "
                    + (target != null ? target.CharacterName : "?") + " atk=" + attackerActionResult.Action
                    + "/" + attackerActionResult.ResultType + " tgt=" + targetActionResult.Action
                    + "/" + targetActionResult.ResultType + " ts=" + Time.timeScale;
                ArenaRuntime.DiagTrace("SimpleArgs " + CoroLog.LastSimple);
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetTalkingDialog")]
    public static class Patch_BuyiTalk
    {
        private static bool Prefix(CombatStatController __instance, ref string __result)
        {
            if (!ArenaRuntime.KeyActive) return true;
            var nm = TalkNames.Of(__instance);
            if (string.IsNullOrEmpty(nm) || !nm.Contains("唐布衣")) return true;
            var line = ArenaData.ScriptedLine(nm, 0);
            if (string.IsNullOrEmpty(line)) return true;
            __result = line;
            return false;
        }
    }

    [HarmonyPatch]
    public static class Patch_StopCalls
    {
        public static int StopCount;
        public static string LastStop = "";
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(MonoBehaviour), "StopCoroutine", new Type[] { typeof(Coroutine) });
            yield return AccessTools.Method(typeof(MonoBehaviour), "StopAllCoroutines");
        }
        private static void Prefix(MonoBehaviour __instance)
        {
            if (!ArenaRuntime.KeyActive) return;
            try
            {
                string who = __instance != null ? __instance.GetType().Name + "/" + __instance.name : "?";
                var st = new System.Diagnostics.StackTrace(1, false);
                string caller = "";
                for (int i = 0; i < st.FrameCount && i < 3; i++)
                {
                    var m = st.GetFrame(i).GetMethod();
                    if (m != null) caller += (caller.Length > 0 ? "<" : "") + m.DeclaringType?.Name + "." + m.Name;
                }
                StopCount++;
                LastStop = who + " <- " + caller;
                ArenaRuntime.DiagTrace("STOP " + LastStop);
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(CombatManager), "Action")]
    public static class Patch_ActionPublic
    {
        public static int Calls;
        public static string LastStack = "";
        private static bool Prefix(CombatManager __instance, ref CombatActionType playerAction)
        {
            if (!ArenaRuntime.KeyActive) return true;
            try
            {
                Calls++;
                var st = new System.Diagnostics.StackTrace(1, false);
                string s2 = "";
                for (int i = 0; i < st.FrameCount && i < 4; i++)
                {
                    var m = st.GetFrame(i).GetMethod();
                    if (m != null) s2 += (s2.Length > 0 ? "<" : "") + m.DeclaringType?.Name + "." + m.Name;
                }
                LastStack = playerAction + " <- " + s2;
                ArenaRuntime.DiagTrace("Action call " + LastStack);
            }
            catch { }
            if (!ArenaRuntime.RouteCommand(__instance, ref playerAction)) return false;
            // 4.29.3：真正提交前按游戏规则再核一遍（扰乱 / 限定出招 / 被禁用时不让这一招打出去）
            try
            {
                if (NetBattle.Active && NetSession.InBattle && NetBattle.LocalManualSide)
                    playerAction = NetBattle.SubmitPending ? playerAction : NetBattle.SanitizePick(__instance != null ? __instance.PlayerAction : null, playerAction, "submit");
            }
            catch { }
            // 联机手操：原版按钮点招时把这一下拦下来，与对面换招后再提交
            try { return NetBattle.InterceptNativeAction(playerAction); }
            catch (Exception e) { Plugin.Log.LogWarning("[net] intercept action: " + e.Message); return true; }
        }
    }

    /// <summary>
    /// 4.27.1：一方这回合「没法行动」时，原版 StartRound 会自己跳过出招、直接 StartAction(無動作) 并 yield break ——
    /// 那一走法完全不经过联机的换招流程，两边就往不同方向跑（对面还在等你，你已经在打下一回合）。
    /// 联机手操时把「本方能不能动」顶成 true，让原版照常把出招面板亮起来，由玩家在招式条上点「闲置」跳过这一回合。
    /// </summary>
    [HarmonyPatch(typeof(CombatActionController), "CanUseAnyAction")]
    public static class Patch_PlayerCanUseAnyAction
    {
        private static bool Prefix(CombatActionController __instance, ref bool __result)
        {
            if (!ArenaRuntime.KeyActive) return true;
            if (NetBattle.Probing) return true;
            if (!NetBattle.Active || !NetSession.InBattle || !NetBattle.LocalManualSide) return true;
            var m = CombatManager.Instance;
            if (m == null || !ReferenceEquals(m.PlayerAction, __instance)) return true;
            __result = true;   // 面板照常亮；真的一个按钮都点不了时，玩家点招式条上的「闲置」
            return false;
        }
    }

    /// <summary>
    /// 4.27.1：联机时对面这一回合出什么招，已经由 MOD 用 NetBattle.ApplyEnemyField 塞进 _enemyActionResult 了；
    /// 但原版 StartAction 里还有一句「玩家没表露意图、敌方又能动、命中率过了随机就重新算一次敌方出招」，
    /// 它会把同步来的招顶掉（尤其本方点了「闲置」时几乎是必然触发），两边各跑各的招 —— 血量对不上、看着像战斗出错。
    /// 这里在联机对局里直接返回同步下来的那一招，不让原版再摇一次。
    /// </summary>
    [HarmonyPatch(typeof(CombatActionController), "GetActionByPlayerAction")]
    public static class Patch_ForcedEnemyAction
    {
        // 单机时原版可能根据玩家动作再选一次敌招，这次也遵守禁令。
        private static void Postfix(CombatActionController __instance, ref CombatActionResult __result)
        {
            if (!ArenaRuntime.KeyActive || !ArenaRuntime.HasRules || NetSession.InBattle || __result == null) return;
            var cm = CombatManager.Instance;
            if (cm == null || cm.EnemyAction != __instance || __instance.IsAutoAction()) return;
            __result = ArenaRuntime.ApplyRules(__result, __instance, "R");
        }

        private static bool Prefix(CombatActionController __instance, ref CombatActionResult __result)
        {
            if (!ArenaRuntime.KeyActive) return true;
            if (!NetBattle.Active || !NetSession.InBattle || !NetBattle.HasForcedEnemy) return true;
            // 4.27.2：只认「这一回合」同步来的招；回合对不上就不插手（否则异常路径下会重放上一回合的招）
            var cm = CombatManager.Instance;
            if (cm == null || NetBattle.ForcedRound != cm.CurrentRounds) return true;
            // 4.29.47：对方被限定出招时，发送端已经把它抽到的唯一动作放进 ForcedEnemy。
            // 接收端绝不能再调用本机 AutoAction()：它会消耗本机独立随机，双方可能抽到不同动作。
            try
            {
                var act = NetBattle.ForcedEnemy;
                __result = new CombatActionResult { Action = act };
                Plugin.Log.LogInfo("[net] 敌方这一回合按同步来的招走：" + act);
                return false;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[net] forced enemy action: " + e.Message);
                return true;
            }
        }
    }

    [HarmonyPatch]
    public static class Patch_DialogNull
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var nm in new[] { "GetCowardDialog", "GetNoActionDialog", "GetStopActionDialog" })
            {
                var mi = AccessTools.Method(typeof(CombatStatController), nm);
                if (mi != null) yield return mi;
            }
        }
        private static bool Prefix(CombatStatController __instance, ref string __result)
        {
            if (!ArenaRuntime.KeyActive) return true;
            try
            {
                var f = ArenaData.AccessTools_Field(typeof(CombatStatController), "_talkingDialog");
                if (f != null && f.GetValue(__instance) == null) { __result = ""; return false; }
                ArenaRuntime.EnsureDialogArrays(__instance);
            }
            catch { }
            return true;
        }
    }

    [HarmonyPatch]
    public static class Patch_StageLog
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            (Type t, string n)[] list = new (Type, string)[]
            {
                (typeof(CombatActionController), "ApplyEffectAfterAction"),
                (typeof(CombatUIManager), "ShowMenuPanel"),
                (typeof(CombatUIManager), "ShowActionInfoPanel"),
                (typeof(CombatManager), "ShowDiceResult"),
                (typeof(CombatManager), "ExecuteFailureActionDialog"),
                (typeof(CombatManager), "CompareActionHandle"),
                (typeof(CombatManager), "SimpleActionHandle"),
                (typeof(CombatManager), "AttackActionHandle"),
                (typeof(CombatManager), "WeaponActionHandle"),
                (typeof(CombatManager), "UltimateActionHandle"),
                (typeof(CombatManager), "ActionCost"),
                (typeof(CombatManager), "DisplayStamina"),
                (typeof(CombatActionController), "ModifyStamina"),
                (typeof(CombatActionController), "AddStateEffect"),
                (typeof(CombatActionController), "TriggerEffectAfterAttacked"),
                (typeof(CombatActionController), "Say"),
                (typeof(CombatManager), "TalkActionHandle"),
                (typeof(CombatManager), "WaitNextInput"),
            };
            foreach (var (t, n) in list)
            {
                var mi = AccessTools.Method(t, n);
                if (mi != null) yield return mi;
            }
        }
        private static void Prefix(MethodBase __originalMethod)
        {
            if (!ArenaRuntime.KeyActive) return;
            try { ArenaRuntime.DiagTrace("stage " + __originalMethod.DeclaringType?.Name + "." + __originalMethod.Name); } catch { }
        }
    }

    internal static class TalkNames
    {
        public static string Of(CombatStatController stat)
        {
            try
            {
                var m = CombatManager.Instance;
                if (m != null && stat != null)
                {
                    if (m.PlayerAction?.Stat == stat)
                    {
                        var c = ArenaData.GetCharacter(ArenaRuntime.LeftBuild?.CharId);
                        if (c != null && !string.IsNullOrEmpty(c.Name)) return c.Name;
                    }
                    if (m.EnemyAction?.Stat == stat)
                    {
                        var c = ArenaData.GetCharacter(ArenaRuntime.RightBuild?.CharId);
                        if (c != null && !string.IsNullOrEmpty(c.Name)) return c.Name;
                    }
                }
            }
            catch { }
            try { return stat?.Data?.Name ?? ""; } catch { return ""; }
        }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetTalkingDialog")]
    public static class Patch_TalkFallback
    {
        private static void Postfix(CombatStatController __instance, ref string __result)
        {
            if (!ArenaRuntime.KeyActive) return;
            try
            {
                var nm = TalkNames.Of(__instance);
                // 赵活（且仅有赵活本人）：按「道德」分档的专属嘴炮台词（恶 / 普 / 善）
                if (ZhaoHuo.Is(__instance))
                {
                    var zl = ArenaData.ZhaoHuoMouthLine();
                    if (!string.IsNullOrEmpty(zl)) __result = Zh.Dlg(zl);
                    return;
                }
                // 4.23.2：台词覆盖表优先；「移除嘴攻台词」的人物直接返回空串
                if (ArenaData.TalkOverrideSilent(nm)) { __result = ""; return; }
                var ovLine = ArenaData.TalkOverrideLine(nm, 0);
                if (!string.IsNullOrEmpty(ovLine)) { __result = Zh.Dlg(ovLine); return; }
                var scripted = ArenaData.ScriptedLine(nm, 0);
                if (!string.IsNullOrEmpty(scripted)) { __result = Zh.Dlg(scripted); return; }
                bool valid = !string.IsNullOrEmpty(__result) && !__result.Contains("未知") && !__result.StartsWith("[");
                if (!valid && !ArenaData.IsScriptedName(nm))
                {
                    __result = Zh.Dlg(ArenaData.CommonLine());
                    if (Plugin.DebugMode) Plugin.Log.LogInfo("[talk] " + nm + " -> 通用嘴炮");
                }
                // 4.23.25：本方法自己的赋值可能在 Patch_DialectTalking 之后执行，顺序不保证，所以这里也归一一次。
                __result = Zh.Dlg(__result);
            }
            catch { }
        }
    }

    /// <summary>当前台词是否属于「赵活」（主角）。</summary>
    internal static class ZhaoHuo
    {
        /// <summary>
        /// 按「这一侧用的是不是 #player 配置」判断，而不是比名字：
        /// 之前按名字判断，任何同名/重名角色都会被误判成赵活，从而说出主角的嘴炮。
        /// </summary>
        public static bool Is(CombatStatController stat)
        {
            try
            {
                var m = CombatManager.Instance;
                if (m == null || stat == null) return false;
                if (m.PlayerAction?.Stat == stat)
                    return ArenaRuntime.LeftBuild != null && ArenaRuntime.LeftBuild.CharId == ArenaData.PlayerKey;
                if (m.EnemyAction?.Stat == stat)
                    return ArenaRuntime.RightBuild != null && ArenaRuntime.RightBuild.CharId == ArenaData.PlayerKey;
            }
            catch { }
            return false;
        }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetStopTalkDialog")]
    public static class Patch_StopTalkScript
    {
        private static bool Prefix(CombatStatController __instance, ref string __result)
        {
            if (!ArenaRuntime.KeyActive) return true;
            var nm = TalkNames.Of(__instance);
            if (ZhaoHuo.Is(__instance)) return true;   // 赵活：用原版
            if (ArenaData.TalkKeepOriginal(nm)) return true;   // 4.23.5：保持原版
            // 4.23.2：台词覆盖表优先（原游戏现成台词键）
            var ovl = ArenaData.TalkOverrideLine(nm, 1);
            if (!string.IsNullOrEmpty(ovl)) { __result = ovl; return false; }
            if (!ArenaData.IsScriptedName(nm)) return true;
            var line = ArenaData.ScriptedLine(nm, 1);
            if (string.IsNullOrEmpty(line)) return true;
            __result = line;
            return false;
        }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetTalkAttackedDialog")]
    public static class Patch_AttackedScript
    {
        private static bool Prefix(CombatStatController __instance, ref string __result)
        {
            if (!ArenaRuntime.KeyActive) return true;
            var nm = TalkNames.Of(__instance);
            if (ZhaoHuo.Is(__instance)) return true;   // 赵活：用原版被嘴攻台词
            if (ArenaData.TalkKeepOriginal(nm)) return true;   // 4.23.5：保持原版
            // 4.23.2：台词覆盖表优先（原游戏现成台词键）
            var ovl = ArenaData.TalkOverrideLine(nm, 2);
            if (!string.IsNullOrEmpty(ovl)) { __result = ovl; return false; }
            var line = ArenaData.ScriptedLine(nm, 2);
            if (!string.IsNullOrEmpty(line)) { __result = line; return false; }
            bool mouth = false;
            try
            {
                var m = CombatManager.Instance;
                if (m?.PlayerAction?.CurrentActionResult != null && m.PlayerAction.CurrentActionResult.Action == CombatActionType.嘴砲) mouth = true;
                if (m?.EnemyAction?.CurrentActionResult != null && m.EnemyAction.CurrentActionResult.Action == CombatActionType.嘴砲) mouth = true;
            }
            catch { }
            if (mouth) { __result = "呜……"; return false; }
            return true;
        }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetAutoAttackDialog")]
    public static class Patch_AutoTalkScript
    {
        private static bool Prefix(CombatStatController __instance, ref string __result)
        {
            if (!ArenaRuntime.KeyActive) return true;
            var autoName = TalkNames.Of(__instance);
            if (ZhaoHuo.Is(__instance)) return true;   // 赵活：用原版自动攻击台词
            var ovAuto = ArenaData.TalkOverrideAuto(autoName);   // 4.23.6：覆盖表优先
            if (!string.IsNullOrEmpty(ovAuto)) { __result = ovAuto; return false; }
            var line = ArenaData.ScriptedAutoLine(autoName);
            if (string.IsNullOrEmpty(line)) return true;
            __result = line;
            return false;
        }
    }

    /// <summary>
    /// 4.23.7：台词简繁跟随语言。
    /// 台词有两个来源：①原游戏本地化键（游戏语言是繁体时拿到的本来就是繁体）；
    /// ②我们写死的简体中文（ScriptedTalk / CommonTalk / 通用兜底）。
    /// 这里的 Postfix 在所有前缀/后缀之后再跑一遍，把最终结果按「MOD 界面语言 or 游戏语言」转换，
    /// 已经繁体的句子转换是幂等的，所以不会二次变形。
    /// </summary>
    /// <summary>
    /// 4.23.10：人物的嘴攻 / 被嘴攻 / 嘴攻被打断 / 自动攻击 / 停手台词，最终都从
    /// CombatStatController.GetCombatTalkDialog(key) 取（内部拼 "CombatTalking/" + key 再问本地化）。
    /// 这里改成按「当前模式对应语言」直接查原游戏官方表：
    ///   繁体模式 → ChineseTraditional（原游戏 zh-tw 表，跟游戏本体用字完全一致）
    ///   简体模式 → ChineseSimplified（zh-cn）
    /// 之前是拿游戏当前语言的文本再用 OpenCC 硬转，会出现用词不一致 / 转出字体没有的字。
    /// </summary>
    [HarmonyPatch(typeof(CombatStatController), "GetCombatTalkDialog")]
    public static class Patch_CombatTalkDialog
    {
        private static FieldInfo _prefixField;
        private static bool _prefixTried;

        private static bool Prefix(CombatStatController __instance, string key, ref string __result)
        {
            if (!ArenaRuntime.KeyActive) return true;
            if (string.IsNullOrEmpty(key)) return true;
            try
            {
                string prefix = "CombatTalking";
                if (__instance != null)
                {
                    if (!_prefixTried)
                    {
                        _prefixTried = true;
                        try { _prefixField = AccessTools.Field(typeof(CombatStatController), "_combatDialogPrefix"); }
                        catch { }
                    }
                    var pv = _prefixField != null ? _prefixField.GetValue(__instance) as string : null;
                    if (!string.IsNullOrEmpty(pv)) prefix = pv;
                }
                string line = Zh.Table(prefix + "/" + key);
                if (!string.IsNullOrEmpty(line))
                {
                    __result = line;
                    return false;
                }
            }
            catch { }
            return true;
        }

        // 4.23.25：Harmony 的 Postfix 在 Prefix 返回 false 时一样会执行。
        // 这里把最终台词按当前简繁模式再归一一次，兜住「原生 zh-cn 表里残留繁体字」这类来源。
        private static void Postfix(ref string __result)
        {
            TalkDialect.Apply(ref __result);
        }
    }

    internal static class TalkDialect
    {
        public static void Apply(ref string result)
        {
            if (!ArenaRuntime.KeyActive) return;
            try { result = Zh.Dlg(result); } catch { }
        }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetTalkingDialog")]
    public static class Patch_DialectTalking
    {
        private static void Postfix(ref string __result) { TalkDialect.Apply(ref __result); }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetStopTalkDialog")]
    public static class Patch_DialectStopTalk
    {
        private static void Postfix(ref string __result) { TalkDialect.Apply(ref __result); }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetTalkAttackedDialog")]
    public static class Patch_DialectAttacked
    {
        private static void Postfix(ref string __result) { TalkDialect.Apply(ref __result); }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetAutoAttackDialog")]
    public static class Patch_DialectAutoAttack
    {
        private static void Postfix(ref string __result) { TalkDialect.Apply(ref __result); }
    }

    [HarmonyPatch(typeof(CombatStatController), "GetStopActionDialog")]
    public static class Patch_DialectStopAction
    {
        private static void Postfix(ref string __result) { TalkDialect.Apply(ref __result); }
    }

    /// <summary>
    /// 4.23.11：战斗里把鼠标移到词条图标上时，原版是用「游戏当前语言」取 <c>CombatSkill/Desc/&lt;key&gt;</c> 的说明，
    /// 所以 MOD 界面切繁体后这里仍是原语言。这里改成先查本地化表的对应语言，查不到再让原逻辑继续。
    /// </summary>
    [HarmonyPatch(typeof(CombatStateEffectUI), "OnPointerEnter")]
    public static class Patch_EffectTipDialect
    {
        private static void Postfix(CombatStateEffectUI __instance)
        {
            if (!ArenaRuntime.KeyActive || __instance == null) return;
            try
            {
                var eff = __instance.Effect;
                if (eff == null) return;
                string key = eff.GetDescKey();
                if (string.IsNullOrEmpty(key)) return;
                string line = Zh.Table(key);
                if (!string.IsNullOrEmpty(line)) __instance.SetTipText(line);
            }
            catch (System.Exception e)
            {
                if (Plugin.DebugMode) Plugin.Log.LogWarning("[lang] 词条提示取文失败：" + e.Message);
            }
        }
    }

    /// <summary>
    /// 4.29.41：原版状态条与悬停提示通过 LocaleResolver.GetString 取 CombatSkill/Name/&lt;key&gt; 等文本，
    /// 给自制词条和自制助战补上对应名字与说明，否则自制状态在人物旁只会显示 key 或空白。
    /// </summary>
    [HarmonyPatch(typeof(LeanLocalizationResolver), "GetString")]
    public static class Patch_CustomEffectText
    {
        // 4.29.45：用 Finalizer 而不是 Postfix。咖啡伴侣同时 Postfix 了这个方法，并在启动 5 秒后
        // 用「双方 Prefix/Postfix 是否都改返回值」判断冲突；Finalizer 在它之后执行，同样能覆盖
        // 返回值，而且不会被它的启发式误报成互斥补丁（它根本不检查 Finalizer）。
        [HarmonyFinalizer]
        private static void Finalizer(string key, ref string __result)
        {
            if (!ArenaRuntime.KeyActive) return;
            try
            {
                string text;
                if (ArenaData.CustomEffectText(key, out text)) __result = text;
            }
            catch (System.Exception e)
            {
                if (Plugin.DebugMode) Plugin.Log.LogWarning("[custom] 状态取文失败：" + e.Message);
            }
        }
    }

    /// <summary>
    /// 4.29.45：原版「状态」页的战斗技能栏只读取原生 TalentItems（Data 必须非空）。
    /// 自制独立技能的 TalentInfo.Data 为空，因此在原版界面完全看不到。
    /// 仅在面板刷新后补充显示，不改原版天赋资产或玩家存档；独立技能用合成显示数据，
    /// 名称/说明由 CustomEffectText 的 PlayerTalent 分支提供。借用原版技能的原生条目已存在，不重复添加。
    /// </summary>
    [HarmonyPatch(typeof(CombatCharacterStatusUI), "UpdateSkill")]
    public static class Patch_CombatStatusCustomSkills
    {
        private static readonly FieldInfo ActionField =
            typeof(CombatCharacterStatusUI).GetField("_actionController", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo PrefabField =
            typeof(CombatCharacterStatusUI).GetField("_skillPrefab", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo GroupField =
            typeof(CombatCharacterStatusUI).GetField("_skillToggleGroup", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo EmptyField =
            typeof(CombatCharacterStatusUI).GetField("_emptySkillText", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly Dictionary<string, PlayerTalentData> Cache = new Dictionary<string, PlayerTalentData>();

        private static void Set(PlayerTalentData data, string name, object value)
        {
            FieldInfo f = typeof(PlayerTalentData).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null) f.SetValue(data, value);
        }

        private static void Postfix(CombatCharacterStatusUI __instance)
        {
            if (!ArenaRuntime.KeyActive || __instance == null) return;
            try
            {
                var manager = CombatManager.Instance;
                var controller = ActionField != null ? ActionField.GetValue(__instance) as CombatActionController : null;
                if (manager == null || controller == null) return;
                bool left = controller == manager.PlayerAction;
                if (!left && controller != manager.EnemyAction) return;
                FighterBuild build = left ? ArenaRuntime.LeftBuild : ArenaRuntime.RightBuild;
                var group = GroupField != null ? GroupField.GetValue(__instance) as ToggleGroup : null;
                var prefab = PrefabField != null ? PrefabField.GetValue(__instance) as GameObject : null;
                if (build == null || group == null || prefab == null) return;
                int appended = 0;
                foreach (var pair in ArenaData.ActiveCustomSkills(build))
                {
                    CustomSkillDef def = pair.Key;
                    int level = pair.Value;
                    if (def == null || level <= 0) continue;
                    string key = ArenaData.CustomSkillKey(def.id);
                    TalentInfo info = ArenaData.GetTalent(key);
                    // 借用的原版技能已经由 UpdateSkill 原生逻辑显示；这里只补 Data==null 的独立技能。
                    if (info == null || info.Data != null) continue;
                    PlayerTalentData shown;
                    if (!Cache.TryGetValue(key, out shown) || shown == null)
                    {
                        shown = ScriptableObject.CreateInstance<PlayerTalentData>();
                        Cache[key] = shown;
                    }
                    Set(shown, "_id", key);
                    Set(shown, "_combatSkill", true);
                    Set(shown, "_combatSkillKey", key);
                    Set(shown, "_battleSkill", false);
                    Set(shown, "_displayLevel", info.DisplayLevel);
                    Set(shown, "_maxLevel", Mathf.Max(1, info.MaxLevel));
                    Set(shown, "_priority", info.Priority);
                    Set(shown, "_lowLevelTalent", new PlayerTalentData[0]);
                    shown.Setup(Mathf.Max(1, level));
                    GameObject item = UnityEngine.Object.Instantiate(prefab, group.transform);
                    item.name = "CustomSkill_" + def.id;
                    Toggle toggle = item.GetComponent<Toggle>();
                    if (toggle != null) toggle.group = group;
                    CombatSkillTextPanel panel = item.GetComponent<CombatSkillTextPanel>();
                    if (panel != null) panel.Setup(shown, shown.Level);
                    appended++;
                }
                if (appended > 0)
                {
                    var empty = EmptyField != null ? EmptyField.GetValue(__instance) as GameObject : null;
                    if (empty != null) empty.SetActive(false);
                }
            }
            catch (Exception e)
            {
                if (Plugin.DebugMode) Plugin.Log.LogWarning("[custom] 原版状态页显示自制技能失败：" + e);
            }
        }
    }

    [HarmonyPatch(typeof(CombatCharacterController), "CreateIndexWeaponVFX")]
    public static class Patch_CustomKnife
    {
        private static Sprite _knife;
        private static Material _trailMat;
        private static bool Prefix(CombatCharacterController __instance, int index)
        {
            if (!ArenaRuntime.KeyActive || __instance == null) return true;
            GameObject go = null;
            // 赵活：暗器动画用原游戏主角自带的，不做自定义飞刀
            if (ArenaRuntime.LeftBuild != null && ArenaRuntime.LeftBuild.CharId == ArenaData.PlayerKey) return true;
            try
            {
                var m = CombatManager.Instance;
                bool left = __instance == ArenaRuntime.LeftCharacter;
                if (!left && m != null && m.PlayerAction != null && m.EnemyAction != null)
                {
                    var pc = m.PlayerAction.Character; var ec = m.EnemyAction.Character;
                    if (pc != null && ec != null)
                        left = __instance.transform.position.x < (pc.transform.position.x + ec.transform.position.x) * 0.5f;
                }
                if (!left || m == null) return true;
                if (_knife == null)
                {
                    string[] prefer = { "dart1_1", "dart1_0", "dart1_2", "dart1_3", "dart2_0", "dart3_0", "dart1", "dart2", "dart3", "combat_weapon_1_0", "combat_knife" };
                    foreach (var want in prefer)
                    {
                        foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>())
                            if (sp != null && sp.name == want) { _knife = sp; break; }
                        if (_knife != null) break;
                    }
                }
                if (_knife == null) { Plugin.Log.LogInfo("[knifefx] dart sprite not loaded"); return true; }
                Plugin.Log.LogInfo("[knifefx] sprite=" + _knife.name);
                Vector3 start = __instance.WeaponPoint != null ? __instance.WeaponPoint.position : __instance.transform.position;
                var target = m.EnemyAction?.Character;
                Vector3 end = target != null && target.HitPoint != null ? target.HitPoint.position : start + new Vector3(8f, 3f, 0f);
                // 4.23.94：对象先建出来、后面任一步抛异常都必须销毁，
                // 否则 catch 里 return true 既留下孤儿对象、又让原版特效也播一遍。
                go = new GameObject("ArenaKnifeFx");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _knife;
                sr.sortingOrder = 500;
                go.transform.position = start;
                float spriteW = _knife.bounds.size.x;
                float fxScale = Mathf.Clamp(8.5f / Mathf.Max(0.001f, spriteW), 0.5f, 18f);
                go.transform.localScale = Vector3.one * fxScale;
                var tr = go.AddComponent<TrailRenderer>();
                tr.time = 0.32f;
                tr.startWidth = 0.5f;
                tr.endWidth = 0f;
                tr.numCapVertices = 4;
                tr.sortingOrder = 499;
                var mat = _trailMat;
                if (mat == null)
                {
                    var sh = Shader.Find("Sprites/Default");
                    if (sh != null)
                    {
                        mat = new Material(sh);
                        mat.color = Color.white;
                        _trailMat = mat;
                    }
                }
                if (mat != null) tr.material = mat;
                var dir = end - start;
                if (dir.sqrMagnitude > 0.001f)
                    go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                m.StartCoroutine(Fly(go, start, end));
                return false;
            }
            catch (Exception e)
            {
                if (go != null) UnityEngine.Object.Destroy(go);
                Plugin.Log.LogWarning("[knifefx] " + e.Message);
            }
            return true;
        }

        private static System.Collections.IEnumerator Fly(GameObject go, Vector3 a, Vector3 b)
        {
            float t = 0f;
            while (t < 0.35f && go != null)
            {
                t += Time.deltaTime;
                go.transform.position = Vector3.Lerp(a, b, Mathf.Clamp01(t / 0.35f));
                yield return null;
            }
            if (go != null) UnityEngine.Object.Destroy(go);
        }
    }

    [HarmonyPatch(typeof(CombatCharacterController), "get_RightPosition")]
    public static class Patch_RightPosition
    {
        private static void Postfix(CombatCharacterController __instance, ref bool __result)
        {
            if (!ArenaRuntime.KeyActive || __instance == null) return;
            if (__instance == ArenaRuntime.LeftCharacter) __result = false;
            else if (ArenaRuntime.LeftCharacter != null)
            {
                var m = CombatManager.Instance;
                if (m?.EnemyAction?.Character == __instance) __result = true;
            }
        }
    }

    [HarmonyPatch]
    public static class Patch_StateVfxLog
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var m in typeof(CombatStateEffectUnitScriptable).GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                if (m.Name == "HandleVfxItem") yield return m;
        }
        private static void Prefix(CombatStateEffectUnitScriptable __instance, CombatActionController source, CombatVFXItem vfxItem)
        {
            if (!ArenaRuntime.KeyActive) return;
            try
            {
                var ch = source?.Character;
                ArenaRuntime.DiagTrace("statevfx unit=" + (__instance != null ? __instance.name : "?") + " " + (ch != null ? ch.name : "?")
                    + " rightPos=" + (ch != null && ch.RightPosition)
                    + " prefab=" + (vfxItem?.Prefab != null ? vfxItem.Prefab.name : "null")
                    + " enemy=" + (vfxItem?.EnemyPrefab != null ? vfxItem.EnemyPrefab.name : "null")
                    + " rel=" + (vfxItem != null && vfxItem.Relative)
                    + " pos=" + (vfxItem != null ? vfxItem.Position.ToString() : "?"));
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(CombatManager), "CreateVFX")]
    public static class Patch_CreateVfxLog
    {
        private static float _next;
        private static void Prefix(GameObject prefab, bool right)
        {
            if (!ArenaRuntime.KeyActive || prefab == null) return;
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 0.15f;
            string keys = "";
            try
            {
                var m = CombatManager.Instance;
                if (m?.PlayerAction != null) keys += "L=" + string.Join(",", m.PlayerAction.GetEffectKeyList()) + " ";
                if (m?.EnemyAction != null) keys += "R=" + string.Join(",", m.EnemyAction.GetEffectKeyList());
            }
            catch { }
            ArenaRuntime.DiagTrace("createvfx " + prefab.name + " right=" + right + " keys " + keys);
        }
    }

    /// 左侧毒烟（机关箧笥 S117 屠杀型态 / 铁布衫 S906 / 迷雾 S116）：
    /// 1. 原版素材是按「右侧角色」做的，左侧角色播出来朝向/漂移方向是反的；
    /// 2. 有些状态只配了右侧 EnemyPrefab，左侧 Prefab 为空，原版直接不播。
    /// 这里统一准备一份「左侧版」：克隆右侧素材并缓存，播放时用 right=true 让引擎做横向镜像。
    /// </summary>
    [HarmonyPatch(typeof(CombatManager), "CreateVFX")]
    public static class Patch_SmokeAlign
    {
        private static readonly Dictionary<int, GameObject> _leftSmoke = new Dictionary<int, GameObject>();
        private static readonly HashSet<string> _logged = new HashSet<string>();
        private static GameObject _powder;

        public static void ResetCache()
        {
            try
            {
                foreach (var go in _leftSmoke.Values)
                    if (go != null) UnityEngine.Object.Destroy(go);
                _leftSmoke.Clear();
                _logged.Clear();
                _powder = null;
            }
            catch { }
        }

        /// <summary>取（或自建）某个素材的左侧版本；同一素材只克隆一次。</summary>
        public static GameObject LeftSmoke(GameObject src)
        {
            if (src == null) return null;
            try
            {
                int id = src.GetInstanceID();
                GameObject clone;
                if (_leftSmoke.TryGetValue(id, out clone) && clone != null) return clone;
                clone = UnityEngine.Object.Instantiate(src);
                clone.name = src.name + "_Left";
                clone.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(clone);
                ConfigureLeftSmoke(clone);
                _leftSmoke[id] = clone;
                return clone;
            }
            catch { return src; }
        }
        /// <summary>
        /// 左侧毒烟克隆：不再改任何粒子参数。
        /// 之前为了改方向覆盖了粒子速度（x 5~7 / y 4~6）并关掉了限速/力场，
        /// 结果粒子被吹散、密度变低，看起来就比右侧「弱」。
        /// 方向已经由 PlayParticle 里的 Y 轴 180° 旋转解决，这里保持原素材的浓度与尺寸。
        /// </summary>
        private static void ConfigureLeftSmoke(GameObject clone)
        {
            if (clone == null) return;
            Plugin.Log.LogInfo("[vfx] 左侧毒烟克隆（保持原素材浓度）：" + clone.name);
        }


        private static void ScanKeys(CombatActionController ctl, ref bool massacre, ref bool iron, ref bool mist)
        {
            if (ctl == null) return;
            try
            {
                foreach (var k in ctl.GetEffectKeyList())
                {
                    if (k == null) continue;
                    if (k.StartsWith("S117_3")) massacre = true;
                    else if (k.StartsWith("S906")) iron = true;
                    else if (k.StartsWith("S116_3")) mist = true;
                }
            }
            catch { }
        }

        /// 左侧毒烟的位置修正：原素材锚点在角色右下方，左侧播放看起来贴在脚下，
        /// 这里按角色身高把生成点抬到头部高度再稍微往右挪，变成「右上」。



        private static void AdjustLeftSmokePosition(ref Vector3 position, CombatManager m, float mid)
        {
            try
            {
                var ctl = position.x < mid ? m.PlayerAction : m.EnemyAction;
                var ch = ctl != null ? ctl.Character : null;
                if (ch == null) return;
                var head = ch.HeadPoint;
                var def = ch.DefensePoint;
                if (head == null) return;
                float bodyH = def != null ? Mathf.Abs(head.position.y - def.position.y) : 0f;
                if (bodyH < 0.3f) bodyH = 1.6f;
                position.y += bodyH * 0.85f;   // 抬高到头部附近
                position.x += bodyH * 0.12f;   // 稍微往角色朝向（右）挪
            }
            catch { }
        }
        /// <summary>
        /// 专为左侧制作的毒烟：以原版烟雾素材为模板克隆（保留 CallbackParticleSystem），
        /// 重写成「朝右上（角色 → 敌人）喷射」的锥形绿色烟团。
        /// 关键：把根节点/粒子节点的缩放归一化，避免模板自带的小缩放把粒子压成一个小点。
        /// </summary>
        /// <summary>
        /// 完全自制的左侧毒烟粒子：不再克隆原版粒子系统（它的限速/缩放/子节点会把效果压成一团），
        /// 只借用原版烟雾的材质，自己搭一个朝右上喷射的烟柱。
        /// 根节点带 CallbackParticleSystem，兼容游戏的粒子对象池。
        /// </summary>
        private static GameObject FindPowder()
        {
            if (_powder != null) return _powder;
            try
            {
                foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                    if (go != null && go.name == "Combat_VFX_SmokeAttack_001") { _powder = go; break; }
            }
            catch { }
            return _powder;
        }

        private static bool IsSmoke(GameObject go)
        {
            return go != null && !string.IsNullOrEmpty(go.name)
                && go.name.IndexOf("Smoke", StringComparison.Ordinal) >= 0;
        }


        private static void Prefix(ref Vector3 position, ref GameObject prefab, ref bool right)
        {
            if (!ArenaRuntime.KeyActive) return;
            try
            {
                if (!IsSmoke(prefab)) return;      // 只处理烟雾素材，绝不替换其它特效
                var m = CombatManager.Instance;
                if (m?.PlayerAction?.Character == null || m.EnemyAction?.Character == null) return;
                float mid = (m.PlayerAction.Character.transform.position.x + m.EnemyAction.Character.transform.position.x) * 0.5f;
                if (position.x >= mid) return;      // 只处理左侧

                if (prefab.name.IndexOf("_Left", StringComparison.Ordinal) >= 0)
                {
                    // 已经是左侧克隆：只做横向镜像，并稍微抬高一点让烟团对准身体中部
                    right = false;   // 水平翻转：不做横向镜像
                    var ch = position.x < mid ? m.PlayerAction.Character : m.EnemyAction.Character;
                    if (ch != null && ch.HeadPoint != null && ch.DefensePoint != null)
                    {
                        float bodyH = Mathf.Abs(ch.HeadPoint.position.y - ch.DefensePoint.position.y);
                        if (bodyH < 0.3f) bodyH = 1.6f;
                        position.y += bodyH * 0.45f;   // 抬到身体中部
                        position.x += bodyH * 0.8f;    // 往前挪到角色身前，避免从背后冒烟
                    }
                    return;
                }

                bool massacre = false, iron = false, mist = false;
                ScanKeys(position.x < mid ? m.PlayerAction : m.EnemyAction, ref massacre, ref iron, ref mist);
                if (!massacre && !iron && !mist) return;

                if (!massacre)
                {
                    // 铁拂尘(S906) / 机关箧笥·迷烟型态(S116_3)：沿用本 MOD 之前的做法——
                    // 左侧换成粉末烟雾素材、不做横向镜像。
                    var powder = FindPowder();
                    if (powder == null) return;
                    prefab = powder;
                    right = false;
                    if (_logged.Add(powder.name) || Plugin.DebugMode)
                        ArenaRuntime.DiagTrace("smoke align powder S906=" + iron + " S116=" + mist);
                    return;
                }

                // 机关箧笥·屠杀型态(S117_3)：换成原版烟团的左侧克隆，交给引擎横向镜像
                var mirrored = LeftSmoke(prefab);
                if (mirrored == null) return;
                prefab = mirrored;
                right = false;   // 水平翻转：不做横向镜像
                    ArenaRuntime.DiagTrace("smoke left mirror S117_3");
            }
            catch { }
        }
    }

    /// <summary>

    /// 左侧毒烟克隆：绕 X 轴旋转 180°（上下/朝向翻转）。名称带 _Left 的克隆才处理。
    /// 注意：烟雾是 billboard 粒子，旋转主要影响云团的上下朝向，不改变粒子飞行方向。
    /// </summary>
    [HarmonyPatch(typeof(Mortal.Core.CallbackParticleSystem), "PlayParticle")]
    public static class Patch_LeftSmokeTilt
    {
        // ── 左侧毒烟朝向 ──
        // 屏幕坐标：+X 向右（敌人）、+Y 向上、+Z 朝向镜头。
        //   RotX：把「上」倒向「里/外」，屏幕上只会被压缩，不能变左右；
        //   RotY：把「右」倒向「里/外」，同样不能变左右；
        //   RotZ：在屏幕平面内旋转 —— 要让「朝上」变成「朝右」，改这个（-90 或 270）。
        // 当前 4.14.3 的设置：X=180、Y=0、Z=0。
        private const float RotX = 0f;
        private const float RotY = 180f;
        private const float RotZ = 0f;
        private const float LeftScale = 1.15f;   // 左侧整体缩放（右侧=1.0）

        private static void Postfix(Mortal.Core.CallbackParticleSystem __instance)
        {
            if (!ArenaRuntime.KeyActive || __instance == null) return;
            try
            {
                if (__instance.name.IndexOf("_Left", StringComparison.Ordinal) < 0) return;
                var t = __instance.transform;
                t.rotation = Quaternion.Euler(RotX, RotY, RotZ);
                t.localScale = new Vector3(LeftScale, LeftScale, 1f);   // 左侧体积对齐右侧
            }
            catch { }
        }
    }



    [HarmonyPatch]
    public static class Patch_SmokeLeftPrefab
    {
        private static readonly Dictionary<CombatVFXItem, GameObject> _originalPrefab = new Dictionary<CombatVFXItem, GameObject>();
        private static readonly Dictionary<CombatVFXItem, CombatVFXPosition> _originalPos = new Dictionary<CombatVFXItem, CombatVFXPosition>();

        private static IEnumerable<MethodBase> TargetMethods()
        {
            var t = typeof(CombatStateEffectUnitScriptable);
            foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (m.Name == "HandleVfxItem") yield return m;
        }

        private static bool HasEffect(CombatActionController ctl, string baseKey)
        {
            if (ctl == null) return false;
            try
            {
                foreach (var k in ctl.GetEffectKeyList())
                    if (k != null && k.StartsWith(baseKey, StringComparison.Ordinal)) return true;
            }
            catch { }
            return false;
        }

        /// <summary>4.23.94：离场时把被临时改过的共享 CombatVFXItem 还原。
        /// 以前只有「下一次同一条不再带 S117_3」才会走还原分支，而整个 Prefix 首行就判 KeyActive，
        /// 离开竞技场后永远进不来 —— 共享资产的 Prefab/Position 就永久留在镜像版本上。</summary>
        public static void RestoreAll()
        {
            try
            {
                foreach (var kv in _originalPrefab)
                    if (kv.Key != null) kv.Key.Prefab = kv.Value;
                foreach (var kv in _originalPos)
                    if (kv.Key != null) kv.Key.Position = kv.Value;
            }
            catch { }
            _originalPrefab.Clear();
            _originalPos.Clear();
        }

        private static void Prefix(CombatActionController source, CombatVFXItem vfxItem)
        {
            if (!ArenaRuntime.KeyActive || source?.Character == null || vfxItem == null) return;
            try
            {
                if (source.Character.RightPosition) return;      // 只处理左侧

                if (HasEffect(source, "S117_3"))
                {
                    // 机关箧笥·屠杀型态：只对「烟雾素材」做左侧克隆，其它特效保持原样
                    // 按建议：优先用「右侧素材」(EnemyPrefab)，旋转 180° 后放到左侧
                    var cur = vfxItem.EnemyPrefab != null ? vfxItem.EnemyPrefab : vfxItem.Prefab;
                    if (cur == null || cur.name == null || cur.name.IndexOf("Smoke", StringComparison.Ordinal) < 0) return;
                    var mirrored = Patch_SmokeAlign.LeftSmoke(cur);
                    if (mirrored != null)
                    {
                        if (vfxItem.Prefab != mirrored)
                        {
                            if (!_originalPrefab.ContainsKey(vfxItem)) _originalPrefab[vfxItem] = vfxItem.Prefab;
                            if (!_originalPos.ContainsKey(vfxItem)) _originalPos[vfxItem] = vfxItem.Position;
                            vfxItem.Position = CombatVFXPosition.自身頭部;

                            vfxItem.Prefab = mirrored;
                        }
                        return;
                    }
                }
                else
                {
                    GameObject orig;
                    CombatVFXPosition opos;
                    if (_originalPos.TryGetValue(vfxItem, out opos)) { vfxItem.Position = opos; _originalPos.Remove(vfxItem); }
                    if (_originalPrefab.TryGetValue(vfxItem, out orig))
                    {
                        vfxItem.Prefab = orig;
                        _originalPrefab.Remove(vfxItem);
                    }
                }

                if (vfxItem.Prefab != null) return;
                var ep = vfxItem.EnemyPrefab;
                if (ep == null || string.IsNullOrEmpty(ep.name)) return;
                if (ep.name.IndexOf("Smoke", StringComparison.Ordinal) < 0) return;
                vfxItem.Prefab = Patch_SmokeAlign.LeftSmoke(ep);
                Plugin.Log.LogInfo("[vfx] 左侧毒烟已准备：" + ep.name);
            }
            catch { }
        }
    }
    [HarmonyPatch(typeof(CombatManager), "GetEnemyAction")]
    public static class Patch_EnemyBlockDiversify
    {
        private static int _streak;
        private static void Postfix(CombatManager __instance, ref CombatActionResult __result)
        {
            if (!ArenaRuntime.KeyActive || __instance?.EnemyAction == null || __result == null) return;
            if (NetSession.InBattle && NetBattle.Active && NetBattle.HasForcedEnemy
                && NetBattle.ForcedRound == __instance.CurrentRounds)
            {
                _streak = 0;
                return; // 同步来的手操选择不能再被本机 AI 改写
            }
            // 4.29.2：敌方这一回合被游戏限定了出招（愤怒只准某一招 / 整回合不能动）时，
            // 原版 GetEnemyAction 给的就是唯一正确结果，再按 MOD 权重改写会把「揍狗拳」换掉，
            // 看起来就是轮到他不进攻。
            try { if (__instance.EnemyAction.IsAutoAction()) return; } catch { }
            // 出招概率还是原版默认值（没被单独调过）的角色，改用 MOD 的均衡权重，避免一直嘴攻
            // 赵活（且只有赵活）在竞技场里改用均衡权重；其它角色保持原版
            {
                var ruled = ArenaRuntime.ApplyRules(__result, __instance.EnemyAction, "R");
                if (ruled != null) __result = ruled;
            }
            if (ArenaRuntime.RebalanceStockAction(ref __result, __instance.EnemyAction, ArenaRuntime.RightBuild, "R")) { _streak = 0; return; }
            bool isRui = false;
            try
            {
                var rc = ArenaData.GetCharacter(ArenaRuntime.RightBuild?.CharId);
                isRui = rc != null && !string.IsNullOrEmpty(rc.Name) && rc.Name.Contains("瑞笙");
            }
            catch { }
            if (!isRui) { _streak = 0; return; }
            if (__result.Action != CombatActionType.備揍) { _streak = 0; return; }
            _streak++;
            if (_streak < 2) return;
            try
            {
                var e = __instance.EnemyAction;
                var pick = ArenaRuntime.AlternativeToBlock(e);
                if (pick != CombatActionType.備揍)
                {
                    __result = new CombatActionResult { Action = pick };
                    _streak = 0;
                    Plugin.Log.LogInfo("[arena] enemy break block -> " + pick);
                }
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(CombatDialogItem), "Action")]
    public static class Patch_DialogSideByEffect
    {
        private static void Prefix(CombatDialogItem __instance, CombatManager combatManager)
        {
            if (!ArenaRuntime.KeyActive || __instance == null || combatManager == null) return;
            try
            {
                var kf = ArenaData.AccessTools_Field(typeof(CombatDialogItem), "_key");
                var cf = ArenaData.AccessTools_Field(typeof(CombatDialogItem), "_character");
                if (kf == null || cf == null) return;
                string key = kf.GetValue(__instance) as string;
                if (string.IsNullOrEmpty(key) || key.Length < 2 || key[0] != 'S') return;
                int us = key.IndexOf('_');
                string effectKey = us > 0 ? key.Substring(0, us) : key;
                bool left = combatManager.PlayerAction != null && combatManager.PlayerAction.ExistEffect(effectKey);
                bool right = combatManager.EnemyAction != null && combatManager.EnemyAction.ExistEffect(effectKey);
                var cur = (CombatDialogCharacterType)cf.GetValue(__instance);
                if (effectKey == "S161" && left)
                {
                    if (cur != CombatDialogCharacterType.旁白)
                        cf.SetValue(__instance, CombatDialogCharacterType.我方);
                    return;
                }
                if (left == right) return;
                if (cur == CombatDialogCharacterType.我方第三者 || cur == CombatDialogCharacterType.我方第三者心想
                    || cur == CombatDialogCharacterType.敵方第三者 || cur == CombatDialogCharacterType.敵方第三者心想
                    || cur == CombatDialogCharacterType.旁白) return;
                cf.SetValue(__instance, left ? CombatDialogCharacterType.我方 : CombatDialogCharacterType.敵方);
            }
            catch { }
        }
    }

    // 注意：GameOver 不能在启动时全局打补丁。咖啡伴侣的冲突检测会把「同一方法被两个插件改过」
    // 判为冲突并弹出红字警告。竞技场只在进入时挂上这个前缀、离开时摘掉（见 Plugin.SetGameOverHook），
    // 普通战斗完全回到原版流程，咖啡伴侣的 AI 陪伴等功能不受影响。
    public static class Patch_GameOver
    {
        public static bool Prefix(CombatManager __instance, bool win, ref IEnumerator __result)
        {
            if (!ArenaRuntime.KeyActive) return true;
            __result = ArenaRuntime.OnGameOver(win);
            return false;
        }
    }

    /// <summary>
    /// 竞技场里场景键是 CricketArena，此时任何存档都会把这个键写进存档文件，读档后原版剧情会落到不存在的场景上。
    /// 更关键的是：从标题直接进竞技场时游戏还没读档（PlayerStatManagerData 里的时间/剧情数据为空），
    /// 原版 CombatManager.Start 里的 AutoSaveBattleData 会在 PlayerStatManagerData.Save 里空引用，
    /// 异常从协程抛出后 Start 中断 → 战斗场景初始化没跑完（4.17.0 就踩过这个坑）。
    ///
    /// 所以这个守卫必须在 CreateSaveData **之前**拦下来，只挂 AutoSave* / SaveGameData 这些入口。
    /// 4.17.1 起它不再用 [HarmonyPatch] 静态挂载，而是只在竞技场会话期间动态挂/摘
    /// （Plugin.SetSaveGuard），这样咖啡伴侣启动后 5 秒的冲突检测看不到它，两个 MOD 互不点名。
    /// </summary>
    public static class Patch_SaveGuard
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            var list = new List<MethodBase>();
            Add(list, "AutoSaveBattleData");   // 战斗开始自动存档（原 Patch_AutoSave，合并到这里一处维护）
            Add(list, "AutoSaveStoryData");
            Add(list, "AutoSaveFreeData");
            Add(list, "SaveGameData");
            Add(list, "SaveGameData", typeof(string));
            Add(list, "SaveCurrentSlotData", typeof(string));
            return list;
        }

        private static void Add(List<MethodBase> list, string name, params Type[] args)
        {
            var mi = AccessTools.Method(typeof(SaveSystem), name, args);
            if (mi != null && !list.Contains(mi)) list.Add(mi);
        }

        private static float _lastGuardLog;

        private static bool Prefix(MethodBase __originalMethod)
        {
            if (!ArenaRuntime.KeyActive) return true;
            // 4.23.64：原来只在日志里说，玩家点了存档毫无反馈，会以为存上了。
            ArenaRuntime.ConfigStatus = "竞技场内不能存档：先退出竞技场再存";
            float now = Time.realtimeSinceStartup;
            if (now - _lastGuardLog > 10f) { _lastGuardLog = now; Plugin.Log.LogWarning("[arena] 竞技场中禁止写档（会把 CricketArena 场景键写进存档）：" + __originalMethod.Name); }
            return false;
        }
    }

    /// <summary>
    /// 竞技场内不再把「玩家数值」写进存档对象。
    /// 从标题直接进竞技场时 <c>PlayerStatManagerData._gameTimeData.GameTime</c> 还是空的，
    /// 原版战斗开始自动存档会在 <c>PlayerStatManagerData.Save</c> 里空引用，
    /// 把 <c>CombatManager.Start</c> 协程直接打断（表现为战斗准备不完整、离开竞技场后标题画面卡住）。
    /// 这个方法咖啡伴侣没有补丁，所以静态挂着不会引起它的冲突告警。
    /// </summary>
    [HarmonyPatch(typeof(PlayerStatManagerData), "Save")]
    public static class Patch_PlayerStatSave
    {
        private static bool Prefix() => !ArenaRuntime.KeyActive;
    }

    [HarmonyPatch(typeof(CombatCharacterController), "get_RightDirection")]
    public static class Patch_RightDirection
    {
        private static void Postfix(CombatCharacterController __instance, ref bool __result)
        {
            // 只影响竞技场左侧人物，普通战斗完全不碰
            if (!ArenaRuntime.KeyActive || __instance == null) return;
            if (__instance == ArenaRuntime.LeftCharacter) __result = true;
        }
    }

    [HarmonyPatch(typeof(SoundManager), "PlayMusic")]
    public static class Patch_MusicLock
    {
        private static bool Prefix()
        {
            // 4.23.58：静音开着时，竞技场里任何来源（本 MOD / 原版 / 其它 MOD）都不许把音乐拉起来
            if (ArenaRuntime.KeyActive && ArenaRuntime.MusicMuted) return false;
            // 用场景键判断竞技场：离开竞技场后键会还原，避免 Enabled 异常残留导致整局游戏没音乐
            return !ArenaRuntime.KeyActive || ArenaRuntime.AllowMusicChange;
        }
    }


}
