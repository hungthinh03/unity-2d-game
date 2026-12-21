using NordicPlatformer.Combat;
using NordicPlatformer.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NordicPlatformer.World.Midgard
{
    /// <summary>Stage-local art/blockout comparison; never changes colliders or movement.</summary>
    public sealed class MidgardPresentation : MonoBehaviour
    {
        public Renderer[] blockout, painted;
        public bool Greybox { get; private set; }
        public void Toggle() => SetGreybox(!Greybox);
        public void SetGreybox(bool value)
        {
            Greybox = value;
            foreach (var r in blockout) if (r != null) r.enabled = value;
            foreach (var r in painted) if (r != null) r.enabled = !value;
        }
        private void Update() { if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame) Toggle(); }
    }
}
