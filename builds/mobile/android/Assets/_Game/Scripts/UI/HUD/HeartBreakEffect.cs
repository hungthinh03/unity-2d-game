using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    // Each slot keeps its fill, outline and four fragments for the lifetime of the HUD.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HeartBreakEffect : Graphic
    {
        private struct Fragment
        {
            public Vector2 velocity;
            public float spin, size, angle;
        }

        private readonly Fragment[] fragments = new Fragment[4];
        private Image fill;
        private double startedAt;
        private float age;

        public static HeartBreakEffect Create(Image frame, Sprite empty, Sprite full)
        {
            frame.sprite = empty;
            frame.preserveAspect = true;
            frame.raycastTarget = false;
            var fill = new GameObject("Full", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Stretch(fill.rectTransform, frame.rectTransform);
            fill.sprite = full;
            fill.preserveAspect = true;
            fill.raycastTarget = false;
            var fx = new GameObject("Break", typeof(RectTransform), typeof(HeartBreakEffect)).GetComponent<HeartBreakEffect>();
            Stretch(fx.rectTransform, frame.rectTransform);
            fx.raycastTarget = false;
            fx.material = Resources.Load<Material>("HeartBreak");
            fx.fill = fill;
            fx.enabled = false;
            return fx;
        }

        private static void Stretch(RectTransform layer, RectTransform parent)
        {
            layer.SetParent(parent, false);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
        }

        public void SetFilled(bool value)
        {
            fill.enabled = value;
            if (value) enabled = false;
        }

        public void Play()
        {
            float seed = Random.Range(0f, 90f);
            for (int i = 0; i < fragments.Length; i++)
            {
                float angle = seed + i * 90f + Random.Range(-22f, 22f);
                var ray = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                fragments[i] = new Fragment
                {
                    velocity = ray * Random.Range(150f, 300f),
                    angle = angle,
                    spin = Random.Range(100f, 320f) * (i % 2 == 0 ? -1 : 1),
                    size = Random.Range(9f, 17f)
                };
            }
            startedAt = Time.unscaledTimeAsDouble;
            age = 0;
            enabled = true;
            SetVerticesDirty();
        }

        private void Update()
        {
            age = (float)(Time.unscaledTimeAsDouble - startedAt);
            if (age >= .6f) enabled = false;
            else SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 center = rectTransform.rect.center;
            float unit = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height);
            for (int i = 0; i < fragments.Length; i++)
            {
                var f = fragments[i];
                float progress = Mathf.Clamp01(age / .6f);
                Vector2 offset = f.velocity * age + Vector2.down * (190f * age * age);
                float size = f.size * (1 - progress);
                Color tint = new Color32(0xDB, 0x46, 0, 255);
                tint.a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, 1f, progress));
                Quad(mesh, center + offset, new Vector2(size, size * 1.24f), f.angle + f.spin * age, tint, 4);
            }
            if (age < .3f)
            {
                float progress = age / .3f;
                float radius = unit * Mathf.Lerp(.6f, 2f, 1 - (1 - progress) * (1 - progress));
                Color white = new Color(1, 1, 1, 1 - progress);
                Quad(mesh, center, new Vector2(radius, radius * .96f), 14f + 18f * progress, white, 2);
                Quad(mesh, center, new Vector2(radius * .90f, radius * .87f), 164f - 12f * progress, white, 2);
            }
            if (age < .15f)
            {
                float progress = age / .15f;
                float size = unit * Mathf.Lerp(.3f, 1.4f, progress);
                Quad(mesh, center, Vector2.one * size, -9f + 25f * progress, new Color(1, 1, 1, 1 - progress), 0);
            }
        }

        // The U coordinate selects the star, brush ring or shard in the shared UI material.
        private static void Quad(VertexHelper mesh, Vector2 center, Vector2 size, float degrees, Color tint, int u)
        {
            float angle = degrees * Mathf.Deg2Rad;
            Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 x = axis * (.5f * size.x);
            Vector2 y = new Vector2(-axis.y, axis.x) * (.5f * size.y);
            int index = mesh.currentVertCount;
            mesh.AddVert(center - x - y, tint, new Vector2(u, 0));
            mesh.AddVert(center - x + y, tint, new Vector2(u, 1));
            mesh.AddVert(center + x + y, tint, new Vector2(u + 1, 1));
            mesh.AddVert(center + x - y, tint, new Vector2(u + 1, 0));
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
