using UnityEngine;
using UnityEngine.InputSystem;

namespace NordicPlatformer.CameraSystem
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 minBounds = new Vector2(-12, -3);
        [SerializeField] private Vector2 maxBounds = new Vector2(26, 7);
        [SerializeField] private float smoothTime = .15f;
        [SerializeField] private bool map1DescentLookAhead;
        [SerializeField] private bool frameElevatedDock;
        public bool frameLowerHarbor;
        public WarehouseCameraFraming warehouseFraming;
        [SerializeField] private Vector2 framingOffset = new Vector2(0f, 0.8f);

        [Header("Zoom")]
        [Tooltip("Orthographic size of camera. Standard is 5.8 (was 4.0). Higher values zoom out to show more scenery.")]
        [Range(3.5f, 10f)]
        [SerializeField] private float orthographicSize = 5.8f;

        private Camera view;
        private Vector3 velocity;
        private float previousAspect;
        private float impulseUntil, impulseStrength;private Vector3 shakeOffset;
        private Coroutine goalFocusRoutine;
        private Vector2 eventCenter;
        private float eventWeight;

        public void FrameEncounter(Vector2 center, float size, float weight)
        {
            eventCenter = center;
            eventWeight = Mathf.Clamp01(weight);
            if (view && !IsCinematicGoalFocus)
                view.orthographicSize = Mathf.Lerp(orthographicSize, size, eventWeight);
        }
        public bool IsCinematicGoalFocus { get; private set; }
        public void Impulse(float strength,float duration)
        {
            if(PlayerPrefs.GetInt(NordicPlatformer.UI.WorldMapUI.MotionKey,0)==1)return;
            impulseStrength=strength;impulseUntil=Time.time+duration;
        }
        public Transform Target => target;
        public Rect? RoomBounds { get; set; }
        public bool TrackPassageFall { get; set; }

        public float OrthographicSize
        {
            get => orthographicSize;
            set
            {
                orthographicSize = Mathf.Clamp(value, 3.5f, 10f);
                if (view == null) view = GetComponent<Camera>();
                if (view != null) view.orthographicSize = orthographicSize;
            }
        }

        private void Awake()
        {
            view = GetComponent<Camera>();
            if (view != null)
            {
                if (orthographicSize > 0) view.orthographicSize = orthographicSize;
                else orthographicSize = view.orthographicSize;
            }
        }

        private void OnValidate()
        {
            if (view == null) view = GetComponent<Camera>();
            if (view != null && orthographicSize > 0)
            {
                view.orthographicSize = orthographicSize;
            }
        }

        private void Start() => Snap();

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current != null)
            {
                if (Keyboard.current.equalsKey.wasPressedThisFrame || Keyboard.current.numpadPlusKey.wasPressedThisFrame)
                {
                    OrthographicSize = orthographicSize - 0.5f; // Zoom in
                }
                else if (Keyboard.current.minusKey.wasPressedThisFrame || Keyboard.current.numpadMinusKey.wasPressedThisFrame)
                {
                    OrthographicSize = orthographicSize + 0.5f; // Zoom out
                }
            }
