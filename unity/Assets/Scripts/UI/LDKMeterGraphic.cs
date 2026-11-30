using UnityEngine;
using UnityEngine.UI;

namespace LDK
{
    // Arc width and scoring refer to the same exact perfect-window constant.
    public sealed class LDKMeterGraphic : MaskableGraphic
    {
        [Range(0f,1f)] public float progress=.5f;
        public void SetProgress(float t)
        {
            t=Mathf.Clamp01(t);
            if(Mathf.Abs(t-progress)<.003f)return;
            progress=t;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float scale=Mathf.Min(rectTransform.rect.width / 440f, rectTransform.rect.height / 250f);
            Vector2 c=new Vector2(0,-88f*scale);
            const int count=88;
            for(int i=0;i<count;i++)
            {
                float t0=i/(float)count,t1=(i+1f)/count;
                Color color=ColorAt((t0+t1)*.5f);
                Band(vh,c,178f*scale,204f*scale,t0,t1,color);
            }
            float angle=(180f-180f*progress)*Mathf.Deg2Rad;
            Vector2 d=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            Vector2 normal=new Vector2(-d.y,d.x);
            Vector2 point0=c+d*(22f*scale),point1=c+d*(211f*scale);
            float w=4.8f*scale;
            Quad(vh,point0-normal*w,point0+normal*w,point1+normal*w,point1-normal*w,new Color(1,1,1,1));
            Band(vh,c,0,15f*scale,progress-.025f,progress+.025f,new Color(1f,.84f,.35f));
        }
        private Color ColorAt(float t)
        {
            float error=Mathf.Abs(t-.5f);
            if(error<=LDKRules.StrikeZoneHalfWidth)return new Color(.17f,.94f,.50f);
            if(error<=.24f)return new Color(1f,.79f,.24f);
            return new Color(.96f,.31f,.24f);
        }
        private static void Band(VertexHelper vh,Vector2 c,float inner,float outer,float t0,float t1,Color color)
        {
            t0=Mathf.Clamp01(t0);t1=Mathf.Clamp01(t1);
            float a=(180f-180f*t0)*Mathf.Deg2Rad;
            float b=(180f-180f*t1)*Mathf.Deg2Rad;
            Vector2 u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            Vector2 v=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
            Quad(vh,c+u*inner,c+u*outer,c+v*outer,c+v*inner,color);
        }
        private static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int index=vh.currentVertCount;
            UIVertex vert=UIVertex.simpleVert;
            vert.color=color;
            vert.position=a;vh.AddVert(vert);
            vert.position=b;vh.AddVert(vert);
            vert.position=c;vh.AddVert(vert);
            vert.position=d;vh.AddVert(vert);
            vh.AddTriangle(index,index+1,index+2);
            vh.AddTriangle(index,index+2,index+3);
        }
    }
}
