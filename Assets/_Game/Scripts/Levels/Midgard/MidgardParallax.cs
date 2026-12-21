using UnityEngine;
namespace NordicPlatformer.World.Midgard
{
    public sealed class MidgardParallax : MonoBehaviour
    {
        public Transform cameraTarget;
        [Range(.1f, 1.2f)] public float scrollSpeed = .4f;
        public bool lockY;
        private Vector3 origin, cameraOrigin;
        private void Start() { origin = transform.position; if (cameraTarget == null && Camera.main != null) cameraTarget = Camera.main.transform; if (cameraTarget != null) cameraOrigin = cameraTarget.position; }
        private void LateUpdate()
        {
            if (cameraTarget == null) return;
            Vector3 delta = cameraTarget.position - cameraOrigin; delta.z = 0;
            if(lockY)delta.y=0;
            transform.position = origin + delta * (1 - scrollSpeed);
        }
    }
}
