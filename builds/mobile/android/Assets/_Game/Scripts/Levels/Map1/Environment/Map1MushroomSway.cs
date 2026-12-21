using NordicPlatformer.Player;
using NordicPlatformer.UI;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace NordicPlatformer.World.Map1
{
    /// <summary>
    /// Animates decorative Map1 mushrooms with gentle idle breeze swaying and faster
    /// directional lean in the running player's wake, anchored cleanly at their stem roots.
    /// </summary>
    [DefaultExecutionOrder(235)]
    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    public sealed class Map1MushroomSway : MonoBehaviour
    {
        private static readonly int SwayParamsId = Shader.PropertyToID("_SwayParams");
        private static readonly int UvBoundsId = Shader.PropertyToID("_UvBounds");

        [Header("Material & Target")]
        [SerializeField] private Material swayMaterial;
        [SerializeField] private PlayerMovement player;

        [Header("Idle & Wake Sway")]
        [SerializeField, Min(0.2f)] private float idleFrequency = 1.90f;
        [SerializeField, Min(0f)] private float runFrequencyBoost = 4.90f;
        [SerializeField, Range(0f, 0.25f)] private float idleAmpFraction = 0.055f;
        [SerializeField, Range(0f, 0.25f)] private float runAmpBoostFraction = 0.072f;
        [SerializeField, Range(0f, 0.45f)] private float runLeanFraction = 0.21f;

        [Header("Player Proximity & Response")]
        [SerializeField, Min(1f)] private float wakeRadiusX = 11.5f;
        [SerializeField, Min(1f)] private float wakeRadiusY = 6.5f;
        [SerializeField, Min(0.5f)] private float fullRunSpeed = 7.0f;
        [SerializeField, Min(0.5f)] private float wakeAttackRate = 8.5f;
        [SerializeField, Min(0.5f)] private float wakeReleaseRate = 2.4f;
        [SerializeField, Min(0.5f)] private float leanAttackRate = 9.5f;
        [SerializeField, Min(0.5f)] private float leanReleaseRate = 2.8f;
        [SerializeField] private float phaseOffset;

        private SpriteRenderer visual;
        private Sprite originalSprite;
        private Sprite subdividedSprite;
        private Material previousMaterial;
        private MaterialPropertyBlock props;
        private bool reducedMotion;
        private bool meshReady;

        private float swayPhase;
        private float wakeActivity;
        private float leanFactor;
        private float currentFrequency;
        private float currentAmpNormalized;
        private float spriteHeightUnits = 1f;
        private Vector3 lastPlayerPos;
        private bool hasLastPlayerPos;

        public float CurrentPhase => swayPhase;
        public float CurrentFrequency => currentFrequency;
        public float CurrentWakeActivity => wakeActivity;
        public float CurrentLeanNormalized => leanFactor;
        public float CurrentAmpNormalized => currentAmpNormalized;
        public float CurrentLeanLocalUnits => leanFactor * spriteHeightUnits * GetWorldToLocalSignX();

        public void Configure(Material material, PlayerMovement targetPlayer = null, float seedPhase = 0f)
        {
            swayMaterial = material;
            if (targetPlayer != null) player = targetPlayer;
            phaseOffset = seedPhase;
            swayPhase = seedPhase;
            if (Application.isPlaying && isActiveAndEnabled)
                SetupVisualMesh();
        }

        public void SetTuning(
            float idleFreq,
            float runBoostFreq,
            float idleAmp,
            float runBoostAmp,
            float leanFrac,
            float radiusX,
            float radiusY)
        {
            idleFrequency = Mathf.Max(0.2f, idleFreq);
            runFrequencyBoost = Mathf.Max(0f, runBoostFreq);
            idleAmpFraction = Mathf.Max(0f, idleAmp);
            runAmpBoostFraction = Mathf.Max(0f, runBoostAmp);
            runLeanFraction = Mathf.Max(0f, leanFrac);
            wakeRadiusX = Mathf.Max(1f, radiusX);
            wakeRadiusY = Mathf.Max(1f, radiusY);
        }

        private void Awake()
        {
            swayPhase = phaseOffset;
            currentFrequency = idleFrequency;
            currentAmpNormalized = idleAmpFraction;
        }

        private void OnEnable()
        {
            reducedMotion = Application.isPlaying && PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1;
            swayPhase = phaseOffset;
            currentFrequency = idleFrequency;
            currentAmpNormalized = idleAmpFraction;
            hasLastPlayerPos = false;
            if (!Application.isPlaying) return;
            SetupVisualMesh();
            PushShaderProperties();
        }

        private void OnDisable()
        {
            RestoreVisualMesh();
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f || Time.deltaTime <= 0f) return;

            ResolvePlayer();
            bool hasPlayer = player != null && player.gameObject.activeInHierarchy;
            Vector2 pPos = hasPlayer ? (Vector2)player.transform.position : Vector2.zero;
            float pVelX = hasPlayer ? SamplePlayerVelocityX(Time.deltaTime) : 0f;

            StepSimulation(Time.deltaTime, pPos, pVelX, hasPlayer);
        }

        /// <summary>Advances idle and running-wake sway deterministically for runtime and tests.</summary>
        public void StepSimulation(float deltaTime, Vector2 playerPosition, float playerVelocityX, bool hasPlayer)
        {
            if (deltaTime < 0f) return;

            if (reducedMotion)
            {
                wakeActivity = 0f;
                leanFactor = 0f;
                currentFrequency = 0f;
                currentAmpNormalized = 0f;
                PushShaderProperties();
                return;
            }

            float targetWake = 0f;
            float targetLean = 0f;

            if (hasPlayer)
            {
                Vector3 myPos = transform.position;
                float distX = Mathf.Abs(playerPosition.x - myPos.x);
                float distY = Mathf.Abs(playerPosition.y - myPos.y);
                float proxX = 1f - SmoothStep01(wakeRadiusX * 0.35f, wakeRadiusX, distX);
                float proxY = 1f - SmoothStep01(wakeRadiusY * 0.45f, wakeRadiusY, distY);
                float proximity = proxX * proxY;
                float speedNorm = Mathf.Clamp01(Mathf.Abs(playerVelocityX) / Mathf.Max(0.1f, fullRunSpeed));

                targetWake = proximity * speedNorm;
                if (Mathf.Abs(playerVelocityX) > 0.15f)
                    targetLean = Mathf.Sign(playerVelocityX) * targetWake * runLeanFraction;
            }

            if (deltaTime > 0f)
            {
                float wakeRate = targetWake > wakeActivity ? wakeAttackRate : wakeReleaseRate;
                wakeActivity = Mathf.MoveTowards(wakeActivity, targetWake,
                    (Mathf.Abs(targetWake - wakeActivity) + 0.05f) * wakeRate * deltaTime);

                float leanRate = Mathf.Abs(targetLean) > Mathf.Abs(leanFactor) ? leanAttackRate : leanReleaseRate;
                leanFactor = Mathf.Lerp(leanFactor, targetLean, 1f - Mathf.Exp(-leanRate * deltaTime));
            }
            else
            {
                wakeActivity = targetWake;
                leanFactor = targetLean;
            }

            currentFrequency = idleFrequency + runFrequencyBoost * wakeActivity;
            currentAmpNormalized = idleAmpFraction + runAmpBoostFraction * wakeActivity;
            swayPhase += deltaTime * currentFrequency;
            if (swayPhase > 10000f)
                swayPhase -= 10000f;

            PushShaderProperties();
        }

        private static float SmoothStep01(float edge0, float edge1, float value)
        {
            float t = Mathf.Clamp01((value - edge0) / Mathf.Max(1e-5f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private float SamplePlayerVelocityX(float deltaTime)
        {
            Vector3 p = player.transform.position;
            float posVx = 0f;
            if (hasLastPlayerPos && deltaTime > 0f)
                posVx = (p.x - lastPlayerPos.x) / deltaTime;
            lastPlayerPos = p;
            hasLastPlayerPos = true;

            Rigidbody2D body = player.Body;
            if (body != null)
            {
                float bodyVx = body.linearVelocity.x;
                if (Mathf.Abs(bodyVx) >= 0.05f || Mathf.Abs(posVx) < 0.15f)
                    return bodyVx;
            }
            return posVx;
        }

        private void ResolvePlayer()
        {
            if (player != null) return;
            player = FindAnyObjectByType<PlayerMovement>();
            if (player != null) return;
            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null)
                player = tagged.GetComponent<PlayerMovement>();
        }

        private float GetWorldToLocalSignX()
        {
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            float flip = (visual != null && visual.flipX) ? -1f : 1f;
            float scale = transform.lossyScale.x < 0f ? -1f : 1f;
            return flip * scale;
        }

        private void PushShaderProperties()
        {
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            if (visual == null || !meshReady) return;
            props ??= new MaterialPropertyBlock();
            visual.GetPropertyBlock(props);

            float dirSign = GetWorldToLocalSignX();
            float leanLocal = leanFactor * spriteHeightUnits * dirSign;
            float ampLocal = currentAmpNormalized * spriteHeightUnits;
            props.SetVector(SwayParamsId, new Vector4(swayPhase, leanLocal, ampLocal, spriteHeightUnits));
            visual.SetPropertyBlock(props);
        }

        private void SetupVisualMesh()
        {
            if (!Application.isPlaying) return;
            visual = GetComponent<SpriteRenderer>();
            if (visual == null || swayMaterial == null || visual.sprite == null || visual.sprite.texture == null)
            {
                meshReady = false;
                return;
            }

            RestoreVisualMesh();

            originalSprite = visual.sprite;
            float widthUnits = originalSprite.rect.width / originalSprite.pixelsPerUnit;
            spriteHeightUnits = Mathf.Max(0.1f, originalSprite.rect.height / originalSprite.pixelsPerUnit);

            var pivotNorm = new Vector2(
                originalSprite.pivot.x / Mathf.Max(1f, originalSprite.rect.width),
                originalSprite.pivot.y / Mathf.Max(1f, originalSprite.rect.height));

            subdividedSprite = Sprite.Create(
                originalSprite.texture,
                originalSprite.rect,
                pivotNorm,
                originalSprite.pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            subdividedSprite.name = originalSprite.name + " (mush sway)";
            subdividedSprite.hideFlags = HideFlags.DontSave;

            BuildSubdividedGrid(subdividedSprite, originalSprite, 16, 12);

            previousMaterial = visual.sharedMaterial;
            visual.sprite = subdividedSprite;
            visual.sharedMaterial = swayMaterial;
            meshReady = true;

            Texture2D tex = originalSprite.texture;
            float texW = Mathf.Max(1f, tex.width);
            float texH = Mathf.Max(1f, tex.height);
            float uMin = originalSprite.rect.x / texW;
            float vMin = originalSprite.rect.y / texH;
            float uSpan = Mathf.Max(1e-5f, originalSprite.rect.width / texW);
            float vSpan = Mathf.Max(1e-5f, originalSprite.rect.height / texH);

            props ??= new MaterialPropertyBlock();
            visual.GetPropertyBlock(props);
            props.SetVector(UvBoundsId, new Vector4(uMin, vMin, 1f / uSpan, 1f / vSpan));
            props.SetVector(SwayParamsId, new Vector4(swayPhase, 0f, currentAmpNormalized * spriteHeightUnits, spriteHeightUnits));
            visual.SetPropertyBlock(props);

            // Prevent unused warning when widthUnits helps inspect proportions.
            _ = widthUnits;
        }

        private void RestoreVisualMesh()
        {
            meshReady = false;
            if (subdividedSprite == null) return;
            if (visual != null && visual.sprite == subdividedSprite)
                visual.sprite = originalSprite;
            if (visual != null && visual.sharedMaterial == swayMaterial && previousMaterial != null)
                visual.sharedMaterial = previousMaterial;
            if (Application.isPlaying) Destroy(subdividedSprite);
            else DestroyImmediate(subdividedSprite);
            subdividedSprite = null;
        }

        private static void BuildSubdividedGrid(Sprite targetMesh, Sprite source, int stepsX, int stepsY)
        {
            int stride = stepsX + 1;
            int vertexCount = stride * (stepsY + 1);
            int indexCount = stepsX * stepsY * 6;

            float widthUnits = source.rect.width / source.pixelsPerUnit;
            float heightUnits = source.rect.height / source.pixelsPerUnit;
            float pivotXUnits = source.pivot.x / source.pixelsPerUnit;
            float pivotYUnits = source.pivot.y / source.pixelsPerUnit;

            Texture2D tex = source.texture;
            float texW = Mathf.Max(1f, tex.width);
            float texH = Mathf.Max(1f, tex.height);
            float uMin = source.rect.x / texW;
            float vMin = source.rect.y / texH;
            float uSpan = source.rect.width / texW;
            float vSpan = source.rect.height / texH;

            var positions = new NativeArray<Vector3>(vertexCount, Allocator.Temp);
            var uvs = new NativeArray<Vector2>(vertexCount, Allocator.Temp);
            var indices = new NativeArray<ushort>(indexCount, Allocator.Temp);
            try
            {
                for (int y = 0; y <= stepsY; y++)
                {
                    float fy = y / (float)stepsY;
                    float posY = fy * heightUnits - pivotYUnits;
                    float uvY = vMin + fy * vSpan;
                    for (int x = 0; x <= stepsX; x++)
                    {
                        float fx = x / (float)stepsX;
                        int v = y * stride + x;
                        positions[v] = new Vector3(fx * widthUnits - pivotXUnits, posY, 0f);
                        uvs[v] = new Vector2(uMin + fx * uSpan, uvY);
                    }
                }

                int idx = 0;
                for (int y = 0; y < stepsY; y++)
                {
                    for (int x = 0; x < stepsX; x++)
                    {
                        int v = y * stride + x;
                        indices[idx++] = (ushort)v;
                        indices[idx++] = (ushort)(v + stride);
                        indices[idx++] = (ushort)(v + 1);
                        indices[idx++] = (ushort)(v + 1);
                        indices[idx++] = (ushort)(v + stride);
                        indices[idx++] = (ushort)(v + stride + 1);
                    }
                }

                targetMesh.SetVertexCount(vertexCount);
                targetMesh.SetVertexAttribute(VertexAttribute.Position, positions);
                targetMesh.SetVertexAttribute(VertexAttribute.TexCoord0, uvs);
                targetMesh.SetIndices(indices);
            }
            finally
            {
                positions.Dispose();
                uvs.Dispose();
                indices.Dispose();
            }
        }
    }
}
