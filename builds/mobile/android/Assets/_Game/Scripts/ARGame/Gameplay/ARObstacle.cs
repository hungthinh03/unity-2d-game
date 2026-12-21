using System;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    public enum ARObstacleKind
    {
        LowFence,
        BarbedGate,
        Barrel,
        TallWall,
        Fireball,
        HeartPickup,
        VikingBoatPickup
    }

    [Serializable]
    public sealed class ARObstacleArtSet
    {
        public Sprite fenceLow;
        public Sprite fenceBarbed;
        public Sprite barrelIntact;
        public Sprite barrelCracked;
        public Sprite barrelBroken;
        public Sprite wallIntact;
        public Sprite wallCracked;
        public Sprite wallBroken;
        public Sprite[] fireballFrames;
        public Sprite heartPickup;
        public Sprite vikingBoat;
        public Sprite vikingBoatBubble;
    }

    /// <summary>
    /// Chướng ngại vật, cầu lửa và tim băng hồi phục dùng chung Object Pooling.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ARObstacle : MonoBehaviour
    {
        private SpriteRenderer sr;
        private TrailRenderer trail;
        private ARObstacleArtSet art;
        private ARObstacleKind kind;

        private int hp;
        private int damage;
        private bool resolved;
        private float resolvedTimer;
        private float fireballFallSpeed;
        private float groundY;
        private float frameTimer;
        private int fireballFrame;
        private float bobPhase;

        private bool hasQuiz;
        private ARQuizQuestion quiz;
        private float upperSplitY;
        private float customWidth;
        private float customHeight;
        private Action<ARObstacle> releaseCallback;

        public ARObstacleKind Kind => kind;
        public bool IsResolved => resolved;
        public bool IsHazardObstacle => kind == ARObstacleKind.LowFence || kind == ARObstacleKind.BarbedGate ||
                                        kind == ARObstacleKind.Barrel || kind == ARObstacleKind.TallWall ||
                                        kind == ARObstacleKind.Fireball;
        public bool HasActiveQuiz => kind == ARObstacleKind.TallWall && hasQuiz && !resolved;
        public ARQuizQuestion Quiz => quiz;

        public Bounds WorldBounds
        {
            get
            {
                Vector3 center = transform.position;
                if (kind != ARObstacleKind.Fireball && kind != ARObstacleKind.HeartPickup)
                    center.y = groundY + customHeight * 0.5f;
                return new Bounds(center, new Vector3(customWidth, customHeight, 1f));
            }
        }

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            trail = GetComponent<TrailRenderer>();
        }

        public void Activate(
            ARObstacleKind obstacleKind,
            ARObstacleArtSet artSet,
            Vector3 pos,
            float floorY,
            bool quizEnabled,
            ARQuizQuestion question,
            Action<ARObstacle> onRelease)
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (trail == null) trail = GetComponent<TrailRenderer>();

            kind = obstacleKind;
            art = artSet;
            groundY = floorY;
            resolved = false;
            resolvedTimer = 0f;
            fireballFrame = 0;
            frameTimer = 0f;
            bobPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            releaseCallback = onRelease;

            transform.position = pos;
            transform.rotation = Quaternion.identity;
            sr.color = Color.white;
            sr.sortingOrder = 10;

            if (trail != null)
            {
                trail.Clear();
                trail.enabled = obstacleKind == ARObstacleKind.Fireball;
            }

            hasQuiz = quizEnabled && obstacleKind == ARObstacleKind.TallWall;
            quiz = question;

            switch (obstacleKind)
            {
                case ARObstacleKind.LowFence:
                    hp = 99; // Must jump over
                    damage = 1;
                    ApplyScaledSprite(art.fenceLow, targetHeight: 1.35f, pivotBottom: true);
                    customWidth = sr.bounds.size.x * 0.72f;
                    customHeight = 1.25f;
                    break;

                case ARObstacleKind.BarbedGate:
                    hp = 99;
                    damage = 1;
                    ApplyScaledSprite(art.fenceBarbed, targetHeight: 1.50f, pivotBottom: true);
                    customWidth = sr.bounds.size.x * 0.74f;
                    customHeight = 1.40f;
                    break;

                case ARObstacleKind.Barrel:
                    hp = 1;
                    damage = 1;
                    ApplyScaledSprite(art.barrelIntact, targetHeight: 1.42f, pivotBottom: true);
                    customWidth = sr.bounds.size.x * 0.78f;
                    customHeight = 1.38f;
                    break;

                case ARObstacleKind.TallWall:
                    hp = 2;
                    damage = 2;
                    ApplyScaledSprite(art.wallIntact, targetHeight: 4.15f, pivotBottom: true);
                    customWidth = Mathf.Max(1.3f, sr.bounds.size.x * 0.75f);
                    customHeight = 5.4f; // Extends high so player cannot jump over tall wall
                    upperSplitY = floorY + 2.0f;
                    break;

                case ARObstacleKind.Fireball:
                    hp = 1;
                    damage = 1;
                    fireballFallSpeed = 5.4f;
                    Sprite fb = art.fireballFrames != null && art.fireballFrames.Length > 0 ? art.fireballFrames[0] : null;
                    ApplyScaledSprite(fb, targetHeight: 1.28f, pivotBottom: false);
                    customWidth = 0.75f;
                    customHeight = 1.0f;
                    sr.sortingOrder = 14;
                    break;

                case ARObstacleKind.HeartPickup:
                    hp = 0;
                    damage = 0;
                    ApplyScaledSprite(art.heartPickup, targetHeight: 0.92f, pivotBottom: false);
                    customWidth = 0.95f;
                    customHeight = 0.95f;
                    sr.sortingOrder = 15;
                    break;

                case ARObstacleKind.VikingBoatPickup:
                    hp = 0;
                    damage = 0;
                    ApplyScaledSprite(art.vikingBoatBubble != null ? art.vikingBoatBubble : art.vikingBoat, targetHeight: 1.18f, pivotBottom: false);
                    customWidth = 1.25f;
                    customHeight = 1.18f;
                    sr.sortingOrder = 15;
                    break;
            }

            gameObject.SetActive(true);
        }

        private void ApplyScaledSprite(Sprite s, float targetHeight, bool pivotBottom)
        {
            sr.sprite = s;
            if (s == null) return;
            float h = Mathf.Max(0.1f, s.bounds.size.y);
            float scale = targetHeight / h;
            transform.localScale = new Vector3(scale, scale, 1f);
            if (pivotBottom)
            {
                Vector3 p = transform.position;
                p.y = groundY + (targetHeight * 0.5f);
                transform.position = p;
            }
        }

        public void SetWorldX(float x)
        {
            Vector3 p = transform.position;
            p.x = x;
            transform.position = p;
        }

        public void TickObstacle(float dt, float camLeftCutoffX, out bool fireballSplashed)
        {
            fireballSplashed = false;

            if (transform.position.x < camLeftCutoffX)
            {
                Despawn();
                return;
            }

            if (resolved)
            {
                resolvedTimer += dt;
                Color c = sr.color;
                c.a = Mathf.Clamp01(1f - resolvedTimer / 0.55f);
                sr.color = c;
                if (resolvedTimer >= 0.55f)
                {
                    Despawn();
                }
                return;
            }

            if (kind == ARObstacleKind.Fireball)
            {
                transform.position += Vector3.down * (fireballFallSpeed * dt);
                frameTimer += dt;
                if (art.fireballFrames != null && art.fireballFrames.Length > 1 && frameTimer >= 0.08f)
                {
                    frameTimer = 0f;
                    fireballFrame = (fireballFrame + 1) % art.fireballFrames.Length;
                    sr.sprite = art.fireballFrames[fireballFrame];
                }
                if (transform.position.y <= groundY + 0.35f)
                {
                    fireballSplashed = true;
                    Despawn();
                }
            }
            else if (kind == ARObstacleKind.HeartPickup)
            {
                bobPhase += dt * 3.5f;
                Vector3 p = transform.position;
                p.y = groundY + 1.35f + Mathf.Sin(bobPhase) * 0.22f;
                transform.position = p;
            }
            else if (kind == ARObstacleKind.VikingBoatPickup)
            {
                bobPhase += dt * 4.2f;
                Vector3 p = transform.position;
                p.y = groundY + 1.48f + Mathf.Sin(bobPhase) * 0.20f;
                transform.position = p;
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(bobPhase * 0.9f) * 4.5f);
                float glow = 0.5f + 0.5f * Mathf.Sin(bobPhase * 2.1f);
                sr.color = Color.Lerp(Color.white, new Color(0.72f, 0.97f, 1f, 1f), glow * 0.45f);
            }
        }

        public bool TryReceiveProjectileHit(
            Vector3 hitPoint,
            out bool shattered,
            out bool wrongQuizAnswer,
            out int scoreEvent)
        {
            shattered = false;
            wrongQuizAnswer = false;
            scoreEvent = 0;

            if (resolved) return false;
            if (kind == ARObstacleKind.LowFence || kind == ARObstacleKind.BarbedGate ||
                kind == ARObstacleKind.HeartPickup || kind == ARObstacleKind.VikingBoatPickup)
                return false;

            if (kind == ARObstacleKind.Fireball)
            {
                shattered = true;
                scoreEvent = 1; // Fireball extinguished
                Despawn();
                return true;
            }

            hp--;
            if (kind == ARObstacleKind.Barrel)
            {
                if (hp <= 0)
                {
                    resolved = true;
                    shattered = true;
                    scoreEvent = 1;
                    sr.sprite = art.barrelBroken;
                }
                else
                {
                    sr.sprite = art.barrelCracked;
                }
                return true;
            }

            if (kind == ARObstacleKind.TallWall)
            {
                if (hp <= 0)
                {
                    resolved = true;
                    shattered = true;
                    scoreEvent = 2;
                    sr.sprite = art.wallBroken;
                }
                else
                {
                    sr.sprite = art.wallCracked;
                }
                return true;
            }

            return false;
        }

        public bool TrySubmitQuizAnswer(ARQuizAnswer chosen, out bool isCorrect)
        {
            isCorrect = false;
            if (resolved || kind != ARObstacleKind.TallWall || !hasQuiz) return false;
            resolved = true;
            isCorrect = chosen == quiz.correct;
            if (isCorrect)
            {
                hp = 0;
                if (art != null && art.wallBroken != null) sr.sprite = art.wallBroken;
            }
            else
            {
                if (art != null && art.wallCracked != null) sr.sprite = art.wallCracked;
            }
            return true;
        }

        public bool TryDestroyByHaki(out int scoreEvent)
        {
            scoreEvent = 0;
            if (resolved || !IsHazardObstacle) return false;

            resolved = true;
            resolvedTimer = 0f;
            hasQuiz = false;
            hp = 0;

            if (kind == ARObstacleKind.Fireball)
            {
                scoreEvent = 3;
                Despawn();
                return true;
            }

            if (kind == ARObstacleKind.Barrel)
            {
                scoreEvent = 1;
                if (art != null && art.barrelBroken != null) sr.sprite = art.barrelBroken;
                return true;
            }

            if (kind == ARObstacleKind.TallWall)
            {
                scoreEvent = 2;
                if (art != null && art.wallBroken != null) sr.sprite = art.wallBroken;
                return true;
            }

            // LowFence & BarbedGate shattered cleanly by Conqueror's Haki shockwave
            scoreEvent = 4;
            sr.color = new Color(1f, 0.45f, 0.35f, 1f);
            return true;
        }

        public int ResolvePlayerCollision(out bool canBreakThru)
        {
            canBreakThru = kind == ARObstacleKind.TallWall || kind == ARObstacleKind.Barrel || kind == ARObstacleKind.Fireball;
            if (resolved) return 0;
            resolved = true;
            if (kind == ARObstacleKind.Fireball || kind == ARObstacleKind.HeartPickup || kind == ARObstacleKind.VikingBoatPickup)
            {
                Despawn();
            }
            else if (kind == ARObstacleKind.Barrel && art.barrelBroken != null)
            {
                sr.sprite = art.barrelBroken;
            }
            else if (kind == ARObstacleKind.TallWall && art.wallBroken != null)
            {
                sr.sprite = art.wallBroken;
            }
            return damage;
        }

        public void Despawn()
        {
            if (trail != null) trail.Clear();
            gameObject.SetActive(false);
            releaseCallback?.Invoke(this);
        }
    }
}
