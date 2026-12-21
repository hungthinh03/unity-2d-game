using UnityEngine;
namespace NordicPlatformer.Environment
{
    [DefaultExecutionOrder(650)]
    public sealed class ForegroundReadability : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Renderer player;
        [SerializeField] private SpriteRenderer[] visuals;
        [SerializeField] private Collider2D[] protectedObjects;
        [SerializeField] private EdgeCollider2D[] walkSurfaces;
        [SerializeField,Range(0,.14f)] private float maxScreenArea=.12f;
        [SerializeField,Range(0,1)] private float opacity=.72f;
        [SerializeField,Min(.01f)] private float fadeSeconds=.12f;
        [SerializeField] private bool pinToViewportBottom=true;
        private float[] fades;
        private Vector2[][] surfacePoints;
        public float VisibleAreaFraction { get; private set; }
        public float MaxScreenArea=>maxScreenArea;
        public void Configure(Camera camera,Renderer hero,SpriteRenderer[] sprites,Collider2D[] blockers,EdgeCollider2D[] surfaces,bool pinToBottom=true)
        {view=camera;player=hero;visuals=sprites;protectedObjects=blockers;walkSurfaces=surfaces;pinToViewportBottom=pinToBottom;}
        private void Awake()
        {
            fades=new float[visuals.Length];for(int i=0;i<fades.Length;i++)fades[i]=opacity;
            surfacePoints=new Vector2[walkSurfaces.Length][];
            for(int i=0;i<surfacePoints.Length;i++)surfacePoints[i]=walkSurfaces[i]!=null?walkSurfaces[i].points:null;
        }
        private void LateUpdate()
        {
            if(view==null || visuals==null) return;
            float h=view.orthographicSize*2,w=h*view.aspect,area=0;
            var screen=new Rect(view.transform.position.x-w*.5f,view.transform.position.y-h*.5f,w,h);
            // Each of four props has at most 3% screen-space bounding area, even in narrow views.
            for(int i=0;i<visuals.Length;i++)
            {
                var sr=visuals[i];if(sr==null)continue;
                float limit=w*h*maxScreenArea/Mathf.Max(1,visuals.Length);
                var b=sr.bounds;float scale=Mathf.Min(1,Mathf.Sqrt(limit/Mathf.Max(.001f,b.size.x*b.size.y)));
                if(scale<1)sr.transform.localScale*=scale;
                b=sr.bounds;
                if(pinToViewportBottom)
                {
                    var p=sr.transform.position;p.y+=screen.yMin+b.size.y*.5f-.08f-b.center.y;sr.transform.position=p;
                }
                b=sr.bounds;var rect=new Rect(b.min.x,b.min.y,b.size.x,b.size.y);
                bool visible=rect.Overlaps(screen);bool obscures=false;
                if(visible && player!=null) obscures=Overlap(b,player.bounds,.3f);
                if(visible && protectedObjects!=null)
                    foreach(var c in protectedObjects)if(c!=null && c.enabled && c.gameObject.activeInHierarchy && Overlap(b,c.bounds,.3f)){obscures=true;break;}
                if(visible && walkSurfaces!=null)
                    for(int e=0;e<walkSurfaces.Length;e++)
                    {
                        var edge=walkSurfaces[e];
                        if(edge==null || !edge.enabled || !edge.gameObject.activeInHierarchy || !Overlap(b,edge.bounds,.3f))continue;
                        var points=surfacePoints[e];
                        for(int n=1;n<points.Length;n++)
                        {
                            Vector2 a=edge.transform.TransformPoint(points[n-1]),z=edge.transform.TransformPoint(points[n]);
                            if(Mathf.Max(a.x,z.x)<b.min.x-.3f || Mathf.Min(a.x,z.x)>b.max.x+.3f)continue;
                            if(Mathf.Max(a.y,z.y)>=b.min.y-.3f && Mathf.Min(a.y,z.y)<=b.max.y+.3f){obscures=true;break;}
                        }
                        if(obscures)break;
                    }
                float target=visible&&!obscures?opacity:0;
                // Remove immediately for protected gameplay; fade back in gently after it clears.
                fades[i]=target==0?0:Mathf.MoveTowards(fades[i],target,Time.unscaledDeltaTime/Mathf.Max(.01f,fadeSeconds));
                Color color=sr.color;color.a=fades[i];sr.color=color;
                if(visible&&color.a>.001f)
                    area+=Mathf.Max(0,Mathf.Min(rect.xMax,screen.xMax)-Mathf.Max(rect.xMin,screen.xMin))*Mathf.Max(0,Mathf.Min(rect.yMax,screen.yMax)-Mathf.Max(rect.yMin,screen.yMin));
            }
            VisibleAreaFraction=area/(w*h);
        }
        private static bool Overlap(Bounds a,Bounds b,float margin)
        {return a.min.x-margin<=b.max.x && a.max.x+margin>=b.min.x && a.min.y-margin<=b.max.y && a.max.y+margin>=b.min.y;}
    }
}
