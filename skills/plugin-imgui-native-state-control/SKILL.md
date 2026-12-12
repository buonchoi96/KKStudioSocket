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
## Rev94 - Native argument builder and nullable source contracts

Use separate source-specific partial modules rather than widening generic reflection writes. Scope mutation to the exact selected implementation, reviewed enum type/ordinals, visible section and native dependencies. Verify actual implementation getters: Built-in scale changes even-pixel dimensions; image format changes native extension/bit depth (EXR 10); Screencap mode/stereo dimensions match the independent reviewed ABI probe. Compact JSON omits inapplicable null-valued fields. Access optional fields with presence-aware comparison (Python dict.get); preserve exact required fields. Focus1 failed on absent stereo in Built-in and was reconciled using existing queue skill after independent exact restoration/diagnostics, no coverage credit.

When a format plugin has a native argument builder, inspect official source and installed IL call inventory for side effects before invoking it. Pin exact installed assembly pair, method signature, out parameters and enum layouts. Use fixed inert input/output strings and do not accept arbitrary command lines or launch external encoders. Compare native codec/filter outputs against requested settings. Hardware vendor selection only verifies argument selection, not hardware support or encoding. MP4 vendor fold and hardware dependencies must match actual GUI: toggle hardware only folded; vendor only expanded and enabled. Rotation is shared state, restore it even though the test is scoped to MP4.

Verification: Rev94 HSPlugins source ecff1b4143fd47a20dcd66d0f592965da8a8a336 (Builtin.cs, ScreencapPlugin.cs, MP4Extension.cs, AFFMPEGBasedExtension.cs); docs/evidence/single-agent-rev94-mp4-argument-builder-source.json captures reviewed installed method calls. Focus2 passed 142 groups including 19 source-specific groups; final focus3 passed 166 groups including 24 MP4 groups. Both successful runs, and independently reconciled failed focus1, restored 36/36 exact states. No capture, encoding, GPU availability or output claims.
## Rev95 - Dependent format settings and unavailable provider discovery

Keep exact selected-format scope (category plus a small explicit per-format setting whitelist), not arbitrary reflection field names. Review the installed enum ordinals, preset arrays and native builders before using them. For WEBM, let native OnGUI clamp VP8 quality after switching from VP9; use native bitrate validation and update both display/stored fields as the native preset buttons do. For GIF, use the separate string-only palette builder to verify FFmpeg palette/dithering and Gifski quality; never call GetExecutable because it changes native slave state. Reuse the reviewed string-only GetArguments signature for other formats. Rotation is one shared field; verify each builder but do not count the same control again.

For audio, query exact native container/codec compatibility methods and real provider/config registry counts without calling arbitrary provider code. A registered, enabled provider is a prerequisite for sample rate and codec configuration. If zero providers are present, qualify only visible section/include controls using independent IMGUI geometry; keep dependent audio controls unqualified. Native compatibility lookup does not imply actual mux capability.

Verification: Rev95 official HSPlugins source ecff1b4143fd47a20dcd66d0f592965da8a8a336 (six extension sources and AudioAPI.cs); installed IL inventory docs/evidence/single-agent-rev95-format-audio-source-review.json. Focus1 249 groups, focus2 262 groups, including 83 format and 13 audio groups; both 36/36 restoration, unchanged user manifests, zero matched errors. No encoding or provider/audio capture claims.
## Rev96 - Actual recording output and camera framing

For native recording qualification, use a new explicit output root with empty owned frames/output directories, no reparse points and native ConfigEntry roundtrip. Guard exact isolated stock primitive, no map/background/frame, finite frame limit and reviewed software settings; do not expose arbitrary paths or unbounded recording. Use the public native RecordVideo/StopRecording methods, observe native progress and matching recording identity, and stop only a recording owned by the fixture. Restore paths, settings, timing, camera and owned objects, then independently verify the runner's exact config/cache snapshots.

A successful frame count or nonzero file size does not prove useful rendered content. Decode PNG pixels and independently verify dimensions and variance. For actual video, ffprobe the codec, counted frames, frame rate, duration and dimensions; independently decode a frame with FFmpeg and inspect its pixel variance. Do not commit generated media. Rev96 focus1 created three valid but uniformly black PNG files; viewport readback in focus2 showed the initial Cube center at Y=-0.158575 outside the camera. Re-aim the native camera at the primitive and verify projected center, clipping, renderer visibility and layer mask before invoking recording. Focus3 verified both Normal and Immediate paths after framing, confirming the initial issue was framing rather than an established capture-mode defect.

Verification: focus1 rejected (no coverage credit), independent exact restoration and queue reconciliation, 22 queue regression groups PASS. Focus2 69 groups PASS; focus3 268 groups PASS, including bounded PNG (3 frames 1280x720), early native StopRecording (3 of 60 frames), H264 MP4 (12 frames, 640x360, 12 FPS, 1 second), decoded variance ~102.49; all three rehashed 36/36 restoration. Native camera geometry and decoded output evidence: docs/evidence/single-agent-rev96-videoexport-recording-focus1/2/3 prefixes. Scope remains the explicit disposable primitive fixture, not general recording.
## Rev104 - Independent ConfigEntry and asynchronous toolbar readback

For an ordinary typed shortcut, reuse Configuration Manager's validated native setters. Add a read-only getter for the exact installed plugin ConfigEntry and compare the complete serialized shortcut with Configuration Manager and the persisted file after every transition. Include the plugin config in runner snapshots before mutation. Item Layer Edit Focus1 passed 7 shortcut and 50 existing groups, 26/26 independent restoration, no physical key activation.

For a KKAPI SimpleToolbarButton, review the exact installed constructor subscription, native callback, visibility setter and delayed update IL. Match toolbar owner, ID, native type and module MVIDs. Invoke only the source-mapped right-click subject, require paused/active/interactable/settled state and verify actual canvas and unchanged playback/track counts immediately. Opening Timeline schedules the icon update two frames later; expose settled and poll with a bounded deadline instead of forcing fields or treating intermediate icon state as failure. A smoke ping can precede creation of the toolbar GameObject; retry only plugin_not_ready or not-yet-ready readback with a bounded deadline. Preserve real layout/readback errors. Focus1 exposed the delayed icon, Focus2 exposed startup readiness, and Focus3 passed 6 toolbar +40 regression/smoke groups, 25/25 restoration and zero diagnostics. Evidence: docs/evidence/single-agent-rev104-timeline-toolbar-abi.json and individual focus1/2/3 prefixes. Verified empty paused scene only.
