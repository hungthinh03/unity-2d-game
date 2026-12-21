using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Map1CartWheelAnimation : MonoBehaviour
    {
        [SerializeField] SpriteRenderer chassis;
        [SerializeField] Sprite[] frames;
        [SerializeField, Min(.01f)] float distancePerFrame = .14f;

        Rigidbody2D body;
        float originX;

        public void Configure(SpriteRenderer chassis, Sprite[] frames, float distancePerFrame)
        {
            if (frames == null || frames.Length != 4)
                throw new System.ArgumentException("Expected four rolling wheel frames.", nameof(frames));
            this.chassis = chassis;
            this.frames = frames;
            this.distancePerFrame = Mathf.Max(.01f, distancePerFrame);
            chassis.sprite = frames[0];
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            originX = body.position.x;
        }

        void LateUpdate()
        {
            if (!chassis || frames == null || frames.Length == 0) return;
            // Reversing the cart retraces the same spokes. Returning to spawn restores pose zero.
            int steps = Mathf.RoundToInt((body.position.x - originX) / distancePerFrame);
            int frame = steps % frames.Length;
            if (frame < 0) frame += frames.Length;
            chassis.sprite = frames[frame];
        }
    }
}
