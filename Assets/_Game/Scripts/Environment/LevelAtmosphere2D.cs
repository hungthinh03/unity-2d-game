using UnityEngine;
using NordicPlatformer.World.Midgard;

namespace NordicPlatformer.Environment
{
    [DefaultExecutionOrder(200)]
    public sealed class LevelAtmosphere2D : MonoBehaviour
    {
        public LevelAtmosphereProfile profile;
        public Camera view;
        public Transform player;
        public Sprite quad;
        public Material softMaterial;
        public SpriteRenderer water;
        public MidgardPresentation presentation;
        public NordicPlatformer.World.Map1.Map1AtmosphereTransition transition;
        struct Mote { public SpriteRenderer visual; public float x,y,speed,phase,size; public int kind; }
        Mote[] motes;
        MaterialPropertyBlock waterProperties;
        static readonly int Clock=Shader.PropertyToID("_Clock"),Strength=Shader.PropertyToID("_Strength"),Speed=Shader.PropertyToID("_Speed");
        public int ActiveVisualCount=>motes?.Length??0;
        void Start()
        {
            if(profile==null||quad==null||softMaterial==null){enabled=false;return;}
            if(view==null)view=Camera.main;
            int dust=Mathf.Clamp(profile.dustCount,0,64),flies=Mathf.Clamp(profile.fireflyCount,0,32);
            motes=new Mote[dust+flies+7];var random=new System.Random(1701);
            for(int i=0;i<motes.Length;i++)
            {
                int kind=i<dust?0:i<dust+flies?1:i<motes.Length-3?2:3;
                var go=new GameObject(kind==0?"Dust":kind==1?"Firefly":kind==2?"Mist":"SunRay");go.transform.SetParent(transform,false);
                var sr=go.AddComponent<SpriteRenderer>();sr.sprite=quad;sr.sharedMaterial=softMaterial;
                sr.sortingLayerName=kind==0||kind==1?"Effects":"BackgroundMid";sr.sortingOrder=kind==3?-20:kind==2?-10:20;
                motes[i]=new Mote{visual=sr,kind=kind,x=(float)random.NextDouble(),y=(float)random.NextDouble(),phase=(float)random.NextDouble()*6.28f,speed=.015f+(float)random.NextDouble()*.02f,size=.025f+(float)random.NextDouble()*.035f};
            }
            waterProperties=new MaterialPropertyBlock();
        }
        void LateUpdate()
        {
            if(view==null||motes==null)return;
            bool visible=presentation==null||!presentation.Greybox;
            float t=Time.time,h=view.orthographicSize*2,w=h*view.aspect;
            bool transitioning=transition!=null&&transition.isActiveAndEnabled;
            float cave=transitioning?transition.Blend:profile.CaveBlend(player!=null?player.position.x:view.transform.position.x);
            Vector3 center=view.transform.position;center.z=0;
            foreach(var m in motes)
            {
                var sr=m.visual;sr.enabled=visible;
                float x=Mathf.Repeat(m.x+t*m.speed*.1f-center.x*.006f,1),y=Mathf.Repeat(m.y+t*m.speed*.04f,1);
                Vector3 position=center+new Vector3((x-.5f)*(w+2),(y-.5f)*(h+2),0);
                Color color;Vector2 size;
                float edge=Mathf.SmoothStep(0,1,Mathf.Min(x,1-x)*12)*Mathf.SmoothStep(0,1,Mathf.Min(y,1-y)*12);
                if(m.kind==0){color=profile.dustColor;color.a*=edge*(1-cave*.85f);size=Vector2.one*m.size;}
                else if(m.kind==1){color=profile.fireflyColor;color.a*=edge*(.25f+.75f*cave)*(.3f+.7f*Mathf.Pow(.5f+.5f*Mathf.Sin(t*1.8f+m.phase),2));position.y=center.y+(m.y-.5f)*h*.7f+Mathf.Sin(t*.6f+m.phase)*.35f;size=Vector2.one*(m.size*2);}
                else if(m.kind==2){color=transitioning?transition.MistColor:profile.mistColor;color.a=profile.mistOpacity*(.5f+.5f*cave);position.y=center.y-h*.34f+Mathf.Sin(m.phase+t*.08f)*.8f;size=new Vector2(w*.85f,h*.17f);}
                else{color=new Color(1,.85f,.5f,profile.rayOpacity*(1-cave));position=center+new Vector3((m.x-.5f)*w,h*.25f,0);size=new Vector2(.7f,h*1.5f);sr.transform.localRotation=Quaternion.Euler(0,0,-24);}
                sr.transform.position=position;sr.transform.localScale=new Vector3(size.x/quad.bounds.size.x,size.y/quad.bounds.size.y,1);sr.color=color;
            }
            if(water!=null){water.GetPropertyBlock(waterProperties);waterProperties.SetFloat(Clock,t);waterProperties.SetFloat(Strength,profile.waterDistortion);waterProperties.SetFloat(Speed,profile.waterSpeed);water.SetPropertyBlock(waterProperties);}
        }
    }
}
