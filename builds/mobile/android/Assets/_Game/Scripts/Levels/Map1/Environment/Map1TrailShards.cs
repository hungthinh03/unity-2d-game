using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    public sealed class Map1TrailShards : MonoBehaviour
    {
        public SpriteRenderer[] pickups;
        public Sprite[] frames;
        int previous = -1;

        void Update()
        {
            if (frames == null || frames.Length == 0 || pickups == null) return;
            int frame = Mathf.FloorToInt(Time.time * 8f) % frames.Length;
            if (frame == previous) return;
            previous = frame;
            foreach (var pickup in pickups)
                if (pickup && pickup.gameObject.activeInHierarchy)
                    pickup.sprite = frames[frame];
        }
    }
}
