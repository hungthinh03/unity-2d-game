using System;
using System.Collections.Generic;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    /// <summary>Per-scene run state. IDs and reset groups are supplied explicitly by the builder.</summary>
    public sealed class PuzzleStateRegistry : MonoBehaviour
    {
        [SerializeField] private RespawnController respawn;
        private readonly HashSet<string> solved = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> checkpoint = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> retained = new HashSet<string>(StringComparer.Ordinal);
        private Vector2 lastCheckpoint;
        private RespawnController subscribed;
        public event Action StateChanged;
        public event Action StateRestored;
        public int SolvedCount => solved.Count;

        public void Configure(RespawnController controller)
        {
            Unbind(); respawn = controller; Bind();
        }
        private void OnEnable() => Bind();
        private void OnDisable() => Unbind();
        private void Bind()
        {
            if (!isActiveAndEnabled || respawn == null || subscribed == respawn) return;
            subscribed = respawn; lastCheckpoint = respawn.RespawnPoint;
            subscribed.Respawned += ResetToCheckpoint;
        }
        private void Unbind()
        {
            if (subscribed != null) subscribed.Respawned -= ResetToCheckpoint;
            subscribed = null;
        }
        private void LateUpdate()
        {
            if (respawn != null && (respawn.RespawnPoint - lastCheckpoint).sqrMagnitude > .0001f)
            { lastCheckpoint = respawn.RespawnPoint; CaptureCheckpoint(); }
        }
        public bool IsSolved(string id) => !string.IsNullOrWhiteSpace(id) && solved.Contains(id);
        public void SetSolved(string id, bool value = true, bool keepOnDeath = false)
        {
            if (string.IsNullOrWhiteSpace(id)) { Debug.LogError("A puzzle requires an explicit non-empty ID.", this); return; }
            bool changed = value ? solved.Add(id) : solved.Remove(id);
            if (value && keepOnDeath) retained.Add(id);
            if (!value) retained.Remove(id);
            if (changed) StateChanged?.Invoke();
        }
        public void CaptureCheckpoint()
        {
            checkpoint.Clear(); foreach (string id in solved) checkpoint.Add(id);
        }
        public void ResetToCheckpoint()
        {
            solved.Clear(); solved.UnionWith(checkpoint); solved.UnionWith(retained);
            StateRestored?.Invoke(); StateChanged?.Invoke();
        }
        public void ResetRun()
        {
            solved.Clear(); checkpoint.Clear(); retained.Clear();
            StateRestored?.Invoke(); StateChanged?.Invoke();
        }
    }
}
