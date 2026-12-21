using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    public sealed class CounterweightLatch2D : MonoBehaviour
    {
        [SerializeField] private PuzzleStateRegistry registry;
        [SerializeField] private string stateId;
        [SerializeField] private MidgardRailCart cart;
        [SerializeField] private Collider2D plate;
        [SerializeField] private LatchedPlatform2D lift;
        [SerializeField, Min(.05f)] private float holdSeconds = .35f;
        private float loadedFor;
        public bool IsLatched => registry != null && registry.IsSolved(stateId);
        public void Configure(PuzzleStateRegistry state, string id, MidgardRailCart railCart, Collider2D loadPlate, LatchedPlatform2D platform, float hold = .35f)
        { Unsubscribe(); registry = state; stateId = id; cart = railCart; plate = loadPlate; lift = platform; holdSeconds = Mathf.Max(.05f, hold); Subscribe(); Restore(); }
        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();
        private void Start() => Restore();
        private void Subscribe() { if (registry != null) { registry.StateRestored -= Restore; registry.StateRestored += Restore; } }
        private void Unsubscribe() { if (registry != null) registry.StateRestored -= Restore; }
        private void FixedUpdate()
        {
            if (IsLatched || cart == null || plate == null || registry == null) return;
            var cartShape = cart.GetComponent<Collider2D>();
            // Only the referenced cart counts as load. Hero proximity never opens this lift.
            Bounds p = plate.bounds;
            bool loaded = cartShape != null && Mathf.Abs(cartShape.bounds.center.x - p.center.x) <= Mathf.Max(.1f, p.extents.x)
                && Mathf.Abs(cartShape.bounds.min.y - p.max.y) < .8f;
            loadedFor = loaded ? loadedFor + Time.fixedDeltaTime : 0;
            if (loadedFor >= holdSeconds) { registry.SetSolved(stateId); lift?.SetDocked(true); }
        }
        private void Restore() { loadedFor = 0; if (lift != null) lift.SetDocked(IsLatched, true); }
    }
}
