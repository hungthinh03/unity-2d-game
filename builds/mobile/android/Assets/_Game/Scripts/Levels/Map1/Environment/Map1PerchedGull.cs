using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>
    /// Articulated, lively idle animator for Nordic coastal seagulls across Map 1.
    /// Supports cozy sitting, periscope neck stretching ("vươn cổ"), curious rapid head
    /// turns &amp; pecks ("quay đầu"), wide-beak squawking with flapping wings ("vỗ cánh"),
    /// blinks, and playful little flutter-hops on standing perches.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map1PerchedGull : MonoBehaviour
    {
        public enum GullRole
        {
            CozySitter = 0,
            TallLookout = 1,
            SquawkyFlapper = 2,
            CuriousLooker = 3,
            HoppyPercher = 4,
        }

        private enum State
        {
            CozyIdle = 0,
            NeckStretch = 1,
            HeadLook = 2,
            SquawkFlap = 3,
            PeckBob = 4,
            WingFlutter = 5,
            Hop = 6,
        }

        [Header("Sprites (PerchedGullParts_0..9)")]
        [SerializeField] private Sprite bodySprite;
        [SerializeField] private Sprite neckSprite;
        [SerializeField] private Sprite headIdleSprite;
        [SerializeField] private Sprite headSquawkSprite;
        [SerializeField] private Sprite headBlinkSprite;
        [SerializeField] private Sprite wingRestSprite;
        [SerializeField] private Sprite wingUpSprite;
        [SerializeField] private Sprite wingDownSprite;
        [SerializeField] private Sprite legsSprite;
        [SerializeField] private Sprite nestSprite;

        [Header("Hierarchy References")]
        [SerializeField] private Transform bodyPivot;
        [SerializeField] private Transform neckPivot;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform wingPivot;
        [SerializeField] private Transform legsTransform;
        [SerializeField] private Transform nestTransform;

        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer neckRenderer;
        [SerializeField] private SpriteRenderer headRenderer;
        [SerializeField] private SpriteRenderer wingRenderer;
        [SerializeField] private SpriteRenderer legsRenderer;
        [SerializeField] private SpriteRenderer nestRenderer;

        [Header("Perch Behavior")]
        [SerializeField] private GullRole role = GullRole.CuriousLooker;
        [SerializeField] private bool showLegs = true;
        [SerializeField] private bool showNest = false;
        [SerializeField] private bool allowHop = false;
        [SerializeField] private bool allowTurnBody = false;
        [SerializeField] private bool defaultFacingLeft = false;
        [SerializeField] private float phaseSeed = 0f;
        [SerializeField] [Range(0.2f, 2.2f)] private float maxStretchScale = 1.65f;
        [SerializeField] private Color tint = Color.white;

        private const float NeckAttachLocalX = 0.0625f;
        private const float NeckAttachLocalY = 0.3125f;
        private const float NeckEffectiveLength = 0.640f;
        private const float StandingBodyOffsetY = 0.228f;
        private const float SittingBodyOffsetY = 0.015f;

        private State _state = State.CozyIdle;
        private float _elapsed;
        private float _stateTimer;
        private float _stateDuration = 1.6f;
        private float _blinkTimer;
        private float _blinkCooldown = 2.4f;
        private float _neckScale = 0.45f;
        private float _targetNeckScale = 0.45f;
        private float _neckTiltDeg;
        private float _headTiltDeg;
        private float _headSign = 1f;
        private float _bodyFacingSign = 1f;
        private float _lookFlipCooldown;
        private float _hopHeight;
        private float _wingAngleDeg;
        private int _stepCount;
        private uint _rngState = 1u;

        public void ConfigureRig(
            Sprite body, Sprite neck, Sprite headIdle, Sprite headSquawk, Sprite headBlink,
            Sprite wingRest, Sprite wingUp, Sprite wingDown, Sprite legs, Sprite nest,
            Transform bodyPivotTf, Transform neckPivotTf, Transform headPivotTf, Transform wingPivotTf,
            Transform legsTf, Transform nestTf,
            SpriteRenderer bodySr, SpriteRenderer neckSr, SpriteRenderer headSr,
            SpriteRenderer wingSr, SpriteRenderer legsSr, SpriteRenderer nestSr,
            GullRole gullRole, bool hasLegs, bool hasNest, bool canHop, bool canTurnBody,
            bool startFacingLeft, float seed, float stretchMax, Color birdTint)
        {
            bodySprite = body;
            neckSprite = neck;
            headIdleSprite = headIdle;
            headSquawkSprite = headSquawk;
            headBlinkSprite = headBlink;
            wingRestSprite = wingRest;
            wingUpSprite = wingUp;
            wingDownSprite = wingDown;
            legsSprite = legs;
            nestSprite = nest;

            bodyPivot = bodyPivotTf;
            neckPivot = neckPivotTf;
            headPivot = headPivotTf;
            wingPivot = wingPivotTf;
            legsTransform = legsTf;
            nestTransform = nestTf;

            bodyRenderer = bodySr;
            neckRenderer = neckSr;
            headRenderer = headSr;
            wingRenderer = wingSr;
            legsRenderer = legsSr;
            nestRenderer = nestSr;

            role = gullRole;
            showLegs = hasLegs;
            showNest = hasNest;
            allowHop = canHop;
            allowTurnBody = canTurnBody;
            defaultFacingLeft = startFacingLeft;
            phaseSeed = seed;
            maxStretchScale = stretchMax;
            tint = birdTint;

            InitializeRuntime();
            ApplySpritesAndTint();
            StepSimulation(0f);
        }

        private void Awake()
        {
            InitializeRuntime();
            ApplySpritesAndTint();
        }

        private void OnEnable()
        {
            if (_rngState <= 1u)
                InitializeRuntime();
        }

        private void InitializeRuntime()
        {
            uint hash = (uint)(Mathf.Abs(Mathf.RoundToInt((transform.position.x * 97f + transform.position.y * 53f + phaseSeed * 193f) * 10f)) + 137);
            _rngState = hash | 1u;
            _bodyFacingSign = defaultFacingLeft ? -1f : 1f;
            _headSign = 1f;
            _elapsed = Mathf.Repeat(Mathf.Abs(phaseSeed) * 3.7f, 12f);
            _blinkTimer = 0f;
            _blinkCooldown = NextRange(1.0f, 3.6f);
            _neckScale = role == GullRole.TallLookout ? NextRange(1.05f, maxStretchScale) : NextRange(0.32f, 0.56f);
            _targetNeckScale = _neckScale;
            _hopHeight = 0f;
            _lookFlipCooldown = NextRange(0.25f, 0.85f);

            // Give each gull a distinct lively starting action so flock poses vary right away
            _state = role switch
            {
                GullRole.CozySitter => NextFloat() < 0.45f ? State.HeadLook : State.CozyIdle,
                GullRole.TallLookout => State.NeckStretch,
                GullRole.SquawkyFlapper => State.SquawkFlap,
                GullRole.HoppyPercher => allowHop && NextFloat() < 0.4f ? State.Hop : State.PeckBob,
                _ => NextFloat() < 0.5f ? State.HeadLook : State.NeckStretch,
            };
            _stateTimer = NextRange(0.15f, 0.75f);
            _stateDuration = GetDurationForState(_state);
            _stepCount = 0;
        }

        private void ApplySpritesAndTint()
        {
            if (bodyRenderer != null) { bodyRenderer.sprite = bodySprite; bodyRenderer.color = tint; }
            if (neckRenderer != null) { neckRenderer.sprite = neckSprite; neckRenderer.color = tint; }
            if (headRenderer != null) { headRenderer.sprite = headIdleSprite; headRenderer.color = tint; }
            if (wingRenderer != null) { wingRenderer.sprite = wingRestSprite; wingRenderer.color = tint; }
            if (legsRenderer != null)
            {
                legsRenderer.sprite = legsSprite;
                legsRenderer.color = tint;
                legsRenderer.enabled = showLegs;
            }
            if (nestRenderer != null)
            {
                nestRenderer.sprite = nestSprite;
                nestRenderer.color = tint;
                nestRenderer.enabled = showNest;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt > 0f)
                StepSimulation(Mathf.Min(dt, 0.05f));
        }

        public void StepSimulation(float deltaTime)
        {
            if (bodyPivot == null || neckPivot == null || headPivot == null || wingPivot == null)
                return;

            bool reducedMotion = PlayerPrefs.GetInt(NordicPlatformer.UI.WorldMapUI.MotionKey, 0) == 1;
            if (reducedMotion)
            {
                ApplyReducedMotionPose();
                return;
            }

            float dt = Mathf.Max(0f, deltaTime);
            _elapsed += dt;
            _stateTimer += dt;
            _blinkCooldown -= dt;
            _lookFlipCooldown -= dt;
            _stepCount++;

            if (_blinkTimer > 0f)
                _blinkTimer = Mathf.Max(0f, _blinkTimer - dt);
            else if (_blinkCooldown <= 0f)
            {
                _blinkTimer = 0.13f;
                _blinkCooldown = NextRange(1.7f, 4.4f);
            }

            if (_stateTimer >= _stateDuration)
                PickNextState();

            float u = Mathf.Clamp01(_stateTimer / Mathf.Max(0.05f, _stateDuration));
            EvaluateState(u, dt);
            ApplyTransformPose(dt);
        }

        private void ApplyReducedMotionPose()
        {
            float baseBodyY = showLegs ? StandingBodyOffsetY : SittingBodyOffsetY;
            bodyPivot.localPosition = new Vector3(0f, baseBodyY, 0f);
            bodyPivot.localRotation = Quaternion.identity;
            bodyPivot.localScale = new Vector3(defaultFacingLeft ? -1f : 1f, 1f, 1f);

            float cozyNeck = role == GullRole.TallLookout ? Mathf.Min(1.25f, maxStretchScale) : 0.44f;
            neckPivot.localPosition = new Vector3(NeckAttachLocalX, NeckAttachLocalY, 0f);
            neckPivot.localRotation = Quaternion.identity;
            neckPivot.localScale = new Vector3(1f, cozyNeck, 1f);

            headPivot.localPosition = new Vector3(NeckAttachLocalX, NeckAttachLocalY + NeckEffectiveLength * cozyNeck, 0f);
            headPivot.localRotation = Quaternion.identity;
            headPivot.localScale = Vector3.one;

            wingPivot.localRotation = Quaternion.identity;
            if (headRenderer != null && headIdleSprite != null) headRenderer.sprite = headIdleSprite;
            if (wingRenderer != null && wingRestSprite != null) wingRenderer.sprite = wingRestSprite;
        }

        private void EvaluateState(float u, float dt)
        {
            float breathe = Mathf.Sin((_elapsed + phaseSeed) * 3.1f);
            float wiggle = Mathf.Sin((_elapsed + phaseSeed) * 8.5f);

            float targetStretch = 0.42f;
            float targetNeckTilt = breathe * 2.2f;
            float targetHeadTilt = Mathf.Sin((_elapsed + phaseSeed) * 2.1f) * 4f;
            float targetWingRot = breathe * 2.4f;
            float desiredHop = 0f;
            bool isSquawk = false;
            int wingFrame = 0; // 0=rest, 1=up, 2=down

            switch (_state)
            {
                case State.CozyIdle:
                    targetStretch = 0.30f + 0.08f * (0.5f + 0.5f * breathe);
                    targetHeadTilt = Mathf.Sin((_elapsed + phaseSeed) * 1.9f) * 5f - 3f;
                    break;

                case State.NeckStretch:
                {
                    // Springy periscope curve: rapid extend up, look around at top, playful recoil
                    float extend = Mathf.Sin(u * Mathf.PI);
                    float periscope = Mathf.Pow(Mathf.Clamp01(extend * 1.25f), 0.72f);
                    float peekMax = role == GullRole.CozySitter ? Mathf.Min(1.25f, maxStretchScale) : maxStretchScale;
                    targetStretch = Mathf.Lerp(0.38f, peekMax, periscope);
                    targetNeckTilt = Mathf.Sin(u * Mathf.PI * 2f) * 6f - 3f * periscope;
                    targetHeadTilt = Mathf.Sin(_stateTimer * 7.5f) * 8f + 4f;
                    if (u > 0.25f && u < 0.80f && _lookFlipCooldown <= 0f)
                    {
                        _headSign = -_headSign;
                        _lookFlipCooldown = NextRange(0.22f, 0.42f);
                    }
                    break;
                }

                case State.HeadLook:
                    targetStretch = 0.56f + 0.14f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f));
                    // Snappy cartoonish curious head snaps + pauses
                    if (_lookFlipCooldown <= 0f)
                    {
                        _headSign = -_headSign;
                        _lookFlipCooldown = NextRange(0.20f, 0.55f);
                    }
                    float snapPulse = Mathf.Abs(Mathf.Sin(_stateTimer * 9.5f));
                    targetHeadTilt = (_headSign > 0f ? 10f : -12f) + snapPulse * 10f;
                    targetNeckTilt = Mathf.Sin(_stateTimer * 4.5f) * 4f;
                    break;

                case State.SquawkFlap:
                {
                    isSquawk = u > 0.08f && u < 0.90f;
                    targetStretch = 0.74f + 0.24f * Mathf.Sin(u * Mathf.PI);
                    targetNeckTilt = -5f + wiggle * 4f;
                    targetHeadTilt = 16f + Mathf.Sin(_stateTimer * 18f) * 9f;
                    float flapPhase = Mathf.Repeat(_stateTimer * 8.2f, 1f);
                    wingFrame = flapPhase < 0.52f ? 1 : 2;
                    targetWingRot = wingFrame == 1 ? -14f + Mathf.Sin(_stateTimer * 24f) * 8f : 12f;
                    if (_lookFlipCooldown <= 0f && u > 0.45f && u < 0.75f && NextFloat() < 0.45f)
                    {
                        _headSign = -_headSign;
                        _lookFlipCooldown = 0.45f;
                    }
                    break;
                }

                case State.PeckBob:
                {
                    // Rapid 2-3 rhythmic downward pecks
                    float peck = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI * 3f)), 1.6f);
                    targetStretch = 0.58f + peck * 0.48f;
                    targetNeckTilt = -32f * peck;
                    targetHeadTilt = -38f * peck + 4f;
                    targetWingRot = 8f * peck;
                    break;
                }

                case State.WingFlutter:
                {
                    targetStretch = 0.48f;
                    targetNeckTilt = 4f * Mathf.Sin(_stateTimer * 14f);
                    targetHeadTilt = -6f * Mathf.Cos(_stateTimer * 12f);
                    float flutter = Mathf.Repeat(_stateTimer * 9.5f, 1f);
                    wingFrame = u < 0.78f ? (flutter < 0.5f ? 1 : 2) : 0;
                    targetWingRot = wingFrame == 1 ? -12f : (wingFrame == 2 ? 10f : 0f);
                    break;
                }

                case State.Hop:
                {
                    // Hop arc between u = 0.14 and u = 0.84, crouch before/after
                    if (u < 0.14f)
                    {
                        targetStretch = 0.30f;
                        targetNeckTilt = -10f;
                        targetWingRot = 8f;
                    }
                    else if (u <= 0.84f)
                    {
                        float hu = (u - 0.14f) / 0.70f;
                        desiredHop = Mathf.Sin(hu * Mathf.PI) * 0.28f;
                        targetStretch = 0.78f + 0.18f * Mathf.Sin(hu * Mathf.PI);
                        targetNeckTilt = -6f;
                        targetHeadTilt = 10f;
                        wingFrame = Mathf.Repeat(hu * 4.5f, 1f) < 0.55f ? 1 : 2;
                        isSquawk = hu > 0.20f && hu < 0.75f;
                    }
                    else
                    {
                        targetStretch = 0.34f;
                        targetNeckTilt = -6f;
                    }
                    break;
                }
            }

            float k = dt > 0f ? 1f - Mathf.Exp(-14f * dt) : 1f;
            _targetNeckScale = targetStretch;
            _neckScale = Mathf.Lerp(_neckScale, _targetNeckScale, k);
            _neckTiltDeg = Mathf.Lerp(_neckTiltDeg, targetNeckTilt, k);
            _headTiltDeg = Mathf.Lerp(_headTiltDeg, targetHeadTilt, k);
            _wingAngleDeg = Mathf.Lerp(_wingAngleDeg, targetWingRot, k);
            _hopHeight = Mathf.Lerp(_hopHeight, desiredHop, dt > 0f ? 1f - Mathf.Exp(-18f * dt) : 1f);

            if (headRenderer != null)
            {
                if (isSquawk && headSquawkSprite != null)
                    headRenderer.sprite = headSquawkSprite;
                else if (_blinkTimer > 0f && headBlinkSprite != null)
                    headRenderer.sprite = headBlinkSprite;
                else if (headIdleSprite != null)
                    headRenderer.sprite = headIdleSprite;
            }

            if (wingRenderer != null)
            {
                wingRenderer.sprite = wingFrame switch
                {
                    1 when wingUpSprite != null => wingUpSprite,
                    2 when wingDownSprite != null => wingDownSprite,
                    _ => wingRestSprite,
                };
            }
        }

        private void ApplyTransformPose(float dt)
        {
            float breath = Mathf.Sin((_elapsed + phaseSeed) * 3.1f);
            float baseBodyY = showLegs ? StandingBodyOffsetY : SittingBodyOffsetY;
            float squatDip = Mathf.Clamp((0.46f - _neckScale) * 0.11f, -0.025f, 0.032f);
            float bodyY = baseBodyY + _hopHeight + breath * 0.006f - squatDip;

            float hopLean = _state == State.Hop && _hopHeight > 0.04f ? Mathf.Sin((_elapsed + phaseSeed) * 16f) * 6f : 0f;
            float peckLean = _state == State.PeckBob ? _neckTiltDeg * 0.32f : 0f;
            float bodySquashY = _state == State.Hop && _hopHeight < 0.02f && (_stateTimer / _stateDuration < 0.16f || _stateTimer / _stateDuration > 0.84f)
                ? 0.90f
                : 1f + breath * 0.015f;
            float bodySquashX = (2f - bodySquashY);

            bodyPivot.localPosition = new Vector3(0f, bodyY, 0f);
            bodyPivot.localRotation = Quaternion.Euler(0f, 0f, hopLean + peckLean);
            bodyPivot.localScale = new Vector3(_bodyFacingSign * bodySquashX, bodySquashY, 1f);

            if (legsTransform != null && showLegs)
            {
                legsTransform.localPosition = new Vector3(0f, _hopHeight * 0.85f, 0f);
                legsTransform.localScale = new Vector3(_bodyFacingSign, 1f - Mathf.Clamp01(_hopHeight * 1.4f) * 0.18f, 1f);
            }

            neckPivot.localPosition = new Vector3(NeckAttachLocalX, NeckAttachLocalY, 0f);
            neckPivot.localRotation = Quaternion.Euler(0f, 0f, _neckTiltDeg);
            neckPivot.localScale = new Vector3(1f - Mathf.Max(0f, (_neckScale - 1f) * 0.12f), _neckScale, 1f);

            Vector3 neckVec = Quaternion.Euler(0f, 0f, _neckTiltDeg) * new Vector3(0f, NeckEffectiveLength * _neckScale, 0f);
            headPivot.localPosition = new Vector3(NeckAttachLocalX, NeckAttachLocalY, 0f) + neckVec;
            headPivot.localRotation = Quaternion.Euler(0f, 0f, _headTiltDeg * _headSign);
            headPivot.localScale = new Vector3(_headSign, 1f, 1f);

            wingPivot.localRotation = Quaternion.Euler(0f, 0f, _wingAngleDeg);
        }

        private void PickNextState()
        {
            _stateTimer = 0f;
            if (allowTurnBody && NextFloat() < 0.38f)
                _bodyFacingSign = -_bodyFacingSign;

            float roll = NextFloat();
            _state = role switch
            {
                GullRole.CozySitter => roll switch
                {
                    < 0.36f => State.CozyIdle,
                    < 0.62f => State.HeadLook,
                    < 0.80f => State.NeckStretch,
                    < 0.92f => State.WingFlutter,
                    _ => State.SquawkFlap,
                },
                GullRole.TallLookout => roll switch
                {
                    < 0.42f => State.NeckStretch,
                    < 0.66f => State.HeadLook,
                    < 0.80f => State.CozyIdle,
                    < 0.92f => State.PeckBob,
                    _ => State.SquawkFlap,
                },
                GullRole.SquawkyFlapper => roll switch
                {
                    < 0.38f => State.SquawkFlap,
                    < 0.60f => State.WingFlutter,
                    < 0.78f => State.NeckStretch,
                    < 0.92f => State.HeadLook,
                    _ => State.CozyIdle,
                },
                GullRole.HoppyPercher => roll switch
                {
                    < 0.32f when allowHop => State.Hop,
                    < 0.56f => State.PeckBob,
                    < 0.76f => State.HeadLook,
                    < 0.90f => State.NeckStretch,
                    _ => State.SquawkFlap,
                },
                _ => roll switch
                {
                    < 0.30f => State.HeadLook,
                    < 0.54f => State.NeckStretch,
                    < 0.72f => State.CozyIdle,
                    < 0.86f => State.PeckBob,
                    _ => State.SquawkFlap,
                },
            };

            if (_state == State.HeadLook && NextFloat() < 0.75f)
                _headSign = -_headSign;
            _stateDuration = GetDurationForState(_state);
        }

        private float GetDurationForState(State s)
        {
            return s switch
            {
                State.CozyIdle => NextRange(1.2f, 2.4f),
                State.NeckStretch => NextRange(1.5f, 2.3f),
                State.HeadLook => NextRange(1.1f, 2.0f),
                State.SquawkFlap => NextRange(0.75f, 1.30f),
                State.PeckBob => NextRange(0.85f, 1.35f),
                State.WingFlutter => NextRange(0.60f, 1.05f),
                State.Hop => NextRange(0.95f, 1.35f),
                _ => 1.5f,
            };
        }

        private float NextFloat()
        {
            _rngState = _rngState * 1664525u + 1013904223u;
            return ((_rngState >> 8) & 0x00FFFFFFu) / 16777216f;
        }

        private float NextRange(float min, float max)
        {
            return min + (max - min) * NextFloat();
        }
    }
}
