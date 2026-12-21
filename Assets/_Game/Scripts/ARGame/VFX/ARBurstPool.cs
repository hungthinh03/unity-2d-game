using System.Collections.Generic;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Object pool nhẹ cho hiệu ứng va chạm (0.4s) + mảnh gỗ/tuyết văng (0.6s) + rung camera nhẹ.
    /// </summary>
    public sealed class ARBurstPool : MonoBehaviour
    {
        private sealed class ActiveBurst
        {
            public SpriteRenderer renderer;
            public float elapsed;
            public float duration;
            public float endScale;
        }

        private sealed class ActiveDebris
        {
            public SpriteRenderer renderer;
            public Vector2 vel;
            public float spin;
            public float elapsed;
            public float duration;
        }

        [SerializeField] private Sprite burstSprite;
        [SerializeField] private Sprite[] debrisSprites;
        [SerializeField] private Camera shakeCamera;

        private readonly Queue<SpriteRenderer> burstIdle = new Queue<SpriteRenderer>(8);
        private readonly Queue<SpriteRenderer> debrisIdle = new Queue<SpriteRenderer>(32);
        private readonly List<ActiveBurst> activeBursts = new List<ActiveBurst>(8);
        private readonly List<ActiveDebris> activeDebris = new List<ActiveDebris>(32);

        private float shakeTimer;
        private float shakeMagnitude;
        private Vector3 shakeOffset;

        public Vector3 CurrentShakeOffset => shakeOffset;

        public void Configure(Sprite burst, Sprite[] chunks, Camera cam)
        {
            burstSprite = burst;
            debrisSprites = chunks;
            shakeCamera = cam;
        }

        public void SpawnImpactBurst(Vector3 worldPos, Color tint, float scale = 1.25f)
        {
            if (burstSprite == null) return;
            var sr = RentSpriteRenderer(burstIdle, "ARBurst");
            sr.sprite = burstSprite;
            sr.color = tint;
            sr.sortingOrder = 22;
            sr.transform.position = worldPos;
            sr.transform.localScale = Vector3.one * (scale * 0.4f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            sr.gameObject.SetActive(true);
            activeBursts.Add(new ActiveBurst
            {
                renderer = sr,
                elapsed = 0f,
                duration = 0.4f,
                endScale = scale
            });
        }

        public void SpawnShatterDebris(Vector3 worldPos, Color tint, int count = 8, float cameraShake = 0.14f)
        {
            if (debrisSprites != null && debrisSprites.Length > 0)
            {
                int n = Mathf.Clamp(count, 6, 10);
                for (int i = 0; i < n; i++)
                {
                    var sr = RentSpriteRenderer(debrisIdle, "ARDebris");
                    sr.sprite = debrisSprites[i % debrisSprites.Length];
                    sr.color = tint;
                    sr.sortingOrder = 21;
                    sr.transform.position = worldPos + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.35f, 0.35f), 0f);
                    sr.transform.localScale = Vector3.one * Random.Range(0.24f, 0.42f);
                    sr.gameObject.SetActive(true);

                    activeDebris.Add(new ActiveDebris
                    {
                        renderer = sr,
                        vel = new Vector2(Random.Range(-3.5f, 5.5f), Random.Range(2.5f, 7.5f)),
                        spin = Random.Range(-540f, 540f),
                        elapsed = 0f,
                        duration = 0.6f
                    });
                }
            }

            if (cameraShake > 0f)
            {
                TriggerCameraShake(0.18f, cameraShake);
            }
        }

        public void TriggerCameraShake(float duration, float magnitude)
        {
            if (magnitude <= 0f || duration <= 0f) return;
            shakeTimer = Mathf.Max(shakeTimer, duration);
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            for (int i = activeBursts.Count - 1; i >= 0; i--)
            {
                var b = activeBursts[i];
                b.elapsed += dt;
                float t = Mathf.Clamp01(b.elapsed / b.duration);
                float s = Mathf.Lerp(b.endScale * 0.4f, b.endScale, 1f - (1f - t) * (1f - t));
                b.renderer.transform.localScale = Vector3.one * s;
                Color c = b.renderer.color;
                c.a = 1f - t;
                b.renderer.color = c;

                if (t >= 1f)
                {
                    b.renderer.gameObject.SetActive(false);
                    burstIdle.Enqueue(b.renderer);
                    activeBursts.RemoveAt(i);
                }
            }

            for (int i = activeDebris.Count - 1; i >= 0; i--)
            {
                var d = activeDebris[i];
                d.elapsed += dt;
                float t = Mathf.Clamp01(d.elapsed / d.duration);
                d.vel.y -= 16f * dt;
                d.renderer.transform.position += (Vector3)(d.vel * dt);
                d.renderer.transform.Rotate(0f, 0f, d.spin * dt);
                Color c = d.renderer.color;
                c.a = 1f - t * t;
                d.renderer.color = c;

                if (t >= 1f)
                {
                    d.renderer.gameObject.SetActive(false);
                    debrisIdle.Enqueue(d.renderer);
                    activeDebris.RemoveAt(i);
                }
            }

            if (shakeTimer > 0f)
            {
                shakeTimer -= dt;
                shakeOffset = new Vector3(
                    Random.Range(-shakeMagnitude, shakeMagnitude),
                    Random.Range(-shakeMagnitude, shakeMagnitude),
                    0f);
                if (shakeTimer <= 0f)
                {
                    shakeMagnitude = 0f;
                    shakeOffset = Vector3.zero;
                }
            }
            else
            {
                shakeOffset = Vector3.zero;
            }
        }

        private SpriteRenderer RentSpriteRenderer(Queue<SpriteRenderer> pool, string prefix)
        {
            while (pool.Count > 0)
            {
                var item = pool.Dequeue();
                if (item != null) return item;
            }
            var go = new GameObject(prefix, typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            return go.GetComponent<SpriteRenderer>();
        }
    }
}
