# Revision 13 source, ABI and runtime evidence

## Release reconciliation

Reviewed the cached revision 7 triage for general Studio candidates (GeBo Studio Scene Initial Camera, Studio Scene Navigation, Studio MultiSelect Chara; Njaecha StudioKeybinds, TreeNodeNaming, StudioSelectNewObjectOnCopy and TimelineVMDSync; MaterialLink and RendererEditor). The available cached assets/metadata did not establish a newly verified compatible upgrade. No downgrades or unverified release substitutions. The prior release classifications remain authoritative.

## NodesConstraints 1.7

Reference: https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/NodesConstraints.Core/NodesConstraints.cs
Native long AddConstraint overload (26 parameters) and TransformLock constructor confirmed with installed Cecil inspection. Native position movement, factor, mirror, axis locks and damping formulas are used through the actual plugin. Bounded position factor 0..4, damping 0..30, mirror boolean and exact three 0/1 axis flags. Draft identity uses root endpoint IDs and alias. Other advanced channel values, smoothing, reset-original flags and dynamic settings remain guarded. Rotation/scale default draft and disabled same-channel updates have new positive fixtures. Verified rotation 60->75 degrees, scale [3,4,5]->[4,4,4], factor [7,8,9], mirror [-2,-1,0], X/Z axes [4,-1,6], damping converges and restores baseline.

The sceneFixture test-only bridge now accepts exactly one or two explicitly identified independent stock cubes; parentId specifies second item, slot records expected object count, no arbitrary filesystem paths. Two-root persistence fixture saves disabled and enabled position constraints and verifies factor, axes, alias, offsets, independent native child transform and tree after native reload. Original child baseline restoration after active-save reload is not asserted.

## Timeline 1.6

Reference: https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/Timeline.Core/Timeline.cs
Native speed callback around 1331, native SelectKeyframes and UpdateKeyframeWindow around 2805-2819 and 3798-3825, ApplyKeyframeCurvePreset and SaveKeyframeCurve around 3663 and 3788. Same-track exact times (1..32), unique finite values, actual native key identities. Batch preset requires paused Timeline, same supported track, exact ordered selected times, open editor. Uses native preset and SaveKeyframeCurve. Camera FOV verifies two segments for Top (38.75/58.75), Bottom (31.25/51.25) and Line (35/55). Speed 0.5 and 2 verified through Time.timeScale, actual cursor and camera. No claim of precise elapsed playback ratio; speed range bounded .1..4, restore original. Cross-track selection, multi-point editing and actual keyframe clipboard still pending.

## Material Editor 4.1

Two independent stock cubes at x=-2 and +2; clone material on first, rename material on second. Private native save/reload verified .MECopy1 inherited alpha .42 and RGBA [.2,.4,.6,1], renamed material present and original absent. Removing clone and restoring name, second save/reload verifies absent clone and original name restored. No claim about copied-material rename or multiple renderer fixtures.

## Item Layer Edit 1.1.3.1

Reference: https://github.com/IllusionMods/KeelPlugins/tree/4339c7d8d74cb4deb07669de4e313b3c49637a61/src/ItemLayerEdit.Core
Installed GetSelectedObjectLayer, SetSelectedObjectLayer(int), ChangeLayer property, LayerDataContainer.DefaultLayer confirmed with Cecil. New version-specific adapter uses exact native tree selection and native layer methods (the actual hotkey action), not simulated keyboard. Root item and homogeneous active hierarchy layers 10/11 only; no mutation of mixed or multi-selected objects. Read native root and active descendant layer counts plus baseline record. Stock cube four active nodes 10->11->10, other cube unchanged, invalid layer and wrong selection rejected.

## StudioSceneSettings 1.3.2

Reference: https://github.com/IllusionMods/KK_Plugins/tree/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/StudioSceneSettings.Core
Installed SceneController instance, MapMasking, NearClipPlane, FarClipPlane, ShadowDistance and CameraLayerDefault fields confirmed. Installed KKAPI SceneEffectsToggleSet/SliderSet Value/InitialValue/Toggle/Slider/Input and Reset overloads inspected. Adapter uses native Value and Reset, reads independent Camera.main and QualitySettings state. Finite native slider range enforced, ordered camera clip planes. Physical category expansion is separate from control semantics.

## Intermediate verified regression

rev13-advanced-first: 19 scripts, 248 PASS groups. rev13-persistence-first: 20 scripts, 252 PASS groups. rev13-timeline-first: 21 scripts, 262 PASS groups. rev13-full-first: 23 scripts, 271 PASS groups. Last intermediate run completed with zero matched runtime diagnostics, 125 identical user scene hashes, 16 restored specified preference/cache states, closed Studio and free port; backup bin/ui-regression-pretest-20261209-053942329. Intermediate evidence retained. A duplicated preflight response was reconciled against durable completed runner evidence rather than launching another test or killing a process.

## Item Layer Edit reset persistence defect and scoped repair

rev13-final initially verified the four StudioSceneSettings controls, their changed-value persistence, and Item Layer Edit changed-layer persistence, but failed the reset/reload assertion: layer 11 was resurrected after resetting to layer 10. The loaded ItemLayerEdit.Koikatu.dll IL confirms OnSceneSave creates a native LayerSaveData list and branches directly to return when its count is zero (IL_00a4 -> IL_00cc), skipping SetExtendedData. The upstream source matches this behavior. Installed KKAPI SceneCustomFunctionController.GetExtendedData and SetExtendedData delegate to the scene extension store by ExtendedDataId.

Implemented an exact 1.1.3.1 Harmony postfix, installed at Studio initialization. It operates only on the ItemLayerEdit SceneDataController and matching extended-data ID, examines all live OCIItem root layers against native DefaultLayer records, and removes only the obsolete SavedLayers field if no live override remains. It preserves other keys and does not change the third-party assembly. If an override remains, the native save path is untouched. The fix build succeeded; final runtime validation is recorded separately after rev13-fixed completes.

## Final verified runtime

Authoritative prefix docs/evidence/rev13-fixed-*. All 24 scripts / 281 PASS assertion groups, all stderr empty, zero matched runtime diagnostics. StudioSceneSettings verified actual camera near/far, shadow distance, map masking and native save/load/reset. Item Layer Edit changed-layer and reset persistence both verified. Runtime log explicitly confirms the scoped empty-save compatibility hook was installed and cleared the stale record. Twelve private fixture files. Staged/installed KK DLL SHA-256 EED9B8C8DF9EA47A9AC2AD372D63E71BDB3EC209E28244EC4F9A5F0B7F735D62. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-054827537; 125 identical user scene file manifests and 16/16 specified preference/cache states restored. Studio closed and WebSocket port free.

Coverage: 310 PASS, 45 UNIMPLEMENTED, 6 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED plugin summaries. Breakdown: CharaStudio 4; Studio scene 3; Configuration Manager 31; Material Editor Studio 84; Timeline 91; QuickAccessBox 28; Plugin discovery 4; Transport 1; NodesConstraints 44; Item Layer Edit 7; StudioSceneSettings 13. This is not a complete UI denominator. No third-party DLL changes or KKS runtime claim.
