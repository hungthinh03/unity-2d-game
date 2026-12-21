using UnityEngine;
using NordicPlatformer.World.Map1;
namespace NordicPlatformer.Environment
{
    [DefaultExecutionOrder(600),RequireComponent(typeof(SpriteRenderer))]
    public sealed class DepthFogLayer : MonoBehaviour
    {
        [SerializeField,Range(0,1)] private float alpha=.25f;
        [SerializeField] private Color daylight=new Color(.74f,.87f,.94f,1);
        [SerializeField] private Map1AtmosphereTransition transition;
        [SerializeField] private Camera view;
        [SerializeField] private bool screenBottom;
        [SerializeField,Range(.03f,.3f)] private float screenHeight=.12f;
        private SpriteRenderer visual;
        public float Alpha { get=>alpha; set=>alpha=Mathf.Clamp01(value); }
        public void Configure(float opacity,Color tint,Map1AtmosphereTransition zone,Camera camera=null,bool bottom=false,float height=.12f)
        {alpha=opacity;daylight=tint;transition=zone;view=camera;screenBottom=bottom;screenHeight=height;}
        private void Awake()=>visual=GetComponent<SpriteRenderer>();
        private void LateUpdate()
        {
            if(visual==null) return;
            Color c=transition==null?daylight:Color.Lerp(daylight,transition.caveMist,transition.Blend);
            c.a=alpha;visual.color=c;
            if(!screenBottom || view==null || visual.sprite==null) return;
            float h=view.orthographicSize*2;
            transform.position=new Vector3(view.transform.position.x,view.transform.position.y-h*.5f+h*screenHeight*.5f,0);
            transform.localScale=new Vector3(h*view.aspect*1.04f/visual.sprite.bounds.size.x,h*screenHeight/visual.sprite.bounds.size.y,1);
        }
    }
}
