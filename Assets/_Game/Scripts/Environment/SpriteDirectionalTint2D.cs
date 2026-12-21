using UnityEngine;

namespace NordicPlatformer.Environment
{
    // World-space tint stays on the sun-facing side when an animated sprite flips.
    [DefaultExecutionOrder(210), RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteDirectionalTint2D : MonoBehaviour
    {
        private SpriteRenderer visual;
        private MaterialPropertyBlock properties;
        private static readonly int BoundsId = Shader.PropertyToID("_LightBounds");
        private void OnEnable() { visual = GetComponent<SpriteRenderer>(); properties = new MaterialPropertyBlock(); }
        private void LateUpdate()
        {
            var bounds = visual.bounds;
            visual.GetPropertyBlock(properties);
            properties.SetVector(BoundsId, new Vector4(bounds.center.x, bounds.center.y, bounds.extents.x, bounds.extents.y));
            visual.SetPropertyBlock(properties);
        }
    }
}
