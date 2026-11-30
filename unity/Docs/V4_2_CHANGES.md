# v4.2 cinematic flight and animation change log

## Implementation and preserved contracts

| System | Source changes | Preserved |
|---|---|---|
| Swing | Pose-keyed 2.12s swing, impact at 0.94s, arms/driver follow same trajectory | One-tap meter, exact accuracy calculation |
| Physics | Adjustable gravity, spin launch angle, expanded carry curve, long-drive timeout | Fixed step, authoritative position, surface contact, bounce, distance/reward APIs |
| Camera | 8 deliberate camera states, revised tee perspective, flight/descent staging | No simulation authority, replay reset |
| Course | Cart paths, neighborhood landmarks, arch gates, extended view | Deterministic terrain, visible surfaces, same collider type |
| FX | Original toon and soft particle shaders, speed-sensitive trail and ground shadows | Original audio, optional reduced motion |
| UX | Smooth 60Hz meter, 3x optional late-flight control | 7 upgrades, 9 worlds, saved progress, no stacked ads |
| iOS | Editor preflight & portrait dev settings, optional original icon | Distinct `.unitydev` identity; no Expo/GolfDock changes |

## Physics design notes

- Source `LDKRules.Gravity` is now the shared base gravity (3.85 world-units/s²),
  with SPIN reducing effective gravity slightly and adjusting the launch angle.
- Source `LDKRules.IntendedCarryYards` grows nonlinearly with POWER level so long
  drives are achievable by normal upgrades. This changes game balance by design.
- Longer shots travel at higher world velocities; they are not simulated by
  incrementing a fake distance counter or just moving a static background.
- A flight may last 20–40+ seconds with high upgrades/boost. Use the optional
  3x control after 10 seconds to preserve session pacing.
- Course collisions currently represent original trees, rocks, carts, clubhouses,
  neighborhood structures, and gate posts. Not every decorative shape collides.
- The 3x option performs three full 1/60s simulation/collision iterations per
  Unity `FixedUpdate`, and does not change accumulated distance per simulated step.

## Known limitations and follow-on work

- Human character is not a skinned mesh; arm visuals are linked capsules.
- Unity rendering/compile success is still unconfirmed until the project imports.
- For final mobile quality, profile streaming chunk churn, draw calls, touch latency,
  battery, memory and camera judder on iOS and representative Android hardware.
- On-device collision, boundary cases, water and bouncing need gameplay QA.
- No third-party artwork or gameplay footage is included.
