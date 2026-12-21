using System.Collections.Generic;
using UnityEngine;

namespace NordicPlatformer.CameraSystem
{
    /// <summary>Anchored camera-relative motion; factor 1 is world-fixed, 0 follows the camera.</summary>
    [DefaultExecutionOrder(500), DisallowMultipleComponent]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private Vector2 factor = new Vector2(.15f, .15f);
        [SerializeField] private bool repeatHorizontally;
        [Tooltip("Optional repeating sprite. Copies contain visuals only, never colliders or gameplay scripts.")]
        [SerializeField] private SpriteRenderer repeatSprite;
        [Tooltip("World-space repeat period; zero uses the sprite's world width.")]
        [SerializeField, Min(0)] private float repeatWidth;
        private Vector3 origin, cameraOrigin, spriteOrigin;
        private bool initialized;
        private Camera view;
        private readonly List<SpriteRenderer> copies = new List<SpriteRenderer>();
        private MaterialPropertyBlock properties;
        public Vector2 Factor => factor;

        public void Configure(Transform target, Vector2 coefficients, SpriteRenderer tile = null)
        {
            cameraTarget = target;
            factor = coefficients;
            repeatSprite = tile;
            repeatHorizontally = tile != null;
        }

        public static Vector3 PositionAt(Vector3 anchor, Vector3 cameraAnchor, Vector3 cameraPosition, Vector2 coefficients)
        {
            Vector3 delta = cameraPosition - cameraAnchor;
            return anchor + new Vector3(delta.x * (1 - coefficients.x), delta.y * (1 - coefficients.y), 0);
        }

        private void Start() => Initialize();

        private bool Initialize()
        {
            if (cameraTarget == null && Camera.main != null) cameraTarget = Camera.main.transform;
            if (cameraTarget == null) return false;
            view = cameraTarget.GetComponent<Camera>();
            origin = transform.position;
            cameraOrigin = cameraTarget.position;
            if (repeatSprite != null) spriteOrigin = repeatSprite.transform.localPosition;
            properties = new MaterialPropertyBlock();
            initialized = true;
            return true;
        }

        private void LateUpdate()
        {
            if (!initialized && !Initialize()) return;
            if (cameraTarget == null) return;
            transform.position = PositionAt(origin, cameraOrigin, cameraTarget.position, factor);
            if (repeatHorizontally && repeatSprite != null && view != null) UpdateRepeat();
        }

        private void UpdateRepeat()
        {
            float width = repeatWidth > .001f ? repeatWidth : repeatSprite.bounds.size.x;
            if (width <= .001f) return;
            float visibleWidth = view.orthographic
                ? 2 * view.orthographicSize * view.aspect
                : 2 * Mathf.Abs(view.transform.position.z - transform.position.z) * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f) * view.aspect;
            int radius = Mathf.CeilToInt(visibleWidth / (2 * width)) + 1;
            int needed = radius * 2;
            while (copies.Count < needed)
            {
                var go = new GameObject("Parallax visual repeat");
                go.transform.SetParent(repeatSprite.transform.parent, false);
                copies.Add(go.AddComponent<SpriteRenderer>());
            }
            Vector3 basePosition = repeatSprite.transform.parent != null
                ? repeatSprite.transform.parent.TransformPoint(spriteOrigin) : spriteOrigin;
            int center = Mathf.RoundToInt((cameraTarget.position.x - basePosition.x) / width);
            repeatSprite.transform.position = basePosition + Vector3.right * (center * width);
            repeatSprite.GetPropertyBlock(properties);
            for (int i = 0; i < copies.Count; i++)
            {
                SpriteRenderer copy = copies[i];
                copy.enabled = i < needed && repeatSprite.enabled && repeatSprite.gameObject.activeInHierarchy;
                if (i >= needed) continue;
                int offset = i < radius ? i - radius : i - radius + 1;
                copy.sprite = repeatSprite.sprite;
                copy.sharedMaterial = repeatSprite.sharedMaterial;
                copy.color = repeatSprite.color;
                copy.flipX = repeatSprite.flipX; copy.flipY = repeatSprite.flipY;
                copy.drawMode = repeatSprite.drawMode; copy.size = repeatSprite.size;
                copy.sortingLayerID = repeatSprite.sortingLayerID; copy.sortingOrder = repeatSprite.sortingOrder;
                copy.maskInteraction = repeatSprite.maskInteraction;
                copy.transform.localScale = repeatSprite.transform.localScale;
                copy.transform.rotation = repeatSprite.transform.rotation;
                copy.transform.position = basePosition + Vector3.right * ((center + offset) * width);
                copy.SetPropertyBlock(properties);
            }
        }

        private void OnDisable()
        {
            if (initialized)
            {
                transform.position = origin;
                if (repeatSprite != null) repeatSprite.transform.localPosition = spriteOrigin;
            }
            foreach (var copy in copies) if (copy != null) Destroy(copy.gameObject);
            copies.Clear();
            initialized = false;
        }
    }
}
