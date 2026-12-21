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
        public float patrolDistance = 2, speed = 1.05f;
        public int maximumHealth = 4;
        private Rigidbody2D body;
        private int health;
        private float home, direction = -1, clock, cooldown;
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
            Vector2 gap = player.Body.position - body.position;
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
                shield.transform.localPosition = new Vector3(direction * .58f, .05f, 0);
            }
        }
        public void Hit(int amount)
        {
            if (defeated || amount <= 0 || player == null || Time.timeScale <= 0) return;
            bool behind = (player.transform.position.x - transform.position.x) * direction < -.2f;
            if (!behind && !IsRecovering) return;
            health -= amount;
            if (health > 0) return;
            defeated = true; body.linearVelocity = Vector2.zero; body.simulated = false;
            GetComponent<Collider2D>().enabled = false;
            if (visual != null) visual.color = new Color(rest.r, rest.g, rest.b, .3f);
            if (shield != null) shield.enabled = false;
        }
    }
}
