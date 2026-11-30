LDK UNITY v3.0.1 — COMPATIBILITY OVERLAY FOR THE EXISTING v3.0.0 UNITY PROJECT

This ZIP is NOT a full project. It updates only the Unity version, the terrain shader
packaging, editor validation, source-check script, and documentation.
It does not change C# gameplay logic, physics, coins, saves, worlds, UI, or ads.

APPLY SAFELY (Windows):
1. CLOSE Unity Editor and Unity Hub's active project instance, if open.
2. BACK UP your entire current LDK Unity project folder, including its Assets and
   ProjectSettings. Do not work inside GolfDock or the old Expo LDK folder.
3. Extract this ZIP into the EXISTING Unity project ROOT, the folder containing
   Assets, Packages and ProjectSettings. Choose merge/replace for matching files.
   Do NOT extract it into a new nested folder.
4. Double-click APPLY_LDK_OVERLAY.cmd IN THE UNITY PROJECT ROOT. This removes the
   old shader ONLY if its SHA-256 is unchanged from canonical v3.0.0. It also checks
   that the replacement shader exists. If old shader has been edited, the script
   will not delete it. Inspect and reconcile it manually before running Unity.
5. Run `python Tools\verify_project.py` if Python is installed. A passing source
   check does not prove Unity compiles or gameplay works.
6. Open the project in your installed Unity 6000.3.10f1 LTS. Avoid the older
   security-flagged 6000.0.0f1.
7. In Unity: inspect Console; Tools > Long Drive King > Open Playable Scene;
   Tools > Long Drive King > Run Gameplay Validation; then press Play.

IMPACT:
- MODIFIED: Assets/Editor/LDKEditorChecks.cs
- MOVED:    Assets/Shaders/LDKVertexTerrain.shader (old; must be removed)
             -> Assets/Resources/Shaders/LDKVertexTerrain.shader (new)
- MODIFIED: ProjectSettings/ProjectVersion.txt
- MODIFIED: Tools/verify_project.py
- UPDATED:  README.md and SHA256_MANIFEST.txt
- ADDED:    Docs/UNITY_63_PREFLIGHT.md

Old shader file expected SHA-256:
6e03dc3bc3dd6d523f6ae14c0ffdfa84ecb858673b5efa2fbcaf636ca5ef34c2

IMPORTANT: If you already imported v3.0.1 or customized the shader, do not blindly
apply a second time. The cleanup script only removes an exact canonical old shader.
GolfDock files, Node/npm, Expo and any external folders are NEVER touched.
Unity compilation and mobile compatibility remain unverified until Unity runs.
