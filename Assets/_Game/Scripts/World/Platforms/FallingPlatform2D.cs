using System.Collections;
using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.World.Platforms
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class FallingPlatform2D : MonoBehaviour
    {
        [SerializeField] private float warningDelay = .55f;
        [SerializeField, Min(1f)] private float restoreDelay = 4f;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField, Min(0)] private float warningShake;
        private Vector3 visualRest;
        private Rigidbody2D body;
        private Collider2D surface;
        private Vector2 start;
        private Color restingColor;
        private bool triggered;
        public bool WaitingForClear { get; private set; }
        public void ResetPlatform()
        {
            if (body == null) return;
            StopAllCoroutines(); body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = Vector2.zero; body.angularVelocity = 0; body.position = start; body.rotation = 0;
            transform.position = new Vector3(start.x, start.y, transform.position.z);
            surface.enabled = false;
            if (visual != null) visual.transform.localPosition = visualRest;
            StartCoroutine(RestoreWhenClear());
        }
        private void Awake()
        {
            body = GetComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            surface = GetComponent<Collider2D>(); start = body.position;
            restingColor = visual != null ? visual.color : Color.white;
            visualRest = visual != null ? visual.transform.localPosition : Vector3.zero;
        }
        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (triggered || collision.collider.GetComponentInParent<PlayerMovement>() == null) return;
            bool landedOnTop = false;
            for (int i = 0; i < collision.contactCount; i++)
                if (collision.GetContact(i).normal.y < -.5f) { landedOnTop = true; break; }
            if (!landedOnTop) return;
            triggered = true; StartCoroutine(Fall());
        }
        private IEnumerator Fall()
        {
            float elapsed = 0;
            while (elapsed < warningDelay)
            {
                if (visual != null)
                {
                    visual.color = Color.Lerp(restingColor, new Color(1f, .55f, .3f), Mathf.PingPong(elapsed * 5f, 1f));
                    visual.transform.localPosition = visualRest + Vector3.right * (Mathf.Sin(elapsed * 70) * warningShake);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (visual != null) visual.transform.localPosition = visualRest;
            body.bodyType = RigidbodyType2D.Dynamic; body.gravityScale = 2.2f;
            yield return new WaitForSeconds(restoreDelay);
            surface.enabled = false;
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = Vector2.zero; body.angularVelocity = 0;
            body.position = start; body.rotation = 0;
            transform.position = new Vector3(start.x, start.y, transform.position.z);
            if (visual != null) visual.color = restingColor;
            Physics2D.SyncTransforms();
            yield return RestoreWhenClear();
        }
        private IEnumerator RestoreWhenClear()
        {
            WaitingForClear = true;
            Physics2D.SyncTransforms();
            while (Occupied())
            {
                if (visual != null) { var ghost = restingColor; ghost.a *= .35f; visual.color = ghost; }
                yield return new WaitForSeconds(.1f);
            }
            if (visual != null) visual.color = restingColor;
            surface.enabled = true; triggered = false; WaitingForClear = false;
        }
        private bool Occupied()
        {
            var box = surface as BoxCollider2D;
            Vector2 center = box != null ? (Vector2)box.transform.TransformPoint(box.offset) : start;
            Vector2 size = box != null ? Vector2.Scale(box.size, box.transform.lossyScale) : Vector2.one * 2;
            foreach (var other in Physics2D.OverlapBoxAll(center, size + Vector2.one * .05f, transform.eulerAngles.z))
                if (other != surface && !other.isTrigger && other.GetComponentInParent<PlayerMovement>() != null) return true;
            return false;
        }
    }
}
