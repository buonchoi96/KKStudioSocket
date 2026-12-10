# KKStudioSocket goal checkpoint - revision 60 (focused verified)

Overall INCOMPLETE. Entry 08405e0 clean/pushed, runtime free. Native StudioScene.OnClickAxis binding verified: exact active button with sole persistent void callback, owner and axis image identity, no runtime listeners. Added nativeOption setAxis with exact observed button ID/prior state, explicit desired bool, modal/palette/observer guards, native workInfo.visibleAxis, physicsRaycaster, icon color and subcamera cullingMask readback. Focus `single-agent-rev60-axis-line-focus1`: 2 smoke +120 registration groups PASS, all 116 prior groups retained, four new (axis restoration and actual FK line x2). Both stock fixtures start axis/raycaster false; native button enables both, line on 60 actual GL segments over three original render frames, off zero over three original frames, observer hooks removed, KKUS prefix retained, exact axis/line restoration. 972 pose hashes/absent voice dir, 82 card/17 media/130 scene hashes unchanged, 24 exact states independently rehashed, all stderr empty, zero matched runtime/Unity diagnostics, Studio closed/gate free. Two coverage rows promoted; 997/1340 PASS,102 UNIMPLEMENTED,32 IMPLEMENTED_UNVERIFIED,209 UNMAPPED; native 375/440 PASS,45 UNIMPLEMENTED,20 IMPLEMENTED_UNVERIFIED. KK staged/installed SHA256 78A6245CB3BD883D1C5A0F15108C9F1004DA8BC9DD2E2DAB2C546D803DDC6BB8, isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Next make line test default and verify full 73-script regression (expected 1044 groups, +38 over Rev55 1006), identify exact ordinary stock FK item fixture via catalog and asset source, verify item renderer. Then remaining native Route/Option downstream and Voice controls. No plugin upgrades or KKS runtime claim.

---

# KKStudioSocket goal checkpoint - revision 59 (build verified, line trial pending)

Overall INCOMPLETE. Entry a57d53f clean/pushed; Rev58 2+116 focused PASS retained. FK panel tests now default, line trial opt-in KKSTUDIOSOCKET_VERIFY_FK_LINE=1. Added bounded native FK line observer: exact selected visible FK actor, line preference, three rendered frames, 5-second timeout, Harmony Draw(OCIChar) scope and DrawLine(Vector3,Vector3,Color) postfix counts, OnPostRender original execution count, own hook cleanup. Focus1 rejected existing renderer patch; source/IL audit of KKUS HideFKLinesWithAxisHooks identified native prefix gating on physicsRaycaster.enabled, retained exact prefix. Focus2 observed three frames, zero draws/segments and clean unpatch. Focus3 moved observation to Manipulate, confirmed three callbacks but zero original frames, zero segments, clean unpatch. Native original remains suppressed by KKUS; no line PASS. All three failed runners terminal/reconciled, each 24 exact states rehashed, 82/17/130 hashes unchanged, 972 pose count/absent voice dir, no residual fixture or matched diagnostics; no final pose manifest marker. Male FK controls passed in all three partial runs, no new dual fixture completion. Final diagnostic fkLineContext returns native workInfo.visibleAxis and physicsRaycaster.enabled; staged build PASS not deployed. KK staged EE8B9FE6EAB529C60F3D1CAE2C619E453DCAE26C78BB1D5E1C9F83EB7AF412D1; installed focus3 FDAECBBC299A56C9A26E4AD04AD206D78869FE0B3D1C3A8EE073D9D228778363; isolated JSON unchanged. Coverage 995/1340 PASS, 103 UNIMPLEMENTED,33 IMPLEMENTED_UNVERIFIED,209 UNMAPPED; native 373/440 PASS,46 UNIMPLEMENTED,21 IMPLEMENTED_UNVERIFIED. F free 1807220736 bytes. Next verify native axis context and exact StudioScene.OnClickAxis callback (toggles visibleAxis and CameraInfo.axis; audit actual UI binding), enable axis via native callback then test observer with actual original frames and segments; restore axis preference. Run default 116-group baseline and line trial, safe item renderer and full regression. No override of KKUS prefix; no plugin upgrades/KKS claim.

---

# KKStudioSocket goal checkpoint - revision 58 (focused verified)

Overall INCOMPLETE. Entry bb0171a clean/pushed, runtime free. Focus1 captured exact ActiveKinematicMode patch set: CameraFrameMask and FKIK prefixes, Stiletto, KKABMX and FKIK postfixes, no transpilers/finalizers. Installed IL: CameraFrameMask masks frames, KKABMX sets NeedsFullRefresh on selected character, FKIK restores combined mode only during ChangeChara when previously both modes enabled; Stiletto enumerates all registered HeelInfos and reloads each chaControl. Focus2 rejected nonempty heel registry, corrected to exact selected chaControl identity for every entry (no foreign owners), retaining exact patch set and inactive IK guards. Both failed runners reconciled, 24 states rehashed each, 82/17/130 hashes unchanged, 972 pose count and absent voice dir, no residual fixtures or matched diagnostics, no final manifest marker for failures. Focus3 `single-agent-rev58-fk-panel-focus3`: 2 smoke +116 registration groups PASS (98 retained, 18 new), both stock fixtures native FK root/function/seven group flags/actual active guide counts and restoration. All 972 pose hashes and absent voice dir, 82 cards/17 media/130 scenes unchanged, 24 states independently rehashed, zero stderr/matched diagnostics, Studio closed/gate free. Nine coverage rows promoted. Overall 995/1340 PASS, 104 UNIMPLEMENTED,32 IMPLEMENTED_UNVERIFIED,209 UNMAPPED; native 373/440 PASS,47 UNIMPLEMENTED,20 IMPLEMENTED_UNVERIFIED. Hidden native toggleVisible remains unavailable. Staged/installed KK SHA256 5DAB47084BC33B796C9F57D23FA893F6095E2AFEA24A8D70C19BF154A75CCBF0; isolated JSON unchanged. Next make verified FK test normal baseline and add bounded exact BoneLineCtrl observer (OnPostRender, Draw(OCIChar), DrawLine(Vector3,Vector3,Color)), verify line segments enabled/disabled/restoration, then safe FK item renderer. Full baseline 73/1006 retained; newer full pending. No arbitrary user pose or plugin upgrades/KKS claim.

---

# KKStudioSocket goal checkpoint - revision 57 (build verified; FK trial pending)

Overall INCOMPLETE. Reconciled prior report timeout: Rev56 3b9894f clean and pushed, 2+98 focused PASS; Rev55 916ceb3 full 73/1006 PASS. Rev57 exact native FK row 0, function/seven group bindings, FKCtrl.parts ABI, bone active counts and opposite IK guard implemented. Source confirms native toggleVisible is hidden in Init, exposed read-only. Focus1 failed before FK callback because IK helper assumed Kinematic root after Pose Close; fixed explicit root navigation. Focus2 opened native FK panel and discovered all eight bound toggles, consistent model and 124 male guides, but ActiveKinematicMode Harmony patch inventory differs from expected FKIK pair. No FK mutation or new PASS claim. Both terminal failed runners reconciled; 24 exact states independently rehashed per run, 82 cards/17 media/130 scenes unchanged, no residual fixtures, 972 pose count/absent voice dir, zero matched runtime/Unity diagnostics. Failed runs did not emit final pose manifest PASS marker. Added exact patch report kinematicPatches, keep unknown ABI fail-closed, trial tests opt-in KKSTUDIOSOCKET_VERIFY_FK_PANEL=1; default registration regression retains 98 expected groups. Final KK build PASS, staged SHA256 2FBD6D0741E297E7AFD049EFC808A82FCC7513D1B3D9F0F93AC4D4AD41B57F54, installed focus2 SHA256 4D9E3E798981594A56F33EA88760C360126F3F7FEEE4DC5D6BD4E719CA7C2427 (final build not deployed). JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Added nine implemented-unverified FK rows and one hidden visibility row unimplemented, coverage 986/1340 PASS, native 364/440; no new PASS. Next run explicit FK trial to capture actual patch report, audit exact installed callbacks, adjust only verified ABI, complete dual fixture native toggle and active guide verification. Then bounded actual line observer and safe ordinary FK item renderer. Preserve full 73/1006 and focused 98 baseline. No plugin upgrades or KKS runtime claim.

---

# KKStudioSocket goal checkpoint - revision 56 (focused verified)

Overall INCOMPLETE. Rev55 normal DAT 280da68 2+82 PASS; Rev55 full 916ceb3 73/1006 PASS, all Rev47 scripts retained. Rev56 adds nativeOption fkCharacterGuides exact live character ID and bounded group pagination, native FKCtrl.parts ABI validation, full normal/highlight/material/emission readback. Corrected FKItemGuides native RGB*.75/alpha .25 conversion and pagination; actual item renderer still unverified. Focus1 failed only because shared validator returns invalid_pagination before adapter, not invalid_value; terminal reconciliation verified 24 restored states and user hashes, no residual fixtures/diagnostics, no final pose manifest marker. Focus2 `single-agent-rev56-fk-render-focus2`: 2 smoke + 98 registration groups PASS, both stock fixtures; all 82 previous groups retained, 16 additional (seven FK renderer groups and FK item catalog pagination x2). Actual normal/highlight/material/emission colors changed/restored, non-target model preferences unchanged. Catalog 285 rows, bounded pagination. Full 972 pose hashes and absent voice directory, 82 card/17 media/130 scene hashes unchanged, 24 exact states independently rehashed, zero stderr/matched diagnostics, Studio closed/gate free. Coverage 986/1330 PASS, 103 UNIMPLEMENTED, 32 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED. Native 364/430 PASS, 46 UNIMPLEMENTED, 20 IMPLEMENTED_UNVERIFIED. Eight rows promoted. Staged/installed KK SHA256 E920B9FC73629C88E4CB75632FB6D44610863C077F3B16B51048B75F156B2E04, isolated JSON unchanged. F ~1.82 GB. Full baseline 73/1006 retained, latest Rev56 full not yet run. Next native FK panel function/visibility and actual FK line segment observer, safe ordinary FK item renderer fixture; read docs/native-fk-renderer-plan.md. Then native Route downstream and remaining native controls. No arbitrary pose, KKS runtime or plugin upgrades claim.

---

# KKStudioSocket goal checkpoint - revision 55 (full verified)

Overall INCOMPLETE. Normal DAT focus 280da68 2+82 PASS (25 states including original PoseTools config exact restoration). Full `single-agent-rev55-full1`: 73/73 scripts, 1006 PASS groups, all 73 exact Rev47 script names retained; 72 unchanged counts and registration +42 (82 total), 15 distinct native light variants retained. Both stock fixtures verified normal PNG Load (trialEnabled=false), exact model and post-frame time; no arbitrary/cross-session/character pose load. 972 preexisting pose hashes and absent voice directory, 82 card/17 media/130 scene hashes unchanged; 24 exact preference/cache states independently rehashed, all stderr empty, zero matched runtime/Unity diagnostics; Studio closed/gate free. Coverage unchanged 978/1330 PASS, native 356/430. Staged/installed KK SHA256 ED2B0A4D4A9124E3BD972E3BB4FE6273C5578A02E2E8550D0BFCB3119E0551C5; isolated JSON unchanged. Full build hash differs from focused build (fresh build), both installed/staged exact matched. F ~1.82 GB. Source audit `docs/native-fk-renderer-plan.md` documents actual FK guide RGB .75/alpha .25 conversion, exact material and GL segment consumer, FK panel callbacks and route downstream tween fields. Next native FK guide renderer readback and safe fixture tests; preserve 1006-group baseline. No KKS or plugin upgrades.

---

# KKStudioSocket goal checkpoint - revision 55 (normal DAT verified)

Overall INCOMPLETE. Entry Rev54 edc9fbf verified clean/pushed. Removed DAT trial-only restriction, retained exact same-runtime/character saved file, current hash/selection/patch ABI, paused animator and post-frame model/time verification. Discovery reports datEnabled/pngEnabled. Focus `single-agent-rev55-pose-dat-normal1`: 2 smoke + 82 registration groups PASS both stock fixtures, trialEnabled=false and datEnabled=true, exact native DAT Save/Load/select/delete and speed pause/restore. 972 pose hashes/absent voice dir, 82 card/17 media/130 scene hashes unchanged; 25 exact states independently rehashed including original PNG config, zero stderr/matched diagnostics, game closed/gate free. Coverage unchanged 978/1330, native 356/430; DAT Load evidence upgraded to normal route. Staged/installed KK SHA256 2BCD6D61BCC16F21D3F0648F2F8A39BEB6F0BE7868503AD91B259CAD6BF369D5, isolated JSON unchanged. F ~1.85 GB. Next full regression under restored PNG config without trial flag; compare all 73 Rev47 scripts and 964 groups, registration 82 expected (42 new over Rev47). No cross-session/character or arbitrary pose load claim. Native FK downstream/Route/Option behavior, positive Pose Close and voice playback remain.

---

# KKStudioSocket goal checkpoint - revision 54 (focused verified)

Overall INCOMPLETE. Entry Rev53 1844af9, Rev52 f8e3618 committed and pushed. Rev54 savePoseRegistration honors actual PoseTools saveFormat (PNG or DAT) and requires format confirmation for DAT. DAT native reserved timestamp write at root, bounded full native model/KKEx verification, non-overwriting move into current folder (or reserved root file), exact native refreshed row. PNG same-session/character paused load enabled by default, DAT load remains explicit trial; normal PNG route on final binary not yet exercised. Added optional -VerifyNativePoseDat fixture mode to runner, exact backup and restoration of PoseTools config, default runner unchanged. Focus `single-agent-rev54-pose-dat-focus1`: 2 smoke + 82 registration groups PASS, both stock fixtures; real DAT Save 3670/3552 bytes, 200-byte KKEx extension each, exact DAT selection, actual IK mutation then native DAT Load and post-frame full model/time readback, native cancel/confirm deletion, speed restore. Shared prior groups retained; format-specific PNG evidence remains Rev53. 972 pose hashes and absent voice dir unchanged, 82 card/17 media/130 scene hashes unchanged, all 25 exact states independently rehashed including original PNG-enabled config, no stderr or matched diagnostics, Studio closed/gate free. Coverage 978/1330 PASS, 110 UNIMPLEMENTED, 33 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED. Native 356/430 PASS, 53 UNIMPLEMENTED, 21 IMPLEMENTED_UNVERIFIED. Two additional PASS rows (DAT Save and DAT Load), one new mapped row. Staged/installed KK SHA256 5AC64C28018CABA980874DB6ABD853BEF5E6A26B0E93E9773BBA0DE89CF5B828, isolated JSON unchanged. F ~1.86 GB. Next: enable normal DAT load only for exact already-verified scope, run default PNG full 73-script regression (registration expected 82 groups; compare Rev47 73/964 and Rev53 82 groups); run DAT mode without trial flag to verify normal route. No arbitrary/cross-session/cross-character pose or running animation Load claim, positive Pose Close and Voice playback pending. No KKS or plugin upgrades yet.

---

# KKStudioSocket goal checkpoint - revision 53 (focused verified trial)

Overall INCOMPLETE. Entry Rev52 f8e3618, 2+76 groups PASS. Trial1 failed only synchronous normalized time (delta 1.80138588); exact animation IDs, IK/FK flags, expression and all transform values matched. Reconciled failed own runner, 24 states rehashed, 82/17/130 hashes unchanged, 972 pose count and absent voice dir, no residual fixtures or matched diagnostics. Added exact native Animation root 2 and OnEndEditSpeed input callback, model/slider/Animator readback; paused native speed required for precise load. Native load dispatch returns pending ticket; exact selected target/hash and same character, stable model key and normalized time delta <=0.001 verified after >=2 frames within 60 frames/5s, no silent mutation success. Trial2 `single-agent-rev53-pose-load-trial2`: 2 smoke + 82 registration groups PASS, both stock fixtures. Six additional groups (speed pause/restore and native PNG Load x2). All 76 Rev52 groups retained, exact native model restored after actual IK change, normalized time verified after frame update, PNG lifecycle preserved. 972 pose hashes and absent voice directory unchanged, 82/17/130 hashes unchanged, 24 exact states independently rehashed, all stderr empty, zero matched diagnostics; game closed, gate free. Three coverage rows promoted (one Load and two new Animation root/input). Coverage 976/1329 PASS, 111 UNIMPLEMENTED, 33 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED. Native 354/429 PASS, 54 UNIMPLEMENTED, 21 IMPLEMENTED_UNVERIFIED. KK staged/installed SHA256 A8A2ED122860C645869330C7658B826767A072C99F5BEEA10A9EEDAB01065B33, isolated JSON unchanged. F ~1.86 GB. Load verified only explicit trial, same live character and runtime-owned saved PNG, paused speed; default disabled remains until normal-route verification. Arbitrary pose, cross-session/character, DAT Load and moving animation unsupported. Next enable exact verified scope by default and E2E, add DAT Save route honoring current PoseTools config and exact config restoration in separate fixture runner; full regression pending.

---

# KKStudioSocket goal checkpoint - revision 52 (focused verified)

Overall INCOMPLETE. Reconciled prior report timeout: HEAD and origin/main were 2727b88, clean, runtime gate free, no Studio/listener. Rev52 focus `single-agent-rev52-ik-focus1` 2 smoke + 76 registration groups PASS, both stock fixtures; 14 new IK groups (function, five individual groups and master x two), exact root binding/flag/UI readback. Native master OR semantics verified. Default unverified Pose Load guard rejected mutation on both fixtures; native IK restored afterward; no positive load claim. All 62 Rev50 groups retained; 972 pose hashes and absent voice directory unchanged, 82 card/17 media/130 scene hashes unchanged, 24 states independently rehashed, stderr empty and zero matched runtime/Unity diagnostics; Studio closed, gate free. Coverage 973 PASS / 111 UNIMPLEMENTED / 34 IMPLEMENTED_UNVERIFIED / 209 UNMAPPED, 1327 total; native 351 PASS / 54 UNIMPLEMENTED / 22 IMPLEMENTED_UNVERIFIED, 427 total. Eight IK controls promoted. Staged/installed KK SHA256 AC6A9E134FDF12B54CDA2E6B0C5A781BD055FB1CF1E60F33A9AE56C75D949D21; isolated JSON SHA256 unchanged. F ~1.90 GB. Next explicit Pose Load trial with detailed model/time delta. Preserve Rev47 full baseline 73/964, Rev52 focused 76+2. DAT Save still pending.

---

# KKStudioSocket goal checkpoint - revision 51 (build verified, runtime pending)

Overall INCOMPLETE. Last verified Rev50 commit 44aa1c3, focus 2+62 PASS; Rev47 full 5173b2d 73/964 remains. Added exact native IK root/function/master/five group bindings with current model key and native UI/model readback. Native master uses OR of group flags; reject ambiguous true in mixed state, explicit off then on. Four Rev51 focus attempts failed: focus1 wrong AND master assumption and cleanup while in IK; focus2 all seven male IK toggles passed but Load patch set unknown; focus3 runtime ABI inventory obtained, male guard and PNG lifecycle passed, Python cleanup variable shadowed roots helper; focus4 corrected ABI and reached actual native Load, but exact model/time readback failed. All four own terminal tickets reconciled, 24/24 restored states independently rehashed each run, 82 cards/17 media/130 scenes unchanged, no matched runtime/Unity diagnostics, no residual fixture directories, 972 pose files and absent voice dir. Failure tests did not emit final manifest PASS marker; do not claim independent successful pose hash suite. No new PASS credit. Added eight explicit native IK rows implemented-unverified; Pose Load changed to implemented-unverified. Coverage 965 PASS / 111 UNIMPLEMENTED / 42 IMPLEMENTED_UNVERIFIED / 209 UNMAPPED, 1327 total. Native 343 PASS / 54 UNIMPLEMENTED / 30 IMPLEMENTED_UNVERIFIED, 427 total.

Final corrected build includes read-only poseLoadAbi exact runtime patch report, explicit environment trial guard (KKSTUDIOSOCKET_VERIFY_POSE_LOAD=1 and runner fixture ID), same live character and exact adapter-generated file/hash/rig/animation guard, exact selection including CharaStateX guide keys and Ctrl guard, compact readback difference diagnostics for flags/transform keys/time. Default regression tests fail-closed unverified Load and restores the body toggle natively; explicit trial executes native Load. Final build SHA256 2DB65EED92F7D94AB331A685299354214CC559F4ADCFB0C816762023C810D623 staged, not deployed; last installed focus4 build differs. Default corrected tests not yet run. Isolated JSON unchanged. F free ~1.90 GB, no cleanup claim. Next: run default focused registration (expect 76 registration groups +2 smoke, both fixture sexes) to verify IK without Load mutation, promote exact eight rows if complete; run explicit trial with inherited environment before launch, diagnose model/time delta and verify post-frame readback without weakening expected model. Then DAT Save and full regression. Do not run simultaneous runners or load user pose data.

---

# KKStudioSocket goal checkpoint - revision 50 (focused verified)

Overall INCOMPLETE. Entry Rev49 b917c37 and Rev48 e32d30d committed/pushed; Rev47 full 5173b2d 73/964 retained. Added poseModel and savePoseRegistration for known installed PoseTools PNG/name-prefix config with exact Save/ExtendedSave Harmony ABI, bounded filename, exact folder/name/count/button and stable native model key. Native callback uses isolated unique stage through temporarily scoped CurrentDirectory, exclusive native DAT fallback timestamp placeholder, full native PNG payload/model and bounded KKEx extension verification, exclusive File.Move publish, original directory restore and native InitList refresh. No screenshot or user pose file included in evidence. Focus `single-agent-rev50-pose-save-focus1`: 2 smoke + 62 registration groups PASS, both stock fixtures; six new groups (native actual PNG Save, exact PNG select, native cancel/confirm PNG delete). Native files 18999/19249 bytes, 200-byte extension each, complete base model and native refreshed row/hash readback; stale model key rejected; all 56 Rev49 groups retained. 972 pose hashes and absent voice directory unchanged, 82 cards/17 media/130 scenes unchanged, 24/24 exact states independently rehashed, all stderr empty, zero matched diagnostics, Studio closed, gate released. Staged/installed KK SHA256 3CA3F45836B6C6A38EFE0F8464C0168CF0EC4EA6D23A77360BC0E44CC7A7205F, isolated JSON unchanged. Coverage 965 PASS / 112 UNIMPLEMENTED / 33 IMPLEMENTED_UNVERIFIED / 209 UNMAPPED, 1319 total; native 343 PASS / 55 UNIMPLEMENTED / 21 IMPLEMENTED_UNVERIFIED, 419 total. Existing PNG Save plus two explicit PNG file variants promoted, DAT Save variant separately mapped as unimplemented. No full regression on latest three changes yet. F free ~1.06 GB.

Next: implement bounded native Pose Load for actual owned saved PNG/DAT fixtures. Use exact selected file/key/hash and known loaded patch owners, validate full base payload, animation IDs and IK/FK keys against live target; scrutinize ExtendedSave KKEx payload before native deserialization, verify actual changed model and safe animation/readback, not only callback return. Do not load header-only DAT fixture or arbitrary preexisting user poses in E2E. Add safe DAT Save route and positive Pose Close if enabled; Voice playback only with verified ordinary safe asset. Full 73-script regression after next compatible slices. Preserve existing coverage and native-first order; no KKS runtime or plugin upgrade claim.

---

# KKStudioSocket goal checkpoint - revision 49 (focused verified)

Overall INCOMPLETE. Entry Rev48 e32d30d, full Rev47 5173b2d 73/964 retained. Added nativeCharacterStatus poseFolders/navigatePoseFolder, exact installed PoseTools InitList Harmony prefix/postfix identity, active owner folder root and live child/parent closure binding, ordinary directory containment and reparse guard, opaque folder/node keys. Existing registration catalog/selection/delete now use exact current pose folder, original native or exact PoseTools row closure; DAT/PNG extension discovery allowed only for pose. Focus `single-agent-rev49-pose-folders-focus1`: 2 smoke + 56 registration groups PASS, both stock fixtures, all 46 Rev48 groups retained. Ten new groups: owned child folder, exact owned DAT metadata-only selection, native modal cancel/confirm and parent navigation/restore on both fixtures. No Pose Load or Save attempted; fixture deliberately header-only for selection/delete, never loaded. PNG positive selection/deletion unverified, no private folder entered. 972 pose file hashes and absent voice directory unchanged; 82 card/17 media/130 scene hashes unchanged, 24/24 exact states independently rehashed, all stderr empty, zero matched diagnostics, Studio closed, gate released. Staged/installed KK SHA256 9878ED90C765D8BBA4A2D8612F4E27EAAC4B21DE9ECA7041C26FAAAC275CFB7C, isolated JSON unchanged. Coverage 962 PASS / 112 UNIMPLEMENTED / 33 IMPLEMENTED_UNVERIFIED / 209 UNMAPPED, 1316 total. Native 340 PASS / 55 UNIMPLEMENTED / 21 IMPLEMENTED_UNVERIFIED, 416 total. Four existing pose controls promoted and two newly mapped folder controls. Pose Save/Load and positive Close pending, Voice playback pending. F free ~1.10 GB. Next verify native Pose Save/Load with exact safe serialized owned stock fixtures and installed PoseTools/ExtendedSave ABI, never load user data in E2E; preserve all 56 registration assertions and full baseline.

---

# KKStudioSocket goal checkpoint - revision 48 (focused verified)

