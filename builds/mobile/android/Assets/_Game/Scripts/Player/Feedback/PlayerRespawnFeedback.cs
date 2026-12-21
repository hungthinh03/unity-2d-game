using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(RespawnController))]
    public sealed class PlayerRespawnFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer effect;
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(.2f)] private float duration = .45f;
        [SerializeField, Range(0, 1)] private float opacity = .55f;
        private RespawnController respawn;
        private CapsuleCollider2D capsule;
        private PlayerMovement movement;
        private SpriteRenderer dissolveLayer;
        private Vector3 effectScale;
        private Vector3 burstScale;
        private bool ownsEffect;

        public bool IsPlaying { get; private set; }
        public int PlayCount { get; private set; }
        public int FrameIndex { get; private set; } = -1;
        public float Elapsed { get; private set; }
        public float Duration => duration;
        public SpriteRenderer Effect => effect;

        private void Awake()
        {
            respawn = GetComponent<RespawnController>();
            capsule = GetComponent<CapsuleCollider2D>();
            movement = GetComponent<PlayerMovement>();
            if (effect == null) return;
            effectScale = effect.transform.lossyScale;
            // Reuse one scene-local burst at the destination; never drag it behind the hero.
            ownsEffect = effect.transform.IsChildOf(transform);
            if (ownsEffect) effect.transform.SetParent(null, true);
            // Blend the outgoing ring into drifting sparks instead of popping between poses.
            var dissolve = new GameObject("RespawnDissolve");
            dissolve.transform.SetParent(effect.transform, false);
            dissolveLayer = dissolve.AddComponent<SpriteRenderer>();
            dissolveLayer.sharedMaterial = effect.sharedMaterial;
            dissolveLayer.sortingLayerID = effect.sortingLayerID;
            dissolveLayer.sortingOrder = effect.sortingOrder + 1;
            Hide();
        }

        private void OnEnable() { if (respawn != null) respawn.Respawned += OnRespawned; }
        private void OnDisable() { if (respawn != null) respawn.Respawned -= OnRespawned; Hide(); }
        private void OnDestroy()
        {
            if (ownsEffect && effect != null) Destroy(effect.gameObject);
            else if (dissolveLayer != null) Destroy(dissolveLayer.gameObject);
        }

        private void OnRespawned()
        {
            if (effect == null || frames == null || frames.Length == 0) return;
            var feet = capsule != null
                ? new Vector3(capsule.bounds.center.x, capsule.bounds.min.y + .02f, transform.position.z)
                : transform.position;
            // Spawn points include a little collision clearance. Seat the ring on the
            // nearby support instead of leaving it hovering after the hero settles.
            if (movement != null)
            {
                var support = Physics2D.Raycast(feet + Vector3.up * .06f, Vector2.down, .4f, movement.GroundMask);
                if (support.collider != null && !support.collider.isTrigger && support.normal.y > .5f)
                    feet.y = support.point.y + .02f;
            }
            effect.transform.SetPositionAndRotation(feet, Quaternion.identity);
            effect.flipX = effect.flipY = false;
            // The reference is the last five dissipation frames. Fit their height to the
            // hero rather than uniformly shrinking them into a small ring at his boots.
            int first = Mathf.Max(0, frames.Length - 5);
            // Leave room for the hood and the transparent margin above the wisps.
            float height = capsule != null ? capsule.bounds.max.y - feet.y + .45f : 2.15f;
            burstScale = effectScale;
            burstScale.x *= 1.05f;
            burstScale.y = height / Mathf.Max(.1f, frames[first].bounds.max.y);
            Elapsed = 0;
            IsPlaying = true;
            PlayCount++;
            effect.enabled = true;
            if (dissolveLayer != null) dissolveLayer.enabled = true;
            Render();
        }

        private void Update()
        {
            if (!IsPlaying || Time.timeScale <= 0) return;
            Elapsed += Time.deltaTime;
            if (Elapsed >= duration) Hide();
            else Render();
        }

        private void Render()
        {
            float progress = Mathf.Clamp01(Elapsed / Mathf.Max(.2f, duration));
            int first = Mathf.Max(0, frames.Length - 5);
            float framePosition = progress * (frames.Length - first);
            FrameIndex = Mathf.Min(frames.Length - 1, first + Mathf.FloorToInt(framePosition));
            int nextFrame = Mathf.Min(FrameIndex + 1, frames.Length - 1);
            float blend = nextFrame == FrameIndex || dissolveLayer == null ? 0 :
                Mathf.SmoothStep(0, 1, framePosition - Mathf.Floor(framePosition));
            effect.sprite = frames[FrameIndex];
            float reveal = Mathf.SmoothStep(0, 1, progress / .12f);
            float fade = 1 - Mathf.SmoothStep(0, 1, progress);
            float alpha = opacity * reveal * fade;
            effect.color = new Color(1, 1, 1, alpha * (1 - blend));
            if (dissolveLayer != null)
            {
                dissolveLayer.sprite = frames[nextFrame];
                dissolveLayer.color = new Color(1, 1, 1, alpha * blend);
            }
            float scale = Mathf.Lerp(.96f, 1.04f, Mathf.SmoothStep(0, 1, progress));
            effect.transform.localScale = burstScale * scale;
        }

        private void Hide()
        {
            IsPlaying = false;
            FrameIndex = -1;
            if (dissolveLayer != null) dissolveLayer.enabled = false;
            if (effect != null)
            {
                effect.enabled = false;
                effect.transform.localScale = effectScale;
            }
        }
    }
}
