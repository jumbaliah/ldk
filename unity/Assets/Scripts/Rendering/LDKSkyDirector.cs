using UnityEngine;

namespace LDK
{
    // World-tuned mobile-friendly procedural sky using Unity's built-in skybox.
    // No HDRI files, third-party textures or render-pipeline dependencies.
    public sealed class LDKSkyDirector : MonoBehaviour
    {
        private Material sky;
        private Light sun;
        public void Configure(int worldIndex,Light directional)
        {
            sun=directional;
            if(sky==null)
            {
                Shader shader=Shader.Find("Skybox/Procedural");
                if(shader!=null)sky=new Material(shader);
            }
            Color tint=worldIndex==2||worldIndex==7?new Color(.93f,.67f,.40f):
                worldIndex==6?new Color(.54f,.70f,.98f):
                worldIndex==8?new Color(.75f,.66f,1f):new Color(.43f,.72f,1f);
            if(sky!=null)
            {
                if(sky.HasProperty("_SkyTint"))sky.SetColor("_SkyTint",tint);
                if(sky.HasProperty("_GroundColor"))sky.SetColor("_GroundColor",new Color(.27f,.34f,.31f));
                if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",1.18f);
                if(sky.HasProperty("_AtmosphereThickness"))sky.SetFloat("_AtmosphereThickness",worldIndex==2?1.35f:1.05f);
                if(sky.HasProperty("_SunSize"))sky.SetFloat("_SunSize",.034f);
                RenderSettings.skybox=sky;
                Camera cam=Camera.main;
                if(cam!=null)cam.clearFlags=CameraClearFlags.Skybox;
            }
            if(sun!=null)
            {
                sun.color=worldIndex==2||worldIndex==7?new Color(1f,.82f,.62f):new Color(1f,.96f,.87f);
                sun.intensity=1.35f;
                sun.transform.rotation=Quaternion.Euler(43f,-32f,0f);
            }
        }
        private void OnDestroy()
        {
            if(sky!=null)
            {
                if(RenderSettings.skybox==sky)RenderSettings.skybox=null;
                Destroy(sky);
            }
        }
    }
}
