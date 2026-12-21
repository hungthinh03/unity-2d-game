using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>Small, non-interactive painted-island overlays, in source-art coordinates.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorldMapIslandEffects : MaskableGraphic
    {
        public Image islandArt;
        [Range(0,1)] public float waterStrength=.75f;
        [Range(0,1)] public float stormStrength=.65f;
        [Range(0,1)] public float fireflyStrength=.9f;
        [Range(0,40)] public int fireflyCount=24;
        [Min(.1f)] public float waterSpeed=1;
        [Min(4)] public float stormInterval=9;
        public float StormFlash { get; private set; }
        public float SampleTime { get; private set; }
        private bool reducedMotion;
        private Rect artRect;
        private float artScale;

        protected override void OnEnable()
        {
            base.OnEnable();raycastTarget=false;
            ApplyPose(0,true);
        }
        private void Update() => ApplyPose(Time.unscaledTime,WorldMapUI.ReducedMotion);
        public void ApplyPose(float time,bool reduced)
        {
            float next=reduced?0:Mathf.Max(0,time);
            if(SampleTime==next && reducedMotion==reduced)return;
            SampleTime=next;reducedMotion=reduced;
            // Slow illumination of the storm only; no whole-screen flash.
            float storm=Mathf.Repeat(next+1.5f,Mathf.Max(4,stormInterval));
            StormFlash=reduced?0:Mathf.Sin(Mathf.Clamp01(storm/.85f)*Mathf.PI)*stormStrength;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(islandArt==null || islandArt.sprite==null)return;
            artRect=rectTransform.rect;
            if(islandArt.preserveAspect)
            {
                float aspect=islandArt.sprite.rect.width/islandArt.sprite.rect.height;
                if(artRect.width/artRect.height>aspect)
                {
                    float width=artRect.height*aspect;artRect.x+=(artRect.width-width)*.5f;artRect.width=width;
                }
                else
                {
                    float height=artRect.width/aspect;artRect.y+=(artRect.height-height)*.5f;artRect.height=height;
                }
            }
            artScale=artRect.height/887f;
            Waterfall(vh,new Vector2(155,475),new Vector2(170,728),14,0);
            Waterfall(vh,new Vector2(184,514),new Vector2(218,774),19,1.9f);
            Fireflies(vh);
            if(!reducedMotion && StormFlash>.001f)Storm(vh);
        }
        // Source pixels measured from the top left of the 952 x 887 island slice.
        private Vector2 Point(Vector2 pixel) => new Vector2(artRect.xMin+pixel.x/952f*artRect.width,artRect.yMax-pixel.y/887f*artRect.height);
        private void Waterfall(VertexHelper vh,Vector2 top,Vector2 bottom,float spread,float seed)
        {
            float t=SampleTime*waterSpeed;
            for(int lane=0;lane<7;lane++)
            {
                float offset=(lane-3)*spread/7;
                // Every packet fades at the lip and bottom, so the loop has no visible reset.
                for(int packet=0;packet<3;packet++)
                {
                    float start=Mathf.Repeat(t*(.30f+lane*.017f)+packet/3f+lane*.071f+seed,1);
                    const int segments=7;
                    for(int j=0;j<segments;j++)
                    {
                        float u=start+j*.013f,v=u+.013f;
                        if(v>1)break;
                        float envelope=Mathf.Sin((j+.5f)/segments*Mathf.PI)*Mathf.Sin(v*Mathf.PI);
                        Vector2 a=Vector2.Lerp(top,bottom,u),b=Vector2.Lerp(top,bottom,v);
                        a.x+=offset+Mathf.Sin(u*16+t*2+lane)*1.3f;
                        b.x+=offset+Mathf.Sin(v*16+t*2+lane)*1.3f;
                        Line(vh,Point(a),Point(b),(.65f+lane%3*.45f)*artScale,
                            new Color(.66f,.96f,1,envelope*waterStrength*(reducedMotion?.18f:.60f)));
                    }
                }
            }
            for(int i=0;i<9;i++)
            {
                float u=Mathf.Repeat(t*.42f+i*.117f+seed,1);
                float side=Mathf.Sin(i*3.91f);
                Vector2 p=bottom+new Vector2(side*(5+u*spread*1.8f),u*14-8);
                float a=Mathf.Sin(u*Mathf.PI)*waterStrength*(reducedMotion?.04f:.17f);
                Glow(vh,Point(p),new Vector2(7+u*14,2+u*5)*artScale,new Color(.65f,.91f,1,a));
            }
        }
        private void Fireflies(VertexHelper vh)
        {
            for(int i=0;i<Mathf.Clamp(fireflyCount,0,40);i++)
            {
                float a=Hash(i*3+7),b=Hash(i*5+19),phase=Hash(i+51)*Mathf.PI*2;
                float t=SampleTime*(.45f+a*.35f);
                Vector2 pixel=new Vector2(Mathf.Lerp(370,654,a),Mathf.Lerp(282,488,b));
                pixel+=new Vector2(Mathf.Sin(t+phase)*14,Mathf.Sin(t*.67f+phase)*10);
                float light=reducedMotion?.22f:Mathf.Pow(.5f+.5f*Mathf.Sin(t*1.8f+phase),2);
                float strength=light*fireflyStrength;
                Vector2 p=Point(pixel);
                Glow(vh,p,Vector2.one*(5+2*a)*artScale,new Color(.76f,1,.24f,strength*.26f));
                Glow(vh,p,Vector2.one*(1.3f+a*.65f)*artScale,new Color(1,1,.64f,strength));
            }
        }
        private void Storm(VertexHelper vh)
        {
            Glow(vh,Point(new Vector2(716,103)),new Vector2(140,67)*artScale,new Color(.68f,.34f,1,StormFlash*.18f));
            Bolt(vh,new Vector2(750,66),new Vector2(782,218),3);
            Bolt(vh,new Vector2(680,110),new Vector2(631,243),9);
            Bolt(vh,new Vector2(721,148),new Vector2(705,278),13);
        }
        private void Bolt(VertexHelper vh,Vector2 start,Vector2 end,int seed)
        {
            Vector2 previous=Point(start);
            for(int i=1;i<=9;i++)
            {
                float u=i/9f;
                Vector2 pixel=Vector2.Lerp(start,end,u);
                if(i<9)pixel.x+=(Hash(seed+i)*2-1)*14;
                Vector2 next=Point(pixel);
                Line(vh,previous,next,5*artScale,new Color(.65f,.26f,1,StormFlash*.16f));
                Line(vh,previous,next,1.2f*artScale,new Color(.91f,.82f,1,StormFlash*.72f));
                if(i==4)
                    Line(vh,next,Point(pixel+new Vector2(19,21)),.8f*artScale,new Color(.85f,.68f,1,StormFlash*.4f));
                previous=next;
            }
        }
        private static float Hash(int seed) => Mathf.Repeat(Mathf.Sin(seed*127.1f+31.7f)*43758.5453f,1);
        private static void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color tint)
        {
            Vector2 d=(b-a).normalized,n=new Vector2(-d.y,d.x)*width*.5f;
            int k=vh.currentVertCount;
            vh.AddVert(a-n,tint,Vector2.zero);vh.AddVert(a+n,tint,Vector2.zero);
            vh.AddVert(b+n,tint,Vector2.zero);vh.AddVert(b-n,tint,Vector2.zero);
            vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
        }
        private static void Glow(VertexHelper vh,Vector2 center,Vector2 radius,Color tint)
        {
            const int sides=12;int k=vh.currentVertCount;
            vh.AddVert(center,tint,Vector2.zero);Color edge=tint;edge.a=0;
            for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2/sides;
                vh.AddVert(center+new Vector2(Mathf.Cos(a)*radius.x,Mathf.Sin(a)*radius.y),edge,Vector2.zero);
            }
            for(int i=0;i<sides;i++)vh.AddTriangle(k,k+1+i,k+1+(i+1)%sides);
        }
    }
}
