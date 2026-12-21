using UnityEngine;

namespace NordicPlatformer.Player
{
    /// <summary>
    /// Phát âm thanh hiệu ứng nhảy (jump sound effect) khi nhân vật thực hiện cú nhảy.
    /// Có độ biến thiên cao độ nhẹ (pitch randomization) để âm thanh tự nhiên, sống động.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerJumpFeedback : MonoBehaviour
    {
        [Header("Âm thanh nhảy")]
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip jumpSound;
        [SerializeField, Range(0f, 1f)] private float volume = 0.85f;
        [SerializeField, Range(0.8f, 1.2f)] private float minPitch = 0.96f;
        [SerializeField, Range(0.8f, 1.2f)] private float maxPitch = 1.04f;

        private PlayerMovement movement;
        private bool audioPaused;

        public AudioSource Voice { get => voice; set => voice = value; }
        public AudioClip JumpSound { get => jumpSound; set => jumpSound = value; }
        public float Volume { get => volume; set => volume = Mathf.Clamp01(value); }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            EnsureVoice();
        }

        private void OnEnable()
        {
            if (movement != null)
            {
                movement.Jumped -= OnJump;
                movement.Jumped += OnJump;
            }
        }

        private void OnDisable()
        {
            if (movement != null)
            {
                movement.Jumped -= OnJump;
            }
            if (voice != null)
            {
                voice.Stop();
            }
            audioPaused = false;
        }

        private void Update()
        {
            if (Time.timeScale == 0f)
            {
                if (voice != null && voice.isPlaying && !audioPaused)
                {
                    voice.Pause();
                    audioPaused = true;
                }
                return;
            }

            if (audioPaused)
            {
                if (voice != null) voice.UnPause();
                audioPaused = false;
            }
        }

        private void OnJump()
        {
            if (jumpSound == null) return;
            EnsureVoice();

            if (voice != null)
            {
                voice.pitch = Random.Range(minPitch, maxPitch);
                voice.PlayOneShot(jumpSound, volume);
            }
        }

        private void EnsureVoice()
        {
            if (voice != null) return;

            var jumpNode = transform.Find("JumpFX");
            if (jumpNode != null)
            {
                voice = jumpNode.GetComponent<AudioSource>();
            }

            if (voice == null)
            {
                var punchNode = transform.Find("PunchFX");
                if (punchNode != null)
                {
                    // Tạo node riêng JumpFX nếu chưa có
                    var go = new GameObject("JumpFX");
                    go.transform.SetParent(transform, false);
                    voice = go.AddComponent<AudioSource>();
                }
                else
                {
                    voice = gameObject.AddComponent<AudioSource>();
                }
            }

            if (voice != null)
            {
                voice.playOnAwake = false;
                voice.loop = false;
                voice.spatialBlend = 0f; // 2D Audio
                voice.dopplerLevel = 0f;
                voice.volume = 1f;
            }
        }
    }
}
