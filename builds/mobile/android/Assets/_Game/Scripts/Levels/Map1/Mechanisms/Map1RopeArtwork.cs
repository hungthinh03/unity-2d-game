using NordicPlatformer.World.Midgard;
using UnityEngine;
#if UNITY_EDITOR
using System.Threading;
using UnityEditor;
#endif

namespace NordicPlatformer.World.Map1
{
    [ExecuteAlways]
    [DefaultExecutionOrder(150)]
    public sealed class Map1RopeArtwork : MonoBehaviour
    {
        public MidgardRope rope;
        public SpriteRenderer braid, knot, anchorMount;

        [Header("Artwork Dimensions")]
        [Tooltip("Scale factor for rope width and hardware components. Default 0.75 (thinner rope).")]
        [Range(0.4f, 1.5f)]
        [SerializeField] private float widthScale = 0.75f;

        public float WidthScale
        {
            get => widthScale;
            set
            {
                widthScale = Mathf.Clamp(value, 0.4f, 1.5f);
                UpdateArtwork();
            }
        }

        private void Awake()
        {
            if (rope == null) rope = GetComponent<MidgardRope>();
        }

#if UNITY_EDITOR
        private int artworkRefreshRequested;

        // OnValidate can run during sprite import, when renderer setters must not send messages.
        private void OnValidate() => Interlocked.Exchange(ref artworkRefreshRequested, 1);

        private void OnEnable()
        {
            Interlocked.Exchange(ref artworkRefreshRequested, 1);
            EditorApplication.update += RefreshValidatedArtwork;
        }

        private void OnDisable() => EditorApplication.update -= RefreshValidatedArtwork;

        private void RefreshValidatedArtwork()
        {
            if (Interlocked.Exchange(ref artworkRefreshRequested, 0) == 0) return;
            if (this != null && isActiveAndEnabled && !Application.IsPlaying(gameObject))
                UpdateArtwork();
        }
#endif

        private void LateUpdate()
        {
#if UNITY_EDITOR
            Interlocked.Exchange(ref artworkRefreshRequested, 0);
#endif
            UpdateArtwork();
        }

        public void UpdateArtwork()
        {
            if (rope == null) rope = GetComponent<MidgardRope>();
            if (rope == null) return;

            Vector2 anchor = rope.transform.position;
            Vector2 direction = new Vector2(Mathf.Sin(rope.angle), -Mathf.Cos(rope.angle));
            Vector2 hand = rope.verticalClimb ? anchor + direction * rope.HangingLength : rope.Hand;
            Vector2 delta = anchor - hand;
            float length = delta.magnitude;

            // Hide the default line and grip in both Edit Mode and Play Mode
            if (rope.line != null && rope.line.enabled) rope.line.enabled = false;
            if (rope.grip != null)
            {
                foreach (var r in rope.grip.GetComponents<Renderer>())
                {
                    if (r.enabled) r.enabled = false;
                }
            }

            // 1. Anchor Mount sits at the top anchor point
            if (anchorMount != null)
            {
                anchorMount.transform.position = anchor;
                anchorMount.transform.rotation = Quaternion.identity;
                anchorMount.transform.localScale = Vector3.one * widthScale;
            }

            // 2. Braid tiles from hand up to anchor
            if (braid != null && braid.sprite != null)
            {
                braid.transform.position = hand;
                braid.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90);
                if (braid.drawMode != SpriteDrawMode.Tiled) braid.drawMode = SpriteDrawMode.Tiled;
                if (braid.tileMode != SpriteTileMode.Continuous) braid.tileMode = SpriteTileMode.Continuous;
                braid.transform.localScale = new Vector3(widthScale, 1f, 1f);

                // Match exact sprite bounds width in world units -> 1.0 tile horizontally (no horizontal repeat/sliver)
                var size = new Vector2(braid.sprite.bounds.size.x, length);
                if (braid.size != size) braid.size = size;
            }

            // 3. Knot hangs from hand along the rope direction
            if (knot != null)
            {
                knot.transform.position = hand;
                knot.transform.localScale = Vector3.one * widthScale;
                if (braid != null)
                {
                    knot.transform.rotation = braid.transform.rotation;
                }
            }
        }
    }
}
