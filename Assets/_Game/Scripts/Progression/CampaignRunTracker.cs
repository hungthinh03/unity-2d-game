using NordicPlatformer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NordicPlatformer.Progression
{
    /// <summary>Scene-local measurements; best records are written only on successful completion.</summary>
    [DisallowMultipleComponent]
    public sealed class CampaignRunTracker : MonoBehaviour
    {
        private GameSession session;
        public float ElapsedSeconds { get; private set; }
        public int SecretsMask { get; private set; }
        public bool DreamCompleted { get; private set; }
        public bool HasCommitted { get; private set; }
        public StageRunResult Result { get; private set; }
        public StageRecord PreviousBest { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SubscribeToScenes()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (StageCatalog.FindByScenePath(scene.path) == null) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<GameSession>(true);
                if (found == null) continue;
                Ensure(found);
                return;
            }
        }

        public static CampaignRunTracker Ensure(GameSession gameSession)
        {
            if (gameSession == null || StageCatalog.FindByScenePath(gameSession.gameObject.scene.path) == null) return null;
            var tracker = gameSession.GetComponent<CampaignRunTracker>();
            if (tracker == null) tracker = gameSession.gameObject.AddComponent<CampaignRunTracker>();
            tracker.Bind(gameSession);
            return tracker;
        }

        private void Awake() => Bind(GetComponent<GameSession>());
        private void OnEnable()
        {
            if (session != null) { session.Changed -= SessionChanged; session.Changed += SessionChanged; }
        }
        private void OnDisable() { if (session != null) session.Changed -= SessionChanged; }
        private void Bind(GameSession value)
        {
            if (session == value) return;
            if (session != null) session.Changed -= SessionChanged;
            session = value;
            if (isActiveAndEnabled && session != null) session.Changed += SessionChanged;
        }

        private void Update()
        {
            if (session != null && session.State == SessionState.Playing && !HasCommitted)
                ElapsedSeconds += Time.deltaTime;
        }

        public void RecordSecret(int index)
        {
            if (index >= 0 && index < 3 && !HasCommitted) SecretsMask |= 1 << index;
        }
        public void MarkDreamCompleted() { if (!HasCommitted) DreamCompleted = true; }

        public void Commit(int elapsedMs, int regularCoins, int secretsMask, bool dreamCompleted)
        {
            if (HasCommitted || session == null) return;
            if (session.State != SessionState.Completing && session.State != SessionState.Completed) return;
            var stage = StageCatalog.FindByScenePath(gameObject.scene.path);
            if (stage == null) return;
            Result = new StageRunResult(stage.Number, Mathf.Max(0, elapsedMs), Mathf.Max(0, regularCoins),
                Mathf.Max(0,secretsMask) & StageCatalog.AllSecretsMask, dreamCompleted);
            PreviousBest = CampaignProgress.GetRecord(stage.Number);
            SecretsMask = Result.SecretsMask; DreamCompleted = Result.DreamCompleted;
            HasCommitted = CampaignProgress.RecordStageResult(stage.Number, Result.ElapsedMs,
                Result.RegularCoins, Result.SecretsMask, Result.DreamCompleted);
            if (HasCommitted && Application.isPlaying) Leaderboard.Record(Result);
        }

        private void SessionChanged()
        {
            if (session != null && session.State == SessionState.Completed && !HasCommitted)
                Commit(Mathf.RoundToInt(ElapsedSeconds * 1000), session.CollectedCoins, SecretsMask, DreamCompleted);
        }
    }

    public readonly struct StageRunResult
    {
        public int Stage { get; }
        public int ElapsedMs { get; }
        public int RegularCoins { get; }
        public int SecretsMask { get; }
        public bool DreamCompleted { get; }
        public StageRunResult(int stage, int elapsedMs, int regularCoins, int secretsMask, bool dreamCompleted)
        {
            Stage = stage; ElapsedMs = elapsedMs; RegularCoins = regularCoins;
            SecretsMask = secretsMask; DreamCompleted = dreamCompleted;
        }
    }
}
