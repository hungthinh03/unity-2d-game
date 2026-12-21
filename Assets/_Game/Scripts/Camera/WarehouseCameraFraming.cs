using UnityEngine;

namespace NordicPlatformer.CameraSystem
{
    // The upper route runs right. The middle landing turns left and overlooks both skiffs.
    public sealed class WarehouseCameraFraming : MonoBehaviour
    {
        public Vector2 Offset(Vector3 target, Vector2 viewport, Vector2 standard)
        {
            Vector3 local = transform.InverseTransformPoint(target);
            float enter = Blend(-12, 0, local.x);
            float leave = 1 - Blend(31, 41, local.x);
            if (enter * leave <= 0) return standard;

            float upper = Blend(6.0f, 10.95f, local.y);
            float atTurn = Blend(16, 21, local.x) * Blend(-1.0f, 4.7f, local.y) * (1 - upper);
            var framing = Vector2.Lerp(new Vector2(.44f, .37f), new Vector2(.34f, .36f), upper);
            framing = Vector2.Lerp(framing, new Vector2(.60f, .75f), atTurn);
            return Vector2.Lerp(standard, Vector2.Scale(new Vector2(.5f,.5f) - framing, viewport), enter * leave);
        }

        static float Blend(float a, float b, float v) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));
    }
}

