using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Narrow official visibility API. Never expose arbitrary inspection or invocation.
    internal sealed partial class RuntimeUnityEditorUiAdapter : IUiAdapter
    {
        private const string PluginGuid = "RuntimeUnityEditor";
        private const string HookId = "KKStudioSocket.RuntimeUnityEditorVisibility";
        private static readonly BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private static object _coreOwner, _barOwner;
        private static bool _hooked, _armed;
        private static int _observedFrame = -1, _drawFrame = -1, _armedAtFrame = -1;
        private static bool _observedShow;
        public string Id { get { return "runtimeUnityEditor"; } }
        private static PropertyInfo Property(Type type, string name, Type valueType)
        {
            var p = type.GetProperty(name, All);
            if (p == null || p.PropertyType != valueType || p.GetGetMethod(true) == null)
                throw new UiCommandException("unsupported_layout", "Expected reviewed editor property");
            return p;
        }
        private static object Core(out object bar)
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(PluginGuid, out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded", "Runtime Unity Editor unavailable");
            var pt = info.Instance.GetType();
            if (pt.FullName != "RuntimeUnityEditor.Bepin5.RuntimeUnityEditor5" ||
                pt.Module.ModuleVersionId != new Guid("664451d2-e8d6-4e84-864f-9f6825038ed9"))
                throw new UiCommandException("unsupported_version", "Expected reviewed Runtime Unity Editor BepInEx 5");
            if (!info.Instance.enabled) throw new UiCommandException("plugin_disabled", "Runtime Unity Editor disabled");
            var instance = pt.GetProperty("Instance", All);
            if (instance == null || instance.GetGetMethod(true) == null || !instance.GetGetMethod(true).IsStatic)
                throw new UiCommandException("unsupported_layout", "Expected native editor singleton");
            var core = instance.GetValue(null, null);
            if (core == null) throw new UiCommandException("plugin_not_ready", "Native editor not initialized");
            var ct = core.GetType();
            if (ct.FullName != "RuntimeUnityEditor.Core.RuntimeUnityEditorCore" ||
                ct.Module.ModuleVersionId != new Guid("10e93318-d8c1-4408-8034-3d552d3c6fbe"))
                throw new UiCommandException("unsupported_version", "Expected reviewed Runtime Unity Editor core");
            if (!ReferenceEquals(Property(ct, "Instance", ct).GetValue(null, null), core))
                throw new UiCommandException("unsupported_layout", "Core singleton mismatch");
            var bt = ct.Assembly.GetType("RuntimeUnityEditor.Core.Taskbar");
            if (bt == null) throw new UiCommandException("unsupported_layout", "Native taskbar missing");
            bar = Property(bt, "Instance", bt).GetValue(null, null);
            if (bar == null) throw new UiCommandException("plugin_not_ready", "Native taskbar not initialized");
            return core;
        }
        private static bool Show(object core) { return (bool)Property(core.GetType(), "Show", typeof(bool)).GetValue(core, null); }
        private static bool Enabled(object bar) { return (bool)Property(bar.GetType(), "Enabled", typeof(bool)).GetValue(bar, null); }
        private static void EnsureHook(object core, object bar)
        {
            if (_hooked) return;
            var gui = core.GetType().GetMethod("OnGUI", All, null, Type.EmptyTypes, null);
            var draw = bar.GetType().GetMethod("DrawTaskbar", All, null, new[] { typeof(int) }, null);
            if (gui == null || draw == null || gui.ReturnType != typeof(void) || draw.ReturnType != typeof(void))
                throw new UiCommandException("unsupported_layout", "Native taskbar Repaint ABI unavailable");
            var h = new Harmony(HookId);
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            try
            {
                h.Patch(gui, postfix: new HarmonyMethod(typeof(RuntimeUnityEditorUiAdapter).GetMethod("ObserveGui", flags)));
                h.Patch(draw, prefix: new HarmonyMethod(typeof(RuntimeUnityEditorUiAdapter).GetMethod("ObserveDrawBegin", flags)), postfix: new HarmonyMethod(typeof(RuntimeUnityEditorUiAdapter).GetMethod("ObserveDrawEnd", flags)));
                _hooked = true;
            }
            catch
            {
                h.Unpatch(gui, HarmonyPatchType.All, HookId);
                h.Unpatch(draw, HarmonyPatchType.All, HookId);
                throw new UiCommandException("unsupported_layout", "Native editor observation hook unavailable");
            }
        }
        // Unity may execute GUILayout.Window callbacks after the outer OnGUI returns.
        // Record each callback independently and finish only once the required
        // Repaint evidence is available. Expire an unfulfilled observation.
        private static bool IsArmed()
        {
            if (_armed && Time.frameCount - _armedAtFrame > 60) _armed = false;
            return _armed;
        }
        private static void CompleteObservation()
        {
            if (_observedFrame < _armedAtFrame) return;
            if (!_observedShow || _drawFrame == _observedFrame) _armed = false;
        }
        private static void ObserveDrawBegin(object __instance, out int __state)
        {
            __state = IsArmed() && ReferenceEquals(__instance, _barOwner) &&
                Event.current != null && Event.current.type == EventType.Repaint ? Time.frameCount : -1;
        }
        private static void ObserveDrawEnd(int __state)
        {
            if (__state < 0) return;
            _drawFrame = __state;
            CompleteObservation();
        }
        private static void ObserveGui(object __instance)
        {
            if (!IsArmed() || !ReferenceEquals(__instance, _coreOwner) || Event.current == null ||
                Event.current.type != EventType.Repaint) return;
            try
            {
                _observedShow = Show(__instance);
                _observedFrame = Time.frameCount;
                CompleteObservation();
            }
            catch { _observedFrame = -1; }
        }
        private static object State(object core, object bar)
        {
            EnsureHook(core, bar);
            if (!ReferenceEquals(core, _coreOwner) || !ReferenceEquals(bar, _barOwner))
            {
                _coreOwner = core; _barOwner = bar; _observedFrame = _drawFrame = -1; _armed = false;
            }
            bool shown = Show(core), enabled = Enabled(bar);
            bool drawObserved = _drawFrame >= 0 && _drawFrame == _observedFrame;
            bool settled = _observedFrame >= 0 && Time.frameCount - _observedFrame <= 60 &&
                _observedShow == shown && shown == enabled && (shown ? drawObserved : !drawObserved);
            if (!settled && !IsArmed()) { _armed = true; _armedAtFrame = Time.frameCount; }
            return new { shown, taskbarEnabled = enabled, settled, repaintFrame = _observedFrame,
                taskbarDrawn = settled ? (bool?)drawObserved : null, drawFrame = _drawFrame, observationPending = IsArmed(),
                hotkey = Property(core.GetType(), "ShowHotkey", typeof(KeyCode)).GetValue(core, null).ToString() };
        }
        public object Describe()
        {
            try
            {
                object bar;
                Core(out bar);
                return new { id = Id, guid = PluginGuid, available = true, actions = new[] { "state", "setVisible", "searchState", "setSearch" } };
            }
            catch (UiCommandException e) { return new { id = Id, guid = PluginGuid, available = false, code = e.Code }; }
        }
        public object Execute(UiCommand cmd)
        {
            object bar;
            var core = Core(out bar);
            if (cmd.action == "state") return State(core, bar);
            if (cmd.action == "searchState" || cmd.action == "setSearch") return SearchAction(core, cmd);
            if (cmd.action != "setVisible") throw new UiCommandException("unknown_action", "Unsupported editor action");
            if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean visibility");
            EnsureHook(core, bar);
            if (Show(core) != cmd.value.Value)
            {
                var p = Property(core.GetType(), "Show", typeof(bool));
                if (p.GetSetMethod(true) == null) throw new UiCommandException("unsupported_layout", "Native visibility setter missing");
                p.SetValue(core, cmd.value.Value, null);
                _observedFrame = _drawFrame = -1; _armed = false; _searchRepaint=-1; _searchPending=false; _searchDrawing=false;
                if (Show(core) != cmd.value.Value || Enabled(bar) != cmd.value.Value)
                    throw new UiCommandException("unexpected_readback", "Native taskbar visibility mismatch");
            }
            return State(core, bar);
        }
    }
}
