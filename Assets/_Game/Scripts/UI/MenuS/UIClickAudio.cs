using UnityEngine;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Bộ phát âm thanh click nút (UI Button Click Audio).
    /// - Quản lý AudioSource độc lập có DontDestroyOnLoad để âm thanh không bị giật/ngắt khi đổi scene hoặc tải lại màn chơi.
    /// - Cấu hình ignoreListenerPause = true và spatialBlend = 0 để âm thanh luôn phát mượt mà ngay cả khi tạm dừng game (Time.timeScale == 0).
    /// - Tự động nạp click.mp3 nếu chưa được gán trước đó.
    /// </summary>
    public static class UIClickAudio
    {
        private const string DefaultClickPath = "Assets/_Game/Audio/Music/click.mp3";
        private static AudioClip defaultClip;
        private static AudioSource audioSource;
        private static GameObject audioHost;

        public static AudioClip DefaultClip
        {
            get
            {
                if (defaultClip == null)
                {
#if UNITY_EDITOR
                    defaultClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(DefaultClickPath);
#endif
                }
                return defaultClip;
            }
            set => defaultClip = value;
        }

        public static void Play(AudioClip clip = null, float volume = 1f)
        {
            var targetClip = clip != null ? clip : DefaultClip;
            if (targetClip == null) return;

            EnsureAudioSource();
            if (audioSource != null)
            {
                audioSource.PlayOneShot(targetClip, Mathf.Clamp01(volume));
            }
        }

        private static void EnsureAudioSource()
        {
            if (audioSource == null)
            {
                audioHost = new GameObject("UIClickAudioPlayer");
                Object.DontDestroyOnLoad(audioHost);
                audioSource = audioHost.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
                audioSource.ignoreListenerPause = true;
            }
        }
    }
}
