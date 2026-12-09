# Revision 14 source and runtime evidence

## Release reconciliation

Reviewed the existing rev7 remaining-release triage for ordinary Studio plugins. RendererEditor 1.6.0 matches the legacy source and installed ABI, but compatible assets are absent from the previously inspected release bundles. GeBo StudioSceneInitialCamera and StudioSceneNavigation installed metadata is newer than inspected public assets. StudioKeybinds, StudioSelectNewObjectOnCopy and TimelineVMDSync public/community stable release binaries remain unverified. No downgrades, provider bypasses, or third-party binary replacements. Existing 40 unresolved release dispositions remain authoritative.

## RendererEditor 1.6.0

Source: https://github.com/IllusionMods/HSPlugins/tree/ecff1b4143fd47a20dcd66d0f592965da8a8a336/LegacyPlugins/RendererEditor

Installed Cecil ABI: RendererEditor.RendererEditor._init, _enabled, _currentTreeNode, _currentTreeNodeTargets, _dirtyTargets, _lastSelectedNode, native HandleTreeNodeDatas, SelectTarget, ClearSelectedTargets, SetCurrentEnabled, ResetTarget, CheckGizmosEnabled; ITarget and boxed RendererTarget with static setters for ReceiveShadows, ShadowCastingMode and ReflectionProbeUsage. Native window visibility uses actual background active state. Exact target identity requires current root objectId, visible row, name and Unity component instance ID (itemKey as string). Root renderer mutations require single native selected target, visible independent owner and no existing material overrides. Search mirrors native target name/material/shader filtering and dirty/active toggles.

Material selection uses native SelectMaterial(Material,ITarget,int), ClearSelectedMaterials, native material instance on selected target, exact name and index (category string). Discovery uses actual cached ShaderProperty registry, or exact same native HasProperty matching. Initial material mutation scope limited to stock cube, with native render queue (integer 0..5000), float registry range, RGBA components 0..1 and bounded UV transforms. Calls native SetRenderQueue, SetFloat, SetColor, SetTextureOffset/Scale, ResetMaterial. Native reset uses actual dirty target/material records. Native material property types Boolean/Enum/Vector4 are read-only, texture asset import, render type, keyword editing, multi-selection, projector, mixed Material Editor/RendererEditor overrides and geometry remain pending.

Intermediate runtime rev14-fixed-runner: 9 assertions for window/target discovery, name/material search, dirty/active filter, native selection, enabled, receive shadows, cast shadows, reflection probe, reset/cleanup. Independent MaterialEditor readback for enabled/receive shadows/cast. rev14-material: 10 assertions for material filter/selection, 40 registry property rows, render queue 2450, _alpha .37, _Color [.2,.4,.6,1], _AnotherRamp offset [.25,.75], scale [1.5,2], native scene save/load, reset/reload and cleanup. No claim that every discovered property has been exercised.

## StudioAddonLite 1.1.1.1

Source: https://github.com/IllusionMods/KeelPlugins/tree/4339c7d8d74cb4deb07669de4e313b3c49637a61/src/StudioAddonLite.Core

Installed ABI matches ObjMoveRotAssistMgr mode/targets/oldPos/oldRot/oldScale/firstTarget, CollectOldPos/Rot/Scale, Move, Rotate, Rotate2, Scale, FinishMove/Rotate/Scale. Native ratio config values and optionSystem.manipuleteSpeed read; bounded normalized gesture components in [-1,1]. Initial scope independent stock cube, exactly selected native tree and guide, no in-progress native gesture. Invoke collect/apply/finish atomically on main thread and restore temporary gesture fields. Move uses native camera-dependent projection, rotation local axes, scale uniform/single axis positive result. Intermediate 11 groups verify Y .5, XZ [.25,.5,-.25], 9-degree per-axis local rotations, 1.1 scale per axis/uniform, tree and actual transform match, other cube unchanged. World rotation and exact native command history added in candidate batch; results recorded separately. Other object types, multiple objects, native shortcut config and drag lifecycle remain pending.

## CameraFrameMask 1.1.1.1

Source: https://github.com/IllusionMods/KeelPlugins/tree/4339c7d8d74cb4deb07669de4e313b3c49637a61/src/CameraFrameMask.Core

