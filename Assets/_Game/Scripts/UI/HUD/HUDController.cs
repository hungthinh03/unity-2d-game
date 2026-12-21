using System.Collections;
using System.Collections.Generic;
using NordicPlatformer.Combat;
using NordicPlatformer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace NordicPlatformer.UI
{
    public sealed class HUDController : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private GameSession session;
        [SerializeField] private TMP_Text healthText, coinText;
        [SerializeField] private Text resultText;
        [SerializeField] private GameObject pausePanel, completePanel;
        [SerializeField] private Image coinIcon;
        [SerializeField] private bool pulseIconOnly;
        [SerializeField] private RectTransform heartContainer;
        [SerializeField] private Sprite fullHeart, emptyHeart;
        [SerializeField] private NordicPlatformer.World.Midgard.MidgardRun secretRun;
        [SerializeField] private GameObject secretDisplay;
        [SerializeField] private TMP_Text secretCounter;
        private CoinCounterPulse coinPulse;
        private SecretCoinTray secretTray;
        private readonly List<HeartBreakEffect> heartSlots = new List<HeartBreakEffect>();
        private Coroutine heartPunch;
        private Vector3 heartsRestScale;
        private Vector2 heartsRestPosition;
        public GameSession Session => session;
        public NordicPlatformer.World.Midgard.MidgardRun SecretRun => secretRun;
        public Health Health => health;
        public TMP_Text HealthText => healthText;
        public TMP_Text CoinText => coinText;
        public TMP_Text ChapterText => transform.Find("Chapter")?.GetComponent<TMP_Text>();
        public TMP_Text ObjectiveText => transform.Find("MidgardStatus/ObjectiveText")?.GetComponent<TMP_Text>();
        public Text ResultText => resultText;
        public GameObject PausePanel => pausePanel;
        public GameObject CompletePanel => completePanel;
        public Image CoinIcon => coinIcon;
        public RectTransform HeartContainer => heartContainer;
        public Sprite FullHeart => fullHeart;
        public Sprite EmptyHeart => emptyHeart;
        private void Awake()
        {
            if (session == null) session = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            if (health == null) health = UnityEngine.Object.FindFirstObjectByType<Health>();
        }
        private void OnEnable()
        {
            if (health != null)
            {
                health.Changed += Refresh;
                health.Damaged += BreakLostHearts;
                Refresh();
            }
            if (session != null)
            {
                session.Changed += Refresh;
                session.RegularCoinPickedUp += PulseCoin;
                session.SecretCoinPickedUp += PresentSecret;
            }
            if (secretRun != null) secretRun.SecretsChanged += RefreshSecrets;
            RefreshSecrets();
        }
        private void Start()
        {
            Refresh();
            RefreshSecrets();
            if (session != null && session.Input != null && coinText != null)
                InteractionKeycap.Create(GetComponentInParent<Canvas>(), session, coinText.font, coinText.fontSharedMaterial);
        }
        private void OnDisable()
        {
            if (health != null)
            {
                health.Changed -= Refresh;
                health.Damaged -= BreakLostHearts;
            }
            ResetHeartPunch();
            if (session != null)
            {
                session.Changed -= Refresh;
                session.RegularCoinPickedUp -= PulseCoin;
                session.SecretCoinPickedUp -= PresentSecret;
            }
            if (secretRun != null) secretRun.SecretsChanged -= RefreshSecrets;
        }

        private void PulseCoin()
        {
            if (coinIcon == null || !coinIcon.isActiveAndEnabled) return;
            if (coinPulse == null) coinPulse = CoinCounterPulse.Create(coinIcon, pulseIconOnly);
            coinPulse.Pulse();
        }
        private void PresentSecret(int count, Vector3 center, Sprite face, float diameter)
        {
            if (secretTray == null) secretTray = SecretCoinTray.Create(this);
            secretTray.Collect(count, center, face, diameter);
        }
        public void BindSecretRun(NordicPlatformer.World.Midgard.MidgardRun value)
        {
            if (secretRun != null && isActiveAndEnabled) secretRun.SecretsChanged -= RefreshSecrets;
            secretRun = value;
            if (secretRun != null && isActiveAndEnabled) secretRun.SecretsChanged += RefreshSecrets;
            RefreshSecrets();
        }
        private void RefreshSecrets()
        {
            if (secretDisplay != null) secretDisplay.SetActive(!Application.isPlaying && secretRun != null);
            if (secretCounter != null && secretRun != null) secretCounter.text = secretRun.Secrets + "/3";
        }
        private void Refresh()
        {
            bool isCompleted = session != null && session.State == SessionState.Completed;
            bool showGameplayHud = !isCompleted &&
                (session == null || session.State != SessionState.Completing);
            bool heartsReady = heartContainer != null && fullHeart != null && emptyHeart != null;
            if (healthText != null && health != null)
            {
                healthText.text = $"SINH LỰC   {health.Current}/{health.Maximum}";
                healthText.gameObject.SetActive(!heartsReady && showGameplayHud);
            }
            if (heartsReady && health != null) RefreshHearts();
            if (session == null) return;
            if (!showGameplayHud && secretTray != null) secretTray.gameObject.SetActive(false);
            if (coinText != null) coinText.text = coinIcon != null ? session.Coins.ToString() : $"ĐỒNG VÀNG   {session.Coins}";
            if (resultText != null) resultText.text = $"Bạn đã tìm được {session.Coins} đồng vàng.";
            if (pausePanel != null) pausePanel.SetActive(session.State == SessionState.Paused);
            if (completePanel != null) completePanel.SetActive(isCompleted);

            // Ẩn toàn bộ HUD gameplay (máu, xu, nút pause, mục tiêu, gợi ý) khi mở bảng kết quả cuối màn
            var coinsRoot = transform.Find("Coins");
            if (coinsRoot != null) coinsRoot.gameObject.SetActive(showGameplayHud);
            if (coinIcon != null) coinIcon.gameObject.SetActive(showGameplayHud);
            var hints = transform.Find("WorldInteractionHints");
            if (hints != null) hints.gameObject.SetActive(showGameplayHud);
            if (heartContainer != null) heartContainer.gameObject.SetActive(showGameplayHud);
            var pauseBtn = transform.Find("PauseButton");
            if (pauseBtn != null) pauseBtn.gameObject.SetActive(showGameplayHud);
            var chapter = transform.Find("Chapter");
            if (chapter != null) chapter.gameObject.SetActive(false); // Luôn ẩn tiêu đề ải trên HUD màn chơi
        }

        private void RefreshHearts()
        {
            int maximum = Mathf.Max(0, health.Maximum);
            while (heartSlots.Count < maximum)
            {
                int i = heartSlots.Count;
                Image frame;
                if (i < heartContainer.childCount)
                    frame = heartContainer.GetChild(i).GetComponent<Image>();
                else
                {
                    var slot = new GameObject("Heart_" + (i + 1), typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                    slot.transform.SetParent(heartContainer, false);
                    var layout = slot.GetComponent<LayoutElement>();
                    layout.preferredWidth = layout.preferredHeight = 64;
                    frame = slot.GetComponent<Image>();
                }
                heartSlots.Add(HeartBreakEffect.Create(frame, emptyHeart, fullHeart));
            }
            heartContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, maximum * 64 + Mathf.Max(0, maximum - 1) * 12);
            for (int i = 0; i < heartContainer.childCount; i++)
            {
                var slot = heartContainer.GetChild(i);
                slot.gameObject.SetActive(i < maximum);
                if (i < maximum) heartSlots[i].SetFilled(i < health.Current);
            }
        }

        private void BreakLostHearts()
        {
            // Health.Changed has already updated the two image layers in this same call.
            if (heartContainer == null || !heartContainer.gameObject.activeInHierarchy || heartSlots.Count == 0) return;
            int end = Mathf.Min(health.Current + health.LastDamageAmount, heartSlots.Count);
            for (int i = health.Current; i < end; i++) heartSlots[i].Play();
            ResetHeartPunch();
            heartsRestScale = heartContainer.localScale;
            heartsRestPosition = heartContainer.anchoredPosition;
            heartPunch = StartCoroutine(PunchHearts());
        }

        private IEnumerator PunchHearts()
        {
            double start = Time.unscaledTimeAsDouble;
            float age;
            while ((age = (float)(Time.unscaledTimeAsDouble - start)) < .7f)
            {
                float t = Mathf.Clamp01((age - .045f) / .655f);
                float gain = age < .045f ? .6f * Mathf.SmoothStep(0, 1, age / .045f)
                    : .6f * Mathf.Pow(1 - t, 3) * Mathf.Cos(t * Mathf.PI * 6);
                heartContainer.localScale = heartsRestScale * (1 + gain);
                // Keep the right edge clear of Pause while the row expands vertically about its centre.
                var pivot = new Vector2(heartContainer.rect.xMax, heartContainer.rect.center.y);
                heartContainer.anchoredPosition = heartsRestPosition -
                    Vector2.Scale(pivot, heartsRestScale) * gain;
                yield return null;
            }
            heartContainer.localScale = heartsRestScale;
            heartContainer.anchoredPosition = heartsRestPosition;
            heartPunch = null;
        }

        private void ResetHeartPunch()
        {
            if (heartPunch == null) return;
            StopCoroutine(heartPunch);
            heartPunch = null;
            if (heartContainer == null) return;
            heartContainer.localScale = heartsRestScale;
            heartContainer.anchoredPosition = heartsRestPosition;
        }
    }
}
