# Shared agent reports

Use one report per agent session (e.g. `session-<id>.md`). Read existing reports and run `git status --short` at the beginning of each turn. Record task ownership, changed files, runtime runner identity/status, evidence paths, blockers and handoffs. Coordinate changes to shared files; never overwrite another session's report.

The shared E2E FIFO queue and exclusive runtime lock must be coordinated here according to AGENTS.md. Record queue entries and terminal outcomes; use atomic queue/lock operations, not an unprotected check-then-start. Runtime lock state is local coordination data, not a substitute for process verification. Keep credentials, private artifacts and machine-specific transient lock files out of commits.
