using NordicPlatformer.Combat;
using NordicPlatformer.Enemies;
using NordicPlatformer.Player;
using UnityEngine;
namespace NordicPlatformer.World.Map1
{
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth))]
    public sealed class Map1Enemy : MonoBehaviour
    {
        public PlayerMovement player;
        public SpriteRenderer visual;
        public Sprite[] walk, attack, hurt, death;
        public float patrolDistance = 1.3f, speed = 1.25f;
        Rigidbody2D body;
        EnemyHealth health;
        float origin, direction = 1, attackClock = -1, nextAttack, hurtUntil, deathAt = -1;
        int lastHealth;
        bool struck, lookedUpPlayer;
        void Awake() { body = GetComponent<Rigidbody2D>(); health = GetComponent<EnemyHealth>(); origin = body.position.x; lastHealth = health.Current; }
        void Start()
        {
            lastHealth = health.Current;
            if (player == null) { lookedUpPlayer = true; player = FindFirstObjectByType<PlayerMovement>(); }
        }
        void FixedUpdate()
        {
            if (health.IsDefeated) return;
            if (player == null)
            {
                if (!lookedUpPlayer) { lookedUpPlayer = true; player = FindFirstObjectByType<PlayerMovement>(); }
                if (player == null) return;
            }
            Vector2 playerPos = player.Body != null ? player.Body.position : (Vector2)player.transform.position;
            Vector2 gap = playerPos - body.position;
            if (health.Current < lastHealth) { hurtUntil = Time.time + .28f; attackClock = -1; nextAttack = Time.time + .6f; }
            lastHealth = health.Current;
            if (Time.time < hurtUntil) { body.linearVelocity = new Vector2(0, body.linearVelocity.y); return; }
            if (attackClock < 0 && Time.time >= nextAttack && Mathf.Abs(gap.x) < 1.6f && Mathf.Abs(gap.y) < 1.2f)
            { attackClock = 0; struck = false; direction = gap.x < 0 ? -1 : 1; }
            if (attackClock >= 0)
            {
                attackClock += Time.fixedDeltaTime;
                body.linearVelocity = new Vector2(0, body.linearVelocity.y);
                if (!struck && attackClock >= .42f)
                {
                    struck = true;
                    if (gap.x * direction >= -.1f && Mathf.Abs(gap.x) < 1.6f && Mathf.Abs(gap.y) < 1.2f)
                        player.GetComponent<Health>().Damage(1);
                }
                if (attackClock > .85f) { attackClock = -1; nextAttack = Time.time + .6f; }
            }
            else
            {
                if (body.position.x > origin + patrolDistance) direction = -1;
                if (body.position.x < origin - patrolDistance) direction = 1;
                body.linearVelocity = new Vector2(direction * speed, body.linearVelocity.y);
            }
            visual.flipX = direction < 0;
        }
        void Update()
        {
            if (health == null || visual == null) return;
            Sprite[] sequence; float t;
            if (health.IsDefeated)
            { if (deathAt < 0) deathAt = Time.time; sequence = death; t = Mathf.Min(1.99f, (Time.time - deathAt) * 4); }
            else if (Time.time < hurtUntil) { sequence = hurt; t = (Time.time - (hurtUntil - .28f)) * 7; }
            else if (attackClock >= 0) { sequence = attack; t = attackClock / .85f * 4; }
            else { sequence = walk; t = Time.time * 8; }
            if (sequence != null && sequence.Length > 0) visual.sprite = sequence[Mathf.FloorToInt(t) % sequence.Length];
        }
    }
}
