---
name: native-unity-event-invocation
description: Control serialized Unity UI through its verified native UnityEvent when a button GameObject is inactive but its existing event remains callable. Use for Unity/BepInEx UI adapters that must distinguish hidden controls from callable native events.
---

# Native Unity Event Invocation

## When to Use

Use only when a game UI adapter must control a serialized Unity control whose GameObject is inactive in the current hierarchy, but source and runtime evidence show that its native UnityEvent remains registered and callable. This is not a workaround for a missing control or an arbitrary method invocation.

## Procedure

1. Resolve the exact active owner component and serialized control from the native UI hierarchy. Verify object identity and the control's source-defined event binding.
2. Report physical UI availability separately from API event availability:
   - enabled: the control is active in the hierarchy and interactable.
   - apiEnabled: the existing native event is present and its control is interactable.
   - buttonActive: the control GameObject is active in the hierarchy.
3. Before invoking, require a non-null control, IsInteractable(), and a non-null native event. Invoke only that existing event (for example, Button.onClick.Invoke()); do not synthesize mouse input or reflectively call an unrelated callback.
4. Read back the source-defined model and actual UI state. Test both transitions (current state to opposite state, then restore) because a one-way success does not prove round-trip behavior.
5. Restore the initial state in finally and verify no unrelated scene, preference, or plugin state changed.

## Pitfalls

- An inactive GameObject is not mouse-clickable. An API-callable UnityEvent does not prove physical UI availability; preserve that distinction in state and documentation.
- IsInteractable() alone does not prove the GameObject is active. Conversely, activeInHierarchy == false does not prove an already-registered UnityEvent cannot be invoked programmatically.
- Do not invoke events when the source binding is unknown, the event is null, or the control is non-interactable.
- Never promote coverage from a successful command response alone. Require actual state readback, both transition directions, terminal regression cleanup, and zero runtime diagnostics.

## Verification

Require a Release build/deploy and a focused runtime test that:
- confirms the exact native owner/control binding;
- observes the inactive header state separately from API event availability;
- collapses and re-expands the real section root and verifies activeSelf plus activeInHierarchy after each event;
- restores preferences/cache files exactly and confirms user media/scenes remain unchanged;
- exits with no test stderr, matched runtime/Unity errors, live Studio process, listener, or FIFO owner.

Verified example: docs/evidence/single-agent-rev76-option-section-focus5-native-option-nested.jsonl. The OptionCtrl.CommonInfo source in the inspected A-Scripts revision registers the existing Button.onClick listener in Init() and toggles the section root through its native active property.
## Persistent integer panel events and absent bindings (Rev80)

For a hidden native panel button, require the active exact owner, interactability, a single persistent listener targeting that owner and method, non-Off call state, exact Int argument matching the live row, and no extra runtime listeners. Preserve physical enabled separately from API availability. Verify native selection, panel visibility and restoration. ENV proved this path (20 Sound +13 Config Audio +2 smoke groups, zero errors); its empty catalog cannot prove playback. Conversely, a source callback with no apparent field/binding should be investigated with an explicit read-only loaded-scene Toggle/Button inventory, including inactive objects and persistent/runtime event targets. In Rev80 the selected MPRouteCtrl scan found 729 toggles/1110 buttons, known Loop/Line/AddPoint/Color bindings but zero OnValueChangedPlay bindings. Do not infer absence across all event types or force a missing UI control. Evidence: `docs/evidence/single-agent-rev80-sound-env-focus1-*` and `single-agent-rev80-route-binding-focus1-*`.

## Hidden registration Close (Rev81)

For Pose Registration, the installed PauseRegistrationList.OnClickClose IL sets its own GameObject inactive. The hidden button remains interactable. Verify the exact active owner, a single runtime InvokableCall and single delegate with exact declaring type/name/signature, no persistent listeners, reviewed module MVID and no Harmony patches. Invoke the existing event only. Observe physical enabled=false, active=false, interactable=true, apiEnabled=true; require actual window closure and subsequent window_closed rejection. Both stock fixtures passed within 120 registration +2 smoke groups, 24/24 restoration and zero diagnostics. Evidence: `docs/evidence/single-agent-rev81-registration-close-focus1-*`.

## No-op render and missing listener diagnostics (Rev82)

