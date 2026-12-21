using System;
using System.Collections.Generic;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Quản lý Object Pooling cho chướng ngại vật, đạn ném, tim hồi phục và kiểm tra va chạm theo bảng độ khó.
    /// </summary>
    public sealed class ARObstacleSpawner : MonoBehaviour
    {
        [SerializeField] private float groundY = -2.75f;
        [SerializeField] private float spawnLeadX = 18.5f;

        [Header("Scene References")]
        [SerializeField] private ARGameSession session;
        [SerializeField] private ARWoodyPuppetController woody;
        [SerializeField] private FireDragonBoss dragon;
        [SerializeField] private ARBurstPool burstPool;
        [SerializeField] private ARObstacleArtSet obstacleArt;
        [SerializeField] private Sprite axeSprite;
        [SerializeField] private Sprite snowballSprite;
        [SerializeField] private AudioClip shatterClip;
        [SerializeField] private AudioClip fireballClip;
        [SerializeField] private AudioClip heartClip;
        [SerializeField] private AudioClip hakiClip;
        [SerializeField] private ARHakiWaveVfx hakiWaveVfx;

        private AudioSource sfxSource;

        private ARObjectPool<ARObstacle> obstaclePool;
        private ARObjectPool<ARProjectile> projectilePool;
        private readonly List<ARObstacle> activeObstacles = new List<ARObstacle>(24);
        private readonly List<ARProjectile> activeProjectiles = new List<ARProjectile>(16);

        private float nextObstacleMeter = 16f;
        private float nextHeartMeter = 100f;
        private float nextBoatMeter = ARDifficulty.FirstBoatMinMeters;
        private int throwToggle;
        private string lastHintEvent;
        private float lastHintTimer;
        private ARObstacle trackedQuizWall;
        private float quizRemainingSeconds;
        private bool hakiWaveActive;
        private float hakiWaveElapsed;
        private float hakiWaveOriginX;
        private int hakiWaveDestroyedCount;
        private int hakiWaveBonusPoints;
        private bool hakiStruckDragonThisCast;

        public event Action<ARQuizAnswer, bool, ARQuizQuestion> QuizResolved;

        public string ActiveBannerNotice => lastHintTimer > 0f ? lastHintEvent : null;
        public ARObstacle ActiveQuizObstacle { get; private set; }
        public bool IsHakiWaveActive => hakiWaveActive;
        public float QuizRemainingSeconds => ActiveQuizObstacle != null ? Mathf.Max(0f, quizRemainingSeconds) : 0f;
        public float QuizTimeNormalized => ActiveQuizObstacle != null ? Mathf.Clamp01(quizRemainingSeconds / ARDifficulty.QuizDurationSeconds) : 0f;

        public void Configure(
            ARGameSession gameSession,
            ARWoodyPuppetController player,
            FireDragonBoss dragonBoss,
            ARBurstPool vfxPool,
            ARObstacleArtSet artSet,
            Sprite projectileAxe,
            Sprite projectileSnowball,
            AudioClip breakAudio,
            AudioClip fireballAudio,
            AudioClip pickupAudio,
            float floorY)
        {
            session = gameSession;
            woody = player;
            dragon = dragonBoss;
            burstPool = vfxPool;
            obstacleArt = artSet;
            axeSprite = projectileAxe;
            snowballSprite = projectileSnowball;
            shatterClip = breakAudio;
            fireballClip = fireballAudio;
            heartClip = pickupAudio;
            groundY = floorY;

            obstaclePool = new ARObjectPool<ARObstacle>(CreateObstacleInstance, prewarmCount: 14);
            projectilePool = new ARObjectPool<ARProjectile>(CreateProjectileInstance, prewarmCount: 10);
            SubscribeWoodyBoatEvents();
        }

        public void ConfigureHaki(ARHakiWaveVfx waveVfx, AudioClip waveClip)
        {
            hakiWaveVfx = waveVfx;
            hakiClip = waveClip;
        }

        public void ResetSpawner()
        {
            for (int i = activeObstacles.Count - 1; i >= 0; i--)
            {
                if (activeObstacles[i] != null) activeObstacles[i].Despawn();
            }
            activeObstacles.Clear();

            for (int i = activeProjectiles.Count - 1; i >= 0; i--)
            {
                if (activeProjectiles[i] != null) activeProjectiles[i].Despawn();
            }
            activeProjectiles.Clear();

            nextObstacleMeter = 16f;
            nextHeartMeter = ARDifficulty.HeartPickupIntervalMeters;
            nextBoatMeter = ARDifficulty.RollFirstBoatMeter();
            ActiveQuizObstacle = null;
            trackedQuizWall = null;
            quizRemainingSeconds = 0f;
            hakiWaveActive = false;
            hakiWaveElapsed = 0f;
            hakiWaveDestroyedCount = 0;
            hakiWaveBonusPoints = 0;
            hakiStruckDragonThisCast = false;
            hakiWaveVfx?.ResetWave();
            lastHintTimer = 0f;
            lastHintEvent = null;
        }

        public void TriggerHakiWave()
        {
            Vector3 origin = woody != null
                ? woody.transform.position + new Vector3(0.2f, 1.0f, 0f)
                : Vector3.zero;
            hakiWaveActive = true;
            hakiWaveElapsed = 0f;
            hakiWaveOriginX = origin.x;
            hakiWaveDestroyedCount = 0;
            hakiWaveBonusPoints = 0;
            hakiStruckDragonThisCast = false;

            Transform activeDragonTr = dragon != null && dragon.IsActiveInSky ? dragon.transform : null;
            hakiWaveVfx?.PlayWave(origin, activeDragonTr);
            woody?.GrantHakiImmunity(1.1f);
            burstPool?.SpawnImpactBurst(origin, new Color(1f, 0.14f, 0.16f, 1f), 2.5f);
            burstPool?.SpawnImpactBurst(origin, new Color(0.10f, 0.01f, 0.03f, 1f), 1.9f);
            burstPool?.TriggerCameraShake(0.38f, 0.45f);
            PlaySfx(hakiClip != null ? hakiClip : shatterClip, 0.95f);
            PlaySfx(fireballClip, 0.65f);

            if (session != null)
            {
                nextObstacleMeter = Mathf.Max(nextObstacleMeter, session.DistanceMeters + 10.5f);
            }

            ShowBanner("HAKI BÁ VƯƠNG!!", 2.2f);
            DestroyHazardsWithinWaveRadius(3.5f);
        }

        public void ShowHakiCooldownBanner(int secondsRemaining)
        {
            ShowBanner($"HAKI ĐANG HỒI: {secondsRemaining}s", 1.25f);
        }

        public bool TrySpawnPlayerProjectile(Vector3 startPos, Vector2 velocity)
        {
            if (session == null || projectilePool == null || !session.TryConsumeAmmo())
                return false;

            bool useAxe = (throwToggle++ % 2) == 0 || snowballSprite == null;
            var proj = projectilePool.Rent();
            proj.Launch(
                useAxe ? axeSprite : snowballSprite,
                useAxe ? ARProjectileKind.Axe : ARProjectileKind.Snowball,
                startPos,
                velocity,
                ReleaseProjectile);
            activeProjectiles.Add(proj);
            return true;
        }

        public void SpawnDragonFireball(Vector3 worldPos)
        {
            if (obstaclePool == null || obstacleArt == null) return;
            var fb = obstaclePool.Rent();
            fb.Activate(
                ARObstacleKind.Fireball,
                obstacleArt,
                worldPos,
                groundY,
                false,
                default,
                ReleaseObstacle);
            activeObstacles.Add(fb);
            PlaySfx(fireballClip, 0.55f);
        }

        public bool TryAnswerActiveQuiz(ARQuizAnswer chosen, out bool wasCorrect)
        {
            wasCorrect = false;
            var obs = ActiveQuizObstacle;
            if (obs == null || !obs.HasActiveQuiz) return false;
            if (!obs.TrySubmitQuizAnswer(chosen, out wasCorrect)) return false;

            ARQuizQuestion q = obs.Quiz;
            if (wasCorrect)
            {
                session?.RegisterWallBroken();
                ShowBanner("CHÍNH XÁC! PHÁ TƯỜNG +25", 1.8f);
                burstPool?.SpawnImpactBurst(obs.WorldBounds.center, new Color(0.45f, 1f, 0.65f, 1f), 1.5f);
                burstPool?.SpawnShatterDebris(obs.WorldBounds.center, Color.white, 10, 0.18f);
                PlaySfx(shatterClip, 0.85f);
            }
            else
            {
                woody?.TakeHit(1);
                ShowBanner("SAI ĐÁP ÁN! -1 TIM", 1.8f);
                burstPool?.SpawnImpactBurst(obs.WorldBounds.center, new Color(1f, 0.3f, 0.25f, 1f), 1.3f);
            }

            ActiveQuizObstacle = null;
            trackedQuizWall = null;
            quizRemainingSeconds = 0f;
            if (session != null) nextObstacleMeter = Mathf.Max(nextObstacleMeter, session.DistanceMeters + 10.5f);
            QuizResolved?.Invoke(chosen, wasCorrect, q);
            return true;
        }

        private void Awake()
        {
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            EnsurePools();
            SubscribeWoodyBoatEvents();
        }

        private void OnDestroy()
        {
            if (woody != null) woody.BoatHitAbsorbed -= HandleBoatHitAbsorbed;
        }

        private void SubscribeWoodyBoatEvents()
        {
            if (woody == null) return;
            woody.BoatHitAbsorbed -= HandleBoatHitAbsorbed;
            woody.BoatHitAbsorbed += HandleBoatHitAbsorbed;
        }

        private void HandleBoatHitAbsorbed(bool boatBroke)
        {
            if (woody == null) return;
            Vector3 burstPos = woody.transform.position + new Vector3(0.15f, 0.50f, 0f);
            if (boatBroke)
            {
                burstPool?.SpawnImpactBurst(burstPos, new Color(1f, 0.65f, 0.35f, 1f), 1.55f);
                burstPool?.SpawnShatterDebris(burstPos, new Color(0.85f, 0.56f, 0.34f, 1f), 12, 0.25f);
                ShowBanner("THUYỀN VIKING ĐÃ VỠ!", 2.2f);
                PlaySfx(shatterClip, 0.90f);
            }
            else
            {
                burstPool?.SpawnShatterDebris(burstPos, new Color(0.95f, 0.78f, 0.48f, 1f), 6, 0.16f);
                ShowBanner("THUYỀN CHẮN ĐÒN! CÒN 1 LẦN", 1.8f);
                PlaySfx(shatterClip, 0.55f);
            }
        }

        private void EnsurePools()
        {
            if (obstaclePool == null) obstaclePool = new ARObjectPool<ARObstacle>(CreateObstacleInstance, prewarmCount: 14);
            if (projectilePool == null) projectilePool = new ARObjectPool<ARProjectile>(CreateProjectileInstance, prewarmCount: 10);
        }

        private void Update()
        {
            if (session == null || woody == null || !session.IsPlaying || session.IsPaused || session.IsGameOver)
                return;

            float dt = Time.deltaTime;
            if (lastHintTimer > 0f) lastHintTimer -= dt;

            float d = session.DistanceMeters;

            if (hakiWaveActive)
            {
                TickHakiWave(dt);
            }

            // Spawn pickups only outside active Quiz Wall so they never overlap or clip inside the wall
            if (ActiveQuizObstacle == null && d >= nextHeartMeter)
            {
                SpawnAtAhead(ARObstacleKind.HeartPickup, 14.5f);
                nextHeartMeter += ARDifficulty.HeartPickupIntervalMeters;
            }

            if (ActiveQuizObstacle == null && d >= nextBoatMeter)
            {
                SpawnAtAhead(ARObstacleKind.VikingBoatPickup, 15.8f);
                nextBoatMeter = d + ARDifficulty.RollNextBoatIntervalMeters();
                if (nextObstacleMeter < d + 6.0f) nextObstacleMeter = d + 6.0f;
            }

            // Spawn ground obstacles only when no active 20s Quiz challenge is holding the lane
            if (ActiveQuizObstacle == null && d >= nextObstacleMeter)
            {
                ARObstacleKind nextKind = PickNextObstacle(d);
                if (session != null && session.IsQuizModeEnabled && nextKind == ARObstacleKind.TallWall
                    && (HasObstacleOrPickupAhead() || (dragon != null && dragon.IsVulnerable)))
                {
                    nextKind = UnityEngine.Random.value < 0.5f ? ARObstacleKind.Barrel : ARObstacleKind.LowFence;
                }
                SpawnAtAhead(nextKind, spawnLeadX);
                float spacing = Mathf.Lerp(14.5f, 11.2f, (ARDifficulty.CalculateSpeedMultiplier(d) - 1f) / 0.6f);
                nextObstacleMeter = d + UnityEngine.Random.Range(spacing * 0.85f, spacing * 1.18f);
            }

            float cutoffX = woody.transform.position.x - 10f;
            float projMaxX = woody.transform.position.x + 22f;

            // Update obstacles & track active 20s Quiz Wall timer/position
            ARObstacle upcomingQuiz = null;
            float bestQuizDist = float.MaxValue;
            for (int i = activeObstacles.Count - 1; i >= 0; i--)
            {
                var obs = activeObstacles[i];
                if (obs == null || !obs.gameObject.activeSelf)
                {
                    activeObstacles.RemoveAt(i);
                    continue;
                }

                obs.TickObstacle(dt, cutoffX, out bool fireballSplashed);
                if (fireballSplashed && burstPool != null)
                {
                    burstPool.SpawnImpactBurst(new Vector3(obs.transform.position.x, groundY + 0.35f, 0f), new Color(1f, 0.65f, 0.35f, 1f), 1.0f);
                }

                if (obs.HasActiveQuiz && obs.transform.position.x >= woody.transform.position.x - 0.5f)
                {
                    float dist = obs.transform.position.x - woody.transform.position.x;
                    if (dist < bestQuizDist)
                    {
                        bestQuizDist = dist;
                        upcomingQuiz = obs;
                    }
                }
            }

            if (upcomingQuiz != null)
            {
                if (trackedQuizWall != upcomingQuiz)
                {
                    trackedQuizWall = upcomingQuiz;
                    quizRemainingSeconds = ARDifficulty.QuizDurationSeconds;
                }
                else
                {
                    quizRemainingSeconds -= dt;
                }

                if (quizRemainingSeconds > 0f)
                {
                    float frac = Mathf.Clamp01(quizRemainingSeconds / ARDifficulty.QuizDurationSeconds);
                    upcomingQuiz.SetWorldX(woody.transform.position.x + Mathf.Lerp(1.40f, 13.5f, frac));
                    ActiveQuizObstacle = upcomingQuiz;
                }
                else
                {
                    upcomingQuiz.SetWorldX(woody.transform.position.x + 0.35f);
                    trackedQuizWall = null;
                    quizRemainingSeconds = 0f;
                    ActiveQuizObstacle = null;
                    nextObstacleMeter = d + 11.0f;
                    ShowBanner("HẾT GIỜ QUIZ!", 1.5f);
                }
            }
            else
            {
                trackedQuizWall = null;
                quizRemainingSeconds = 0f;
                ActiveQuizObstacle = null;
            }

            // Projectile vs obstacles & dragon head collisions
            for (int p = activeProjectiles.Count - 1; p >= 0; p--)
            {
                var proj = activeProjectiles[p];
                if (proj == null || !proj.IsActiveProjectile)
                {
                    activeProjectiles.RemoveAt(p);
                    continue;
                }

                if (proj.transform.position.x > projMaxX || proj.transform.position.y < groundY - 1f)
                {
                    proj.Despawn();
                    continue;
                }

                bool hitSomething = false;

                if (dragon != null && dragon.IsVulnerable && dragon.HeadHitBounds.Intersects(proj.SweptWorldBounds))
                {
                    if (dragon.TryHitDragonHead(proj.WorldBounds.center))
                    {
                        ShowBanner("HẠ RỒNG LỬA! +100 ĐIỂM", 2.4f);
                        proj.Despawn();
                        hitSomething = true;
                    }
                }
                if (hitSomething) continue;

                for (int o = activeObstacles.Count - 1; o >= 0; o--)
                {
                    var obs = activeObstacles[o];
                    if (obs == null || !obs.gameObject.activeSelf || obs.IsResolved) continue;
                    if (!obs.WorldBounds.Intersects(proj.SweptWorldBounds)) continue;

                    if (obs.TryReceiveProjectileHit(proj.transform.position, out bool shattered, out bool wrongQuiz, out int scoreEvent))
                    {
                        if (obs.Kind == ARObstacleKind.Fireball)
                        {
                            session.RegisterFireballExtinguished();
                            burstPool?.SpawnImpactBurst(obs.transform.position, new Color(0.75f, 0.94f, 1f, 1f), 1.15f);
                            ShowBanner("DẬP CẦU LỬA! +15", 1.2f);
                            PlaySfx(shatterClip, 0.55f);
                        }
                        else if (wrongQuiz)
                        {
                            woody.TakeHit(1);
                            burstPool?.SpawnImpactBurst(proj.transform.position, new Color(1f, 0.3f, 0.25f, 1f), 1.3f);
                            ShowBanner("SAI ĐÁP ÁN! -1 TIM", 1.8f);
                        }
                        else if (shattered)
                        {
                            if (scoreEvent == 1)
                            {
                                session.RegisterBarrelBroken();
                                ShowBanner("PHÁ THÙNG PHUY! +10", 1.2f);
                            }
                            else
                            {
                                session.RegisterWallBroken();
                                if (trackedQuizWall == obs || ActiveQuizObstacle == obs)
                                {
                                    trackedQuizWall = null;
                                    quizRemainingSeconds = 0f;
                                    ActiveQuizObstacle = null;
                                    nextObstacleMeter = Mathf.Max(nextObstacleMeter, d + 10.5f);
                                }
                                ShowBanner("PHÁ TƯỜNG GỖ! +25", 1.6f);
                            }
                            burstPool?.SpawnImpactBurst(obs.WorldBounds.center, new Color(1f, 0.85f, 0.55f, 1f), 1.4f);
                            burstPool?.SpawnShatterDebris(obs.WorldBounds.center, Color.white, 8, 0.16f);
                            PlaySfx(shatterClip, 0.82f);
                        }
                        else
                        {
                            // Cracked intermediate wall hit
                            if (obs.Kind == ARObstacleKind.TallWall) ShowBanner("ĐÃ NỨT KHIÊN! BẮN THÊM 1 PHÁT", 1.3f);
                            burstPool?.SpawnImpactBurst(proj.transform.position, new Color(0.9f, 0.92f, 1f, 1f), 0.95f);
                            burstPool?.SpawnShatterDebris(proj.transform.position, Color.white, 6, 0.08f);
                            PlaySfx(shatterClip, 0.5f);
                        }

                        proj.Despawn();
                        break;
                    }
                }
            }

            // Player vs obstacles & pickups
            Bounds playerBounds = woody.WorldHitboxBounds;
            for (int i = activeObstacles.Count - 1; i >= 0; i--)
            {
                var obs = activeObstacles[i];
                if (obs == null || !obs.gameObject.activeSelf || obs.IsResolved) continue;
                if (!playerBounds.Intersects(obs.WorldBounds)) continue;

                if (obs.Kind == ARObstacleKind.HeartPickup)
                {
                    obs.ResolvePlayerCollision(out _);
                    session.AddHeart(1);
                    burstPool?.SpawnImpactBurst(obs.transform.position, new Color(0.6f, 0.95f, 1f, 1f), 1.25f);
                    ShowBanner("+1 TIM BĂNG HỒI PHỤC!", 1.5f);
                    PlaySfx(heartClip, 0.8f);
                    continue;
                }

                if (obs.Kind == ARObstacleKind.VikingBoatPickup)
                {
                    obs.ResolvePlayerCollision(out _);
                    session.ActivateBoatBoost(ARDifficulty.BoatBoostDurationSeconds);
                    session.RegisterBoatPickup();
                    woody.ActivateBoatRide(ARDifficulty.BoatBoostDurationSeconds);
                    burstPool?.SpawnImpactBurst(obs.transform.position, new Color(0.45f, 0.94f, 1f, 1f), 1.55f);
                    burstPool?.SpawnShatterDebris(obs.transform.position, new Color(0.85f, 0.97f, 1f, 1f), 8, 0.14f);
                    ShowBanner("CƯỠI THUYỀN VIKING TĂNG TỐC! +15", 2.2f);
                    PlaySfx(heartClip, 0.85f);
                    continue;
                }

                int dmg = obs.ResolvePlayerCollision(out bool canBreak);
                if (dmg > 0)
                {
                    woody.TakeHit(dmg);
                    Color burstTint = obs.Kind == ARObstacleKind.Fireball ? new Color(1f, 0.55f, 0.25f, 1f) : new Color(0.95f, 0.8f, 0.6f, 1f);
                    burstPool?.SpawnImpactBurst(obs.WorldBounds.center, burstTint, 1.35f);
                    if (canBreak)
                    {
                        burstPool?.SpawnShatterDebris(obs.WorldBounds.center, Color.white, 7, 0.22f);
                    }
                }
            }

            if (dragon != null && dragon.IsVulnerable && playerBounds.Intersects(dragon.SwoopBodyBounds))
            {
                woody.TakeHit(2);
            }
        }

        private bool HasObstacleOrPickupAhead()
        {
            if (woody == null) return false;
            float minX = woody.transform.position.x - 0.5f;
            for (int i = 0; i < activeObstacles.Count; i++)
            {
                var obs = activeObstacles[i];
                if (obs == null || !obs.gameObject.activeSelf || obs.IsResolved) continue;
                if (obs.Kind == ARObstacleKind.Fireball) continue;
                if (obs.transform.position.x > minX) return true;
            }
            return false;
        }

        private ARObstacleKind PickNextObstacle(float distMeters)
        {
            if (ARDifficulty.CanSpawnTallWalls(distMeters))
            {
                float r = UnityEngine.Random.value;
                if (r < 0.34f) return ARObstacleKind.TallWall;
                if (r < 0.62f) return ARObstacleKind.Barrel;
                if (r < 0.82f) return ARObstacleKind.BarbedGate;
                return ARObstacleKind.LowFence;
            }
            else
            {
                float r = UnityEngine.Random.value;
                if (r < 0.40f) return ARObstacleKind.Barrel;
                if (r < 0.72f) return ARObstacleKind.LowFence;
                return ARObstacleKind.BarbedGate;
            }
        }

        private void SpawnAtAhead(ARObstacleKind kind, float aheadX)
        {
            if (obstaclePool == null || obstacleArt == null || woody == null) return;
            var obs = obstaclePool.Rent();
            Vector3 pos = new Vector3(woody.transform.position.x + aheadX, groundY, 0f);
            bool useQuiz = session != null && session.IsQuizModeEnabled && kind == ARObstacleKind.TallWall;
            ARQuizQuestion q = useQuiz ? ARQuizDatabase.NextQuestion() : default;
            obs.Activate(kind, obstacleArt, pos, groundY, useQuiz, q, ReleaseObstacle);
            activeObstacles.Add(obs);
        }

        private void ShowBanner(string text, float seconds)
        {
            lastHintEvent = text;
            lastHintTimer = seconds;
        }

        private void TickHakiWave(float dt)
        {
            hakiWaveElapsed += dt;
            float dur = Mathf.Max(0.15f, ARDifficulty.HakiShockwaveDurationSeconds);
            float t = Mathf.Clamp01(hakiWaveElapsed / dur);
            float eased = 1f - Mathf.Pow(1f - t, 2.2f);
            float radius = Mathf.Lerp(3.5f, ARDifficulty.HakiShockwaveMaxRadius, eased);
            DestroyHazardsWithinWaveRadius(radius);

            if (t >= 1f)
            {
                hakiWaveActive = false;
                UpdateHakiResultBanner();
            }
        }

        private void UpdateHakiResultBanner()
        {
            if (hakiStruckDragonThisCast && hakiWaveDestroyedCount > 0)
            {
                ShowBanner($"HAKI BÁ VƯƠNG! HẠ RỒNG & PHÁ {hakiWaveDestroyedCount} VẬT CẢN (+{hakiWaveBonusPoints})", 2.4f);
            }
            else if (hakiStruckDragonThisCast)
            {
                ShowBanner("HAKI BÁ VƯƠNG! HẠ RỒNG LỬA (+100)", 2.4f);
            }
            else if (hakiWaveDestroyedCount > 0)
            {
                ShowBanner($"HAKI BÁ VƯƠNG! PHÁ {hakiWaveDestroyedCount} VẬT CẢN (+{hakiWaveBonusPoints})", 2.2f);
            }
        }

        private void DestroyHazardsWithinWaveRadius(float radius)
        {
            Vector2 center = new Vector2(hakiWaveOriginX, groundY + 1.0f);
            float d = session != null ? session.DistanceMeters : 0f;

            if (!hakiStruckDragonThisCast && dragon != null && dragon.IsActiveInSky)
            {
                Vector3 dPos = dragon.transform.position;
                float dragonDist = Vector2.Distance(new Vector2(dPos.x, dPos.y), center);
                if (dragonDist <= radius && dragon.TryStrikeByHaki())
                {
                    hakiStruckDragonThisCast = true;
                    hakiWaveBonusPoints += 100;
                    burstPool?.TriggerCameraShake(0.38f, 0.45f);
                }
            }

            for (int i = activeObstacles.Count - 1; i >= 0; i--)
            {
                var obs = activeObstacles[i];
                if (obs == null || !obs.gameObject.activeSelf || obs.IsResolved || !obs.IsHazardObstacle)
                    continue;

                Vector3 obsCenter = obs.WorldBounds.center;
                float dist = Vector2.Distance(new Vector2(obsCenter.x, obsCenter.y), center);
                if (dist > radius) continue;

                if (obs.TryDestroyByHaki(out int scoreEvent))
                {
                    if (trackedQuizWall == obs || ActiveQuizObstacle == obs)
                    {
                        trackedQuizWall = null;
                        quizRemainingSeconds = 0f;
                        ActiveQuizObstacle = null;
                        nextObstacleMeter = Mathf.Max(nextObstacleMeter, d + 10.5f);
                    }

                    int pts = 12;
                    switch (scoreEvent)
                    {
                        case 1:
                            session?.RegisterBarrelBroken();
                            pts = 10;
                            break;
                        case 2:
                            session?.RegisterWallBroken();
                            pts = 25;
                            break;
                        case 3:
                            session?.RegisterFireballExtinguished();
                            pts = 15;
                            break;
                        default:
                            session?.AddBonusScore(12);
                            pts = 12;
                            break;
                    }

                    hakiWaveDestroyedCount++;
                    hakiWaveBonusPoints += pts;

                    Color burstTint = obs.Kind == ARObstacleKind.Fireball
                        ? new Color(1f, 0.72f, 0.32f, 1f)
                        : new Color(1f, 0.14f, 0.16f, 1f);
                    burstPool?.SpawnImpactBurst(obsCenter, burstTint, 1.65f);
                    burstPool?.SpawnShatterDebris(obsCenter, new Color(1f, 0.72f, 0.56f, 1f), 8, 0.16f);
                    PlaySfx(shatterClip, 0.55f);
                }
            }

            UpdateHakiResultBanner();
        }

        private void PlaySfx(AudioClip clip, float vol)
        {
            if (clip == null || sfxSource == null) return;
            if (PlayerPrefs.GetInt("Nordic_Audio_Muted", 0) == 1) return;
            sfxSource.PlayOneShot(clip, vol);
        }

        private ARObstacle CreateObstacleInstance()
        {
            var go = new GameObject("ARObstacle", typeof(SpriteRenderer), typeof(TrailRenderer), typeof(ARObstacle));
            go.transform.SetParent(transform, false);
            var tr = go.GetComponent<TrailRenderer>();
            tr.time = 0.25f;
            tr.startWidth = 0.42f;
            tr.endWidth = 0.04f;
            tr.startColor = new Color(1f, 0.48f, 0.14f, 0.85f);
            tr.endColor = new Color(1f, 0.85f, 0.25f, 0f);
            Shader s = Shader.Find("Sprites/Default");
            if (s != null) tr.sharedMaterial = new Material(s);
            tr.enabled = false;
            return go.GetComponent<ARObstacle>();
        }

        private ARProjectile CreateProjectileInstance()
        {
            var go = new GameObject("ARProjectile", typeof(SpriteRenderer), typeof(ARProjectile));
            go.transform.SetParent(transform, false);
            go.GetComponent<SpriteRenderer>().sortingOrder = 16;
            return go.GetComponent<ARProjectile>();
        }

        private void ReleaseObstacle(ARObstacle obs) => obstaclePool.Release(obs);
        private void ReleaseProjectile(ARProjectile proj) => projectilePool.Release(proj);
    }
}
