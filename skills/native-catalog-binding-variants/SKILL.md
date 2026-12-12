---
name: native-catalog-binding-variants
description: Qualify stock ItemList native and KKUS-optimized callback variants through a reversible startup configuration and exact live row/patch evidence.
---

## When to Use

Use when testing or adapting native CharaStudio item catalog bindings that differ depending on the installed KKUS search-list optimization.

## Procedure

1. Audit the installed assembly MVID/hash and ItemList.InitList closure, plus the exact KKUS Harmony Prepare/config gate. The reviewed KKUS 1.15.0.1 gate uses OptimizeStudio and Interface / Add search boxes to Studio.
2. Reuse the nativeAdd catalog and its exact group/category, captured callback owner, row and scene-set confirmation. Request items(option=binding) to compare active, bound, vanilla and optimized row counts and InitList patch inventory against the compact catalog and pagination.
3. For vanilla qualification, run FocusNativeItemVanilla through the sequential runner. The runner verifies the installed KKUS hash and exact true setting, backs up the original config with other state files, changes only this setting before launch, and restores the exact original bytes after process termination. Do not remove a plugin or change live configuration.
4. Verify all active rows use the native closure, zero optimized rows and empty InitList patch inventory. Use the exact native stock cube row and verify model ID, renderer, deletion, and empty tree.
5. Require terminal cleanup, original config SHA256, all preference/cache hashes and FIFO release. Requalify the optimized variant on the restored original configuration before claiming new optimized diagnostic coverage.

## Pitfalls

- A successful catalog response alone does not distinguish native and patched closures.
- Do not infer the KKUS setting from a friendly label without installed IL and exact config evidence. Unknown modules/config layouts fail closed.
- Runtime cache membership is required for the known optimized binding. Do not disable arbitrary Harmony patches or change configuration while another runner owns Studio.
- This is one variant of ItemList, not proof that every asset is safe or that all catalog creation variants are covered.

## Verification

Rev73 Focus1: 2 smoke +34 assertion groups PASS. 86 active/bound/vanilla rows, zero optimized, all InitList patch lists empty; exact pagination, stock cube creation/deletion. 25/25 preference/cache states independently rehashed including original KKUS config, 17 media/130 scenes unchanged, zero diagnostics, closed runtime and FIFO released. Evidence: docs/evidence/single-agent-rev73-item-vanilla-focus1-* and single-agent-rev73-kkus-vanilla-catalog-il.txt / single-agent-rev73-native-itemlist-il.txt. Pinned source reference: IllusionMods/HSPlugins ecff1b4143fd47a20dcd66d0f592965da8a8a336 UsefulStuff.Core/Features/OptimizeNEO.cs.

## Stock asset qualification (Rev79)

Reuse the actual bound catalog and `items(option=provenance)` to compare bounded live row/asset metadata and pagination. For stock geometry, use the existing reviewed Rev67 metadata, exact native IDs and names, manifest, bundle and asset names, plus the local installed bundle SHA256. Derive the game path from the authoritative runner GamePath, never a guessed caller path. Verify one actual new object, model IDs, active renderer, deletion and empty tree per fixture. `KKSTUDIOSOCKET_VERIFY_STOCK_PRIMITIVES=1` with FocusNativeAdd verifies the six extra shapes; Rev79 focus1 passed 39 catalog +2 smoke groups, 24/24 restoration, zero diagnostics. Keep other asset variants in a separate unverified remainder. Evidence: `docs/evidence/single-agent-rev79-stock-primitives-focus1-*` and `single-agent-rev67-guide-drag-focus2-native-option-nested.jsonl`.
## Stock map lifecycle (Rev80)

Use maps(option=provenance) to match exact reviewed local bundle path and SHA256 to a unique enabled native row; compare compact/provenance identities, verify original empty tree/map, load via existing native callback, verify loaded ID, active root, actual renderers and selected row, then clear. Map load/clear may auto-hide the Add panel; explicitly reopen MapList before another catalog query. Rev80 Focus1 failed on this guard and safely restored; Focus2 verified Courtyard 20 and Library 14, 35 catalog +2 smoke groups, 24/24 restoration, zero diagnostics. Record unmatched or already-covered candidates separately. Evidence: `docs/evidence/single-agent-rev80-stock-maps-focus1/2-*`.
## Additional ordinary map slice (Rev84)

For large verified stock inventories, retain all fixtures in the full regression and add a named, explicitly selected slice for new IDs. Require exact expected ID-set equality before the first mutation so a renamed or missing asset cannot silently reduce coverage. Some stock bundles use `studio/map/`, not `map/scene/`; match the full live provenance path and reviewed SHA256 rather than reconstructing the wrong path. Rev84 nine-map slice verified IDs 1/2/3/11/15/21/22/33/34; 44 catalog and 2 smoke groups PASS, 24/24 restoration and zero diagnostics. Evidence `docs/evidence/single-agent-rev84-map-focus1-*`.
## Complete installed map union and ordinary objects (Rev85)

Keep asset coverage distinct from functional matrix coverage. When closing an enumerated map remainder, union exact previously verified IDs from retained evidence and the final focused slices, then assert equality with the complete installed map inventory (excluding None). Rev85 verifies all 42 actual IDs; the final 12 used hash-qualified empty-environment load/clear without characters or cameras. Do not generalize this to map-specific effects or other game builds.

For ordinary assets outside the primitive category, first use bounded read-only category/provenance discovery for explicit Base/Furniture groups and ordinary search terms. Review exact group/category/item ID, label, manifest, bundle path, asset name and installed SHA256 before mutation. Reopen the item panel and reselect group/category for each asset, require an empty tree, reject stale category, verify both returned native object identity and actual enabled renderer via readNode, then delete and verify empty tree. Rev85 six fixtures passed in focus2, 40 catalog +2 smoke groups. All three Rev85 focused runners verified 24/24 restoration and zero diagnostics. Evidence: `docs/evidence/single-agent-rev85-catalog-focus1/2/3-*` (individual prefixes). The generic item remainder stays unverified.
## Bounded inventory and ordinary stock visibility (Rev86)

