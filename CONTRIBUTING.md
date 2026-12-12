# Contributing to KKStudioSocket

[![Build and Test](https://github.com/great-majority/KKStudioSocket/actions/workflows/build.yml/badge.svg)](https://github.com/great-majority/KKStudioSocket/actions/workflows/build.yml)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](https://www.gnu.org/licenses/gpl-3.0)

This document provides information for developers who want to contribute to KKStudioSocket or build it from source.

For user documentation, see [README.md](README.md) or [README.ja.md](README.ja.md).

## Overview

KKStudioSocket is a BepInEx plugin compatible with both Koikatsu (KK) and Koikatsu Sunshine (KKS). It features a built-in WebSocket server that allows external applications to control studio operations.

## Supported Games

- **Koikatu (KK)** - .NET Framework 3.5
- **Koikatu Sunshine (KKS)** - .NET Framework 4.6

## Features

- **WebSocket Server** (Default port: 8765, configurable)
- **Real-time Communication** (Using WebSocketSharp library)
- **JSON-based Command Processing** (Using Newtonsoft.Json)
- **Ping-pong Communication** for connectivity verification
- **Transform Operations** for external studio object editing
- **Configurable** server enable/disable toggle

## Building

### Prerequisites

- Visual Studio 2019/2022 (Community or higher)
- .NET Framework 3.5 and 4.6 development tools

### Build Commands

Use the PowerShell script for building:

```powershell
# Basic Release build
.\build.ps1

# Debug build
.\build.ps1 build Debug

# Clean + Restore + Build
.\build.ps1 rebuild

# Build both Debug and Release
.\build.ps1 all

# Clean only
.\build.ps1 clean

# Package restore only
.\build.ps1 restore

# Auto-deploy to game directories
.\build.ps1 deploy                    # Deploy to both games
.\build.ps1 deploy Release both       # Deploy to both games (explicit)
.\build.ps1 deploy Release kk         # Deploy to KK only
.\build.ps1 deploy Release kks        # Deploy to KKS only

# Show help
.\build.ps1 help
```

### Auto-deploy Feature

The `deploy` command automatically copies built DLL files to the game's BepInEx plugin directory:

- **Auto-detection**: Automatically retrieves game installation directories from registry
- **Backup functionality**: Automatically backs up existing files as `.backup` files
- **Error handling**: Displays warnings when games are not found or BepInEx is not installed

Deployment paths:
- **KK**: `[KK Install Directory]\BepInEx\plugins\KK_KKStudioSocket.dll`
- **KKS**: `[KKS Install Directory]\BepInEx\plugins\KKS_KKStudioSocket.dll`

### Building from WSL

When building from WSL environment:

```bash
powershell.exe -ExecutionPolicy Bypass -File "build.ps1" rebuild
```

### Build Artifacts

After successful build, the following files are generated in the `bin/` directory:

- `KK_KKStudioSocket.dll` - For Koikatsu (KK)
- `KKS_KKStudioSocket.dll` - For Koikatsu Sunshine (KKS)

## Installation

1. Copy the corresponding DLL file to the BepInEx `plugins` folder:
   - For KK: `KK_KKStudioSocket.dll`
   - For KKS: `KKS_KKStudioSocket.dll`

2. Start the game and verify that the plugin is loaded

## Configuration

Plugin settings can be changed through the BepInEx Configuration Manager or configuration file:

- **Server.Port** (Default: 8765) - WebSocket server port number
- **Server.Enable** (Default: true) - WebSocket server enable/disable

## WebSocket API

### Connection

Connect to the WebSocket server:
```
ws://127.0.0.1:8765/ws
```

### Commands

#### Ping-Pong Communication (Connectivity Check)

**Request:**
```json
{
  "type": "ping",
  "message": "hello",
  "timestamp": 1234567890
}
```

**Response:**
```json
{
  "type": "pong",
  "message": "hello",
  "timestamp": 1234567890123
}
```

## Development

### Project Structure

```
KKStudioSocket/
├── src/
│   ├── KKStudioSocket.Core/     # Shared code
│   ├── KKStudioSocket.KK/       # KK-specific project
│   └── KKStudioSocket.KKS/      # KKS-specific project
├── build.ps1                   # Build script
├── nuget.config                # NuGet package sources
└── KKStudioSocket.sln          # Solution file
```

### Dependencies

#### Framework
- BepInEx 5.4.22
- IllusionModdingAPI (KKAPI/KKSAPI 1.38.0)
- Harmony 2.9.0

#### External Libraries
- **WebSocketSharp 1.0.3-rc11** - WebSocket communication
- **Newtonsoft.Json 13.0.3** - JSON processing

#### Target Frameworks
- KK: .NET Framework 3.5
- KKS: .NET Framework 4.6

## CI/CD

### GitHub Actions

This project provides an automated CI/CD pipeline using GitHub Actions:

#### Build Workflow (`.github/workflows/build.yml`)
- **Triggers**: Push, Pull Request, Release
- **Jobs**:
  - `build`: Debug/Release matrix build
  - `package`: Automatic packaging on release (includes dependency DLLs)
  - `lint`: Build analysis and code quality checks
- **Artifacts**: 
  - Automatic upload of built DLL files
  - Release packages including dependency DLLs (WebSocketSharp, Newtonsoft.Json)

### CI Environment
- **Runtime**: Windows Latest
- **Build Tools**: MSBuild + NuGet
- **Artifact Retention**: 30 days
- **Dependencies**: Automatic collection and packaging

## References

This project is created with reference to existing MOD projects in the `KK_Plugins` repository. `KK_Plugins` contains numerous MOD implementation examples that are helpful for development:

- **Project Structure**: Three-tier structure of Core/KK/KKS
- **Build Configuration**: Directory.Build.props, nuget.config
- **BepInEx Plugin Implementation Patterns**
- **Various API Usage Examples**

## License

This project is licensed under the **GNU General Public License v3.0**.

This project references the structure and methods of [KK_Plugins](https://github.com/IllusionMods/KK_Plugins), and since KK_Plugins is licensed under GPL v3, the same license is applied as a derivative project.

For details, see the [LICENSE](LICENSE) file.

### Important Points

- This software is provided without warranty
- When distributing source code, the same GPL v3 license must be applied
- Commercial use is allowed but must comply with GPL v3 conditions

For detailed license information, see [https://www.gnu.org/licenses/gpl-3.0.html](https://www.gnu.org/licenses/gpl-3.0.html).

## Contributing

Contributions to the project are welcome. Please submit pull requests or report issues.

## Disclaimer

- This plugin is under development, so functionality and specifications may change
- Use at your own risk

## Isolated runtime deployment (Windows)

Use .NET SDK or MSBuild and run:

    powershell.exe -ExecutionPolicy Bypass -File build.ps1 deploy Release kk -GamePath "<game directory>"

The build stages a private KKStudioSocket.Json dependency under bin/deploy/kk, alongside the plugin and websocket-sharp.dll. Deploy only from the isolated staging directory, never the unmodified compiler DLL in bin. The deployed files are hash-checked and previous files are backed up outside the BepInEx plugin folder. Close Studio before deployment. For KKS use kks and the corresponding game directory (KKS runtime has not been verified in the KK test environment).

For live regression tests install the Python dependencies in notebooks/requirements.txt, launch Studio and run tests/smoke.py and tests/scene_roundtrip.py. Use a disposable scene for mutation tests. See docs/CHECKPOINT.md and docs/coverage-matrix.csv for the current goal scope, upgrade status and evidence.


## UI adapters

Implement IUiAdapter in the shared Core UI directory and register it in UiCommandHandler. Use an explicit action allowlist, exact plugin identity/version checks, native API or version-checked reflection, and compact paginated responses. Do not expose generic reflection invocations. Execute on the Unity main thread through the ui dispatch route. Record per-control runtime evidence in docs/coverage-matrix.csv; a plugin registry match, successful build, or manual screenshot alone is not WebSocket UI coverage.

The Configuration Manager adapter can be tested in a disposable Studio session:

    python tests/configuration_manager_ui.py "<game directory>/BepInEx/config/MarC0.FPSCounter.cfg"

See MODELS.md for the protocol. Preserve local compatibility patches and avoid running build.ps1 clean on a goal workspace containing staged release assets and evidence under bin.


### Revision 8 UI regression tests

Run the typed Configuration Manager test with the game config directory, then Timeline on a fresh, empty disposable Studio scene:

    python tests/configuration_manager_scalar.py "<game directory>/BepInEx/config"
    python tests/timeline_ui.py

The scalar test changes three specific ordinary settings, verifies the persisted values independently and restores originals. Timeline captures native camera FOV values, verifies actual interpolation using the existing camera API, restores the scene/camera and closes the temporary track. Do not run these mutation tests against a user's active scene. Timeline track mutation is intentionally limited to the verified built-in Camera FOV model; expand only with model-specific runtime fixtures and native readback. Never advertise unsupported models as verified.


### Revision 9 combined UI regression

With the game closed, run:

    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Invoke-UiRegression.ps1 -GamePath "<game directory>" -EvidencePrefix ui-regression

The runner builds/deploys KK via the isolated JSON pipeline, starts a disposable Studio process, executes the nine bounded tests, saves JSONL/stdout/stderr/runtime evidence, terminates only its own process, and restores QuickAccessBox cache/recents/faves/blacklist/config to their exact pretest file states. Backup manifests are retained under bin/ui-regression-pretest-*. The runner refuses to restore while game processes remain open. Do not use it on an active user scene. Root transform and keyframe editor tests use stock cube/folder and Camera FOV fixtures; QuickAccessBox tests use the real filtered virtual list and temporary preference mutations. A PASS for these fixtures does not establish coverage of all item/track models.


### Revision 10 Material Editor tests

The combined UI regression runner now executes eleven test scripts, including tests/material_editor_ui.py and tests/material_editor_clipboard.py. The first uses a disposable stock Cube, verifies actual Unity Material/Renderer state plus MaterialEditor SceneController records and refreshed native rows; tests filter and virtualized scroll, ordinary property controls, shader selection/reset and bounded PNG import/reset. The second uses two disposable Cubes to verify native clipboard, material duplication/removal and the rename panel. Native texture reset removes the persisted override but requires a scene reload for original asset restoration; the fixture is deleted instead. Do not mark scene serialization or unsupported model types as verified. The runner continues to preserve QuickAccessBox preference/cache states and terminate only the Studio process it starts.


### Revision 11 regression and isolation

The combined runner now executes 15 scripts, adding tests/material_editor_persistence.py, tests/nodes_constraints_ui.py, tests/quick_access_box_scroll.py and tests/timeline_filter_ui.py to the previous suite. Run the same command with a unique EvidencePrefix and a closed game. The runner sets KKSTUDIOSOCKET_FIXTURE_DIR only for its disposable KK process, writes fixture scene files under bin/ui-regression-pretest-*/scene-fixtures, and restores the caller environment immediately. It hashes all existing UserData/studio/scene files before and after execution and checks exact file states of 16 specified preference/cache paths. It does not claim to cover every possible plugin preference path. Keep the evidence/backup manifests; never point the fixture adapter at user scene storage.

The persistence test independently verifies native save/load, Material Editor live values and override records and original ColorMask restoration. NodesConstraints exercises independent root guides and actual Unity child transforms as well as the tree state; folder scale is natively disabled and must not be treated as physical scale readback. Timeline filtering reads active native rows, not inferred models; QuickAccessBox reads the actual rendered virtual list. Do not mark unsupported controls as PASS from reflection alone. KKS has not been runtime tested.

### Revision 12 regression

The current combined runner executes 18 scripts including nodes_constraints_draft.py, timeline_curve_points.py and material_editor_persistence_extended.py. The final run verified 241 assertion groups, 125 unchanged user-scene hashes and exact restoration of 16 specified preference/cache file states. Native draft updates are deliberately disabled-only/same-channel; use exact current row and endpoint identities. Curve-point assertions independently evaluate Hermite interpolation against actual Camera FOV. Extended material persistence uses four additional private fixture slots, not user scenes. Preserve all fixture evidence and keep unverified scopes pending.

### Revision 13 regression

Current combined runner executes 24 scripts. Verified 281 groups; includes advanced/serialized constraints, multi-key/speed, material identity persistence, native Item Layer Edit and StudioSceneSettings. Fixture allows one or two explicitly identified independent stock cubes with twelve private slots. The Item Layer Edit empty-save regression is mandatory: changed layer survives reload, reset to original does not resurrect the stale override. Runtime evidence must include the exact version-specific Harmony repair. No third-party binary changes. All 125 user-scene hashes unchanged and 16 specified file states restored. Retain evidence and avoid testing against active user scenes.

### Revision 14 regression

Combined runner executes 31 scripts and verifies 343 assertion groups. Added legacy renderer target/material/persistence, StudioAddonLite native gestures and exact last-command history, CameraFrameMask render countdown, Timeline cross-track/group actions and advanced rotation/scale constraints. Private fixture cap fourteen generated snapshots. Backup/restore now includes RendererEditor.cfg and keelhauled.studioaddonlite.cfg, totaling 18 specified preference/cache paths. 125 user scene paths/lengths/SHA256 unchanged. No third-party DLL modifications. Retain intermediate failure evidence and final verified run. Do not test against active user scenes.

### Revision 15 regression

Combined runner executes 39 scripts / 405 assertion groups. New native workspace/lighting/stock light persistence, Lighting Tweaks, custom masking physics and persistence, Light Manager empty-state guards and Item Layer Edit multi-selection. Keep new scene persistence tests after the previous suite because the first Material Editor persistence test requires an empty private slot list. Private fixture cap 18, exact shape plus file hash. Backup/restore adds com.deathweasel.bepinex.studiocustommasking.cfg (19 specified paths). All 125 user scene hashes unchanged. Native Timeline destroyed-light guard and Item Layer Edit stale save fix must be verified in runtime log; do not treat zero filtered errors alone as evidence of the guards. Do not load user assets into test fixtures.

### Revision 16 regression

Full runner 41 scripts / 437 verified groups. Added GeBo configuration, camera history, native folder/page/navigation and guarded scene replacement. Native browser must be closed/unloaded before navigation to avoid notification race; actual BepInEx and Unity exception filters. Two existing compatibility hooks and rooted fallback Harmony fix exercised. Private generated navigation folder contains only thirteen copies from hash-verified stock cube scenes; runner validates and deletes only those exact generated files after game closure. Backup/restore includes actual navigation tracking file and BrowserFolders config, 21 specified paths, 125 existing user scene hashes unchanged. FocusGeBo/VerifyNavigationRestart diagnostic is not a substitute for full regression. Separate two-process diagnostic rev16-restart: 5 test invocations / 40 PASS groups (not added to full regression total), first process persisted non-default fixture-01.png in native tracking file, second process restarted and resolved exact saved candidate/page and loaded cube [7,8,9], camera [4,5,6], FOV 52. Both sessions zero matched BepInEx/Unity errors; 125 pre-existing scene hashes and 21 specified states restored. Backup F:\Source Projects\KKStudioSocket\bin\ui-regression-pretest-20261209-070747564. Do not load user scenes into tests.

### Revision 17 regression

Full runner 43 scripts / 484 PASS groups. Native scene effect category and controls, preview selection/cancel/confirmed load/import, multi-root native gestures and typed configuration. Actual native callback and independent transform/UI readback required. The preview operation deliberately closes browser and waits actual loader unload before native load/import; do not overlap additive notification scenes. Native Rotate2 multi-root history uses existing compound position/rotation command. FocusSceneSettings and FocusAddonLite are diagnostic subsets, not full regression. FocusGeBo with VerifyNavigationRestart rechecks two processes (47 groups). Preserve prior compatibility hooks, 125 pre-existing user scene hashes, 21 exact specified file states and hash-validated generated folder cleanup. No user scenes loaded.

### Revision 18 regression

Full runner 47 scripts / 522 verified groups. Native Timeline clipboard, nested hierarchy/reparent/order, alias/color, confirmed bounded trim, actual native scene persistence. FocusTimeline is a diagnostic subset (smoke plus four scripts), not a substitute for full regression. Two additional generated stock-cube snapshots use test-only 20-slot cap. Preserve native SHA/path/shape guard, all three previous compatibility hooks, 125 scene hashes and 21 specified file states. Native trim is destructive and requires exact plan fingerprint, full ordered track IDs and value:true; no unverified model trim or physical Alt ripple. No user scenes loaded.

### Revision 20 regression

Authoritative rev20-full: 48 scripts / 535 PASS groups. One reusable Studio process after native startup confirmation; 125 user-scene hashes unchanged, 21 specified file states restored, 21 private snapshot cap. Retain all four scoped compatibility hooks, including KKPE 2.22 delayed refresh after destroyed owner; native log must show actual guard exercise. RendererEditor Boolean/Vector4, shader search, renderer-only persistence, RenderType and introduced keyword persistence/reset verified. Enum test uses temporary ordinary loaded shader on stock cube, resets RendererEditor before restoring Material Editor shader; no mixed save/load claim. No user scenes loaded. FocusRenderer/FocusLifetime are diagnostic subsets. Runner startup confirmation uses exact owned PID and native button, no changed settings; automatic branch requires separate runtime diagnostic. Runner must reject nonempty stderr, zero assertion groups, nonzero matched diagnostics or leftover process/port after cleanup.

### Revision 21 regression

Authoritative rev21-full: 49 scripts / 541 PASS groups, zero matched diagnostics. BrowserFolders nested test creates three empty directories inside the runner-owned exact navigation root, checks ordinary non-reparse identity, returns to native root, closes browser, and removes only the created empty directories. Empty native page=-1/pages=0 is handled without indexing invalid rows. The optional ShowStartupDialog and FocusProjectorCatalog flags are diagnostics only. The projector diagnostic is read-only after failed spawn attempts; do not count fixture cleanup as control coverage. Forced startup confirmation passed smoke but separate third-party startup exceptions remain unresolved.

### Revision 22 regression

Authoritative rev22-normal-full: 50 scripts / 547 PASS groups. Native rotation-only NodesConstraints LookAt driver, disabled selected edit, offset, disabled native persistence and restore/remove verified. 22 generated private snapshot cap; 125 pre-existing scene hashes and 21 file states preserved. Owned process shutdown now disposes its handle and permits at most five seconds of enumeration reaping; any unrelated game process blocks restoration. Autosave 3.0 and KKAPI 1.48.1 startup readiness guards are installed but their exceptional branches were not observed. Forced startup selector diagnostic timed out before KKStudioSocket loaded; do not claim clean forced startup.

### Revision 23 regression

rev23-full: 51 scripts / 562 PASS groups, zero matched diagnostics; final narrow lifecycle/LookAt combination guard separately verified with rev23-final-focus (4 scripts / 35 PASS groups). Native reset-original flags and position smoothing verified with actual guide/tree readback, native save/load and timed intermediate movement. Full suite on exact final guard binary pending. Private native snapshot cap 24. Confirmed exited zero-handle Windows process entries no longer falsely block build/deploy or cleanup; live or uncertain processes and listening port remain hard blocks. 125 scene hashes and 21 file states preserved in each verified run. Do not claim startup guard branch exercise.

### Revision 24 regression

Authoritative rev24-final-full: 51 scripts / 572 PASS groups, zero matched diagnostics. Rotation/scale smoothing extends native position lifecycle; verifies actual timer and intermediate guide movement, native save/load, and zero-duration reset. 26 generated private snapshot cap. QuickAccessBox printItemInfo invokes actual context Button and observes exact native Message event. FocusQuickAccess diagnostic runs smoke and existing QuickAccessBox/scroll scripts. StartupTimeoutSeconds is bounded 30..360 (default 180); retry 300 seconds for slow startup only. 125 scene hashes and 21 file states preserved. Do not claim exceptional startup guard branches exercised.

### Revision 25 regression

Authoritative rev25-final-full: 51 scripts / 575 PASS groups, zero matched diagnostics. QuickAccessBox toolbar uses actual KKAPI click subject and icon readback; Add menu uses actual native Button callback; geometry uses exact native overlay draggable RectTransform with screen-bound checks and exact restoration. The geometry test does not claim resize or restart persistence. 125 scene hashes, 21 file states and 26 private fixture snapshots verified. Startup guards remain installed-only.

### Revision 26 regression

52 unique scripts / 584 verified groups across prefix and clean suffix on exact same deployed binary, not an uninterrupted full run. Whole-mod grouping uses bounded exact membership and optimistic token guards; native directional row navigation and thumbnail observation verified. FocusQuickAccess now includes grouping script. FocusPostMaterial is a standalone suffix diagnostic; TestTimeoutSeconds is bounded 90..300, default 90, config at least 150. Never count a timed-out script even if it emits assertions. Damping test uses slower coefficients to capture an actual intermediate native transform while retaining endpoint tolerance. 125 scene hashes and 21 exact file states restored; final suffix 26 private snapshots.

### Revision 27 focused regression

rev27-typed-focus 5 scripts / 50 groups clean. Configuration Manager shortcut, flags and bounded filename-tag typed native Set/Get use independent config readback. FocusConfig runs smoke/config/scalar/shortcut/flags-string. Added Screenshot Manager config backup (22 exact states). Full continuous 54-script run pending. Do not equate focused runtime verification with full regression or claim arbitrary string/custom drawer support.

Authoritative revision 27 final continuous regression: rev27-final-full, 54 scripts / 603 PASS groups, zero matched diagnostics, 125 unchanged user scene hashes, 22 exact file states and 26 private snapshots. The rebuild produced a different MVID/hash from focused testing; full regression independently verifies the installed final DLL, and Cecil comparison confirms matching 2593 method instruction bodies. Do not claim reproducible binary bytes. Four earlier compatibility hooks exercised, two readiness guards installed-only.

- For new native adapters, verify the fully qualified installed ABI and compiled type references with Cecil before E2E. KK Assembly-CSharp declares both global and Studio types named AssetBundleCheck, CameraControl, CheckScene, ExitScene, and GameScreenShot. In Rev28, an unqualified CheckScene bound the global type; global::Studio.CheckScene fixes the actual Studio modal lookup. Do not infer functional coverage from static field counts. Reproduce the candidate UI inventory with scripts/Inspect-NativeUiFields.ps1 -GamePath <game>.

- Native scene serializer must not directly call Studio.SaveScene or SceneInfo.Save on an existing final path: the installed serializer uses FileMode.Create. NativeScene stages an exact new file and uses File.Move no-replace. Test only runner-owned ordinary folders and SHA256-owned files, verify pre-existing scene manifest and preserve uncertain artifacts. Do not equate a successful save/load API response with actual native scene roundtrip.

- Native scene delete is irreversible and must be tested only against exact runner-owned scene files whose original hashes are recorded. Use the actual Studio.CheckScene callbacks and per-modal token; verify file identity, preview state and surviving sibling hashes. Do not confirm destructive scene/exit operations on an operator-owned Studio instance. The native save notification is opt-in and is requested only after the no-replace scene publication succeeds. Do not infer original Save-button naming/palette parity from notification success.
- Reproduce the System effect static callback inventory with scripts/Inspect-NativeSystemEffects.ps1 -GamePath <game>. SOURCE_MAPPED is not PASS. In particular, independently verify AOE enable state versus its native scene field, and SelfShadow quality-level versus serialized state, before adding any compatibility patch.

- Native System scalar controls may have inconsistent raw slider and text-callback bounds. Derive effective bounds from installed native IL and actual slider range; verify UI, SceneInfo and renderer independently. Fog start distance is 0–500 raw slider and 0–50 text clamp in the verified KK layout. Verify exact InputField wiring: ACE/AOE use onEndEdit, Bloom/DOF/Fog use onValueChanged. Do not bypass native callbacks to force a readback PASS.
- Native Exit must be verified in an isolated runner-owned process via -FocusNativeExit, including process exit code and listener closure before cleanup. Never infer exit success from a WebSocket acknowledgement, or count a cleanup kill as native exit PASS.

- Native System palette ownership requires exact SampleColor.actUpdateColor target, method and per-open delegate identity; title text is localization-sensitive. Verify native canvas, renderer/model/swatch; use native reactive close only for adapter-owned palette. Preserve RGB-only alpha semantics. Treat source callback inventories as source mapping, not functional coverage.

- Native Sound tests use only stock catalog clips, verify actual AudioSource progress and stop, restore selection/repeat/expansion. Never enable hidden controls to manufacture a PASS or load user external audio; ENV/Outside native pause callbacks are no-ops. Native Config audio tests snapshot and restore system.xml and voice.xml in addition to existing preferences, and verify actual SoundData identity and effective gain.

- Option TMP input uses exact runtime type and native end-edit event; do not bundle TextMeshPro. Distinguish verified preference callbacks from downstream insertion and drag behavior. Guide scale requires actual transform readback. Global character LightCalc is independent of selected scene lights; compare quaternion equivalence. Config/CameraLight palette changes require exact delegate identity and active canvas; no renderer means no verified color mutation.

- Native FK palette closure identity includes exact captured owner and index; preserve RGB-only native alpha. FK settings and downstream guide renderer behavior are separate. Route point limit is native count >10, so 11 points allowed; never manufacture a PASS by modifying the native cap. Verify Vectrosity.VectorLine actual width, exact selected route and current point count. Restore fixture and preference state.

- Route point IDs resolve through exact parent list and dicInfo tree registration, not dicObjectCtrl. Preserve generic workspace selection. Route color callback writes Vectrosity vertex colors; do not compare only default color. Playback tests require non-coincident fixture paths and actual childRoot movement; all-route actions require exact complete route ID set. Distinguish preference/model settings from full timing/rotation/completion behavior.

- Native Add catalog identity comes from actual UnityEvent binding, never label/order guesses. KKUS 1.15.0.1 caches ItemList rows: verify exact closure, owner and group/category cache membership without mutating plugin state. Native create and map callbacks may close/switch the active Add tab; reopen explicitly rather than overriding native behavior. Test stock ordinary fixture only; map changes require exact scene IDs/current map ID, confirm asynchronous model and renderer state, restore via native -1 row.

- Background and Frame regression must use runner-owned synthetic PNGs with unique CreateNew paths and distinct dimensions. Compare preexisting media manifest after cleanup, delete only unchanged owned fixtures. Native Background clear retains material texture; Frame clear releases it and disables camera. Validate actual StudioNode callback identity and selection, never infer index from filename.
- Native direct Folder/Camera/Route buttons belong to WorkspaceCtrl, whose Init registers runtime listeners. Verify actual delegate and exact tree controller. Do not count native direct API coverage as actual button coverage.

- Character browser tests use native serialized metadata-only fixture cards with synthetic thumbnails in runner-owned paths; compare preexisting card hashes and remove only matching owned files after Studio closes. No automatic user card preview/load/change. Native CharaFileInfo selection always changes button image color, while ListNode.imageSelect is optional. Verify exact row closure and actual selection indicator, and do not count Load/Change based only on button binding or metadata.

- Native character Load/Change E2E uses built-in stock preset assets with synthetic thumbnails and unique runner-owned files, never user card preview/load/change. Verify both tree and guide selections before replacement (StudioOptimizations changes the native selection path), exact scene IDs, actual card/name, root/body renderers and unchanged unrelated sentinel. Metadata-only fixtures are not proof of rendered model creation.

- Native Character Status focused regression: `scripts/Invoke-UiRegression.ps1 -GamePath <game> -FocusNativeCharacterStatus -EvidencePrefix <unique>` uses exact stock fixture selection, waits for live Load readiness, exercises root/section/shoe controls, selection mismatch and disabled coordinate guards, and restores runner-owned state. `single-agent-status-focus2` verified 17 groups (plus 2 smoke); disabled guard is not a positive coordinate mutation. Preserve exact manifest and runtime cleanup checks.

- Native Workspace toolbar focused regression: scripts/Invoke-UiRegression.ps1 -GamePath <game> -FocusNativeToolbar -EvidencePrefix <unique>. Use disposable root folder/stock cube fixtures, exact ordered tree selection and independent guide readback; verify native position/rotation copy with distinct unchanged scales, native duplicate/delete deltas and scene cleanup. Added to full suite after focused verification. Do not treat a discovered binding as PASS or force guide-selection cleanup after native Remove/Copy.

- Workspace toolbar test now verifies Close/Reopen, native visibility flag, Canvas.enabled, sprite index, stale flag/name rejection, idempotence and original visibility restoration.

- Native voice/pose registration focused test: scripts/Invoke-UiRegression.ps1 -GamePath <game> -FocusNativeRegistration -EvidencePrefix <unique>. Uses stock fixtures, exact native binding and selection guards, voice repeat/expansion, registration name and open/close; validates pre/post voice/pose file manifests in a finally block, removes only newly created empty directory. No disk save/load/delete or user file selection. Added to full runner after focus2 verification.

- Registration E2E now tests actual native SaveList and Select on exclusively owned empty voice-list .dat files. Verify exact BinaryWriter bytes, preexisting manifest, stale key/count guards, paging and native selected state. Cleanup only newly generated exact fixture bytes; preserve ambiguous files. Pose empty catalog is read-only evidence, not a positive selection PASS.

- Rev47 registration test expands empty/nonempty list save, load/append/replace and native delete cancel/confirm on owned metadata-only fixtures, no audio playback. Failed diagnostic cleanup now uses nested finally for exact fixture bytes. Do not credit partial failed focus runs as PASS.

- Registration focused test includes native VoicePlayNode select, selected row delete, earlier-row guard and DeleteAll under exact whole-list confirmation, with metadata-only fixture restoration.

- Registration E2E also creates a unique owned pose subdirectory and header-only DAT metadata fixture for PoseTools navigation, selection and native delete cancel/confirm. Never load the header-only fixture or enter existing user folders. Restore root, remove only exact fixture bytes and empty owned directory, verify full original pose manifest.

- Native pose PNG save E2E uses actual stock fixture callback, no arbitrary pose or screenshot artifact retained; checks exact native model/PNG/KKEx payload, stale model key, exact saved row SHA256, native cancel/confirm deletion and full manifest.

- Rev51 default registration regression verifies native IK group controls and fail-closed unverified Pose Load; opt-in KKSTUDIOSOCKET_VERIFY_POSE_LOAD=1 inherited by runner and fixture ID enables the experimental readback trial. Do not promote failed partial fixture runs or weaken exact model readback.

- Native Pose Load trial must pause animation via exact speed input, await post-frame ticket readback, require full model key and normalized time delta <=.001; restore prior speed. Do not count a synchronous native callback as success.

- For DAT mode focused E2E use -FocusNativeRegistration -VerifyNativePoseDat, runner inherits KKSTUDIOSOCKET_VERIFY_POSE_LOAD=1 and KKSTUDIOSOCKET_EXPECT_POSE_FORMAT=dat. Runner backs up original PoseTools config, temporarily sets PNG=false before launch and restores exact bytes on terminal shutdown (25 manifest states instead of 24). Never modify config during normal API requests.

- Rev55 DAT focus requires no trial environment flag: use -FocusNativeRegistration -VerifyNativePoseDat with KKSTUDIOSOCKET_EXPECT_POSE_FORMAT=dat, unset KKSTUDIOSOCKET_VERIFY_POSE_LOAD. Assert actual normal route and exact config restoration.

- Native registration regression also verifies FK downstream renderer colors on disposable stock characters, exact normal/highlight/material/emission values and preference restoration, catalog pagination. Shared invalid pagination returns invalid_pagination. No arbitrary FK item load.

- FK panel trial opt-in KKSTUDIOSOCKET_VERIFY_FK_PANEL=1; inspect kinematicPatches on ABI mismatch. Do not weaken opposite-IK or patch guards; default 98-group registration baseline retained.

- Rev59 FK panel checks default; line experiment opt-in KKSTUDIOSOCKET_VERIFY_FK_LINE=1. Never bypass KKUS HideFKLinesWithAxis prefix; verify native axis/raycaster and restore preferences. No line coverage PASS without positive actual GL segment calls and original render frames.

- Rev60 native axis and FK line trial passes both stock fixtures. Native axis is initially false; enable via setAxis and restore original in finally, verify original render frames and positive/zero segment counts. Do not bypass KKUS. Explicit trial currently KKSTUDIOSOCKET_VERIFY_FK_LINE=1.

- Rev60 full: FK panel and axis/line assertions now default, no trial flag required. Baseline 73 scripts/1044 groups including 120 native registration groups. Preserve exact original render frames, positive/zero segment counts, axis restoration and KKUS prefix.

- Rev61 native-option-nested baseline 28 groups (previous 24 + four stock cube insertion/autoHide/autoSelect/restoration). Keep exact camera target, native model/world position and tree/guide selection checks. Do not auto-load unreviewed FK catalog assets.

- Rev62 native-route-playback default 10 groups (previous 7 + speed/completion/loop). Route loop speed must configure the last point as well. Compare actual tween time and position, not only settings.

- Rev63 orientation/ease trial is opt-in KKSTUDIOSOCKET_VERIFY_ROUTE_ORIENT=1. JSON null axis omitted for XY; use optional lookup. Preserve default 10 route-playback baseline until trial passes.

- Rev63 focus2 verified orientation/ease; trial flag removed, default route-playback baseline now 13 groups.

- Rev64 default native-route-playback baseline 14 groups, including linked spline interpolation. Verify both segment count/path points and actual childRoot movement, not just link toggle.

- Rev67 guide drag trial opt-in KKSTUDIOSOCKET_VERIFY_GUIDE_DRAG=1. Capture guideDragAbi and installed IL/module IDs before accepting a patch set. Preserve plugins and the base lifecycle guard. Read the installed StudioKeybinds snap state rather than assuming V. Poll native handle readiness without mutating controls; verify movement/scale speed only when actual world/local transform deltas and reversal pass. Disabled handles must fail closed; a disabled-guard pass is not positive scale coverage. Default Option nested groups retained.

Rev68: see docs/native-ui-upstream-reuse.md for pinned reuse assessment. FK item trial is opt-in KKSTUDIOSOCKET_VERIFY_FK_ITEM=1; Invoke-UiRegression.ps1 derives KKSTUDIOSOCKET_FK_ITEM_GAME_PATH from its resolved GamePath before acquiring the runtime queue (direct Python invocation still requires the variable); exact reviewed environment zipmod hashes, original slot, and live GUID required. Use native renderer and restoration assertions, not just model changes. Native System AOE/shadow compatibility is based on audited installed IL and guarded native refresh; no source imported from AGPL projects.

Rev69: KKSTUDIOSOCKET_VERIFY_EXTERNAL_AUDIO=1 opts in to a hash-owned silent WAV fixture in the sequential regression runner. Verify actual native manager AudioSource, not only m_Play. The runner creates the fixture before Studio startup and removes it after shutdown, checks user WAV manifest and existing restoration guards. Expanded full baseline 73/1062 predates external audio adapter; repeat expanded full with guide/FK/audio opt-ins.

Rev70: FocusNativeTimestampSave verifies two native timestamped saves, palette closure, notification, hook removal, native reload and restoration on an owned stock cube. Rev70 expanded full baseline 73/1065 precedes the timestamp adapter. Do not mark unenumerated scene/plugin compatibility variants as covered; scope split adds one explicit row.

Rev70 FocusNativeStartupLoad verifies native startup browser behavior across three launches from initial startupLoad=False, using native option/exit callbacks and exact preference restoration. Does not load a scene file. Keep this multi-restart test focused; no concurrent runtime.

Set KKSTUDIOSOCKET_VERIFY_TIMESTAMP_SAVE=1 to include the verified timestamped Save test in expanded full regression. Startup restart smoke names now share the runner startup timeout/dialog-handling path; parser and name classification verified, subsequent integrated runtime test pending.

Rev71: FocusNativeMapMob is a separate sequential focused test for the two exact installed train map identities with hash-verified bundle provenance and native mob material-property-block readback. It refuses fixture identity drift before loading. See docs/native-map-mob-qualification.md; no positive matrix credit until terminal evidence.

FocusNativeMapMob Focus4 passed exact train maps and independent engine color calibration; generic map variants remain unverified. Rev71 expanded baseline 74/1069 predates this adapter change.

Rev72: KKSTUDIOSOCKET_VERIFY_GUIDE_SNAP=1 in FocusNativeOptionNested or full suite verifies all nine native axis/step combinations, inverse delta, readiness, camera restoration and exact patch cleanup. Use together with KKSTUDIOSOCKET_VERIFY_GUIDE_DRAG=1. Add KKSTUDIOSOCKET_VERIFY_MAP_MOB=1 to expanded full to verify the two stock train variants and mob color.

Rev73: FocusNativeItemVanilla reuses native_add_catalog.py --vanilla and temporarily disables the exact audited KKUS Interface / Add search boxes to Studio setting within the runner restoration scope. Requires installed reviewed KKUS hash and true setting; original config is the 25th backed-up/restored state. Never change this configuration concurrently with Studio.

FocusNativeMapPanel tests exact hash-qualified pool/train maps, actual native toolbar and option toggle, native clear and restoration. Focus2 17 groups PASS; Rev74 Focus5 31 groups PASS including native transform, sunlight and five drag routes. Set KKSTUDIOSOCKET_VERIFY_MAP_PANEL=1 to include the same test in expanded full regression. Retain stock asset provenance and exact scene-set guards; no arbitrary map mutation.

### Coverage matrix integrity audit

Run `scripts/Measure-CoverageMatrix.ps1` and `scripts/Test-CoverageMatrix.ps1` before reporting coverage or regenerating plugin summaries. Historical matrix totals include inventory-only placeholders and explicit plugin-wide residuals. Report detailed row totals separately; neither metric proves exhaustive UI enumeration. The audit validates representative metadata, unique row identities and existing docs-relative PASS evidence files, not runtime behavior or JSONL anchor contents. The updater preserves a plugin-wide UNMAPPED residual instead of reintroducing its summary placeholder. Test regeneration on private copies; preserve detailed evidence and require actual runtime verification before PASS promotion.
