using System;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Quản lý trạng thái lượt chơi AR: tim băng (10), đạn ném (tối đa 5, hồi 1 mỗi 2s), điểm, quãng đường và điểm cao nhất.
    /// </summary>
    public sealed class ARGameSession : MonoBehaviour
    {
        public const string BestScorePref = "Woody.AR.BestScore";
        public const string BestDistancePref = "Woody.AR.BestDistance";
        public const string QuizEnabledPref = "Woody.AR.QuizEnabled";

        [Header("Core Rules")]
        [SerializeField] private int maxHearts = 10;
        [SerializeField] private int maxAmmo = 5;
        [SerializeField] private float ammoRechargeSeconds = 2.0f;

        private int currentHearts;
        private int currentAmmo;
        private float ammoRechargeTimer;
        private float distanceMeters;
        private int bonusScore;
        private int wallsBroken;
        private int barrelsBroken;
        private int dragonsDefeated;
        private int bestScore;
        private float bestDistance;
        private float boatBoostRemaining;
        private int boatDurability;
        private float hakiCooldownRemaining;
        private bool isPlaying;
        private bool isPaused;
        private bool isGameOver;
        private bool quizModeEnabled;

        public event Action Changed;
        public event Action GameOverTriggered;

        public int MaxHearts => maxHearts;
        public int CurrentHearts => currentHearts;
        public int MaxAmmo => maxAmmo;
        public int CurrentAmmo => currentAmmo;
        public float AmmoRechargeProgress => currentAmmo >= maxAmmo ? 1f : Mathf.Clamp01(ammoRechargeTimer / Mathf.Max(0.1f, ammoRechargeSeconds));
        public float DistanceMeters => distanceMeters;
        public int TotalScore => Mathf.FloorToInt(distanceMeters) + bonusScore;
        public int WallsBroken => wallsBroken;
        public int BarrelsBroken => barrelsBroken;
        public int DragonsDefeated => dragonsDefeated;
        public int BestScore => bestScore;
        public float BestDistance => bestDistance;
        public bool IsBoatBoostActive => boatBoostRemaining > 0f && boatDurability > 0;
        public float BoatBoostRemainingSeconds => boatBoostRemaining;
        public int BoatDurability => boatDurability;
        public float BoatBoostProgress => IsBoatBoostActive
            ? Mathf.Clamp01(boatBoostRemaining / ARDifficulty.BoatBoostDurationSeconds)
            : 0f;
        public float HakiCooldownSeconds => ARDifficulty.HakiCooldownSeconds;
        public float HakiCooldownRemainingSeconds => Mathf.Max(0f, hakiCooldownRemaining);
        public bool IsHakiReady => isPlaying && !isPaused && !isGameOver && hakiCooldownRemaining <= 0f;
        public float HakiCooldownProgress => 1f - Mathf.Clamp01(hakiCooldownRemaining / ARDifficulty.HakiCooldownSeconds);
        public bool IsPlaying => isPlaying;
        public bool IsPaused => isPaused;
        public bool IsGameOver => isGameOver;
        public bool IsQuizModeEnabled
        {
            get => quizModeEnabled;
            set
            {
                quizModeEnabled = value;
                PlayerPrefs.SetInt(QuizEnabledPref, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        private void Awake()
        {
            bestScore = PlayerPrefs.GetInt(BestScorePref, 0);
            bestDistance = PlayerPrefs.GetFloat(BestDistancePref, 0f);
            quizModeEnabled = PlayerPrefs.GetInt(QuizEnabledPref, 0) == 1;
            ResetRun(startImmediately: false);
        }

        public void ResetRun(bool startImmediately)
        {
            currentHearts = maxHearts;
            currentAmmo = maxAmmo;
            ammoRechargeTimer = 0f;
            distanceMeters = 0f;
            bonusScore = 0;
            wallsBroken = 0;
            barrelsBroken = 0;
            dragonsDefeated = 0;
            boatBoostRemaining = 0f;
            boatDurability = 0;
            hakiCooldownRemaining = 0f;
            isGameOver = false;
            isPaused = false;
            isPlaying = startImmediately;
            Changed?.Invoke();
        }

        public void BeginRun()
        {
            if (isGameOver) ResetRun(true);
            else
            {
                isPlaying = true;
                isPaused = false;
                Changed?.Invoke();
            }
        }

        public void SetPaused(bool paused)
        {
            if (isGameOver) return;
            if (isPaused == paused) return;
            isPaused = paused;
            Changed?.Invoke();
        }

        public void TickRun(float dt, float distanceDelta)
        {
            if (!isPlaying || isPaused || isGameOver) return;

            distanceMeters += Mathf.Max(0f, distanceDelta);
            if (boatBoostRemaining > 0f)
            {
                boatBoostRemaining = Mathf.Max(0f, boatBoostRemaining - dt);
                if (boatBoostRemaining <= 0f) boatDurability = 0;
            }
            if (hakiCooldownRemaining > 0f)
            {
                hakiCooldownRemaining = Mathf.Max(0f, hakiCooldownRemaining - dt);
            }
            if (currentAmmo < maxAmmo)
            {
                ammoRechargeTimer += dt;
                while (ammoRechargeTimer >= ammoRechargeSeconds && currentAmmo < maxAmmo)
                {
                    ammoRechargeTimer -= ammoRechargeSeconds;
                    currentAmmo++;
                }
            }
            else
            {
                ammoRechargeTimer = 0f;
            }
            Changed?.Invoke();
        }

        public bool TryConsumeAmmo()
        {
            if (!isPlaying || isPaused || isGameOver || currentAmmo <= 0) return false;
            currentAmmo--;
            Changed?.Invoke();
            return true;
        }

        public void AddHeart(int amount = 1)
        {
            if (isGameOver || amount <= 0) return;
            currentHearts = Mathf.Min(maxHearts, currentHearts + amount);
            Changed?.Invoke();
        }

        public void ApplyDamage(int damage)
        {
            if (isGameOver || damage <= 0) return;
            currentHearts = Mathf.Max(0, currentHearts - damage);
            if (currentHearts <= 0)
            {
                isGameOver = true;
                isPlaying = false;
                SaveHighScoreIfBeaten();
                Changed?.Invoke();
                GameOverTriggered?.Invoke();
                return;
            }
            Changed?.Invoke();
        }

        public void RegisterBarrelBroken()
        {
            barrelsBroken++;
            bonusScore += 10;
            SaveHighScoreIfBeaten();
            Changed?.Invoke();
        }

        public void RegisterWallBroken()
        {
            wallsBroken++;
            bonusScore += 25;
            SaveHighScoreIfBeaten();
            Changed?.Invoke();
        }

        public void RegisterDragonDefeated()
        {
            dragonsDefeated++;
            bonusScore += 100;
            SaveHighScoreIfBeaten();
            Changed?.Invoke();
        }

        public void ActivateBoatBoost(float durationSeconds = ARDifficulty.BoatBoostDurationSeconds, int durability = ARDifficulty.BoatMaxDurability)
        {
            if (isGameOver || durationSeconds <= 0f) return;
            boatBoostRemaining = Mathf.Max(boatBoostRemaining, durationSeconds);
            boatDurability = Mathf.Max(1, durability);
            Changed?.Invoke();
        }

        public bool TryAbsorbBoatHit(out bool boatBroke)
        {
            boatBroke = false;
            if (!IsBoatBoostActive || isGameOver) return false;
            boatDurability = Mathf.Max(0, boatDurability - 1);
            if (boatDurability <= 0)
            {
                boatBoostRemaining = 0f;
                boatBroke = true;
            }
            Changed?.Invoke();
            return true;
        }

        public void RegisterBoatPickup()
        {
            bonusScore += 15;
            SaveHighScoreIfBeaten();
            Changed?.Invoke();
        }

        public void RegisterFireballExtinguished()
        {
            bonusScore += 15;
            SaveHighScoreIfBeaten();
            Changed?.Invoke();
        }

        public bool TryTriggerHaki()
        {
            if (!IsHakiReady) return false;
            hakiCooldownRemaining = ARDifficulty.HakiCooldownSeconds;
            Changed?.Invoke();
            return true;
        }

        public void AddBonusScore(int points)
        {
            if (isGameOver || points <= 0) return;
            bonusScore += points;
            SaveHighScoreIfBeaten();
            Changed?.Invoke();
        }

        private void SaveHighScoreIfBeaten()
        {
            int score = TotalScore;
            bool dirty = false;
            if (score > bestScore)
            {
                bestScore = score;
                PlayerPrefs.SetInt(BestScorePref, bestScore);
                dirty = true;
            }
            if (distanceMeters > bestDistance)
            {
                bestDistance = distanceMeters;
                PlayerPrefs.SetFloat(BestDistancePref, bestDistance);
                dirty = true;
            }
            if (dirty) PlayerPrefs.Save();
        }
    }
}
