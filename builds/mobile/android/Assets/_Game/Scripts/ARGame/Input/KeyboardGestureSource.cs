using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Điều khiển dự phòng qua bàn phím/tay cầm (Space = Nhảy/Nhảy đôi, J = Ném, P/Esc = Tạm dừng).
    /// </summary>
    public sealed class KeyboardGestureSource : MonoBehaviour, IGestureSource
    {
        [SerializeField] private float inputCooldown = 0.12f;

        private float nextJumpTime;
        private float nextThrowTime;
        private float nextPauseTime;
        private float nextQuizTime;
        private float nextHakiTime;

        public event Action OnJump;
        public event Action OnDoubleJump;
        public event Action OnThrow;
        public event Action OnPause;
        public event Action OnResume { add { } remove { } }
        public event Action OnHaki;
        public event Action<ARQuizAnswer> OnQuizSelect;
        public event Action<bool> OnHandsVisibilityChanged { add { } remove { } }

        public bool HandsLost => false;
        public bool HasValidHands => false;
        public bool AreHandsTouching => false;
        public bool CanTriggerAirJump { get; set; }
        public bool CanTriggerHaki { get; set; } = true;
        public bool IsQuizSelectionActive { get; set; }
        public float HeadTiltNormalized { get; private set; }
        public float QuizProgressA => 0f;
        public float QuizProgressB => 0f;
        public bool InputEnabled { get; set; } = true;

        public bool TryGetHandAnchor(ARHandSide logicalSide, int landmarkIndex, out Vector2 normalizedPos)
        {
            normalizedPos = Vector2.zero;
            return false;
        }

        private void Update()
        {
            if (!InputEnabled) return;
            float now = Time.unscaledTime;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            bool pausePressed = (kb != null && (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                || (pad != null && (pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame));
            if (pausePressed && now >= nextPauseTime)
            {
                nextPauseTime = now + inputCooldown;
                OnPause?.Invoke();
                return;
            }

            bool jumpPressed = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (jumpPressed && now >= nextJumpTime)
            {
                nextJumpTime = now + inputCooldown;
                if (CanTriggerAirJump) OnDoubleJump?.Invoke();
                else OnJump?.Invoke();
            }

            bool throwPressed = (kb != null && (kb.jKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame))
                || (pad != null && (pad.buttonWest.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame));
            if (throwPressed && now >= nextThrowTime)
            {
                nextThrowTime = now + inputCooldown;
                OnThrow?.Invoke();
            }

            bool hakiPressed = (kb != null && kb.hKey.wasPressedThisFrame)
                || (pad != null && (pad.buttonNorth.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame));
            if (CanTriggerHaki && hakiPressed && now >= nextHakiTime)
            {
                nextHakiTime = now + inputCooldown;
                OnHaki?.Invoke();
            }

            HeadTiltNormalized = Mathf.MoveTowards(HeadTiltNormalized, 0f, Time.unscaledDeltaTime * 4f);
            if (IsQuizSelectionActive && now >= nextQuizTime)
            {
                bool pickA = (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame))
                    || (pad != null && pad.dpad.left.wasPressedThisFrame);
                bool pickB = (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame))
                    || (pad != null && pad.dpad.right.wasPressedThisFrame);
                if (pickA)
                {
                    nextQuizTime = now + inputCooldown;
                    HeadTiltNormalized = -1f;
                    OnQuizSelect?.Invoke(ARQuizAnswer.A);
                }
                else if (pickB)
                {
                    nextQuizTime = now + inputCooldown;
                    HeadTiltNormalized = 1f;
                    OnQuizSelect?.Invoke(ARQuizAnswer.B);
                }
            }
#endif
        }
    }
}