Overall INCOMPLETE. Rev47 full baseline 5173b2d, 73/964 retained. `single-agent-rev48-voice-rows-focus1` 2 smoke + 46 registration groups PASS on both stock fixtures. Native voiceRows/changeVoiceRow expose paginated exact native node/button IDs, whole-list SHA256 (owner, selected/playback index, IDs, node identity and indicators), native select/delete/delete-all callbacks; stale key/button, earlier-row deletion and selected Delete All guards verified. No active playback, no arbitrary audio or user file mutation. Exact surviving model/node identity and selection readback, DeleteAll requires no selected/playback index. All 40 Rev47 registration groups retained; 972 pose files and absent voice directory unchanged; 82 card/17 media/130 scene hashes unchanged, 24/24 states independently rehashed, all stderr empty, zero matched diagnostics, Studio closed, gate released. Coverage 956 PASS / 112 UNIMPLEMENTED / 37 IMPLEMENTED_UNVERIFIED / 209 UNMAPPED, 1314 total. Native 334 PASS / 55 UNIMPLEMENTED / 25 IMPLEMENTED_UNVERIFIED, 414 total. Three VoiceControl rows promoted; playback pending. Next: exact PoseTools folder navigation and file row selection on owned fixtures; no Pose save/load credit until tested. F free ~1.14 GB.

---

# KKStudioSocket goal checkpoint - revision 47 (full verified)

Overall INCOMPLETE. Entry 7e22312 reconciled; focus3 commit 1c380df retained. Authoritative `single-agent-rev47-full1`: 73/73 scripts, 964 PASS groups (+40 versus Rev44); all 72 previous scripts retained, 15 exact light variants, 40 Voice/Pose registration groups including both stock fixture sexes and native Voice load/import/nonempty save/delete modal cancel/confirm. 972 existing pose files and absent voice directory unchanged by registration manifest. 82 user cards, 17 media and 130 scenes unchanged; 24/24 preference/cache states independently rehashed. All 73 test stderr and runner stderr empty, zero matched BepInEx/Unity diagnostics, Studio closed, port free and gate released. Backup `bin/ui-regression-pretest-20261210-035302904`. Staged and installed KK SHA256 `0C3B78984B8A8F4755AFC31BCF1718A56C2539F81128ED9CDA822B1D4D06D1E6`; isolated JSON SHA256 `82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1`. Full hash supersedes focused hash below. Coverage unchanged from focus3: 953 PASS / 115 UNIMPLEMENTED / 37 IMPLEMENTED_UNVERIFIED / 209 UNMAPPED, 1314 total; native 331 PASS / 58 UNIMPLEMENTED / 25 IMPLEMENTED_UNVERIFIED, 414 total. No KKS runtime, playback or plugin upgrade claim.

Added source-only `docs/native-pose-tools-compatibility-plan.md` with installed PoseTools SHA256, exact Harmony file/folder closures, ordinary-directory guards, native owned-fixture navigation, save/load compatibility constraints. Root has zero direct DAT/PNG, seven subfolders; 972 files recursive, so empty native list is expected. No user pose file loaded or selected. VoiceControl remaining row/transport source audit in `docs/native-voice-registration-plan.md` identifies native stale selected/playback index behavior and selected-guide scope for PlayAll/StopAll. No new PASS from source audit. F free ~1.15 GB; retained historical source/dependency archives and restoration backups. Next: implement exact VoicePlayNode selection/delete/delete-all on metadata-only stock fixtures with list/node hash and native index guards; PoseTools folder discovery and owned folder navigation, then safe pose Save/Load/Delete E2E. Preserve 73/964 baseline; native-first before plugin upgrades.

---

# KKStudioSocket goal checkpoint - revision 47 (focused verified)

Overall INCOMPLETE. Entry commit 7e22312 clean/pushed; previous turn report not accepted, implementation retained. Focus `single-agent-rev47-voice-operations-focus3`: 2 smoke + 40 registration groups PASS on both stock fixtures; corrected fully qualified Studio.CheckScene/VoiceNode binding, native modal cancel and confirm with exact owner/token/row/hash, stale confirmation guards. Native load nonempty and replace empty, import append and nonempty save (76/78 bytes) verified against exact metadata model/UI/file readback; no audio playback. All Rev46 assertions retained. 972 pose file hashes and absent voice directory preserved, 82 card/17 media/130 scene hashes unchanged, 24/24 exact states independently rehashed, all stderr empty, zero matched diagnostics, Studio closed, gate released. Staged and installed KK SHA256 464B3974DAEFA67AA55E4007CA9A6E2C18E08348648107C100360135A84C6B97; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Six newly proven VoiceRegistrationList rows promoted (all ten mapped rows now PASS in supported scope). Pose Close/select/delete modal still not positively verified. Coverage 953 PASS / 115 UNIMPLEMENTED / 37 IMPLEMENTED_UNVERIFIED / 209 UNMAPPED, 1314 total. Native 331 PASS / 58 UNIMPLEMENTED / 25 IMPLEMENTED_UNVERIFIED, 414 total. Rev44 full 72/924 remains authoritative pending expanded 73-script full regression. No plugin upgrade or KKS runtime claim.

Next: full regression with registration test, then inspect PoseTools patched registration list (native catalog empty despite preexisting files); preserve plugin behavior and verify owned pose fixtures before crediting Pose operations. F free ~1.1 GB; old build snapshots and dependency archives retained because they contain historical source or dependency evidence.

---

# KKStudioSocket goal checkpoint - revision 47 (build verified, runtime pending)

Overall INCOMPLETE. Entry Rev46 8f81607 clean/pushed. Implemented guarded Voice metadata, exact selected registration SHA256, native Load/Import with bounded binary preflight and locked read, model/UI readback, and Voice/Pose Delete modal state/token/cancel/confirm. Focus1/2 both failed at modal identity after male nonempty load, import, nonempty Save and replacement observed PASS groups. Compiled IL showed unqualified CheckScene resolved global CheckScene, not Studio.CheckScene. Focus2 diagnostic produced two adapter NullReferenceExceptions; both own terminal tickets reconciled, 24 exact states rehashed, 82 card/17 media/130 scene hashes unchanged. Focus2 four owned residual fixture files proved via binary header/name/record relationships and removed; voice folder restored absent, pose count 972 (pose hash recheck interrupted on focus2). Corrected fully qualified Studio.CheckScene/VoiceNode, null-safe diagnostics and nested fixture cleanup; KK Release builds, staged SHA256 393B8BFBC3D83D84F19AE9AA25D93BAB2A9D0DBF93707032DF3774263368EDDD, isolated JSON unchanged. Corrected build not yet deployed or runtime verified. No new PASS credit; coverage 947/1314, native 325/414. Eight new implemented-unverified rows. Rev46 last verified focused build and Rev44 full 72/924 remain authoritative. F free ~0.86 GB; preserve dependencies and evidence.

Next: run FocusNativeRegistration with unique prefix single-agent-rev47-voice-operations-focus3, verify both fixture sexes, modal native buttons and hash manifests, fix any failures, then promote exact proven rows. Audit safely regenerable artifacts before next large run (F low). Pose save/load pending, no user pose/audio operations or plugin upgrades. GitHub PoseTools source and local plugin inventory require compatibility investigation.

---

# KKStudioSocket goal checkpoint - revision 46 (focused verified)

Overall INCOMPLETE. Rev45 committed/pushed 14d29d0. Added native registration catalog and exact row selection, plus native Voice SaveList with exclusive timestamp placeholder, scoped Harmony timestamp hook and full serialized model/file/row readback. No arbitrary path input; existing Harmony owner fails closed. Focus `single-agent-rev46-registration-files-focus1`: 2 smoke + 28 registration groups PASS on male/female stock fixtures, including all Rev45 assertions, exact native empty Voice save (46/48 bytes), pagination and stale key/count guards, exact native selection/Load-Import-Delete enabled indicators. Native Pose catalog empty on both fixtures; positive Pose selection remains unverified. Nonempty Voice save and collision retry unverified. Native Load/Import/Delete and Pose save/load not implemented. Only owned fixture bytes removed by Python after readback; not native Delete credit. 972 preexisting pose files and absent voice directory manifest unchanged, 82 cards/17 media/130 scenes unchanged, 24/24 preference/cache states independently rehashed, no stderr or matched BepInEx/Unity diagnostics; game closed, port free, gate released. KK staged SHA256 6EF446F5DDC160F66D8445EE790F869C73376F140B8DA7B55F63CFD9CD74EF0C; isolated JSON unchanged. Full baseline remains Rev44 72/924; expanded registration test in full runner, not yet full verified.

Coverage 947 PASS (+9 from Rev44), 123 UNIMPLEMENTED, 35 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED, 1314 total. Native 325 PASS / 66 UNIMPLEMENTED / 23 IMPLEMENTED_UNVERIFIED, 414 total. Two new enumerated rows (Pose kinematic and nonempty Voice Save), all previous PASS retained. Next: native Voice load/import on safe nonempty metadata-only fixtures and exact native modal cancel/confirm deletion, Pose save/load and select on owned fixture, preserving exact manifests. No user audio playback, no KKS runtime or plugin upgrades claimed.

---

# KKStudioSocket goal checkpoint - revision 45 (focused verified)

Overall INCOMPLETE. Entry Rev44 full 2e36df9 (72/924). KK-only nativeCharacterStatus registration actions added in partial adapter; exact selected character/guide/controller, root/kinematic persistent bindings and runtime listener guards. Focus `single-agent-rev45-registration-focus2`: 2 smoke + 22 registration groups PASS, both male/female stock fixtures. Native Voice root, expansion/sprite, repeat full enum roundtrip, registration open and Close, Voice/Pose input end-edit and Save availability, Pose kinematic root/row and native root switch verified. Pose Close is bound but disabled on both; guard verified, positive mutation unverified. Focus1 failed on Close availability, own terminal ticket reconciled; empty voice directory restored to absent. Focus2 manifests all 972 pose files and absent voice directory unchanged; 82 card/17 media/130 scene hashes unchanged; 24/24 exact states independently rehashed, all stderr empty, zero matched diagnostics, Studio closed, gate released. No disk registration save/load/import/delete or playback exercised. Full baseline Rev44 remains authoritative; new test added to full runner (73 intended scripts).

Coverage: 945 PASS (+7, including newly enumerated Pose kinematic row), 126 UNIMPLEMENTED, 33 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED, 1313 total. Native 323 PASS / 69 UNIMPLEMENTED / 21 IMPLEMENTED_UNVERIFIED, 413 total. All prior PASS preserved. Next: exact native registration row/file identity, save/load/import/delete on owned fixture files with collision prevention and native modal ownership, plus actual model/readback; preserve user manifests and isolated JSON. No KKS runtime or plugin upgrade claim.

---

# KKStudioSocket goal checkpoint - revision 44 (full verified)

Overall INCOMPLETE. Entry Rev43 be118e3; focused Workspace visibility commit a5f2a7f retained. Authoritative `single-agent-rev44-full1`: 72/72 scripts, 924 PASS groups (+19 versus Rev41). All 71 Rev41 scripts retained; expanded native Add catalog 33 groups including all 15 exact live light variants; new Workspace toolbar 7 groups including native close/reopen and five supported mutations. All 72 test stderr files and runner stderr empty. 82 card, 17 media, 130 scene hashes unchanged, 24/24 exact preference/cache states independently rehashed, zero matched BepInEx/Unity diagnostics, Studio closed, port free, runtime gate released. Backup `bin/ui-regression-pretest-20261210-022748543`. Full run rebuilt and verified staged/installed KK SHA256 722CB6AD19ADDFEEAFA7780CBEEE2F37BFBE83E037C7D8A5E35B2A9AD8478668; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Full run hash supersedes the focused build hash below; no KKS runtime or plugin upgrade claim.

Coverage 938 PASS / 133 UNIMPLEMENTED / 32 IMPLEMENTED_UNVERIFIED / 209 UNMAPPED, 1312 total. Native 316 PASS / 76 UNIMPLEMENTED / 20 IMPLEMENTED_UNVERIFIED, 412 total. WorkspaceCtrl's nine mapped callbacks verified in initial bounded scope; broader object variants remain limited. Source-only native Voice/Pause registration audit in `docs/native-voice-registration-plan.md`: exact controller/row/target identities, native file save/load/import/delete callbacks, protected manifests, modal resolution and safe fixture slices. No new Voice/Pause PASS. Read-only directory counts: voicelist absent, pose 972 files; no user pose loaded, moved or deleted. Prior ENV panel disabled; no forced callbacks. F free about 1.48 GB; retained all 151 restoration backup directories (~55 MiB) and dependency/preflight archives because of evidence value; no cleanup needed for the completed run.

Next: implement guarded native Voice/Pause root discovery, expansion, registration open/close and name guard with disposable stock fixtures, then exact owned-file save/load/import/delete using safe manifest restoration. Continue native gaps before upgrades. Preserve 72-script/924-group full baseline, light variants and isolated JSON.

---

# KKStudioSocket goal checkpoint - revision 44 (focused verified)

Overall INCOMPLETE. Entry Rev43 be118e3, clean and pushed, prior reporting failed validation only. Implemented nativeWorkspace.setToolbarVisible and corrected toolbarState.visible from GameObject active to native flag/Canvas/active readback. Exact WorkspaceCtrl Close runtime listener and Button List persistent StudioScene.OnClickDraw(1) integer binding discovered from imageWork ancestors. Guard current flag, desired boolean, exact live button, native availability, consistent sprite and busy state; idempotent requests do not invoke callback. Verify flag/Canvas/sprite and unchanged scene/selection. Focus `single-agent-rev44-visibility-focus1`: 2 smoke + 7 toolbar + 4 hierarchy PASS, no stderr, 17 media and 130 scene hashes unchanged, 24 exact preference/cache restorations independently rehashed, zero matched diagnostics, Studio closed and gate released. Card files not exercised or hashed by this focus. Coverage 938 PASS / 133 UNIMPLEMENTED / 32 IMPLEMENTED_UNVERIFIED / 209 UNMAPPED, 1312 total; native 316 PASS / 76 UNIMPLEMENTED / 20 IMPLEMENTED_UNVERIFIED, 412 total. All nine mapped WorkspaceCtrl callbacks verified in initial supported scope. No plugin upgrade or KKS runtime claim. Staged KK SHA256 30AF7E856683B9CDA90AEF0AA9D9404E0BD51C014AD6911A7E131C2F11C2C8B3; isolated JSON unchanged. Rev41 full 71/905 still authoritative until expanded full run completes.

Next: expanded full regression, retain all Rev41 scripts and all 15 light variants. Then remaining native Voice/Pause registration, Status, ENV and downstream controls. Preserve exact fixture/restoration and source evidence.

---

# KKStudioSocket goal checkpoint - revision 43 (focused verified)

Overall INCOMPLETE. Entry Rev42 5de38f9, 932 PASS. Implemented KK-only nativeWorkspace.toolbarState and invokeToolbar (parent/remove/copy/duplicate/delete). Exact WorkspaceCtrl field/runtime delegate, ordered native tree selection and guide set, whole-scene IDs, explicit confirmation, busy/native availability and supported ordinary stock cube/root-folder scope; no arbitrary callback API. Focus `single-agent-rev43-toolbar-focus5`: 2 smoke, 6 toolbar, 4 existing hierarchy groups PASS. Parent/unparent world-position preservation, native position/rotation copy with distinct unchanged scales, exact duplicate catalog/ID/transform/renderers, single-leaf delete and untouched sentinel verified. Parent clears tree+guide, Remove/Copy clear tree while retaining guide IDs. Close binding observed but action unsupported; actual Canvas flag and reopen binding pending. Current visible field is active hierarchy only, not true Canvas visibility. Earlier four failed focuses preserved and reconciled under transaction gate; corrected inherited private reflection, tree schema, guide semantics, position/rotation-only native copy. No credit from failed attempts.

Coverage: 937 PASS (+5), 134 UNIMPLEMENTED, 32 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED, 1312 total. Native 315 PASS / 77 UNIMPLEMENTED / 20 IMPLEMENTED_UNVERIFIED (412 total). Focus5 clean stderr, zero matched BepInEx/Unity diagnostics, 17 media/130 scene hashes unchanged, 24 exact preference/cache states independently rehashed; game closed, port free, gate released. No character-card operations/hashes in this focus. Backup `bin/ui-regression-pretest-20261210-021159440`. Staged KK DLL SHA256 98C1BED3CF7C2E9131447B37F57CF88AC70ECE50AF3F6AF8001BA001F15FA80D; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Full Rev41 71/905 remains authoritative; new toolbar script added to full suite, intended 72 scripts plus expanded lights, not yet run. KK build/deploy verified; no KKS build/runtime or plugin update claim this revision.

Next: finish Workspace Close/Reopen exact native binding, actual workInfo.visibleFlags[1]/canvasList.enabled and sprite readback, safe restoration; run focused E2E then full regression retaining all Rev41 scripts and Rev42 light coverage. Continue native-first gaps under current operator objective. See docs/native-workspace-toolbar-plan.md and docs/agent-reports/session-single-agent.md.

---

# KKStudioSocket goal checkpoint - revision 42 (focused verified)

Overall INCOMPLETE. Rev41 full regression remains authoritative (71/71 scripts, 905 assertion groups). Rev41 committed and pushed as e6d32f8 after previous-turn timeout reconciliation. Rev42 expanded the existing native Add catalog test, not the adapter or plugin binaries. `single-agent-rev42-light-focus1` passed 2 smoke + 33 Native Add assertion groups; all 15 known light variants verified, including the 12 previously unverified installed mod rows. Each exact unique live label and ID pair was validated, a stale label rejected, then native creation produced an OCILight with a real Light component and root readback; fixture was deleted and empty scene verified before the next operation. IDs changed again from Rev41; the 12 coverage keys now use exact label identities rather than volatile numeric IDs. The historical IDs and current verified IDs are retained in `docs/evidence/single-agent-rev42-light-focus1-light-identity-map.csv`. This maps observed unique labels, not an assertion of persistent underlying asset identity across sessions. Absent/ambiguous fixtures receive no PASS credit.

Coverage: 932 PASS (+12), 139 UNIMPLEMENTED, 32 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED, 1312 total. Native 310 PASS / 82 UNIMPLEMENTED / 20 IMPLEMENTED_UNVERIFIED, 412 total. Focused run clean stderr and matched diagnostics; 17 media/130 scene hashes unchanged, 24/24 preferences/cache independently rehashed. Studio closed, port free, gate released. This focus did not exercise character cards or hash their files; Rev41 full preserved all 82. No new full suite, KKS runtime or plugin upgrade claim. Backup `bin/ui-regression-pretest-20261210-014459978`. New light assertions are part of the existing full catalog test.

Next: implement remaining native Workspace toolbar actions using `docs/native-workspace-toolbar-plan.md`, prioritizing exact live button binding, ordered selection identity and disposable stock folder/cube fixtures. Verify native parent/remove/copy/duplicate/delete/close behavior with focused E2E and explicit guards; do not credit generic hierarchy operations as toolbar coverage. Continue remaining native gaps before plugin upgrades. Maintain full Rev41 baseline.

---

# KKStudioSocket goal checkpoint - revision 41 (full verified)

Overall INCOMPLETE. Entry Rev40 65ee640 plus single-agent focused changes. Reconciled the previous turn's completed runtime without relaunching it. Authoritative `single-agent-rev41-full1`: 71/71 scripts, 905 PASS groups (+54); all 69 Rev40 scripts retained, 30 Browser / 17 Status / 25 Material Character Scope groups. All 71 test stderr files empty. 82 card, 17 media and 130 scene hashes unchanged, 24/24 exact preference/cache states independently rehashed, no matched BepInEx/Unity diagnostics, Studio closed, port free, durable gate owner null. Backup `bin/ui-regression-pretest-20261210-012353385`. Installed/staged KK DLL SHA256 9DB2F7695A7AC9E31436B955140C3DA7E5D97AD6D7FBD47EC2391E6566C54063; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1.

Coverage: 920 PASS (+10 against Rev40; +7 against entry focused matrix), 139 UNIMPLEMENTED, 44 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED, 1312 total. Native 298 PASS / 82 UNIMPLEMENTED / 32 IMPLEMENTED_UNVERIFIED (412 total). Native Browser verifies exact nonempty item selection Load and homogeneous/mixed batch Change on both stock fixtures. Native Status verifies root, four section toggles, shoe type and disabled coordinate rejection; positive coordinate change remains unverified. Material Editor Character/Clothing/Hair dropdown scopes, row/renderer discovery and search verified; accessory scope absent, character mutations/persistence remain pending. No plugin upgrade or KKS runtime claim. Prior failed runs preserved. See `docs/agent-reports/session-single-agent.md` and focused/full evidence.

Next: remaining native-first work under current operator objective; investigate light catalog ID drift using live exact identities, and other native gaps (Workspace toolbar, sound and Status). Preserve Rev41 baseline and do not claim disabled or absent functionality as PASS.

---

# KKStudioSocket goal checkpoint - revision 40

Overall INCOMPLETE. Entry Rev39 183c62d (69/69 scripts, 845 groups). NativeAdd actual native Load/Change Character for male/female verified with exact live card row and token, explicit confirmation and complete scene IDs. Load currently requires empty tree/guide selection; Change requires exact single compatible target in both selection systems (StudioOptimizations compatibility). Independent characterObjectState verifies actual card/name, OCIChar identity, root/body presence and renderer counts. Native tree selection listener verified for both sexes; mismatched/multiple selections rejected. Stock presets are exact built-in asset bundles, with synthetic thumbnails and fixture names; no personal card preview/load/change. No third-party upgrade or KKS runtime claim.

Focused rev40-character-actions-focus: 2/2 scripts, 18 groups PASS (browser 16). Authoritative rev40-final-full: 69/69 uninterrupted scripts, 851 PASS groups; all 69 Rev39 scripts retained, browser expanded to 18 groups. Male 37 total/9 body renderers, female 49 total/10 body; identity retained on Change, unrelated cube transform unchanged. All final test stderr empty, zero matched BepInEx/Unity diagnostics, 82 preexisting card, 17 media, 130 scene hashes unchanged, 24 exact preference/cache states restored, Studio closed and port free. Backup bin/ui-regression-pretest-20261209-235937728. Installed/staged KK DLL SHA256 023AA98EE331B3F5CDE819A6DED5006C4CB1F5121E82164B8EE02894FC073592; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1.

Coverage 910 PASS (+6), 149 UNIMPLEMENTED, 42 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1310 total. Native 289 PASS / 91 UNIMPLEMENTED / 31 IMPLEMENTED_UNVERIFIED. Added 17 source-only Status/root callback rows; denominator not exhaustive. Reproducible scripts/Inspect-NativeCharacter.ps1 -> docs/native-character-callbacks.csv (54 named callbacks; SHA256 9AEBA51F727BA23667881AC5517CD75BBE88153AC78C57E56E54A1FF4E3DBAD7). Source evidence docs/rev40-source-evidence.md and docs/native-character-status-plan.md. GitHub IllusionFixes pinned 8a1709c source confirms tree selection patch.

Next P0: reconcile remaining native Character Browser refresh/reinitialization, OnDeselect/OnDelete independent readback and nonempty/multiple/guide-only selection variants with exact safe guards, no automatic user card loads. Plugin search/folder controls remain backlog. Then implement Native Character Status from native-character-status-plan.md, exact MPCharCtrl root visibility and selection identity, ordinary coordinate/shoe/accessory and section controls with stock fixtures. Continue Material Editor, Renderer Editor and remaining operator order in docs/OPERATOR-PRIORITIES.md. Preserve 69-script/851-group baseline, isolated JSON, dedicated exit fixture, exact user file/config restoration.

---

## Historical checkpoint (Rev39)


# KKStudioSocket goal checkpoint - revision 39 (full verified)

Overall INCOMPLETE. Entry Rev38 a95b7a9, 68/68 full scripts, 833 groups. P0 Native Character Browser: nativeAdd characterCatalog/characterState/selectCharacter/previewCharacter/sortCharacter implemented using exact native CharaList/CharaFileSort controller, callback, live row, selection, file metadata token and native sort bindings. Actual thumbnail and sort order verified for both sexes. Native Load/Change button bindings observed; actual character creation/replacement not implemented. No user card selected, previewed or loaded, no character model rendered in this test. Test-only native serialized metadata fixtures with synthetic PNGs, exact ownership/hash cleanup, no third-party changes.

Focused rev39-character-selection-focus: 2/2 scripts, 14 PASS groups (smoke 2 + browser 12). Earlier failed focus diagnosed optional ListNode.imageSelect; corrected native indicator readback to actual button green plus optional imageSelect. All 82 user card hashes, 17 media hashes, 130 scene hashes unchanged; 24 exact preference/cache states restored; zero matched BepInEx/Unity diagnostics; Studio closed and port free at focused cleanup. Installed/staged DLL SHA256 BCE684AFEF6ED1A1AB2F9AAEAAFF82A26B5A62A4F91A6E1D62294C5CD1C82E9C; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. No KKS runtime claim.

Authoritative rev39-final-full: 69/69 uninterrupted scripts, 845 PASS assertion groups, all 68 Rev38 baseline scripts retained; browser 12/12 matches focused. All test stderr empty; 82 user card, 17 media and 130 scene hashes unchanged, 24 exact preference/cache states restored, zero matched BepInEx/Unity diagnostics, Studio closed and port free. Backup bin/ui-regression-pretest-20261209-233955870.

Coverage 904 PASS (+10), 131 UNIMPLEMENTED, 42 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1286 total. Native 283 PASS / 73 UNIMPLEMENTED / 31 IMPLEMENTED_UNVERIFIED. Denominator not exhaustive. See docs/rev39-source-evidence.md, docs/native-character-browser-plan.md, MODELS.md and CONTRIBUTING.md. Operator priorities in docs/OPERATOR-PRIORITIES.md remain authoritative.

Next: finish P0 Native Character Browser actual Load/Change with exact selected card and single compatible OCIChar target, using safe ordinary stock fixture only (never user cards automatically). Verify actual model/name/selection and unaffected objects. Audit character browser folder/search/refresh and scene-selection listener gaps. Then Native Character Status, Material Editor, Renderer Editor and remaining ordered priorities. Preserve isolated JSON, dedicated exit fixture and exact user files/config restoration.

---