Use `nativeAdd.itemInventory` to quantify model-only catalog group/category/item counts without opening or enumerating individual assets. Check page order, aggregate totals, exact group/category counts against a live catalog page, invalid group rejection and unchanged selection/tree. Rev86 verified 60 groups, 267 categories and 4003 category-specific IDs (not 4003 qualified assets). For extending leaf visibility, require exact reviewed catalog identities and root leaf guard; verify actual renderer counts in both directions and compare readNode after mutation. Six Base/Furniture fixtures passed 47 catalog +2 smoke groups in focus2. Evidence: `docs/evidence/single-agent-rev86-inventory-focus1-*` and `single-agent-rev86-visibility-focus2-*`.
## Extend exact visibility fixtures (Rev103)

Before adding ordinary catalog visibility fixtures, compare each exact group/category/ID and asset identity to NativeWorkspaceUiAdapter.ReviewedVisibilityItem as well as the prior observed provenance. Extend only the exact KK entries; preserve native root/leaf checks and manifest/bundle/file-name matching. Focus1 demonstrated the guard rejecting a newly created, otherwise valid chair with unsupported_object; the runner completed verified failure cleanup. Focus2 requalified all 12 fixture identities and 12 actual enabled-renderer visibility round trips, 59 catalog and 2 smoke groups PASS, 25/25 independent restoration and zero diagnostics. Evidence: docs/evidence/single-agent-rev103-stock-furniture-focus1/2-* (use the individual prefixes). Extend the existing matrix groups without inflating functional coverage.

## Rev106 - Scene persistence of an exact ordinary stock item

Reuse the native catalog provenance and visibility guard for a separate read-only identity operation on reviewed ordinary root leaf items. Qualify scene persistence without expanding writable asset scope: verify the exact bundle hash and current group/category/row/manifest/fileName, create through the existing native Add callback, save two distinct owned scenes with visibility and transform differences, then use native browser load/import. Read catalog identity after each load and import alongside model/Unity transform and renderer state; verify the original ID remains on import and fixture hashes/cleanup are exact. Rev106 Focus1 verified Rectangular Table (2/12/58, p_koi_stu_table00_00), 27 total groups, independent 25/25 restoration, unchanged 17 media/130 scenes, zero runtime diagnostics. Evidence: docs/evidence/single-agent-rev106-scene-furniture-focus1-*; extend existing scene coverage rather than counting the same lifecycle twice.

## Rev110 - Reuse catalog provenance for Base scene fixtures

For another exact ordinary stock variant, match the existing discovery evidence by group/category/ID, localized label, enabled row, manifest, bundle path and file name before extending the visibility allowlist. Qualify creation/deletion and actual renderer visibility first. Then parameterize the existing scene persistence regression with a mutually exclusive, exact fixture; retain the bundle SHA256 check and independently read identity, transform and renderer visibility after load/import. Rev110 Focus1 passed 77 groups (20 creation and 20 visibility fixtures); Focus2 passed 27 groups for Stone Floor 1 (1/6/656), preserved original ID 0 and imported ID 1. Both restored 25/25 states independently, with 17 media/130 scene hashes unchanged and zero diagnostics. Evidence: docs/evidence/single-agent-rev110-stock-base-focus1-* and single-agent-rev110-base-scene-focus2-*. Extend existing coverage rows rather than adding duplicate functional credit.

## Rev111 - Exact heterogeneous stock selection in a plugin

When an existing plugin supports a generic native selection action but the adapter deliberately restricts item identities, reuse independently qualified catalog provenance and keep the allowlist exact. Verify the installed native action and reject stale selection, overlapping hierarchy and heterogeneous active descendants. Use two different reviewed root assets and an untouched sentinel, read every active descendant layer and native baseline record, test explicit mutation, same-layer toggle, mixed-root rejection and normalization, and restore original layers before deleting owned fixtures. Rev111 verified Stone Floor 1 and Rectangular Table (initial layer 11, one and two active nodes respectively), with independent stock cube unaffected. Focus1 passed 64 groups including 8 heterogeneous and 6 existing multi-cube groups; 25/25 exact restoration, 17 media/130 scene hashes unchanged, zero diagnostics. Evidence: docs/evidence/single-agent-rev111-layer-heterogeneous-focus1-*. Other catalog identities and mixed descendant layers remain unqualified.

## Rev134 - Structural families and complex-renderer scene persistence

Use a read-only discovery pass with exact neutral group/category names and stock provenance, then pin the observed IDs/labels/asset paths in a second test; never create an arbitrary discovered row. Rev134 verified 34 additional stock identities, including 23 from Doors, Stairs, Structures and Dividers. Reuse the creation/deletion and actual renderer visibility checks; Bedroom Shelf 2 (2/15/117, p_koi_stu_tana00a_00) has 30 renderers, not one. Qualify persistence separately with the mutually exclusive complex-shelf fixture: after native load/import, verify exact catalog identity, 30 renderer components, hidden original 0/30 enabled, visible imported item 30/30 enabled, independent transforms and preserved original ID. All three runs restored 25/25 file states, 17 media/130 scene hashes and zero diagnostics. Evidence: docs/evidence/single-agent-rev134-stock-complex-focus1-*, single-agent-rev134-stock-structural-focus2-* and single-agent-rev134-complex-scene-focus3-*. Expand existing coverage evidence; do not inflate functional PASS counts by counting more asset variants as new controls.
