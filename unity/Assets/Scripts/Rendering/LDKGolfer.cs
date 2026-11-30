using UnityEngine;

namespace LDK
{
    // An original, pose-keyed mobile golfer. Continuous body choreography + two-bone visual
    // arm connections + a single club trajectory. This is a proper animation FLOW, but it is
    // not presented as a substitute for a professionally skinned/rigged character asset.
    public sealed class LDKGolfer : MonoBehaviour
    {
        public const float ContactSeconds = .94f;
        public const float FinishSeconds = 1.52f;
        private const float ShaftLength = 1.78f;
        private Transform hips, chest, head, leadLeg, trailLeg, trailFoot, leadFoot;
        private Transform leadShoulder, trailShoulder, leftUpper, rightUpper, leftLower, rightLower;
        private Transform leftHand, rightHand, clubRoot;
        private float swingClock, idleClock;
        private bool swinging;
        private Vector3 impactHeadLocal = new Vector3(1.25f,.35f,.85f);
        private Material shirt, skin, pants, shoes, cap, steel, grip, driver;
        public bool Swinging { get { return swinging; } }
        public float SwingTime { get { return swingClock; } }

        private struct Pose
        {
            public float time, hip, torso, lean, knee, trailHeel, headTurn;
            public Vector3 hands, clubHead;
            public Pose(float t,float h,float body,float l,float k,float heel,float head,
                Vector3 handsPosition,Vector3 headPosition)
            {time=t;hip=h;torso=body;lean=l;knee=k;trailHeel=heel;headTurn=head;
                hands=handsPosition;clubHead=headPosition;}
        }
        private static Vector3 V(float x,float y,float z) { return new Vector3(x,y,z); }
        private static readonly Pose[] Poses =
        {
            new Pose(0f,     -7f,-12f,  8f,  0f,  0f,  0f,V(.18f,1.55f,.35f),V(1.13f,.34f,.72f)),
            new Pose(.17f,  -17f,-28f,  9f, -4f,  0f,  3f,V(-.17f,1.78f,.18f),V(-1.23f,.80f,-.15f)),
            new Pose(.47f,  -35f,-72f,  6f, -9f,  0f, 10f,V(-.64f,2.18f,-.08f),V(-1.45f,3.31f,-.42f)),
            new Pose(.63f,  -29f,-76f,  8f,-10f,  0f, 11f,V(-.69f,2.17f,-.10f),V(-1.39f,3.38f,-.53f)),
            new Pose(.78f,   -2f,-43f, 10f, -4f,  7f,  7f,V(-.20f,1.69f,.19f),V(-1.18f,1.07f,-.25f)),
            new Pose(.90f,   21f,-12f,  8f,  4f, 18f,  1f,V(.12f,1.61f,.26f),V(.46f,.42f,.98f)),
            new Pose(.94f,   34f, 14f,  4f,  7f, 24f, -3f,V(.17f,1.70f,.33f),V(1.25f,.35f,.85f)),
            new Pose(1.12f,  65f, 73f, -1f, 10f, 49f,-12f,V(.48f,1.92f,.49f),V(1.27f,3.32f,.54f)),
            new Pose(1.52f,  88f, 95f, -4f, 14f, 62f,-18f,V(.18f,2.23f,.30f),V(-.76f,3.20f,.02f)),
            new Pose(2.12f,  88f, 95f, -4f, 14f, 62f,-18f,V(.18f,2.23f,.30f),V(-.76f,3.20f,.02f))
        };

