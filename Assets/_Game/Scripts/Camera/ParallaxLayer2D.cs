using UnityEngine;

namespace NordicPlatformer.CameraSystem
{
    public sealed class ParallaxLayer2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Range(0, 1)] private float factor = .25f;
        private Vector3 startPosition;
        private float startTargetX;
        private void Start()
        {
            if (target == null && Camera.main != null) target = Camera.main.transform;
            startPosition = transform.position;
            startTargetX = target != null ? target.position.x : 0;
        }
        private void LateUpdate()
        {
            if (target == null) return;
            var position = transform.position;
            position.x = startPosition.x + (target.position.x - startTargetX) * factor;
            transform.position = position;
        }
    }
}
