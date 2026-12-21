using System.Collections.Generic;
using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    /// <summary>Switch-controlled lift or retracting gate. The solid collider moves with its artwork.</summary>
    [DefaultExecutionOrder(-50), RequireComponent(typeof(Rigidbody2D))]
    public sealed class LatchedPlatform2D : MonoBehaviour
    {
        [SerializeField] private Vector2 closedPosition;
        [SerializeField] private Vector2 dockPosition;
        [SerializeField, Min(.1f)] private float speed = 2.5f;
        [SerializeField] private bool docked;
        private Rigidbody2D body;
        private Collider2D platformCollider;
        private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();
        private readonly RaycastHit2D[] sweep = new RaycastHit2D[8];
        public bool IsDocked => docked && body != null && (body.position - dockPosition).sqrMagnitude < .0004f;
        public bool RequestedDock => docked;
        public bool HasRider => riders.Count != 0;
        public Vector2 ClosedPosition => closedPosition;
        public Vector2 DockPosition => dockPosition;
        public Vector2 Velocity { get; private set; }
        private void Awake()
        {
            body = GetComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            platformCollider = GetComponent<Collider2D>();
        }
        public void Configure(Vector2 closedWorld, Vector2 dockWorld, float metresPerSecond = 2.5f)
        {
            closedPosition = closedWorld; dockPosition = dockWorld; speed = Mathf.Max(.1f, metresPerSecond);
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
        }
        public void SetDocked(bool value, bool immediate = false)
        {
            docked = value;
            if (!immediate) return;
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.position = value ? dockPosition : closedPosition;
            transform.position = new Vector3(body.position.x, body.position.y, transform.position.z);
            Velocity = Vector2.zero; riders.Clear();
        }
        private void FixedUpdate()
        {
            Vector2 next = Vector2.MoveTowards(body.position, docked ? dockPosition : closedPosition, speed * Time.fixedDeltaTime);
            Vector2 delta = next - body.position;
            // Pause a lift before it squeezes a carried actor against a ceiling. It resumes after the actor leaves.
            if (delta.y > 0 && platformCollider != null)
            {
                foreach (var rider in riders)
                {
                    if (rider == null) continue;
                    var shape = rider.GetComponent<Collider2D>();
                    if (shape == null) continue;
                    var filter = new ContactFilter2D(); filter.useTriggers = false;
                    int count = shape.Cast(Vector2.up, filter, sweep, delta.y + .03f);
                    for (int i = 0; i < count; i++)
                        if (sweep[i].collider != platformCollider && sweep[i].rigidbody != rider && sweep[i].normal.y < -.5f)
                        { Velocity = Vector2.zero; return; }
                }
            }
            Velocity = delta / Mathf.Max(Time.fixedDeltaTime, .0001f); body.MovePosition(next);
            foreach (var rider in riders)
                if (rider != null) rider.position += delta;
        }
        private void OnCollisionEnter2D(Collision2D collision) => Track(collision);
        private void OnCollisionStay2D(Collision2D collision) => Track(collision);
        private void Track(Collision2D collision)
        {
            var player = collision.collider.GetComponentInParent<PlayerMovement>();
            if (player == null || player.Body == null) return;
            for (int i = 0; i < collision.contactCount; i++)
                if (collision.GetContact(i).normal.y < -.5f) { riders.Add(player.Body); return; }
            riders.Remove(player.Body);
        }
        private void OnCollisionExit2D(Collision2D collision)
        {
            var player = collision.collider.GetComponentInParent<PlayerMovement>();
            if (player != null) riders.Remove(player.Body);
        }
    }
}
