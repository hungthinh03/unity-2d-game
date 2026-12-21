using UnityEngine;
namespace NordicPlatformer.World.Map1
{
    public sealed class BounceFeedback2D : MonoBehaviour
    {
        public SpriteRenderer visual;
        public Sprite idleSprite, compressedSprite, reboundSprite;
        [SerializeField] Sprite[] sheetFrames;
        Vector3 rest;
        float start = float.NegativeInfinity;
        bool strong;

        public void ConfigureSheet(SpriteRenderer renderer, Sprite[] frames)
        {
            if (frames == null || frames.Length != 8)
                throw new System.ArgumentException("Expected eight spring animation frames.", nameof(frames));
            visual = renderer;
            sheetFrames = frames;
            idleSprite = frames[0];
            compressedSprite = frames[3];
            reboundSprite = frames[5];
            visual.sprite = idleSprite;
            rest = visual.transform.localScale;
        }

        void Awake()
        {
            if (visual) rest = visual.transform.localScale;
        }

        public void Play(bool super)
        {
            strong = super;
            start = Time.time;
            if (visual && sheetFrames != null && sheetFrames.Length == 8) visual.sprite = sheetFrames[1];
        }

        internal static int SheetFrame(float elapsed, bool strongBounce)
        {
            // A diving player stays on the cap for .12 s before the launch.
            float pressStep = strongBounce ? .04f : .025f;
            float pressDuration = 3f * pressStep;
            if (elapsed < pressDuration) return 1 + Mathf.Min(2, (int)(elapsed / pressStep));
            float release = elapsed - pressDuration;
            if (release >= .18f) return 0;
            return 4 + Mathf.Min(3, (int)(release / .045f));
        }

        void Update()
        {
            if (!visual || !idleSprite) return;
            float t = Time.time - start;
            if (sheetFrames != null && sheetFrames.Length == 8)
            {
                // The equal-sized cells share one foot pivot and already contain the deformation.
                visual.sprite = sheetFrames[SheetFrame(t, strong)];
                return;
            }
            // Stretch affects the visual only; the bounce collider is stable.
            Vector2 factor=Vector2.one;
            if(t<.12f){factor=strong?new Vector2(1.25f,.55f):new Vector2(1,.8f);visual.sprite=compressedSprite!=null?compressedSprite:idleSprite;}
            else if(t<.26f){factor=Vector2.Lerp(new Vector2(.92f,1.16f),Vector2.one,(t-.12f)/.14f);visual.sprite=reboundSprite!=null?reboundSprite:idleSprite;}
            else visual.sprite=idleSprite;
            var current=visual.sprite.bounds.size;var original=idleSprite.bounds.size;
            visual.transform.localScale=new Vector3(rest.x*factor.x*original.x/current.x,rest.y*factor.y*original.y/current.y,rest.z);
        }
        void OnDisable()
        {
            if (!Application.isPlaying) return;
            if (visual && idleSprite)
            {
                if (rest != Vector3.zero) visual.transform.localScale = rest;
                visual.sprite = idleSprite;
            }
            start = float.NegativeInfinity;
        }
    }
}
