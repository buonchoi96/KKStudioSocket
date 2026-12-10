---
name: native-map-mob-color
description: Qualify installed native map identities and verify mob RGBA updates against independently calibrated Unity material property blocks.
---

## When to Use

Use for KK native map catalog variants with actual MapMobGroup renderers, or a native SetColor/GetVector color-space readback discrepancy.

## Procedure

1. Inspect the installed Map.Reserve and ReflectMobColor IL. IDs 38 and 39 collect MapMobGroup renderers; ID 23 handles pool_mob options only.
2. Discover maps with option=provenance and verify the exact live ID, name, asset and bundle path against locally hashed ordinary stock bundles. Never infer identity from a map ID or a filename alone.
3. Run FocusNativeMapMob through the sequential regression runner in a disposable empty scene. Verify actual loaded ID, root, active renderers and nonempty mob renderer list.
4. Invoke the existing exact native Config palette route. Compare requested RGBA against model and swatch; independently calculate expected renderer representation with an isolated MaterialPropertyBlock.SetColor/GetVector using ChaShader._Color. Compare every live renderer block to that expected value.
5. Restore native color, clear map via native catalog row, restore panels, and require terminal cleanup, file-state rehash and released FIFO before promoting coverage.

## Pitfalls

- The installed IDs 38/39 are Crowded Train/Train, not concert assets; Focus1 rejected the incorrect hypothesis before mutation.
- Native SetColor can convert RGB to linear representation; do not require raw GetVector RGB to equal the UI RGBA. Do not derive expected color from the live renderer or remove the strict UI/model checks.
- Preserve generic other map variants as unverified, and do not load arbitrary mod assets based on labels alone.
- A build failure before runtime can leave an exact FIFO owner; use the existing reconciliation skill and do not clear an active owner.

## Verification

Rev71 Focus4: 2 smoke +8 assertion groups PASS. Maps 38/39 had 131/82 renderers and 70/21 mob renderers. Requested RGBA [0.21,0.43,0.65,0.8] produced isolated expected and actual property block [0.0363064744,0.154872492,0.380056322,0.8]. Actual blocks, model, swatch, clear and restoration verified. All 24 preference/cache states rehashed, 17 media/130 scenes unchanged, zero runtime diagnostics, closed Studio and FIFO released. Evidence: docs/evidence/single-agent-rev71-map-mob-focus4-native-map-mob-color.jsonl and companion logs; installed IL and exact train bundle hashes with prefix single-agent-rev71.

## Map panel and option visibility

Rev73 verified an adjacent native map workflow. Discover mapPanelState and use the exact StudioScene.MapInfo toolbar button, native MapCtrl active state, loaded map ID and full scene object ID set. Invoke setMapPanel and setMapOption only with the reviewed bound callbacks, observed current flag and matching model/UI. Verify every registered option child's activeSelf and restore the original model flag before native map clear.

- Pool ID 23 registers the four direct children of its resolved pool mob group and disables MobAutoHideComponent. Derive the exact common parent from lstOption rather than assume an exact scene object label. Train 38/39 each register one option group.
- Native clear may retain destroyed Unity references in lstOption. Count stale references separately only when no map/root is loaded and no live options remain; reject any stale or duplicate entry with a live map. Do not mutate or clear the native list to satisfy discovery.
- Access native TMP inputs via the existing reflection pattern; the project intentionally does not compile against TMP_InputField. Input/sun/drag mutations are separate scope and remain unverified.

FocusNativeMapPanel Rev73 Focus2: 2 smoke +17 groups PASS, real panel activation/option off-on/clear on stock pool and trains; pool 92 renderers, four option children, auto-hide disabled. Exact 24/24 state rehash, 17 media/130 scenes unchanged, zero errors and FIFO release. Evidence docs/evidence/single-agent-rev73-map-panel-focus2-* and docs/native-map-panel-qualification.md. Focus1 failed the guessed group label and stale-reference assumptions, then restored cleanly; do not treat it as a PASS.
