using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>One spatial blend for all backdrop systems; checkpoint spawns and reverse travel are deterministic.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class Map1AtmosphereTransition : MonoBehaviour
    {
        public Transform player;
        public Map1AtmosphereZone entrance, exit;
        public SpriteRenderer[] backdrops;
        public SpriteRenderer cave, water;
        public Color daylightMist = new Color(.65f, .81f, .88f, 1);
        public Color caveMist = new Color(.10f, .28f, .31f, 1);
        public float Blend { get; private set; }
        public Color MistColor => Color.Lerp(daylightMist, caveMist, Blend);
        MaterialPropertyBlock block;
        MaterialPropertyBlock[] originals;
        MaterialPropertyBlock waterOriginal;
        Color[] mist;
        float[] saturation, contrast, brightness;

        void OnEnable()
        {
            block = new MaterialPropertyBlock();
            int count = backdrops == null ? 0 : backdrops.Length;
            originals = new MaterialPropertyBlock[count]; mist = new Color[count];
            saturation = new float[count]; contrast = new float[count]; brightness = new float[count];
            for (int i = 0; i < count; i++)
            {
                var sr = backdrops[i]; if (sr == null) continue;
                originals[i] = new MaterialPropertyBlock(); sr.GetPropertyBlock(originals[i]);
                var mat = sr.sharedMaterial;
                mist[i] = mat.GetColor("_MistColor"); saturation[i] = mat.GetFloat("_Saturation");
                contrast[i] = mat.GetFloat("_Contrast"); brightness[i] = mat.GetFloat("_Brightness");
            }
            if (water != null) { waterOriginal = new MaterialPropertyBlock(); water.GetPropertyBlock(waterOriginal); }
            Refresh();
        }

        public float Evaluate(float worldX)
        {
            if (entrance == null || exit == null) return 0;
            return entrance.Progress(worldX) * (1 - exit.Progress(worldX));
        }

        // Sampling also covers respawns/teleports that bypass a physics trigger callback.
        void LateUpdate() => Refresh();
        public void Refresh()
        {
            if (player == null || block == null) return;
            Blend = Evaluate(player.position.x);
            for (int i = 0; i < originals.Length; i++)
            {
                var sr = backdrops[i]; if (sr == null) continue;
                sr.GetPropertyBlock(block);
                block.SetFloat("_ZoneBlend", 0);
                block.SetFloat("_BackdropAlpha", sr == cave ? Blend : 1);
                block.SetFloat("_Saturation", Mathf.Lerp(saturation[i], .65f, Blend));
                block.SetFloat("_Contrast", Mathf.Lerp(contrast[i], .80f, Blend));
                block.SetFloat("_Brightness", Mathf.Lerp(brightness[i], -.07f, Blend));
                Color haze = Color.Lerp(mist[i], caveMist, Blend); haze.a = Mathf.Lerp(mist[i].a, .24f, Blend);
                block.SetColor("_MistColor", haze);
                sr.SetPropertyBlock(block);
            }
            if (water != null)
            {
                water.GetPropertyBlock(block);
                block.SetFloat("_TransitionEnabled", 1); block.SetFloat("_TransitionDarkness", Blend);
                water.SetPropertyBlock(block);
            }
        }

        void OnDisable()
        {
            if (originals != null)
                for (int i = 0; i < originals.Length; i++)
                    if (backdrops[i] != null) backdrops[i].SetPropertyBlock(originals[i]);
            if (water != null && waterOriginal != null) water.SetPropertyBlock(waterOriginal);
        }
    }
}
