using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    // A gold rim follows the round currency icon during each pickup pulse.
    public sealed class CoinCounterPulse : MaskableGraphic
    {
        private const float Duration = .18f;
        private RectTransform icon;
        private Vector3 restScale;
        private float elapsed, gain, fromGain;
        private bool iconOnly;

        public static CoinCounterPulse Create(Image image, bool iconOnly = false)
        {
            var go = new GameObject("Coin Pickup Rim", typeof(RectTransform), typeof(CanvasRenderer));
            var rect = (RectTransform)go.transform;
            rect.SetParent(image.rectTransform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var pulse = go.AddComponent<CoinCounterPulse>();
            pulse.raycastTarget = false;
            pulse.icon = image.rectTransform;
            pulse.iconOnly = iconOnly;
            pulse.restScale = pulse.icon.localScale;
            pulse.enabled = false;
            return pulse;
        }

        public void Pulse()
        {
            if (!enabled) restScale = icon.localScale;
            fromGain = Mathf.Max(.065f, gain);
            elapsed = 0;
            enabled = true;
            Apply(fromGain);
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= Duration)
            {
                enabled = false;
                return;
            }
            const float attack = .036f;
            const float peakGain = .12f;
            float magnitude = elapsed < attack
                ? Mathf.Lerp(fromGain, peakGain, elapsed / attack)
                : peakGain * Mathf.Pow(1 - (elapsed - attack) / (Duration - attack), 2);
            Apply(magnitude);
        }

        private void Apply(float magnitude)
        {
            gain = magnitude;
            icon.localScale = restScale * (1 + gain);
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            if (icon != null) icon.localScale = restScale;
            elapsed = Duration;
            gain = 0;
            base.OnDisable();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (iconOnly) return;
            Rect rect = rectTransform.rect;
            float unit = Mathf.Min(rect.width, rect.height);
            float fade = 1 - Mathf.SmoothStep(0, 1, elapsed / Duration);
            Color gold = new Color(1, .83f, .33f, fade);
            Color amber = new Color(1, .61f, .12f, .72f * fade);
            Color clear = new Color(1, .55f, .08f, 0);
            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * (2 * Mathf.PI / segments);
                Vector2 ray = unit * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(rect.center + .44f * ray, clear, Vector2.zero);
                mesh.AddVert(rect.center + .475f * ray, gold, Vector2.zero);
                mesh.AddVert(rect.center + .50f * ray, amber, Vector2.zero);
                mesh.AddVert(rect.center + .56f * ray, clear, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
            {
                int current = i * 4, next = ((i + 1) % segments) * 4;
                for (int band = 0; band < 3; band++)
                {
                    int a = current + band, b = next + band;
                    mesh.AddTriangle(a, b, a + 1);
                    mesh.AddTriangle(a + 1, b, b + 1);
                }
            }
        }
    }
}
