using UnityEngine;

namespace NordicPlatformer.ARGame
{
    [CreateAssetMenu(menuName = "Nordic/AR Game/Gesture Config", fileName = "ARGestureConfig")]
    public sealed class ARGestureConfig : ScriptableObject
    {
        private const string PrefPrefix = "Woody.AR.Gesture.";
        private const int CurrentPrefVersion = 4;

        [Header("Smoothing & Debounce")]
        [Range(3, 9)] public int smoothingWindow = 5;
        [Range(0.1f, 0.6f)] public float eventCooldown = 0.18f;
        [Range(0.5f, 3.0f)] public float handLostTimeout = 1.5f;

        [Header("Jump Gesture (Left Hand Up Flick)")]
        [Tooltip("Ngưỡng vận tốc đi lên của đầu ngón trỏ/bàn tay (tính theo chiều cao khung/giây).")]
        [Range(0.25f, 1.5f)] public float jumpVelocityThreshold = 0.42f;
        [Range(0.05f, 0.5f)] public float jumpRearmVelocity = 0.16f;

        [Header("Throw Gesture (Right Hand Push / Flick)")]
        [Tooltip("Tốc độ tăng kích thước lòng bàn tay (đẩy ra trước).")]
        [Range(0.08f, 0.8f)] public float throwPalmDeltaThreshold = 0.18f;
        [Tooltip("Ngưỡng vận tốc vẩy tay phải dự phòng (chiều khung/giây).")]
        [Range(0.30f, 1.6f)] public float throwFlickSpeedThreshold = 0.56f;

        [Header("Pause & Resume Gestures")]
        [Range(0.15f, 1.0f)] public float pauseHoldSeconds = 0.35f;
        [Tooltip("Giữ cả 2 nắm tay khép chặt (giây) để tiếp tục khi đang Tạm dừng.")]
        [Range(0.15f, 1.0f)] public float resumeHoldSeconds = 0.28f;

        [Header("Quiz Head Shake/Tilt (Left = A, Right = B)")]
        [Tooltip("Ngưỡng nghiêng/lắc đầu sang trái hoặc phải (-1..+1).")]
        [Range(0.15f, 0.70f)] public float headTiltThreshold = 0.26f;
        [Tooltip("Thời gian giữ nghiêng đầu (giây) để chốt đáp án A/B.")]
        [Range(0.10f, 0.60f)] public float headTiltHoldSeconds = 0.20f;

        [Header("Haki Conqueror Skill (Touch Both Hands)")]
        [Tooltip("Thời gian giữ 2 tay / đầu ngón trỏ chạm gần nhau (giây) để kích hoạt Haki Bá Vương.")]
        [Range(0.03f, 0.40f)] public float hakiTouchHoldSeconds = 0.08f;

        [Header("Accessibility & Modes")]
        public bool swapLeftRightHands;
        public bool singleHandCombinedMode;
        public bool mirrorWebcam = true;
        [Range(5, 15)] public int calibrationSeconds = 10;

        public void LoadUserPreferences()
        {
            if (PlayerPrefs.GetInt(PrefPrefix + "PrefVer", 1) < CurrentPrefVersion)
            {
                PlayerPrefs.SetFloat(PrefPrefix + "JumpThresh", jumpVelocityThreshold);
                PlayerPrefs.SetFloat(PrefPrefix + "ThrowPalm", throwPalmDeltaThreshold);
                PlayerPrefs.SetFloat(PrefPrefix + "ThrowFlick", throwFlickSpeedThreshold);
                PlayerPrefs.SetInt(PrefPrefix + "PrefVer", CurrentPrefVersion);
                PlayerPrefs.Save();
            }
            jumpVelocityThreshold = PlayerPrefs.GetFloat(PrefPrefix + "JumpThresh", jumpVelocityThreshold);
            throwPalmDeltaThreshold = PlayerPrefs.GetFloat(PrefPrefix + "ThrowPalm", throwPalmDeltaThreshold);
            throwFlickSpeedThreshold = PlayerPrefs.GetFloat(PrefPrefix + "ThrowFlick", throwFlickSpeedThreshold);
            swapLeftRightHands = PlayerPrefs.GetInt(PrefPrefix + "SwapHands", swapLeftRightHands ? 1 : 0) == 1;
            singleHandCombinedMode = PlayerPrefs.GetInt(PrefPrefix + "SingleHand", singleHandCombinedMode ? 1 : 0) == 1;
            mirrorWebcam = PlayerPrefs.GetInt(PrefPrefix + "Mirror", mirrorWebcam ? 1 : 0) == 1;
        }

        public void SaveUserPreferences()
        {
            PlayerPrefs.SetInt(PrefPrefix + "PrefVer", CurrentPrefVersion);
            PlayerPrefs.SetFloat(PrefPrefix + "JumpThresh", jumpVelocityThreshold);
            PlayerPrefs.SetFloat(PrefPrefix + "ThrowPalm", throwPalmDeltaThreshold);
            PlayerPrefs.SetFloat(PrefPrefix + "ThrowFlick", throwFlickSpeedThreshold);
            PlayerPrefs.SetInt(PrefPrefix + "SwapHands", swapLeftRightHands ? 1 : 0);
            PlayerPrefs.SetInt(PrefPrefix + "SingleHand", singleHandCombinedMode ? 1 : 0);
            PlayerPrefs.SetInt(PrefPrefix + "Mirror", mirrorWebcam ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
