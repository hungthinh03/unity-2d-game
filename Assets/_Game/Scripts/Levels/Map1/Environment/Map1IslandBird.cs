using NordicPlatformer.UI;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>
    /// Animates a distant seabird flying in a tilted 2.5D elliptical orbit around an island spire,
    /// weaving both in front of and behind the rock silhouette with flap-then-glide wingbeats.
    /// </summary>
    [DefaultExecutionOrder(250)]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Map1IslandBird : MonoBehaviour
    {
        [Header("Island Reference & Orbit")]
        [SerializeField] private SpriteRenderer islandRenderer;
        [SerializeField] private Vector2 orbitCenterLocal = new Vector2(0f, 1.2f);
        [SerializeField] private Vector2 orbitRadii = new Vector2(3.6f, 0.85f);
        [SerializeField] private float orbitTiltDegrees = 10f;
        [SerializeField] private float swoopWaveAmplitude = 0.14f;
        [SerializeField, Min(1.5f)] private float orbitPeriodSeconds = 8.5f;
        [SerializeField] private float orbitPhase;
        [SerializeField] private bool clockwise = true;

        [Header("Depth Perspective & Tint")]
        [SerializeField] private float baseUniformScale = 0.14f;
        [SerializeField, Range(0f, 0.35f)] private float depthScaleVariation = 0.16f;
        [SerializeField] private int frontOrderOffset = 1;
        [SerializeField] private int backOrderOffset = -1;
        [SerializeField] private Color frontTint = new Color(0.92f, 0.96f, 1f, 0.94f);
        [SerializeField] private Color backTint = new Color(0.84f, 0.92f, 0.98f, 0.72f);

        [Header("Wingbeat Animation")]
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(2f)] private float flapFramesPerSecond = 11.5f;
        [SerializeField, Min(1f)] private float flapCycleSeconds = 2.6f;
        [SerializeField, Range(0.25f, 1f)] private float activeFlapRatio = 0.65f;
        [SerializeField] private int glideFrameIndex = 2;

        SpriteRenderer birdRenderer;
        float age;
        bool initialized;
        bool reducedMotion;

        public void Configure(
            SpriteRenderer hostIsland,
            Sprite[] flapFrames,
            Vector2 centerLocal,
            Vector2 radii,
            float tiltDeg,
            float swoopAmp,
            float periodSeconds,
            float initialPhase,
            bool flyClockwise,
            float scale,
            Color frontColor,
            Color backColor,
            float flapFps = 11.5f,
            float wingCycleSec = 2.6f,
            int orderFrontOffset = 1,
            int orderBackOffset = -1)
        {
            islandRenderer = hostIsland;
            frames = flapFrames;
            orbitCenterLocal = centerLocal;
            orbitRadii = radii;
            orbitTiltDegrees = tiltDeg;
            swoopWaveAmplitude = swoopAmp;
            orbitPeriodSeconds = Mathf.Max(1.5f, periodSeconds);
            orbitPhase = initialPhase;
            clockwise = flyClockwise;
            baseUniformScale = Mathf.Max(0.02f, scale);
            frontTint = frontColor;
            backTint = backColor;
            flapFramesPerSecond = Mathf.Max(2f, flapFps);
            flapCycleSeconds = Mathf.Max(1f, wingCycleSec);
            frontOrderOffset = orderFrontOffset;
            backOrderOffset = orderBackOffset;
            initialized = false;
            InitializeIfNeeded();
            StepSimulation(0f);
        }

        void Awake()
        {
            InitializeIfNeeded();
        }

        void OnEnable()
        {
            InitializeIfNeeded();
            reducedMotion = PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1;
        }

        void InitializeIfNeeded()
        {
            if (initialized) return;
            birdRenderer = GetComponent<SpriteRenderer>();
            initialized = true;
        }

        void LateUpdate()
        {
            if (reducedMotion || Time.deltaTime <= 0f) return;
            age += Time.deltaTime;
            StepSimulation(age);
        }

        /// <summary>Updates bird orbital position, rock occlusion sort order, depth scale, banking, and wing frame.</summary>
        public void StepSimulation(float elapsedSeconds)
        {
            InitializeIfNeeded();
            if (!birdRenderer) return;

            float dir = clockwise ? -1f : 1f;
            float theta = (orbitPhase + (elapsedSeconds / Mathf.Max(1.5f, orbitPeriodSeconds)) * dir) * Mathf.PI * 2f;
            float cos = Mathf.Cos(theta);
            float sin = Mathf.Sin(theta);

            // Base tilted ellipse with a secondary swoop undulation so flights weave organically over jagged spires.
            float wave = swoopWaveAmplitude * Mathf.Sin(theta * 2f + orbitPhase * Mathf.PI * 2f);
            Vector2 localEllipse = new Vector2(cos * orbitRadii.x, sin * orbitRadii.y + wave);
            float radTilt = orbitTiltDegrees * Mathf.Deg2Rad;
            float ct = Mathf.Cos(radTilt);
            float st = Mathf.Sin(radTilt);
            Vector2 rotatedOffset = new Vector2(
                localEllipse.x * ct - localEllipse.y * st,
                localEllipse.x * st + localEllipse.y * ct);

            transform.localPosition = new Vector3(orbitCenterLocal.x + rotatedOffset.x, orbitCenterLocal.y + rotatedOffset.y, 0f);

            // Tangential velocity drives facing direction and gentle banking roll into turns.
            Vector2 dLocal = new Vector2(
                -sin * orbitRadii.x * dir,
                (cos * orbitRadii.y + 2f * swoopWaveAmplitude * Mathf.Cos(theta * 2f + orbitPhase * Mathf.PI * 2f)) * dir);
            Vector2 vel = new Vector2(
                dLocal.x * ct - dLocal.y * st,
                dLocal.x * st + dLocal.y * ct);

            birdRenderer.flipX = vel.x < 0f;
            float climbBank = Mathf.Clamp((vel.y / Mathf.Max(0.4f, Mathf.Abs(vel.x) + 1.2f)) * 11f, -11f, 11f);
            transform.localRotation = Quaternion.Euler(0f, 0f, vel.x < 0f ? -climbBank : climbBank);

            // Sin(theta) > 0 passes in front of the island rock; Sin(theta) <= 0 loops behind the spires.
            float depth = sin;
            float s = baseUniformScale * (1f + depth * depthScaleVariation);
            transform.localScale = new Vector3(s, s, 1f);
            birdRenderer.color = Color.Lerp(backTint, frontTint, (depth + 1f) * 0.5f);

            if (islandRenderer)
            {
                birdRenderer.sortingLayerID = islandRenderer.sortingLayerID;
                birdRenderer.sortingOrder = islandRenderer.sortingOrder + (depth >= 0f ? frontOrderOffset : backOrderOffset);
            }

            if (frames != null && frames.Length > 0)
            {
                float wingClock = Mathf.Repeat(elapsedSeconds + orbitPhase * 3.1f, flapCycleSeconds);
                float activeSpan = flapCycleSeconds * activeFlapRatio;
                int idx = wingClock < activeSpan
                    ? Mathf.FloorToInt(wingClock * flapFramesPerSecond) % frames.Length
                    : Mathf.Clamp(glideFrameIndex, 0, frames.Length - 1);
                birdRenderer.sprite = frames[idx];
            }
        }
    }
}
