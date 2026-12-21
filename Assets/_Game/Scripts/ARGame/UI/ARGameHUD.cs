using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Điều khiển toàn bộ HUD AR: khung webcam gương + xương bàn tay, 10 tim băng, thanh 5 đạn hồi phục,
    /// tường/thùng đã phá, quãng đường, điểm cao nhất, câu hỏi Quiz A/B, cảnh báo mất tay và các hộp thoại.
    /// </summary>
    public sealed class ARGameHUD : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private ARGameManager manager;
        [SerializeField] private ARGameSession session;
        [SerializeField] private WebcamMediaPipeClient webcamClient;
        [SerializeField] private ARGestureConfig gestureConfig;

        [Header("Webcam Top Bay")]
        [SerializeField] private RawImage webcamRawImage;
        [SerializeField] private AspectRatioFitter webcamAspectFitter;
        [SerializeField] private ARHandSkeletonOverlay skeletonOverlay;
        [SerializeField] private TMP_Text webcamStatusText;
        [SerializeField] private TMP_Text leftHandRoleText;
        [SerializeField] private TMP_Text rightHandRoleText;

        [Header("Gameplay HUD")]
        [SerializeField] private Image[] heartSlots;
        [SerializeField] private Sprite heartFullSprite;
        [SerializeField] private Sprite heartEmptySprite;
        [SerializeField] private Image[] ammoPips;
        [SerializeField] private Image ammoRechargeFill;
        [SerializeField] private TMP_Text ammoCountText;
        [SerializeField] private TMP_Text wallCountText;
        [SerializeField] private TMP_Text barrelCountText;
        [SerializeField] private TMP_Text distanceText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private TMP_Text stageNoticeText;
        [SerializeField] private GameObject boatBoostRoot;
        [SerializeField] private TMP_Text boatBoostLabel;
        [SerializeField] private RectTransform hakiSkillRoot;
        [SerializeField] private Image hakiIconImage;
        [SerializeField] private Image hakiCooldownRing;
        [SerializeField] private Image hakiCooldownMaskOverlay;
        [SerializeField] private GameObject quizBannerRoot;
        [SerializeField] private TMP_Text quizQuestionText;
        [SerializeField] private TMP_Text quizOptionsText;

        [Header("Modal Overlays")]
        [SerializeField] private GameObject preRunPanel;
        [SerializeField] private Toggle preRunQuizToggle;
        [SerializeField] private Toggle preRunSwapHandsToggle;
        [SerializeField] private ARCalibrationModal calibrationModal;
        [SerializeField] private GameObject handLostOverlay;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text gameOverSummaryText;

        [Header("Game Over Stat Values")]
        [SerializeField] private TMP_Text overScoreValueText;
        [SerializeField] private TMP_Text overBestValueText;
        [SerializeField] private TMP_Text overDistanceValueText;
        [SerializeField] private TMP_Text overDragonsValueText;
        [SerializeField] private TMP_Text overWallsValueText;
        [SerializeField] private TMP_Text overBarrelsValueText;

        [Header("Quiz Side Cards (TopWebcamBay)")]
        [SerializeField] private GameObject quizOptionARoot;
        [SerializeField] private TMP_Text quizOptionAAnswerText;
        [SerializeField] private TMP_Text quizOptionAHintText;
        [SerializeField] private Image quizOptionAFillBar;
        [SerializeField] private Outline quizOptionAGlow;
        [SerializeField] private GameObject quizOptionBRoot;
        [SerializeField] private TMP_Text quizOptionBAnswerText;
        [SerializeField] private TMP_Text quizOptionBHintText;
        [SerializeField] private Image quizOptionBFillBar;
        [SerializeField] private Outline quizOptionBGlow;

        private float quizFeedbackTimer;
        private ARQuizQuestion quizFeedbackQuestion;
        private ARQuizAnswer quizFeedbackChosen;
        private bool quizFeedbackCorrect;

        public void WireUI(
            ARGameManager mgr,
            ARGameSession gameSession,
            WebcamMediaPipeClient client,
            ARGestureConfig cfg,
            RawImage camImage,
            AspectRatioFitter camAspect,
            ARHandSkeletonOverlay skelOverlay,
            TMP_Text camStatus,
            TMP_Text leftRole,
            TMP_Text rightRole,
            Image[] hearts,
            Sprite fullHeart,
            Sprite emptyHeart,
            Image[] pips,
            Image rechargeBar,
            TMP_Text ammoTxt,
            TMP_Text wallTxt,
            TMP_Text barrelTxt,
            TMP_Text distTxt,
            TMP_Text scTxt,
            TMP_Text bestTxt,
            TMP_Text noticeTxt,
            GameObject quizRoot,
            TMP_Text quizPrompt,
            TMP_Text quizChoices,
            GameObject preRun,
            Toggle preQuiz,
            Toggle preSwap,
            ARCalibrationModal calibModal,
            GameObject lostOverlay,
            GameObject pauseObj,
            GameObject overObj,
            TMP_Text overSummary)
        {
            manager = mgr;
            session = gameSession;
            webcamClient = client;
            gestureConfig = cfg;
            webcamRawImage = camImage;
            webcamAspectFitter = camAspect;
            skeletonOverlay = skelOverlay;
            webcamStatusText = camStatus;
            leftHandRoleText = leftRole;
            rightHandRoleText = rightRole;
            heartSlots = hearts;
            heartFullSprite = fullHeart;
            heartEmptySprite = emptyHeart;
            ammoPips = pips;
            ammoRechargeFill = rechargeBar;
            ammoCountText = ammoTxt;
            wallCountText = wallTxt;
            barrelCountText = barrelTxt;
            distanceText = distTxt;
            scoreText = scTxt;
            bestScoreText = bestTxt;
            stageNoticeText = noticeTxt;
            quizBannerRoot = quizRoot;
            quizQuestionText = quizPrompt;
            quizOptionsText = quizChoices;
            preRunPanel = preRun;
            preRunQuizToggle = preQuiz;
            preRunSwapHandsToggle = preSwap;
            calibrationModal = calibModal;
            handLostOverlay = lostOverlay;
            pausePanel = pauseObj;
            gameOverPanel = overObj;
            gameOverSummaryText = overSummary;
        }

        public void WireBoatBoostBadge(GameObject root, TMP_Text label)
        {
            boatBoostRoot = root;
            boatBoostLabel = label;
            if (boatBoostRoot != null) boatBoostRoot.SetActive(false);
        }

        public void WireHakiSkillBadge(
            RectTransform root,
            Image icon,
            Image ring,
            Image darkMask = null)
        {
            hakiSkillRoot = root;
            hakiIconImage = icon;
            hakiCooldownRing = ring;
            hakiCooldownMaskOverlay = darkMask;
        }

        public void WireGameOverStatTexts(TMP_Text scoreVal, TMP_Text bestVal, TMP_Text distVal, TMP_Text dragonVal, TMP_Text wallVal, TMP_Text barrelVal)
        {
            overScoreValueText = scoreVal;
            overBestValueText = bestVal;
            overDistanceValueText = distVal;
            overDragonsValueText = dragonVal;
            overWallsValueText = wallVal;
            overBarrelsValueText = barrelVal;
        }

        public void WireQuizOptionCards(
            GameObject aRoot, TMP_Text aAnswer, TMP_Text aHint, Image aFill, Outline aGlow,
            GameObject bRoot, TMP_Text bAnswer, TMP_Text bHint, Image bFill, Outline bGlow)
        {
            quizOptionARoot = aRoot;
            quizOptionAAnswerText = aAnswer;
            quizOptionAHintText = aHint;
            quizOptionAFillBar = aFill;
            quizOptionAGlow = aGlow;
            quizOptionBRoot = bRoot;
            quizOptionBAnswerText = bAnswer;
            quizOptionBHintText = bHint;
            quizOptionBFillBar = bFill;
            quizOptionBGlow = bGlow;
            if (quizOptionARoot != null) quizOptionARoot.SetActive(false);
            if (quizOptionBRoot != null) quizOptionBRoot.SetActive(false);
        }

        private void Awake()
        {
            if (session != null) session.Changed += RefreshHUD;
            if (webcamClient != null) webcamClient.OnFrameReceived += OnWebcamFrame;
            if (manager != null && manager.Spawner != null) manager.Spawner.QuizResolved += HandleQuizResolved;

            if (preRunQuizToggle != null)
            {
                preRunQuizToggle.onValueChanged.AddListener(v => { if (session != null) session.IsQuizModeEnabled = v; });
            }
            if (preRunSwapHandsToggle != null)
            {
                preRunSwapHandsToggle.onValueChanged.AddListener(v =>
                {
                    if (gestureConfig != null)
                    {
                        gestureConfig.swapLeftRightHands = v;
                        gestureConfig.SaveUserPreferences();
                    }
                    RefreshHandRoleLabels();
                });
            }
        }

        private void OnDestroy()
        {
            if (session != null) session.Changed -= RefreshHUD;
            if (webcamClient != null) webcamClient.OnFrameReceived -= OnWebcamFrame;
            if (manager != null && manager.Spawner != null) manager.Spawner.QuizResolved -= HandleQuizResolved;
        }

        private void HandleQuizResolved(ARQuizAnswer chosen, bool correct, ARQuizQuestion question)
        {
            quizFeedbackChosen = chosen;
            quizFeedbackCorrect = correct;
            quizFeedbackQuestion = question;
            quizFeedbackTimer = 1.05f;
        }

        public void ShowPreRunPanel()
        {
            quizFeedbackTimer = 0f;
            HideQuizOverlays();
            if (preRunQuizToggle != null && session != null) preRunQuizToggle.SetIsOnWithoutNotify(session.IsQuizModeEnabled);
            if (preRunSwapHandsToggle != null && gestureConfig != null) preRunSwapHandsToggle.SetIsOnWithoutNotify(gestureConfig.swapLeftRightHands);
            if (preRunPanel != null) preRunPanel.SetActive(true);
            calibrationModal?.gameObject.SetActive(false);
            if (handLostOverlay != null) handLostOverlay.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            RefreshHUD();
            RefreshHandRoleLabels();
        }

        public void ShowCalibrationPanel()
        {
            quizFeedbackTimer = 0f;
            HideQuizOverlays();
            if (preRunPanel != null) preRunPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (handLostOverlay != null) handLostOverlay.SetActive(false);
            calibrationModal?.Open(manager != null && (manager.IsPreRunOpen || (session != null && !session.IsPlaying)));
        }

        public void ShowGameplayHUD()
        {
            quizFeedbackTimer = 0f;
            HideQuizOverlays();
            if (preRunPanel != null) preRunPanel.SetActive(false);
            calibrationModal?.gameObject.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            UpdateOverlays();
            RefreshHUD();
            RefreshHandRoleLabels();
        }

        private void HideQuizOverlays()
        {
            if (quizBannerRoot != null) quizBannerRoot.SetActive(false);
            if (quizOptionARoot != null) quizOptionARoot.SetActive(false);
            if (quizOptionBRoot != null) quizOptionBRoot.SetActive(false);
        }

        public void ShowGameOverPanel()
        {
            UpdateOverlays();
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
                gameOverPanel.transform.SetAsLastSibling();
            }
            if (session != null)
            {
                if (overScoreValueText != null) overScoreValueText.text = session.TotalScore.ToString();
                if (overBestValueText != null) overBestValueText.text = session.BestScore.ToString();
                if (overDistanceValueText != null) overDistanceValueText.text = $"{Mathf.FloorToInt(session.DistanceMeters)} m";
                if (overDragonsValueText != null) overDragonsValueText.text = session.DragonsDefeated.ToString();
                if (overWallsValueText != null) overWallsValueText.text = session.WallsBroken.ToString();
                if (overBarrelsValueText != null) overBarrelsValueText.text = session.BarrelsBroken.ToString();

                if (gameOverSummaryText != null)
                {
                    gameOverSummaryText.text =
                        $"Điểm: {session.TotalScore} • Kỷ lục: {session.BestScore}\n" +
                        $"{Mathf.FloorToInt(session.DistanceMeters)} m • Rồng: {session.DragonsDefeated} • Tường: {session.WallsBroken} • Thùng: {session.BarrelsBroken}";
                }
            }
        }

        public void UpdateOverlays()
        {
            if (manager == null || session == null) return;
            bool paused = session.IsPaused && !session.IsGameOver && !manager.IsPreRunOpen && !manager.IsCalibrationOpen;
            bool lost = paused && manager.PausedByHandLoss;
            bool userPause = paused && !lost;

            if (handLostOverlay != null) handLostOverlay.SetActive(lost);
            if (pausePanel != null) pausePanel.SetActive(userPause);
        }

        private void Update()
        {
            RefreshDynamicStatus();
        }

        private void OnWebcamFrame(ARHandFrame frame)
        {
            if (webcamRawImage != null && webcamClient != null && webcamClient.WebcamTexture != null)
            {
                webcamRawImage.texture = webcamClient.WebcamTexture;
                webcamRawImage.color = frame != null && frame.cameraOk ? Color.white : new Color(0.12f, 0.16f, 0.24f, 1f);
                if (webcamAspectFitter != null && frame != null && frame.height > 0)
                {
                    webcamAspectFitter.aspectRatio = frame.width / (float)frame.height;
                }
            }
            skeletonOverlay?.SetFrame(frame);
        }

        public void RefreshHUD()
        {
            if (session == null) return;

            if (heartSlots != null)
            {
                for (int i = 0; i < heartSlots.Length; i++)
                {
                    if (heartSlots[i] == null) continue;
                    bool filled = i < session.CurrentHearts;
                    heartSlots[i].sprite = filled ? heartFullSprite : heartEmptySprite;
                    heartSlots[i].color = filled ? Color.white : new Color(0.8f, 0.9f, 1f, 0.65f);
                }
            }

            if (ammoPips != null)
            {
                for (int i = 0; i < ammoPips.Length; i++)
                {
                    if (ammoPips[i] == null) continue;
                    bool hasAmmo = i < session.CurrentAmmo;
                    ammoPips[i].color = hasAmmo
                        ? new Color(0.45f, 0.90f, 1f, 1f)
                        : new Color(0.18f, 0.26f, 0.36f, 0.55f);
                }
            }
            if (ammoRechargeFill != null) ammoRechargeFill.fillAmount = session.AmmoRechargeProgress;
            if (ammoCountText != null) ammoCountText.text = $"NÉM  {session.CurrentAmmo}/{session.MaxAmmo}";

            if (wallCountText != null) wallCountText.text = $"Tường × {session.WallsBroken}";
            if (barrelCountText != null) barrelCountText.text = $"Thùng × {session.BarrelsBroken}";

            int meters = Mathf.FloorToInt(session.DistanceMeters);
            if (distanceText != null) distanceText.text = $"{meters} m";
            if (scoreText != null) scoreText.text = $"Điểm: {session.TotalScore}";
            if (bestScoreText != null) bestScoreText.text = $"Kỷ lục: {session.BestScore}";
        }

        private void RefreshDynamicStatus()
        {
            if (webcamStatusText != null && webcamClient != null)
            {
                webcamStatusText.text = manager != null && manager.UsingCameraInput
                    ? webcamClient.StatusMessage
                    : "Chế độ Bàn phím: Space = Nhảy · J = Ném · H = Haki · P = Dừng";
            }

            if (manager == null || session == null) return;

            if (quizFeedbackTimer > 0f) quizFeedbackTimer = Mathf.Max(0f, quizFeedbackTimer - Time.unscaledDeltaTime);
            ARObstacle quizWall = manager.Spawner != null ? manager.Spawner.ActiveQuizObstacle : null;
            bool showActiveQuiz = quizWall != null && session.IsPlaying && !session.IsPaused && !session.IsGameOver;
            bool showFeedback = !showActiveQuiz && quizFeedbackTimer > 0f && session.IsPlaying && !session.IsPaused && !session.IsGameOver;

            // Update stage banner notice (suppressed while QuizBanner occupies center top strip)
            if (stageNoticeText != null)
            {
                string msg = null;
                Color col = new Color(1f, 0.94f, 0.78f, 1f);
                if (manager.Dragon != null && manager.Dragon.IsVulnerable)
                {
                    msg = "RỒNG LỬA HẠ THẤP — BÚNG TAY PHẢI NÉM TRÚNG ĐẦU (+100)!";
                    col = new Color(1f, 0.78f, 0.32f, 1f);
                }
                else if (manager.Spawner != null && !string.IsNullOrEmpty(manager.Spawner.ActiveBannerNotice))
                {
                    msg = manager.Spawner.ActiveBannerNotice;
                    col = new Color(0.75f, 0.96f, 1f, 1f);
                }
                else if (session.IsPlaying && session.DistanceMeters < 24f)
                {
                    msg = gestureConfig != null && gestureConfig.singleHandCombinedMode
                        ? "Búng lên = Nhảy • Vẩy ngang = Ném • Chạm 2 tay = Haki (30s)"
                        : "Tay trái: Nhảy • Tay phải: Ném • Chạm 2 tay: Haki (30s) • Phím: Space/J/H";
                }
                stageNoticeText.text = msg ?? "";
                stageNoticeText.color = col;
                var noticeRoot = stageNoticeText.transform.parent != null ? stageNoticeText.transform.parent.gameObject : stageNoticeText.gameObject;
                noticeRoot.SetActive(!string.IsNullOrEmpty(msg) && !showActiveQuiz);
            }

            if (boatBoostRoot != null)
            {
                bool boostActive = session.IsPlaying && session.IsBoatBoostActive;
                if (boatBoostRoot.activeSelf != boostActive) boatBoostRoot.SetActive(boostActive);
                if (boostActive && boatBoostLabel != null)
                {
                    boatBoostLabel.text = $"THUYỀN ×{ARDifficulty.BoatBoostSpeedMultiplier:0.00} • {session.BoatBoostRemainingSeconds:0.0}s • Bền {session.BoatDurability}/{ARDifficulty.BoatMaxDurability}";
                    boatBoostLabel.color = session.BoatDurability <= 1
                        ? new Color(1f, 0.80f, 0.42f, 1f)
                        : new Color(0.68f, 0.96f, 1f, 1f);
                }
            }

            UpdateHakiSkillBadge();

            // Update Quiz Banner + Left/Right Icon A/B Side Cards when a Quiz Wall is active
            if (quizBannerRoot != null)
            {
                if (showActiveQuiz)
                {
                    quizBannerRoot.SetActive(true);
                    ARQuizQuestion q = quizWall.Quiz;
                    if (quizQuestionText != null) quizQuestionText.text = q.prompt;
                    if (quizOptionsText != null) quizOptionsText.gameObject.SetActive(false);
                }
                else
                {
                    quizBannerRoot.SetActive(false);
                }
            }

            if (quizOptionARoot != null && quizOptionBRoot != null)
            {
                if (showActiveQuiz)
                {
                    quizOptionARoot.SetActive(true);
                    quizOptionBRoot.SetActive(true);
                    ARQuizQuestion q = quizWall.Quiz;
                    if (quizOptionAAnswerText != null) quizOptionAAnswerText.text = q.optionA;
                    if (quizOptionBAnswerText != null) quizOptionBAnswerText.text = q.optionB;

                    var input = manager.GestureInput;
                    float tilt = input != null ? input.HeadTiltNormalized : 0f;
                    float tiltProgA = input != null ? Mathf.Max(input.QuizProgressA, Mathf.Clamp01(-tilt * 1.6f) * 0.55f) : 0f;
                    float tiltProgB = input != null ? Mathf.Max(input.QuizProgressB, Mathf.Clamp01(tilt * 1.6f) * 0.55f) : 0f;
                    float timeNorm = manager.Spawner != null ? manager.Spawner.QuizTimeNormalized : 1f;
                    Color timeBarCol = timeNorm > 0.5f
                        ? Color.Lerp(new Color(1f, 0.84f, 0.30f, 1f), new Color(0.32f, 0.92f, 1f, 1f), (timeNorm - 0.5f) * 2f)
                        : Color.Lerp(new Color(1f, 0.34f, 0.26f, 1f), new Color(1f, 0.84f, 0.30f, 1f), timeNorm * 2f);

                    UpdateQuizSideCardVisual(
                        quizOptionARoot.transform, quizOptionAHintText, quizOptionAFillBar, quizOptionAGlow,
                        "LẮC TRÁI (A)", tiltProgA, timeNorm, timeBarCol, new Color(0.68f, 0.96f, 1f, 1f), new Color(1f, 0.88f, 0.40f, 1f));
                    UpdateQuizSideCardVisual(
                        quizOptionBRoot.transform, quizOptionBHintText, quizOptionBFillBar, quizOptionBGlow,
                        "LẮC PHẢI (B)", tiltProgB, timeNorm, timeBarCol, new Color(0.68f, 0.96f, 1f, 1f), new Color(1f, 0.88f, 0.40f, 1f));
                }
                else if (showFeedback)
                {
                    quizOptionARoot.SetActive(true);
                    quizOptionBRoot.SetActive(true);
                    if (quizOptionAAnswerText != null) quizOptionAAnswerText.text = quizFeedbackQuestion.optionA;
                    if (quizOptionBAnswerText != null) quizOptionBAnswerText.text = quizFeedbackQuestion.optionB;

                    Color okCol = new Color(0.35f, 0.96f, 0.56f, 1f);
                    Color errCol = new Color(1f, 0.36f, 0.32f, 1f);
                    Color dimCol = new Color(0.62f, 0.72f, 0.80f, 0.7f);

                    bool pickedA = quizFeedbackChosen == ARQuizAnswer.A;
                    Color resColA = pickedA ? (quizFeedbackCorrect ? okCol : errCol) : dimCol;
                    UpdateQuizSideCardVisual(
                        quizOptionARoot.transform, quizOptionAHintText, quizOptionAFillBar, quizOptionAGlow,
                        pickedA ? (quizFeedbackCorrect ? "✓ CHÍNH XÁC! +25" : "✗ SAI RỒI! -1 TIM") : "ĐÁP ÁN (A)",
                        pickedA ? 1f : 0f, pickedA ? 1f : 0f, resColA, resColA,
                        pickedA ? resColA : new Color(0f, 0f, 0f, 0f));

                    bool pickedB = quizFeedbackChosen == ARQuizAnswer.B;
                    Color resColB = pickedB ? (quizFeedbackCorrect ? okCol : errCol) : dimCol;
                    UpdateQuizSideCardVisual(
                        quizOptionBRoot.transform, quizOptionBHintText, quizOptionBFillBar, quizOptionBGlow,
                        pickedB ? (quizFeedbackCorrect ? "✓ CHÍNH XÁC! +25" : "✗ SAI RỒI! -1 TIM") : "ĐÁP ÁN (B)",
                        pickedB ? 1f : 0f, pickedB ? 1f : 0f, resColB, resColB,
                        pickedB ? resColB : new Color(0f, 0f, 0f, 0f));
                }
                else
                {
                    quizOptionARoot.SetActive(false);
                    quizOptionBRoot.SetActive(false);
                }
            }
        }

        private static void UpdateQuizSideCardVisual(
            Transform cardRt, TMP_Text hintTxt, Image fillBar, Outline glow,
            string hintLabel, float tiltProgress, float timerFill, Color timerCol, Color labelCol, Color glowCol)
        {
            if (hintTxt != null)
            {
                hintTxt.text = hintLabel;
                hintTxt.color = tiltProgress > 0.15f ? Color.Lerp(labelCol, glowCol, tiltProgress) : labelCol;
            }
            if (fillBar != null)
            {
                fillBar.fillAmount = Mathf.Clamp01(timerFill);
                fillBar.color = timerCol;
            }
            if (glow != null)
            {
                float alpha = tiltProgress > 0.05f ? Mathf.Lerp(0.35f, 0.95f, tiltProgress) : 0f;
                glow.effectColor = new Color(glowCol.r, glowCol.g, glowCol.b, alpha);
            }
            if (cardRt != null)
            {
                float s = 1f + Mathf.Clamp01(tiltProgress) * 0.055f;
                cardRt.localScale = new Vector3(s, s, 1f);
            }
        }

        private void UpdateHakiSkillBadge()
        {
            if (hakiSkillRoot == null || session == null) return;
            bool show = session.IsPlaying || session.IsPaused;
            if (hakiSkillRoot.gameObject.activeSelf != show) hakiSkillRoot.gameObject.SetActive(show);
            if (!show) return;

            bool ready = session.HakiCooldownRemainingSeconds <= 0f && !session.IsGameOver;
            if (ready)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f);
                if (hakiCooldownRing != null)
                {
                    hakiCooldownRing.fillAmount = 1f;
                    hakiCooldownRing.color = Color.Lerp(new Color(1f, 0.80f, 0.26f, 1f), new Color(1f, 0.22f, 0.16f, 1f), pulse * 0.45f);
                }
                if (hakiCooldownMaskOverlay != null)
                {
                    hakiCooldownMaskOverlay.fillAmount = 0f;
                    hakiCooldownMaskOverlay.enabled = false;
                }
                if (hakiIconImage != null)
                {
                    hakiIconImage.color = Color.white;
                    hakiIconImage.rectTransform.localScale = Vector3.one * (1f + pulse * 0.06f);
                }
            }
            else
            {
                float progress = session.HakiCooldownProgress;
                if (hakiCooldownRing != null)
                {
                    hakiCooldownRing.fillAmount = progress;
                    hakiCooldownRing.color = Color.Lerp(new Color(0.92f, 0.20f, 0.18f, 0.96f), new Color(1f, 0.82f, 0.30f, 0.98f), progress);
                }
                if (hakiCooldownMaskOverlay != null)
                {
                    hakiCooldownMaskOverlay.enabled = true;
                    hakiCooldownMaskOverlay.fillAmount = 1f - progress;
                }
                if (hakiIconImage != null)
                {
                    hakiIconImage.color = new Color(0.55f, 0.56f, 0.60f, 0.90f);
                    hakiIconImage.rectTransform.localScale = Vector3.one;
                }
            }
        }

        private void RefreshHandRoleLabels()
        {
            bool swapped = gestureConfig != null && gestureConfig.swapLeftRightHands;
            bool single = gestureConfig != null && gestureConfig.singleHandCombinedMode;
            if (leftHandRoleText != null)
            {
                leftHandRoleText.text = single
                    ? "1 TAY: BÚNG LÊN = NHẢY"
                    : (swapped ? "TAY TRÁI: NÉM ĐẠN" : "TAY TRÁI: NHẢY / NHẢY ĐÔI");
            }
            if (rightHandRoleText != null)
            {
                rightHandRoleText.text = single
                    ? "1 TAY: VẨY NGANG = NÉM"
                    : (swapped ? "TAY PHẢI: NHẢY / NHẢY ĐÔI" : "TAY PHẢI: NÉM RÌU / TUYẾT");
            }
        }
    }
}
