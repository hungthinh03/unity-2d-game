using NordicPlatformer.UI;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace NordicPlatformer.World.Map1
{
    [RequireComponent(typeof(SpriteRenderer)), DisallowMultipleComponent]
    public sealed class HarborWindProp : MonoBehaviour
    {
        public enum Fabric { Pennant, RailRope, Net, StartHorn, HarborTent, WarehouseWall }
        public Fabric fabric;
        public Material windMaterial;
        SpriteRenderer visual;
        Sprite original, mesh;
        Material previousMaterial;

        void OnEnable()
        {
            if (!windMaterial || PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1) return;
            visual = GetComponent<SpriteRenderer>();
            if (!visual || !visual.sprite || !visual.sprite.texture) return;

            if (mesh)
            {
                if (visual.sprite == mesh) visual.sprite = original;
                if (Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
                mesh = null;
            }

            original = visual.sprite;
            var pivot = new Vector2(
                original.pivot.x / original.rect.width,
                original.pivot.y / original.rect.height);
            mesh = Sprite.Create(
                original.texture,
                original.rect,
                pivot,
                original.pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            mesh.name = original.name.EndsWith(" (wind)") ? original.name : original.name + " (wind)";

            bool rigShader = fabric == Fabric.StartHorn
                || fabric == Fabric.HarborTent
                || fabric == Fabric.WarehouseWall;
            if (!rigShader)
            {
                BuildSubdividedWindGrid(mesh, original);
            }
            previousMaterial = visual.sharedMaterial;
            visual.sprite = mesh;
            visual.sharedMaterial = windMaterial;
            var props = new MaterialPropertyBlock();
            visual.GetPropertyBlock(props);
            props.SetVector("_WindData", new Vector4((int)fabric, transform.position.x * .31f,
                original.rect.width / original.pixelsPerUnit, original.rect.height / original.pixelsPerUnit));
            visual.SetPropertyBlock(props);
        }

        void OnDisable()
        {
            if (!mesh) return;
            if (visual && visual.sprite == mesh) visual.sprite = original;
            if (visual && visual.sharedMaterial == windMaterial) visual.sharedMaterial = previousMaterial;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
            mesh = null;
        }

        private static void BuildSubdividedWindGrid(Sprite targetMesh, Sprite source)
        {
            const int steps = 12;
            int stride = steps + 1;
            int vertexCount = stride * stride;
            int indexCount = steps * steps * 6;

            float widthUnits = source.rect.width / source.pixelsPerUnit;
            float heightUnits = source.rect.height / source.pixelsPerUnit;
            float pivotXUnits = source.pivot.x / source.pixelsPerUnit;
            float pivotYUnits = source.pivot.y / source.pixelsPerUnit;

            Texture2D tex = source.texture;
            float texW = Mathf.Max(1f, tex.width);
            float texH = Mathf.Max(1f, tex.height);
            float uMin = source.rect.x / texW;
            float vMin = source.rect.y / texH;
            float uSpan = source.rect.width / texW;
            float vSpan = source.rect.height / texH;

            var positions = new NativeArray<Vector3>(vertexCount, Allocator.Temp);
            var uvs = new NativeArray<Vector2>(vertexCount, Allocator.Temp);
            var indices = new NativeArray<ushort>(indexCount, Allocator.Temp);
            try
            {
                for (int y = 0; y <= steps; y++)
                {
                    float fy = y / (float)steps;
                    float posY = fy * heightUnits - pivotYUnits;
                    float uvY = vMin + fy * vSpan;
                    for (int x = 0; x <= steps; x++)
                    {
                        float fx = x / (float)steps;
                        int v = y * stride + x;
                        positions[v] = new Vector3(fx * widthUnits - pivotXUnits, posY, 0f);
                        uvs[v] = new Vector2(uMin + fx * uSpan, uvY);
                    }
                }

                int index = 0;
                for (int y = 0; y < steps; y++)
                {
                    for (int x = 0; x < steps; x++)
                    {
                        int v = y * stride + x;
                        indices[index++] = (ushort)v;
                        indices[index++] = (ushort)(v + stride);
                        indices[index++] = (ushort)(v + 1);
                        indices[index++] = (ushort)(v + 1);
                        indices[index++] = (ushort)(v + stride);
                        indices[index++] = (ushort)(v + stride + 1);
                    }
                }

                targetMesh.SetVertexCount(vertexCount);
                targetMesh.SetVertexAttribute(VertexAttribute.Position, positions);
                targetMesh.SetVertexAttribute(VertexAttribute.TexCoord0, uvs);
                targetMesh.SetIndices(indices);
            }
            finally
            {
                positions.Dispose();
                uvs.Dispose();
                indices.Dispose();
            }
        }
    }
}
