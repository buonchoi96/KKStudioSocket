---
name: coverage-matrix-audit
description: Reconcile a plugin inventory with a historical coverage matrix, preserve runtime evidence, and detect duplicated inventory placeholders or missing evidence before publishing a checkpoint.
---

## When to use

When regenerating the coverage matrix from a refreshed plugin inventory, promoting an explicit control, or reporting a goal checkpoint with coverage counts. Use the checked-in scripts rather than ad hoc denominator calculations.

## Procedure

1. From the Git root, run `powershell.exe -NoProfile -File scripts/Measure-CoverageMatrix.ps1`. Record historical matrix totals, detailed row totals, inventory-only rows, plugin-wide residuals and the inventory GUIDs lacking details.
2. Run `powershell.exe -NoProfile -File scripts/Test-CoverageMatrix.ps1`. The regression regenerates a private copy twice, preserves the detailed evidence rows, and checks malformed data. Never regenerate the live matrix merely to test the updater.
3. Treat a blank-window/control/function plugin row as an inventory-only placeholder. A blank-window/control row with a nonblank function and UNMAPPED status is an explicit plugin-wide residual and replaces its placeholder. Keep exactly one representative per current inventory GUID; do not count it as a verified control.
4. After real runtime verification, update only the corresponding rows and cite exact evidence paths. Re-run audit and regression; include both historical and detailed metrics in the checkpoint.

## Pitfalls

- Adding an inventory summary for a GUID already represented by a plugin-wide residual inflates the denominator. Rev107 reproduced this condition with TimelineFlowControl and guarded the regeneration.
- A plugin registry match, an evidence file's existence, or a passing static audit is not fresh runtime evidence. Detailed rows can still include open-ended functionality. Do not infer exhaustive UI enumeration from either percentage.
- Inventory representatives must match current inventory metadata. Do not silently relabel historical detailed runtime evidence after an upgrade.
- Evidence references are docs-relative paths with optional test anchors and semicolon separators. Path existence validation does not validate anchor contents or replay the test.

## Verification

Audit rejects duplicate matrix identities, duplicate or missing representatives, stale representative metadata, missing PASS references, nonexistent evidence files and paths outside the evidence root. Rev107: 14 assertion groups PASS; 1,144/1,464 historical rows and 1,144/1,253 detailed rows; 210 inventory-only placeholders, one plugin-wide residual, 211 inventory GUIDs, 217 existing PASS evidence files. See `docs/evidence/single-agent-rev107-coverage-matrix-audit.json`. No runtime PASS promotion in this audit.
