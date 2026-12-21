using System;
using UnityEngine;

namespace NordicPlatformer.Progression
{
    /// <summary>Versioned best records with backward-compatible completion bits.</summary>
    public static class CampaignProgress
    {
        public const string StorageKey = "NordicPlatformer.Campaign.CompletedMask";
        public const string RecordsStorageKey = "NordicPlatformer.Campaign.StageRecords.v1";
        public static event Action Changed;

        public static int CompletedCount
        {
            get
            {
                int count = 0;
                var document = ReadDocument(out _);
                foreach (StageRecord record in document.records) if (record.completed) count++;
                return count;
            }
        }

        public static bool IsCompleted(int stage)
        {
            return StageCatalog.IsValid(stage) && GetRecord(stage).completed;
        }

        public static StageRecord GetRecord(int stage)
        {
            StageCatalog.Get(stage); // Validate before accessing the array.
            return ReadDocument(out _).records[stage - 1].Copy();
        }

        public static bool RecordSceneCompletion(string scenePath)
        {
            return RecordSceneResult(scenePath, 0, 0, 0, false);
        }

        public static bool RecordSceneResult(string scenePath, int elapsedMs, int regularCoins,
            int secretsMask, bool dreamCompleted)
        {
            StageDefinition stage = StageCatalog.FindByScenePath(scenePath);
            return stage != null && RecordStageResult(stage.Number, elapsedMs, regularCoins, secretsMask, dreamCompleted);
        }

        public static bool RecordStageResult(int stage, int elapsedMs, int regularCoins,
            int secretsMask, bool dreamCompleted)
        {
            if (!StageCatalog.IsValid(stage)) return false;
            var document = ReadDocument(out bool writable);
            // A newer app may have written a richer document. Keep it intact on downgrade.
            if (writable)
            {
                var incoming = new StageRecord
                {
                    stageId = StageCatalog.Get(stage).Id, completed = true,
                    bestTimeMs = Math.Max(0, elapsedMs), bestRegularCoins = Math.Max(0, regularCoins),
                    secretsMask = Math.Max(0, secretsMask) & StageCatalog.AllSecretsMask, dreamCompleted = dreamCompleted
                };
                document.records[stage - 1] = StageRecord.Merge(document.records[stage - 1], incoming, incoming.stageId);
                PreserveMalformedSave();
                PlayerPrefs.SetString(RecordsStorageKey, JsonUtility.ToJson(document));
            }
            int mask = PlayerPrefs.GetInt(StorageKey, 0) | (1 << (stage - 1));
            PlayerPrefs.SetInt(StorageKey, CompletedMask(document, mask));
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        public static void EnsureMigrated()
        {
            var document = ReadDocument(out bool writable);
            if (!writable) return;
            string canonical = JsonUtility.ToJson(document);
            int mask = PlayerPrefs.GetInt(StorageKey, 0);
            int migratedMask = CompletedMask(document, mask);
            if (PlayerPrefs.GetString(RecordsStorageKey, "") == canonical && migratedMask == mask) return;
            PreserveMalformedSave();
            PlayerPrefs.SetString(RecordsStorageKey, canonical);
            PlayerPrefs.SetInt(StorageKey, migratedMask);
            PlayerPrefs.Save();
        }

        private static int CompletedMask(StageRecordsDocument document, int legacyMask)
        {
            for(int index=0;index<document.records.Length;index++)
                if(document.records[index].completed) legacyMask |= 1 << index;
            return legacyMask;
        }

        private static StageRecordsDocument ReadDocument(out bool writable)
        {
            StageRecordsDocument saved = null;
            string json = PlayerPrefs.GetString(RecordsStorageKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { saved = JsonUtility.FromJson<StageRecordsDocument>(json); }
                catch (ArgumentException) { /* Legacy completion bits remain usable. */ }
            }
            writable = saved == null || saved.schemaVersion <= 1;
            return StageRecordsDocument.Migrate(saved, PlayerPrefs.GetInt(StorageKey, 0));
        }

        private static void PreserveMalformedSave()
        {
            string json = PlayerPrefs.GetString(RecordsStorageKey, "");
            if (string.IsNullOrEmpty(json) || PlayerPrefs.HasKey(RecordsStorageKey + ".Recovery")) return;
            try { if (JsonUtility.FromJson<StageRecordsDocument>(json) != null) return; }
            catch (ArgumentException) { }
            PlayerPrefs.SetString(RecordsStorageKey + ".Recovery", json);
        }
    }
}
