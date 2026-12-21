using NordicPlatformer.World.Midgard;
using UnityEngine;
namespace NordicPlatformer.World.Map1
{
    public sealed class Map1CartGate : MonoBehaviour
    {
        public MidgardRailCart cart; public Collider2D blocker; public Transform visual;
        public MidgardRun run; public string openMessage; public bool Open {get;private set;}
        Vector3 rest; float amount;
        public float OpenAmount => amount;
        public bool hinged;
        public float liftDistance;
        [Range(.85f, 1f)] public float clearanceThreshold = .85f;
        void Awake(){if(visual!=null)rest=visual.localPosition;}
        void Update()
        {
            if(Time.timeScale<=0||cart==null)return;
            bool open=cart.Activated;
            if(open&&!Open&&run!=null&&!run.worldTutorials)run.Notify(openMessage);
            // Keep the path blocked until the art has cleared it. Never close into the hero.
            if(!open && amount > .01f && Occupied()) open=true;
            Open=open;
            amount=Mathf.MoveTowards(amount,open?1:0,Time.deltaTime*2.5f);
            if (visual != null)
            {
                if (hinged) visual.localRotation = Quaternion.Euler(0, 0, 90f * Mathf.SmoothStep(0, 1, amount));
                else visual.localPosition = rest + Vector3.up * (Mathf.Abs(liftDistance) > .001f ? liftDistance : -2f) * amount;
            }
            if(blocker!=null)blocker.enabled=amount<clearanceThreshold;
        }
        bool Occupied()
        {
            if(blocker==null)return false;
            var box=blocker as BoxCollider2D;
            Vector2 center=box!=null?(Vector2)box.transform.TransformPoint(box.offset):(Vector2)blocker.transform.position;
            Vector2 size=box!=null?Vector2.Scale(box.size,box.transform.lossyScale):Vector2.one;
            foreach(var other in Physics2D.OverlapBoxAll(center,size,blocker.transform.eulerAngles.z))
                if(other.GetComponentInParent<NordicPlatformer.Player.PlayerMovement>()!=null)return true;
            return false;
        }
    }
}