## Historical checkpoint (Rev38)


# KKStudioSocket goal checkpoint - revision 38

Overall INCOMPLETE. Entry Rev37 3093fb3. NativeAdd Background/Frame adapter verifies exact active controller and CreateNode closure, row identity/token, pagination, native PNG load/clear, model and actual texture dimensions and renderer/camera state. Background clear hides renderer and retains texture; Frame clear releases texture and disables RawImage/camera. Disposable synthetic 13x17 and 19x23 PNG fixtures only, exact ownership/hash cleanup. Actual WorkspaceCtrl Folder/Camera/Route runtime delegates verified, exact new native OCI types; no separate direct AddLight binding identified. No user card/scene/media content loaded for these new tests, no third-party upgrade.

Focused rev38-media-corrected-focus: 3 scripts / 30 PASS groups. Authoritative rev38-final-full: 68/68 scripts, 833 PASS assertion groups, all 67 Rev37 baseline scripts retained; added media 7 groups and direct Workspace buttons 3 groups. Zero matched BepInEx/Unity diagnostics, all final test stderr empty, 17 preexisting media PNG hashes and 130 scene hashes unchanged, 24 exact preference/cache states restored, Studio closed and port free. Backup bin/ui-regression-pretest-20261209-230524195. Installed/staged KK DLL SHA256 CEE4EC7CA689C70F36B390AB8385DB6BA852ACAAECDBB034E490C1FE1FD20226; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. No KKS runtime claim.

Coverage 894 PASS (+9), 128 UNIMPLEMENTED, 42 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1273 total. Native 273 PASS / 70 UNIMPLEMENTED / 31 IMPLEMENTED_UNVERIFIED. Six other Workspace toolbar callbacks source-mapped, not PASS. See docs/rev38-source-evidence.md and native-workspace-toolbar-plan.md.

Operator interruption during Rev38 explicitly changes priorities for subsequent rounds. Follow docs/OPERATOR-PRIORITIES.md in exact sequence: Native Character Browser, Native Character Status, Material Editor, Renderer Editor, Native Kinematics, KKPE (Pose Editor), Dynamic Bone Editor, ABMX, Native Clothing Browser, Native Animations, Mod Bone Implantor, Runtime Unity Editor. P0/P1/P2 four-per-tier grouping is a working assumption, since the operator did not specify boundaries. This supersedes earlier native-first scheduling for these priorities; other gaps remain backlog. Next: P0 Native Character Browser, read docs/native-character-browser-plan.md, inspect exact card row/sort/load/change binding and installed browser patches, use authorized ordinary stock or synthetic fixtures only; do not auto-load user cards. Audit existing PASS before modifying each subsystem; continue in exact order. Preserve 68-script/833-group baseline, dedicated exit test, isolated JSON and exact user file/config restoration.

---

## Historical checkpoint (Rev37)


# KKStudioSocket goal checkpoint - revision 37

Overall INCOMPLETE. Entry Rev36 f6fd755. NativeAdd adapter verifies seven actual Add panel persistent integer bindings and close, group/category native row callback identities and selection, item catalog discovery/pagination, stock Cube creation, stock light IDs 0/1/2, stock map ID 19 load/clear. KKUS 1.15.0.1 replaces ItemList.InitList: support exact patched closure, captured controller and current group/category cache membership without mutating plugin or disabling optimization. Native ItemList unpatched path implemented but unverified on installed configuration. Actual Cube had one renderer; map ID 19 had 76 renderers, no mob renderer. Native item/map callbacks can switch/hide Add tab; fixtures explicitly reopen. Direct Add button scan returned zero matching rows, implementation unverified; 12 other discovered light rows, other item/map assets unverified. No user scene/card/image loaded, no third-party upgrade.

Prior turn timed out before report; reconciled actual persistent runner and source/evidence, did not restart or repeat tests. Focused rev37-add-map-focus: 2 scripts/20 groups PASS, earlier failed focused runs restored scene/config. Authoritative rev37-final-full: 67/67 uninterrupted scripts, 823 PASS assertion groups, all 66 Rev36 scripts retained; focused/full native-add-catalog group keys identical 18/18. Zero matched BepInEx/Unity diagnostics, all final test stderr empty, 130 preexisting scene hashes unchanged, 24 exact preference/cache states restored, Studio closed and port free. Backup bin/ui-regression-pretest-20261209-224014863. Installed/staged KK DLL SHA256 B6E696B942ED301FD5C3B2DE7C42032FABBAF5A4FF41B76B5C65956E05CFFD7D; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. No KKS runtime claim.

Coverage 885 PASS (+17), 123 UNIMPLEMENTED, 46 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1263 total. Native 264 PASS / 65 UNIMPLEMENTED / 35 IMPLEMENTED_UNVERIFIED. Denominator not exhaustive. New inventory nine named callbacks across eight Add families. Evidence docs/rev37-source-evidence.md, docs/evidence/rev37-*, docs/native-add-catalog-callbacks.csv, docs/native-add-followup-plan.md, MODELS.md, CONTRIBUTING.md. GitHub KKUS source (IllusionMods/HSPlugins pinned commit ecff1b4) confirms cache architecture; installed assembly/IL authoritative. First failed group inventory reduced to first three stock rows for privacy, PASS evidence unchanged.

Next: native-first. Read native-add-followup-plan.md. Implement Background/Frame native row discovery and exact closure-backed selection/clear on runner-owned synthetic PNG fixtures; native none row -1 verified in IL. Background clear disables renderer and clears model but leaves texture; Frame clear releases texture and disables RawImage/camera. Add direct button discovery must inspect RootButtonCtrl.add.objRoot and actual persistent/runtime bindings. Verify mob renderer property blocks on safe stock map with MapMobGroup; remaining Route motion variants, Option downstream/FK, Config toggles, System effects, Voice/Map and Manipulate families. Preserve 67-script/823-group baseline, dedicated exit fixture, isolated JSON, exact 24-state/130-scene restoration. Do not repeat verified Rev37 work.

---

## Historical checkpoint (Rev36)


# KKStudioSocket goal checkpoint - revision 36

Overall INCOMPLETE. Entry Rev35 5251c89, clean origin/main. NativeRoute Edit: actual TMP name, loop, visible line, three orientation choices, exact captured route palette owner/delegate/sole target, RGB with alpha preservation and used Vectrosity vertex-color readback. Fixed default-color versus vertex-buffer readback (native SetColor does not update VectorLine.color). NativeRoute Point: exact parent route and point list identity plus native dicInfo tree registration (points absent from dicObjectCtrl), dedicated selectPoint, actual speed slider/TMP, six ease rows, Line/Curve and link settings. Connection observed aid false/true and line geometry 5/165 points. No generic workspace resolver change. NativeRoute Playback: exact listInfo/dicNode row identity, actual row select/play/stop, playAll/restartAll/stopAll with exact full route ID set and explicit confirmation. Two disposable non-coincident routes, actual childRoot movement and native sprite state verified; no unrelated route started on single play. Full motion variants (completion, loop cycles, orientation, speed/ease/link timing) and separate MPRouteCtrl.OnValueChangedPlay remain unverified. No third-party upgrade, no user cards/scenes loaded.

Focused rev36-route-point-focus: 2 scripts/21 groups PASS after two bounded fixes; rev36-route-playback-focus: 3 scripts/28 groups PASS, cleanup verified. Authoritative rev36-final-full: 66/66 uninterrupted scripts, 805 PASS assertion groups, all 64 Rev35 baseline scripts retained, focused/full edit and playback keys identical 19/19 and 7/7, zero matched BepInEx/Unity diagnostics, 130 preexisting scene hashes unchanged, 24 exact preference/cache states restored, Studio closed and port free. Backup bin/ui-regression-pretest-20261209-220644674. Installed/staged KK DLL SHA256 EC131059B1A6B1A4DBD7AD51831A9059498C564174BADFE7D234224DA9649B42; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. No KKS runtime claim.

Coverage 868 PASS (+25), 120 UNIMPLEMENTED, 27 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1224 total. Native 247 PASS / 62 UNIMPLEMENTED / 16 IMPLEMENTED_UNVERIFIED. Indexed orientation/ease/connection split and seven downstream motion variants explicitly tracked. Denominator not exhaustive. Evidence docs/rev36-source-evidence.md, docs/evidence/rev36-*, docs/native-add-catalog-plan.md, MODELS.md, CONTRIBUTING.md. GitHub search for directly matching installed Add catalog source yielded no result; installed Assembly-CSharp and Vectrosity IL authoritative.

Next: native-first. Read native-add-catalog-plan.md; implement actual Add panel/category/group/item selection and stock cube creation, MapList and LightList actual row actions; inspect direct route/folder/camera button binding. Map stock mob renderer if available. Verify remaining Route movement variants, Option downstream insertion/drag/snap/visible-axis/FK renderer/line/startup, Config toggles and four inconsistent System effect toggles. Continue Voice/Map/catalog/manipulate native families. Preserve 66-script/805-group baseline, dedicated exit test, isolated JSON and exact 24-state/130-scene restoration. Do not repeat verified Rev36 work.

---

## Historical checkpoint (Rev35)


# KKStudioSocket goal checkpoint - revision 35

Overall INCOMPLETE. Entry Rev34 cf88091, clean origin/main. NativeOption Nested partial adapter: four native section headers observed disabled, guards verified (actual expansion unverified); seven exact captured character FK palette owner/index callbacks and item FK palette setting verified UI/model/sample and restoration, RGB-only, no user cards loaded. FK line setting verified; actual guide rendering/line behavior unverified. FKItemCatalog/FKItemGuides readback implementation unverified: no allowlisted ordinary stock FK item matched tested query. RouteLimit and startupLoad two native exclusive choices each verified; startup behavior not exercised. NativeRoute.create exact scene ID guard and actual Studio.AddRoute native API verified (inherits native undo clear), native MPRouteCtrl Add Point button exact single selected route/count verified. Native count >10 permits 11 points, blocks 12th; disabling limit permits point 12. Actual Vectrosity.VectorLine width readback verified through slider/TMP input and native ReflectOption, values 20.944/43.408 then restored. First focused run failure due to redundant disabled section button; fixed test to respect already-open content. rev35-nested-guards 2 scripts/26 groups PASS. No third-party upgrade.

Authoritative rev35-final-full: 64/64 uninterrupted scripts, 779 PASS assertion groups, all 63 Rev34 baseline scripts retained, zero matched BepInEx/Unity diagnostics, 130 preexisting scene hashes unchanged, 24 exact preference/cache states restored, Studio closed and port free. Focused/full nested group keys identical 24/24. Backup bin/ui-regression-pretest-20261209-214030464. Installed/staged KK DLL SHA256 573625866486747C8A66D5472F5E8DE1D41F7DF7370A0576D92E9AFCDD9E3422; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. No KKS runtime claim.

Coverage 843 PASS (+23), 127 UNIMPLEMENTED, 27 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1206 total. Native 222 PASS / 69 UNIMPLEMENTED / 16 IMPLEMENTED_UNVERIFIED. Explicit downstream rows for FK guide rendering/line and startup behavior; source inventory 17 named callbacks from 5 Route/Add roots (one verified Add Point, 16 source only). Reproducible native-route-callbacks.csv SHA256 2035E115C9211DD0F1D44F9593E9857AD25ABBF0E0B6A2545E2EE8BC8B624C7C. Denominator not exhaustive. See docs/rev35-source-evidence.md, docs/native-route-plan.md, docs/evidence/rev35-*, MODELS.md, CONTRIBUTING.md. GitHub search returned no direct matching Route source; installed Assembly-CSharp IL authoritative.

Next: native-first. Read docs/native-route-plan.md and implement selected route name/loop/orient/visible line/color with exact selection and renderer readback, point controls and route list/playback on isolated non-coincident route. Verify actual native Add tab button/catalog, FK guide colors/line on safe stock fixture, startup and other downstream Option behavior, Config mob renderer and four inconsistent System toggles. Continue Voice/Map/catalog/manipulate native families. Preserve 64-script/779-group baseline, dedicated terminal exit test, isolated JSON and exact 24-state/130-scene restoration. Do not repeat verified Rev35 work.

---

## Historical checkpoint (Rev34)


# KKStudioSocket goal checkpoint - revision 34

Overall INCOMPLETE. Entry Rev33 936ac95, clean origin/main. NativeOption adapter: camera X/Y/speed, manipulate size/speed actual slider and TMP end-edit callbacks (runtime type verified, no extra TextMeshPro deployment), exact reversed X/Y native fields. Three camera rates independently verified; size callback independently verified all five guide localScale values on stock item via read-only guideScale(objectId); size restored and fixture removed. Five native choice groups/11 rows verified with actual exclusive toggles and OptionSystem; selectedState mask formula verified with visibleAxis=false. Speed and other choice-setting downstream insertion, drag, snap, visible-axis behavior remain separately unverified. NativeCameraLight adapter: global character light intensity and x/y slider/input/reset, shadows, exact owner RGB palette, independent Unity Light/quaternion/model/swatch/sample readback and restoration. NativeConfig Colors: background actual camera color and exact palette owner; mob RGBA palette open/close and no-renderer mutation guard verified, actual map mob renderer and color-space parity not verified. No user media/scenes loaded. Fixed TMP reference and old Unity GetColor compile issues without extra runtime dependency.

Focused rev34-guide-scale-focus: 3 scripts/43 groups PASS. Authoritative rev34-final-full: 63/63 uninterrupted scripts, 755 PASS assertion groups, all 61 Rev33 baseline scripts retained, zero matched BepInEx/Unity diagnostics, 130 preexisting scene hashes unchanged, 24 exact preference/cache states restored, Studio closed and port free. Backup bin/ui-regression-pretest-20261209-211545314. Installed/staged KK DLL SHA256 B6C341CC6C6311F33F978524EDA73548CD8F63DEE7FAE22411574072F182786A; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. No third-party upgrade or KKS runtime claim.

Coverage 820 PASS (+37), 107 UNIMPLEMENTED, 21 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1157 total. Native 199 PASS / 49 UNIMPLEMENTED / 10 IMPLEMENTED_UNVERIFIED. Seven downstream behavior rows separately source-mapped; model-setting PASS does not imply full behavioral coverage. Denominator not exhaustive. Evidence docs/rev34-source-evidence.md, docs/evidence/rev34-*, docs/coverage-matrix.csv, MODELS.md, CONTRIBUTING.md. Installed local IL authoritative; GitHub search for direct CameraLightCtrl/LightCalc source yielded no matching result.

Next: native-first. Read docs/native-option-nested-plan.md for seven CharaFKColor palette owners with exact captured callback controller/index and renderer, ItemFKColor, Route width/limit, startup toggles. Investigate actual guide drag/snap/insertion/visible-axis behavior and stock map mob renderer parity. Probe four inconsistent effect toggles independently before patching. Continue Voice/Map/catalog/manipulate and other native root families. Preserve 63-script/755-group baseline, separate terminal exit fixture, isolated JSON, 24 preference/cache state and 130 scene hash restoration. Do not repeat verified Rev34 work.

---

## Historical checkpoint (Rev33)


# KKStudioSocket goal checkpoint - revision 33

Overall INCOMPLETE. Entry Rev32 1fa3f6a, committed/pushed after reconciliation of preceding response timeout (verified previous 59 scripts/688 groups, exact hashes and cleanup, no rerun). New NativeSound adapter: actual Sound panel hierarchy and native catalog node identity, bounded pagination, stock BGM selection/play/stop with AudioSource clip/time/loop/playing and UI indicator readback, expansion, restoration. BGM and Outside panels open/close verified; ENV panel disabled, BGM/Outside repeat disabled and BGM pause disabled; guards verified separately. Native ENV/Outside Pause callback empty; no simulated success. Outside playback/selection unsupported. No user media loaded. First focused test failure from disabled repeat assumption and sprite-index mapping resolved; rev33-native-sound-guards 2 scripts/15 groups PASS. New NativeConfig adapter maps six audio rows master/bgm/gameSE/systemSE/env/voice by exact SoundData references, actual Toggle/Slider callbacks, native effective gain, mute slider guard and exact restoration. No acoustic/mixer measurement claim. Runner includes system.xml/voice.xml backup (24 states). rev33-native-audio-integration 3 scripts/28 groups PASS.

Authoritative rev33-final-full: 61/61 uninterrupted scripts, 714 PASS assertion groups, all 59 baseline scripts retained, zero matched BepInEx/Unity diagnostics, 130 preexisting scene hashes unchanged, 24 exact preference/cache states restored, Studio closed and port free. Backup bin/ui-regression-pretest-20261209-204842795. Installed/staged KK DLL SHA256 16193497DBFD102652B6475D9C86FDDBC445AEA2AA7CF81ED77AF5A51E2AD72F; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. No KKS runtime claim or third-party plugin upgrades.

Coverage 783 PASS (+24), 124 UNIMPLEMENTED, 20 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1136 total. Native 162 PASS / 66 UNIMPLEMENTED / 9 IMPLEMENTED_UNVERIFIED. Indexed config callbacks split into 12 concrete rows; Sound panels split per actual instance; five guard-only rows distinct from unverified functional mutations. Denominator not exhaustive. Evidence docs/rev33-source-evidence.md, docs/evidence/rev33-*, docs/coverage-matrix.csv, MODELS.md, CONTRIBUTING.md. GitHub search yielded no directly matching public source for installed BGMControl; exact local Assembly-CSharp IL authoritative.

Next: native-first. Use docs/native-system-config-option-plan.md: implement Config background/mob palette with verified owner, actual Camera background and renderer if present; Option TMP_InputField end-edit and slider callbacks with exact reversed X/Y member mapping, CameraControl rates, indexed toggles; global CameraLightCtrl.LightCalc color/intensity/shadows/rotation, quaternion readback, actual palette owner. Verify remaining four inconsistent System toggles independently before patching. Continue remaining Voice/Map/catalog/manipulate UI; disabled native Sound actions remain unverified until actually available. Preserve 61-script/714-group baseline and dedicated exit terminal fixture, isolated JSON, 24 exact preferences and 130 scene hash manifest. Do not repeat verified Rev33 operations.

---

## Historical checkpoint (Rev32)


# KKStudioSocket goal checkpoint - revision 32

Overall INCOMPLETE. Entry Rev31 370eee7. NativeSystem extras: SunShafts enable/expansion/caster, Etc expansion and ambientShadow/lineColor/lineWidth slider/input/reset with actual global shader and configured default readback, SelfShadow expansion. Five exact owner shared palette RGB controls (AOE tint, Fog, Sun threshold/shafts, Etc ambient), per-open token tied to palette instance/delegate, actual canvas open and native reactive close. ACE LUT and Etc Ramp actual option IDs/loaded texture, changed-value and restoration verified. Config/Option/Light/Logo panel transitions and disabled Filter guard verified. Two focused failures retained: unavailable native btnClose and title-dependent re-click; native visible property closes and clears callback. rev32-native-system-reactive focused 3 scripts/68 groups PASS. Read-only diagnostic AOE UI/model/render true, SelfShadow UI/model true quality 2; faceNormal/faceShadow UI true but model false. No mutations or speculative compatibility correction of these four toggles. Palette opening verifies actual canvas; external canvas hiding while retaining callback remains untested.

Authoritative rev32-final-full: 59/59 uninterrupted scripts, 688 PASS groups, zero matched BepInEx/Unity diagnostics, all test stderr empty, 130 preexisting scene hashes unchanged, 22 exact preference/cache states restored, Studio closed and listener free. Backup bin/ui-regression-pretest-20261209-202215275. Installed/staged KK DLL SHA256 A8CB8A786785DCC2598FD0C547926C70071A8DC3FE0F2391E0FEC5E7A011936D; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. All verified again after previous response timeout; no repeat regression required. No third-party upgrades or KKS runtime claim.

Coverage 759 PASS (+26), 140 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1119 total. Native 138 PASS / 82 UNIMPLEMENTED in enumerated matrix. 77 new source-only callbacks across 10 System/Sound root families; source inventory reproducible SHA256 7C315B0FFD7320E97F1FD268486CD4C1609CD13FBEBA7C589107AD51F728A660. Denominator is not exhaustive. See docs/rev32-source-evidence.md, docs/native-system-sound-plan.md, docs/native-system-sound-callbacks.csv.

Next: native-first; implement actual System Config/Option/CameraLight and Sound tab controls from native-system-sound-plan.md; independently probe AOE/SelfShadow/faceNormal/faceShadow consistency before patching. Preserve 59-script/688-group baseline and dedicated terminal exit verification, exact scene/config/cache restoration. Do not repeat verified Rev32 operations.

---

## Historical checkpoint (Rev31)


# KKStudioSocket goal checkpoint - revision 31

Overall INCOMPLETE. Entry Rev30 15e6834. NativeSystem adapter maps actual System panel hierarchy and six effect sections: Bloom, DOF, Fog, Vignette, ACE blend and AOE radius. Four toggle callbacks, nine scalar controls (slider/input/reset), six expansion instances and effect panel selection yield 38 new PASS rows. Verified UI/SceneInfo/render component readback and restoration. Two historical focused failures resolved: Fog start distance slider 0–500 vs text clamp 0–50 (effective intersection); ACE/AOE input uses onEndEdit rather than onValueChanged used by Bloom/DOF/Fog. Focused final 2 scripts/41 groups including smoke. AOE enable, SelfShadow, SunShafts, Etc, LUT/palette and other panel transitions remain gaps.

NativeExit adapter verifies actual fully qualified Studio.ExitScene, native System End callback and Yes/No controls, explicit request/confirmation, per-modal token, exact current object IDs and controller identity, timeScale restoration on cancel. Dedicated runner -FocusNativeExit: smoke 2, native modal/cancel 2, externally verified native terminal exit 1 PASS groups. Exact owned process exit code 0 and listener closed before cleanup; no cleanup kill used for PASS. Three new functional rows. NativeScene, nativeSystem, native initialize and GeBo navigation block mutations during StudioExit; not a global transaction lock or proof of unchanged object properties.

Authoritative rev31-final-full: 58/58 uninterrupted scripts, 660 assertion groups PASS, zero matched BepInEx/Unity diagnostics, 130 preexisting scene hashes unchanged, 22 exact preference/cache states restored, Studio closed and port free. Installed/staged KK DLL SHA256 01E6196EC220C738B8DF901E8A15369BDED59B0C8ECFC9AAEAE84E76893D5CE4; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Backup bin/ui-regression-pretest-20261209-195343353. No KKS runtime claim or third-party plugin upgrades.

Coverage: 733 PASS (+41), 84 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1037 total. Native 112 PASS / 26 UNIMPLEMENTED within enumerated functional matrix, not exhaustive UI denominator. Shared EffectInfo expansion row split into 9 concrete controllers, 6 PASS and 3 UNIMPLEMENTED. 54-callback source inventory remains separate; no static-only PASS. Evidence docs/rev31-source-evidence.md, docs/evidence/rev31-*, docs/coverage-matrix.csv, MODELS.md, CONTRIBUTING.md.

Next: continue native-first. Use docs/native-system-remaining-controls.md and native-system-effects-plan.md for exact palette callback owner (SampleColor.actUpdateColor), LUT/ramp dropdown, SunShafts caster, remaining toggles/sections and Etc controls. Verify other native System panel transitions. Investigate AOE enable field mismatch and SelfShadow quality-level parity independently before any compatibility correction. Then map remaining Sound, Camera/Map, catalogs/manipulate families in native-ui-gap-audit.csv and original Save parity. Preserve 58-script/660-group baseline and separate exit terminal test, isolated Newtonsoft pipeline and exact scene/config/cache restoration. Do not repeat verified Rev31 work.

---

## Historical checkpoint (Rev30)


# KKStudioSocket goal checkpoint - revision 30

Overall INCOMPLETE. Entry checkpoint Rev29 eb8c28f. Verified uninterrupted Rev29 baseline rev30-baseline-full: 56/56 scripts, 617 groups PASS. Rev30 adds nativeScene openDelete/deleteState/resolveDelete, optional saveNew option="notify" and saveNotificationState. Exact Studio.CheckScene callback/instance, selected row/path/key/hash and per-modal token; explicit cancel or guarded irreversible native delete. GeBo navigation now blocks during StudioCheck. Native notification requested only after verified non-overwriting file publication, observed native sprite and one-second completion. Original timestamp naming/palette behavior and broader compatibility remain gaps. Tests used only disposable runner-owned files.

Authoritative rev30-final-full: 57/57 uninterrupted scripts, 621 PASS groups, zero matched BepInEx/Unity diagnostics, all test stderr empty, 130 preexisting scene hashes unchanged, 22 exact preference/cache states restored, Studio closed and listener free. Installed/staged KK DLL SHA256 E9A3BECF41055E746381136808BA6CA8A1DAB071DB98CA7748F73133F990F9DA; isolated JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Backup bin/ui-regression-pretest-20261209-192658384. Focused integration separately passed 7 scripts/65 groups. No third-party upgrades.

Coverage: 692 PASS (+4), 113 UNIMPLEMENTED (+54), 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; 1025 total. Native 71 PASS / 55 UNIMPLEMENTED in the currently enumerated functional matrix, not a complete native denominator. Added 54 source-mapped System effect callback rows, no static-only PASS. Source assembly SHA256 902B9A237337B17A64514BDB0D857B460ECE4FB6A57C658375DD32C5FA504C45. Reproduce with scripts/Inspect-NativeSystemEffects.ps1. See docs/native-system-effects-plan.md and docs/native-system-effect-callbacks.csv; AOE enable field mismatch and SelfShadow quality state need independent runtime verification.

Next: native-first. Implement exact Studio.ExitScene modal observation/cancel and terminal confirmation only in a dedicated runner-owned process; preserve object IDs and verify external process/port exit. Implement System effects discovery and control incrementally (Bloom first; actual panel/slider/toggle/reset callbacks and independent model/render state; restore exact fixture state). Map remaining UI families from native-ui-gap-audit.csv, not just aggregate rows. Do not repeat Rev29/Rev30 verified operations. Keep full 57-script/621-group baseline and isolated Newtonsoft pipeline. No KKS runtime claim. Preserve original user scenes and config/cache state.

