# v4.2.1 safety pass — change log

Date: 30 Nov 2026. Base: v4.2.0, `jumbaliah/ldk` commit `ec6285d`. Branch: `dev`.

This is pass 0 of the roadmap in the audit ("LDK comprehensive audit — v4.2.0"). It protects the
coming golfer work. **No gameplay numbers change**: distances, flight times, costs, rewards, worlds and
the ad rule are the same as v4.2.0, and the new tests pin them.

## What changed and why

| File | Change | Audit finding |
|---|---|---|
| `Assets/Scripts/Core/LDKGame.cs` | 3x fast-forward now interpolates across all three fixed steps (it only smoothed the last one, so the ball jumped). The landing window always runs at 1x, then 3x resumes. | 7, 8 |
| `Assets/Scripts/Core/LDKGame.cs` | `FinishShot` pays through the new `LDKShotLedger`; same order and amounts as before. | keeps the exactly-once reward testable |
| `Assets/Scripts/Core/LDKShotLedger.cs` (new) | Applies coins, swings, total yards, perfects and best once per shot. Code moved from `FinishShot`, unchanged. | — |
| `Assets/Scripts/Core/LDKPersistence.cs` | Storage seam: the game still uses PlayerPrefs; tests use memory. `TryRead`, key names internal for tests. Same keys, same schema 3, same backup. | 16 (prep only) |
| `Assets/Scripts/LDKAssemblyInfo.cs` (new) | Lets the test assembly see the storage seam. | — |
| `Assets/Scripts/LDK.Runtime.asmdef` (new) | Runtime scripts compile as `LDK.Runtime` so tests can reference them. Editor scripts still see them (auto-referenced). | 21 |
| `Assets/Editor/LDKProjectSetup.cs` | Auto check runs once per Editor session, not after every script reload. It never replaces a scene you have open, keeps your other Build Settings scenes, and no longer rewrites Player Settings. The menu item still does the full setup, after offering to save your scene. | 12 |
| `Assets/Editor/LDKiOSReleasePreflight.cs` | Uses the same company name as setup (`LDK`). Before, setup wrote `LDK` and the iOS preflight wrote `Long Drive King`; in the Editor that moves PlayerPrefs, so a save could seem to vanish. | 12 |
| `Assets/Shaders/LDKVertexTerrain.shader` (+ `.meta`, folder) | Removed. Byte-identical (SHA-256 `6e03dc3b…`) duplicate of the Resources copy, both named `LDK/VertexTerrain`. | 18 |
| `Assets/Tests/EditMode/*` (new) | 37 EditMode tests: rules (16), flight (11), saves (6), shot ledger (4). | 21 |
| `Packages/manifest.json` | Adds `com.unity.test-framework` 1.6.0 (a core package in Unity 6.3). Unity updates `packages-lock.json` on first open. | 21 |
| `ProjectSettings/ProjectSettings.asset` | `bundleVersion` 4.2.0 → 4.2.1. | — |
| `Tools/verify_project.py` | Reads the version line (Unity added a second line, so v4.2.0's check always failed); checks tests, asmdefs, `.meta` pairs, the removed shader, the 3x and once-only reward fixes. | 21 |
| `Tools/estimate_arcade_balance.py` | Terrain height now includes the `sceneryScale` ramp, so it matches `LDKTerrainMath`. | 21 |
| `README.md`, `OVERLAY_README.txt`, `SHA256_MANIFEST.txt`, `APPLY_LDK_OVERLAY.*` | Brought to v4.2.1 (they still described v3.0.1). | 22 |

## Preserved on purpose

- The 3-swing interstitial rule (a test pins it; pass 4 replaces it deliberately).
- Save schema 3 and both PlayerPrefs keys; no migration yet (pass 4).
- Top-end shots still end on the 45 s safety cap (a test pins this as a known limit for pass 2).
- The primitive golfer and the 0.94 s contact timer (replaced in pass 1).
- Company `LDK`, product `Long Drive King`, dev bundle ID `app.golfdock.longdriveking.unitydev`.

## Verified here, and not verified

- **Verified:** `python Tools/verify_project.py` passes (3,012 checks). The 37 tests compile and pass on .NET 8 against a small stand-in for the Unity math, JSON and PlayerPrefs APIs, and they never touched PlayerPrefs. Every C# file parses cleanly with Roslyn (C# 9) under Editor, iOS and Android symbols. The test values match the audit's independent Python model (for example 380 yd at level 1 with boost, 5,195 yd at level 15).
- **Not verified:** Unity compilation, the Unity Test Runner, Play mode, and any device. Your Unity 6.3 Editor is the compile gate for this pass.

## How to test (about 10 minutes)

1. Back up the project folder (or commit), then open it in Unity 6000.3.10f1. Wait for import.
2. Console: zero errors. A blank untitled scene is replaced by `LDK_Main`; any scene you had open stays open.
3. **Window → General → Test Runner → EditMode → Run All**: 37 passed.
4. **Tools → Long Drive King → Run Gameplay Validation**: PASS line in the Console.
5. Press Play. Your existing coins and levels should still be there (same save keys).
6. Hit a long shot, tap **3X SPEED** after 10 s: the ball should glide, not stutter. When "TAP NOW FOR A POWER BOUNCE!" shows, flight drops to normal speed, then returns to 3x.
7. Stop Play, edit any script, let it recompile: the open scene and Build Settings must not change.
8. `python Tools\verify_project.py` → PASS.

## Rollback

- Git: `git checkout main` (v4.2.0 is untouched there), or `git revert` the v4.2.1 commit on `dev`.
- Overlay install: restore the backup from step 1. If you need the old shader back, it is in the v4.2.0 ZIP at `Assets/Shaders/LDKVertexTerrain.shader`.
