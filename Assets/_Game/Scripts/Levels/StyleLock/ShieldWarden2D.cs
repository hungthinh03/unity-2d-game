using NordicPlatformer.Combat;
using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.Levels.StyleLock
{
    /// <summary>E05 prototype: a readable guard, committed attack and rear/recovery weak point.</summary>
    [RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
    public sealed class ShieldWarden2D : MonoBehaviour, IMeleeTarget
    {
        public PlayerMovement player;
        public SpriteRenderer visual, shield;
        public Sprite[] walkFrames, attackFrames, recoverFrames, deathFrames;
        public Vector2 shieldOffset = new Vector2(0.72f, -0.52f);
        public float patrolDistance = 2, speed = 1.05f;
        public int maximumHealth = 4;
        private Rigidbody2D body;
        private int health;
        private float home, direction = -1, clock, cooldown, deathAt = -1;
        private bool attacking, struck, defeated;
        public bool IsDefeated => defeated;
        public bool IsRecovering => attacking && clock >= .63f;
        private Color rest;
        private void Awake()
        {
            body = GetComponent<Rigidbody2D>(); home = body.position.x; health = maximumHealth;
            if (visual != null) rest = visual.color;
        }
        private void FixedUpdate()
        {
            if (defeated || player == null || Time.timeScale <= 0) return;
            Vector2 playerPos = player.Body != null ? player.Body.position : (Vector2)player.transform.position;
            Vector2 gap = playerPos - body.position;
            if (attacking)
            {
                body.linearVelocity = new Vector2(0, body.linearVelocity.y); clock += Time.fixedDeltaTime;
                if (!struck && clock >= .48f)
                {
                    struck = true;
                    if (gap.x * direction > -.15f && Mathf.Abs(gap.x) < 1.8f && Mathf.Abs(gap.y) < 1.3f)
                        player.GetComponent<Health>()?.Damage(1);
                }
                if (clock >= 1.25f) { attacking = false; cooldown = Time.time + .65f; }
            }
            else if (Mathf.Abs(gap.x) <= 2.15f && Mathf.Abs(gap.y) < 1.4f && Time.time >= cooldown)
            { direction = gap.x < 0 ? -1 : 1; clock = 0; attacking = true; struck = false; }
            else
            {
                if (body.position.x > home + patrolDistance) direction = -1;
                if (body.position.x < home - patrolDistance) direction = 1;
                body.linearVelocity = new Vector2(direction * speed, body.linearVelocity.y);
            }
            if (visual != null) { visual.flipX = direction < 0; visual.color = IsRecovering ? new Color(.65f, 1, .93f) : attacking ? Color.Lerp(rest, new Color(1, .48f, .16f), Mathf.Clamp01(clock / .48f)) : rest; }
            if (shield != null)
            {
                shield.enabled = !IsRecovering;
                shield.flipX = direction < 0;
                shield.transform.localPosition = new Vector3(direction * shieldOffset.x, shieldOffset.y, 0);
            }
        }
        private void Update()
        {
            if (visual == null || Time.timeScale <= 0) return;
            Sprite[] sequence; float t;
            if (defeated) { if (deathAt < 0) deathAt = Time.time; sequence = deathFrames; t = Mathf.Min(1.99f, (Time.time - deathAt) * 4); }
            else if (IsRecovering && recoverFrames != null && recoverFrames.Length > 0) { sequence = recoverFrames; t = (clock - .63f) * 4; }
            else if (attacking && attackFrames != null && attackFrames.Length > 0) { sequence = attackFrames; t = clock / .85f * attackFrames.Length; }
            else { sequence = walkFrames; t = Time.time * 7; }
            if (sequence != null && sequence.Length > 0) visual.sprite = sequence[Mathf.FloorToInt(Mathf.Max(0, t)) % sequence.Length];
        }
        public void Hit(int amount)
        {
            if (defeated || amount <= 0 || player == null || Time.timeScale <= 0) return;
            bool behind = (player.transform.position.x - transform.position.x) * direction < -.2f;
            if (!behind && !IsRecovering) return;
            health -= amount;
            if (health > 0) return;
            defeated = true; deathAt = Time.time; body.linearVelocity = Vector2.zero; body.simulated = false;
            GetComponent<Collider2D>().enabled = false;
            if (visual != null) visual.color = new Color(rest.r, rest.g, rest.b, deathFrames != null && deathFrames.Length > 0 ? 1f : .3f);
            if (shield != null) shield.enabled = false;
        }
    }
}
