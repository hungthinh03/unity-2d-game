using NordicPlatformer.Combat;
using NordicPlatformer.Player;
using NordicPlatformer.Input;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    public enum LightningPhase { Cooldown, Warning, Strike }

    public sealed class ShelteredLightning2D : MonoBehaviour
    {
        [SerializeField] private PlayerMovement hero;
        [SerializeField] private Collider2D strikeArea;
        [SerializeField] private Transform skyOrigin;
        [SerializeField] private LayerMask shelterMask;
        [SerializeField] private SpriteRenderer warning;
        [SerializeField] private RespawnController respawn;
        [SerializeField, Min(.3f)] private float warningSeconds = 1.2f;
        [SerializeField, Min(.05f)] private float strikeSeconds = .18f;
        [SerializeField, Min(.5f)] private float cooldownSeconds = 3.2f;
        [SerializeField, Min(.2f)] private float strikeHalfWidth = .9f;
        private RespawnController subscribed;
        private float remaining, strikeX;
        private bool hitThisStrike;
        public LightningPhase Phase { get; private set; }
        public bool Suppressed { get; set; }
        public float MarkedX => strikeX;
        public void Configure(PlayerMovement player, Collider2D area, Transform origin, LayerMask roofs, SpriteRenderer mark = null, RespawnController controller = null)
        {
            Unbind(); hero = player; strikeArea = area; skyOrigin = origin; shelterMask = roofs; warning = mark; respawn = controller;
            if (strikeArea != null) strikeArea.isTrigger = true; Bind(); ResetHazard();
        }
        private void OnEnable() { Bind(); ResetHazard(); }
        private void OnDisable() { Unbind(); if (warning != null) warning.enabled = false; }
        private void Bind() { if (respawn != null && subscribed != respawn) { subscribed = respawn; subscribed.Respawned += ResetHazard; } }
        private void Unbind() { if (subscribed != null) subscribed.Respawned -= ResetHazard; subscribed = null; }
        public void ResetHazard() { Phase = LightningPhase.Cooldown; remaining = cooldownSeconds; hitThisStrike = false; if (warning != null) warning.enabled = false; }
        public bool IsSheltered(Vector2 point)
        {
            Vector2 origin = skyOrigin != null ? new Vector2(point.x, skyOrigin.position.y) : point + Vector2.up * 20;
            Vector2 delta = point - origin;
            return Physics2D.Raycast(origin, delta.normalized, delta.magnitude, shelterMask).collider != null;
        }
        private void Update()
        {
            if (hero == null || strikeArea == null) return;
            var input = hero.GetComponent<PlayerInputReader>();
            if (Time.timeScale <= 0) return;
            if (Suppressed || !hero.enabled || (input != null && !input.GameplayEnabled)) { ResetHazard(); return; }
            remaining -= Time.deltaTime;
            if (Phase == LightningPhase.Cooldown && remaining <= 0)
            {
                if (!strikeArea.OverlapPoint(hero.Body.position) || hero.RopeAttached) return;
                strikeX = hero.Body.position.x; Phase = LightningPhase.Warning; remaining = warningSeconds; hitThisStrike = false;
                if (warning != null) { warning.enabled = true; var p = warning.transform.position; p.x = strikeX; warning.transform.position = p; }
            }
            else if (Phase == LightningPhase.Warning && remaining <= 0) { Phase = LightningPhase.Strike; remaining = strikeSeconds; }
            else if (Phase == LightningPhase.Strike)
            {
                if (!hitThisStrike && Mathf.Abs(hero.Body.position.x - strikeX) <= strikeHalfWidth && strikeArea.OverlapPoint(hero.Body.position) && !IsSheltered(hero.Body.position))
                { hitThisStrike = true; hero.GetComponent<Health>()?.Damage(1); }
                if (remaining <= 0) ResetHazard();
            }
            if (warning != null && warning.enabled)
            {
                bool reduced=PlayerPrefs.GetInt(NordicPlatformer.UI.WorldMapUI.MotionKey,0)==1;
                warning.color = Phase == LightningPhase.Strike ? new Color(.8f, .93f, 1, reduced ? .6f : 1) : new Color(1, .68f, .24f, reduced ? .6f : .45f + .25f * Mathf.Sin(Time.time * 16));
            }
        }
    }
}
