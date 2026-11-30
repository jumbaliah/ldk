using UnityEngine;

namespace LDK
{
    public sealed class LDKGame : MonoBehaviour
    {
        public LDKSave State { get; private set; }
        public ShotPhase Phase { get; private set; }
        public float Meter { get; private set; }
        public bool CanBounce { get { return flight != null && flight.LandingWindow; } }
        public int Distance { get { return flight != null ? flight.DistanceYards : 0; } }
        public float BallSpeed { get { return flight != null ? flight.Velocity.magnitude : 0f; } }
        public float BallAltitude { get { return flight != null ? flight.Altitude : 0f; } }
        public LDKCameraMode CameraMode { get { return cameraRig != null ? cameraRig.Mode : LDKCameraMode.Tee; } }
        private LDKWorld world;
        private LDKGolfer golfer;
        private LDKCameraRig cameraRig;
        private LDKUI hud;
        private LDKVisualEffects effects;
        private LDKSkyDirector skyDirector;
        private LDKAdBoundary ads;
        private LDKFlight flight;
        private Transform ball;
        private TrailRenderer trail;
        private AudioSource audioSource;
        private AudioClip impactAudio,bounceAudio,recordAudio;
        private readonly Collider[] obstacles=new Collider[12];
        private readonly RaycastHit[] sweptHits=new RaycastHit[12];
        private float meterClock;
        private float swingTime;
        private bool launched;
        private readonly LDKShotLedger shotLedger=new LDKShotLedger();
        private float collisionCooldown;
        private int lastColliderId;
        private int worldIndex;
        private float uiClock;
        private bool wasBounce;
        private Vector3 previousPhysicsPos;
        private Vector3 currentPhysicsPos;
        private int lastBounceCount;
        private bool freshBest;
        private float savedStrike;
        private bool fastForward;
        public bool FastForwardActive { get { return fastForward; } }
        public bool CanFastForward
        {
            get
            {
                return flight!=null && !flight.Done && flight.Seconds>=10f &&
                    (Phase==ShotPhase.Airborne || Phase==ShotPhase.Bouncing || Phase==ShotPhase.Rolling) && !CanBounce;
            }
        }
        public void ToggleFastForward()
        {
            if(!CanFastForward)return;
            fastForward=!fastForward;
            if(hud!=null)hud.Toast(fastForward?"3X FLIGHT SPEED":"NORMAL FLIGHT SPEED",.9f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartGame()
        {
            if (FindFirstObjectByType<LDKGame>() != null) return;
            GameObject root=new GameObject("LDK Runtime Game");
            DontDestroyOnLoad(root);
            root.AddComponent<LDKGame>();
        }
        private void Awake()
        {
            // This is a separate Unity application; none of these settings affect GolfDock.
            Time.fixedDeltaTime=1f/60f;
            Application.targetFrameRate=60;
            QualitySettings.vSyncCount=0;
            QualitySettings.shadowDistance=72f;
            Screen.orientation=ScreenOrientation.Portrait;
            State=LDKPersistence.Load();
            ads=new LDKAdBoundary();
            Phase=ShotPhase.Ready;
            GameObject sceneRoot=new GameObject("LDK Procedural Golf Course");
            sceneRoot.transform.SetParent(transform,false);
            world=sceneRoot.AddComponent<LDKWorld>();
            worldIndex=State.selectedWorld;
            world.Setup(worldIndex);
            SetupLight();
            SetupGolfer();
            SetupBall();
            golfer.SetImpactTarget(ball.position);
            effects=gameObject.AddComponent<LDKVisualEffects>();
            effects.Setup(ball,worldIndex);
            previousPhysicsPos=currentPhysicsPos=ball.position;
            SetupCamera();
            skyDirector=gameObject.AddComponent<LDKSkyDirector>();
            skyDirector.Configure(worldIndex,FindFirstObjectByType<Light>());
            SetupAudio();
            hud=gameObject.AddComponent<LDKUI>();
            hud.Setup(this);
        }
        private void SetupLight()
        {
            Light found=FindFirstObjectByType<Light>();
            if(found!=null)return;
            GameObject lightObject=new GameObject("LDK Sun");lightObject.transform.SetParent(transform,false);
            Light sunlight=lightObject.AddComponent<Light>();sunlight.type=LightType.Directional;
            sunlight.color=new Color(1f,.97f,.88f);sunlight.intensity=1.17f;
            sunlight.shadows=LightShadows.Soft;
            lightObject.transform.rotation=Quaternion.Euler(45,-35,0);
        }
        private void SetupGolfer()
        {
            GameObject avatar=new GameObject("Original low-poly golfer");avatar.transform.SetParent(transform,false);
            avatar.transform.position=new Vector3(-1.25f,LDKTerrainMath.Height(-1.25f,-.85f,worldIndex),-.85f);
            avatar.transform.rotation=Quaternion.Euler(0,18,0);
            golfer=avatar.AddComponent<LDKGolfer>();golfer.Build();
        }
        private void SetupBall()
        {
            GameObject ballObject=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballObject.name="Actual 3D golf ball";ballObject.transform.SetParent(transform,false);
            ball=ballObject.transform;
            ball.localScale=Vector3.one*.65f;
            Collider collider=ballObject.GetComponent<Collider>();if(collider!=null)Destroy(collider);
            Shader shader=Shader.Find("Standard");if(shader==null)shader=Shader.Find("Legacy Shaders/Diffuse");
            Material white=new Material(shader);white.color=new Color(.98f,.98f,.96f);
            ballObject.GetComponent<Renderer>().sharedMaterial=white;
            trail=ballObject.AddComponent<TrailRenderer>();
            trail.time=.36f;trail.minVertexDistance=.1f;
            trail.startWidth=.22f;trail.endWidth=.015f;
            trail.startColor=new Color(.86f,1f,.80f,.72f);trail.endColor=new Color(.42f,.92f,1f,0);
            Shader trailShader=Shader.Find("Sprites/Default");if(trailShader!=null)trail.material=new Material(trailShader);
            ResetBall();
        }
        private void ResetBall()
        {
            ball.position=new Vector3(0,LDKTerrainMath.Height(0,0,worldIndex)+.34f,0);
            previousPhysicsPos=currentPhysicsPos=ball.position;
            if(trail!=null){trail.Clear();trail.emitting=false;}
        }
        private void SetupCamera()
        {
            Camera c=Camera.main;
            if(c==null)c=FindFirstObjectByType<Camera>();
            if(c==null)
            {
                GameObject obj=new GameObject("Main Camera");obj.tag="MainCamera";
                obj.transform.SetParent(transform,false);
                c=obj.AddComponent<Camera>();obj.AddComponent<AudioListener>();
            }
            else if(c.GetComponent<AudioListener>()==null)c.gameObject.AddComponent<AudioListener>();
            c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=world.Sky;
            cameraRig=gameObject.AddComponent<LDKCameraRig>();cameraRig.Setup(c);
        }
        private void SetupAudio()
        {
            audioSource=gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake=false;audioSource.spatialBlend=0f;
            impactAudio=LDKAudioSynthesis.Drive();
            bounceAudio=LDKAudioSynthesis.Bounce();
            recordAudio=LDKAudioSynthesis.Record();
        }
        private void PlaySound(AudioClip clip)
        {
            if(State.soundOn&&clip!=null&&audioSource!=null)audioSource.PlayOneShot(clip);
        }
        private void Haptic()
        {
#if UNITY_IOS || UNITY_ANDROID
            if(State.hapticsOn)Handheld.Vibrate();
#endif
        }
        private void Update()
        {
            float dt=Mathf.Min(.05f,Time.deltaTime);
            if(Phase==ShotPhase.Ready)
            {
                float speed=1.22f/(1f+.042f*(State.upgradeLevels[(int)UpgradeType.Control]-1));
                meterClock+=dt*speed;
                Meter=Mathf.PingPong(meterClock,1f);
            }
            if(Phase==ShotPhase.Swinging)
            {
                swingTime+=dt;
                if(!launched&&swingTime>=LDKGolfer.ContactSeconds)LaunchBall();
            }
            if(golfer!=null)golfer.Animate(dt);
            if(hud!=null)hud.AnimateHUD();
            if(Phase==ShotPhase.Results&&flight!=null&&!shotLedger.Recorded)FinishShot();
            uiClock+=dt;
            if(uiClock>=.033f){uiClock=0;hud.Tick();}
        }
        private void LateUpdate()
        {
            if(ball==null)return;
            // Retain 60 Hz physics while rendering and camera follow interpolated motion.
            float alpha=Mathf.Clamp01((Time.time-Time.fixedTime)/Time.fixedDeltaTime);
            Vector3 shown=flight!=null ? (flight.Done?currentPhysicsPos:Vector3.Lerp(previousPhysicsPos,currentPhysicsPos,alpha)) : ball.position;
            ball.position=shown;
            if(cameraRig!=null)cameraRig.LateTick(Time.deltaTime,Phase,shown,flight!=null?flight.Velocity:Vector3.zero,State.reducedMotion,worldIndex);
            // Adjust presentation scale only. Authoritative collision radius and simulation are unchanged.
            if(cameraRig!=null && cameraRig.SceneCamera!=null && Phase!=ShotPhase.Ready && Phase!=ShotPhase.Swinging)
            {
                float distanceToCamera=Vector3.Distance(cameraRig.SceneCamera.transform.position,shown);
                ball.localScale=Vector3.one*Mathf.Clamp(.65f+distanceToCamera*.012f,.65f,1.13f);
            }
            else ball.localScale=Vector3.one*.65f;
            if(trail!=null && flight!=null && !flight.Done)
            {
                float energy=Mathf.Clamp01(flight.Velocity.magnitude/42f);
                trail.time=Mathf.Lerp(.29f,.60f,energy);
                trail.startWidth=Mathf.Lerp(.19f,.35f,energy);
            }
            if(effects!=null)effects.UpdateVisuals(Phase!=ShotPhase.Ready && Phase!=ShotPhase.Results,State.reducedMotion,
                flight!=null && !flight.Done ? flight.Velocity.magnitude : 0f);
        }
        // 3x playback = this many additional FULL fixed steps per FixedUpdate.
        private const int FastForwardExtraSteps=2;
        private void FixedUpdate()
        {
            // Optional 3x playback uses additional FULL fixed-step updates, including obstacle
            // casts. Never skip the physics loop or invent extra distance for fast-forward.
            // v4.2.1: interpolation spans all steps of this update (not only the last one),
            // and the landing window always runs at 1x so the bounce tap keeps its full window.
            Vector3 frameStart=currentPhysicsPos;
            SimulateStep();
            for(int extra=0;fastForward&&extra<FastForwardExtraSteps&&!CanBounce;extra++)SimulateStep();
            previousPhysicsPos=frameStart;
        }
        private void SimulateStep()
        {
            if(flight==null||flight.Done)return;
            if(Phase!=ShotPhase.Airborne&&Phase!=ShotPhase.Bouncing&&Phase!=ShotPhase.Rolling)return;
            Vector3 before=currentPhysicsPos;
            flight.Step(Time.fixedDeltaTime);
            currentPhysicsPos=flight.Position;
            // Render transform is moved ONLY in LateUpdate; collision uses authoritative
            // fixed-step position. Avoids creating two trail points per visible frame.
            Phase=flight.Phase;
            if(world!=null)world.UpdateNear(flight.Position.z);
            if(flight.BounceCount>lastBounceCount)
            {
                lastBounceCount=flight.BounceCount;
                PlaySound(bounceAudio);
                if(effects!=null)effects.GroundHit(currentPhysicsPos,flight.LastSurface);
                if(flight.BoostUsed&&!wasBounce){wasBounce=true;Haptic();hud.Toast("BOOSTED BOUNCE!",1.0f);}
            }
            if(collisionCooldown>0f)collisionCooldown-=Time.fixedDeltaTime;
            else if(!flight.Done)
            {
                Vector3 delta=currentPhysicsPos-before;
                int count=delta.sqrMagnitude>.0001f ?
                    Physics.SphereCastNonAlloc(before,.35f,delta.normalized,sweptHits,delta.magnitude) : 0;
                bool collided=false;
                for(int i=0;i<count;i++)
                {
                    RaycastHit hit=sweptHits[i];
                    if(hit.collider==null||hit.collider.GetComponent<LDKObstacle>()==null)continue;
                    if(hit.collider.GetInstanceID()==lastColliderId)continue;
                    flight.HitObstacle(hit.normal);
                    lastColliderId=hit.collider.GetInstanceID();
                    collided=true;
                    break;
                }
                if(!collided)
                {
                    count=Physics.OverlapSphereNonAlloc(currentPhysicsPos,.37f,obstacles);
                    for(int i=0;i<count;i++)
                    {
                        Collider collider=obstacles[i];
                        if(collider==null||collider.GetComponent<LDKObstacle>()==null)continue;
                        if(collider.GetInstanceID()==lastColliderId)continue;
                        Vector3 normal=currentPhysicsPos-collider.ClosestPoint(currentPhysicsPos);
                        flight.HitObstacle(normal);
                        lastColliderId=collider.GetInstanceID();
                        collided=true;
                        break;
                    }
                }
                if(collided)
                {
                    collisionCooldown=.36f;
                    PlaySound(bounceAudio);
                    if(effects!=null)effects.GroundHit(currentPhysicsPos,TerrainSurface.Hardpan);
                }
            }
            if(flight.Done)
            {
                if(flight.LastSurface==TerrainSurface.Water)
                {
                    if(effects!=null)effects.GroundHit(currentPhysicsPos,TerrainSurface.Water);
                    PlaySound(bounceAudio);
                    hud.Toast("SPLASH! WATER HAZARD",1.3f);
                }
                Phase=ShotPhase.Results;
                if(trail!=null)trail.emitting=false;
            }
        }
        public void Tap()
        {
            if(hud!=null&&hud.ModalOpen)return;
            if(Phase==ShotPhase.Ready)StartSwing();
            else if(CanBounce&&flight.TryArmBounce())hud.Toast("PERFECT BOUNCE TIMING!",.80f);
        }
        private void StartSwing()
        {
            if(Phase!=ShotPhase.Ready)return;
            fastForward=false;
            savedStrike=Meter;
            if(LDKRules.Perfect(savedStrike))hud.Toast("PERFECT CONTACT!",.85f);
            Phase=ShotPhase.Swinging;
            swingTime=0f;launched=false;shotLedger.Reset();wasBounce=false;lastBounceCount=0;
            lastColliderId=0;collisionCooldown=0;
            flight=null;
            if(trail!=null){trail.Clear();trail.emitting=false;}
            golfer.StartSwing();
        }
        private void LaunchBall()
        {
            if(launched)return;
            launched=true;
            float accuracy=LDKRules.MeterAccuracy(savedStrike);
            float carry=LDKRules.IntendedCarryYards(accuracy,
                State.upgradeLevels[(int)UpgradeType.Power],State.upgradeLevels[(int)UpgradeType.Spin],worldIndex);
            float lateral=LDKRules.LaunchLateral(savedStrike,State.upgradeLevels[(int)UpgradeType.Control],State.upgradeLevels[(int)UpgradeType.Wind]);
            flight=new LDKFlight(carry,lateral,worldIndex,State.upgradeLevels[(int)UpgradeType.Bounce],
                State.upgradeLevels[(int)UpgradeType.Roll],State.upgradeLevels[(int)UpgradeType.Spin]);
            Phase=ShotPhase.Airborne;
            ball.position=flight.Position;
            previousPhysicsPos=currentPhysicsPos=flight.Position;
            if(effects!=null)effects.Impact(flight.Position);
            if(trail!=null){trail.Clear();trail.emitting=true;}
            PlaySound(impactAudio);Haptic();cameraRig.Impact();
        }
        private void FinishShot()
        {
            if(flight==null||!flight.Done)return;
            int dist=flight.DistanceYards;
            int reward;
            // The ledger applies coins, swings, yards, perfects and best exactly once per shot.
            if(!shotLedger.TryRecord(State,dist,flight.BoostUsed,LDKRules.Perfect(savedStrike),out reward,out freshBest))return;
            if(freshBest){PlaySound(recordAudio);Haptic();}
            // Ads are not linked: record the opportunity so missing ads never stack later.
            if(LDKRules.CanOfferInterstitial(State.swings,State.interstitialCheckpoint))
            {
                State.interstitialCheckpoint=State.swings;
                ads.TryShowInterstitial();
            }
            LDKPersistence.Save(State);
            hud.ShowResults(dist,reward,flight.CarryYards,flight.RollYards,freshBest,flight.BoostUsed,flight.LastSurface==TerrainSurface.Water);
        }
        public void Retry()
        {
            if(Phase!=ShotPhase.Results)return;
            flight=null;fastForward=false;Phase=ShotPhase.Ready;meterClock=0;Meter=0;
            world.UpdateNear(0);
            ResetBall();
            if(golfer!=null)golfer.SetImpactTarget(ball.position);
            if(cameraRig!=null)cameraRig.ResetToTee();
            hud.RefreshAll();
        }
        public void Buy(UpgradeType kind)
        {
            if(Phase!=ShotPhase.Ready&&Phase!=ShotPhase.Results)return;
            int index=(int)kind;
            if(index<0||index>=State.upgradeLevels.Length)return;
            int level=State.upgradeLevels[index];
            int price=LDKRules.UpgradeCost(kind,level);
            if(price==0){hud.Toast("MAX LEVEL");return;}
            if(State.coins<price){hud.Toast("NOT ENOUGH COINS");return;}
            State.coins-=price;
            State.upgradeLevels[index]=level+1;
            LDKPersistence.Save(State);
            hud.RefreshAll();hud.Toast(LDKRules.UpgradeLabels[index]+" LEVEL "+(level+1));
        }
        public void ChangeWorld(int direction)
        {
            if(Phase!=ShotPhase.Ready&&Phase!=ShotPhase.Results)return;
            int desired=Mathf.Clamp(State.selectedWorld+direction,0,LDKRules.WorldCount-1);
            if(desired==State.selectedWorld)return;
            if(!LDKRules.WorldUnlocked(desired,State.totalYards))
            {
                hud.Toast("UNLOCK AT "+LDKRules.WorldUnlockYards[desired].ToString("N0")+" TOTAL YD");return;
            }
            State.selectedWorld=desired;
            worldIndex=desired;
            world.Setup(worldIndex);
            if(cameraRig!=null)cameraRig.SceneCamera.backgroundColor=world.Sky;
            if(effects!=null)effects.SetWorld(worldIndex);
            if(skyDirector!=null)skyDirector.Configure(worldIndex,FindFirstObjectByType<Light>());
            golfer.transform.position=new Vector3(-1.25f,LDKTerrainMath.Height(-1.25f,-.85f,worldIndex),-.85f);
            flight=null;fastForward=false;Phase=ShotPhase.Ready;
            ResetBall();
            if(golfer!=null)golfer.SetImpactTarget(ball.position);
            if(cameraRig!=null)cameraRig.ResetToTee();
            LDKPersistence.Save(State);hud.RefreshAll();
        }
        public void ToggleSound(){State.soundOn=!State.soundOn;LDKPersistence.Save(State);}
        public void ToggleHaptics(){State.hapticsOn=!State.hapticsOn;LDKPersistence.Save(State);}
        public void ToggleMotion(){State.reducedMotion=!State.reducedMotion;LDKPersistence.Save(State);}
        private void OnApplicationPause(bool paused){if(paused&&State!=null)LDKPersistence.Save(State);}
        private void OnApplicationQuit(){if(State!=null)LDKPersistence.Save(State);}
    }
}
