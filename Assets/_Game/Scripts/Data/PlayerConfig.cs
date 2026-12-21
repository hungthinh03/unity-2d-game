using UnityEngine;

namespace NordicPlatformer.Data
{
    [CreateAssetMenu(menuName = "Nordic Platformer/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Header("Movement / di chuyển")]
        [Min(0)] public float moveSpeed = 6f;
        [Min(0)] public float acceleration = 40f;
        [Min(0)] public float deceleration = 50f;
        [Header("Jump / nhảy")]
        [Min(0)] public float jumpVelocity = 12f;
        [Min(0)] public float maxFallSpeed = 25f;
        [Min(0)] public float coyoteTime = .10f;
        [Min(0)] public float jumpBuffer = .12f;
        [Range(0, 1)] public float earlyReleaseMultiplier = .5f;
        [Header("Survival / sinh tồn")]
        [Min(1)] public int maxHealth = 3;
        [Min(0)] public float damageImmunityDuration = 1f;
        [Header("Advanced traversal (opt-in per level)")]
        public bool advancedTraversal;
        [Min(0)] public float wallSlideSpeed = 1.5f;
        [Min(0)] public float wallJumpVelocity = 13.44f;
        [Min(0)] public float wallJumpHorizontal = 4.43f;
        [Min(0)] public float diveSpeed = 18f;
    }
}