Evidence: docs/rev30-source-evidence.md, docs/evidence/rev30-baseline-full-*, rev30-native-delete-integration-*, rev30-final-full-*, docs/coverage-matrix.csv, MODELS.md, CONTRIBUTING.md.

---

## Historical checkpoint (Rev29)


# KKStudioSocket goal checkpoint - revision 29

Overall INCOMPLETE. Entry checkpoint Rev28 0e24bf8; retain prior release reconciliation and all verified work. No third-party upgrades in this revision.

NativeScene production adapter now provides guarded saveNew, native browser open/close, paging, thumbnails, preview/cancel, load/import, and file/object identity validation. Nine new runtime groups passed. Save serializes into a unique same-volume sibling staging directory outside the scene root and publishes without replacement; this avoids BrowserFolders save redirection. Native original Save button notification and native delete confirmation remain unimplemented. Coverage: 688 PASS (+9), 59 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED. Native 67 PASS plus one remaining aggregate row; static inventory is not a full functional denominator.

Evidence: rev29-final-fixed completed 55/56 scripts / 595 PASS assertion groups; final GeBo resume test failed due to shared fixture directory and stale tracked filename. Split native and GeBo test fixture directories without changing production DLL or plugin history semantics. rev29-native-integration then passed all 6 scripts / 61 groups (smoke 2, GeBo config 17, nested folders 6, native init 5, native scene browser 9, GeBo navigation 22), including the previously failing path, with 130 user scene hashes unchanged, 22 exact preference/cache states restored, no remaining Studio/listener, zero matched BepInEx or Unity errors. Full uninterrupted rerun with isolated fixtures still pending; do not claim 56/56 uninterrupted. Historical redirection failure recovered exact generated test file into private backup and verified original scene manifest restored. See docs/rev29-source-evidence.md and evidence/rev29-native-integration-runner.out.

Native follow-up audit: all 55 root ABI families / 244 static fields classified into 7 implementation areas, no static-only PASS claims. docs/native-ui-gap-audit.csv and docs/native-ui-followup-audit.md capture the backlog and exact delete/system callback mapping.

Next: run full regression with isolated fixtures before expanding further; implement guarded native delete modal (exact browser/row/file SHA256 and fully qualified CheckScene callback identities; test disposable fixtures only), save notification/original button parity as appropriate, then System effects, Sound, Camera/Map and manipulate panels. Preserve all user scene files and exact configuration/cache states. Continue native-first goal order.

---

## Historical checkpoint (Rev28)


# KKStudioSocket goal checkpoint - revision 28

Overall INCOMPLETE. Operator reordered goal: native UI first, then installed-plugin upgrades, missing popular plugin installation, and installed-plugin UI adapters. Entry checkpoint Rev27 de16ffc, clean origin/main. No third-party upgrades this turn; prior release reconciliation remains 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved, 3 runtime-partial patches, 1 static-only patch, 1 local project.

Authoritative rev28-final-full: 55 uninterrupted scripts / 608 PASS groups, all test stderr empty, zero matched BepInEx/Unity diagnostics. Native workspace production initialization now exposes openInit, initState, resolveInit. Exact global::Studio.CheckScene type, native System callback and Yes/No buttons; per-modal token, unchanged object controller identities and complete IDs required for confirmed reset. Stock cube modal pause, closed/duplicate-open guard, stale token, omitted bool, duplicate/incomplete IDs, cancel preservation and confirmed clear verified. Three failed historical attempts diagnosed wrong global CheckScene binding by compiled Cecil IL; qualified focused run 2 scripts/6 groups passed, final production run 5 native init groups passed. Coverage 679 PASS (+5), 59 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED. Native 58 PASS and 1 broad scene-management UNIMPLEMENTED; this is not a complete denominator.

New static native inventory: 244 UI instance fields (including direct/array/List control declarations) across 95 declaring types / 55 root type families, exact installed Assembly-CSharp SHA256 902B9A237337B17A64514BDB0D857B460ECE4FB6A57C658375DD32C5FA504C45. This is not a runtime instance count or a PASS claim. Script Inspect-NativeUiFields.ps1, docs/native-ui-field-inventory.csv and native-ui-type-families.csv. Native System selection/effects, save and deletion IL mapped for next work.

130 pre-existing scene hashes unchanged (user baseline grew from 125 since Rev27), 22 exact preference/cache states restored, backup bin/ui-regression-pretest-20261209-181354253. Studio closed, port free. Exact final staged/installed KK DLL SHA256 7AA1653E4F6A5B9D5A9C09B11F261DB0EBD7EC22A9CCF620804A9B63BB646102; isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. KKS common build timed out during transition to KKS; no KKS build or runtime claim. Existing startup guards remain installed-only where not previously exercised.

Next: prioritize native scene management rather than Configuration Manager. Design exact native save (no overwrite, generated file identity, native notification and roundtrip; disposable runner-owned file only), native scene browser/load/import independently of GeBo, and exact delete confirmation guard on disposable files. Map actual live controls from static inventory, then native System effect panels and ordinary sound/map/camera/manipulation controls. Keep prior release evidence; do not downgrade or repeat unsuccessful source lookups. Preserve full 55-script/608-group baseline, 130 scene hashes (or current verified baseline), 22 state restoration, isolated JSON pipeline, existing 26 private snapshot cap and compatibility guards. Use bounded StartupTimeoutSeconds 300 and TestTimeoutSeconds 240. PASS only after actual runtime readback. Avoid unqualified game type collisions; do not repeat global CheckScene attempt. Follow AGENTS.md, stage/review/commit/push fork origin/main, verify remote and clean tree.

Evidence: docs/rev28-source-evidence.md, docs/evidence/rev28-native-init-{focus,retry,diagnostic,qualified}-*, docs/evidence/rev28-final-full-*, docs/coverage-matrix.csv, MODELS.md, CONTRIBUTING.md.

## Historical checkpoints


# KKStudioSocket goal checkpoint - revision 27

Overall INCOMPLETE. Reconciled prior interrupted turn: local Rev26 HEAD c7aed4275f33275bf5c33c2b3576a4f97df761b1 with uncommitted Rev27 shortcut source and completed clean focused test; no live Studio. Phase 1 remains 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. No third-party upgrades. Phases 2-4 incomplete.

Authoritative rev27-final-full: uninterrupted 54 scripts / 603 PASS groups, all stderr empty, zero matched BepInEx/Unity diagnostics; both new typed scripts passed again. Prior rev27-typed-focus 5 scripts / 50 groups clean. Configuration Manager 19.1 native KeyboardShortcut get/set/clear/reset with strict named keys and independent FPS Counter config readback; flags enum get/set/zero/reset with exact names and native mask, Screenshot Manager Camera guide lines 3 -> 72 -> 0 -> 3; allowlisted Filename prefix string get/set/reset, bounded ASCII tag, rejection of paths and non-allowlisted strings, independent file readback. Original setting/window states restored. Coverage 674 PASS (+14), 59 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; Configuration Manager 45 PASS. Not a complete denominator. Prior focus rev27-shortcut-focus 4/38 clean. Native active capture guard implemented, positive branch unverified; additional key types/flags widths and other strings remain out of scope.

125 unchanged scene hashes, 22 restored exact states (added Screenshot Manager config), 26 private native snapshots, backup bin/ui-regression-pretest-20261209-120035010. Studio closed, port free. Full deployed/staged KK DLL SHA256 DD2A726EAC45A01E7BEACE0FD895A9485519F09D98E79236A7E6DC09023175B5, isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Rebuild changed MVID/hash relative to prior focused DLL 3F313CA131DD5076DE5481DD8CC368C44E6BBC3E2136C3D34497A1D51F8C33D6; prior deployment backup confirmed. Cecil 2593 matching instruction-string method bodies, no changed/new/missing body, source unchanged; not byte-identical. Full run independently verifies installed final binary. Four prior compatibility guards exercised, two startup guards installed-only. FocusConfig runs smoke/config/scalar/shortcut/flags-string.

Next: extend ordinary Configuration Manager geometry/scroll using pinned source and exact installed ABI (SettingWindowRect, native moved flags and _settingWindowScrollPos), safe screen bounds and settled readback; resize and close/reopen persistence are not established. Then NodesConstraints mixed/nested driver graph, BrowserFolders contexts, RendererEditor texture or native KeyCode when a verified ordinary fixture exists. Continue phase 1 release reconciliation with provenance. Preserve full 54-script regression, 603 groups baseline, 125 scene hashes, 22 exact states, 26 private snapshot cap and compatibility guards. Use TestTimeoutSeconds 240 and StartupTimeoutSeconds 300 on slow hosts; only isolate suffix after a genuine failure and verified restoration. Do not downgrade or repeat failed lookups. Preserve isolated JSON pipeline and safe scope. Read AGENTS.md, reuse compatible Studio sessions. PASS only on actual runtime evidence.

Evidence: docs/rev27-source-evidence.md, docs/evidence/rev27-final-full-*, docs/evidence/rev27-typed-focus-*, docs/evidence/rev27-shortcut-focus-*, docs/coverage-matrix.csv, MODELS.md.

Operator workflow: stage tracked and non-ignored untracked project changes, review for secrets/private artifacts, commit and push fork origin/main each turn; never force push. Verify remote HEAD and clean tree before report.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 26

Overall INCOMPLETE. Reconciled previous reply timeout: local HEAD still Rev25 bf5c410de8deb82571bae72369153f0516d221fc, Rev26 source/test/evidence present, suffix final runner finished and Studio closed. Independently verified existing evidence before updating coverage; no uncertain operation replayed. Phase 1 remains 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. No third-party DLL upgrades. Phases 2-4 incomplete.

Rev26 exact final binary: 52 unique scripts / 584 PASS groups across two sessions, NOT a single uninterrupted full regression. Prefix rev26-final-full 27 completed scripts / 338 groups; material-persistence timed out despite nine emitted assertions, excluded. Final suffix rev26-suffix-final 26 scripts / 248 groups including duplicate smoke 2; all completed test stderr empty, zero matched diagnostics. Intermediate suffix retry failed timing-sensitive scale damping observation; adjusted only test damping coefficients and required strictly intermediate readback, same endpoint tolerance. Final suffix nodes-channel 11 groups and lifecycle 24 PASS. Focus rev26-expanded-focus 4/37 clean. Initial grouping fixture too small; bounded 200 exact mod IDs, verified actual 165-item catalog. Added exact token-guarded native mod grouping favorite/unfavorite/hide/unhide, rendered-row state (actual 128x128 sprite), native adjacent up/down Selectable navigation. Coverage 660 PASS (+6), 59 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; QuickAccessBox 38 PASS. Not a complete denominator.

125 unchanged user scene hashes and 21 restored file states in both sessions; prefix 2 private snapshots (timed-out script), final suffix 26; backups bin/ui-regression-pretest-20261209-110850973 and bin/ui-regression-pretest-20261209-112342547. Studio closed, port free, no fixture directory remains. Final KK DLL SHA256 24840DA47F81D714ED42CD7C34C0A203B97FE423B5AC9DBDFC8A9D51E9FDB456, prior deploy backups confirm identical DLL; isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Four prior compatibility guards exercised, two readiness exceptional branches unexercised. Runner TestTimeoutSeconds 90..300, default unchanged 90; FocusPostMaterial standalone suffix. Stale stored grouping keys supported by native source and token, but not positive runtime-tested.

Next: continue Configuration Manager typed ordinary controls (FPS Counter KeyboardShortcut fixture with independent config readback, restore exact config; or typed flags/string with bounded non-sensitive fixture), NodesConstraints mixed/nested graphs, BrowserFolders other contexts or RendererEditor texture. Investigate plugin releases with provenance; do not downgrade or repeat failed lookups. Preserve 52-script regression, 26-slot cap, 125 scene hashes, 21 file states and compatibility guards, isolated JSON. Prefer full continuous run with bounded TestTimeoutSeconds 240 if host slow; suffix evidence only when isolated after genuine failure. No resize or thumbnail generation claim. Read AGENTS.md and reuse compatible Studio sessions. PASS only runtime evidence.

Evidence: docs/rev26-source-evidence.md, docs/evidence/rev26-final-full-*, docs/evidence/rev26-suffix-final-*, docs/evidence/rev26-expanded-focus-*, docs/evidence/rev26-suffix-retry-*, docs/evidence/rev26-grouping-focus-*, docs/coverage-matrix.csv, MODELS.md.

Operator workflow: stage tracked and non-ignored untracked project changes, review for secrets/private artifacts, commit and push fork origin/main each turn; never force push. Verify remote HEAD and clean tree before report.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 25

Overall INCOMPLETE. Reconciled prior timed-out reply: entry local HEAD 44bc6f4b18b040811bee02a0cdf1cd3046191f67, clean tree, no Studio process or rev25 evidence. No uncertain operations replayed. Phase 1 remains 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial patches, 1 static-only patch and 1 local project. No third-party upgrades. Phases 2-4 incomplete.

Authoritative rev25-final-full on exact final binary: 51 scripts / 575 PASS groups, all stderr empty, zero matched BepInEx/Unity diagnostics. QuickAccessBox 3.4.1 exact KKAPI 1.48.1 toolbar left-click subject toggles actual native canvas/window, native search focus and green/white icon; Add menu QuickSearchBoxBtn invokes actual native Button callback; overlay windowGeometry/moveWindow reads and translates exact idle MovableWindow RectTransform, rejects out-of-screen movement, preserves size and scale, restores original position. Native resize/restart persistence not claimed. Coverage 654 PASS (+3), 60 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries; QuickAccessBox 32 PASS, NodesConstraints 81 PASS. Not a complete denominator.

125 user scene hashes unchanged, 21 specified states restored, 26 private native snapshots; backup bin/ui-regression-pretest-20261209-104913695. Studio closed, port free. Final KK DLL 5D69EC6F2F75A09515022C6D2DF987ED1B85098374CB1FA5ED6EE4260B209E4A; isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Four prior compatibility hooks exercised. Autosave/KKAPI readiness guards installed-only. Focus rev25-toolbar-focus 3/26 and rev25-expanded-focus 3/28 both clean, authoritative full run supersedes both.

Next: inspect native QuickAccessBox ItemGrouping AddMod/RemoveMod ABI and design bounded exact nonempty mod GUID fixture with current membership (including stale keys) and restoration of exact native grouping entries, then native keyboard navigation/thumbnail observation or other ordinary UI controls. Native resize not established by pinned MovableWindow source; do not claim. Consider NodesConstraints mixed/nested graphs, other BrowserFolders contexts, RendererEditor texture and Configuration Manager typed controls. Continue release reconciliation without downgrade or repeated failed lookups. Preserve 51 scripts, 26 slot cap, 125 scene hashes, 21 file states, existing four exercised plus two installed-only guards and isolated JSON pipeline. Read AGENTS.md; reuse Studio across compatible tests. PASS only on actual runtime evidence.

Evidence: docs/rev25-source-evidence.md, docs/evidence/rev25-final-full-*, docs/evidence/rev25-toolbar-focus-*, docs/evidence/rev25-expanded-focus-*, docs/coverage-matrix.csv, MODELS.md.

Operator workflow: stage tracked and non-ignored untracked project changes, review for secrets/private artifacts, commit and push fork origin/main each turn; never force push. Verify remote HEAD and clean tree before report.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 24

Overall INCOMPLETE. Phase 1 remains 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. No third-party DLL upgrades. Phases 2-4 incomplete.

Verified rev24-final-full on exact final binary: 51 scripts / 572 PASS groups, all stderr empty, zero matched BepInEx/Unity diagnostics. NodesConstraints 1.7 native single-channel smoothing now covers position/rotation/scale with actual native timer, intermediate transform, connect/disconnect endpoint, save/load and zero-duration reset. 24 lifecycle groups including prior reset flags and LookAt guard. QuickAccessBox 3.4.1 printItemInfo invokes exact visible context Button and verifies native BepInEx Message from exact logger; stock cube metadata, stale item, closed context and alternate selection mismatch verified. Coverage 651 PASS (+9), 61 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. NodesConstraints 81 PASS, QuickAccessBox 29 PASS. Not a complete denominator.

125 user scene hashes unchanged, 21 specified states restored, 26 private native snapshots; backup bin/ui-regression-pretest-20261209-100251396. Studio closed, port free. Final KK DLL 3A7D2DCE123D887BD44D71F92AF0AE031570AF8B48F3B3EBDC0AA04B157720A5; isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Four prior scoped compatibility hooks exercised. Autosave and KKAPI guards installed-only, exceptional branches not exercised. Initial startup timed out at 180 seconds before chainloader complete; exact state restored, bounded configurable startup timeout (default 180, 30..360, retry 300) verified. rev24-full-retry 51/571 and rev24-qab-focus 3/25 clean; authoritative final combined run supersedes these subsets.

Next: inspect QuickAccessBox native toolbar toggle (pinned InterfaceManager source _toolbarIcon SimpleToolbarToggle, Toggled OnNext controls Visible) and installed ABI, implement exact native toggle/readback. Consider safe native window geometry or other ordinary controls, NodesConstraints mixed or nested driver graph after establishing valid independent fixtures, BrowserFolders other contexts, RendererEditor texture, Configuration Manager typed controls. Continue phase 1 release reconciliation without downgrade or repeated failed lookups. Do not repeat failed projector spawn/forced selector without new evidence. Preserve 51 scripts, 26 slot cap, 125 scene hashes, 21 file states, four exercised plus two installed-only guards and isolated JSON pipeline. Read AGENTS.md, reuse Studio across compatible isolated tests. PASS only after native runtime verification.

Evidence: docs/rev24-source-evidence.md, docs/evidence/rev24-final-full-*, docs/evidence/rev24-full-retry-*, docs/evidence/rev24-qab-focus-*, docs/evidence/rev24-full-*, docs/coverage-matrix.csv, MODELS.md.

Operator workflow: stage tracked and non-ignored untracked project changes, review for secrets/private artifacts, commit and push fork origin/main each turn; never force push. Verify remote HEAD and clean tree before report.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 23

Overall INCOMPLETE. Phase 1 remains 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. No third-party DLL upgrades. Phases 2-4 incomplete.

Verified NodesConstraints 1.7 single-channel lifecycle: resetOriginal=false retains actual driven transform after disable/remove for position, rotation and scale; disabled selected edit to true restores native original on disable/remove. Position no-reset native persistence. Native position smoothing connect/disconnect durations 0..3 seconds, actual intermediate movement and native timers, native scene reload and zero-duration reset. Reject mixed lifecycle/LookAt before mutation; advanced combinations remain guarded. Two added private fixture slots (cap 24). Coverage 642 PASS (+14), 62 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries; NodesConstraints 73 PASS. Not a complete denominator.

Verified rev23-full (before final combination guard): 51 scripts / 562 PASS groups, all stderr empty, zero matched BepInEx/Unity diagnostics, four prior scoped compatibility guards exercised. 125 user scene hashes unchanged, 21 specified states restored, 24 snapshots, backup bin/ui-regression-pretest-20261209-093447978. KK DLL E4DB45061A028F7B8168F6B7BA8EF77EC8627ACA9D8B91E188F29E8C0E4DE0EE. Final patch rejects enabling LookAt on a draft with non-default lifecycle without mutation. Verified rev23-final-focus on final binary: 4 scripts / 35 PASS groups (16 lifecycle including combination guard), all stderr empty, zero matched diagnostics, 125 unchanged scene hashes, 21 states restored, 3 private snapshots, backup bin/ui-regression-pretest-20261209-094338772. Final KK DLL 86206D68F51F166D7EBFCEA4493C1A53ED625DF6E12F7929B3F7443110C70989; isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Final full suite on exact final binary pending (affected tests verified). Studio closed, port free.

Focused initial shutdown timed out; owned PID 24452 later kernel-confirmed HasExited=True/HandleCount=0 despite stale Windows enumeration. Manual recovery restored exact 21 states and unchanged 125 scenes; no foreign process terminated. Build/deploy and runner now distinguish confirmed exited zero-handle entries from live/uncertain processes, bounded force wait and port check before restoration; both subsequent runs restored automatically. Autosave and KKAPI startup guards installed-only, no exceptional branch evidence. Do not repeat failed forced selector/projector spawn without new evidence.

Next: run full regression on exact final guard binary while batching next verified extension if compatible, then extend native rotation/scale smoothing via existing independent root fixtures. Explore other ordinary native UI (QuickAccessBox item info, Configuration Manager typed/geometry, BrowserFolders contexts, RendererEditor texture) and release reconciliation without downgrades/repeated failed lookups. Preserve 51-script suite, 24 slot cap, 125 scene hashes, 21 file states, four exercised plus two installed-only guards and isolated JSON pipeline. Read AGENTS.md; reuse Studio across compatible isolated tests. PASS only after native runtime verification.

Evidence: docs/rev23-source-evidence.md, docs/evidence/rev23-full-*, docs/evidence/rev23-final-focus-*, docs/evidence/rev23-lifecycle-focus-*, docs/coverage-matrix.csv, MODELS.md.

Operator workflow: stage tracked and non-ignored untracked project changes, review for secrets/private artifacts, commit and push fork origin/main each turn; never force push. Verify remote HEAD and clean tree before report.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 22

Overall INCOMPLETE. Phase 1 remains 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. No third-party DLL upgrade. Phases 2-4 remain incomplete.

Verified rev22-normal-full: 50 scripts / 547 PASS groups, all stderr empty, zero matched BepInEx/Unity diagnostics. NodesConstraints 1.7 rotation-only LookAt: exact native draft toggle, distinct finite endpoint and default advanced guards, actual +90/+270 guide/tree driver, disabled edit and 20-degree rotation offset, native save/load of disabled constraint, re-enable and restore original rotation, toggle off and remove. Added one private slot (cap 22). Coverage 628 PASS (+5), 62 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries; NodesConstraints 59 PASS. Not a complete denominator; KK runtime only.

Autosave 3.0 pre-config focus and KKAPI 1.48.1 missing-input-module guards use exact installed ABI and run from KK Studio Awake. Both installed in normal runtime, neither exceptional-state branch exercised. Forced startup selector confirmed Play on owned PID but stalled in chainloader before KKStudioSocket and smoke timed out; state restored. Do not claim startup race resolved or repeat forced selector without new evidence. Prior four scoped compatibility hooks still installed and exercised.

Focused LookAt runner initially hit a post-exit process enumeration race; recovered exact 21 states after confirmed exit, removed only known empty nav fixture, 125 scene hashes unchanged. Close-OwnedStudio now disposes owned process handle and permits bounded enumeration reaping without touching other processes. Normal full run cleanup verified. 125 user scene hashes unchanged, 21 specified file states restored, 22 private snapshots; backup bin/ui-regression-pretest-20261209-091503663. Studio closed, port free. KK DLL 825B39D14BBD4499CD77D0CBCD93644A307FA5B2C3D29B9A752938EFFA8E25F8; isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1.

Next: extend NodesConstraints reset-original flags using existing independent stock cube fixtures (source confirms SetConstraintEnabled and ResetChild conditionally restore original channel; verify installed ABI and actual readback on disable/remove), then smoothing or other ordinary native controls. Continue BrowserFolders other contexts and RendererEditor texture fixtures, phase 1 release reconciliation without downgrades/repeated failed lookups. Startup guards installed-only; seek safe actual branch evidence, no broad exception suppression. Projector exact modded asset spawn failed in Rev21; do not repeat without new evidence. Preserve 50-script regression, four exercised guards, two installed-only guards, 125 scene hashes, 21 file states, 22 slot cap and isolated JSON pipeline. Read AGENTS.md and reuse Studio across compatible tests. PASS only after native runtime verification.

Evidence: docs/rev22-source-evidence.md, docs/evidence/rev22-normal-full-*, docs/evidence/rev22-full-*, docs/evidence/rev22-lookat-focus-*, docs/coverage-matrix.csv, MODELS.md.

Operator workflow: stage tracked and non-ignored untracked project changes, review for secrets/private artifacts, commit and push fork origin/main each turn; never force push. Verify remote HEAD and clean tree before reporting.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 21

Overall INCOMPLETE. Phase 1 remains 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. No third-party DLL upgrade. Phases 2-4 remain incomplete.

Verified rev21-full: 49 scripts / 541 PASS groups, all stderr empty, zero matched BepInEx/Unity diagnostics. BrowserFolders native nested hierarchy, immediate child pagination, depth/parentKey/nextOffset readback, two positive parent transitions, root boundary, empty page readback and mutation guard. Reproduced actual page=-1/pages=0 in an empty native folder; fixed negative/stale page indexing and rejected setPage when empty. Exact root/key/reparse protections retained. All four prior scoped compatibility hooks exercised. 125 user scene hashes unchanged, 21 specified file states restored, 21 private snapshots; backup bin/ui-regression-pretest-20261209-085539065. Studio closed, port free. KK DLL 5AD85166F5EE74006EC4FB0F4CCF6134D6024917D29562DC77EF1A61D4778576; isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Coverage 623 PASS (+6), 62 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. BrowserFolders 10 PASS. Not a complete denominator; KK runtime only.

Owned native startup recovery actually confirmed Play! on exact PID and passed smoke under forced selector; separate diagnostic had Autosave.OnApplicationFocus and KKAPI.GlobalTooltips startup exceptions. No clean-startup claim for forced selector. Source causes mapped; installed ABI and narrow guard need investigation. Projector catalog 12 results/zero stock; exact installed ordinary effects asset [J694] Projector Add could not spawn via low-level native add or QuickAccessBox native CreateItem. Both failed runs preserved user data and empty scene. Reverted speculative projector/modded-spawn production changes. Keep read-only diagnostic; do not repeat these failed spawn paths without new evidence.

