using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using NordicPlatformer.Audio;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Nút bật/tắt âm lượng (Mute / Unmute) tại góc phải trên cùng của sảnh chờ.
    /// Sử dụng biểu tượng lục giác khắc đá Bắc Âu từ tệp thiết kế.
    /// Lưu trạng thái vào PlayerPrefs để ghi nhớ lựa chọn của người chơi.
    /// </summary>
    [RequireComponent(typeof(Image))]
    [RequireComponent(typeof(Button))]
    public class MenuVolumeToggle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private const string PrefMuted = "Nordic_Audio_Muted";

        [Header("Sprites")]
        [SerializeField] private Sprite unmutedSprite;
        [SerializeField] private Sprite mutedSprite;

        [Header("Hiệu ứng tương tác")]
        [SerializeField] private float hoverScale = 1.08f;
        [SerializeField] private float pressedScale = 0.94f;
        [SerializeField] private float animationSpeed = 12f;

        private Image buttonImage;
        private Button button;
        private bool isMuted;
        private Vector3 targetScale = Vector3.one;

        public bool IsMuted => isMuted;

        private void Awake()
        {
            buttonImage = GetComponent<Image>();
            button = GetComponent<Button>();

            // Khôi phục trạng thái âm thanh đã lưu
            isMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;

            if (button != null)
            {
                button.onClick.RemoveListener(ToggleVolume);
                button.onClick.AddListener(ToggleVolume);
                
                // Cấu hình Button Transition là None vì ta tự animate scale mượt mà
                button.transition = Selectable.Transition.None;

                // Tách biệt hoàn toàn khỏi hệ thống điều hướng bàn phím của menu chính
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }

            // Loại bỏ spotlight target nếu có để không bị dính hiệu ứng soi đèn của menu
            var spotlightTarget = GetComponent<MenuButtonSpotlightTarget>();
            if (spotlightTarget != null) Destroy(spotlightTarget);
        }

        private void Start()
        {
            ApplyAudioState(isMuted, instant: true);
            UpdateVisual(isMuted);
        }

        private void Update()
        {
            if (transform.localScale != targetScale)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * animationSpeed);
            }
        }

        public void ToggleVolume()
        {
            UIClickAudio.Play();
            SetMuted(!isMuted);

            // Bỏ chọn khỏi EventSystem để không giữ focus bàn phím
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void SetMuted(bool mute)
        {
            isMuted = mute;
            PlayerPrefs.SetInt(PrefMuted, isMuted ? 1 : 0);
            PlayerPrefs.Save();

            ApplyAudioState(isMuted, instant: false);
            UpdateVisual(isMuted);
        }

        private void ApplyAudioState(bool mute, bool instant)
        {
            // Mute toàn cục Listener
            AudioListener.pause = mute;
            AudioListener.volume = mute ? 0f : 1f;

            // Đồng bộ hoá với LobbyMusicPlayer nếu có
            var lobbyPlayer = LobbyMusicPlayer.Instance;
            if (lobbyPlayer != null)
            {
                var src = lobbyPlayer.Source;
                if (src != null)
                {
                    src.mute = mute;
                }
            }
        }

        private void UpdateVisual(bool mute)
        {
            if (buttonImage == null) buttonImage = GetComponent<Image>();
            if (buttonImage == null) return;

            if (mute && mutedSprite != null)
            {
                buttonImage.sprite = mutedSprite;
                buttonImage.color = new Color(0.75f, 0.75f, 0.80f, 0.85f);
            }
            else if (unmutedSprite != null)
            {
                buttonImage.sprite = unmutedSprite;
                buttonImage.color = Color.white;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            targetScale = Vector3.one * hoverScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            targetScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            targetScale = Vector3.one * pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            targetScale = Vector3.one * hoverScale;
        }

        private void OnDisable()
        {
            targetScale = Vector3.one;
            transform.localScale = Vector3.one;
        }
    }
}
