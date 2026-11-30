# Expo v2.0.0 → Unity v3.0.0: what carries over

## Preserved concept / mechanics

- Baseball Boy-style short loop: timing → drive → ball follow → bounce → distance → coins → upgrade → retry.
- Seven upgrade categories Power, Bounce, Control, Spin, Roll, Wind, Earnings (1–15).
- Nine-world progression framework. World unlocks now use accumulated yards rather than one possibly unreachable drive.
- Three-completed-swings ad placement policy (no real network connected).
- Offline-first, no account needed for early testing; no GolfDock dependency.

## Changed implementation

- Expo/Three.js scene replaced with native Unity C# runtime, Unity meshes, physics queries, Unity cameras and UGUI.
- Original Unity 3D primitive golfer (temporary stand-in for rigged production character).
- Deterministic streamed terrain on 9 world-color presets; multiple distinct surfaces, collidable trees/rocks.
- Coin economy is rebalanced for new shot physics; intentionally not 1:1 comparable to v2.0.0.
- Save key is now `ldk_unity_v3_save` in PlayerPrefs, not Expo's AsyncStorage `ldk-v16-state`.

## NOT migrated

- Expo JavaScript, React Native screens, Expo Three scene, EAS config, Expo local data, friend placeholders, daily challenges, locker inventory and cosmetic asset library.
- Production sign-in, purchases, AdMob SDK and consent flows.

**Why:** shipping copied mobile UI and source without an engine-native runtime would not result in a playable Unity test. Prioritize the core gameplay first and migrate secondary systems only after real device playtesting confirms the new foundation.
