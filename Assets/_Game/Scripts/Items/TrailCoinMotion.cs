using NordicPlatformer.UI;
using UnityEngine;

namespace NordicPlatformer.Items
{
    [DisallowMultipleComponent]
    public sealed class TrailCoinMotion : MonoBehaviour
    {
        private SpriteRenderer face;
        private Transform halo;
        private Vector3 faceRest, haloRest;
        private float phase;
        private bool animate;

        public void Bind(SpriteRenderer renderer)
        {
            if (face != null) return;
            face = renderer;
            faceRest = face.transform.localPosition;
            phase = Mathf.Repeat(transform.position.x * .72f + transform.position.y * 1.4f, 2f * Mathf.PI);
            animate = PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 0;
            halo = transform.Find("Glow");
            if (halo != null && halo.TryGetComponent<SpriteRenderer>(out var glow))
            {
                haloRest = halo.localPosition;
                var properties = new MaterialPropertyBlock();
                glow.GetPropertyBlock(properties);
                properties.SetFloat("_TrailGlint", animate ? 1f : 0f);
                properties.SetFloat("_TrailPhase", phase);
                if (!animate) properties.SetFloat("_PulseAmount", 0f);
                glow.SetPropertyBlock(properties);
                glow.sortingOrder = face.sortingOrder + 1;
            }
            enabled = animate;
        }

        private void LateUpdate()
        {
            if (face == null || !face.isVisible) return;
            float lift = .059f * Mathf.Sin(Time.time * 3.8f + phase);
            var offset = Vector3.up * lift;
            face.transform.localPosition = faceRest + offset;
            if (halo != null) halo.localPosition = haloRest + offset;
        }

        private void OnDisable()
        {
            if (face != null) face.transform.localPosition = faceRest;
            if (halo != null) halo.localPosition = haloRest;
        }
    }
}
