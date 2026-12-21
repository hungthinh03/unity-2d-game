using NordicPlatformer.World.Mechanisms;
using UnityEngine;

namespace NordicPlatformer.Levels.StyleLock
{
    /// <summary>P03's upper switch only holds a bridge after the cart has latched the lift.</summary>
    public sealed class CampaignBridgeLatch : MonoBehaviour
    {
        public CounterweightLatch2D counterweight;
        public RuneSeal2D upperSwitch;
        public LatchedPlatform2D bridge;
        public bool IsOpen => bridge != null && bridge.IsDocked;
        private void Update()
        {
            if (counterweight == null || upperSwitch == null || bridge == null) return;
            // Re-evaluate restored puzzle state, including Restart and deaths before a checkpoint.
            bool open = counterweight.IsLatched && upperSwitch.IsActivated;
            if (bridge.RequestedDock != open) bridge.SetDocked(open);
        }
    }
}
