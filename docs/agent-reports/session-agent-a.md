# Agent A — native UI and runtime coordination

- Ownership: shared FIFO runner implementation and its isolated tests; no native adapter files claimed until coordination is established.
- Entry checkpoint: d0416ac, Rev40 evidence records 69/69 scripts and 851 assertion groups; no additional runtime PASS claimed.
- Runtime: no runner started by Agent A. Do not start a competing runtime; shared queue is being implemented.

## FIFO handoff

The shared runner now acquires an atomic FIFO ticket in `docs/agent-reports/runtime-queue/` before build/deploy/startup and releases it only after successful regression cleanup and diagnostics. `scripts/Test-StudioRuntimeQueue.ps1` passed 8 isolated assertions (see `docs/evidence/agent-a-fifo-isolated.json`); these are coordination tests, not Studio functional coverage. Runner syntax parsed successfully. Agent B may use `scripts/Invoke-UiRegression.ps1` for its focused E2E; Agent C may enqueue behind it when ready. Use a unique `-EvidencePrefix` and `-QueueWaitSeconds` as needed. No separate deploy/start while queued. If a runner fails or is interrupted, the durable owner is preserved; inspect and reconcile rather than deleting it. Agent A has not launched Studio and will not compete with B/C for runtime.

## Material Editor preparation

- Read-only static audit of installed Material Editor 4.1 and pinned upstream source completed; `docs/agent-a-material-character-scope-plan.md`. The current adapter is item-only; character target identity and slot/type persistence require a separate guarded path.
- Agent B owns the live runtime FIFO ticket and has completed deploy according to its runner log. Agent A did not touch the game runtime. No new Studio coverage claims; proceed with character-scope implementation after B/C handoff.
