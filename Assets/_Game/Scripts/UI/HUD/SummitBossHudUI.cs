using NordicPlatformer.Core;
using NordicPlatformer.Levels.StyleLock;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Top-center boss health bar for SummitDragonBoss2D with 3-phase color transitions,
    /// 33%/66% phase dividers, and delayed damage trail bar.
    /// </summary>
    public sealed class SummitBossHudUI : MonoBehaviour
    {
        [SerializeField] private SummitDragonBoss2D boss;
        [SerializeField] private GameSession session;
        [SerializeField] private TMP_FontAsset fontAsset;
        [SerializeField] private Material fontMaterial;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image primaryFillImage;
        [SerializeField] private Image trailFillImage;
        [SerializeField] private RectTransform primaryFillRect;
        [SerializeField] private RectTransform trailFillRect;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text phaseLabel;

        private const float BarMaxWidth = 504f;
        private float trailRatio = 1f;
        private float defeatHoldRemaining;
        private SummitDragonBoss2D subscribedBoss;
        private GameSession subscribedSession;

        public bool IsBarVisible => panelRoot != null && panelRoot.activeSelf;
        public float PrimaryFill { get; private set; } = 1f;
        public string DisplayedTitle => titleLabel != null ? titleLabel.text : string.Empty;
        public string DisplayedPhase => phaseLabel != null ? phaseLabel.text : string.Empty;

        private void Awake()
        {
            EnsureHierarchy();
            if (session == null) session = FindFirstObjectByType<GameSession>();
            if (boss == null) boss = FindFirstObjectByType<SummitDragonBoss2D>();
        }

        private void OnEnable()
        {
            EnsureHierarchy();
            Subscribe();
            RefreshImmediate();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Bind(SummitDragonBoss2D targetBoss, GameSession gameSession, TMP_FontAsset font = null, Material sharedMat = null)
        {
            Unsubscribe();
            boss = targetBoss;
            session = gameSession;
            if (font != null) fontAsset = font;
            if (sharedMat != null) fontMaterial = sharedMat;
            EnsureHierarchy();
            ApplyFonts();
            Subscribe();
            RefreshImmediate();
        }

        private void Subscribe()
        {
            if (boss != null && subscribedBoss != boss)
            {
                subscribedBoss = boss;
                subscribedBoss.Changed += OnBossChanged;
            }
            if (session != null && subscribedSession != session)
            {
                subscribedSession = session;
                subscribedSession.Changed += RefreshImmediate;
            }
        }

        private void Unsubscribe()
        {
            if (subscribedBoss != null)
            {
                subscribedBoss.Changed -= OnBossChanged;
                subscribedBoss = null;
            }
            if (subscribedSession != null)
            {
                subscribedSession.Changed -= RefreshImmediate;
                subscribedSession = null;
            }
        }

        private void OnBossChanged()
        {
            if (boss != null && boss.IsDefeated && boss.ActiveEncounter)
            {
                defeatHoldRemaining = 1.1f;
            }
            else if (boss == null || !boss.ActiveEncounter)
            {
                defeatHoldRemaining = 0f;
            }
            RefreshImmediate();
        }

        public void RefreshImmediate()
        {
            EnsureHierarchy();

            bool sessionAllows = session == null || session.State == SessionState.Playing;
            bool bossAllows = boss != null && boss.ActiveEncounter && (!boss.IsDefeated || defeatHoldRemaining > 0f);
            bool visible = sessionAllows && bossAllows;

            if (panelRoot.activeSelf != visible) panelRoot.SetActive(visible);
            if (boss == null) return;

            PrimaryFill = Mathf.Clamp01((float)boss.Health / Mathf.Max(1, boss.MaxHealth));
            if (!boss.ActiveEncounter) trailRatio = PrimaryFill;
            else if (trailRatio < PrimaryFill) trailRatio = PrimaryFill;

            if (titleLabel != null) titleLabel.text = boss.BossTitle;
            if (phaseLabel != null)
            {
                string roman = boss.Phase == 1 ? "I" : boss.Phase == 2 ? "II" : "III";
                phaseLabel.text = boss.IsDefeated ? "ĐÃ BẠI TRẬN" : "GIAI ĐOẠN " + roman;
            }

            if (primaryFillImage != null)
            {
                primaryFillImage.color = boss.Phase == 1
                    ? new Color(0.92f, 0.34f, 0.14f, 1f)
                    : boss.Phase == 2
                        ? new Color(0.98f, 0.56f, 0.14f, 1f)
                        : new Color(0.98f, 0.18f, 0.22f, 1f);
            }

            ApplyBarWidths();
        }

        private void Update()
        {
            if (defeatHoldRemaining > 0f)
            {
                defeatHoldRemaining = Mathf.Max(0f, defeatHoldRemaining - Time.unscaledDeltaTime);
                if (defeatHoldRemaining <= 0f) RefreshImmediate();
            }

            if (!IsBarVisible) return;
            if (trailRatio > PrimaryFill)
            {
                trailRatio = Mathf.MoveTowards(trailRatio, PrimaryFill, 0.55f * Time.unscaledDeltaTime);
                ApplyBarWidths();
            }
        }

        private void ApplyBarWidths()
        {
            if (primaryFillRect != null)
                primaryFillRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, BarMaxWidth * PrimaryFill);
            if (trailFillRect != null)
                trailFillRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, BarMaxWidth * trailRatio);
        }

        private void EnsureHierarchy()
        {
            if (panelRoot != null) return;

            if (fontAsset == null)
            {
                var hud = GetComponent<HUDController>();
                if (hud != null && hud.CoinText != null)
                {
                    fontAsset = hud.CoinText.font;
                    fontMaterial = hud.CoinText.fontSharedMaterial;
                }
            }

            panelRoot = new GameObject("SummitBossHealthBar", typeof(RectTransform));
            panelRoot.transform.SetParent(transform, false);
            var rootRect = panelRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 1f);
            rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -26f);
            rootRect.sizeDelta = new Vector2(520f, 62f);

            // Title & Phase Row
            titleLabel = CreateText(rootRect, "BossTitle", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, 0f), new Vector2(340f, 28f), 21f, TextAlignmentOptions.BottomLeft, new Color(0.98f, 0.92f, 0.78f, 1f));
            phaseLabel = CreateText(rootRect, "BossPhase", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-4f, 0f), new Vector2(175f, 28f), 17f, TextAlignmentOptions.BottomRight, new Color(0.84f, 0.76f, 0.96f, 0.92f));

            // Outer Frame
            var frameRect = CreateBox(rootRect, "OuterFrame", new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(516f, 24f),
                new Color(0.18f, 0.14f, 0.22f, 0.94f), out _);
            CreateBox(frameRect, "InnerTrack", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(BarMaxWidth, 16f),
                new Color(0.07f, 0.05f, 0.10f, 0.96f), out _);

            // Trail & Primary Fill anchored left inside track
            trailFillRect = CreateLeftFill(frameRect, "DamageTrailFill", new Color(1f, 0.86f, 0.56f, 0.85f), out trailFillImage);
            primaryFillRect = CreateLeftFill(frameRect, "PrimaryHealthFill", new Color(0.89f, 0.30f, 0.16f, 1f), out primaryFillImage);

            // 33.3% & 66.7% Phase Dividers
            CreateDivider(frameRect, -BarMaxWidth * 0.5f + BarMaxWidth * (1f / 3f));
            CreateDivider(frameRect, -BarMaxWidth * 0.5f + BarMaxWidth * (2f / 3f));

            ApplyFonts();
            panelRoot.SetActive(false);
        }

        private void ApplyFonts()
        {
            if (fontAsset == null) return;
            if (titleLabel != null)
            {
                titleLabel.font = fontAsset;
                if (fontMaterial != null) titleLabel.fontSharedMaterial = fontMaterial;
            }
            if (phaseLabel != null)
            {
                phaseLabel.font = fontAsset;
                if (fontMaterial != null) phaseLabel.fontSharedMaterial = fontMaterial;
            }
        }

        private static RectTransform CreateBox(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color, out Image img)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static RectTransform CreateLeftFill(RectTransform frame, string name, Color color, out Image img)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(frame, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(6f, 0f);
            rt.sizeDelta = new Vector2(BarMaxWidth, 16f);
            img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static void CreateDivider(RectTransform frame, float localX)
        {
            var go = new GameObject("PhaseTick", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(frame, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(localX, 0f);
            rt.sizeDelta = new Vector2(2.5f, 18f);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.95f, 0.88f, 0.72f, 0.65f);
            img.raycastTarget = false;
        }

        private static TMP_Text CreateText(RectTransform parent, string name, Vector2 min, Vector2 max, Vector2 pivot,
            Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var txt = go.GetComponent<TextMeshProUGUI>();
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            return txt;
        }
    }
}
