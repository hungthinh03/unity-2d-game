using NordicPlatformer.UI;
using UnityEngine;

namespace NordicPlatformer.Levels.StyleLock
{
    /// <summary>
    /// Animates a distant dragon silhouette circling through the storm clouds in early summit zones
    /// to foreshadow the final boss encounter at Guardian Forecourt.
    /// </summary>
    public sealed class DragonSkyForeshadow2D : MonoBehaviour
    {
        public SpriteRenderer visual;
        public Sprite[] flightFrames = System.Array.Empty<Sprite>();
        public Vector2 center = new Vector2(10f, 9.5f);
        public Vector2 radius = new Vector2(18f, 1.4f);
        public float speed = 0.28f;
        public float frameRate = 11f;
        public float baseScale = 0.48f;

        private void Awake()
        {
            if (visual == null) visual = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (visual == null || Time.timeScale <= 0f) return;
            if (PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1)
            {
                transform.localPosition = center;
                return;
            }

            float t = Time.time * speed;
            float angle = t * Mathf.PI * 2f;
            float x = center.x + Mathf.Sin(angle) * radius.x;
            float y = center.y + Mathf.Sin(angle * 2f) * radius.y;
            bool movingRight = Mathf.Cos(angle) >= 0f;

            transform.localPosition = new Vector3(x, y, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(angle) * 7f);
            float depthScale = baseScale * (0.92f + 0.08f * Mathf.Sin(angle));
            transform.localScale = new Vector3(depthScale, depthScale, 1f);

            visual.flipX = !movingRight;
            if (flightFrames != null && flightFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(Time.time * frameRate) % flightFrames.Length;
                visual.sprite = flightFrames[idx];
            }
        }
    }
}
