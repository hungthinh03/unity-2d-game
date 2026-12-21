using UnityEngine;

namespace NordicPlatformer.World
{
    /// <summary>Artwork size is independent of the gameplay collider.</summary>
    public static class SpritePlacement2D
    {
        public static void Height(SpriteRenderer renderer, float targetHeight)
        {
            if (renderer == null || renderer.sprite == null) return;
            float scale = targetHeight / Mathf.Max(.001f, renderer.sprite.bounds.size.y);
            renderer.transform.localScale = new Vector3(scale, scale, 1);
        }

        public static void Bottom(SpriteRenderer renderer, float worldY, float inset = .08f)
        {
            if (renderer == null || renderer.sprite == null) return;
            var position = renderer.transform.position;
            position.y += worldY - inset - renderer.bounds.min.y;
            renderer.transform.position = position;
        }
    }
}
