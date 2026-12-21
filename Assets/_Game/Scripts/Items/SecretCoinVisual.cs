using System.Collections;
using NordicPlatformer.Core;
using UnityEngine;

namespace NordicPlatformer.Items
{
    [DisallowMultipleComponent]
    public sealed class SecretCoinVisual : MonoBehaviour
    {
        public const float FlightStart = 1f;
        public const float RevealScale = 1.4f;
        private static readonly int Age = Shader.PropertyToID("_Age");
        private SpriteRenderer face, halo;
        private Vector3 faceScale;
        private float phase;

        public void Bind(SpriteRenderer source, float width)
        {
            face = source;
            faceScale = face.transform.localScale;
            if (TryGetComponent<CircleCollider2D>(out var trigger) && trigger.isTrigger)
                trigger.radius = width * .46f;
            phase = transform.position.x * .71f + transform.position.y;
            halo = transform.Find("Glow")?.GetComponent<SpriteRenderer>();
            if (halo == null || halo.sprite == null) return;
            var light = Resources.Load<Material>("SecretCoinLight");
            if (light == null) return;
            halo.sharedMaterial = light;
            halo.transform.localScale = Vector3.one * (2.45f * width / halo.sprite.bounds.size.x);
        }

        private void Update()
        {
            if (face == null) return;
            float turn = Mathf.Cos(Time.time * 2.55f + phase);
            // Project a disc with a little thickness so its gilded edge survives the turn.
            float breadth = Mathf.Sqrt(.016f + .984f * turn * turn);
            face.transform.localScale = new Vector3(faceScale.x * breadth, faceScale.y, faceScale.z);
            face.flipX = turn < 0;
            face.color = Color.Lerp(new Color(1f, .69f, .32f), Color.white, breadth);
        }

        public void Collect(GameSession session, int foundCount)
        {
            Vector3 center = face.bounds.center;
            float diameter = face.bounds.size.y;
            session.StartCoroutine(Reveal(session.transform, center, diameter, face, halo));
            session.ShowSecretPickup(foundCount, center, face.sprite, diameter);
        }

        private static IEnumerator Reveal(Transform parent, Vector3 center, float diameter,
            SpriteRenderer original, SpriteRenderer originalHalo)
        {
            var root = new GameObject("Secret Coin Reveal");
            root.transform.SetParent(parent, true);
            root.transform.position = center;
            var faceObject = new GameObject("Three-lobed Medallion");
            faceObject.transform.SetParent(root.transform, false);
            var medal = faceObject.AddComponent<SpriteRenderer>();
            medal.sprite = original.sprite;
            medal.sortingLayerName = "FX";
            medal.sortingOrder = 17;
            medal.enabled = false;
            float baseScale = diameter / medal.sprite.bounds.size.y;
            var properties = new MaterialPropertyBlock();
            SpriteRenderer burst = null;
            if (originalHalo != null && originalHalo.sprite != null)
            {
                var light = new GameObject("Amber Flash and Fragments");
                light.transform.SetParent(root.transform, false);
                burst = light.AddComponent<SpriteRenderer>();
                burst.sprite = originalHalo.sprite;
                burst.sharedMaterial = originalHalo.sharedMaterial;
                burst.sortingLayerID = medal.sortingLayerID;
                burst.sortingOrder = medal.sortingOrder - 1;
                burst.transform.localScale = Vector3.one * (diameter * 7.4f / burst.sprite.bounds.size.x);
            }
            float start = Time.time;
            for (float age = 0; age < FlightStart; age = Time.time - start)
            {
                float reveal = Mathf.SmoothStep(0, 1, (age - .15f) / .12f);
                float scale = baseScale * Mathf.Lerp(1.08f, RevealScale, reveal);
                medal.transform.localScale = Vector3.one * scale;
                medal.enabled = age >= .15f;
                medal.color = new Color(1, 1, 1, reveal);
                if (burst != null)
                {
                    properties.SetFloat(Age, age);
                    burst.SetPropertyBlock(properties);
                }
                yield return null;
            }
            Destroy(root);
        }
    }
}
