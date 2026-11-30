#!/usr/bin/env python3
"""Read-only source/package structural validation. Does not compile or execute Unity."""
from pathlib import Path
import json
import sys
ROOT = Path(__file__).resolve().parents[1]
checks=0

def check(condition,message):
    global checks
    checks+=1
    if not condition:
        raise AssertionError(message)

required = [
    'Packages/manifest.json','ProjectSettings/ProjectVersion.txt',
    'Assets/Editor/LDKProjectSetup.cs','Assets/Editor/LDKEditorChecks.cs',
    'Assets/Scripts/Core/LDKModel.cs','Assets/Scripts/Core/LDKGame.cs',
    'Assets/Scripts/Core/LDKPersistence.cs','Assets/Scripts/Gameplay/LDKFlight.cs',
    'Assets/Scripts/Gameplay/LDKTerrainMath.cs','Assets/Scripts/Rendering/LDKWorld.cs',
    'Assets/Scripts/Rendering/LDKGolfer.cs',
    'Assets/Scripts/Rendering/LDKAudioSynthesis.cs',
    'Assets/Scripts/Rendering/LDKSkyDirector.cs',
    'Assets/Scripts/Rendering/LDKVisualEffects.cs','Assets/Scripts/Rendering/LDKCameraRig.cs',
    'Assets/Scripts/UI/LDKUI.cs','Assets/Scripts/UI/LDKMeterGraphic.cs',
    'Assets/Scripts/UI/LDKSafeArea.cs','Assets/Scripts/Monetization/LDKAdBoundary.cs',
    'Assets/Resources/Shaders/LDKVertexTerrain.shader','Assets/Resources/LDKPublicConfig.json',
    'Assets/Resources/Shaders/LDKToonLit.shader','Assets/Resources/Shaders/LDKSoftParticle.shader',
    'Assets/Editor/LDKiOSReleasePreflight.cs','Assets/Art/LDK_Original_iOS_Icon_1024.png',
    'Assets/Scripts/Core/LDKShotLedger.cs','Assets/Scripts/LDK.Runtime.asmdef',
    'Assets/Tests/EditMode/LDK.Tests.EditMode.asmdef','Assets/Tests/EditMode/LDKRulesTests.cs',
    'Assets/Tests/EditMode/LDKFlightTests.cs','Assets/Tests/EditMode/LDKPersistenceTests.cs',
    'Assets/Tests/EditMode/LDKShotLedgerTests.cs',
]
for rel in required:
    check((ROOT/rel).is_file(),f'Missing {rel}')
manifest=json.loads((ROOT/'Packages/manifest.json').read_text())
config=json.loads((ROOT/'Assets/Resources/LDKPublicConfig.json').read_text())
check(manifest['dependencies'].get('com.unity.ugui')=='2.0.0','wrong target UGUI package')
check(config['adsEnabled'] is False and config['rewardedEnabled'] is False,'ads mistakenly active')
check('com.unity.modules.inputlegacy' not in manifest['dependencies'], 'invalid Unity 6.3 package reintroduced')
check(manifest['dependencies'].get('com.unity.modules.particlesystem')=='1.0.0', 'particle built-in module missing')
# Unity writes a second line (m_EditorVersionWithRevision); check the version line itself.
version_lines=[l.strip() for l in (ROOT/'ProjectSettings/ProjectVersion.txt').read_text().splitlines()]
check('m_EditorVersion: 6000.3.10f1' in version_lines,'Unity 6.3 preflight version')
check(manifest['dependencies'].get('com.unity.test-framework','').startswith('1.'),'Unity Test Framework for EditMode tests')
# The legacy duplicate shader (same shader name as the Resources copy) must stay removed.
check(not (ROOT/'Assets/Shaders/LDKVertexTerrain.shader').exists(),'legacy duplicate LDK/VertexTerrain shader present')
# Every asset needs its .meta so Unity GUIDs stay stable between machines.
for path in (ROOT/'Assets').rglob('*'):
    if path.suffix=='.meta' or path.name.startswith('.'): continue
    check(path.with_name(path.name+'.meta').is_file(),'missing .meta for '+str(path.relative_to(ROOT)))
