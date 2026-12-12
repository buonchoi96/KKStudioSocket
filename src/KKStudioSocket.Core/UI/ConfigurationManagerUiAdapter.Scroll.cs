using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace KKStudioSocket.UI
{
    internal sealed partial class ConfigurationManagerUiAdapter
    {
        private const string ScrollHookId = "KKStudioSocket.ConfigurationManagerScroll";
        private static bool _scrollHookInstalled, _scrollArmed, _scrollDrawing;
        private static object _scrollOwner;
        private static int _scrollFrame = -1;
        private static float _observedScroll;
        private static string _observedSearch;
        private static object[] _observedGroupRefs = new object[0];
        private static int[] _observedHeights = new int[0];
        private static bool[] _observedCollapsed = new bool[0];
        private static Rect _observedRect;
        private static int _observedTipsHeight;
        private static readonly List<string> DrawnGroups = new List<string>();
        private static string[] _observedGroups = new string[0];

        private static void StopScrollObservation()
        {
            _scrollOwner = null;
            _scrollArmed = _scrollDrawing = false;
            _scrollFrame = -1;
            _observedGroups = new string[0];
            _observedGroupRefs = new object[0];
            _observedHeights = new int[0];
            _observedCollapsed = new bool[0];
            DrawnGroups.Clear();
        }

        private static FieldInfo ScrollField(object m)
        {
            var f = Field(m, "_settingWindowScrollPos");
            if (f.FieldType != typeof(Vector2))
                throw new UiCommandException("unsupported_layout", "Expected native Vector2 scroll");
            return f;
        }

        private static void EnsureScrollHook(object m)
        {
            var t = m.GetType();
            if (t.Module.ModuleVersionId != new Guid("3fa6c5ce-24c4-467a-8e41-436af020c540"))
                throw new UiCommandException("unsupported_version", "Expected reviewed Configuration Manager 19.1 scroll ABI");
            if (_scrollHookInstalled) return;
            ScrollField(m);
            var groupType = t.GetNestedType("PluginSettingsData", BindingFlags.Public | BindingFlags.NonPublic);
            var window = Method(m, "SettingsWindow", new[] { typeof(int) });
            var draw = groupType == null ? null : t.GetMethod("DrawSinglePlugin", Flags, null, new[] { groupType }, null);
            if (window.ReturnType != typeof(void) || draw == null || draw.ReturnType != typeof(void))
                throw new UiCommandException("unsupported_layout", "Expected native IMGUI methods");
            var hook = new Harmony(ScrollHookId);
            var owner = typeof(ConfigurationManagerUiAdapter);
            var f = BindingFlags.Static | BindingFlags.NonPublic;
            try
            {
                hook.Patch(window, prefix: new HarmonyMethod(owner.GetMethod("ObserveScrollBegin", f)),
                    postfix: new HarmonyMethod(owner.GetMethod("ObserveScrollEnd", f)));
                hook.Patch(draw, postfix: new HarmonyMethod(owner.GetMethod("ObserveScrollGroup", f)));
                _scrollHookInstalled = true;
            }
            catch
            {
                hook.Unpatch(window, HarmonyPatchType.All, ScrollHookId);
                hook.Unpatch(draw, HarmonyPatchType.All, ScrollHookId);
                throw new UiCommandException("unsupported_layout", "Native IMGUI observation hook unavailable");
            }
        }

        private static void ObserveScrollBegin(object __instance)
        {
            ObserveGeometry(__instance);
            _scrollDrawing = _scrollArmed && ReferenceEquals(__instance, _scrollOwner) &&
                Event.current != null && Event.current.type == EventType.Repaint;
            if (_scrollDrawing) DrawnGroups.Clear();
        }

        private static void ObserveScrollGroup(object __instance, object __0)
        {
            if (!_scrollDrawing || !ReferenceEquals(__instance, _scrollOwner)) return;
            try
            {
                if (DrawnGroups.Count < 256) DrawnGroups.Add(Info(__0).GUID);
            }
            catch { StopScrollObservation(); }
        }

        private static void ObserveScrollEnd(object __instance)
        {
            if (!_scrollDrawing || !ReferenceEquals(__instance, _scrollOwner)) return;
            _scrollDrawing = _scrollArmed = false;
            try
            {
                _observedScroll = ((Vector2)ScrollField(__instance).GetValue(__instance)).y;
                _observedSearch = Search(__instance);
                var groups = AllGroups(__instance);
                _observedGroupRefs = groups.ToArray();
                _observedHeights = groups.Select(g => (int)Field(g, "Height").GetValue(g)).ToArray();
                _observedCollapsed = groups.Select(Collapsed).ToArray();
                _observedRect = (Rect)Read(__instance, "SettingWindowRect");
                _observedTipsHeight = (int)Field(__instance, "_tipsHeight").GetValue(__instance);
                _observedGroups = DrawnGroups.ToArray();
                _scrollFrame = Time.frameCount;
            }
            catch { StopScrollObservation(); }
        }

        private static object ScrollState(object m, double? requested)
        {
            EnsureScrollHook(m);
            if (!ReferenceEquals(_scrollOwner, m))
            {
                StopScrollObservation();
                _scrollOwner = m;
            }
            var f = ScrollField(m);
            var scroll = (Vector2)f.GetValue(m);
            var rect = (Rect)Read(m, "SettingWindowRect");
            var groups = AllGroups(m);
            var heights = groups.Select(g => (int)Field(g, "Height").GetValue(g)).ToArray();
            var tipsHeight = (int)Field(m, "_tipsHeight").GetValue(m);
            var contentHeight = heights.Sum() + tipsHeight;
            // Conservative bound: exclude the header/tail padding from the native scroll extent.
            var max = Mathf.Max(0f, contentHeight - rect.height);
            var settled = _scrollFrame >= 0 && _observedSearch == Search(m) &&
                _observedGroupRefs.Length == groups.Count &&
                groups.Select((g, i) => ReferenceEquals(g, _observedGroupRefs[i])).All(same => same) &&
                _observedHeights.SequenceEqual(heights) &&
                _observedCollapsed.SequenceEqual(groups.Select(Collapsed)) &&
                _observedRect == rect && _observedTipsHeight == tipsHeight &&
                Mathf.Abs(_observedScroll - scroll.y) < .01f;
            if (requested.HasValue)
            {
                var n = requested.Value;
                if (double.IsNaN(n) || double.IsInfinity(n) || n < 0 || n > max)
                    throw new UiCommandException("invalid_value", "Scroll outside conservative native content bounds");
                if (!settled || heights.Any(h => h <= 0) || ShortcutCaptureField(m).GetValue(null) != null)
                    throw new UiCommandException("control_disabled", "Wait for native layout and end keyboard capture");
                if (Mathf.Abs(scroll.y - (float)n) >= .01f)
                {
                    scroll.y = (float)n;
                    f.SetValue(m, scroll);
                    _scrollFrame = -1;
                    settled = false;
                }
            }
            _scrollArmed = true;
            return new { y = scroll.y, max, contentHeight, viewportHeight = rect.height, groups = groups.Count,
                measuredGroups = heights.Count(h => h > 0), settled, repaintFrame = _scrollFrame,
                renderedGroupIds = settled ? _observedGroups : new string[0] };
        }
    }
}