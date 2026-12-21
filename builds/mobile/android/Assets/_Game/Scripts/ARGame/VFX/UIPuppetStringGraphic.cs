using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Vẽ 4 dây rối phát sáng (băng giá / dây thừng Viking) xuyên suốt từ các đầu ngón tay trên khung webcam
    /// kéo xuống đúng 4 khớp của Woody trong khung game phía dưới.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UIPuppetStringGraphic : MaskableGraphic
    {
        public struct Cord
        {
            public Vector2 startLocal;
            public Vector2 endLocal;
            public float sag;
            public float width;
            public Color cordColor;
        }

        private Cord[] cords;

        public void SetCords(Cord[] newCords)
        {
            cords = newCords;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (cords == null || cords.Length == 0) return;

            const int segments = 10;
            for (int c = 0; c < cords.Length; c++)
            {
                Cord cord = cords[c];
                Vector2 prev = cord.startLocal;
                Vector2 control = (cord.startLocal + cord.endLocal) * 0.5f + new Vector2(cord.sag, -Mathf.Abs(cord.sag) * 0.35f);

                for (int s = 1; s <= segments; s++)
                {
                    float t = s / (float)segments;
                    float u = 1f - t;
                    Vector2 pt = u * u * cord.startLocal + 2f * u * t * control + t * t * cord.endLocal;
                    AddSegment(vh, prev, pt, cord.width, cord.cordColor);
                    prev = pt;
                }

                // Small wooden/ice knot ring at hand & puppet ends
                AddDot(vh, cord.startLocal, cord.width * 1.4f, cord.cordColor);
                AddDot(vh, cord.endLocal, cord.width * 1.3f, new Color(1f, 0.88f, 0.62f, cord.cordColor.a));
            }
        }

        private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color col)
        {
            Vector2 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.001f) return;
            Vector2 n = new Vector2(-dir.y, dir.x) / len * (width * 0.5f);

            int idx = vh.currentVertCount;
            vh.AddVert(a - n, col, Vector2.zero);
            vh.AddVert(a + n, col, Vector2.zero);
            vh.AddVert(b + n, col, Vector2.zero);
            vh.AddVert(b - n, col, Vector2.zero);

            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddDot(VertexHelper vh, Vector2 c, float r, Color col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(c + new Vector2(0, r), col, Vector2.zero);
            vh.AddVert(c + new Vector2(r, 0), col, Vector2.zero);
            vh.AddVert(c + new Vector2(0, -r), col, Vector2.zero);
            vh.AddVert(c + new Vector2(-r, 0), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
