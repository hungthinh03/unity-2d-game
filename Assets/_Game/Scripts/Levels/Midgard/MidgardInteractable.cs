using NordicPlatformer.Player;
using NordicPlatformer.Input;
using NordicPlatformer.Combat;
using NordicPlatformer.Core;
using UnityEngine;

namespace NordicPlatformer.World.Midgard
{
    public enum MidgardObject { Bounce, Launcher, Breakable, SecretCoin, Potion, Shield, Merchant, DreamEntrance, DreamExit, DreamCoin }
    [RequireComponent(typeof(Collider2D))]
    public sealed class MidgardInteractable : MonoBehaviour, IMeleeTarget
    {
        public MidgardObject kind;
        public Vector2 launch = new Vector2(0, 12);
        public float normalBounceForce = 12, superBounceForce = 21;
        public bool LastBounceWasSuper { get; private set; }
        public int hits = 2, secretIndex;
        public MidgardRun run;
        public MidgardDreamTrial dream;
        private float nextUse;
        private bool used;
        private int initialHits = -1;
        public int HitsRemaining => hits;
        public bool Used => used;
        public event System.Action Activated;
        public event System.Action<int> Damaged;
        public event System.Action Broken;
        public event System.Action ResetOccurred;
        private void OnCollisionEnter2D(Collision2D collision) => Contact(collision.collider, collision);
        private void OnCollisionStay2D(Collision2D collision) => Contact(collision.collider, collision);
        private void OnTriggerEnter2D(Collider2D other) => Contact(other, null);
        private void OnTriggerStay2D(Collider2D other) => Contact(other, null);
        private void Contact(Collider2D other, Collision2D collision)
        {
            var player = other.GetComponentInParent<PlayerMovement>();
            if (player == null || used || !player.enabled || Time.timeScale <= 0 || Time.time < nextUse) return;
            var input = player.GetComponent<PlayerInputReader>();
            if (!input.GameplayEnabled) return;
            if (kind == MidgardObject.Bounce || kind == MidgardObject.Launcher)
            {
                bool top = false;
                if (collision != null) for (int i = 0; i < collision.contactCount; i++) if (collision.GetContact(i).normal.y < -.5f) top = true;
                if (!top || player.Body.linearVelocity.y > 1) return;
                TryBounce(player, top);
            }
            else if (kind == MidgardObject.SecretCoin) { run?.Secret(secretIndex); Consume(); }
            else if (kind == MidgardObject.Potion) { var h = player.GetComponent<Health>(); if (h.Current < h.Maximum) { h.Heal(1); Consume(); } }
            else if (kind == MidgardObject.Shield) { player.GetComponent<Health>().GiveShield(); Consume(); }
            else if (kind == MidgardObject.DreamCoin) { if (dream != null && dream.Active) { dream.Collect(); Consume(); } }
            else if (kind == MidgardObject.DreamExit) { dream?.Return(true); nextUse = Time.time + 1; }
            else if (kind == MidgardObject.DreamEntrance)
            {
                if (input.InteractHeld || input.Vertical > .5f) { dream?.Enter(player); nextUse = Time.time + 1; }
                else if (run != null && !run.worldTutorials) run.Notify("Mộng Cảnh · giữ Bám để thử sức trong 25 giây");
            }
        }
        public bool TryBounce(PlayerMovement player, bool topContact)
        {
            if ((kind!=MidgardObject.Bounce&&kind!=MidgardObject.Launcher)||used||!topContact || player == null || !player.enabled || Time.timeScale <= 0 || Time.time < nextUse || !player.GetComponent<PlayerInputReader>().GameplayEnabled || player.ExternalControl||player.GetComponent<Health>().Current<=0) return false;
            LastBounceWasSuper = player.DiveImpact;
            nextUse = Time.time + .32f;
            GetComponent<NordicPlatformer.World.Map1.BounceFeedback2D>()?.Play(LastBounceWasSuper);
            if (LastBounceWasSuper) StartCoroutine(CompressedLaunch(player));
            else player.Launch(new Vector2(launch.x, normalBounceForce));
            Activated?.Invoke(); return true;
        }
        private System.Collections.IEnumerator CompressedLaunch(PlayerMovement player)
        {
            Vector2 contact = player.Body.position;
            yield return new WaitForSeconds(.12f);
            // Do not launch a player who died, walked off, or began another interaction during compression.
            if (player != null && player.enabled && player.GetComponent<Health>().Current>0&& player.GetComponent<PlayerInputReader>().GameplayEnabled && !player.ExternalControl && Vector2.Distance(player.Body.position, contact) < 1.2f)
            { player.Launch(new Vector2(launch.x, superBounceForce)); player.GetComponent<PlayerVisualJuice>()?.Burst(true); }
        }
        public void Hit(int damage)
        {
            if (used || Time.timeScale <= 0) return;
            if (kind == MidgardObject.Breakable)
            {
                if (initialHits < 0) initialHits = Mathf.Max(1, hits);
                if (--hits <= 0)
                {
                    used = true;
                    Broken?.Invoke();
                    gameObject.SetActive(false);
                }
                else
                {
                    var sr = GetComponentInChildren<SpriteRenderer>();
                    if (sr != null) sr.color = new Color(1, .6f, .25f);
                    Damaged?.Invoke(hits);
                }
            }
            if (kind == MidgardObject.Merchant && Time.time >= nextUse)
            {
                nextUse = Time.time + 1;
                if (run != null) run.GetComponent<MidgardMerchant>()?.Open();
            }
        }
        private void Consume() { used = true; gameObject.SetActive(false); }
        public void ResetPickup()
        {
            if (initialHits > 0) hits = initialHits;
            used = false;
            gameObject.SetActive(true);
            ResetOccurred?.Invoke();
        }
    }
}