        public void Build()
        {
            shirt = Mat(new Color(.07f,.47f,.31f));
            skin = Mat(new Color(.87f,.64f,.45f));
            pants = Mat(new Color(.13f,.19f,.26f));
            shoes = Mat(new Color(.96f,.97f,.94f));
            cap = Mat(new Color(.07f,.16f,.23f));
            steel = Mat(new Color(.72f,.83f,.86f));
            grip = Mat(new Color(.07f,.09f,.12f));
            driver = Mat(new Color(.11f,.23f,.30f));
            hips = Node(transform,"Pelvis pivot",V(0f,1.16f,0f));
            Solid(PrimitiveType.Capsule,hips,"Tailored pants",V(0f,-.09f,0f),V(.70f,.40f,.51f),pants);
            Solid(PrimitiveType.Cube,hips,"Belt",V(0f,.15f,0f),V(.72f,.11f,.47f),cap);
            chest = Node(hips,"Spine / thorax",V(0f,.27f,0f));
            Solid(PrimitiveType.Capsule,chest,"Contoured athletic polo",V(0f,.35f,0f),V(.86f,.70f,.55f),shirt);
            Solid(PrimitiveType.Cube,chest,"Polo collar",V(0f,.76f,.19f),V(.30f,.12f,.28f),cap);
            head = Node(chest,"Head / neck",V(0f,.89f,.06f));
            Solid(PrimitiveType.Cylinder,head,"Neck",V(0f,.09f,0f),V(.20f,.17f,.19f),skin);
            Solid(PrimitiveType.Sphere,head,"Face",V(0f,.39f,.06f),V(.53f,.62f,.50f),skin);
            Solid(PrimitiveType.Sphere,head,"Hair",V(0f,.61f,-.04f),V(.53f,.34f,.52f),cap);
            Solid(PrimitiveType.Sphere,head,"Cap crown",V(0f,.71f,.05f),V(.61f,.31f,.56f),cap);
            Solid(PrimitiveType.Cube,head,"Cap visor",V(0f,.65f,.43f),V(.63f,.06f,.42f),cap);
            leadLeg = Node(hips,"Lead leg",V(-.23f,-.24f,0f));
            trailLeg = Node(hips,"Trail leg",V(.23f,-.24f,0f));
            foreach(Transform leg in new []{leadLeg,trailLeg})
            {
                Solid(PrimitiveType.Capsule,leg,"Upper leg",V(0f,-.27f,0f),V(.32f,.44f,.33f),pants);
                Solid(PrimitiveType.Capsule,leg,"Lower leg",V(0f,-.76f,.04f),V(.27f,.39f,.29f),pants);
            }
            leadFoot = Node(leadLeg,"Lead shoe",V(0f,-1.05f,.17f));
            trailFoot = Node(trailLeg,"Trail shoe",V(0f,-1.05f,.17f));
            Solid(PrimitiveType.Cube,leadFoot,"White sneaker",V(0f,.04f,.17f),V(.44f,.21f,.67f),shoes);
            Solid(PrimitiveType.Cube,trailFoot,"White sneaker",V(0f,.04f,.17f),V(.44f,.21f,.67f),shoes);
            leadShoulder = Node(chest,"Lead shoulder",V(-.39f,.65f,.08f));
            trailShoulder = Node(chest,"Trail shoulder",V(.39f,.65f,.08f));
            leftUpper = Link("Lead sleeve",shirt);
            rightUpper = Link("Trail sleeve",shirt);
            leftLower = Link("Lead forearm",skin);
            rightLower = Link("Trail forearm",skin);
            leftHand = Node(transform,"Lead hand",V(.03f,1.53f,.27f));
            rightHand = Node(transform,"Trail hand",V(.26f,1.52f,.32f));
            Solid(PrimitiveType.Sphere,leftHand,"Gloved hand",Vector3.zero,V(.21f,.20f,.20f),shoes);
            Solid(PrimitiveType.Sphere,rightHand,"Grip hand",Vector3.zero,V(.21f,.20f,.20f),skin);
            clubRoot = Node(transform,"Driver grip and club",Vector3.zero);
            Solid(PrimitiveType.Cylinder,clubRoot,"Grip",V(0f,-.23f,0f),V(.09f,.23f,.09f),grip);
            Solid(PrimitiveType.Cylinder,clubRoot,"Steel shaft",V(0f,-ShaftLength*.52f,0f),V(.040f,ShaftLength*.49f,.040f),steel);
            Solid(PrimitiveType.Sphere,clubRoot,"Original oversized driver",V(0f,-ShaftLength,0f),V(.48f,.29f,.58f),driver);
            Solid(PrimitiveType.Cube,clubRoot,"Driver face",V(.12f,-ShaftLength,.20f),V(.35f,.23f,.07f),steel);
            ApplyPose(0f,false);
        }
        public void SetImpactTarget(Vector3 worldBall) { impactHeadLocal = transform.InverseTransformPoint(worldBall); }
        public void StartSwing() { swingClock = 0f; swinging = true; }
        public void Animate(float dt)
        {
            idleClock += Mathf.Max(0f,dt);
            if(swinging)
            {
                swingClock += Mathf.Max(0f,dt);
                ApplyPose(swingClock,true);
                if(swingClock > 2.75f) swinging = false;
            }
            else ApplyPose(0f,false);
        }
        private void ApplyPose(float seconds,bool active)
        {
            float t = active ? Mathf.Clamp(seconds,0f,2.12f) : 0f;
            int index = 0;
            while(index < Poses.Length - 2 && t > Poses[index+1].time) index++;
            Pose a = Poses[index], b = Poses[index+1];
            float f = Mathf.Clamp01((t-a.time)/Mathf.Max(.0001f,b.time-a.time));
            // Smooth acceleration/deceleration into the power positions, hard acceleration
            // through impact; no independently fighting procedural easing curves.
            f = f*f*(3f-2f*f);
            float hipYaw = Mathf.Lerp(a.hip,b.hip,f);
            float torsoYaw = Mathf.Lerp(a.torso,b.torso,f);
            float bodyLean = Mathf.Lerp(a.lean,b.lean,f);
            float knee = Mathf.Lerp(a.knee,b.knee,f);
            float heel = Mathf.Lerp(a.trailHeel,b.trailHeel,f);
            float headYaw = Mathf.Lerp(a.headTurn,b.headTurn,f);
            float idle = active ? 0f : Mathf.Sin(idleClock * 1.7f);
            hips.localRotation = Quaternion.Euler(0f,hipYaw,bodyLean * .48f);
            hips.localPosition = V(.028f * Mathf.Sin(hipYaw * Mathf.Deg2Rad),1.16f-.025f*Mathf.Abs(knee)/12f,0f);
            chest.localRotation = Quaternion.Euler(5f+idle*1.2f,torsoYaw-hipYaw,bodyLean);
            head.localRotation = Quaternion.Euler(-5f,headYaw-torsoYaw*.24f,0f);
            leadLeg.localRotation = Quaternion.Euler(knee*.7f,0f,-knee*.4f);
            trailLeg.localRotation = Quaternion.Euler(-knee*.7f,0f,knee*.6f);
            trailFoot.localRotation = Quaternion.Euler(-heel,0f,heel*.2f);
            leadFoot.localRotation = Quaternion.Euler(0f,0f,-Mathf.Min(5f,heel*.09f));
            Vector3 handMid = Vector3.Lerp(a.hands,b.hands,f);
            if(!active) handMid.y += idle*.012f;
            Vector3 target = Vector3.Lerp(a.clubHead,b.clubHead,f);
            if(index == 5 && t <= ContactSeconds)
            {
                // Ensure the club head passes the actual ball at the impact event.
                float snap = Mathf.Clamp01((t - .90f)/(ContactSeconds - .90f));
                target = Vector3.Lerp(target,impactHeadLocal,snap);
            }
            if(t >= ContactSeconds && index == 6)
            {
                float outBlend = 1f-Mathf.Clamp01((t-ContactSeconds)/.18f);
                target = Vector3.Lerp(target,impactHeadLocal,outBlend);
            }
            Vector3 shaftDirection=(target-handMid).normalized;
            if(shaftDirection.sqrMagnitude<.0001f)shaftDirection=Vector3.down;
            // Move the grip slightly if needed to maintain a constant, non-stretching shaft.
            Vector3 correctedHand = target-shaftDirection*ShaftLength;
            Vector3 handWorld=transform.TransformPoint(correctedHand);
            clubRoot.position=handWorld;
            clubRoot.rotation=Quaternion.FromToRotation(Vector3.down,transform.TransformDirection(shaftDirection));
            leftHand.position=handWorld+transform.TransformVector(V(-.105f,.07f,0f));
            rightHand.position=handWorld+transform.TransformVector(V(.105f,-.07f,0f));
            UpdateArm(leadShoulder.position,leftHand.position,leftUpper,leftLower,-1f);
            UpdateArm(trailShoulder.position,rightHand.position,rightUpper,rightLower,1f);
        }
        private static void UpdateArm(Vector3 shoulder,Vector3 hand,Transform upper,Transform lower,float side)
        {
            Vector3 elbow = Vector3.Lerp(shoulder,hand,.49f)+new Vector3(side*.28f,-.13f,-.10f);
            PlaceLink(upper,shoulder,elbow,.22f);
            PlaceLink(lower,elbow,hand,.16f);
        }
        private static void PlaceLink(Transform limb,Vector3 from,Vector3 to,float radius)
        {
            Vector3 d=to-from;
            limb.position=(from+to)*.5f;
            limb.rotation=Quaternion.FromToRotation(Vector3.up,d.normalized);
            limb.localScale=new Vector3(radius,d.magnitude*.5f,radius);
        }
        private Transform Link(string name,Material mat)
        {
            GameObject go=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name=name;go.transform.SetParent(transform,false);
            go.GetComponent<Renderer>().sharedMaterial=mat;
            Collider c=go.GetComponent<Collider>();if(c!=null)Destroy(c);
            return go.transform;
        }
        private static Transform Node(Transform parent,string name,Vector3 localPosition)
        {
            Transform t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=localPosition;return t;
        }
        private static Material Mat(Color color)
        {
            Shader toon=Resources.Load<Shader>("Shaders/LDKToonLit");
            if(toon==null)toon=Shader.Find("Standard");
            Material m=new Material(toon);
            if(toon!=null && toon.name=="LDK/ToonLit")m.SetColor("_BaseColor",color);
            else m.color=color;
            return m;
        }
        private static void Solid(PrimitiveType type,Transform parent,string name,Vector3 position,Vector3 size,Material mat)
        {
            GameObject go=GameObject.CreatePrimitive(type);
            go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=position;go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=mat;
            Collider c=go.GetComponent<Collider>();if(c!=null)Destroy(c);
        }
    }
}
