using System.Collections;
using System.Collections.Generic;
using NordicPlatformer.Player;
using NordicPlatformer.World.Map1;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NordicPlatformer.Core
{
    // Keep seasonal scenery behind all playable surfaces and the original near props.
    [DefaultExecutionOrder(500)]
    public sealed class ThemeScenery : MonoBehaviour
    {
        private Camera view;
        private Color originalSky;
        private Light2D sunlight;
        private bool createdLight;
        private Color originalLight;
        private Map1AtmosphereTransition cave;
        private SpriteRenderer hero;
        private ThemeData requested;
        private ThemeData active;
        private Background current, incoming;
        private Coroutine transition;
        private float progress;

        private void Awake()
        {
            view = GetComponent<Camera>();
            originalSky = view.backgroundColor;
            foreach (var light2D in FindObjectsByType<Light2D>())
            {
                if (light2D.lightType != Light2D.LightType.Global || light2D.gameObject.scene != gameObject.scene) continue;
                sunlight = light2D;
                originalLight = sunlight.color;
                break;
            }
            cave = FindAnyObjectByType<Map1AtmosphereTransition>();
            var driver = FindAnyObjectByType<PlayerAnimationDriver>();
            if (driver != null && driver.Animator != null) hero = driver.Animator.GetComponent<SpriteRenderer>();
        }

        public void Show(ThemeData theme, bool animate)
        {
            requested = theme;
            if (!animate)
            {
                active = theme;
                current = Create(theme, -500);
                Lighting(theme, theme, 1);
            }
            else if (transition == null && active != requested)
                transition = StartCoroutine(Blend());
        }

        private Background Create(ThemeData data, int order)
        {
            return data.sky == null ? null : new Background(data, view, hero, order);
        }

        private IEnumerator Blend()
        {
            // Coalesce bursts into the latest selection without snapping a partially faded layer.
            while (active != requested)
            {
                var next = requested;
                incoming = Create(next, -490);
                for (float elapsed = 0; elapsed < 1.5f; elapsed += Time.unscaledDeltaTime)
                {
                    progress = Mathf.SmoothStep(0, 1, elapsed / 1.5f);
                    Lighting(active, next, progress);
                    yield return null;
                }
                Lighting(active, next, 1);
                current?.Remove();
                current = incoming;
                current?.MoveToBack();
                incoming = null;
                active = next;
                progress = 0;
            }
            transition = null;
        }

        private void Lighting(ThemeData a, ThemeData b, float fraction)
        {
            if (!sunlight && (a.sky || b.sky))
            {
                var node = new GameObject("Woody Global Light");
                node.transform.SetParent(transform, false);
                sunlight = node.AddComponent<Light2D>();
                sunlight.lightType = Light2D.LightType.Global;
                createdLight = true;
                originalLight = Color.white;
            }
            if (createdLight && sunlight) sunlight.enabled = b.sky || fraction < 1;
            view.backgroundColor = Color.Lerp(a.sky ? a.skyColor : originalSky, b.sky ? b.skyColor : originalSky, fraction);
            if (sunlight) sunlight.color = originalLight * Color.Lerp(a.lightColor, b.lightColor, fraction);
        }

        private void LateUpdate()
        {
            float outside = cave ? 1 - cave.Blend : 1;
            current?.Draw(incoming == null ? 1 - progress : 1, outside, 1 - progress);
            incoming?.Draw(progress, outside, progress);
        }

        private void OnDestroy()
        {
            current?.Remove();
            incoming?.Remove();
        }

        private sealed class Background
        {
            private readonly Camera camera;
            private readonly SpriteRenderer player;
            private readonly Transform root;
            private readonly List<Strip> strips = new List<Strip>();
            private readonly SpriteRenderer hat;
            private readonly Dictionary<Sprite, ThemeData.HatAnchor> anchors;
            private readonly Vector2 brim;
            private readonly ParticleSystem flakes;
            private readonly ThemeGround ground;

            public Background(ThemeData data, Camera view, SpriteRenderer hero, int order)
            {
                camera = view;
                player = hero;
                root = new GameObject(data.name).transform;
                root.SetParent(view.transform, false);
                root.localPosition = new Vector3(0, 0, 10);
                strips.Add(new Strip(root, data.sky, order, 1.005f, .018f, fitScreen: !data.mountains));
                if (data.mountains) strips.Add(new Strip(root, data.mountains, order + 1, .90f, .075f));
                if (data.village) strips.Add(new Strip(root, data.village, order + 2, .74f, .17f));
                if (data.decoratedTree) strips.Add(new Strip(root, data.decoratedTree, order + 3, .68f, .32f, true));
                if (data.snowGround) ground = new ThemeGround(data);
                if (data.hat && hero)
                {
                    hat = new GameObject("Mũ Noel").AddComponent<SpriteRenderer>();
                    hat.transform.SetParent(hero.transform, false);
                    hat.sprite = data.hat;
                    hat.transform.localScale = Vector3.one * (data.hatWidth / data.hat.bounds.size.x);
                    brim = (Vector2.Scale(data.hat.rect.size, data.brim) - data.hat.pivot)
                           * (hat.transform.localScale.x / data.hat.pixelsPerUnit);
                    anchors = new Dictionary<Sprite, ThemeData.HatAnchor>();
                    foreach (var anchor in data.hatAnchors)
                        if (anchor.frame) anchors[anchor.frame] = anchor;
                    hat.sortingLayerID = hero.sortingLayerID;
                    hat.sortingOrder = hero.sortingOrder + 1;
                }
                if (data.particleMaterial)
                {
                    flakes = MakeParticles(root, data.particleMaterial, data.particleColor);
                }
            }

            private static ParticleSystem MakeParticles(Transform parent, Material material, Color tint)
            {
                var node = new GameObject("Tuyết rơi");
                node.transform.SetParent(parent, false);
                var particles = node.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particles.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startSpeed = 0;
                main.startColor = tint;
                main.startLifetime = 8;
                main.startSize = new ParticleSystem.MinMaxCurve(.0025f, .008f);
                main.prewarm = true;
                main.maxParticles = 260;
                var shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(4.5f, .02f, .01f);
                var velocity = particles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.x = new ParticleSystem.MinMaxCurve(-.04f, .03f);
                velocity.y = new ParticleSystem.MinMaxCurve(-.24f, -.14f);
                velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                var emission = particles.emission;
                emission.rateOverTime = 30;
                var renderer = particles.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.sortingLayerName = "FX";
                particles.Play();
                return particles;
            }

            public void Draw(float alpha, float outside, float effects)
            {
                float height = camera.orthographicSize * 2;
                float width = height * camera.aspect;
                float offset = camera.transform.position.x;
                ground?.SetOpacity(effects);
                foreach (var strip in strips) strip.Draw(width, height, offset, alpha * outside);
                if (hat && player)
                {
                    UpdateHat(effects);
                }
                if (flakes)
                {
                    flakes.transform.localScale = Vector3.one * height;
                    flakes.transform.localPosition = Vector3.up * (.53f * height);
                    var lifetime = flakes.colorOverLifetime;
                    lifetime.enabled = true;
                    lifetime.color = new Color(1, 1, 1, outside * effects);
                }
            }

            private void UpdateHat(float opacity)
            {
                var frame = player.sprite;
                hat.enabled = player.enabled && frame;
                if (!hat.enabled) return;
                if (!anchors.TryGetValue(frame, out var anchor))
                    anchor.crown = new Vector2(.62f, .91f);

                // Both attachment points use sprite-local coordinates. SpriteRenderer
                // flips the drawing around its pivot without flipping child transforms.
                var crown = (Vector2.Scale(frame.rect.size, anchor.crown) - frame.pivot) / frame.pixelsPerUnit;
                hat.flipX = player.flipX == anchor.facesLeft;
                hat.flipY = player.flipY;
                float x = (player.flipX ? -crown.x : crown.x) - (hat.flipX ? -brim.x : brim.x);
                float y = crown.y - brim.y;
                hat.transform.localPosition = new Vector3(x, player.flipY ? -y : y, 0);
                hat.color = new Color(1, 1, 1, player.color.a * opacity);
            }

            public void MoveToBack()
            {
                foreach (var strip in strips) strip.MoveToBack();
            }

            public void Remove()
            {
                ground?.Remove();
                if (hat)
                {
                    hat.enabled = false;
                    Object.Destroy(hat.gameObject);
                }
                if (root)
                {
                    root.gameObject.SetActive(false);
                    Object.Destroy(root.gameObject);
                }
            }
        }

        private sealed class Strip
        {
            private readonly SpriteRenderer[] tiles = new SpriteRenderer[3];
            private readonly float heightRatio, speed;
            private readonly bool tree;
            private readonly bool fitScreen;
            private readonly Vector2 dimensions;

            public Strip(Transform parent, Sprite sprite, int order, float ratio, float parallax, bool decoration = false, bool fitScreen = false)
            {
                heightRatio = ratio;
                speed = parallax;
                tree = decoration;
                this.fitScreen = fitScreen;
                dimensions = sprite.bounds.size;
                for (int i = 0; i < tiles.Length; i++)
                {
                    var renderer = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
                    renderer.transform.SetParent(parent, false);
                    renderer.sprite = sprite;
                    renderer.sortingLayerName = "BG_Near";
                    renderer.sortingOrder = order;
                    tiles[i] = renderer;
                }
            }

            public void Draw(float width, float height, float cameraX, float alpha)
            {
                float h = heightRatio * height;
                float w = h * dimensions.x / dimensions.y;
                float step = tree ? width * .87f : fitScreen ? width * 1.04f : Mathf.Max(width, w);
                float distance = cameraX * speed + (tree ? width * .33f : 0);
                int center = Mathf.RoundToInt(distance / step);
                for (int i = 0; i < tiles.Length; i++)
                {
                    var tile = tiles[i];
                    int index = center + i - 1;
                    tile.flipX = (index & 1) != 0;
                    tile.color = new Color(1, 1, 1, alpha);
                    tile.transform.localScale = new Vector3((tree ? w : step + .006f) / dimensions.x, h / dimensions.y, 1);
                    tile.transform.localPosition = new Vector3(index * step - distance, (h - height) * .5f, 0);
                }
            }

            public void MoveToBack()
            {
                foreach (var tile in tiles) tile.sortingOrder -= 10;
            }
        }
    }
}
