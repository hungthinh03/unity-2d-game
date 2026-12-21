using NordicPlatformer.World.Midgard;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    public sealed class Map1Flipbook : MonoBehaviour
    {
        public enum Playback { Loop, Bounce, Checkpoint }
        public SpriteRenderer visual;
        public Sprite[] frames;
        public float framesPerSecond = 8;
        public Playback playback;
        public MidgardInteractable spring;
        public Checkpoint checkpoint;
        float clock;
        bool running;
        void OnEnable() { if (spring != null) spring.Activated += Trigger; }
        void OnDisable() { if (spring != null) spring.Activated -= Trigger; }
        public void Trigger() { clock = 0; running = true; }
        void Update()
        {
            if (visual == null || frames == null || frames.Length == 0) return;
            if (playback == Playback.Bounce && !running) { visual.sprite = frames[0]; return; }
            if (playback == Playback.Checkpoint && checkpoint != null && !checkpoint.Activated) { visual.sprite = frames[0]; return; }
            clock += Time.deltaTime;
            int frame = Mathf.FloorToInt(clock * framesPerSecond);
            if (playback == Playback.Bounce && frame >= frames.Length) { running = false; frame = 0; }
            visual.sprite = frames[frame % frames.Length];
        }
    }
}
