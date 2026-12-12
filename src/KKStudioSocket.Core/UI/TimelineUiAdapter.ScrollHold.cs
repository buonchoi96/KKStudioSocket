using System.Collections;
using System.Collections.Generic;
using BepInEx;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace KKStudioSocket.UI
{
    internal sealed partial class TimelineUiAdapter
    {
        // Observe the native repeat coroutine, bounding ownership to a small frame budget.
        private sealed class TimelineScrollbarHold
        {
            public BaseUnityPlugin owner;
            public ScrollRect scroll;
            public Scrollbar bar;
            public EventSystem events;
            public PointerEventData pointer;
            public GameObject previousSelection;
            public string axis, reason;
            public float direction, initial, size;
            public bool pending, closeSyncApplied;
            public int requestedFrames, releaseFrame;
            public Coroutine repeat;
            public float? releasedValue;
            public readonly List<float> samples = new List<float>();
            public readonly List<int> frames = new List<int>();
        }
        private static TimelineScrollbarHold activeScrollbarHold;

        private static object ScrollbarHoldState(BaseUnityPlugin owner)
        {
            var h = activeScrollbarHold;
            if (h == null || h.owner != owner) return new { pending = false, reason = "none" };
            return new { pending = h.pending, reason = h.reason, axis = h.axis, direction = h.direction,
                initial = h.initial, size = h.size, requestedFrames = h.requestedFrames, releaseFrame = h.releaseFrame, closeSyncApplied = h.closeSyncApplied, samples = h.samples.ToArray(), frames = h.frames.ToArray(),
                nativePressed = h.bar != null && (bool)ReadField(h.bar, "isPointerDownAndNotDragging"),
                final = h.pending ? (h.bar == null ? (float?)null : h.bar.value) : h.releasedValue };
        }

        private static void EndScrollbarHold(TimelineScrollbarHold h, string reason)
        {
            if (h == null || !h.pending) return;
            try
            {
                if (h.bar != null)
                {
                    ReleaseNativeScrollbarPress(h.bar, h.pointer, h.repeat);
                    h.releasedValue = h.bar.value;
                }
                if (h.scroll != null) h.scroll.StopMovement();
                if (reason == "window_closed" && h.axis == "vertical") SynchronizeVerticalHoldBeforeClose(h);
                if (h.events != null && h.bar != null && h.events.currentSelectedGameObject == h.bar.gameObject && h.previousSelection != h.bar.gameObject)
                    h.events.SetSelectedGameObject(h.previousSelection);
            }
            finally { h.releaseFrame = Time.frameCount; h.reason = reason; h.pending = false; }
        }

        private static void SynchronizeVerticalHoldBeforeClose(TimelineScrollbarHold h)
        {
            // A close in Update can disable the ScrollRect before its LateUpdate
            // dispatches the last native onValueChanged listener. Invoke only the
            // reviewed Timeline listener, and only if its geometry is stale.
            var scroll = GestureScroll(h.owner, "vertical");
            var keys = ReadField(h.owner, "_keyframesContainer") as RectTransform;
            var misc = ReadField(h.owner, "_miscContainer") as RectTransform;
            if (scroll != h.scroll || keys == null || misc == null || scroll.content == null)
                throw new UiCommandException("unsupported_layout", "Expected exact vertical grid binding before close");
            float y = scroll.content.anchoredPosition.y;
            if (Mathf.Abs(keys.anchoredPosition.y-y)<.25f && Mathf.Abs(misc.anchoredPosition.y-y)<.25f) return;
            NativeMethod(h.owner, "ScrollKeyframes", Instance, new[] { typeof(Vector2) }).Invoke(h.owner, new object[] { scroll.normalizedPosition });
            if (Mathf.Abs(keys.anchoredPosition.y-y)>=.25f || Mathf.Abs(misc.anchoredPosition.y-y)>=.25f)
                throw new UiCommandException("unexpected_readback", "Native vertical grid did not synchronize before close");
            h.closeSyncApplied = true;
        }
        private static void ReleaseNativeScrollbarPress(Scrollbar bar, PointerEventData pointer, Coroutine repeat)
        {
            // OnPointerUp clears the flag; the installed iterator otherwise exits at
            // end of frame and can see a new press before it exits. Stop only the
            // coroutine captured from this exact native press, never another owner.
            bar.OnPointerUp(pointer);
            if (repeat != null && ReferenceEquals(ReadField(bar, "m_PointerDownRepeat"), repeat))
                bar.StopCoroutine(repeat);
        }
        private static IEnumerator RunScrollbarHold(TimelineScrollbarHold h)
        {
            string reason = "interrupted";
            try
            {
                h.scroll.StopMovement();
                h.bar.OnPointerDown(h.pointer);
                h.repeat = ReadField(h.bar, "m_PointerDownRepeat") as Coroutine;
                h.samples.Add(h.bar.value); h.frames.Add(Time.frameCount);
                float start = Time.realtimeSinceStartup;
                for (int i = 0; i < h.requestedFrames; i++)
                {
                    yield return null;
                    if (!h.pending) yield break;
                    if (h.owner == null || !h.owner.enabled || h.bar == null || !h.bar.isActiveAndEnabled || !h.bar.IsInteractable() ||
                        h.scroll == null || !h.scroll.isActiveAndEnabled || EventSystem.current != h.events || Playing(h.owner) ||
                        !(bool)ReadStatic(h.owner, "InterfaceVisible") || Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2) ||
                        !(bool)ReadField(h.bar, "isPointerDownAndNotDragging") || Time.realtimeSinceStartup - start > 1f)
                        yield break;
                    h.samples.Add(h.bar.value); h.frames.Add(Time.frameCount);
                }
                reason = "completed";
            }
            finally { EndScrollbarHold(h, reason); }
        }
    }
}
