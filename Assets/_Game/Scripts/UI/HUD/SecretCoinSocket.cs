using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    // The socket and its four-point glint stay crisp at any Canvas Scaler resolution.
    public sealed class SecretCoinSocket : MaskableGraphic
    {
        internal bool glint;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            if (glint)
            {
                Polygon(mesh, center, radius, 8, new Color(1, .80f, .41f, .8f), .22f);
                Polygon(mesh, center, radius * .65f, 8, new Color(1, 1, .94f), .26f);
                return;
            }
            Polygon(mesh, center + Vector2.down * 2, radius, 6, new Color(.085f,.075f,.075f,.95f));
            Polygon(mesh, center, radius, 6, new Color(.59f,.43f,.22f));
            Polygon(mesh, center, radius * .90f, 6, new Color(.18f,.19f,.22f));
            Polygon(mesh, center, radius * .77f, 6, new Color(.09f,.12f,.16f));
        }

        private static void Polygon(VertexHelper mesh, Vector2 center, float radius, int sides,
            Color tint, float inner = 1)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                float angle = Mathf.PI * .5f - 2 * Mathf.PI * i / sides;
                float r = (i % 2 == 0 ? 1 : inner) * radius;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r, tint, Vector2.zero);
            }
            for (int i = 0; i < sides; i++)
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % sides);
        }
    }
}
