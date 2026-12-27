using System;
using System.Reflection;
using HarmonyLib;
using Mortal.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CricketArena
{
    /// <summary>把入口挂到原版标题 Canvas，复用 TitleOptionButton 的墨迹悬停效果。</summary>
    [HarmonyPatch(typeof(TitleManager), "Awake")]
    internal static class Patch_TitleEntry
    {
        private const string CloneName = "CricketArenaTitleEntry";
        private static int _lastSceneHandle = -1;
        private static float _nextTry;

        internal static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _lastSceneHandle = -1;
            _nextTry = 0f;
            TryInstall();
        }

        private static void Postfix(TitleManager __instance)
        {
            TryInstall(__instance);
        }

        internal static void TryInstall()
        {
            if (Time.realtimeSinceStartup < _nextTry) return;
            _nextTry = Time.realtimeSinceStartup + 0.5f;
            try
            {
                foreach (var manager in Resources.FindObjectsOfTypeAll<TitleManager>())
                {
                    if (manager == null || !manager.gameObject.scene.IsValid()) continue;
                    TryInstall(manager);
                    if (manager.transform.Find(CloneName) != null) break;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[title] 标题入口查找失败：" + e.Message);
            }
        }

        private static void TryInstall(TitleManager __instance)
        {
            try
            {
                if (__instance == null || !__instance.gameObject.activeInHierarchy) return;
                int sceneHandle = __instance.gameObject.scene.handle;
                if (_lastSceneHandle == sceneHandle && __instance.transform.Find(CloneName) != null) return;
                var managerType = typeof(TitleManager);
                var buttons = AccessTools.Field(managerType, "_buttons")?.GetValue(__instance) as Button[];
                Button retreat = null;
                var candidates = buttons ?? Array.Empty<Button>();
                foreach (var button in candidates)
                {
                    if (IsRetreatButton(button)) retreat = button;
                    if (retreat != null) break;
                }
                if (retreat == null)
                {
                    // 某些语言包或游戏版本没有把标题按钮放入 _buttons 序列化数组，
                    // 再从当前场景的 Button 中找一次，仍然复用原版控件。
                    foreach (var button in Resources.FindObjectsOfTypeAll<Button>())
                    {
                        if (IsRetreatButton(button)) { retreat = button; break; }
                    }
                }
                if (retreat == null) return;

                var parent = retreat.transform.parent;
                if (parent == null) return;
                var old = parent.Find(CloneName);
                if (old != null) UnityEngine.Object.Destroy(old.gameObject);

                var clone = UnityEngine.Object.Instantiate(retreat.gameObject, parent, false);
                clone.name = CloneName;
                clone.transform.SetSiblingIndex(Mathf.Min(parent.childCount - 1, retreat.transform.GetSiblingIndex() + 1));
                var sourceRt = retreat.GetComponent<RectTransform>();
                var cloneRt = clone.GetComponent<RectTransform>();
                if (sourceRt != null && cloneRt != null)
                {
                    cloneRt.anchorMin = sourceRt.anchorMin;
                    cloneRt.anchorMax = sourceRt.anchorMax;
                    cloneRt.pivot = sourceRt.pivot;
                    cloneRt.sizeDelta = sourceRt.sizeDelta;
                    cloneRt.anchoredPosition = sourceRt.anchoredPosition
                        + new Vector2(0f, -Mathf.Max(34f, sourceRt.rect.height * 1.15f));
                }

                foreach (var text in clone.GetComponentsInChildren<Text>(true))
                    if (text != null) text.text = "电子斗蛐蛐";

                var buttonClone = clone.GetComponentInChildren<Button>(true);
                if (buttonClone != null)
                {
                    // 「归隐山林」本身是退出游戏按钮。克隆它时会把持久化的退出监听器
                    // 一起带过来，必须先清掉持久化与运行时监听，再只绑定竞技场入口。
                    ClearButtonListeners(buttonClone);
                    buttonClone.onClick.RemoveAllListeners();
                    // Button 自己的点击事件可能再次走到原版退出逻辑。入口由
                    // TitleOptionButton 的 IPointerClickHandler 负责，因此禁用
                    // Button 的 UnityEvent 通道，同时保留它作为悬停选择组件。
                    buttonClone.interactable = false;
                }

                var option = clone.GetComponent<TitleOptionButton>();
                if (option != null)
                {
                    option.OnClick += ArenaRuntime.EnterArena;
                    // 悬停墨迹本身不能参与射线检测，否则激活墨迹后会触发
                    // PointerExit / PointerEnter 循环，每一帧都把填充动画重置。
                    var hoverField = AccessTools.Field(typeof(TitleOptionButton), "_hover");
                    var hover = hoverField?.GetValue(option) as GameObject;
                    if (hover != null)
                        foreach (var graphic in hover.GetComponentsInChildren<Graphic>(true))
                            if (graphic != null) graphic.raycastTarget = false;
                }
                clone.SetActive(true);
                _lastSceneHandle = sceneHandle;
                Plugin.Log.LogInfo("[title] 已将电子斗蛐蛐入口放在归隐山林下方，并复用原版墨迹悬停效果");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[title] 标题入口创建失败：" + e.Message);
            }
        }

        private static bool IsRetreatButton(Button button)
        {
            if (button == null || !button.gameObject.activeInHierarchy || !button.gameObject.scene.IsValid()) return false;
            foreach (var text in button.GetComponentsInChildren<Text>(true))
            {
                if (text == null || string.IsNullOrEmpty(text.text)) continue;
                var value = text.text.Replace(" ", "").Replace("\u200b", "");
                if (value.Contains("归隐山林") || value.Contains("歸隱山林")) return true;
            }
            return false;
        }

        private static void ClearButtonListeners(Button button)
        {
            try
            {
                var evt = button.onClick;
                for (int i = 0; i < evt.GetPersistentEventCount(); i++)
                    evt.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[title] 清理入口监听器失败：" + e.Message);
            }
        }
    }

    // Unity 会在悬停图层被激活、重新选中按钮时再次派发 Enter / Select。
    // 原版实现每次都会 ResetHover 并重启协程，克隆入口上会表现为墨迹不停重刷。
    [HarmonyPatch(typeof(TitleOptionButton), "OnPointerEnter")]
    internal static class Patch_TitleEntryHoverEnter
    {
        private static bool Prefix(TitleOptionButton __instance)
        {
            return !IsAlreadyShowingHover(__instance);
        }

        internal static bool IsAlreadyShowingHover(TitleOptionButton option)
        {
            if (option == null || option.gameObject == null || option.gameObject.name != "CricketArenaTitleEntry") return false;
            var hoverField = AccessTools.Field(typeof(TitleOptionButton), "_hover");
            var hover = hoverField?.GetValue(option) as GameObject;
            return hover != null && hover.activeSelf;
        }
    }

    [HarmonyPatch(typeof(TitleOptionButton), "OnSelect")]
    internal static class Patch_TitleEntryHoverSelect
    {
        private static bool Prefix(TitleOptionButton __instance)
        {
            return !Patch_TitleEntryHoverEnter.IsAlreadyShowingHover(__instance);
        }
    }
}
