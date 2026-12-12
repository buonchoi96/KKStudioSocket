using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class TimelineUiAdapter
    {
        private static RectTransform TimelineResizeWindow(object m, out RectTransform root, out RectTransform handle, out IDragHandler drag)
        {
            if (m.GetType().Module.ModuleVersionId != new Guid("78304730-e517-4c2d-897e-20a86b104fd6"))
                throw new UiCommandException("unsupported_version", "Expected reviewed Timeline r2.26.1 resize ABI");
            var canvas = ReadField(m, "_ui") as Canvas;
            var window = ReadField(m, "_timelineWindow") as RectTransform;
            handle = ReadField(m, "_resizeHandle") as RectTransform;
            root = canvas == null ? null : canvas.transform as RectTransform;
            if (root == null || window == null || handle == null || root.Find("Timeline Window") != window || window.Find("Resize Handle") != handle ||
                canvas.renderMode != RenderMode.ScreenSpaceOverlay || canvas.rootCanvas != canvas)
                throw new UiCommandException("unsupported_layout", "Expected reviewed overlay canvas and exact Timeline resize hierarchy");
            if (!window.gameObject.activeInHierarchy || !handle.gameObject.activeInHierarchy)
                throw new UiCommandException("control_disabled", "Timeline resize handle is inactive");
            var handlers = handle.GetComponents<MonoBehaviour>().Where(x => x != null && x.GetType().FullName == "UILib.EventHandlers.DragHandler" && x.GetType().Assembly == m.GetType().Assembly).Take(2).ToArray();
            if (handlers.Length != 1 || !handlers[0].isActiveAndEnabled || !(handlers[0] is IDragHandler))
                throw new UiCommandException("unsupported_layout", "Expected one enabled native resize drag handler");
            var callback = ReadField(handlers[0], "onDrag") as Delegate;
            if (callback == null || callback.GetInvocationList().Length != 1 || !ReferenceEquals(callback.Target, m) ||
                callback.Method != NativeMethod(m, "OnResizeWindow", Instance, new[] { typeof(PointerEventData) }) ||
                ReadField(handlers[0], "onBeginDrag") != null || ReadField(handlers[0], "onEndDrag") != null || ReadField(handlers[0], "onInitializePotentialDrag") != null)
                throw new UiCommandException("unsupported_layout", "Unexpected Timeline resize delegate chain");
            drag = (IDragHandler)handlers[0];
            return window;
        }

        private static float[] GeometryVector(Vector2 v) { return new[] { v.x, v.y }; }

        private static object TimelineWindowGeometry(object m)
        {
            RectTransform root, handle;
            IDragHandler drag;
            var window = TimelineResizeWindow(m, out root, out handle, out drag);
            var horizontal = NativeTimelineScroll(m, "horizontal");
            var vertical = NativeTimelineScroll(m, "vertical");
            return new
            {
                size = GeometryVector(window.sizeDelta), rect = GeometryVector(window.rect.size),
                position = GeometryVector(window.anchoredPosition), canvasSize = GeometryVector(root.rect.size),
                minSize = new[] { 615f, 330f }, maxSize = GeometryVector(root.rect.size * .85f),
                horizontalViewport = GeometryVector(TimelineViewport(horizontal).rect.size),
                verticalViewport = GeometryVector(TimelineViewport(vertical).rect.size)
            };
        }

        private static object ResizeTimelineWindow(object m, UiCommand cmd)
        {
            if (cmd.vector == null || cmd.vector.Length != 2 || cmd.vector.Any(x => float.IsNaN(x) || float.IsInfinity(x)))
                throw new UiCommandException("invalid_value", "Expected finite window width and height");
            RectTransform root, handle;
            IDragHandler drag;
            var window = TimelineResizeWindow(m, out root, out handle, out drag);
            var requested = new Vector2(cmd.vector[0], cmd.vector[1]);
            var max = root.rect.size * .85f;
            if (requested.x < 615f || requested.y < 330f || requested.x > max.x || requested.y > max.y)
                throw new UiCommandException("invalid_value", "Requested size outside native Timeline resize bounds");
            if (Playing(m) || EventSystem.current == null || Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2))
                throw new UiCommandException("control_disabled", "Pause Timeline and release pointer input");
            // The exact native callback converts the screen pointer position to a window-local size.
            var point = RectTransformUtility.WorldToScreenPoint(null, window.TransformPoint(new Vector3(requested.x, requested.y, 0)));
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(window, point, null, out local) || Vector2.Distance(local, requested) > .1f)
                throw new UiCommandException("unsupported_layout", "Cannot resolve exact native resize pointer geometry");
            drag.OnDrag(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = point });
            if (Vector2.Distance(window.sizeDelta, requested) > .25f)
                throw new UiCommandException("unexpected_readback", "Native Timeline resize did not reach requested dimensions");
            return TimelineWindowGeometry(m);
        }
    }
}
