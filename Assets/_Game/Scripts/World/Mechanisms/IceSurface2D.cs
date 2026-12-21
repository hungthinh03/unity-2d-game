using System.Collections.Generic;
using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    public sealed class IceSurface2D : MonoBehaviour
    {
        internal static readonly List<IceSurface2D> ActiveSurfaces = new List<IceSurface2D>();
        [SerializeField] private Collider2D surface;
        [SerializeField, Range(.02f, 1)] private float acceleration = .25f;
        [SerializeField, Range(.02f, 1)] private float deceleration = .12f;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public void Configure(Collider2D groundSurface, float accelerationScale = .25f, float decelerationScale = .12f)
        { surface = groundSurface; acceleration = Mathf.Clamp(accelerationScale, .02f, 1); deceleration = Mathf.Clamp(decelerationScale, .02f, 1); }
        private void OnEnable() { if (!ActiveSurfaces.Contains(this)) ActiveSurfaces.Add(this); }
        private void OnDisable() => ActiveSurfaces.Remove(this);
        public bool Supports(Collider2D actor)
        {
            if (surface == null || actor == null || !surface.enabled || surface.isTrigger) return false;
            Bounds floor = surface.bounds, feet = actor.bounds;
            return feet.max.x > floor.min.x + .03f && feet.min.x < floor.max.x - .03f
                && Mathf.Abs(feet.min.y - floor.max.y) < .18f;
        }
    }
}