Next: inspect installed Autosave and KKAPI startup ABI, determine safe early initialization guard (do not suppress broad exceptions), then continue ordinary native UI coverage via Light Manager target fixture, NodesConstraints smoothing/look-at/nested graph, other BrowserFolders contexts or RendererEditor texture controls. Continue release reconciliation without downgrades/repeated failed lookups. Preserve 49-script full regression, four scoped compatibility hooks, 125 user scene hashes and 21 file states, 21 private slot cap, isolated JSON pipeline. Read AGENTS.md, reuse Studio across compatible isolated tests. PASS only after native runtime verification.

Evidence: docs/rev21-source-evidence.md, docs/evidence/rev21-full-*, docs/evidence/rev21-projector-*, docs/evidence/rev21-browser-folders-focus-*, docs/coverage-matrix.csv, MODELS.md.

Operator workflow: at end of each turn stage tracked and non-ignored untracked changes, review for sensitive/private artifacts, commit and push fork origin/main, never force push. Verify remote HEAD and clean tree before report.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 20

Overall INCOMPLETE. Phase 1 remains 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. No new third-party DLL updates. Phases 2-4 remain incomplete. Read AGENTS.md; reuse Studio for compatible isolated tests.

Verified rev20-full: 48 scripts / 535 PASS groups, all stderr empty, zero matched BepInEx/Unity diagnostics. KKPE 2.22 scoped destroyed-owner delayed refresh guard actually exercised by native subtree cycles. RendererEditor native shader search, Boolean/Vector4, renderer-only persistence/reset, RenderType and introduced keyword set/reset/persistence verified. Exact stock cube material guards retained. Enum and original keyword disable remain unverified (six alternate shaders tried for Enum). All four scoped compatibility hooks exercised. Native startup dialog accepted manually with existing settings; one process for suite. 125 unchanged user scene hashes, 21 specified states restored, 21 private snapshots; backup bin/ui-regression-pretest-20261209-083103238. Studio closed, port free. KK DLL F5455ECDBEFAD12EC9FA9F0011EE274874F262E00DB46688D3105AFA72D32BFA; isolated JSON 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Coverage 617 PASS (+15), 62 UNIMPLEMENTED, 12 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED; RendererEditor 38 PASS. Not complete denominator; KK runtime only. Evidence docs/rev20-source-evidence.md and docs/evidence/rev20-full-*.

Next: verify automatic owned native startup dialog recovery (post-run helper syntax checked only), then extend ordinary RendererEditor projector/texture controls with safe fixture or other installed adapters. Continue ordinary stable release reconciliation without downgrades/repeated failed lookups. BrowserFolders nested parent, initial camera alternate fixture, NodesConstraints smoothing/look-at/nested graph/persistence, Light Manager target fixture, Timeline remaining model/track-file workflows. Preserve 48-script suite, four compatibility hooks, user scene hashes and 21 file states, 21 private slot cap and isolated JSON pipeline. PASS only after native runtime verification.

Operator workflow: at the end of each goal turn stage tracked and non-ignored untracked project changes, review for sensitive material and accidental build output, commit according to AGENTS.md and push to origin/main (fork buonchoi96/KKStudioSocket). Never force push. Record push result and preserve checkpoint on failure.

## Historical checkpoints

# Revision 19 in-progress continuation

AGENTS.md reloaded at operator request: reuse Studio between isolated E2E tests with unchanged binaries/configuration; restart only for the listed reasons and close only agent-owned processes when session ends or recovery fails.

Rev19 RendererEditor native typed material changes built/deployed; focused positive shader search, Boolean and Vector4 persisted/reset cleanly (24 groups). Enum remains unverified. Renderer-only persistence assertions passed. Full rev19-full: 47 scripts / 527 PASS groups, zero BepInEx errors, one Unity HSPE BlendShapesEditor delayed refresh NullReferenceException. 125 user scene hashes unchanged, 21 exact file states restored, 21 private snapshots, Studio closed/port free. Keep Rev18 coverage 602 PASS as authoritative; do not promote new rows before clean full regression. See docs/rev19-source-evidence.md. Next inspect delayed HSPE refresh root cause, fix narrowly if justified, rerun affected and full regression in one reusable session, reconcile typed/persistence coverage. No third-party upgrade. Continue remaining release reconciliation and other adapters afterwards.

# KKStudioSocket goal checkpoint - revision 18

Overall INCOMPLETE. Phase 1 remains open: 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. Reviewed remaining ordinary source/release dispositions; no verified newer compatible asset selected, no downgrade or third-party DLL replacement. docs/rev7-remaining-release-triage.csv remains authoritative. Timeline installed r2.26 hash recorded; pinned upstream source lacks some installed trim functionality, verified exact installed ABI.

## Verified revision 18

- Timeline native clipboard: copy/cut/paste/clear actual native pair list, 32 key bound, exact selection and reference identity token, explicit cut confirmation, exact cursor/relative offset, collision/duration/stale track guards. Native curve clone independent of source; actual FOV/position interpolation. Cut all keys retains empty native tracks. Alt ripple deliberately rejected. Nine groups.
- Timeline native nested group hierarchy: bounded preorder groupTree, exact immediate child nestTracks, nested rename/expand, recursive selection/enabled flags, native group/leaf sibling order and reparenting, cycle/row guards and native empty group prune. Actual camera and cube position/rotation/scale interpolation. Ten groups.
- Track appearance and native trim: exact visible row alias/color/reset and actual label/background/grid readback; trimState/range/edge/from-selection/clear, exact plan SHA and confirmation, native trim keepTimes and moveToStart, sampled edges and independent interpolation. Limited to enabled supported bracketed tracks, <=32 tracks/512 keys and <=128 curve points. No native confirmation-dialog rendering, unsupported model trim, physical ripple/drag or arbitrary track file workflow claim. Thirteen groups.
- Timeline persistence: native single-cube save/load restores track model/object binding, duration, named nested hierarchy, alias/RGB and keys/curve, independent FOV47.5 and position/scale readback; second save/reload after removing tracks confirms empty tree. No expansion persistence claim. Six groups. Test-only generated slot cap 18 -> 20, prior hash/path/shape restrictions unchanged.
- Authoritative rev18-final-ordered full run: 47 scripts / 522 PASS groups, all stderr empty, zero matched BepInEx and Unity exceptions; 125 scene hashes unchanged, 21 specified states restored, 20 private generated snapshots. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-080304212. All prior compatibility hooks retained/exercised; native navigation preview/import regression passes. Previous rev17-restart two-process diagnostic remains verified from revision 17, not re-run here. Generated navigation directory removed, Studio closed/port free.
- Staged/installed KK DLL SHA256 5C1C44497EC21F1BC2AD14D4B10FA123B36D8E84F79CCFDA508D2920E0C23746; JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Inventory 209 definitions, 161 exact live registry identities; dependency pairs 635/637, live 477/477.
- Coverage 602 PASS (+44), 63 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. Breakdown: CharaStudio 50; Studio scene 3; Configuration Manager 31; Material Editor Studio 84; Timeline 146; QuickAccessBox 28; Plugin discovery 4; Transport 1; NodesConstraints 54; Item Layer Edit 13; StudioSceneSettings 30; RendererEditor 23; StudioAddonLite 57; CameraFrameMask 3; Lighting Tweaks 4; Studio Custom Masking 11; Light Manager 4; Studio Scene Initial Camera 20; Studio Scene Navigation 32; Maker/Studio Browser Folders 4. Not complete UI denominator. KK runtime only; no commit.

## Next action

Read AGENTS.md and this checkpoint. Continue verified compatible ordinary stable release reconciliation without downgrades/repeated failed lookups. Shift to another general Studio adapter: RendererEditor projector/typed material/texture controls with ordinary target fixture, BrowserFolders nested parent and other ordinary folder contexts, alternate initial-camera object/autosave, NodesConstraints smoothing/look-at/nested graph/persistence, Light Manager ordinary target fixture. Timeline remaining: other supported model fixtures, native track file workflows with scoped fixture paths, Alt ripple and other editor gestures. Preserve 47-script full regression, previous two-process navigation diagnostic, three scoped compatibility hooks, 125 user scene hashes, 21 file states, 20 private slot limit/hash guards and isolated JSON build/deploy. Mark PASS only after native runtime evidence. Phases 1-4 remain open.

Evidence: docs/rev18-source-evidence.md, docs/evidence/rev18-final-ordered-*, docs/evidence/rev18-persistence-*, docs/coverage-matrix.csv, docs/plugin-inventory-current.csv, docs/dependency-member-audit-expanded.csv, scripts/Invoke-UiRegression.ps1, MODELS.md and CONTRIBUTING.md.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 17

Overall INCOMPLETE. Phase 1 remains open: 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. No verified newer compatible release asset identified during the native-control work, no downgrade or third-party DLL replacement. docs/rev7-remaining-release-triage.csv remains authoritative.

## Verified revision 17

- StudioSceneSettings 1.3.2: actual native System Screen Effects submenu and four-control category discovery/open/close/expand/collapse. Header sprite and content visibility; native slider, text onEndEdit, reset button and map masking toggle. Native max-override input capped at twice slider maximum, finite and ordered camera clip interval; actual logical and Unity values, clamped slider and input readback. Slider endpoint recovery after overflow. 17 assertion groups.
- StudioSceneNavigation 1.0.3.0: actual native thumbnail selection on both pages and selected preview canvas/texture identity/dimensions/control availability, cancel and stale row/key/page/folder guards. Confirmed preview load/import requires explicit acknowledgement and exact target. Deliberate lifecycle-safe native route closes preview/browser then waits loader unload before calling Studio.LoadSceneCoroutine or ImportScene. Observes KKAPI load/import callback and actual count, load path readback, pending/completed operation state. Actual import preserves original cube/camera and adds expected second cube; confirmed load then replaces both. Not stock notification wrapper or audible/pixel notification claim. Seven additional groups in camera/navigation test; two-process tracking persistence reverified.
- StudioAddonLite 1.1.1.1: three native ratio entries, 12 shortcut entries, default/reset and same-mode conflict guard, exact cached rotation key synchronization. Native exact 2..32 stock leaf cube selection and native Move/Rotate/Scale/Rotate2; two-root actual transform, third root untouched. Explicit world pivot and native compound MoveRotEqualsCommand records position and rotation, verified undo/redo and stale transform guard. Physical hotkey activation, drag lifecycle, non-stock/nested guides remain pending. 23 groups.
- Final authoritative run rev17-final-bounded, 43 scripts / 484 PASS groups, all stderr empty, zero matched BepInEx and Unity exceptions; 125 pre-existing user scene hashes unchanged and 21 specified file states restored. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-073311699. Separate rev17-restart two-process diagnostic, 5 invocations / 47 PASS groups, both sessions zero matched errors, non-default persisted candidate and actual cube/camera restored; backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-073803766. Counts not added together. Temporary generated scene directories removed, Studio closed and port free.
- Staged/installed KK DLL SHA256 64716FC2C29CA515E322B6D70A85F503FCBBF6969DE5D506782A7FB68A783220; JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Inventory 209 definitions, 161 exact live registry identities; dependency pairs 635/637, live 477/477.
- Coverage 558 PASS (+66), 63 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. Breakdown: CharaStudio 50; Studio scene 3; Configuration Manager 31; Material Editor Studio 84; Timeline 102; QuickAccessBox 28; Plugin discovery 4; Transport 1; NodesConstraints 54; Item Layer Edit 13; StudioSceneSettings 30; RendererEditor 23; StudioAddonLite 57; CameraFrameMask 3; Lighting Tweaks 4; Studio Custom Masking 11; Light Manager 4; Studio Scene Initial Camera 20; Studio Scene Navigation 32; Maker/Studio Browser Folders 4. Not a complete UI denominator. KK runtime only, no commit.

## Next action

Read AGENTS.md and this checkpoint. Continue verified compatible ordinary stable release reconciliation without downgrade or repeated failed lookups. Establish alternate initial-camera object and native autosave fixture, BrowserFolders nested parent and other ordinary folder contexts. Expand RendererEditor projector/typed materials and texture controls, Timeline keyframe clipboard/nested groups, NodesConstraints smoothing/look-at/nested graph/persistence, suitable ordinary Light Manager target fixture. Continue additional installed general Studio adapters before missing plugin installation and complete native UI mapping. Preserve 43-script full regression, two-process navigation diagnostic, scoped compatibility hooks, 125 scene hashes, 21 specified file states, native fixture cleanup and isolated JSON build/deploy. Phases 1-4 remain open.

Evidence: docs/rev17-source-evidence.md, docs/evidence/rev17-final-bounded-*, docs/evidence/rev17-restart-*, docs/coverage-matrix.csv, docs/plugin-inventory-current.csv, docs/dependency-member-audit-expanded.csv, scripts/Invoke-UiRegression.ps1, MODELS.md and CONTRIBUTING.md.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 16

Overall INCOMPLETE. Phase 1 remains open: 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. GeBo source versions match installed 0.7.0.1/1.0.3.0 metadata; cached stable assets older, no verified newer compatible release, no downgrade or third-party DLL replacement. docs/rev7-remaining-release-triage.csv remains authoritative.

## Verified revision 16

- StudioSceneInitialCamera 0.7.0.1: all four bool and three shortcut entries, native resets, derived configuration refresh, strict key/conflict guards. Native two-save history, current/previous/next actual camera position/rotation/FOV and saved state, stale/boundary/disabled guards, fresh history captured after native load. Alternate protected camera object and autosave paths remain unverified.
- StudioSceneNavigation 1.0.3.0: all three bool and three shortcut entries and resets. Native open/close/reopen, list/page discovery with 13 generated scenes and two pages, exact current page/list guard, actual folder refresh. Native resume/next/previous/reload restores alternating stock cube and camera fixtures, explicit replacement confirmation, stale scene key and native validity guard. Requires browser closed/unloaded and no KKAPI load or notification; no user scene load. Native scene loader callback used, no synthetic input.
- BrowserFolders 4.0.2: native scene CurrentFolder discovery, exact child selection/root return, actual scene list refresh, stale keys and unknown child guards. Parent positive nested fixture, other browser contexts, search/expansion/scroll/save override pending.
- Compatibility: native GeBo rooted fallback was joined twice; version-specific Harmony prefix normalizes only existing exact native scene-list member in current folder. Native notification/loader race observed in intermediate run; closed/unloaded browser guard and KKAPI/notification busy check fixed it. No third-party DLL changes. Delete error logging includes exception stack. Regression now includes Unity output_log exception filter.
- Private navigation fixture: exact two generated stock cube slot hashes copied into 13 ordered snapshots in unique runner-owned scene subfolder. Native fixture load, hash-validated deletion of only generated files and exact pre-existing scene manifest. Added actual navigation tracking file and BrowserFolders cfg to restoration scope.
- Final authoritative rev16-final: 41 scripts / 437 PASS groups; empty stderr, zero matched BepInEx errors and Unity exceptions. 125 user scene file hashes unchanged, 21 specified preference/cache states restored. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-070315712; temporary fixture directory removed. Studio closed and port free.
- Separate two-process diagnostic rev16-restart: 5 test invocations / 40 PASS groups (not added to full regression total), first process persisted non-default fixture-01.png in native tracking file, second process restarted and resolved exact saved candidate/page and loaded cube [7,8,9], camera [4,5,6], FOV 52. Both sessions zero matched BepInEx/Unity errors; 125 pre-existing scene hashes and 21 specified states restored. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-070747564.
- Staged/installed KK DLL SHA256 864A2EA86463A102372B2916129BA2CE76B81D270D74304627EEBFEA95F0E53A; JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Inventory 209 definitions, 161 live registry identities; dependency pairs 635/637, live 477/477.
- Coverage 492 PASS (+49), 63 UNIMPLEMENTED, 11 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. Breakdown: CharaStudio 50; Studio scene 3; Configuration Manager 31; Material Editor Studio 84; Timeline 102; QuickAccessBox 28; Plugin discovery 4; Transport 1; NodesConstraints 54; Item Layer Edit 13; StudioSceneSettings 13; RendererEditor 23; StudioAddonLite 16; CameraFrameMask 3; Lighting Tweaks 4; Studio Custom Masking 11; Light Manager 4; Studio Scene Initial Camera 20; Studio Scene Navigation 24; Maker/Studio Browser Folders 4. Not a complete UI denominator. KK runtime only, no commit.

## Next action

Read AGENTS.md and this checkpoint. Continue compatible ordinary stable release reconciliation without downgrades/repeated failed lookups. Verify alternate initial-camera object creation and actual autosave preservation, browser thumbnail selection/direct load/import, invalid-file skip and notification audio. Extend general installed Studio adapters, especially native lighting/scene settings category controls, RendererEditor projector and typed material properties, StudioAddonLite multi-root gestures and shortcut config, Timeline keyframe clipboard/nested groups, NodesConstraints smoothing/look-at/nested graph/persistence. Establish suitable ordinary disposable target fixture for Light Manager before marking attach/speed/rotation/detach/persistence PASS. Preserve 41-script regression, native compatibility hooks, 125 user scene manifest, 21 specified file states, hash-validated private fixture cleanup, isolated JSON and verified E2E. Phases 1-4 remain open.

Evidence: docs/rev16-source-evidence.md, docs/evidence/rev16-final-*, docs/evidence/rev16-restart-*, docs/coverage-matrix.csv, docs/plugin-inventory-current.csv, docs/dependency-member-audit-expanded.csv, scripts/Invoke-UiRegression.ps1, MODELS.md and CONTRIBUTING.md.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 15

Overall INCOMPLETE. Phase 1 remains open: 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. Reviewed cached ordinary release triage; no verified new compatible assets, no third-party DLL replacements. docs/rev7-remaining-release-triage.csv remains authoritative.

## Verified revision 15

- Native workspace adapter: Add/Manipulate/Sound/System/none root menu, exact native multi-selection and clear, ordinary stock cube renderer visibility, folder rename, exact native cube-to-ordinary-root-folder reparent/unparent and expansion/collapse; actual world position preserved. Other object types, multi-object reparent and broader hierarchy pending.
- Native lighting adapter: light catalog and creation of All Directional/Point/Spot lights, native manipulate tab/panel, intensity/range/spot angle sliders and resets, enabled/shadow/draw target/color, exact selected light guards and actual Unity/OILightInfo/UI readback. Native stock spotlight property persistence verified; private shape guard rejects load against cube.
- Lighting Tweaks 1.1: actual initial Directional Chara shadow resolution 10000, bias .0075, strength 1, ForcePixel; native reapply requires explicit confirmation and converts newly added Auto lights to ForcePixel.
- Studio Custom Masking 1.2: config and native registered root/child mask creation, explicit acknowledgement of native undo history clear, actual layer 11 box collider, transforms, parent resolution and native deletion. Actual physics overlap hides parent renderer, exit restores; child collider persistence verified. Copy/import/overlapping masks and pixel-level line rendering pending.
- Light Manager 1.0.2.1: native spot panel and no-target state, Apply without target, guards. Exact live target attachment, tracker speed and actual detach implemented but not runtime-verified; appropriate target fixture and persistence pending. No user target assets loaded.
- Item Layer Edit: native exact multi-item selection/read, batch toggle/reset and explicit mixed-layer normalization, homogeneous active layers per root, mixed toggle guard and third item unaffected. Previous stale SavedLayers fix retained.
- Timeline 1.6: compatibility delegates could receive destroyed OCILight after delete/load and throw. Version-specific Harmony guard returns false only for destroyed/null light GameObject; runtime confirms guard executed and no matched errors. No third-party DLL modifications.
- Private fixture shape scope includes previous stock cubes, one native stock All light or registered root/child mask; exact IDs, shape and hash checked, max 18 generated slots; no arbitrary paths.
- Final authoritative run rev15-sixth: 39 scripts / 405 PASS groups, all stderr empty, zero matched runtime diagnostics. 125 existing user scene paths/lengths/SHA256 unchanged, 19 specified preference/cache states restored. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-063741126. Studio closed and port free.
- Staged/installed KK DLL SHA256 6A64D3DB592E52C4E6EC201D696DA643263349BF3AF4D0261EE849BFD3954ECB, JSON SHA256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Inventory 209 definitions, 161 exact live registry matches; dependency pairs 635/637, live 477/477.
- Coverage 443 PASS (+71), 59 UNIMPLEMENTED, 10 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. Breakdown: CharaStudio 49; Studio scene 3; Configuration Manager 31; Material Editor Studio 84; Timeline 102; QuickAccessBox 28; Plugin discovery 4; Transport 1; NodesConstraints 54; Item Layer Edit 13; StudioSceneSettings 13; RendererEditor 23; StudioAddonLite 16; CameraFrameMask 3; Lighting Tweaks 4; Studio Custom Masking 11; Light Manager 4. Not a complete UI denominator. KK runtime only, no commit.

## Next action

Read AGENTS.md and this checkpoint. Continue compatible ordinary release reconciliation without downgrades/repeated failed lookups. Extend general installed Studio adapters, especially GeBo StudioSceneNavigation/StudioSceneInitialCamera, StudioSceneSettings category controls, RendererEditor projector and other typed material controls, StudioAddonLite multi-root native gestures and shortcut config, Timeline keyframe clipboard/nested groups, NodesConstraints smoothing/look-at/nested graph/persistence. Add suitable disposable target fixture for Light Manager and verify actual attach/speed/rotation/detach/persistence before marking PASS. Preserve 39-script regression, native compatibility hooks, exact user scene manifest, 19 specified file states and isolated JSON build/deploy. Phase 1-4 remain open.

Evidence: docs/rev15-source-evidence.md, docs/evidence/rev15-sixth-*, docs/coverage-matrix.csv, docs/plugin-inventory-current.csv, docs/dependency-member-audit-expanded.csv, scripts/Invoke-UiRegression.ps1, MODELS.md and CONTRIBUTING.md.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 14

Overall INCOMPLETE. Phase 1 remains open: 149/202 exact release assembly hashes, 8 sampled variants, 40 unresolved reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. Cached ordinary release candidates reviewed; no verified new compatible assets or third-party changes. Existing release triage docs/rev7-remaining-release-triage.csv remains authoritative.

## Verified revision 14

- RendererEditor 1.6.0 adapter: native window, exact root target discovery, filters, selection, enabled/receive shadows/cast/reflection probe setters, reset; independent Material Editor renderer readback. Native material selection, registry discovery (40 rows on stock cube), queue/float/color/UV setters, native override save/load/reset/reload verified. Stock cube material mutation only. Projector, other types, multi-selection, texture asset/keyword/render type, mixed overrides pending.
- StudioAddonLite 1.1.1.1 adapter: native move Y/XZ, local/world X/Y/Z rotation, scale axes/uniform, exact selected root stock cube, actual Unity/tree readback. Native last-command undo/redo token guard verifies reference identity and live current transform. No simulated input; other guide types/multi-selection/continuous gesture lifecycle pending.
- CameraFrameMask 1.1.1.1 native utility adapter: active main-camera cache, bounded 1..30 native MaskFrames, actual render countdown; no pixel-equivalence or automatic trigger verification.
- Timeline: cross-track exact ordered paired trackIds/time selection and multi-key preset, actual FOV and position; flat group create/rename/collapse/expand/select/enable/disable/ungroup via native tree. Nested grouping and other controls pending.
- NodesConstraints: rotation/scale advanced factor/mirror/axes/damping, disabled selected update, actual transform/tree readback. Factor midpoint rotation .5; extrapolation >1 native numerical behavior differs from ideal (58.1038246 vs theoretical 60 in prior fixture), not generalized. Smoothing, look-at, reset-original and complex drivers pending.
- Final authoritative run rev14-advanced-fixed, 31 scripts / 343 PASS groups; zero matched runtime diagnostics; all stderr empty. 125 user scenes unchanged, 18 exact specified preference/cache file states restored, fourteen private fixture slots. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-061321896. Studio closed, port free. Revision 13 stale Item Layer Edit persistence fix still verified.
- Staged/installed KK DLL SHA-256 C54A404066C6F356663E57A78D22CA7EFD549415F626D865D4DED445B1FFB4D8, isolated JSON SHA-256 82EA58EB6FC1B542E7956AA89782864AC8A30846619698F6943B383247AF3FD1. Inventory 209 definitions, 161 live registry identities. Dependency pairs 635/637, live 477/477.
- Coverage 372 PASS (+62), 55 UNIMPLEMENTED, 7 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. Breakdown: CharaStudio 4; Studio scene 3; Configuration Manager 31; Material Editor Studio 84; Timeline 101; QuickAccessBox 28; Plugin discovery 4; Transport 1; NodesConstraints 54; Item Layer Edit 7; StudioSceneSettings 13; RendererEditor 23; StudioAddonLite 16; CameraFrameMask 3. Not a complete UI denominator. No KKS runtime claim, no commit.

## Next action

Read AGENTS.md and this checkpoint. Continue compatible ordinary stable release reconciliation without downgrades/repeated failed lookups. Add additional common installed general Studio adapters (Light Manager, StudioCustomMasking, Lighting Tweaks, native lighting/selection controls). Expand RendererEditor projector and material bool/enum/vector/tag/keyword controls, StudioAddonLite multi-root gesture and hotkey configuration, Item Layer Edit multi-selection, Timeline keyframe clipboard and nested groups, NodesConstraints smoothing/look-at/nested graph and advanced channel persistence. Preserve 31-script regression, scoped compatibility hook, exact user scene manifests, 18 specified file states and isolated JSON build/deploy. Mark PASS only after actual E2E. Phases 1-4 remain open.

Evidence: docs/rev14-source-evidence.md, docs/evidence/rev14-advanced-fixed-*, docs/coverage-matrix.csv, docs/plugin-inventory-current.csv, docs/dependency-member-audit-expanded.csv, scripts/Invoke-UiRegression.ps1, MODELS.md and CONTRIBUTING.md.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 13

