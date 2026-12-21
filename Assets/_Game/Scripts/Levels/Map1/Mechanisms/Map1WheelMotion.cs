using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    public sealed class Map1WheelMotion : MonoBehaviour
    {
        public Transform axle;
        public float radius = .25f;
        private float previousX;

        private void OnEnable() { if (axle != null) previousX = axle.position.x; }

        private void LateUpdate()
        {
            if (axle == null) return;
            float distance = axle.position.x - previousX;
            previousX = axle.position.x;
            if (Time.timeScale <= 0 || Mathf.Abs(distance) > 1f) return;
            transform.Rotate(0, 0, -distance / Mathf.Max(.05f, radius) * Mathf.Rad2Deg);
        }
    }
}
