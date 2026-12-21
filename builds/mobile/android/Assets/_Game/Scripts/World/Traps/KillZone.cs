using NordicPlatformer.World.Checkpoints;
using UnityEngine;
namespace NordicPlatformer.World.Traps
{
    public sealed class KillZone : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other) => other.GetComponentInParent<RespawnController>()?.Respawn();
    }
}
