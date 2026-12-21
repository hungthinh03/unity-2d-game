using NordicPlatformer.Combat;
using UnityEngine;

namespace NordicPlatformer.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(Health))]
    public sealed class PlayerDamageFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField, Min(.02f)] private float blinkStep = .1f;
        [SerializeField, Range(.1f, 1f)] private float dimOpacity = .3f;
        [SerializeField] private Color hitTint = new Color(1f, .55f, .55f, 1f);
        private Health health;
        private PlayerMovement movement;
        private Color restColor;
        private float startedAt, endsAt;
        public bool IsFlashing { get; private set; }
        public SpriteRenderer Visual => visual;

        private void Awake()
        {
            health = GetComponent<Health>();
            movement = GetComponent<PlayerMovement>();
            if (visual != null) restColor = visual.color;
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Restored += ResetVisual;
            ResetVisual();
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Restored -= ResetVisual;
            ResetVisual();
        }

        private void OnDamaged()
        {
            if (movement != null && movement.isActiveAndEnabled) movement.Recoil();
            if (visual == null) return;
            startedAt = Time.time;
            endsAt = startedAt + Mathf.Max(PlayerAnimationDriver.HurtDuration, health.DamageImmunityRemaining);
            IsFlashing = true;
            Render();
        }

        private void LateUpdate()
        {
            if (!IsFlashing || Time.timeScale == 0) return;
            if (Time.time >= endsAt) ResetVisual();
            else Render();
        }

        private void Render()
        {
            float elapsed = Time.time - startedAt;
            var color = Color.Lerp(restColor * hitTint, restColor, Mathf.Clamp01(elapsed / .1f));
            // Keep the silhouette visible during immunity; only the visual changes, never the collider.
            color.a = restColor.a * (Mathf.FloorToInt(elapsed / Mathf.Max(.02f, blinkStep)) % 2 == 0 ? 1f : dimOpacity);
            visual.color = color;
        }

        private void ResetVisual()
        {
            IsFlashing = false;
            if (visual != null) visual.color = restColor;
        }
    }
}
