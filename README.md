# Long Drive King — Arcade MVP 1.9.1 — Expo SDK 57

This is the **complete replacement source folder**, rebuilt from `ldk(4).zip` with the approved colorful, original, one-tap arcade-golf design direction. It is an Expo 57 / React Native project that retains the previous AsyncStorage save key to migrate existing player progress.

## Start on Windows

**Animation changes:** `ANIMATION_PASS_1.9.1.md`. **Start here:** `IPHONE_SDK57_START_HERE.md`. For the initial SDK 57 install, use `npm install` (there is deliberately no SDK 54 lockfile).

Open Command Prompt in the extracted `ldk` directory:

```cmd
npm install
npx expo install --check
npm run full
npx expo start --tunnel --clear
```

For Android native development (device or emulator):

```cmd
npx expo run:android
```

For iOS native development, run on a Mac with Xcode:

```sh
npx expo run:ios
```

**Do not delete AsyncStorage, uninstall an existing installed app, or change the bundle identifier** if you want to preserve that device's existing local progress. Back up the previous source folder before replacing it.

## What's implemented

- Bright navy/green/gold visual system and original LDK icon/splash assets
- Brand-new home hero and one dominant tee-off action
- Two-tap semicircular meter with matching Level 1–15 scoring zones
- Frame-independent timing using measured animation-frame deltas
- Updated layered 2.5D flight scene with a native-driver moving ball, trajectory tail, landing bounces and rollout
- Rebuilt result screen: record, carry/roll, rewards and immediate retry
- Rebuilt garage screens with stat progress, affordable actions, and immediate tee-off
- Large illustrated world-select cards with cumulative-distance unlocks
- Nine existing world stat sets and existing locker/equipment preserved
- Deterministic per-shot scoring and wind, no invisible feature penalties
- Carry + roll always exactly equals total distance
- Local save migration (`ldk-v16-state` retained), serialized writes, load gate and save-error retry
- Guarded purchases and challenge claims to prevent duplicate spending/claiming
- Removed a real golf ball product trademark from the default locker
- Ad placement policy: after three finished shots, only when entering the next swing; no forced double ads and no fake rewarded upgrades
- Zero-dependency source-backed automated test suite

## Important limitations: NOT yet verified or production complete

- **Real advertisements are OFF.** No AdMob application IDs, unit IDs, consent logic, mediation configurations or native ad SDK are in the supplied source. `src/ads/adPolicy.ts` includes a safe disabled adapter; it must be replaced with a real SDK implementation and reviewed on iOS/Android before monetization. The 5-second regular-ad skip is a target, not a promise about every creative. High-engagement formats should remain disabled initially. Rewarded upgrades (previously proposed up to 45 seconds) are NOT shown or granted by this version.
- **The flight is a 2.5D animated representation, not a physical 3D terrain engine.** The illustrated course and selected world influence statistics, but individual animated ball bounces do not yet collide with world geometry. Before store release, a polished player-swing rig, surface-accurate physics, audio and device-profiled animations are still recommended.
- **World artwork includes original game-specific scenic concept crops** (some backgrounds are reused). The graphics are concept illustrations, not screenshots of a verified running build. Additional distinct environment production art would improve later-world retention.
- **No native iOS/Android build was run here.** `npm install` could not complete in the isolated build environment. TypeScript source syntax parsed; see test report. Run `npm install`, `npm run typecheck`, and Expo on your machine.
- **No store submission is validated.** Check iOS/Android signing, EAS project linkage, real support/privacy/terms pages, disclosures, screenshots and current platform policies. `app.json` intentionally omits any fake EAS project ID.
- **No server/database is required** for this offline single-player MVP; online leaderboard, real friends, remote game economy, and cloud save would need authenticated infrastructure.

## About ad counting

Every completed swing increments `state.shots`. When the player next taps Tee Off / Swing Again / Tee Off Again and `shots - adCheckpointShots >= 3`, the app calls the ad gateway. The bundled safe gateway returns `false` immediately, never blocks play, never claims an impression, and never awards a reward. `adCheckpointShots` advances so failed/unavailable inventory cannot accumulate into an ad stack. When connecting a real SDK, show the interstitial only **after the result and before the next swing**, honor the SDK-controlled close/skip behavior, and never place a forced interstitial immediately after an opted-in rewarded ad.

## Testing

`npm test` executes about 49,000 source-backed assertions: reproducibility, meter scoring boundaries, physical distance invariants, economy scaling, world reachability, asset references, advertising rules, and TSX syntax. Tests do **not** substitute for bundling or real-device smoke tests.

## Originality

No Baseball Boy game assets, branding, logos, source code or audio are bundled. The image assets are generated specifically for Long Drive King, including crops of LDK concept artwork previously created in the same project discussion. See `design/ART_PROVENANCE.md`.
