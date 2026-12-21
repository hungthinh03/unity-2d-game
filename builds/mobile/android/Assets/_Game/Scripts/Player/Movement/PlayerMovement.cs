using NordicPlatformer.Data;
using NordicPlatformer.Combat;
using NordicPlatformer.Input;
using NordicPlatformer.World.Platforms;
using UnityEngine;

namespace NordicPlatformer.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(PlayerInputReader))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerConfig config;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private LayerMask groundMask;
        private Rigidbody2D body;
        private CapsuleCollider2D capsule;
        private PlayerInputReader input;
        private PlayerAttack attack;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private float groundedAt = float.NegativeInfinity;
        private float ignoreGroundUntil;
        private bool jumpConsumed;
        private float launchControlUntil;
        private float launchHorizontal;
        public bool Diving { get; private set; }
        private float diveImpactUntil;
        public bool DiveImpact => Diving || Time.time < diveImpactUntil;
        public bool ExternalControl { get; private set; }
        public int WallDirection { get; private set; }
        public bool RopeAttached { get; private set; }
        public Vector2 RopeHand { get; private set; }
        public float RopeClimbSpeed { get; private set; }
        public float RopeAngle { get; private set; }
        public float WallJumpFacing { get; private set; }
        private float wallJumpUntil;
        public bool WallJumping => !Grounded && Time.time < wallJumpUntil;
        public bool Grounded { get; private set; }
        private Collider2D supportCollider;
        public Collider2D GroundCollider => Grounded && !ExternalControl ? supportCollider : null;
        public Rigidbody2D GroundBody => GroundCollider ? supportCollider.attachedRigidbody : null;
        private Object cartSource;
        private float cartPoseAt = float.NegativeInfinity;
        public bool CartEngaged => cartSource != null && Grounded && !ExternalControl && Time.time - cartPoseAt <= Time.fixedDeltaTime * 2.5f;
        public bool CartPulling { get; private set; }
        public float CartSpeed { get; private set; }
        public float CartFacing { get; private set; }
        public Vector2 CartHand { get; private set; }
        public float FacingDirection { get; private set; } = 1f;
        public PlayerConfig Config => config;
        public float SurfaceAccelerationMultiplier { get; set; } = 1f;
        public float SurfaceDecelerationMultiplier { get; set; } = 1f;
        public float SurfaceWindVelocity { get; set; }
        public LayerMask GroundMask => groundMask;
        public Rigidbody2D Body => body;
        public event System.Action Jumped;
        private void Awake() { body = GetComponent<Rigidbody2D>(); body.sleepMode = RigidbodySleepMode2D.NeverSleep; capsule = GetComponent<CapsuleCollider2D>(); input = GetComponent<PlayerInputReader>(); attack = GetComponent<PlayerAttack>(); }
        private void FixedUpdate()
        {
            if (config == null) return;
            if (ExternalControl) return;
            var velocity = body.linearVelocity;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false };
            Grounded = false;
            supportCollider = null;
            if (Time.time >= ignoreGroundUntil)
            {
                int count = capsule.Cast(Vector2.down, filter, hits, .07f);
                for (int i = 0; i < count; i++)
                {
                    var hit = hits[i];
                    if (hit.normal.y < .65f || hit.collider == capsule || hit.point.y >= capsule.bounds.center.y - capsule.bounds.extents.y * .5f)
                        continue;
                    var platform = hit.collider.GetComponentInParent<MovingPlatform2D>();
                    var mapPlatform = hit.collider.GetComponentInParent<NordicPlatformer.World.Map1.Map1Mover>();
                    var controlledPlatform = hit.collider.GetComponentInParent<NordicPlatformer.World.Mechanisms.LatchedPlatform2D>();
                    Vector2 supportVelocity = controlledPlatform != null ? controlledPlatform.Velocity : mapPlatform != null ? mapPlatform.Velocity : platform != null ? platform.Velocity :
                        hit.rigidbody != null ? hit.rigidbody.GetPointVelocity(hit.point) : Vector2.zero;
                    // Running uphill or riding a lift can raise the feet while they stay in contact.
                    if (Vector2.Dot(velocity - supportVelocity, hit.normal) <= .15f)
                    {
                        Grounded = true;
                        supportCollider = hit.collider;
                        break;
                    }
                }
            }
            if (Grounded) { groundedAt = Time.time; jumpConsumed = false; }
            float target = input.Horizontal * config.moveSpeed + SurfaceWindVelocity;
            float controlRate = Mathf.Abs(input.Horizontal) > .01f
                ? config.acceleration * Mathf.Clamp(SurfaceAccelerationMultiplier, .02f, 2f)
                : config.deceleration * Mathf.Clamp(SurfaceDecelerationMultiplier, .02f, 2f);
            velocity.x = Mathf.MoveTowards(velocity.x, target, controlRate * Time.fixedDeltaTime);
            if (Time.time < launchControlUntil) velocity.x = launchHorizontal;
            WallDirection = 0;
            if (config.advancedTraversal && !Grounded)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int count = capsule.Cast(Vector2.right * side, filter, hits, .12f);
                    for (int i = 0; i < count; i++)
                        if (Mathf.Abs(hits[i].normal.x) > .8f && hits[i].collider != capsule) { WallDirection = side; break; }
                    if (WallDirection != 0) break;
                }
                if (WallDirection != 0 && velocity.y < 0 && input.Horizontal * WallDirection > .05f && !Diving)
                    velocity.y = Mathf.Max(velocity.y, -config.wallSlideSpeed - Physics2D.gravity.y * body.gravityScale * Time.fixedDeltaTime);
                if (WallDirection != 0 && input.HasBufferedJump(config.jumpBuffer) && Time.time >= launchControlUntil)
                {
                    velocity = new Vector2(-WallDirection * config.wallJumpHorizontal, config.wallJumpVelocity);
                    WallJumpFacing = -WallDirection; wallJumpUntil = Time.time + .24f;
                    launchHorizontal = velocity.x; launchControlUntil = Time.time + .20f;
                    input.ConsumeJump(); jumpConsumed = true; Diving = false;
                    Jumped?.Invoke();
                }
                if (input.ConsumeDive() && WallDirection == 0) { Diving = true; launchControlUntil = 0; }
                if (Diving) { velocity.x = 0; velocity.y = -config.diveSpeed - Physics2D.gravity.y * body.gravityScale * Time.fixedDeltaTime; }
            }
            else { input.ConsumeDive(); if (Diving) diveImpactUntil = Time.time + .12f; Diving = false; }
            bool released = input.ConsumeRelease();
            if (input.HasBufferedJump(config.jumpBuffer) && !jumpConsumed && Time.time - groundedAt <= config.coyoteTime)
            {
                velocity.y = config.jumpVelocity;
                // A buffered tap released before landing still produces a short jump.
                if (!input.JumpHeld) velocity.y *= config.earlyReleaseMultiplier;
                released = false;
                input.ConsumeJump(); jumpConsumed = true; Grounded = false;
                groundedAt = float.NegativeInfinity; ignoreGroundUntil = Time.time + .10f;
                Jumped?.Invoke();
            }
            if (released && velocity.y > 0) velocity.y *= config.earlyReleaseMultiplier;
            velocity.y = Mathf.Max(velocity.y, -config.maxFallSpeed);
            body.linearVelocity = velocity;
            if (Mathf.Abs(input.Horizontal) > .01f) FacingDirection = Mathf.Sign(input.Horizontal);
            if (visual != null) visual.flipX = (attack != null && attack.IsAttacking ? attack.StrikeFacing : FacingDirection) < 0;
        }
        public void ResetMotion()
        {
            ClearCartPose();
            SurfaceAccelerationMultiplier = SurfaceDecelerationMultiplier = 1f;
            SurfaceWindVelocity = 0;
            ExternalControl = Diving = RopeAttached = false; RopeClimbSpeed = 0; wallJumpUntil = launchControlUntil = diveImpactUntil = 0; WallDirection = 0;
            body.linearVelocity = Vector2.zero; body.angularVelocity = 0;
            groundedAt = float.NegativeInfinity; jumpConsumed = false; Grounded = false;
            ignoreGroundUntil = Time.time + .04f; input.ClearPending();
        }
        public void Launch(Vector2 velocity, float horizontalLock = 0)
        {
            ApplyLaunch(velocity, horizontalLock);
            Jumped?.Invoke();
        }
        public void Recoil()
        {
            ApplyLaunch(new Vector2(-FacingDirection * 4.4f, 5.2f), .16f);
        }
        private void ApplyLaunch(Vector2 velocity, float horizontalLock)
        {
            ClearCartPose();
            ExternalControl = Diving = RopeAttached = false; RopeClimbSpeed = 0; wallJumpUntil = diveImpactUntil = 0; Grounded = false; jumpConsumed = true;
            groundedAt = float.NegativeInfinity; ignoreGroundUntil = Time.time + .15f;
            launchHorizontal = velocity.x; launchControlUntil = Time.time + horizontalLock;
            input.ConsumeJump(); input.ConsumeRelease(); body.linearVelocity = velocity;
        }
        public void SetExternalControl(bool value) { ExternalControl = value; Diving = false; if(!value) { RopeAttached = false; RopeClimbSpeed = 0; } }
        public void SetRopePose(Vector2 hand,float climbSpeed,float angle)
        { RopeAttached = true; RopeHand = hand; RopeClimbSpeed = climbSpeed; RopeAngle = angle; }
        public void SetCartPose(Object source, Vector2 hand, float speed, bool pulling, float facing)
        { cartSource=source; cartPoseAt=Time.time; CartHand=hand; CartSpeed=Mathf.Abs(speed); CartPulling=pulling; CartFacing=facing; }
        public void ClearCartPose(Object source = null)
        { if(source!=null && cartSource!=source)return; cartSource=null; cartPoseAt=float.NegativeInfinity; CartSpeed=0; }
    }
}
