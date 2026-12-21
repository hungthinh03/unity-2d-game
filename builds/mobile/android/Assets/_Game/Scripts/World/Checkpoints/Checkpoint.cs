using NordicPlatformer.Core;
using UnityEngine;

namespace NordicPlatformer.World.Checkpoints
{
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private StoneCheckpointVfx activation;
        public bool Activated { get; private set; }
        public event System.Action FirstActivated;
        public Transform RespawnPoint => respawnPoint;
        public StoneCheckpointVfx Activation => activation;
        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<RespawnController>();
            if (player == null || respawnPoint == null || player.Session == null || player.Session.State != SessionState.Playing) return;
            // Revisiting a checkpoint still selects its respawn position, without replaying its reveal.
            player.SetCheckpoint(respawnPoint.position);
            foreach(var registry in FindObjectsByType<NordicPlatformer.World.Mechanisms.PuzzleStateRegistry>(FindObjectsSortMode.None))
                if(registry.gameObject.scene == gameObject.scene) registry.CaptureCheckpoint();
            if (Activated) return;
            Activated = true;
            FirstActivated?.Invoke();
            if (activation != null && activation.Ready) activation.Begin();
            else if (visual != null) visual.color = new Color(.6f, 1f, .6f);
        }
    }
}
