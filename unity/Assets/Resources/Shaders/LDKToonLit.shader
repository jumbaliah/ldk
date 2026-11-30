Shader "LDK/ToonLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.2,0.7,0.4,1)
        _ShadeColor ("Shadow Color", Color) = (0.11,0.19,0.30,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 150
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normalWorld : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };
            fixed4 _BaseColor;
            fixed4 _ShadeColor;
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normalWorld = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 normal = normalize(i.normalWorld);
                float3 lightDir = normalize(UnityWorldSpaceLightDir(i.worldPos));
                float ndl = saturate(dot(normal, lightDir));
                float band = ndl < 0.26 ? 0.34 : (ndl < 0.67 ? 0.65 : 1.0);
                float rim = pow(1.0 - saturate(dot(normal, normalize(_WorldSpaceCameraPos.xyz - i.worldPos))), 3.0);
                float3 color = lerp(_ShadeColor.rgb, _BaseColor.rgb, band);
                color += _BaseColor.rgb * rim * 0.15;
                return fixed4(saturate(color),1.0);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
