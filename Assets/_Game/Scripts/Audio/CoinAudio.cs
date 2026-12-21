using UnityEngine;

namespace NordicPlatformer.Audio
{
    /// <summary>
    /// Bộ phát âm thanh hiệu ứng khi nhặt xu (Coin Pickup SFX).
    /// - Quản lý AudioSource độc lập có DontDestroyOnLoad để âm thanh không bị ngắt quãng.
    /// - Hỗ trợ hiệu ứng tăng cao độ (pitch scale ramp) khi nhặt xu liên tiếp trong thời gian ngắn (tạo cảm giác thích thú như Mario / Oddmar).
    /// - Phân biệt xu thường (SFX_Coin_Pickup.wav) và xu bí mật (SFX_Coin_Secret.wav).
    /// - Sử dụng pool AudioSource để các tiếng leng keng chồng lên nhau mượt mà mà không làm méo tiếng cũ.
    /// </summary>
    public static class CoinAudio
    {
        private static AudioClip regularCoinClip;
        private static AudioClip secretCoinClip;

        private static GameObject audioHost;
        private static AudioSource[] sourcePool;
        private static int poolIndex;
        private const int PoolSize = 4;

        // Cơ chế combo tăng pitch nhẹ nhàng, trầm ấm
        private static float lastPickupTime = -10f;
        private static int comboCount = 0;
        private const float ComboResetWindow = 0.85f;
        private const float PitchStep = .01f;
        private const float MinPitch = .97f;
        private const float MaxPitch = 1.02f;
        private const float MinimumChimeSpacing = .075f;

        public const float DefaultRegularVolume = .62f;
        public const float DefaultSecretVolume = .54f;

        public static AudioClip RegularCoinClip
        {
            get
            {
                if (regularCoinClip == null)
                {
                    regularCoinClip = Resources.Load<AudioClip>("SFX_Coin_Pickup");
                }
                return regularCoinClip;
            }
            set => regularCoinClip = value;
        }

        public static AudioClip SecretCoinClip
        {
            get
            {
                if (secretCoinClip == null)
                {
                    secretCoinClip = Resources.Load<AudioClip>("SFX_Coin_Secret");
                }
                return secretCoinClip;
            }
            set => secretCoinClip = value;
        }

        public static void Play(bool isSecret = false, float volume = -1f)
        {
            if (isSecret)
            {
                PlaySecret(volume < 0f ? DefaultSecretVolume : volume);
            }
            else
            {
                PlayRegular(volume < 0f ? DefaultRegularVolume : volume);
            }
        }

        public static void PlayRegular(float volume = DefaultRegularVolume)
        {
            var clip = RegularCoinClip;
            if (clip == null) return;

            float now = Time.unscaledTime;
            float gap = now - lastPickupTime;
            if (gap >= 0f && gap < MinimumChimeSpacing) return;
            if (gap >= 0f && gap <= ComboResetWindow)
            {
                comboCount++;
            }
            else
            {
                comboCount = 0;
            }
            lastPickupTime = now;

            float pitch = Mathf.Clamp(MinPitch + comboCount * PitchStep, MinPitch, MaxPitch);

            // Leave room for the previous tail when two coins sound close together.
            float gain = gap >= 0f ? Mathf.Lerp(.72f, 1f, Mathf.InverseLerp(MinimumChimeSpacing, .38f, gap)) : 1f;
            PlayClip(clip, Mathf.Clamp01(volume) * gain, pitch);
        }

        public static void PlaySecret(float volume = DefaultSecretVolume)
        {
            var clip = SecretCoinClip;
            if (clip == null) clip = RegularCoinClip;
            if (clip == null) return;

            // Xu bí mật phát ở cao độ chuẩn, vang vọng rõ nét
            PlayClip(clip, Mathf.Clamp01(volume), 1.0f);
        }

        private static void PlayClip(AudioClip clip, float volume, float pitch)
        {
            EnsurePool();
            if (sourcePool == null || sourcePool.Length == 0) return;

            var source = sourcePool[poolIndex];
            poolIndex = (poolIndex + 1) % sourcePool.Length;

            if (source != null)
            {
                source.pitch = pitch;
                source.PlayOneShot(clip, volume);
            }
        }

        private static void EnsurePool()
        {
            if (audioHost == null)
            {
                audioHost = new GameObject("CoinAudioPlayer");
                if (Application.isPlaying)
                {
                    Object.DontDestroyOnLoad(audioHost);
                }
                else
                {
                    audioHost.hideFlags = HideFlags.HideAndDontSave;
                }

                sourcePool = new AudioSource[PoolSize];
                for (int i = 0; i < PoolSize; i++)
                {
                    var src = audioHost.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    src.spatialBlend = 0f; // 2D âm thanh nổi
                    src.ignoreListenerPause = false;
                    sourcePool[i] = src;
                }
            }
        }
    }
}
