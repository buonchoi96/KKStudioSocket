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