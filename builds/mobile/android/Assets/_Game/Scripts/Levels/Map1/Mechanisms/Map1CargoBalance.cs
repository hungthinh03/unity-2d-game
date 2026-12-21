using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Mechanisms;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    // The last pan stepped on stays down, giving the player time to jump across.
    [DefaultExecutionOrder(-70)]
    public sealed class Map1CargoBalance : MonoBehaviour
    {
        [SerializeField] private LatchedPlatform2D left, right;
        [SerializeField] private Transform leftWheel, rightWheel;
        [SerializeField] private RespawnController rider;
        [SerializeField, Min(.05f)] private float wheelRadius = .36f;

        public void Configure(LatchedPlatform2D first, LatchedPlatform2D second, Transform firstWheel,
                              Transform secondWheel, RespawnController checkpoint)
        {
            left=first; right=second; leftWheel=firstWheel; rightWheel=secondWheel; rider=checkpoint;
        }
        void OnEnable() { if(rider) rider.Respawned+=ResetLift; }
        void OnDisable() { if(rider) rider.Respawned-=ResetLift; }
        void ResetLift() { left.SetDocked(false,true); right.SetDocked(false,true); }

        void FixedUpdate()
        {
            if (left.HasRider==right.HasRider) return;
            left.SetDocked(left.HasRider);
            right.SetDocked(left.HasRider);
        }

        void LateUpdate()
        {
            float angle=(left.ClosedPosition.y-left.transform.position.y)/wheelRadius*Mathf.Rad2Deg;
            leftWheel.localRotation=rightWheel.localRotation=Quaternion.Euler(0,0,angle);
        }
    }
}