Overall INCOMPLETE. Phase 1 still open: 149/202 exact release hashes, 8 sampled variants, 40 unresolved release reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch, 1 local project. No third-party DLL updates; cached ordinary release records reviewed, no verified compatible new assets. docs/rev7-remaining-release-triage.csv remains authoritative.

## Verified revision 13

- NodesConstraints position advanced mirror/factor/axis locks/damping, rotation/scale basic draft offset and update; two-root disabled/enabled advanced position persistence, actual Unity and tree readback.
- Timeline speed .5 and 2, same-track exact multi-key selection and native batch curve preset with actual FOV readback.
- Material Editor native clone and rename persistence, clone removal and original-name restoration.
- Item Layer Edit 1.1.3.1 sixth plugin adapter, exact single root selection, native homogeneous active layers 10/11, actual descendant counts and native baseline record.
- StudioSceneSettings 1.3.2 seventh plugin adapter, actual native SceneEffects controls, Camera.main and QualitySettings readback for map masking/near/far/shadow. Changed and reset scene persistence verified.
- Fixed native Item Layer Edit stale SavedLayers record on reset/reload with version-specific Harmony postfix; no third-party DLL changed. Hook only removes obsolete own record when no live override remains; native changed-layer path untouched. Initial failure rev13-final retained; fixed run verified both branches. Private sceneFixture now accepts one or two explicitly identified independent stock cubes, max twelve slots.
- Final authoritative run rev13-fixed: 24 scripts / 281 PASS groups, all stderr empty, zero matched runtime errors. 125 user scene paths/lengths/SHA256 unchanged, 16 exact specified preference/cache file states restored. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-054827537. Agent-owned Studio closed; port released.
- Staged/installed KK DLL SHA-256 EED9B8C8DF9EA47A9AC2AD372D63E71BDB3EC209E28244EC4F9A5F0B7F735D62. Inventory 209 definitions, 161 exact live registry matches; 635/637 resolved dependency pairs, 477/477 live pairs, known two residuals unchanged.
- Coverage 310 PASS (+40), 45 UNIMPLEMENTED, 6 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. Breakdown: CharaStudio 4; Studio scene 3; Configuration Manager 31; Material Editor Studio 84; Timeline 91; QuickAccessBox 28; Plugin discovery 4; Transport 1; NodesConstraints 44; Item Layer Edit 7; StudioSceneSettings 13. Enumerated controls are not a complete UI denominator. KK runtime only. No commit.

## Next action

Read AGENTS.md and this checkpoint. Continue verified compatible ordinary Studio release reconciliation without downgrades or repeated failed lookups. Prioritize additional common installed general Studio UI adapters (RendererEditor, StudioAddonLite, CameraFrameMask, native Studio scene/lighting controls), expand NodesConstraints rotation/scale advanced, smoothing and nested driver fixtures, Timeline cross-track/multi-key editing and group controls, Material Editor ordinary remaining controls. Extend Item Layer Edit multiple selection/heterogeneous guard and hotkey config; StudioSceneSettings category expansion. Preserve scoped empty-save fix, isolated JSON, 24-script regression, exact user scene manifest and specified preference restoration. Mark PASS only after actual E2E. Phases 1-4 remain open.

Evidence: docs/rev13-source-evidence.md, docs/evidence/rev13-fixed-*, docs/coverage-matrix.csv, docs/plugin-inventory-current.csv, docs/dependency-member-audit-expanded.csv, scripts/Invoke-UiRegression.ps1, MODELS.md and CONTRIBUTING.md.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 13 (intermediate verified)

Overall INCOMPLETE. Last fully completed intermediate regression rev13-full-first: 23 scripts, 271 PASS assertion groups, no matched runtime errors, 125 identical user scene hashes, 16 specified file states restored, Studio closed and port free. Source and intermediate evidence in docs/rev13-source-evidence.md. No third-party release changes. Revision 7 release triage remains authoritative.

Verified: NodesConstraints position advanced controls (factor/mirror/axes/damping), rotation/scale draft update fixtures, advanced position constraint disabled/enabled scene persistence; Timeline speed and same-track multi-key selection/presets; Material Editor clone and rename persistence; Item Layer Edit 1.1.3.1 native single-item layer controls. Two-cube private fixture support.

Current candidate: StudioSceneSettings adapter and combined scene settings/layer persistence test added. Runner rev13-final launched as owned process; reconcile its actual durable output before repeating build/deploy or mutating state. Coverage matrix has not yet been updated for revision 13. Final candidate test must pass before new controls are marked PASS.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 12

Overall goal INCOMPLETE. Revision 11 interrupted report reconciled against durable evidence; retained all verified work. No new third-party upgrades; 149/202 exact release assembly hashes, 8 sampled compatibility variants, 40 unresolved release reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch and 1 local project. Keep docs/rev7-remaining-release-triage.csv authoritative. Phase 1 still open, phase 2 partial, phases 3/4 pending.

## Verified revision 12

- NodesConstraints 1.7: seven new native draft/ordering actions. Position draft prepare, offset/alias editing, add, disabled same-channel selected update, reenable and adjacent independent order verified with actual Unity transforms. Rotation/scale draft-specific fixtures, advanced attributes, active/channel-changing update, nested/bone endpoints and interacting graphs pending.
- Timeline 1.6: native owner header collapse/expand and single selected key curve point add/select/edit/remove. Exact key and point identity, endpoint/collision guards, native time/value/in/out tangent callbacks; Camera FOV independently verified using Hermite interpolation. Other model-specific fixtures, group headers, multi-key selection and speed pending.
- Material Editor: verified renderer enabled, receive shadows, shadow casting, queue, UV offset/scale and shader identity persistence and reset through native private fixture scene saves/reloads. Keyword, material copy, rename and other object types remain pending.
- Final authoritative evidence docs/evidence/rev12-final-first-*: 18 scripts / 241 PASS groups, all stderr empty, zero matched runtime error diagnostics. 125 user scene paths/lengths/SHA-256 unchanged, 16/16 specified preference/cache file states restored. Backup bin/ui-regression-pretest-20261209-052209285. Agent-owned Studio closed and port released. A duplicate/preflight response was reconciled against completed durable evidence; no second run or user process termination.
- Staged/installed KK DLL SHA-256 7057493431ACD9A4DCD8D30B6CC6A91CF288FFC66BEE403ED6997B10640829CA. 209 definitions, 161 exact live registry matches; 634/636 dependency pairs resolved and 476/476 live pairs resolved. Existing two non-live/library residuals unchanged.
- Coverage: 270 PASS (+29), 44 UNIMPLEMENTED, 7 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED plugin-summary rows. Configuration Manager 31, Timeline 85, QuickAccessBox 28, Material Editor Studio 79, NodesConstraints 35, native/protocol 12. These are enumerated evidence rows, not a complete UI denominator. KK runtime only; no KKS claim. No commit.

## Next action

Read AGENTS.md and this checkpoint. Continue verified compatible ordinary Studio release reconciliation without downgrades or repeated failed lookups. Prioritize NodesConstraints advanced ordinary draft controls (mirror/factors/damping/axis locks and exact runtime readback), rotation/scale draft fixtures, then isolated constraint persistence using explicitly identified disposable root fixtures. Expand Timeline multi-selection, speed, group headers and remaining model-specific controls; Material Editor rename/copy persistence and remaining ordinary controls. Continue additional popular installed general Studio plugin adapters before missing-plugin/native phases. Preserve 18-script regression, user scene hash manifest, specified state restoration and isolated JSON build/deploy. Mark PASS only after real E2E.

Evidence: docs/rev12-source-evidence.md, docs/coverage-matrix.csv, docs/evidence/rev12-final-first-*, scripts/Invoke-UiRegression.ps1, tests/nodes_constraints_draft.py, tests/timeline_curve_points.py, tests/material_editor_persistence_extended.py, MODELS.md, CONTRIBUTING.md.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 11 (reconciled at revision 12)

Overall goal INCOMPLETE. Previous response timed out after verified E2E; no accepted report. Revision 12 inspection confirmed actual deployed assembly and all durable runtime evidence, without repeating deploy. Phase 1 still open: 149/202 official exact hash, 8 sampled compatibility variants, 40 unresolved releases, 3 runtime-partial compatibility patches, 1 static-only patch, 1 local project. No third-party release changes. Keep docs/rev7-remaining-release-triage.csv authoritative and avoid unverified downgrades.

## Verified baseline

- Staged and installed KK DLL SHA256 39BBC7ADACE0363EB58B8F7FD3030B0458C94E808DE77CE67F168007BCEF5467.
- 209 plugin definitions, 202 plugin-bearing assemblies, 161 exact live registry matches. 634/636 dependency pairs resolved; 476/476 live pairs resolved. 7186 references, unchanged two known residual Harmony references.
- 15 regression scripts, 213 PASS groups; 15 empty stderr files, zero matched error diagnostics. 125 user scene paths/lengths/hashes unchanged, 16 specified preference/cache file states restored. Studio closed, port released.
- Coverage: 241 PASS, 44 UNIMPLEMENTED, 5 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. Counts are not total UI coverage denominator.

## Revision 11 work retained

- sceneFixture test-only adapter: private opt-in directory, single stock cube, generated hashed slots, native save/load. Verified MaterialEditor alpha, RGBA, PNG override serialization, reset/reload restores 8x8 original texture and property originals (9 groups). Other scene serialization types and production scene management pending.
- NodesConstraints 1.7 adapter: 10 native actions, independent item/folder root guides, search/list/selection, create position/rotation/scale/all, toggle and remove, actual Unity plus tree readback (28 groups). Folder guide physical scale disabled; cube-to-cube scale PASS. Prior Timeline folder logical scale explicitly qualified.
- QuickAccessBox scroll/state, selectVisible, positive mod GUID search (6 groups): 86 native rows, top 0-8/bottom 77-85; 165 exact mod GUID results; modded spawn intentionally unsupported.
- Timeline native active model/track/header rows, search and All toggle (11 groups); wildcard and reordered AND/OR, bounded permutation expansion. Header mutation and curve points pending.

Evidence: docs/rev11-source-evidence.md; docs/evidence/rev11-timeline-first-*.jsonl, stderr/runtime/cache-restoration; bin/ui-regression-pretest-20261209-050237754; docs/coverage-matrix.csv; MODELS.md; CONTRIBUTING.md. No KKS runtime claim. Earlier regression runs preserved only five paths; no retrospective claim for additional paths. No commit.

## Next action

Expand NodesConstraints draft endpoints/update selected and ordering using native callbacks and isolated root fixtures. Expand Timeline curve points/tangents, multi-selection and header expansion; continue other common Studio controls. Preserve validated regression, hash manifests and preference restoration; only mark PASS after native E2E. Reconcile ordinary Studio releases with verified compatible stable assets only. Later phases remain open.

## Historical checkpoints

# KKStudioSocket goal checkpoint - revision 10

## Verified state

Overall goal INCOMPLETE. Phase 1 release reconciliation still open: 149/202 exact official release hash matches, 8 sampled compatibility variants, 40 unresolved release reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch, 1 local project. No third-party release change this revision. The existing rev7-remaining-release-triage.csv remains authoritative; preserve working versions and documented exceptions.

Release KKStudioSocket rebuilt and deployed via isolated Newtonsoft.Json pipeline. Installed and staged SHA-256 86D64EC548B3A605AD994733112172BE1D8ED1D0D89ACDA808FA1549D2EF93DF matched. Inventory 209 definitions/209 unique GUIDs, 202 plugin-bearing assemblies, 161/161 exact live registry identities. Static audit 634/636 pairs resolved, 7186 references; all 476 live consumer pairs resolve. Same two previously documented residual Harmony references. No missing declared hard dependencies or matched runtime errors. Agent-owned Studio closed and port 8765 released. No commit.

## Revision 10 completed work

1. Added MaterialEditorUiAdapter for exact loaded Material Editor Studio 4.1, fourth plugin adapter. Uses native MEStudio.UpdateUI, visibility, filter, actual SelectListPanel toggles and native virtual list. Supports explicit ordinary OCIItem without projectors. Validates live object identity, native row index plus kind/name/material/renderer, unique formatted material/renderer names, readiness and window state. Observes 54 actual rows on stock Cube (General); native main scroll firstRow=0 or 39, renderedCount=15, focus and list/filter discovery verified. State/discover count native list directly without rebuilding rows; no measured latency/token claim.
2. Native typed property read/set/reset: renderer enabled, receive shadows, shadow casting mode; render queue; float; RGBA; texture offset/scale; keyword code implemented but positive fixture unavailable. Runtime verified Unity actual values, SceneController override record and refreshed native row, invalid input and stale row rejection, original reset/removal. Cube alpha 1->0.37, render queue 4907->2450, RGBA white->(.25,.5,.75,1), AnotherRamp offset/scale (.25,.75). Native property filter beginning underscore retains seven base rows for unmatched property; ordinary unmatched name yields zero; corrected initial test expectation.
3. Shader options/read/set/reset through loaded shader registry and native MEStudio methods. Verified Shader Forge/main_item_studio_alpha -> Shader Forge/main_item_studio -> original identity, unknown shader rejection and guard against discarding render queue override. Native shader switch applies defaults; no full snapshot restore claim. Loaded registry did not yield positive non-hidden keyword metadata. Keyword remains IMPLEMENTED_UNVERIFIED.
4. Texture read/import/reset: static PNG base64, <=2 MiB, each dimension 1..2048, signature/header/chunk bounds, reject APNG, pre-decode via Unity. No arbitrary file paths. ColorMask 16x8 import verified matching live Unity texture and saved SceneController instance; reject malformed/oversized/truncated payloads. Native reset removes persisted override but leaves live texture until scene reload; returns reloadRequired=true. Actual asset restore after save/reload remains unverified; disposable fixture deleted.
5. Native material clipboard, clone/remove and rename: copy alpha/color edits between two stock cubes, verify target live and saved override then reset. Native .MECopy1 clone inherits float/color records; removal confirmed in native material collection and copy records. Actual rename panel, renderer list/toggle, valid name entry, selection guard, rename to KKSocketFixtureMaterial and back with saved rename record removed. Corrected first test's CopyContainer.IsEmpty method/property mismatch. Clipboard other property types, multi-renderer/copied-material rename remain pending.
6. Final combined regression runner now eleven scripts: smoke 2, config 16, scalar 13, timeline 24, transform 22, editor 11, quickaccess 15, material 39, material-clipboard 10, discovery 5, roundtrip 2 = 159 PASS assertion groups. Zero matched runtime errors, disposable scene restored; five QuickAccessBox cache/config states restored exactly. Backup bin/ui-regression-pretest-20261209-043225633 retained.
7. Coverage matrix 193 PASS (+60), 37 UNIMPLEMENTED, 6 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. Material Editor Studio 60 PASS, Timeline 70, Configuration Manager 31, QuickAccessBox 23, prior native/protocol 9. Rows are enumerated evidence, not total UI coverage denominator. No actual scene serialization, positive keyword, other clipboard types, side scroll, character/projector, geometry, export or KKS claim.
8. Updated MODELS.md, CONTRIBUTING.md and docs/rev10-source-evidence.md. No README changes, no third-party upgrades, no screenshot claim.

## Evidence and reproducibility

- src/KKStudioSocket.Core/UI/MaterialEditorUiAdapter.cs, UiCommandHandler registration, UiCommand fields, shared project
- tests/material_editor_ui.py, tests/material_editor_clipboard.py
- scripts/Invoke-UiRegression.ps1
- docs/evidence/rev10-final-{smoke,config,scalar,timeline,transform,editor,quickaccess,material,material-clipboard,discovery,roundtrip}.jsonl and corresponding stderr files
- docs/evidence/rev10-final-runtime.log, rev10-final-cache-restoration.csv
- docs/rev10-source-evidence.md, coverage-matrix.csv, dependency-member-audit-expanded.csv
- docs/plugin-inventory-current.csv, plugin-family-status.csv, live-plugin-registry.json
- docs/rev7-remaining-release-triage.csv still authoritative for unresolved release exceptions
- MODELS.md, CONTRIBUTING.md and game/_AgentBackups deployment rollback data.

## Next action

Read AGENTS.md and this checkpoint. Continue available general Studio stable release reconciliation using existing evidence; no unsafe downgrade or repeated unsuccessful source lookups. Prioritize independent native scene save/reload fixture (explicit temporary workspace-owned scene, preserve all user scenes and preferences) to verify MaterialEditor overrides and original texture restoration; add scene serialization coverage only after actual reload and material readback. Expand Timeline remaining model/filter/curve-point/multi-selection controls, MaterialEditor remaining ordinary UI controls and QuickAccessBox positive mod search/scroll; prioritize additional common Studio plugins such as NodesConstraints after verified baseline. Use fixed native APIs and model-specific mutation guards. Keep full eleven-script regression and evidence, build/deploy isolated JSON, close agent-owned Studio. Later phases remain open.

## Historical revision 9 and earlier checkpoints

# KKStudioSocket goal checkpoint - revision 9

## Verified state

Overall goal INCOMPLETE. Phase 1 release reconciliation still explicitly open: 149/202 exact official release hash matches, 8 sampled compatibility variants, 40 unresolved release reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch, 1 local project. No third-party upgrade or release disposition change this revision; rev7-remaining-release-triage.csv remains authoritative. Preserve working versions and documented exceptions.

Release KKStudioSocket rebuilt and deployed through isolated Newtonsoft.Json pipeline. Staged and installed SHA-256 A5F751D5A3B979AE089B6123C8B296D463A9B442A8D48B29EC7C0D06E1DC5D5C matched. Inventory 209 definitions/209 unique GUIDs, 202 plugin-bearing assemblies, 161/161 exact live registry identities. Static audit 634/636 pairs resolved, 7186 references; all 476 live consumer pairs resolve. Same two previously documented residual Harmony references. No missing declared hard dependencies, no matched error/fatal/missing-method/type-load log diagnostics. Agent-owned Studio closed, port 8765 released. No commit; preserve existing user/agent modifications.

## Revision 9 completed work

1. Timeline 1.6 root transform tracks: selectObject via native TreeNodeCtrl.SelectSingle, addObjectTransformTrack with exact live objectId and option position/rotation/scale. Require native selected OCI and root guide to match; restrict to ordinary item/folder root guides plus existing Camera FOV. Track metadata includes objectId/writable; keyframe values serialize Vector3 or quaternion [x,y,z,w]. Verified stock Cube (General) and ordinary Folder: position (0,0,0)->(2,4,6), rotation Y 0->90, scale (1,1,1)->(2,3,4) from 0s to 2s. Native tree readback at 1s (1,2,3), Y44.9999962, (1.5,2,2.5). Verified duplicate rejection, position enable/disable, key move, last-key removal, cleanup. Camera FOV final-key removal now verified. 22 PASS assertion groups in final transform E2E.
2. Fixed a previously latent native delete selection bug. First cube->folder sequence produced NullReferenceException in Graphic.set_color / TreeNodeObject.set_colorSelect. Installed Assembly-CSharp IL confirmed native single-node DeleteNode does not clear all selected-node references. Existing DeleteCommandHandler now deselects live nodes in the target subtree before delete, checks eligibility and confirms absence. Timeline selection rejects unavailable tree nodes. Reverified sequential cube/folder selection and deletion of selected child within parent fixture. Native scene tree restored.
3. Timeline selected-key editor: keyframeEditorState, useCurrentKeyframeValue, useCurrentKeyframeTime, applyCurvePreset (line/top/bottom/hermite/stairs), copyCurve, pasteCurve, invertCurve. Uses native methods on one live selected key with editor open and paused timeline for edits. Occupied cursor destination rejected. Infinite tangents serialize as strings. Camera FOV fixture 30 at 0s, 50 at 2s; at 0.5s actual camera FOV 35/38.75/31.25/33.125/30 for five presets. Native clipboard/invert and current value/time verify real camera interpolation, and restore camera/scene. 11 PASS assertion groups. New editor controls supported for root tracks but not individually verified on them; individual curve point and multi-selection editing remain pending.
4. QuickAccessBox 3.4.1 adapter (third plugin adapter) uses actual native ShowBox and Interface/SearchString/ListFilteringType, filtered virtual list _items, context menu and per-item grouping. Actions state/open/close/search/filter/results/focusSearch/selectFirstVisible/openContext/closeContext/setFavorite/setHidden/searchCategory/searchMod/spawn/spawnChild/spawnSibling. Exact current itemKey and selection guards, compact pagination. Four results for cube; root/child/sibling stock Cube (General) native group/category/slot 0/0/1 verified through independent tree. Both child and sibling attached to same requested folder. Negative terms and stale result rejection, four filters, context visibility, category search, native input focus/first rendered row, favorite/hide and restoration verified. Positive mod search fixture unverified, modded/SFX spawning intentionally rejected. Mod-wide grouping and remaining UI controls pending. 15 PASS assertion groups. Five QuickAccessBox preference/cache file states restored exactly (three existing SHA matches, two originally absent restored to absent).
5. Added scripts/Invoke-UiRegression.ps1. Builds/deploys KK, checks closed game and free port, backups five QuickAccessBox file states with manifest, launches disposable Studio, runs nine bounded tests with individual stdout/stderr and log evidence, closes own process, verifies/restores exact file states only when game processes closed. Fixed initial test harness Python passed() argument collision and retained .NET process handle before bounded WaitForExit. Final combined regression: smoke 2, config 16, scalar 13, Timeline 24, transforms 22, editor 11, QuickAccessBox 15, discovery 5, scene roundtrip 2 = 110 PASS assertion groups. Zero matched log errors, scene/config restored. Backup bin/ui-regression-pretest-20261209-040429721 retained.
6. Coverage matrix 133 PASS (+64), 27 UNIMPLEMENTED, 3 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED summaries. PASS rows: Configuration Manager 31, Timeline 70, QuickAccessBox 23, protocol/native 9. Implemented-unverified rows: Double config fixture, root transform key editor individual fixture, positive QuickAccessBox mod search. Counts represent enumerated evidence rows, not 100% coverage or a denominator of all UI functionality. Existing toolbar/hotkey-specific manual-only rows remain pending.
7. Updated MODELS.md and CONTRIBUTING.md, no README changes. Source/ABI evidence in rev9-source-evidence.md. No KKS verification or third-party upgrades. No screenshot claim.

## Evidence and reproducibility

- src/KKStudioSocket.Core/UI/TimelineUiAdapter.cs, QuickAccessBoxUiAdapter.cs
- src/KKStudioSocket.Core/Commands/DeleteCommandHandler.cs, UiCommandHandler registration, UiCommand request fields and shared project
- tests/timeline_root_transform.py, tests/timeline_keyframe_editor.py, tests/quick_access_box_ui.py
- scripts/Invoke-UiRegression.ps1
- docs/evidence/rev9-final-{smoke,config,scalar,timeline,transform,editor,quickaccess,discovery,roundtrip}.jsonl and matching stderr files
- docs/evidence/rev9-final-runtime.log, rev9-final-cache-restoration.csv
- docs/rev9-source-evidence.md, coverage-matrix.csv, dependency-member-audit-expanded.csv
- docs/plugin-inventory-current.csv, plugin-family-status.csv, live-plugin-registry.json
- docs/rev7-remaining-release-triage.csv still authoritative for unresolved release exceptions.
- MODELS.md, CONTRIBUTING.md, game/_AgentBackups deployment rollback data.

## Next action

Read AGENTS.md and this checkpoint. Continue available Phase 1 general Studio release reconciliation, using cached histories and explicitly documenting unavailable exceptions without downgrades or evading provider limits. Prioritize MaterialEditor Studio 4.1 native adapter: inspect exact loaded assembly and upstream source, map actual material/window/object selection and ordinary shader property controls, implement fixed model-specific operations, verify with disposable stock item and independent native material readback. Expand Timeline remaining curve-point, model search/filter, multi-selection, speed and trim controls with bounded fixtures; expand QuickAccessBox positive mod search and remaining safe context/navigation controls; continue Configuration Manager unverified scalar/keybind/geometry. Build/deploy through isolated JSON and use scripts/Invoke-UiRegression.ps1 to preserve previous results and preference files. Update coverage only after verified runtime and keep all later phases open.

## Historical revision 8 and earlier checkpoints

# KKStudioSocket goal checkpoint - revision 8

## Verified state

Overall goal INCOMPLETE. Phase 1 release reconciliation remains explicitly open: 149/202 exact official release hash matches, 8 sampled compatibility variants, 40 unresolved release reconciliations, 3 runtime-partial compatibility patches, 1 static-only patch, 1 local project. 48 cached release histories. No third-party plugin replacement or release disposition change this revision. Preserve working binaries and release exceptions recorded in rev7-remaining-release-triage.csv. Do not declare Phase 1 complete.

Release KKStudioSocket rebuilt and deployed with the existing private Newtonsoft.Json pipeline. Installed DLL matches staged SHA-256 1A788E7E595C692D777A494042F8A459ABF63895DC6B6EB3A0F38A1DD1AE5C37. 209 definitions, 209 unique GUIDs, 202 plugin-bearing assemblies, 161/161 exact live identity matches. 634/636 static consumer/dependency pairs resolve, 7186 references, all 476 live plugin consumer pairs resolve. Two previously documented residual old Harmony references unchanged. No missing declared hard dependencies or matched runtime error/fatal/missing-method/type-load log diagnostics. Agent-owned Studio closed and port 8765 released. No commit made.

## Revision 8 completed work

