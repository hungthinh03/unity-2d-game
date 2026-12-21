using NordicPlatformer.Player;
using NordicPlatformer.Input;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.World.Midgard
{
    [DefaultExecutionOrder(100)]
    public sealed class MidgardRope : MonoBehaviour
    {
        public PlayerMovement player;
        public float length = 5, angle, angularVelocity;
        public LineRenderer line;
        public Transform grip;
        public bool resetOnRespawn;
        public bool verticalClimb;
        public bool idleWind;
        private bool windEnabled;
        public float HangingLength => verticalClimb && initialLength > 0 ? initialLength : length;
        private float initialLength, initialAngle;
        private float gravity, nextGrab;
        public bool Attached { get; private set; }
        public event System.Action<MidgardRope> DirectionalJump;
        public Vector2 Hand => (Vector2)transform.position + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * length;
        private void Awake()
        {
            initialLength=length; initialAngle=angle;
            windEnabled = idleWind && PlayerPrefs.GetInt(NordicPlatformer.UI.WorldMapUI.MotionKey, 0) == 0;
        }
        private void OnEnable() { if (player != null) player.GetComponent<RespawnController>().Respawned += OnRespawn; }
        private void OnDisable() { if (player != null) player.GetComponent<RespawnController>().Respawned -= OnRespawn; Release(false); }
        private void OnRespawn()
        {
            Release(false);
            if(!resetOnRespawn)return;
            length=initialLength;angle=initialAngle;angularVelocity=0;nextGrab=0;
            if(line!=null){line.SetPosition(0,transform.position);line.SetPosition(1,Hand);}
            if(grip!=null)grip.position=Hand;
        }
        private void FixedUpdate()
        {
            if (player == null || Time.timeScale <= 0) return;
            var input = player.GetComponent<PlayerInputReader>();
            if (Attached && (!player.ExternalControl || !player.enabled || !input.GameplayEnabled)) { Release(false); return; }
            if (verticalClimb && !Attached) length = initialLength;
            Vector2 hands = player.Body.position + Vector2.up * .55f;
            float gripLength = verticalClimb ? Mathf.Clamp(transform.position.y - hands.y, .85f, initialLength) : length;
            Vector2 direction = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
            Vector2 grab = (Vector2)transform.position + direction * gripLength;
            if (!Attached && !player.ExternalControl && player.enabled && input.GameplayEnabled && Time.time >= nextGrab &&
                (input.InteractHeld || input.Vertical > .5f) && Vector2.Distance(hands, grab) < 1.25f)
            {
                Attached = true; gravity = player.Body.gravityScale; player.Body.gravityScale = 0;
                length = gripLength;
                angularVelocity = verticalClimb ? 0 : Mathf.Clamp(player.Body.linearVelocity.x / length, -1.8f, 1.8f);
                player.SetExternalControl(true); input.ConsumeJump();
            }
            float drive = Attached && !verticalClimb ? input.Horizontal * 3.8f : 0;
            if (windEnabled && !Attached)
                drive += .13f * Mathf.Sin(Time.fixedTime * .82f + transform.position.x * .21f) / Mathf.Max(1f, length);
            angularVelocity += (-9.81f / length * Mathf.Sin(angle) + drive - angularVelocity * .18f) * Time.fixedDeltaTime;
            angle = Mathf.Clamp(angle + angularVelocity * Time.fixedDeltaTime, -1.1f, 1.1f);
            if (Mathf.Abs(angle) >= 1.1f) angularVelocity *= .7f;
            if (Attached)
            {
                float previousLength=length;
                length = verticalClimb ? Mathf.Clamp(length - input.Vertical * 3.4f * Time.fixedDeltaTime, .85f, initialLength)
                    : Mathf.Clamp(length - input.Vertical * 2 * Time.fixedDeltaTime, 2.5f, 5.5f);
                player.SetRopePose(Hand,(previousLength-length)/Time.fixedDeltaTime,angle);
                player.Body.MovePosition(Hand - Vector2.up * .55f);
                if (input.HasBufferedJump(.15f)) { input.ConsumeJump(); Release(true); }
            }
            if (line != null) { line.SetPosition(0, transform.position); line.SetPosition(1, Hand); }
            if (grip != null) grip.position = Hand;
        }
        public void Release(bool jump)
        {
            if (!Attached) return;
            Attached = false; nextGrab = Time.time + .35f;
            if (player == null) return;
            player.Body.gravityScale = gravity; player.SetExternalControl(false);
            if (jump)
            {
                float direction = player.GetComponent<PlayerInputReader>().Horizontal;
                if (Mathf.Abs(direction) < .1f) direction = Mathf.Sign(angularVelocity);
                player.Launch(new Vector2(direction * 7, 12), .28f);
                if (Mathf.Abs(player.GetComponent<PlayerInputReader>().Horizontal) >= .1f)
                    DirectionalJump?.Invoke(this);
            }
        }
    }
}
