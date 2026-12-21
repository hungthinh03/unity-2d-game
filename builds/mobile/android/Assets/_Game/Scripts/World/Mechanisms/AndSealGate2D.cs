using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    public sealed class AndSealGate2D : MonoBehaviour
    {
        [SerializeField] private PuzzleStateRegistry registry;
        [SerializeField] private string stateId;
        [SerializeField] private RuneSeal2D sealA, sealB;
        [SerializeField] private LatchedPlatform2D gate;
        private bool restoring;
        public int ActivatedCount => (sealA != null && sealA.IsActivated ? 1 : 0) + (sealB != null && sealB.IsActivated ? 1 : 0);
        public bool IsOpen => ActivatedCount == 2;
        public void Configure(PuzzleStateRegistry state, string id, RuneSeal2D a, RuneSeal2D b, LatchedPlatform2D movingGate)
        { Unsubscribe(); registry = state; stateId = id; sealA = a; sealB = b; gate = movingGate; Subscribe(); Restore(); }
        private void OnEnable() { Subscribe(); }
        private void Start() => Restore();
        private void OnDisable() => Unsubscribe();
        private void Subscribe()
        {
            if (registry == null) return;
            registry.StateChanged -= Refresh; registry.StateChanged += Refresh;
            registry.StateRestored -= Restore; registry.StateRestored += Restore;
        }
        private void Unsubscribe()
        { if (registry != null) { registry.StateChanged -= Refresh; registry.StateRestored -= Restore; } }
        private void Restore() { restoring = true; Refresh(); restoring = false; }
        private void Refresh()
        {
            bool open = IsOpen;
            if (gate != null && (gate.RequestedDock != open || restoring)) gate.SetDocked(open, restoring);
            if (registry != null && registry.IsSolved(stateId) != open) registry.SetSolved(stateId, open, true);
        }
    }
}
