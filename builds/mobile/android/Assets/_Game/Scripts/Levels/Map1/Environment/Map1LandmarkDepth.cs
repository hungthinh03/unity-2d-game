using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    // Anchor local scenery to its own part of the level, including checkpoint starts.
    [DefaultExecutionOrder(500)]
    public sealed class Map1LandmarkDepth : MonoBehaviour
    {
        [SerializeField] private Transform cameraTarget;
        [SerializeField, Range(.1f,1.5f)] private float scrollFactor=1;
        [SerializeField, Min(0)] private float maxOffset=2.5f;
        private Vector3 anchor;

        public void Configure(Transform cameraTransform,float factor)
        {
            cameraTarget=cameraTransform; scrollFactor=factor;
        }
        void Awake() { anchor=transform.position; }
        void LateUpdate()
        {
            if (!cameraTarget) return;
            float offset=(cameraTarget.position.x-anchor.x)*(1-scrollFactor);
            transform.position=anchor+Vector3.right*Mathf.Clamp(offset,-maxOffset,maxOffset);
        }
    }
}
