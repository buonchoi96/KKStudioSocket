using System;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class TimelineUiAdapter
    {
        private static ScrollRect NativeTimelineScroll(object m, string axis)
        {
            if (m.GetType().Module.ModuleVersionId != new System.Guid("78304730-e517-4c2d-897e-20a86b104fd6"))
                throw new UiCommandException("unsupported_version", "Expected reviewed Timeline r2.26.1 scroll ABI");
            if (axis != "horizontal" && axis != "vertical")
                throw new UiCommandException("invalid_value", "Expected horizontal or vertical scroll axis");
            var horizontal = axis == "horizontal";
            var canvas = ReadField(m, "_ui") as Canvas;
            var scroll = ReadField(m, horizontal ? "_horizontalScrollView" : "_verticalScrollView") as ScrollRect;
            var path = "Timeline Window/Main Container/Timeline/" + (horizontal ? "Scroll View" : "Interpolables");
            var node = canvas == null ? null : canvas.transform.Find(path);
            if (node == null || scroll == null || node.GetComponent<ScrollRect>() != scroll ||
                scroll.content == null || !(horizontal ? scroll.horizontal : scroll.vertical))
                throw new UiCommandException("unsupported_layout", "Expected exact native Timeline ScrollRect");
            if (!scroll.isActiveAndEnabled)
                throw new UiCommandException("control_disabled", "Native Timeline scroll view is inactive");
            return scroll;
        }

        private static RectTransform TimelineViewport(ScrollRect scroll)
        {
            var view = scroll.viewport != null ? scroll.viewport : scroll.transform as RectTransform;
            if (view == null || !scroll.content.IsChildOf(view))
                throw new UiCommandException("unsupported_layout", "Expected native scroll viewport/content hierarchy");
            return view;
        }

        private static Vector2 NativeTimelineExtent(ScrollRect scroll, RectTransform view)
        {
            var corners = new Vector3[4];
            scroll.content.GetWorldCorners(corners);
            var lo = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var hi = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var corner in corners)
            {
                Vector3 p = view.InverseTransformPoint(corner);
                lo = Vector2.Min(lo, new Vector2(p.x,p.y));
                hi = Vector2.Max(hi, new Vector2(p.x,p.y));
            }
            return hi - lo;
        }

        private static object TimelineScrollState(object m, string axis)
        {
            var scroll = NativeTimelineScroll(m, axis);
            var view = TimelineViewport(scroll);
            bool horizontal = axis == "horizontal";
            Vector2 extent = NativeTimelineExtent(scroll, view);
            Vector2 viewSize = view.rect.size;
            float overflow = horizontal ? extent.x-viewSize.x : extent.y-viewSize.y;
            Vector2 contentPosition = scroll.content.anchoredPosition;
            var keys = ReadField(m, "_keyframesContainer") as RectTransform;
            var misc = ReadField(m, "_miscContainer") as RectTransform;
            if (keys == null || misc == null)
                throw new UiCommandException("unsupported_layout", "Expected native Timeline grid containers");
            return new
            {
                axis, position = horizontal ? scroll.horizontalNormalizedPosition : scroll.verticalNormalizedPosition,
                viewportSize = new[] { viewSize.x, viewSize.y },
                contentSize = new[] { extent.x, extent.y },
                contentPosition = new[] { contentPosition.x, contentPosition.y },
                overflow, scrollable = overflow > 1f,
                keyframesY = keys.anchoredPosition.y, miscY = misc.anchoredPosition.y,
                synced = Mathf.Abs(keys.anchoredPosition.y-contentPosition.y)<.25f &&
                         Mathf.Abs(misc.anchoredPosition.y-contentPosition.y)<.25f,
                velocity = new[] { scroll.velocity.x, scroll.velocity.y }
            };
        }

        private static object SetTimelineScroll(object m, UiCommand cmd)
        {
            if (!cmd.number.HasValue || double.IsNaN(cmd.number.Value) || double.IsInfinity(cmd.number.Value) ||
                cmd.number.Value < 0 || cmd.number.Value > 1)
                throw new UiCommandException("invalid_value", "Expected normalized scroll position 0..1");
            var scroll = NativeTimelineScroll(m, cmd.option);
            var view = TimelineViewport(scroll);
            Vector2 extent = NativeTimelineExtent(scroll,view);
            bool horizontal = cmd.option == "horizontal";
            if (Playing(m) || Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2))
                throw new UiCommandException("control_disabled", "Pause Timeline and release pointer input");
            if ((horizontal ? extent.x-view.rect.width : extent.y-view.rect.height) <= 1f)
                throw new UiCommandException("control_disabled", "Native content does not overflow viewport");
            scroll.StopMovement();
            if (horizontal) scroll.horizontalNormalizedPosition = (float)cmd.number.Value;
            else scroll.verticalNormalizedPosition = (float)cmd.number.Value;
            return TimelineScrollState(m, cmd.option);
        }
    }
}
