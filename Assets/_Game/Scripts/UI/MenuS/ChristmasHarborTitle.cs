using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    [DisallowMultipleComponent]
    public sealed class ChristmasHarborTitle : MonoBehaviour
    {
        private static readonly int SceneTime = Shader.PropertyToID("_SceneTime");
        private TitleScreenMotion original;
        private RawImage artwork;
        private Material template;
        private Material playback;
        private double started;
        private bool reducedMotion;

        public void Show(Material themeArtwork)
        {
            if (themeArtwork == null)
            {
                if (artwork != null) artwork.gameObject.SetActive(false);
                if (original != null) original.gameObject.SetActive(true);
                return;
            }
            if (artwork == null)
            {
                original = GetComponentInChildren<TitleScreenMotion>(true);
                if (original == null) return;
                var surface = new GameObject("ChristmasHarbor", typeof(RectTransform), typeof(RawImage));
                var source = (RectTransform)original.transform;
                artwork = surface.GetComponent<RawImage>();
                artwork.raycastTarget = false;
                var area = artwork.rectTransform;
                area.SetParent(source.parent, false);
                area.SetSiblingIndex(source.GetSiblingIndex() + 1);
                area.anchorMin = source.anchorMin;
                area.anchorMax = source.anchorMax;
                area.pivot = source.pivot;
                area.offsetMin = source.offsetMin;
                area.offsetMax = source.offsetMax;
            }
            if (template != themeArtwork)
            {
                if (playback != null) Destroy(playback);
                template = themeArtwork;
                playback = new Material(template);
                artwork.texture = playback.mainTexture;
                artwork.material = playback;
            }
            reducedMotion = PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1;
            started = Time.unscaledTimeAsDouble;
            playback.SetFloat(SceneTime, 0);
            original.gameObject.SetActive(false);
            artwork.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (playback != null && artwork.isActiveAndEnabled && !reducedMotion)
                playback.SetFloat(SceneTime, (float)(Time.unscaledTimeAsDouble - started));
        }

        private void OnDestroy()
        {
            if (playback != null) Destroy(playback);
        }
    }
}
