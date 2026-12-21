using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Vẽ 21 điểm mốc & khớp xương bàn tay (xanh ngọc phát sáng) trực tiếp lên khung hình webcam,
    /// giống hệt phong cách hiển thị bàn tay rối trong video tham chiếu Argame.mp4.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ARHandSkeletonOverlay : MaskableGraphic
    {
        private static readonly int[] Connections =
        {
            0,1, 1,2, 2,3, 3,4,
            0,5, 5,6, 6,7, 7,8,
            5,9, 9,10, 10,11, 11,12,
            9,13, 13,14, 14,15, 15,16,
            13,17, 17,18, 18,19, 19,20,
            0,17
        };

        [SerializeField] private Color boneColor = new Color(0.55f, 0.98f, 0.78f, 0.95f);
        [SerializeField] private Color jointColor = new Color(1f, 0.96f, 0.85f, 1f);
        [SerializeField] private Color activeTipColor = new Color(1f, 0.75f, 0.28f, 1f);
        [SerializeField] private float lineThickness = 2.6f;
        [SerializeField] private float jointSize = 5.5f;

        private ARHandFrame currentFrame;

        public void SetFrame(ARHandFrame frame)
        {
            currentFrame = frame;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (currentFrame == null || currentFrame.hands == null || currentFrame.hands.Length == 0)
                return;

            Rect rect = GetPixelAdjustedRect();
            bool handsTouching = false;
            if (currentFrame.hands.Length >= 2 && currentFrame.hands[0].IsValid && currentFrame.hands[1].IsValid)
            {
                var h0 = currentFrame.hands[0];
                var h1 = currentFrame.hands[1];
                float avgPalm = Mathf.Max(0.055f, 0.5f * (h0.palmSize + h1.palmSize));
                float tipDist = Vector2.Distance(h0.GetLandmark(8), h1.GetLandmark(8));
                float palmDist = Vector2.Distance(h0.palmCenter, h1.palmCenter);
                handsTouching = tipDist <= Mathf.Clamp(avgPalm * 0.78f, 0.055f, 0.145f)
                    || palmDist <= Mathf.Clamp(avgPalm * 1.18f, 0.085f, 0.22f);
            }

            Color activeBoneCol = handsTouching ? new Color(1f, 0.36f, 0.24f, 0.98f) : boneColor;
            Color tipCol = handsTouching ? new Color(1f, 0.90f, 0.32f, 1f) : activeTipColor;

            for (int h = 0; h < currentFrame.hands.Length; h++)
            {
                var hand = currentFrame.hands[h];
                if (!hand.IsValid) continue;

                // Draw skeletal lines
                for (int i = 0; i < Connections.Length; i += 2)
                {
                    Vector2 p0 = ToLocal(rect, hand.landmarks[Connections[i]]);
                    Vector2 p1 = ToLocal(rect, hand.landmarks[Connections[i + 1]]);
                    AddSegment(vh, p0, p1, handsTouching ? lineThickness * 1.25f : lineThickness, activeBoneCol);
                }

                // Draw joints (21 landmarks)
                for (int j = 0; j < 21; j++)
                {
                    Vector2 p = ToLocal(rect, hand.landmarks[j]);
                    bool isPrimaryTip = j == 8 || j == 4 || j == 12;
                    float sz = isPrimaryTip ? jointSize * (handsTouching ? 1.75f : 1.4f) : jointSize;
                    Color c = j == 8 ? tipCol : jointColor;
                    AddDiamond(vh, p, sz, c);
                }
            }

            if (handsTouching)
            {
                Vector2 mid = 0.5f * (
                    ToLocal(rect, currentFrame.hands[0].GetLandmark(8)) +
                    ToLocal(rect, currentFrame.hands[1].GetLandmark(8)));
                AddDiamond(vh, mid, jointSize * 2.5f, new Color(1f, 0.24f, 0.18f, 0.92f));
                AddDiamond(vh, mid, jointSize * 1.45f, new Color(1f, 0.92f, 0.42f, 1f));
            }
        }

        private static Vector2 ToLocal(Rect r, Vector2 norm)
        {
            return new Vector2(r.xMin + norm.x * r.width, r.yMin + norm.y * r.height);
        }

        private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color col)
        {
            Vector2 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.001f) return;
            Vector2 n = new Vector2(-dir.y, dir.x) / len * (width * 0.5f);

            int baseIdx = vh.currentVertCount;
            vh.AddVert(a - n, col, Vector2.zero);
            vh.AddVert(a + n, col, Vector2.zero);
            vh.AddVert(b + n, col, Vector2.zero);
            vh.AddVert(b - n, col, Vector2.zero);

            vh.AddTriangle(baseIdx, baseIdx + 1, baseIdx + 2);
            vh.AddTriangle(baseIdx, baseIdx + 2, baseIdx + 3);
        }

        private static void AddDiamond(VertexHelper vh, Vector2 center, float size, Color col)
        {
            int baseIdx = vh.currentVertCount;
            vh.AddVert(center + new Vector2(0, size), col, Vector2.zero);
            vh.AddVert(center + new Vector2(size, 0), col, Vector2.zero);
            vh.AddVert(center + new Vector2(0, -size), col, Vector2.zero);
            vh.AddVert(center + new Vector2(-size, 0), col, Vector2.zero);

            vh.AddTriangle(baseIdx, baseIdx + 1, baseIdx + 2);
            vh.AddTriangle(baseIdx, baseIdx + 2, baseIdx + 3);
        }
    }
}
