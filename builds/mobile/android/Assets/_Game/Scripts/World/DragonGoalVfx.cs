using NordicPlatformer.Core;
using UnityEngine;

namespace NordicPlatformer.World
{
    [DisallowMultipleComponent]
    public sealed class DragonGoalVfx : MonoBehaviour
    {
        public const float ActivationBeatDuration = GameSession.GoalActivationDuration;
        [SerializeField] private SpriteRenderer dormant, illuminated, energyOrb;
        [SerializeField] private Sprite restPose, flightPose, shardArt;
        [SerializeField] private Sprite[] breathFrames, stretchFrames;
        [SerializeField, Min(2.5f)] private float revealDuration = 3.2f;

        private static readonly int CarvingTime = Shader.PropertyToID("_CarvingTime");
        private static readonly int Ignition = Shader.PropertyToID("_Ignition");
        private static readonly int Mode = Shader.PropertyToID("_Mode");
        private static readonly int Flap = Shader.PropertyToID("_Flap");
        private static readonly int CrackOpen = Shader.PropertyToID("_CrackOpen");
        private static readonly int PieceMask = Shader.PropertyToID("_PieceMask");
        private static readonly Vector2[] ChipVelocities =
        {
            new Vector2(-2.1f, 2.2f), new Vector2(-1.05f, 3.6f),
            new Vector2(.92f, 3.8f), new Vector2(2.15f, 2.65f)
        };
        // Hold the inhale and neutral poses longer than the single closed-eye drawing.
        private static readonly int[] BreathExposure = { 0, 0, 1, 1, 2, 2, 2, 1, 3, 4, 5, 5, 0, 0 };
        private const float ExposureTime = .12f;
        // The orb and the amber change share the completion clock and the same ignition cue.
        private const float OrbBurstStart = ActivationBeatDuration - .06f;
        private const float OrbRiseEnd = OrbBurstStart + .21f;
        private const float FlightEnd = 1.50f;
        // Pose keys follow the 1.2-second reference. Stretch all four phases together.
        private const float ReferenceEnd = 1.20f;
        // Offset from the crown in stone heights. Tangents are stone heights per second.
        private readonly AnimationCurve hookX = new AnimationCurve(
            new Keyframe(.80f, .028f, 0, 0), new Keyframe(.91f, -.018f, -1.9f, -1.9f),
            new Keyframe(1f, -.29f, 0, 0), new Keyframe(1.10f, -.046f, 3.3f, 3.3f),
            new Keyframe(ReferenceEnd, .31f, 3.6f, 3.6f));
        private readonly AnimationCurve hookY = new AnimationCurve(
            new Keyframe(.80f, .40f, 0, 0), new Keyframe(.91f, .105f, -1.8f, -1.8f),
            new Keyframe(1f, 0, -2.3f, -2.3f), new Keyframe(1.10f, -.41f, -2.7f, -2.7f),
            new Keyframe(ReferenceEnd, -.55f, -.52f, -.52f));
        private MaterialPropertyBlock properties;
        private float stoneHeight;
        private Vector3 haloUnitScale;
        private readonly SpriteRenderer[] shards = new SpriteRenderer[7];
        private readonly SpriteRenderer[] stoneChips = new SpriteRenderer[ChipVelocities.Length];
        private Sprite chipSprite;
        private SpriteRenderer perched, flying, halo, orbitTrace;
        private Vector3 crown, perch, orbScale, releaseOrigin, chipOrigin;
        private double startedAt;
        private double idleStartedAt;

        public bool Ready => dormant != null && illuminated != null && energyOrb != null;
        public bool Activated { get; private set; }
        public bool Finished => Activated && Elapsed >= revealDuration;
        public float Elapsed => Activated ? (float)(Time.unscaledTimeAsDouble - startedAt) : 0;
        public float Duration => revealDuration;
        public SpriteRenderer Dormant => dormant;
        public SpriteRenderer Illuminated => illuminated;
        public SpriteRenderer EnergyOrb => energyOrb;

