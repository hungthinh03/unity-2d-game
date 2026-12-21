using NordicPlatformer.Player;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;
namespace NordicPlatformer.World.Map1
{
    [DefaultExecutionOrder(-60), RequireComponent(typeof(Rigidbody2D))]
    public sealed class Map1Mover : MonoBehaviour
    {
        public PlayerMovement player;
        public Vector2 travel;
        public float speed = 1.2f, endpointPause = 1.2f, period = 3.5f, phase;
        public bool bobbing;
        public bool ambientBobbing;
        public Transform[] deckFixtures;
        public Vector2 Velocity { get; private set; }
        Rigidbody2D body;
        Vector2 origin;
        float clock, contactAt = -10;
        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            origin = body.position;
            if (ambientBobbing && PlayerPrefs.GetInt(NordicPlatformer.UI.WorldMapUI.MotionKey, 0) == 1)
                enabled = false;
            if (deckFixtures == null) return;
            foreach (var fixture in deckFixtures)
                if (fixture) fixture.SetParent(transform, true);
        }
        void OnEnable() { if (player != null) player.GetComponent<RespawnController>().Respawned += ResetRoute; }
        void OnDisable() { if (player != null) player.GetComponent<RespawnController>().Respawned -= ResetRoute; }
        public void ResetRoute() { clock = 0; contactAt = -10; Velocity = Vector2.zero; if (body != null) body.position = origin; }
        void FixedUpdate()
        {
            clock += Time.fixedDeltaTime;
            float t;
            if (bobbing) t = Mathf.Sin(clock * 2 * Mathf.PI / Mathf.Max(.5f, period) + phase) - Mathf.Sin(phase);
            else
            {
                float duration = travel.magnitude / Mathf.Max(.1f, speed);
                float cycle = duration + endpointPause;
                float leg = Mathf.PingPong(clock, cycle);
                t = Mathf.Clamp01((leg - endpointPause * .5f) / Mathf.Max(.01f, duration));
            }
            Vector2 target = origin + travel * t, delta = target - body.position;
            Velocity = delta / Time.fixedDeltaTime;
            // Carry only a recent top contact. Upward motion is resolved by physics;
            // descending platforms need an explicit small downward carry to retain contact.
            if (player != null && Time.time - contactAt < Time.fixedDeltaTime * 2.1f && !player.ExternalControl && player.Body.linearVelocity.y - Velocity.y < .5f)
                player.Body.position += new Vector2(delta.x, Mathf.Min(0, delta.y));
            body.MovePosition(target);
        }
        void OnCollisionStay2D(Collision2D c)
        {
            if (c.collider.GetComponentInParent<PlayerMovement>() != player) return;
            for (int i = 0; i < c.contactCount; i++) if (c.GetContact(i).normal.y < -.5f) contactAt = Time.time;
        }
    }
}
