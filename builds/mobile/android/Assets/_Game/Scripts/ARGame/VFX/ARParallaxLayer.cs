using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Cuộn vô tận 3 bản sao ngang liền mạch theo vị trí Camera, hỗ trợ tốc độ parallax 0.1x / 0.3x / 0.6x / 1.0x.
    /// </summary>
    public sealed class ARParallaxLayer : MonoBehaviour
    {
        [SerializeField] private float parallaxFactor = 0.3f;
        [SerializeField] private float spriteWorldWidth = 20f;
        [SerializeField] private Transform camTransform;

        private readonly Transform[] tiles = new Transform[3];
        private float prevCamX;

        public void Initialize(Sprite sprite, float factor, float worldHeight, float bottomWorldY, int sortingOrder, Transform cameraTransform, Material tintMat = null)
        {
            parallaxFactor = factor;
            camTransform = cameraTransform;

            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            float spriteW = sprite.bounds.size.x;
            float spriteH = sprite.bounds.size.y;
            float uniformScale = worldHeight / Mathf.Max(0.01f, spriteH);
            spriteWorldWidth = spriteW * uniformScale;

            float centerY = bottomWorldY + worldHeight * 0.5f;
            float camX = camTransform != null ? camTransform.position.x : 0f;
            prevCamX = camX;

            for (int i = 0; i < 3; i++)
            {
                var tileGo = new GameObject($"Tile_{i}", typeof(SpriteRenderer));
                tileGo.transform.SetParent(transform, false);
                var sr = tileGo.GetComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = sortingOrder;
                if (tintMat != null) sr.sharedMaterial = tintMat;

                tileGo.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
                tileGo.transform.position = new Vector3(camX + (i - 1) * spriteWorldWidth, centerY, 0f);
                tiles[i] = tileGo.transform;
            }
        }

        public void ResetToCamera(float camX)
        {
            prevCamX = camX;
            if (tiles[0] == null) return;
            float y = tiles[0].position.y;
            for (int i = 0; i < 3; i++)
            {
                if (tiles[i] != null) tiles[i].position = new Vector3(camX + (i - 1) * spriteWorldWidth, y, 0f);
            }
        }

        private void Awake()
        {
            if (tiles[0] == null && transform.childCount >= 3)
            {
                for (int i = 0; i < 3; i++) tiles[i] = transform.GetChild(i);
            }
            if (camTransform != null) prevCamX = camTransform.position.x;
        }

        private void LateUpdate()
        {
            if (camTransform == null || tiles[0] == null || spriteWorldWidth <= 0.1f) return;

            float camX = camTransform.position.x;
            float deltaCam = camX - prevCamX;
            prevCamX = camX;

            // Factor = 1.0 => fixed in world (tiles scroll past camera at 1.0x camera speed).
            // Factor = 0.1 => layer moves at 0.9x camera speed so relative screen scroll is 0.1x.
            float moveX = deltaCam * (1f - parallaxFactor);
            for (int i = 0; i < 3; i++)
            {
                if (tiles[i] != null) tiles[i].position += new Vector3(moveX, 0f, 0f);
            }

            // Wrap leftmost tile to right side if it falls behind camera - 1.5 * width
            for (int i = 0; i < 3; i++)
            {
                if (tiles[i] == null) continue;
                float diff = tiles[i].position.x - camX;
                if (diff < -1.5f * spriteWorldWidth)
                {
                    tiles[i].position += new Vector3(spriteWorldWidth * 3f, 0f, 0f);
                }
                else if (diff > 1.5f * spriteWorldWidth)
                {
                    tiles[i].position -= new Vector3(spriteWorldWidth * 3f, 0f, 0f);
                }
            }
        }
    }
}
