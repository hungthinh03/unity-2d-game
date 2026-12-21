using UnityEngine;

namespace NordicPlatformer.World.Traps
{
    /// <summary>
    /// Tạo chuyển động đung đưa nhẹ nhàng, sống động cho bụi gai (Thorn Bush / Briar).
    /// - Đung đưa góc nghiêng (Sway Angle) mượt mà với sóng kép (dual-sine) mô phỏng ngọn gió tự nhiên.
    /// - Hiệu ứng nhịp thở (Breathing Scale) co giãn nhẹ theo nhịp.
    /// - Ngẫu nhiên hóa pha dao động (Random Phase) để nhiều bụi gai đứng cạnh nhau không bị đung đưa đồng loạt như robot.
    /// - Hiệu ứng rung lắc nhẹ (Touch Rustle) khi nhân vật hoặc vật thể va chạm vào bụi gai.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThornSwayMotion : MonoBehaviour
    {
        [Header("Góc đung đưa (Sway Angle)")]
        [Tooltip("Biên độ góc nghiêng lớn nhất khi đung đưa (độ)")]
        [SerializeField, Range(0.5f, 15f)] private float maxAngle = 3.2f;

        [Tooltip("Tốc độ đung đưa theo gió")]
        [SerializeField, Range(0.2f, 5f)] private float swaySpeed = 1.6f;

        [Tooltip("Tỉ lệ sóng phụ để gió tự nhiên hơn, không bị lặp đều đặn")]
        [SerializeField, Range(0f, 1f)] private float naturalTurbulence = 0.35f;

        [Header("Nhịp thở co giãn (Breathing Scale)")]
        [Tooltip("Bật/tắt hiệu ứng co giãn nhẹ theo nhịp")]
        [SerializeField] private bool enableBreathing = true;

        [Tooltip("Độ co giãn trục Y/X")]
        [SerializeField, Range(0.005f, 0.08f)] private float breathAmount = 0.03f;

        [Tooltip("Tốc độ nhịp thở")]
        [SerializeField, Range(0.5f, 5f)] private float breathSpeed = 1.8f;

        [Header("Độ lệch ngang nhẹ (Drift)")]
        [Tooltip("Độ dịch chuyển ngang nhẹ khi nghiêng")]
        [SerializeField, Range(0f, 0.1f)] private float horizontalDrift = 0.02f;

        [Header("Tương tác va chạm (Touch Rustle)")]
        [Tooltip("Rung giật nhẹ khi nhân vật chạm vào")]
        [SerializeField] private bool reactToTouch = true;

        [Tooltip("Biên độ rung khi bị chạm (độ)")]
        [SerializeField, Range(1f, 20f)] private float touchRustleForce = 7f;

        [Tooltip("Tốc độ giảm chấn của rung va chạm")]
        [SerializeField, Range(1f, 10f)] private float rustleDamping = 4.5f;

        [Header("Ngẫu nhiên hóa (Randomization)")]
        [Tooltip("Ngẫu nhiên hóa thời điểm bắt đầu để các bụi gai không dao động giống hệt nhau")]
        [SerializeField] private bool randomizePhase = true;

        [Header("Tỉ lệ hiển thị (Aspect Ratio)")]
        [Tooltip("Tự động chuẩn hóa kích thước của Visual để không bị méo khi đối tượng cha bị kéo dãn")]
        [SerializeField] private bool maintainAspect = true;
        [SerializeField] private float targetWorldScale = 1f;

        private Vector3 initialLocalPos;
        private Quaternion initialLocalRot;
        private Vector3 initialLocalScale;

        private float phaseOffset;
        private float touchImpulse;
        private float touchDirection = 1f;

        public float MaxAngle { get => maxAngle; set => maxAngle = value; }
        public float SwaySpeed { get => swaySpeed; set => swaySpeed = value; }

        private void Awake()
        {
            NormalizeScale();
            initialLocalPos = transform.localPosition;
            initialLocalRot = transform.localRotation;
            initialLocalScale = transform.localScale;

            if (randomizePhase)
            {
                // Độ lệch pha ngẫu nhiên từ 0 đến 2*PI
                phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            }
        }

        private void OnEnable()
        {
            NormalizeScale();
            initialLocalPos = transform.localPosition;
            initialLocalRot = transform.localRotation;
            initialLocalScale = transform.localScale;
        }

        private void NormalizeScale()
        {
            if (!maintainAspect) return;
            if (transform.parent != null)
            {
                Vector3 pScale = transform.parent.lossyScale;
                float px = Mathf.Abs(pScale.x) > 0.001f ? Mathf.Abs(pScale.x) : 1f;
                float py = Mathf.Abs(pScale.y) > 0.001f ? Mathf.Abs(pScale.y) : 1f;
                transform.localScale = new Vector3(targetWorldScale / px, targetWorldScale / py, 1f);
            }
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;

            float t = Time.time * swaySpeed + phaseOffset;

            // 1. Tính toán góc nghiêng kết hợp sóng chính + sóng phụ tự nhiên
            float primaryWave = Mathf.Sin(t);
            float secondaryWave = Mathf.Sin(t * 1.618f) * naturalTurbulence;
            float swayFactor = (primaryWave + secondaryWave) / (1f + naturalTurbulence);

            float currentAngle = swayFactor * maxAngle;

            // 2. Cộng hưởng xung va chạm (Touch Rustle) nếu có
            if (touchImpulse > 0.01f)
            {
                currentAngle += Mathf.Sin(Time.time * 24f) * touchImpulse * touchDirection;
                touchImpulse = Mathf.MoveTowards(touchImpulse, 0f, Time.deltaTime * rustleDamping * touchRustleForce);
            }

            transform.localRotation = initialLocalRot * Quaternion.Euler(0f, 0f, currentAngle);

            // 3. Hiệu ứng co giãn nhịp thở (Breathing Squash & Stretch)
            if (enableBreathing)
            {
                float breathT = Time.time * breathSpeed + phaseOffset;
                float breathSin = Mathf.Sin(breathT);

                float scaleY = 1f + breathSin * breathAmount;
                float scaleX = 1f - breathSin * (breathAmount * 0.65f); // Khi giãn Y thì hơi co hẹp X

                transform.localScale = new Vector3(
                    initialLocalScale.x * scaleX,
                    initialLocalScale.y * scaleY,
                    initialLocalScale.z
                );
            }

            // 4. Độ dạt ngang nhẹ (Horizontal Drift)
            if (horizontalDrift > 0.001f)
            {
                float driftX = swayFactor * horizontalDrift;
                transform.localPosition = new Vector3(
                    initialLocalPos.x + driftX,
                    initialLocalPos.y,
                    initialLocalPos.z
                );
            }
        }

        /// <summary>
        /// Kích hoạt rung lắc khi nhân vật hoặc đối tượng chạm vào bụi gai.
        /// </summary>
        public void Rustle(float directionSign = 1f)
        {
            if (!reactToTouch) return;
            touchImpulse = touchRustleForce;
            touchDirection = directionSign != 0 ? Mathf.Sign(directionSign) : 1f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!reactToTouch) return;
            // Xác định hướng đi vào của đối tượng để rung theo chiều tương ứng
            float dir = other.attachedRigidbody != null ? other.attachedRigidbody.linearVelocity.x : 1f;
            Rustle(dir);
        }
    }
}
