using NordicPlatformer.Combat;
using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.Enemies
{
    public enum CrabState { Idle, BurrowDown, UndergroundMove, Emerge, Chase, Attack, Recover, Dead }

    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth))]
    public sealed class BurrowingCrab : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private SpriteRenderer undergroundVisual;
        [SerializeField] private Collider2D hurtbox;
        [SerializeField] private Sprite[] attackFrames, burrowFrames, emergeFrames, undergroundFrames;
        [SerializeField] private LayerMask groundMask, playerMask;
        [Header("Territory and detection")]
        [SerializeField, Min(.2f)] private float patrolDistance = 3f;
        [SerializeField, Min(1)] private float detectionRange = 6f;
        [SerializeField, Min(.1f)] private float verticalDetection = 2.2f;
        [SerializeField, Min(.1f)] private float undergroundSpeed = 2.1f;
        [SerializeField, Min(.1f)] private float chaseSpeed = 2.7f;
        [SerializeField, Min(.1f)] private float maximumTerrainStep = .32f;
        [Header("Burrow and emerge")]
        [SerializeField, Min(.1f)] private float idleDuration = .85f;
        [SerializeField, Min(.1f)] private float burrowDuration = .6f;
        [SerializeField, Min(.1f)] private float minimumUndergroundTime = .65f;
        [SerializeField, Min(.1f)] private float maximumUndergroundTime = 2.8f;
        [SerializeField, Min(.1f)] private float emergeDuration = .65f;
        [SerializeField, Min(.1f)] private float emergeDistance = 1.25f;
        [Header("Claw attack")]
        [SerializeField, Min(.1f)] private float attackDuration = .72f;
        [SerializeField, Min(.1f)] private float recoveryDuration = .85f;
        [SerializeField] private Vector2 attackOffset = new Vector2(.65f, .6f);
        [SerializeField, Min(.1f)] private float attackRadius = .7f;
        [SerializeField, Range(0, 1)] private float hitStartNormalized = .48f;
        [SerializeField, Range(0, 1)] private float hitEndNormalized = .8f;
        [SerializeField, Min(1)] private int damage = 1;

        private Rigidbody2D body;
        private EnemyHealth health;
        private Health target;
        private ContactFilter2D groundFilter, playerFilter;
        private readonly RaycastHit2D[] surfaceHits = new RaycastHit2D[12];
        private readonly Collider2D[] playerHits = new Collider2D[8];
        private Vector2 home;
        private Vector3 visualOrigin;
        private float elapsed, nextSearchAt, direction = 1, facing = 1, approachSide = -1;
        private bool hitThisAttack, approaching;
        public CrabState State { get; private set; }
        public bool IsUnderground => State == CrabState.UndergroundMove;
        public Health Target => target;
        public float Elapsed => elapsed;
        public float PatrolDistance => patrolDistance;
        public Vector2 Home => home;
        public int AttacksStarted { get; private set; }
        public int HitsLanded { get; private set; }
        public SpriteRenderer Visual => visual;
        public SpriteRenderer DirtVisual => undergroundVisual;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>(); health = GetComponent<EnemyHealth>();
            home = body.position;
            if (visual != null) visualOrigin = visual.transform.localPosition;
            groundFilter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false };
            playerFilter = new ContactFilter2D { useLayerMask = true, layerMask = playerMask, useTriggers = true };
        }

        private void OnEnable() { health.Died += OnDied; Enter(CrabState.Idle); }
        private void Start()
        {
            if (FindSurface(body.position.x, body.position.y, out var floor)) body.position = home = floor;
        }
        private void OnDisable() { if (health != null) health.Died -= OnDied; }
        private void OnDied()
        {
            Enter(CrabState.Dead);
            if (undergroundVisual != null) undergroundVisual.enabled = false;
            enabled = false;
        }

        private bool CanApproach()
        {
            if (target == null || !target.isActiveAndEnabled || target.Current <= 0) return false;
            Vector2 point = target.transform.position;
            if (Mathf.Abs(point.x - body.position.x) > detectionRange || Mathf.Abs(point.y - body.position.y) > verticalDetection ||
                Mathf.Abs(point.x - home.x) > patrolDistance + detectionRange) return false;
            var eye = body.position + Vector2.up * .65f;
            return Physics2D.Raycast(eye, (point - eye).normalized, groundFilter, surfaceHits, Vector2.Distance(eye, point)) == 0;
        }

        private void FixedUpdate()
        {
            if (health.IsDefeated || !body.simulated || Time.timeScale <= 0) return;
            if (target == null && Time.time >= nextSearchAt)
            {
                nextSearchAt = Time.time + .5f;
                var hero = FindFirstObjectByType<PlayerMovement>();
                if (hero != null) target = hero.GetComponent<Health>();
            }
            float previous = elapsed;
            elapsed += Time.fixedDeltaTime;
            switch (State)
            {
                case CrabState.Idle:
                    if (elapsed >= idleDuration || (elapsed >= .25f && CanApproach())) Enter(CrabState.BurrowDown);
                    break;
                case CrabState.BurrowDown:
                    if (elapsed >= burrowDuration) Enter(CrabState.UndergroundMove);
                    break;
                case CrabState.UndergroundMove:
                    MoveUnderground();
                    break;
                case CrabState.Emerge:
                    if (elapsed >= emergeDuration) Enter(CanApproach() ? CrabState.Chase : CrabState.Recover);
                    break;
                case CrabState.Chase:
                    if (!CanApproach() || elapsed >= 1.8f) { Enter(CrabState.Recover); break; }
                    FacePlayer();
                    if (Mathf.Abs(target.transform.position.x - body.position.x) <= emergeDistance &&
                        Mathf.Abs(target.transform.position.y - body.position.y) <= 1.5f)
                        Enter(CrabState.Attack);
                    else if (!StepToward(target.transform.position.x, chaseSpeed, true)) Enter(CrabState.Recover);
                    break;
                case CrabState.Attack:
                    // Test an interval, not one frame: a long physics step cannot skip the swing.
                    if (!hitThisAttack && elapsed >= attackDuration * hitStartNormalized && previous <= attackDuration * hitEndNormalized)
                        TryHitPlayer();
                    if (elapsed >= attackDuration) Enter(CrabState.Recover);
                    break;
                case CrabState.Recover:
                    if (elapsed >= recoveryDuration) Enter(CrabState.BurrowDown);
                    break;
            }
            Animate();
        }

        private void MoveUnderground()
        {
            bool nearby = CanApproach();
            if (nearby && !approaching)
            {
                approaching = true;
                approachSide = body.position.x < target.transform.position.x ? -1 : 1;
            }
            if (elapsed >= maximumUndergroundTime) { Enter(CrabState.Emerge); return; }
            if (nearby)
            {
                // Keep the original side so a moving player cannot make the target oscillate.
                float targetX = Mathf.Clamp(target.transform.position.x + approachSide * emergeDistance,
                    home.x - patrolDistance - detectionRange, home.x + patrolDistance + detectionRange);
                if (Mathf.Abs(targetX - body.position.x) < .08f)
                { if (elapsed >= minimumUndergroundTime) Enter(CrabState.Emerge); }
                else if (!StepToward(targetX, undergroundSpeed, false)) Enter(CrabState.Emerge);
            }
            else
            {
                approaching = false;
                float end = home.x + direction * patrolDistance;
                if (Mathf.Abs(body.position.x - end) < .08f || !StepToward(end, undergroundSpeed, false)) direction *= -1;
            }
        }

        private bool StepToward(float x, float speed, bool aboveGround)
        {
            float nextX = Mathf.MoveTowards(body.position.x, x, speed * Time.fixedDeltaTime);
            float sign = Mathf.Sign(nextX - body.position.x);
            // Probe beyond the body as well: stop before ledges and tall steps.
            if (!FindSurface(nextX, body.position.y, out var next) ||
                !FindSurface(nextX + sign * .42f, body.position.y, out var leading) ||
                Mathf.Abs(next.y - body.position.y) > maximumTerrainStep ||
                Mathf.Abs(leading.y - next.y) > maximumTerrainStep) return false;
            if (aboveGround)
            {
                var start = body.position + Vector2.up * .6f;
                if (Physics2D.Raycast(start, Vector2.right * sign, groundFilter, surfaceHits, .55f) > 0) return false;
            }
            body.MovePosition(next);
            return true;
        }

        private bool FindSurface(float x, float nearY, out Vector2 point)
        {
            int count = Physics2D.Raycast(new Vector2(x, nearY + .65f), Vector2.down, groundFilter, surfaceHits, 2f);
            for (int i = 0; i < count; i++)
            {
                var hit = surfaceHits[i];
                if (hit.normal.y < .65f) continue;
                point = new Vector2(x, hit.point.y + .02f); return true;
            }
            point = default; return false;
        }

        private void Enter(CrabState next)
        {
            State = next; elapsed = 0;
            if (visual != null) { visual.enabled = next != CrabState.UndergroundMove; visual.transform.localPosition = visualOrigin; }
            if (undergroundVisual != null) undergroundVisual.enabled = next == CrabState.UndergroundMove;
            if (hurtbox != null) hurtbox.enabled = next != CrabState.UndergroundMove && next != CrabState.Dead;
            if (next == CrabState.UndergroundMove)
            { approaching = false; approachSide = target != null && body.position.x < target.transform.position.x ? -1 : 1; }
            if (next == CrabState.Emerge || next == CrabState.Chase || next == CrabState.Attack) FacePlayer();
            if (next == CrabState.Attack) { hitThisAttack = false; AttacksStarted++; }
            Animate();
        }

        private void FacePlayer()
        {
            if (target == null) return;
            facing = target.transform.position.x >= body.position.x ? 1 : -1;
            // Source poses lean left; mirror the complete claw animation toward the target.
            if (visual != null) visual.flipX = facing > 0;
        }

        private void TryHitPlayer()
        {
            if (target == null || target.Current <= 0) return;
            Vector2 center = body.position + new Vector2(attackOffset.x * facing, attackOffset.y);
            int count = Physics2D.OverlapCircle(center, attackRadius, playerFilter, playerHits);
            for (int i = 0; i < count; i++)
            {
                var candidate = playerHits[i];
                if (candidate.GetComponentInParent<Health>() != target) continue;
                Vector2 closest = candidate.ClosestPoint(center);
                if (Physics2D.Raycast(body.position + Vector2.up * .6f, (closest - (body.position + Vector2.up * .6f)).normalized,
                    groundFilter, surfaceHits, Vector2.Distance(body.position + Vector2.up * .6f, closest)) > 0) continue;
                hitThisAttack = true;
                if (target.Damage(damage)) HitsLanded++;
                break;
            }
        }

        private static void Pose(SpriteRenderer renderer, Sprite[] frames, float progress, bool loop = false)
        {
            if (renderer == null || frames == null || frames.Length == 0) return;
            int index = Mathf.FloorToInt(progress * frames.Length);
            renderer.sprite = frames[loop ? index % frames.Length : Mathf.Clamp(index, 0, frames.Length - 1)];
        }

        private void Animate()
        {
            if (visual == null || State == CrabState.Dead) return;
            switch (State)
            {
                case CrabState.UndergroundMove: Pose(undergroundVisual, undergroundFrames, elapsed / .65f, true); break;
                case CrabState.BurrowDown: Pose(visual, burrowFrames, elapsed / burrowDuration); break;
                case CrabState.Emerge: Pose(visual, emergeFrames, elapsed / emergeDuration); break;
                case CrabState.Attack: Pose(visual, attackFrames, elapsed / attackDuration); break;
                default:
                    Pose(visual, attackFrames, 0);
                    visual.transform.localPosition = visualOrigin + Vector3.up *
                        (State == CrabState.Chase ? Mathf.Abs(Mathf.Sin(elapsed * 12)) * .12f : Mathf.Sin(elapsed * 3) * .018f);
                    break;
            }
        }

        private void OnValidate()
        {
            hitEndNormalized = Mathf.Max(hitStartNormalized, hitEndNormalized);
            maximumUndergroundTime = Mathf.Max(minimumUndergroundTime, maximumUndergroundTime);
        }
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + new Vector3(attackOffset.x * facing, attackOffset.y), attackRadius);
        }
    }
}
