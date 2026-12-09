# Revision 12 source, ABI and runtime evidence

## Reconciliation

Revision 11 report timed out; revision 12 confirmed retained staged and installed SHA-256 39BBC7ADACE0363EB58B8F7FD3030B0458C94E808DE77CE67F168007BCEF5467, 213 PASS groups across 15 scripts, 241 coverage PASS rows, 125 unchanged user scene hashes and 16 restored preference/cache states. Repaired CHECKPOINT.md and documentation whitespace without repeating uncertain operations.

## NodesConstraints

Reference: https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/NodesConstraints.Core/NodesConstraints.cs
Installed 1.7 ABI inspected with Cecil: readonly _displayedConstraint; default Constraint constructor; CopyTo; native UpdateDisplayedPosition/Rotation/ScaleOffset and ValidateDisplayed methods; native list ordering. A fresh native default draft is copied into the existing UI draft, not a replacement field. Offset and alias editing keep actual native draft state. Application validates endpoint identity, ordinary independent roots, registered guides, channel/scale capability, finite values and default advanced settings. Updating is intentionally restricted to a disabled, selected constraint with identical endpoints and channels; native CopyTo captures baseline, then explicit reenable. Adjacent reorder follows the native remove/insert operation and refreshes Timeline integration. The position draft fixture verifies actual child transforms before/after update, restoration and reenable, two independent drivers and up/down ordering. Rotation/scale draft-specific positive fixtures, advanced attributes, bone endpoints, interacting graphs and persistence remain pending.

## Timeline

Reference: https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/Timeline.Core/Timeline.cs
Source header callback around line 1976, curve insertion around 3352, time/value/tangent callbacks 3379-3612, curve selection and removal around 3900-4034. Installed 1.6 ABI confirms all four string callback overloads, point selection field, SaveKeyframeCurve and UpdateCurve. Owner header expansion reads exact current unique owner row and uses native UpdateInterpolablesView. Group headers remain read-only. Curve mutation requires one selected supported key with exact trackId and key time, paused Timeline, bounded 2..128 points, exact point row/time, selected-point identity for edit/remove. Uses native AnimationCurve add/remove and SaveKeyframeCurve/UpdateCurve; input field callbacks for time/value/tangent. Endpoints protected, finite angles bounded to +/-89 degrees. Camera FOV fixture independently evaluates Hermite interpolation and verifies 34, 46 and 40 degree observations at specified times. Root transform-specific point fixtures, multi-key editing, group header mutation, drag/scroll and speed remain pending.

## Material Editor

Extended persistence fixture uses existing sceneFixture, no new production scene file actions. Stock cube renderer enabled/receive shadows false, shadow casting 2, queue 2450, texture offset/scale [.25,.75] survive native save/load with actual Unity and SceneController override readback. Second reload after reset restores true/true/1/4907/[0,0]/[1,1] without overrides. Shader identity main_item_studio persists, reset/reload restores main_item_studio_alpha. No claim of full shader-default snapshot restoration. Keyword, copy, rename and other object serialization still pending.

## Final evidence

Authoritative prefix docs/evidence/rev12-final-first-*. All 18 scripts / 241 PASS assertion groups, 18 empty stderr files, zero matched runtime diagnostic lines. New groups: nodes-draft 6, curve-points 7, material-persistence-extended 15. A duplicate/preflight tool response initially indicated game still running; reconciliation of PID, timestamps and completed durable evidence established the actual run completed, not a second independent run. No extra process was terminated. Final no Studio process or listening port. Backup bin/ui-regression-pretest-20261209-052209285; identical 125 user scene file manifest; 16/16 specified preference/cache states restored. Six private fixture scene snapshots retained under backup. Staged and installed DLL SHA-256 7057493431ACD9A4DCD8D30B6CC6A91CF288FFC66BEE403ED6997B10640829CA. Inventory 209 definitions and 161 exact live matches, 634/636 dependency pairs resolved, all 476 live consumer pairs resolve. No new third-party upgrades or new release dispositions. KK verified; KKS not runtime verified.
