# Long Drive King 1.9.1 — Animation improvement pass

## Why the previous gameplay looked static

The 1.9.0 play scene showed a static post-swing golfer image; the flight image baked in a ball, a white shot trail, and distance markers. A second tiny Animated.View ball moved over those pre-rendered objects for 1.58 seconds while the background only zoomed 12%. Updating the distance HUD every animation frame also re-rendered the scene. This cannot resemble a continuously animated arcade golf shot.

## Changes made to the actual source

- Live flight stage does **not use `flight_coast.jpg`**; that image's ball and trail remain only on the static results card, not on moving gameplay.
- `FlightTerrain` renders a moving, layered 2.5D fairway/landscape with foreground trees, distance strips and motion cues; world colors come from the current selected world.
- The shot now animates through launch, climb, apex, descent, first landing, second bounce, and rollout. The ball and trailing dots use native-driver position and opacity transforms.
- Shot duration scales modestly with distance, bounded 2.8–3.85 seconds. HUD carry and roll advance in sync with the shot timeline. HUD updates are throttled to around 20 Hz rather than rendering the scene at display-frame rate.
- Results are only committed after animation completion, while the existing leave-play path preserves a pending shot.
- Source-level animation regressions are covered by `npm run test:animation` and `npm run full`.
- Includes TypeScript's explicit Node types declaration, which resolved the previous error reported in SDK 57.

## Honest limitations

This is **not yet a real 3D Baseball Boy-style camera**. It has no skeletal golfer rig, 3D terrain mesh, ball-to-world collision geometry, or real rolling-body physics. The ready-screen tee artwork still depicts a golfer in follow-through. The moving terrain is stylized 2.5D. The source was tested by parser/source-level assertions here; no iPhone runtime rendering or smoothness metrics could be verified in this environment.

For a release-quality result, next implement an actual continuous character swing and scrollable 3D scene (or a higher-quality GPU/Skia renderer with custom animated character art) after the iPhone pass. Do not claim existing code is already equivalent to a 3D runner.

## Windows iPhone test instructions

Back up your current LDK folder. Extract this replacement ZIP as `C:\Users\jumba_ypy52d\ldk` **without copying your old `node_modules`**. Copy only your personal `.env` into the new folder. The local-save key and platform identifiers have not changed.

```cmd
cd C:\Users\jumba_ypy52d\ldk
npm install
npx expo install --check
npm run full
npx expo start --tunnel --clear
```

Run on the iPhone: verify no duplicate/static ball is shown, the course visibly moves during flight, the ball bounces and rolls, the counter ends exactly on final distance, and the shot result appears. Verify Home, garage, upgrades, and reopening the app.

Do not use `npm audit fix --force`. The security findings reported earlier have not been adjudicated. No changes to GolfDock or global Node installations are required.
