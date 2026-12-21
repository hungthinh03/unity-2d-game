using UnityEngine;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Hiệu ứng cây và cỏ trên đảo đung đưa theo gió quanh gốc: góc xoay 1–2 độ, chu kỳ 3–4s lệch pha.
    /// </summary>
    public sealed class WorldMapWindFoliage : MonoBehaviour
    {
        [Range(0.5f, 4.0f)] public float swayAngleDegrees = 1.5f;
        [Range(2.0f, 6.0f)] public float cycleSeconds = 3.5f;
        public float phaseOffsetSeconds;

        private RectTransform rect;
        private Quaternion baseRotation;
        private bool initialized;

        public float CurrentAngleOffset { get; private set; }

        private void Awake() => Initialize();

        private void OnEnable()
        {
            Initialize();
            ApplyPose(Time.unscaledTime, WorldMapUI.ReducedMotion);
        }

        private void Update()
        {
            ApplyPose(Time.unscaledTime, WorldMapUI.ReducedMotion);
        }

        private void Initialize()
        {
            if (initialized) return;
            rect = (RectTransform)transform;
            baseRotation = rect.localRotation;
            initialized = true;
        }

        public void ApplyPose(float timeSeconds, bool reducedMotion)
        {
            Initialize();
            if (reducedMotion)
            {
                CurrentAngleOffset = 0f;
                rect.localRotation = baseRotation;
                return;
            }

            float period = Mathf.Max(0.5f, cycleSeconds);
            float t = (timeSeconds + phaseOffsetSeconds) / period;
            // Smooth DORotate InOutSine ping-pong cycle across -swayAngle .. +swayAngle over cycleSeconds
            float angle = Mathf.Sin(t * Mathf.PI * 2f) * swayAngleDegrees;
            CurrentAngleOffset = angle;
            rect.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