Native static MaskFrames(int), main camera MaskComponent, count, lastFrame verified by installed ABI. state requires actual active main-camera component and created native RenderTexture; mask bounded 1..30 integer, native max(current,requested) semantics. Runtime 3 groups: cache 1280x720, invalid request guards, request 30 and native render count decremented 29/22/15/9/2/0. Native frame counter proves render path executed; no pixel-level output comparison. This is a native utility, not a separate plugin window. Automatic animation/clothing-triggered masking not re-tested.

## Timeline 1.6 cross-track and flat groups

Source: https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/Timeline.Core/Timeline.cs
Tree: https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/Timeline.Core/Tree.cs

Native SelectKeyframes, GroupTogether, ParentTo, SelectInterpolable, InterpolableGroup.name/expanded ABI checked. Added ordered trackIds array paired with exact times vector (1..32), no duplicate key identity; batch preset accepts exact ordered cross-track selection, preserving same-track API. Flat groups created from 2..16 unique supported ungrouped root tracks. Exact group key/name; rename, expand/collapse, select/enable/disable, ungroup one leaf; native auto-prunes empty group. Guard against nested groups and unknown models. Cross-track actual Camera FOV and cube position verify Top 38.75/[1.75,3.5,5.25], Bottom 31.25/[.25,.5,.75], Line 35/[1,2,3]. Eleven groups passed including UI header readback, visible track collapse/expand, enabled/disabled playback and cleanup. Initial rev14-groups test cleanup failed solely because it called groups after close; fixed order and restored prior filter state. No unsupported nested groups, alias/color, keyframe clipboard or multi-point claims.

## NodesConstraints advanced channels

Source: https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/NodesConstraints.Core/NodesConstraints.cs

Native UpdateRotation and UpdateScale driver formula researched, existing 26-argument AddConstraint and CopyTo preserve mirror/factor/damping/axis flags. Generalized advancedState category and setChannelAdvanced to rotation/scale, preserving old setPositionAdvanced. Rotation/position factor 0..4, scale factor 0..2, damping 0..30. Root-only, default smoothing/reset-original/advanced dynamic guard remains. Candidate channel fixture verifies factor, mirror, axes, damping and disabled same-channel update using actual transform and scene tree. Final runtime results recorded separately.

## Regression and corrections

rev14-first failed runner setup due an accidentally broadened Join-Path argument; fixed path and retained expanded 18-file restoration. rev14-fixed-runner completed 27 scripts / 304 PASS groups, zero matched errors, 125 identical user scene hashes and 18 restored file states. rev14-groups demonstrated 10 functional groups but cleanup assertion after close failed; corrected cleanup order. rev14-material completed 29 scripts / 325 PASS groups, zero matched errors, 125 identical scene hashes, 18 restored file states. Expanded private sceneFixture cap to fourteen generated snapshots for legacy renderer save/reload. No arbitrary scene paths. No user scene edits.

## Final verified runtime

Authoritative prefix docs/evidence/rev14-advanced-fixed-*. All 31 scripts / 343 PASS assertion groups, all stderr empty, zero matched runtime errors. Native rotation/scale advanced channel fixture verifies factors, mirror, axis locks, damping and disabled updates; rotation factor .5 midpoint, scale factor 2. Native installed UpdateRotation calls Quaternion.SlerpUnclamped; extrapolated factor 2 from 30 degrees produced 58.1038246 rather than theoretical 60 in the initial fixture; implementation intentionally preserves native behavior and midpoint is positively verified. World-axis rotation, exact last native command undo/redo, stale transform guard verified. Previous Item Layer Edit compatibility hook retained and executed.

Staged/installed KK DLL SHA-256 C54A404066C6F356663E57A78D22CA7EFD549415F626D865D4DED445B1FFB4D8; isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-061321896; 125 identical user scene file manifests, 18/18 specified preference/cache states restored. Studio closed, port free. Inventory 209 definitions, 161 exact live registry matches. Dependency pairs 635/637 resolved, live 477/477. Coverage 372 PASS (+62), 55 UNIMPLEMENTED, 7 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED plugin summaries. Breakdown: CharaStudio 4; Studio scene 3; Configuration Manager 31; Material Editor Studio 84; Timeline 101; QuickAccessBox 28; Plugin discovery 4; Transport 1; NodesConstraints 54; Item Layer Edit 7; StudioSceneSettings 13; RendererEditor 23; StudioAddonLite 16; CameraFrameMask 3. Counts are not a complete UI denominator. KK runtime only; no third-party upgrades.
