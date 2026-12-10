# Native UI upstream reuse assessment (Rev68)

Decision: ADAPT established native-controller patterns into existing modular WebSocket adapters; do not install an extra MCP host or replace the deployed plugin. Preserve exact runtime identity, main-thread dispatch, bounded readbacks, stale-selection guards and cleanup.

## Reviewed sources

- [KK_StudioMCP upstream](https://github.com/tomTom1010-IEE/KK_StudioMCP/tree/f6ae2aa394ad3650bc223555499ddba630e8b1a1), AGPL-3.0, commit dated 2026-11-02. NativeEffectsCommands.cs: allowlisted native SceneInfo fields followed by controller UpdateInfo and actual component inspection. SceneCommands.cs: native scene ownership, camera slots and checkpoints. Apply the design, not copied implementation: this repository is GPL-3.0 and incorporating AGPL code would require reviewing combined-work obligations.
- [KK_StudioMCP Maker fork](https://github.com/Jotorola-scv/KK_StudioMCP/tree/e1176d966efc2b7fe75e93ed174d199ff8da75a6), AGPL-3.0, commit dated 2026-11-01. StudioBridge contains CharacterCommands, AccessoryCommands, KinematicCommands, MakerCommands, NativeEffectsCommands, SceneCommands. Use as reference for supported native/plugin operations; distinguish Maker and Studio contexts. No upstream source imported.
- [illusion-forge](https://github.com/SenjuWoo/illusion-forge/tree/336b66eec7757f5b0a9370b28af761c4df8b0314), MIT, commit dated 2026-12-06. MakerBridge/Plugin.cs separates queued jobs from execution on the game thread. Card editing is not Studio UI; reuse the bounded reflection/dispatch and verification approach only when relevant. Preserve MIT notices if any source is incorporated. The unrelated YunTaiHua/illusion-forge is a CAD agent and is not a Koikatsu reference.
- [KoikatuMCP paired bridge](https://github.com/RicterZ/KoikatuMCP), MIT host with separately GPL-3.0 plugin. README documents stable separation between catalog discovery, native animation ownership, verified restoration and game-side WebSocket. Exact repository named Koikatu_StudioMCP was not found by GitHub repository search; do not assume this is the same project.

## Application and qualification

- Native AOE/self-shadow: installed KK IL (docs/evidence/single-agent-rev68-system-toggle-il.txt) proves AOE callback incorrectly writes enableVignette, and self-shadow callback applies quality without setting enableShadow. Adapt the upstream SceneInfo-to-controller refresh design with local audited method/module guards and runtime isolation checks; no upstream code imported. Face-normal/shadow render setters are empty in the installed native assembly, so no renderer claim.
- Native FK item: use the installed Sideloader public resolver and exact archive catalog identity, not unstable local slot IDs. Source reference: [BepisPlugins Studio resolver](https://github.com/IllusionMods/BepisPlugins/blob/3f3af735cb0449f2e5f6cc0ff843c416c367a58d/src/Core_Sideloader_Studio/UniversalAutoResolver/Core.UAR.Studio.cs). Local installed resolver inspected independently.
- For remaining native controls, inspect the corresponding upstream command and installed native IL before implementation. Do not credit upstream features as local runtime coverage. Keep the existing native adapter action names and selection semantics whenever possible.

No external repository was cloned, executed or deployed; no external MCP port or dependency was introduced.
