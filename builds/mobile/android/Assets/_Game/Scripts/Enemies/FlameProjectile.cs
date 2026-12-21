using NordicPlatformer.Combat;
using UnityEngine;

namespace NordicPlatformer.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class FlameProjectile : MonoBehaviour
    {
        [SerializeField] private Sprite[] flightFrames;
        [SerializeField] private Sprite[] impactFrames;
        [SerializeField] private LayerMask hitMask;
        [SerializeField, Min(.1f)] private float speed = 6;
        [SerializeField, Min(.02f)] private float radius = .17f;
        [SerializeField, Min(.1f)] private float lifetime = 4;
        private SpriteRenderer visual;
        private Vector2 direction;
        private Transform owner;
        private ContactFilter2D filter;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[12];
        private float launchedAt, impactAt;
        private float activeSpeed;
        private int damage;
        private bool launched;
        public bool Impacted { get; private set; }
        public Vector2 Direction => direction;
        public float CurrentSpeed => activeSpeed > 0f ? activeSpeed : speed;

        private void Awake() => visual = GetComponent<SpriteRenderer>();
        public void Launch(Vector2 heading, Transform source, int amount, float speedOverride = 0f)
        {
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            direction = heading.sqrMagnitude > .001f ? heading.normalized : Vector2.right;
            owner = source; damage = Mathf.Max(1, amount);
            activeSpeed = speedOverride > 0f ? speedOverride : speed;
            launchedAt = Time.time;
            filter = new ContactFilter2D { useLayerMask = true, layerMask = hitMask, useTriggers = false };
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            launched = true; Impacted = false;
            if (flightFrames != null && flightFrames.Length > 0) visual.sprite = flightFrames[0];
        }

        private void FixedUpdate()
        {
            if (!launched || Impacted || Time.timeScale <= 0) return;
            if (Time.time - launchedAt >= lifetime) { Destroy(gameObject); return; }
            Vector2 origin = transform.position;
            float step = CurrentSpeed * Time.fixedDeltaTime;
            // Sweep the whole step, so thin platforms cannot be skipped between physics ticks.
            int count = Physics2D.CircleCast(origin, radius, direction, filter, hits, step);
            float nearest = float.PositiveInfinity;
            Collider2D hit = null;
            for (int i = 0; i < count; i++)
            {
                var collider = hits[i].collider;
                if (collider == null || (owner != null && collider.transform.IsChildOf(owner))) continue;
                if (hits[i].distance < nearest) { nearest = hits[i].distance; hit = collider; }
            }
            if (hit != null)
            {
                transform.position = origin + direction * Mathf.Max(0, nearest);
                // Set the impact state first: one projectile can hurt at most once.
                Impacted = true; impactAt = Time.time; transform.rotation = Quaternion.identity;
                hit.GetComponentInParent<Health>()?.Damage(damage);
                if (impactFrames != null && impactFrames.Length > 0) visual.sprite = impactFrames[0];
            }
            else transform.position = origin + direction * step;
        }

        private void Update()
        {
            if (!launched || Time.timeScale <= 0) return;
            if (Impacted)
            {
                float t = (Time.time - impactAt) / .3f;
                if (t >= 1) { Destroy(gameObject); return; }
                if (impactFrames != null && impactFrames.Length > 0)
                    visual.sprite = impactFrames[Mathf.Min(impactFrames.Length - 1, (int)(t * impactFrames.Length))];
                visual.color = new Color(1, 1, 1, 1 - t * t);
            }
            else if (flightFrames != null && flightFrames.Length > 0)
                visual.sprite = flightFrames[(int)((Time.time - launchedAt) * 12) % flightFrames.Length];
        }
    }
}
