using NordicPlatformer.Combat;
using UnityEngine;
namespace NordicPlatformer.World.Traps
{
    public sealed class DamageZone : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        private ThornSwayMotion swayMotion;

        private void Awake() => swayMotion = GetComponentInChildren<ThornSwayMotion>();

        private void OnTriggerEnter2D(Collider2D other)
        {
            Hurt(other);
            if (swayMotion != null)
            {
                float dir = other.attachedRigidbody != null ? other.attachedRigidbody.linearVelocity.x : 1f;
                swayMotion.Rustle(dir);
            }
        }

        private void OnTriggerStay2D(Collider2D other) => Hurt(other);
        private void OnCollisionEnter2D(Collision2D collision) => Hurt(collision.collider);
        private void OnCollisionStay2D(Collision2D collision) => Hurt(collision.collider);

        private void Hurt(Collider2D other) => other.GetComponentInParent<Health>()?.Damage(damage);
    }
}
