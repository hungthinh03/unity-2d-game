using System.Collections;
using UnityEngine;

namespace NordicPlatformer.World.Puzzles
{
    public sealed class RuneDoor : MonoBehaviour
    {
        [SerializeField] private Collider2D blocker;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Color closedColor = Color.white;
        [SerializeField] private Color openColor = new Color(0.65f, 1f, 0.95f, 1f);

        [Header("Sink Animation")]
        [SerializeField] private Transform movingTransform;
        [SerializeField] private float sinkDistance = 2.65f;
        [SerializeField] private float sinkDuration = 0.9f;
        [SerializeField] private float rumbleDuration = 0.2f;
        [SerializeField] private float rumbleIntensity = 0.035f;
        [SerializeField] private Animator animator;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sinkClip;

        public bool IsOpen { get; private set; }
        public Collider2D Blocker => blocker;
        public SpriteRenderer Visual => visual;

        private Vector3 initialMovingPos;
        private Vector3 initialBlockerPos;
        private bool positionsCached;
        private Coroutine activeRoutine;
        private static readonly int IsOpenHash = Animator.StringToHash("IsOpen");

        private void Awake()
        {
            CachePositions();
            SetOpen(false, immediate: true);
        }

        private void CachePositions()
        {
            if (positionsCached) return;
            if (movingTransform == null && visual != null)
                movingTransform = visual.transform;
            if (movingTransform != null)
                initialMovingPos = movingTransform.localPosition;
            if (blocker != null)
                initialBlockerPos = blocker.transform.localPosition;
            positionsCached = true;
        }

        public void SetOpen(bool open) => SetOpen(open, immediate: false);

        public void SetOpen(bool open, bool immediate)
        {
            CachePositions();
            IsOpen = open;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(IsOpenHash, open);
            }

            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }

            if (immediate)
            {
                ApplyStateImmediate(open);
            }
            else
            {
                if (open)
                    activeRoutine = StartCoroutine(AnimateSink());
                else
                    activeRoutine = StartCoroutine(AnimateRise());
            }
        }

        private void ApplyStateImmediate(bool open)
        {
            Vector3 sinkOffset = open ? new Vector3(0, sinkDistance, 0) : Vector3.zero;
            if (movingTransform != null)
                movingTransform.localPosition = initialMovingPos - sinkOffset;
            if (blocker != null)
            {
                blocker.transform.localPosition = initialBlockerPos - sinkOffset;
                blocker.enabled = !open;
            }
            if (visual != null)
            {
                visual.enabled = true;
                visual.color = open ? openColor : closedColor;
            }
        }

        private IEnumerator AnimateSink()
        {
            if (visual != null) visual.enabled = true;
            if (blocker != null) blocker.enabled = true;

            if (audioSource != null && sinkClip != null)
                audioSource.PlayOneShot(sinkClip);

            // Phase 1: Mechanical rumble / unlocking shudder
            float rumbleElapsed = 0f;
            while (rumbleElapsed < rumbleDuration)
            {
                rumbleElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(rumbleElapsed / rumbleDuration);
                if (visual != null)
                    visual.color = Color.Lerp(closedColor, openColor, t * 0.5f);

                float offset = Mathf.Sin(rumbleElapsed * 65f) * rumbleIntensity * (1f - t);
                if (movingTransform != null)
                    movingTransform.localPosition = initialMovingPos + new Vector3(offset, 0, 0);

                yield return null;
            }

            // Phase 2: Sinking smoothly into the floor
            float sinkElapsed = 0f;
            while (sinkElapsed < sinkDuration)
            {
                sinkElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(sinkElapsed / sinkDuration);
                float eased = Mathf.SmoothStep(0f, 1f, t);
                float currentSink = eased * sinkDistance;

                if (movingTransform != null)
                    movingTransform.localPosition = initialMovingPos - new Vector3(0, currentSink, 0);

                if (blocker != null)
                {
                    blocker.transform.localPosition = initialBlockerPos - new Vector3(0, currentSink, 0);
                    // Open pathway once low enough so player can pass through smoothly
                    if (t >= 0.7f && blocker.enabled)
                        blocker.enabled = false;
                }

                if (visual != null)
                    visual.color = Color.Lerp(closedColor, openColor, 0.5f + eased * 0.5f);

                yield return null;
            }

            // Phase 3: Fully lowered
            if (movingTransform != null)
                movingTransform.localPosition = initialMovingPos - new Vector3(0, sinkDistance, 0);
            if (blocker != null)
            {
                blocker.transform.localPosition = initialBlockerPos - new Vector3(0, sinkDistance, 0);
                blocker.enabled = false;
            }
            if (visual != null)
            {
                visual.enabled = true;
                visual.color = openColor;
            }
            activeRoutine = null;
        }

        private IEnumerator AnimateRise()
        {
            if (visual != null) visual.enabled = true;
            if (blocker != null) blocker.enabled = true;

            float riseDuration = sinkDuration * 0.7f;
            float riseElapsed = 0f;
            Vector3 startPos = movingTransform != null ? movingTransform.localPosition : initialMovingPos;
            Vector3 startBlockerPos = blocker != null ? blocker.transform.localPosition : initialBlockerPos;

            while (riseElapsed < riseDuration)
            {
                riseElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(riseElapsed / riseDuration);
                float eased = Mathf.SmoothStep(0f, 1f, t);

                if (movingTransform != null)
                    movingTransform.localPosition = Vector3.Lerp(startPos, initialMovingPos, eased);
                if (blocker != null)
                    blocker.transform.localPosition = Vector3.Lerp(startBlockerPos, initialBlockerPos, eased);
                if (visual != null)
                    visual.color = Color.Lerp(openColor, closedColor, eased);

                yield return null;
            }

            ApplyStateImmediate(false);
            activeRoutine = null;
        }
    }
}
