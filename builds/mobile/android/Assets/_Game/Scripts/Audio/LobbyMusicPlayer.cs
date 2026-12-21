using NordicPlatformer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NordicPlatformer.Audio
{
    /// <summary>
    /// Phát nhạc nền CHỈ dành riêng cho sảnh chờ (MainMenu và LevelSelect).
    /// - MainMenu (Sảnh chính): Phát bản BGM_Lobby_Seamless.
    /// - LevelSelect (Chọn ải): Phát bản wizard-2.
    /// - Chuyển cảnh giữa các màn sảnh chờ có hiệu ứng chuyển nhạc mượt mà (Crossfade).
    /// - Tự động dừng hẳn khi vào màn chơi (gameplay).
    /// - Vòng lặp liền mạch không khoảng lặng (Seamless Dual-Voice Loop).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyMusicPlayer : MonoBehaviour
    {
        private const string PrefMuted = "Nordic_Audio_Muted";

        [Header("Tệp âm thanh")]
        [Tooltip("Nhạc nền sảnh chính (MainMenu)")]
        [SerializeField] private AudioClip backgroundMusic;

        [Tooltip("Nhạc nền chọn ải (LevelSelect)")]
        [SerializeField] private AudioClip levelSelectMusic;

        [Tooltip("Nhạc nền các màn chơi (Gameplay)")]
        [SerializeField] private AudioClip gameplayMusic;

        [Tooltip("Nhạc nền riêng cho màn 2 (wizard_4)")]
        [SerializeField] private AudioClip stage2Music;

        [Header("Âm lượng & Chuyển cảnh")]
        [Tooltip("Âm lượng sảnh chờ")]
        [Range(0f, 1f)]
        [SerializeField] private float targetVolume = 0.65f;

        [Tooltip("Âm lượng màn chơi (vừa phải, không lấn át tiếng game)")]
        [Range(0f, 1f)]
        [SerializeField] private float gameplayVolume = 0.28f;

        [SerializeField] private float fadeInDuration = 1.0f;
        [SerializeField] private float fadeOutDuration = 0.5f;
        [SerializeField] private float trackSwitchDuration = 1.0f;

        [Header("Nối vòng lặp liền mạch (Seamless Crossfade)")]
        [SerializeField] private bool enableDualVoiceCrossfade = true;
        [SerializeField] private float loopCrossfadeDuration = 1.5f;

        private AudioSource voiceA;
        private AudioSource voiceB;
        private AudioSource activeVoice;
        private AudioClip currentClip;
        private static LobbyMusicPlayer instance;

        private float masterVolume = 0f;
        private bool isFadingOut;
        private bool isPlayingLobbyMusic;
        private bool isMutedForCompletion;

        // Quản lý chuyển đổi mượt giữa 2 bản nhạc khác nhau
        private bool isSwitchingTracks;
        private float switchTimer;
        private AudioSource fadingOutVoice;
        private AudioSource fadingInVoice;

        public static LobbyMusicPlayer Instance
        {
            get
            {
                if (instance == null) instance = FindAnyObjectByType<LobbyMusicPlayer>();
                return instance;
            }
        }

        public AudioSource Source
        {
            get
            {
                if (activeVoice == null) InitializeVoices();
                return activeVoice != null ? activeVoice : voiceA;
            }
        }

        public float TargetVolume { get => targetVolume; set => targetVolume = Mathf.Clamp01(value); }
        public float GameplayVolume { get => gameplayVolume; set => gameplayVolume = Mathf.Clamp01(value); }
        public AudioClip CurrentClip => currentClip;
        public AudioClip GameplayMusic => gameplayMusic;
        public AudioClip Stage2Music => stage2Music;
        public bool IsMutedForCompletion => isMutedForCompletion;

        /// <summary>
        /// Dừng nhạc nền khi chạm cột rồng hoàn thành màn chơi và hiện menu tiếp theo.
        /// </summary>
        public void StopForLevelCompletion()
        {
            isMutedForCompletion = true;
            StopAllPlayback();
        }

        /// <summary>
        /// Khôi phục trạng thái phát nhạc nền khi tải màn mới hoặc trở về menu.
        /// </summary>
        public void ResumeFromLevelCompletion()
        {
            isMutedForCompletion = false;
        }

        public float GetTargetVolumeForScene(Scene scene)
        {
            if (IsLobbyScene(scene)) return targetVolume;
            return gameplayVolume;
        }

        private void Awake()
        {
            Application.runInBackground = true;

            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            if (transform.parent != null) transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            InitializeVoices();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnEnable()
        {
            InitializeVoices();
            CheckSceneAndAdjust(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }

        private void InitializeVoices()
        {
            var sources = GetComponents<AudioSource>();
            if (sources.Length >= 2)
            {
                voiceA = sources[0];
                voiceB = sources[1];
            }
            else if (sources.Length == 1)
            {
                voiceA = sources[0];
                voiceB = gameObject.AddComponent<AudioSource>();
            }
            else
            {
                voiceA = gameObject.AddComponent<AudioSource>();
                voiceB = gameObject.AddComponent<AudioSource>();
            }

            ConfigureSource(voiceA);
            ConfigureSource(voiceB);

            // Kiểm tra trạng thái Mute đã lưu
            bool isMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
            if (voiceA != null) voiceA.mute = isMuted;
            if (voiceB != null) voiceB.mute = isMuted;

            if (activeVoice == null) activeVoice = voiceA;
        }

        private void ConfigureSource(AudioSource src)
        {
            if (src == null) return;
            src.playOnAwake = false;
            src.loop = !enableDualVoiceCrossfade;
            src.spatialBlend = 0f; // 2D Audio
            src.bypassEffects = true;
            src.bypassListenerEffects = true;
            src.bypassReverbZones = true;
        }

        private void Start()
        {
            CheckSceneAndAdjust(SceneManager.GetActiveScene());
        }

        private void Update()
        {
            if (isMutedForCompletion) return;

            // Kiểm tra trạng thái GameSession (nếu đã chạm cột rồng hoàn thành hoặc mở menu)
            var currentSession = FindAnyObjectByType<GameSession>();
            if (currentSession != null && (currentSession.State == SessionState.Completing || currentSession.State == SessionState.Completed))
            {
                StopForLevelCompletion();
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            AudioClip targetClip = GetTargetClipForScene(activeScene);

            // BẢO VỆ CHẶT CHẼ: Nếu không phải sảnh chờ (màn gameplay), lập tức dừng toàn bộ âm thanh
            if (targetClip == null)
            {
                if (isPlayingLobbyMusic)
                {
                    StopAllPlayback();
                }
                return;
            }

            // Nếu đang ở sảnh chờ nhưng chưa phát hoặc clip cần thay đổi
            if (!isPlayingLobbyMusic)
            {
                StartLobbyPlayback(targetClip);
            }
            else if (currentClip != targetClip && !isSwitchingTracks)
            {
                SwitchToClip(targetClip);
            }

            float dt = Time.unscaledDeltaTime;

            // Xử lý Master Fade In / Fade Out theo âm lượng của scene (Lobby vs Gameplay)
            float sceneTargetVol = GetTargetVolumeForScene(activeScene);
            float targetMaster = isFadingOut ? 0f : sceneTargetVol;
            float fadeRate = isFadingOut ? (sceneTargetVol / Mathf.Max(0.01f, fadeOutDuration)) : (sceneTargetVol / Mathf.Max(0.01f, fadeInDuration));
            masterVolume = Mathf.MoveTowards(masterVolume, targetMaster, dt * fadeRate);

            if (isFadingOut && masterVolume <= 0.001f)
            {
                StopAllPlayback();
                return;
            }

            // 1. Đang trong quá trình chuyển bài (Crossfade giữa MainMenu & LevelSelect)
            if (isSwitchingTracks)
            {
                UpdateTrackSwitch(dt);
            }
            // 2. Chạy nối vòng lặp liền mạch cho bài nhạc hiện tại (Dual-Voice Crossfade Loop)
            else if (enableDualVoiceCrossfade && isPlayingLobbyMusic && currentClip != null)
            {
                UpdateDualVoiceCrossfade(dt);
            }
            else if (activeVoice != null && activeVoice.isPlaying)
            {
                activeVoice.volume = masterVolume;
            }
        }

        private void UpdateTrackSwitch(float dt)
        {
            switchTimer += dt;
            float progress = Mathf.Clamp01(switchTimer / Mathf.Max(0.05f, trackSwitchDuration));

            float gainOut = Mathf.Cos(progress * Mathf.PI * 0.5f);
            float gainIn = Mathf.Sin(progress * Mathf.PI * 0.5f);

            if (fadingOutVoice != null && fadingOutVoice.isPlaying)
            {
                fadingOutVoice.volume = masterVolume * gainOut;
            }
            if (fadingInVoice != null && fadingInVoice.isPlaying)
            {
                fadingInVoice.volume = masterVolume * gainIn;
            }

            if (progress >= 1f)
            {
                if (fadingOutVoice != null)
                {
                    fadingOutVoice.Stop();
                    fadingOutVoice.volume = 0f;
                }
                activeVoice = fadingInVoice;
                activeVoice.volume = masterVolume;
                isSwitchingTracks = false;
            }
        }

        private void UpdateDualVoiceCrossfade(float dt)
        {
            if (activeVoice == null || currentClip == null) return;

            AudioSource otherVoice = (activeVoice == voiceA) ? voiceB : voiceA;

            // Khôi phục tự động nếu voice chính bị dừng do lag/chuyển frame
            if (!activeVoice.isPlaying)
            {
                if (otherVoice != null && otherVoice.isPlaying)
                {
                    activeVoice = otherVoice;
                    activeVoice.volume = masterVolume;
                }
                else
                {
                    activeVoice.clip = currentClip;
                    activeVoice.time = 0f;
                    activeVoice.volume = masterVolume;
                    activeVoice.Play();
                }
                return;
            }

            float clipLength = currentClip.length;
            float currentTime = activeVoice.time;
            float remainingTime = clipLength - currentTime;
            float xfadeDuration = Mathf.Min(loopCrossfadeDuration, clipLength * 0.25f);

            if (remainingTime <= xfadeDuration && !otherVoice.isPlaying)
            {
                // Bắt đầu phát voice thứ 2 từ 0s để nối đoạn liền mạch trước khi voice 1 kết thúc
                otherVoice.clip = currentClip;
                otherVoice.time = 0f;
                otherVoice.volume = 0f;
                otherVoice.Play();
            }

            if (otherVoice.isPlaying)
            {
                // Crossfade giữa 2 voice: voice cũ fade out, voice mới fade in
                float crossfadeProgress = Mathf.Clamp01(1f - (remainingTime / xfadeDuration));

                // Equal-power sinusoidal crossfade curve
                float gainOut = Mathf.Cos(crossfadeProgress * Mathf.PI * 0.5f);
                float gainIn = Mathf.Sin(crossfadeProgress * Mathf.PI * 0.5f);

                activeVoice.volume = masterVolume * gainOut;
                otherVoice.volume = masterVolume * gainIn;

                // Khi voice cũ chạy hết đoạn crossfade, đổi activeVoice sang voice mới
                if (remainingTime <= 0.05f || !activeVoice.isPlaying)
                {
                    activeVoice.Stop();
                    activeVoice.volume = 0f;
                    activeVoice = otherVoice;
                    activeVoice.volume = masterVolume;
                }
            }
            else
            {
                activeVoice.volume = masterVolume;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            isMutedForCompletion = false;
            CheckSceneAndAdjust(scene);
        }

        private void CheckSceneAndAdjust(Scene scene)
        {
            if (isMutedForCompletion) return;

            AudioClip targetClip = GetTargetClipForScene(scene);
            if (targetClip != null)
            {
                isFadingOut = false;
                if (!isPlayingLobbyMusic)
                {
                    StartLobbyPlayback(targetClip);
                }
                else if (currentClip != targetClip && !isSwitchingTracks)
                {
                    SwitchToClip(targetClip);
                }
            }
            else
            {
                // Chuyển sang màn chơi gameplay -> dừng ngay lập tức
                isFadingOut = true;
                StopAllPlayback();
            }
        }

        public static bool IsLevelSelectScene(Scene scene)
        {
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.name)) return false;
            string name = scene.name;
            string path = scene.path != null ? scene.path.Replace('\\', '/') : "";
            return name == "LevelSelect" || path.Contains("Scenes/Menus/LevelSelect");
        }

        public static bool IsMainMenuScene(Scene scene)
        {
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.name)) return false;
            string name = scene.name;
            string path = scene.path != null ? scene.path.Replace('\\', '/') : "";
            return name == "MainMenu" || path.Contains("Scenes/Menus/MainMenu");
        }

        public static bool IsLobbyScene(Scene scene)
        {
            return IsMainMenuScene(scene) || IsLevelSelectScene(scene);
        }

        public static bool IsStage2Scene(Scene scene)
        {
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.name)) return false;
            string name = scene.name;
            string path = scene.path != null ? scene.path.Replace('\\', '/') : "";
            return name == "LV_Forest_02" || path.Contains("LV_Forest_02");
        }

        private AudioClip GetTargetClipForScene(Scene scene)
        {
            if (scene.path == SceneLoader.ARGameScenePath) return null;
            if (ThemeManager.GameplayMusic != null && !IsLobbyScene(scene)) return ThemeManager.GameplayMusic;
            if (IsLevelSelectScene(scene))
            {
                return levelSelectMusic != null ? levelSelectMusic : backgroundMusic;
            }
            if (IsMainMenuScene(scene))
            {
                return backgroundMusic != null ? backgroundMusic : levelSelectMusic;
            }
            if (IsStage2Scene(scene) && stage2Music != null)
            {
                return stage2Music;
            }
            // Các màn chơi Gameplay khác: Phát bản nhạc wizard-3
            return gameplayMusic != null ? gameplayMusic : backgroundMusic;
        }

        private void StartLobbyPlayback(AudioClip clip)
        {
            InitializeVoices();
            if (clip == null) return;

            currentClip = clip;
            isPlayingLobbyMusic = true;
            isFadingOut = false;
            isSwitchingTracks = false;

            voiceA.clip = clip;
            voiceB.clip = clip;

            if (!activeVoice.isPlaying)
            {
                activeVoice.time = 0f;
                activeVoice.volume = masterVolume;
                activeVoice.Play();
            }
        }

        private void SwitchToClip(AudioClip newClip)
        {
            if (newClip == null || newClip == currentClip) return;

            InitializeVoices();

            fadingOutVoice = activeVoice;
            fadingInVoice = (activeVoice == voiceA) ? voiceB : voiceA;

            fadingInVoice.clip = newClip;
            fadingInVoice.time = 0f;
            fadingInVoice.volume = 0f;
            fadingInVoice.Play();

            currentClip = newClip;
            isSwitchingTracks = true;
            switchTimer = 0f;
        }

        private void StopAllPlayback()
        {
            isPlayingLobbyMusic = false;
            isSwitchingTracks = false;
            currentClip = null;

            if (voiceA != null) { voiceA.Stop(); voiceA.volume = 0f; }
            if (voiceB != null) { voiceB.Stop(); voiceB.volume = 0f; }
            masterVolume = 0f;
        }

        public void Play()
        {
            isMutedForCompletion = false;
            var targetClip = GetTargetClipForScene(SceneManager.GetActiveScene());
            if (targetClip != null)
            {
                StartLobbyPlayback(targetClip);
            }
        }

        public void Stop()
        {
            StopAllPlayback();
        }
    }
}