runtime_asmdef=json.loads((ROOT/'Assets/Scripts/LDK.Runtime.asmdef').read_text())
tests_asmdef=json.loads((ROOT/'Assets/Tests/EditMode/LDK.Tests.EditMode.asmdef').read_text())
check(runtime_asmdef['name']=='LDK.Runtime' and 'UnityEngine.UI' in runtime_asmdef['references'],'runtime assembly definition')
check('LDK.Runtime' in tests_asmdef['references'] and tests_asmdef['includePlatforms']==['Editor'],'EditMode test assembly definition')
source=(ROOT/'Assets/Scripts/Core/LDKGame.cs').read_text()
for needle in ('[RuntimeInitializeOnLoadMethod','flight.Step','world.UpdateNear','FinishShot()','LDKPersistence.Save','ads.TryShowInterstitial()','TryArmBounce()'):
    check(needle in source,'game loop missing '+needle)
camera=(ROOT/'Assets/Scripts/Rendering/LDKCameraRig.cs').read_text()
check('LateTick' in camera and 'ResetToTee' in camera, 'cinematic frame interpolated camera')
for mode in ('Tee','Launch','Climb','Cruise','Descent','Bounce','Rollout','Result'):
    check(mode in camera, 'missing cinematic mode '+mode)
check('SimulateStep()' in source and 'FastForwardExtraSteps' in source and '!CanBounce' in source, 'fast-forward fixed-step simulation, 1x in landing window')
check('previousPhysicsPos=frameStart' in source, '3x interpolation spans every step of the fixed update')
check('shotLedger.TryRecord' in source, 'exactly-once shot reward')
setup=(ROOT/'Assets/Editor/LDKProjectSetup.cs').read_text()
check('SessionState' in setup and 'SaveCurrentModifiedScenesIfUserWantsTo' in setup, 'project setup runs once per session and never discards an open scene')
check('ResetToTee()' in source and 'previousPhysicsPos' in source, 'replay and interpolation')
golfer=(ROOT/'Assets/Scripts/Rendering/LDKGolfer.cs').read_text()
for needle in ('ContactSeconds','Lead shoulder','Trail shoulder','Pelvis pivot','FinishSeconds','ApplyPose','SetImpactTarget'):
    check(needle in golfer,'articulated character '+needle)
physics=(ROOT/'Assets/Scripts/Gameplay/LDKFlight.cs').read_text()
for needle in ('LandingWindow','BoostUsed','TerrainSurface','TerrainSurface.Water','LastSurface','DistanceYards','CarryYards','RollYards','1f / 30f','Gravity =','LaunchAngle'):
    check(needle in physics,'physics contract '+needle)
ui=(ROOT/'Assets/Scripts/UI/LDKUI.cs').read_text()
for needle in ('CRUSH YOUR NEXT DRIVE','SWING!','SWING AGAIN','THE GARAGE','REDUCE MOTION','ShowResults','AnimateHUD','fastForwardButton'):
    check(needle in ui,'ui feature '+needle)
world=(ROOT/'Assets/Scripts/Rendering/LDKWorld.cs').read_text()
for needle in ('Dictionary<int, GameObject>','UpdateNear','BuildTerrainMesh','LDKObstacle','DisposeChunk','AddClubhouse','AddGolfCart','AddBunker','AddFlagGreen','AddCountryClubHomes','AddLongDriveGate'):
    check(needle in world,'stream feature '+needle)
source_all='\n'.join(p.read_text() for p in (ROOT/'Assets/Scripts').rglob('*.cs'))
for bad in ('ExpoGL','UnityEngine.Advertisements','AdMob.ShowInterstitial','Baseball Boy!'):
    check(bad not in source_all,'Unexpected dependency/IP '+bad)

# Lexically check delimiter balance; this is not a substitute for the C# compiler.
def brackets(path):
    code=path.read_text(); stack=[]; pairs={')':'(',']':'[','}':'{'}; i=0; state='code'
    while i<len(code):
        c=code[i]; n=code[i+1] if i+1<len(code) else ''
        if state=='code':
            if c=='/' and n=='/':state='line';i+=2;continue
            if c=='/' and n=='*':state='block';i+=2;continue
            if c=='"':state='string';i+=1;continue
            if c=="'":state='char';i+=1;continue
            if c in '{([':stack.append(c)
            if c in '})]':
                check(bool(stack) and stack.pop()==pairs[c], 'bracket mismatch '+str(path))
        elif state=='line':
            if c=='\n':state='code'
        elif state=='block':
            if c=='*' and n=='/':state='code';i+=2;continue
        else:
            if c=='\\':i+=2;continue
            if (state=='string' and c=='"') or (state=='char' and c=="'"):state='code'
        i+=1
    check(not stack and state in ('code','line'),'unbalanced '+str(path))
for p in (ROOT/'Assets').rglob('*.cs'): brackets(p)
print(f'PASS {checks} read-only source/package checks. UNITY COMPILATION & DEVICE PERFORMANCE NOT TESTED.')
