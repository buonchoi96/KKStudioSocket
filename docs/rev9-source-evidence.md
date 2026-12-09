# Revision 9 source and runtime evidence

## Timeline root guide tracks

- https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/Timeline.Core/BuiltInInterpolables.cs
- https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/Timeline.Core/Timeline.cs

The built-in guideObjectPos and guideObjectScale models capture Vector3 values and interpolate with Vector3.LerpUnclamped. guideObjectRot captures Quaternion.Euler(changeAmount.rot), interpolates with Quaternion.SlerpUnclamped and applies Euler angles to the guide. All three models obtain their parameter from GuideObjectManager.Instance.selectObject. Timeline Update resolves the selected guide back to its OCI. The adapter therefore requires the exact requested live OCI and root guide to match native selection before calling AddInterpolable. Mutation is limited to ordinary OCIItem/OCIFolder root guides and the existing Camera FOV model. Verified stock Cube (General) and folder fixture values at both endpoints and at 1s; rotation midpoint was 44.9999962 degrees. Position enable/disable, move, deletion of last key and cleanup were verified. Bone/child guides, character models and other plugin track models remain unverified. Camera FOV final-key removal was separately verified.

## Native tree selection lifecycle

Installed CharaStudio_Data/Managed/Assembly-CSharp.dll inspected using Mono.Cecil. TreeNodeCtrl.DeleteNode(TreeNodeObject) and DeleteNodeLoop remove/destroy nodes but do not remove all selected-node references from hashSelectNode. SelectSingle enumerates that set and invokes OnDeselect; the first runtime fixture produced a NullReferenceException in UnityEngine.UI.Graphic.set_color / TreeNodeObject.set_colorSelect after deletion of the selected cube. DeselectNode publicly removes the node from hashSelectNode, deselects its guide and invokes native callbacks. Fixed the existing delete command to deselect live selected nodes in the target subtree before deletion, check native deletion eligibility and read back absence. Timeline selectObject refuses unavailable UI nodes instead of attempting to repair unrelated stale state. The subsequent cube/folder selection and selected-child parent-subtree deletion tests passed.

## Timeline keyframe editor

- Timeline.cs link above: native Init binds UseCurrentTime, UseCurrentValue, ApplyKeyframeCurvePreset, CopyKeyframeCurve, PasteKeyframeCurve and InvertKeyframeCurve to the editor buttons.
- Native presets are line, top (tangents 2/0), bottom (0/2), hermite (0/0) and stairs (infinite step tangent). The adapter invokes native methods, reads one selected live key and its curve, and guards against occupied destination times. Infinite tangents are serialized as strings.
- In the disposable Camera FOV fixture (30 at 0s, 50 at 2s), independent camera/getview at 0.5s read 35, 38.75, 31.25, 33.125 and 30 degrees respectively. Native curve clipboard and invert were checked against curve metadata and actual camera interpolation. UseCurrentValue captures 60 degrees, UseCurrentTime moves the key from 2s to 3s, and midpoint is 45 degrees. These new editor actions are implemented for supported root tracks too, but individually verified only for Camera FOV.

## QuickAccessBox 3.4.1

- https://github.com/ManlyMarco/QuickAccessBox/blob/2695d6fcb577f7b29e4b69cb69d1da505994a2de/Shared_QuickAccessBox/QuickAccessBox.cs
- https://github.com/ManlyMarco/QuickAccessBox/blob/2695d6fcb577f7b29e4b69cb69d1da505994a2de/Shared_QuickAccessBox/UI/InterfaceManager.cs
- https://github.com/ManlyMarco/QuickAccessBox/blob/2695d6fcb577f7b29e4b69cb69d1da505994a2de/Shared_QuickAccessBox/UI/SimpleVirtualList.cs
- https://github.com/ManlyMarco/QuickAccessBox/blob/2695d6fcb577f7b29e4b69cb69d1da505994a2de/Shared_QuickAccessBox/UI/ItemContextMenu.cs
- https://github.com/ManlyMarco/QuickAccessBox/blob/2695d6fcb577f7b29e4b69cb69d1da505994a2de/Shared_QuickAccessBox/ItemGrouping.cs
- https://github.com/ManlyMarco/QuickAccessBox/blob/2695d6fcb577f7b29e4b69cb69d1da505994a2de/Shared_QuickAccessBox/ItemInfo.cs

Installed DLL is official release 3.4.1, exact prior hash verified. Mono.Cecil confirmed native ShowBox, Interface/SearchString/ListFilteringType, virtual-list _items and _dirty, context menu ShowMenu/SetMenuVisibility, grouping Check/AddItem/RemoveItem and CreateItem(ItemInfo,bool,bool). Uses actual filtered list and exact NewCacheId; no duplicate search index. The four filter enum values are Filtered/Favorites/Hidden/All. Search and negative search, focus, first rendered row, context menu, category search, item-level favorite/hide, root/child/sibling stock cube creation were verified. Parent modes require exact single native selection and parent readback. Positive mod-GUID search is implemented but not verified; modded/SFX spawning and mod-wide preference operations remain unsupported. Actual result count for cube was four. Stock Cube (General) identity group/category/slot 0/0/1 was verified against independent native tree; child and sibling were in the requested folder. Cache, recents, faves, blacklist and config file states were restored exactly after closing the disposable instance.

## Regression and scope

Final runner scripts/Invoke-UiRegression.ps1 executed nine bounded tests on deployed KK; 110 PASS assertion groups, zero matched runtime errors. Two initial test harness errors were fixed: Python passed() argument collision and PowerShell process exit handle retention. No new third-party plugin release replacement in revision 9. Remaining release reconciliation exceptions are unchanged; Phase 1 not complete. No KKS deployment, no visual screenshot claimed in this revision. Runtime evidence files are docs/evidence/rev9-final-*.jsonl and rev9-final-cache-restoration.csv.
