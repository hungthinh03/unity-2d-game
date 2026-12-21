using NordicPlatformer.UI;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>
    /// Animates the painted Nordic cow resting by the mossy HouseBank hut with expressive
    /// grass-nibbling head dips, rhythmic mouth-grass chewing, torso breathing, and tail flicks.
    /// </summary>
    [DefaultExecutionOrder(228)]
    public sealed class Map1BackgroundCow : MonoBehaviour
    {
        private enum Phase
        {
            ChewIdle = 0,
            DipToGraze = 1,
            PullTug = 2,
            LookChew = 3,
        }

        [Header("Articulated Cow Parts")]
        [SerializeField] private Transform bodyPivot;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform mouthGrassPivot;
        [SerializeField] private Transform tailPivot;
        [SerializeField] private float phaseSeed;

        private Phase phase = Phase.ChewIdle;
        private float elapsed;
        private float phaseTimer;
        private float phaseDuration = 2.4f;
        private float chewPhase;
        private float headAngleDeg;
        private float bodyRockDeg;
        private float tailAngleDeg;
        private float grassSquashY = 1f;
        private float grassSwingDeg;
        private int stepCount;
        private uint rngState = 1u;
        private bool reducedMotion;
        private bool initialized;

        private Vector3 bodyRestLocalPos;
        private Vector3 headRestLocalPos = new Vector3(-0.20f, 0.29f, 0f);
        private Vector3 grassRestLocalPos = new Vector3(-0.52f, -0.02f, 0f);
        private Vector3 tailRestLocalPos = new Vector3(0.46f, 0.17f, 0f);

        public string CurrentPhaseName => phase.ToString();
        public float CurrentHeadAngleDeg => headAngleDeg;
        public float CurrentTailAngleDeg => tailAngleDeg;
        public float CurrentGrassScaleY => grassSquashY;
        public int CurrentStepCount => stepCount;

        public void Configure(
            Transform body,
            Transform head,
            Transform mouthGrass,
            Transform tail,
            float seed)
        {
            bodyPivot = body;
            headPivot = head;
            mouthGrassPivot = mouthGrass;
            tailPivot = tail;
            phaseSeed = seed;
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

            if (bodyPivot != null) bodyRestLocalPos = bodyPivot.localPosition;
            if (headPivot != null) headRestLocalPos = headPivot.localPosition;
            if (mouthGrassPivot != null) grassRestLocalPos = mouthGrassPivot.localPosition;
            if (tailPivot != null) tailRestLocalPos = tailPivot.localPosition;

            uint hash = (uint)(Mathf.Abs(Mathf.RoundToInt((transform.position.x * 89f + phaseSeed * 211f) * 10f)) + 97);
            rngState = hash | 1u;
            elapsed = Mathf.Repeat(Mathf.Abs(phaseSeed) * 3.1f, 12f);
            phase = NextFloat() < 0.5f ? Phase.ChewIdle : Phase.DipToGraze;
            phaseDuration = DurationFor(phase);
            phaseTimer = NextRange(0.1f, phaseDuration * 0.45f);
            stepCount = 0;

            ApplyTransforms();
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
                headAngleDeg = 0f;
                bodyRockDeg = 0f;
                tailAngleDeg = 0f;
                grassSquashY = 1f;
                grassSwingDeg = 0f;
                ApplyTransforms();
                return;
            }

            phaseTimer += dt;
            float u = Mathf.Clamp01(phaseTimer / Mathf.Max(0.1f, phaseDuration));

            float targetHead = 0f;
            float targetBodyRock = 0f;
            float targetTail = 0f;
            float targetGrassY = 1f;
            float targetGrassSwing = 0f;

            switch (phase)
            {
                case Phase.ChewIdle:
                {
                    float chewWave = Mathf.Sin(chewPhase * 15.5f);
                    targetHead = -2.2f + chewWave * 2.1f;
                    targetBodyRock = Mathf.Sin(elapsed * 2.1f) * 0.7f;
                    targetGrassY = 0.88f + chewWave * 0.14f;
                    targetGrassSwing = Mathf.Sin(chewPhase * 9.5f) * 7.5f;
                    targetTail = Mathf.Sin(elapsed * 2.8f + phaseSeed) * 14f + 8f;
                    break;
                }
                case Phase.DipToGraze:
                {
                    float dip = Mathf.Sin(u * Mathf.PI);
                    float nibble = Mathf.Sin(chewPhase * 20f) * 2.4f * dip;
                    targetHead = 16.5f * dip + nibble;
                    targetBodyRock = 1.6f * dip;
                    targetGrassY = Mathf.Lerp(0.95f, 0.78f, dip) + Mathf.Sin(chewPhase * 18f) * 0.08f;
                    targetGrassSwing = Mathf.Sin(chewPhase * 14f) * 8f - 6f * dip;
                    targetTail = Mathf.Lerp(4f, -10f, dip);
                    break;
                }
                case Phase.PullTug:
                {
                    float snap = Mathf.Sin(u * Mathf.PI);
                    targetHead = -5.5f * snap + Mathf.Sin(chewPhase * 22f) * 1.8f;
                    targetBodyRock = -1.2f * snap;
                    targetGrassY = 1.08f - 0.12f * Mathf.Cos(chewPhase * 18f);
                    targetGrassSwing = -9f * snap + Mathf.Sin(chewPhase * 16f) * 7f;
                    targetTail = 34f * Mathf.Sin(u * Mathf.PI);
                    break;
                }
                case Phase.LookChew:
                {
                    float lift = Mathf.Sin(u * Mathf.PI);
                    float chew = Mathf.Sin(chewPhase * 14f);
                    targetHead = -7.5f * lift + chew * 1.6f;
                    targetBodyRock = -0.8f * lift;
                    targetGrassY = 0.86f + chew * 0.14f;
                    targetGrassSwing = 6f * lift + chew * 7f;
                    targetTail = Mathf.Max(0f, Mathf.Sin(u * Mathf.PI * 2f)) * 38f;
                    break;
                }
            }

            float k = 1f - Mathf.Exp(-10.5f * dt);
            headAngleDeg = Mathf.Lerp(headAngleDeg, targetHead, k);
            bodyRockDeg = Mathf.Lerp(bodyRockDeg, targetBodyRock, k);
            tailAngleDeg = Mathf.Lerp(tailAngleDeg, targetTail, 1f - Mathf.Exp(-12f * dt));
            grassSquashY = Mathf.Lerp(grassSquashY, targetGrassY, 1f - Mathf.Exp(-14f * dt));
            grassSwingDeg = Mathf.Lerp(grassSwingDeg, targetGrassSwing, k);

            if (phaseTimer >= phaseDuration)
                AdvancePhase();

            ApplyTransforms();
        }

        private void AdvancePhase()
        {
            phaseTimer = 0f;
            float roll = NextFloat();

            phase = phase switch
            {
                Phase.ChewIdle => roll < 0.65f ? Phase.DipToGraze : Phase.LookChew,
                Phase.DipToGraze => Phase.PullTug,
                Phase.PullTug => roll < 0.55f ? Phase.ChewIdle : Phase.LookChew,
                _ => roll < 0.60f ? Phase.ChewIdle : Phase.DipToGraze,
            };

            phaseDuration = DurationFor(phase);
        }

        private float DurationFor(Phase p) => p switch
        {
            Phase.ChewIdle => NextRange(1.8f, 3.2f),
            Phase.DipToGraze => NextRange(1.5f, 2.3f),
            Phase.PullTug => NextRange(0.75f, 1.15f),
            Phase.LookChew => NextRange(1.4f, 2.4f),
            _ => 2.0f,
        };

        private void ApplyTransforms()
        {
            float breathe = 1f + Mathf.Sin(elapsed * 2.1f + phaseSeed) * 0.014f;
            if (bodyPivot != null)
            {
                bodyPivot.localPosition = bodyRestLocalPos;
                bodyPivot.localScale = new Vector3(1f + (1f - breathe) * 0.4f, breathe, 1f);
                bodyPivot.localRotation = Quaternion.Euler(0f, 0f, bodyRockDeg);
            }

            if (headPivot != null)
            {
                headPivot.localPosition = headRestLocalPos;
                // Note: snout faces LEFT (-X), so +Z rotates counterclockwise = snout pitches DOWN toward grass!
                headPivot.localRotation = Quaternion.Euler(0f, 0f, headAngleDeg);
            }

            if (mouthGrassPivot != null)
            {
                float munchLift = Mathf.Sin(chewPhase * 15.5f) * 0.012f;
                mouthGrassPivot.localPosition = grassRestLocalPos + new Vector3(0f, munchLift, 0f);
                mouthGrassPivot.localScale = new Vector3(1f, grassSquashY, 1f);
                mouthGrassPivot.localRotation = Quaternion.Euler(0f, 0f, grassSwingDeg);
            }

            if (tailPivot != null)
            {
                tailPivot.localPosition = tailRestLocalPos;
                // Tail extends RIGHT (+X), so +Z swings tail UP and OUTWARD!
                tailPivot.localRotation = Quaternion.Euler(0f, 0f, tailAngleDeg);
            }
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
