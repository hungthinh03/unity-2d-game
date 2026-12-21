
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NordicPlatformer.World.Puzzles
{
    public sealed class OrderDoor : MonoBehaviour
    {
        [Header("Connected Switches")]
        [SerializeField] private List<OrderSwitch> switches = new();

        [Header("Puzzle Settings")]
        [SerializeField] private float resetDelay = 1f;

        [Header("Door Components")]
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
        private Coroutine resetRoutine;

        // Puzzle tracking
        private int currentOrder;
        private int pressedSwitchCount;
        private int connectedSwitchCount;
        private bool attemptFailed;

        private readonly HashSet<OrderSwitch> pressedSwitches = new();

        private static readonly int IsOpenHash =
            Animator.StringToHash("IsOpen");

        private void Awake()
        {
            CachePositions();
            ValidateSwitches();

            SetOpen(false, immediate: true);
            ResetPuzzle();
        }

        // ==========================================
        // PUZZLE ORDER MANAGEMENT
        // ==========================================

        public void RegisterActivation(OrderSwitch activatedSwitch)
        {
            if (IsOpen || activatedSwitch == null)
                return;

            if (!switches.Contains(activatedSwitch))
                return;

            // Prevent counting the same switch more than once.
            if (!pressedSwitches.Add(activatedSwitch))
                return;

            pressedSwitchCount++;

            int expectedOrder = currentOrder + 1;

            // Once a mistake has happened, remember it
            // but allow the player to finish the attempt.
            if (!attemptFailed)
            {
                if (activatedSwitch.Order == expectedOrder)
                {
                    currentOrder++;

                    Debug.Log(
                        $"[OrderDoor] Correct switch: {activatedSwitch.Order}");
                }
                else
                {
                    attemptFailed = true;

                    Debug.LogWarning(
                        $"[OrderDoor] Wrong sequence! Expected {expectedOrder}, " +
                        $"but received {activatedSwitch.Order}.");
                }
            }

            // Correct sequence: open immediately.
            if (!attemptFailed &&
                currentOrder >= connectedSwitchCount)
            {
                Debug.Log("[OrderDoor] Puzzle completed! Opening door.");
                SetOpen(true);
                return;
            }

            // Incorrect sequence: wait until every switch is pressed.
            if (attemptFailed &&
                pressedSwitchCount >= connectedSwitchCount)
            {
                if (resetRoutine == null)
                    resetRoutine = StartCoroutine(ResetAfterDelay());
            }
        }

        private IEnumerator ResetAfterDelay()
        {
            Debug.Log(
                $"[OrderDoor] Failed attempt. Resetting in {resetDelay} seconds.");

            yield return new WaitForSeconds(resetDelay);

            resetRoutine = null;
            ResetPuzzle();
        }

        public void ResetPuzzle()
        {
            // Stop any pending reset.
            if (resetRoutine != null)
            {
                StopCoroutine(resetRoutine);
                resetRoutine = null;
            }

            currentOrder = 0;
            pressedSwitchCount = 0;
            attemptFailed = false;
            pressedSwitches.Clear();

            // Reset all connected switches and their Runes.
            foreach (OrderSwitch orderSwitch in switches)
            {
                if (orderSwitch != null)
                    orderSwitch.ResetSwitch();
            }

            // Close the door if it was already open.
            if (IsOpen)
                SetOpen(false);
        }

        private void ValidateSwitches()
        {
            HashSet<int> usedOrders = new();
            HashSet<OrderSwitch> uniqueSwitches = new();

            connectedSwitchCount = 0;

            foreach (OrderSwitch orderSwitch in switches)
            {
                if (orderSwitch == null)
                {
                    Debug.LogError(
                        "[OrderDoor] A connected switch reference is missing.",
                        this);
                    continue;
                }

                if (!uniqueSwitches.Add(orderSwitch))
                {
                    Debug.LogError(
                        "[OrderDoor] The same switch is assigned more than once.",
                        this);
                    continue;
                }

                connectedSwitchCount++;

                if (!usedOrders.Add(orderSwitch.Order))
                {
                    Debug.LogError(
                        $"[OrderDoor] Duplicate switch order: {orderSwitch.Order}",
                        this);
                }
            }

            if (connectedSwitchCount == 0)
            {
                Debug.LogError(
                    "[OrderDoor] No valid switches are connected!",
                    this);
                return;
            }

            for (int i = 1; i <= connectedSwitchCount; i++)
            {
                if (!usedOrders.Contains(i))
                {
                    Debug.LogError(
                        $"[OrderDoor] Missing switch order: {i}. " +
                        "Orders must be consecutive starting from 1.",
                        this);
                }
            }
        }

        // ==========================================
        // DOOR POSITION MANAGEMENT
        // ==========================================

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

        // ==========================================
        // DOOR STATE MANAGEMENT
        // ==========================================

        public void SetOpen(bool open)
        {
            SetOpen(open, immediate: false);
        }

        public void SetOpen(bool open, bool immediate)
        {
            CachePositions();

            IsOpen = open;

            if (animator != null &&
                animator.runtimeAnimatorController != null)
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
            Vector3 sinkOffset = open
                ? new Vector3(0, sinkDistance, 0)
                : Vector3.zero;

            if (movingTransform != null)
                movingTransform.localPosition = initialMovingPos - sinkOffset;

            if (blocker != null)
            {
                blocker.transform.localPosition =
                    initialBlockerPos - sinkOffset;

                blocker.enabled = !open;
            }

            if (visual != null)
            {
                visual.enabled = true;
                visual.color = open ? openColor : closedColor;
            }
        }

        // ==========================================
        // OPEN ANIMATION
        // ==========================================

        private IEnumerator AnimateSink()
        {
            if (visual != null)
                visual.enabled = true;

            if (blocker != null)
                blocker.enabled = true;

            if (audioSource != null && sinkClip != null)
                audioSource.PlayOneShot(sinkClip);

            // Phase 1: Mechanical rumble
            float rumbleElapsed = 0f;

            while (rumbleElapsed < rumbleDuration)
            {
                rumbleElapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    rumbleElapsed / rumbleDuration);

                if (visual != null)
                {
                    visual.color = Color.Lerp(
                        closedColor, openColor, t * 0.5f);
                }

                float offset =
                    Mathf.Sin(rumbleElapsed * 65f) *
                    rumbleIntensity * (1f - t);

                if (movingTransform != null)
                {
                    movingTransform.localPosition =
                        initialMovingPos + new Vector3(offset, 0, 0);
                }

                yield return null;
            }

            // Phase 2: Sinking
            float sinkElapsed = 0f;

            while (sinkElapsed < sinkDuration)
            {
                sinkElapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    sinkElapsed / sinkDuration);

                float eased = Mathf.SmoothStep(0f, 1f, t);
                float currentSink = eased * sinkDistance;

                if (movingTransform != null)
                {
                    movingTransform.localPosition =
                        initialMovingPos - new Vector3(0, currentSink, 0);
                }

                if (blocker != null)
                {
                    blocker.transform.localPosition =
                        initialBlockerPos - new Vector3(0, currentSink, 0);

                    if (t >= 0.7f && blocker.enabled)
                        blocker.enabled = false;
                }

                if (visual != null)
                {
                    visual.color = Color.Lerp(
                        closedColor, openColor, 0.5f + eased * 0.5f);
                }

                yield return null;
            }

            // Phase 3: Fully lowered
            if (movingTransform != null)
            {
                movingTransform.localPosition =
                    initialMovingPos - new Vector3(0, sinkDistance, 0);
            }

            if (blocker != null)
            {
                blocker.transform.localPosition =
                    initialBlockerPos - new Vector3(0, sinkDistance, 0);

                blocker.enabled = false;
            }

            if (visual != null)
            {
                visual.enabled = true;
                visual.color = openColor;
            }

            activeRoutine = null;
        }

        // ==========================================
        // CLOSE ANIMATION
        // ==========================================

        private IEnumerator AnimateRise()
        {
            if (visual != null)
                visual.enabled = true;

            if (blocker != null)
                blocker.enabled = true;

            float riseDuration = sinkDuration * 0.7f;
            float riseElapsed = 0f;

            Vector3 startPos = movingTransform != null
                ? movingTransform.localPosition
                : initialMovingPos;

            Vector3 startBlockerPos = blocker != null
                ? blocker.transform.localPosition
                : initialBlockerPos;

            while (riseElapsed < riseDuration)
            {
                riseElapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    riseElapsed / riseDuration);

                float eased = Mathf.SmoothStep(0f, 1f, t);

                if (movingTransform != null)
                {
                    movingTransform.localPosition =
                        Vector3.Lerp(startPos, initialMovingPos, eased);
                }

                if (blocker != null)
                {
                    blocker.transform.localPosition =
                        Vector3.Lerp(startBlockerPos, initialBlockerPos, eased);
                }

                if (visual != null)
                {
                    visual.color = Color.Lerp(
                        openColor, closedColor, eased);
                }

                yield return null;
            }

            ApplyStateImmediate(false);
            activeRoutine = null;
        }
    }
}
