using NordicPlatformer.Core;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Điều phối vòng đời màn chơi AR: kết nối Camera, WebcamMediaPipeClient, Input, Parallax, Nhân vật, Spawner và HUD.
    /// </summary>
    public sealed class ARGameManager : MonoBehaviour
    {
        [Header("Scene Systems")]
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private SceneLoader sceneLoader;
        [SerializeField] private ARGameSession session;
        [SerializeField] private ARWoodyPuppetController woody;
        [SerializeField] private ARObstacleSpawner spawner;
        [SerializeField] private FireDragonBoss dragon;
        [SerializeField] private ARWeatherController weather;
        [SerializeField] private ARBurstPool burstPool;
        [SerializeField] private WebcamMediaPipeClient webcamClient;
        [SerializeField] private HandGestureDetector handDetector;
        [SerializeField] private KeyboardGestureSource keyboardSource;
        [SerializeField] private CompositeGestureSource compositeInput;
        [SerializeField] private PuppetStringRenderer puppetStrings;
        [SerializeField] private ARGameHUD hud;
        [SerializeField] private ARParallaxLayer[] parallaxLayers;

        [Header("Music")]
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.32f;
        private AudioSource musicSource;

        [Header("Camera Follow")]
        [SerializeField] private float cameraLeadX = 6.2f;
        [SerializeField] private float groundY = -2.75f;

        private bool usingCameraInput;
        private bool pausedByUser;
        private bool pausedByHandLoss;
        private bool preRunOpen = true;
        private bool calibrationOpen;

        public ARGameSession Session => session;
        public WebcamMediaPipeClient WebcamClient => webcamClient;
        public HandGestureDetector HandDetector => handDetector;
        public FireDragonBoss Dragon => dragon;
        public ARObstacleSpawner Spawner => spawner;
        public IGestureSource GestureInput => compositeInput;
        public bool UsingCameraInput => usingCameraInput;
        public bool PausedByHandLoss => pausedByHandLoss;
        public bool IsPreRunOpen => preRunOpen;
        public bool IsCalibrationOpen => calibrationOpen;

        public void WireSceneReferences(
            Camera cam,
            SceneLoader loader,
            ARGameSession gameSession,
            ARWoodyPuppetController puppet,
            ARObstacleSpawner obstacleSpawner,
            FireDragonBoss dragonBoss,
            ARWeatherController weatherCtrl,
            ARBurstPool vfxPool,
            WebcamMediaPipeClient client,
            HandGestureDetector detector,
            KeyboardGestureSource keyboard,
            CompositeGestureSource composite,
            PuppetStringRenderer strings,
            ARGameHUD uiHud,
            ARParallaxLayer[] parallax, AudioClip music = null)
        {
            gameplayCamera = cam;
            sceneLoader = loader;
            session = gameSession;
            woody = puppet;
            spawner = obstacleSpawner;
            dragon = dragonBoss;
            weather = weatherCtrl;
            burstPool = vfxPool;
            webcamClient = client;
            handDetector = detector;
            keyboardSource = keyboard;
            compositeInput = composite;
            puppetStrings = strings;
            hud = uiHud;
            parallaxLayers = parallax;
            backgroundMusic = music;
        }

        private void Awake()
        {
            if (compositeInput != null)
            {
                compositeInput.Initialize(handDetector, keyboardSource);
                compositeInput.OnQuizSelect += HandleQuizSelect;
                compositeInput.OnHaki += HandleHakiInput;
                compositeInput.OnHandsVisibilityChanged += HandleHandsVisibility;
            }
            if (handDetector != null)
            {
                handDetector.OnPause += HandleHandPauseInput;
                handDetector.OnResume += HandleResumeInput;
            }
            else if (compositeInput != null)
            {
                compositeInput.OnResume += HandleResumeInput;
            }
            if (keyboardSource != null)
            {
                keyboardSource.OnPause += HandlePauseInput;
            }
            else if (handDetector == null && compositeInput != null)
            {
                compositeInput.OnPause += HandlePauseInput;
            }
            if (woody != null)
            {
                woody.Bind(session, compositeInput, (pos, vel) => spawner != null && spawner.TrySpawnPlayerProjectile(pos, vel));
            }
            if (session != null)
            {
                session.GameOverTriggered += HandleGameOver;
            }
        }

        private void Start()
        {
            if (backgroundMusic != null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.clip = backgroundMusic;
                musicSource.loop = true;
                musicSource.volume = 0f;
                musicSource.mute = PlayerPrefs.GetInt("Nordic_Audio_Muted", 0) == 1;
                musicSource.Play();
            }
            preRunOpen = true;
            calibrationOpen = false;
            pausedByUser = false;
            pausedByHandLoss = false;
            ResetWorldPositions();
            if (webcamClient != null) webcamClient.AllowHandLostCheck = false;
            hud?.ShowPreRunPanel();
        }

        private void OnDestroy()
        {
            if (compositeInput != null)
            {
                compositeInput.OnPause -= HandlePauseInput;
                compositeInput.OnResume -= HandleResumeInput;
                compositeInput.OnHaki -= HandleHakiInput;
                compositeInput.OnQuizSelect -= HandleQuizSelect;
                compositeInput.OnHandsVisibilityChanged -= HandleHandsVisibility;
            }
            if (handDetector != null)
            {
                handDetector.OnPause -= HandleHandPauseInput;
                handDetector.OnResume -= HandleResumeInput;
            }
            if (keyboardSource != null)
            {
                keyboardSource.OnPause -= HandlePauseInput;
            }
            if (session != null)
            {
                session.GameOverTriggered -= HandleGameOver;
            }
            webcamClient?.StopTracking();
        }

        private void Update()
        {
            bool activePlay = !preRunOpen && !calibrationOpen && session != null
                && session.IsPlaying && !session.IsPaused && !session.IsGameOver;
            if (musicSource != null)
            {
                float target = activePlay ? musicVolume : musicVolume * 0.5f;
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.unscaledDeltaTime * 0.5f);
            }
            bool quizActive = activePlay && spawner != null && spawner.ActiveQuizObstacle != null;
            if (compositeInput != null)
            {
                compositeInput.IsQuizSelectionActive = quizActive;
                compositeInput.CanTriggerHaki = activePlay;
            }
            webcamClient?.SetQuizTrackingEnabled(quizActive);
        }

        private void LateUpdate()
        {
            if (gameplayCamera == null || woody == null) return;
            Vector3 shake = burstPool != null ? burstPool.CurrentShakeOffset : Vector3.zero;
            Vector3 camPos = gameplayCamera.transform.position;
            camPos.x = woody.transform.position.x + cameraLeadX + shake.x;
            camPos.y = shake.y;
            gameplayCamera.transform.position = camPos;
        }

        public void StartWithCamera()
        {
            usingCameraInput = true;
            preRunOpen = false;
            calibrationOpen = false;
            handDetector?.Config?.LoadUserPreferences();
            if (webcamClient != null)
            {
                webcamClient.AllowHandLostCheck = true;
                if (handDetector != null && handDetector.Config != null)
                    webcamClient.SetMirrorEnabled(handDetector.Config.mirrorWebcam);
                webcamClient.StartTracking();
            }
            handDetector?.ResetDetector();
            StartFreshRun();
        }

        public void StartKeyboardOnly()
        {
            usingCameraInput = false;
            preRunOpen = false;
            calibrationOpen = false;
            if (webcamClient != null)
            {
                webcamClient.AllowHandLostCheck = false;
                webcamClient.StopTracking();
            }
            StartFreshRun();
        }

        public void OpenCalibration()
        {
            preRunOpen = false;
            calibrationOpen = true;
            usingCameraInput = true;
            session?.SetPaused(true);
            handDetector?.Config?.LoadUserPreferences();
            if (webcamClient != null)
            {
                webcamClient.AllowHandLostCheck = false;
                if (handDetector != null && handDetector.Config != null)
                    webcamClient.SetMirrorEnabled(handDetector.Config.mirrorWebcam);
                webcamClient.StartTracking();
            }
            handDetector?.ResetDetector();
            hud?.ShowCalibrationPanel();
        }

        public void FinishCalibrationAndPlay()
        {
            calibrationOpen = false;
            if (webcamClient != null)
            {
                webcamClient.AllowHandLostCheck = true;
                if (handDetector != null && handDetector.Config != null)
                    webcamClient.SetMirrorEnabled(handDetector.Config.mirrorWebcam);
            }
            StartFreshRun();
        }

        public void ResumeFromCalibration()
        {
            calibrationOpen = false;
            if (webcamClient != null)
            {
                webcamClient.AllowHandLostCheck = usingCameraInput;
                if (handDetector != null && handDetector.Config != null)
                    webcamClient.SetMirrorEnabled(handDetector.Config.mirrorWebcam);
            }
            pausedByUser = false;
            pausedByHandLoss = false;
            ApplyPauseState();
            hud?.ShowGameplayHUD();
        }

        public void RestartRun()
        {
            if (usingCameraInput && webcamClient != null && !webcamClient.IsRunning)
            {
                webcamClient.StartTracking();
            }
            handDetector?.ResetDetector();
            StartFreshRun();
        }

        public void TogglePause()
        {
            if (preRunOpen || calibrationOpen || session == null || session.IsGameOver) return;
            pausedByUser = !pausedByUser;
            if (!pausedByUser) pausedByHandLoss = false;
            ApplyPauseState();
        }

        public void ResumeFromPause()
        {
            pausedByUser = false;
            pausedByHandLoss = false;
            ApplyPauseState();
        }

        public void ReturnToMainMenu()
        {
            webcamClient?.StopTracking();
            if (sceneLoader != null) sceneLoader.MainMenu();
        }

        private void StartFreshRun()
        {
            pausedByUser = false;
            pausedByHandLoss = false;
            preRunOpen = false;
            calibrationOpen = false;
            ResetWorldPositions();
            session?.ResetRun(startImmediately: true);
            hud?.ShowGameplayHUD();
        }

        private void ResetWorldPositions()
        {
            woody?.ResetRunner(new Vector3(-6.2f, groundY, 0f), groundY);
            if (gameplayCamera != null && woody != null)
            {
                gameplayCamera.transform.position = new Vector3(woody.transform.position.x + cameraLeadX, 0f, -10f);
                if (parallaxLayers != null)
                {
                    for (int i = 0; i < parallaxLayers.Length; i++)
                    {
                        parallaxLayers[i]?.ResetToCamera(gameplayCamera.transform.position.x);
                    }
                }
            }
            spawner?.ResetSpawner();
            dragon?.ResetBoss();
            weather?.ResetWeather();
        }

        private void HandlePauseInput()
        {
            if (preRunOpen || calibrationOpen) return;
            if (session != null && session.IsGameOver) return;
            TogglePause();
        }

        private void HandleHandPauseInput()
        {
            if (preRunOpen || calibrationOpen) return;
            if (session == null || !session.IsPlaying || session.IsGameOver) return;
            if (pausedByUser) return;
            pausedByUser = true;
            ApplyPauseState();
        }

        private void HandleResumeInput()
        {
            if (preRunOpen || calibrationOpen) return;
            if (session == null || !session.IsPlaying || session.IsGameOver) return;
            if (!pausedByUser && !pausedByHandLoss) return;
            ResumeFromPause();
        }

        private void HandleQuizSelect(ARQuizAnswer chosen)
        {
            if (preRunOpen || calibrationOpen) return;
            if (session == null || !session.IsPlaying || session.IsPaused || session.IsGameOver) return;
            spawner?.TryAnswerActiveQuiz(chosen, out _);
        }

        private void HandleHakiInput()
        {
            if (preRunOpen || calibrationOpen) return;
            if (session == null || !session.IsPlaying || session.IsPaused || session.IsGameOver) return;
            if (!session.TryTriggerHaki())
            {
                int rem = Mathf.Max(1, Mathf.CeilToInt(session.HakiCooldownRemainingSeconds));
                spawner?.ShowHakiCooldownBanner(rem);
                return;
            }
            spawner?.TriggerHakiWave();
        }

        private void HandleHandsVisibility(bool visible)
        {
            if (!usingCameraInput || preRunOpen || calibrationOpen || session == null || !session.IsPlaying || session.IsGameOver)
                return;

            if (!visible)
            {
                pausedByHandLoss = true;
                ApplyPauseState();
            }
            else if (pausedByHandLoss && !pausedByUser)
            {
                pausedByHandLoss = false;
                ApplyPauseState();
            }
        }

        private void ApplyPauseState()
        {
            if (session == null) return;
            bool shouldPause = pausedByUser || pausedByHandLoss;
            session.SetPaused(shouldPause);
            hud?.UpdateOverlays();
        }

        private void HandleGameOver()
        {
            hud?.ShowGameOverPanel();
        }
    }
}