Before treating a source-mapped visual toggle as functional, inspect its exact installed callback and downstream renderer setter, verify module MVID and Harmony patch inventory, and inspect persistent/runtime event bindings of the actual toggle. A callback that writes SceneInfo but calls a ret-only setter is not a verified render operation. Expose UI/model divergence and capability reason read-only; keep mutation disabled and assert rejection leaves the entire diagnostic unchanged. Rev82 `nativeSystem.diagnosticToggles` verified both hidden Face Normal/Shadow toggles, zero direct listeners, single-ret render setters, and guarded rejection. Native System 54 + Advanced 16 + smoke 2 groups PASS, no functional PASS credit for the no-op controls. Evidence: `docs/evidence/single-agent-rev82-native-callback-audit.json` and `single-agent-rev82-system-noop-focus1-*`.
## Direct owner binding inventory (Rev83)

For a suspected direct button that is not exposed by an allowlisted native adapter, use a separate opt-in read-only loaded-scene Button scan. Require the exact active owner and matching native tree controller, include inactive objects, inspect persistent targets/methods and runtime invocation delegates, and report only matches for that exact owner. Reconcile known direct controls by instance ID and exact method before accepting absence of another binding in the scanned scope. Rev83 `nativeAdd.directBindingInventory` found 1417 buttons, 9 direct WorkspaceCtrl listeners and zero light-named listeners; Folder/Camera/Route creation passed in the same focused runners. Do not infer absence of all indirect closures or other control types. A diagnostic test passing does not qualify a nonexistent action. Evidence `docs/evidence/single-agent-rev83-map-direct-focus1/2-native-add-catalog.jsonl` (individual focus prefixes).
## Reviewed ordinary accessory visibility (Rev87)

Use a fixture-only read-only catalog query to resolve an ordinary accessory identity before constructing a runner-owned card. Require exact reviewed bundle SHA256, catalog category/ID, name, asset, manifest and attachment parent; use an empty slot on the stock preset and independently deserialize the generated metadata. The native Status control is a pair of buttons, each with two exact captured listener delegates (callback + selection update). Require the exact character controller/selection, active section, item identity, previous model flag, both exact bindings and no extra runtime/persistent listeners. Invoke the native UnityEvent, validate all model flags and selected button, then independently poll actual accessory renderers because native rendering may settle a frame later. Rev87 Square Glasses slot 0 hides 2/2 renderers and restores 2/2, rejects stale keys/previous states, and preserves all user files. Focus3 27 character-status +2 smoke groups PASS, 24/24 restoration. No generalization to unqualified slots or assets. Evidence: `docs/evidence/single-agent-rev87-eyewear-focus3-*`.

For a source-mapped sound panel with absent stock assets, compare the exact native model dictionary IDs to UI node IDs, resolved/enabled counts and binding state. Rev87 `nativeSound.catalogAvailability` confirms BGM 30/30 and ENV 0/0 with actual Play/Stop bindings; empty ENV play/select rejection leaves state unchanged. Do not create an invented ENV asset or count guard-only checks as playback PASS. Evidence `docs/evidence/single-agent-rev87-sound-availability-focus1-*`.
## Native UI row versus legal model state (Rev88)

Do not assume a button index is the persisted state. Installed ChaControl.SetClothesState(slot,state,true) advances to the next valid value modulo four; StateButtonInfo.set_select clamps the actual state to the visible button range. For exact reviewed stock sock assets in slot 6, discover legal states using IsClothesStateType, require two legal states beginning at zero and verify the current flag and selected row separately. Rev88 two stock fixtures have legal states [0,3], so UI row 1 hides one renderer with model state 3; UI row 0 restores model state 0 and the renderer. Require the exact dual callback/update listeners, live item key, prior model state and unchanged non-target flags. Never generalize to other clothing slots or assets. A failed initial 0/1 assumption and a subsequent test variable shadowing bug were both corrected; focus5 passed 32 Character Status +2 smoke groups and restored 24/24 states. Use distinct expected_sock and expected card filename variables. Evidence `docs/evidence/single-agent-rev88-socks-mutation-focus3/4/5-*` (individual prefixes).
## Rev99 - Dropdown clone, gesture-local origin and external folder readback

Unity Dropdown.Show creates a live Dropdown List clone; do not change the inactive template. Resolve the exact clone component, InputField and content, apply only a reviewed fixture filter, count actual active row objects, and restore via the native Clear button and Hide. If the native filter persists an empty key, preserve its original absence. Reject unrelated persisted terms. Rev99 exact fixture filter 15 -> 1 -> 15 active rows.

