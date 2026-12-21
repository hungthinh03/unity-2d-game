using NordicPlatformer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>Screen effects driven by the same unscaled timeline as the result tablet.</summary>
    [DisallowMultipleComponent]
    public sealed class LevelCompletionEffects : MonoBehaviour
    {
        private const float StreakStart = GameSession.GoalActivationDuration;
        private const float StreakEnd = GameSession.CompletionPanelDelay + .44f;
        private const float BurstStart = GameSession.GoalActivationDuration;
        private const float BurstDuration = 0.8f;
        private const float SparkleStart = LevelCompleteUI.TallyStart;
        private const float SparkleDuration = LevelCompleteUI.TallyEnd - SparkleStart;
        private const float RuneDuration = 0.34f;
        private const int CoinCount = 18;

        private const int FlareShape = 0;
        private const int SoftShape = 1;
        private const int CoinShape = 2;
        private const int SparkleShape = 3;
        private const int RuneShape = 4;
        private const int FirstStreakShape = 5;
        // Along the tablet, in fractions of its finished width relative to the centre.
        private static readonly float[] StreakOffsets = { -.49f, -.40f, -.23f, -.06f, .065f, .29f, .42f, .51f };
        private static readonly float[] StreakWidths = { .052f, .14f, .030f, .12f, .044f, .18f, .055f, .032f };
        private static readonly Color Ink = new Color(.024f, .032f, .039f);

        private static readonly Color Amber = new Color(1f, 0.65f, 0.23f);
        private static readonly Color Gold = new Color(1f, 0.83f, 0.43f);
        private static readonly Color GoldWhite = new Color(1f, 0.94f, 0.76f);

        private readonly RectTransform[] runeSlots = new RectTransform[3];
        private LevelCompletionEffectGraphic graphic;
        private Canvas sourceCanvas;
        private RectTransform tablet;
        private RectTransform title;
        private Material additive;
        private int runeMask;
        private float elapsed;
        private float tabletWidthFraction;

        public static LevelCompletionEffects Create(RectTransform panel)
        {
            var shader = Resources.Load<Shader>("LevelCompletionAdditive");
            if (shader == null || !shader.isSupported) return null;

            var root = new GameObject("Level Completion FX", typeof(RectTransform), typeof(Canvas));
            if (panel != null && panel.gameObject.scene.IsValid() && panel.gameObject.scene.isLoaded)
                SceneManager.MoveGameObjectToScene(root, panel.gameObject.scene);

            var effects = root.AddComponent<LevelCompletionEffects>();
            effects.tablet = panel;
            if (panel != null)
            {
                var panelCanvas = panel.GetComponentInParent<Canvas>(true);
                effects.sourceCanvas = panelCanvas != null ? panelCanvas.rootCanvas : null;
            }

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            canvas.sortingOrder = effects.sourceCanvas != null
                ? Mathf.Clamp(effects.sourceCanvas.sortingOrder + 20, -32768, 32767)
                : 200;
            if (effects.sourceCanvas != null) canvas.targetDisplay = effects.sourceCanvas.targetDisplay;

            var meshObject = new GameObject("Result Streaks and Light", typeof(RectTransform), typeof(CanvasRenderer));
            var rect = (RectTransform)meshObject.transform;
            rect.SetParent(root.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            effects.additive = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            effects.graphic = meshObject.AddComponent<LevelCompletionEffectGraphic>();
            effects.graphic.owner = effects;
            effects.graphic.material = effects.additive;
            effects.graphic.raycastTarget = false;
            root.SetActive(false);
            return effects;
        }

        public void SetTitle(RectTransform titleRect) => title = titleRect;

        public void SetRuneSlots(int secretMask, RectTransform first, RectTransform second, RectTransform third)
        {
            runeMask = secretMask;
            runeSlots[0] = first;
            runeSlots[1] = second;
            runeSlots[2] = third;
        }

        public void Render(float timelineSeconds, float finishedWidthFraction)
        {
            elapsed = timelineSeconds;
            tabletWidthFraction = finishedWidthFraction;
            bool show = (tabletWidthFraction > 0f && elapsed >= StreakStart && elapsed < StreakEnd)
                || (elapsed >= BurstStart && elapsed < BurstStart + BurstDuration)
                || (title != null && elapsed >= SparkleStart && elapsed < SparkleStart + SparkleDuration)
                || ((runeMask & 7) != 0 && elapsed >= LevelCompleteUI.RuneStart
                    && elapsed < LevelCompleteUI.RuneStart + 2f * LevelCompleteUI.RuneInterval + RuneDuration);

            if (gameObject.activeSelf != show) gameObject.SetActive(show);
            if (show) graphic.SetVerticesDirty();
        }

        private void OnDestroy()
        {
            if (additive != null) Destroy(additive);
        }

        internal void Populate(VertexHelper mesh, RectTransform surface)
        {
            mesh.Clear();
            var rect = surface.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;

            float unit = Mathf.Min(rect.height / 1080f, rect.width / 1440f);
            // Paint the shadows first so the flare always burns through them.
            if (tablet != null && tabletWidthFraction > 0f && elapsed >= StreakStart && elapsed < StreakEnd)
                DrawFallingStreaks(mesh, rect);

            if (elapsed >= BurstStart && elapsed < BurstStart + BurstDuration)
                DrawBurst(mesh, surface, unit, elapsed - BurstStart);

            if (title != null && elapsed >= SparkleStart && elapsed < SparkleStart + SparkleDuration)
                DrawTitleSparkles(mesh, surface, unit, elapsed - SparkleStart);

            for (int i = 0; i < runeSlots.Length; i++)
            {
                float age = elapsed - LevelCompleteUI.RuneStart - i * LevelCompleteUI.RuneInterval;
                var slot = runeSlots[i];
                if (age < 0f || age >= RuneDuration || (runeMask & (1 << i)) == 0 || slot == null) continue;
                DrawRunePulse(mesh, surface, slot, unit, age);
            }
        }

        private void DrawFallingStreaks(VertexHelper mesh, Rect rect)
        {
            float panelWidth = rect.width * tabletWidthFraction;
            float centerX = Mathf.Lerp(rect.xMin, rect.xMax, (tablet.anchorMin.x + tablet.anchorMax.x) * .5f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GameSession.CompletionPanelDelay - .06f, StreakEnd, elapsed));
            for (int i = 0; i < StreakOffsets.Length; i++)
            {
                float age = elapsed - StreakStart - .27f * Noise(i, 3);
                if (age <= 0f) continue;
                float fall = Mathf.Clamp01(age / Mathf.Lerp(.52f, .83f, Noise(i, 11)));
                float length = rect.height * 1.26f * fall * (.55f + .45f * fall);
                float width = panelWidth * StreakWidths[i];
                var center = new Vector2(centerX + panelWidth * StreakOffsets[i], rect.yMax - length * .5f);
                float opacity = Mathf.SmoothStep(0f, .90f, age / .13f) * fade;
                Quad(mesh, center, new Vector2(width, length), 0f, Ink, opacity, FirstStreakShape + i);
            }
        }

        private void DrawBurst(VertexHelper mesh, RectTransform surface, float unit, float age)
        {
            var rect = surface.rect;
            // Start near the middle and converge on the tablet before its silhouette appears.
            var anchor = tablet != null ? (tablet.anchorMin + tablet.anchorMax) * .5f : new Vector2(.5f, .5f);
            var origin = rect.min + Vector2.Scale(rect.size, anchor);
            if (tablet != null && TryLocate(surface, tablet, out var actual, out _)) origin = actual;
            float expansion = Mathf.SmoothStep(0f, 1f, age / .33f);
            var center = Vector2.Lerp(Vector2.Lerp(rect.center, origin, .35f), origin, expansion);
            float sweep = Envelope(age, GameSession.CompletionPanelDelay - BurstStart, BurstDuration);

            Quad(mesh, center, new Vector2(rect.width * Mathf.Lerp(0.54f, 1.35f, expansion), 148f * unit),
                0f, GoldWhite, 0.86f * sweep, FlareShape);
            Quad(mesh, center, new Vector2(rect.width * 0.88f, 225f * unit),
                0f, Amber, 0.32f * sweep, FlareShape);

            Quad(mesh, center, new Vector2(660f, 470f) * unit, 0f, Amber, .80f * sweep, SoftShape);
            Quad(mesh, center, Vector2.one * Mathf.Lerp(90f, 235f, expansion) * unit,
                0f, GoldWhite, sweep, SoftShape);
            Quad(mesh, center, new Vector2(58f, 720f) * unit, 0f, Gold, .86f * sweep, SoftShape);

            for (int i = 0; i < 5; i++)
            {
                float offset = (i - 2f) * 82f + (Noise(i, 31) - 0.5f) * 30f;
                float length = Mathf.Lerp(125f, 470f, Noise(i, 14));
                float width = Mathf.Lerp(8f, 22f, Noise(i, 6));
                var beamOrigin = center + new Vector2(offset, (Noise(i, 18) - 0.4f) * 120f) * unit;
                Quad(mesh, beamOrigin, new Vector2(width, length) * unit,
                    Mathf.Lerp(-0.1f, 0.13f, Noise(i, 4)), Gold,
                    0.62f * sweep, SoftShape);
            }

            for (int i = 0; i < CoinCount; i++)
            {
                float life = Mathf.Lerp(0.43f, 0.77f, Noise(i, 11));
                float particleAge = age - .11f - Noise(i, 19) * .09f;
                if (particleAge < 0f || particleAge >= life) continue;
                float angle = (i + Noise(i, 7) * 0.8f) * Mathf.PI * 2f / CoinCount;
                float speed = Mathf.Lerp(350f, 730f, Noise(i, 3));
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var travel = direction * (speed * particleAge)
                    + Vector2.up * (95f * particleAge - 210f * particleAge * particleAge);
                float size = Mathf.Lerp(34f, 65f, Noise(i, 5)) * unit;
                float rotation = angle + particleAge * Mathf.Lerp(-5f, 5f, Noise(i, 17));
                var tint = Color.Lerp(Amber, GoldWhite, Noise(i, 23));
                Quad(mesh, origin + travel * unit, Vector2.one * size, rotation, tint,
                    0.88f * Envelope(particleAge, 0.07f, life) * (1f - Mathf.SmoothStep(0f, 1f, (age - .64f) / .16f)), CoinShape);
            }
        }

        private void DrawTitleSparkles(VertexHelper mesh, RectTransform surface, float unit, float age)
        {
            if (!TryLocate(surface, title, out var center, out var width)) return;

            float spread = Mathf.Clamp(width * 0.5f, 120f * unit, surface.rect.width * 0.22f);
            for (int i = 0; i < 14; i++)
            {
                float appear = 0.02f + i / 14f * 1.02f;
                float sparkAge = age - appear;
                float life = Mathf.Lerp(0.3f, 0.45f, Noise(i, 29));
                if (sparkAge < 0f || sparkAge >= life) continue;
                float side = i % 2 == 0 ? -1f : 1f;
                var point = center + new Vector2(side * spread * Mathf.Lerp(0.4f, 1.15f, Noise(i, 13)),
                    (Mathf.Lerp(-33f, 58f, Noise(i, 37)) + sparkAge * 30f) * unit);
                float size = Mathf.Lerp(12f, 34f, Noise(i, 33)) * unit;
                float brightness = Envelope(sparkAge, life * 0.28f, life);
                Quad(mesh, point, Vector2.one * size * Mathf.Lerp(0.6f, 1.1f, brightness),
                    Mathf.Lerp(-0.4f, 0.4f, Noise(i, 25)), GoldWhite, 0.85f * brightness, SparkleShape);
            }
        }

        private void DrawRunePulse(VertexHelper mesh, RectTransform surface, RectTransform slot, float unit, float age)
        {
            if (!TryLocate(surface, slot, out var center, out var width)) return;

            float expansion = Mathf.SmoothStep(0f, 1f, age / RuneDuration);
            float diameter = Mathf.Max(width, 50f * unit) * Mathf.Lerp(1.3f, 2.9f, expansion);
            float brightness = Envelope(age, 0.085f, RuneDuration);
            Quad(mesh, center, Vector2.one * diameter, 0f, Amber, .76f * brightness, SoftShape);
            Quad(mesh, center, Vector2.one * diameter, 0f, Gold, .93f * brightness, RuneShape);
            Quad(mesh, center, Vector2.one * width * .9f, 0f, GoldWhite,
                .95f * Envelope(age, .05f, .17f), SparkleShape);
        }

        private bool TryLocate(RectTransform surface, RectTransform target, out Vector2 center, out float width)
        {
            center = Vector2.zero;
            width = 0f;
            if (!target.gameObject.activeInHierarchy) return false;

            Camera uiCamera = sourceCanvas != null && sourceCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? sourceCanvas.worldCamera
                : null;
            var bounds = target.rect;
            var screen = RectTransformUtility.WorldToScreenPoint(uiCamera, target.TransformPoint(bounds.center));
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(surface, screen, null, out center))
                return false;

            var rightScreen = RectTransformUtility.WorldToScreenPoint(uiCamera,
                target.TransformPoint(new Vector2(bounds.xMax, bounds.center.y)));
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(surface, rightScreen, null, out var right))
                width = Vector2.Distance(center, right) * 2f;
            return true;
        }

        private static float Envelope(float age, float rise, float duration)
        {
            if (age <= 0f || age >= duration) return 0f;
            return Mathf.SmoothStep(0f, 1f, age / rise)
                * (1f - Mathf.SmoothStep(0f, 1f, (age - rise) / (duration - rise)));
        }

        // Deterministic variation without changing the gameplay random state.
        private static float Noise(int index, uint salt)
        {
            unchecked
            {
                uint bits = (uint)(index + 1) * 747796405u + salt * 2891336453u;
                bits = (bits ^ (bits >> 16)) * 2246822519u;
                return (bits & 65535u) / 65535f;
            }
        }

        private static void Quad(VertexHelper mesh, Vector2 center, Vector2 size, float radians,
            Color tint, float opacity, int shape)
        {
            if (opacity <= 0.001f) return;
            var right = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * (size.x * 0.5f);
            var up = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)) * (size.y * 0.5f);
            int index = mesh.currentVertCount;
            tint.a = Mathf.Clamp01(opacity);
            var vertex = UIVertex.simpleVert;
            vertex.color = tint;
            vertex.uv1 = new Vector4(shape, 0f, 0f, 0f);
            AddVertex(mesh, vertex, center - right - up, 0f, 0f);
            AddVertex(mesh, vertex, center - right + up, 0f, 1f);
            AddVertex(mesh, vertex, center + right + up, 1f, 1f);
            AddVertex(mesh, vertex, center + right - up, 1f, 0f);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index + 2, index + 3, index);
        }

        private static void AddVertex(VertexHelper mesh, UIVertex vertex, Vector2 point, float u, float v)
        {
            vertex.position = point;
            vertex.uv0 = new Vector4(u, v, 0f, 0f);
            mesh.AddVert(vertex);
        }
    }
}
