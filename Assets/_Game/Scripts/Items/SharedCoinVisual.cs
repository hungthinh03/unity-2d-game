using NordicPlatformer.UI;
using UnityEngine;

namespace NordicPlatformer.Items
{
    [DisallowMultipleComponent, RequireComponent(typeof(CoinPickup))]
    public sealed class SharedCoinVisual : MonoBehaviour
    {
        public SharedArtCatalog art;
        public SpriteRenderer visual;
        private void OnEnable() => Apply();
        public void Apply()
        {
            if (art == null || visual == null) return;
            bool secret = GetComponent<CoinPickup>().IsSecret;
            var sprite = secret ? art.secretCoin : art.regularCoin;
            if (sprite == null) return;
            // Normalize only the visual child; keep root placement and pickup triggers intact.
            visual.sprite = sprite;
            visual.color = Color.white;
            float width = secret ? 1.04f : .42f;
            visual.transform.localScale = Vector3.one * (width / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            if (secret && Application.isPlaying)
            {
                if (!TryGetComponent<SecretCoinVisual>(out var motion))
                    motion = gameObject.AddComponent<SecretCoinVisual>();
                motion.Bind(visual, width);
            }
        }
    }
}
