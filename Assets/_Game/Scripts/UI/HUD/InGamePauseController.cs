using NordicPlatformer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    public sealed class InGamePauseController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameSession session;
        [SerializeField] private SceneLoader loader;

        [Header("Pause / Close Button")]
        [SerializeField] private Button pauseCloseButton;
        [SerializeField] private Image pauseCloseImage;
        [SerializeField] private Sprite pauseSprite;
        [SerializeField] private Sprite closeSprite;

        [Header("Pause Options Container")]
        [SerializeField] private GameObject optionsPanel;
        [SerializeField] private GameObject centerButtonsRow;
        [SerializeField] private Button menuBarsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button restartButton;

        [Header("Exit Confirmation Dialog")]
        [SerializeField] private GameObject exitConfirmPanel;
        [SerializeField] private Button exitYesButton;
        [SerializeField] private Button exitNoButton;

        [Header("Audio Feedback")]
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioSource audioSource;
        [SerializeField, Range(0f, 1f)] private float clickVolume = 1f;

        public GameSession Session => session;
        public SceneLoader Loader => loader;
        public Button PauseCloseButton => pauseCloseButton;
        public GameObject OptionsPanel => optionsPanel;
        public GameObject CenterButtonsRow => centerButtonsRow;
        public Button MenuBarsButton => menuBarsButton;
        public Button SettingsButton => settingsButton;
        public Button RestartButton => restartButton;
        public GameObject ExitConfirmPanel => exitConfirmPanel;
        public Button ExitYesButton => exitYesButton;
        public Button ExitNoButton => exitNoButton;
        public AudioClip ClickClip => clickClip;

        private double lastToggleRealtime = -1.0;
        private ControlSettingsPanel controlSettings;

        private void Awake()
        {
            EnsureDependencies();
            BindButtons();
        }

        private void OnEnable()
        {
            EnsureDependencies();
            if (session != null)
            {
                session.Changed += RefreshState;
            }
            RefreshState();
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.Changed -= RefreshState;
            }
        }

        private void EnsureDependencies()
        {
            if (session == null)
            {
                session = GetComponentInParent<GameSession>() ?? Object.FindAnyObjectByType<GameSession>();
            }
            if (loader == null)
            {
                loader = GetComponentInParent<SceneLoader>() ?? Object.FindAnyObjectByType<SceneLoader>();
            }
        }

        private void BindButtons()
        {
            if (pauseCloseButton != null)
            {
                pauseCloseButton.onClick.RemoveListener(OnPauseCloseClicked);
                pauseCloseButton.onClick.AddListener(OnPauseCloseClicked);
            }
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartClicked);
                restartButton.onClick.AddListener(OnRestartClicked);
            }
            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveListener(OnSettingsClicked);
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }
            if (menuBarsButton != null)
            {
                menuBarsButton.onClick.RemoveListener(OnMenuBarsClicked);
                menuBarsButton.onClick.AddListener(OnMenuBarsClicked);
            }
            if (exitYesButton != null)
            {
                exitYesButton.onClick.RemoveListener(OnExitYesClicked);
                exitYesButton.onClick.AddListener(OnExitYesClicked);
            }
            if (exitNoButton != null)
            {
                exitNoButton.onClick.RemoveListener(OnExitNoClicked);
                exitNoButton.onClick.AddListener(OnExitNoClicked);
            }
        }

        public void RefreshState()
        {
            bool isPaused = session != null && session.State == SessionState.Paused;

            if (pauseCloseImage != null)
            {
                if (isPaused && closeSprite != null)
                {
                    pauseCloseImage.sprite = closeSprite;
                }
                else if (!isPaused && pauseSprite != null)
                {
                    pauseCloseImage.sprite = pauseSprite;
                }
            }

            if (optionsPanel != null)
            {
                optionsPanel.SetActive(isPaused);
            }

            if (!isPaused)
            {
                if (controlSettings != null) controlSettings.Close();
                var events = EventSystem.current;
                var selected = events != null ? events.currentSelectedGameObject : null;
                if (selected != null && (selected == pauseCloseButton?.gameObject ||
                    (optionsPanel != null && selected.transform.IsChildOf(optionsPanel.transform))))
                    events.SetSelectedGameObject(null);
                // Khi tiếp tục chơi, đặt lại trạng thái dialog xác nhận thoát
                if (exitConfirmPanel != null) exitConfirmPanel.SetActive(false);
                if (centerButtonsRow != null) centerButtonsRow.SetActive(true);
            }
            else if (settingsButton != null && settingsButton.gameObject.activeInHierarchy &&
                     (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null ||
                      !EventSystem.current.currentSelectedGameObject.activeInHierarchy))
            {
                settingsButton.Select();
            }
        }

        public void PlayClickSound()
        {
            if (clickClip == null)
            {
#if UNITY_EDITOR
                clickClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Music/click.mp3");
#endif
            }
            UIClickAudio.Play(clickClip, clickVolume);
        }

        public void OnPauseCloseClicked()
        {
            // Debounce rapid double-clicks (0.15s) using real wall-clock time
            double now = Time.realtimeSinceStartupAsDouble;
            if (now - lastToggleRealtime < 0.15) return;
            lastToggleRealtime = now;

            PlayClickSound();

            EnsureDependencies();
            if (session == null) return;

            if (session.State == SessionState.Paused)
            {
                session.Resume();
            }
            else if (session.State == SessionState.Playing)
            {
                session.TogglePause();
            }
        }

        public void OnRestartClicked()
        {
            PlayClickSound();
            EnsureDependencies();
            if (loader != null)
            {
                loader.Restart();
            }
            else
            {
                var activeScene = SceneManager.GetActiveScene();
                SheepSceneTransition.Load(activeScene.path);
            }
        }

        public void OnSettingsClicked()
        {
            var input = session?.Input;
            if (session == null || session.State != SessionState.Paused || input == null || input.Controls == null) return;
            var canvas = GetComponentInParent<Canvas>();
            var style = GetComponent<HUDController>()?.ResultText;
            if (style == null) style = GetComponentInChildren<Text>(true);
            if (canvas == null || style == null) return;

            PlayClickSound();
            if (controlSettings == null) controlSettings = ControlSettingsPanel.Create(canvas.rootCanvas, style.font, input.Controls);
            input.SetPauseInputEnabled(false);
            controlSettings.Open(() => input.SetPauseInputEnabled(true));
        }

        public void OnMenuBarsClicked()
        {
            PlayClickSound();
            // Mở bảng hỏi: "Bạn có muốn thoát trò chơi?"
            if (centerButtonsRow != null) centerButtonsRow.SetActive(false);
            if (exitConfirmPanel != null) exitConfirmPanel.SetActive(true);
        }

        public void OnExitNoClicked()
        {
            PlayClickSound();
            // Nhấn Không: đóng bảng hỏi, quay lại hiển thị 3 nút tùy chọn
            if (exitConfirmPanel != null) exitConfirmPanel.SetActive(false);
            if (centerButtonsRow != null) centerButtonsRow.SetActive(true);
        }

        public void OnExitYesClicked()
        {
            PlayClickSound();
            // Nhấn Có: thoát ra menu chính
            EnsureDependencies();
            if (loader != null)
            {
                loader.MainMenu();
            }
            else
            {
                SheepSceneTransition.Load("Assets/_Game/Scenes/Menus/MainMenu.unity");
            }
        }
    }
}
