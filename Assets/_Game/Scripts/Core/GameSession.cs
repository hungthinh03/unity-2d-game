using System;
using NordicPlatformer.Input;
using NordicPlatformer.Progression;
using UnityEngine;

namespace NordicPlatformer.Core
{
    public enum SessionState { Playing, Paused, Completed, Completing, Modal }
    public sealed class GameSession : MonoBehaviour
    {
        public const float GoalActivationDuration = 2f;
        public const float CompletionPanelDelay = GoalActivationDuration + .4f;
        [SerializeField] private PlayerInputReader input;
        public int Coins { get; private set; }
        public int CollectedCoins { get; private set; }
        public SessionState State { get; private set; }
        public double? CompletionStartedAt { get; private set; }
        public Vector3? CompletionOrigin { get; private set; }
        public event Action Changed;
        public event Action RegularCoinPickedUp;
        public event Action<int, Vector3, Sprite, float> SecretCoinPickedUp;
        public void ShowSecretPickup(int foundCount, Vector3 center, Sprite face, float diameter)
            => SecretCoinPickedUp?.Invoke(foundCount, center, face, diameter);
        public PlayerInputReader Input => input;
        private void Awake() { Coins = 0; State = SessionState.Playing; Time.timeScale = 1; }
        private void OnEnable() { if (input != null) input.PausePressed += TogglePause; }
        private void OnDisable() { if (input != null) input.PausePressed -= TogglePause; Time.timeScale = 1; }
        public void AddCoin(int count) => CreditCoins(count);

        private void Start()
        {
            if (StageCatalog.FindByScenePath(gameObject.scene.path) == null) return;
            var transport = AdafruitIOManager.Instance;
            if (transport == null || !transport.TryGetComponent<MailboxManager>(out var mailbox)) return;
            mailbox.Initialize();
            int amount = mailbox.TakePendingCoins(int.MaxValue - Coins);
            if (amount == 0) return;
            Coins += amount;
            Changed?.Invoke();
        }

        public void CollectRegularCoin(int count)
        {
            if (CreditCoins(count)) RegularCoinPickedUp?.Invoke();
        }

        private bool CreditCoins(int count)
        {
            if (State != SessionState.Playing || count <= 0) return false;
            Coins += count;
            CollectedCoins += count;
            Changed?.Invoke();
            return true;
        }
        public bool TrySpendCoins(int cost) { if (State != SessionState.Playing || cost < 0 || Coins < cost) return false; Coins -= cost; Changed?.Invoke(); return true; }
        public void TogglePause() { if (State == SessionState.Playing || State == SessionState.Paused) SetState(State == SessionState.Paused ? SessionState.Playing : SessionState.Paused); }
        public void Resume() { if (State == SessionState.Paused) SetState(SessionState.Playing); }
        public bool BeginModal() { if (State != SessionState.Playing) return false; SetState(SessionState.Modal); return true; }
        public void EndModal() { if (State == SessionState.Modal) SetState(SessionState.Playing); }
        public bool BeginCompletion(Vector3? origin = null)
        {
            if (State != SessionState.Playing) return false;
            CompletionStartedAt = Time.unscaledTimeAsDouble;
            CompletionOrigin = origin;
            SetState(SessionState.Completing); return true;
        }
        public void Complete() { if (State == SessionState.Playing || State == SessionState.Completing) SetState(SessionState.Completed); }
        private void SetState(SessionState state)
        {
            State = state; input?.SetGameplayEnabled(state == SessionState.Playing);
            Time.timeScale = state == SessionState.Playing ? 1 : 0; Changed?.Invoke();
        }
    }
}
