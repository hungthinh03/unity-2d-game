using System;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>Layered title art with independently timed idle animations and rhythmic golden stone runes.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RawImage))]
    public sealed class TitleScreenMotion : MonoBehaviour
    {
        [SerializeField] private Texture2D stillArtwork;
        [SerializeField] private Texture2D cleanBackground;
        [SerializeField] private Texture2D[] atlases;
        [SerializeField] private TextAsset motionData;
        [SerializeField] private Texture2D stoneRunesAtlas;
        [SerializeField] private Material stoneRuneMaterial;
        [SerializeField] private Texture2D streamWaterAtlas;
        [SerializeField] private Texture2D riverFlowAtlas;
        [SerializeField] private bool animate = true;

        [Serializable] private sealed class Frame { public int x, y, width, height; }
        [Serializable] private sealed class Atlas { public string file; public int width, height; public Frame[] frames; }
        [Serializable] private sealed class Key { public int frame; public float duration; }
        [Serializable] private sealed class Layer
        {
            public string name;
            public int atlas;
            public float x, y, height, opacity, phase, breath, breathPeriod, sway;
            public bool flip, blend, followHero;
            public Key[] keys;
        }
        [Serializable] private sealed class Manifest { public int width, height; public Atlas[] atlases; public Layer[] layers; }
        private sealed class Track
        {
            public Layer definition;
            public RawImage image, next;
            public float duration;
        }
        private sealed class StoneRuneTrack
        {
            public RawImage image;
            public float period;
            public float phase;
        }

        private readonly struct StoneSpec
        {
            public readonly string name;
            public readonly float x0, y0, w, h;
            public readonly float ax, ay, aw, ah;
            public readonly float period, phase;
            public StoneSpec(string n, float x0, float y0, float w, float h, float ax, float ay, float aw, float ah, float period, float phase)
            {
                name = n; this.x0 = x0; this.y0 = y0; this.w = w; this.h = h;
                this.ax = ax; this.ay = ay; this.aw = aw; this.ah = ah;
                this.period = period; this.phase = phase;
            }
        }

        private static readonly StoneSpec[] StoneSpecs =
        {
            new StoneSpec("StoneRune_LeftBoulder",   152f, 468f, 80f, 134f,  98f,   8f, 143f, 240f, 3.6f, 0.00f),
            new StoneSpec("StoneRune_OwlBackPillar", 174f, 342f, 80f, 144f, 443f,   8f, 133f, 240f, 3.6f, 0.55f),
            new StoneSpec("StoneRune_TallObelisk",   312f, 250f, 96f, 318f, 814f,   8f,  72f, 240f, 3.6f, 1.10f),
            new StoneSpec("StoneRune_MidPillar",     608f, 445f, 88f, 147f,  98f, 264f, 144f, 240f, 3.6f, 1.65f),
            new StoneSpec("StoneRune_CampfireRock",  764f, 648f, 40f,  62f, 772f, 264f, 155f, 240f, 3.6f, 2.20f),
            new StoneSpec("StoneRune_LakeMonolith",  918f, 515f, 86f, 155f, 443f, 264f, 133f, 240f, 3.6f, 2.75f),
        };

        private Manifest manifest;
        private Track[] tracks;
        private StoneRuneTrack[] stoneRunes;
        private RawImage streamWaterImage;
        private RawImage streamWaterNextImage;
        private RawImage riverFlowImage;
        private RawImage riverFlowNextImage;
        private RectTransform stage;
        private RawImage background;
        private TitleScreenWeather weather;
        private TitleScreenWind wind;
        private double started;
        private static readonly float[] MugHeightOffsets = { 0, 0, 0, -40, -64, -4 };

        public int StoneRuneCount => stoneRunes != null ? stoneRunes.Length : 0;
        public bool HasStreamWaterLayer => streamWaterImage != null;
        public bool HasRiverFlowLayer => riverFlowImage != null;
        public Rect StreamWaterUvRect => streamWaterImage != null ? streamWaterImage.uvRect : default;

        public void Configure(Texture2D still, Texture2D clean, Texture2D[] sheets, TextAsset data)
        {
            stillArtwork = still;
            cleanBackground = clean;
            atlases = sheets;
            motionData = data;
        }

        public void ConfigureStoneRunes(Texture2D atlas, Material mat)
        {
            stoneRunesAtlas = atlas;
            stoneRuneMaterial = mat;
        }

        public void ConfigureStreamWater(Texture2D sheet)
        {
            streamWaterAtlas = sheet;
        }

        public void ConfigureRiverFlow(Texture2D sheet)
        {
            riverFlowAtlas = sheet;
        }

        public void SetMotionEnabled(bool enabled)
        {
            animate = enabled;
            if (stage != null) stage.gameObject.SetActive(enabled);
            if (wind != null) wind.enabled = enabled && stage != null;
            if (background != null) background.texture = enabled && stage != null ? cleanBackground : stillArtwork;
        }

        public float GetStoneRuneAlpha(int index)
        {
            if (stoneRunes == null || index < 0 || index >= stoneRunes.Length || stoneRunes[index].image == null) return 0f;
            return stoneRunes[index].image.color.a;
        }

        private void OnEnable()
        {
            background = GetComponent<RawImage>();
            if ((stage == null || tracks == null) && !BuildLayers()) return;
            started = Time.unscaledTimeAsDouble;
            SetMotionEnabled(animate);
            if (animate) Render(0f);
        }

        private bool BuildLayers()
        {
            if (motionData == null || cleanBackground == null || atlases == null) return false;
            try
            {
                manifest = JsonUtility.FromJson<Manifest>(motionData.text);
                if (manifest == null || manifest.width <= 0 || manifest.height <= 0 || manifest.layers == null ||
                    manifest.atlases == null || manifest.atlases.Length != atlases.Length) return false;
                for (int i = 0; i < atlases.Length; i++)
                    if (atlases[i] == null || manifest.atlases[i].frames == null ||
                        atlases[i].width != manifest.atlases[i].width || atlases[i].height != manifest.atlases[i].height)
                        return false;
                foreach (var layer in manifest.layers)
                {
                    if (layer.atlas < 0 || layer.atlas >= atlases.Length || layer.keys == null || layer.keys.Length == 0) return false;
                    foreach (var key in layer.keys)
                        if (key.duration <= 0 || key.frame < 0 || key.frame >= manifest.atlases[layer.atlas].frames.Length) return false;
                }

                // Clear any stale serialized stage child so animated layers are never duplicated
                var existingStage = transform.Find("AnimatedTitleLayers");
                if (existingStage != null)
                {
                    if (Application.isPlaying) Destroy(existingStage.gameObject);
                    else DestroyImmediate(existingStage.gameObject);
                }

                stage = NewRect("AnimatedTitleLayers", transform);
                stage.anchorMin = Vector2.zero; stage.anchorMax = Vector2.one;
                stage.offsetMin = stage.offsetMax = Vector2.zero;

                BuildStoneRunes();
                BuildStreamWater();

                tracks = new Track[manifest.layers.Length];
                for (int i = 0; i < tracks.Length; i++)
                {
                    var layer = manifest.layers[i];
                    var track = new Track { definition = layer, image = NewImage(layer.name, layer.atlas) };
                    if (layer.blend) track.next = NewImage(layer.name + "_Blend", layer.atlas);
                    foreach (var key in layer.keys) track.duration += key.duration;
                    tracks[i] = track;
                }

                var effects = NewRect("Snow_Embers_Lake", stage);
                effects.anchorMin = Vector2.zero; effects.anchorMax = Vector2.one;
                effects.offsetMin = effects.offsetMax = Vector2.zero;
                weather = effects.gameObject.AddComponent<TitleScreenWeather>();
                weather.raycastTarget = false;
                wind = GetComponent<TitleScreenWind>();
                if (wind == null) wind = gameObject.AddComponent<TitleScreenWind>();
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Title animation could not load; using the still artwork. " + error.Message, this);
                if (stage != null) Destroy(stage.gameObject);
                stage = null;
                return false;
            }
        }

        private void BuildStoneRunes()
        {
            if (stoneRunesAtlas == null)
            {
                stoneRunes = Array.Empty<StoneRuneTrack>();
                return;
            }

            stoneRunes = new StoneRuneTrack[StoneSpecs.Length];
            for (int i = 0; i < StoneSpecs.Length; i++)
            {
                var spec = StoneSpecs[i];
                var rect = NewRect(spec.name, stage);
                rect.anchorMin = new Vector2(spec.x0 / manifest.width, 1f - (spec.y0 + spec.h) / manifest.height);
                rect.anchorMax = new Vector2((spec.x0 + spec.w) / manifest.width, 1f - spec.y0 / manifest.height);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                var img = rect.gameObject.AddComponent<RawImage>();
                img.texture = stoneRunesAtlas;
                img.material = stoneRuneMaterial;
                img.uvRect = new Rect(
                    spec.ax / stoneRunesAtlas.width,
                    1f - (spec.ay + spec.ah) / stoneRunesAtlas.height,
                    spec.aw / stoneRunesAtlas.width,
                    spec.ah / stoneRunesAtlas.height);
                img.color = new Color(1f, 0.88f, 0.45f, 0.25f);
                img.raycastTarget = false;

                stoneRunes[i] = new StoneRuneTrack { image = img, period = spec.period, phase = spec.phase };
            }
        }

        private void BuildStreamWater()
        {
            if (riverFlowAtlas != null)
            {
                riverFlowImage = CreateWaterSheetRawImage("RiverFlow", riverFlowAtlas, 988f, 558f, 1548f, 730f);
                riverFlowNextImage = CreateWaterSheetRawImage("RiverFlow_Blend", riverFlowAtlas, 988f, 558f, 1548f, 730f);
            }
            else
            {
                riverFlowImage = null;
                riverFlowNextImage = null;
            }

            if (streamWaterAtlas != null)
            {
                streamWaterImage = CreateWaterSheetRawImage("StreamWater", streamWaterAtlas, 1236f, 718f, 1656f, 922f);
                streamWaterNextImage = CreateWaterSheetRawImage("StreamWater_Blend", streamWaterAtlas, 1236f, 718f, 1656f, 922f);
            }
            else
            {
                streamWaterImage = null;
                streamWaterNextImage = null;
            }
        }

        private RawImage CreateWaterSheetRawImage(string layerName, Texture2D sheet, float x0, float y0, float x1, float y1)
        {
            var rect = NewRect(layerName, stage);
            rect.anchorMin = new Vector2(x0 / manifest.width, 1f - y1 / manifest.height);
            rect.anchorMax = new Vector2(x1 / manifest.width, 1f - y0 / manifest.height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = rect.gameObject.AddComponent<RawImage>();
            img.texture = sheet;
            img.uvRect = new Rect(0f, 0.5f, 0.25f, 0.5f);
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = false;
            return img;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return (RectTransform)child.transform;
        }

        private RawImage NewImage(string name, int atlas)
        {
            var rect = NewRect(name, stage);
            rect.pivot = new Vector2(0.5f, 0f);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = atlases[atlas]; image.raycastTarget = false;
            return image;
        }

        private void Update()
        {
            if (stage != null && tracks != null && animate) Render((float)(Time.unscaledTimeAsDouble - started));
        }

        private static int Sample(Track track, float time, out float elapsed)
        {
            elapsed = Mathf.Repeat(time + track.definition.phase, track.duration);
            for (int i = 0; i < track.definition.keys.Length; i++)
            {
                if (elapsed < track.definition.keys[i].duration) return i;
                elapsed -= track.definition.keys[i].duration;
            }
            elapsed = 0f;
            return 0;
        }

        private void Render(float time)
        {
            if (stoneRunes != null)
            {
                for (int i = 0; i < stoneRunes.Length; i++)
                {
                    var rune = stoneRunes[i];
                    if (rune.image == null) continue;
                    float wave = 0.5f - 0.5f * Mathf.Cos(((time + rune.phase) / Mathf.Max(0.25f, rune.period)) * Mathf.PI * 2f);
                    float glow = Mathf.Lerp(0.18f, 0.92f, wave);
                    rune.image.color = new Color(1f, 0.88f, 0.45f, glow);
                }
            }

            int heroFrame = 0;
            foreach (var track in tracks)
                if (track.definition.name == "Hero") heroFrame = track.definition.keys[Sample(track, time, out _)].frame;

            foreach (var track in tracks)
            {
                var layer = track.definition;
                int index = Sample(track, time, out float elapsed);
                int nextIndex = (index + 1) % layer.keys.Length;
                float blend = 0f;
                if (layer.blend)
                {
                    float fade = Mathf.Min(0.22f, layer.keys[index].duration * 0.65f);
                    blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - layer.keys[index].duration + fade) / fade));
                }
                Draw(track.image, layer, layer.keys[index].frame, layer.opacity * (1f - blend), time, heroFrame);
                if (track.next != null) Draw(track.next, layer, layer.keys[nextIndex].frame, layer.opacity * blend, time, heroFrame);
            }

            if (weather != null) weather.SetTime(time);
            if (wind != null) wind.SetTime(time);
            UpdateStreamWater(time);
        }

        private void UpdateStreamWater(float time)
        {
            UpdateWaterSheetLoop(riverFlowImage, riverFlowNextImage, time, 0.14f, 0.72f);
            UpdateWaterSheetLoop(streamWaterImage, streamWaterNextImage, time, 0.11f, 0.80f);
        }

        private static void UpdateWaterSheetLoop(RawImage primary, RawImage secondary, float time, float frameDuration, float baseOpacity)
        {
            if (primary == null) return;

            const int frameCount = 8;
            float progress = Mathf.Repeat(Mathf.Max(0f, time) / frameDuration, frameCount);
            int frameA = Mathf.FloorToInt(progress) % frameCount;
            int frameB = (frameA + 1) % frameCount;
            float blend = Mathf.SmoothStep(0f, 1f, progress - Mathf.Floor(progress));

            ApplyStreamFrame(primary, frameA, baseOpacity * (1f - blend));
            if (secondary != null) ApplyStreamFrame(secondary, frameB, baseOpacity * blend);
        }

        private static void ApplyStreamFrame(RawImage img, int frameIndex, float alpha)
        {
            int col = frameIndex % 4;
            int rowFromTop = frameIndex / 4;
            img.uvRect = new Rect(col * 0.25f, (1 - rowFromTop) * 0.5f, 0.25f, 0.5f);
            img.color = new Color(1f, 1f, 1f, alpha);
        }

        private void Draw(RawImage image, Layer layer, int frameIndex, float opacity, float time, int heroFrame)
        {
            var atlas = manifest.atlases[layer.atlas];
            var frame = atlas.frames[frameIndex];
            float scale = layer.height / atlas.frames[layer.keys[0].frame].height;
            float breathing = 1f + layer.breath * Mathf.Sin((time + layer.phase) * Mathf.PI * 2f / Mathf.Max(0.1f, layer.breathPeriod));
            float x = layer.x + layer.sway * Mathf.Sin(time * 1.6f);
            float y = layer.y;
            if (layer.followHero) y += MugHeightOffsets[Mathf.Clamp(heroFrame, 0, MugHeightOffsets.Length - 1)];

            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(x / manifest.width, 1f - y / manifest.height);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(
                frame.width * scale * stage.rect.width / manifest.width,
                frame.height * scale * stage.rect.height / manifest.height * breathing);
            rect.localScale = new Vector3(layer.flip ? -1f : 1f, 1f, 1f);
            rect.localRotation = Quaternion.identity;

            image.uvRect = new Rect(
                (float)frame.x / atlas.width,
                1f - (float)(frame.y + frame.height) / atlas.height,
                (float)frame.width / atlas.width,
                (float)frame.height / atlas.height);
            image.color = new Color(1f, 1f, 1f, opacity);
        }

        private void OnDisable()
        {
            if (stage != null) stage.gameObject.SetActive(false);
            if (wind != null) wind.enabled = false;
            if (background != null && stillArtwork != null) background.texture = stillArtwork;
        }
    }
}
