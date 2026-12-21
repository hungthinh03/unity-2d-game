using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Rồng lửa bay song song phía trên từ mốc >=200m, mỗi 3–4s thả 1 cầu lửa về phía Woody;
    /// sau đợt 3 cú lửa, rồng hạ thấp hở điểm yếu để người chơi ném trúng đầu (+100 điểm).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class FireDragonBoss : MonoBehaviour
    {
        private enum BossState
        {
            Dormant,
            Cruising,
            Vulnerable,
            DefeatedFall
        }

        [Header("Dragon Parameters")]
        [SerializeField] private float cruiseAltitude = 2.65f;
        [SerializeField] private float vulnerableAltitude = 0.85f;
        [SerializeField] private float leadDistance = 8.4f;
        [SerializeField] private float dropIntervalMin = 3.0f;
        [SerializeField] private float dropIntervalMax = 4.0f;
        [SerializeField] private float vulnerableDuration = 3.8f;
        [SerializeField] private float respawnCooldown = 14f;

        [Header("Scene References")]
        [SerializeField] private ARGameSession session;
        [SerializeField] private ARWoodyPuppetController woody;
        [SerializeField] private ARObstacleSpawner spawner;
        [SerializeField] private ARBurstPool burstPool;
        [SerializeField] private AudioClip dragonDefeatClip;

        private SpriteRenderer sr;
        private AudioSource sfx;

        private BossState state = BossState.Dormant;
        private float dropTimer;
        private int fireballsInWave;
        private float vulnerableTimer;
        private float cooldownTimer;
        private float bobPhase;
        private float fallVelocityY;

        public bool IsVulnerable => state == BossState.Vulnerable;
        public bool IsActiveInSky => state == BossState.Cruising || state == BossState.Vulnerable;

        public Bounds HeadHitBounds
        {
            get
            {
                Vector3 headCenter = transform.position + new Vector3(-1.35f, -0.15f, 0f);
                return new Bounds(headCenter, new Vector3(1.9f, 1.5f, 1f));
            }
        }

        public Bounds SwoopBodyBounds => sr != null
            ? new Bounds(transform.position, sr.bounds.size * 0.72f)
            : new Bounds(transform.position, new Vector3(2.8f, 1.4f, 1f));

        public void Configure(
            Sprite dragonSprite,
            ARGameSession gameSession,
            ARWoodyPuppetController player,
            ARObstacleSpawner obstacleSpawner,
            ARBurstPool vfxPool,
            AudioClip defeatAudio)
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            sr.sprite = dragonSprite;
            sr.flipX = true;
            sr.sortingOrder = 13;
            float scale = dragonSprite != null ? 2.55f / Mathf.Max(0.1f, dragonSprite.bounds.size.y) : 1f;
            transform.localScale = new Vector3(scale, scale, 1f);

            session = gameSession;
            woody = player;
            spawner = obstacleSpawner;
            burstPool = vfxPool;
            dragonDefeatClip = defeatAudio;
            ResetBoss();
        }

        public void ResetBoss()
        {
            state = BossState.Dormant;
            fireballsInWave = 0;
            dropTimer = 1.8f;
            vulnerableTimer = 0f;
            cooldownTimer = 0f;
            fallVelocityY = 0f;
            transform.rotation = Quaternion.identity;
            if (sr != null)
            {
                sr.color = Color.white;
                sr.enabled = false;
            }
            gameObject.SetActive(true);
        }

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            sfx = GetComponent<AudioSource>();
            if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
        }

        private void Update()
        {
            if (session == null || woody == null || !session.IsPlaying || session.IsPaused || session.IsGameOver)
                return;

            float dt = Time.deltaTime;
            bobPhase += dt * 3.1f;

            switch (state)
            {
                case BossState.Dormant:
                    if (ARDifficulty.CanSpawnFireDragon(session.DistanceMeters))
                    {
                        if (cooldownTimer > 0f)
                        {
                            cooldownTimer -= dt;
                        }
                        else
                        {
                            BeginWave();
                        }
                    }
                    break;

                case BossState.Cruising:
                    HoverWithPlayer(cruiseAltitude, leadDistance + Mathf.Sin(bobPhase * 0.45f) * 1.4f, dt);
                    if (spawner != null && spawner.ActiveQuizObstacle != null)
                    {
                        if (dropTimer < 1.2f) dropTimer = 1.2f;
                        break;
                    }
                    dropTimer -= dt;
                    if (dropTimer <= 0f)
                    {
                        DropFireballAheadOfWoody();
                        fireballsInWave++;
                        if (fireballsInWave >= 3)
                        {
                            state = BossState.Vulnerable;
                            vulnerableTimer = vulnerableDuration;
                        }
                        else
                        {
                            dropTimer = Random.Range(dropIntervalMin, dropIntervalMax);
                        }
                    }
                    break;

                case BossState.Vulnerable:
                    HoverWithPlayer(vulnerableAltitude, 6.2f, dt);
                    if (sr != null)
                    {
                        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 12f);
                        sr.color = Color.Lerp(Color.white, new Color(1f, 0.72f, 0.4f, 1f), pulse);
                    }
                    vulnerableTimer -= dt;
                    if (vulnerableTimer <= 0f)
                    {
                        if (sr != null) sr.color = Color.white;
                        fireballsInWave = 0;
                        dropTimer = 2.4f;
                        state = BossState.Cruising;
                    }
                    break;

                case BossState.DefeatedFall:
                    fallVelocityY -= 14f * dt;
                    transform.position += new Vector3(woody.CurrentRunSpeed * 0.5f * dt, fallVelocityY * dt, 0f);
                    transform.Rotate(0f, 0f, -140f * dt);
                    if (transform.position.y < -6.5f)
                    {
                        cooldownTimer = respawnCooldown;
                        state = BossState.Dormant;
                        transform.rotation = Quaternion.identity;
                        if (sr != null) sr.enabled = false;
                    }
                    break;
            }
        }

        private void BeginWave()
        {
            fireballsInWave = 0;
            dropTimer = 2.2f;
            state = BossState.Cruising;
            transform.rotation = Quaternion.identity;
            if (sr != null)
            {
                sr.color = Color.white;
                sr.enabled = true;
            }
            transform.position = new Vector3(woody.transform.position.x + leadDistance + 8f, cruiseAltitude, 0f);
        }

        private void HoverWithPlayer(float targetY, float targetLeadX, float dt)
        {
            Vector3 desired = new Vector3(
                woody.transform.position.x + targetLeadX,
                targetY + Mathf.Sin(bobPhase) * 0.25f,
                0f);
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-3.5f * dt));
        }

        private void DropFireballAheadOfWoody()
        {
            float dropX = woody.transform.position.x + woody.CurrentRunSpeed * 0.92f;
            float dropY = Mathf.Max(transform.position.y - 0.5f, 2.0f);
            spawner?.SpawnDragonFireball(new Vector3(dropX, dropY, 0f));
        }

        public bool TryHitDragonHead(Vector3 hitPos)
        {
            if (state != BossState.Vulnerable) return false;
            if (!HeadHitBounds.Contains(hitPos)) return false;

            state = BossState.DefeatedFall;
            fallVelocityY = 3.2f;
            if (sr != null) sr.color = new Color(1f, 0.55f, 0.4f, 1f);
            if (burstPool != null)
            {
                burstPool.SpawnImpactBurst(transform.position, new Color(1f, 0.72f, 0.28f, 1f), 2.1f);
                burstPool.SpawnShatterDebris(transform.position, Color.white, 10, 0.25f);
            }
            session.RegisterDragonDefeated();
            if (dragonDefeatClip != null && sfx != null && PlayerPrefs.GetInt("Nordic_Audio_Muted", 0) == 0)
            {
                sfx.PlayOneShot(dragonDefeatClip, 0.85f);
            }
            return true;
        }

        public bool TryStrikeByHaki()
        {
            if (state != BossState.Cruising && state != BossState.Vulnerable) return false;

            state = BossState.DefeatedFall;
            fallVelocityY = 3.8f;
            if (sr != null) sr.color = new Color(1f, 0.25f, 0.20f, 1f);
            if (burstPool != null)
            {
                burstPool.SpawnImpactBurst(transform.position, new Color(1f, 0.14f, 0.16f, 1f), 2.6f);
                burstPool.SpawnImpactBurst(transform.position, new Color(0.10f, 0.01f, 0.03f, 1f), 2.1f);
                burstPool.SpawnShatterDebris(transform.position, new Color(1f, 0.75f, 0.55f, 1f), 10, 0.30f);
            }
            session?.RegisterDragonDefeated();
            if (dragonDefeatClip != null && sfx != null && PlayerPrefs.GetInt("Nordic_Audio_Muted", 0) == 0)
            {
                sfx.PlayOneShot(dragonDefeatClip, 0.92f);
            }
            return true;
        }
    }
}
