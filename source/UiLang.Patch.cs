using System;
using HarmonyLib;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 简 → 繁：拦 GUI.Label / Button / Box 的字符串重载，只在本 MOD 画界面时（UiLang.Active）转换文字。
    /// 存档、配置键、角色 key、日志都不经过这里，所以不会被改写。
    /// </summary>
    internal static class UiLangPatch
    {
        private static void Conv(ref string text)
        {
            if (!UiLang.Active || !UiLang.Traditional || string.IsNullOrEmpty(text)) return;
            try { text = UiLang.T(text); }
            catch (Exception e) { Plugin.Log.LogWarning("[lang] convert failed: " + e.Message); }
        }

        [HarmonyPatch(typeof(GUI), "Label", new Type[] { typeof(Rect), typeof(string) })]
        private static class LabelStr
        {
            private static void Prefix(ref string text) { Conv(ref text); }
        }

        [HarmonyPatch(typeof(GUI), "Label", new Type[] { typeof(Rect), typeof(string), typeof(GUIStyle) })]
        private static class LabelStrStyle
        {
            private static void Prefix(ref string text) { Conv(ref text); }
        }

        [HarmonyPatch(typeof(GUI), "Button", new Type[] { typeof(Rect), typeof(string) })]
        private static class ButtonStr
        {
            private static void Prefix(ref string text) { Conv(ref text); }
        }

        [HarmonyPatch(typeof(GUI), "Button", new Type[] { typeof(Rect), typeof(string), typeof(GUIStyle) })]
        private static class ButtonStrStyle
        {
            private static void Prefix(ref string text) { Conv(ref text); }
        }

        [HarmonyPatch(typeof(GUI), "Box", new Type[] { typeof(Rect), typeof(string) })]
        private static class BoxStr
        {
            private static void Prefix(ref string text) { Conv(ref text); }
        }

        [HarmonyPatch(typeof(GUI), "Box", new Type[] { typeof(Rect), typeof(string), typeof(GUIStyle) })]
        private static class BoxStrStyle
        {
            private static void Prefix(ref string text) { Conv(ref text); }
        }

        // 字符串重载可能被 Mono 内联掉，所以 GUIContent 重载也补一遍。
        // T() 对繁体串是幂等的（映射表的 key 都是简体字），重复转换不会二次变形。
        private static GUIContent ConvContent(GUIContent c)
        {
            if (!UiLang.Active || !UiLang.Traditional || c == null) return c;
            string t;
            try { t = UiLang.T(c.text); }
            catch (Exception e) { Plugin.Log.LogWarning("[lang] convert failed: " + e.Message); return c; }
            if (ReferenceEquals(t, c.text) || t == c.text) return c;
            return new GUIContent(t, c.image, c.tooltip);
        }

        [HarmonyPatch(typeof(GUI), "Label", new Type[] { typeof(Rect), typeof(GUIContent) })]
        private static class LabelContent
        {
            private static void Prefix(ref GUIContent content) { content = ConvContent(content); }
        }

        [HarmonyPatch(typeof(GUI), "Label", new Type[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) })]
        private static class LabelContentStyle
        {
            private static void Prefix(ref GUIContent content) { content = ConvContent(content); }
        }

        [HarmonyPatch(typeof(GUI), "Button", new Type[] { typeof(Rect), typeof(GUIContent) })]
        private static class ButtonContent
        {
            private static void Prefix(ref GUIContent content) { content = ConvContent(content); }
        }

        [HarmonyPatch(typeof(GUI), "Button", new Type[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) })]
        private static class ButtonContentStyle
        {
            private static void Prefix(ref GUIContent content) { content = ConvContent(content); }
        }

        [HarmonyPatch(typeof(GUI), "Box", new Type[] { typeof(Rect), typeof(GUIContent) })]
        private static class BoxContent
        {
            private static void Prefix(ref GUIContent content) { content = ConvContent(content); }
        }

        [HarmonyPatch(typeof(GUI), "Box", new Type[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) })]
        private static class BoxContentStyle
        {
            private static void Prefix(ref GUIContent content) { content = ConvContent(content); }
        }
    }
}
