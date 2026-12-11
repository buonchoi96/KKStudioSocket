---
name: native-timestamp-scene-save
description: Verify the actual CharaStudio native timestamped Save callback with audited Harmony compatibility, private staging, no-overwrite publication and native reload.
---

## When to Use

Use when invoking the installed KK System Save button and preserving native timestamp, palette and notification semantics without overwriting user scenes. Do not generalize to arbitrary plugin patch sets, scene sidecars or other game ABIs.

## Procedure

1. Inspect native SystemButtonCtrl.OnClickSave, Studio.SaveScene and SceneInfo.Save IL and installed plugin hooks; compare exact method/module identities to the recorded evidence and TimestampSave adapter. Discover the exact live button and patch inventory through nativeScene timestampSaveState.
2. Require complete current object IDs, the observed button row, a discovered ordinary destination folder, explicit confirmation and matching palette-open/palette-closed state.
3. Preserve native SaveScene execution and known serializer hooks. The scoped, thread-local transpiler redirects only its single SceneInfo.Save call to a new ordinary stage outside the scene tree, with the native timestamp basename. Validate PNG/scene header, exact stage contents and hash; remove the owned transpiler before atomic no-replace publication.
4. Use the sequential FocusNativeTimestampSave regression with a disposable stock cube. Verify two distinct native timestamps and contents, palette closure, exact notification, unchanged original Harmony patch inventory, and native reload of a saved transform.
5. Require verified fixture/hash cleanup, no staged residue, unchanged user manifests, exact preference restoration, zero errors and released FIFO before updating the explicit functional coverage row.

## Pitfalls

- SceneInfo.Save opens FileMode.Create; calling the unguarded timestamp route can overwrite a file. Never patch DateTime globally or disable unrelated third-party hooks.
- BrowserFolders redirects paths under the scene tree. The private stage must be outside that tree and ordinary on the same volume; path-dependent sidecars are not covered by this route.
- A save notification or successful response alone does not prove file correctness. Verify native reload and actual transform, and preserve unexpected staging evidence.
- Do not mark generic remaining scene/file/plugin compatibility PASS based only on the exact timestamped Save route.

## Verification

Rev70 timestamp focus1: 2 smoke +4 assertion groups PASS, two distinct timestamped files, open palette closed by native callback, native one-second notification, original patch inventory preserved, native reload position [1,2,3], no staging residue. 24/24 rehashed state, 17 media/130 scenes unchanged, zero matched runtime diagnostics, closed Studio/listener and released FIFO. Evidence: docs/evidence/single-agent-rev70-timestamp-save-focus1-native-scene-timestamped-save.jsonl and companion runner/cache logs; installed IL and hook audit files with prefix single-agent-rev70.


## Related ordinary hierarchy round-trip (Rev81)

For qualifying additional non-timestamp scene variants, reuse nativeScene saveNew, pageItems/selectThumbnail and executePreview rather than introducing another serializer. Use runner-owned ordinary scene files and exact hash/key; flatten the tree to include every descendant ID in save/load/import confirmation (root IDs alone are insufficient). Create a named folder with one stock cube child and one independent cube, set world positions and verify native reparent readback. After native reload check exact folder/child relationship, world transforms and renderer presence; after import check that the original live IDs/groups are a strict subset of the combined scene, with distinct copied hierarchy. Restore browser folder/root, delete only owned fixture files by hash and verify no staging artifacts. `KKSTUDIOSOCKET_VERIFY_SCENE_HIERARCHY=1` with FocusNative exercises this workflow. Rev81: 2 smoke, 5 init, 4 delete and 11 browser groups PASS; 3 objects after load, 6 after import, 24/24 restoration, unchanged user manifests and zero diagnostics. Evidence: `docs/evidence/single-agent-rev81-scene-hierarchy-focus1-*`. This ordinary variant does not expand the audited timestamp patch or establish arbitrary scene compatibility.

## Map-bearing scene round-trip (Rev82)

