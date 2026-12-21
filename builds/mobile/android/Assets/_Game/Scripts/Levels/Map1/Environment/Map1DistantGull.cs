using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Map1DistantGull : MonoBehaviour
    {
        public float span = 38f, passSeconds = 24f, phase;
        public bool flyLeft;

        Vector3 anchor;
        SpriteRenderer bird;
        Color skyTint;
        Camera view;

        void Awake()
        {
            anchor = transform.position;
            bird = GetComponent<SpriteRenderer>();
            skyTint = bird.color;
            view = Camera.main;
        }

        void LateUpdate()
        {
            if (!view) view = Camera.main;
            if (!view) return;

            float pass = Mathf.Repeat(Time.timeSinceLevelLoad / passSeconds + phase, 1f);
            float direction = flyLeft ? -1f : 1f;
            float arc = pass * Mathf.PI;
            Vector3 cameraOffset = view.transform.position - anchor;
            // Limit parallax to the local stretch of coast so the flock stays in its own bay.
            float x = Mathf.Clamp(cameraOffset.x * .68f, -14f, 14f);
            float y = Mathf.Clamp(cameraOffset.y * .35f, -1.8f, 1.8f);
            transform.position = anchor + new Vector3(x + (pass - .5f) * span * direction,
                y + .55f * Mathf.Sin(arc) + .12f * Mathf.Sin(arc * 6f), 0f);
            bird.flipX = flyLeft;
            Color tint = skyTint;
            tint.a *= Mathf.SmoothStep(0f, 1f, Mathf.Min(pass, 1f - pass) / .11f);
            bird.color = tint;
        }
    }
}
