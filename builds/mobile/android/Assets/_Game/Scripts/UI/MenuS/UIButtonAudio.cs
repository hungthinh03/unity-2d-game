using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Tự động phát hiệu ứng âm thanh click.mp3 mỗi khi Button được nhấn.
    /// Có thể gắn lên bất kỳ UI Button nào trong dự án.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class UIButtonAudio : MonoBehaviour
    {
        [Header("Audio Feedback")]
        [SerializeField] private AudioClip customClip;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(OnClick);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(OnClick);
            }
        }

        private void OnClick()
        {
            UIClickAudio.Play(customClip, volume);
        }
    }
}
