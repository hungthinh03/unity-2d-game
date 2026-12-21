using System;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Hiệu ứng chuyển động nhiều lớp cho mây tán trời trên bản đồ thế giới:
    /// trôi ngang liên tục có fade chuyển tiếp mượt, nhấp nhô thở phồng và nghiêng nhẹ theo gió.
    /// </summary>
    public sealed class WorldMapCanopyCloudFx : MonoBehaviour
    {
        [Serializable]
        public sealed class CloudLayer
        {
            public RectTransform rect;
            public Image image;
            public Vector2 basePosition;
            public Vector3 baseScale = Vector3.one;
            public float baseAngle;
            public Color baseColor = Color.white;
            public Vector2 travelRange = new Vector2(300f, -8f);
            [Min(1f)] public float cycleSeconds = 12f;
            [Range(0f, 1f)] public float phaseOffset;
            public float bobAmplitude = 8f;
            public float breathScale = 0.055f;
            public float rollAngle = 1.8f;
            public bool continuousStream = true;
            public bool swayOnly;
        }

        [SerializeField] private CloudLayer[] layers = Array.Empty<CloudLayer>();

        public int LayerCount => layers != null ? layers.Length : 0;

        public void SetLayers(CloudLayer[] configuredLayers)
        {
            layers = configuredLayers ?? Array.Empty<CloudLayer>();
            ApplyMotion(0f, WorldMapUI.ReducedMotion);
        }

        private void OnEnable()
        {
            ApplyMotion(Time.unscaledTime, WorldMapUI.ReducedMotion);
        }

        private void Update()
        {
            ApplyMotion(Time.unscaledTime, WorldMapUI.ReducedMotion);
        }

        public Vector2 GetLayerPosition(int index)
        {
            if (layers == null || index < 0 || index >= layers.Length || layers[index].rect == null) return Vector2.zero;
            return layers[index].rect.anchoredPosition;
        }

        public Vector3 GetLayerScale(int index)
        {
            if (layers == null || index < 0 || index >= layers.Length || layers[index].rect == null) return Vector3.one;
            return layers[index].rect.localScale;
        }

        public float GetLayerAlpha(int index)
        {
            if (layers == null || index < 0 || index >= layers.Length || layers[index].image == null) return 0f;
            return layers[index].image.color.a;
        }

        public void ApplyMotion(float timeSeconds, bool reducedMotion)
        {
            if (layers == null) return;

            for (int i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                if (layer == null || layer.rect == null) continue;

                if (reducedMotion)
                {
                    layer.rect.anchoredPosition = layer.basePosition;
                    layer.rect.localScale = layer.baseScale;
                    layer.rect.localRotation = Quaternion.Euler(0f, 0f, layer.baseAngle);
                    if (layer.image != null)
                    {
                        layer.image.raycastTarget = false;
                        Color c = layer.baseColor;
                        if (layer.continuousStream) c.a *= 0.65f;
                        layer.image.color = c;
                    }
                    continue;
                }

                float period = Mathf.Max(1f, layer.cycleSeconds);
                float theta = (timeSeconds / period + layer.phaseOffset) * Mathf.PI * 2f;

                Vector2 pos = layer.basePosition;
                float alphaFactor = 1f;

                if (layer.continuousStream && !layer.swayOnly)
                {
                    float u = Mathf.Repeat(timeSeconds / period + layer.phaseOffset, 1f);
                    pos += layer.travelRange * (u - 0.5f);
                    // Smooth fade in -> peak -> fade out across travel loop
                    alphaFactor = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.72f);
                }
                else
                {
                    pos += layer.travelRange * (0.5f * Mathf.Sin(theta));
                }

                pos.y += Mathf.Sin(theta * 1.6f + i * 0.9f) * layer.bobAmplitude;
                layer.rect.anchoredPosition = pos;

                float sx = 1f + Mathf.Sin(theta * 1.25f + 0.6f) * layer.breathScale;
                float sy = 1f + Mathf.Cos(theta * 1.45f + 1.1f) * (layer.breathScale * 0.85f);
                layer.rect.localScale = new Vector3(layer.baseScale.x * sx, layer.baseScale.y * sy, layer.baseScale.z);

                float rot = layer.baseAngle + Mathf.Sin(theta * 1.1f + 0.4f) * layer.rollAngle;
                layer.rect.localRotation = Quaternion.Euler(0f, 0f, rot);

                if (layer.image != null)
                {
                    layer.image.raycastTarget = false;
                    Color c = layer.baseColor;
                    float pulse = 0.90f + 0.10f * Mathf.Sin(theta * 1.8f);
                    c.a = Mathf.Clamp01(layer.baseColor.a * alphaFactor * pulse);
                    layer.image.color = c;
                }
            }
        }
    }
}
