using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class TimelineUiAdapter
    {
        private static ScrollRect GestureScroll(object m, string axis)
        {
            var scroll = NativeTimelineScroll(m, axis);
            var canvas = ReadField(m, "_ui") as Canvas;
            if (typeof(ScrollRect).Module.ModuleVersionId != new Guid("42398179-8a84-4b21-8c31-bc1dba2ecaec") ||
                scroll.GetType() != typeof(ScrollRect) || canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay || canvas.rootCanvas != canvas)
                throw new UiCommandException("unsupported_layout", "Expected reviewed native overlay ScrollRect ABI");
            return scroll;
        }

        private static Scrollbar GestureBar(ScrollRect scroll, bool horizontal)
        {
            return horizontal ? scroll.horizontalScrollbar : scroll.verticalScrollbar;
        }

        private static string GesturePath(Transform node)
        {
            if (node == null) return null;
            return node.parent == null ? node.name : GesturePath(node.parent) + "/" + node.name;
        }

        private static object TimelineGestureState(object m, string axis)
        {
            var scroll = GestureScroll(m, axis);
            var bar = GestureBar(scroll, axis == "horizontal");
            return new { scroll = TimelineScrollState(m, axis), dragging = (bool)ReadField(scroll, "m_Dragging"),
                horizontal = scroll.horizontal, vertical = scroll.vertical,
                sensitivity = scroll.scrollSensitivity, scrollbarBound = bar != null,
                scrollbarActive = bar != null && bar.isActiveAndEnabled && bar.IsInteractable(),
                scrollbarValue = bar == null ? (float?)null : bar.value,
                scrollbarSize = bar == null ? (float?)null : bar.size,
                scrollbarDirection = bar == null ? null : bar.direction.ToString(),
                scrollbarPressed = bar != null && (bool)ReadField(bar, "isPointerDownAndNotDragging"),
                scrollbarContainerSize = bar == null || ReadField(bar,"m_ContainerRect") == null ? null : GeometryVector(((RectTransform)ReadField(bar,"m_ContainerRect")).rect.size),
                scrollbarPath = bar == null ? null : GesturePath(bar.transform),
                handlePath = bar == null ? null : GesturePath(bar.handleRect),
                containerPath = bar == null ? null : GesturePath(ReadField(bar, "m_ContainerRect") as RectTransform) };
        }

        private static Vector2 ScreenGesturePoint(RectTransform rect, Vector2 local)
        {
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(new Vector3(local.x, local.y, 0)));
            Vector2 check;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, point, null, out check) || Vector2.Distance(check, local) > .1f)
                throw new UiCommandException("unsupported_layout", "Native gesture coordinate round-trip failed");
            return point;
        }

        private static object PressTimelineScrollbarTrack(BepInEx.BaseUnityPlugin m, UiCommand cmd)
        {
            var scroll = GestureScroll(m, cmd.option);
            bool horizontal = cmd.option == "horizontal";
            var es = EventSystem.current;
            if (Playing(m) || es == null || Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2) || (bool)ReadField(scroll, "m_Dragging"))
                throw new UiCommandException("control_disabled", "Pause Timeline and release pointer input");
            if (!cmd.number.HasValue || (cmd.number.Value != -1 && cmd.number.Value != 1))
                throw new UiCommandException("invalid_value", "Expected page direction -1 or 1");
            var position = horizontal ? scroll.horizontalNormalizedPosition : scroll.verticalNormalizedPosition;
            var view = TimelineViewport(scroll);
            var extent = NativeTimelineExtent(scroll, view);
            var overflow = horizontal ? extent.x - view.rect.width : extent.y - view.rect.height;
            var bar = GestureBar(scroll, horizontal);
            if (overflow <= 1f || bar == null || bar.GetType() != typeof(Scrollbar) || !bar.isActiveAndEnabled || !bar.IsInteractable() || bar.numberOfSteps != 0 || Mathf.Abs(bar.value-position) > .025f || bar.size <= .01f || bar.size >= .95f || (bool)ReadField(bar, "isPointerDownAndNotDragging"))
                throw new UiCommandException("control_disabled", "Expected idle continuous native bound scrollbar with overflow");
            var canvas = (Canvas)ReadField(m, "_ui");
            var nativeBar = canvas.transform.Find("Timeline Window/Main Container/Scrollbar " + (horizontal ? "Horizontal" : "Vertical"));
            var handle = bar.handleRect;
            var container = ReadField(bar, "m_ContainerRect") as RectTransform;
            if (nativeBar == null || nativeBar.GetComponent<Scrollbar>() != bar || container == null || container != nativeBar.Find("Sliding Area") || handle == null || handle != container.Find("Handle") || bar.direction != (horizontal ? Scrollbar.Direction.LeftToRight : Scrollbar.Direction.BottomToTop))
                throw new UiCommandException("unsupported_layout", "Expected reviewed native page-click binding");
            float direction = (float)cmd.number.Value;
            float expected = Mathf.Clamp01(position + direction * bar.size);
            if (Mathf.Abs(expected - position) < .015f)
                throw new UiCommandException("control_disabled", "Native scrollbar is already at requested edge");
            var rect = container.rect;
            var local = (Vector2)container.InverseTransformPoint(handle.TransformPoint(handle.rect.center));
            if (horizontal) local.x = Mathf.Lerp(rect.xMin, rect.xMax, direction > 0 ? .98f : .02f);
            else local.y = Mathf.Lerp(rect.yMin, rect.yMax, direction > 0 ? .98f : .02f);
            var point = ScreenGesturePoint(container, local);
            Vector2 handleLocal;
            if (!RectTransformUtility.RectangleContainsScreenPoint(nativeBar as RectTransform, point, null) || RectTransformUtility.RectangleContainsScreenPoint(handle, point, null) || !RectTransformUtility.ScreenPointToLocalPointInRectangle(handle, point, null, out handleLocal) || (horizontal ? handleLocal.x : handleLocal.y) * direction <= 0)
                throw new UiCommandException("control_disabled", "No exposed native track at requested side");
            var selected = es.currentSelectedGameObject;
            var ev = new PointerEventData(es) { button = PointerEventData.InputButton.Left, position = point };
            if (cmd.action == "holdScrollbarTrack")
            {
                int frames = cmd.holdFrames ?? 3;
                if (frames < 3 || frames > 12) throw new UiCommandException("invalid_value", "Expected holdFrames 3..12");
                var hold = new TimelineScrollbarHold { owner = m, scroll = scroll, bar = bar, events = es,
                    pointer = ev, previousSelection = selected, axis = cmd.option, direction = direction, initial = position,
                    size = bar.size, requestedFrames = frames, pending = true, reason = "holding" };
                activeScrollbarHold = hold;
                m.StartCoroutine(RunScrollbarHold(hold));
                return ScrollbarHoldState(m);
            }
            scroll.StopMovement();
            Coroutine repeat = null;
            try { bar.OnPointerDown(ev); repeat = ReadField(bar, "m_PointerDownRepeat") as Coroutine; }
            finally
            {
                ReleaseNativeScrollbarPress(bar, ev, repeat);
                scroll.StopMovement();
                if (es.currentSelectedGameObject == bar.gameObject && selected != bar.gameObject) es.SetSelectedGameObject(selected);
            }
            float actual = horizontal ? scroll.horizontalNormalizedPosition : scroll.verticalNormalizedPosition;
            if ((bool)ReadField(bar, "isPointerDownAndNotDragging") || Mathf.Abs(actual-expected) > .035f)
                throw new UiCommandException("unexpected_readback", "Native page press did not release or move by one handle size");
            return TimelineGestureState(m, cmd.option);
        }
        private static object TimelineGesture(object m, UiCommand cmd)
        {
            var scroll = GestureScroll(m, cmd.option);
            bool horizontal = cmd.option == "horizontal";
            var view = TimelineViewport(scroll);
            var extent = NativeTimelineExtent(scroll, view);
            float overflow = horizontal ? extent.x-view.rect.width : extent.y-view.rect.height;
            float position = horizontal ? scroll.horizontalNormalizedPosition : scroll.verticalNormalizedPosition;
            if (Playing(m) || EventSystem.current == null || Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2) || (bool)ReadField(scroll, "m_Dragging"))
                throw new UiCommandException("control_disabled", "Pause Timeline and release native pointer gesture");
            if (!cmd.number.HasValue || double.IsNaN(cmd.number.Value) || double.IsInfinity(cmd.number.Value))
                throw new UiCommandException("invalid_value", "Expected finite native gesture parameter");
            if (overflow <= 1f)
                throw new UiCommandException("control_disabled", "Native content does not overflow viewport");
            var desired = (float)cmd.number.Value;
            if (cmd.action == "scrollWheel")
            {
                if (Mathf.Abs(desired) > 3f || Mathf.Abs(desired) < .1f || position < .05f || position > .95f)
                    throw new UiCommandException("invalid_value", "Expected bounded wheel delta with interior scroll position");
                scroll.StopMovement();
                var ev = new PointerEventData(EventSystem.current) { position = ScreenGesturePoint(view, view.rect.center), scrollDelta = horizontal ? new Vector2(desired,0) : new Vector2(0,desired) };
                scroll.OnScroll(ev);
                scroll.StopMovement();
            }
            else
            {
                if (desired < .05f || desired > .95f || position < .04f || position > .96f || Mathf.Abs(desired-position) < .015f || Mathf.Abs(desired-position) > .3f)
                    throw new UiCommandException("invalid_value", "Expected bounded nonzero interior scroll gesture");
                if (cmd.action == "dragScrollContent")
                {
                    float delta = -1f * (desired-position)*overflow;
                    var begin = view.rect.center;
                    var end = begin + (horizontal ? new Vector2(delta,0) : new Vector2(0,delta));
                    if (!view.rect.Contains(end)) throw new UiCommandException("invalid_value", "Gesture would leave native viewport");
                    var ev = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = ScreenGesturePoint(view, begin) };
                    var target = ScreenGesturePoint(view, end);
                    scroll.StopMovement();
                    scroll.OnInitializePotentialDrag(ev);
                    scroll.OnBeginDrag(ev);
                    try
                    {
                        if (!(bool)ReadField(scroll, "m_Dragging")) throw new UiCommandException("unexpected_readback", "Native ScrollRect did not begin drag");
                        ev.delta = target-ev.position; ev.position = target;
                        scroll.OnDrag(ev);
                    }
                    finally { scroll.OnEndDrag(ev); scroll.StopMovement(); }
                    if ((bool)ReadField(scroll, "m_Dragging")) throw new UiCommandException("unexpected_readback", "Native ScrollRect drag remained active");
                }
                else if (cmd.action == "dragScrollbar")
                {
                    var bar = GestureBar(scroll, horizontal);
                    if (bar == null || bar.GetType() != typeof(Scrollbar) || !bar.isActiveAndEnabled || !bar.IsInteractable() || bar.numberOfSteps != 0 || Mathf.Abs(bar.value-position) > .025f)
                        throw new UiCommandException("control_disabled", "Expected active continuous native bound scrollbar");
                    var handle = bar.handleRect;
                    var container = ReadField(bar, "m_ContainerRect") as RectTransform;
                    if (handle == null || container == null || handle.parent != container || (container != bar.transform && !container.IsChildOf(bar.transform)) || !bar.transform.IsChildOf(((Canvas)ReadField(m, "_ui")).transform.Find("Timeline Window/Main Container")))
                        throw new UiCommandException("unsupported_layout", "Expected native scrollbar handle/container hierarchy: " + GesturePath(bar.transform) + " | " + GesturePath(handle) + " | " + GesturePath(container));
                    var direction = bar.direction;
                    bool reverse = direction == Scrollbar.Direction.RightToLeft || direction == Scrollbar.Direction.TopToBottom;
                    if (horizontal != (direction == Scrollbar.Direction.LeftToRight || direction == Scrollbar.Direction.RightToLeft))
                        throw new UiCommandException("unsupported_layout", "Native scrollbar direction differs from scroll axis");
                    if ((bool)ReadField(bar,"isPointerDownAndNotDragging")) throw new UiCommandException("control_disabled", "Native scrollbar pointer is already active");
                    float travel = (horizontal ? container.rect.width : container.rect.height)*(1f-bar.size);
                    if (travel <= 1f) throw new UiCommandException("control_disabled", "Native scrollbar has no handle travel");
                    var begin = (Vector2)container.InverseTransformPoint(handle.TransformPoint(handle.rect.center));
                    float delta = (desired-bar.value)*travel*(reverse ? -1 : 1);
                    var end = begin + (horizontal ? new Vector2(delta,0) : new Vector2(0,delta));
                    // Unity UpdateDrag consumes only the active axis. The handle may extend
                    // beyond a zero-sized orthogonal Sliding Area, so validate the axis
                    // bounds and independently hit-test the handle center below.
                    var rect = container.rect;
                    float lo = horizontal ? rect.xMin : rect.yMin;
                    float hi = horizontal ? rect.xMax : rect.yMax;
                    float from = horizontal ? begin.x : begin.y;
                    float to = horizontal ? end.x : end.y;
                    if (from < lo || from > hi || to < lo || to > hi)
                        throw new UiCommandException("invalid_value", "Gesture would leave native scrollbar axis: " + from + " -> " + to + " in [" + lo + "," + hi + "]");
                    var start = ScreenGesturePoint(container,begin);
                    var target = ScreenGesturePoint(container,end);
                    if (!RectTransformUtility.RectangleContainsScreenPoint(handle,start,null)) throw new UiCommandException("unsupported_layout", "Expected native handle center hit");
                    var ev = new PointerEventData(EventSystem.current) {button=PointerEventData.InputButton.Left,position=start};
                    scroll.StopMovement();
                    bar.OnBeginDrag(ev);
                    try { ev.delta=target-start;ev.position=target;bar.OnDrag(ev); }
                    finally { bar.OnPointerUp(ev);scroll.StopMovement(); }
                }
                else throw new UiCommandException("unknown_action", "Unknown Timeline gesture");
                var actual=horizontal?scroll.horizontalNormalizedPosition:scroll.verticalNormalizedPosition;
                if (Mathf.Abs(actual-desired)>.035f) throw new UiCommandException("unexpected_readback", "Native drag did not reach requested normalized position");
            }
            return TimelineGestureState(m,cmd.option);
        }
    }
}
