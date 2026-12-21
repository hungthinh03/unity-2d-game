using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Hộp thoại hiệu chỉnh cử chỉ 10 giây lần đầu + tùy chỉnh ngưỡng tay trái/phải và đổi vai trò hai tay.
    /// </summary>
    public sealed class ARCalibrationModal : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private ARGestureConfig config;
        [SerializeField] private ARGameSession session;
        [SerializeField] private WebcamMediaPipeClient webcamClient;
        [SerializeField] private HandGestureDetector gestureDetector;
        [SerializeField] private ARGameManager manager;

        [Header("UI Controls")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private Slider jumpSlider;
        [SerializeField] private TMP_Text jumpValueText;
        [SerializeField] private Slider throwSlider;
        [SerializeField] private TMP_Text throwValueText;
        [SerializeField] private Toggle swapToggle;
        [SerializeField] private Toggle singleHandToggle;
        [SerializeField] private Toggle mirrorToggle;
        [SerializeField] private Toggle quizToggle;

        private bool calibrating;
        private float timeRemaining;
        private int sampledJumps;
        private int sampledThrows;
        private bool wasPlayingOnOpen;

        public void Bind(
            ARGestureConfig cfg,
            ARGameSession gameSession,
            WebcamMediaPipeClient client,
            HandGestureDetector detector,
            ARGameManager gameManager,
            TMP_Text timerLbl,
            TMP_Text statsLbl,
            Slider jmpSlider,
            TMP_Text jmpVal,
            Slider thrSlider,
            TMP_Text thrVal,
            Toggle swap,
            Toggle singleHand,
            Toggle mirror,
            Toggle quiz)
        {
            config = cfg;
            session = gameSession;
            webcamClient = client;
            gestureDetector = detector;
            manager = gameManager;
            timerText = timerLbl;
            statsText = statsLbl;
            jumpSlider = jmpSlider;
            jumpValueText = jmpVal;
            throwSlider = thrSlider;
            throwValueText = thrVal;
            swapToggle = swap;
            singleHandToggle = singleHand;
            mirrorToggle = mirror;
            quizToggle = quiz;
        }

        private void Awake()
        {
            if (jumpSlider != null) jumpSlider.onValueChanged.AddListener(v =>
            {
                if (config != null) config.jumpVelocityThreshold = v;
                RefreshValueLabels();
            });
            if (throwSlider != null) throwSlider.onValueChanged.AddListener(v =>
            {
                if (config != null)
                {
                    config.throwFlickSpeedThreshold = v;
                    config.throwPalmDeltaThreshold = Mathf.Clamp(v * 0.30f, 0.10f, 0.65f);
                }
                RefreshValueLabels();
            });
            if (swapToggle != null) swapToggle.onValueChanged.AddListener(v => { if (config != null) config.swapLeftRightHands = v; });
            if (singleHandToggle != null) singleHandToggle.onValueChanged.AddListener(v => { if (config != null) config.singleHandCombinedMode = v; });
            if (mirrorToggle != null) mirrorToggle.onValueChanged.AddListener(v =>
            {
                if (config != null) config.mirrorWebcam = v;
                config?.SaveUserPreferences();
                webcamClient?.SetMirrorEnabled(v);
            });
            if (quizToggle != null) quizToggle.onValueChanged.AddListener(v => { if (session != null) session.IsQuizModeEnabled = v; });
        }

        public void Open(bool fromPreRun)
        {
            wasPlayingOnOpen = !fromPreRun;
            if (config != null) config.LoadUserPreferences();
            SyncControlsFromData();
            sampledJumps = 0;
            sampledThrows = 0;
            timeRemaining = config != null ? config.calibrationSeconds : 10f;
            calibrating = true;

            if (gestureDetector != null)
            {
                gestureDetector.CanTriggerHaki = false;
                gestureDetector.OnJump += OnCalibJump;
                gestureDetector.OnDoubleJump += OnCalibJump;
                gestureDetector.OnThrow += OnCalibThrow;
            }

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            UpdateCalibrationText();
        }

        public void SaveAndFinish()
        {
            StopCalibrationSub();
            config?.SaveUserPreferences();
            if (config != null) webcamClient?.SetMirrorEnabled(config.mirrorWebcam);
            gameObject.SetActive(false);
            if (manager == null) return;
            if (!wasPlayingOnOpen) manager.FinishCalibrationAndPlay();
            else manager.ResumeFromCalibration();
        }

        public void ResetDefaults()
        {
            if (config == null) return;
            config.jumpVelocityThreshold = 0.42f;
            config.throwPalmDeltaThreshold = 0.18f;
            config.throwFlickSpeedThreshold = 0.56f;
            config.swapLeftRightHands = false;
            config.singleHandCombinedMode = false;
            config.mirrorWebcam = true;
            config.SaveUserPreferences();
            webcamClient?.SetMirrorEnabled(true);
            SyncControlsFromData();
        }

        private void OnDisable() => StopCalibrationSub();

        private void StopCalibrationSub()
        {
            calibrating = false;
            if (gestureDetector != null)
            {
                gestureDetector.OnJump -= OnCalibJump;
                gestureDetector.OnDoubleJump -= OnCalibJump;
                gestureDetector.OnThrow -= OnCalibThrow;
            }
        }

        private void OnCalibJump()
        {
            sampledJumps++;
            UpdateCalibrationText();
        }

        private void OnCalibThrow()
        {
            sampledThrows++;
            UpdateCalibrationText();
        }

        private void Update()
        {
            if (!calibrating) return;
            if (webcamClient == null || webcamClient.IsCameraAvailable || !webcamClient.IsConnecting)
            {
                timeRemaining -= Time.unscaledDeltaTime;
                if (timeRemaining <= 0f)
                {
                    timeRemaining = 0f;
                    calibrating = false;
                }
            }
            UpdateCalibrationText();
        }

        private void UpdateCalibrationText()
        {
            if (timerText != null)
            {
                timerText.text = calibrating
                    ? $"Đang thử cử chỉ: còn {Mathf.CeilToInt(timeRemaining)} giây — Thử búng tay trái lên & tay phải ra trước!"
                    : "Hoàn tất hiệu chỉnh! Điều chỉnh thanh trượt nếu cần rồi nhấn Lưu & Chơi.";
            }
            if (statsText != null)
            {
                string camInfo = webcamClient != null && webcamClient.IsCameraAvailable
                    ? $"Camera đang bật ({webcamClient.CurrentFps:0} FPS)"
                    : "Đang chờ camera / có thể chỉnh bằng tay";
                statsText.text = $"{camInfo}   •   Nhận Nhảy: {sampledJumps}   •   Nhận Ném: {sampledThrows}";
            }
        }

        private void SyncControlsFromData()
        {
            if (config != null)
            {
                if (jumpSlider != null) jumpSlider.SetValueWithoutNotify(config.jumpVelocityThreshold);
                if (throwSlider != null) throwSlider.SetValueWithoutNotify(config.throwFlickSpeedThreshold);
                if (swapToggle != null) swapToggle.SetIsOnWithoutNotify(config.swapLeftRightHands);
                if (singleHandToggle != null) singleHandToggle.SetIsOnWithoutNotify(config.singleHandCombinedMode);
                if (mirrorToggle != null) mirrorToggle.SetIsOnWithoutNotify(config.mirrorWebcam);
            }
            if (session != null && quizToggle != null)
            {
                quizToggle.SetIsOnWithoutNotify(session.IsQuizModeEnabled);
            }
            RefreshValueLabels();
        }

        private void RefreshValueLabels()
        {
            if (jumpValueText != null && config != null)
                jumpValueText.text = $"{config.jumpVelocityThreshold:0.00} khung/s";
            if (throwValueText != null && config != null)
                throwValueText.text = $"{config.throwFlickSpeedThreshold:0.00} khung/s";
        }
    }
}
