using UnityEngine;

namespace NordicPlatformer.ARGame
{
    public static class ARDifficulty
    {
        public const float BaseRunSpeed = 6.0f;
        public const float MaxSpeedMultiplier = 1.60f;
        public const float SpeedIncreasePer200m = 0.05f;
        public const float DragonUnlockMeters = 200f;
        public const float WallAndBlizzardUnlockMeters = 600f;
        public const float HeartPickupIntervalMeters = 100f;
        public const float FirstBoatMinMeters = 28f;
        public const float FirstBoatMaxMeters = 68f;
        public const float BoatIntervalMinMeters = 60f;
        public const float BoatIntervalMaxMeters = 120f;
        public const float BoatBoostDurationSeconds = 10.0f;
        public const float BoatBoostSpeedMultiplier = 1.65f;
        public const int BoatMaxDurability = 2;
        public const float QuizDurationSeconds = 20.0f;
        public const float HakiCooldownSeconds = 30.0f;
        public const float HakiShockwaveDurationSeconds = 0.78f;
        public const float HakiShockwaveMaxRadius = 26.0f;

        public static float RollFirstBoatMeter() => Random.Range(FirstBoatMinMeters, FirstBoatMaxMeters);
        public static float RollNextBoatIntervalMeters() => Random.Range(BoatIntervalMinMeters, BoatIntervalMaxMeters);

        public static float CalculateSpeedMultiplier(float distanceMeters)
        {
            int steps = Mathf.Max(0, Mathf.FloorToInt(Mathf.Max(0f, distanceMeters) / 200f));
            return Mathf.Min(MaxSpeedMultiplier, 1f + steps * SpeedIncreasePer200m);
        }

        public static float CalculateRunSpeed(float distanceMeters)
        {
            return BaseRunSpeed * CalculateSpeedMultiplier(distanceMeters);
        }

        public static float CalculateRunSpeed(float distanceMeters, bool boatBoostActive)
        {
            float baseSpeed = CalculateRunSpeed(distanceMeters);
            return boatBoostActive ? baseSpeed * BoatBoostSpeedMultiplier : baseSpeed;
        }

        public static bool CanSpawnFireDragon(float distanceMeters) => distanceMeters >= DragonUnlockMeters;
        public static bool CanSpawnTallWalls(float distanceMeters) => distanceMeters >= WallAndBlizzardUnlockMeters;
    }
}
