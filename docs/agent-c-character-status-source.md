# Agent C — Native Character Status source evidence

Entry checkpoint: Rev40 / d0416ac. KK local Assembly-CSharp SHA256 902B9A237337B17A64514BDB0D857B460ECE4FB6A57C658375DD32C5FA504C45 (existing Rev40 inventory; current runtime evidence pending).

## Scope and ABI

- Installed assembly IL (Mono.Cecil) is authoritative. MPCharCtrl rootButtonInfo contains button/root entries; OnClickRoot(int) updates select, toggles root visibility/color, and updates the appropriate child controller. The Status root is identified by exact object identity against StateInfo.objRoot, not guessed labels or an index.
- CommonInfo holds exact ociChar and isUpdateInfo backing fields. Mutations require identical singleton tree/guide/controller selection, active status root and no update/modal/load in progress.
- StateInfo.Init binds coordinate buttons via StateInfo/<Init>c__AnonStorey0.<>m__0 with captured owner and no; shoes via StateInfo.<Init>m__0 and m__1. OnClickCosType/OnClickShoesType call OCIChar native setters and refresh native state.
- StateCommonInfo.OnClick changes m_Open via isOpen; Change sets objOpen visibility and button sprite using spriteVisible. StateButtonInfo.set_select updates button image colors using interactability and selected index.
- GitHub source search for MPCharCtrl/OnClickRoot/StateInfo/OnClickShoesType found one Android-port transcription. Its ABI is not trusted or copied; installed desktop IL and exact live bindings are authoritative.
- New adapter supports roots, openStatus, state, setSection and setChoice (coordinate/shoes). No arbitrary reflection invocation. Native Character Status is KK-only for now. E2E fixture tests exercise ordinary stock cards, restoration, selection guards and an unrelated sentinel item.

## Verification status

- Isolated KK Release MSBuild compilation succeeded using a snapshot of tracked source and Agent C changes. No shared runtime deployed by Agent C during isolated build.
- Python syntax, PowerShell parser and diff check passed. The FIFO-protected runner has dedicated -FocusNativeCharacterStatus only; full-suite inclusion deferred until focused E2E PASS.
- No coverage PASS is claimed until actual E2E succeeds; coordinate/shoes model/UI readback alone does not establish all renderer/clothing downstream behavior. Other appearance and per-slot controls remain out of this initial slice.

## Focused E2E attempt and reconciliation

- KK and KKS isolated Release builds passed. The KK focused runner acquired FIFO after Agent B's terminal release, built, staged isolated JSON, deployed, and passed two smoke groups.
- Status test stopped before its first status assertion: nativeAdd.selectCharacter rejected a stock fixture row with selection_mismatch / Card identity changed. No Status coverage PASS or full-regression claim. Corrected test to obtain the live row after clearing selection, retry only a bounded explicit selection rejection, rediscover the selected row and include the required row number in loadCharacter. Python syntax passed; corrected test remains unverified.
- Runner cleanup reported 82 user card / 17 media / 130 scene hashes unchanged and 24 exact preference/cache restorations. Independently verified 24/24 restored states, no matching runner/child/game process, no port 8765 listener, zero matched runtime errors. The failed FIFO owner is intentionally retained; reconciliation evidence: docs/evidence/agent-c-character-status-failure-reconciliation.json.
- Operator approval for explicit failed-owner reconciliation is required by the shared FIFO README. Do not delete or overwrite the owner. After approved reconciliation, use the existing transaction gate, record terminal failed-test evidence, and rerun with a new evidence prefix. Focused test must pass before updating coverage or adding it to the full suite.
