using NordicPlatformer.Combat;
using NordicPlatformer.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NordicPlatformer.Enemies
{
    public enum FlyingEnemyKind { SmallMelee, LargeFireBreather }
    public enum FlyingEnemyState { Patrol, Chase, Windup, Lunge, Burst, Recover, Returning, Dead }

    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(EnemyHealth))]
    public sealed class FlyingEnemy : MonoBehaviour
    {
        [SerializeField] private FlyingEnemyKind kind;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField] private FlameProjectile fireballPrefab;
        [SerializeField] private LayerMask obstacleMask;
        [Header("Detection and movement")]
        [SerializeField, Min(1)] private float detectionRange = 7;
        [SerializeField, Min(1)] private float loseRange = 10;
        [SerializeField, Min(1)] private float homeRange = 12;
        [SerializeField, Min(.1f)] private float chaseSpeed = 2.6f;
        [SerializeField, Min(.1f)] private float attackRange = 2.4f;
        [SerializeField, Min(.1f)] private float preferredRange = 4.4f;
        [Header("Attack")]
        [SerializeField, Min(.1f)] private float windup = .45f;
        [SerializeField, Min(.1f)] private float cooldown = 1.7f;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(.1f)] private float lungeSpeed = 7.5f;
        [SerializeField, Min(.1f)] private float lungeDuration = .38f;
        [SerializeField, Range(1, 8)] private int burstCount = 3;
        [SerializeField, Min(.1f)] private float burstInterval = .32f;
        [SerializeField] private Vector2 mouthOffset = new Vector2(.55f, -.05f);

        private Rigidbody2D body;
        private EnemyHealth health;
        private CircleCollider2D shape;
        private Health target;
        private Vector2 home, dashDirection;
        private Vector3 visualRestPosition, visualRestScale;
        private ContactFilter2D wallFilter;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[12];
        private float phase, enteredAt, nextAttackAt, nextShotAt, lastSeenAt, nextSearchAt, facing = 1;
        private float nextContactAt, lastShotAt = -10;
        private int shotsLeft;
        private bool dashHit;
        public FlyingEnemyKind Kind => kind;
        public FlyingEnemyState State { get; private set; }
        public Health Target => target;
        public Vector2 Home => home;
        public int ShotsFired { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>(); shape = GetComponent<CircleCollider2D>();
            health = GetComponent<EnemyHealth>(); home = body.position;
            phase = Random.Range(0, Mathf.PI * 2);
            wallFilter = new ContactFilter2D { useLayerMask = true, layerMask = obstacleMask, useTriggers = false };
            if (visual != null) { visualRestPosition = visual.transform.localPosition; visualRestScale = visual.transform.localScale; }
        }

        private void OnEnable() { health.Died += OnDied; Enter(FlyingEnemyState.Patrol); }
        private void OnDisable() { if (health != null) health.Died -= OnDied; shotsLeft = 0; }
        private void OnDied() { shotsLeft = 0; target = null; Enter(FlyingEnemyState.Dead); enabled = false; }

        private void FindPlayer()
        {
            if (target != null || Time.time < nextSearchAt) return;
            nextSearchAt = Time.time + .5f;
            var player = FindFirstObjectByType<PlayerMovement>();
            if (player != null) target = player.GetComponent<Health>();
        }

        private bool Visible(Vector2 point)
        {
            var delta = point - body.position;
            return Physics2D.Raycast(body.position, delta.normalized, wallFilter, hits, delta.magnitude) == 0;
        }

        private void FixedUpdate()
        {
            if (health.IsDefeated || !body.simulated || Time.timeScale <= 0) return;
            FindPlayer();
            bool alive = target != null && target.isActiveAndEnabled && target.Current > 0;
            Vector2 player = alive ? (Vector2)target.transform.position : home;
            float distance = Vector2.Distance(body.position, player);
            bool canSee = alive && distance <= loseRange && Visible(player);

            if (State == FlyingEnemyState.Returning)
            {
                Move(home, chaseSpeed);
                if (Vector2.Distance(body.position, home) < .15f) Enter(FlyingEnemyState.Patrol);
                return;
            }
            if (State == FlyingEnemyState.Patrol)
            {
                Move(home + new Vector2(Mathf.Sin(Time.time * .6f + phase) * .65f,
                    Mathf.Sin(Time.time * 1.1f + phase) * .18f), 1.1f);
                if (canSee && distance <= detectionRange && Vector2.Distance(player, home) < homeRange)
                { lastSeenAt = Time.time; Enter(FlyingEnemyState.Chase); }
                return;
            }

            if (canSee) lastSeenAt = Time.time;
            if (!alive || distance > loseRange || Vector2.Distance(player, home) > homeRange ||
                Vector2.Distance(body.position, home) > homeRange || Time.time - lastSeenAt > .7f)
            { shotsLeft = 0; Enter(FlyingEnemyState.Returning); return; }

            if (State != FlyingEnemyState.Lunge && Mathf.Abs(player.x - body.position.x) > .05f)
                facing = Mathf.Sign(player.x - body.position.x);
            switch (State)
            {
                case FlyingEnemyState.Chase:
                    bool suitableDistance = kind == FlyingEnemyKind.SmallMelee || distance >= preferredRange * .6f;
                    if (canSee && suitableDistance && distance <= attackRange && Time.time >= nextAttackAt)
                        Enter(FlyingEnemyState.Windup);
                    else MoveTowardPlayer(player);
                    break;
                case FlyingEnemyState.Windup:
                    if (!canSee || distance > attackRange + 1f) { Recover(); break; }
                    if (Time.time - enteredAt < windup) break;
                    if (kind == FlyingEnemyKind.SmallMelee)
                    {
                        dashDirection = (player - body.position).normalized;
                        if (dashDirection.sqrMagnitude < .01f) dashDirection = Vector2.right * facing;
                        dashHit = false; Enter(FlyingEnemyState.Lunge);
                    }
                    else { shotsLeft = burstCount; nextShotAt = Time.time; Enter(FlyingEnemyState.Burst); }
                    break;
                case FlyingEnemyState.Lunge:
                    bool blocked = MoveDelta(dashDirection * (lungeSpeed * Time.fixedDeltaTime));
                    if (blocked || Time.time - enteredAt >= lungeDuration) Recover();
                    break;
                case FlyingEnemyState.Burst:
                    if (!canSee || distance > attackRange + 1) { Recover(); break; }
                    if (Time.time >= nextShotAt)
                    {
                        Spit(player); shotsLeft--; nextShotAt = Time.time + burstInterval;
                        if (shotsLeft <= 0) Recover();
                    }
                    break;
                case FlyingEnemyState.Recover:
                    if (Time.time - enteredAt > .3f) MoveTowardPlayer(player);
                    if (Time.time >= nextAttackAt) Enter(FlyingEnemyState.Chase);
                    break;
            }
        }

        private void MoveTowardPlayer(Vector2 player)
        {
            if (kind == FlyingEnemyKind.SmallMelee)
            {
                if (Vector2.Distance(body.position, player) > 1.2f) Move(player, chaseSpeed);
                return;
            }
            // Hover at a reachable height; retreat if the player gets too close.
            float side = body.position.x >= player.x ? 1 : -1;
            Vector2 desired = player + new Vector2(side * preferredRange, .9f);
            desired = home + Vector2.ClampMagnitude(desired - home, homeRange - .5f);
            if (Vector2.Distance(body.position, desired) > .25f) Move(desired, chaseSpeed);
        }

        private void Move(Vector2 point, float speed) => MoveDelta(Vector2.ClampMagnitude(point - body.position, speed * Time.fixedDeltaTime));
        private bool MoveDelta(Vector2 delta)
        {
            float distance = delta.magnitude;
            if (distance < .001f) return false;
            int count = shape.Cast(delta / distance, wallFilter, hits, distance + .035f);
            float allowed = distance;
            for (int i = 0; i < count; i++) allowed = Mathf.Min(allowed, Mathf.Max(0, hits[i].distance - .035f));
            body.MovePosition(body.position + delta / distance * allowed);
            return allowed < distance - .001f;
        }

        private void Spit(Vector2 player)
        {
            if (fireballPrefab == null) return;
            Vector2 muzzle = body.position + new Vector2(mouthOffset.x * facing, mouthOffset.y);
            var shot = Instantiate(fireballPrefab, muzzle, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(shot.gameObject, gameObject.scene);
            shot.Launch((player - muzzle).normalized, transform, damage);
            lastShotAt = Time.time; ShotsFired++;
        }

        private void Recover() { shotsLeft = 0; nextAttackAt = Time.time + cooldown; Enter(FlyingEnemyState.Recover); }
        private void Enter(FlyingEnemyState state) { State = state; enteredAt = Time.time; }
        private void OnTriggerEnter2D(Collider2D other) => Contact(other);
        private void OnTriggerStay2D(Collider2D other) => Contact(other);
        private void OnCollisionEnter2D(Collision2D collision) => Contact(collision.collider);
        private void OnCollisionStay2D(Collision2D collision) => Contact(collision.collider);
        private void Contact(Collider2D other)
        {
            if (!enabled || health.IsDefeated || Time.timeScale <= 0) return;
            if (Time.time < nextContactAt) return;
            var playerHealth = other.GetComponentInParent<Health>();
            if (playerHealth == null) return;
            if (playerHealth.Damage(damage))
            {
                if (State == FlyingEnemyState.Lunge) dashHit = true;
                nextContactAt = Time.time + 1f;
            }
        }

        private void LateUpdate()
        {
            if (visual == null || health.IsDefeated || Time.timeScale <= 0) return;
            bool attacking = State == FlyingEnemyState.Windup || State == FlyingEnemyState.Lunge ||
                State == FlyingEnemyState.Burst || (State == FlyingEnemyState.Recover && Time.time - enteredAt < .22f);
            var frames = attacking ? attackFrames : idleFrames;
            if (frames != null && frames.Length > 0)
            {
                int index = Mathf.FloorToInt((Time.time + phase) * 7) % frames.Length;
                if (attacking)
                {
                    index = State == FlyingEnemyState.Windup ? (Time.time - enteredAt < windup * .6f ? 0 : 1)
                        : State == FlyingEnemyState.Recover ? 3 : 2;
                }
                visual.sprite = frames[Mathf.Min(index, frames.Length - 1)];
            }
            visual.flipX = facing < 0;
            visual.transform.localPosition = visualRestPosition + new Vector3(0, Mathf.Sin(Time.time * 2 + phase) * .045f, 0);
            float charge = State == FlyingEnemyState.Windup ? Mathf.Clamp01((Time.time - enteredAt) / windup) : 0;
            float recoil = Mathf.Clamp01(1 - (Time.time - lastShotAt) / .12f);
            visual.transform.localScale = Vector3.Scale(visualRestScale, new Vector3(1 - charge * .06f - recoil * .05f, 1 + charge * .05f, 1));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.3f, .8f, 1, .55f); Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = new Color(1, .4f, .1f, .6f); Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
