using System.Collections;
using NordicPlatformer.CameraSystem;
using NordicPlatformer.Combat;
using NordicPlatformer.Core;
using NordicPlatformer.Input;
using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.World.Checkpoints
{
    [RequireComponent(typeof(PlayerMovement), typeof(Health))]
    public sealed class RespawnController : MonoBehaviour
    {
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private CameraFollow2D followCamera;
        [SerializeField] private GameSession session;
        private Health health;
        private PlayerMovement movement;
        private PlayerInputReader input;
        private Vector2 respawnPoint;
        private bool respawning;
        public int RespawnCount { get; private set; }
        public event System.Action Respawned;
        public Vector2 RespawnPoint => respawnPoint;
        public GameSession Session => session;
        public Transform SpawnPoint => spawnPoint;
        public CameraFollow2D FollowCamera => followCamera;
        private void Awake()
        {
            health = GetComponent<Health>(); movement = GetComponent<PlayerMovement>(); input = GetComponent<PlayerInputReader>();
            respawnPoint = spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)transform.position;
        }
        private void OnEnable() => health.Died += Respawn;
        private void OnDisable() { health.Died -= Respawn; StopAllCoroutines(); respawning = false; }
        public void SetCheckpoint(Vector2 point) => respawnPoint = point;
        public void Respawn() { if (!respawning && (session == null || session.State == SessionState.Playing)) StartCoroutine(RespawnRoutine()); }
        public bool ReturnToCheckpoint(Vector2 point)
        {
            if (respawning || session != null && session.State != SessionState.Playing) return false;
            respawnPoint = point;
            StartCoroutine(RespawnRoutine(false));
            return true;
        }
        private IEnumerator RespawnRoutine(bool countDeath = true)
        {
            respawning = true; input.SetGameplayEnabled(false);
            movement.enabled = false;
            // Let the last heart and hurt pose read before refilling at the checkpoint.
            if (health.Current == 0) yield return new WaitForSeconds(PlayerAnimationDriver.HurtDuration);
            if (countDeath) RespawnCount++;
            foreach(var projectile in FindObjectsByType<NordicPlatformer.Enemies.FlameProjectile>(FindObjectsSortMode.None))
                if(projectile.gameObject.scene == gameObject.scene) { projectile.gameObject.SetActive(false); Destroy(projectile.gameObject); }
            movement.Body.position = respawnPoint; transform.position = new Vector3(respawnPoint.x, respawnPoint.y, 0);
            movement.ResetMotion(); health.Restore(); Physics2D.SyncTransforms(); followCamera?.Snap();
            Respawned?.Invoke();
            yield return new WaitForFixedUpdate();
            movement.enabled = true; input.SetGameplayEnabled(session == null || session.State == SessionState.Playing); respawning = false;
        }
    }
}
