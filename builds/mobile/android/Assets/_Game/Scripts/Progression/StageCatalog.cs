using System;
using System.Globalization;

namespace NordicPlatformer.Progression
{
    /// <summary>The stable IDs and player-facing names shared by the hub, HUD and saves.</summary>
    public static class StageCatalog
    {
        public const int Count = 5;
        public const int AllSecretsMask = 7;
        public const string OriginalForest = "Assets/_Game/Scenes/Levels/Forest/LV_Forest_01.unity";
        public const string VideoForest = "Assets/_Game/Scenes/Levels/Forest/LV_Forest_01_Video.unity";
        public const string WalkthroughForest = "Assets/_Game/Scenes/Levels/Forest/LV_Forest_01_Walkthrough.unity";
        private static readonly StageDefinition[] Stages =
        {
            new StageDefinition(1, "L01", "Làng Ven Vịnh", WalkthroughForest,
                "Khám phá làng, bến thuyền và hang xe nấm.", "Đến cột đá trong làng. Có 3 huy hiệu bí mật để khám phá.", "6–8 phút"),
            new StageDefinition(2, "L02", "Cầu Rễ Trôi", "Assets/_Game/Scenes/Levels/Forest/LV_Forest_02.unity",
                "Canh nhịp bục di chuyển, tránh bục rơi và quái vật.", "Kích hoạt công tắc, vượt cổng rune và đến đích.", "Chưa đo thời gian"),
            new StageDefinition(3, "L03", "Cổ Tự Hai Ấn", "Assets/_Game/Scenes/Levels/Ruins/LV_Ruins_03.unity",
                "Khám phá cổ tự và đọc thứ tự các biểu tượng rune.", "Giải hai cụm công tắc theo thứ tự rồi đến đích.", "Chưa đo thời gian"),
            new StageDefinition(4, "L04", "Đèo Băng Xanh", "Assets/_Game/Scenes/Levels/Snow/LV_Snow_04.unity",
                "Chọn điểm đáp, tránh bẫy và quái vật trên đèo tuyết.", "Vượt công tắc cổng rune và đến đích.", "Chưa đo thời gian"),
            new StageDefinition(5, "L05", "Đỉnh Ấn Cổ", "Assets/_Game/Scenes/Levels/Ruins/LV_RuneSummit_05.unity",
                "Vượt chuỗi bẫy, bục di chuyển và các nhóm quái vật.", "Mở các cổng rune dọc đường và đến đích cuối.", "Chưa đo thời gian")
        };

        public static bool IsValid(int stage) => stage >= 1 && stage <= Count;
        public static StageDefinition Get(int stage)
        {
            if (!IsValid(stage)) throw new ArgumentOutOfRangeException(nameof(stage));
            return Stages[stage - 1];
        }

        public static StageDefinition FindByScenePath(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath)) return null;
            string normalized = scenePath.Replace('\\', '/');
            if (normalized == OriginalForest || normalized == VideoForest) return Stages[0];
            foreach (StageDefinition stage in Stages)
                if (string.Equals(stage.ScenePath, normalized, StringComparison.Ordinal)) return stage;
            return null;
        }

        public static int CountSecrets(int mask)
        {
            mask &= AllSecretsMask;
            return (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);
        }

        public static string FormatTime(int milliseconds)
        {
            if (milliseconds <= 0) return "Chưa ghi nhận";
            int seconds = milliseconds / 1000;
            return (seconds / 60).ToString(CultureInfo.InvariantCulture) + ":" +
                   (seconds % 60).ToString("00", CultureInfo.InvariantCulture);
        }
    }

    public sealed class StageDefinition
    {
        public int Number { get; }
        public string Id { get; }
        public string Name { get; }
        public string ScenePath { get; }
        public string Objective { get; }
        public string ClearCondition { get; }
        public string ExplorationTime { get; }

        internal StageDefinition(int number, string id, string name, string scenePath,
            string objective, string clearCondition, string explorationTime)
        {
            Number = number; Id = id; Name = name; ScenePath = scenePath;
            Objective = objective; ClearCondition = clearCondition; ExplorationTime = explorationTime;
        }
    }
}
