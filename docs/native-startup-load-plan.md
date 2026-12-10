# Native startupLoad downstream verification (Rev70)

Decision: REUSE the verified nativeOption nested choice and nativeExit adapters. No new game-side mutation or file-path API is needed.

Installed Assembly-CSharp MVID 24b68f41-fe8c-4fca-8a8e-43730a27bc25: the compiled read-only scan of 30,688 native methods identified StudioScene/<Start>c__Iterator0.MoveNext as the actual startup consumer. At IL_0342..0370 it checks OptionSystem.startupLoad and reserves additive StudioSceneLoad when true. This opens the native scene browser; it does not automatically load a scene file. The native OnApplicationQuit -> SaveOption -> xmlCtrl.Write route persists the value. Source evidence: single-agent-rev70-startup-load-il.txt. Plugin direct type-reference scan: 231 assemblies, six eligible, one unreadable; reflection-only consumers are not ruled out.

The focused runner requires initial False and a disposable empty Studio scene. It verifies False at startup, switches through the native Option choice to True, confirms native Exit, checks persisted XML and intermediate diagnostics, relaunches and verifies the actual browser with no preview or loaded objects, closes it, switches back to False, confirms native Exit, and verifies the third startup stays closed. Only a clean terminal three-session run with the original option and other preferences exactly restored earns positive coverage.

No scene file is selected or loaded by this test. The native source semantics, not the misleading option name, define the coverage row.

## Runtime result
Focus1 completed 6 smoke and 8 assertion groups across three sessions. Native browser closed/open/closed and persisted False/True/False values verified; no file selection or scene load. Both intermediate logs and terminal diagnostics clean, 24/24 exact state rehash, unchanged user media/scenes, closed runtime and FIFO released. Evidence prefix: single-agent-rev70-startup-load-focus1. Promoted startupLoad:restart.

Rev72 regression: both restart smoke phase names exercised on the updated timeout/dialog classifier and latest adapter. Three launches, 6 smoke +8 groups PASS, False/True/False browser state and native XML persistence, unchanged media/scenes, 24/24 rehash, no diagnostics, FIFO free. Evidence single-agent-rev72-startup-load-focus1-*.
