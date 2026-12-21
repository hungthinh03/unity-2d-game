using NordicPlatformer.Player;
using NordicPlatformer.Input;
using NordicPlatformer.World.Puzzles;
using NordicPlatformer.Combat;
using UnityEngine;

namespace NordicPlatformer.World.Midgard
{
    [DefaultExecutionOrder(10), RequireComponent(typeof(Rigidbody2D))]
    public sealed class MidgardRailCart : MonoBehaviour
    {
        public PlayerMovement player;
        public float minX = 153, maxX = 166, switchX = 165, speed = 3;
        public RuneDoor door;
        public SpriteRenderer plate;
        public bool Activated { get; private set; }
        private Rigidbody2D body;
        private Vector2 origin;
        private Collider2D cartCollider;
        private void Awake() { body = GetComponent<Rigidbody2D>(); cartCollider=GetComponent<Collider2D>(); origin = body.position; }
        private void OnEnable() { if (player != null) player.GetComponent<NordicPlatformer.World.Checkpoints.RespawnController>().Respawned += ResetRoute; }
        private void OnDisable() { if (player != null) { player.ClearCartPose(this); player.GetComponent<NordicPlatformer.World.Checkpoints.RespawnController>().Respawned -= ResetRoute; } }
        public void ResetRoute() { if(player!=null)player.ClearCartPose(this); if (body != null) { body.position = origin; body.linearVelocity = Vector2.zero; } Activated = false; if (door != null) door.SetOpen(false); }
        private void FixedUpdate()
        {
            if (player == null || Time.timeScale <= 0) return;
            player.ClearCartPose(this);
            if(!player.enabled || !player.Grounded || player.ExternalControl || player.Body.linearVelocity.y>.15f) return;
            var input = player.GetComponent<PlayerInputReader>();
            if (!input.GameplayEnabled) return;
            var attack=player.GetComponent<PlayerAttack>();
            var driver=player.GetComponent<PlayerAnimationDriver>();
            if((attack!=null && attack.IsAttacking)||(driver!=null && driver.CurrentMotion==HeroMotion.Hurt))return;
            Vector2 gap = player.Body.position - body.position;
            float half=cartCollider!=null?cartCollider.bounds.extents.x:1.1f;
            float contact=half+player.GetComponent<CapsuleCollider2D>().bounds.extents.x+.22f;
            bool nearby=Mathf.Abs(gap.x)<contact && Mathf.Abs(gap.x)>half && Mathf.Abs(gap.y)<.85f;
            bool pushing = nearby && input.Horizontal * gap.x < -.01f;
            bool pulling = nearby && input.InteractHeld;
            if (pushing || pulling)
            {
                float next=Mathf.Clamp(body.position.x+input.Horizontal*speed*Time.fixedDeltaTime,minX,maxX);
                float velocity=(next-body.position.x)/Time.fixedDeltaTime;
                body.MovePosition(new Vector2(next,body.position.y));
                // Keep the feet and the cart travelling together; jump/attack releases immediately.
                var v=player.Body.linearVelocity;v.x=velocity;player.Body.linearVelocity=v;
                float face=-Mathf.Sign(gap.x);
                player.SetCartPose(this,new Vector2(body.position.x-face*half,player.Body.position.y),velocity,input.Horizontal*gap.x>.01f,face);
            }
            if (!Activated && Mathf.Abs(body.position.x - switchX) < .65f)
            {
                Activated = true; if (door != null) door.SetOpen(true);
                if (plate != null) plate.color = new Color(.2f, 1, .8f);
            }
        }
    }
}