1. Extended Configuration Manager 19.1 native adapter with getScalar/setScalar/resetScalar, number/option fields, scalarWritable discovery, native default/range/list metadata, finite numeric validation, Int32 integral/overflow checks, Single overflow checks and exact enum member names. Supports ordinary Int32, Single, Double and non-flags enums excluding KeyCode. First runtime attempt revealed that ConfigSettingEntry populates standard TOML converters; corrected the gate to reject read-only and custom drawers rather than ordinary converter presence. Typed Set/Get does not invoke text conversion. Tests for FPS Counter Screen position (TextAnchor LowerRight -> UpperLeft), StudioWindowResize height expansion (Single 0.3 -> 0.4, range 0..1), Graphics Settings pixel light count (Int32 -1 -> 8, range -1..32) verify independent persisted config, invalid input rejection, reset and restoration. 13 PASS assertion groups. Double implemented but individually unverified; downstream effect after restart not claimed for restart-required settings.
2. Added TimelineUiAdapter for exact installed Timeline 1.6, registered in UiCommandHandler. Uses public visibility/transport APIs and fixed version-checked reflection for native callbacks. Implements window state/open/close, idempotent play/pause/stop, seek, frame stepping, duration/FPS/block length/divisions inputs, zoom buttons, help, tracks and keyframe metadata, creation of built-in global Camera FOV track, track selection/clear, keyframe capture and track removal. Validates finite values, limits grid to 2000 blocks, requires pause for edits/stepping, paginates data. Track IDs are native session-local hashes; not portable across reloads.
3. Extended Timeline native track/keyframe editing: setTrackEnabled, selectKeyframe, clearKeyframeSelection, previousKeyframe, nextKeyframe, moveKeyframe, deleteKeyframe. Uses native TryMoveKeyframe and DeleteKeyframes; collision rejected and original keys preserved. Rejects deletion with LeftAlt held to avoid native ripple deletion. All track mutations are deliberately limited to verified Timeline/cameraFOV; metadata discovery and single selection are available for other tracks but not independently verified. Last-key deletion removing track is implemented from native behavior but not individually E2E-verified.
4. Timeline E2E in empty disposable scene: 24 PASS assertion groups. Created camera FOV track, captured native FOV=30 at 0s and 50 at 2s, verified actual camera FOV=40 at 1s via independent camera/getview, verified transport advances and pauses, native 24-FPS stepping, stop applies first key, disabled track prevents interpolation and re-enable resumes, single-key editor navigation, occupied destination rejection, move 2s -> 3s, actual FOV=40 at 1.5s, third key add/delete, removal/cleanup. Restored camera and scene, duration/FPS/grid/help/selection. Session-only zoom changed from 1 to 0.997499943 due multiplicative zoom in/out; process closed. No visual screenshot claimed.
5. Final all-in-one regression on latest deployed build: smoke 2 PASS, Configuration Manager prior controls 16 PASS, scalar 13 PASS, Timeline 24 PASS, registry 5 PASS, scene roundtrip 2 PASS; 62 assertion groups total. All original config values restored. No new matched log errors. Coverage matrix: 69 PASS (+42), 25 UNIMPLEMENTED, 2 IMPLEMENTED_UNVERIFIED, 209 UNMAPPED plugin summary rows. Configuration Manager 31 PASS rows, Timeline 30 PASS rows, prior protocol/native 8 PASS. Counts are enumerated evidence rows, not a percentage of complete UI functional coverage.
6. Updated MODELS.md and CONTRIBUTING.md; no README changes. Source research and inspected local ABI documented in rev8-source-evidence.md. No KKS deployment/runtime verification. No third-party upgrade in this revision.

## Evidence and reproducibility

- src/KKStudioSocket.Core/UI/ConfigurationManagerUiAdapter.cs
- src/KKStudioSocket.Core/UI/TimelineUiAdapter.cs
- UiCommandHandler registration, shared project and UiCommand request fields
- tests/configuration_manager_scalar.py, tests/timeline_ui.py
- docs/evidence/rev8-final-{smoke,config,scalar,timeline,discovery,roundtrip}.jsonl and matching stderr files
- docs/evidence/rev8-final-runtime.log
- docs/rev8-source-evidence.md, docs/coverage-matrix.csv, docs/dependency-member-audit-expanded.csv
- docs/plugin-inventory-current.csv and live-plugin-registry.json
- docs/rev7-remaining-release-triage.csv still authoritative for unresolved release exceptions
- MODELS.md and CONTRIBUTING.md
- KK staged deployment and game/_AgentBackups rollback data.

## Next action

Read AGENTS.md and this checkpoint. Continue reconciliation of remaining available general Studio plugin release assets without unsafe downgrades or repeated unsuccessful source queries; document unavailable exceptions explicitly. Extend Timeline model-specific native adapters for ordinary object transforms (disposable cube/folder fixtures with independent tree/transform readback), keyframe editor value/time/curve controls and other unverified controls, and test implemented-unverified last-key deletion. Extend Configuration Manager supported types only with safe specific fixtures (Double, keyboard shortcuts, bounded ordinary fields), window geometry and other UI controls. Prioritize QuickAccessBox and MaterialEditor native UI adapters after the initial Timeline coverage is stable. Keep mutations model-specific and fixed; avoid arbitrary reflection. Build/deploy KK with isolated JSON, run all existing regression tests, add runtime evidence rows only after actual state/action verification and restoration. Later phases remain open.

## Historical revision 7 and earlier checkpoints

# KKStudioSocket goal checkpoint - revision 7

## Verified state

Overall goal INCOMPLETE. Phase 1 remains INCOMPLETE: 149/202 exact official release hash matches, 8 sampled official compatibility variants, 40 unresolved release reconciliations, 3 runtime-partial patches, 1 static-only patch, 1 local project. 48 cached repository release histories. No third-party plugin replacement this revision. Corrected UniformUniforms source repository (zero stable releases); dispositioned retained MaterialLink and RendererEditor more precisely. Use docs/rev7-remaining-release-triage.csv. To avoid indefinitely postponing useful UI implementation for unavailable releases, started the first adapter on the verified current installation while release exceptions remain explicitly open. Do not claim Phase 1 fully complete.

KKStudioSocket Release KK source was changed, built and deployed through the existing private Newtonsoft.Json pipeline. Latest runtime registry: 161/161 exact identity matches, 209 unique on-disk plugin definitions, 202 plugin-bearing assemblies. All declared hard dependencies satisfied. Final regression log has zero matched errors/fatal/type-load/missing-method diagnostics. Expanded static audit: 634/636 pairs resolve, 7186 member references, 476/476 live plugin consumer pairs resolve. Two residual old Harmony references unchanged. Agent-owned Studio closed, port 8765 released. No repo commit made; preserve all existing user and agent modifications.

## Revision 7 completed work

1. Added modular UI protocol: UiCommand request, UiCommandHandler, IUiAdapter, ConfigurationManagerUiAdapter. Registration and explicit action allowlist; dispatch on Unity main thread, exact GUID/type and version 19.1 checks, bounded pagination, structured request correlation/errors, compact response. No arbitrary remote reflection invocation, custom drawer execution or string config value export. Existing protocol unchanged.
2. Configuration Manager native UI adapter implements discover, state, open, close, search (including clear), filter (normal/shortcuts/advanced), debug, groups, collapse, collapseAll, settings, getBoolean, setBoolean, resetBoolean. Uses actual plugin instance, native setters/filtered groups/setting Set and Get. Boolean writes reject read-only/custom drawers; require visible, expanded, unique matching entry. It does not yet support non-boolean control editing, window geometry/scrolling, log/URL/tooltip controls, physical F1 hotkey path, or any other plugin adapter. See MODELS.md and CONTRIBUTING.md.
3. Final E2E tests/configuration_manager_ui.py: 16 PASS assertion groups. Open native window with 92 groups, search FPS Counter (8 settings), verify disabled controls, read and change FPS Counter General/Enable false -> true -> false (independent persisted config file readback), all three filters, collapse/expand a group, pagination/validation, collapse and expand all 92 groups, debug toggle/list rebuild, restore all per-group states, close and restore initial window/filter/search/debug/default state. Actual configuration was restored, including Enable=false. No claim of visual screenshot verification or exhaustive per-setting coverage.
4. Final smoke/discovery/scene create-read-delete roundtrip PASS. Final coverage matrix 27 PASS rows (previous 8 plus 19 Configuration Manager rows), 16 detailed UNIMPLEMENTED rows, 209 UNMAPPED plugin summary rows. Retain manual-only F1 shortcut row. No overall functional coverage percentage established.
5. Latency/compact-payload benchmark (30 measured requests per case after 3 warmups): state 236 bytes / p50 32.815 ms / p95 36.957 ms; full 92 groups 9146 bytes / 32.513 ms / 37.004 ms; 10 groups 1072 bytes / 32.532 ms / 33.768 ms; exact FPS GUID 203 bytes / 32.391 ms / 33.255 ms. Exact GUID reduces response bytes by 97.78% vs full list; 10-group page reduces by 88.28%. These are UTF-8 JSON response bytes, not token counts. Round-trip latency includes game main-thread scheduling; no assertion about other hardware or causal frame timing.
6. Release audit: corrected cptgrey/KK_UniformUniforms source and cached complete zero-release history; MaterialLink same-version sampled match preserved; RendererEditor legacy source match, binary unverified. Existing release audit counts unchanged. No unnecessary overwrite, no downgrade.

## Evidence

- src/KKStudioSocket.Core/UI/ConfigurationManagerUiAdapter.cs
- src/KKStudioSocket.Core/Commands/UiCommandHandler.cs, Models/Requests.cs, shared project includes and dispatch
- tests/configuration_manager_ui.py, tests/benchmark_configuration_manager_ui.py
- docs/evidence/rev7-config-manager-final-e2e.jsonl (16 assertions), rev7-config-manager-benchmark.jsonl
- docs/evidence/rev7-ui-final-{smoke,discovery,roundtrip}.jsonl, rev7-ui-final-runtime.log
- docs/rev7-source-evidence.md, rev7-remaining-release-triage.csv, dependency-member-audit-expanded.csv, coverage-matrix.csv
- MODELS.md, CONTRIBUTING.md updated; no changes to README language files.
- KK isolated deploy backup is retained under game/_AgentBackups.

## Next action

Read AGENTS.md and this checkpoint. Reconcile remaining genuinely available and relevant general Studio release assets without repeating unsuccessful upstream searches or downgrading working compatible binaries. Keep all unresolved release exceptions explicit. Continue modular UI coverage: extend Configuration Manager with typed ordinary numeric/enum controls and validation/readback, and implement Timeline native adapter using exact installed 1.6 API/source and disposable scene/track fixtures. Keep unsupported custom drawers, private data and unknown version layouts out of generic reflection. Verify every operation in actual Studio with bounded E2E and restoration. Benchmark compact requests where relevant. Build/deploy KK through isolation pipeline and update coverage matrix only for verified functionality. Later phases (remaining popular plugins, additional open-source plugins, native UI) remain open.

## Historical revision 6 and earlier checkpoints

# KKStudioSocket goal checkpoint - revision 6

## Verified state

Phase 1 remains INCOMPLETE. Preserve the working KK deployment, prior compatibility patches, user modifications, and all rollback manifests. Latest Studio regression loaded 161 plugin instances; 161 exact live identities match the disk inventory. All declared hard dependencies were satisfied; zero matched error/fatal/missing-method/type-load diagnostics. Smoke, registry discovery, and disposable scene create/read/delete passed. Agent-owned Studio closed and port 8765 released. Release KKStudioSocket was rebuilt and deployed with the existing isolated JSON pipeline; no KKStudioSocket application source was changed in this revision.

Inventory: 209 plugin definitions, 209 unique GUIDs, 202 plugin-bearing assemblies. Current release reconciliation: 149 exact official release hash matches, 8 sampled official release compatibility variants (preserved Harmony20 retarget), 40 unresolved release reconciliations, 3 runtime-partial compatibility patches, 1 static-only compatibility patch, 1 local project. Historical HTTP 403 labels in plugin-family-status.csv are not statements about current rate limits. Read rev6-remaining-release-triage.csv for dispositions. Coverage remains 209 UNMAPPED plugin summaries, 13 UNIMPLEMENTED detailed plugin-control rows, 8 verified protocol/native PASS rows. No complete UI functional coverage percentage established.

## Revision 6 completed work

1. Resolved the external jim60105 distribution channel. The author catalog loads language-specific HTML dynamically; read the public en.html and nine individual plugin pages, then their public share listings. Downloaded nine correct KK RAR archives from the author public file host, locally hashed and extracted only DLLs after checking archive entries. Official author files do not supply publisher digests; local SHA-256 is recorded, not a publisher signature. Two actual upgrades: Coordinate Load Option RV 1.1.9 / PV 22.05.08.0 and Studio Chara Only Load Body RV 1.3.11 / PV 23.10.01.0. Both passed isolated-overlay ABI preflight and reversible transaction, followed by Studio startup/registry/scene regression.
2. Six other jim60105 files have matching installed plugin version metadata and identical compared method IL, type attributes, field descriptors, resource names, and assembly attributes. The compared assembly reference difference is installed 0Harmony20 instead of official 0Harmony 2.0.0.0. Preserve current compatible binaries, classified OFFICIAL_RELEASE_COMPAT_VARIANT (not exact binary hash equality). Auto Close Loading Scene Window RV 1.0.4, Chara Light Linked To Camera RV 1.1.7, Menu Scrolling Text RV 1.2.1, Reflect FK Fix RV 1.0.4, Simple Color On Girls RV 1.2.0, Studio Text Plugin RV 1.1.6. The downloaded Menu Scrolling Text release actually reports PV 20.09.10.0, not the newer PV inferred from changelog in rev5; archive metadata supersedes that hypothesis.
3. PluginListTool RV 1.1.0 contains PluginListTool.dll PV 21.08.28.0, GUID com.jim60105.pluginlisttool, and netstandard 2.0 reference. Legacy installed KK_PluginListTool.dll PV 20.08.05.0 uses GUID com.jim60105.kk.pluginlisttool. No netstandard.dll in game managed/BepInEx directories. Preserve existing working KK version pending source-level net35 port/framework and config/GUID migration review. Do not install two plugin variants or copy a framework facade without verifying real type compatibility.
4. Found three official public Patreon attachments from ManlyMarco (SliderHighlight, MoreAccessoryParents, StudioCameraObjectTweaks). All three downloaded as valid ZIPs. SliderHighlight upgraded 2.1.2 -> 2.2 with preflight and reversible transaction. MoreAccessoryParents 2.0.1 exact hash match. StudioCameraObjectTweaks 1.0 matches sampled IL/metadata but uses installed Harmony20 retarget; retain, as with the six jim DLLs. Also classified previously inspected StudioPOV 1.1.1 (rev5) as a compatible official release variant. These comparisons are not proof of full binary equivalence.
5. Identified exact 2155X source repositories and latest stable KK assets. Updated MakerAdditions 1.0.1, MakerRandomPicker 1.3.1, MakerSearch 1.5.2, TalkFreeCamera 1.0.1. TalkFreeCamera's type/name changed but GUID and both KK/KKP process filters match; KKAPI 1.32 dependency satisfied by installed 1.48.1. Overlay found no new unresolved members; MakerAdditions update removed its old Harmony unresolved reference. Four reversible DLL replacements and Studio regression passed. These plugins and SliderHighlight are non-Studio process-specific; their main-game/Maker functionality has not been verified in this turn.
6. Identified KoikDaisy/KK_CharaLightDisabler and KK_FixationalEyeMovementVR official assets; both exact hash match (1.0.1 and 1.0.0). Found canonical Startup-Plugins repository and exact Animal42069/AdditionalFKNodes KK GUID/source. Startup latest r3 has no attached DLL asset and historical KK assets are older than installed; no downgrade. AdditionalFKNodes has no stable release asset. Secondary community compendium points to external mod-sharing channel for several Njaecha tools and VMDPlay. Do not infer current release versions from it. Cached eight additional repository histories; total 47.
7. Final expanded static audit: 634/636 consumer/dependency pairs resolve, 7185 member references, 476/476 live-plugin consumer pairs resolve. Two residual references: one non-Studio/unloaded plugin's old Harmony Patch signature, and XUnity legacy Harmony 1.2 probe. No new unresolved pairs. Three transactions this revision, seven plugin DLL replacements total (2 + 1 + 4), each hash-verified with rollback. Three already-installed binaries newly hash-matched (MoreAccessoryParents and two KoikDaisy DLLs). No new optional plugins installed. No KKS deployment, no repository commit.

## Evidence and reproducibility

