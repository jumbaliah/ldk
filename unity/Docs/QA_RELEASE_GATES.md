# Long Drive King Unity v4.2 — release gates

| Gate | Status | Evidence or next proof |
|---|---|---|
| Latest source baseline | Confirmed | v4.0.0 full project + v4.0.1 ParticleSystem fix |
| Unity 6.3 package dependency | Confirmed in manifest | Built-in ParticleSystem and UGUI listed |
| Camera, golfer, physics, VFX source | Implemented | Full Unity C# project included |
| Source structural verification | Run with Tools/verify_project.py | Not a compiler |
| Balance estimate | Approximation | Tools/estimate_arcade_balance.py, excludes world colliders |
| Unity 6.3 C# compile | NEEDS VERIFICATION | First local Editor launch |
| Editor completed 10 swings | NEEDS VERIFICATION | Gameplay + coins/replay save |
| Native iOS build | NEEDS VERIFICATION | Xcode/cloud build with signing |
| iPhone 60fps / battery / heat | NEEDS VERIFICATION | Device profiling |
| Original rigged golfer/animation clips | BACKLOG | Current golfer is pose-keyed procedural geometry |
| Ads and consent | EXPECTED SKIP | SDK/credentials deliberately not present |
| App Store review | NOT READY | Actual device QA and metadata required |

Do not treat static assertions as proof of working Unity/iOS runtime. Stop on any red
compile error or crash and address the exact stack trace before additional art passes.
