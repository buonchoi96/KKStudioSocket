---
name: studio-runtime-fifo-reconciliation
description: Reconcile a terminated KKStudioSocket regression runner with a retained FIFO owner, or diagnose a clean assertion failure that cannot release the queue.
---

# Studio runtime FIFO reconciliation

## When to Use

A focused or full runner has terminated but the durable owner in docs/agent-reports/runtime-queue/state.json remains. Do not use this to interrupt a live runner, acquire a second runtime, or override a permission or safety rejection.

## Procedure

1. Run git status --short; read the latest checkpoint, runner output/error, restoration CSV and runtime diagnostics for the exact owner session. Preserve evidence and backup manifests.
2. Compare the recorded owner ticket, session, PID and process-start ticks. Inventory live processes, runner children, recorded test/Studio PIDs and the port 8765 listener. Fail closed on any live or ambiguous runtime or incomplete evidence.
3. Independently rehash each restored preference/cache path using the CSV's original-presence and SHA256 columns. Verify fixture cleanup, scene/media manifests and zero matched runtime/Unity errors. A failed assertion remains a failed test.
4. Only with explicit operator authorization to reconcile that terminated runner, use the existing Invoke-StudioQueueTransaction with an absolute filesystem path. Revalidate exact ownership and process absence inside the transaction, preserve pending tickets, write a reconciliation evidence record, append a terminal-failure history entry and release only that stale owner. Never reset or delete queue state. If ownership changes or any check fails, stop.
5. Verify owner/pending state, run scripts/Test-StudioRuntimeQueue.ps1, and retain the checkpoint before the next sequential E2E run.

## Operator-authorized rebaseline

If the operator explicitly abandons a terminated failed run and requests a fresh baseline despite historical configuration drift, preserve the current file and the old backup. Under the existing queue transaction, verify the exact stale owner and absence of any matching live process, listener and pending tickets. Record the old owner, current and backup SHA256, and an explicit `FAILED_NOT_REQUALIFIED` historical result before releasing only that stale owner. The next runner must capture a new baseline from current files; require complete restoration and terminal runtime evidence against that baseline. This is not historical restoration verification or permission to release a live owner. Rev78 evidence: `docs/evidence/single-agent-rev78-operator-rebaseline.json` and both `single-agent-rev78-character-status-focus1/2` runner/restoration artifacts (24/24 each, no errors).
## Pitfalls

- PowerShell's Set-Location and .NET filesystem current directory may differ. Resolve the filesystem path before .NET I/O; a relative path previously created a separate apparent empty queue. The helper now normalizes it.
- The live runner can retain its own Windows console host even after test and Studio processes terminate. The process-tree classifier excludes only a direct untracked system-path console host with no descendants. Rev66 guide-drag-release confirmed automatic terminal-failure release in actual Studio runtime.
- A syntactically valid helper may still contain duplicated function declarations nested inside a script block after a malformed source splice. Parse the helper with PowerShell AST and require exactly one declaration per function name; the Rev77 helper regression verifies this.
- Compact JSON omits null-valued properties; tests must distinguish absent optional keys from required values and use actual row selection fields. This is a test-contract check, not a reason to release a failed runtime.
- If a current configuration differs from a recorded restoration hash, preserve both the current file and backup, retain the owner, and record the mismatch and timestamps. Later writes do not prove authorization or successful historical cleanup. Rev77 focus8 demonstrates this fail-closed case.
- Do not count partial PASS groups in a failed focused run as new matrix coverage. Never infer successful restoration from process exit alone.

## Verification

Expected: exact rehash, no matching live runner/children or listener, zero matched diagnostics, durable history entry, no stale owner, and queue regression assertions passing. Evidence: docs/evidence/single-agent-rev65-guide-drag-focus2-reconciliation.json, docs/evidence/single-agent-rev66-guide-drag-recovery-reconciliation.json, and docs/evidence/single-agent-rev66-queue-regression.json (15 assertions), plus docs/evidence/single-agent-rev66-guide-drag-release-terminal-test-failure.json (runtime-verified automatic release). See scripts/StudioRuntimeQueue.ps1 and scripts/Invoke-UiRegression.ps1 for the implementation.

## Compile failure before any deployment or runtime startup

Rev137 Focus1 failed in MSBuild before Stage-Deployment or Invoke-Deploy. No new runtime backup exists: do not manufacture a restoration CSV or imply files were restored. Verify exact owner PID/start ticks, no pending ticket, no live runner/child/game/listener, compiler failure and absent staging/deployment/start markers. Review build.ps1 ordering, compare all three staged and deployed DLL hashes and pre-owner modification timestamps, and independently rehash the previous verified 25-file cache baseline without changing it. If any check fails, retain the owner. Under Invoke-StudioQueueTransaction recheck exact owner and process absence, append an explicit predeploy-failure history entry referencing the reconciliation JSON, and release only that owner. Rev137 evidence: docs/evidence/single-agent-rev137-flow-execution-focus1-predeploy-reconciliation.json and runner.out/.err; no runtime credit. For a new partial class verify its explicit Compile Include in KKStudioSocket.Core.projitems before launching the runner.
