using NordicPlatformer.World.Mechanisms;
using UnityEngine;

namespace NordicPlatformer.Levels.StyleLock
{
    /// <summary>Constant-speed travel with real dock dwell; pause does not advance its clock.</summary>
    public sealed class CampaignShuttleLift : MonoBehaviour
    {
        public LatchedPlatform2D platform;
        public CounterweightLatch2D prerequisite;
        public Vector2 lower, upper;
        [Min(.1f)] public float dwell = .8f;
        private bool goingUp;
        private float waitUntil;
        private bool waiting = true;
        private void Start() { goingUp = false; waiting = true; waitUntil = Time.time + dwell; }
        private void FixedUpdate()
        {
            if (platform == null || Time.timeScale <= 0) return;
            if (prerequisite != null && !prerequisite.IsLatched)
            {
                goingUp=false; waiting=true; waitUntil=Time.time+dwell;
                platform.SetDocked(false); return;
            }
            if (waiting)
            {
                if (Time.time < waitUntil) return;
                goingUp = !goingUp; platform.SetDocked(goingUp); waiting = false;
            }
            else
            {
                platform.SetDocked(goingUp);
                if (Vector2.Distance(transform.position, goingUp ? upper : lower) <= .025f)
                { waiting = true; waitUntil = Time.time + dwell; }
            }
        }
    }
}