        private void Awake()
        {
            if (!Ready) return;
            properties = new MaterialPropertyBlock();
            var floor = dormant.transform.localPosition;
            stoneHeight = dormant.sprite != null ? dormant.sprite.bounds.max.y * dormant.transform.localScale.y : 3.85f;
            float crownX = dormant.sprite != null ? dormant.sprite.bounds.size.x * dormant.transform.localScale.x * .28f : .35f;
            crown = floor + new Vector3(crownX, stoneHeight, 0);
            perch = crown + Vector3.up * .30f;
            // The dragon perches on the high right tip. The fire emerges through the centre of the face.
            var bounds = dormant.sprite != null ? dormant.sprite.bounds : new Bounds(Vector3.up * 1.925f, new Vector3(1, 3.85f, 0));
            releaseOrigin = floor + Vector3.Scale(dormant.transform.localScale,
                new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, 1f - 76f / 1024f), 0));
            orbScale = energyOrb.transform.localScale;
            dormant.enabled = true;
            illuminated.gameObject.SetActive(false);
            energyOrb.gameObject.SetActive(false);
            Shade(energyOrb, 6);

            perched = Make("PerchedDragon", restPose, 4);
            flying = Make("FlyingDragon", flightPose, 5);
            halo = Make("SpiritGlow", restPose, 3);
            Shade(halo, 4);
            Vector2 haloBounds = restPose != null ? (Vector2)restPose.bounds.size : Vector2.one;
            haloUnitScale = new Vector3(1f / haloBounds.x, 1f / haloBounds.y, 1f);
            orbitTrace = Make("ShardOrbit", restPose, 1);
            orbitTrace.enabled = false;
            for (int i = 0; i < shards.Length; i++)
            {
                shards[i] = Make("OrbitShard" + i, shardArt, 6);
                Shade(shards[i], 3);
                shards[i].enabled = false;
            }
            DrawDragon(0);
            idleStartedAt = Time.timeAsDouble;
        }

        public void Begin() => Begin(Time.unscaledTimeAsDouble);

        public void Begin(double timestamp)
        {
            if (Activated || !Ready) return;
            Activated = true;
            startedAt = timestamp;
            dormant.enabled = false;
            illuminated.gameObject.SetActive(true);
            PrepareStoneChips();
            Draw(Elapsed);
        }

        private void PrepareStoneChips()
        {
            var stone = dormant.sprite;
            if (stone == null) return;
            Vector4 uv = illuminated.sharedMaterial.GetVector("_FractureRect");
            var pixels = new Vector2(stone.texture.width, stone.texture.height);
            var rect = new Rect(Vector2.Scale(new Vector2(uv.x, uv.y), pixels),
                Vector2.Scale(new Vector2(uv.z, uv.w), pixels));
            chipSprite = Sprite.Create(stone.texture, rect, new Vector2(.5f, .5f), stone.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            chipOrigin = transform.InverseTransformPoint(dormant.transform.TransformPoint(
                (rect.center - stone.rect.position - stone.pivot) / stone.pixelsPerUnit));
            for (int i = 0; i < stoneChips.Length; i++)
            {
                var chip = stoneChips[i] = Make("CrownChip" + i, chipSprite, 7);
                var channel = Vector4.zero;
                channel[i] = 1;
                properties.Clear();
                properties.SetFloat(Mode, 7);
                properties.SetVector(PieceMask, channel);
                chip.SetPropertyBlock(properties);
                chip.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (chipSprite == null) return;
            if (Application.isPlaying) Destroy(chipSprite);
            else DestroyImmediate(chipSprite);
        }

        private void Update()
        {
            if (Activated) Draw(Elapsed);
            else if (Ready && perched.isVisible && Time.deltaTime > 0)
                DrawPerched((float)(Time.timeAsDouble - idleStartedAt));
        }

        private void DrawPerched(float t)
        {
            float breath = .5f - .5f * Mathf.Cos(t * 2.8f);
            float breathDuration = BreathExposure.Length * ExposureTime;
            float cycle = Mathf.Repeat(t, 2 * breathDuration + .90f);
            if (cycle < 2 * breathDuration)
            {
                int exposure = Mathf.FloorToInt(cycle / ExposureTime) % BreathExposure.Length;
                SelectPerchedFrame(breathFrames, BreathExposure[exposure]);
            }
            else
            {
                int frame = Mathf.FloorToInt((cycle - 2 * breathDuration) / .15f);
                SelectPerchedFrame(stretchFrames, frame);
            }
            halo.transform.localScale = haloUnitScale * (1.52f + .15f * breath);
            halo.color = new Color(1f, .69f, .36f, .70f + .18f * breath);
        }

        private void SelectPerchedFrame(Sprite[] frames, int index)
        {
            Sprite art = frames != null && frames.Length > 0 ? frames[Mathf.Clamp(index, 0, frames.Length - 1)] : null;
            perched.sprite = art != null ? art : restPose;
        }

        private void Draw(float t)
        {
            if (t < FlightEnd || perched.enabled || flying.enabled || (halo.enabled && !energyOrb.gameObject.activeSelf))
                DrawDragon(t);
            Shade(illuminated, 0, carvingTime: Mathf.Min(t, 1.62f),
                ignition: Ease(t, OrbBurstStart, ActivationBeatDuration + .025f),
                crackOpen: Ease(t, OrbBurstStart - .32f, OrbBurstStart));
            DrawOrb(t);
        }

        private void DrawDragon(float elapsed)
        {
            float t = Mathf.Clamp01(elapsed / FlightEnd) * ReferenceEnd;
            Vector3 pos = perch;
            float angle = 0;
            float bank = 1;
            float wings;
            float beat;
            if (t < .40f)
            {
                // Play two short drawn wing beats with the claws still registered on the crown.
                float progress = Mathf.Clamp01(t / .18f);
                if (t >= .18f) progress = Mathf.Clamp01((t - .18f) / .18f);
                SelectPerchedFrame(stretchFrames, Mathf.FloorToInt(progress * 6));
                wings = beat = 0;
            }
            else if (t < .80f)
            {
                perched.sprite = restPose;
                float lift = Ease(t, .40f, .62f);
                Vector3 peak = crown + stoneHeight * new Vector3(.028f, .40f, 0);
                pos = Vector3.Lerp(perch, peak, lift);
                float bob = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.62f, .80f, t));
                pos += Vector3.up * (stoneHeight * .012f * bob * bob);
                beat = Mathf.Sin((t - .40f) * 42f);
                wings = Ease(t, .40f, .47f) * (.70f + .30f * beat);
                angle = -8f * Mathf.Sin(Mathf.PI * lift);
            }
            else
            {
                pos = crown + stoneHeight * new Vector3(hookX.Evaluate(t), hookY.Evaluate(t), 0);
                // Pitch into the dive, bank around the left edge and lead the exit with the beak.
                angle = 76f * Ease(t, .80f, .90f) - 48f * Ease(t, .90f, .956f)
                    + 62f * Ease(t, .956f, 1f) + 80f * Ease(t, 1f, ReferenceEnd);
                bank = 1f - 2f * Ease(t, .985f, 1.025f);
                beat = Mathf.Sin((t - .80f) * 36f);
                wings = Mathf.Lerp(.70f + .30f * Mathf.Sin(.40f * 42f), 1f, Ease(t, .80f, .86f));
            }

            float alpha = 1f - Ease(t, 1.125f, ReferenceEnd);
            var size = new Vector3(1, bank * (1 + .035f * beat), 1);
            SetPose(perched, pos, size, angle, (1 - wings) * alpha, beat);
            SetPose(flying, pos, size, angle, wings * alpha, beat);
            halo.transform.localPosition = pos;
            halo.transform.localScale = haloUnitScale * (1.52f + .095f * beat);
            SetAlpha(halo, .82f * alpha);
            halo.color = new Color(1f, .69f, .36f, halo.color.a);
        }

        private void DrawOrb(float t)
        {
            if (t < OrbBurstStart) return;
            DrawStoneChips(t - OrbBurstStart);
            if (!energyOrb.gameObject.activeSelf) energyOrb.gameObject.SetActive(true);
            float burst = Ease(t, OrbBurstStart, OrbRiseEnd);
            float hoverAge = Mathf.Max(0,t - OrbRiseEnd);
            float rise = crown.y + .70f - releaseOrigin.y;
            Vector3 center = releaseOrigin + Vector3.up * (rise * burst + .16f * Mathf.Sin(Mathf.PI * burst) + .08f * Mathf.Sin(hoverAge * 3));
            energyOrb.transform.localPosition = center;
            energyOrb.transform.localScale = orbScale * (burst + .35f * Mathf.Sin(Mathf.PI * burst) + .035f * Mathf.Sin(hoverAge * 4));
            energyOrb.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(hoverAge * 2) * 9);
            halo.sortingOrder = energyOrb.sortingOrder - 1;
            halo.transform.localPosition = center;
            halo.transform.localScale = Vector3.one * (2.4f * burst + Mathf.Sin(Mathf.PI * burst));
            SetAlpha(halo, .60f + .36f * Mathf.Sin(Mathf.PI * burst));
            orbitTrace.transform.SetLocalPositionAndRotation(center, Quaternion.Euler(0, 0, 13f));
            Vector2 quad = orbitTrace.sprite != null ? (Vector2)orbitTrace.sprite.bounds.size : Vector2.one;
            orbitTrace.transform.localScale = new Vector3(1.60f / quad.x, .49f / quad.y, 1) * burst;
            float orbitAngle = (t - OrbBurstStart) * 4.4f;
            Shade(orbitTrace, 5, flap: orbitAngle);
            SetAlpha(orbitTrace, .83f * burst);
            for (int i = 0; i < shards.Length; i++)
            {
                var shard = shards[i];
                float phase = i * Mathf.PI * 2 / shards.Length + orbitAngle;
                float depth = Mathf.Sin(phase);
                var orbit = new Vector3(Mathf.Cos(phase) * .72f, depth * .22f, 0);
                orbit.y += orbit.x * .23f;
                shard.transform.localPosition = center + orbit * burst;
                shard.transform.localScale = new Vector3(.55f, .82f, 1) * burst * (1 + depth * .24f);
                shard.transform.localRotation = Quaternion.Euler(0, 0, 40f + phase * Mathf.Rad2Deg);
                shard.sortingOrder = energyOrb.sortingOrder + (depth < 0 ? -1 : 1);
                SetAlpha(shard, burst * (.76f + .24f * depth));
            }
        }

        private void DrawStoneChips(float age)
        {
            if (chipSprite == null || (age >= .63f && !stoneChips[0].enabled)) return;
            float alpha = 1f - Ease(age, .32f, .63f);
            for (int i = 0; i < stoneChips.Length; i++)
            {
                var chip = stoneChips[i];
                Vector3 offset = (Vector3)ChipVelocities[i] * age + Vector3.down * (5.2f * age * age);
                float spin = (i % 2 == 0 ? 1 : -1) * (135 + 32 * i) * age;
                chip.transform.SetLocalPositionAndRotation(chipOrigin + offset, Quaternion.Euler(0, 0, spin));
                chip.transform.localScale = dormant.transform.localScale * Mathf.Lerp(.72f, 1f, alpha);
                SetAlpha(chip, alpha);
            }
        }

        private SpriteRenderer Make(string label, Sprite art, int order)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = art;
            renderer.sharedMaterial = energyOrb.sharedMaterial;
            renderer.sortingLayerID = dormant.sortingLayerID;
            renderer.sortingOrder = dormant.sortingOrder + order;
            return renderer;
        }

        private void SetPose(SpriteRenderer renderer, Vector3 pos, Vector3 size, float angle, float alpha, float beat)
        {
            renderer.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
            renderer.transform.localScale = size;
            SetAlpha(renderer, alpha);
            if (renderer.enabled) Shade(renderer, 2, flap: beat);
        }

        private void Shade(SpriteRenderer renderer, float mode, float flap = 0, float carvingTime = 0, float ignition = 0, float crackOpen = 0)
        {
            if (renderer.sharedMaterial != illuminated.sharedMaterial) renderer.sharedMaterial = illuminated.sharedMaterial;
            properties.Clear();
            properties.SetFloat(Mode, mode);
            properties.SetFloat(CarvingTime, carvingTime);
            properties.SetFloat(Ignition, ignition);
            properties.SetFloat(CrackOpen, crackOpen);
            properties.SetFloat(Flap, flap);
            renderer.SetPropertyBlock(properties);
        }

        private static void SetAlpha(SpriteRenderer renderer, float alpha)
        {
            renderer.enabled = alpha > .001f;
            renderer.color = new Color(1, 1, 1, alpha);
        }

        private static float Ease(float t, float from, float to) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));
    }
}
