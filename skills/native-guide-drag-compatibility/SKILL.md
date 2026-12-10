---
name: native-guide-drag-compatibility
description: Verify bounded native CharaStudio guide drag through WebSocket with installed Harmony patches, readiness polling, and actual transform restoration.
---

## When to Use

Use when implementing or testing native Option manipulation speed, mode changes, or axis drag on the reviewed stock root cube. Do not generalize to other object types, arbitrary patch sets, or physical mouse simulation.

## Procedure

1. Inspect the exact installed managed modules, native guide callbacks, Harmony owners and patch signatures. Compare against the recorded IL/module IDs in docs/evidence/single-agent-rev67-guide-installed-il.txt and the current NativeOptionUiAdapter.GuideDrag.cs. Reject unknown patches rather than disabling them.
2. Require the exact selected root fixture and guide ownership; observe idle extra-gizmo/snap state and actual native handles. Call guideDragContext and guideDragAbi through nativeOption. Change mode through setGuideMode with the observed current mode.
3. Poll guideDragContext read-only at 100 ms intervals, bounded to 20 attempts, until the requested bound axis handle is interactable. Do not equate catalog scaleEnabled with component/hierarchy/collider readiness or force-enable handles.
4. Set the actual speed through the native Option control, then issue dragGuideAxis with the observed speed, exact object ID and row, and bounded vector. Compare actual world-position or local-scale delta against the returned model delta. Reverse the vector and verify restoration.
5. Run the focused regression through scripts/Invoke-UiRegression.ps1 with FocusNativeOptionNested and KKSTUDIOSOCKET_VERIFY_GUIDE_DRAG=1; verify cleanup and update coverage only from a successful terminal run.

## Pitfalls

- Mode readback can change before handle interactability. Rev67 Focus1 and Focus2 failed on immediate scale-handle assumptions; Focus3 bounded polling resolved the failure.
- A catalog-enabled handle can still be inactive. An expected control_disabled response proves only the guard, not positive movement or scaling.
- StudioKeybinds may configure snap; check the actual installed snap state. Do not claim snap coverage from ordinary drag.
- A successful API response or partial test output is not a terminal regression pass. Preserve failed-run evidence and FIFO ownership rules.

## Verification

Rev67 Focus3 recorded 2 smoke and 31 Option assertion groups, X translation and scaling deltas approximately -0.04/-0.08 at speeds 1/2, inverse restoration, 24/24 exact preference/cache states, unchanged 17 media/130 scenes, zero stderr and runtime errors, closed Studio and free FIFO. See docs/evidence/single-agent-rev67-guide-drag-focus3-native-option-nested.jsonl and the companion runner.out and cache-restoration.csv. Only speed:move and speed:scale are promoted by this evidence; snap and other fixture scopes remain unverified.
