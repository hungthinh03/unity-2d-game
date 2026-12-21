using System;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Nhân vật Woody tự chạy sang phải dưới dạng rối giấy 6 khớp rời.
    /// Nhận lệnh từ IGestureSource (cử chỉ tay hoặc Space / J).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class ARWoodyPuppetController : MonoBehaviour
    {
        [Header("Physics & Movement")]
        [SerializeField] private float groundCheckY = -2.75f;
        [SerializeField] private float jumpVelocity = 12.2f;
        [SerializeField] private float doubleJumpVelocity = 11.0f;
        [SerializeField] private float projectileSpeed = 16.5f;
        [SerializeField] private float hitInvulnSeconds = 0.85f;

        [Header("Puppet Parts")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform headPart;
        [SerializeField] private Transform torsoPart;
        [SerializeField] private Transform frontArmPart;
        [SerializeField] private Transform backArmPart;
        [SerializeField] private Transform frontLegPart;
        [SerializeField] private Transform backLegPart;

        [Header("String Attachment Points")]
        [SerializeField] private Transform headStringAnchor;
        [SerializeField] private Transform frontArmStringAnchor;
        [SerializeField] private Transform backArmStringAnchor;
        [SerializeField] private Transform legsStringAnchor;

        [Header("Sprites & VFX")]
        [SerializeField] private Transform boatMountVisual;
        [SerializeField] private Sprite idleArmSprite;
        [SerializeField] private Sprite throwArmSprite;
        [SerializeField] private ParticleSystem footSnowBurst;
        [SerializeField] private AudioClip jumpClip;
        [SerializeField] private AudioClip doubleJumpClip;
        [SerializeField] private AudioClip throwClip;
        [SerializeField] private AudioClip hurtClip;

        private Rigidbody2D rb;
        private BoxCollider2D col;
        private AudioSource sfxSource;
        private SpriteRenderer frontArmRenderer;
        private SpriteRenderer boatMountRenderer;
        private SpriteRenderer[] allPartRenderers = Array.Empty<SpriteRenderer>();

        private ARGameSession session;
        private IGestureSource gestureSource;
        private Func<Vector3, Vector2, bool> onThrowRequested;

        private bool isGrounded = true;
        private int airJumpsRemaining = 1;
        private float invulnTimer;
        private float throwAnimTimer;
        private float doubleJumpFlipTimer;
        private float boatRideTimer;
        private float wakeSprayTimer;
        private float runCyclePhase;
        private float currentRunSpeed;
        private float pendingJumpVelocity;
        private float jumpBufferTimer;

        private const float AirborneGravityScale = 2.45f;
        private const float DoubleJumpFlipDuration = 0.42f;
        private const float LandingJumpBufferSeconds = 0.14f;
        private static readonly Vector3 VisualCenterPivot = new Vector3(0f, 0.96f, 0f);

        public event Action<bool> BoatHitAbsorbed;

        public bool IsGrounded => isGrounded;
        public bool IsRidingBoat => session != null ? session.IsBoatBoostActive : boatRideTimer > 0f;
        public float CurrentRunSpeed => currentRunSpeed;
        public Transform HeadAnchor => headStringAnchor != null ? headStringAnchor : (headPart != null ? headPart : transform);
        public Transform FrontArmAnchor => frontArmStringAnchor != null ? frontArmStringAnchor : (frontArmPart != null ? frontArmPart : transform);
        public Transform BackArmAnchor => backArmStringAnchor != null ? backArmStringAnchor : (backArmPart != null ? backArmPart : transform);
        public Transform LegsAnchor => legsStringAnchor != null ? legsStringAnchor : (frontLegPart != null ? frontLegPart : transform);

        public Bounds WorldHitboxBounds
        {
            get
            {
                if (col != null) return col.bounds;
                return new Bounds(transform.position + Vector3.up * 0.9f, new Vector3(0.95f, 1.8f, 1f));
            }
        }

        public void ConfigureRig(
            Transform visual, Transform head, Transform torso,
            Transform frontArm, Transform backArm, Transform frontLeg, Transform backLeg,
            Transform headAnchor, Transform frontArmAnchor, Transform backArmAnchor, Transform legAnchor,
            Sprite armIdle, Sprite armThrow,
            ParticleSystem snowBurst,
            AudioClip sfxJump, AudioClip sfxDoubleJump, AudioClip sfxThrow, AudioClip sfxHurt)
        {
            visualRoot = visual;
            headPart = head;
            torsoPart = torso;
            frontArmPart = frontArm;
            backArmPart = backArm;
            frontLegPart = frontLeg;
            backLegPart = backLeg;
            headStringAnchor = headAnchor;
            frontArmStringAnchor = frontArmAnchor;
            backArmStringAnchor = backArmAnchor;
            legsStringAnchor = legAnchor;
            idleArmSprite = armIdle;
            throwArmSprite = armThrow;
            footSnowBurst = snowBurst;
            jumpClip = sfxJump;
            doubleJumpClip = sfxDoubleJump;
            throwClip = sfxThrow;
            hurtClip = sfxHurt;

            frontArmRenderer = frontArmPart != null ? frontArmPart.GetComponent<SpriteRenderer>() : null;
            allPartRenderers = visualRoot != null
                ? visualRoot.GetComponentsInChildren<SpriteRenderer>(true)
                : GetComponentsInChildren<SpriteRenderer>(true);
        }

        public void ConfigureBoatMount(Transform boatMount)
        {
            boatMountVisual = boatMount;
            boatMountRenderer = boatMountVisual != null ? boatMountVisual.GetComponent<SpriteRenderer>() : null;
            if (boatMountVisual != null) boatMountVisual.gameObject.SetActive(false);
            UpdateBoatDamageVisual();
        }

        public void ActivateBoatRide(float durationSeconds = ARDifficulty.BoatBoostDurationSeconds)
        {
            if (durationSeconds <= 0f) return;
            boatRideTimer = Mathf.Max(boatRideTimer, durationSeconds);
            if (boatMountVisual != null) boatMountVisual.gameObject.SetActive(true);
            UpdateBoatDamageVisual();
            PlayFootSnow(16, transform.position.y + 0.1f);
        }

        public void GrantHakiImmunity(float durationSeconds = 1.1f)
        {
            if (durationSeconds <= 0f) return;
            invulnTimer = Mathf.Max(invulnTimer, durationSeconds);
            PlayFootSnow(18, transform.position.y + 0.45f);
        }

        public void Bind(ARGameSession gameSession, IGestureSource gestures, Func<Vector3, Vector2, bool> throwCallback)
        {
            UnsubscribeGestures();
            session = gameSession;
            gestureSource = gestures;
            onThrowRequested = throwCallback;
            SubscribeGestures();
        }

        public void ResetRunner(Vector3 spawnPos, float floorY)
        {
            groundCheckY = floorY;
            transform.position = new Vector3(spawnPos.x, floorY, 0f);
            if (rb != null)
            {
                rb.position = new Vector2(spawnPos.x, floorY);
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.gravityScale = 0f;
            }
            currentRunSpeed = ARDifficulty.CalculateRunSpeed(0f);
            pendingJumpVelocity = 0f;
            jumpBufferTimer = 0f;
            isGrounded = true;
            airJumpsRemaining = 1;
            invulnTimer = 0f;
            throwAnimTimer = 0f;
            doubleJumpFlipTimer = 0f;
            boatRideTimer = 0f;
            wakeSprayTimer = 0f;
            runCyclePhase = 0f;
            if (boatMountVisual != null) boatMountVisual.gameObject.SetActive(false);
            UpdateBoatDamageVisual();
            if (visualRoot != null)
            {
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.identity;
            }
            SetPartAlpha(1f);
            if (gestureSource != null) gestureSource.CanTriggerAirJump = false;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            col = GetComponent<BoxCollider2D>();
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            if (frontArmPart != null) frontArmRenderer = frontArmPart.GetComponent<SpriteRenderer>();
            if (boatMountVisual != null && boatMountRenderer == null) boatMountRenderer = boatMountVisual.GetComponent<SpriteRenderer>();
            if (allPartRenderers.Length == 0)
            {
                allPartRenderers = visualRoot != null
                    ? visualRoot.GetComponentsInChildren<SpriteRenderer>(true)
                    : GetComponentsInChildren<SpriteRenderer>(true);
            }
        }

        private void OnDestroy() => UnsubscribeGestures();

        private void SubscribeGestures()
        {
            UnsubscribeGestures();
            if (gestureSource == null) return;
            gestureSource.OnJump += HandleJump;
            gestureSource.OnDoubleJump += HandleDoubleJump;
            gestureSource.OnThrow += HandleThrow;
        }

        private void UnsubscribeGestures()
        {
            if (gestureSource == null) return;
            gestureSource.OnJump -= HandleJump;
            gestureSource.OnDoubleJump -= HandleDoubleJump;
            gestureSource.OnThrow -= HandleThrow;
        }

        private void FixedUpdate()
        {
            if (session == null || !session.IsPlaying || session.IsPaused || session.IsGameOver)
            {
                if (rb.simulated) rb.simulated = false;
                return;
            }

            if (!rb.simulated) rb.simulated = true;
            currentRunSpeed = ARDifficulty.CalculateRunSpeed(session.DistanceMeters, IsRidingBoat);
            rb.linearVelocityX = currentRunSpeed;

            if (pendingJumpVelocity > 0f)
            {
                rb.gravityScale = AirborneGravityScale;
                rb.linearVelocityY = pendingJumpVelocity;
                pendingJumpVelocity = 0f;
            }
            else if (!isGrounded && rb.position.y <= groundCheckY && rb.linearVelocityY <= 0f)
            {
                rb.position = new Vector2(rb.position.x, groundCheckY);
                rb.linearVelocityY = 0f;
                rb.gravityScale = 0f;
                isGrounded = true;
                airJumpsRemaining = 1;
                doubleJumpFlipTimer = 0f;
                if (gestureSource != null) gestureSource.CanTriggerAirJump = false;
                PlayFootSnow(8, groundCheckY + 0.05f);

                if (jumpBufferTimer > 0f)
                {
                    jumpBufferTimer = 0f;
                    HandleJump();
                    if (pendingJumpVelocity > 0f)
                    {
                        rb.gravityScale = AirborneGravityScale;
                        rb.linearVelocityY = pendingJumpVelocity;
                        pendingJumpVelocity = 0f;
                    }
                }
            }

            session.TickRun(Time.fixedDeltaTime, currentRunSpeed * Time.fixedDeltaTime);
        }

        private void Update()
        {
            if (session == null || !session.IsPlaying || session.IsPaused || session.IsGameOver) return;
            float dt = Time.deltaTime;

            bool riding = IsRidingBoat;
            if (riding)
            {
                if (boatRideTimer > 0f) boatRideTimer = Mathf.Max(0f, boatRideTimer - dt);
                if (boatMountVisual != null && !boatMountVisual.gameObject.activeSelf)
                {
                    boatMountVisual.gameObject.SetActive(true);
                }
                UpdateBoatDamageVisual();
                if (isGrounded)
                {
                    wakeSprayTimer -= dt;
                    if (wakeSprayTimer <= 0f)
                    {
                        wakeSprayTimer = 0.085f;
                        PlayFootSnow(5, groundCheckY + 0.06f);
                    }
                }
            }
            else
            {
                boatRideTimer = 0f;
                if (boatMountVisual != null && boatMountVisual.gameObject.activeSelf)
                {
                    boatMountVisual.gameObject.SetActive(false);
                }
            }

            if (invulnTimer > 0f)
            {
                invulnTimer -= dt;
                float blink = Mathf.Sin(invulnTimer * 28f) > 0f ? 0.42f : 1f;
                SetPartAlpha(invulnTimer > 0f ? blink : 1f);
            }

            if (throwAnimTimer > 0f) throwAnimTimer -= dt;
            if (doubleJumpFlipTimer > 0f) doubleJumpFlipTimer = Mathf.Max(0f, doubleJumpFlipTimer - dt);
            if (jumpBufferTimer > 0f) jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);
            UpdatePuppetPose(dt);
        }

        public bool TakeHit(int damage)
        {
            if (session == null || !session.IsPlaying || session.IsPaused || session.IsGameOver) return false;
            if (invulnTimer > 0f) return false;

            invulnTimer = hitInvulnSeconds;
            if (session.TryAbsorbBoatHit(out bool boatBroke))
            {
                if (boatBroke)
                {
                    boatRideTimer = 0f;
                    if (boatMountVisual != null) boatMountVisual.gameObject.SetActive(false);
                    PlayFootSnow(20, transform.position.y + 0.2f);
                    PlaySfx(hurtClip, 0.65f);
                }
                else
                {
                    PlaySfx(hurtClip, 0.52f);
                }
                UpdateBoatDamageVisual();
                BoatHitAbsorbed?.Invoke(boatBroke);
                return true;
            }

            PlaySfx(hurtClip, 0.8f);
            session.ApplyDamage(damage);
            return true;
        }

        private void UpdateBoatDamageVisual()
        {
            if (boatMountVisual != null && boatMountRenderer == null)
                boatMountRenderer = boatMountVisual.GetComponent<SpriteRenderer>();
            if (boatMountRenderer == null) return;

            bool damaged = session != null && session.IsBoatBoostActive && session.BoatDurability == 1;
            boatMountRenderer.color = damaged ? new Color(1f, 0.72f, 0.48f, 1f) : Color.white;
        }

        private void HandleJump()
        {
            if (session == null || !session.IsPlaying || session.IsPaused || session.IsGameOver) return;
            if (!isGrounded)
            {
                HandleDoubleJump();
                return;
            }

            isGrounded = false;
            airJumpsRemaining = 1;
            if (gestureSource != null) gestureSource.CanTriggerAirJump = true;
            pendingJumpVelocity = jumpVelocity;
            PlayFootSnow(14, groundCheckY + 0.05f);
            PlaySfx(jumpClip, 0.72f);
        }

        private void HandleDoubleJump()
        {
            if (session == null || !session.IsPlaying || session.IsPaused || session.IsGameOver) return;
            if (isGrounded)
            {
                HandleJump();
                return;
            }
            if (airJumpsRemaining <= 0)
            {
                jumpBufferTimer = LandingJumpBufferSeconds;
                return;
            }

            jumpBufferTimer = 0f;

            airJumpsRemaining--;
            doubleJumpFlipTimer = DoubleJumpFlipDuration;
            if (gestureSource != null) gestureSource.CanTriggerAirJump = airJumpsRemaining > 0;
            pendingJumpVelocity = doubleJumpVelocity;
            PlayFootSnow(18, transform.position.y + 0.05f);
            PlaySfx(doubleJumpClip != null ? doubleJumpClip : jumpClip, 0.78f);
        }

        private void HandleThrow()
        {
            if (session == null || !session.IsPlaying || session.IsPaused || session.IsGameOver) return;

            Vector3 origin = frontArmPart != null
                ? frontArmPart.position + new Vector3(0.45f, 0.1f, 0f)
                : transform.position + new Vector3(0.65f, 1.05f, 0f);

            // Slight upward arc compensating gravity over typical obstacle throw distance
            Vector2 vel = new Vector2(currentRunSpeed + projectileSpeed, 1.45f);
            if (onThrowRequested != null && onThrowRequested(origin, vel))
            {
                throwAnimTimer = 0.24f;
                PlaySfx(throwClip, 0.7f);
            }
        }

        private void UpdatePuppetPose(float dt)
        {
            runCyclePhase += dt * (currentRunSpeed * 2.35f);
            float swing = Mathf.Sin(runCyclePhase);
            float counterSwing = Mathf.Sin(runCyclePhase + Mathf.PI);
            bool ridingBoat = IsRidingBoat;
            float boatWave = Mathf.Sin(runCyclePhase * 0.65f);
            float bounce = isGrounded
                ? (ridingBoat ? Mathf.Abs(boatWave) * 0.08f : Mathf.Abs(swing) * 0.06f)
                : 0f;
            bool isFlipping = !isGrounded && doubleJumpFlipTimer > 0f;

            if (visualRoot != null)
            {
                float angleZ;
                if (isFlipping)
                {
                    float progress = 1f - Mathf.Clamp01(doubleJumpFlipTimer / DoubleJumpFlipDuration);
                    float eased = Mathf.SmoothStep(0f, 1f, progress);
                    angleZ = -360f * eased;
                }
                else if (isGrounded)
                {
                    angleZ = ridingBoat ? -boatWave * 3.2f : -swing * 2.5f;
                }
                else
                {
                    // Nhảy lần 1 giữ thân thẳng đứng hướng lên thay vì chúi về phía trước.
                    angleZ = 0f;
                }

                Quaternion rot = Quaternion.Euler(0f, 0f, angleZ);
                visualRoot.localRotation = rot;
                visualRoot.localPosition = new Vector3(0f, bounce, 0f) + VisualCenterPivot - (rot * VisualCenterPivot);
            }

            if (headPart != null)
            {
                float headNod = isGrounded
                    ? (ridingBoat ? boatWave * 2.5f : Mathf.Sin(runCyclePhase * 2f) * 3f)
                    : (isFlipping ? 6f : Mathf.Clamp(rb.linearVelocity.y * 0.25f, -2f, 4f));
                headPart.localRotation = Quaternion.Euler(0f, 0f, headNod);
            }

            if (frontLegPart != null)
            {
                float fLeg = isGrounded ? (ridingBoat ? 8f : swing * 34f) : (isFlipping ? 32f : 12f);
                frontLegPart.localRotation = Quaternion.Euler(0f, 0f, fLeg);
            }
            if (backLegPart != null)
            {
                float bLeg = isGrounded ? (ridingBoat ? -8f : counterSwing * 32f) : (isFlipping ? -24f : -10f);
                backLegPart.localRotation = Quaternion.Euler(0f, 0f, bLeg);
            }
            if (backArmPart != null)
            {
                float bArm = isGrounded ? (ridingBoat ? 18f + boatWave * 8f : swing * 28f) : (isFlipping ? 42f : 34f);
                backArmPart.localRotation = Quaternion.Euler(0f, 0f, bArm);
            }

            if (frontArmPart != null)
            {
                if (throwAnimTimer > 0f)
                {
                    if (frontArmRenderer != null && throwArmSprite != null) frontArmRenderer.sprite = throwArmSprite;
                    float punchProgress = 1f - (throwAnimTimer / 0.24f);
                    frontArmPart.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(32f, -12f, punchProgress));
                }
                else
                {
                    if (frontArmRenderer != null && idleArmSprite != null) frontArmRenderer.sprite = idleArmSprite;
                    float fArm = isGrounded ? (ridingBoat ? 22f - boatWave * 8f : counterSwing * 26f) : (isFlipping ? 48f : 38f);
                    frontArmPart.localRotation = Quaternion.Euler(0f, 0f, fArm);
                }
            }
        }

        private void PlayFootSnow(int count, float worldY)
        {
            if (footSnowBurst == null) return;
            footSnowBurst.transform.position = new Vector3(transform.position.x, worldY, 0f);
            footSnowBurst.Emit(count);
        }

        private void PlaySfx(AudioClip clip, float volume)
        {
            if (clip == null || sfxSource == null) return;
            if (PlayerPrefs.GetInt("Nordic_Audio_Muted", 0) == 1) return;
            sfxSource.PlayOneShot(clip, volume);
        }

        private void SetPartAlpha(float alpha)
        {
            for (int i = 0; i < allPartRenderers.Length; i++)
            {
                if (allPartRenderers[i] == null) continue;
                Color c = allPartRenderers[i].color;
                c.a = alpha;
                allPartRenderers[i].color = c;
            }
        }
    }
}
