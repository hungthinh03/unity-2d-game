using NordicPlatformer.Input;
using NordicPlatformer.Player;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Mechanisms;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>Board at the upper dock to descend. Waits for disembarkation before returning.</summary>
    [DefaultExecutionOrder(-70), RequireComponent(typeof(LatchedPlatform2D))]
    public sealed class OpeningSkyLift : MonoBehaviour
    {
        public enum LiftState { UpperDock, Descending, LowerDock, Ascending }
        public PlayerMovement player;
        public float boardingDelay = .8f;
        public float emptyReturnDelay = 2f;
        public LiftState State { get; private set; }
        public bool RiderOnDeck => IsRiderOnDeck();
        private LatchedPlatform2D platform;
        private BoxCollider2D deck;
        private Collider2D rider;
        private RespawnController respawn;
        private PlayerInputReader input;
        private float dwell;
        private bool interactWasHeld;

        private void Awake()
        {
            platform = GetComponent<LatchedPlatform2D>();
            deck = GetComponent<BoxCollider2D>();
            if (player == null) return;
            rider = player.GetComponent<Collider2D>();
            respawn = player.GetComponent<RespawnController>();
            input = player.GetComponent<PlayerInputReader>();
        }
        private void OnEnable() { if (respawn != null) respawn.Respawned += ResetForCheckpoint; }
        private void OnDisable() { if (respawn != null) respawn.Respawned -= ResetForCheckpoint; }
        private void Start() => ResetForCheckpoint();

        public void ResetForCheckpoint()
        {
            if (platform == null) return;
            // A lower checkpoint keeps its lift available; a death before it restores the upper dock.
            bool lower = respawn != null && respawn.RespawnPoint.y < platform.ClosedPosition.y - 2f;
            platform.SetDocked(lower, true);
            State = lower ? LiftState.LowerDock : LiftState.UpperDock;
            dwell = 0;
            interactWasHeld = input != null && input.InteractHeld;
        }

        private bool IsRiderOnDeck()
        {
            if (player == null || !player.enabled || player.ExternalControl || rider == null || deck == null) return false;
            Bounds b = rider.bounds, d = deck.bounds;
            return b.center.x > d.min.x + .45f && b.center.x < d.max.x - .45f
                && b.min.y >= d.max.y - .12f && b.min.y <= d.max.y + .14f
                && player.Body != null && player.Body.linearVelocity.y - platform.Velocity.y < .4f;
        }

        private void FixedUpdate()
        {
            if (platform == null || player == null || Time.timeScale <= 0) return;
            bool aboard = IsRiderOnDeck();
            bool held = input != null && input.GameplayEnabled && input.InteractHeld;
            bool pressed = held && !interactWasHeld;
            interactWasHeld = held;
            switch (State)
            {
                case LiftState.UpperDock:
                    dwell = aboard ? dwell + Time.fixedDeltaTime : 0;
                    if (dwell >= boardingDelay) { platform.SetDocked(true); State = LiftState.Descending; dwell = 0; }
                    break;
                case LiftState.Descending:
                    if (platform.IsDocked) { State = LiftState.LowerDock; dwell = 0; }
                    break;
                case LiftState.LowerDock:
                    dwell = aboard ? 0 : dwell + Time.fixedDeltaTime;
                    if ((aboard && pressed) || (!aboard && dwell >= emptyReturnDelay))
                    { platform.SetDocked(false); State = LiftState.Ascending; dwell = 0; }
                    break;
                case LiftState.Ascending:
                    if (Vector2.Distance(transform.position, platform.ClosedPosition) < .025f)
                    { State = LiftState.UpperDock; dwell = 0; }
                    break;
            }
        }
    }
}
