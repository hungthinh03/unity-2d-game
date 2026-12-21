using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Hiệu ứng tinh thể băng / tinh thể tím lấp lánh bằng Sprite sáng cộng:
    /// fade mượt trong 0.4s và lặp lại ngẫu nhiên sau mỗi 2 đến 5 giây.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class WorldMapCrystalSparkle : MonoBehaviour
    {
        [Min(0.1f)] public float flashDuration = 0.4f;
        [Min(0.5f)] public float minInterval = 2.0f;
        [Min(0.5f)] public float maxInterval = 5.0f;
        public Color glowColor = new Color(0.55f, 0.94f, 1.0f, 1.0f);
        [Range(0.1f, 1f)] public float peakAlpha = 0.92f;
        public float minScale = 0.65f;
        public float maxScale = 1.18f;
        public float baseAngleDegrees;

        private Image sparkleImage;
        private Coroutine routine;
        private float seedPhase = -1f;

        public bool IsFlashing { get; private set; }
        public float CurrentAlpha => sparkleImage != null ? sparkleImage.color.a : 0f;

        private void Awake()
        {
            sparkleImage = GetComponent<Image>();
            sparkleImage.raycastTarget = false;
            ApplyVisual(0f, 0f);
        }

        private void OnEnable()
        {
            if (sparkleImage == null) sparkleImage = GetComponent<Image>();
            sparkleImage.raycastTarget = false;
            if (seedPhase < 0f) seedPhase = Random.Range(0.05f, Mathf.Max(0.5f, maxInterval * 0.7f));
            ApplyVisual(0f, 0f);
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(SparkleLoop());
        }

        private void OnDisable()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
            IsFlashing = false;
            ApplyVisual(0f, 0f);
        }

        private void Reset()
        {
            if (TryGetComponent<Image>(out var img))
            {
                img.raycastTarget = false;
            }
        }

        public void ApplyVisual(float fadeNormalized, float twistProgress)
        {
            if (sparkleImage == null) sparkleImage = GetComponent<Image>();
            if (sparkleImage == null) return;
            sparkleImage.raycastTarget = false;

            float f = Mathf.Clamp01(fadeNormalized);
            Color c = glowColor;
            c.a = peakAlpha * f;
            sparkleImage.color = c;

            float scale = Mathf.Lerp(minScale, maxScale, f);
            sparkleImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
            sparkleImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, baseAngleDegrees + twistProgress * 22f);
        }

        private IEnumerator SparkleLoop()
        {
            yield return new WaitForSecondsRealtime(seedPhase);

            while (enabled)
            {
                if (WorldMapUI.ReducedMotion)
                {
                    IsFlashing = false;
                    ApplyVisual(0f, 0f);
                    yield return new WaitForSecondsRealtime(0.4f);
                    continue;
                }

                // DOFade-style smooth fade-in (0.16s) + smooth fade-out (0.24s) = 0.40s total
                IsFlashing = true;
                float dur = Mathf.Max(0.1f, flashDuration);
                float halfRise = dur * 0.4f;
                float elapsed = 0f;
                while (elapsed < dur)
                {
                    if (WorldMapUI.ReducedMotion) break;
                    elapsed += Time.unscaledDeltaTime;
                    float clamped = Mathf.Clamp01(elapsed / dur);
                    float fade = elapsed <= halfRise
                        ? SmoothOut(elapsed / Mathf.Max(0.01f, halfRise))
                        : 1f - SmoothInOut((elapsed - halfRise) / Mathf.Max(0.01f, dur - halfRise));
                    ApplyVisual(fade, clamped);
                    yield return null;
                }

                IsFlashing = false;
                ApplyVisual(0f, 0f);

                float lo = Mathf.Min(minInterval, maxInterval);
                float hi = Mathf.Max(minInterval, maxInterval);
                yield return new WaitForSecondsRealtime(Random.Range(lo, hi));
            }
        }

        private static float SmoothOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        private static float SmoothInOut(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
