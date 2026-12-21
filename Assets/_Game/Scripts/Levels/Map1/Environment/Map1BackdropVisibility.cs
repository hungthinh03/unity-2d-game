using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    // Outdoor decorative layers fade before entering the existing cave panorama.
    // No collider, gameplay state or camera movement is modified here.
    [DefaultExecutionOrder(200)]
    public sealed class Map1BackdropVisibility : MonoBehaviour
    {
        [SerializeField] private Transform cameraTarget;
        public Map1AtmosphereTransition transition;
        private SpriteRenderer[] visuals;
        private Color[] colors;

        public void Bind(Transform target) => cameraTarget = target;

        private void Awake()
        {
            visuals = GetComponentsInChildren<SpriteRenderer>(true);
            colors = new Color[visuals.Length];
            for (int i = 0; i < visuals.Length; i++) colors[i] = visuals[i].color;
            if (cameraTarget == null && Camera.main != null) cameraTarget = Camera.main.transform;
        }

        public static float OutdoorAlpha(float x)
        {
            if (x <= 86 || x >= 200) return 1;
            if (x < 98) return 1 - Mathf.SmoothStep(0, 1, (x - 86) / 12);
            if (x <= 186) return 0;
            return Mathf.SmoothStep(0, 1, (x - 186) / 14);
        }

        private void LateUpdate()
        {
            if (cameraTarget == null) return;
            float alpha = transition != null && transition.isActiveAndEnabled ? 1 - transition.Blend : OutdoorAlpha(cameraTarget.position.x);
            for (int i = 0; i < visuals.Length; i++)
            {
                if (visuals[i] == null) continue;
                Color color = colors[i]; color.a *= alpha;
                visuals[i].color = color;
            }
        }
    }
}
