using System.Linq;
using NordicPlatformer.Input;
using NordicPlatformer.Items;
using NordicPlatformer.Combat;
using UnityEngine;
namespace NordicPlatformer.Player
{
    [DefaultExecutionOrder(200),DisallowMultipleComponent]
    public sealed class PlayerVisualJuice : MonoBehaviour
    {
        public Transform visual; public Font font; public Sprite mote;
        PlayerMovement movement; PlayerAnimationDriver driver; PlayerInputReader input;
        Vector3 rest; bool grounded; float jumped=-100,landed=-100,idle,emoteUntil,nextContext; string expression;
        TextMesh bubble; SpriteRenderer[] particles; Vector2[] velocities; float burstAt=-100; LineRenderer ring;Transform particleRoot;Health health;
        void Awake()
        {
            movement=GetComponent<PlayerMovement>();driver=GetComponent<PlayerAnimationDriver>();input=GetComponent<PlayerInputReader>();health=GetComponent<Health>();
            if(visual==null&&driver!=null&&driver.Animator!=null)visual=driver.Animator.transform;
            if(visual!=null)rest=visual.localScale;
            var go=new GameObject("ContextBubbleFX");go.transform.SetParent(transform,false);go.transform.localPosition=new Vector3(0,1.65f);bubble=go.AddComponent<TextMesh>();bubble.font=font;bubble.fontSize=48;bubble.characterSize=.11f;bubble.anchor=TextAnchor.MiddleCenter;bubble.color=new Color(1,.95f,.7f);var mr=go.GetComponent<MeshRenderer>();if(font!=null)mr.sharedMaterial=font.material;mr.sortingLayerName="Effects";mr.sortingOrder=25;
            particles=new SpriteRenderer[12];velocities=new Vector2[12];particleRoot=new GameObject("HeroWorldParticlesFX").transform;
            for(int i=0;i<particles.Length;i++){var p=new GameObject("SporeFX");p.transform.SetParent(particleRoot,false);particles[i]=p.AddComponent<SpriteRenderer>();particles[i].sprite=mote;particles[i].sortingLayerName="Effects";particles[i].enabled=false;}
            ring=new GameObject("ShockwaveFX").AddComponent<LineRenderer>();ring.transform.SetParent(transform,false);ring.positionCount=33;ring.useWorldSpace=true;ring.widthMultiplier=.045f;ring.sharedMaterial=new Material(Shader.Find("Sprites/Default"));ring.sortingLayerName="Effects";ring.enabled=false;
        }
        void OnEnable(){if(movement!=null)movement.Jumped+=Jump;if(health!=null)health.Restored+=ResetFeedback;}
        void OnDisable(){if(movement!=null)movement.Jumped-=Jump;if(health!=null)health.Restored-=ResetFeedback;ResetFeedback();if(visual!=null)visual.localScale=rest;}
        void OnDestroy(){if(ring!=null)Destroy(ring.sharedMaterial);if(particleRoot!=null)Destroy(particleRoot.gameObject);}
        void ResetFeedback(){jumped=landed=burstAt=-100;idle=emoteUntil=0;grounded=false;if(bubble!=null)bubble.text="";if(particles!=null)foreach(var p in particles)if(p!=null)p.enabled=false;if(ring!=null)ring.enabled=false;}
        void Jump(){jumped=Time.time;idle=0;Burst(false);}
        public void ShowGift()=>ShowContext("♥",2);
        public void ShowContext(string value,float seconds=1.4f){expression=value;emoteUntil=Time.time+seconds;}
        public void Burst(bool super)
        {
            if(particles==null)return;burstAt=Time.time;
            Vector3 feet=transform.position+Vector3.down*.7f;
            for(int i=0;i<particles.Length;i++){var p=particles[i];p.enabled=true;p.transform.position=feet;p.transform.localScale=Vector3.one*(super?.09f:.055f);velocities[i]=new Vector2((i-5.5f)*.35f,1+Mathf.Sin(i*2.3f)*.5f)*(super?1.8f:1);p.color=super?new Color(.8f,.6f,1):new Color(.7f,.9f,.45f);}
            ring.enabled=super;ring.transform.position=feet;
            if(super)Camera.main?.GetComponent<NordicPlatformer.CameraSystem.CameraFollow2D>()?.Impulse(.07f,.18f);
        }
        void LateUpdate()
        {
            if(visual==null||movement.Body==null||Time.timeScale<=0)return;
            if(!grounded&&movement.Grounded){landed=Time.time;Burst(false);}grounded=movement.Grounded;
            bool quiet=grounded&&input.GameplayEnabled&&Mathf.Abs(input.Horizontal)<.01f&&Mathf.Abs(movement.Body.linearVelocity.x)<.1f&&!input.InteractHeld&&!movement.CartEngaged&&(driver==null||driver.CurrentMotion==HeroMotion.Idle);
            idle=quiet?idle+Time.deltaTime:0;Vector2 s=Vector2.one;
            float j=Time.time-jumped,l=Time.time-landed;
            if(j<.07f)s=new Vector2(1.15f,.85f);else if(j<.22f)s=Vector2.Lerp(new Vector2(.9f,1.12f),Vector2.one,(j-.07f)/.15f);
            else if(l<.08f)s=new Vector2(1.2f,.8f);else if(l<.2f)s=Vector2.Lerp(new Vector2(1.2f,.8f),Vector2.one,(l-.08f)/.12f);
            else if(quiet){s.y+=Mathf.Sin(Time.time*2.6f)*.03f;if(idle>4){s.x+=Mathf.Sin((idle-4)*2)*.035f;s.y+=Mathf.Sin((idle-4)*1.5f)*.035f;if(Time.time>emoteUntil)ShowContext((int)(idle/4)%2==0?"?":"...",2);}}
            bool reaction=driver!=null&&(driver.CurrentMotion==HeroMotion.Hurt||driver.CurrentMotion==HeroMotion.Attack||movement.RopeAttached||movement.CartEngaged);if(reaction)s=Vector2.one;
            if(quiet&&idle>4&&!reaction)
            {
                float cycle=(idle-4)%8;var sr=visual.GetComponent<SpriteRenderer>();
                if(cycle<2){if(sr!=null&&cycle>.3f&&cycle<1.3f)sr.flipX=movement.FacingDirection>0;visual.localRotation=Quaternion.Euler(0,0,Mathf.Sin(cycle*Mathf.PI)*2.5f*movement.FacingDirection);}
                else if(cycle>3&&cycle<4.5f){float stretch=Mathf.Sin((cycle-3)/1.5f*Mathf.PI);s.x*=1-.05f*stretch;s.y*=1+.06f*stretch;}
            }
            visual.localScale=new Vector3(rest.x*s.x,rest.y*s.y,rest.z);
            if(quiet){var feet=(Vector2)transform.position+new Vector2(movement.FacingDirection*.65f,-.65f);if(!Physics2D.Raycast(feet,Vector2.down,.7f,movement.GroundMask)){ShowContext("! ·",.7f);visual.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*12)*4);}}
            if(Time.time>nextContext&&Time.time>emoteUntil){nextContext=Time.time+.5f;var nearby=Physics2D.OverlapCircleAll(transform.position,2.5f);if(nearby.Any(c=>c.GetComponentInParent<NordicPlatformer.Enemies.EnemyHealth>()!=null||c.GetComponent<CoinPickup>()?.IsSecret==true))ShowContext("!",1);}
            bubble.text=Time.time<emoteUntil?expression:"";
            float t=Time.time-burstAt;for(int i=0;i<particles.Length;i++){var p=particles[i];p.enabled=t<.5f;if(p.enabled){p.transform.position+=(Vector3)(velocities[i]*Time.deltaTime);var c=p.color;c.a=1-t/.5f;p.color=c;}}
            if(ring.enabled){ring.enabled=t<.35f;for(int i=0;i<33;i++){float a=i*Mathf.PI/16;ring.SetPosition(i,ring.transform.position+new Vector3(Mathf.Cos(a),Mathf.Sin(a)*.35f)*t*6);}ring.startColor=ring.endColor=new Color(.8f,.6f,1,1-t/.35f);}
        }
    }
}
