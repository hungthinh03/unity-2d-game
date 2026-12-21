using System.Collections.Generic;
using NordicPlatformer.Items;
using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    [RequireComponent(typeof(MidgardInteractable))]
    public sealed class Map1BreakableProp : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite intactSprite;
        [SerializeField] private Sprite crackedSprite;
        [SerializeField] private CoinPickup coinPrefab;
        [SerializeField, Min(0)] private int coinDropCount = 3;
        [SerializeField] private Vector2 coinSpawnOffset = new Vector2(0f, 0.45f);
        [SerializeField, Min(0)] private int hitShardCount = 4;
        [SerializeField, Min(0)] private int breakShardCount = 10;
        [SerializeField] private Color woodShardColor = new Color(0.56f, 0.36f, 0.20f, 1f);
        [SerializeField] private Color bandShardColor = new Color(0.25f, 0.28f, 0.33f, 1f);
        [SerializeField, Min(0f)] private float shakeAmplitude = 0.08f;
        [SerializeField] private Transform dropContainer;

        private MidgardInteractable interactable;
        private Vector3 baseVisualLocalPos;
        private Quaternion baseVisualLocalRot = Quaternion.identity;
        private Color baseVisualColor = Color.white;
        private float shakeRemaining;
        private readonly List<GameObject> spawnedDrops = new List<GameObject>(8);
        private static Sprite sharedChipSprite;

        public void Configure(
            SpriteRenderer targetVisual,
            Sprite intact,
            Sprite cracked,
            CoinPickup coinTemplate,
            int dropCoins,
            Transform runtimeContainer = null)
        {
            visual = targetVisual;
            intactSprite = intact;
            crackedSprite = cracked;
            coinPrefab = coinTemplate;
            coinDropCount = Mathf.Max(0, dropCoins);
            dropContainer = runtimeContainer;
            if (visual != null)
            {
                baseVisualLocalPos = visual.transform.localPosition;
                baseVisualLocalRot = visual.transform.localRotation;
                baseVisualColor = visual.color;
            }
        }

        private void Awake()
        {
            InitializeCaches();
        }

        private void OnEnable()
        {
            BindEvents();
        }

        public void InitializeCaches()
        {
            interactable = GetComponent<MidgardInteractable>();
            if (visual == null)
                visual = GetComponentInChildren<SpriteRenderer>();

            if (visual != null)
            {
                if (intactSprite == null)
                    intactSprite = visual.sprite;
                baseVisualLocalPos = visual.transform.localPosition;
                baseVisualLocalRot = visual.transform.localRotation;
                baseVisualColor = visual.color;
            }
        }

        public void BindEvents()
        {
            if (interactable == null)
                InitializeCaches();
            if (interactable == null) return;

            interactable.Damaged -= HandleDamaged;
            interactable.Broken -= HandleBroken;
            interactable.ResetOccurred -= HandleReset;

            interactable.Damaged += HandleDamaged;
            interactable.Broken += HandleBroken;
            interactable.ResetOccurred += HandleReset;
        }

        private void OnDisable()
        {
            if (interactable == null) return;
            interactable.Damaged -= HandleDamaged;
            interactable.Broken -= HandleBroken;
            interactable.ResetOccurred -= HandleReset;
        }

        private void Update()
        {
            if (shakeRemaining <= 0f || visual == null) return;

            shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.deltaTime);
            float t = shakeRemaining / 0.22f;
            float wave = Mathf.Sin((1f - t) * 44f) * t;
            visual.transform.localPosition = baseVisualLocalPos + new Vector3(wave * shakeAmplitude, Mathf.Abs(wave) * shakeAmplitude * 0.25f, 0f);
            visual.transform.localRotation = baseVisualLocalRot * Quaternion.Euler(0f, 0f, -wave * 8.5f);

            if (shakeRemaining <= 0f)
            {
                visual.transform.localPosition = baseVisualLocalPos;
                visual.transform.localRotation = baseVisualLocalRot;
            }
        }

        private void HandleDamaged(int remainingHits)
        {
            if (visual != null)
            {
                if (crackedSprite != null)
                {
                    visual.sprite = crackedSprite;
                    visual.color = baseVisualColor;
                }
                else
                {
                    visual.color = Color.Lerp(baseVisualColor, new Color(0.95f, 0.72f, 0.48f, baseVisualColor.a), 0.55f);
                }
            }

            shakeRemaining = 0.22f;
            SpawnShards(hitShardCount, speedMin: 2.2f, speedMax: 4.4f);
        }

        private void HandleBroken()
        {
            shakeRemaining = 0f;
            SpawnShards(breakShardCount, speedMin: 3.0f, speedMax: 6.4f);
            SpawnCoinDrops();
        }

        private void HandleReset()
        {
            shakeRemaining = 0f;
            if (visual != null)
            {
                if (intactSprite != null)
                    visual.sprite = intactSprite;
                visual.color = baseVisualColor;
                visual.transform.localPosition = baseVisualLocalPos;
                visual.transform.localRotation = baseVisualLocalRot;
            }

            for (int i = 0; i < spawnedDrops.Count; i++)
            {
                if (spawnedDrops[i] == null) continue;
                if (Application.isPlaying)
                    Destroy(spawnedDrops[i]);
                else
                    DestroyImmediate(spawnedDrops[i]);
            }
            spawnedDrops.Clear();
        }

        private Transform ResolveRuntimeParent()
        {
            if (dropContainer != null)
                return dropContainer;
            if (transform.parent != null)
                return transform.parent;
            return null;
        }

        private void SpawnShards(int count, float speedMin, float speedMax)
        {
            if (count <= 0) return;

            Transform parent = ResolveRuntimeParent();
            Sprite chip = GetChipSprite();
            int layerId = visual != null ? visual.sortingLayerID : 0;
            int sortOrder = (visual != null ? visual.sortingOrder : 12) + 2;
            Vector3 origin = transform.position + new Vector3(0f, 0.45f, 0f);

            for (int i = 0; i < count; i++)
            {
                float frac = (i + 0.5f) / count;
                float angle = Mathf.Lerp(28f, 152f, frac) + Mathf.Sin(i * 4.17f + Time.time * 13f) * 14f;
                float speed = Mathf.Lerp(speedMin, speedMax, ((i * 37) % 100) / 99f);
                Vector2 vel = new Vector2(
                    Mathf.Cos(angle * Mathf.Deg2Rad) * speed,
                    Mathf.Sin(angle * Mathf.Deg2Rad) * speed + 1.1f);

                var shardGo = new GameObject("WoodShard");
                if (parent != null)
                    shardGo.transform.SetParent(parent, true);
                shardGo.transform.position = origin + new Vector3((frac - 0.5f) * 0.45f, ((i % 3) - 1) * 0.12f, 0f);
                float sx = 0.24f + (i % 3) * 0.08f;
                float sy = 0.14f + ((i + 1) % 2) * 0.06f;
                shardGo.transform.localScale = new Vector3(sx, sy, 1f);

                var sr = shardGo.AddComponent<SpriteRenderer>();
                sr.sprite = chip;
                sr.sortingLayerID = layerId;
                sr.sortingOrder = sortOrder;
                sr.color = (i % 4 == 1) ? bandShardColor : woodShardColor;

                var shard = shardGo.AddComponent<BreakableShard2D>();
                shard.Launch(sr, vel, angularSpeed: ((i % 2 == 0) ? 1f : -1f) * (360f + (i % 4) * 140f), lifetime: 0.58f);
            }
        }

        private void SpawnCoinDrops()
        {
            if (coinDropCount <= 0 || coinPrefab == null) return;

            Transform parent = ResolveRuntimeParent();
            Vector3 origin = transform.position + (Vector3)coinSpawnOffset;
            int groundMask = 1 << LayerMask.NameToLayer("Ground");

            for (int i = 0; i < coinDropCount; i++)
            {
                float centerFrac = coinDropCount == 1 ? 0f : (i / (float)(coinDropCount - 1) - 0.5f) * 2f;
                Vector2 launchVel = new Vector2(
                    centerFrac * 2.25f + Mathf.Sin(i * 2.9f) * 0.25f,
                    5.4f + (i % 2) * 1.1f);

                var coin = Instantiate(coinPrefab, origin, Quaternion.identity, parent);
                coin.name = $"{name}_DropCoin_{i + 1}";
                spawnedDrops.Add(coin.gameObject);

                LaunchCoin(coin.gameObject, launchVel, groundMask, .14f);
            }
        }

        private static Sprite GetChipSprite()
        {
            if (sharedChipSprite != null) return sharedChipSprite;

            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "BreakableChipTex"
            };
            var px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply(false, true);

            sharedChipSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            return sharedChipSprite;
        }

        private sealed class BreakableShard2D : MonoBehaviour
        {
            private SpriteRenderer rendererRef;
            private Vector2 velocity;
            private float angularVelocity;
            private float maxLife;
            private float elapsed;

            public void Launch(SpriteRenderer sr, Vector2 initialVelocity, float angularSpeed, float lifetime)
            {
                rendererRef = sr;
                velocity = initialVelocity;
                angularVelocity = angularSpeed;
                maxLife = Mathf.Max(0.15f, lifetime);
            }

            private void Update()
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                if (dt <= 0f) return;

                elapsed += dt;
                velocity.y -= 17.5f * dt;
                transform.position += new Vector3(velocity.x * dt, velocity.y * dt, 0f);
                transform.Rotate(0f, 0f, angularVelocity * dt);

                if (rendererRef != null)
                {
                    Color c = rendererRef.color;
                    c.a = Mathf.Clamp01(1f - Mathf.Pow(elapsed / maxLife, 2f));
                    rendererRef.color = c;
                }

                if (elapsed >= maxLife)
                    Destroy(gameObject);
            }
        }

        internal static void LaunchCoin(GameObject coin, Vector2 velocity, int groundMask, float pickupDelay)
        {
            coin.AddComponent<DroppedCoinArc2D>().Launch(velocity, groundMask, pickupDelay);
        }

        private sealed class DroppedCoinArc2D : MonoBehaviour
        {
            private Vector2 velocity;
            private int groundMask;
            private float delayRemaining;
            private Collider2D coinCollider;
            private int bounces;
            private bool settled;

            public void Launch(Vector2 initialVelocity, int groundLayerMask, float pickupDelay)
            {
                velocity = initialVelocity;
                groundMask = groundLayerMask != 0 ? groundLayerMask : Physics2D.DefaultRaycastLayers;
                delayRemaining = Mathf.Max(0f, pickupDelay);
                coinCollider = GetComponent<Collider2D>();
                if (coinCollider != null && delayRemaining > 0f)
                    coinCollider.enabled = false;
            }

            private void OnDisable()
            {
                if (coinCollider != null)
                    coinCollider.enabled = true;
            }

            private void Update()
            {
                float dt = Mathf.Min(Time.deltaTime, 0.04f);
                if (dt <= 0f) return;

                if (delayRemaining > 0f)
                {
                    delayRemaining -= dt;
                    if (delayRemaining <= 0f && coinCollider != null)
                        coinCollider.enabled = true;
                }

                if (settled) return;

                Vector2 pos = transform.position;
                velocity.y -= 24f * dt;
                Vector2 next = pos + velocity * dt;

                if (velocity.y < 0f)
                {
                    RaycastHit2D hit = Physics2D.Raycast(new Vector2(next.x, pos.y + 0.25f), Vector2.down, 1.2f, groundMask);
                    float restY = hit.collider != null ? hit.point.y + 0.34f : float.MinValue;
                    if (hit.collider != null && next.y <= restY)
                    {
                        next.y = restY;
                        if (bounces == 0 && velocity.y < -2.4f)
                        {
                            bounces = 1;
                            velocity.x *= 0.45f;
                            velocity.y = -velocity.y * 0.34f;
                        }
                        else
                        {
                            settled = true;
                            if (coinCollider != null) coinCollider.enabled = true;
                            transform.position = new Vector3(next.x, restY, transform.position.z);
                            Destroy(this);
                            return;
                        }
                    }
                }

                transform.position = new Vector3(next.x, next.y, transform.position.z);
            }
        }
    }
}
