# Revision 3 single-agent objective

Current operator objective takes precedence: (1) remaining native UI coverage; (2) upgrades and dependencies of installed plugins; (3) missing popular open-source plugins and adapters; (4) remaining plugin UI adapters. Complete or verify prepared checkpoint changes before advancing. The earlier subsystem list below is historical prioritization within compatible phases, not permission to skip remaining native gaps.

# Operator priority order (effective after Rev38)

The operator requested that subsequent implementation rounds prioritize the following subsystems in this exact sequence. P0/P1/P2 boundaries were not specified; the initial four-per-tier grouping below is an explicit working assumption, subject to operator correction. Preserve the sequence regardless of grouping.

## P0
1. Native Character Browser
2. Native Character Status
3. Material Editor
4. Renderer Editor

## P1
5. Native Kinematics
6. KKPE (Pose Editor)
7. Dynamic Bone Editor
8. ABMX

## P2
9. Native Clothing Browser
10. Native Animations
11. Mod Bone Implantor
12. Runtime Unity Editor

This explicit operator priority supersedes the earlier native-first sequencing for these subsystems; it does not remove the overall 100% coverage goal. Audit the existing coverage matrix and runtime evidence before modifying each subsystem. Preserve completed PASS rows, focus on actual gaps, resolve plugin version/dependency prerequisites when needed, and verify native API/reflection/Harmony paths with disposable fixtures. Do not load user character cards or scenes automatically during tests; use an authorized ordinary stock/synthetic fixture. Record only runtime-verified PASS. Remaining native toolbar and other families stay in backlog, not abandoned. Continue protecting user scene/media hashes, restoring exact preferences/cache state, and preserving isolated JSON build/deploy.
