using UnityEngine;

namespace NordicPlatformer.Environment
{
    [DefaultExecutionOrder(220), RequireComponent(typeof(MeshRenderer))]
    public sealed class ContactShadow2D : MonoBehaviour
    {
        public SpriteRenderer subject;
        public Collider2D body;
        public Transform owner;
        public float width = 1.1f;
        public float depth = .22f;
        public float maxHeight = 3f;
        public float footOffset;
        public LayerMask groundMask = 1 << 9;
        private MeshRenderer visual;
        private MaterialPropertyBlock properties;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[24];
        private static readonly int FadeId = Shader.PropertyToID("_ContactFade");
        public float Height { get; private set; }
        public float Fade { get; private set; }
        private void OnEnable() { visual = GetComponent<MeshRenderer>(); properties = new MaterialPropertyBlock(); }
        private void LateUpdate() => Refresh();
        public void Refresh()
        {
            if (visual == null) visual = GetComponent<MeshRenderer>();
            if (properties == null) properties = new MaterialPropertyBlock();
            visual.enabled = false; Fade = 0;
            if (subject == null || !subject.enabled || !subject.gameObject.activeInHierarchy) return;
            bool validBody = body != null && body.enabled && body.bounds.size.sqrMagnitude > .0001f;
            Bounds bounds = validBody ? body.bounds : subject.bounds;
            Vector2 feet = new Vector2(bounds.center.x, bounds.min.y + (validBody ? 0 : footOffset));
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = groundMask };
            int count = Physics2D.Raycast(feet + Vector2.up * .6f, Vector2.down, filter, hits, maxHeight + .6f);
            RaycastHit2D best = default;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.normal.y < .65f || hit.collider == body ||
                    (owner != null && hit.transform.IsChildOf(owner)) || hit.point.y > feet.y + .25f) continue;
                if (best.collider == null || hit.distance < best.distance) best = hit;
            }
            if (best.collider == null) return;
            Height = Mathf.Max(0, feet.y - best.point.y);
            Fade = 1 - Mathf.SmoothStep(0, 1, Height / maxHeight);
            float size = Mathf.Lerp(1, .55f, Height / maxHeight);
            // Do not let the ellipse extend into the void at a platform edge.
            var floor = best.collider.bounds;
            float visibleWidth = Mathf.Min(width * size, floor.size.x);
            float centreX = Mathf.Clamp(feet.x + .05f, floor.min.x + visibleWidth * .5f, floor.max.x - visibleWidth * .5f);
            // Ground-anchored, with a small offset away from the upper-left sunlight.
            transform.position = new Vector3(centreX, best.point.y + .025f, subject.transform.position.z);
            transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(-best.normal.x,best.normal.y)*Mathf.Rad2Deg);
            var parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(visibleWidth/Mathf.Max(.001f,Mathf.Abs(parentScale.x)),
                depth*size/Mathf.Max(.001f,Mathf.Abs(parentScale.y)),1);
            visual.GetPropertyBlock(properties); properties.SetFloat(FadeId, Fade); visual.SetPropertyBlock(properties);
            visual.enabled = Fade > .001f;
        }
    }
}
