using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Hiệu ứng Haki Bá Vương phong cách One Piece: bầu trời tối sầm đầy uy áp, 4 vòng xung kích đỏ-đen-vàng
    /// lan tỏa, tia sét đen viền đỏ rực (Haoshoku Lightning) giáng quanh màn hình và đánh gục cả Rồng Lửa.
    /// </summary>
    public sealed class ARHakiWaveVfx : MonoBehaviour
    {
        private const int RingCount = 4;
        private const int BoltCount = 10;
        private const int BoltSegments = 11;
        private const int StreakCount = 10;

        [SerializeField] private Camera worldCamera;
        [SerializeField] private Sprite ringSprite;
        [SerializeField] private float duration = ARDifficulty.HakiShockwaveDurationSeconds;
        [SerializeField] private float maxRadius = ARDifficulty.HakiShockwaveMaxRadius;

        private SpriteRenderer[] ringRenderers;
        private LineRenderer[] outerAuraBolts;
        private LineRenderer[] innerBlackBolts;
        private LineRenderer[] radialStreaks;
        private SpriteRenderer darkBackdropRenderer;
        private SpriteRenderer flashRenderer;
        private Texture2D solidTex;

        private bool active;
        private float elapsed;
        private Vector3 originPos;
        private bool hasDragonTarget;
        private Transform dragonTarget;

        private readonly float[] ringMultipliers = { 1.00f, 0.74f, 0.52f, 0.30f };
        private readonly Color[] ringColors =
        {
            new Color(0.08f, 0.01f, 0.03f, 0.90f), // Vòng ngoài áp lực đen-đỏ Bá Vương
            new Color(1.00f, 0.10f, 0.14f, 0.98f), // Vòng xung kích đỏ thẫm rực lửa
            new Color(0.06f, 0.01f, 0.02f, 0.94f), // Vòng viền mực đen One Piece
            new Color(1.00f, 0.86f, 0.34f, 0.96f)  // Lõi bùng nổ vàng-trắng
        };

        public bool IsPlaying => active;
        public float CurrentRadius { get; private set; }

        public void Configure(Camera cam, Sprite hakiRingSprite)
        {
            worldCamera = cam;
            ringSprite = hakiRingSprite;
            EnsureVisuals();
            ResetWave();
        }

        public void ResetWave()
        {
            active = false;
            elapsed = 0f;
            CurrentRadius = 0f;
            hasDragonTarget = false;
            dragonTarget = null;

            if (ringRenderers != null)
            {
                for (int i = 0; i < ringRenderers.Length; i++)
                {
                    if (ringRenderers[i] != null) ringRenderers[i].gameObject.SetActive(false);
                }
            }
            SetLineArrayEnabled(outerAuraBolts, false);
            SetLineArrayEnabled(innerBlackBolts, false);
            SetLineArrayEnabled(radialStreaks, false);

            if (darkBackdropRenderer != null)
            {
                Color dc = darkBackdropRenderer.color;
                dc.a = 0f;
                darkBackdropRenderer.color = dc;
                darkBackdropRenderer.gameObject.SetActive(false);
            }
            if (flashRenderer != null)
            {
                Color fc = flashRenderer.color;
                fc.a = 0f;
                flashRenderer.color = fc;
                flashRenderer.gameObject.SetActive(false);
            }
        }

        public void PlayWave(Vector3 worldOrigin, Transform dragonTransform = null)
        {
            EnsureVisuals();
            active = true;
            elapsed = 0f;
            originPos = new Vector3(worldOrigin.x, worldOrigin.y, 0f);
            dragonTarget = dragonTransform;
            hasDragonTarget = dragonTransform != null;
            CurrentRadius = 3.5f;

            if (darkBackdropRenderer != null)
            {
                darkBackdropRenderer.gameObject.SetActive(true);
                darkBackdropRenderer.color = new Color(0.05f, 0.005f, 0.02f, 0.54f);
            }
            if (flashRenderer != null)
            {
                flashRenderer.gameObject.SetActive(true);
                flashRenderer.color = new Color(1f, 0.28f, 0.26f, 0.32f);
            }
            if (ringRenderers != null)
            {
                for (int i = 0; i < ringRenderers.Length; i++)
                {
                    if (ringRenderers[i] != null)
                    {
                        ringRenderers[i].gameObject.SetActive(true);
                        ringRenderers[i].transform.rotation = Quaternion.identity;
                    }
                }
            }
            SetLineArrayEnabled(outerAuraBolts, true);
            SetLineArrayEnabled(innerBlackBolts, true);
            SetLineArrayEnabled(radialStreaks, true);

            UpdateVisuals(0f);
        }

        private void Awake()
        {
            EnsureVisuals();
        }

        private void OnDestroy()
        {
            if (solidTex != null) Destroy(solidTex);
        }

        private void Update()
        {
            if (!active) return;

            elapsed += Time.deltaTime;
            float dur = Mathf.Max(0.2f, duration);
            float t = Mathf.Clamp01(elapsed / dur);
            float eased = 1f - Mathf.Pow(1f - t, 2.15f);
            CurrentRadius = Mathf.Lerp(3.5f, maxRadius, eased);

            UpdateVisuals(t);

            if (t >= 1f)
            {
                ResetWave();
            }
        }

        private void UpdateVisuals(float normT)
        {
            float baseDia = ringSprite != null ? Mathf.Max(0.2f, ringSprite.bounds.size.x) : 5.12f;
            float alphaCurve = normT < 0.18f ? 1f : Mathf.Pow(1f - Mathf.Clamp01((normT - 0.18f) / 0.82f), 1.25f);

            if (worldCamera != null)
            {
                Vector3 cp = worldCamera.transform.position;
                Vector3 camCenter = new Vector3(cp.x, cp.y, 0f);
                if (darkBackdropRenderer != null && darkBackdropRenderer.gameObject.activeSelf)
                {
                    darkBackdropRenderer.transform.position = camCenter;
                    float darkAlpha = Mathf.Clamp01(1f - normT / 0.82f) * 0.54f;
                    darkBackdropRenderer.color = new Color(0.05f, 0.005f, 0.02f, darkAlpha);
                }
                if (flashRenderer != null && flashRenderer.gameObject.activeSelf)
                {
                    flashRenderer.transform.position = camCenter;
                    float flashAlpha = Mathf.Clamp01(1f - normT / 0.22f) * 0.34f;
                    flashRenderer.color = new Color(1f, 0.35f, 0.30f, flashAlpha);
                    if (flashAlpha <= 0.002f) flashRenderer.gameObject.SetActive(false);
                }
            }

            if (ringRenderers != null)
            {
                for (int i = 0; i < ringRenderers.Length; i++)
                {
                    var sr = ringRenderers[i];
                    if (sr == null) continue;
                    float radius = CurrentRadius * ringMultipliers[i];
                    float scale = (radius * 2f) / (baseDia * 0.80f);
                    sr.transform.position = originPos;
                    sr.transform.localScale = new Vector3(scale, scale, 1f);
                    sr.transform.Rotate(0f, 0f, (i % 2 == 0 ? 85f : -95f) * Time.deltaTime);

                    Color baseCol = ringColors[i];
                    baseCol.a *= alphaCurve;
                    sr.color = baseCol;
                }
            }

            int crackleStep = Mathf.FloorToInt(normT * 16f);
            for (int b = 0; b < BoltCount; b++)
            {
                var outer = outerAuraBolts != null ? outerAuraBolts[b] : null;
                var inner = innerBlackBolts != null ? innerBlackBolts[b] : null;
                if (outer == null || inner == null) continue;

                // Focus bolts forward & upward + lock bolt 0 directly onto Fire Dragon when present
                float angle;
                float targetLen = Mathf.Lerp(5.5f, 20.5f, Mathf.Clamp01(normT * 2.4f));
                if (b == 0 && hasDragonTarget && dragonTarget != null)
                {
                    Vector2 toDragon = (Vector2)(dragonTarget.position - originPos);
                    angle = Mathf.Atan2(toDragon.y, toDragon.x);
                    targetLen = Mathf.Max(targetLen, toDragon.magnitude * 1.15f);
                }
                else
                {
                    // Fan bolts widely with dense arc forward across gameplay screen (-40 deg .. +155 deg & ground angles)
                    angle = (b / (float)BoltCount) * Mathf.PI * 2f + Mathf.Sin(b * 2.1f) * 0.18f;
                }

                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 perp = new Vector2(-dir.y, dir.x);
                float startR = Mathf.Max(0.45f, CurrentRadius * 0.14f);

                for (int p = 0; p < BoltSegments; p++)
                {
                    float frac = p / (float)(BoltSegments - 1);
                    float distAlong = Mathf.Lerp(startR, targetLen, frac);
                    float envelope = Mathf.Sin(frac * Mathf.PI);
                    float zig = (p == 0 || p == BoltSegments - 1)
                        ? 0f
                        : HashSigned(b, p, crackleStep) * (1.25f * envelope);
                    Vector3 pt = originPos + (Vector3)(dir * distAlong + perp * zig);
                    outer.SetPosition(p, pt);
                    inner.SetPosition(p, pt);
                }

                Color auraCol = new Color(1.0f, 0.10f, 0.16f, alphaCurve);
                Color coreCol = new Color(0.03f, 0.01f, 0.02f, alphaCurve);
                outer.startColor = auraCol;
                outer.endColor = new Color(auraCol.r, auraCol.g, auraCol.b, 0f);
                inner.startColor = coreCol;
                inner.endColor = new Color(coreCol.r, coreCol.g, coreCol.b, alphaCurve * 0.25f);
            }

            if (radialStreaks != null)
            {
                for (int s = 0; s < StreakCount; s++)
                {
                    var lr = radialStreaks[s];
                    if (lr == null) continue;
                    float ang = (s / (float)StreakCount) * Mathf.PI * 2f + 0.17f;
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    float r0 = Mathf.Lerp(0.8f, 16.0f, normT);
                    float r1 = r0 + Mathf.Lerp(2.4f, 6.2f, 1f - normT);
                    lr.SetPosition(0, originPos + (Vector3)(dir * r0));
                    lr.SetPosition(1, originPos + (Vector3)(dir * r1));
                    lr.startColor = new Color(1f, 0.35f, 0.28f, alphaCurve * 0.78f);
                    lr.endColor = new Color(1f, 0.92f, 0.55f, 0f);
                }
            }
        }

        private static float HashSigned(int bolt, int seg, int step)
        {
            float n = Mathf.Sin(bolt * 19.31f + seg * 7.13f + step * 31.7f) * 43758.5453f;
            float frac = n - Mathf.Floor(n);
            return (frac * 2f) - 1f;
        }

        private static void SetLineArrayEnabled(LineRenderer[] arr, bool enabled)
        {
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null) arr[i].enabled = enabled;
            }
        }

        private void EnsureVisuals()
        {
            if (ringRenderers != null && ringRenderers.Length == RingCount) return;

            Shader spriteShader = Shader.Find("Sprites/Default");
            Material lineMat = spriteShader != null ? new Material(spriteShader) : null;

            solidTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            solidTex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            solidTex.Apply();
            var solidSp = Sprite.Create(solidTex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);

            var darkGo = new GameObject("HakiDarkPressureBackdrop", typeof(SpriteRenderer));
            darkGo.transform.SetParent(transform, false);
            darkGo.transform.localScale = new Vector3(36f, 18f, 1f);
            darkBackdropRenderer = darkGo.GetComponent<SpriteRenderer>();
            darkBackdropRenderer.sprite = solidSp;
            darkBackdropRenderer.sortingOrder = 21;
            darkBackdropRenderer.color = new Color(0.05f, 0.005f, 0.02f, 0f);
            darkGo.SetActive(false);

            ringRenderers = new SpriteRenderer[RingCount];
            for (int i = 0; i < RingCount; i++)
            {
                var go = new GameObject($"HakiRing_{i}", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = ringSprite;
                sr.sortingOrder = 22 + (i > 1 ? 2 : i);
                go.SetActive(false);
                ringRenderers[i] = sr;
            }

            outerAuraBolts = new LineRenderer[BoltCount];
            innerBlackBolts = new LineRenderer[BoltCount];
            for (int i = 0; i < BoltCount; i++)
            {
                var outerGo = new GameObject($"HakiBoltAura_{i}", typeof(LineRenderer));
                outerGo.transform.SetParent(transform, false);
                var outer = outerGo.GetComponent<LineRenderer>();
                outer.useWorldSpace = true;
                outer.positionCount = BoltSegments;
                outer.startWidth = 0.46f;
                outer.endWidth = 0.07f;
                outer.numCapVertices = 2;
                outer.numCornerVertices = 2;
                outer.sortingOrder = 25;
                if (lineMat != null) outer.sharedMaterial = lineMat;
                outer.enabled = false;
                outerAuraBolts[i] = outer;

                var innerGo = new GameObject($"HakiBoltBlack_{i}", typeof(LineRenderer));
                innerGo.transform.SetParent(transform, false);
                var inner = innerGo.GetComponent<LineRenderer>();
                inner.useWorldSpace = true;
                inner.positionCount = BoltSegments;
                inner.startWidth = 0.20f;
                inner.endWidth = 0.03f;
                inner.numCapVertices = 2;
                inner.numCornerVertices = 2;
                inner.sortingOrder = 26;
                if (lineMat != null) inner.sharedMaterial = lineMat;
                inner.enabled = false;
                innerBlackBolts[i] = inner;
            }

            radialStreaks = new LineRenderer[StreakCount];
            for (int i = 0; i < StreakCount; i++)
            {
                var go = new GameObject($"HakiStreak_{i}", typeof(LineRenderer));
                go.transform.SetParent(transform, false);
                var lr = go.GetComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.startWidth = 0.10f;
                lr.endWidth = 0.02f;
                lr.sortingOrder = 24;
                if (lineMat != null) lr.sharedMaterial = lineMat;
                lr.enabled = false;
                radialStreaks[i] = lr;
            }

            var flashGo = new GameObject("HakiScreenFlash", typeof(SpriteRenderer));
            flashGo.transform.SetParent(transform, false);
            flashGo.transform.localScale = new Vector3(36f, 18f, 1f);
            flashRenderer = flashGo.GetComponent<SpriteRenderer>();
            flashRenderer.sprite = solidSp;
            flashRenderer.sortingOrder = 27;
            flashRenderer.color = new Color(1f, 0.35f, 0.30f, 0f);
            flashGo.SetActive(false);
        }
    }
}
