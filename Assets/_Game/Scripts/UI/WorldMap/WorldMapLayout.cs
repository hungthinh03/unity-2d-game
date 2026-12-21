using UnityEngine;

namespace NordicPlatformer.UI
{
    [ExecuteAlways]
    public sealed class WorldMapLayout : MonoBehaviour
    {
        public RectTransform design;
        private void LateUpdate() => Fit();
        public void Fit()
        {
            if (design==null) return;
            var canvas=GetComponent<Canvas>();
            Rect bounds=((RectTransform)transform).rect;
            Rect safe=Screen.safeArea;
            // RenderTexture previews use the full camera viewport, not the desktop safe area.
            bool preview=canvas.worldCamera!=null && canvas.worldCamera.targetTexture!=null;
            Vector2 fraction=preview?Vector2.one:new Vector2(safe.width/Mathf.Max(1,Screen.width),safe.height/Mathf.Max(1,Screen.height));
            float scale=Mathf.Min(bounds.width*fraction.x/1920,bounds.height*fraction.y/1080);
            design.localScale=Vector3.one*scale;
            design.anchoredPosition=preview?Vector2.zero:new Vector2(((safe.center.x/Mathf.Max(1,Screen.width))-.5f)*bounds.width,((safe.center.y/Mathf.Max(1,Screen.height))-.5f)*bounds.height);
        }
    }
}
