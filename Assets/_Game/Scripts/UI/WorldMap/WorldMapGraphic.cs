using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    // Resolution-independent framing, kept separate from the painted world artwork.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorldMapGraphic : MaskableGraphic
    {
        public enum Shape { Sky, Panel, Ring }
        public Shape shape;
        public Color edge = new Color(.65f, .48f, .23f, 1);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (shape == Shape.Sky)
            {
                Color[] colors = { new Color(.025f,.075f,.16f), new Color(.09f,.39f,.53f), new Color(.17f,.55f,.65f), new Color(.035f,.12f,.25f) };
                float[] stops = { 0, .34f, .66f, 1 };
                for (int i=0;i<4;i++)
                {
                    vh.AddVert(new Vector3(r.xMin, Mathf.Lerp(r.yMin,r.yMax,stops[i])), colors[i], Vector2.zero);
                    vh.AddVert(new Vector3(r.xMax, Mathf.Lerp(r.yMin,r.yMax,stops[i])), colors[i], Vector2.one);
                    if (i>0) { int n=i*2; vh.AddTriangle(n-2,n,n+1); vh.AddTriangle(n-2,n+1,n-1); }
                }
                return;
            }
            if (shape == Shape.Ring)
            {
                for (int i=0;i<=64;i++)
                {
                    float a=i*Mathf.PI*2/64;
                    Vector2 v=new Vector2(Mathf.Cos(a)*r.width*.5f,Mathf.Sin(a)*r.height*.5f);
                    vh.AddVert(r.center+v, color, Vector2.zero);
                    vh.AddVert(r.center+v*.87f, color, Vector2.zero);
                    if (i>0) { int n=i*2; vh.AddTriangle(n-2,n,n+1); vh.AddTriangle(n-2,n+1,n-1); }
                }
                return;
            }
            float cut=Mathf.Min(16,r.height*.15f);
            Vector2[] p={new Vector2(r.xMin+cut,r.yMin),new Vector2(r.xMax-cut,r.yMin),new Vector2(r.xMax,r.yMin+cut),new Vector2(r.xMax,r.yMax-cut),new Vector2(r.xMax-cut,r.yMax),new Vector2(r.xMin+cut,r.yMax),new Vector2(r.xMin,r.yMax-cut),new Vector2(r.xMin,r.yMin+cut)};
            vh.AddVert(r.center,color,Vector2.zero);
            for(int i=0;i<8;i++) vh.AddVert(p[i],color,Vector2.zero);
            for(int i=0;i<8;i++) vh.AddTriangle(0,1+i,1+(i+1)%8);
            for(int i=0;i<8;i++)
            {
                Vector2 a=p[i],b=p[(i+1)%8], d=(r.center-(a+b)*.5f).normalized*1.5f;
                int n=vh.currentVertCount;
                vh.AddVert(a,edge,Vector2.zero); vh.AddVert(b,edge,Vector2.zero);
                vh.AddVert(b+d,edge,Vector2.zero); vh.AddVert(a+d,edge,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
