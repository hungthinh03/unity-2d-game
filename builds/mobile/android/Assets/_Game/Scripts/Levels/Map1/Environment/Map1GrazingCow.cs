using NordicPlatformer.Player;
using NordicPlatformer.UI;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>
    /// Animates peaceful Nordic pasture cows that amble along ground contours,
    /// bend down to graze meadow grass, chew/look around, and give a playful little startle hop near the player.
    /// </summary>
    [DefaultExecutionOrder(225)]
    public sealed class Map1GrazingCow : MonoBehaviour
    {
        private enum State
        {
            Graze = 0,
            ChewLook = 1,
            Stroll = 2,
            StartleHop = 3,
        }

        [Header("Rig & Sprites")]
        [SerializeField] private Transform bodyPivot;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Sprite standSprite;
        [SerializeField] private Sprite[] walkSprites;

        [Header("Pasture Bounds & Terrain")]
        [SerializeField] private float minX;
        [SerializeField] private float maxX;
        [SerializeField] private float footSink = 0.03f;
        [SerializeField, Min(0.1f)] private float strollSpeed = 0.62f;
        [SerializeField] private float scaleMagnitude = 0.56f;
        [SerializeField] private bool facingRight = true;
        [SerializeField] private float phaseSeed;

        [Header("Player Reaction")]
        [SerializeField] private PlayerMovement player;
        [SerializeField, Min(0.5f)] private float startleRadius = 1.9f;
        [SerializeField, Min(1f)] private float startleCooldown = 6.5f;

        private State state = State.Graze;
        private float facingSign = 1f;
        private float elapsed;
        private float stateTimer;
        private float stateDuration = 2.4f;
        private float startleCooldownRemaining;
        private float hopHeight;
        private float headTiltDeg;
        private float chewPhase;
        private int groundMask;
        private int stepCount;
        private uint rngState = 1u;
        private bool reducedMotion;
        private bool initialized;

        public string CurrentStateName => state.ToString();
        public int CurrentStepCount => stepCount;
        public float CurrentBodyTiltDeg => headTiltDeg;
        public float CurrentFacingSign => facingSign;

        public void Configure(
            Transform pivot,
            SpriteRenderer sr,
            Sprite idleSprite,
            Sprite[] walkFrames,
            float patrolMinX,
            float patrolMaxX,
            float targetScale,
            bool startFacingRight,
            float seed,
            PlayerMovement hero)
        {
            bodyPivot = pivot;
            bodyRenderer = sr;
            standSprite = idleSprite;
            walkSprites = walkFrames;
            minX = Mathf.Min(patrolMinX, patrolMaxX);
            maxX = Mathf.Max(patrolMinX, patrolMaxX);
            scaleMagnitude = Mathf.Max(0.15f, targetScale);
            facingRight = startFacingRight;
            phaseSeed = seed;
            player = hero;
            initialized = false;
            InitializeIfNeeded();
        }

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            reducedMotion = PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1;
            InitializeIfNeeded();
        }

        private void InitializeIfNeeded()
        {
            if (initialized) return;
            initialized = true;

            if (bodyPivot == null)
                bodyPivot = transform;
            if (bodyRenderer == null)
                bodyRenderer = GetComponentInChildren<SpriteRenderer>();

            int layer = LayerMask.NameToLayer("Ground");
            groundMask = layer >= 0 ? 1 << layer : Physics2D.DefaultRaycastLayers;

            if (maxX <= minX)
            {
                minX = transform.position.x - 1.2f;
                maxX = transform.position.x + 1.2f;
            }

            uint hash = (uint)(Mathf.Abs(Mathf.RoundToInt((transform.position.x * 71f + phaseSeed * 197f) * 10f)) + 53);
            rngState = hash | 1u;
            facingSign = facingRight ? 1f : -1f;
            elapsed = Mathf.Repeat(Mathf.Abs(phaseSeed) * 2.9f, 10f);
            state = NextFloat() < 0.55f ? State.Graze : State.Stroll;
            stateDuration = DurationFor(state);
            stateTimer = NextRange(0.1f, stateDuration * 0.45f);
            startleCooldownRemaining = NextRange(1.0f, 3.0f);
            stepCount = 0;

            if (standSprite == null && bodyRenderer != null)
                standSprite = bodyRenderer.sprite;

            ApplyVisuals(trotBob: 0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt > 0f)
                StepSimulation(Mathf.Min(dt, 0.05f));
        }

        public void StepSimulation(float dt)
        {
            InitializeIfNeeded();
            if (dt <= 0f || bodyPivot == null) return;

            elapsed += dt;
            chewPhase += dt;
            stepCount++;

            if (reducedMotion)
            {
                headTiltDeg = Mathf.Lerp(headTiltDeg, 0f, 1f - Mathf.Exp(-6f * dt));
                hopHeight = 0f;
                if (bodyRenderer != null && standSprite != null)
                    bodyRenderer.sprite = standSprite;
                ApplyVisuals(trotBob: 0f);
                return;
            }

            if (startleCooldownRemaining > 0f)
                startleCooldownRemaining = Mathf.Max(0f, startleCooldownRemaining - dt);

            if (state != State.StartleHop && startleCooldownRemaining <= 0f && player != null)
            {
                Vector2 delta = player.transform.position - transform.position;
                if (delta.sqrMagnitude <= startleRadius * startleRadius)
                {
                    state = State.StartleHop;
                    stateTimer = 0f;
                    stateDuration = 0.52f;
                    startleCooldownRemaining = startleCooldown;
                    if (Mathf.Abs(delta.x) > 0.2f)
                        facingSign = delta.x < 0f ? -1f : 1f;
                }
            }

            stateTimer += dt;
            float u = Mathf.Clamp01(stateTimer / Mathf.Max(0.1f, stateDuration));
            float targetTilt = 0f;
            float trotBob = 0f;

            switch (state)
            {
                case State.Graze:
                {
                    if (bodyRenderer != null && standSprite != null)
                        bodyRenderer.sprite = standSprite;

                    float dip = Mathf.Sin(Mathf.Min(1f, u * 1.15f) * Mathf.PI);
                    float munch = Mathf.Sin(chewPhase * 15.5f) * 2.1f * dip;
                    targetTilt = -9.5f * Mathf.Clamp01(dip * 1.35f) + munch;
                    break;
                }
                case State.ChewLook:
                {
                    if (bodyRenderer != null && standSprite != null)
                        bodyRenderer.sprite = standSprite;

                    targetTilt = 3.2f * Mathf.Sin(u * Mathf.PI) + Mathf.Sin(chewPhase * 9f) * 0.9f;
                    break;
                }
                case State.Stroll:
                {
                    float nextX = transform.position.x + facingSign * strollSpeed * dt;
                    if (nextX >= maxX)
                    {
                        nextX = maxX;
                        facingSign = -1f;
                    }
                    else if (nextX <= minX)
                    {
                        nextX = minX;
                        facingSign = 1f;
                    }

                    float groundY = SampleGroundY(nextX, transform.position.y);
                    transform.position = new Vector3(nextX, groundY - footSink, transform.position.z);

                    if (walkSprites != null && walkSprites.Length > 0 && bodyRenderer != null)
                    {
                        int frame = Mathf.FloorToInt(elapsed * 5.8f) % walkSprites.Length;
                        bodyRenderer.sprite = walkSprites[frame];
                    }

                    trotBob = Mathf.Abs(Mathf.Sin(elapsed * 5.8f * Mathf.PI)) * 0.032f;
                    targetTilt = Mathf.Sin(elapsed * 5.8f * Mathf.PI) * 1.8f;
                    break;
                }
                case State.StartleHop:
                {
                    if (bodyRenderer != null && standSprite != null)
                        bodyRenderer.sprite = standSprite;

                    hopHeight = Mathf.Sin(u * Mathf.PI) * 0.16f;
                    targetTilt = 6.5f * Mathf.Sin(u * Mathf.PI);
                    break;
                }
            }

            if (state != State.StartleHop)
                hopHeight = Mathf.Lerp(hopHeight, 0f, 1f - Mathf.Exp(-14f * dt));

            headTiltDeg = Mathf.Lerp(headTiltDeg, targetTilt, 1f - Mathf.Exp(-10f * dt));

            if (stateTimer >= stateDuration)
                TransitionNextState();

            ApplyVisuals(trotBob);
        }

        private void TransitionNextState()
        {
            stateTimer = 0f;
            float roll = NextFloat();

            state = state switch
            {
                State.Graze => roll < 0.45f ? State.ChewLook : State.Stroll,
                State.ChewLook => roll < 0.65f ? State.Graze : State.Stroll,
                State.Stroll => roll < 0.72f ? State.Graze : State.ChewLook,
                _ => State.ChewLook,
            };

            if (state == State.ChewLook && NextFloat() < 0.35f)
                facingSign = -facingSign;

            stateDuration = DurationFor(state);
        }

        private float DurationFor(State s) => s switch
        {
            State.Graze => NextRange(2.1f, 3.6f),
            State.ChewLook => NextRange(1.0f, 1.8f),
            State.Stroll => NextRange(1.8f, 3.2f),
            State.StartleHop => 0.52f,
            _ => 2.0f,
        };

        private float SampleGroundY(float x, float referenceY)
        {
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, referenceY + 1.4f), Vector2.down, 3.6f, groundMask);
            if (hit.collider != null && !hit.collider.isTrigger)
                return hit.point.y;
            return referenceY + footSink;
        }

        private void ApplyVisuals(float trotBob)
        {
            float breathe = 1f + Mathf.Sin(elapsed * 2.2f + phaseSeed) * 0.014f;
            float dipFactor = Mathf.Clamp01(-headTiltDeg / 10f);
            float sx = scaleMagnitude * facingSign * (1f + dipFactor * 0.025f);
            float sy = scaleMagnitude * breathe * (1f - dipFactor * 0.045f);

            bodyPivot.localScale = new Vector3(sx, sy, 1f);
            bodyPivot.localPosition = new Vector3(0f, hopHeight + trotBob - dipFactor * 0.055f, 0f);
            bodyPivot.localRotation = Quaternion.Euler(0f, 0f, headTiltDeg * facingSign);
        }

        private float NextFloat()
        {
            rngState ^= rngState << 13;
            rngState ^= rngState >> 17;
            rngState ^= rngState << 5;
            return (rngState & 0x00FFFFFFu) / 16777216f;
        }

        private float NextRange(float min, float max) => Mathf.Lerp(min, max, NextFloat());
    }
}
