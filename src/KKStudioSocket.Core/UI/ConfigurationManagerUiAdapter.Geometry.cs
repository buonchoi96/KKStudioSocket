using System;
using System.Linq;
using UnityEngine;

namespace KKStudioSocket.UI
{
    internal sealed partial class ConfigurationManagerUiAdapter
    {
        private static object _geometryOwner;
        private static bool _geometryArmed;
        private static int _geometryFrame = -1, _geometryHotControl;
        private static Rect _geometryRect;
        private static Vector2 _geometryOrigin;
        private static Vector2 _geometryScreen;
        private static bool _geometryMoved;

        private static void StopGeometryObservation()
        {
            _geometryOwner = null;
            _geometryArmed = false;
            _geometryFrame = -1;
        }

        private static bool WindowMoved(object m)
        {
            return (bool)Field(m, "_windowWasMoved").GetValue(m);
        }

        // Executed only inside the exact native GUILayout.Window callback on Repaint.
        // GUIToScreenPoint is independent of the stored SettingWindowRect readback.
        private static void ObserveGeometry(object m)
        {
            if (!_geometryArmed || !ReferenceEquals(_geometryOwner, m) ||
                Event.current == null || Event.current.type != EventType.Repaint) return;
            _geometryArmed = false;
            try
            {
                _geometryOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);
                _geometryRect = (Rect)Read(m, "SettingWindowRect");
                _geometryScreen = new Vector2(Screen.width, Screen.height);
                _geometryMoved = WindowMoved(m);
                _geometryHotControl = GUIUtility.hotControl;
                _geometryFrame = Time.frameCount;
            }
            catch { StopGeometryObservation(); }
        }

        private static bool GeometrySettled(object m, Rect rect)
        {
            return _geometryFrame >= 0 && Time.frameCount - _geometryFrame <= 60 &&
                ReferenceEquals(_geometryOwner, m) && rect == _geometryRect &&
                _geometryMoved == WindowMoved(m) &&
                _geometryScreen == new Vector2(Screen.width, Screen.height);
        }

        private static object GeometryState(object m)
        {
            EnsureScrollHook(m);
            if (!ReferenceEquals(_geometryOwner, m))
            {
                StopGeometryObservation();
                _geometryOwner = m;
            }
            var rect = (Rect)Read(m, "SettingWindowRect");
            bool settled = GeometrySettled(m, rect);
            _geometryArmed = true;
            return new { position = new[] { rect.x, rect.y },
                size = new[] { rect.width, rect.height }, screen = new[] { Screen.width, Screen.height },
                moved = WindowMoved(m), fullscreen = (bool)Read(m, "IsWindowFullscreen"),
                settled, repaintFrame = _geometryFrame,
                guiOrigin = settled ? new[] { _geometryOrigin.x, _geometryOrigin.y } : null };
        }

        private static object MoveWindow(object m, float[] position)
        {
            EnsureScrollHook(m);
            if (position == null || position.Length != 2 ||
                position.Any(n => float.IsNaN(n) || float.IsInfinity(n)))
                throw new UiCommandException("invalid_value", "Expected finite two-element window position");
            var before = (Rect)Read(m, "SettingWindowRect");
            if (position[0] < 0 || position[1] < 0 ||
                position[0] + before.width > Screen.width || position[1] + before.height > Screen.height)
                throw new UiCommandException("invalid_value", "Requested window would be outside screen bounds");
            if (!GeometrySettled(m, before) || _geometryHotControl != 0 ||
                ShortcutCaptureField(m).GetValue(null) != null)
                throw new UiCommandException("control_disabled", "Wait for native Repaint and end active UI capture");
            if (Mathf.Abs(before.x - position[0]) < .01f && Mathf.Abs(before.y - position[1]) < .01f)
                return GeometryState(m);
            var moved = Field(m, "_windowWasMoved");
            var tips = Field(m, "_tipsWindowWasMoved");
            if (moved.FieldType != typeof(bool) || tips.FieldType != typeof(bool))
                throw new UiCommandException("unsupported_layout", "Expected native window movement flags");
            bool oldMoved = (bool)moved.GetValue(m), oldTips = (bool)tips.GetValue(m);
            var target = new Rect(position[0], position[1], before.width, before.height);
            // Mirror the native OnGUI branch when GUILayout.Window returns a changed rect.
            // Do not synthesize input or invoke GUI.DragWindow outside its native event.
            try
            {
                moved.SetValue(m, true);
                Write(m, "SettingWindowRect", target);
                tips.SetValue(m, true);
                if ((Rect)Read(m, "SettingWindowRect") != target || !WindowMoved(m) ||
                    (bool)Read(m, "IsWindowFullscreen"))
                    throw new UiCommandException("unexpected_readback", "Native window movement state mismatch");
            }
            catch
            {
                Write(m, "SettingWindowRect", before);
                moved.SetValue(m, oldMoved);
                tips.SetValue(m, oldTips);
                throw;
            }
            _geometryFrame = -1;
            return GeometryState(m);
        }
    }
}
