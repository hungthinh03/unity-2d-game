using System;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    public enum ARProjectileKind
    {
        Axe,
        Snowball
    }

    /// <summary>
    /// Rìu băng hoặc bóng tuyết Woody ném ra để phá thùng phuy, tường gỗ, dập cầu lửa và hạ rồng lửa.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ARProjectile : MonoBehaviour
    {
        private SpriteRenderer sr;
        private ARProjectileKind kind;
        private Vector2 velocity;
        private float lifetime;
        private float maxLifetime = 2.6f;
        private float spinSpeed;
        private Action<ARProjectile> releaseCallback;
        private Vector3 prevPosition;
        private bool active;

        public ARProjectileKind Kind => kind;
        public bool IsActiveProjectile => active;
        public Bounds WorldBounds => sr != null ? sr.bounds : new Bounds(transform.position, Vector3.one * 0.6f);
        public Bounds SweptWorldBounds
        {
            get
            {
                Bounds b = WorldBounds;
                Vector3 delta = prevPosition - transform.position;
                if (delta.sqrMagnitude > 0.0001f)
                {
                    Bounds prevB = b;
                    prevB.center += delta;
                    b.Encapsulate(prevB);
                }
                return b;
            }
        }

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        public void Launch(Sprite sprite, ARProjectileKind projectileKind, Vector3 startPos, Vector2 vel, Action<ARProjectile> onRelease)
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            kind = projectileKind;
            velocity = vel;
            lifetime = 0f;
            releaseCallback = onRelease;
            spinSpeed = projectileKind == ARProjectileKind.Axe ? -720f : -260f;
            active = true;

            sr.sprite = sprite;
            transform.position = startPos;
            prevPosition = startPos;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one * (projectileKind == ARProjectileKind.Axe ? 0.56f : 0.48f);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!active) return;
            float dt = Time.deltaTime;
            lifetime += dt;
            if (lifetime >= maxLifetime)
            {
                Despawn();
                return;
            }

            // Slight arc gravity for juicy Viking axe & snowball trajectory
            prevPosition = transform.position;
            velocity.y -= 3.2f * dt;
            transform.position += (Vector3)(velocity * dt);
            transform.Rotate(0f, 0f, spinSpeed * dt);
        }

        public void Despawn()
        {
            if (!active) return;
            active = false;
            gameObject.SetActive(false);
            releaseCallback?.Invoke(this);
        }
    }
}
