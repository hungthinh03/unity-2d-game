using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Hiệu ứng hoa văn rune trên thân cây thở sáng tối chậm qua CanvasGroup (DOFade yoyo 0.15–0.50, lệch pha).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class WorldMapTreeRunePulse : MonoBehaviour
    {
        [Range(0f, 1f)] public float minAlpha = 0.15f;
        [Range(0f, 1f)] public float maxAlpha = 0.50f;
        [Min(0.5f)] public float halfCycleSeconds = 3.2f;
        public float phaseOffsetSeconds;
        [Range(0f, 1f)] public float reducedMotionAlpha = 0.25f;

        private CanvasGroup canvasGroup;
        private Coroutine yoyoRoutine;
        private float cycleClock;

        public float CurrentAlpha => canvasGroup != null ? canvasGroup.alpha : 0f;

        private void Awake()
        {
            EnsureGroup();
            ApplyBreath(0f, WorldMapUI.ReducedMotion);
        }

        private void Reset()
        {
            EnsureGroup();
        }

        private void OnEnable()
        {
            EnsureGroup();
            cycleClock = 0f;
            ApplyBreath(cycleClock, WorldMapUI.ReducedMotion);
            if (yoyoRoutine != null) StopCoroutine(yoyoRoutine);
            yoyoRoutine = StartCoroutine(DOFadeYoyoRoutine());
        }

        private void OnDisable()
        {
            if (yoyoRoutine != null)
            {
                StopCoroutine(yoyoRoutine);
                yoyoRoutine = null;
            }
        }

        private void EnsureGroup()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
            if (TryGetComponent<Image>(out var img))
            {
                img.raycastTarget = false;
            }
        }

        public void ApplyBreath(float timeSeconds, bool reducedMotion)
        {
            EnsureGroup();
            if (canvasGroup == null) return;

            if (reducedMotion)
            {
                canvasGroup.alpha = Mathf.Clamp(reducedMotionAlpha, Mathf.Min(minAlpha, maxAlpha), Mathf.Max(minAlpha, maxAlpha));
                return;
            }

            float half = Mathf.Max(0.25f, halfCycleSeconds);
            float u = Mathf.PingPong(Mathf.Max(0f, timeSeconds) + phaseOffsetSeconds, half) / half;
            // DOFade Yoyo InOutSine curve between minAlpha (0.15) and maxAlpha (0.50)
            float eased = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI);
            canvasGroup.alpha = Mathf.Lerp(minAlpha, maxAlpha, eased);
        }

        private IEnumerator DOFadeYoyoRoutine()
        {
            while (enabled)
            {
                if (WorldMapUI.ReducedMotion)
                {
                    ApplyBreath(cycleClock, true);
                    yield return null;
                    continue;
                }

                cycleClock += Time.unscaledDeltaTime;
                ApplyBreath(cycleClock, false);
                yield return null;
            }
        }
    }
}
