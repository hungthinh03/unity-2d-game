using System;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Nguồn sự kiện điều khiển chung cho chế độ AR (cử chỉ tay từ webcam và bàn phím/tay cầm dự phòng).
    /// </summary>
    public interface IGestureSource
    {
        event Action OnJump;
        event Action OnDoubleJump;
        event Action OnThrow;
        event Action OnPause;
        event Action OnResume;
        event Action OnHaki;
        event Action<ARQuizAnswer> OnQuizSelect;
        event Action<bool> OnHandsVisibilityChanged;

        bool HandsLost { get; }
        bool HasValidHands { get; }
        bool AreHandsTouching { get; }
        bool CanTriggerAirJump { get; set; }
        bool CanTriggerHaki { get; set; }
        bool IsQuizSelectionActive { get; set; }
        float HeadTiltNormalized { get; }
        float QuizProgressA { get; }
        float QuizProgressB { get; }

        bool TryGetHandAnchor(ARHandSide logicalSide, int landmarkIndex, out Vector2 normalizedPos);
    }
}
