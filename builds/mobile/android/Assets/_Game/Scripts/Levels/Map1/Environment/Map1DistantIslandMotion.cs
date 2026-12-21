using NordicPlatformer.UI;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>
    /// Animates distant background islands and reefs with bounded multi-plane depth parallax,
    /// gentle atmospheric tide/horizon swell, drifting sea mist wisps, and waterline surf glints.
    /// </summary>
    [DefaultExecutionOrder(240)]
    public sealed class Map1DistantIslandMotion : MonoBehaviour
    {
        [Header("Depth Parallax (disabled by default to keep islands anchored)")]
        [SerializeField, Range(0.1f, 1.0f)] private float horizontalParallax = 1.0f;
        [SerializeField, Range(0.05f, 1.0f)] private float verticalParallax = 1.0f;
        [SerializeField, Min(0f)] private float maxHorizontalShift;
        [SerializeField, Min(0f)] private float maxVerticalShift;

        [Header("Ambient Island & Sea Drift")]
        [SerializeField] private float swellAmplitudeY;
        [SerializeField] private float driftAmplitudeX;
        [SerializeField, Min(1f)] private float swellPeriodSeconds = 8.4f;
        [SerializeField] private float swellPhase;

        [Header("Coastal Mist & Waterline Shimmer")]
        [SerializeField] private Transform[] mistWisps;
        [SerializeField] private float[] mistSpeeds;
        [SerializeField] private float[] mistTravelRanges;
        [SerializeField] private float[] mistPhases;
        [SerializeField] private SpriteRenderer[] surfGlints;
        [SerializeField] private float surfPulseSeconds = 3.8f;

        Vector3 anchorPos;
        Vector3[] mistRestLocalPos;
        Color[] mistBaseColors;
        SpriteRenderer[] mistRenderers;
        Vector3[] glintRestScale;
        Color[] glintBaseColors;
        Camera view;
        float age;
        bool initialized;
        bool reducedMotion;

        public Vector3 AnchorPosition => anchorPos;

        public void Configure(
            float parallaxX,
            float parallaxY,
            float maxShiftX,
            float maxShiftY,
            float ambientY,
            float ambientX,
            float period,
            float phase,
            Transform[] mists,
            float[] speeds,
            float[] ranges,
            float[] phases,
            SpriteRenderer[] glints,
            float glintPeriod = 3.8f)
        {
            horizontalParallax = Mathf.Clamp(parallaxX, 0.1f, 1f);
            verticalParallax = Mathf.Clamp(parallaxY, 0.05f, 1f);
            maxHorizontalShift = Mathf.Max(0f, maxShiftX);
            maxVerticalShift = Mathf.Max(0f, maxShiftY);
            swellAmplitudeY = ambientY;
            driftAmplitudeX = ambientX;
            swellPeriodSeconds = Mathf.Max(1f, period);
            swellPhase = phase;
            mistWisps = mists;
            mistSpeeds = speeds;
            mistTravelRanges = ranges;
            mistPhases = phases;
            surfGlints = glints;
            surfPulseSeconds = Mathf.Max(0.8f, glintPeriod);
            initialized = false;
            InitializeIfNeeded();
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
            anchorPos = transform.position;
            view = Camera.main;

            if (mistWisps != null && mistWisps.Length > 0)
            {
                mistRestLocalPos = new Vector3[mistWisps.Length];
                mistRenderers = new SpriteRenderer[mistWisps.Length];
                mistBaseColors = new Color[mistWisps.Length];
                for (int i = 0; i < mistWisps.Length; i++)
                {
                    if (!mistWisps[i]) continue;
                    mistRestLocalPos[i] = mistWisps[i].localPosition;
                    mistRenderers[i] = mistWisps[i].GetComponent<SpriteRenderer>();
                    mistBaseColors[i] = mistRenderers[i] ? mistRenderers[i].color : Color.white;
                }
            }

            if (surfGlints != null && surfGlints.Length > 0)
            {
                glintRestScale = new Vector3[surfGlints.Length];
                glintBaseColors = new Color[surfGlints.Length];
                for (int i = 0; i < surfGlints.Length; i++)
                {
                    if (!surfGlints[i]) continue;
                    glintRestScale[i] = surfGlints[i].transform.localScale;
                    glintBaseColors[i] = surfGlints[i].color;
                }
            }

            initialized = true;
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            if (!view) view = Camera.main;
            Vector3? camPos = view ? view.transform.position : (Vector3?)null;
            if (reducedMotion)
            {
                StepSimulation(0f, camPos);
                return;
            }
            age += Time.deltaTime;
            StepSimulation(age, camPos);
        }

        /// <summary>Advances parallax, swell drift, mist wisps, and surf shimmer deterministically.</summary>
        public void StepSimulation(float elapsedSeconds, Vector3? simulatedCameraPos = null)
        {
            InitializeIfNeeded();

            Vector3 parallaxOffset = Vector3.zero;
            if (simulatedCameraPos.HasValue)
            {
                Vector3 camDelta = simulatedCameraPos.Value - anchorPos;
                float px = Mathf.Clamp(camDelta.x * (1f - horizontalParallax), -maxHorizontalShift, maxHorizontalShift);
                float py = Mathf.Clamp(camDelta.y * (1f - verticalParallax), -maxVerticalShift, maxVerticalShift);
                parallaxOffset = new Vector3(px, py, 0f);
            }

            float omega = (Mathf.PI * 2f) / Mathf.Max(1f, swellPeriodSeconds);
            float t = elapsedSeconds * omega + swellPhase;
            Vector3 ambientOffset = elapsedSeconds > 0f
                ? new Vector3(Mathf.Sin(t * 0.72f) * driftAmplitudeX, Mathf.Sin(t) * swellAmplitudeY, 0f)
                : Vector3.zero;

            transform.position = anchorPos + parallaxOffset + ambientOffset;

            if (mistWisps != null)
            {
                for (int i = 0; i < mistWisps.Length; i++)
                {
                    var m = mistWisps[i];
                    if (!m) continue;
                    float spd = mistSpeeds != null && i < mistSpeeds.Length ? mistSpeeds[i] : 0.25f;
                    float range = mistTravelRanges != null && i < mistTravelRanges.Length ? mistTravelRanges[i] : 1.4f;
                    float ph = mistPhases != null && i < mistPhases.Length ? mistPhases[i] : 0f;
                    float cycle = Mathf.Repeat(elapsedSeconds * spd + ph, 2f);
                    float norm = cycle <= 1f ? cycle : 2f - cycle; // smooth back-and-forth across island face
                    float waveX = Mathf.Lerp(-range, range, Mathf.SmoothStep(0f, 1f, norm));
                    float bobY = Mathf.Sin((elapsedSeconds * spd + ph) * Mathf.PI * 2f) * 0.08f;
                    m.localPosition = mistRestLocalPos[i] + new Vector3(waveX, bobY, 0f);
                    if (mistRenderers != null && i < mistRenderers.Length && mistRenderers[i])
                    {
                        Color c = mistBaseColors[i];
                        c.a *= 0.72f + 0.28f * Mathf.Sin((elapsedSeconds * spd * 1.3f + ph) * Mathf.PI * 2f);
                        mistRenderers[i].color = c;
                    }
                }
            }

            if (surfGlints != null)
            {
                for (int i = 0; i < surfGlints.Length; i++)
                {
                    var g = surfGlints[i];
                    if (!g) continue;
                    float pulse = 0.5f + 0.5f * Mathf.Sin((elapsedSeconds / Mathf.Max(0.8f, surfPulseSeconds) + i * 0.43f + swellPhase) * Mathf.PI * 2f);
                    Vector3 baseS = glintRestScale[i];
                    g.transform.localScale = new Vector3(baseS.x * (0.86f + 0.26f * pulse), baseS.y * (0.82f + 0.30f * pulse), baseS.z);
                    Color c = glintBaseColors[i];
                    c.a *= 0.45f + 0.55f * pulse;
                    g.color = c;
                }
            }
        }

        void OnDisable()
        {
            if (!initialized) return;
            transform.position = anchorPos;
            if (mistWisps != null)
            {
                for (int i = 0; i < mistWisps.Length; i++)
                {
                    if (mistWisps[i]) mistWisps[i].localPosition = mistRestLocalPos[i];
                    if (mistRenderers != null && i < mistRenderers.Length && mistRenderers[i])
                        mistRenderers[i].color = mistBaseColors[i];
                }
            }
            if (surfGlints != null)
            {
                for (int i = 0; i < surfGlints.Length; i++)
                {
                    if (surfGlints[i])
                    {
                        surfGlints[i].transform.localScale = glintRestScale[i];
                        surfGlints[i].color = glintBaseColors[i];
                    }
                }
            }
        }
    }
}