- docs/rev6-author-release-assets.csv, rev6-author-release-preflight.csv, rev6-author-same-version-compatibility.csv, rev6-author-share-audit.csv
- docs/rev6-patreon-release-assets.csv, rev6-patreon-release-preflight.csv, rev6-camera-tweaks-compatibility.csv
- docs/rev6-2155x-assets.csv, rev6-2155x-preflight.csv, rev6-koikdaisy-assets.csv, rev6-koikdaisy-preflight.csv
- docs/rev6-overlay-audit.csv, rev6-patreon-overlay-audit.csv, rev6-2155x-overlay-audit.csv, dependency-member-audit-expanded.csv
- docs/transaction-rev6-jim60105.csv, transaction-rev6-sliderhighlight.csv, transaction-rev6-2155x.csv. Backup manifests in game/_AgentBackups; bin/transaction-<batch>-manifest.txt.
- docs/evidence/rev6-{jim60105,final,2155x}-{smoke,discovery,roundtrip}.jsonl and corresponding runtime logs.
- docs/rev6-source-evidence.md, rev6-remaining-release-triage.csv, plugin-family-status.csv, plugin-inventory-current.csv, coverage-matrix.csv
- docs/evidence/release-histories/*.json: 47 cached histories. Reuse, do not refetch unnecessarily or evade rate limits.
- bin/rev6-dependency-preflight contains isolated DLL overlay for reproduction.

## Next action

Use rev6-remaining-release-triage.csv instead of repeating earlier searches. Remaining 40 assemblies: 15 cached-history asset reconciliations, 9 unresolved source repositories, 7 GeBo preserve-newer/source-match cases, 5 community release channels unverified, 2 installed newer than available assets, 1 framework/GUID migration, 1 source repo without stable binary. Prioritize remaining general Studio tool releases and safe compatibility dispositions; verify legitimate author distributions and exact KK identity. Do not downgrade or replace compatibility variants just to increase hash-match percentage. For unavailable upstream binaries, record concrete source/release evidence and preserve working versions. Do not falsely claim all stable releases are verified. Once available upgrades have been reconciled and remaining exceptions explicitly documented, proceed to modular native ConfigurationManager and Timeline UI adapters with actual runtime state/action readback, then continue installed popular plugins. Full functional coverage is still unachieved; registry discovery is not plugin UI coverage.

## Historical revision 5 and earlier checkpoints

# KKStudioSocket goal checkpoint - revision 5

## Verified state

Phase 1 remains INCOMPLETE. Preserve prior deployments, compatibility patches, user modifications and rollback manifests. Final Studio startup loaded 161 plugin instances; all 161 exact live identities match the disk inventory. Declared hard dependencies are satisfied. The final runtime log contained no matched error/fatal/missing-method/type-load diagnostics. Smoke, registry discovery and disposable scene roundtrip passed. Agent-owned Studio is closed and port 8765 is released.

Inventory: 209 plugin definitions, 209 unique GUIDs, 202 plugin-bearing assemblies. Release audit: 139 official asset hash matches, 58 unresolved release reconciliations, three runtime-partial local compatibility patches, one static-only local patch, and one local project. Historical HTTP 403 labels in plugin-family-status.csv are not current rate-limit assertions; the more precise remaining disposition is in rev5-remaining-release-triage.csv. Coverage: 209 UNMAPPED plugin summaries, 13 UNIMPLEMENTED detailed plugin-control rows, 8 verified protocol/native PASS rows. No complete UI functional coverage percentage is established.

## Revision 5 completed work

- Cached 22 remaining repository release histories after revision 4, then one additional history for Mantas-2155X/StudioAccessoryNames. Total: 39 cached histories. No prerelease installation or repeated failed rate-limit requests.
- Staged 13 official assets for the reviewed tools/legacy comparisons, plus the StudioAccessoryNames asset. Verified size and publisher digest when present, and recorded local SHA-256. Reused staged revision 4 assets for previously flagged process/type changes.
- Applied one hash-verified, reversible transaction of 11 plugin DLL replacements after isolated-overlay ABI preflight found no new unresolved pairs: Character Replacer 1.7, Clothing State Menu 5.2.1, HeightBarX 4.0, Remove To Recycle Bin 2.0, Additional Skin Effects 3.0.2, Studio Extra Move Axis 3.1, Move Controller KOI 1.7.1.2, FreeH Defaults 2.0.2.1, LockOnPlugin 2.7.0.1, MakerBridge 1.0.5.1, Expand Male Maker 1.3.0.0. KKAPI 1.48.1 and KSOX 7.1.3 satisfy the relevant versioned dependencies. The new FreeH Defaults has Koikatu / Koikatsu Party process filters, so exactly one expected GUID is no longer live in Studio (162 -> 161). Non-Studio feature paths were not tested in this run.
- StudioMiscSearch 1.2.0, AdvIKPlugin 1.7.1, and MoarCamz 1.0.8 already match official release binary hashes. StudioAccessoryNames v1.1.1 KK asset contains byte-identical installed metadata version 1.1.0, despite source declaring 1.1.1; no deployment needed. Do not misreport the plugin metadata as 1.1.1.
- Final installed expanded ABI audit: 633/636 consumer/dependency pairs resolved, 7159 member references; all 476 live-plugin consumer pairs resolve. Three residual Harmony references are unchanged (two non-Studio/unloaded plugin assemblies and XUnity legacy loader probe). No new issue from this revision.
- Same-version compatibility: installed StudioPOV 1.1.1 has identical sampled method IL/type attributes/fields/resource names/assembly attributes to the official asset, but has 0Harmony20 instead of 0Harmony. Preserve the existing compatibility change. MaterialLink 1.0.0.0 matched those sampled categories including references, but differs in binary hash; preserve it pending more complete provenance. This sampled comparison is not proof of full binary equivalence.
- Author source research: jim60105 moved binary releases to a personal blog, so the public GitHub release list is incomplete for this family. Author changelog explicitly identifies newer KK Coordinate Load Option PV 22.05.08.0 (RV 1.1.9), KK Studio Chara Only Load Body PV 23.10.01.0 (RV 1.3.11), and Studio Menu Scrolling Text PV 20.12.25.0 (RV 1.2.1). Correct KK binary downloads not yet verified. Do not substitute Sunshine builds. GeBo source constants match some installed versions, and other installed versions exceed historical GitHub assets; preserve rather than downgrade. RendererEditor 1.6.0 matches inspected legacy source, but the inspected recent release bundles omit its binary. AdditionalFKNodes repo candidates found but exact identity not confirmed. ClothingStateMenuX 1.1.0.1 drops the Party process filter, so retained installed 1.0.3.0 pending compatibility review.
- Remaining 58 assemblies triaged: 21 cached-history asset reconciliations, 17 unknown source repositories, 7 GeBo preserve-newer/source-match cases, 9 external author release channel cases, 4 repositories with zero stable GitHub releases. No claim that these are already latest stable. No new plugin installed, no KKS binary deployed, no repository commit made. Existing KKStudioSocket app source and JSON deployment pipeline were not changed this revision; existing deployed build passed runtime regression.

## Evidence

- docs/rev5-release-assets.csv, rev5-release-preflight.csv, rev5-keel-legacy-preflight.csv, rev5-selected-candidates.csv
- docs/rev5-overlay-audit.csv, dependency-member-audit-expanded.csv, rev5-same-version-compatibility.csv
- docs/transaction-rev5-reviewed-tools.csv; rollback manifest under game/_AgentBackups and bin/transaction-rev5-reviewed-tools-manifest.txt
- docs/evidence/rev5-reviewed-tools-{smoke,discovery,roundtrip}.jsonl and rev5-reviewed-tools-runtime.log
- docs/rev5-accessory-names-asset.csv and rev5-accessory-names-preflight.csv
- docs/rev5-source-evidence.md, rev5-remaining-release-triage.csv, plugin-family-status.csv, plugin-inventory-current.csv, coverage-matrix.csv
- docs/evidence/release-histories/*.json: reuse cached metadata; do not repeatedly fetch identical histories.
- bin/rev5-dependency-preflight: isolated staging overlay retained for reproducibility.

## Next action

Continue Phase 1 with rev5-remaining-release-triage.csv, prioritizing the actual available newer KK assets, official external author release channel, legacy/source-only releases and unresolved exact GUID provenance. Preserve installed binaries where newer or compatibility-retargeted. Avoid repeated source searches that already yielded no result. Validate source/game identity, dependencies and safe reversible transactions. Do not declare Phase 1 complete on hash percentage alone. Once remaining upgrades are reconciled or explicitly dispositioned with evidence, begin installed popular plugin UI adapters, starting ConfigurationManager and Timeline, with native state/action readback and per-control E2E PASS criteria.

## Historical revision 4 and earlier checkpoints

# KKStudioSocket goal checkpoint - revision 4

## Verified state

Phase 1 remains INCOMPLETE. Preserve all prior deployments and rollback manifests. The final Studio launch loaded 162 plugins and exact GUID, assembly, type, and normalized version reconciliation matched all 162 live instances. No unsatisfied declared hard dependencies or matched error/fatal/missing-method/type-load diagnostics were observed. Smoke, discovery, and disposable scene roundtrip tests passed. The agent-owned Studio was closed and port 8765 released.

Inventory: 209 definitions, 209 unique GUIDs, 202 plugin-bearing assemblies. Release audit: 124 official release hash matches, 73 unresolved release lookups (56 required and 17 historical HTTP 403 statuses), 3 local compatibility patches with partial runtime verification, 1 static-only patch, and 1 local project. Historical HTTP 403 status labels do not imply the current REST budget is exhausted. Coverage: 209 UNMAPPED plugin summaries, 13 UNIMPLEMENTED detailed plugin-control rows, 8 verified protocol/native PASS rows. No complete UI coverage percentage is established.

## Revision 4 completed work

- Added scripts/Cache-PluginReleaseHistories.ps1. Deduplicated the source-hint queue to 38 repositories at planning time. It caches stable release histories, preserves partial results, filters draft/prerelease releases and stops on bounded request/rate limits. After the API reset, 18 requests cached complete histories for 16 repositories. Cached histories under docs/evidence/release-histories are authoritative for the fetched date, not an indefinitely current release list.
- Added six source hints: Mantas-2155X/StudioPOV, Njaecha/StudioKeybinds, Njaecha/TreeNodeNaming, Njaecha/MakerAnimatePoseToggle, and two additional KeelPlugins DLLs. The Njaecha repository matches are discovery hints; exact source/asset GUID matching remains required.
- Added scripts/Compare-PluginReleaseCandidate.ps1. It compares installed plugin GUID sets, names/versions, process filters, concrete types and SHA-256. Initial 13 DLLs hash-matched. Staged 20 official release assets from cached URLs and sizes, checked publisher SHA-256 when provided, and generated docs/rev4-release-preflight.csv. Results: 15 upgrade candidates, 5 hash matches, 9 manual-review rows, 7 downgrade-review rows, and 2 unmatched candidates (including a legacy GUID change). Some rows represent repeated bundled dependencies, not distinct installed plugins. No automatic downgrade or unrelated new plugin install.
- Expanded scripts/Test-PluginDependencyMembers.ps1 with -AllInstalledDependencies. Original expanded audit: 630/633 pairs resolved (7100 member references total). Isolated overlay preflight detected a new TextResourceRedirector 1.4.4.3 reference to the removed XUnity Features.get_SupportsSceneManager. Added scripts/Patch-TextResourceRedirectorForXUnity.ps1, validating the exact old IL and Unity SceneManager APIs, preserving the original catch/fallback method and selecting the existing SceneManager branch for this Unity 5.6 installation. Final overlay had no new unresolved pairs.
- Applied a reversible 14-DLL transaction: GraphicsSettings 1.5, DragAndDrop 1.3.1, FPSCounter 3.3.2, CameraFrameMask 1.1.1.1, CharaStateX 1.1.2.1, DefaultParamEditor 1.4.2.1, DefaultStudioScene 1.0.4.1, ItemLayerEdit 1.1.3.1, LightManager 1.0.2.1, RealPOV 1.4.1.1, StudioAddonLite 1.1.1.1, TitleShortcuts 1.3.1.1, RandomNameProvider 2.0.1.3, and patched TextResourceRedirector 1.4.4.3. Startup and WebSocket regressions passed.
- AnimationLoader 1.1.3.4 adds a Newtonsoft.Json 13 assembly reference not present in the installed 1.1.2.2. Verified it uses the serializer constructor and Deserialize(TextReader,Type), with no public JSON signature or string-based reference found. Added scripts/Patch-AnimationLoaderJson.ps1, using local NuGet Newtonsoft.Json 13.0.4 net35 and a private unsigned renamed KKAnimationLoader.Json identity. Both member refs resolve. Applied a reversible two-file transaction (patched plugin plus private JSON dependency). Existing global XUnity JSON and KKStudioSocket isolated JSON were not replaced. Startup and WebSocket regressions passed. The added upstream config sample was not installed; existing configuration preserved. Actual JSON-driven animation loading and TextResourceRedirector scene-specific feature paths were not independently exercised, so both patches remain runtime-partial.
- Final expanded static audit on installed binaries: 633/636 consumer/dependency pairs resolved, 7144 member references. All 480 pairs belonging to live plugin-bearing assemblies resolved. Three residual Harmony compatibility references: two in non-Studio/unloaded plugins that reference Harmony 2.0 DynamicMethod-returning Patch, and one in XUnity's optional Harmony 1.2 loader probe. Do not patch these merely to satisfy a static resolver; the game includes 0Harmony20 and the XUnity legacy probe is caught by its loader. Actual runtime paths outside CharaStudio remain unverified.
- Manual Configuration Manager 19.1 + wrapper 21.1.4.1 regression: opened F1 window and searched FPS Counter; settings displayed correctly. Subsequent toggle attempt was preempted by desktop control (CONTROL_PREEMPTED); no further interactive action was attempted, and FPS Enable remained false. Added two manual-only coverage rows, not WebSocket UI PASS. Final owned process cleanup and port check succeeded.

Revision 4 totals: 15 plugin DLL replacements (13 official, 2 locally patched), one newly installed private dependency, 16 reversible file operations. Five additional existing DLLs were verified against official asset hashes. No unrelated plugin was installed and no repository commit was made. KKStudioSocket application source and its isolated deployment pipeline remain unchanged in this revision; prior verified deploy was exercised repeatedly.

## Evidence and reproducibility

- docs/rev4-release-assets.csv, rev4-release-preflight.csv, release-candidate-preflight-rev4.csv
- docs/evidence/release-histories/*.json; docs/plugin-family-status.csv; docs/plugin-inventory-current.csv
- docs/rev4-candidate-overlay-audit.csv, rev4-candidate-overlay-audit-fixed.csv, rev4-animationloader-overlay-audit.csv; docs/dependency-member-audit-expanded.csv
- docs/transaction-rev4-keel-tools.csv, transaction-rev4-animationloader.csv; rollback manifests under game/_AgentBackups and pointers in bin/transaction-*-manifest.txt
- docs/evidence/rev4-{keel-tools,animationloader,configuration-manager}-{smoke,discovery,roundtrip}.jsonl and corresponding runtime logs
- docs/evidence/rev4-config-search.png, docs/coverage-matrix.csv
- Scripts mentioned above are in workspace scripts/. Staging and isolated overlay remain in bin/ for reproduction.

## Remaining work and next action

Finish Phase 1 without downgrading or treating missing assets as proof of being current. Read cached stable histories first. Reconcile GeBo/jim60105 installed binaries newer than the public historical release assets (GeBo includes GUID casing/identity migrations; keep current versions until exact provenance is verified), missing old KeelPlugins components and RendererEditor, and manual-review candidates with changed type/process filters. Use the release-history cache for the remaining deduplicated repositories with bounded requests. Check correct game targets and package dependencies, preflight candidate overlays, apply reversible transactions, and run relevant runtime tests. Preserve local compatibility patches and check the remaining three Harmony references in their actual supported process context if needed. After Phase 1, prioritize modular ConfigurationManager and Timeline adapters, exact native state/action readback, then the remaining installed popular plugins. Do not count registry discovery, manual GUI observation, or static ABI resolution as full plugin UI control.

## Historical revision 3 and earlier checkpoints

# KKStudioSocket goal checkpoint - revision 3

## Current verified state

Phase 1 remains INCOMPLETE. Preserve the working KK deployment and previous milestones. The final CharaStudio run loaded 162 plugins; all 162 live identities match the disk inventory, and there were zero unsatisfied declared hard dependencies. The final log contained zero matched error/fatal/missing-method/type-load diagnostics. Studio is closed, port 8765 is released, and the disposable scene was restored to empty.

Current inventory: 209 plugin definitions, 209 distinct GUIDs, 202 plugin-bearing assemblies. Coverage matrix: 209 UNMAPPED plugin summaries, 11 UNIMPLEMENTED plugin-control rows (manual evidence only), 8 verified protocol/native PASS rows. Do not infer a total functional coverage percentage from these counts.

## Revision 3 completed work

1. Reconciled 17 installed DLLs against seven previously cached official release assets. Eight already matched; nine were updated with hash-verified backups in the cached-release transaction. BepisPlugins r21.1.4.1 now includes the matching BGMLoader, ColorCorrector, ConfigurationManagerKK, InputUnlocker and SliderUnlocker binaries, replacing older 18.2 plugin metadata. The ConfigurationManagerKK wrapper's four ConfigurationManager member references resolved. The BepInEx Utility binaries were refreshed from r9. All 17 compared DLLs now match the staged packages; the older packages without publisher digests were checked against cached official asset URLs and sizes, then locally hashed. No claim is made that their inactive process-specific features were tested.
2. Resolved the duplicate Pose Folders/Pose Tools GUID. The old KK_PoseFolders.dll (1.0) was not loaded; KK_PoseTools.dll (1.1.3) is the live implementation of the same GUID, confirmed by upstream source. Zero managed assembly references to the old assembly were found. Removed only the superseded DLL through a reversible transaction, preserving its shared configuration.
3. Added scripts/Test-PluginDependencyMembers.ps1 for static member-reference resolution against selected installed dependency assemblies, using Mono.Cecil. Initial result: 234/235 consumer-dependency pairs resolved; the single unresolved member was VideoPlate's three-argument MaterialAPI.SetShader call. Added scripts/Patch-VideoPlateForMaterialEditor.ps1, which verifies VideoPlate 1.1.1 metadata and MaterialEditor 4.1 identity, retargets the existing reference, and inserts the upstream optional preserveRenderQueue=false parameter. Original binary preserved under bin/updates/compat-videoplate-original and in the transaction backup. Final static audit: 235/235 pairs, 2915 member references, no unresolved members in the selected audit scope.
4. Manual VideoPlate regression: generated a 128x128, 24 fps, two-second synthetic MP4 using installed full FFmpeg (bundled VideoExport FFmpeg lacked lavfi). Used explicit left-Alt hold for the plugin shortcut; created two plates, loaded video and alpha mask. Two AlphaMask success messages observed. Material Editor showed Shader Forge/main_alpha and AlphaMask after the change, versus main_item_studio_alpha on a fresh plate. This is a manual functional regression, not proof of every internal call path or WebSocket UI coverage. Exact SetShader branch was not instrumented. Read back both OCIItems by WebSocket, deleted only those fixtures, and verified empty scene. Final scene roundtrip and discovery passed.

Revision 3 applied 11 reversible file operations: nine official replacements, one obsolete DLL removal, one local compatibility patch. Prior updates and JSON isolation remain preserved. KKStudioSocket source did not change this revision; the existing deployed build was exercised repeatedly. No commit made.

## Release audit and remaining scope

- 106 plugin-bearing assemblies match official release assets.
- 93 unresolved release lookups (74 required, 19 HTTP 403), of which 69 have a source repository hint and 24 lack a confirmed repository.
- Two local compatibility patches: ADVeditor static-only (non-Studio process), VideoPlate runtime partial verification. One local project.
- Upstream source hints (not a latest-stable-release assertion) recorded in docs/upstream-source-hints.csv. The HF Patch documentation at commit 312650db3ea3ce20f3f3ca0ef65125fdefe4299e is useful for provenance, but its advertised versions can be stale or ahead of the published release. Do not install prerelease or infer latest status solely from default branch source. KeelPlugins, jim60105/KK, and Mantas-2155X/StudioMiscSearch were identified. RendererEditor 1.6.0 appears in LegacyPlugins of HSPlugins, absent the current r2.26 release bundle; release history needs checking. AnimationController and PoseUnlocker current source versions match installed metadata, but are absent the cached release bundle and remain unresolved for stable asset provenance.
- Public GitHub REST core rate status showed remaining=0, reset 2026-12-08T19:27:09Z. No additional public release API requests were made after that status check. Respect rate limits; do not repeatedly retry or switch credentials to evade them. If the reset is still pending, proceed with local source analysis/regression evidence rather than waiting or looping without productive work.

## Evidence and scripts

- docs/cached-release-reconciliation.csv, transaction-cached-release.csv, transaction-legacy-posefolders.csv, transaction-videoplate-compat.csv
- docs/dependency-member-audit.csv, scripts/Test-PluginDependencyMembers.ps1, scripts/Patch-VideoPlateForMaterialEditor.ps1
- docs/evidence/cached-release-{smoke,discovery,roundtrip}.jsonl and cached-release-runtime.log
- docs/evidence/videoplate-compat-discovery.jsonl, videoplate-alpha-loaded.png, videoplate-material-after-alpha.png, videoplate-manual-roundtrip.jsonl
- tests/videoplate_manual_readback.py expects two manually created fixtures in a disposable scene and validates alpha-load logs; it is not an automated plugin UI driver.
- docs/evidence/rev3-final-{discovery,roundtrip}.jsonl, rev3-final-runtime.log
- docs/plugin-inventory-current.csv, docs/plugin-family-status.csv, docs/coverage-matrix.csv updated.
- Backup manifests under game/_AgentBackups; transaction paths recorded in bin/transaction-<batch>-manifest.txt.

## Source evidence

- Pose Tools exact GUID: https://github.com/IllusionMods/KK_Plugins/blob/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/PoseTools.Core/Core.PoseTools.cs
- MaterialAPI SetShader default argument: https://github.com/IllusionMods/KK_Plugins/blob/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/MaterialEditor.Base/MaterialAPI.cs
- HF Patch package provenance: https://github.com/ManlyMarco/KK-HF_Patch/blob/312650db3ea3ce20f3f3ca0ef65125fdefe4299e/Plugin%20Readme.md
- KeelPlugins source: https://github.com/IllusionMods/KeelPlugins/blob/4339c7d8d74cb4deb07669de4e313b3c49637a61/src/StudioAddonLite.Core/StudioAddonLite.cs
- StudioMiscSearch: https://github.com/Mantas-2155X/StudioMiscSearch/blob/695dfd556321437eaa7aae8843399a27d9e6053f/KK_StudioMiscSearch/KK_StudioMiscSearch.cs

## Next action

Continue Phase 1. After the public API rate window resets, group release lookup by deduplicated source repository instead of by individual DLL. Cache release histories where release bundles have separate asset versions; stop on rate-limit errors and preserve results. Prioritize live Studio assemblies, especially KeelPlugins, jim60105, GeBo and TranslationTools, and other families with source hints. Compare plugin GUID/version/process metadata and official assets, resolve dependent member references, apply reversible transactions and verify relevant runtime functions. Confirm legacy and unavailable stable releases explicitly rather than making unsupported latest-version claims. Preserve local patches and re-audit them if their upstream dependencies change. Once Phase 1 has been reconciled, proceed to native ConfigurationManager and Timeline UI adapters; don't mark any manual checks as WebSocket coverage.

## Historical revision 2 and revision 1 checkpoints

# KKStudioSocket goal checkpoint â€” revision 2

## Current verified state

Target: Koikatsu Party CharaStudio, Unity 5.6.2, BepInEx 5.4.23.6. Workspace: F:/Source Projects/KKStudioSocket. Phase 1 (installed plugin upgrades) remains INCOMPLETE. Do not count runtime loading or manual UI interaction as WebSocket UI functional coverage.

- Final Release KK build, JSON-isolated deployment and hash verification succeeded.
- Final Studio startup: 162 plugin load records; no matched error/fatal/missing-method/type-load diagnostics. WebSocket ping, scene tree, create/read/delete folder, discovery pagination/filter/exact GUID/dependencies/validation all passed. Studio was closed, port 8765 released.
- Inventory: 210 plugin definitions, 209 distinct GUIDs, 203 plugin-bearing assemblies. 162/162 live registry instances match exact on-disk GUID + assembly filename + concrete type + normalized version. The previous nine mismatches were leading zeroes in jim60105 versions. A log-only join can also double-count the regular and Party BrowserFolders implementations, so live registry identity is now the preferred authority.
- Declared hard dependencies: zero unsatisfied in the live registry. This does not prove every feature or optional dependency is compatible.
- Existing coverage matrix: 210 plugin summary rows UNMAPPED, 7 manual plugin control rows UNIMPLEMENTED via WebSocket, 8 verified protocol/native operations PASS. No percentage of complete UI coverage can be computed yet because full control inventory is not mapped.

## Upgrades and compatibility

Preserve all 52 previous DLL upgrades (see historical checkpoint below). This revision applied four reversible transactions totaling 64 file operations: 59 replacements, 3 new package components, 2 removed obsolete BrowserFolders hook DLLs. These are not 64 distinct plugin version upgrades.

- ABMX 5.4, OverlayMods 7.1.3, BetterColorPicker 3.2, MoreAccessories 2.0.21.1, BrowserFolders 4.0.2 (regular + Party assemblies; two obsolete hook DLLs removed with backups).
- 20 same-version official KK_Plugins v273.1 binary refreshes; GUIDs and versions matched, references and methods had changed. QuickAccessBox 3.4.1, EnableResize 3.0, MessageCenter 1.1.1.1. Maker_Tools 1.7 staged DLLs matched installed hashes; no unnecessary replacements.
- XUnity AutoTranslator 5.6.4 and ResourceRedirector 2.1.0, including bundled shared and translator dependencies. No global Newtonsoft.Json changes; KKStudioSocket isolated JSON remains in place. Generic signatures previously flagged by a simplistic member-reference comparison were present in the new package.
- RuntimeUnityEditor 6.3.2.2, CheatTools 3.6.1. ADVeditor 1.2 official release needed one compatibility patch for the removed RuntimeUnityEditorCore.Inspector getter. scripts/Patch-AdvEditorForRue.ps1 emits the patched ADVeditor from the original official DLL, retargets the existing RUE reference and replaces the instance getter with FeatureBase<Inspector>.get_Instance(). Cecil resolution verified 18/18 CheatTools and 6/6 patched ADVeditor member references. ADVeditor is not loaded in CharaStudio and has NOT been verified in the main game's runtime. Preserve the official source archive and rollback.
- The latest Character Maker Loaded Sound DLL restricts processes to Koikatu and Koikatsu Party, so its removal from the Studio runtime is expected (162 instead of 163 load records).
- Manual UI regressions: QuickAccessBox search "cube" returned Cube (General); click spawned it, WebSocket tree verified exact object and native delete restored the empty scene. RUE 6.3.2.2 opened Object Browser and filtered BepInEx_Manager. RUE hotkey was temporarily set to F12, then the original None config was restored and its SHA-256 verified. Manual UI controls are not WebSocket PASS.

## New API and measurement

Request type plugins uses BepInEx.Bootstrap.Chainloader.PluginInfos on the Unity main thread. Default limit 50, max 200, exact GUID or substring query, optional detail, request correlation and explicit errors. See MODELS.md and tests/plugin_discovery.py. This is a read-only registry audit command, not a general-purpose reflection executor or UI action adapter.

Eight calls per case measured on localhost:
- compact all: 16,570 UTF-8 bytes, median 6.764 ms
- detailed all: 53,613 bytes, median 7.230 ms
- exact GUID detail: 492 bytes, median 6.941 ms
- Compact reduces full-registry payload bytes by 69.1%; tokenizer usage was not measured.

## Persistent evidence and reproducibility

- docs/plugin-inventory-current.csv: exact live identities; regenerate using scripts/Inspect-PluginInventory.ps1 -GamePath <game> -RegistryPath docs/evidence/live-plugin-registry.json.
- docs/plugin-family-status.csv: per plugin-bearing assembly provenance and status. Current counts: 92 official release hash matches, 8 bundle version matches, 1 standalone version match, 1 local compatibility patch (static only), 1 local project, 77 release lookups required, 23 release lookups returned HTTP 403. This is an assembly audit, not functional coverage. Some release families have multiple assets per release; inspect asset-specific versions.
- docs/plugin-source-provenance.csv: embedded assembly metadata and repository clues.
- docs/plugin-upgrade-plan.csv: 52 previous upgrades hash-matched, 20 official same-version refreshes hash-matched, 1 same hash, 9 not-installed candidate DLLs deferred to Phase 3.
- docs/transaction-character-tools.csv, transaction-official-refresh.csv, transaction-xunity.csv, transaction-rue6.csv: exact before/after hashes and source/target paths.
- scripts/Apply-PluginTransaction.ps1: hash-validated backup, deployment, obsolete-file removal, rollback with target path restrictions. Each batch has a manifest under game/_AgentBackups; bin/transaction-<batch>-manifest.txt records the path.
- scripts/Update-CoverageMatrix.ps1: regenerate current plugin summary rows while preserving detailed test rows.
- docs/evidence/rev2-final-{smoke,discovery,roundtrip}.jsonl and rev2-final-runtime.log: final regression results.
- docs/evidence/live-plugin-registry.json, discovery-benchmark.jsonl, quickaccessbox-roundtrip.jsonl, quickaccessbox-3.4.1-open.png, quickaccessbox-3.4.1-search-cube.png, rue6-window.png, rue6-object-search.png: runtime evidence.
- docs/evidence/remaining-releases-audit*.json: cached official release metadata and asset URLs. GitHub public release API began returning HTTP 403 after multiple requests; stopped further public API requests. Do not interpret 403 as proof that a repo or release does not exist.
- KKS build/runtime not verified; target is KK. No commit was made; existing AGENTS.md and CLAUDE.md user modifications preserved. Rebuild/clean removes bin/updates, so preserve staged assets or redownload from cached verified URLs/digests as needed.

## Next actions

1. Continue Phase 1: use the per-assembly status file to reconcile remaining families and stable release assets. Respect GitHub/provider rate limits; do not repeatedly retry HTTP 403 or switch credentials to evade a limit. Source repositories and candidate metadata already collected should be reused. Check exact public release provenance for currently installed but unmapped families (keelhauled, jim60105, GeBo, 2155X, VMDPlay, RendererEditor, etc.) and already version-matched bundles where asset hashes are not yet confirmed. Do not install unrelated optional plugins until Phase 3.
2. Resolve dependencies and validate updates in bounded reversible batches. Verify relevant GUI functions, not just startup. ADVeditor non-Studio runtime remains unverified, and the latest XUnity translator backends were not individually exercised.
3. After Phase 1, implement modular UI discovery/state/action adapters for installed popular plugins, starting ConfigurationManager and Timeline. Use exact live GUIDs, main-thread dispatch, native API/Unity controls or narrowly scoped reflection, stable IDs and explicit capability declarations. Add per-window/per-control coverage and E2E assertions. Continue with remaining installed plugins before Phase 3 and native UI Phase 4.

## Historical revision 1 checkpoint

# KKStudioSocket goal checkpoint

## Scope and verification policy

Target: Koikatsu Party CharaStudio (Unity 5.6.2, BepInEx 5.4.23.6).
Use runtime evidence, not an assembly version or a successful build alone, to claim functional coverage. Manual UI observations are separate from WebSocket functional coverage. Plugin definitions can share GUIDs across process-specific implementations.

## Verified milestones

1. KK Release build and deploy from the repository are reproducible using the .NET SDK. The deployed JSON dependency uses the isolated assembly identity KKStudioSocket.Json (9.0.0.0); no global Newtonsoft.Json is replaced.
2. Upgraded 28 foundation DLLs (ConfigurationManager 19.1 and 27 IllusionFixes 22.3), 20 installed KK_Plugins DLLs (bundle v273.1), and 4 HSPlugins DLLs (r2.26). The shared libwebp.lib was also installed from the verified official release bundle. Backups and SHA-256 manifests are stored outside the BepInEx plugin directory.
3. MaterialEditor 4.1 initially failed Timeline integration with the old Timeline 1.1.5 (missing GetAllInterpolables). Timeline 1.6.0, KKPE 2.22.0, KKUS 1.15.0.1 and NodesConstraints 1.7.0 were installed from HSPlugins r2.26. The final startup log had 163 plugin loading records and no matched error/fatal/missing method/type-load diagnostics. Timeline window and ConfigurationManager window were visually observed, but their WebSocket controls are not implemented or marked PASS.
4. Runtime smoke passed WebSocket ping and scene query; a new folder was created, read back by object ID and name, deleted, and the initial scene was restored. Studio exited and port 8765 was no longer listening.

## Release sources

- https://github.com/IllusionMods/KK_Plugins/releases/tag/v273.1
- https://github.com/IllusionMods/IllusionFixes/releases/tag/v22.3
- https://github.com/BepInEx/BepInEx.ConfigurationManager/releases/tag/v19.1
- https://github.com/IllusionMods/HSPlugins/releases/tag/r2.26
- https://github.com/IllusionMods/IllusionModdingAPI/releases/tag/v1.48.1
- https://github.com/IllusionMods/BepisPlugins/releases/tag/r21.1.4.1
- https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/Timeline.Core/Timeline.cs

BepInEx 5.4.23.6, KKAPI 1.48.1, and BepisPlugins 21.1.4.1 already matched the latest releases returned by the GitHub Release API during this run. VideoExport 2.1.1 and the KKPE collider zipmod matched the official candidate hashes.

## Evidence

- plugin-inventory.csv: initial top-level metadata scan (160 definitions, 159 GUIDs).
- plugin-inventory-current.csv: recursive metadata scan (209 definitions, 208 GUIDs; 154 exact name/version matches against startup log). Nine of the 163 load records still need reconciliation. The runtime-created native KKAPI.NativeHelper.dll is not a managed plugin definition.
- plugin-upgrade-plan.csv: candidate comparison, deployed binary hashes and status.
- coverage-matrix.csv: initial scope and verified operations; unresolved plugin controls remain UNMAPPED.
- evidence/foundation-smoke.jsonl, foundation-runtime.log, configuration-manager-19.1-studio.png
- evidence/kk-plugins-runtime.log: records the original Timeline compatibility error; retained as historical evidence.
- evidence/hs-plugins-smoke.jsonl, hs-plugins-runtime.log, hs-plugins-scene-roundtrip.jsonl, timeline-1.6-window.png
- evidence/release-metadata.json, hsplugins-release.json: source release information and asset digests.

## Remaining work

Phase 1 is not complete. Reconcile the nine unmatched runtime records, identify official release sources and dependencies for remaining installed plugin families (ABMX, overlay mods, VMD player, renderer tools, etc.), and check same-version/different-binary candidates by plugin metadata and upstream provenance. The nine not-installed candidates are deferred until Phase 3, except any required dependencies. Optional ConfigurationManager translation assets were not copied to avoid overwriting user translations. Full behavior of the upgraded plugins, including MaterialEditor/Timeline interaction, is still unverified. KKS build/deploy is outside this KK runtime test and not verified.

After the remaining upgrades and regression tests, implement the plugin discovery/observation/action protocol with main-thread dispatch, explicit stable IDs and capability reporting. Start with ConfigurationManager and Timeline; use source-supported APIs and native controls. Do not treat manual window observation as WebSocket coverage.

Downloads are staged under bin/updates; clean/rebuild removes this directory. Preserve or redownload using recorded release URLs/digests before running another upgrade batch. Rollback manifests are under the game's _AgentBackups directory. Do not run upgrades when Studio is open.
