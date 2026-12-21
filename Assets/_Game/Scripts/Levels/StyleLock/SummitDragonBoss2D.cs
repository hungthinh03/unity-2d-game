using System;
using NordicPlatformer.CameraSystem;
using NordicPlatformer.Combat;
using NordicPlatformer.Core;
using NordicPlatformer.Player;
using NordicPlatformer.UI;
using NordicPlatformer.World;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Map1;
using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.Levels.StyleLock
{
    /// <summary>
    /// Three-phase colossal storm-fire dragon boss guarding the Ancient Seal in LV_RuneSummit_05.
    /// Uses fixed-size hazard pools (fireballs, shockwaves, sweeping breath, and purple lightning bolts).
    /// </summary>
    public sealed class SummitDragonBoss2D : MonoBehaviour, IMeleeTarget, ILevelCompletionCondition
    {
        private enum BossState
        {
            Sleep,
            RoarIntro,
            Cruise,
            FireballBarrage,
            SweepWindup,
            SweepActive,
            LightningCall,
            DiveWindup,
            DiveImpact,
            VulnerablePerch,
            PhaseRoar,
            Defeated
        }

        private struct FireballSlot
        {
            public bool active;
            public Vector2 position;
            public Vector2 velocity;
            public float life;
            public SpriteRenderer renderer;
            public SpriteRenderer reticle;
            public Vector2 targetGround;
        }

        private struct ShockwaveSlot
        {
            public bool active;
            public float x;
            public float dir;
            public float life;
            public SpriteRenderer renderer;
        }

        private struct LightningSlot
        {
            public bool active;
            public bool struck;
            public float x;
            public float timer;
            public float warningDuration;
            public SpriteRenderer warningRenderer;
            public SpriteRenderer boltRenderer;
        }

        [Header("Scene Wiring")]
        public PlayerMovement player;
        public RespawnController respawn;
        public CameraFollow2D arenaCamera;
        public GameSession session;
        public MidgardRun midgardRun;
        public Collider2D leftArenaGate;
        public Collider2D rightArenaGate;
        public PhysicalGift[] respawnableShrines = Array.Empty<PhysicalGift>();
        public MidgardInteractable[] respawnablePickups = Array.Empty<MidgardInteractable>();
        public Vector3[] shrinePositions = Array.Empty<Vector3>();

        [Header("Visual Renderers & Art")]
        public SpriteRenderer bodyRenderer;
        public SpriteRenderer weakCoreRenderer;
        public SpriteRenderer breathRenderer;
        public SpriteRenderer shadowRenderer;
        public BoxCollider2D weakPointCollider;
        public Sprite dragonBodySprite;
        public Sprite[] flightRightFrames = Array.Empty<Sprite>();
        public Sprite[] flightLeftFrames = Array.Empty<Sprite>();
        public Sprite[] breathFrames = Array.Empty<Sprite>();
        public Sprite[] fireballFrames = Array.Empty<Sprite>();
        public Sprite lightningBoltSprite;
        public Sprite warningSprite;
        public Sprite orbSprite;

        [Header("Audio")]
        public AudioClip roarClip;
        public AudioClip fireballClip;
        public AudioClip slamClip;
        public AudioClip defeatClip;

        [Header("Arena & Balance")]
        public float arenaLeft = 136f;
        public float arenaRight = 168f;
        public float floorY = 1.0f;
        public Vector2 leftHighPerch = new Vector2(146.0f, 5.8f);
        public Vector2 rightHighPerch = new Vector2(158.0f, 5.8f);
        public float baseDragonScale = 4.0f;
        public float encounterCameraSize = 9.6f;
        public int maximumHealth = 24;
        public int maxDamagePerOpening = 6;

        public event Action Changed;

        private const int MaxFireballs = 6;
        private const int MaxBursts = 6;
        private const int MaxShockwaves = 4;
        private const int MaxLightning = 4;

        private struct ImpactBurstSlot
        {
            public bool active;
            public Vector2 position;
            public float timer;
            public SpriteRenderer renderer;
        }

        private readonly FireballSlot[] fireballs = new FireballSlot[MaxFireballs];
        private readonly ImpactBurstSlot[] bursts = new ImpactBurstSlot[MaxBursts];
        private readonly ShockwaveSlot[] shockwaves = new ShockwaveSlot[MaxShockwaves];
        private readonly LightningSlot[] lightnings = new LightningSlot[MaxLightning];

        private BossState state = BossState.Sleep;
        private GameObject hazardPoolRoot;
        private RespawnController subscribedRespawn;
        private AudioSource sfx;
        private SpriteRenderer sweepWarningStrip;
        private float defaultCameraSize = 5.8f;
        private bool cameraDefaultCaptured;
        private bool poolsInitialized;

        private int currentHealth;
        private int announcedPhase = 1;
        private int damageTakenThisOpening;
        private int attackStepIndex;
        private int perchCycleIndex;
        private int currentPerchIndex;
        private int shotsFiredInVolley;
        private bool diveFeintPending;
        private bool impactResolved;
        private bool sweepHitPlayer;
        private float facing = -1f;
        private float stateClock;
        private float shotClock;
        private float hitFlashTimer;
        private float animClock;
        private float defeatElapsed;
        private Vector2 stateStartPos;
        private Vector2 diveTargetPos;
        private Vector2 lockedPerchPos;
        private float sweepDir = 1f;

        public string BossTitle => "HỎA LONG ĐỈNH BÃO";
        public int Health => currentHealth;
        public int MaxHealth => Mathf.Max(1, maximumHealth);
        public int Phase
        {
            get
            {
                int third = Mathf.Max(1, MaxHealth / 3);
                if (currentHealth > third * 2) return 1;
                if (currentHealth > third) return 2;
                return 3;
            }
        }
        public bool ActiveEncounter { get; private set; }
        public bool Vulnerable => ActiveEncounter && !IsDefeated && state == BossState.VulnerablePerch;
        public bool IsDefeated { get; private set; }
        public bool IsSatisfied => IsDefeated;
        public string Hint => "Hãy đánh bại Hỏa Long Đỉnh Bão để giải phóng Phong Ấn Cổ.";

        public int ActiveHazardCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < fireballs.Length; i++) if (fireballs[i].active) count++;
                for (int i = 0; i < shockwaves.Length; i++) if (shockwaves[i].active) count++;
                for (int i = 0; i < lightnings.Length; i++) if (lightnings[i].active) count++;
                if (state == BossState.SweepActive) count++;
                return count;
            }
        }

        private float ArenaCenterX => (arenaLeft + arenaRight) * 0.5f;
        private Vector2 ArenaCameraCenter => new Vector2(ArenaCenterX, floorY + 4.2f);
        private float SpeedScale => Phase == 3 ? 1.22f : Phase == 2 ? 1.08f : 1.0f;

        private void Awake()
        {
            EnsurePoolsAndComponents();
            ResetEncounter();
        }

        private void OnEnable()
        {
            BindRespawn();
        }

        private void OnDisable()
        {
            UnbindRespawn();
        }

        private void OnDestroy()
        {
            if (hazardPoolRoot != null)
            {
                if (Application.isPlaying) Destroy(hazardPoolRoot);
                else DestroyImmediate(hazardPoolRoot);
                hazardPoolRoot = null;
            }
        }

        private void BindRespawn()
        {
            if (respawn != null && subscribedRespawn != respawn)
            {
                UnbindRespawn();
                subscribedRespawn = respawn;
                subscribedRespawn.Respawned += ResetEncounter;
            }
        }

        private void UnbindRespawn()
        {
            if (subscribedRespawn != null)
            {
                subscribedRespawn.Respawned -= ResetEncounter;
                subscribedRespawn = null;
            }
        }

        private void EnsurePoolsAndComponents()
        {
            if (poolsInitialized) return;
            poolsInitialized = true;

            if (arenaCamera != null && !cameraDefaultCaptured)
            {
                defaultCameraSize = arenaCamera.OrthographicSize > 0.1f ? arenaCamera.OrthographicSize : 5.8f;
                cameraDefaultCaptured = true;
            }

            if (weakPointCollider == null)
            {
                weakPointCollider = GetComponent<BoxCollider2D>();
                if (weakPointCollider == null) weakPointCollider = gameObject.AddComponent<BoxCollider2D>();
            }
            weakPointCollider.isTrigger = true;
            weakPointCollider.size = new Vector2(6.4f, 4.8f);

            sfx = GetComponent<AudioSource>();
            if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;

            Sprite fallbackSprite = warningSprite != null ? warningSprite : orbSprite != null ? orbSprite : dragonBodySprite;
            Sprite fbSprite = fireballFrames != null && fireballFrames.Length > 0 ? fireballFrames[0] : fallbackSprite;
            Sprite burstSprite = fireballFrames != null && fireballFrames.Length > 4 ? fireballFrames[4] : fbSprite;
            Sprite boltSprite = lightningBoltSprite != null ? lightningBoltSprite : fallbackSprite;

            hazardPoolRoot = new GameObject("DragonHazardPool");
            // Keep hazards/telegraphs in arena space so boss movement never drags floor reticles/shockwaves
            hazardPoolRoot.transform.SetParent(transform.parent, false);

            for (int i = 0; i < MaxFireballs; i++)
            {
                fireballs[i].renderer = CreatePoolSprite(hazardPoolRoot.transform, "DragonFireball_" + i, fbSprite, "Effects", 14);
                fireballs[i].reticle = CreatePoolSprite(hazardPoolRoot.transform, "FireballReticle_" + i, orbSprite != null ? orbSprite : fallbackSprite, "Effects", 10);
            }

            for (int i = 0; i < MaxBursts; i++)
            {
                bursts[i].renderer = CreatePoolSprite(hazardPoolRoot.transform, "FireballBurst_" + i, burstSprite, "Effects", 15);
            }

            for (int i = 0; i < MaxShockwaves; i++)
            {
                shockwaves[i].renderer = CreatePoolSprite(hazardPoolRoot.transform, "FlameShockwave_" + i, fbSprite, "Effects", 13);
            }

            for (int i = 0; i < MaxLightning; i++)
            {
                lightnings[i].warningRenderer = CreatePoolSprite(hazardPoolRoot.transform, "LightningWarn_" + i, orbSprite != null ? orbSprite : fallbackSprite, "Effects", 9);
                lightnings[i].boltRenderer = CreatePoolSprite(hazardPoolRoot.transform, "LightningBolt_" + i, boltSprite, "Effects", 15);
            }

            sweepWarningStrip = CreatePoolSprite(hazardPoolRoot.transform, "SweepFloorWarning", fallbackSprite, "Effects", 8);
        }

        private static SpriteRenderer CreatePoolSprite(Transform parent, string name, Sprite sprite, string sortingLayer, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        public void ResetEncounter()
        {
            EnsurePoolsAndComponents();
            BindRespawn();

            if (arenaCamera != null && !cameraDefaultCaptured)
            {
                defaultCameraSize = arenaCamera.OrthographicSize > 0.1f ? arenaCamera.OrthographicSize : 5.8f;
                cameraDefaultCaptured = true;
            }

            currentHealth = MaxHealth;
            announcedPhase = 1;
            damageTakenThisOpening = 0;
            attackStepIndex = 0;
            perchCycleIndex = 0;
            currentPerchIndex = 0;
            diveFeintPending = false;
            ActiveEncounter = false;
            IsDefeated = false;
            state = BossState.Sleep;
            stateClock = 0f;
            hitFlashTimer = 0f;
            defeatElapsed = 0f;
            facing = -1f;

            PurgeAllHazards();

            SetGateLocked(false);

            if (arenaCamera != null)
            {
                arenaCamera.FrameEncounter(Vector2.zero, defaultCameraSize, 0f);
                arenaCamera.OrthographicSize = defaultCameraSize;
                arenaCamera.Snap();
            }

            if (respawnableShrines != null)
            {
                for (int i = 0; i < respawnableShrines.Length; i++)
                {
                    if (respawnableShrines[i] == null) continue;
                    Vector3 resetPos = shrinePositions != null && i < shrinePositions.Length
                        ? shrinePositions[i]
                        : respawnableShrines[i].transform.position;
                    respawnableShrines[i].ResetGift(resetPos);
                }
            }

            if (respawnablePickups != null)
            {
                for (int i = 0; i < respawnablePickups.Length; i++)
                {
                    if (respawnablePickups[i] == null) continue;
                    if (shrinePositions != null && i < shrinePositions.Length)
                        respawnablePickups[i].transform.SetPositionAndRotation(shrinePositions[i], Quaternion.identity);
                    respawnablePickups[i].ResetPickup();
                }
            }

            transform.position = new Vector3(arenaRight - 6.5f, floorY + 7.2f, 0f);
            transform.rotation = Quaternion.identity;
            ApplyDragonVisualPose(0f, false);
            Changed?.Invoke();
        }

        public void ActivateEncounter()
        {
            EnsurePoolsAndComponents();
            if (IsDefeated || ActiveEncounter) return;

            if (arenaCamera != null && !cameraDefaultCaptured)
            {
                defaultCameraSize = arenaCamera.OrthographicSize > 0.1f ? arenaCamera.OrthographicSize : 5.8f;
                cameraDefaultCaptured = true;
            }

            ActiveEncounter = true;
            announcedPhase = Phase;
            SetGateLocked(true);

            if (arenaCamera != null)
            {
                arenaCamera.FrameEncounter(ArenaCameraCenter, encounterCameraSize, 1f);
                arenaCamera.Impulse(0.16f, 0.28f);
            }

            PlayClip(roarClip, 0.85f);
            midgardRun?.Notify("HỎA LONG ĐỈNH BÃO THỨC TỈNH!");
            EnterState(BossState.RoarIntro);
            Changed?.Invoke();
        }

        public void ForceEnterVulnerableForTest(int perchIndex = 0)
        {
            EnsurePoolsAndComponents();
            if (!ActiveEncounter && !IsDefeated) ActiveEncounter = true;
            currentPerchIndex = Mathf.Clamp(perchIndex, 0, 2);
            EnterState(BossState.VulnerablePerch);
            Changed?.Invoke();
        }

        public void SpawnHazardForTest()
        {
            EnsurePoolsAndComponents();
            SpawnFireball(new Vector2(ArenaCenterX, floorY + 7f), new Vector2(ArenaCenterX, floorY + 0.5f), 8f);
        }

        public void PurgeAllHazards()
        {
            for (int i = 0; i < fireballs.Length; i++)
            {
                fireballs[i].active = false;
                if (fireballs[i].renderer != null) fireballs[i].renderer.enabled = false;
                if (fireballs[i].reticle != null) fireballs[i].reticle.enabled = false;
            }
            for (int i = 0; i < bursts.Length; i++)
            {
                bursts[i].active = false;
                if (bursts[i].renderer != null) bursts[i].renderer.enabled = false;
            }
            for (int i = 0; i < shockwaves.Length; i++)
            {
                shockwaves[i].active = false;
                if (shockwaves[i].renderer != null) shockwaves[i].renderer.enabled = false;
            }
            for (int i = 0; i < lightnings.Length; i++)
            {
                lightnings[i].active = false;
                if (lightnings[i].warningRenderer != null) lightnings[i].warningRenderer.enabled = false;
                if (lightnings[i].boltRenderer != null) lightnings[i].boltRenderer.enabled = false;
            }
            if (sweepWarningStrip != null) sweepWarningStrip.enabled = false;
            if (breathRenderer != null) breathRenderer.enabled = false;
        }

        public void Hit(int damage)
        {
            if (!Vulnerable || IsDefeated || damage <= 0 || Time.timeScale <= 0f) return;
            if (session != null && session.State != SessionState.Playing) return;

            int remainingAllowance = Mathf.Max(0, maxDamagePerOpening - damageTakenThisOpening);
            if (remainingAllowance <= 0) return;

            int applied = Mathf.Min(damage, remainingAllowance);
            damageTakenThisOpening += applied;
            currentHealth = Mathf.Max(0, currentHealth - applied);
            hitFlashTimer = 0.14f;
            arenaCamera?.Impulse(0.08f, 0.09f);

            if (currentHealth == 0)
            {
                HandleDefeat();
                return;
            }

            int newPhase = Phase;
            if (newPhase > announcedPhase)
            {
                announcedPhase = newPhase;
                PurgeAllHazards();
                PlayClip(roarClip, 0.9f);
                arenaCamera?.Impulse(0.22f, 0.30f);
                midgardRun?.Notify(newPhase == 2
                    ? "Hỏa Long gọi Bão Lửa & Sấm Tím — tận dụng bục đá 2 tầng!"
                    : "Hỏa Long nổi giận tột độ — cẩn thận cú bổ nhào kép!");
                EnterState(BossState.PhaseRoar);
            }
            else if (damageTakenThisOpening >= maxDamagePerOpening)
            {
                EnterState(BossState.Cruise);
            }

            Changed?.Invoke();
        }

        private void HandleDefeat()
        {
            IsDefeated = true;
            state = BossState.Defeated;
            stateClock = 0f;
            defeatElapsed = 0f;
            PurgeAllHazards();

            SetGateLocked(false);

            if (arenaCamera != null)
            {
                arenaCamera.FrameEncounter(Vector2.zero, defaultCameraSize, 0f);
                arenaCamera.Impulse(0.28f, 0.42f);
            }

            PlayClip(defeatClip != null ? defeatClip : roarClip, 0.95f);
            midgardRun?.Notify("Hỏa Long Đỉnh Bão đã gục ngã — Phong Ấn Cổ phía Đông đã mở!");
            Changed?.Invoke();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (session != null && session.State != SessionState.Playing && !IsDefeated) return;

            float dt = Time.deltaTime;
            animClock += dt;
            if (hitFlashTimer > 0f) hitFlashTimer = Mathf.Max(0f, hitFlashTimer - dt);

            if (IsDefeated)
            {
                defeatElapsed += dt;
                if (arenaCamera != null && defeatElapsed < 1.2f)
                {
                    float release = 1f - Mathf.Clamp01(defeatElapsed / 1.0f);
                    arenaCamera.FrameEncounter(ArenaCameraCenter, encounterCameraSize, release);
                }
                ApplyDefeatedVisualPose(defeatElapsed);
                return;
            }

            if (!ActiveEncounter)
            {
                // Keep roosting boss wingbeat alive visually in Play Mode before awakening
                ApplyDragonVisualPose(animClock, false);
                if (player != null && player.enabled &&
                    player.transform.position.x >= arenaLeft + 3.0f &&
                    player.transform.position.x <= arenaRight - 2.0f)
                {
                    ActivateEncounter();
                }
                return;
            }

            if (arenaCamera != null)
            {
                arenaCamera.FrameEncounter(ArenaCameraCenter, encounterCameraSize, 1f);
            }

            stateClock += dt * SpeedScale;
            StepHazards(dt);
            StepBossState(dt);
            ApplyDragonVisualPose(animClock, Vulnerable);
        }

        private void StepBossState(float dt)
        {
            float heroX = player != null ? player.transform.position.x : ArenaCenterX;

            switch (state)
            {
                case BossState.RoarIntro:
                {
                    Vector2 target = new Vector2(ArenaCenterX, floorY + 7.0f);
                    transform.position = Vector2.Lerp(stateStartPos, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stateClock / 1.0f)));
                    FaceToward(heroX);
                    if (stateClock >= 1.1f) EnterState(BossState.Cruise);
                    break;
                }

                case BossState.PhaseRoar:
                {
                    Vector2 target = new Vector2(ArenaCenterX, floorY + 7.2f);
                    transform.position = Vector2.Lerp(stateStartPos, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stateClock / 0.7f)));
                    FaceToward(heroX);
                    if (stateClock >= 1.15f) EnterState(BossState.Cruise);
                    break;
                }

                case BossState.Cruise:
                {
                    float orbitX = ArenaCenterX + Mathf.Sin(animClock * 1.45f) * ((arenaRight - arenaLeft) * 0.28f);
                    float orbitY = floorY + 7.0f + Mathf.Sin(animClock * 2.9f) * 0.45f;
                    transform.position = Vector2.Lerp(transform.position, new Vector2(orbitX, orbitY), 1f - Mathf.Exp(-4.5f * dt));
                    FaceToward(heroX);
                    if (stateClock >= 1.15f) ChooseNextAttack();
                    break;
                }

                case BossState.FireballBarrage:
                {
                    Vector2 hover = new Vector2(Mathf.Clamp(heroX - facing * 5.8f, arenaLeft + 5f, arenaRight - 5f), floorY + 7.0f);
                    transform.position = Vector2.Lerp(transform.position, hover, 1f - Mathf.Exp(-4.2f * dt));
                    FaceToward(heroX);

                    int totalShots = Phase >= 2 ? 4 : 3;
                    shotClock -= dt * SpeedScale;
                    if (stateClock >= 0.55f && shotsFiredInVolley < totalShots && shotClock <= 0f)
                    {
                        float spread = (shotsFiredInVolley - (totalShots - 1) * 0.5f) * 2.1f;
                        float aimX = Mathf.Clamp(heroX + spread, arenaLeft + 2f, arenaRight - 2f);
                        Vector2 muzzle = (Vector2)transform.position + new Vector2(facing * 4.2f, 0.2f);
                        SpawnFireball(muzzle, new Vector2(aimX, floorY + 0.25f), Phase == 3 ? 9.8f : 8.2f);
                        PlayClip(fireballClip, 0.65f);
                        shotsFiredInVolley++;
                        shotClock = 0.36f;
                    }

                    if (shotsFiredInVolley >= totalShots && stateClock >= 2.0f)
                    {
                        EnterState(BossState.Cruise);
                    }
                    break;
                }

                case BossState.SweepWindup:
                {
                    float startEdgeX = sweepDir > 0f ? arenaLeft + 4.2f : arenaRight - 4.2f;
                    Vector2 windupPos = new Vector2(startEdgeX, floorY + 2.85f);
                    transform.position = Vector2.Lerp(stateStartPos, windupPos, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stateClock / 0.6f)));
                    facing = sweepDir;

                    if (sweepWarningStrip != null)
                    {
                        sweepWarningStrip.enabled = true;
                        sweepWarningStrip.transform.position = new Vector3(ArenaCenterX, floorY + 0.45f, 0f);
                        sweepWarningStrip.transform.localScale = new Vector3(arenaRight - arenaLeft - 2f, 0.55f, 1f);
                        float pulse = 0.35f + 0.25f * Mathf.Sin(animClock * 20f);
                        sweepWarningStrip.color = new Color(1f, 0.48f, 0.14f, pulse);
                    }

                    if (stateClock >= 1.0f)
                    {
                        if (sweepWarningStrip != null) sweepWarningStrip.enabled = false;
                        PlayClip(roarClip, 0.72f);
                        EnterState(BossState.SweepActive);
                    }
                    break;
                }

                case BossState.SweepActive:
                {
                    float sweepSpeed = Phase == 3 ? 17.5f : 14.5f;
                    Vector3 pos = transform.position;
                    pos.x += sweepDir * sweepSpeed * dt;
                    pos.y = floorY + 2.85f;
                    transform.position = pos;
                    facing = sweepDir;

                    UpdateBreathVisual(true);
                    if (!sweepHitPlayer && player != null)
                    {
                        Vector2 heroPos = player.transform.position;
                        float flameFrontX = pos.x + sweepDir * 6.5f;
                        float minX = Mathf.Min(pos.x, flameFrontX);
                        float maxX = Mathf.Max(pos.x, flameFrontX);
                        if (heroPos.x >= minX && heroPos.x <= maxX && heroPos.y < floorY + 2.15f)
                        {
                            sweepHitPlayer = true;
                            player.GetComponent<Health>()?.Damage(1);
                        }
                    }

                    bool reachedEnd = sweepDir > 0f ? pos.x >= arenaRight - 4.2f : pos.x <= arenaLeft + 4.2f;
                    if (reachedEnd)
                    {
                        UpdateBreathVisual(false);
                        EnterState(BossState.DiveWindup);
                    }
                    break;
                }

                case BossState.LightningCall:
                {
                    Vector2 apex = new Vector2(ArenaCenterX, floorY + 8.4f);
                    transform.position = Vector2.Lerp(stateStartPos, apex, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stateClock / 0.5f)));
                    FaceToward(heroX);

                    if (!impactResolved && stateClock >= 0.35f)
                    {
                        impactResolved = true;
                        int bolts = Phase == 3 ? 4 : 3;
                        float warnSec = Phase == 3 ? 0.92f : 1.12f;
                        for (int i = 0; i < bolts; i++)
                        {
                            float offset = (i - (bolts - 1) * 0.5f) * 5.2f;
                            float bx = Mathf.Clamp(heroX + offset, arenaLeft + 2.5f, arenaRight - 2.5f);
                            SpawnLightning(bx, warnSec);
                        }
                    }

                    if (stateClock >= 1.9f)
                    {
                        EnterState(BossState.DiveWindup);
                    }
                    break;
                }

                case BossState.DiveWindup:
                {
                    Vector2 prep = new Vector2(diveTargetPos.x - facing * 3.2f, floorY + 7.6f);
                    transform.position = Vector2.Lerp(stateStartPos, prep, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stateClock / 0.65f)));
                    FaceToward(diveTargetPos.x);

                    if (sweepWarningStrip != null)
                    {
                        sweepWarningStrip.enabled = true;
                        sweepWarningStrip.transform.position = new Vector3(diveTargetPos.x, floorY + 0.25f, 0f);
                        sweepWarningStrip.transform.localScale = new Vector3(4.6f, 0.35f, 1f);
                        sweepWarningStrip.color = new Color(1f, 0.35f, 0.16f, 0.5f + 0.3f * Mathf.Sin(animClock * 24f));
                    }

                    if (stateClock >= 0.82f)
                    {
                        if (sweepWarningStrip != null) sweepWarningStrip.enabled = false;
                        EnterState(BossState.DiveImpact);
                    }
                    break;
                }

                case BossState.DiveImpact:
                {
                    float t = Mathf.Clamp01(stateClock / 0.28f);
                    transform.position = Vector2.Lerp(stateStartPos, diveTargetPos, t * t);

                    if (!impactResolved && t >= 0.95f)
                    {
                        impactResolved = true;
                        PlayClip(slamClip != null ? slamClip : fireballClip, 0.85f);
                        arenaCamera?.Impulse(0.19f, 0.22f);

                        if (player != null &&
                            Mathf.Abs(player.transform.position.x - diveTargetPos.x) < 2.6f &&
                            Mathf.Abs(player.transform.position.y - (floorY + 1.0f)) < 1.8f)
                        {
                            player.GetComponent<Health>()?.Damage(1);
                        }

                        if (currentPerchIndex == 0)
                        {
                            SpawnShockwave(diveTargetPos.x - 1.6f, -1f);
                            SpawnShockwave(diveTargetPos.x + 1.6f, 1f);
                        }

                        if (Phase == 3 && diveFeintPending)
                        {
                            SpawnLightning(Mathf.Clamp(diveTargetPos.x - 6.5f, arenaLeft + 2f, arenaRight - 2f), 0.95f);
                            SpawnLightning(Mathf.Clamp(diveTargetPos.x + 6.5f, arenaLeft + 2f, arenaRight - 2f), 0.95f);
                        }
                    }

                    if (stateClock >= 0.36f)
                    {
                        if (diveFeintPending)
                        {
                            diveFeintPending = false;
                            currentPerchIndex = 0;
                            float oppositeX = diveTargetPos.x < ArenaCenterX ? ArenaCenterX + 5.5f : ArenaCenterX - 5.5f;
                            diveTargetPos = new Vector2(oppositeX, floorY + 3.85f);
                            stateStartPos = transform.position;
                            state = BossState.DiveWindup;
                            stateClock = 0f;
                            impactResolved = false;
                        }
                        else
                        {
                            EnterState(BossState.VulnerablePerch);
                        }
                    }
                    break;
                }

                case BossState.VulnerablePerch:
                {
                    transform.position = Vector2.Lerp(transform.position, lockedPerchPos, 1f - Mathf.Exp(-10f * dt));
                    if (Mathf.Abs(heroX - lockedPerchPos.x) > 1.8f) FaceToward(heroX);

                    float windowDuration = Phase == 1 ? 3.25f : Phase == 2 ? 2.85f : 2.65f;
                    if (stateClock >= windowDuration * SpeedScale)
                    {
                        EnterState(BossState.Cruise);
                    }
                    break;
                }
            }
        }

        private void ChooseNextAttack()
        {
            attackStepIndex++;
            if (Phase == 1)
            {
                if (attackStepIndex % 2 == 1)
                {
                    EnterState(BossState.FireballBarrage);
                }
                else
                {
                    currentPerchIndex = 0;
                    diveFeintPending = false;
                    EnterState(BossState.SweepWindup);
                }
            }
            else if (Phase == 2)
            {
                int slot = attackStepIndex % 3;
                if (slot == 1) EnterState(BossState.LightningCall);
                else if (slot == 2) EnterState(BossState.FireballBarrage);
                else EnterState(BossState.SweepWindup);
            }
            else
            {
                int slot = attackStepIndex % 2;
                if (slot == 1) EnterState(BossState.LightningCall);
                else EnterState(BossState.SweepWindup);
            }
        }

        private void EnterState(BossState next)
        {
            state = next;
            stateClock = 0f;
            impactResolved = false;
            sweepHitPlayer = false;
            stateStartPos = transform.position;
            UpdateBreathVisual(false);
            if (sweepWarningStrip != null) sweepWarningStrip.enabled = false;

            float heroX = player != null ? player.transform.position.x : ArenaCenterX;

            if (next == BossState.FireballBarrage)
            {
                shotsFiredInVolley = 0;
                shotClock = 0f;
            }
            else if (next == BossState.SweepWindup)
            {
                sweepDir = heroX >= ArenaCenterX ? -1f : 1f;
            }
            else if (next == BossState.DiveWindup)
            {
                if (Phase == 2)
                {
                    perchCycleIndex = (perchCycleIndex + 1) % 3;
                    currentPerchIndex = perchCycleIndex;
                }
                else
                {
                    currentPerchIndex = 0;
                }

                diveFeintPending = Phase == 3;
                diveTargetPos = ResolvePerchWorldPosition(currentPerchIndex);
            }
            else if (next == BossState.VulnerablePerch)
            {
                damageTakenThisOpening = 0;
                lockedPerchPos = ResolvePerchWorldPosition(currentPerchIndex);
                transform.position = lockedPerchPos;
                FaceToward(heroX);
                if (weakPointCollider != null)
                    weakPointCollider.offset = new Vector2(facing * 1.1f, -1.65f);
            }
        }

        private Vector2 ResolvePerchWorldPosition(int perchIndex)
        {
            if (perchIndex == 1)
            {
                // Colossal dragon hovers directly left of Left Tier-2 so melee connects with head/chest
                return new Vector2(leftHighPerch.x - 4.8f, leftHighPerch.y + 2.4f);
            }
            if (perchIndex == 2)
            {
                // Colossal dragon hovers directly right of Right Tier-2 so melee connects with head/chest
                return new Vector2(rightHighPerch.x + 4.8f, rightHighPerch.y + 2.4f);
            }

            float targetX = player != null
                ? Mathf.Clamp(player.transform.position.x, arenaLeft + 6.5f, arenaRight - 6.5f)
                : ArenaCenterX;
            return new Vector2(targetX, floorY + 3.85f);
        }

        private void SpawnFireball(Vector2 origin, Vector2 targetGround, float speed)
        {
            for (int i = 0; i < fireballs.Length; i++)
            {
                if (fireballs[i].active) continue;
                Vector2 dir = (targetGround - origin).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
                fireballs[i].active = true;
                fireballs[i].position = origin;
                fireballs[i].velocity = dir * speed;
                fireballs[i].life = 3.5f;
                fireballs[i].targetGround = targetGround;

                if (fireballs[i].renderer != null)
                {
                    fireballs[i].renderer.enabled = true;
                    fireballs[i].renderer.transform.position = origin;
                    fireballs[i].renderer.transform.localScale = Vector3.one * 0.90f;
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    fireballs[i].renderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                }
                if (fireballs[i].reticle != null)
                {
                    fireballs[i].reticle.enabled = true;
                    fireballs[i].reticle.transform.position = new Vector3(targetGround.x, floorY + 0.16f, 0f);
                    fireballs[i].reticle.transform.localScale = new Vector3(1.45f, 0.36f, 1f);
                    fireballs[i].reticle.color = new Color(1f, 0.45f, 0.12f, 0.72f);
                }
                return;
            }
        }

        private void SpawnShockwave(float startX, float dir)
        {
            for (int i = 0; i < shockwaves.Length; i++)
            {
                if (shockwaves[i].active) continue;
                shockwaves[i].active = true;
                shockwaves[i].x = startX;
                shockwaves[i].dir = dir;
                shockwaves[i].life = 3.2f;
                if (shockwaves[i].renderer != null)
                {
                    shockwaves[i].renderer.enabled = true;
                    shockwaves[i].renderer.flipX = dir < 0f;
                    shockwaves[i].renderer.transform.localScale = new Vector3(1.15f, 0.72f, 1f);
                    shockwaves[i].renderer.color = new Color(1f, 0.62f, 0.22f, 0.95f);
                    shockwaves[i].renderer.transform.position = new Vector3(startX, floorY + 0.56f, 0f);
                }
                return;
            }
        }

        private void SpawnImpactBurst(Vector2 pos)
        {
            if (fireballFrames == null || fireballFrames.Length <= 4) return;
            for (int i = 0; i < bursts.Length; i++)
            {
                if (bursts[i].active) continue;
                bursts[i].active = true;
                bursts[i].position = pos;
                bursts[i].timer = 0f;
                if (bursts[i].renderer != null)
                {
                    bursts[i].renderer.enabled = true;
                    bursts[i].renderer.sprite = fireballFrames[4];
                    bursts[i].renderer.transform.position = pos;
                    bursts[i].renderer.transform.localScale = Vector3.one * 1.65f;
                    bursts[i].renderer.color = new Color(1f, 0.85f, 0.5f, 0.95f);
                }
                return;
            }
        }

        private void SpawnLightning(float strikeX, float warningDuration)
        {
            for (int i = 0; i < lightnings.Length; i++)
            {
                if (lightnings[i].active) continue;
                lightnings[i].active = true;
                lightnings[i].struck = false;
                lightnings[i].x = strikeX;
                lightnings[i].timer = 0f;
                lightnings[i].warningDuration = warningDuration;
                if (lightnings[i].warningRenderer != null)
                {
                    lightnings[i].warningRenderer.enabled = true;
                    lightnings[i].warningRenderer.transform.position = new Vector3(strikeX, floorY + 4.8f, 0f);
                    lightnings[i].warningRenderer.transform.localScale = new Vector3(0.55f, 9.6f, 1f);
                    lightnings[i].warningRenderer.color = new Color(0.78f, 0.36f, 1f, 0.42f);
                }
                if (lightnings[i].boltRenderer != null)
                {
                    lightnings[i].boltRenderer.enabled = false;
                }
                return;
            }
        }

        private void StepHazards(float dt)
        {
            int flightCount = fireballFrames != null ? Mathf.Min(4, fireballFrames.Length) : 0;

            for (int i = 0; i < fireballs.Length; i++)
            {
                if (!fireballs[i].active) continue;
                fireballs[i].position += fireballs[i].velocity * dt;
                fireballs[i].life -= dt;

                if (fireballs[i].renderer != null)
                {
                    if (flightCount > 0)
                    {
                        int frame = Mathf.FloorToInt(animClock * 16f) % flightCount;
                        fireballs[i].renderer.sprite = fireballFrames[frame];
                    }
                    fireballs[i].renderer.transform.position = fireballs[i].position;
                }

                if (player != null && Vector2.Distance(player.transform.position, fireballs[i].position) < 0.85f)
                {
                    player.GetComponent<Health>()?.Damage(1);
                    SpawnImpactBurst(fireballs[i].position);
                    DeactivateFireball(i);
                    continue;
                }

                if (fireballs[i].life <= 0f ||
                    fireballs[i].position.y <= floorY + 0.05f ||
                    fireballs[i].position.x < arenaLeft - 2f ||
                    fireballs[i].position.x > arenaRight + 2f)
                {
                    SpawnImpactBurst(new Vector2(fireballs[i].position.x, Mathf.Max(floorY + 0.45f, fireballs[i].position.y)));
                    DeactivateFireball(i);
                }
            }

            for (int i = 0; i < bursts.Length; i++)
            {
                if (!bursts[i].active) continue;
                bursts[i].timer += dt;
                float burstDuration = 0.28f;
                int offset = Mathf.Clamp(Mathf.FloorToInt((bursts[i].timer / burstDuration) * 4f), 0, 3);
                if (bursts[i].renderer != null && fireballFrames != null && 4 + offset < fireballFrames.Length)
                {
                    bursts[i].renderer.sprite = fireballFrames[4 + offset];
                }
                if (bursts[i].timer >= burstDuration)
                {
                    bursts[i].active = false;
                    if (bursts[i].renderer != null) bursts[i].renderer.enabled = false;
                }
            }

            for (int i = 0; i < shockwaves.Length; i++)
            {
                if (!shockwaves[i].active) continue;
                shockwaves[i].x += shockwaves[i].dir * 6.8f * dt;
                shockwaves[i].life -= dt;
                if (shockwaves[i].renderer != null)
                {
                    if (flightCount > 0)
                    {
                        int frame = Mathf.FloorToInt(animClock * 16f) % flightCount;
                        shockwaves[i].renderer.sprite = fireballFrames[frame];
                    }
                    shockwaves[i].renderer.transform.position = new Vector3(shockwaves[i].x, floorY + 0.56f, 0f);
                }

                if (player != null &&
                    Mathf.Abs(player.transform.position.x - shockwaves[i].x) < 0.78f &&
                    player.transform.position.y < floorY + 1.35f)
                {
                    player.GetComponent<Health>()?.Damage(1);
                    shockwaves[i].active = false;
                    if (shockwaves[i].renderer != null) shockwaves[i].renderer.enabled = false;
                    continue;
                }

                if (shockwaves[i].life <= 0f || shockwaves[i].x <= arenaLeft + 0.5f || shockwaves[i].x >= arenaRight - 0.5f)
                {
                    shockwaves[i].active = false;
                    if (shockwaves[i].renderer != null) shockwaves[i].renderer.enabled = false;
                }
            }

            for (int i = 0; i < lightnings.Length; i++)
            {
                if (!lightnings[i].active) continue;
                lightnings[i].timer += dt;

                if (!lightnings[i].struck)
                {
                    if (lightnings[i].warningRenderer != null)
                    {
                        float alpha = 0.28f + 0.30f * Mathf.Sin(animClock * 22f);
                        lightnings[i].warningRenderer.transform.position = new Vector3(lightnings[i].x, floorY + 0.25f, 0f);
                        lightnings[i].warningRenderer.transform.localScale = new Vector3(1.5f, 0.45f, 1f);
                        lightnings[i].warningRenderer.color = new Color(0.82f, 0.42f, 1f, alpha);
                    }
                    if (lightnings[i].timer >= lightnings[i].warningDuration)
                    {
                        lightnings[i].struck = true;
                        lightnings[i].timer = 0f;
                        arenaCamera?.Impulse(0.11f, 0.14f);
                        if (lightnings[i].warningRenderer != null) lightnings[i].warningRenderer.enabled = false;
                        if (lightnings[i].boltRenderer != null)
                        {
                            lightnings[i].boltRenderer.enabled = true;
                            lightnings[i].boltRenderer.transform.position = new Vector3(lightnings[i].x, floorY + 4.4f, 0f);
                            lightnings[i].boltRenderer.transform.localScale = new Vector3(2.8f, 3.6f, 1f);
                            lightnings[i].boltRenderer.color = new Color(0.92f, 0.78f, 1f, 0.96f);
                        }
                        if (player != null && Mathf.Abs(player.transform.position.x - lightnings[i].x) <= 0.85f)
                        {
                            player.GetComponent<Health>()?.Damage(1);
                        }
                    }
                }
                else if (lightnings[i].timer >= 0.22f)
                {
                    lightnings[i].active = false;
                    if (lightnings[i].boltRenderer != null) lightnings[i].boltRenderer.enabled = false;
                }
            }
        }

        private void DeactivateFireball(int index)
        {
            fireballs[index].active = false;
            if (fireballs[index].renderer != null) fireballs[index].renderer.enabled = false;
            if (fireballs[index].reticle != null) fireballs[index].reticle.enabled = false;
        }

        private void UpdateBreathVisual(bool activeBreath)
        {
            if (breathRenderer == null) return;
            breathRenderer.enabled = activeBreath && fireballFrames != null && fireballFrames.Length > 0;
            if (!breathRenderer.enabled) return;

            int flightCount = Mathf.Min(4, fireballFrames.Length);
            int frame = Mathf.FloorToInt(animClock * 18f) % flightCount;
            breathRenderer.sprite = fireballFrames[frame];
            breathRenderer.flipX = facing < 0f; // Flame_00..03 face RIGHT (+X) natively
            breathRenderer.transform.localPosition = new Vector3(facing * 5.8f, -1.25f, 0f);
            breathRenderer.transform.localScale = new Vector3(3.4f, 1.35f, 1f);
            breathRenderer.color = new Color(1f, 0.78f, 0.38f, 0.92f);
        }

        private void FaceToward(float worldX)
        {
            float delta = worldX - transform.position.x;
            if (Mathf.Abs(delta) > 0.25f) facing = Mathf.Sign(delta);
        }

        private void ApplyDragonVisualPose(float clock, bool isVulnerable)
        {
            bool useBreathSprite = (state == BossState.SweepActive || state == BossState.SweepWindup || state == BossState.RoarIntro) &&
                                   breathFrames != null && breathFrames.Length > 0;
            bool hasDirectionalFlight = (flightRightFrames != null && flightRightFrames.Length > 0) &&
                                        (flightLeftFrames != null && flightLeftFrames.Length > 0);

            float tilt = 0f;
            if (state == BossState.DiveWindup) tilt = facing * 18f;
            else if (state == BossState.DiveImpact) tilt = -facing * 24f;
            else if (isVulnerable) tilt = -facing * 5f;

            float breathScaleAdjust = useBreathSprite ? 0.96f : 1.0f;
            float idlePulse = isVulnerable ? 0.02f * Mathf.Sin(clock * 5f) : 0.025f * Mathf.Sin(clock * 4.5f);
            float scaleX = baseDragonScale * breathScaleAdjust;
            float scaleY = baseDragonScale * breathScaleAdjust * (1f + idlePulse);

            if (bodyRenderer != null)
            {
                bodyRenderer.enabled = true;
                if (useBreathSprite)
                {
                    int bIdx;
                    if (state == BossState.SweepWindup)
                    {
                        bIdx = Mathf.Clamp(Mathf.FloorToInt(stateClock * 3f), 0, Mathf.Min(1, breathFrames.Length - 1));
                    }
                    else if (state == BossState.SweepActive && breathFrames.Length >= 6)
                    {
                        // Loop roaring active flame cone frames 02..05 continuously throughout the sweep
                        bIdx = 2 + (Mathf.FloorToInt(stateClock * 12f) % 4);
                    }
                    else
                    {
                        bIdx = Mathf.Min(2, breathFrames.Length - 1);
                    }
                    bodyRenderer.sprite = breathFrames[bIdx];
                    bodyRenderer.flipX = facing > 0f; // FireDragon_Breath faces LEFT natively
                }
                else if (hasDirectionalFlight)
                {
                    Sprite[] frames = facing >= 0f ? flightRightFrames : flightLeftFrames;
                    float fps = state == BossState.Sleep ? 6f : isVulnerable ? 8f : 12f;
                    int fIdx = (state == BossState.DiveWindup || state == BossState.DiveImpact)
                        ? 2 % frames.Length
                        : Mathf.FloorToInt(clock * fps) % frames.Length;
                    bodyRenderer.sprite = frames[fIdx];
                    bodyRenderer.flipX = false;
                }
                else
                {
                    if (dragonBodySprite != null && bodyRenderer.sprite == null) bodyRenderer.sprite = dragonBodySprite;
                    bodyRenderer.flipX = facing < 0f;
                }

                bodyRenderer.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                bodyRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);

                Color phaseTint = Phase == 1
                    ? Color.white
                    : Phase == 2
                        ? new Color(1f, 0.90f, 0.78f, 1f)
                        : new Color(1f, 0.78f, 0.64f, 1f);

                if (hitFlashTimer > 0f)
                    bodyRenderer.color = new Color(1f, 0.96f, 0.82f, 1f);
                else if (isVulnerable)
                    bodyRenderer.color = Color.Lerp(phaseTint, new Color(0.75f, 1f, 0.95f, 1f), 0.30f + 0.18f * Mathf.Sin(clock * 10f));
                else
                    bodyRenderer.color = phaseTint;
            }

            if (weakPointCollider != null)
            {
                weakPointCollider.offset = new Vector2(facing * 1.1f, -1.65f);
            }

            if (weakCoreRenderer != null)
            {
                weakCoreRenderer.enabled = ActiveEncounter && !IsDefeated && isVulnerable;
                weakCoreRenderer.transform.localPosition = new Vector3(facing * 1.15f, -0.55f, 0f);
                float corePulse = 1.25f + 0.22f * Mathf.Sin(clock * 14f);
                weakCoreRenderer.transform.localScale = Vector3.one * corePulse;
                weakCoreRenderer.color = new Color(0.45f, 1f, 0.92f, 0.90f);
            }

            if (shadowRenderer != null)
            {
                shadowRenderer.enabled = ActiveEncounter && !IsDefeated;
                float heightAboveFloor = Mathf.Max(0f, transform.position.y - floorY);
                float shadowScale = Mathf.Lerp(6.8f, 3.4f, Mathf.Clamp01(heightAboveFloor / 10f));
                shadowRenderer.transform.position = new Vector3(transform.position.x, floorY + 0.08f, 0f);
                shadowRenderer.transform.localScale = new Vector3(shadowScale, 0.55f, 1f);
                shadowRenderer.color = new Color(0.04f, 0.03f, 0.08f, Mathf.Lerp(0.55f, 0.20f, Mathf.Clamp01(heightAboveFloor / 10f)));
            }
        }

        private void SetGateLocked(bool locked)
        {
            ApplyGateState(leftArenaGate, locked);
            ApplyGateState(rightArenaGate, locked);
        }

        private static void ApplyGateState(Collider2D gate, bool locked)
        {
            if (gate == null) return;
            gate.enabled = locked;
            var sr = gate.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = locked;
        }

        private void ApplyDefeatedVisualPose(float t)
        {
            Vector3 targetRest = new Vector3(transform.position.x, floorY + 2.4f, 0f);
            transform.position = Vector3.Lerp(transform.position, targetRest, 1f - Mathf.Exp(-5f * Time.deltaTime));
            float fade = 1f - Mathf.Clamp01((t - 0.8f) / 1.8f);

            if (bodyRenderer != null)
            {
                bodyRenderer.color = new Color(0.62f, 0.58f, 0.68f, fade);
                bodyRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, -facing * 16f);
            }
            if (weakCoreRenderer != null) weakCoreRenderer.enabled = false;
            if (shadowRenderer != null) shadowRenderer.enabled = fade > 0.05f;
        }

        private void PlayClip(AudioClip clip, float volume)
        {
            if (clip == null || sfx == null || PlayerPrefs.GetInt("Nordic_Audio_Muted", 0) == 1) return;
            sfx.PlayOneShot(clip, volume);
        }
    }
}
