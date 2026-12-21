using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>Teach the stronger bounce only after a real normal bounce.</summary>
    public sealed class Map1BounceLesson : MonoBehaviour
    {
        public MidgardInteractable bounce;
        public MidgardRun run;
        bool taught;
        void OnEnable() { if(bounce!=null) bounce.Activated+=OnBounce; }
        void OnDisable() { if(bounce!=null) bounce.Activated-=OnBounce; }
        void OnBounce()
        {
            if(taught || bounce.LastBounceWasSuper || run==null || run.worldTutorials) return;
            taught=true;
            run.Notify("Đã nhún thường! Nhảy rồi dùng Đập xuống trống để bật cao hơn.");
        }
    }
}
