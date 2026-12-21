using NordicPlatformer.UI;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>Moves a continuous water band in one phase and swings nets about their lashings.</summary>
    public sealed class Map1TideAndWind : MonoBehaviour
    {
        [SerializeField] Transform[] water;
        [SerializeField] SpriteRenderer[] nets, caveLight, sheep, splashes;
        [SerializeField] Sprite[] sheepFrames, splashFrames;
        [SerializeField] Transform gulls, motes;

        Vector3[] waterRest, netRest, netPivot, foamOnTile;
        SpriteRenderer[] foamTiles;
        Quaternion[] netRotation;
        Color[] lightColor;
        Sprite[] sheepRest;
        bool reducedMotion;
        float age;

        public void Configure(Transform[] tiles, SpriteRenderer[] netSprites, SpriteRenderer[] shafts,
            SpriteRenderer[] flock, Sprite[] idle, SpriteRenderer[] foam, Sprite[] spray, Transform sky, Transform cave)
        {
            nets = netSprites; caveLight = shafts; sheep = flock;
            sheepFrames = idle; splashes = foam; splashFrames = spray; gulls = sky; motes = cave;
            SetWaterTiles(tiles);
        }

        public void SetWaterTiles(Transform[] tiles)
        {
            bool running = Application.IsPlaying(gameObject);
            if (running && waterRest != null && water != null && waterRest.Length == water.Length)
                RestoreWater();
            water = tiles;
            waterRest = running ? System.Array.ConvertAll(water, t => t.localPosition) : null;
            BindFoamToWater();
        }

        void RestoreWater()
        {
            for (int i = 0; i < water.Length; i++)
                if (water[i]) water[i].localPosition = waterRest[i];
        }

        void BindFoamToWater()
        {
            var bands = System.Array.ConvertAll(water, t => t.GetComponent<SpriteRenderer>());
            foamTiles = new SpriteRenderer[splashes.Length];
            foamOnTile = new Vector3[splashes.Length];
            for (int i = 0; i < splashes.Length; i++)
            {
                var foam = splashes[i];
                var point = foam.transform.position;
                foreach (var band in bands)
                {
                    var bounds = band.bounds;
                    if (point.x < bounds.min.x || point.x > bounds.max.x) continue;
                    // The painted white crest runs about 39 px below the top of Waterline's 670 px image.
                    // All four splash frames have their pivot at the base of the spray.
                    point.y = bounds.max.y - bounds.size.y * (39f / 670f);
                    foam.transform.position = point;
                    foam.sortingLayerID = band.sortingLayerID;
                    foam.sortingOrder = band.sortingOrder + 1;
                    foamTiles[i] = band;
                    foamOnTile[i] = band.transform.InverseTransformPoint(point);
                    break;
                }
            }
        }

        public void RemoveMissingCaveLights()
        {
            caveLight = System.Array.FindAll(caveLight ?? System.Array.Empty<SpriteRenderer>(), light => light);
        }

        void Awake()
        {
            SetWaterTiles(water);
            nets = System.Array.FindAll(nets, net => net && !net.TryGetComponent<HarborWindProp>(out _));
            netRotation = new Quaternion[nets.Length];
            netRest = new Vector3[nets.Length];
            netPivot = new Vector3[nets.Length];
            for (int i = 0; i < nets.Length; i++)
            {
                var t = nets[i].transform;
                netRest[i] = t.localPosition;
                netRotation[i] = t.localRotation;
                var bounds = nets[i].sprite.bounds;
                netPivot[i] = Vector3.Scale(t.localScale, new Vector3(bounds.center.x, bounds.max.y));
            }
            RemoveMissingCaveLights();
            lightColor = new Color[caveLight.Length];
            for (int i = 0; i < caveLight.Length; i++) lightColor[i] = caveLight[i].color;
            sheepRest = new Sprite[sheep.Length];
            for (int i = 0; i < sheep.Length; i++) sheepRest[i] = sheep[i].sprite;
        }

        void OnEnable()
        {
            reducedMotion = PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1;
            gulls.gameObject.SetActive(!reducedMotion);
            motes.gameObject.SetActive(!reducedMotion);
        }

        void LateUpdate()
        {
            if (reducedMotion || Time.deltaTime == 0) return;
            age += Time.deltaTime;
            AnimateWater(age);
            for (int i = 0; i < nets.Length; i++)
            {
                float gust = Mathf.Sin(age * 1.45f + netRest[i].x * .09f);
                var turn = netRotation[i] * Quaternion.Euler(0, 0, 2.8f * gust);
                // Compensate for the sprite's foot/centre pivot so its tied upper edge stays pinned.
                var pos = netRest[i] + netRotation[i] * netPivot[i] - turn * netPivot[i];
                nets[i].transform.SetLocalPositionAndRotation(pos, turn);
            }
            for (int i = 0; i < caveLight.Length; i++)
            {
                if (!caveLight[i]) continue;
                float value = .94f + .06f * Mathf.Sin(age * .86f + i * 1.6f);
                Color tint = lightColor[i] * value;
                tint.a = lightColor[i].a;
                caveLight[i].color = tint;
            }
            for (int i = 0; i < sheep.Length; i++)
            {
                float step = Mathf.Repeat(age + i * 1.61f, 5.6f + .14f * (i % 3));
                int frame = Mathf.FloorToInt(step * 3) % sheepFrames.Length;
                sheep[i].sprite = step < 1.25f ? sheepFrames[frame] : sheepRest[i];
            }
        }

        void AnimateWater(float time)
        {
            // All adjacent tiles get the same lift, including the extensions around the harbor.
            float lift = .058f * Mathf.Sin(time * 1.36f) + .012f * Mathf.Sin(time * 2.16f);
            for (int i = 0; i < water.Length; i++)
                water[i].localPosition = waterRest[i] + Vector3.up * lift;
            for (int i = 0; i < splashes.Length; i++)
            {
                var foam = splashes[i];
                var tile = foamTiles[i];
                if (!tile || !tile.enabled || !tile.gameObject.activeInHierarchy)
                {
                    foam.sprite = null;
                    continue;
                }
                float beat = Mathf.Repeat(time + i * 1.27f, 3.4f + .31f * (i % 4));
                int frame = Mathf.FloorToInt(beat * 7);
                // An empty sprite also respects the art/greybox switch's ownership of Renderer.enabled.
                foam.sprite = frame < splashFrames.Length ? splashFrames[frame] : null;
                foam.transform.position = tile.transform.TransformPoint(foamOnTile[i]);
            }
        }

        void OnDisable()
        {
            if (waterRest == null) return;
            RestoreWater();
            for (int i = 0; i < nets.Length; i++)
                if (nets[i]) nets[i].transform.SetLocalPositionAndRotation(netRest[i], netRotation[i]);
            for (int i = 0; i < caveLight.Length; i++) if (caveLight[i]) caveLight[i].color = lightColor[i];
            for (int i = 0; i < sheep.Length; i++) if (sheep[i]) sheep[i].sprite = sheepRest[i];
            foreach (var foam in splashes) if (foam) foam.sprite = null;
        }
    }
}
