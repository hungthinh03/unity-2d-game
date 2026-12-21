using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class RuneSeal2D : MonoBehaviour
    {
        [SerializeField] private PuzzleStateRegistry registry;
        [SerializeField] private string stateId;
        [SerializeField] private PlayerMovement hero;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private bool keepOnDeath = true;
        public bool IsActivated => registry != null && registry.IsSolved(stateId);
        public SpriteRenderer Visual => visual;
        public string StateId => stateId;
        public void Configure(PuzzleStateRegistry state, string id, PlayerMovement player, SpriteRenderer renderer = null, bool retain = true)
        {
            Unsubscribe(); registry = state; stateId = id; hero = player; visual = renderer; keepOnDeath = retain;
            GetComponent<Collider2D>().isTrigger = true; Subscribe(); Refresh();
        }
        private void OnEnable() { Subscribe(); Refresh(); }
        private void OnDisable() => Unsubscribe();
        private void Subscribe() { if (registry != null) { registry.StateChanged -= Refresh; registry.StateChanged += Refresh; } }
        private void Unsubscribe() { if (registry != null) registry.StateChanged -= Refresh; }
        public void Activate() { if (registry != null) registry.SetSolved(stateId, true, keepOnDeath); }
        private void OnTriggerEnter2D(Collider2D other)
        { if (hero != null && other.GetComponentInParent<PlayerMovement>() == hero) Activate(); }
        private void Refresh() { if (visual != null) visual.color = IsActivated ? new Color(.36f, 1f, .86f) : new Color(.24f, .43f, .5f); }
    }
}
