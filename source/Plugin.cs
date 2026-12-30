using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.Mono;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CricketArena
{
    [BepInPlugin(Guid, "电子斗蛐蛐", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "lom.cricketarena";
        public const string Version = "4.29.67";

        public static Plugin Instance { get; private set; }
        public static ManualLogSource Log { get; private set; }
        public static string DataDir { get; private set; }
        public static string CustomBuildsPath { get; private set; }
        public static string MatchupsPath { get; private set; }
        public static string CustomContentPath { get; private set; }
        public static ConfigEntry<string> DefaultBackground;
        public static ConfigEntry<string> DefaultMusic;

        public static bool DebugMode => DataDir != null
            && File.Exists(Path.Combine(DataDir, "debug.flag"));

        private static Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            _lomStartupAt = Time.realtimeSinceStartup;
            DataDir = Path.Combine(Paths.PluginPath, "CricketArena");
            Directory.CreateDirectory(DataDir);
            System.IO.Directory.CreateDirectory(Paths.ConfigPath);
            CustomBuildsPath = Path.Combine(Paths.ConfigPath, "lom.cricketarena_custom_builds.json");
            MatchupsPath = Path.Combine(Paths.ConfigPath, "lom.cricketarena_matchups.json");
            CustomContentPath = Path.Combine(Paths.ConfigPath, "lom.cricketarena_custom_content.json");
            DefaultBackground = Config.Bind("Arena", "DefaultBackground", "",
                "默认对战背景的 Name（留空表示游戏默认背景）");
            DefaultMusic = Config.Bind("Arena", "DefaultMusic", "",
                "默认战斗音乐的 Key（留空表示关卡默认音乐）");

            _harmony = new Harmony(Guid);
            try
            {
                string missing = SelfCheck();
                if (!string.IsNullOrEmpty(missing))
                {
                    Log.LogError("[compat] 关键方法缺失（游戏版本可能已更新），已停用本 MOD： " + missing);
                    return;
                }
                _harmony.PatchAll(Assembly.GetExecutingAssembly());
                try { NetPatches.InstallSharedRandom(); }
                catch (Exception e) { Log.LogWarning("[net] shared battle rng install failed: " + e); }
                GameCompat.Run();   // 4.29.0：游戏更新后把 MOD 依赖的字段/方法点一遍，缺的只报警告
                // 竞技场的写档拦截**不再**静态挂载（Patch_SaveGuard 已去掉 [HarmonyPatch]）：
                // 咖啡伴侣启动后 5 秒会做一次冲突检测，静态补丁会被它点名；改成进/出竞技场时动态挂/摘
                // （Plugin.SetSaveGuard），语义和 GameOver 钩子一致，也更安全——不在竞技场就不碰 SaveSystem。
                LomInstalled = DetectLomInstalled();
                if (LomInstalled)
                {
                    TryHookLomSaveGate();   // 第二层：它的写盘闸门（覆盖 Legend/Universe 等我们没逐个拦的写档）
                    Log.LogInfo("[compat] 检测到咖啡伴侣：SaveSystem 写档拦截改为进竞技场时动态挂载（避免它的冲突检测误报）");
                }
                HaRyeongSeoInstalled = DetectHaRyeongSeoEnhanced();
                if (HaRyeongSeoInstalled)
                    Log.LogInfo("[compat] 检测到 HaRyeongSeoEnhancedMOD：竞技场会在进入配置页后增量补齐其它 MOD 目录，外部内容会标为「其它 MOD」");
                // 计算期静默：临时改写全局数值时不触发游戏的数值/武学事件（避免误触发 UI/存档逻辑）
                TrySilenceEvent("Mortal.Core.GameStat", "RaiseValueChangedEvent");
                TrySilenceEvent("Mortal.Core.MartialModifyStatEvent", "Raise");
                ArenaData.LoadSavedBuilds();
                ArenaData.LoadMatchups();
                ArenaData.LoadCustomContent();
                ArenaRuntime.Init();
                ArenaProbe.Run();
                gameObject.AddComponent<ArenaOverlay>();
                SceneManager.sceneLoaded -= Patch_TitleEntry.OnSceneLoaded;
                SceneManager.sceneLoaded += Patch_TitleEntry.OnSceneLoaded;
                Log.LogInfo("电子斗蛐蛐 loaded (v" + Version + ") dir=" + DataDir + " debug=" + DebugMode);
            }
            catch (Exception e)
            {
                Log.LogError("初始化失败: " + e);
            }
        }

        /// <summary>
        /// 启动自检：游戏更新后若关键方法被改名/移除，直接停用本 MOD，
        /// 而不是等进了竞技场才崩。
        /// </summary>
        private static string SelfCheck()
        {
            var missing = new System.Text.StringBuilder();
            void Need(string typeName, string method)
            {
                var t = AccessTools.TypeByName(typeName);
                if (t == null) { missing.Append(typeName).Append("; "); return; }
                MethodInfo mi = null;
                foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (m.Name == method) { mi = m; break; }
                }
                if (mi == null) missing.Append(typeName).Append('.').Append(method).Append("; ");
            }
            Need("Mortal.Combat.CombatManager", "StartRound");
            Need("Mortal.Combat.CombatManager", "GameOver");
            Need("Mortal.Combat.CombatManager", "Action");
            Need("Mortal.Combat.CombatManager", "CreateVFX");
            Need("Mortal.Combat.CombatManager", "GetEnemyAction");
            Need("Mortal.Combat.CombatLevelConfig", "Get");
            Need("Mortal.Combat.CombatStatController", "GetTalkingDialog");
            Need("Mortal.Core.SaveSystem", "AutoSaveBattleData");
            Need("Mortal.Core.SoundManager", "PlayMusic");
            return missing.ToString();
        }

        private static bool _lomDone;
        private static int _lomTries;

        /// <summary>是否装了咖啡伴侣（LOMAssistant）。</summary>
        public static bool LomInstalled { get; private set; }

        /// <summary>是否检测到 HaRyeongSeoEnhancedMOD。它的资源可能晚于游戏首帧登记。</summary>
        public static bool HaRyeongSeoInstalled { get; private set; }

        private static bool DetectHaRyeongSeoEnhanced()
        {
            try
            {
                if (AccessTools.TypeByName("HaRyeongSeoEnhanced.HRS.DefinitionSkill") != null) return true;
                string dir = Path.Combine(Paths.PluginPath, "HaRyeongSeoEnhanced");
                if (Directory.Exists(dir))
                    foreach (var f in Directory.GetFiles(dir, "*.dll"))
                        if (Path.GetFileName(f).StartsWith("HRS.", StringComparison.OrdinalIgnoreCase)) return true;
                string alt = Path.Combine(Paths.PluginPath, "HaRyeongSeoEnhancedMOD");
                return Directory.Exists(alt) && Directory.GetFiles(alt, "*.dll").Length > 0;
            }
            catch { return false; }
        }

        private static Harmony _lomGateHarmony;
        private static bool _lomGateHooked;
        private static bool _lomGateRegistered;
        private static float _lomStartupAt;

        /// <summary>
        /// 4.29.45：咖啡伴侣在自身 Awake 后 5 秒做一次冲突检测。竞技场的 GameOver / 写档守卫
        /// 若在这之前挂上，会被它当成「两个 MOD 改了同一处游戏代码」并弹出红字（即使运行时靠优先级
        /// 可以共存）。等它检查结束再挂我们的会话钩子。若用户已装咖啡伴侣但禁用了它，最多等 12 秒。
        /// </summary>
        public static bool LomEntryReady()
        {
            if (!LomInstalled) return true;
            try
            {
                var detector = AccessTools.TypeByName("LOMAssistant.ConflictDetector");
                if (detector != null)
                {
                    var checkedProp = detector.GetProperty("Checked", BindingFlags.Public | BindingFlags.Static);
                    if (checkedProp != null && checkedProp.CanRead)
                    {
                        if ((bool)checkedProp.GetValue(null, null)) return true;
                        // 检测协程可能因别的 MOD 在 Apply 阶段抛错而没有走到 Checked=true。
                        // 5 秒检测 + 宽裕余量后仍放行；否则装上咖啡伴侣却永远进不了竞技场。
                        return Time.realtimeSinceStartup - _lomStartupAt > 12f;
                    }
                    return true; // 新版改了检测实现：不要永远卡住入口
                }
                // 已经看到了 InputGuard 却还没有 ConflictDetector（异常版本）、或文件存在但插件被禁用。
                return Time.realtimeSinceStartup - _lomStartupAt > 12f;
            }
            catch { return true; }
        }

        public static void TryLomCompat()
        {
            if (_lomDone) return;
            // 没装 / 还没加载到它的程序集时不要每帧做类型查找（约 4 秒重试一次即可）
            if ((_lomTries++ % 240) != 0) return;
            try
            {
                var lom = AccessTools.TypeByName("LOMAssistant.InputGuard");
                if (lom == null) return;
                LomInstalled = true;
                var hm = new Harmony("cricketarena.lomcompat");
                var post = new HarmonyMethod(typeof(Plugin).GetMethod("LomForceFalse",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
                foreach (var nm in new[] { "Suppress", "get_BlockPointer", "get_BlockKeyboard" })
                {
                    var mi = AccessTools.Method(lom, nm);
                    if (mi != null) hm.Patch(mi, postfix: post);
                }
                _lomDone = true;
                Log.LogInfo("[compat] LOMAssistant input guard bypass enabled");
                TryLomCombatCompat(hm);
                TryLomSlotCompat(hm, lom.Assembly);
                TryHookLomSaveGate();
            }
            catch (Exception e) { Log.LogWarning("[compat] LOM hook failed " + e.Message); }
        }

        // 咖啡伴侣 3.9.1 的剧情回顾标签仍把新版存档摘要转成 AutoGameSave。
        // 只替换该标签读取，仍调用它自己的本地化逻辑，不接管游戏的读写档。
        private static FieldInfo _lomSummary, _lomSlot, _lomText;
        private static MethodInfo _lomNameReplay;
        private static void TryLomSlotCompat(Harmony hm, Assembly assembly)
        {
            try
            {
                const string ns = "LOMAssistant.Features.Story.";
                const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var callback = assembly.GetType(ns + "StoryNodePatches")?.GetMethod("AutoSlot_Postfix", stat);
                var parameters = callback?.GetParameters();
                if (parameters == null || parameters.Length != 1 || callback.ReturnType != typeof(void)) return;
                var panel = parameters[0].ParameterType;
                if (panel.FullName != "Mortal.Core.AutoSaveSlotPanel") return;
                _lomSummary = AccessTools.Field(panel, "_currentData");
                if (_lomSummary?.FieldType.FullName != "Mortal.Core.AutoSaveSlotSummary") return;
                _lomSlot = AccessTools.Field(_lomSummary.FieldType, "Slot");
                _lomText = AccessTools.Field(panel, "_slotText");
                if (_lomSlot?.FieldType != typeof(string) || _lomText == null) return;
                _lomNameReplay = assembly.GetType(ns + "StoryNodes")?.GetMethod("NameReplaySlot", stat, null,
                    new[] { typeof(string), _lomText.FieldType }, null);
                if (_lomNameReplay == null) return;
                // 新版伴侣不再引用旧存档类型时，保留它自己的回调。
                bool oldRead = false;
                foreach (var ins in PatchProcessor.GetOriginalInstructions(callback))
                    if (ins.operand is MethodInfo call && call.Name == "GetFieldValue"
                        && call.ReturnType.FullName == "Mortal.Core.AutoGameSave") oldRead = true;
                if (!oldRead) return;
                hm.Patch(callback, prefix: new HarmonyMethod(typeof(Plugin).GetMethod(nameof(LomSlotLabel), stat)));
                Log.LogInfo("[compat] 已适配咖啡伴侣剧情回顾标签 AutoSaveSlotSummary");
            }
            catch (Exception e) { Log.LogWarning("[compat] 咖啡伴侣标签适配失败 " + e.Message); }
        }

        private static bool LomSlotLabel(object __0)
        {
            try
            {
                var data = _lomSummary.GetValue(__0);
                if (data != null)
                    _lomNameReplay.Invoke(null, new[] { _lomSlot.GetValue(data), _lomText.GetValue(__0) });
                return false;
            }
            catch (Exception e)
            {
                Log.LogWarning("[compat] 使用原始剧情回顾标签 " + e.Message);
                return true;
            }
        }

        private static void TryLomCombatCompat(Harmony hm)
        {
            try
            {
                var assist = AccessTools.TypeByName("LOMAssistant.Features.Combat.CombatAssistPatch");
                if (assist != null)
                {
                    var mi = AccessTools.Method(assist, "InitCombatRound_Postfix");
                    if (mi != null)
                        hm.Patch(mi, prefix: new HarmonyMethod(typeof(Plugin).GetMethod(
                            "LomSkipInArena", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
                }
                Log.LogInfo("[compat] LOMAssistant combat assist/pace guarded in arena");
            }
            catch (Exception e) { Log.LogWarning("[compat] LOM combat hook failed " + e.Message); }
        }

        private static bool LomSkipInArena() => !ArenaRuntime.KeyActive;

        // ------------------------------------------------------------------
        //  与咖啡伴侣（LOMAssistant 3.7.x）共存的存档拦截
        //
        //  背景：竞技场里场景键是 CricketArena，任何一次写档都会把这个键写进存档，
        //  读档后原版剧情会落到不存在的场景上，所以竞技场期间必须禁止写档。
        //  LOM 3.7.x 自己也补丁了 SaveSystem.AutoSave*/SaveGameData/SaveCurrentSlotData（为了存档历史/备注），
        //  它的 ConflictDetector 会把「两边都改了同一批方法」当作冲突报给玩家。
        //
        //  做法：
        //   1) 检测到 LOM → 启动后摘掉我们自己的 SaveSystem 补丁（冲突检测就看不到了）；
        //   2) 改为在 LOM 自己的写盘闸门（AnytimeSavePatches.ExecuteSaveData_Prefix /
        //      ExecuteSaveJsonData_Prefix 的 AllowWrite 结果）上加后缀，竞技场内强制返回 false；
        //      所有存档路径最终都会走 ExecuteSaveData / ExecuteSaveJsonData，一处就够；
        //   3) 进竞技场时再确认一次「LOM 的闸门真的挂在 ExecuteSaveData 上」，
        //      没挂上（它的功能被关掉 / 改版改名）就回退到本 MOD 自己的 SaveSystem 补丁，宁可多一条日志也不能写坏存档。
        // ------------------------------------------------------------------

        /// <summary>装了咖啡伴侣吗（插件目录里有没有 LOMAssistant.dll / 程序集里有没有它的类型）。</summary>
        private static bool DetectLomInstalled()
        {
            try
            {
                if (AccessTools.TypeByName("LOMAssistant.InputGuard") != null) return true;
                string dir = Path.Combine(Paths.PluginPath, "LOMAssistant");
                return File.Exists(Path.Combine(dir, "LOMAssistant.dll"));
            }
            catch { return false; }
        }

        /// <summary>在 LOM 的写盘闸门后面挂一个「竞技场内一律 false」的后缀。</summary>
        private static bool TryHookLomSaveGate()
        {
            try
            {
                if (!LomInstalled) return false;
                if (_lomGateHooked) return true;
                var t = AccessTools.TypeByName("LOMAssistant.Features.AnytimeSave.AnytimeSavePatches");
                if (t == null) return false;
                if (_lomGateHarmony == null) _lomGateHarmony = new Harmony(Guid + ".lomsave");
                var post = new HarmonyMethod(typeof(Plugin).GetMethod("LomBlockWrite",
                    BindingFlags.Static | BindingFlags.NonPublic));
                int n = 0;
                foreach (var nm in new[] { "ExecuteSaveData_Prefix", "ExecuteSaveJsonData_Prefix" })
                {
                    var mi = AccessTools.Method(t, nm);
                    if (mi == null) continue;
                    _lomGateHarmony.Patch(mi, postfix: post);
                    n++;
                }
                _lomGateHooked = n > 0;
                if (_lomGateHooked)
                    Log.LogInfo("[compat] LOMAssistant 写盘闸门已接通（竞技场内禁止写档，本 MOD 不再自行补丁 SaveSystem）");
                // 使用咖啡伴侣公开的 AnytimeSaveGate：让它的「随时存档」界面自己显示禁用原因，
                // 而不是等它发起写盘后仅靠 AllowWrite=false 吞掉。注册回调在普通剧情存档时返回 null，不影响原版。
                if (!_lomGateRegistered)
                {
                    var gate = AccessTools.TypeByName("LOMAssistant.Api.AnytimeSaveGate");
                    var register = gate != null ? AccessTools.Method(gate, "Register") : null;
                    if (register != null)
                    {
                        register.Invoke(null, new object[] { Guid, (Func<string>)LomSaveBlockedReason, null });
                        _lomGateRegistered = true;
                        Log.LogInfo("[compat] LOMAssistant AnytimeSaveGate 已登记（竞技场内禁用随时存档）");
                    }
                }
                return _lomGateHooked;
            }
            catch (Exception e)
            {
                Log.LogWarning("[compat] LOM 写盘闸门 hook 失败：" + e.Message);
                return false;
            }
        }

        private static string LomSaveBlockedReason()
        {
            return ArenaRuntime.KeyActive ? "\u2060竞技场内不能存档：请先退出电子斗蛐蛐再保存。" : null;
        }

        /// <summary>竞技场内写档一律拒绝（只在 KeyActive 时生效）。</summary>
        private static void LomBlockWrite(ref bool __result)
        {
            if (ArenaRuntime.KeyActive) __result = false;
        }

        /// <summary>
        /// 竞技场会话的写档拦截：**进竞技场时挂上、离开时摘掉**（和 GameOver 钩子同一个思路）。
        /// 必须在 CombatManager.Start 调用 AutoSaveBattleData 之前挂好——从标题直接进竞技场时游戏还没读档，
        /// 原版那道自动存档会在 PlayerStatManagerData.Save 里空引用，异常从 Start 协程里抛出后
        /// 战斗初始化就断了（4.17.0 的「进不了战斗」就是这个）。所以只靠咖啡伴侣的写盘闸门不够：
        /// 它挂在 ExecuteSaveData 上，比 CreateSaveData 更晚。
        /// </summary>
        private static bool _saveGuardOn;

        public static void SetSaveGuard(bool on)
        {
            if (on == _saveGuardOn) return;
            // 4.21.3：不再按「是否已读档」跳过拦截。
            //   4.21.1/4.21.2 试过「已读档就让咖啡伴侣的闸门兜住」，实测行不通：
            //   GameTime 有值时 PlayerStatManagerData.Save 能过，但 CreateSaveData 里
            //   紧接着 _shopDatabase.Save 仍会空引用（4.21.2 实测），一样打断 CombatManager.Start。
            //   原版存档数据的完整度无法可靠判断，所以竞技场内一律由我们自己在 6 个入口拦住。
            //   代价：咖啡伴侣启动后 5 秒的那次冲突检测如果正好赶上我们在竞技场，会多报 5 处 SaveSystem。
            try
            {
                var pre = new HarmonyMethod(typeof(Patch_SaveGuard).GetMethod("Prefix",
                    BindingFlags.Static | BindingFlags.NonPublic));
                int n = 0;
                int failed = 0;
                foreach (var mi in Patch_SaveGuard.TargetMethods())
                {
                    if (mi == null) continue;
                    // 4.23.94：逐条独立 try/catch。以前整段共用一个 catch，中途某一条抛异常时
                    // _saveGuardOn 还没置位（它在循环之后）、后面几条既没挂也没摘，
                    // 半挂载状态被下一次调用当成「已经是这个状态」直接 return，永久卡住。
                    try
                    {
                        if (on)
                        {
                            // 幂等：已经挂过就不重复挂（重试路径会多次进来）
                            var info = Harmony.GetPatchInfo(mi);
                            if (info?.Owners != null && info.Owners.Contains(Guid)) { n++; continue; }
                            _harmony.Patch(mi, prefix: pre);
                            n++;
                        }
                        else
                        {
                            var info = Harmony.GetPatchInfo(mi);
                            if (info?.Owners == null || !info.Owners.Contains(Guid)) continue;
                            _harmony.Unpatch(mi, HarmonyPatchType.All, Guid);
                            n++;
                        }
                    }
                    catch (Exception e)
                    {
                        failed++;
                        Log.LogWarning("[arena] 写档拦截" + (on ? "挂载" : "摘除") + "单条失败（"
                            + mi.Name + "）：" + e.Message);
                    }
                }
                // 有失败就不置位：下次进/离场会再走一遍（挂载已幂等、摘除对未挂项本就 continue）。
                if (failed == 0) _saveGuardOn = on;
                else Log.LogWarning("[arena] 写档拦截有 " + failed + " 处未完成，下次进出竞技场重试");
                Log.LogInfo("[arena] 竞技场写档拦截" + (on ? "已挂载（" : "已摘除（") + n + " 处）"
                    + (on ? "，防止 AutoSaveBattleData 在未读档时空引用打断 CombatManager.Start" : ""));
            }
            catch (Exception e)
            {
                Log.LogWarning("[arena] 竞技场写档拦截" + (on ? "挂载" : "摘除") + "失败：" + e.Message);
            }
        }

        private static void LomForceFalse(ref bool __result)
        {
            if (ArenaRuntime.Enabled || ArenaRuntime.KeyActive) __result = false;
        }

        // ------------------------------------------------------------------
        //  竞技场专用的 GameOver 钩子
        //  只在进入竞技场时挂、离开时摘：普通战斗里 GameOver 保持原版（含咖啡伴侣的 AI 陪伴前缀），
        //  启动时也不会和它的补丁“撞车”，冲突检测不会再报 电子斗蛐蛐。
        // ------------------------------------------------------------------
        private static Harmony _hookHarmony;
        private static bool _gameOverHooked;

        public static void SetGameOverHook(bool on)
        {
            try
            {
                string id = Guid + ".gameover";
                if (_hookHarmony == null) _hookHarmony = new Harmony(id);
                var mi = AccessTools.Method(typeof(Mortal.Combat.CombatManager), "GameOver");
                if (mi == null)
                {
                    Log.LogWarning("[compat] GameOver method not found, arena result hook unavailable");
                    return;
                }
                if (on)
                {
                    if (_gameOverHooked) return;
                    _hookHarmony.Patch(mi, prefix: new HarmonyMethod(typeof(Patch_GameOver).GetMethod("Prefix")));
                    var info = Harmony.GetPatchInfo(mi);
                    bool ok = info != null && info.Owners != null && info.Owners.Contains(id);
                    _gameOverHooked = ok;
                    if (ok) Log.LogInfo("[compat] arena GameOver hook on");
                    else Log.LogError("[compat] arena GameOver hook NOT applied");
                }
                else
                {
                    if (!_gameOverHooked) return;
                    _hookHarmony.Unpatch(mi, HarmonyPatchType.All, id);
                    _gameOverHooked = false;
                    Log.LogInfo("[compat] arena GameOver hook off (vanilla restored)");
                }
            }
            catch (Exception e)
            {
                Log.LogWarning("[compat] GameOver hook failed: " + e);
            }
        }

        /// <summary>
        /// 找「可以安全补丁」的方法：跳过抽象/无方法体的声明。
        /// 事件的 Raise 常常是继承来的、而声明类型是 <c>GenericGameEvent&lt;T&gt;</c> 这种泛型具体化，
        /// 直接补它会触发 HarmonyX 警告（"You should only patch implemented methods"）而且不一定生效，
        /// 这里改补泛型定义上的同名方法（对所有具体化生效，语义更全）。
        /// </summary>
        private static MethodInfo FindPatchableMethod(Type t, string name)
        {
            const BindingFlags F = BindingFlags.Instance | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (var cur = t; cur != null; cur = cur.BaseType)
            {
                foreach (var m in cur.GetMethods(F))
                {
                    if (m.Name != name || m.IsAbstract) continue;
                    if (m.GetMethodBody() == null) continue;
                    if (cur.IsGenericType && !cur.IsGenericTypeDefinition)
                    {
                        // 泛型定义上的方法没法干净地打补丁（Mono 会报 "IL Compile Error"），
                        // 这类事件就跳过屏蔽，交给调用方记一条 Info，不影响功能。
                        return null;
                    }
                    return m;
                }
            }
            return null;
        }

        /// <summary>
        /// 是否已经真的读入/开始了存档。
        /// 判定点必须精确到 <c>PlayerStatManagerData._gameTimeData.GameTime</c>：
        /// 该字段在启动时就被序列化赋值、从标题进竞技场时**非空**，但它里面的 <c>GameTime</c> 只有在
        /// 新游戏/读档时才会 `new GameTime(...)`（见 PlayerStatManagerData.cs:353），
        /// 而 <c>Save()</c> 第一段就写 `gameSave.CurrentYear = _gameTimeData.GameTime.Year`（:772）——
        /// 这就是「从标题直接进竞技场」时空引用、把 CombatManager.Start 协程打断的真正原因。
        /// </summary>
        public static bool GameDataLoaded()
        {
            try
            {
                var t = AccessTools.TypeByName("Mortal.Core.PlayerStatManagerData");
                if (t == null) return true;                     // 查不到就当已读档（不额外挂补丁）
                var prop = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                object inst = prop != null ? prop.GetValue(null, null) : null;
                if (inst == null) return false;                 // 连实例都没有，肯定没读档
                var f = AccessTools.Field(t, "_gameTimeData");
                if (f == null) return true;                     // 字段改名（游戏更新）：保守当已读档
                object gtd = f.GetValue(inst);
                if (gtd == null) return false;                  // 连 GameTimeData 都没有，肯定没读档
                var fg = AccessTools.Field(gtd.GetType(), "GameTime");
                if (fg == null) return true;                    // 结构变了：保守当已读档
                return fg.GetValue(gtd) != null;                // GameTime 为空 = 还没开新游戏/读档
            }
            catch { return true; }
        }

        private static bool SkipWhenComputing() => !ArenaData.Computing;

        private void TrySilenceEvent(string typeName, string method)
        {
            try
            {
                var t = AccessTools.TypeByName(typeName);
                if (t == null) return;
                MethodInfo mi = FindPatchableMethod(t, method);
                if (mi == null)
                {
                    Log.LogInfo("[compat] " + typeName + "." + method + " 无法安全补丁（泛型事件或找不到声明），跳过屏蔽");
                    return;
                }
                var pre = new HarmonyMethod(typeof(Plugin).GetMethod("SkipWhenComputing",
                    BindingFlags.Static | BindingFlags.NonPublic));
                _harmony.Patch(mi, prefix: pre);
                Log.LogInfo("[compat] silenced " + typeName + "." + method + " while arena computes stats");
            }
            catch (Exception e)
            {
                Log.LogWarning("[compat] silence failed " + typeName + "." + method + ": " + e.Message);
            }
        }

        private void OnApplicationQuit()
        {
            try { ArenaData.PersistSavedBuilds(); } catch { }
            try { ArenaData.PersistMatchups(); } catch { }
        }

        private void OnDestroy()
        {
            try
            {
                _harmony?.UnpatchSelf();
                _hookHarmony?.UnpatchSelf();
                if (_lomGateRegistered)
                {
                    try
                    {
                        var gate = AccessTools.TypeByName("LOMAssistant.Api.AnytimeSaveGate");
                        var unregister = gate != null ? AccessTools.Method(gate, "Unregister") : null;
                        if (unregister != null) unregister.Invoke(null, new object[] { Guid });
                    }
                    catch { }
                    _lomGateRegistered = false;
                }
            }
            catch
            {
            }
        }
    }
}
