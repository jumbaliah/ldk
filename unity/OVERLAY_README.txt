LDK UNITY v4.2.1 — SAFETY-PASS OVERLAY FOR AN EXISTING v4.2.0 UNITY PROJECT

This ZIP is NOT a full project. It updates scripts, adds EditMode tests, removes the
duplicate terrain shader and refreshes tools and docs. Gameplay numbers (distance, flight
time, costs, rewards, worlds, ad rule) do not change. Full details: Docs/V4_2_1_CHANGES.md

APPLY SAFELY (Windows):
1. CLOSE the Unity Editor if this project is open.
2. BACK UP your whole LDK Unity project folder (or commit it). Do not work inside GolfDock
   or the old Expo LDK folder.
3. Extract this ZIP into the EXISTING Unity project ROOT, the folder that contains Assets,
   Packages and ProjectSettings. Choose merge/replace for matching files. Do NOT extract
   into a new nested folder.
4. Double-click APPLY_LDK_OVERLAY.cmd in the project root. It removes the legacy
   Assets/Shaders/LDKVertexTerrain.shader ONLY if its SHA-256 still equals
   6e03dc3bc3dd6d523f6ae14c0ffdfa84ecb858673b5efa2fbcaf636ca5ef34c2, plus its .meta and the
   empty Assets/Shaders folder. If the file was edited, nothing is deleted.
5. Optional: python Tools\verify_project.py (source checks only; not a compile).
6. Open the project in Unity 6000.3.10f1 and follow "How to test" in
   Docs/V4_2_1_CHANGES.md (Console, Test Runner, validation menu, Play).

IMPACT:
- MODIFIED: Assets/Scripts/Core/LDKGame.cs, Assets/Scripts/Core/LDKPersistence.cs,
            Assets/Editor/LDKProjectSetup.cs, Assets/Editor/LDKiOSReleasePreflight.cs,
            Packages/manifest.json, ProjectSettings/ProjectSettings.asset (bundleVersion),
            Tools/verify_project.py, Tools/estimate_arcade_balance.py, README.md,
            OVERLAY_README.txt, SHA256_MANIFEST.txt, APPLY_LDK_OVERLAY.cmd/.ps1
- ADDED:    Assets/Scripts/Core/LDKShotLedger.cs, Assets/Scripts/LDKAssemblyInfo.cs,
            Assets/Scripts/LDK.Runtime.asmdef, Assets/Tests/ (EditMode tests),
            Docs/V4_2_1_CHANGES.md, with .meta files for every new asset
- REMOVED (by the apply script): Assets/Shaders/LDKVertexTerrain.shader, its .meta,
            Assets/Shaders.meta

ROLLBACK: restore the backup from step 2.
GolfDock files, Node/npm, Expo and any external folders are NEVER touched.
Unity compilation is not verified until your Editor opens the project with zero errors.
