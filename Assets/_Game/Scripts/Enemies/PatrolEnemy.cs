using NordicPlatformer.Combat;
using NordicPlatformer.Core;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.Enemies
{
    public enum PatrolEnemyState { Patrol, Windup, Active, Recover, Hurt, Dead }

    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class PatrolEnemy : MonoBehaviour
    {
        [SerializeField] private float speed = 1.8f;
        [SerializeField] private float patrolDistance = 3f;
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private SpriteRenderer visual;
        [Header("Readable melee attack")]
        [SerializeField, Min(.1f)] private float attackRange = 1.8f;
        [SerializeField, Min(.1f)] private float verticalRange = 1.15f;
        [SerializeField, Min(.1f)] private float windupDuration = .50f;
        [SerializeField, Min(.05f)] private float activeDuration = .18f;
        [SerializeField, Min(.1f)] private float recoveryDuration = .80f;
        [SerializeField, Min(.05f)] private float hurtDuration = .28f;
        [SerializeField] private Vector2 attackSize = new Vector2(1.1f, 1.15f);
        [SerializeField] private LayerMask terrainMask;
        private Rigidbody2D body;
        private EnemyHealth health;
        private Collider2D shape;
        private Health target;
        private RespawnController targetRespawn;
        private GameSession session;
        private ContactFilter2D terrainFilter;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[20];
        private Vector2 home;
        private Vector3 restPosition, restScale;
        private Color restColor;
        private float originX;
        private float direction = 1;
        private float stateElapsed, nextSearchAt;
        private int observedHealth;
        private bool hitThisAttack, canPoseTransform;

        public PatrolEnemyState State { get; private set; }
        public float StateElapsed => stateElapsed;
        public float Facing => direction;
        public Health Target => target;
        public float WindupDuration => windupDuration;
        public float ActiveDuration => activeDuration;
        public float RecoveryDuration => recoveryDuration;
        public int AttacksStarted { get; private set; }
        public int HitsLanded { get; private set; }
        public int DamageAttempts { get; private set; }
        public bool IsHitWindowOpen => State == PatrolEnemyState.Active && !hitThisAttack && GameplayRunning;
        public Vector2 AttackCenter => (Vector2)shape.bounds.center + Vector2.right * direction * (shape.bounds.extents.x + .35f);
        public Vector2 AttackSize => attackSize;
        private bool GameplayRunning => Time.timeScale > 0 && (session == null || session.State == SessionState.Playing);

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<EnemyHealth>();
            shape = GetComponent<Collider2D>();
            originX = body.position.x;
            home = body.position;
            int mask = terrainMask.value != 0 ? terrainMask.value : Physics2D.GetLayerCollisionMask(gameObject.layer);
            terrainFilter = new ContactFilter2D { useLayerMask = true, layerMask = mask, useTriggers = false };
            observedHealth = health != null ? health.Current : 0;
            if (visual != null)
            {
                restPosition = visual.transform.localPosition; restScale = visual.transform.localScale;
                restColor = visual.color;
                // A renderer on the physics root must never squash its collider.
                canPoseTransform = visual.transform != transform;
            }
        }

        private void OnEnable()
        {
            if (health != null) health.Died += Died;
            Enter(PatrolEnemyState.Patrol);
        }
        private void OnDisable()
        {
            if (health != null) health.Died -= Died;
            BindTarget(null);
            RestorePose();
        }
        private void Died() { Enter(PatrolEnemyState.Dead); StopHorizontal(); }

        private void FindTarget()
        {
            if (target != null && target.gameObject.scene == gameObject.scene) return;
            if (Time.time < nextSearchAt) return;
            nextSearchAt = Time.time + .5f;
            // Bind only a hero belonging to this scene and its GameSession.
            foreach (var hero in FindObjectsByType<RespawnController>(FindObjectsSortMode.None))
                if (hero.gameObject.scene == gameObject.scene && hero.Session != null)
                { BindTarget(hero); return; }
        }
        private void BindTarget(RespawnController hero)
        {
            if (targetRespawn == hero) return;
            if (targetRespawn != null) targetRespawn.Respawned -= ResetAfterRespawn;
            targetRespawn = hero;
            target = hero != null ? hero.GetComponent<Health>() : null;
            session = hero != null ? hero.Session : null;
            if (targetRespawn != null) targetRespawn.Respawned += ResetAfterRespawn;
        }
        private void ResetAfterRespawn()
        {
            if (health != null && health.IsDefeated) return;
            body.position = home; body.linearVelocity = Vector2.zero; direction = 1;
            Enter(PatrolEnemyState.Patrol); RestorePose();
        }

        private void FixedUpdate()
        {
            if (health != null && health.IsDefeated || !body.simulated) return;
            FindTarget();
            if (!GameplayRunning) return;
            if (health != null)
            {
                if (health.Current < observedHealth) { Enter(PatrolEnemyState.Hurt); StopHorizontal(); }
                observedHealth = health.Current;
            }
            stateElapsed += Time.fixedDeltaTime;
            switch (State)
            {
                case PatrolEnemyState.Patrol:
                    if (CanStartAttack())
                    {
                        float delta = target.transform.position.x - shape.bounds.center.x;
                        if (Mathf.Abs(delta) > .05f) direction = Mathf.Sign(delta);
                        AttacksStarted++; Enter(PatrolEnemyState.Windup); StopHorizontal();
                    }
                    else MovePatrol();
                    break;
                case PatrolEnemyState.Windup:
                    StopHorizontal();
                    if (!TargetAlive() || Mathf.Abs(target.transform.position.x - body.position.x) > attackRange + 1.5f)
                        Enter(PatrolEnemyState.Recover);
                    else if (stateElapsed >= windupDuration) Enter(PatrolEnemyState.Active);
                    break;
                case PatrolEnemyState.Active:
                    StopHorizontal(); TryStrike();
                    if (stateElapsed >= activeDuration) Enter(PatrolEnemyState.Recover);
                    break;
                case PatrolEnemyState.Recover:
                    StopHorizontal();
                    if (stateElapsed >= recoveryDuration) Enter(PatrolEnemyState.Patrol);
                    break;
                case PatrolEnemyState.Hurt:
                    StopHorizontal();
                    if (stateElapsed >= hurtDuration) Enter(PatrolEnemyState.Recover);
                    break;
            }
            Animate();
        }

        private void MovePatrol()
        {
            if (!HasFloor(body.position.x)) { StopHorizontal(); return; }
            var next = body.position.x + direction * speed * Time.fixedDeltaTime;
            if (next > originX + patrolDistance) { next = originX + patrolDistance; direction = -1; }
            else if (next < originX - patrolDistance) { next = originX - patrolDistance; direction = 1; }
            float front = next + direction * (shape.bounds.extents.x + .12f);
            if (!HasFloor(front) || HasWall(direction)) { direction *= -1; StopHorizontal(); return; }
            body.MovePosition(new Vector2(next, body.position.y));
        }

        private bool TargetAlive() => target != null && target.isActiveAndEnabled && target.Current > 0 &&
                                      target.gameObject.scene == gameObject.scene && session != null;
        private bool CanStartAttack()
        {
            if (!TargetAlive() || session.State != SessionState.Playing) return false;
            Vector2 delta = (Vector2)target.transform.position - (Vector2)shape.bounds.center;
            return Mathf.Abs(delta.x) <= attackRange && Mathf.Abs(delta.y) <= verticalRange && VisibleTarget();
        }
        private bool VisibleTarget()
        {
            if (!TargetAlive()) return false;
            Vector2 eye = shape.bounds.center;
            Vector2 point = target.transform.position;
            Vector2 delta = point - eye;
            int count = Physics2D.Raycast(eye, delta.normalized, terrainFilter, hits, delta.magnitude);
            for (int i = 0; i < count; i++)
                if (SolidObstacle(hits[i].collider)) return false;
            return true;
        }
        private bool SolidObstacle(Collider2D candidate) => candidate != null && candidate != shape &&
            candidate.gameObject.scene == gameObject.scene && !candidate.isTrigger &&
            candidate.GetComponentInParent<EnemyHealth>() == null && candidate.GetComponentInParent<Health>() == null;

        private bool HasFloor(float x)
        {
            var origin = new Vector2(x, shape.bounds.min.y + .25f);
            int count = Physics2D.Raycast(origin, Vector2.down, terrainFilter, hits, .65f);
            for (int i = 0; i < count; i++)
                if (SolidObstacle(hits[i].collider) && hits[i].normal.y > .45f) return true;
            return false;
        }
        private bool HasWall(float facing)
        {
            int count = Physics2D.Raycast(shape.bounds.center, Vector2.right * facing, terrainFilter, hits,
                shape.bounds.extents.x + Mathf.Abs(speed) * Time.fixedDeltaTime + .08f);
            for (int i = 0; i < count; i++)
                if (SolidObstacle(hits[i].collider) && Mathf.Abs(hits[i].normal.x) > .45f) return true;
            return false;
        }

        private void TryStrike()
        {
            if (!IsHitWindowOpen || !TargetAlive() || !VisibleTarget()) return;
            var targetShape = target.GetComponent<Collider2D>();
            if (targetShape == null || !targetShape.enabled) return;
            Bounds area = new Bounds(AttackCenter, attackSize);
            float side = (targetShape.bounds.center.x - shape.bounds.center.x) * direction;
            if (side < -.05f || !area.Intersects(targetShape.bounds)) return;
            // One attempt per swing, even when immunity/shield rejects its damage.
            hitThisAttack = true; DamageAttempts++;
            if (target.Damage(Mathf.Max(1, contactDamage))) HitsLanded++;
        }

        private void Enter(PatrolEnemyState next)
        {
            State = next; stateElapsed = 0;
            if (next == PatrolEnemyState.Active) hitThisAttack = false;
        }
        private void StopHorizontal()
        {
            if (body != null && body.simulated) body.linearVelocity = new Vector2(0, body.linearVelocity.y);
        }
        private void Animate()
        {
            if (visual == null) return;
            visual.flipX = direction < 0;
            float preparation = State == PatrolEnemyState.Windup ? Mathf.Clamp01(stateElapsed / Mathf.Max(.1f,windupDuration)) : 0;
            if (State != PatrolEnemyState.Hurt)
                visual.color = Color.Lerp(restColor,new Color(1f,.76f,.34f,restColor.a),preparation * .55f);
            if (!canPoseTransform) return;
            float lunge = State == PatrolEnemyState.Active ? Mathf.Sin(Mathf.Clamp01(stateElapsed / Mathf.Max(.05f,activeDuration))*Mathf.PI) : 0;
            float hurt = State == PatrolEnemyState.Hurt ? Mathf.Sin(Mathf.Clamp01(stateElapsed / Mathf.Max(.05f,hurtDuration))*Mathf.PI) : 0;
            visual.transform.localPosition = restPosition + new Vector3(direction * (-.10f * preparation + .10f * lunge),-.035f*preparation,0);
            visual.transform.localScale = Vector3.Scale(restScale,new Vector3(1 + preparation*.05f + lunge*.06f - hurt*.06f,1-preparation*.06f+hurt*.04f,1));
        }
        private void RestorePose()
        {
            if (visual == null) return;
            visual.color = restColor;
            if (canPoseTransform)
            {
                visual.transform.localPosition = restPosition; visual.transform.localScale = restScale;
            }
        }
    }
}
