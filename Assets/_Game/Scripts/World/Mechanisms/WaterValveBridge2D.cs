using NordicPlatformer.Player;
using NordicPlatformer.Input;
using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    public sealed class WaterValveBridge2D : MonoBehaviour
    {
        [SerializeField] private PuzzleStateRegistry registry;
        [SerializeField] private string stateId;
        [SerializeField] private PlayerMovement hero;
        [SerializeField] private LatchedPlatform2D bridge;
        [SerializeField] private SpriteRenderer flow;
        [SerializeField] private Transform wheel;
        [SerializeField, Min(.5f)] private float interactionRadius = 2;
        private float valveTime;
        private bool held;
        public bool IsDocked => registry != null && registry.IsSolved(stateId) && bridge != null && bridge.IsDocked;
        public bool IsActivated => registry != null && registry.IsSolved(stateId);
        public float InteractionRadius => interactionRadius;
        public void Configure(PuzzleStateRegistry state, string id, PlayerMovement player, LatchedPlatform2D movingBridge, SpriteRenderer flowVisual = null, Transform waterWheel = null)
        { Unsubscribe(); registry = state; stateId = id; hero = player; bridge = movingBridge; flow = flowVisual; wheel = waterWheel; Subscribe(); Restore(); }
        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();
        private void Start() => Restore();
        private void Subscribe() { if (registry != null) { registry.StateRestored -= Restore; registry.StateRestored += Restore; } }
        private void Unsubscribe() { if (registry != null) registry.StateRestored -= Restore; }
        public void Activate()
        {
            if (registry == null || IsActivated) return;
            registry.SetSolved(stateId); valveTime = 0;
        }
        private void Update()
        {
            if (Time.timeScale <= 0) return;
            var input = hero != null ? hero.GetComponent<PlayerInputReader>() : null;
            bool pressing = input != null && input.GameplayEnabled && input.InteractHeld && Vector2.Distance(hero.transform.position, transform.position) <= interactionRadius;
            if (pressing && !held) Activate(); held = pressing;
            if (!IsActivated) return;
            valveTime += Time.deltaTime;
            if (flow != null) { flow.enabled = true; Color c = flow.color; c.a = Mathf.Clamp01(valveTime / .8f) * .7f; flow.color = c; }
            if (wheel != null) wheel.Rotate(0, 0, -90 * Mathf.Clamp01(valveTime / .8f) * Time.deltaTime);
            if (valveTime >= .8f && bridge != null && !bridge.RequestedDock) bridge.SetDocked(true);
        }
        private void Restore()
        {
            held = false; valveTime = IsActivated ? .8f : 0;
            if (flow != null) flow.enabled = IsActivated;
            if (bridge != null) bridge.SetDocked(IsActivated, true);
        }
    }
}
