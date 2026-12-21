using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class Map1AtmosphereZone : MonoBehaviour
    {
        public Map1AtmosphereTransition transition;
        BoxCollider2D zone;
        public int PlayerEntries { get; private set; }
        public float Progress(float worldX)
        {
            if (zone == null) zone = GetComponent<BoxCollider2D>();
            var bounds = zone.bounds;
            float t = Mathf.InverseLerp(bounds.min.x, bounds.max.x, worldX);
            // Zero velocity and acceleration at each boundary, with no direction-dependent history.
            return t * t * t * (t * (6 * t - 15) + 10);
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            PlayerEntries++; transition.Refresh();
        }
        void OnTriggerExit2D(Collider2D other) { if (IsPlayer(other)) transition.Refresh(); }
        bool IsPlayer(Collider2D other) => transition != null && transition.player != null &&
            (other.transform == transition.player || other.transform.IsChildOf(transition.player));
        void OnDrawGizmosSelected()
        {
            var box = GetComponent<BoxCollider2D>();
            Gizmos.color = new Color(.2f, .8f, .85f, .4f); Gizmos.DrawWireCube(box.bounds.center, box.bounds.size);
        }
    }
}
