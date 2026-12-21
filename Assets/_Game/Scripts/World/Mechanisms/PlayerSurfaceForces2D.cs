using NordicPlatformer.Player;
using NordicPlatformer.Input;
using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    /// <summary>Feeds controller modifiers before PlayerMovement; never changes shared config or adds velocity per frame.</summary>
    [DefaultExecutionOrder(-100), DisallowMultipleComponent, RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerSurfaceForces2D : MonoBehaviour
    {
        private PlayerMovement movement;
        private Collider2D actor;
        private PlayerInputReader input;
        private float acceleration = 1, deceleration = 1, wind;
        private void Awake() { movement = GetComponent<PlayerMovement>(); actor = GetComponent<Collider2D>(); input = GetComponent<PlayerInputReader>(); }
        private void FixedUpdate()
        {
            if (movement == null) return;
            bool controllable = movement.enabled && !movement.ExternalControl && (input == null || input.GameplayEnabled);
            float targetAcceleration = 1, targetDeceleration = 1, targetWind = 0;
            if (controllable)
            {
                if (movement.Grounded)
                    foreach (var ice in IceSurface2D.ActiveSurfaces)
                        if (ice != null && ice.Supports(actor))
                        { targetAcceleration = Mathf.Min(targetAcceleration, ice.Acceleration); targetDeceleration = Mathf.Min(targetDeceleration, ice.Deceleration); }
                foreach (var zone in WindCycleZone2D.ActiveZones)
                    if (zone != null) targetWind += zone.SampleHorizontal(movement.Body.position);
            }
            float blend = 1 - Mathf.Exp(-Time.fixedDeltaTime / .12f);
            acceleration = Mathf.Lerp(acceleration, targetAcceleration, blend); deceleration = Mathf.Lerp(deceleration, targetDeceleration, blend);
            // The zone owns the .25 s force ramp. A shelter/respawn must cancel its offset immediately.
            wind = Mathf.Clamp(targetWind, -1.2f, 1.2f);
            movement.SurfaceAccelerationMultiplier = controllable ? acceleration : 1;
            movement.SurfaceDecelerationMultiplier = controllable ? deceleration : 1;
            movement.SurfaceWindVelocity = controllable ? wind : 0;
        }
        private void OnDisable()
        {
            acceleration = deceleration = 1; wind = 0;
            if (movement != null) { movement.SurfaceAccelerationMultiplier = movement.SurfaceDecelerationMultiplier = 1; movement.SurfaceWindVelocity = 0; }
        }
    }
}
