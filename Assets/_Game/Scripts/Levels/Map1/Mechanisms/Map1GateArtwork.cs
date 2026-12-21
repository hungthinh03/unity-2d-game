using UnityEngine;
namespace NordicPlatformer.World.Map1
{
    // The winch follows gate travel, including reversals and respawn resets.
    public sealed class Map1GateArtwork : MonoBehaviour
    {
        public Map1CartGate gate;
        public Transform wheel;
        public SpriteRenderer indicator;
        Quaternion wheelRest;
        void Awake() { if (wheel != null) wheelRest = wheel.localRotation; }
        void LateUpdate()
        {
            if (gate == null) return;
            if (wheel != null) wheel.localRotation = wheelRest * Quaternion.Euler(0, 0, -720 * gate.OpenAmount);
            if (indicator != null) indicator.color = Color.Lerp(new Color(.65f,.47f,.25f), new Color(.35f,1f,.85f), gate.OpenAmount);
        }
    }
}
