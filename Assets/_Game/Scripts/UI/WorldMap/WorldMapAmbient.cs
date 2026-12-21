using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    public sealed class WorldMapAmbient : MonoBehaviour
    {
        public Vector2 drift = new Vector2(0, 4);
        public float speed = .35f;
        public float phase;
        public float angle;
        [Range(0,.2f)] public float opacityPulse;
        private RectTransform rect;
        private Vector2 origin;
        private Quaternion rotation;
        private Graphic graphic;
        private Color tint;
        private bool initialized;
        private void Awake() => Initialize();
        private void Initialize()
        {
            if(initialized)return;
            rect=(RectTransform)transform; origin=rect.anchoredPosition; rotation=rect.localRotation;
            graphic=GetComponent<Graphic>();if(graphic!=null)tint=graphic.color;
            initialized=true;
        }
        private void Update() => ApplyPose(Time.unscaledTime,WorldMapUI.ReducedMotion);
        public void ApplyPose(float time,bool reduced)
        {
            Initialize();
            float t=time*speed+phase;
            rect.anchoredPosition=origin+(reduced?Vector2.zero:new Vector2(Mathf.Sin(t)*drift.x,Mathf.Sin(t*.79f)*drift.y));
            rect.localRotation=rotation*Quaternion.Euler(0,0,reduced?0:Mathf.Sin(t)*angle);
            if(graphic!=null && opacityPulse>0)
            {
                Color c=tint;c.a=Mathf.Clamp01(tint.a+(reduced?0:Mathf.Sin(t*.6f)*opacityPulse));graphic.color=c;
            }
        }
    }
}
