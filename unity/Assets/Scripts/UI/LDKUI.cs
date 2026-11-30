using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace LDK
{
    public sealed class LDKUI : MonoBehaviour
    {
        private static readonly Color Navy=new Color(.035f,.09f,.17f,.93f);
        private static readonly Color Blue=new Color(.075f,.17f,.27f,.95f);
        private static readonly Color Green=new Color(.24f,.91f,.49f,1f);
        private static readonly Color Gold=new Color(1f,.80f,.29f,1f);
        private static readonly Color White=new Color(.96f,.98f,1f,1f);
        private static readonly Color Muted=new Color(.64f,.74f,.81f,1f);
        private LDKGame game;
        private Font font;
        private Sprite rounded;
        private RectTransform safe;
        private GameObject ready;
        private GameObject result;
        private GameObject shop;
        private GameObject options;
        private GameObject banner;
        private Text worldLabel,coinText,bestText,distanceText,phaseText,meterQuality,liveInstruction;
        private Text finalText,rewardText,shotInfo,toastText;
        private Button worldPrev,worldNext,fastForwardButton;
        private Text[] quickTexts=new Text[3];
        private Text[] shopTexts=new Text[7];
        private LDKMeterGraphic meter;
        private float toastUntil;
        private bool built;
        private RectTransform resultsRect;
        private float resultsReveal;
        public void Setup(LDKGame controller)
        {
            game=controller;
            Build();
            RefreshAll();
        }
        private Font FontAsset()
        {
            Font builtIn=null;
            try { builtIn=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch(Exception) { }
            if(builtIn!=null)return builtIn;
            return Font.CreateDynamicFontFromOSFont("Arial",28);
        }
        private void MakeRounded()
        {
            Texture2D tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
            tex.filterMode=FilterMode.Bilinear;
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float dx=Mathf.Max(0,12-x,x-51);
                float dy=Mathf.Max(0,12-y,y-51);
                float dist=Mathf.Sqrt(dx*dx+dy*dy);
                float alpha=Mathf.Clamp01(12.5f-dist);
                tex.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            tex.Apply();
            rounded=Sprite.Create(tex,new Rect(0,0,64,64),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect,new Vector4(20,20,20,20));
        }
        private static RectTransform Rect(Transform parent,string label,Vector2 min,Vector2 max,Vector2 offMin,Vector2 offMax)
        {
            GameObject obj=new GameObject(label,typeof(RectTransform));
            obj.transform.SetParent(parent,false);
            RectTransform r=obj.GetComponent<RectTransform>();
            r.anchorMin=min;r.anchorMax=max;r.offsetMin=offMin;r.offsetMax=offMax;
            return r;
        }
        private Image Box(RectTransform r,Color c,bool hit=false)
        {
            Image image=r.gameObject.AddComponent<Image>();
            image.sprite=rounded;image.type=Image.Type.Sliced;image.color=c;
            image.raycastTarget=hit;
            return image;
        }
        private Text Label(Transform parent,string name,string value,int size,Color color,TextAnchor align,
            Vector2 min,Vector2 max,Vector2 offMin,Vector2 offMax,bool bold=false)
        {
            RectTransform r=Rect(parent,name,min,max,offMin,offMax);
            Text text=r.gameObject.AddComponent<Text>();
            text.text=value;text.font=font;text.fontSize=size;text.color=color;text.alignment=align;
            text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            text.resizeTextForBestFit=true;text.resizeTextMinSize=Mathf.Max(12,size-10);text.resizeTextMaxSize=size;
            text.raycastTarget=false;return text;
        }
        private Button Action(Transform parent,string name,string text,Color color,Color textColor,Action click,
            Vector2 min,Vector2 max,Vector2 offMin,Vector2 offMax,int fontSize=36)
        {
            RectTransform r=Rect(parent,name,min,max,offMin,offMax);
            Box(r,color,true);
            Button btn=r.gameObject.AddComponent<Button>();
            ColorBlock cb=btn.colors;cb.normalColor=Color.white;cb.highlightedColor=new Color(1,1,1,.87f);
            cb.pressedColor=new Color(.8f,.8f,.8f,1);cb.selectedColor=Color.white;btn.colors=cb;
            btn.onClick.AddListener(()=>click());
            Label(r,"Label",text,fontSize,textColor,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,true);
            return btn;
        }
        private void Build()
        {
            if(built)return;
            built=true;font=FontAsset();MakeRounded();
            GameObject canvasObj=new GameObject("LDK_UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(transform,false);
            Canvas canvas=canvasObj.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=90;
            CanvasScaler scaler=canvasObj.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1080,1920);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight=.55f;
            safe=Rect(canvasObj.transform,"Safe area",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            safe.gameObject.AddComponent<LDKSafeArea>();
            // Transparent full-screen input below everything else (buttons remain on top).
            Action(safe,"World tap","",new Color(0,0,0,0),Color.clear,()=>game.Tap(),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            RectTransform top=Rect(safe,"Top HUD",new Vector2(0,1),Vector2.one,new Vector2(18,-154),new Vector2(-18,-12));Box(top,Navy);
            Label(top,"Logo","LDK",62,Gold,TextAnchor.MiddleLeft,new Vector2(0,.38f),new Vector2(.27f,1),new Vector2(32,0),Vector2.zero,true);
            worldLabel=Label(top,"World label","SUNNY LINKS",29,White,TextAnchor.MiddleCenter,new Vector2(.27f,.54f),new Vector2(.75f,.98f),Vector2.zero,Vector2.zero,true);
            worldPrev=Action(top,"Previous world","<",Blue,White,()=>game.ChangeWorld(-1),new Vector2(.27f,.53f),new Vector2(.35f,.96f),Vector2.zero,Vector2.zero,27);
            worldNext=Action(top,"Next world",">",Blue,White,()=>game.ChangeWorld(1),new Vector2(.68f,.53f),new Vector2(.76f,.96f),Vector2.zero,Vector2.zero,27);
            coinText=Label(top,"Coin balance","$ 320",36,Gold,TextAnchor.MiddleRight,new Vector2(.76f,.50f),new Vector2(.98f,.95f),Vector2.zero,Vector2.zero,true);
            bestText=Label(top,"Best shot","BEST: 0 YD",25,Muted,TextAnchor.MiddleCenter,new Vector2(.28f,.02f),new Vector2(.74f,.47f),Vector2.zero,Vector2.zero,true);
            Label(top,"Title sub","ARCADE DRIVE",20,Muted,TextAnchor.MiddleLeft,new Vector2(0,0),new Vector2(.30f,.45f),new Vector2(34,0),Vector2.zero,true);
            Action(top,"Options","SET",Blue,Muted,ToggleOptions,new Vector2(.78f,.02f),new Vector2(.97f,.46f),Vector2.zero,Vector2.zero,23);
            RectTransform live=Rect(safe,"Live HUD",new Vector2(.24f,1),new Vector2(.76f,1),new Vector2(0,-295),new Vector2(0,-168));Box(live,new Color(.035f,.09f,.17f,.73f));
            distanceText=Label(live,"Distance","0 YD",69,White,TextAnchor.MiddleCenter,new Vector2(0,.22f),Vector2.one,Vector2.zero,Vector2.zero,true);
            phaseText=Label(live,"Phase","READY",23,Gold,TextAnchor.MiddleCenter,Vector2.zero,new Vector2(1,.32f),Vector2.zero,Vector2.zero,true);
            liveInstruction=Label(safe,"Live instruction","",37,Gold,TextAnchor.MiddleCenter,new Vector2(.1f,.27f),new Vector2(.9f,.37f),Vector2.zero,Vector2.zero,true);
            fastForwardButton=Action(safe,"Flight fast forward","3X SPEED",Blue,Gold,
                ()=>game.ToggleFastForward(),new Vector2(.70f,.46f),new Vector2(.94f,.52f),
                Vector2.zero,Vector2.zero,23);
            fastForwardButton.gameObject.SetActive(false);

            ready=Rect(safe,"Swing controls",new Vector2(0,0),new Vector2(1,0),new Vector2(18,12),new Vector2(-18,530)).gameObject;
            Box(ready.GetComponent<RectTransform>(),Navy);
            Label(ready.transform,"Timing","CRUSH YOUR NEXT DRIVE",43,White,TextAnchor.MiddleCenter,new Vector2(0,.83f),Vector2.one,Vector2.zero,Vector2.zero,true);
            RectTransform arc=Rect(ready.transform,"Swing arc",new Vector2(.14f,.49f),new Vector2(.86f,.88f),Vector2.zero,Vector2.zero);
            meter=arc.gameObject.AddComponent<LDKMeterGraphic>();meter.color=Color.white;meter.raycastTarget=false;
            meterQuality=Label(ready.transform,"Quality","NAIL THE GREEN ZONE",26,Green,TextAnchor.MiddleCenter,new Vector2(0,.51f),new Vector2(1,.61f),Vector2.zero,Vector2.zero,true);
            Action(ready.transform,"Swing Button","SWING!",Green,new Color(.025f,.16f,.10f),()=>game.Tap(),
                new Vector2(.06f,.24f),new Vector2(.94f,.43f),Vector2.zero,Vector2.zero,49);
            Label(ready.transform,"Upgrade hint","MORE POWER = MORE DISTANCE",23,Muted,TextAnchor.MiddleCenter,new Vector2(0,.17f),new Vector2(1,.25f),Vector2.zero,Vector2.zero);
            string[] quick={"POWER","BOUNCE","EARNINGS"};UpgradeType[] types={UpgradeType.Power,UpgradeType.Bounce,UpgradeType.Earnings};
            for(int i=0;i<3;i++)
            {
                int copy=i;float minX=.055f+i*.30f;
                Button b=Action(ready.transform,"Quick upgrade "+i,"",Blue,White,()=>game.Buy(types[copy]),
                    new Vector2(minX,.035f),new Vector2(minX+.285f,.175f),Vector2.zero,Vector2.zero,25);
                quickTexts[i]=b.GetComponentInChildren<Text>();
                quickTexts[i].text=quick[i];
            }
            result=Rect(safe,"Results",new Vector2(0,0),new Vector2(1,0),new Vector2(18,12),new Vector2(-18,610)).gameObject;
            resultsRect=result.GetComponent<RectTransform>();
            Box(result.GetComponent<RectTransform>(),Navy);
            Label(result.transform,"Finish label","DRIVE COMPLETE",39,Gold,TextAnchor.MiddleCenter,new Vector2(0,.82f),Vector2.one,Vector2.zero,Vector2.zero,true);
            finalText=Label(result.transform,"Final distance","0 YD",92,White,TextAnchor.MiddleCenter,new Vector2(0,.59f),new Vector2(1,.82f),Vector2.zero,Vector2.zero,true);
            rewardText=Label(result.transform,"Reward","+0 COINS",51,Gold,TextAnchor.MiddleCenter,new Vector2(0,.47f),new Vector2(1,.60f),Vector2.zero,Vector2.zero,true);
            shotInfo=Label(result.transform,"Shot details","",25,Muted,TextAnchor.MiddleCenter,new Vector2(.02f,.37f),new Vector2(.98f,.46f),Vector2.zero,Vector2.zero);
            Action(result.transform,"Again","SWING AGAIN",Green,new Color(.02f,.15f,.09f),()=>game.Retry(),
                new Vector2(.06f,.18f),new Vector2(.94f,.36f),Vector2.zero,Vector2.zero,52);
            Action(result.transform,"Power upgrade","UPGRADE POWER",Blue,White,()=>game.Buy(UpgradeType.Power),
                new Vector2(.06f,.035f),new Vector2(.62f,.16f),Vector2.zero,Vector2.zero,29);
            Action(result.transform,"More upgrades","ALL UPGRADES",Blue,Gold,ToggleShop,
                new Vector2(.64f,.035f),new Vector2(.94f,.16f),Vector2.zero,Vector2.zero,26);
            Action(ready.transform,"Shop button","MORE",Blue,Gold,ToggleShop,
                new Vector2(.755f,.83f),new Vector2(.96f,.92f),Vector2.zero,Vector2.zero,23);
            shop=Rect(safe,"Upgrade Shop",new Vector2(0,0),Vector2.one,new Vector2(18,32),new Vector2(-18,-155)).gameObject;
            Box(shop.GetComponent<RectTransform>(),new Color(.03f,.08f,.15f,.97f));
            Label(shop.transform,"Shop header","THE GARAGE",62,Gold,TextAnchor.MiddleCenter,new Vector2(0,.87f),Vector2.one,Vector2.zero,Vector2.zero,true);
            Label(shop.transform,"Shop sub","Make the next drive go further",29,Muted,TextAnchor.MiddleCenter,new Vector2(0,.82f),new Vector2(1,.88f),Vector2.zero,Vector2.zero);
            for(int i=0;i<7;i++)
            {
                int copy=i;int row=i/2;int col=i%2;
                float topY=.79f-row*.158f;
                float x0=col==0?.055f:.52f,x1=col==0?.48f:.945f;
                Button btn=Action(shop.transform,"Upgrade: "+(UpgradeType)i,"",Blue,White,()=>game.Buy((UpgradeType)copy),
                    new Vector2(x0,topY-.14f),new Vector2(x1,topY),Vector2.zero,Vector2.zero,28);
                shopTexts[i]=btn.GetComponentInChildren<Text>();
            }
            Action(shop.transform,"Shop close","BACK TO GAME",Green,new Color(.03f,.13f,.08f),ToggleShop,
                new Vector2(.12f,.035f),new Vector2(.88f,.13f),Vector2.zero,Vector2.zero,40);
            options=Rect(safe,"Settings",new Vector2(.09f,.27f),new Vector2(.91f,.77f),Vector2.zero,Vector2.zero).gameObject;
            Box(options.GetComponent<RectTransform>(),Navy);
            Label(options.transform,"Settings title","SETTINGS",50,Gold,TextAnchor.MiddleCenter,new Vector2(0,.78f),Vector2.one,Vector2.zero,Vector2.zero,true);
            Action(options.transform,"Sound","TOGGLE SOUND",Blue,White,()=>{game.ToggleSound();Toast("Sound: "+(game.State.soundOn?"ON":"OFF"));},
                new Vector2(.08f,.58f),new Vector2(.92f,.75f),Vector2.zero,Vector2.zero,33);
            Action(options.transform,"Haptics","TOGGLE HAPTICS",Blue,White,()=>{game.ToggleHaptics();Toast("Haptics: "+(game.State.hapticsOn?"ON":"OFF"));},
                new Vector2(.08f,.37f),new Vector2(.92f,.54f),Vector2.zero,Vector2.zero,31);
            Action(options.transform,"Motion","REDUCE MOTION",Blue,White,()=>{game.ToggleMotion();Toast("Reduced motion: "+(game.State.reducedMotion?"ON":"OFF"));},
                new Vector2(.08f,.16f),new Vector2(.92f,.33f),Vector2.zero,Vector2.zero,30);
            Action(options.transform,"Settings close","CLOSE",Green,new Color(.025f,.14f,.09f),ToggleOptions,
                new Vector2(.25f,.018f),new Vector2(.75f,.13f),Vector2.zero,Vector2.zero,31);
            banner=Rect(safe,"Toast",new Vector2(.07f,.51f),new Vector2(.93f,.61f),Vector2.zero,Vector2.zero).gameObject;
            Box(banner.GetComponent<RectTransform>(),new Color(.03f,.08f,.15f,.89f));
            toastText=Label(banner.transform,"Message","",33,Gold,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,true);
            banner.SetActive(false);shop.SetActive(false);options.SetActive(false);result.SetActive(false);
            // EventSystem for pointer input on iPhone, Android and desktop Editor.
            if(EventSystem.current==null)
            {
                GameObject events=new GameObject("LDK_EventSystem");
                events.AddComponent<EventSystem>();events.AddComponent<StandaloneInputModule>();
            }
        }
        public bool ModalOpen { get { return shop.activeSelf || options.activeSelf; } }
        private void ToggleShop()
        {
            bool open=!shop.activeSelf;shop.SetActive(open);options.SetActive(false);RefreshAll();
        }
        private void ToggleOptions()
        {
            bool open=!options.activeSelf;options.SetActive(open);shop.SetActive(false);
        }
        public void Toast(string message,float duration=2.4f)
        {
            if(banner==null)return;
            banner.SetActive(true);toastText.text=message;toastUntil=Time.unscaledTime+duration;
        }
        public void ShowResults(int dist,int reward,int carry,int roll,bool record,bool boost,bool waterHazard)
        {
            finalText.text=dist.ToString("N0")+" YD";
            rewardText.text="+"+reward.ToString("N0")+" COINS";
            shotInfo.text=(record?"NEW RECORD!   ":"")+"CARRY "+carry+"  |  ROLL "+roll+(boost?"  |  BOOST!":"")+(waterHazard?"  |  WATER!":"");
            result.SetActive(true);ready.SetActive(false);
            resultsReveal=0f;if(resultsRect!=null)resultsRect.localScale=Vector3.one*.82f;
            RefreshAll();
        }
        public void RefreshAll()
        {
            if(game==null || !built)return;
            LDKSave s=game.State;
            worldLabel.text=LDKRules.WorldNames[s.selectedWorld];
            coinText.text=""+s.coins.ToString("N0");
            bestText.text="BEST: "+s.bestYards.ToString("N0")+" YD";
            for(int i=0;i<3;i++)
            {
                UpgradeType kind=i==0?UpgradeType.Power:i==1?UpgradeType.Bounce:UpgradeType.Earnings;
                int level=s.upgradeLevels[(int)kind];int cost=LDKRules.UpgradeCost(kind,level);
                quickTexts[i].text=LDKRules.UpgradeLabels[(int)kind]+"  "+level+"\n"+(cost==0?"MAX":""+cost+" COINS");
            }
            for(int i=0;i<7;i++)
            {
                int level=s.upgradeLevels[i];int cost=LDKRules.UpgradeCost((UpgradeType)i,level);
                shopTexts[i].text=LDKRules.UpgradeLabels[i]+"  LV "+level+"\n"+(cost==0?"MAX LEVEL":cost.ToString("N0")+" COINS");
            }
        }
        public void AnimateHUD()
        {
            // Smooth swing needle at display frame rate; economy texts update at 30 Hz.
            if(game!=null && meter!=null && game.Phase==ShotPhase.Ready)
                meter.SetProgress(game.Meter);
        }
        public void Tick()
        {
            if(game==null)return;
            bool readyMode=game.Phase==ShotPhase.Ready;
            bool resultsMode=game.Phase==ShotPhase.Results;
            ready.SetActive(readyMode);
            result.SetActive(resultsMode);
            distanceText.text=game.Distance.ToString("N0")+" YD";
            phaseText.text=game.Phase==ShotPhase.Airborne?
                (game.CameraMode==LDKCameraMode.Climb?"CLIMBING":game.CameraMode==LDKCameraMode.Cruise?"SOARING":
                 game.CameraMode==LDKCameraMode.Descent?"DESCENDING":"LAUNCHED"):
                game.Phase==ShotPhase.Rolling?"ROLLING":game.Phase==ShotPhase.Bouncing?"BOUNCING":
                game.Phase==ShotPhase.Swinging?"SWING!":resultsMode?"FINAL DRIVE":"READY";
            liveInstruction.text=game.CanBounce?"TAP NOW FOR A POWER BOUNCE!":"";
            if(fastForwardButton!=null)
            {
                fastForwardButton.gameObject.SetActive(game.CanFastForward);
                if(game.CanFastForward)
                    fastForwardButton.GetComponentInChildren<Text>().text=game.FastForwardActive?"1X SPEED":"3X SPEED";
            }
            if(game.CanBounce)liveInstruction.color=Color.Lerp(Gold,White,Mathf.PingPong(Time.unscaledTime*4f,1f));
            if(resultsMode&&resultsRect!=null)
            {
                resultsReveal=Mathf.Min(1f,resultsReveal+Time.unscaledDeltaTime*6f);
                float scale=1f+.08f*Mathf.Sin(resultsReveal*Mathf.PI)*(1f-resultsReveal);
                resultsRect.localScale=Vector3.one*Mathf.Lerp(.82f,scale,resultsReveal);
            }
            if(meter!=null&&readyMode)
            {
                meter.SetProgress(game.Meter);
                meterQuality.text=LDKRules.Perfect(game.Meter)?"PERFECT!":
                    LDKRules.MeterAccuracy(game.Meter)>.70f?"GOOD TIMING":"TIME IT RIGHT";
                meterQuality.color=LDKRules.Perfect(game.Meter)?Green:Gold;
            }
            if(banner.activeSelf && Time.unscaledTime>toastUntil)banner.SetActive(false);
        }
    }
}
