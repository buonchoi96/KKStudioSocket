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
        // Observe the native repeat coroutine, bounding ownership to three frames.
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
            public bool pending;
            public readonly List<float> samples = new List<float>();
            public readonly List<int> frames = new List<int>();
        }
        private static TimelineScrollbarHold activeScrollbarHold;

        private static object ScrollbarHoldState(BaseUnityPlugin owner)
        {
            var h = activeScrollbarHold;
            if (h == null || h.owner != owner) return new { pending = false, reason = "none" };
            return new { pending = h.pending, reason = h.reason, axis = h.axis, direction = h.direction,
                initial = h.initial, size = h.size, samples = h.samples.ToArray(), frames = h.frames.ToArray(),
                nativePressed = h.bar != null && (bool)ReadField(h.bar, "isPointerDownAndNotDragging"),
                final = h.bar == null ? (float?)null : h.bar.value };
        }

        private static void EndScrollbarHold(TimelineScrollbarHold h, string reason)
        {
            if (h == null || !h.pending) return;
            try
            {
                if (h.bar != null) h.bar.OnPointerUp(h.pointer);
                if (h.scroll != null) h.scroll.StopMovement();
                if (h.events != null && h.bar != null && h.events.currentSelectedGameObject == h.bar.gameObject && h.previousSelection != h.bar.gameObject)
                    h.events.SetSelectedGameObject(h.previousSelection);
            }
            finally { h.reason = reason; h.pending = false; }
        }

        private static IEnumerator RunScrollbarHold(TimelineScrollbarHold h)
        {
            string reason = "interrupted";
            try
            {
                h.scroll.StopMovement();
                h.bar.OnPointerDown(h.pointer);
                h.samples.Add(h.bar.value); h.frames.Add(Time.frameCount);
                float start = Time.realtimeSinceStartup;
                for (int i = 0; i < 3; i++)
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