When an exact native MovableWindow drag reads Input.mousePosition instead of PointerEventData.position, invoke native pointer-down/drag/up and change only its cached gesture origin to represent a bounded delta. Always release the native gesture in finally, verify original camera-control delegate identity and actual RectTransform displacement, and restore position. Rev99 verified [620.8,378] -> [655.8,354] -> [620.8,378].

A native Folder callback response does not establish OS navigation. Verify actual Explorer directory through independent Shell.Application.Windows, starting with zero Explorer windows, matching exact fixture path, and close only the newly opened exact fixture. Pass the runner fixture path explicitly to the shell subprocess: the runner restores process environment after starting Studio, so later Python children may not inherit it. Rev99 focus5 exposed this mismatch; exact native path was independently verified and its owned window closed, then focus6 verified both open and cleanup. Evidence: single-agent-rev99-bettersceneloader-header-focus1 and save-folder-focus6 JSONL, four failed runs retained with recovery evidence.
## Rev100 - Distinguish native track model interpolation from actual transform effects

For supported Timeline root transform editor actions, create disposable stock Cube and Folder fixtures with independently known endpoints. Exercise presets, native curve clipboard and invert, interior point time/value/tangents/removal, current value/time capture, and collision rejection. Compare independently calculated cubic Hermite factors against live guide transform and ChangeAmount readback. Use a single-axis rotation fixture for unambiguous quaternion interpolation.

Do not infer a geometric effect solely from ChangeAmount. Installed AddObjectFolder.Load explicitly invokes set_enableScale(false); GuideObject.CalcScale has native parent/nonconnect guards. Rev100 focus1 observed Folder modelScale [2,3,4] while actual localScale remained identity. Keep the native control disabled and qualify Folder scale only as model interpolation, with explicit observed identity at the midpoint. Final focus2 verified 19 root-editor groups and 72 groups across the focused Timeline suite, 37/37 restoration, zero matched errors. Evidence: single-agent-rev100-timeline-root-focus1/2 and single-agent-rev100-folder-scale-abi.json.
## Rev116 - Native normalized ScrollRect movement and synchronized geometry

When qualifying scroll controls with independent horizontal and vertical native ScrollRects, resolve the exact reviewed plugin MVID, owner fields and hierarchy, then require an active enabled axis and actual content overflow. Measure world corners transformed into viewport coordinates rather than relying on nominal content rect width (scaled Timeline content differs). Pause playback, reject active pointer input and nonfinite/out-of-range positions, stop native inertia and set normalized position on the exact ScrollRect. Use independent anchored-position readback after settling; for Timeline vertical scroll verify keyframe and miscellaneous containers synchronize through native listeners. Exercise forward/reverse movement and restore fixture state. Rev116 focus2 and focus3 each passed six scroll groups: horizontal overflow 955, position 0.2 to 0.8, X -191 to -764; vertical overflow 554, position 0.8 to 0.2, Y 110.8 to 443.2 with both native containers in sync. Evidence: `docs/evidence/single-agent-rev116-timeline-scroll-abi.json` and `single-agent-rev116-timeline-scroll-focus2/3-timeline-scroll.jsonl` (individual prefixes). This does not qualify native resize or physical scrollbar dragging.

## Rev117 - Native resize pointer geometry and layout readback

For a reviewed Unity resize handle whose native DragHandler converts PointerEventData.position to local window dimensions, resolve the exact owner, canvas, handle hierarchy and single active delegate. Verify the installed method/handler ABI and that begin/end/initialize callbacks are absent before invoking IDragHandler.OnDrag directly. Require the reviewed overlay canvas, finite dimensions inside native bounds, paused playback and no active pointer input. Convert the requested local size to a screen point with RectTransformUtility.WorldToScreenPoint, independently round-trip the conversion before dispatch, and compare actual sizeDelta and rect after layout settles. Verify viewport dimensions and unchanged window position, then reverse the operation and restore the original window state. Rev117 Timeline r2.26.1 (exact MVID) resized 1200x330 to 1240x370 and restored it; horizontal viewport 845x298 to 885x338 and vertical height 278 to 318, with unchanged anchor [490,110]. Four focused resize groups and six scroll groups passed. Evidence: `docs/evidence/single-agent-rev117-timeline-resize-abi.json` and `single-agent-rev117-timeline-resize-focus2-*`. Do not infer support for camera/world-space canvases, unrelated callbacks, physical scrollbar drag, or unreviewed versions.
