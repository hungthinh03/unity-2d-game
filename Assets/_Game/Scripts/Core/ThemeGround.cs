using System.Collections.Generic;
using UnityEngine;

namespace NordicPlatformer.Core
{
    // The snow map bakes the floor into its panorama. Trace the walkable edge so
    // swapping the panorama also preserves every slope and landing position.
    internal sealed class ThemeGround
    {
        private readonly List<(SpriteRenderer renderer, Color color)> originals = new List<(SpriteRenderer, Color)>();
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<int> indices = new List<int>();
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly GameObject node;
        private float opacity = -1;

        public ThemeGround(ThemeData theme)
        {
            var snow = GameObject.Find("SnowContinuousGround");
            if (snow && snow.TryGetComponent<PolygonCollider2D>(out var polygon))
            {
                var path = polygon.points;
                // Last two points close the underside of the terrain.
                for (int i = 1; i < path.Length - 2; i++)
                    AddSpan(snow.transform.TransformPoint(path[i - 1] + polygon.offset),
                            snow.transform.TransformPoint(path[i] + polygon.offset));
            }
            if (theme.coverPlatforms)
            {
                foreach (var sr in Object.FindObjectsByType<SpriteRenderer>())
                {
                    if (!sr.name.StartsWith("CampaignPaintedGround_") || !sr.transform.parent) continue;
                    var floor = sr.transform.parent.GetComponentInChildren<BoxCollider2D>();
                    if (!floor || floor.isTrigger || floor.attachedRigidbody) continue;
                    var box = floor.bounds;
                    AddSpan(new Vector2(box.min.x, box.max.y), box.max);
                    originals.Add((sr, sr.color));
                }
            }
            if (vertices.Count == 0) return;
            node = new GameObject("Đường tuyết");
            mesh = new Mesh { name = "Woody snow surface" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            material = new Material(theme.snowGround);
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 2;
        }

        private void AddSpan(Vector2 left, Vector2 right)
        {
            int start = vertices.Count;
            // The painted snow line is 17% below the transparent top margin.
            foreach (var point in new[] { left, right })
            {
                vertices.Add(point + Vector2.up * .88f);
                vertices.Add(point - Vector2.up * 4.32f);
                uv.Add(new Vector2(point.x / 15.6f, 1));
                uv.Add(new Vector2(point.x / 15.6f, 0));
            }
            indices.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
        }

        public void SetOpacity(float alpha)
        {
            if (!material || Mathf.Approximately(alpha, opacity)) return;
            opacity = alpha;
            material.color = new Color(1, 1, 1, alpha);
            foreach (var (renderer, color) in originals)
            {
                if (!renderer) continue;
                var faded = color;
                faded.a *= 1 - alpha;
                renderer.color = faded;
            }
        }

        public void Remove()
        {
            foreach (var (renderer, color) in originals)
                if (renderer) renderer.color = color;
            if (node) node.SetActive(false);
            Object.Destroy(node);
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
