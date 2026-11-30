> **v4.2.1 (30 Nov 2026), safety pass:** fixes the 3x fast-forward smoothing, keeps the landing window at 1x, makes the Editor setup script run once per session without replacing your open scene, removes the duplicate terrain shader, and adds 37 EditMode tests. Gameplay numbers are unchanged. See `Docs/V4_2_1_CHANGES.md`. It has not been compiled in Unity; your Editor is the compile gate.

# LONG DRIVE KING — UNITY ARCADE v4.2.1 (Unity 6.3)

**New Unity 6 standalone project** migrated from Long Drive King v2.0.0 Expo source concepts.

This is a Unity Editor testing candidate, **not** a tested iOS binary or certified store release. The entire core play loop is implemented in C# and built from original procedural geometry at runtime. No Baseball Boy! code, artwork, characters or UI assets are included.

## Open in Unity (Windows)

1. Either open this full project folder, or apply the v4.2.1 overlay to your EXISTING v4.2.0 Unity project folder (not GolfDock and not your Expo LDK folder). Read `OVERLAY_README.txt` for the exact procedure.
2. Open **Unity Hub → Add → Add project from disk** and select your existing Unity project folder (the one containing `Assets`, `Packages`, and `ProjectSettings`).
3. Use **Unity 6.3.10f1 LTS** (6000.3.10f1). This is a basic **Built-in Render Pipeline** project so its original vertex-color terrain shader works without URP conversion. Do not merge its Assets into an existing URP project.
4. Allow Unity to import and compile packages (this pass adds the built-in Unity Test Framework). On the first open of a session the Editor setup makes sure `Assets/Scenes/LDK_Main.unity` exists and is first in Build Settings, and opens it only if Unity is showing a blank untitled scene. It never replaces a scene you have open.
5. If that scene is not open: **Tools → Long Drive King → Open Playable Scene**.
6. Press **Play**. A golfer, 3D course, camera, controls and HUD are built at runtime. No manually placed objects or external artwork are needed.
7. Run **Tools → Long Drive King → Run Gameplay Validation** and inspect the Console.
8. Open **Window → General → Test Runner → EditMode → Run All**. All 37 tests should pass. They use an in-memory store and never touch your saved progress.

**IMPORTANT:** First opening may trigger Unity package downloads. Do not interpret an incomplete import as a game failure.

## What to test

- Swing meter swings left/right and the green sector exactly matches the perfect-hit threshold.
- Tap in the world or the green button to swing. Club and body rotate before impact.
- Ball follows an actual 3D trajectory; the camera follows the ball; streaming scenery continues for long distances.
- Tap as the yellow landing prompt appears; a successful bounce changes velocity and final distance.
- Ball touches the course, bounces and rolls depending on surface; rocks and tree trunks have colliders.
- Reward screen uses final simulated distance. Carry + roll = total, and coins are awarded once.
- Upgrade buttons spend currency and improve the next shot. Try all seven from GARAGE.
- Retry, quit Play, restart Play. Progress must survive via PlayerPrefs in Editor.
- Try changing worlds after achieving the accumulated-distance milestone.
- Try 30+ sequential drives and watch Unity Console for errors, frame drops, or leaking memory.
- Game view: test Portrait 9:16 and tall iPhone-style aspect ratios.

## Native builds

This does **not** use Expo, Metro, or EAS build quota. Android can be built on Windows after installing Android Build Support via Unity Hub. **iOS testing on a physical iPhone requires a macOS + Xcode signing/build path, or Unity Build Automation / another suitable Mac build service**. It cannot be installed using Expo Go.

Use **Tools → Long Drive King → Configure iPhone and Android Identifiers** to configure test identifiers `app.golfdock.longdriveking.unitydev`, then review all Player/Build settings before signing. The separate development app ID avoids overwriting an existing Expo LDK app or GolfDock. Change it only deliberately at release time after save migration.

## Ads / environment

Public configuration is in `Assets/Resources/LDKPublicConfig.json`. See `Docs/CONFIG_KEYS.md`. The ad gateway is disabled because **AdMob SDK, consent UI, SKAdNetwork configuration, and credentials are not present**. Filling fields alone does not enable live ads or rewarded upgrades. The ad boundary tracks 3 completed swings per opportunity and never fabricates an ad or a reward.

## Existing Expo progress

The **seven upgrade categories** and **nine world concept** are represented, but saved data from Expo AsyncStorage `ldk-v16-state` **does not automatically migrate** to Unity PlayerPrefs. The new Unity project starts at 320 coins. Keep the Expo project and installation until a real export/import path is built if that user progress matters. Upgrade balancing and world thresholds are intentionally revised for reachability.

## Where the important code is

- `Assets/Scripts/Core/LDKGame.cs`: tap, play loop, rewards, progress, ad opportunity boundary
- `Assets/Scripts/Gameplay/LDKFlight.cs`: authoritative physics
- `Assets/Scripts/Gameplay/LDKTerrainMath.cs`: deterministic terrain and surface definitions
- `Assets/Scripts/Rendering/LDKWorld.cs`: 3D streaming terrain and obstacles
- `Assets/Scripts/Rendering/LDKGolfer.cs`: original articulated primitive character and swing
- `Assets/Scripts/Rendering/LDKCameraRig.cs`: launch, ball-follow and landing camera
- `Assets/Scripts/UI/LDKUI.cs` and `LDKMeterGraphic.cs`: safe-area mobile HUD, garage and timing arc
- `Assets/Scripts/Core/LDKPersistence.cs`: local progress save/load
- `Assets/Scripts/Core/LDKShotLedger.cs`: pays each finished shot exactly once
- `Assets/Scripts/LDK.Runtime.asmdef`: runtime assembly (lets tests reference the game code)
- `Assets/Tests/EditMode`: EditMode tests for rules, flight, saves and the shot ledger
- `Assets/Scripts/Monetization/LDKAdBoundary.cs`: disabled ad integration contract
- `Assets/Editor`: Unity scene generation, configuration tools, editor validation

**No Unity compilation, iPhone performance, Android build, or store certification was claimed for this delivered ZIP.** See `Docs/QA_RELEASE_GATES.md`.
