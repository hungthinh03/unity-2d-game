using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorldMapSnowfall : MaskableGraphic
    {
        // Source pixels from the top left of the island. Each column gives the
        // upper and lower limit of snowfall along the mountain's silhouette.
        private static readonly Vector3[] Columns =
        {
            new Vector3(48, 215, 283), new Vector3(96, 147, 340),
            new Vector3(159, 101, 378), new Vector3(213, 32, 394),
            new Vector3(260, 68, 386), new Vector3(310, 126, 358),
            new Vector3(366, 175, 284), new Vector3(395, 220, 250)
        };

        private struct Flake
        {
            public float x, phase, speed, radius, wind, opacity;
        }

        private static readonly Flake[] Flakes = MakeFlakes();
        private static readonly Vector2[] Hexagon =
        {
            new Vector2(1, 0), new Vector2(.5f, .866f), new Vector2(-.5f, .866f),
            new Vector2(-1, 0), new Vector2(-.5f, -.866f), new Vector2(.5f, -.866f)
        };

        private float sampleTime;
        private bool reducedMotion;

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
            ApplyPose(Time.unscaledTime, WorldMapUI.ReducedMotion);
        }

        private void Update() => ApplyPose(Time.unscaledTime, WorldMapUI.ReducedMotion);

        public void ApplyPose(float time, bool reduced)
        {
            float next = reduced ? 0 : time;
            if (sampleTime == next && reducedMotion == reduced) return;
            sampleTime = next;
            reducedMotion = reduced;
            SetVerticesDirty();
        }

        private static Flake[] MakeFlakes()
        {
            var random = new System.Random(403);
            var flakes = new Flake[72];
            float Next() => (float)random.NextDouble();
            for (int i = 0; i < flakes.Length; i++)
            {
                float depth = Next();
                flakes[i] = new Flake
                {
                    x = Mathf.Lerp(62, 378, Next()), phase = Next(),
                    speed = Mathf.Lerp(19, 42, depth), radius = Mathf.Lerp(1.25f, 3.2f, depth),
                    wind = Mathf.Lerp(3, 8, Next()), opacity = Mathf.Lerp(.54f, .98f, depth)
                };
            }
            return flakes;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (reducedMotion) return;
            Rect rect = rectTransform.rect;
            Vector2 scale = new Vector2(rect.width / 952f, rect.height / 887f);
            foreach (var flake in Flakes)
            {
                float x = flake.x + flake.wind * Mathf.Sin(sampleTime * .7f + flake.phase * 12);
                int right = 1;
                while (right < Columns.Length - 1 && x > Columns[right].x) right++;
                Vector3 left = Columns[right - 1], end = Columns[right];
                float across = Mathf.InverseLerp(left.x, end.x, x);
                float top = Mathf.Lerp(left.y, end.y, across);
                float bottom = Mathf.Lerp(left.z, end.z, across);
                // A fixed reference height keeps gusts from resetting the fall phase.
                float fall = Mathf.Repeat(flake.phase + sampleTime * flake.speed / 240f, 1);
                float y = Mathf.Lerp(top, bottom, fall);
                Vector2 center = new Vector2(rect.xMin + x * scale.x, rect.yMax - y * scale.y);
                Color tint = color;
                tint.a *= flake.opacity * Mathf.Clamp01(Mathf.Min(fall, 1 - fall) * 9);
                DrawFlake(mesh, center, flake.radius * scale, tint);
            }
        }

        private static void DrawFlake(VertexHelper mesh, Vector2 center, Vector2 radius, Color tint)
        {
            int first = mesh.currentVertCount;
            Color rim = tint;
            rim.a = 0;
            mesh.AddVert(center, tint, Vector2.zero);
            foreach (Vector2 corner in Hexagon)
            {
                Vector2 edge = Vector2.Scale(radius, corner);
                mesh.AddVert(center + edge * .55f, tint, Vector2.zero);
                mesh.AddVert(center + edge, rim, Vector2.zero);
            }
            for (int i = 0; i < Hexagon.Length; i++)
            {
                int a = first + 1 + 2 * i;
                int b = first + 1 + 2 * ((i + 1) % Hexagon.Length);
                mesh.AddTriangle(first, b, a);
                mesh.AddTriangle(a, b, a + 1);
                mesh.AddTriangle(a + 1, b, b + 1);
            }
        }
    }
}
