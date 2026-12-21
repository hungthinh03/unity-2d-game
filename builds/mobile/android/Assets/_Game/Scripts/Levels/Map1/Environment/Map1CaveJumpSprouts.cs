using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    public sealed class Map1CaveJumpSprouts : MonoBehaviour
    {
        [SerializeField] PlayerMovement player;
        [SerializeField] Collider2D[] surfaces;
        [SerializeField] SpriteRenderer[] sprouts;
        [SerializeField] Sprite[] frames;

        const float Lifetime = 1.75f;
        const float OpenHeight = 1.36f;
        // RedSpring_00 occupies 194 painted pixels inside its 256-pixel animation cell.
        const float RuneIdleHeightPixels = 194f;
        static readonly Color CapTint = new Color(1f, .62f, .27f);
        readonly RaycastHit2D[] contacts = new RaycastHit2D[8];
        CapsuleCollider2D capsule;
        ContactFilter2D floorFilter;
        float[] ages;
        float openScale;
        int next;

        public void Configure(PlayerMovement hero, Collider2D[] floors, SpriteRenderer[] pool, Sprite[] art)
        {
            player = hero;
            surfaces = floors;
            sprouts = pool;
            frames = art;
        }

        void OnEnable()
        {
            if (!player || sprouts == null || sprouts.Length == 0 || frames == null || frames.Length < 3) return;
            capsule = player.GetComponent<CapsuleCollider2D>();
            floorFilter = new ContactFilter2D { useLayerMask = true, layerMask = player.GroundMask, useTriggers = false };
            float idleHeight = frames.Length == 8 ? RuneIdleHeightPixels / frames[0].pixelsPerUnit : frames[0].bounds.size.y;
            openScale = OpenHeight / idleHeight;
            ages = new float[sprouts.Length];
            player.Jumped += OnJump;
        }

        void OnDisable()
        {
            if (player) player.Jumped -= OnJump;
            if (sprouts != null)
                foreach (var sprout in sprouts)
                    if (sprout) sprout.sprite = null;
        }

        void OnJump()
        {
            if (Time.timeScale <= 0 || player.WallJumping || player.ExternalControl) return;
            var bounds = capsule.bounds;
            Vector2 feet = new Vector2(bounds.center.x, bounds.min.y);
            int count = Physics2D.Raycast(feet + Vector2.up * .10f, Vector2.down, floorFilter, contacts, .23f);
            for (int i = 0; i < count; i++)
            {
                var hit = contacts[i];
                if (hit.normal.y < .65f || System.Array.IndexOf(surfaces, hit.collider) < 0) continue;
                // Each atlas frame has a bottom-centre pivot, at the base of the stalk.
                sprouts[next].transform.position = hit.point;
                ages[next] = 0f;
                Pose(sprouts[next], 0f);
                next = (next + 1) % sprouts.Length;
                return;
            }
        }

        void Update()
        {
            if (ages == null || Time.deltaTime == 0) return;
            for (int i = 0; i < sprouts.Length; i++)
            {
                if (!sprouts[i].sprite) continue;
                ages[i] += Time.deltaTime;
                if (ages[i] >= Lifetime) sprouts[i].sprite = null;
                else Pose(sprouts[i], ages[i]);
            }
        }

        void Pose(SpriteRenderer sprout, float age)
        {
            // Start compressed, open on take-off, then leave a small cap for the next jump.
            bool useRedSheet = frames.Length == 8;
            int frame = useRedSheet ? BounceFeedback2D.SheetFrame(age, false) : age < .065f ? 1 : age < .19f ? 2 : 0;
            float grow = Mathf.SmoothStep(.28f, 1f, age / .10f);
            float settle = Mathf.SmoothStep(1f, .57f, (age - .21f) / .24f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, (age - 1.12f) / (Lifetime - 1.12f));
            sprout.sprite = frames[frame];
            sprout.transform.localScale = Vector3.one * (openScale * grow * settle);
            Color tint = useRedSheet ? Color.white : CapTint;
            tint.a = fade;
            sprout.color = tint;
        }
    }
}
