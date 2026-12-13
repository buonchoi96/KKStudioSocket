using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NodesConstraintsUiAdapter
    {
        private const string WindowHookId = "KKStudioSocket.NodesConstraints.Geometry";
        private static bool _windowHooked, _windowArmed;
        private static object _windowOwner;
        private static int _windowFrame = -1, _windowRectFrame = -1, _windowArmedFrame, _windowHotControl;
        private static Rect _observedWindow; private static float _windowObservedAt, _windowArmedAt;
        private static Vector2 _windowOrigin, _windowScreen;

        private static Rect NativeWindowRect(object m)
        {
            if (m.GetType().Module.ModuleVersionId != new System.Guid("34c752d4-b953-4853-bd92-5c4c8b761842") && m.GetType().Module.ModuleVersionId != new System.Guid("39b552fa-75a7-424c-92eb-f54310876d44"))
                throw new UiCommandException("unsupported_version", "Expected reviewed NodesConstraints window ABI");
            var field = F(m, "_windowRect");
            if (field.FieldType != typeof(Rect))
                throw new UiCommandException("unsupported_layout", "Expected native window Rect");
            return (Rect)field.GetValue(m);
        }

        private static void EnsureWindowHook(object m)
        {
            NativeWindowRect(m);
            if (_windowHooked) return;
            var callback = Method(m.GetType(), "WindowFunction", I, new[] { typeof(int) });
            if (callback.ReturnType != typeof(void))
                throw new UiCommandException("unsupported_layout", "Unexpected native window callback");
            var gui = Method(m.GetType(), "OnGUI", I, Type.EmptyTypes);
            if (gui.ReturnType != typeof(void))
                throw new UiCommandException("unsupported_layout", "Unexpected native OnGUI callback");
            var prefix = typeof(NodesConstraintsUiAdapter).GetMethod("ObserveWindow", S);
            var hook = new Harmony(WindowHookId);
            try
            {
                hook.Patch(callback, prefix: new HarmonyMethod(prefix));
                hook.Patch(gui, prefix: new HarmonyMethod(typeof(NodesConstraintsUiAdapter).GetMethod("ObserveGuiBegin", S)),
                    postfix: new HarmonyMethod(typeof(NodesConstraintsUiAdapter).GetMethod("ObserveGuiEnd", S)));
                _windowHooked = true;
            }
            catch
            {
                hook.Unpatch(callback, HarmonyPatchType.All, WindowHookId);
                hook.Unpatch(gui, HarmonyPatchType.All, WindowHookId);
                throw new UiCommandException("unsupported_layout", "Native window observation unavailable");
            }
        }

        private static void StopWindowObservation()
        {
            _windowArmed = false;
            _windowFrame = _windowRectFrame = -1;
            _windowOwner = null;
        }

        private static bool WindowArmed(object m)
        {
            if (!_windowArmed || !ReferenceEquals(_windowOwner, m)) return false;
            if (Time.realtimeSinceStartup - _windowArmedAt > 1f) { _windowArmed = false; return false; }
            return true;
        }

        private static void CompleteWindowObservation()
        {
            if (_windowFrame >= _windowArmedFrame && _windowFrame == _windowRectFrame)
                _windowArmed = false;
        }

        // Independently capture the actual native window origin and the final
        // GUILayout.Window result. The callback's incoming rect may be a layout rect.
        private static void ObserveWindow(object __instance)
        {
            if (!WindowArmed(__instance) || Event.current == null || Event.current.type != EventType.Repaint) return;
            try
            {
                _windowOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);
                _windowHotControl = GUIUtility.hotControl;
                _windowFrame = Time.frameCount;
                CompleteWindowObservation();
            }
            catch { StopWindowObservation(); }
        }

        private static void ObserveGuiBegin(object __instance, out int __state)
        {
            __state = WindowArmed(__instance) && Event.current != null && Event.current.type == EventType.Repaint
                ? Time.frameCount : -1;
        }

        private static void ObserveGuiEnd(object __instance, int __state)
        {
            if (__state < 0 || !ReferenceEquals(_windowOwner, __instance)) return;
            try
            {
                _observedWindow = NativeWindowRect(__instance);
                _windowScreen = new Vector2(Screen.width, Screen.height);
                _windowRectFrame = __state; _windowObservedAt = Time.realtimeSinceStartup;
                CompleteWindowObservation();
            }
            catch { StopWindowObservation(); }
        }

        private static bool WindowSettled(object m, Rect rect)
        {
            return ReferenceEquals(_windowOwner, m) && _windowFrame >= 0 &&
                _windowFrame == _windowRectFrame && Time.realtimeSinceStartup - _windowObservedAt <= .75f &&
                Mathf.Abs(_observedWindow.x-rect.x)<.25f && Mathf.Abs(_observedWindow.y-rect.y)<.25f &&
                rect.width>0 && rect.height>0 && _observedWindow.width>0 && _observedWindow.height>0 &&
                _windowScreen == new Vector2(Screen.width, Screen.height);
        }

        private static object WindowGeometry(object m)
        {
            EnsureWindowHook(m);
            if (!ReferenceEquals(_windowOwner, m))
            {
                StopWindowObservation();
                _windowOwner = m;
            }
            var rect = NativeWindowRect(m);
            bool settled = WindowSettled(m, rect);
            if (!settled && (!_windowArmed || Time.realtimeSinceStartup - _windowArmedAt > 1f))
            {
                _windowArmed = true;
                _windowArmedFrame = Time.frameCount; _windowArmedAt = Time.realtimeSinceStartup;
            }
            return new { position = new[] { rect.x, rect.y }, size = new[] { rect.width, rect.height },
                screen = new[] { Screen.width, Screen.height }, settled, repaintFrame = _windowFrame, rectFrame = _windowRectFrame,
                guiOrigin = settled ? new[] { _windowOrigin.x, _windowOrigin.y } : null,
                observationPending = _windowArmed,
                repaintSize = settled ? new[] { _observedWindow.width, _observedWindow.height } : null,
                observedScreen = new[] { _windowScreen.x, _windowScreen.y },
                observationAge = Time.realtimeSinceStartup - _windowObservedAt };
        }

        private static bool _verticalFixturePrepared;
        private static object PrepareVerticalFixture(object m, UiCommand cmd)
        {
            if (Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_NODES_VERTICAL") != "1" ||
                Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_NODES_GEOMETRY") != "1" || cmd.value != true ||
                _verticalFixturePrepared || Studio.Studio.Instance == null || Studio.Studio.Instance.dicObjectCtrl.Count != 0 || List(m).Count != 0)
                throw new UiCommandException("fixture_mismatch", "Expected one disposable empty-scene geometry fixture");
            NativeWindowRect(m);
            var original = new[] { Screen.width, Screen.height };
            if (Screen.fullScreen) throw new UiCommandException("fixture_mismatch", "Expected windowed Studio runtime");
            Screen.SetResolution(1280, 820, false);
            _verticalFixturePrepared = true;
            return new { original, requested = new[] { 1280, 820 } };
        }

        private static object MoveWindow(object m, float[] position)
        {
            EnsureWindowHook(m);
            if (position == null || position.Length != 2 || position.Any(v => float.IsNaN(v) || float.IsInfinity(v)))
                throw new UiCommandException("invalid_value", "Expected finite two-element screen position");
            var before = NativeWindowRect(m);
            if (position[0] < 0 || position[1] < 0)
                throw new UiCommandException("invalid_value", "Requested position is negative");
            if (!WindowSettled(m, before) || _windowHotControl != 0 || _windowArmed || Input.GetMouseButton(0))
                throw new UiCommandException("control_disabled", "Wait for idle native Repaint");
            // Layout and Repaint return different native heights. Guard changed
            // axes against the larger extent; do not worsen existing overflow.
            float width = Mathf.Max(before.width, _observedWindow.width);
            float height = Mathf.Max(before.height, _observedWindow.height);
            if ((position[0] != before.x && position[0] + width > Screen.width) ||
                (position[1] != before.y && position[1] + height > Screen.height))
                throw new UiCommandException("invalid_value", "Changed axis would exceed native rendered bounds");
            var target = new Rect(position[0], position[1], before.width, before.height);
            if (target == before) return WindowGeometry(m);
            // Native GUILayout.Window writes this exact rect. Preserve dimensions.
            Write(m, "_windowRect", target);
            if (NativeWindowRect(m) != target)
            {
                Write(m, "_windowRect", before);
                throw new UiCommandException("unexpected_readback", "Native window movement mismatch");
            }
            _windowFrame = _windowRectFrame = -1;
            return WindowGeometry(m);
        }
    }
}
