using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Hiệu ứng cơn bão tím ở ải 5: mây xoáy chậm và Coroutine bật tia chớp + đèn tím 0.15s mỗi 4–8 giây.
    /// </summary>
    public sealed class WorldMapPurpleStormFx : MonoBehaviour
    {
        [Header("Swirling Clouds")]
        public RectTransform vortexPrimary;
        public RectTransform vortexSecondary;
        public float vortexPrimarySpeed = 7.5f;
        public float vortexSecondarySpeed = -11.5f;

        [Header("Lightning & Purple Light (4-8s interval, 0.15s flash)")]
        public Image lightningSprite;
        public Image purpleLightGlow;
        [Min(0.05f)] public float flashDuration = 0.15f;
        [Min(1f)] public float minFlashInterval = 4.0f;
        [Min(1f)] public float maxFlashInterval = 8.0f;
        [Range(0f, 1f)] public float idleLightAlpha = 0.16f;
        [Range(0.2f, 1f)] public float peakLightAlpha = 0.90f;

        private Coroutine stormRoutine;
        private float angleA;
        private float angleB;

        public bool IsFlashing { get; private set; }

        private void OnEnable()
        {
            SetFlashVisual(0f, false);
            if (stormRoutine != null) StopCoroutine(stormRoutine);
            stormRoutine = StartCoroutine(StormLightningRoutine());
        }

        private void OnDisable()
        {
            if (stormRoutine != null)
            {
                StopCoroutine(stormRoutine);
                stormRoutine = null;
            }
            IsFlashing = false;
            SetFlashVisual(0f, false);
        }

        private void Update()
        {
            StepVortex(Time.unscaledDeltaTime, Time.unscaledTime, WorldMapUI.ReducedMotion);
        }

        public void StepVortex(float dt, float unscaledTime, bool reducedMotion)
        {
            if (reducedMotion || dt <= 0f) return;

            if (vortexPrimary != null)
            {
                angleA = Mathf.Repeat(angleA + vortexPrimarySpeed * dt, 360f);
                vortexPrimary.localRotation = Quaternion.Euler(0f, 0f, angleA);
                float s = 1f + Mathf.Sin(unscaledTime * 0.7f) * 0.04f;
                vortexPrimary.localScale = new Vector3(s, s, 1f);
            }
            if (vortexSecondary != null)
            {
                angleB = Mathf.Repeat(angleB + vortexSecondarySpeed * dt, 360f);
                vortexSecondary.localRotation = Quaternion.Euler(0f, 0f, angleB);
                float s = 1f + Mathf.Cos(unscaledTime * 0.55f) * 0.05f;
                vortexSecondary.localScale = new Vector3(s, s, 1f);
            }
        }

        public void SetFlashVisual(float intensity, bool flipBolt)
        {
            float clamped = Mathf.Clamp01(intensity);
            if (lightningSprite != null)
            {
                lightningSprite.enabled = clamped > 0.01f;
                if (lightningSprite.enabled)
                {
                    Color lc = new Color(0.92f, 0.72f, 1f, clamped);
                    lightningSprite.color = lc;
                    lightningSprite.rectTransform.localScale = new Vector3(flipBolt ? -1f : 1f, 1f, 1f);
                }
            }
            if (purpleLightGlow != null)
            {
                Color pc = new Color(0.76f, 0.34f, 1f, Mathf.Lerp(idleLightAlpha, peakLightAlpha, clamped));
                purpleLightGlow.color = pc;
            }
        }

        private IEnumerator StormLightningRoutine()
        {
            // Initial short stagger so Stage 5 storm feels alive soon after entering map
            yield return new WaitForSecondsRealtime(Random.Range(1.2f, 2.8f));

            while (enabled)
            {
                if (WorldMapUI.ReducedMotion)
                {
                    IsFlashing = false;
                    SetFlashVisual(0f, false);
                    yield return new WaitForSecondsRealtime(0.5f);
                    continue;
                }

                IsFlashing = true;
                bool flip = Random.value < 0.5f;
                float dur = Mathf.Max(0.05f, flashDuration);
                float elapsed = 0f;
                while (elapsed < dur)
                {
                    if (WorldMapUI.ReducedMotion) break;
                    elapsed += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(elapsed / dur);
                    // Crisp 0.15s double-flicker envelope (strike peak -> brief dip -> afterglow fade)
                    float pulse = u < 0.42f
                        ? Mathf.Sin((u / 0.42f) * Mathf.PI * 0.5f)
                        : (u < 0.62f ? 0.52f : Mathf.Clamp01(1f - (u - 0.62f) / 0.38f) * 0.92f);
                    SetFlashVisual(pulse, flip);
                    yield return null;
                }

                IsFlashing = false;
                SetFlashVisual(0f, false);

                float lo = Mathf.Min(minFlashInterval, maxFlashInterval);
                float hi = Mathf.Max(minFlashInterval, maxFlashInterval);
                yield return new WaitForSecondsRealtime(Random.Range(lo, hi));
            }
        }
    }
}
