using NordicPlatformer.Items;
using NordicPlatformer.Player;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>
    /// Spins the rigged raft mast wheel and orbits its ring of coins in sync once the player enters the rune pad.
    /// </summary>
    [DefaultExecutionOrder(-40), DisallowMultipleComponent]
    public sealed class MastWheelMechanism : MonoBehaviour
    {
        private static readonly int PressProperty = Shader.PropertyToID("_Press");
        private static readonly int GlowProperty = Shader.PropertyToID("_Glow");
        private static readonly int IdleBeaconProperty = Shader.PropertyToID("_IdleBeacon");
        private static readonly int BeaconPhaseProperty = Shader.PropertyToID("_BeaconPhase");

        public PlayerMovement player;
        public Transform wheelTransform;
        public Collider2D padTrigger;
        public SpriteRenderer padRenderer;
        public CoinPickup[] orbitCoins;

        [SerializeField] private float angularSpeedDeg = 72f;
        [SerializeField] private float spinAcceleration = 220f;
        [SerializeField] private float pressResponseSpeed = 9f;
        [SerializeField] private float latchedPressAmount = 0.45f;

        private Collider2D playerCollider;
        private RespawnController respawn;
        private MaterialPropertyBlock propertyBlock;
        private Vector2[] initialCoinOffsets;
        private float initialWheelAngleZ;
        private float currentAngleDeg;
        private float currentSpeedDeg;
        private float currentPress;
        private float currentGlow;
        private float idleBeacon = 1f;
        private float beaconPhase;
        private float steppedUntil = float.NegativeInfinity;
        private bool activated;

        public bool Activated => activated;
        public float SpinFraction => Mathf.InverseLerp(0f, Mathf.Abs(angularSpeedDeg), Mathf.Abs(currentSpeedDeg));
        public event System.Action PadActivated;
        public float CurrentAngleDeg => currentAngleDeg;

        private void Awake()
        {
            ResolveBindings();
            CacheInitialOffsets();
            UpdatePadMaterial();
        }

        private void OnEnable()
        {
            if (respawn != null) respawn.Respawned += ResetMechanism;
        }

        private void OnDisable()
        {
            if (respawn != null) respawn.Respawned -= ResetMechanism;
        }

        private void OnTriggerEnter2D(Collider2D other) => CheckPlayerTrigger(other);

        private void OnTriggerStay2D(Collider2D other) => CheckPlayerTrigger(other);

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            StepBeacon(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (Time.timeScale <= 0f) return;

            bool touching = IsPlayerOnPad();
            if (touching)
            {
                PressPad();
            }

            float targetSpeed = activated ? angularSpeedDeg : 0f;
            currentSpeedDeg = Mathf.MoveTowards(currentSpeedDeg, targetSpeed, spinAcceleration * Time.fixedDeltaTime);
            currentAngleDeg = Mathf.Repeat(currentAngleDeg + currentSpeedDeg * Time.fixedDeltaTime, 360f);

            float targetPress = Time.time <= steppedUntil ? 1f : (activated ? latchedPressAmount : 0f);
            float targetGlow = activated ? (Time.time <= steppedUntil ? 1.25f : 0.9f) : 0f;
            currentPress = Mathf.MoveTowards(currentPress, targetPress, pressResponseSpeed * Time.fixedDeltaTime);
            currentGlow = Mathf.MoveTowards(currentGlow, targetGlow, pressResponseSpeed * Time.fixedDeltaTime);

            ApplyRotationPose(currentAngleDeg);
            UpdatePadMaterial();
        }

        public void StepBeacon(float deltaTime)
        {
            bool reducedMotion = PlayerPrefs.GetInt(NordicPlatformer.UI.WorldMapUI.MotionKey, 0) == 1;
            if (activated)
            {
                idleBeacon = Mathf.MoveTowards(idleBeacon, 0f, Mathf.Max(0f, deltaTime) * 4f);
            }
            else if (reducedMotion)
            {
                idleBeacon = 0.45f;
                beaconPhase = 0.24f;
            }
            else
            {
                idleBeacon = 1f;
                beaconPhase += Mathf.Max(0f, deltaTime);
            }
            UpdatePadMaterial();
        }

        public void ResetMechanism()
        {
            activated = false;
            currentSpeedDeg = 0f;
            currentAngleDeg = 0f;
            currentPress = 0f;
            currentGlow = 0f;
            idleBeacon = 1f;
            beaconPhase = 0f;
            steppedUntil = float.NegativeInfinity;
            ApplyRotationPose(0f);
            UpdatePadMaterial();
        }

        public void PreviewPose(float angleDeg, float pressAmount, float glowAmount, float customBeaconPhase = -1f, float customIdleBeacon = -1f)
        {
            EnsureOffsetsForPreview();
            currentAngleDeg = angleDeg;
            currentPress = Mathf.Clamp01(pressAmount);
            currentGlow = Mathf.Max(0f, glowAmount);
            if (customIdleBeacon >= 0f) idleBeacon = Mathf.Clamp01(customIdleBeacon);
            else idleBeacon = currentGlow > 0.01f ? 0f : 1f;
            if (customBeaconPhase >= 0f) beaconPhase = customBeaconPhase;
            ApplyRotationPose(angleDeg);
            UpdatePadMaterial();
        }

        private void ResolveBindings()
        {
            if (player == null) player = FindFirstObjectByType<PlayerMovement>();
            if (player != null)
            {
                playerCollider = player.GetComponent<Collider2D>();
                respawn = player.GetComponent<RespawnController>();
            }
            if (padTrigger == null) padTrigger = GetComponent<Collider2D>();
            if (padRenderer == null) padRenderer = GetComponent<SpriteRenderer>();
        }

        private void CacheInitialOffsets()
        {
            if (wheelTransform != null)
                initialWheelAngleZ = wheelTransform.localEulerAngles.z;

            if (orbitCoins == null || wheelTransform == null)
            {
                initialCoinOffsets = System.Array.Empty<Vector2>();
                return;
            }

            Vector2 center = wheelTransform.position;
            initialCoinOffsets = new Vector2[orbitCoins.Length];
            for (int i = 0; i < orbitCoins.Length; i++)
            {
                var coin = orbitCoins[i];
                if (coin != null)
                    initialCoinOffsets[i] = (Vector2)coin.transform.position - center;
            }
        }

        private void EnsureOffsetsForPreview()
        {
            if (initialCoinOffsets == null || initialCoinOffsets.Length == 0)
                CacheInitialOffsets();
        }

        private void CheckPlayerTrigger(Collider2D other)
        {
            if (other == null) return;
            var movement = other.GetComponentInParent<PlayerMovement>();
            if (movement == null || !movement.enabled) return;
            if (player != null && movement != player) return;
            PressPad();
        }

        private void PressPad()
        {
            steppedUntil = Time.time + 0.08f;
            if (activated) return;
            activated = true;
            PadActivated?.Invoke();
        }

        private bool IsPlayerOnPad()
        {
            if (padTrigger == null || !padTrigger.enabled || player == null || !player.enabled || playerCollider == null)
                return false;
            return padTrigger.bounds.Intersects(playerCollider.bounds);
        }

        private void ApplyRotationPose(float angleDeg)
        {
            if (wheelTransform == null) return;
            wheelTransform.localRotation = Quaternion.Euler(0f, 0f, initialWheelAngleZ + angleDeg);

            if (orbitCoins == null || initialCoinOffsets == null) return;
            Vector2 center = wheelTransform.position;
            float rad = angleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);

            int count = Mathf.Min(orbitCoins.Length, initialCoinOffsets.Length);
            for (int i = 0; i < count; i++)
            {
                var coin = orbitCoins[i];
                if (coin == null || !coin.gameObject.activeSelf) continue;
                Vector2 baseOffset = initialCoinOffsets[i];
                Vector2 rotated = new Vector2(baseOffset.x * cos - baseOffset.y * sin, baseOffset.x * sin + baseOffset.y * cos);
                Vector3 pos = coin.transform.position;
                pos.x = center.x + rotated.x;
                pos.y = center.y + rotated.y;
                coin.transform.position = pos;
            }
        }

        private void UpdatePadMaterial()
        {
            if (padRenderer == null) return;
            propertyBlock ??= new MaterialPropertyBlock();
            padRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(PressProperty, currentPress);
            propertyBlock.SetFloat(GlowProperty, currentGlow);
            propertyBlock.SetFloat(IdleBeaconProperty, idleBeacon);
            propertyBlock.SetFloat(BeaconPhaseProperty, beaconPhase);
            padRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
