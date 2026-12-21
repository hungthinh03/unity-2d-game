using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>Camera-relative, repeating scenery. World props and collision never move with these layers.</summary>
    [ExecuteAlways, DefaultExecutionOrder(220)]
    public sealed class Map1ScenicLayer : MonoBehaviour
    {
        public enum Region { Outdoors, Village, Cavern, Woodland, Everywhere, OpeningBridge }
        public Camera view;
        public Transform player;
        public SpriteRenderer[] tiles;
        public Region region;
        public float tileWidth = 40;
        public float tileHeight = 14;
        [Range(0, 1.2f)] public float parallax = .2f;
        [Range(0, 1)] public float verticalParallax = .2f;
        public float centerY = 2;
        public Color tint = Color.white;
        public bool mirrorAlternate;
        public bool hideAtOpeningBridge;
        public bool fadeBelowDock;
        public Vector2 openingFadeRange = new Vector2(34, 46);

        public void Refresh()
        {
            if (view == null || tiles == null || tiles.Length == 0 || tileWidth <= 0) return;
            Vector3 cameraPosition = view.transform.position;
            float x = Application.isPlaying && player != null ? player.position.x : cameraPosition.x;
            float cave = Smooth(91, 108, x) * (1 - Smooth(174, 193, x));
            float woods = Smooth(189, 210, x) * (1 - Smooth(369, 398, x));
            float opacity = region == Region.Cavern ? cave : region == Region.Outdoors ? 1 - cave
                : region == Region.Woodland ? woods * (1 - cave)
                : region == Region.Village ? (1 - woods) * (1 - cave)
                : region == Region.OpeningBridge ? 1 - Smooth(openingFadeRange.x, openingFadeRange.y, x) : 1;
            if (hideAtOpeningBridge) opacity *= Smooth(32, 46, x);
            if (fadeBelowDock)
                opacity *= Smooth(-3.8f, 4.5f, Application.isPlaying && player != null ? player.position.y : cameraPosition.y);
            float travel = cameraPosition.x * parallax;
            int middle = Mathf.FloorToInt(travel / tileWidth);
            float y = centerY + cameraPosition.y * (1 - verticalParallax);
            for (int i = 0; i < tiles.Length; i++)
            {
                var sr = tiles[i];
                if (sr == null || sr.sprite == null) continue;
                int tile = middle + i - tiles.Length / 2;
                sr.flipX = mirrorAlternate && (tile & 1) != 0;
                var bounds = sr.sprite.bounds;
                sr.transform.localScale = new Vector3((tileWidth + .04f) / bounds.size.x, tileHeight / bounds.size.y, 1);
                // Scenic tiles are laid out by their visual centre, including sprites imported with a foot pivot.
                var offset = bounds.center;
                if (sr.flipX) offset.x = -offset.x;
                if (sr.flipY) offset.y = -offset.y;
                sr.transform.position = new Vector3(tile * tileWidth + cameraPosition.x - travel, y, 0)
                    - sr.transform.TransformVector(offset);
                var color = tint; color.a *= opacity; sr.color = color;
            }
        }
        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        void LateUpdate() => Refresh();
    }
}
