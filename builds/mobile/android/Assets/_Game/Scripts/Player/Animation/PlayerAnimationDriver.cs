using NordicPlatformer.Combat;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.Player
{
    // Append states: existing controller enum values and combat transitions stay stable.
    public enum HeroMotion { Idle, Run, Jump, Fall, Land, Attack, Hurt, RopeHang, ClimbUp, ClimbDown, WallGrip, WallSlide, WallJump, PushCart, PullCart }

    [DefaultExecutionOrder(50), RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerAnimationDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Sprite[] climbSprites, wallSprites;
        [SerializeField] private Vector2[] climbHands, wallHands;
        [SerializeField] private Sprite[] cartSprites;
        [SerializeField] private Vector2[] cartHands;
        public const float HurtDuration = .4f;
        private static readonly int MotionId = Animator.StringToHash("Motion");
        private static readonly int RunRateId = Animator.StringToHash("RunRate");
        private static readonly int ComboStepId = Animator.StringToHash("ComboStep");
        private static readonly int AttackRateId = Animator.StringToHash("AttackRate");
        private static readonly int ClimbRateId = Animator.StringToHash("ClimbRate");
        private static readonly int CartRateId = Animator.StringToHash("CartRate");
        private SpriteRenderer visual;
        private PlayerMovement movement;
        private PlayerAttack attack;
        private RespawnController respawn;
        private Health health;
        private bool wasGrounded;
        private float fallingSpeed, airborneAt, landUntil, hurtUntil;
        private int respawnCount;
        private bool traversalReady;
        private bool cartReady;
        private Vector3 visualRest;
        private float wallAt;
        private int lastWall;
        public HeroMotion CurrentMotion { get; private set; }
        public Animator Animator => animator;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            attack = GetComponent<PlayerAttack>();
            respawn = GetComponent<RespawnController>();
            health = GetComponent<Health>();
            if (animator != null) visual = animator.GetComponent<SpriteRenderer>();
            traversalReady = animator != null && animator.HasState(0, Animator.StringToHash("ClimbUp"));
            cartReady = animator != null && animator.HasState(0, Animator.StringToHash("PushCart"));
            if(visual != null) visualRest=visual.transform.localPosition;
        }

        private void OnEnable()
        {
            if (attack != null) attack.AttackStarted += OnAttack;
            if (health != null) { health.Damaged += OnHurt; health.Restored += ClearReactions; }
            ClearReactions();
            wasGrounded = false;
            fallingSpeed = 0;
            airborneAt = Time.time;
            respawnCount = respawn != null ? respawn.RespawnCount : 0;
        }

        private void OnDisable()
        {
            if (attack != null) attack.AttackStarted -= OnAttack;
            if (health != null) { health.Damaged -= OnHurt; health.Restored -= ClearReactions; }
            ClearReactions();
        }

        private void ClearReactions() => hurtUntil = landUntil = 0;

        private void OnHurt()
        {
            hurtUntil = Time.time + HurtDuration;
            landUntil = 0;
            CurrentMotion = HeroMotion.Hurt;
            if (animator == null) return;
            animator.SetInteger(MotionId, (int)HeroMotion.Hurt);
            animator.Play("Hurt", 0, 0);
        }

        private void OnAttack()
        {
            if (Time.time < hurtUntil) return;
            CurrentMotion = HeroMotion.Attack;
            if (animator == null) return;
            animator.SetInteger(MotionId, (int)HeroMotion.Attack);
            animator.SetInteger(ComboStepId, attack.ComboStep);
            animator.SetFloat(AttackRateId, attack.AnimationRate);
            animator.Play(attack.ComboStep == 1 ? "Attack" : "Attack" + attack.ComboStep, 0, 0);
        }

        private void Update()
        {
            if (animator == null || movement.Body == null || Time.timeScale == 0) return;
            if (respawn != null && respawn.RespawnCount != respawnCount)
            {
                respawnCount = respawn.RespawnCount;
                ClearReactions();
                wasGrounded = false;
                fallingSpeed = 0;
                airborneAt = Time.time;
            }

            var velocity = movement.Body.linearVelocity;
            bool grounded = movement.Grounded && !movement.ExternalControl;
            bool wall = traversalReady && !grounded && !movement.ExternalControl && movement.WallDirection != 0 &&
                GetComponent<NordicPlatformer.Input.PlayerInputReader>().Horizontal * movement.WallDirection > .05f && velocity.y <= .15f;
            int wallSide=wall?movement.WallDirection:0;
            if(wallSide!=lastWall) { wallAt=Time.time; lastWall=wallSide; }
            if (wasGrounded && !grounded) { airborneAt = Time.time; fallingSpeed = 0; }
            if (!grounded) fallingSpeed = Mathf.Min(fallingSpeed, velocity.y);
            // Collision can zero vertical velocity one physics tick before Grounded updates.
            if (!wasGrounded && grounded && fallingSpeed < -.5f && Time.time - airborneAt > .1f)
                landUntil = Time.time + .14f;

            if (Time.time < hurtUntil) CurrentMotion = HeroMotion.Hurt;
            else if(traversalReady && movement.RopeAttached) CurrentMotion = Mathf.Abs(movement.RopeClimbSpeed)<.05f ? HeroMotion.RopeHang : movement.RopeClimbSpeed>0 ? HeroMotion.ClimbUp : HeroMotion.ClimbDown;
            else if (attack != null && attack.IsAttacking) CurrentMotion = HeroMotion.Attack;
            else if(cartReady && movement.CartEngaged) CurrentMotion=movement.CartPulling?HeroMotion.PullCart:HeroMotion.PushCart;
            else if(traversalReady && movement.WallJumping) CurrentMotion = HeroMotion.WallJump;
            else if(wall) CurrentMotion = Time.time-wallAt<.12f ? HeroMotion.WallGrip : HeroMotion.WallSlide;
            else if (!grounded) CurrentMotion = velocity.y > .15f ? HeroMotion.Jump : HeroMotion.Fall;
            else if (Mathf.Abs(velocity.x) > .1f) CurrentMotion = HeroMotion.Run;
            else if (Time.time < landUntil) CurrentMotion = HeroMotion.Land;
            else CurrentMotion = HeroMotion.Idle;

            animator.SetInteger(MotionId, (int)CurrentMotion);
            float fullSpeed = movement.Config != null ? movement.Config.moveSpeed : 6f;
            animator.SetFloat(RunRateId, Mathf.Clamp(Mathf.Abs(velocity.x) / Mathf.Max(.1f, fullSpeed), .6f, 1.25f));
            if(traversalReady) animator.SetFloat(ClimbRateId,Mathf.Clamp(Mathf.Abs(movement.RopeClimbSpeed)/2,.1f,2));
            if(cartReady) animator.SetFloat(CartRateId,Mathf.Clamp(movement.CartSpeed/3,0,2));
            wasGrounded = grounded;
        }

        private void LateUpdate()
        {
            // Turning during a punch must not flip its pose away from the captured hit direction.
            if (visual == null || movement == null || Time.timeScale==0) return;
            bool cart=CurrentMotion==HeroMotion.PushCart||CurrentMotion==HeroMotion.PullCart;
            float facing=cart?movement.CartFacing:CurrentMotion==HeroMotion.WallJump?movement.WallJumpFacing:
                CurrentMotion==HeroMotion.WallGrip||CurrentMotion==HeroMotion.WallSlide?movement.WallDirection:
                CurrentMotion==HeroMotion.Attack && attack!=null ? attack.StrikeFacing : movement.FacingDirection;
            // WallJump source frames face left; every other source faces right.
            visual.flipX = CurrentMotion==HeroMotion.WallJump ? facing>0 : facing<0;
            Vector3 target=visualRest;Quaternion rotation=Quaternion.identity;
            bool climbing=CurrentMotion==HeroMotion.RopeHang||CurrentMotion==HeroMotion.ClimbUp||CurrentMotion==HeroMotion.ClimbDown;
            if(traversalReady && climbing && TryAnchor(climbSprites,climbHands,out Vector2 hand))
            {
                if(visual.flipX)hand.x=-hand.x;
                rotation=Quaternion.Euler(0,0,Mathf.Clamp(movement.RopeAngle*Mathf.Rad2Deg,-18,18));
                target=transform.InverseTransformPoint(movement.RopeHand)-rotation*(Vector3)hand;
            }
            else if(traversalReady && (CurrentMotion==HeroMotion.WallGrip||CurrentMotion==HeroMotion.WallSlide) && TryAnchor(wallSprites,wallHands,out hand))
            {
                if(visual.flipX)hand.x=-hand.x;
                target.x=movement.WallDirection*GetComponent<CapsuleCollider2D>().size.x*.5f-hand.x;
            }
            else if(cart && TryAnchor(cartSprites,cartHands,out hand))
            {
                if(visual.flipX)hand.x=-hand.x;
                target.x=transform.InverseTransformPoint(movement.CartHand).x-hand.x;
            }
            // Contact poses pin the hands; release blends back to the ordinary feet pivot.
            visual.transform.localPosition=climbing||wallSidePose()||cart?target:Vector3.Lerp(visual.transform.localPosition,target,1-Mathf.Exp(-25*Time.deltaTime));
            visual.transform.localRotation=climbing?rotation:Quaternion.Slerp(visual.transform.localRotation,rotation,1-Mathf.Exp(-25*Time.deltaTime));
        }
        private bool wallSidePose()=>CurrentMotion==HeroMotion.WallGrip||CurrentMotion==HeroMotion.WallSlide;
        private bool TryAnchor(Sprite[] sprites,Vector2[] points,out Vector2 point)
        {
            point=Vector2.zero;if(sprites==null||points==null)return false;
            for(int i=0;i<Mathf.Min(sprites.Length,points.Length);i++)if(sprites[i]==visual.sprite){point=points[i];return true;}
            return false;
        }
    }
}
