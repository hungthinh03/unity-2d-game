using NordicPlatformer.UI;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>
    /// Animates a bay fish swimming back and forth beneath the water crest and periodically
    /// leaping out of the water in a ballistic arc with surface splashes.
    /// </summary>
    [DefaultExecutionOrder(310)]
    public sealed class Map1BayFish : MonoBehaviour
    {
        enum MotionState
        {
            Swimming,
            WindUp,
            Airborne,
            Recover
        }

        [Header("Scene Links")]
        public SpriteRenderer visual;
        public SpriteRenderer[] waterBands;
        public SpriteRenderer splashVisual;
        public Sprite[] splashFrames;

        [Header("Swim Patrol")]
        public float minX = 459f;
        public float maxX = 485f;
        public float swimSpeed = 1.95f;
        public float baseDepth = 0.95f;
        public float bobAmplitude = 0.10f;
        public float bobFrequency = 2.0f;
        [Range(0f, 1f)] public float initialNormalizedPos = 0.35f;
        public bool startFacingRight = true;

        [Header("Water Leap")]
        public bool canJump = true;
        public float jumpSafeMinX;
        public float jumpSafeMaxX;
        public float jumpIntervalMin = 3.8f;
        public float jumpIntervalMax = 6.5f;
        public float initialJumpDelay = 1.6f;
        public float jumpHeight = 1.75f;
        public float jumpSpanX = 2.7f;
        public float jumpGravity = 13.5f;

        [Header("Tail Wave Shader")]
        public float swimWaveSpeed = 8.5f;
        public float swimWaveAmp = 0.045f;

        static readonly int SurfaceYId = Shader.PropertyToID("_SurfaceY");
        static readonly int SwimPhaseId = Shader.PropertyToID("_SwimPhase");
        static readonly int SwimAmpId = Shader.PropertyToID("_SwimAmp");

        MaterialPropertyBlock block;
        MotionState state;
        float posX, posY, velX, velY;
        float direction;
        float age, swimPhase, phaseSeed;
        float stateTimer, jumpCooldown;
        float splashTimer = -1f;
        float splashX;
        int baseSortingLayerId, baseSortingOrder;
        bool sortingCaptured;
        bool initialized;
        bool reducedMotion;

        void Awake()
        {
            if (!visual) visual = GetComponent<SpriteRenderer>();
            block = new MaterialPropertyBlock();
            CaptureBaseSorting();
        }

        void CaptureBaseSorting()
        {
            if (sortingCaptured || !visual) return;
            baseSortingLayerId = visual.sortingLayerID;
            baseSortingOrder = visual.sortingOrder;
            sortingCaptured = true;
        }

        void OnEnable()
        {
            reducedMotion = PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1;
            InitializeState();
        }

        void InitializeState()
        {
            if (maxX < minX) (minX, maxX) = (maxX, minX);
            direction = startFacingRight ? 1f : -1f;
            posX = Mathf.Lerp(minX, maxX, Mathf.Clamp01(initialNormalizedPos));
            float crest = SampleCrest(posX);
            posY = crest - baseDepth;
            velX = direction * swimSpeed;
            velY = 0f;
            phaseSeed = Mathf.Abs(minX * 0.37f + initialNormalizedPos * 5.3f);
            swimPhase = phaseSeed;
            jumpCooldown = Mathf.Max(0.4f, initialJumpDelay);
            state = MotionState.Swimming;
            splashTimer = -1f;
            if (splashVisual) splashVisual.sprite = null;
            initialized = true;
            ApplyVisuals(crest, 0f, swimWaveAmp);
        }

        void LateUpdate()
        {
            StepMotion(Time.deltaTime);
        }

        /// <summary>Advances swim/jump motion by <paramref name="deltaSeconds"/> and updates visuals and shader blocks.</summary>
        public void StepMotion(float deltaSeconds)
        {
            if (!initialized) InitializeState();
            if (!visual) return;

            if (reducedMotion || deltaSeconds <= 0f)
            {
                float crestStatic = SampleCrest(posX);
                ApplyVisuals(crestStatic, 0f, 0f);
                return;
            }

            float dt = Mathf.Min(deltaSeconds, 0.05f);
            age += dt;
            float crest = SampleCrest(posX);
            float prevY = posY;
            float targetPitch = 0f;
            float currentAmp = swimWaveAmp;

            switch (state)
            {
                case MotionState.Swimming:
                {
                    float speedFactor = ComputeEndEaseFactor();
                    velX = direction * swimSpeed * speedFactor;
                    posX += velX * dt;
                    if (posX >= maxX) { posX = maxX; direction = -1f; }
                    else if (posX <= minX) { posX = minX; direction = 1f; }

                    float targetY = crest - baseDepth + Mathf.Sin(age * bobFrequency + phaseSeed) * bobAmplitude;
                    targetY = Mathf.Min(targetY, crest - 0.32f);
                    float nextY = Mathf.Lerp(posY, targetY, 1f - Mathf.Exp(-7f * dt));
                    velY = (nextY - posY) / dt;
                    posY = nextY;

                    float vySlope = Mathf.Clamp(velY * 9f, -10f, 10f);
                    targetPitch = direction > 0f ? vySlope : -vySlope;
                    swimPhase += swimWaveSpeed * (0.75f + 0.35f * speedFactor) * dt;

                    jumpCooldown -= dt;
                    if (canJump && jumpCooldown <= 0f && CanLaunchJump(posX, direction))
                    {
                        state = MotionState.WindUp;
                        stateTimer = 0.28f;
                    }
                    break;
                }
                case MotionState.WindUp:
                {
                    stateTimer -= dt;
                    posX += direction * swimSpeed * 0.85f * dt;
                    posY -= 0.75f * dt;
                    targetPitch = direction > 0f ? 26f : -26f;
                    swimPhase += swimWaveSpeed * 1.85f * dt;
                    currentAmp = swimWaveAmp * 1.45f;
                    if (stateTimer <= 0f)
                    {
                        BeginLeap(SampleCrest(posX));
                    }
                    break;
                }
                case MotionState.Airborne:
                {
                    velY -= jumpGravity * dt;
                    posX += velX * dt;
                    posY += velY * dt;
                    float slope = Mathf.Atan2(velY, Mathf.Max(0.25f, Mathf.Abs(velX))) * Mathf.Rad2Deg;
                    targetPitch = direction > 0f ? slope : -slope;
                    swimPhase += swimWaveSpeed * 1.15f * dt;
                    currentAmp = swimWaveAmp * 0.72f;

                    float liveCrest = SampleCrest(posX);
                    if (prevY < liveCrest && posY >= liveCrest) TriggerSplash(posX);
                    else if (prevY >= liveCrest && posY < liveCrest) TriggerSplash(posX);

                    if (velY < 0f && posY <= liveCrest - baseDepth * 0.85f)
                    {
                        state = MotionState.Recover;
                        stateTimer = 0.42f;
                    }
                    break;
                }
                case MotionState.Recover:
                {
                    stateTimer -= dt;
                    velX = Mathf.Lerp(velX, direction * swimSpeed, 1f - Mathf.Exp(-6f * dt));
                    velY = Mathf.Lerp(velY, 0f, 1f - Mathf.Exp(-8f * dt));
                    posX += velX * dt;
                    float targetY = crest - baseDepth;
                    posY = Mathf.Lerp(posY, targetY, 1f - Mathf.Exp(-6f * dt));
                    posX = Mathf.Clamp(posX, minX, maxX);
                    targetPitch = 0f;
                    swimPhase += swimWaveSpeed * 1.1f * dt;
                    if (stateTimer <= 0f)
                    {
                        state = MotionState.Swimming;
                        jumpCooldown = Random.Range(jumpIntervalMin, jumpIntervalMax);
                    }
                    break;
                }
            }

            UpdateSplash(dt);
            ApplyVisuals(SampleCrest(posX), targetPitch, currentAmp);
        }

        float ComputeEndEaseFactor()
        {
            const float turnMargin = 0.85f;
            float distAhead = direction > 0f ? (maxX - posX) : (posX - minX);
            float distBehind = direction > 0f ? (posX - minX) : (maxX - posX);
            float minDist = Mathf.Min(distAhead, distBehind);
            if (minDist >= turnMargin) return 1f;
            return Mathf.Lerp(0.32f, 1f, Mathf.Clamp01(minDist / turnMargin));
        }

        bool CanLaunchJump(float x, float dir)
        {
            float safeMin = jumpSafeMaxX > jumpSafeMinX ? jumpSafeMinX : minX + 0.3f;
            float safeMax = jumpSafeMaxX > jumpSafeMinX ? jumpSafeMaxX : maxX - 0.3f;
            float landingX = x + dir * (jumpSpanX + 0.35f);
            return x >= safeMin && x <= safeMax && landingX >= safeMin && landingX <= safeMax;
        }

        void BeginLeap(float crest)
        {
            float rise = Mathf.Max(0.4f, (crest + jumpHeight) - posY);
            velY = Mathf.Sqrt(2f * jumpGravity * rise);
            float totalAirSeconds = 2f * velY / jumpGravity;
            velX = direction * (jumpSpanX / Mathf.Max(0.2f, totalAirSeconds));
            state = MotionState.Airborne;
        }

        void TriggerSplash(float x)
        {
            if (!splashVisual || splashFrames == null || splashFrames.Length == 0) return;
            splashX = x;
            splashTimer = 0f;
        }

        void UpdateSplash(float dt)
        {
            if (!splashVisual || splashFrames == null || splashFrames.Length == 0) return;
            if (splashTimer < 0f)
            {
                if (splashVisual.sprite != null) splashVisual.sprite = null;
                return;
            }
            splashTimer += dt;
            const float fps = 11f;
            int idx = Mathf.FloorToInt(splashTimer * fps);
            if (idx >= splashFrames.Length)
            {
                splashTimer = -1f;
                splashVisual.sprite = null;
                return;
            }
            splashVisual.sprite = splashFrames[idx];
            float crest = SampleCrest(splashX);
            splashVisual.transform.SetPositionAndRotation(
                new Vector3(splashX, crest - 0.04f, transform.position.z),
                Quaternion.identity);
        }

        void ApplyVisuals(float crest, float targetAngle, float amp)
        {
            CaptureBaseSorting();
            transform.position = new Vector3(posX, posY, transform.position.z);
            float currentZ = Mathf.DeltaAngle(0f, transform.eulerAngles.z);
            float smoothedZ = Mathf.LerpAngle(currentZ, targetAngle, 1f - Mathf.Exp(-14f * Mathf.Max(Time.deltaTime, 0.016f)));
            transform.rotation = Quaternion.Euler(0f, 0f, smoothedZ);

            visual.flipX = direction < 0f;
            // Above crest render just in front of surface foam (-2); underwater tuck cleanly behind foam (-4) and boats (Ground).
            bool aboveSurface = posY >= crest - 0.14f;
            visual.sortingLayerID = baseSortingLayerId;
            visual.sortingOrder = aboveSurface ? baseSortingOrder + 2 : baseSortingOrder;

            if (block == null) block = new MaterialPropertyBlock();
            visual.GetPropertyBlock(block);
            block.SetFloat(SurfaceYId, crest);
            block.SetFloat(SwimPhaseId, swimPhase);
            block.SetFloat(SwimAmpId, amp);
            visual.SetPropertyBlock(block);
        }

        float SampleCrest(float x)
        {
            if (waterBands == null || waterBands.Length == 0) return transform.position.y + baseDepth;
            SpriteRenderer nearest = waterBands[0];
            float bestDist = float.MaxValue;
            for (int i = 0; i < waterBands.Length; i++)
            {
                var band = waterBands[i];
                if (!band) continue;
                var b = band.bounds;
                if (x >= b.min.x && x <= b.max.x) return Map1BayEffects.Crest(band);
                float d = Mathf.Abs(x - b.center.x);
                if (d < bestDist) { bestDist = d; nearest = band; }
            }
            return nearest ? Map1BayEffects.Crest(nearest) : transform.position.y + baseDepth;
        }
    }
}
