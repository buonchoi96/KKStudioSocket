# Shared agent reports

Use one report per agent session (e.g. `session-<id>.md`). Read existing reports and run `git status --short` at the beginning of each turn. Record task ownership, changed files, runtime runner identity/status, evidence paths, blockers and handoffs. Coordinate changes to shared files; never overwrite another session's report.

The shared E2E FIFO queue and exclusive runtime lock must be coordinated here according to AGENTS.md. Record queue entries and terminal outcomes; use atomic queue/lock operations, not an unprotected check-then-start. Runtime lock state is local coordination data, not a substitute for process verification. Keep credentials, private artifacts and machine-specific transient lock files out of commits.

## Shared FIFO usage

All Agent E2E sessions must invoke `scripts/Invoke-UiRegression.ps1` with a unique evidence prefix. The script acquires the shared queue before deployment and releases only after the successful cleanup and diagnostic checks. The default bounded queue wait is 900 seconds (`-QueueWaitSeconds` overrides it). A timed-out waiter cancels only its own ticket; an interrupted or failed owner remains durable, even after its PID exits. Do not automatically remove an abandoned owner or queued ticket. Inspect state via the same transaction gate (`. .\scripts\StudioRuntimeQueue.ps1; Invoke-StudioQueueTransaction (Join-Path $PWD 'docs\agent-reports\runtime-queue') { param($state) $state }`); never edit state directly or bypass the queue with separate deployment/startup. Recovery requires verified session/PID/start time, terminal child processes, game/listener shutdown, exact cleanup and a recorded operator-approved reconciliation. The isolated queue test uses its own temporary directory and does not launch Studio.
