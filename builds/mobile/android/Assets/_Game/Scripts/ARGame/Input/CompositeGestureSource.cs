using System;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Hợp nhất nguồn cử chỉ tay và bàn phím dự phòng qua một IGestureSource duy nhất.
    /// </summary>
    public sealed class CompositeGestureSource : MonoBehaviour, IGestureSource
    {
        [SerializeField] private HandGestureDetector handSource;
        [SerializeField] private KeyboardGestureSource keyboardSource;

        private bool canTriggerAirJump;
        private bool canTriggerHaki = true;
        private bool isQuizSelectionActive;

        public event Action OnJump;
        public event Action OnDoubleJump;
        public event Action OnThrow;
        public event Action OnPause;
        public event Action OnResume;
        public event Action OnHaki;
        public event Action<ARQuizAnswer> OnQuizSelect;
        public event Action<bool> OnHandsVisibilityChanged;

        public bool HandsLost => handSource != null && handSource.HandsLost;
        public bool HasValidHands => handSource != null && handSource.HasValidHands;
        public bool AreHandsTouching => handSource != null && handSource.AreHandsTouching;
        public float HeadTiltNormalized => handSource != null && Mathf.Abs(handSource.HeadTiltNormalized) > 0.01f
            ? handSource.HeadTiltNormalized
            : (keyboardSource != null ? keyboardSource.HeadTiltNormalized : 0f);
        public float QuizProgressA => handSource != null ? handSource.QuizProgressA : 0f;
        public float QuizProgressB => handSource != null ? handSource.QuizProgressB : 0f;

        public bool CanTriggerAirJump
        {
            get => canTriggerAirJump;
            set
            {
                canTriggerAirJump = value;
                if (handSource != null) handSource.CanTriggerAirJump = value;
                if (keyboardSource != null) keyboardSource.CanTriggerAirJump = value;
            }
        }

        public bool CanTriggerHaki
        {
            get => canTriggerHaki;
            set
            {
                canTriggerHaki = value;
                if (handSource != null) handSource.CanTriggerHaki = value;
                if (keyboardSource != null) keyboardSource.CanTriggerHaki = value;
            }
        }

        public bool IsQuizSelectionActive
        {
            get => isQuizSelectionActive;
            set
            {
                isQuizSelectionActive = value;
                if (handSource != null) handSource.IsQuizSelectionActive = value;
                if (keyboardSource != null) keyboardSource.IsQuizSelectionActive = value;
            }
        }

        public void Initialize(HandGestureDetector hand, KeyboardGestureSource keyboard)
        {
            Unsubscribe();
            handSource = hand;
            keyboardSource = keyboard;
            Subscribe();
        }

        private void Awake() => Subscribe();
        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            Unsubscribe();
            if (handSource != null)
            {
                handSource.OnJump += RaiseJump;
                handSource.OnDoubleJump += RaiseDoubleJump;
                handSource.OnThrow += RaiseThrow;
                handSource.OnPause += RaisePause;
                handSource.OnResume += RaiseResume;
                handSource.OnHaki += RaiseHaki;
                handSource.OnQuizSelect += RaiseQuizSelect;
                handSource.OnHandsVisibilityChanged += RaiseHandsVisibility;
            }
            if (keyboardSource != null)
            {
                keyboardSource.OnJump += RaiseJump;
                keyboardSource.OnDoubleJump += RaiseDoubleJump;
                keyboardSource.OnThrow += RaiseThrow;
                keyboardSource.OnPause += RaisePause;
                keyboardSource.OnHaki += RaiseHaki;
                keyboardSource.OnQuizSelect += RaiseQuizSelect;
            }
        }

        private void Unsubscribe()
        {
            if (handSource != null)
            {
                handSource.OnJump -= RaiseJump;
                handSource.OnDoubleJump -= RaiseDoubleJump;
                handSource.OnThrow -= RaiseThrow;
                handSource.OnPause -= RaisePause;
                handSource.OnResume -= RaiseResume;
                handSource.OnHaki -= RaiseHaki;
                handSource.OnQuizSelect -= RaiseQuizSelect;
                handSource.OnHandsVisibilityChanged -= RaiseHandsVisibility;
            }
            if (keyboardSource != null)
            {
                keyboardSource.OnJump -= RaiseJump;
                keyboardSource.OnDoubleJump -= RaiseDoubleJump;
                keyboardSource.OnThrow -= RaiseThrow;
                keyboardSource.OnPause -= RaisePause;
                keyboardSource.OnHaki -= RaiseHaki;
                keyboardSource.OnQuizSelect -= RaiseQuizSelect;
            }
        }

        public bool TryGetHandAnchor(ARHandSide logicalSide, int landmarkIndex, out Vector2 normalizedPos)
        {
            if (handSource != null && handSource.TryGetHandAnchor(logicalSide, landmarkIndex, out normalizedPos))
                return true;
            normalizedPos = Vector2.zero;
            return false;
        }

        private void RaiseJump() => OnJump?.Invoke();
        private void RaiseDoubleJump() => OnDoubleJump?.Invoke();
        private void RaiseThrow() => OnThrow?.Invoke();
        private void RaisePause() => OnPause?.Invoke();
        private void RaiseResume() => OnResume?.Invoke();
        private void RaiseHaki() => OnHaki?.Invoke();
        private void RaiseQuizSelect(ARQuizAnswer answer) => OnQuizSelect?.Invoke(answer);
        private void RaiseHandsVisibility(bool visible) => OnHandsVisibilityChanged?.Invoke(visible);
    }
}
