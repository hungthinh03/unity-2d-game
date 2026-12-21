using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>Chuyển động nhẹ nhàng của cây thông, tán tuyết và thảm cỏ trước gió; đá rune và nhà đứng yên.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RawImage))]
    public sealed class TitleScreenWind : BaseMeshEffect
    {
        private float motionTime;
        private const float Width = 1672f, Height = 941f;
        private const int Columns = 96, Rows = 54;

        public void SetTime(float time)
        {
            motionTime = time;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public static float Breeze(float time, float phase = 0f) =>
            Mathf.Sin(time * 0.62f + phase) * 0.78f + Mathf.Sin(time * 1.03f + phase * 0.7f) * 0.22f;

        public static Vector2 Offset(float x, float y, float time)
        {
            // Keep upper-left snowy pine tree on its original subtle sway
            float tree = Patch(x, y, 195f, 105f, 220f, 178f) * Breeze(time * 0.91f, 0.3f) * 2.2f
                + Patch(x, y, 90f, 373f, 95f, 174f) * Breeze(time * 1.07f, 1.2f) * 1.6f
                // Midground spruce pines & distant lakeside conifers
                + Patch(x, y, 455f, 485f, 65f, 115f) * Breeze(time * 0.92f, 2.0f) * 2.8f
                + Patch(x, y, 695f, 465f, 62f, 105f) * Breeze(time * 1.02f, 2.8f) * 2.8f
                + Patch(x, y, 786f, 478f, 64f, 154f) * Breeze(time * 0.78f, 2.6f) * 3.0f
                + Patch(x, y, 1627f, 455f, 62f, 150f) * Breeze(time * 0.96f, 4.1f) * 3.2f;

            // Gentle meadow grass, alpine flowers, snowy moss tufts, and dark foreground reeds
            float grass = Patch(x, y, 125f, 570f, 108f, 75f) * Breeze(time * 1.12f, x * 0.014f + 0.5f) * 3.2f
                + Patch(x, y, 115f, 873f, 181f, 85f) * Breeze(time * 1.16f, x * 0.012f) * 4.8f
                + Patch(x, y, 760f, 855f, 220f, 76f) * Breeze(time * 1.15f, x * 0.010f + 1.4f) * 4.2f
                + Patch(x, y, 1165f, 872f, 155f, 72f) * Breeze(time * 1.18f, x * 0.011f + 2.1f) * 4.4f
                + Patch(x, y, 1497f, 873f, 190f, 78f) * Breeze(time * 1.03f, x * 0.009f + 2.3f) * 4.8f;

            float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(x, Width - x), Mathf.Min(y, Height - y)) / 22f);
            return new Vector2((tree + grass) * edge, (tree * 0.16f + grass * 0.12f) * edge);
        }

        private static float Patch(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            float weight = Mathf.Clamp01(1f - dx * dx - dy * dy);
            return weight * weight;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            var image = (RawImage)graphic;
            var rect = image.rectTransform.rect;
            var uv = image.uvRect;
            mesh.Clear();
            for (int row = 0; row <= Rows; row++)
            {
                for (int column = 0; column <= Columns; column++)
                {
                    float u = column / (float)Columns, v = row / (float)Rows;
                    float x = u * Width, y = v * Height;
                    var offset = Offset(x, y, motionTime);
                    var vertex = UIVertex.simpleVert;
                    vertex.position = new Vector3(
                        rect.xMin + (x + offset.x) / Width * rect.width,
                        rect.yMax - (y + offset.y) / Height * rect.height,
                        0f);
                    vertex.uv0 = new Vector2(uv.x + u * uv.width, uv.y + (1f - v) * uv.height);
                    vertex.color = graphic.color;
                    mesh.AddVert(vertex);
                }
            }
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    int a = row * (Columns + 1) + column, b = a + Columns + 1;
                    mesh.AddTriangle(a, a + 1, b);
                    mesh.AddTriangle(a + 1, b + 1, b);
                }
            }
        }
    }
}
