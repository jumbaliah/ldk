#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace LDK.EditorTools
{
    public static class LDKEditorChecks
    {
        [MenuItem("Tools/Long Drive King/Run Gameplay Validation")]
        public static void Run()
        {
            // Input fallback is explicit: v3.0.0 UGUI uses StandaloneInputModule.
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Debug.LogError("LDK INPUT BLOCKER: Only the new Input System is enabled, but LDK currently uses StandaloneInputModule. For this Editor smoke test, choose Edit > Project Settings > Player > Active Input Handling > Both (restart Unity), or migrate the UI input module deliberately.");
            throw new Exception("LDK legacy UI input disabled; see console instructions");
#endif
            Shader terrainShader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/LDKVertexTerrain.shader");
            if (terrainShader == null) throw new Exception("LDK terrain shader missing; terrain visuals may fail in builds");
            int assertions=0;
            void Check(bool condition,string label)
            {
                assertions++;
                if(!condition)throw new Exception("LDK validation failed: "+label);
            }
            Check(LDKRules.Perfect(.5f),"perfect at center");
            Check(Mathf.Abs(LDKRules.LaunchLateral(.5f,1,1))<.00001f,"perfect drives start straight");
            Check(LDKTerrainMath.Surface(30f,160f,0)==TerrainSurface.Water,"water collision surface visible at designated hazard");
            Check(LDKTerrainMath.Surface(0f,160f,0)!=TerrainSurface.Water,"fairway remains safe beside water");
            Check(LDKGolfer.ContactSeconds>.80f && LDKGolfer.ContactSeconds<1.10f,"swing synchronized impact");
            Check(LDKGolfer.FinishSeconds>LDKGolfer.ContactSeconds,"follow-through after impact");
            Check(LDKRules.IntendedCarryYards(1f,15,15,0)>1900f,"long-distance upgrade ceiling");
            Check(!LDKRules.Perfect(.6f),"perfect zone not too wide");
            Check(LDKRules.MeterAccuracy(.5f)>LDKRules.MeterAccuracy(.2f),"center more accurate");
            Check(!LDKRules.CanOfferInterstitial(2,0),"no ad after 2");
            Check(LDKRules.CanOfferInterstitial(3,0),"ad checkpoint after 3");
            Check(!LDKRules.CanOfferInterstitial(4,3),"no stacked ad");
            for(int w=0;w<LDKRules.WorldCount;w++)
            {
                Check(LDKRules.WorldUnlocked(w,LDKRules.WorldUnlockYards[w]),"world unlock equality "+w);
                if(w>0)Check(!LDKRules.WorldUnlocked(w,LDKRules.WorldUnlockYards[w]-1),"world lock previous yard "+w);
                for(int i=0;i<100;i++)
                {
                    float x=(i-50)*.23f,z=i*7.5f;
                    float terrain=LDKTerrainMath.Height(x,z,w);
                    Check(!float.IsNaN(terrain)&&!float.IsInfinity(terrain),"finite height "+w+"/"+i);
                    Check(Mathf.Abs(terrain-LDKTerrainMath.Height(x,z,w))<.00001f,"terrain repeatable");
                }
            }
            for(int type=0;type<7;type++)
            {
                int last=0;
                for(int level=1;level<15;level++)
                {
                    int cost=LDKRules.UpgradeCost((UpgradeType)type,level);
                    Check(cost>0&&cost>=last,"nondecreasing cost");
                    last=cost;
                }
                Check(LDKRules.UpgradeCost((UpgradeType)type,15)==0,"max upgrade");
            }
            for(int w=0;w<3;w++)for(int p=1;p<=15;p+=3)
            {
                float carry=LDKRules.IntendedCarryYards(.8f,p,1,w);
                LDKFlight flight=new LDKFlight(carry,0,w,3,2);
                int prior=0;
                for(int frame=0;frame<4500&&!flight.Done;frame++)
                {
                    flight.Step(1f/60f);
                    Check(flight.DistanceYards>=prior,"monotonic distance");
                    Check(flight.Position.z>=0,"no backwards distance");
                    prior=flight.DistanceYards;
                    if(flight.LandingWindow&&p%2==0)flight.TryArmBounce();
                }
                Check(flight.Done,"flight completion w"+w+" power"+p);
                Check(flight.DistanceYards>=flight.CarryYards,"carry/roll reconciliation");
            }
            // Test animation-length shot physics at both ends of progression without camera
            // or scene dependencies. Ensures a long drive is simulated rather than faked.
            float starter=LDKRules.IntendedCarryYards(1f,1,1,0);
            float advanced=LDKRules.IntendedCarryYards(1f,12,12,0);
            LDKFlight shortFlight=new LDKFlight(starter,0f,0,1,1,1);
            LDKFlight longFlight=new LDKFlight(advanced,0f,0,12,12,12);
            for(int n=0;n<4500&&(!shortFlight.Done||!longFlight.Done);n++)
            {
                if(!shortFlight.Done) shortFlight.Step(1f/60f);
                if(!longFlight.Done) longFlight.Step(1f/60f);
            }
            Check(shortFlight.Done&&longFlight.Done,"starter/advanced complete");
            Check(longFlight.DistanceYards>shortFlight.DistanceYards*2,
                "advanced drive visibly farther than starter");
            Check(longFlight.Seconds>shortFlight.Seconds,
                "long-drive flight takes longer than starter");
            Check(shortFlight.Seconds>3f,"starter has meaningful airtime");
            Check(longFlight.Seconds<46f,"long drive respects safety timeout");
            Debug.Log("LDK VALIDATION PASS: "+assertions+" checks. Still requires on-device visual, FPS, touch and build verification.");
        }
    }
}
#endif