#endif
        }
        private Vector3 Desired()
        {
            if (view == null) view = GetComponent<Camera>();
            float h = view.orthographicSize, w = h * view.aspect;
            Vector3 p = target != null ? target.position : transform.position;
            // Opt-in for Map1 only: preview the next cave shelf, fading at both ends.
            if(map1DescentLookAhead && target != null && p.y < 4 && p.y > -15)
            {
                float enter=Mathf.SmoothStep(0,1,Mathf.InverseLerp(90,96,p.x));
                float leave=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(106,112,p.x));
                p.y-=2*enter*leave;
            }
            if (target != null)
            {
                Vector2 offset = framingOffset;
                if (frameElevatedDock)
                {
                    // Show the trestles below the opening pier, then look back at the
                    // moving carriage until the player steps onto the lower quay.
                    float toShore = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(65, 82, p.x));
                    float atLift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(47, 58, p.x));
                    offset.y = Mathf.Lerp(-1.7f, framingOffset.y, toShore);
                    offset.x = Mathf.Lerp(framingOffset.x, -4.5f, atLift * (1 - toShore));
                    if (frameLowerHarbor)
                    {
                        // The same X is visited on the lift, then in the opposite direction below it.
                        float lower = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-5.2f, -.5f, p.y))) * (1 - toShore);
                        offset = Vector2.Lerp(offset, framingOffset, lower);
                    }
                }
                if (warehouseFraming && warehouseFraming.isActiveAndEnabled)
                    offset = warehouseFraming.Offset(p, new Vector2(2*w, 2*h), offset);
                if (TrackPassageFall) offset.y = -.5f;
                p += (Vector3)offset;
            }
            if (eventWeight > 0) p = Vector3.Lerp(p, eventCenter, eventWeight);
            var min = RoomBounds?.min ?? minBounds;
            var max = RoomBounds?.max ?? maxBounds;
            p.x = max.x - min.x <= w * 2 ? (max.x + min.x) / 2 : Mathf.Clamp(p.x, min.x + w, max.x - w);
            p.y = max.y - min.y <= h * 2 ? (max.y + min.y) / 2 : Mathf.Clamp(p.y, min.y + h, max.y - h);
            p.z = -10; return p;
        }
        private void OnDisable()
        {
            if (goalFocusRoutine != null) StopCoroutine(goalFocusRoutine);
            IsCinematicGoalFocus = false;
        }

        public void FocusOnGoal(Vector3 goalPos, float targetSize = 4.0f, float duration = 1.2f)
        {
            if (goalFocusRoutine != null) StopCoroutine(goalFocusRoutine);
            IsCinematicGoalFocus = true;
            goalFocusRoutine = StartCoroutine(AnimateGoalFocus(goalPos, targetSize, duration));
        }

        private System.Collections.IEnumerator AnimateGoalFocus(Vector3 goalPos, float targetSize, float duration)
        {
            if (view == null) view = GetComponent<Camera>();
            float startSize = view != null ? view.orthographicSize : orthographicSize;
            Vector3 startPos = transform.position;

            float aspect = (view != null && view.aspect > 0) ? view.aspect : (16f / 9f);
            // Place goal at ~30% from the left edge of the screen:
            float targetCamX = goalPos.x + 0.40f * (targetSize * aspect);
            float targetCamY = goalPos.y + 1.8f;
            Vector3 targetPos = new Vector3(targetCamX, targetCamY, -10f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                float curSize = Mathf.Lerp(startSize, targetSize, t);
                if (view != null) view.orthographicSize = curSize;
                orthographicSize = curSize;
                transform.position = Vector3.Lerp(startPos, targetPos, t);
                yield return null;
            }
            if (view != null) view.orthographicSize = targetSize;
            orthographicSize = targetSize;
            transform.position = targetPos;
        }

        private void LateUpdate()
        {
            if (IsCinematicGoalFocus) return;
            if (target == null || view == null) return;
            // Reframe immediately when the viewport widens, including while paused.
            if (!Mathf.Approximately(previousAspect, view.aspect))
            {
                Snap();
                return;
            }
            if (Time.timeScale <= 0) return;
            float damping = TrackPassageFall ? Mathf.Min(smoothTime, .07f) : smoothTime;
            transform.position = Vector3.SmoothDamp(transform.position - shakeOffset, Desired(), ref velocity, damping);
            shakeOffset = Time.time < impulseUntil
                ? new Vector3(Mathf.Sin(Time.time * 97), Mathf.Cos(Time.time * 83), 0) * impulseStrength
                : Vector3.zero;
            transform.position += shakeOffset;
        }

        public void Snap()
        {
            if (IsCinematicGoalFocus) return;
            velocity = shakeOffset = Vector3.zero;
            impulseUntil = 0;
            transform.position = Desired();
            previousAspect = view.aspect;
        }
    }
}
