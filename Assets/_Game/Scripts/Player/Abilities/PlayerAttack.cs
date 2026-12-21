using System.Collections.Generic;
using NordicPlatformer.Enemies;
using NordicPlatformer.Input;
using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.Combat
{
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMovement))]
    public sealed class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer attackVisual;
        [SerializeField] private Vector2 hitBox = new Vector2(1.25f, .9f);
        [SerializeField] private float reach = .8f;
        [SerializeField, Min(.1f)] private float cooldown = DefaultCooldown;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0)] private float comboGrace = .22f;
        [SerializeField] private bool uniformTiming;
        public const float DefaultCooldown = .28f;
        private PlayerInputReader input;
        private PlayerMovement movement;
        private Health health;
        private readonly HashSet<EnemyHealth> struck = new HashSet<EnemyHealth>();
        private float impactAt, endsAt, comboExpires, blockedUntil, hideAt;
        private bool buffered, resolved;
        private float startedAt, strikeScale = 1;

        public event System.Action AttackStarted;
        public event System.Action AttackImpact;
        public event System.Action AttackCancelled;
        public int ComboStep { get; private set; }
        public bool IsAttacking { get; private set; }
        public float StrikeFacing { get; private set; } = 1;
        public float Cooldown => uniformTiming ? cooldown : BaseDuration(Mathf.Max(1, ComboStep)) * TimingScale;
        public float AnimationRate => 1f / strikeScale;
        public float StrikeDuration => BaseDuration(Mathf.Max(1, ComboStep)) * strikeScale;
        public float StrikeImpactDelay => BaseImpactTime(Mathf.Max(1, ComboStep)) * strikeScale;
        public float StrikeElapsed => IsAttacking ? Mathf.Max(0, Time.time - startedAt) : 0;
        public float StrikeProgress => Mathf.Clamp01(StrikeElapsed / StrikeDuration);
        public void UpgradeAxe() { damage = Mathf.Max(damage, 2); }
        private float TimingScale => Mathf.Max(.1f, cooldown) / DefaultCooldown;

        // Shared with the animation importer so damage lands on the contact frame.
        public static float BaseDuration(int step) => step == 3 ? .46f : step == 2 ? .32f : .28f;
        public static float BaseImpactTime(int step) => step == 3 ? .17f : step == 2 ? .10f : .09f;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            input.AttackPressed += Attack;
            input.GameplayDisabled += CancelCombo;
            if (health != null) { health.Damaged += OnDamaged; health.Restored += OnRestored; }
        }

        private void OnDisable()
        {
            if (input != null) { input.AttackPressed -= Attack; input.GameplayDisabled -= CancelCombo; }
            if (health != null) { health.Damaged -= OnDamaged; health.Restored -= OnRestored; }
            CancelCombo();
        }

        private void Attack()
        {
            if (!CanAttack()) return;
            // Only one pending strike: mashing cannot leave a backlog of unwanted punches.
            if (IsAttacking) { buffered = true; return; }
            BeginStrike(ComboStep > 0 && ComboStep < 3 && Time.time <= comboExpires ? ComboStep + 1 : 1);
        }

        private bool CanAttack() => Time.timeScale > 0 && input.GameplayEnabled &&
            movement.enabled && !movement.ExternalControl && Time.time >= blockedUntil && (health == null || health.Current > 0);

        private void BeginStrike(int step)
        {
            ComboStep = step;
            if (uniformTiming) ComboStep = step = 1;
            IsAttacking = true;
            buffered = resolved = false;
            movement.ClearCartPose();
            startedAt = Time.time;
            strikeScale = TimingScale;
            StrikeFacing = Mathf.Abs(input.Horizontal) > .01f ? Mathf.Sign(input.Horizontal) : movement.FacingDirection;
            impactAt = startedAt + StrikeImpactDelay;
            endsAt = startedAt + StrikeDuration;
            AttackStarted?.Invoke();
        }

        private void Update()
        {
            if (Time.timeScale <= 0) { buffered = false; return; }
            if (!input.GameplayEnabled || !movement.enabled || movement.ExternalControl) { if (IsAttacking || ComboStep != 0) CancelCombo(); return; }
            if (attackVisual != null && Time.time >= hideAt) attackVisual.enabled = false;
            if (!IsAttacking)
            {
                if (Time.time > comboExpires) ComboStep = 0;
                return;
            }
            if (!resolved && Time.time >= impactAt) { resolved = true; ResolveImpact(); }
            if (Time.time < endsAt) return;
            IsAttacking = false;
            comboExpires = Time.time + comboGrace;
            if (buffered && CanAttack()) BeginStrike(ComboStep < 3 ? ComboStep + 1 : 1);
            else if (ComboStep == 3) ComboStep = 0;
        }

        private Vector2 HitSize(int step) => step == 3 ? hitBox * new Vector2(1.2f, 1.3f) : hitBox;
        private Vector2 HitCenter(int step, float facing) => (Vector2)transform.position +
            new Vector2((reach + (step == 3 ? .15f : step == 2 ? .08f : 0)) * facing, step == 3 ? .22f : .08f);

        private void ResolveImpact()
        {
            struck.Clear();
            int strikeDamage = damage + (ComboStep == 3 ? 1 : 0);
            var targets = new HashSet<IMeleeTarget>();
            foreach (var hit in Physics2D.OverlapBoxAll(HitCenter(ComboStep, StrikeFacing), HitSize(ComboStep), 0))
            {
                var enemy = hit.GetComponentInParent<EnemyHealth>();
                if (enemy != null && struck.Add(enemy)) enemy.TakeDamage(strikeDamage);
                foreach (var component in hit.GetComponentsInParent<MonoBehaviour>())
                    if (component is IMeleeTarget target && targets.Add(target)) target.Hit(strikeDamage);
            }
            AttackImpact?.Invoke();
            if (attackVisual == null) return;
            attackVisual.enabled = true;
            attackVisual.flipX = StrikeFacing < 0;
            var local = attackVisual.transform.localPosition;
            local.x = Mathf.Abs(local.x) * StrikeFacing;
            attackVisual.transform.localPosition = local;
            hideAt = Time.time + .12f;
        }

        private void OnDamaged()
        {
            CancelCombo();
            blockedUntil = Time.time + PlayerAnimationDriver.HurtDuration;
        }

        private void OnRestored() { CancelCombo(); blockedUntil = 0; }

        private void CancelCombo()
        {
            IsAttacking = buffered = resolved = false;
            ComboStep = 0;
            comboExpires = 0;
            if (attackVisual != null) attackVisual.enabled = false;
            AttackCancelled?.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            float facing = IsAttacking ? StrikeFacing : movement != null ? movement.FacingDirection : 1;
            Gizmos.color = new Color(1, .8f, .2f, .35f);
            Gizmos.DrawCube(HitCenter(ComboStep, facing), HitSize(ComboStep));
        }
    }
}
