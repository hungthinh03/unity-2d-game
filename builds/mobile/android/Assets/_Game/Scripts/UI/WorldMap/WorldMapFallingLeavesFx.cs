using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Object Pool 6–10 lá đỏ rơi chéo từ tán cây cổ thụ, xoay và lắc nhẹ theo gió với kích thước ngẫu nhiên.
    /// </summary>
    public sealed class WorldMapFallingLeavesFx : MonoBehaviour
    {
        private sealed class LeafSlot
        {
            public Image image;
            public RectTransform rect;
            public bool active;
            public Vector2 pos;
            public Vector2 vel;
            public float baseSize;
            public float rot;
            public float rotSpeed;
            public float swayAmp;
            public float swayFreq;
            public float swayPhase;
            public float age;
            public float maxAge;
            public Color tint;
        }

        [Header("Falling Red Leaves Pool (6 to 10 simultaneous)")]
        public Sprite[] leafSprites = new Sprite[0];
        [Range(6, 12)] public int minActiveLeaves = 6;
        [Range(6, 14)] public int maxActiveLeaves = 10;
        public Vector2 spawnXRange = new Vector2(-120f, 880f);
        public Vector2 spawnYRange = new Vector2(310f, 540f);
        public float minY = -560f;
        public float minX = -1020f;
        public float baseLeafSize = 36f;

        private readonly List<LeafSlot> pool = new List<LeafSlot>(12);
        private int targetActiveCount = 8;
        private float retargetTimer;

        public int PoolCapacity => pool.Count;

        public int ActiveLeafCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < pool.Count; i++)
                {
                    if (pool[i].active) c++;
                }
                return c;
            }
        }

        private void OnEnable()
        {
            InitializePool();
        }

        private void Update()
        {
            StepLeaves(Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f), WorldMapUI.ReducedMotion);
        }

        public void InitializePool()
        {
            EnsurePool();
            targetActiveCount = Mathf.Clamp(Random.Range(minActiveLeaves, maxActiveLeaves + 1), minActiveLeaves, maxActiveLeaves);
            PrewarmMidflight();
        }

        public void StepLeaves(float dt, bool reducedMotion = false)
        {
            if (reducedMotion || dt <= 0f) return;
            EnsurePool();
            retargetTimer -= dt;
            if (retargetTimer <= 0f)
            {
                retargetTimer = Random.Range(3.5f, 6.5f);
                targetActiveCount = Mathf.Clamp(Random.Range(minActiveLeaves, maxActiveLeaves + 1), minActiveLeaves, maxActiveLeaves);
            }

            int active = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                var leaf = pool[i];
                if (!leaf.active) continue;

                leaf.age += dt;
                leaf.pos += leaf.vel * dt;
                leaf.rot += leaf.rotSpeed * dt;

                if (leaf.pos.y < minY || leaf.pos.x < minX || leaf.age >= leaf.maxAge)
                {
                    if (active < targetActiveCount)
                    {
                        SpawnLeaf(leaf, 0f);
                        active++;
                    }
                    else
                    {
                        leaf.active = false;
                        leaf.image.enabled = false;
                        continue;
                    }
                }
                else
                {
                    active++;
                }

                ApplyLeafPose(leaf);
            }

            // Ensure active count never drops below 6 even right after retargeting
            while (active < minActiveLeaves || active < targetActiveCount)
            {
                var idle = FindIdleSlot();
                if (idle == null) break;
                SpawnLeaf(idle, 0f);
                ApplyLeafPose(idle);
                active++;
            }
        }

        private void EnsurePool()
        {
            int cap = Mathf.Max(maxActiveLeaves + 2, 12);
            while (pool.Count < cap)
            {
                var go = new GameObject($"RedLeaf_{pool.Count:00}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.enabled = false;
                pool.Add(new LeafSlot
                {
                    image = img,
                    rect = img.rectTransform,
                    active = false
                });
            }
        }

        private void PrewarmMidflight()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (i < targetActiveCount)
                {
                    SpawnLeaf(pool[i], Random.Range(0.05f, 0.82f));
                    ApplyLeafPose(pool[i]);
                }
                else
                {
                    pool[i].active = false;
                    pool[i].image.enabled = false;
                }
            }
        }

        private LeafSlot FindIdleSlot()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].active) return pool[i];
            }
            return null;
        }

        private void SpawnLeaf(LeafSlot leaf, float startFrac)
        {
            leaf.active = true;
            leaf.image.enabled = true;
            if (leafSprites != null && leafSprites.Length > 0)
            {
                leaf.image.sprite = leafSprites[Random.Range(0, leafSprites.Length)];
            }

            float scaleRand = Random.Range(0.58f, 1.24f);
            leaf.baseSize = baseLeafSize * scaleRand;
            leaf.rect.sizeDelta = new Vector2(leaf.baseSize, leaf.baseSize);

            // Diagonal breeze from giant upper-right / center autumn canopy down-left
            leaf.vel = new Vector2(Random.Range(-115f, -58f), Random.Range(-88f, -50f));
            leaf.rot = Random.Range(0f, 360f);
            leaf.rotSpeed = Random.Range(42f, 125f) * (Random.value < 0.5f ? -1f : 1f);
            leaf.swayAmp = Random.Range(18f, 44f);
            leaf.swayFreq = Random.Range(1.5f, 2.9f);
            leaf.swayPhase = Random.Range(0f, Mathf.PI * 2f);
            leaf.maxAge = Random.Range(10.5f, 15.5f);
            leaf.age = startFrac * leaf.maxAge;

            float shade = Random.Range(0.86f, 1.0f);
            leaf.tint = new Color(1f, shade * Random.Range(0.74f, 0.96f), shade * 0.72f, 0.94f);

            Vector2 origin = new Vector2(
                Random.Range(spawnXRange.x, spawnXRange.y),
                Random.Range(spawnYRange.x, spawnYRange.y));
            leaf.pos = origin + leaf.vel * leaf.age;
        }

        private void ApplyLeafPose(LeafSlot leaf)
        {
            float swayX = Mathf.Sin(leaf.age * leaf.swayFreq + leaf.swayPhase) * leaf.swayAmp;
            leaf.rect.anchoredPosition = leaf.pos + new Vector2(swayX, 0f);
            float flutterTilt = Mathf.Cos(leaf.age * (leaf.swayFreq * 1.4f) + leaf.swayPhase) * 14f;
            leaf.rect.localRotation = Quaternion.Euler(0f, 0f, leaf.rot + flutterTilt);
            float scaleFlutterX = Mathf.Lerp(0.68f, 1.05f, 0.5f + 0.5f * Mathf.Cos(leaf.age * leaf.swayFreq * 1.2f + leaf.swayPhase));
            leaf.rect.localScale = new Vector3(scaleFlutterX, 1f, 1f);

            float fadeIn = Mathf.Clamp01(leaf.age / 0.65f);
            float fadeBottom = Mathf.Clamp01((leaf.pos.y - minY) / 140f);
            float fadeLife = Mathf.Clamp01((leaf.maxAge - leaf.age) / 0.9f);
            Color c = leaf.tint;
            c.a *= fadeIn * fadeBottom * fadeLife;
            leaf.image.color = c;
        }
    }
}
