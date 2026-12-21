using UnityEngine;
using UnityEngine.SceneManagement;

namespace NordicPlatformer.Enemies
{
    /// <summary>
    /// Stationary pedestal trap that charges an inner glowing fireball orb and fires
    /// horizontal bursts (default 3 fireballs per volley) across stair approaches.
    /// </summary>
    public sealed class Map1FirePillarTrap : MonoBehaviour
    {
        enum BurstPhase
        {
            IdleCooldown,
            Charging,
            FiringBurst
        }

        [Header("Scene & Visual References")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform orbTransform;
        [SerializeField] private SpriteRenderer orbRenderer;
        [SerializeField] private SpriteRenderer standRenderer;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private FlameProjectile fireballPrefab;
        public AudioClip shotSound;
        AudioSource shotVoice;

        [Header("Firing Pattern")]
        [SerializeField] private Vector2 fireDirection = Vector2.left;
        [SerializeField, Min(1)] private int shotsPerBurst = 3;
        [SerializeField, Min(0.08f)] private float shotInterval = 0.34f;
        [SerializeField, Min(0.4f)] private float burstCooldown = 2.50f;
        [SerializeField, Min(0.1f)] private float chargeLeadSeconds = 0.42f;
        [SerializeField, Min(0f)] private float initialDelay = 0.25f;
        [SerializeField, Min(0.5f)] private float fireballSpeed = 4.2f;
        [SerializeField, Min(1)] private int fireballDamage = 1;
        [SerializeField] private float activePlayerDistance = 28f;
        [SerializeField] private bool useCustomActivationX;
        [SerializeField] private float activationReferenceX;

        [Header("Orb & Recoil Animation")]
        [SerializeField] private Vector3 orbRestingLocalPos;
        [SerializeField] private Vector3 orbSubmergedLocalPos;
        [SerializeField] private float orbBaseScale = 1f;
        [SerializeField] private float recoilKickX = 0.06f;
        [SerializeField] private float recoilSquashY = 0.08f;

        BurstPhase phase;
        float timer;
        float age;
        int shotsRemaining;
        float recoilProgress;
        Vector3 standRestLocalPos;
        Vector3 standRestLocalScale = Vector3.one;
        Transform cachedPlayer;
        bool initialized;

        public Vector2 FireDirection => fireDirection;
        public float InitialDelay => initialDelay;
        public float FireballSpeed => fireballSpeed;
        public float CyclePeriod => burstCooldown + chargeLeadSeconds + Mathf.Max(0, shotsPerBurst - 1) * shotInterval;
        public int ShotsFiredTotal { get; private set; }

        public void Configure(Transform visual, Transform orb, SpriteRenderer orbSr, SpriteRenderer standSr,
            Transform muzzle, FlameProjectile projectilePrefab, Vector2 direction,
            Vector3 orbRestLocal, Vector3 orbDeepLocal, float orbScale, float startDelay,
            float cycleCooldown = 2.50f, float interval = 0.34f, float chargeLead = 0.42f,
            bool useSharedActivationX = false, float sharedActivationX = 0f, float activationRange = 28f,
            float projectileSpeed = 4.2f)
        {
            visualRoot = visual;
            orbTransform = orb;
            orbRenderer = orbSr;
            standRenderer = standSr;
            muzzlePoint = muzzle;
            fireballPrefab = projectilePrefab;
            fireDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.left;
            orbRestingLocalPos = orbRestLocal;
            orbSubmergedLocalPos = orbDeepLocal;
            orbBaseScale = orbScale;
            burstCooldown = Mathf.Max(0.4f, cycleCooldown);
            shotInterval = Mathf.Max(0.08f, interval);
            chargeLeadSeconds = Mathf.Max(0.1f, chargeLead);
            initialDelay = Mathf.Max(0f, startDelay);
            fireballSpeed = Mathf.Max(0.5f, projectileSpeed);
            useCustomActivationX = useSharedActivationX;
            activationReferenceX = sharedActivationX;
            activePlayerDistance = Mathf.Max(0f, activationRange);
            initialized = false;
            InitializeIfNeeded();
            ResetToInitialDelay();
        }

        void Awake()
        {
            InitializeIfNeeded();
            ResetToInitialDelay();
        }

        void OnEnable()
        {
            InitializeIfNeeded();
            ResetToInitialDelay();
        }

        void ResetToInitialDelay()
        {
            phase = BurstPhase.IdleCooldown;
            timer = Mathf.Max(0.02f, initialDelay);
            shotsRemaining = 0;
            recoilProgress = 0f;
            ApplyVisualAnimation(0.25f, 0f);
        }

        void InitializeIfNeeded()
        {
            if (initialized) return;
            if (!visualRoot) visualRoot = transform;
            standRestLocalPos = visualRoot.localPosition;
            standRestLocalScale = visualRoot.localScale;
            phase = BurstPhase.IdleCooldown;
            timer = Mathf.Max(0.02f, initialDelay);
            shotsRemaining = 0;
            initialized = true;
        }

        void Update()
        {
            if (Time.timeScale <= 0f)
            {
                if (shotVoice && shotVoice.isPlaying) shotVoice.Stop();
                return;
            }
            StepSimulation(Time.deltaTime, true);
        }

        void OnDisable()
        {
            if (shotVoice) shotVoice.Stop();
        }

        /// <summary>Advances the charge, 3-shot burst cadence, recoil recovery, and orb animation.</summary>
        public void StepSimulation(float deltaSeconds, bool checkPlayerProximity = false)
        {
            InitializeIfNeeded();
            if (deltaSeconds <= 0f) return;
            float dt = Mathf.Min(deltaSeconds, 0.05f);
            age += dt;
            recoilProgress = Mathf.MoveTowards(recoilProgress, 0f, dt * 5.2f);

            if (checkPlayerProximity && activePlayerDistance > 0f && phase == BurstPhase.IdleCooldown && !IsPlayerNear())
            {
                // Preserve full assigned phase offset while idle so staggered pillars never drift into unison.
                timer = Mathf.Max(0.02f, initialDelay);
                ApplyVisualAnimation(0.25f, recoilProgress);
                return;
            }

            float orbFill = 1f;
            switch (phase)
            {
                case BurstPhase.IdleCooldown:
                {
                    timer -= dt;
                    float warmProgress = 1f - Mathf.Clamp01(timer / Mathf.Max(0.2f, burstCooldown));
                    orbFill = Mathf.SmoothStep(0.15f, 0.88f, warmProgress);
                    if (timer <= 0f)
                    {
                        phase = BurstPhase.Charging;
                        timer = Mathf.Max(0.05f, chargeLeadSeconds);
                    }
                    break;
                }
                case BurstPhase.Charging:
                {
                    timer -= dt;
                    float chargeT = 1f - Mathf.Clamp01(timer / Mathf.Max(0.05f, chargeLeadSeconds));
                    orbFill = Mathf.Lerp(0.88f, 1.16f, chargeT);
                    if (timer <= 0f)
                    {
                        shotsRemaining = Mathf.Max(1, shotsPerBurst);
                        phase = BurstPhase.FiringBurst;
                        FireSingleShot();
                        shotsRemaining--;
                        if (shotsRemaining > 0)
                            timer = shotInterval;
                        else
                        {
                            phase = BurstPhase.IdleCooldown;
                            timer = burstCooldown;
                        }
                    }
                    break;
                }
                case BurstPhase.FiringBurst:
                {
                    timer -= dt;
                    float reloadT = 1f - Mathf.Clamp01(timer / Mathf.Max(0.08f, shotInterval));
                    orbFill = Mathf.Lerp(0.28f, 1.08f, reloadT);
                    if (timer <= 0f)
                    {
                        FireSingleShot();
                        shotsRemaining--;
                        if (shotsRemaining > 0)
                        {
                            timer = shotInterval;
                        }
                        else
                        {
                            phase = BurstPhase.IdleCooldown;
                            timer = burstCooldown;
                        }
                    }
                    break;
                }
            }

            ApplyVisualAnimation(orbFill, recoilProgress);
        }

        void FireSingleShot()
        {
            recoilProgress = 1f;
            ShotsFiredTotal++;
            if (!fireballPrefab) return;

            Vector3 spawnPos = muzzlePoint ? muzzlePoint.position : (orbTransform ? orbTransform.position : transform.position);
            var shot = Instantiate(fireballPrefab, spawnPos, Quaternion.identity);
            if (gameObject.scene.IsValid() && gameObject.scene.isLoaded)
                SceneManager.MoveGameObjectToScene(shot.gameObject, gameObject.scene);
            shot.Launch(fireDirection, transform, fireballDamage, fireballSpeed);
            if (!Application.isPlaying || !shotSound) return;
            if (!shotVoice)
            {
                shotVoice = (muzzlePoint ? muzzlePoint : transform).gameObject.AddComponent<AudioSource>();
                shotVoice.playOnAwake = false;
                shotVoice.clip = shotSound;
            }
            // Measure distance on the gameplay plane; the camera listener sits behind it.
            float dx = cachedPlayer ? spawnPos.x - cachedPlayer.position.x : 0f;
            shotVoice.volume = .55f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 26f, Mathf.Abs(dx))));
            shotVoice.panStereo = Mathf.Clamp(dx / 16f, -.6f, .6f);
            shotVoice.Play();
        }

        void ApplyVisualAnimation(float orbFill, float recoil)
        {
            if (visualRoot)
            {
                float pulse = phase == BurstPhase.Charging ? (0.025f * Mathf.Sin(age * 28f)) : 0f;
                Vector3 kickOffset = new Vector3(0f, -recoilKickX * recoil, 0f);
                visualRoot.localPosition = standRestLocalPos + kickOffset;
                visualRoot.localScale = new Vector3(
                    standRestLocalScale.x * (1f + recoilSquashY * 0.45f * recoil - pulse * 0.4f),
                    standRestLocalScale.y * (1f - recoilSquashY * recoil + pulse),
                    standRestLocalScale.z);
            }

            if (orbTransform)
            {
                float liftT = Mathf.Clamp01(orbFill);
                Vector3 pos = Vector3.Lerp(orbSubmergedLocalPos, orbRestingLocalPos, liftT);
                float bob = phase == BurstPhase.Charging ? 0.015f * Mathf.Sin(age * 34f) : 0.008f * Mathf.Sin(age * 4.5f);
                orbTransform.localPosition = pos + Vector3.up * bob;
                float s = orbBaseScale * Mathf.Max(0.05f, orbFill);
                orbTransform.localScale = new Vector3(s, s, 1f);
            }

            if (orbRenderer)
            {
                float alpha = Mathf.Clamp01(orbFill * 1.15f);
                Color c = Color.white;
                c.a = alpha;
                orbRenderer.color = c;
            }
        }

        bool IsPlayerNear()
        {
            if (!cachedPlayer)
            {
                var movement = FindFirstObjectByType<NordicPlatformer.Player.PlayerMovement>();
                if (movement) cachedPlayer = movement.transform;
            }
            if (!cachedPlayer) return true;
            float anchorX = useCustomActivationX ? activationReferenceX : transform.position.x;
            return Mathf.Abs(cachedPlayer.position.x - anchorX) <= activePlayerDistance;
        }
    }
}
