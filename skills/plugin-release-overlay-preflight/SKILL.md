---
name: plugin-release-overlay-preflight
description: Refresh official stable plugin releases and compare exact installed and staged dependencies before updating a KKStudioSocket game. Use when official plugin releases change, shared dependency APIs change, or a multi-DLL package must be upgraded safely.
---

# Plugin release overlay preflight

## When to use

Use before replacing a plugin or a coupled release family in the installed game. Treat a previous official hash match as historical evidence, not proof of the latest version.

## Procedure

1. From the repository root, run git status and read the current report. Use Cache-PluginReleaseHistories.ps1 with explicit -Repository, -IncludeKnown, -MaxCacheAgeHours 0 and an evidence-specific -CacheDirectory. PlanOnly checks the queue without network calls. Do not treat an incomplete history as authoritative.
2. Compare the latest stable target-specific release to the installed family. Verify the official asset URL, size and SHA256 digest. Inspect archive entry paths and sizes before extraction under bin/updates. Use Compare-PluginReleaseCandidate.ps1 to compare GUID, version and exact target hashes. Check all package DLLs, including patchers and libraries without BepInPlugin metadata.
3. Copy only needed installed plugin/core/managed/patcher trees into a disposable isolated overlay. Run Test-PluginDependencyMembers.ps1 -AllInstalledDependencies against the baseline, then the candidate overlay. Compare consumer/dependency keys and exact unresolved evidence. Check plugin dependency attributes, process filters and assembly references. Never confuse pre-existing unresolved references with a new regression.
4. If a new ABI regression appears, prefer an official compatible release. If unavailable, a narrowly hash-qualified staging patch may be justified by official source and actual IL. Keep the input and installed game unchanged. Re-audit the overlay and reproduce the patch hash before any runtime qualification.
5. Deployment is a separate phase: use a hash-checked backup/rollback transaction for the complete coupled DLL set, including any required patcher. The current transaction helper permits only plugins/core paths; do not silently omit a changed patcher or expand the write scope without a reviewed implementation. Run startup and relevant focused runtime regression before changing release status or functional coverage.

## Pitfalls

- A changed package can alter a preloader patcher even when all BepInPlugin definitions match. Compare it separately.
- A Cecil member audit may exceed a command timeout. Check persisted reports and process termination, then run only the missing audit in a bounded process; do not overwrite the baseline.
- PowerShell Set-Location does not reliably change the process working directory used by .NET GetFullPath. Resolve relative output paths against Get-Location before enforcing staging boundaries.
- A generic configuration getter can change type while retaining its name. Inspect the full signature, paired value getter, and actual enum underlying type/values. Never modify every int ConfigEntry getter globally.

## Verification

Require complete official release metadata, exact archive and staged hashes, candidate identity parity, and no new unresolved consumer/dependency pairs relative to the baseline. Static success is not runtime PASS. Record unchanged game target hashes and any remaining deployment blockers.

Rev89 evidence: docs/evidence/rev89-release-refresh/. BepisPlugins r21.2 archive digest FF2F962894B9212BCCFC26659E66FC87CEB0F69202730DD784424ED8ED34F8D5; 8 matched plugin DLLs and a changed ExtensibleSaveFormat patcher. VideoExport r2.26 uses three old integer Resolution360 call sites. Patch-VideoExportForScreencap.ps1 adapts only these call/value pairs to the Int32 enum with pixel constants 1024/2048/4096/8192. Baseline 635/637 pairs resolved, unpatched 634/637, patched 635/637; no new unresolved pairs after patch. All 13 VideoExport/Screencap references resolve. Reproduced patch hash, guard tests passed, installed hashes unchanged. Runtime not run.