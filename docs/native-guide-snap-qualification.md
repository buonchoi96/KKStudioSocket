# Native snap-drag qualification (Rev71 source review)

Decision: ADAPT the already verified GuideDrag native lifecycle rather than implement a separate transform calculator or send OS keyboard input. This is a design qualification only; no snap control is credited yet.

## Installed behavior

The installed GuideMove.AxisMove reads a native V-key predicate; the reviewed StudioKeybinds transpiler replaces it with StudioKeybinds.IsSnap(int) using the configured KeyboardShortcut. Native AxisMove checks the selected axis component of its camera-space vector. The snap branch uses steps 0.01, 0.1, and 1 for OptionSystem.snap rows 0/1/2. It clears the per-handle isSnap flag and uses UniRx.Observable.Timer(50 ms) to re-enable it. The timer callback is observable in the exact installed IL. Non-snap guide movement and speed 1/2 are already runtime verified; those do not establish snap behavior.

## Candidate implementation

- Keep existing exact root stock cube, selection, guide ownership, modal, extra-gizmo idle, physical mouse/snap-key absence, axis/scale and Harmony/module guards. Add explicit snap intent plus observed snap option row, only for GuideMove X/Y/Z axis, not scaling.
- Review the installed configured IsSnap method and the exact patched AxisMove call site. Consider a scoped thread-local Harmony hook only around the existing native OnDrag invocation, with exact method/module identity and one observed predicate call. Never patch UnityEngine.Input globally or mutate keyboard state.
- Respect native isSnap and native 50 ms timer. Read readiness; do not force the flag or synthesize timer progress. End native lifecycle and remove only the owned hook in finally. Unknown patch sets, inlining/ambiguous invocation or missed hook must fail closed.
- Test all three option steps with actual world/model delta, opposite direction, bounded read-only readiness polling, unchanged rotation/scale, no retained guide ownership, and exact option restoration. Validate the actual native step, not a rounded API transform. Keep regular move/scale regression intact.

Evidence: docs/evidence/single-agent-rev67-guide-installed-il.txt; skills/native-guide-drag-compatibility/SKILL.md. Pending implementation and runtime verification.

Rev72 implementation: guideSnapState and snapGuideAxis use the existing exact guide lifecycle, require an observed step row and stock root unit-scale unrotated cube, exact installed StudioKeybinds ABI and native camera projection, scope one transpiler to the single IsSnap call site, require native ready flag consumption and one call, restore original patch inventory. Focus1 verified all three X-axis steps, inverse movement, regular move/scale and normal movement after hook removal, terminal cleanup. Focus2 extends test to all nine axis/step combinations. Source evidence: single-agent-rev72-guide-snap-il.txt.

Focus2 terminal verified all nine axis/step combinations, both directions, camera and model/world restoration, native timer, one scoped predicate call and original patch inventory. Actual deltas at rotated camera: X positive, Y positive, Z negative, exact magnitudes 0.01/0.1/1. 2 smoke +42 groups, 24/24 rehash, unchanged media/scenes, zero diagnostics and FIFO release. Evidence single-agent-rev72-guide-snap-focus2-*.
