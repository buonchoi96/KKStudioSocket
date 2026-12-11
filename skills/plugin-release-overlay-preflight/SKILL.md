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
5. Deployment is a separate phase: use a hash-checked backup/rollback transaction for the complete coupled DLL set, including any required patcher. The default transaction helper permits only plugins/core paths. The opt-in -BepisPluginsR212 permits exactly one reviewed patcher only as part of the complete hash-pinned ten-DLL bundle; generate the plan with New-BepisPluginsR212Plan.ps1. Never omit a changed patcher or expand the write scope without a reviewed implementation. Run startup and relevant focused runtime regression before changing release status or functional coverage.

## Pitfalls

- A changed package can alter a preloader patcher even when all BepInPlugin definitions match. Compare it separately.
- A Cecil member audit may exceed a command timeout. Check persisted reports and process termination, then run only the missing audit in a bounded process; do not overwrite the baseline.
- PowerShell Set-Location does not reliably change the process working directory used by .NET GetFullPath. Resolve relative output paths against Get-Location before enforcing staging boundaries.
- A generic configuration getter can change type while retaining its name. Inspect the full signature, paired value getter, and actual enum underlying type/values. Never modify every int ConfigEntry getter globally.

## Verification

Require complete official release metadata, exact archive and staged hashes, candidate identity parity, and no new unresolved consumer/dependency pairs relative to the baseline. Static success is not runtime PASS. Record unchanged game target hashes and any remaining deployment blockers.

Rev89 evidence: docs/evidence/rev89-release-refresh/. BepisPlugins r21.2 archive digest FF2F962894B9212BCCFC26659E66FC87CEB0F69202730DD784424ED8ED34F8D5; 8 matched plugin DLLs and a changed ExtensibleSaveFormat patcher. VideoExport r2.26 uses three old integer Resolution360 call sites. Patch-VideoExportForScreencap.ps1 adapts only these call/value pairs to the Int32 enum with pixel constants 1024/2048/4096/8192. Baseline 635/637 pairs resolved, unpatched 634/637, patched 635/637; no new unresolved pairs after patch. All 13 VideoExport/Screencap references resolve. Reproduced patch hash, guard tests passed, installed hashes unchanged. Runtime not run.
## Coupled patcher transaction (Rev90)

Use scripts/BepisPlugins-r21.2-pins.csv as the exact reviewed pre/post hash set. Generate a new plan under bin with New-BepisPluginsR212Plan.ps1; it verifies all ten installed and staged hashes before writing a plan. Pass -BepisPluginsR212 to Apply-PluginTransaction.ps1 for both deployment and rollback. The opt-in rejects incomplete bundles, extra/duplicate canonical targets, different hashes, arbitrary patcher paths, reparse paths and rollback manifests outside the local backup tree. It does not authorize a different patcher family. Test on isolated copies of installed DLLs before touching the game.

Windows PowerShell 5.1 can emit a JSON array as a single pipeline object; assigning ConvertFrom-Json to a variable then wrapping that variable with @() yields individual entries. Do not use @(Get-Content ... | ConvertFrom-Json) for this manifest. Rev90 recovered the first isolated ten-DLL fixture after this test failure, then passed the thirteen-group regression (including complete backup hashes, drift rejection without partial rollback and idempotence). Evidence: docs/evidence/single-agent-rev90-bepis-transaction*.json and single-agent-rev90-bepis-plan.json. The production plan is staged only; real BepisPlugins binaries were not replaced.
## Runtime ABI and legitimate regenerated cache (Rev91)

After a static compatibility patch, run the same read-only runtime probe before and after the coupled transaction. For this exact VideoExport/Screencap pair, pin both loaded assembly files, verify the reviewed managed constructor and fields, and evaluate the real currentSize property on a disposable object in all four Normal/360 and mono/stereo cases. Compare with independent arithmetic over live ConfigEntry values; never call Init, start recording, render a frame or mutate a live plugin instance. Confirm repeated readback and unchanged configuration. Use exact live registry GUID/versions, process filters and hard dependencies; a game-only plugin is not a failed Studio load. The runtime evidence is limited to size ABI and the tested integration surfaces, not GUI/capture coverage.

If an official loader version change triggers a cold cache rebuild, allow real progress within a bounded startup timeout. After the loader finishes, copy the actual generated complete cache pair to staging and verify both source and staged SHA256; do not fake a version marker. Restore the test snapshot first, then separately apply the generated pair only when the runtime is stopped and both original backup hashes match. Keep a rollback manifest. Re-run warm startup and confirm no cold-scan progress lines. Rev91 scanned 2980 zipmods; generated payload hash matched the original and the real generated version file changed from 21.1.4.1 to 21.2. All other captured preferences and caches restored. Cold Sound, warm Config, and NativeIntegration passed 188 assertion groups in total. Evidence: docs/evidence/single-agent-rev91-*; current installed VideoExport remains locally patched, not an unmodified official hash match.