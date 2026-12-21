using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>Registered atlas frames, blended on the menu's unscaled clock.</summary>
    public sealed class IslandSpriteAnimation : MonoBehaviour
    {
        public Sprite[] frames = new Sprite[0];
        public Image currentImage, nextImage;
        [Min(1)] public float framesPerSecond = 12;
        [Min(0)] public float restDuration;
        public float phaseOffset;
        public Vector2 sourcePosition;
        public Vector2 pixelScale = Vector2.one;
        public Image islandArt;
        public Vector2 drift;
        public float driftSpeed = .35f;
        public Color tint = Color.white;
        public int FrameIndex { get; private set; }
        public float FrameBlend { get; private set; }
        public float CycleDuration => frames.Length / Mathf.Max(1, framesPerSecond) + Mathf.Max(0, restDuration);

        private void OnEnable() => ApplyPose(0, WorldMapUI.ReducedMotion);
        private void Update() => ApplyPose(Time.unscaledTime, WorldMapUI.ReducedMotion);

        public void ApplyPose(float time, bool reducedMotion)
        {
            if (frames == null || frames.Length == 0 || currentImage == null || nextImage == null) return;
            float elapsed = reducedMotion ? 0 : Mathf.Repeat(Mathf.Max(0, time) + phaseOffset, CycleDuration);
            float frameTime = elapsed * Mathf.Max(1, framesPerSecond);
            FrameIndex = frameTime < frames.Length ? Mathf.FloorToInt(frameTime) : 0;
            FrameBlend = !reducedMotion && frameTime < frames.Length ? frameTime - FrameIndex : 0;
            var scale = pixelScale;
            var rect = (RectTransform)transform;
            if (islandArt != null && islandArt.sprite != null)
            {
                // Match Image.preserveAspect, including the transparent source-art border.
                var area = islandArt.rectTransform.rect;
                float ratio = islandArt.sprite.rect.width / islandArt.sprite.rect.height;
                if (islandArt.preserveAspect)
                {
                    if (area.width / area.height > ratio)
                    { float w = area.height * ratio; area.x += (area.width - w) * .5f; area.width = w; }
                    else
                    { float h = area.width / ratio; area.y += (area.height - h) * .5f; area.height = h; }
                }
                Vector2 point = sourcePosition;
                if (!reducedMotion) point += new Vector2(Mathf.Sin(time * driftSpeed + phaseOffset) * drift.x,
                    Mathf.Sin(time * driftSpeed * .79f + phaseOffset) * drift.y);
                rect.anchoredPosition = new Vector2(area.xMin + point.x / 952 * area.width, area.yMax - point.y / 887 * area.height);
                scale *= area.height / 887;
            }
            Show(currentImage, frames[FrameIndex], scale, 1 - FrameBlend);
            Show(nextImage, frames[(FrameIndex + 1) % frames.Length], scale, FrameBlend);
        }

        private void Show(Image image, Sprite frame, Vector2 scale, float opacity)
        {
            if (frame == null) { image.enabled = false; return; }
            image.enabled = opacity > .0001f;
            image.sprite = frame;
            image.raycastTarget = false;
            image.preserveAspect = false;
            var rect = image.rectTransform;
            // Keep source pixels at one scale; variable crop heights never stretch the art.
            rect.pivot = frame.pivot / frame.rect.size;
            rect.sizeDelta = Vector2.Scale(frame.rect.size, scale);
            rect.anchoredPosition = Vector2.zero;
            Color c = tint; c.a *= opacity; image.color = c;
        }
    }
}
