# Agent B - Native Character Browser follow-up (Rev40 baseline)

## Source and implementation

Installed KK Assembly-CSharp SHA256 902B9A237337B17A64514BDB0D857B460ECE4FB6A57C658375DD32C5FA504C45. Mono.Cecil IL inspection confirms public CharaList.InitCharaList(bool), forced DeleteAllNode, sex-specific initialization, row reconstruction, default sort kind 0, hidden thumbnail, disabled Load/Change. CharaFileSort.DeleteAllNode detaches old rows and resets m_Select. CharaList.Awake subscribes OnSelect/OnDeselect to TreeNodeCtrl events and OnDelete to Studio.onDelete. OnDeselect recomputes Change availability from compatible selected guide keys; OnDelete disables Change for a matching-sex deleted object when a card is selected. No direct invocation of the callbacks or modification of private state.

Pinned BrowserFolders source (installed v4.0.2): https://github.com/ManlyMarco/Illusion_BrowserFolders/blob/ae5006f813fed584d5d1f648d058b840360372b8/src/KK_BrowserFolders/Studio/StudioCharaFolders.cs confirms native InitCharaList(true) is the refresh/folder-change path and Harmony prefixes/postfixes may refilter cached metadata. Thus no claim of unconditional disk re-scan, folder changes or plugin UI coverage. StudioOptimizations source rechecked at https://github.com/IllusionMods/IllusionFixes/blob/8a1709cf8590ef88d5997b6146fc894f76f0281b/src/Core_Fix_StudioOptimizations/StudioOptimizations.cs.

New nativeAdd.refreshCharacter action requires explicit confirmation and current selected row identity (or -1 and no row identity). Native call preserves Harmony patches; actual reconstructed rows must have new Button instance IDs, selected flags cleared, sort reset, preview hidden, Load/Change disabled, and scene object identities and tree/guide selections unchanged. Test uses two owned stock cards per sex; old opaque keys and wrong confirmation are rejected. Deselect and selected-character delete tests exercise real tree/native deletion paths, with independent UI and scene state readback. Delete verifies the combined runtime transition, not an isolated Harmony trace of the OnDelete callback.

## Focused runtime result

- KK Release build, isolated JSON staging, FIFO-controlled deployment, startup and smoke succeeded.
- agent-b-character-followup: 2/2 scripts, 26 PASS groups (smoke 2 + browser 24), +6 browser assertion groups over Rev40. Both sexes passed refresh, deselect, deletion; baseline sort, selection, preview, load and change retained.
- 82 user card hashes, 17 media hashes, 130 scene hashes unchanged. 24 exact preference/cache states restored. Zero matched errors/Unity exceptions, Studio stopped and port free at the end of this runner. FIFO owner released with verified-terminal outcome; Agent C subsequently acquired its own ticket.
- Evidence: docs/evidence/agent-b-character-followup-{runner.out,runner.err,smoke.jsonl,native-character-browser.jsonl,native-character-browser.stderr.txt,cache-restoration.csv,runtime.log}. Backup bin/ui-regression-pretest-20261210-002407242.
- This is focused verification only, not a new authoritative complete-suite checkpoint. Existing 69/69, 851-group Rev40 checkpoint remains the full-suite baseline. No plugin upgrades or KKS runtime claim. Remaining guarded variants include Load with selected scene objects, multi-target Change, guide-only selection and BrowserFolders/KKUS UI controls. Agent C owns Native Character Status and Agent A owns Material Editor preparation.

