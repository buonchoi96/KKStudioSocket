# Agent A — native UI and runtime coordination

- Ownership: shared FIFO runner implementation and its isolated tests; no native adapter files claimed until coordination is established.
- Entry checkpoint: d0416ac, Rev40 evidence records 69/69 scripts and 851 assertion groups; no additional runtime PASS claimed.
- Runtime: no runner started by Agent A. Do not start a competing runtime; shared queue is being implemented.

## FIFO handoff

The shared runner now acquires an atomic FIFO ticket in `docs/agent-reports/runtime-queue/` before build/deploy/startup and releases it only after successful regression cleanup and diagnostics. `scripts/Test-StudioRuntimeQueue.ps1` passed 8 isolated assertions (see `docs/evidence/agent-a-fifo-isolated.json`); these are coordination tests, not Studio functional coverage. Runner syntax parsed successfully. Agent B may use `scripts/Invoke-UiRegression.ps1` for its focused E2E; Agent C may enqueue behind it when ready. Use a unique `-EvidencePrefix` and `-QueueWaitSeconds` as needed. No separate deploy/start while queued. If a runner fails or is interrupted, the durable owner is preserved; inspect and reconcile rather than deleting it. Agent A has not launched Studio and will not compete with B/C for runtime.

## Material Editor preparation

- Read-only static audit of installed Material Editor 4.1 and pinned upstream source completed; `docs/agent-a-material-character-scope-plan.md`. The current adapter is item-only; character target identity and slot/type persistence require a separate guarded path.
- Agent B owns the live runtime FIFO ticket and has completed deploy according to its runner log. Agent A did not touch the game runtime. No new Studio coverage claims; proceed with character-scope implementation after B/C handoff.

## Revision 2 coordination

- Agent B terminal evidence: 2 smoke + 24 browser groups, 82 card/17 media/130 scene hashes unchanged, 24 states restored, zero matched diagnostics and FIFO release recorded.
- Agent C focus failed before status assertions (`selection_mismatch`, Card identity changed). The runner retained its durable owner as designed; do not bypass it. Agent C owns the failure diagnosis and reconciliation. Agent A will prepare Material Editor character scope without runtime deployment while C resolves the native prerequisite. A claims only MaterialEditorUiAdapter.cs and a separate fixture test/plan; coordinate shared runner registration later.

## Revision 2 source checkpoint

- Material Editor character scope implementation and focused test ready; isolated KK/KKS Release builds PASS, Python and PowerShell syntax PASS. Files: `src/KKStudioSocket.Core/UI/MaterialEditorUiAdapter.cs`, `tests/material_editor_character_scope.py`, `scripts/Invoke-UiRegression.ps1` (additive `-FocusMaterialCharacter`), `docs/agent-a-material-character-scope-plan.md`. No runtime PASS or coverage change.
- Agent C recorded approved reconciliation of its failed ticket; owner now null in observed queue. A source changes are complete and safe to include in subsequent shared builds. Native Status and Browser follow-up take runtime priority. Agent A will only invoke the focused material runner through FIFO after native handoff; no direct deploy/start.

## Agent A handoff / stop

- Character-scope source and focused regression preparation committed and pushed as `24288f3`; isolated KK and KKS compilation succeeded. No character Material Editor runtime PASS claimed.
- Latest observed AGENTS.md has been changed to single-agent workflow by another session. Agent C is the active FIFO owner (`agent-c-character-status-retry1`, PID 27432); Agent A will not enqueue or start any runner, change runtime, or overwrite the current AGENTS.md. Resume only after an explicit single-agent ownership handoff and verified runner termination/cleanup. Current source is available to the remaining agent from origin/main.
- F: free approximately 2.09 GB; preserve dependency caches, all evidence and other sessions' artifacts. Agent A's isolated build is regenerable and retained for the handoff.
