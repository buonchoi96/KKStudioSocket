---
name: studio-fk-item-provenance
description: Verify native item FK renderer preferences using an exact reviewed installed zipmod fixture and Sideloader source-slot resolution.
---

## When to Use

A native FK item downstream test requires a disposable item with known catalog and bone provenance. Do not use an arbitrary item, user scene, or unstable resolved local slot.

## Procedure

1. Inspect the existing nativeOption fkItemCatalog response and local zipmod manifest, item/bone CSV rows, archive SHA256 and bundle SHA256. Check that the reviewed fixture is present exactly once.
2. Use fkItemCatalog with option resolvedProvenance. The installed audited Sideloader resolver maps the live localSlot to GUID and original slot. Validate exact catalog name, group/category, bundle/file and bone count separately; resolver Group/Category may be zero even for a nonzero native catalog group/category.
3. Create only the reviewed fixture through nativeAdd discovery, exact catalog identity and empty disposable scene confirmation. Read native FK guide state, including actual normal/highlight/material/emission values.
4. Use the exact item FK palette token and change the preference to a distinct RGB value, verify all guide material readbacks and then restore original RGB, close palette, delete fixture and verify an empty scene. Run the regression with KKSTUDIOSOCKET_VERIFY_FK_ITEM=1 and KKSTUDIOSOCKET_FK_ITEM_GAME_PATH set to the target game; use the sequential focused native Option runner.
5. Promote coverage only after terminal test success, zero diagnostics, exact preference/cache restoration, no live runtime/listener and released FIFO.

## Pitfalls

- Focus1 failed before creation because resolver group/category were incorrectly equated with catalog group/category. Keep the two namespaces separate.
- Runtime resolved item IDs change between launches. Never hard-code the observed local slot.
- Full and focused runners derive the FK fixture game root from the authoritative resolved GamePath when KKSTUDIOSOCKET_VERIFY_FK_ITEM=1. A direct Python invocation requires KKSTUDIOSOCKET_FK_ITEM_GAME_PATH explicitly. Do not rely on a stale inherited game root or silently skip an enabled fixture. Rev74 expanded-full1 failed on the missing variable; Rev75 expanded-full1 passed the native-option-nested script with the variable absent in its caller.
- Bone IDs may all be -1 for item guides; do not use these as unique row identifiers. The current renderer evidence is for the exact three-bone reviewed fixture, not arbitrary objects or unique bone control.
- A third-party fixture is not a stock fixture. Record exact archive provenance and do not redistribute its binary.

## Verification

Rev68 Focus2: exact makotoyuki90.kk_fantasy_map_pack_5 original slot 3185, three guides, observed material and emission color changes and restoration; 30 Option groups and 2 smoke PASS, 24/24 exact restored states, 17 media/130 scenes unchanged, zero matched errors and released FIFO. See docs/evidence/single-agent-rev68-fk-item-focus2-native-option-nested.jsonl and companion runner/cache logs.
