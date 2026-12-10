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
