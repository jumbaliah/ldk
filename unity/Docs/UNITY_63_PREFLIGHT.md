# LDK v3.0.1 — Unity 6.3 Editor preflight

This is a compatibility-only revision of v3.0.0, not a polished-animation or completed-release update.

## Before opening
- Use Unity **6000.3.10f1 LTS** (already installed on the user's Windows PC). Do **not** install the security-flagged 6000.0.0f1 Editor.
- Extract into a new independent LDK project folder and use Unity Hub > Add project from disk. Avoid importing these files into GolfDock, the Expo LDK project or another Unity URP project.
- This project deliberately uses Unity's **Built-in Render Pipeline**. Do not migrate to URP until after the first working Editor gameplay test.
- Assets/Scenes initially has no `.unity` file. Assets/Editor/LDKProjectSetup.cs auto-creates a valid blank scene and adds it to Build Settings; LDKGame builds its objects on Play.

## Main preflight correction
- v3.0.0 found the shader only via Shader.Find; the source was not referenced by a material/scene/Resources. This may work in Editor but be stripped from player builds. v3.0.1 moves the shader to Assets/Resources/Shaders to ensure inclusion, with the same shader name and behavior.
- LDK uses UGUI `StandaloneInputModule`; with Unity 6.3 verify **Edit > Project Settings > Player > Active Input Handling** is set to **Input Manager (Old)** or **Both**, not **Input System Package (New) only**. Unity may restart after changing this. This is a temporary test compatibility setting; a deliberate Input System migration is a follow-up.
- The built-in renderer and package graph still need Editor import/compilation confirmation.

## First test
1. Open with Unity 6.3.10f1; allow package import and project migration.
2. Check Console for **zero compilation errors**. The generated scene should open; otherwise Tools > Long Drive King > Open Playable Scene.
3. Tools > Long Drive King > Run Gameplay Validation. This checks source behavior inside Unity and warns about input backend.
4. Press Play, use a portrait 9:16 Game view and complete three swings; verify coin gain, quick upgrade, bounce, and saved progress on re-entering Play.
5. Capture Unity Console errors and a short clip of gameplay before spending effort on an iPhone build.

## Remaining work
Unity 6.3 compilation and actual graphics/input behavior are **not tested here**. The original geometric golfer, camera interpolation, procedural terrain visuals, chunk-instantiation overhead and economy balance still need runtime assessment. This revision does not claim to solve them.
