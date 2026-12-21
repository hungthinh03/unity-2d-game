using NordicPlatformer.UI;
using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    // Sample after the tide, interpolated decks and camera have updated.
    [DefaultExecutionOrder(300)]
    public sealed class Map1BayEffects : MonoBehaviour
    {
        public SpriteRenderer[] bands, subjects;
        public Vector4[] piles;
        public Material surface, reflection;
        public GameObject airPockets;
        public MidgardPresentation presentation;

        static readonly int SurfaceY = Shader.PropertyToID("_SurfaceY");
        Material[] original;
        MaterialPropertyBlock block;
        SpriteRenderer[] mirrors, supportingBands;
        bool reduced;

        public static float Crest(SpriteRenderer band) =>
            band.bounds.max.y - band.bounds.size.y * (39f / 670f);

        void Awake()
        {
            reduced = PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1;
            if (reduced) return;
            block = new MaterialPropertyBlock();
            original = System.Array.ConvertAll(bands, band => band.sharedMaterial);
            mirrors = new SpriteRenderer[subjects.Length];
            supportingBands = new SpriteRenderer[subjects.Length];
            for (int i = 0; i < subjects.Length; i++)
            {
                var source = subjects[i];
                float x = source.bounds.center.x;
                supportingBands[i] = System.Array.Find(bands, band => x >= band.bounds.min.x && x <= band.bounds.max.x);
                var node = new GameObject(source.name + " reflection");
                node.transform.SetParent(transform, false);
                var mirror = node.AddComponent<SpriteRenderer>();
                mirror.sprite = source.sprite;
                mirror.sharedMaterial = reflection;
                mirror.enabled = false;
                mirrors[i] = mirror;
            }
        }

        void OnEnable()
        {
            airPockets.SetActive(!reduced);
            if (reduced) return;
            foreach (var band in bands)
            {
                band.sharedMaterial = surface;
                band.GetPropertyBlock(block);
                if (piles.Length > 0) block.SetVectorArray("_Piles", piles);
                block.SetInteger("_PileCount", piles.Length);
                block.SetFloat(SurfaceY, Crest(band));
                band.SetPropertyBlock(block);
            }
        }

        void LateUpdate()
        {
            if (reduced) return;
            bool painted = !presentation || !presentation.Greybox;
            if (airPockets.activeSelf != painted) airPockets.SetActive(painted);
            foreach (var band in bands)
                if (band.isVisible) SetCrest(band, Crest(band));

            for (int i = 0; i < mirrors.Length; i++)
            {
                var band = supportingBands[i];
                var source = subjects[i];
                var mirror = mirrors[i];
                mirror.enabled = painted && band && band.isVisible && band.enabled && !band.forceRenderingOff &&
                    source.enabled && !source.forceRenderingOff && source.gameObject.activeInHierarchy;
                if (!mirror.enabled) continue;
                float y = Crest(band);
                var t = source.transform;
                var p = t.position;
                p.y = 2*y - p.y;
                mirror.transform.SetPositionAndRotation(p, Quaternion.Euler(0, 0, -t.eulerAngles.z));
                var scale = t.lossyScale;
                mirror.transform.localScale = new Vector3(scale.x, -scale.y, 1);
                mirror.flipX = source.flipX;
                mirror.flipY = source.flipY;
                mirror.color = source.color;
                mirror.sortingLayerID = band.sortingLayerID;
                mirror.sortingOrder = band.sortingOrder + 1;
                SetCrest(mirror, y);
            }
        }

        void SetCrest(SpriteRenderer visual, float y)
        {
            visual.GetPropertyBlock(block);
            block.SetFloat(SurfaceY, y);
            visual.SetPropertyBlock(block);
        }

        void OnDisable()
        {
            if (airPockets) airPockets.SetActive(false);
            if (original == null) return;
            for (int i = 0; i < bands.Length; i++)
                if (bands[i]) bands[i].sharedMaterial = original[i];
            foreach (var mirror in mirrors) if (mirror) mirror.enabled = false;
        }
    }
}
