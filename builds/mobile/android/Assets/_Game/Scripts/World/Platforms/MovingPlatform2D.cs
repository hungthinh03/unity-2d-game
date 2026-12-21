using UnityEngine;
using NordicPlatformer.Player;

namespace NordicPlatformer.World.Platforms
{
    [DefaultExecutionOrder(-50), RequireComponent(typeof(Rigidbody2D))]
    public sealed class MovingPlatform2D : MonoBehaviour
    {
        [SerializeField] private Vector2 travel = new Vector2(0, 2.2f);
        [SerializeField] private float cyclesPerSecond = .22f;
        private Rigidbody2D body;
        private Vector2 start;
        private Vector2 currentDelta;
        private Transform rider;

        public Vector2 Travel { get => travel; set => travel = value; }
        public Vector2 Velocity => currentDelta / Mathf.Max(Time.fixedDeltaTime, .0001f);
        public float CyclesPerSecond { get => cyclesPerSecond; set => cyclesPerSecond = value; }

        private void Awake() 
        { 
            body = GetComponent<Rigidbody2D>(); 
            body.bodyType = RigidbodyType2D.Kinematic;
            start = body.position; 
        }

        private void FixedUpdate()
        {
            float t = Mathf.PingPong(Time.time * cyclesPerSecond * 2f, 1f);
            Vector2 target = start + travel * t;
            currentDelta = target - body.position;
            body.MovePosition(target);

            if (rider != null)
            {
                rider.position += (Vector3)currentDelta;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            CheckRider(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (rider == null) CheckRider(collision);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (rider != null && (collision.collider.transform == rider || collision.collider.transform.root == rider))
            {
                rider = null;
            }
        }

        private void CheckRider(Collision2D collision)
        {
            var pm = collision.collider.GetComponentInParent<PlayerMovement>();
            if (pm != null)
            {
                for (int i = 0; i < collision.contactCount; i++)
                {
                    if (collision.GetContact(i).normal.y < -0.5f)
                    {
                        rider = pm.transform;
                        return;
                    }
                }
            }
        }
    }
}
