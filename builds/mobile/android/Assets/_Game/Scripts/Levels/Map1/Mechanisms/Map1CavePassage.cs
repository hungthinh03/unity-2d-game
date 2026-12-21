using NordicPlatformer.CameraSystem;
using NordicPlatformer.Core;
using NordicPlatformer.Input;
using NordicPlatformer.Player;
using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class Map1CavePassage : MonoBehaviour
    {
        public PlayerMovement player;
        public CameraFollow2D follow;
        public Transform destination;
        public Vector2 arrivalVelocity;
        public MidgardRope exitRope;
        public float crossingHeight;
        // The entrance owns the room framing and the painted wall behind the outdoor mouth.
        public Rect roomBounds;
        [Min(0)] public float caveViewSize;
        public Renderer[] caveBackdrops;
        public Renderer[] outdoorMouth;
        public event System.Action FallingThroughGrass, EnteredCave;
        bool? inside;
        float outdoorViewSize;

        void Start() => RefreshRoom();
        void LateUpdate() => RefreshRoom();

        void RefreshRoom()
        {
            if (exitRope || !player || !follow) return;
            float x = player.transform.position.x;
            bool now = x >= roomBounds.xMin && x <= roomBounds.xMax;
            if (follow.TrackPassageFall && (!now || player.Grounded)) follow.TrackPassageFall = false;
            if (inside == now) return;
            if (caveViewSize > 0 && now)
            {
                outdoorViewSize = follow.OrthographicSize;
                follow.OrthographicSize = caveViewSize;
            }
            else if (inside == true && outdoorViewSize > 0)
                follow.OrthographicSize = outdoorViewSize;
            inside = now;
            follow.RoomBounds = now ? roomBounds : (Rect?)null;
            foreach (var visual in caveBackdrops)
                if (visual) visual.forceRenderingOff = !now;
            foreach (var visual in outdoorMouth)
                if (visual) visual.forceRenderingOff = now;
        }

        void OnDisable()
        {
            if (exitRope || !inside.HasValue) return;
            if (follow)
            {
                follow.RoomBounds = null;
                follow.TrackPassageFall = false;
                if (inside == true && outdoorViewSize > 0) follow.OrthographicSize = outdoorViewSize;
            }
            foreach (var visual in caveBackdrops)
                if (visual) visual.forceRenderingOff = false;
            foreach (var visual in outdoorMouth)
                if (visual) visual.forceRenderingOff = false;
            inside = null;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!player || !destination || other.attachedRigidbody != player.Body ||
                !player.enabled || SheepSceneTransition.IsActive || Time.timeScale <= 0 ||
                !player.GetComponent<PlayerInputReader>().GameplayEnabled) return;
            if (exitRope)
            {
                if (!exitRope.Attached || player.RopeHand.y < crossingHeight || player.RopeClimbSpeed <= 0) return;
            }
            else if (player.ExternalControl || player.Grounded || player.Body.position.y > crossingHeight ||
                     player.Body.linearVelocity.y >= 0) return;
            if (SheepSceneTransition.CrossPassage(Travel) && !exitRope)
                FallingThroughGrass?.Invoke();
        }

        void Travel()
        {
            if (!this || !player || !destination) return;
            if (exitRope) exitRope.Release(false);
            player.ResetMotion();
            player.Body.position = destination.position;
            player.transform.position = destination.position;
            player.Body.linearVelocity = arrivalVelocity;
            Physics2D.SyncTransforms();
            // When leaving, the other end owns the cave camera bounds.
            if (exitRope && follow) follow.RoomBounds = null;
            RefreshRoom();
            if (follow) { follow.TrackPassageFall = !exitRope; follow.Snap(); }
            if (!exitRope) EnteredCave?.Invoke();
        }
    }
}
