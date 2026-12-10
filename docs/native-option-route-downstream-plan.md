# Native Option and Route downstream follow-up

Read-only installed IL audit during Rev60 full regression. No PASS credit from this audit. Current KK Assembly-CSharp identity as in native-fk-renderer-plan.md.

## Native Add consumer behavior

`Studio.Studio.AddItem(group,category,no)` calls `AddObjectItem.Add`, clears UndoRedoManager, calls RootButtonCtrl.OnClick(-1) if autoHide, and TreeNodeCtrl.SelectSingle(newObject.treeNodeObject,true) if autoSelect. `AddObjectItem.Add` constructs AddObjectCommand.AddItemCommand with initialPosition. Do calls AddObjectItem.Load with the exact value. Load with initialPosition=1 writes cameraCtrl.targetPos into ChangeAmount.pos, then calls OnChange; initialPosition=0 retains default new-object position. Do not conflate camera position with camera target.

Use the verified native Add cube fixture group=0/category=0/id=1 from native_add_catalog.py. Discover exact item name and UI bindings. Snapshot native Option choices, camera target, workspace root/tab, and empty disposable tree. Use an explicit nonzero camera target (only through verified camera API; restore exact original) to distinguish insertion modes. Test row 0 vs 1 with exact newly created ChangeAmount and world transform; verify autoHide closes Add root only when true; autoSelect selects exact created object in tree/guide systems only when true. Note adapter autoHide row model uses boolean mapping, autoSelect inverted mapping; verify native model rather than infer label. Preserve selections and preferences, delete only test-owned IDs. Native AddItem clears undo history by design; do not use on existing user scene for fixture tests. Inspect native Add adapter for any post-callback selection/tab normalization before interpreting test results; no raw AddObjectItem helper substitute.

## Guide downstream

GuideMove.AxisMove reads OptionSystem.snap and manipuleteSpeed. GuideMove.Parse and GuideObject.Parse format F(2-snap) on the selected component only, preserving other components; do not claim full snapping from formatting alone. GuideScale.OnDrag reads its own speed field for center scaling and invokes AxisMove for other axes; audit actual option binding and guide runtime field before claiming speed:scale. A disposable cube, exact active GuideMove/GuideScale owner, and bounded native PointerEventData callbacks may exercise controlled delta without moving OS mouse. Validate actual ChangeAmount position/scale and full rollback; reject other selected objects, unsupported patches and in-progress drag. Keep this separate from simple setting readbacks.

## Route consumer behavior

OCIRoute.Play starts childRoot at first route point world position/rotation, calls SetPath, configures StudioTween.loopType, installs completion delegate for nonloop and marks routeInfo.active. Move stops previous childRoot tween, wraps nowIndex for loop, otherwise marks inactive and RouteControl.SetState(...,2) at final segment. Move and SetPath both use native speed, easetype and orienttopath/axis arguments; use exact active StudioTween on childRoot, not global tweens. Actual route completion depends on active flag and nowIndex >= listPoint.Count-1. Audit Play completion callback and linked path semantics before assuming index behavior. Compact readback can expose bounded component list with instance ID, runningTime, time, percentage, isRunning, easeType, loopType, exact whitelisted argument keys and childRoot position/rotation; no arbitrary hashtable serialization. Existing native_route_playback.py creates two three-point fixtures, tests start/stop/all and movement only; extend with non-coincident diagonal Y paths and bounded time/progress comparisons for actual speed/ease/link/orient/loop/completion. Do not compare elapsed wall clock alone under low frame rate.

## FK item fixture

Existing native_option_nested.py searches ordinary names but requires group 0 and exact labels; current candidate list empty. The verified fkItemCatalog has 285 FK-capable entries. First collect only ordinary named metadata, exact group/category/id/name and asset bundle provenance; do not automatically instantiate arbitrary results. Native AddObjectItem.Load invokes ItemFKCtrl.InitBone when bone metadata exists. Check live actual guide rows and complete native color conversion with positive counts and restoration on one identified ordinary disposable fixture. UnityPy is not installed on Windows; no dependency was installed during this read-only audit. Use bounded native catalog query in a later sequential runner rather than unpacking arbitrary user assets.

Rev61 focused: 2+28 PASS; initialPosition, autoHide and autoSelect verified actual native Add cube callbacks, model/world and selection/root readback, exact restoration. Optional FK catalog provenance metadata added; ordinary term search returned no qualified candidates, no asset loaded. Next bounded catalog inventory and Route active tween readback.

Rev62 motionState exact childRoot tween readback implemented. Focus1 last loop point speed default 2 caused bounded poll failure; reconciled, configure all points when loop=true. Focus2 2+19+10 PASS actual speed time ratio, completion position/tween removal and same tween loop wrap. Remaining XY/Y/ease/link actual motion. GitHub cross-check damody2026/OK_Studio 735be849a74adb88038aea88888bfb771b46dcef Plugins/OKStudio/Source/OKStudio/Private/OKStudioImport.cpp; importer approximation is not runtime evidence.

Rev63 focus1 actual XY forward observed; test KeyError on omitted null axis, terminal reconciled, corrected optional lookup, new trial opt-in. Verify Y and ease before coverage promotion.

Rev63 focus2 2+19+13 PASS, actual XY/Y forward and linear/ease-in displacement at matched progress. Default trial enabled. Remaining link interpolation must compare native segment merging and actual path curvature.

Rev64 focus1 2+19+14 PASS: non-collinear curve fixture, link off two segments/three initial path points, link on one segment/five points; actual childRoot advanced into second curve at index 1 versus 0. All seven Route downstream rows verified. Next ordinary FK provenance and remaining Option consumers.
