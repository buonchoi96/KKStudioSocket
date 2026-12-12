---
name: plugin-imgui-native-state-control
description: Qualify source-mapped Unity IMGUI plugin window and setting controls with bounded reflection and independent runtime readback. Use when a reviewed plugin exposes a native visibility setter but renders its settings by direct field assignments rather than serialized UnityEvents.
---

# Plugin IMGUI native state control

## When to Use

Use for an exact installed plugin ABI whose official source and actual installed IL establish the native window lifecycle, idle guards, and direct IMGUI assignments. Do not use for arbitrary hidden fields or unreviewed plugin versions.

## Procedure

1. Inspect pinned source and installed IL; match loaded plugin identity, assembly hashes and exact field/property signatures. Prefer the public native window setter to writing the backing visibility field. Reuse existing version guards and adapters.
2. Independently observe native window flag, toolbar subject Value and actual IMGUI background active hierarchy. Wait boundedly for LateUpdate/OnGUI; visibility changes need not be synchronous with the setter.
3. For direct IMGUI settings with no public setter, permit only exact source-defined fields and constraints. Require active window, expanded section, idle/unarmed status and settled dependent state. Do not write fields that native OnGUI is responsible for synchronizing or clamping.
4. Verify actual runtime effects beyond your own field readback: background geometry changes on expand/collapse, native dependent FPS follows capture FPS or clamps to capture limit, and invalid requests leave state unchanged. Restore exact original settings and visibility. For BepInEx config settings, reuse native ConfigurationManager setters and verify persisted file and independent plugin getter.
5. Run focused E2E against the real Studio with owned fixtures and exact config/cache backup; retain generic unqualified plugin rows and add only concrete verified controls.

## Pitfalls

- A first native open can allocate a reusable background. Closing restores visibility, not necessarily absence of the allocated object.
- An IMGUI dependent value may update on the next frame. Do not fake readback by manually assigning it; poll until stable.
- A collapsed section cannot safely be treated as an enabled visible control.
- A configuration enum may initially deserialize a numeric old-version value and serialize the new exact enum name on mutation. Restore both native original value and exact file snapshot.
- A successful size computation does not verify image capture, video recording, encoding, or export output.

## Verification

Rev92: official HSPlugins VideoExport.Core/VideoExport.cs at ecff1b4143fd47a20dcd66d0f592965da8a8a336; BepisPlugins ScreenshotManager.cs and Config/Resolution360.cs at 0be3f196fd5ad9fa1e50ed2ae0485bcc8948a58a. Native ShowUI, toolbar and actual IMGUI panel roundtrip passed. Capture section height 919.9999 to 641.6666; native independent export 24 clamped to 12 when capture drops to 12; Same As Capture synchronized 24/30/60/120. Screencap enum/180 and overlap settings verified with persisted config plus native getter. Three runner passes (80/87/99 groups), each 36/36 restoration. Evidence docs/evidence/single-agent-rev92-*. No recording/capture claims.
## Rev93 - Source selection and dependent controls

Use the exact live row plus full implementation type name for capture source selection, rather than guessing an index or using a localized label. Review source and installed ABI before invoking currentSize, imageFormat, or extension; reject unreviewed current/target sources and preflight getter/enum/list layout before mutating a field. For video settings, preserve the Create Video -> Resize -> dimensions dependency chain; validate both dimensions before either write. Native Default sets screen dimensions and OnGUI clamps to source size. Validate enum names and exact implementation list before changing format; selecting a format is not encoding verification.

A disabled native duration may retain a zero sentinel that is not a valid editable count once enabled. Test in an owned disposable Studio process, restore all valid editable values and visibility, record the native normalization, terminate normally through the runner, and independently rehash the original config snapshot. Rev93 observed disabled zero normalize to 1; both runs restored the original file with limitDuration=false and limitDurationNumber=0. No synthetic hidden zero setter or claim of exact in-process sentinel restoration.

Evidence: HSPlugins source ecff1b4143fd47a20dcd66d0f592965da8a8a336 (VideoExport.cs, ScreenshotPlugins/Builtin.cs, ScreencapPlugin.cs, GenericConfig.cs). Two focus runs each passed 123 groups including 24 new section groups, native layout geometry, actual source size/format getters, seven format selections, resize dependency/Default, Frames/Seconds and invalid guards. Both rehashed 36/36 restored states. Evidence docs/evidence/single-agent-rev93-videoexport-sections-focus1/2 prefixes. No capture/recording/output claims.