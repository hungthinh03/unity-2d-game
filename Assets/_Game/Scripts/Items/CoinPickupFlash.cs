using System.Collections.Generic;
using NordicPlatformer.Core;
using UnityEngine;

namespace NordicPlatformer.Items
{
    // Each particle draws a complete pickup. Its world position and lifetime
    // remain independent when the coin is deactivated or another coin is taken.
    public sealed class CoinPickupFlash : MonoBehaviour
    {
        public Sprite pickupFace;
        private ParticleSystem sparks;
        private Material material;

        public static void Emit(GameSession session, Vector3 center, float coinWidth)
        {
            if (!session.TryGetComponent<CoinPickupFlash>(out var flash))
                flash = session.gameObject.AddComponent<CoinPickupFlash>();
            if (flash.sparks == null) return;
            var burst = new ParticleSystem.EmitParams
            {
                position = center,
                startSize = Mathf.Max(.1f, coinWidth) / .36f,
                rotation = Mathf.Sin(center.x * 1.7f + center.y) * 18f
            };
            flash.sparks.Emit(burst, 1);
        }

        private void Awake()
        {
            var shader = Resources.Load<Shader>("RegularCoinFlash");
            if (shader == null) return;
            material = new Material(shader) { name = "Regular Coin Flash" };
            if (pickupFace == null)
                material.SetFloat("_TrailRing", 1f);
            if (pickupFace != null)
            {
                var rect = pickupFace.textureRect;
                var texture = pickupFace.texture;
                material.SetTexture("_PickupFace", texture);
                material.SetVector("_FaceUV", new Vector4(rect.x / texture.width, rect.y / texture.height,
                    rect.width / texture.width, rect.height / texture.height));
            }
            var emitter = new GameObject("Regular Coin Flashes");
            emitter.transform.SetParent(transform, false);
            sparks = emitter.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.startLifetime = .26f;
            main.startSpeed = 0;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = 128;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = sparks.emission;
            emission.enabled = false;
            var shape = sparks.shape;
            shape.enabled = false;
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.sortingLayerName = "FX";
            renderer.sortingOrder = 12;
            renderer.sharedMaterial = material;
            // Unity packs UV.xy followed by AgePercent in TEXCOORD0.z.
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.AgePercent
            });
            sparks.Play();
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
