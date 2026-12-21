using System;

namespace NordicPlatformer.Progression
{
    /// <summary>A best record, never the state of a resumable run. Zero time means unknown.</summary>
    [Serializable]
    public sealed class StageRecord
    {
        public string stageId;
        public bool completed;
        public int bestTimeMs;
        public int bestRegularCoins;
        public int secretsMask;
        public bool dreamCompleted;

        public StageRecord Copy() => new StageRecord
        {
            stageId = stageId, completed = completed, bestTimeMs = bestTimeMs,
            bestRegularCoins = bestRegularCoins, secretsMask = secretsMask,
            dreamCompleted = dreamCompleted
        };

        /// <summary>Pure merge: useful for migration and validation without touching the player's save.</summary>
        public static StageRecord Merge(StageRecord previous, StageRecord incoming, string stageId)
        {
            var result = new StageRecord { stageId = stageId };
            Accumulate(result, previous);
            Accumulate(result, incoming);
            return result;
        }

        private static void Accumulate(StageRecord result, StageRecord source)
        {
            if (source == null) return;
            result.completed |= source.completed;
            if (source.bestTimeMs > 0 && (result.bestTimeMs == 0 || source.bestTimeMs < result.bestTimeMs))
                result.bestTimeMs = source.bestTimeMs;
            result.bestRegularCoins = Math.Max(result.bestRegularCoins, source.bestRegularCoins);
            result.secretsMask |= Math.Max(0, source.secretsMask) & StageCatalog.AllSecretsMask;
            result.dreamCompleted |= source.dreamCompleted;
        }
    }

    [Serializable]
    public sealed class StageRecordsDocument
    {
        public int schemaVersion = 1;
        public StageRecord[] records = new StageRecord[StageCatalog.Count];

        /// <summary>Canonicalizes an old/partial document and unions its clears with the legacy mask.</summary>
        public static StageRecordsDocument Migrate(StageRecordsDocument source, int legacyMask)
        {
            var result = new StageRecordsDocument();
            for (int stage = 1; stage <= StageCatalog.Count; stage++)
            {
                string id = StageCatalog.Get(stage).Id;
                var record = new StageRecord { stageId = id, completed = (legacyMask & (1 << (stage - 1))) != 0 };
                if (source != null && source.records != null)
                    foreach (StageRecord saved in source.records)
                        if (saved != null && saved.stageId == id) record = StageRecord.Merge(record, saved, id);
                result.records[stage - 1] = record;
            }
            return result;
        }
    }
}