Use the ordinary native scene APIs and opt-in fixture `KKSTUDIOSOCKET_VERIFY_SCENE_MAP=1` with FocusNative, independently of hierarchy. Require runner-owned ordinary scene directory, exact local reviewed bundle SHA256 and live catalog identity, initial empty map, complete current object IDs, and actual map load/renderer readback. Save the native scene, hash owned file, clear the map, then native-load the exact thumbnail and verify map ID, root/renderer state and object world positions. Clear again before native-import; verify original IDs remain and destination map stays empty while imported positions are added. Close browser and restore map before deleting owned objects/files. Rev82 focus1: 2 smoke +5 Init +4 Delete +11 Browser groups PASS; map 41/24 renderers restored, 2 objects loaded, 4 after import, 24/24 restoration and zero diagnostics. Evidence `docs/evidence/single-agent-rev82-scene-map-focus1-*`. Do not generalize to arbitrary map or plugin compatibility.
## Native transform persistence (Rev84)

For ordinary root item scene round trips, use separate position, Euler rotation and non-uniform scale cases. `nativeWorkspace.readTransform` compares ChangeAmount model fields with actual guide target local position/Euler/scale; compare Euler angles modulo 360 and require a live active item renderer. Do not treat a tree model readback alone as proof of a live transform. Before Save verify exact live values, then Load the first owned file and Import the second; check the original ID and transform survive import. This fixture uses root cubes only; nested local/world semantics need independent verification. `KKSTUDIOSOCKET_VERIFY_SCENE_TRANSFORM=1` with FocusNative passed 2 smoke, 5 Init, 4 Delete and 11 Browser groups, rotation (15,25,35)/(45,10,20), scale (.75,1.25,1.5)/(1.5,.5,2), 24/24 restoration and zero diagnostics. Evidence: `docs/evidence/single-agent-rev84-scene-transform-focus1-*`.
## Scene visibility persistence (Rev86)

Before save, hide the first reviewed stock cube and show the second; verify native tree/model flags and actual enabled renderer count. JSON omits null parentId for root nodes, so use state.get("parentId") rather than indexing the missing field. Load the first owned scene, verify hidden model/renderer state, then import the second and prove the original ID and hidden state persist while the new object is visible. Focus3 failed at the null-field test assertion; focus4 passed 11 Browser +5 Init +4 Delete +2 smoke groups, 24/24 restoration. Evidence: `docs/evidence/single-agent-rev86-scene-visibility-focus3/4-*` (separate prefixes).
## Mixed camera and point-light scene (Rev88)

Reuse native Add and nativeLighting to add a stock camera and point light to a disposable two-cube scene. Before saving, compare exact camera guide position/Euler angles with ChangeAmount, and compare native light saved/live scalar, color and enabled state. Use the exact owned browser file identity and SHA256 for native Load/Import. After Load expect four root objects; after Import expect eight with the original IDs as a strict subset, two matching cameras and lights, and live cube renderers. This does not establish active-camera switching or arbitrary plugin scene compatibility. Rev88 focus1 passed 2 smoke +5 Init +4 Delete +11 Browser groups; 24/24 restoration, zero diagnostics. Evidence `docs/evidence/single-agent-rev88-camera-light-focus1-*`.
## Route point persistence (Rev90)

Reuse the owned native browser fixture and NativeRoute adapter. Create a three-point route with two stock cubes. Preserve point 0 at the native origin; update only later points, because focus1 observed point 0 position unchanged and AddObjectRoute.LoadPoint IL conditionally disables guide translation. Set the route name, loop, visible line and a valid point speed using the actual native slider bounds. Save using root scene object IDs (route point guide IDs are separate). After Load check three root objects and three route points; after Import check six root objects, two independent routes and six distinct guide point IDs. Verify original root and point IDs remain a strict subset, positions and native model/slider speed match, playback list contains both routes stopped, and owned file hash is unchanged. Focus2 passed 2 smoke +5 Init +4 Delete +11 Browser assertion groups and independently restored 24/24 file states. Focus1 failed at the point-0 assumption and was cleaned up. Evidence: docs/evidence/single-agent-rev90-route-scene-focus1/2-* (individual prefixes) and single-agent-rev90-route-point-guide-source.json. No claim of generic guide transform support or arbitrary scene compatibility.