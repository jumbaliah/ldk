# LDK Unity v4 — gameplay / visuals / acceptance handoff

## Intended on-screen direction

A distinctive golf-first arcade distance game. The camera begins rear-quarter/tee-side, not inside a golfer's head. The golfer rotates through address → takeaway → coil → downswing → impact → finish. At impact the ball launches into a low-poly golf world; camera pursuit, obstacles and terrain give a feeling of speed. On landing the player can time a boosted bounce, then watch a readable rollout. Results, purchase and Replay occur without navigating away.

The recorded real-golfer swing reference informed *motion staging only*. No photographs or visual content from the clip were embedded or reproduced. No third-party game assets, character designs, sound or code were copied.

## Implemented in source (runtime not yet verified)

| Feature | Location | Acceptance |
|---|---|---|
| Body-coordinated golf swing | `LDKGolfer.cs` | visible hip and torso rotation; club impact at 0.50s |
| Cinematic camera states | `LDKCameraRig.cs` | tee, launch, flight, descent/roll, results, replay |
| Frame-rate-independent interpolation | `LDKGame.cs` + camera | fewer visual fixed-step jumps; source inspection only |
| Original scene geometry | `LDKWorld.cs` | clubhouse, tee, flags, marker, carts, sand, hills, trees, clouds |
| Hazard consistency | `LDKTerrainMath.cs` + `LDKFlight.cs` | visible blue water terminates shot; no spurious bounce |
| Procedural VFX | `LDKVisualEffects.cs` | strike and landing bursts; shadow tracks ground |
| Generated audio | `LDKAudioSynthesis.cs` | strike, bounce, record distinguishable |
| Quick replay | `ResetToTee` and result UI | instantaneous view reset |
| Disabled ad boundary | `LDKAdBoundary.cs` | no fake ads, coins or unrequested SDK |

## Before another major implementation pass

**Needs verification**: compile in Unity 6000.3.10f1; gameplay control reliability; sphere collision filtering; fast repeated shots; terrain stream near 500+ yards; visual fidelity in portrait; save reload and performance. Do not infer mobile readiness from source checks. Send the first Console red error if any, along with a 15–30s recording of a complete swing through results, and profiler results if available.

**Known constraints**: procedural golfer is not a fully skinned 3D rig; props and obstacle geometry are intentionally simple; generated water has no fluid simulation; no certified iOS/Android build; graphics may require runtime optimization.

## Release-quality backlog (not claimed complete)

- Original fully skinned golfer mesh and carefully authored animation clips, professionally tuned club path.
- Professionally art-directed golf worlds, specialized effects and stronger environmental interaction variety.
- QA-driven camera/physics tuning on 60/120 Hz, mobile thermal and memory profiling, accessible UI.
- Complete ad SDK + privacy/consent + ATT/Store compliance, after credentials are supplied.
- Real iOS/Android production builds, screenshots, store validation, gameplay acceptance tests.
