using System;
using NordicPlatformer.Core;
using NordicPlatformer.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace NordicPlatformer.UI
{
    public sealed class LevelCompleteUI : MonoBehaviour
    {
        [Header("Loaders")]
        [SerializeField] private SceneLoader loader;
        [SerializeField] private HUDController hud;

        [Header("Header")]
        [SerializeField] private TMP_Text stageTitleText;
        [SerializeField] private TMP_Text stageNumberText;

        [Header("Result tablet framing")]
        [SerializeField, Range(.8f, 1.2f)] private float tabletHeightFraction = .845f;
        [SerializeField, Range(.35f, .6f)] private float tabletMaxWidthFraction = .50f;

        [Header("Coins Section")]
        [SerializeField] private TMP_Text currentCoinsText;
        [SerializeField] private TMP_Text targetCoinsText;
        [SerializeField] private TMP_Text bestCoinsText;

        [Header("Secret Coins")]
        [SerializeField] private Image secretCoin1;
        [SerializeField] private Image secretCoin2;
        [SerializeField] private Image secretCoin3;
        [SerializeField] private Sprite coinGoldSprite;
        [SerializeField] private Sprite coinGreySprite;

        [Header("Time Section")]
        [SerializeField] private TMP_Text currentTimeText;
        [SerializeField] private TMP_Text targetTimeText;
        [SerializeField] private TMP_Text bestTimeText;

        [Header("Buttons")]
        [SerializeField] private Button replayButton;
        [SerializeField] private Button leaderboardButton;
        [SerializeField] private Button nextButton;

        private LeaderboardView ranking;

        private CampaignRunTracker run;
        private bool resultLayoutReady, navigating;
        private bool buttonsBound;
        internal const float TallyStart = GameSession.CompletionPanelDelay + 1f;
        internal const float TallyEnd = TallyStart + 1.5f;
        private const float RecordRevealTime = TallyEnd + .16f;
        // Fractions of the run total at successive quarter-second beats.
        private static readonly float[] TallyBeats = { 0f, .135f, .35f, .55f, .77f, .95f, 1f };
        internal const float RuneStart = TallyEnd + .5f;
        internal const float RuneInterval = .32f;
        internal const float SequenceEnd = RuneStart + 1f;

        private RectTransform tablet;
        private Vector3 tabletRevealScale = Vector3.one;
        private float tabletFit = 1f, tabletWidthFraction;
        private Vector3 coinRestScale, timeRestScale;
        private CanvasGroup panelGroup, bannerGroup;
        private CanvasGroup[] contentGroups;
        private Image[] runeSlots;
        private LevelCompletionEffects effects;
        private double? startedAt;
        private bool effectsInitialized, sequenceFinished, bestShown;
        private int finalCoins, finalSeconds, secretMask;
        private int bestCoins, bestMs;
        private int displayedCoins = -1, displayedSeconds = -1;
        private float lastTickAt = TallyStart;
        private float previousElapsed;

        private void Awake()
        {
            if (hud == null) hud = GetComponent<HUDController>();
            if (loader == null) loader = UnityEngine.Object.FindFirstObjectByType<SceneLoader>();
            BindButtons();
            PreparePanel();
        }

        private void Start()
        {
            BindButtons();
            SetStage(StageCatalog.FindByScenePath(gameObject.scene.path));
        }

        private void SetStage(StageDefinition stage)
        {
            if (stageNumberText != null)
                stageNumberText.text = stage != null ? $"MÀN {stage.Number:00}" : string.Empty;
            if (stageTitleText != null)
                stageTitleText.text = stage != null ? stage.Name : "Hoàn thành";
        }

        private void BindButtons()
        {
            if (buttonsBound) return;
            buttonsBound = true;

            if (replayButton != null)
            {
                replayButton.onClick.RemoveAllListeners();
                replayButton.onClick.AddListener(Restart);
            }
            if (leaderboardButton != null)
            {
                leaderboardButton.onClick.RemoveAllListeners();
                leaderboardButton.onClick.AddListener(ToggleLeaderboard);
            }
            if (nextButton != null)
            {
                nextButton.onClick.RemoveAllListeners();
                nextButton.onClick.AddListener(Menu);
            }
        }

        private void PreparePanel()
        {
            runeSlots = new[] { secretCoin1, secretCoin2, secretCoin3 };
            coinRestScale = currentCoinsText != null ? currentCoinsText.rectTransform.localScale : Vector3.one;
            timeRestScale = currentTimeText != null ? currentTimeText.rectTransform.localScale : Vector3.one;
            if (hud == null || hud.CompletePanel == null) return;

            panelGroup = GetGroup(hud.CompletePanel.transform);
            if (panelGroup != null)
            {
                panelGroup.alpha = 0f;
                panelGroup.interactable = panelGroup.blocksRaycasts = false;
            }
            tablet = hud.CompletePanel.transform.Find("Tablet") as RectTransform;
            if (tablet == null) return;
            FitTabletToViewport();

            contentGroups = new CanvasGroup[tablet.childCount];
            for (int i = 0; i < tablet.childCount; i++)
            {
                Transform child = tablet.GetChild(i);
                var group = GetGroup(child);
                if (child.name == "Banner") bannerGroup = group;
                else contentGroups[i] = group;
            }
        }

        private static CanvasGroup GetGroup(Transform target)
        {
            // Unity's missing-component sentinel does not work with CLR null coalescing.
            if (target.TryGetComponent<CanvasGroup>(out var group)) return group;
            return target.gameObject.AddComponent<CanvasGroup>();
        }

        private void OnRectTransformDimensionsChange() => FitTabletToViewport();

        private void FitTabletToViewport()
        {
            if (tablet == null || !(transform is RectTransform viewport)) return;
            Vector2 view = viewport.rect.size;
            Vector2 design = tablet.rect.size;
            if (view.x <= 0f || view.y <= 0f || design.x <= 0f || design.y <= 0f) return;

            tabletFit = Mathf.Min(view.y * tabletHeightFraction / design.y,
                view.x * tabletMaxWidthFraction / design.x);
            tabletWidthFraction = design.x * tabletFit / view.x;
            tablet.localScale = tabletRevealScale * tabletFit;
        }

        private void LateUpdate()
        {
            if (sequenceFinished || hud == null || hud.CompletePanel == null) return;
            var session = hud.Session;
            if (session == null || (session.State != SessionState.Completing &&
                                    session.State != SessionState.Completed)) return;

            double now = Time.unscaledTimeAsDouble;
            startedAt ??= session.CompletionStartedAt ?? (now - GameSession.CompletionPanelDelay);
            float elapsed = (float)(now - startedAt.Value);

            if (elapsed < SequenceEnd && !effectsInitialized)
            {
                effectsInitialized = true;
                effects = LevelCompletionEffects.Create(tablet != null ? tablet :
                    hud.CompletePanel.transform as RectTransform);
                effects?.SetTitle(stageTitleText != null ? stageTitleText.rectTransform : null);
                effects?.SetRuneSlots(secretMask, runeSlots[0]?.rectTransform, runeSlots[1]?.rectTransform,
                    runeSlots[2]?.rectTransform);
            }

            if (session.State == SessionState.Completed)
            {
                if (!resultLayoutReady) DisplayResult();
                RenderResult(elapsed);
            }
            effects?.Render(elapsed, tabletWidthFraction);
            previousElapsed = elapsed;

            if (elapsed >= SequenceEnd && resultLayoutReady)
            {
                sequenceFinished = true;
                DestroyEffects();
                FocusFirstButton();
            }
        }

        public void DisplayResult()
        {
            var session = hud != null ? hud.Session : null;
            if (session == null || session.State != SessionState.Completed) return;
            run = CampaignRunTracker.Ensure(session);
            var result = run != null ? run.Result : default;
            bool hasResult = StageCatalog.IsValid(result.Stage);
            var stage = hasResult ? StageCatalog.Get(result.Stage) : StageCatalog.FindByScenePath(gameObject.scene.path);
            finalCoins = hasResult ? result.RegularCoins : session.CollectedCoins;
            finalSeconds = result.ElapsedMs / 1000;
            secretMask = result.SecretsMask;
            int oldBestCoins = run?.PreviousBest?.bestRegularCoins ?? 0;
            int oldBestMs = run?.PreviousBest?.bestTimeMs ?? 0;
            bestCoins = Mathf.Max(oldBestCoins, finalCoins);
            bestMs = oldBestMs <= 0 || (result.ElapsedMs > 0 && result.ElapsedMs < oldBestMs)
                ? result.ElapsedMs : oldBestMs;

            SetStage(stage);
            SetBestLabels(run?.PreviousBest?.completed == true ? oldBestCoins : -1, oldBestMs);

            var objectives = hud.SecretRun;
            if (targetCoinsText != null)
            {
                bool hasTarget = objectives != null && objectives.coinTarget > 0;
                targetCoinsText.text = hasTarget ? objectives.coinTarget.ToString() : "—";
            }
            if (targetTimeText != null)
            {
                bool hasTarget = objectives != null && objectives.speedTarget > 0f;
                targetTimeText.text = hasTarget ? FormatRunTime(Mathf.RoundToInt(objectives.speedTarget)) : "—";
            }
            if (tablet != null && hud.ResultText != null) hud.ResultText.gameObject.SetActive(false);

            effects?.SetRuneSlots(secretMask, runeSlots[0]?.rectTransform, runeSlots[1]?.rectTransform,
                runeSlots[2]?.rectTransform);
            resultLayoutReady = true;
        }

        private void RenderResult(float elapsed)
        {
            const float start = GameSession.CompletionPanelDelay;
            const float panelArrival = start + .48f;
            if (panelGroup != null)
            {
                panelGroup.alpha = Ease(elapsed, start, start + .38f);
                panelGroup.interactable = panelGroup.blocksRaycasts = elapsed >= SequenceEnd;
            }
            if (tablet != null)
            {
                float arrive = Ease(elapsed, GameSession.CompletionPanelDelay, panelArrival);
                float settle = Ease(elapsed, panelArrival, start + .78f);
                // The tall silhouette opens out of the vertical light at its final position.
                float width = Mathf.Lerp(.34f, 1.025f, arrive) - .025f * settle;
                float height = Mathf.Lerp(.91f, 1f, arrive);
                tabletRevealScale = new Vector3(width, height, 1f);
                tablet.localScale = tabletRevealScale * tabletFit;
            }

            if (contentGroups != null)
                foreach (CanvasGroup group in contentGroups)
                    if (group != null) group.alpha = Ease(elapsed, start + .38f, start + .90f);
            if (bannerGroup != null) bannerGroup.alpha = Ease(elapsed, start + .92f, start + 1.15f);

            RenderCounters(elapsed);

            if (!bestShown && elapsed >= RecordRevealTime)
            {
                SetBestLabels(bestCoins, bestMs);
                bestShown = true;
            }

            for (int i = 0; i < runeSlots.Length; i++)
            {
                var slot = runeSlots[i];
                if (slot == null) continue;
                // The halo leads the emblem by a few frames.
                float beat = RuneStart + i * RuneInterval + .06f;
                bool collected = (secretMask & (1 << i)) != 0;
                bool revealed = collected && elapsed >= beat;
                slot.sprite = revealed ? coinGoldSprite : coinGreySprite;
                slot.color = revealed ? Color.white : new Color(.22f,.27f,.34f,1f);
                slot.rectTransform.localScale = Vector3.one *
                    (revealed ? PopScale(elapsed - beat) : 1f);
                if (revealed && previousElapsed < beat) UIClickAudio.Play();
            }
        }

        private void RenderCounters(float elapsed)
        {
            float progress = TallyProgress(elapsed);
            int coins = CountAt(finalCoins, progress);
            int seconds = CountAt(finalSeconds, progress);
            bool advanced = coins > displayedCoins || seconds > displayedSeconds;

            if (coins != displayedCoins && currentCoinsText != null)
                currentCoinsText.text = coins.ToString();
            if (seconds != displayedSeconds && currentTimeText != null)
                currentTimeText.text = FormatRunTime(seconds);
            displayedCoins = coins;
            displayedSeconds = seconds;

            if (advanced && elapsed < TallyEnd && elapsed - lastTickAt >= .14f)
            {
                UIClickAudio.Play();
                lastTickAt = elapsed;
            }

            if (currentCoinsText != null && finalCoins > 0)
                currentCoinsText.rectTransform.localScale = coinRestScale * PopScale(elapsed - TallyEnd, .15f);
            if (currentTimeText != null && finalSeconds > 0)
                currentTimeText.rectTransform.localScale = timeRestScale * PopScale(elapsed - TallyEnd, .12f);
        }

        private static float TallyProgress(float elapsed)
        {
            float beat = Mathf.InverseLerp(TallyStart, TallyEnd, elapsed) * (TallyBeats.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(beat), TallyBeats.Length - 2);
            return Mathf.Lerp(TallyBeats[i], TallyBeats[i + 1], beat - i);
        }

        private static int CountAt(int total, float progress) => progress >= 1f ? total :
            Mathf.Clamp(Mathf.RoundToInt(total * progress), 0, Mathf.Max(0, total - 1));

        private void SetBestLabels(int coins, int timeMs)
        {
            if (bestCoinsText != null) bestCoinsText.text = coins >= 0 ? coins.ToString() : "—";
            if (bestTimeText != null) bestTimeText.text = timeMs > 0 ? FormatRunTime(timeMs / 1000) : "—";
        }

        private static float Ease(float elapsed, float start, float end)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, elapsed));

        private static float PopScale(float elapsed, float strength = .32f)
        {
            float attack = Ease(elapsed, 0f, .09f);
            float release = 1f - Ease(elapsed, .09f, .29f);
            return 1f + strength * attack * release;
        }

        private static string FormatRunTime(int totalSeconds)
        {
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"{minutes}'{seconds:00}\"";
        }

        private void FocusFirstButton()
        {
            var events = EventSystem.current;
            var first = nextButton != null ? nextButton : replayButton;
            if (events != null && first != null && first.isActiveAndEnabled && first.IsInteractable())
                events.SetSelectedGameObject(first.gameObject);
        }

        private void OnDisable() => DestroyEffects();

        private void DestroyEffects()
        {
            if (effects != null) Destroy(effects.gameObject);
            effects = null;
            effectsInitialized = false;
        }

        public void ToggleLeaderboard()
        {
            if (ranking != null) { ranking.Close(); return; }
            if (Application.isPlaying) UIClickAudio.Play();
            ranking = LeaderboardView.Open(GetComponentInParent<Canvas>(), () =>
            {
                ranking = null;
                if (panelGroup != null) panelGroup.interactable = true;
                leaderboardButton?.Select();
            });
            if (panelGroup != null) panelGroup.interactable = false;
        }

        public void Restart() => Navigate(() => loader.Restart());
        public void NextStage()
        {
            var stage = StageCatalog.FindByScenePath(gameObject.scene.path);
            if (stage != null && stage.Number == StageCatalog.Count) Navigate(() => loader.OpenLevelSelect());
            else Navigate(() => loader.NextLevel());
        }
        public void Menu() => Navigate(() => loader.OpenLevelSelect());

        private void Navigate(Action action)
        {
            if (SheepSceneTransition.IsActive || navigating || loader == null) return;
            navigating = true;
            if (Application.isPlaying) UIClickAudio.Play();
            try { action(); }
            catch (Exception error)
            {
                navigating = false;
                Debug.LogException(error, this);
            }
        }
    }
}
