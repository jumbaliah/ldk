# iPhone development candidate — verification procedure

## Before consuming a Unity cloud build

1. Launch the updated Unity project in **Unity 6000.3.10f1** and clear all red
   compile errors. Unity Package Manager must resolve `com.unity.ugui` and the
   built-in `com.unity.modules.particlesystem` module.
2. In Unity Game tab set **Portrait 9:16** and verify UI/safe areas at small and
   large simulated sizes, including the notch/Dynamic Island and home indicator.
3. Run `Tools > Long Drive King > Run Gameplay Validation`.
4. Run `Tools > Long Drive King > Prepare iOS Development Settings` and then
   `Tools > Long Drive King > Validate iOS Candidate`.
5. Confirm `Assets/Scenes/LDK_Main.unity` is included and enabled in Build Profiles.
6. In Player settings verify company/product names, iOS identifier, Portrait,
   IL2CPP, iPhone target, minimum supported iOS, and the icon. The generated
   original icon is `Assets/Art/LDK_Original_iOS_Icon_1024.png` (assign explicitly).
7. Check you have Unity iOS Build Support installed, Apple signing provisioned,
   and a macOS/Xcode build path or Unity Build Automation configured.

**Important:** Windows Unity cannot locally sign or build an IPA for an iPhone;
Unity creates an Xcode project which must be compiled/signed on macOS or an
appropriate cloud service. This is unrelated to Expo's monthly EAS quota.

## Required Editor/device smoke test

- [ ] 10 uninterrupted swings, including perfect and missed timing.
- [ ] Full body backswing/impact/follow-through with club visually reaching ball.
- [ ] First shot spends several seconds visibly airborne; course moves beneath ball.
- [ ] At least one upgraded shot passes 1,000 yards; camera remains readable.
- [ ] Bounce timing accepts one tap, never more than one boost in same shot.
- [ ] 3X toggle appears only on long shots; returning to 1X doesn't change score.
- [ ] Cart paths/rough/sand/water respond in line with visible geometry.
- [ ] Finishing once only rewards once; never pay duplicate coins.
- [ ] Upgrade purchase updates coins and level immediately, persists on restart.
- [ ] Replay starts again at tee with an empty trail and the correct meter.
- [ ] Switching unlocked worlds doesn't retain previous-world geometry/physics.
- [ ] Airplane/offline mode doesn't block gameplay or show fake ads.
- [ ] After third completed swing, SDK-disabled ad boundary simply continues play.
- [ ] Portrait layouts work on small and large iPhones; no controls behind safe areas.
- [ ] Background/resume, interruptions and low-memory conditions don't lose coins.
- [ ] Profile 10+ flights, 60fps target, GPU/CPU time, draw calls, GC and memory.
- [ ] No red Console errors, magenta materials, shader stripping or crash logs.

## Release status

**Source/package checks:** run `python Tools/verify_project.py`.
**Balance approximation only:** `python Tools/estimate_arcade_balance.py`.
**Actual Unity compiler/build/device QA:** NOT executed in preparation environment.
**Store ready:** NO until validation, art polish, ads SDK/consent and screenshots.
