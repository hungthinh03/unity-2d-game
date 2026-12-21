using UnityEngine;
namespace NordicPlatformer.World.Map1
{
    public sealed class Map1AmbientMotion : MonoBehaviour
    {
        public Vector2 amplitude = new Vector2(.1f, .08f);
        public float period = 4, phase;
        public bool faceTravel;
        Vector3 origin;
        SpriteRenderer visual;
        void Awake() { origin = transform.localPosition; visual = GetComponent<SpriteRenderer>(); }
        void LateUpdate()
        {
            float t = (Time.time / Mathf.Max(.1f, period) + phase) * Mathf.PI * 2;
            transform.localPosition = origin + new Vector3(Mathf.Sin(t) * amplitude.x, Mathf.Sin(t * 2) * amplitude.y, 0);
            if (faceTravel && visual != null) visual.flipX = Mathf.Cos(t) < 0;
        }
    }
}
