# Long Drive King 1.9.1 — Evidence-based QA status (SDK 57 migration)

Source of truth: `ldk(4).zip` received with this request. This complete folder replaces that codebase.

| Area | Classification | Evidence / next proof |
|---|---|---|
| Arcade visual home / HUD / garage / worlds / results | CONFIRMED SOURCE IMPLEMENTATION | New components and bundled original visual assets. Run device screenshots to verify sizing. |
| Frame-rate independent meter | CONFIRMED FIX IN SOURCE | Tick uses elapsed delta from requestAnimationFrame; Level 1–15 meter PNGs use exact strike thresholds. Real 60/120Hz interaction needs device QA. |
| Carry, roll and final distance inconsistency | CONFIRMED FIX IN SOURCE | All shot distance results computed as carry+roll, 49k+ invariant assertions. |
| Impossible late-world unlocks | CONFIRMED FIX IN SOURCE | Lifetime yardage progression with strictly increasing reachable goals. |
| Hidden course obstacle penalties | CONFIRMED FIX IN SOURCE | Removed hidden feature collision loop from scoring; explicit world multipliers remain. Visible collisions are backlog. |
| Fake online placement | CONFIRMED FIX IN SOURCE | Removed estimated rank. Practice rivals explicitly labeled fictional/offline. |
| Duplicate upgrade/claim safeguards | CONFIRMED FIX IN SOURCE | Functional state guard at transaction time. Runtime double-tap tests still required. |
| Save migration | NEEDS VERIFICATION | Old `ldk-v16-state` key retained, migration adds `totalYards` and ad checkpoint. Test on an already installed old version with local data. |
| Android/iOS Expo bundle/build | INFRASTRUCTURE/ENVIRONMENT ISSUE | npm package download failed here; no builds executed. |
| Native ads / rewarded upgrades | EXPECTED SKIP/LIMITATION | No ad credentials or SDK. Safe disabled gateway; 3-shot policy is ready. |
| Character animation and 3D collision physics | NEEDS IMPLEMENTATION FOR A POLISHED STORE LAUNCH | 2.5D flight pass uses native transforms, bounce stages and moving scene; the golfer is still static and the terrain is not 3D. |
| Audio + haptics | BACKLOG / OPTIONAL | No assets/SDK wired for native sound. Device polish recommended prior to store. |
| Store listing / privacy / age and rating | NEEDS VERIFICATION | Must be validated before public submission. |

## Recommended smoke sequence (real devices)
1. Clean install, tee off, lock 10 swings, verify distance/coin totals and best records.
2. Test meter behavior on iOS and Android and at 60 Hz / 120 Hz where possible.
3. Restart app and verify coins, progress, locker, chosen world and last shots survive.
4. Update from 1.7.0 without clearing app data; confirm migration and no data loss.
5. Trigger upgrade confirmations twice quickly; ensure only one purchase and nonnegative balance.
6. Verify all nine world unlock thresholds by accumulating yardage without paid rewards.
7. Background or close during ready, mid-meter and mid-flight; verify shot reward consistency.
8. Verify small Android/iPhone screens, accessibility larger text, safe areas and screen capture.
9. After AdMob integration: check actual skip/close on iOS and Android, after every three completed swings, no stacked rewarded/interstitial, no unearned upgrades, network-off behavior, and consent/child-policy compliance.


## SDK 57 migration note (v1.9.0)

Current Expo Go requires SDK 57. SDK 54 has been removed from package manifest. Prior lockfile was removed because network access was unavailable to regenerate it safely; first run `npm install` and `npx expo install --fix` to create a fresh SDK 57 lockfile. iPhone runtime must be verified.

## 1.9.1 flight renderer note
The SDK 57 launch was confirmed by the founder for the prior build. v1.9.1 improves 2.5D flight and eliminates use of pre-drawn flight-ball artwork during gameplay; it has not been launched on-device in this environment. `npm run test:animation` runs source invariants. Gameplay assertions still pass. The actual animated golfer and 3D world remain incomplete. See `ANIMATION_PASS_1.9.1.md`.
