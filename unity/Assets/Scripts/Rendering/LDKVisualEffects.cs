using UnityEngine;

namespace LDK
{
    // Pooled, self-contained visual responses. Effects never mutate ball state or scoring.
    public sealed class LDKVisualEffects : MonoBehaviour
    {
        private Transform groundShadow;
        private ParticleSystem sparks, turf, flightMist;
        private Material shadowMaterial;
        private Transform golfBall;
        private int world;
        private bool flightPlaying;
        public void Setup(Transform ball,int worldIndex)
        {
            golfBall=ball;world=worldIndex;
            GameObject spot=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spot.name="Dynamic ball ground shadow";spot.transform.SetParent(transform,false);
            Collider col=spot.GetComponent<Collider>();if(col!=null)Destroy(col);
            groundShadow=spot.transform;
            Shader alpha=Shader.Find("Legacy Shaders/Transparent/Diffuse");
            if(alpha==null)alpha=Shader.Find("Sprites/Default");
            if(alpha==null)alpha=Shader.Find("Standard");
            shadowMaterial=new Material(alpha);
            shadowMaterial.color=new Color(.012f,.10f,.12f,.29f);
            spot.GetComponent<Renderer>().sharedMaterial=shadowMaterial;
            sparks=CreateParticles("Driver impact / cart path sparks",new Color(1f,.88f,.49f),.16f,110);
            turf=CreateParticles("Turf and sand landing",new Color(.70f,.92f,.48f),.19f,100);
            flightMist=CreateParticles("Live ball speed trail",new Color(.64f,.91f,1f,.69f),.075f,120);
            var emission=flightMist.emission;emission.enabled=true;emission.rateOverTime=0f;
        }
        private ParticleSystem CreateParticles(string name,Color tint,float size,int limit)
        {
            GameObject obj=new GameObject(name);obj.transform.SetParent(transform,false);
            ParticleSystem p=obj.AddComponent<ParticleSystem>();
            p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;
            main.playOnAwake=false;
            main.loop=true;
            main.duration=1f;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.18f,.49f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.7f,3.2f);
            main.startSize=new ParticleSystem.MinMaxCurve(size*.4f,size);
            main.startColor=tint;
            main.maxParticles=limit;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=p.emission;emission.enabled=false;
            var shape=p.shape;shape.enabled=true;
            shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.08f;
            var gravity=p.forceOverLifetime;gravity.enabled=true;
            gravity.y=new ParticleSystem.MinMaxCurve(-1.8f);
            ParticleSystemRenderer renderer=obj.GetComponent<ParticleSystemRenderer>();
            Shader shader=Resources.Load<Shader>("Shaders/LDKSoftParticle");
            if(shader==null)shader=Shader.Find("Particles/Standard Unlit");
            if(shader!=null)renderer.sharedMaterial=new Material(shader);
            return p;
        }
        public void SetWorld(int worldIndex){world=worldIndex;}
        public void UpdateVisuals(bool active,bool reducedMotion,float speed)
        {
            if(golfBall==null||groundShadow==null)return;
            Vector3 p=golfBall.position;
            float ground=LDKTerrainMath.Height(p.x,p.z,world);
            float airborneHeight=Mathf.Max(0f,p.y-ground);
            groundShadow.position=new Vector3(p.x,ground+.055f,p.z);
            float radius=active?Mathf.Clamp(.85f+airborneHeight*.026f,.85f,3.4f):.84f;
            groundShadow.localScale=new Vector3(radius,.012f,radius);
            if(shadowMaterial!=null)
                shadowMaterial.color=new Color(.014f,.07f,.09f,
                    Mathf.Lerp(.30f,.035f,Mathf.Clamp01(airborneHeight/46f)));
            if(flightMist==null)return;
            flightMist.transform.position=p;
            bool enabled=active&&!reducedMotion&&speed>8f;
            var emission=flightMist.emission;
            emission.rateOverTime=enabled?Mathf.Lerp(4f,28f,Mathf.Clamp01(speed/45f)):0f;
            if(enabled&&!flightPlaying){flightMist.Play();flightPlaying=true;}
            else if(!enabled&&flightPlaying){flightMist.Stop(true,ParticleSystemStopBehavior.StopEmitting);flightPlaying=false;}
        }
        public void Impact(Vector3 point)
        {
            if(sparks==null)return;
            sparks.transform.position=point;
            sparks.Emit(43);
        }
        public void GroundHit(Vector3 point,TerrainSurface surface)
        {
            ParticleSystem p=surface==TerrainSurface.CartPath||surface==TerrainSurface.Hardpan?sparks:turf;
            if(p==null)return;
            p.transform.position=point;
            var main=p.main;
            main.startColor=surface==TerrainSurface.Water?new Color(.35f,.83f,1f):
                surface==TerrainSurface.Sand?new Color(.94f,.81f,.56f):
                surface==TerrainSurface.CartPath?new Color(1f,.81f,.45f):new Color(.69f,.91f,.48f);
            p.Emit(surface==TerrainSurface.Water?42:surface==TerrainSurface.Sand?26:18);
        }
        private void OnDestroy()
        {
            if(shadowMaterial!=null)Destroy(shadowMaterial);
        }
    }
}
