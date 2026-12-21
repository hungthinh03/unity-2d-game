using NordicPlatformer.Audio;
using NordicPlatformer.Core;
using NordicPlatformer.Progression;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    public sealed class WorldMapUI : MonoBehaviour
    {
        public SceneLoader loader;
        public Button[] nodes;
        public GameObject[] rings;
        public Text[] completion;
        public Image[] stones;
        public Sprite openStone, completedStone;
        public Text stageNumber, stageTitle, description, status, progress, playLabel;
        public Image preview;
        public Sprite[] previews;
        public Button play, back, settings, journal, close, sound, motion;
        public GameObject modal;
        public MailboxView mailboxPrefab;
        private MailboxView mailbox;
        private LeaderboardView leaderboard;
        internal Button RankingButton { get; private set; }
        public CanvasGroup content;
        public Text modalTitle, modalBody, soundLabel, motionLabel;
        public AudioClip clickClip;
        private const string MuteKey="Nordic_Audio_Muted";
        public const string MotionKey="Woody.WorldMap.ReducedMotion";
        private static int rememberedStage;
        public static bool ReducedMotion { get; private set; }
        public int SelectedStage { get; private set; }
        public bool ModalOpen => (modal != null && modal.activeSelf) || (mailbox != null && mailbox.IsOpen) || leaderboard != null;
        public bool CanOpenMailbox => !loading && !SheepSceneTransition.IsActive && !ModalOpen;
        private GameObject returnFocus;
        private bool loading;
        private Button controlsButton;
        private ControlSettingsPanel controlSettings;

        private void Awake()
        {
            UIClickAudio.DefaultClip=clickClip;
            ReducedMotion=PlayerPrefs.GetInt(MotionKey,0)==1;
            CampaignProgress.EnsureMigrated();
            modal.SetActive(false);
            for(int i=0;i<nodes.Length;i++) { int stage=i+1; nodes[i].onClick.AddListener(()=>{SelectStage(stage);Click();}); }
            play.onClick.AddListener(PlaySelected);
            back.onClick.AddListener(Back);
            settings.onClick.AddListener(OpenSettings);
            journal.onClick.AddListener(OpenJournal);
            close.onClick.AddListener(CloseModal);
            controlsButton = Instantiate(motion, motion.transform.parent);
            controlsButton.name = "ControlSettingsButton";
            var rect = (RectTransform)controlsButton.transform;
            rect.anchoredPosition += Vector2.down * 91;
            controlsButton.GetComponentInChildren<Text>().text = "ĐIỀU KHIỂN";
            controlsButton.onClick.AddListener(OpenControls);
            sound.onClick.AddListener(ToggleSound);
            motion.onClick.AddListener(ToggleMotion);
            ConfigureDetailsLayout();
            if (mailboxPrefab != null) mailbox = Instantiate(mailboxPrefab, transform, false);
            var badge = content.transform.Find("LeaderboardBadge");
            if (badge != null)
            {
                var image = badge.GetComponent<Image>();
                image.raycastTarget = true;
                RankingButton = badge.GetComponent<Button>() ?? badge.gameObject.AddComponent<Button>();
                RankingButton.targetGraphic = image;
                RankingButton.onClick.AddListener(OpenLeaderboard);
                var nav = journal.navigation;
                nav.selectOnLeft = RankingButton;
                journal.navigation = nav;
                RankingButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnLeft = mailbox != null ? mailbox.Envelope : back, selectOnRight = journal, selectOnDown = nodes[0] };
            }
        }
        private void OnEnable() => CampaignProgress.Changed += RefreshProgress;
        private void OnDisable() => CampaignProgress.Changed -= RefreshProgress;
        private void Start()
        {
            RefreshProgress();
            int initial=rememberedStage;
            if(!StageCatalog.IsValid(initial)) { initial=1; while(initial<StageCatalog.Count && CampaignProgress.IsCompleted(initial)) initial++; }
            SelectStage(initial);
            nodes[initial-1].Select();
            ApplySound();
        }
        private void Update()
        {
            if (SheepSceneTransition.IsActive || loading || (controlSettings != null && controlSettings.HandlesCancel)) return;
            bool cancel=(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) || (Gamepad.current!=null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if(cancel) { if(leaderboard != null) leaderboard.Close(); else if(mailbox != null && mailbox.IsOpen) mailbox.CloseFromMap(); else if(ModalOpen) CloseModal(); else Back(); }
        }
        public void RefreshProgress()
        {
            for(int i=0;i<StageCatalog.Count;i++)
            {
                bool done=CampaignProgress.IsCompleted(i+1);
                completion[i].text=done?"ĐÃ QUA":"";
                stones[i].sprite=done?completedStone:openStone;
                nodes[i].interactable=!loading;
            }
            if(SelectedStage>0) SelectStage(SelectedStage);
        }
        public void SelectStage(int stage)
        {
            if(!StageCatalog.IsValid(stage) || ModalOpen || loading) return;
            SelectedStage=stage; rememberedStage=stage;
            var definition=StageCatalog.Get(stage);
            for(int i=0;i<StageCatalog.Count;i++) rings[i].SetActive(i==stage-1);
            stageNumber.text=$"CHẶNG {stage:00}  /  {StageCatalog.Count:00}";
            stageTitle.text=definition.Name;
            description.text=definition.Objective+"\n"+definition.ClearCondition;
            StageRecord record=CampaignProgress.GetRecord(stage);
            bool done=record.completed;
            status.text=RecordSummary(record);
            status.color=done?new Color(.52f,.89f,.76f):new Color(.88f,.73f,.43f);
            playLabel.text=done?"CHƠI LẠI":"VÀO ẢI";
            if(previews.Length>=stage) preview.sprite=previews[stage-1];
        }
        public void PlaySelected()
        {
            if(SheepSceneTransition.IsActive || ModalOpen || !StageCatalog.IsValid(SelectedStage) || loading || loader==null) return;
            if (SelectedStage == 1 && PlayerPrefs.GetInt(MuteKey, 0) == 0)
                UIClickAudio.Play(Resources.Load<AudioClip>("SFX_Map1_EnterStage"), .65f);
            else Click();
            SetLoading(true);
            try { loader.LoadLevel(SelectedStage); }
            catch (System.Exception error) { LoadFailed(error); }
        }
        public void Back()
        {
            if(SheepSceneTransition.IsActive || loading || loader==null) return;
            if(leaderboard != null) { leaderboard.Close(); return; }
            if(ModalOpen) { CloseModal(); return; }
            Click(); SetLoading(true);
            try { loader.MainMenu(); }
            catch (System.Exception error) { LoadFailed(error); }
        }
        public void OpenSettings() => OpenModal(true);
        public void OpenJournal() => OpenModal(false);
        private void OpenLeaderboard()
        {
            if (!CanOpenMailbox) return;
            Click();
            leaderboard = LeaderboardView.Open(GetComponent<Canvas>(), () =>
            {
                leaderboard = null;
                content.interactable = content.blocksRaycasts = true;
                RankingButton.Select();
            });
            content.interactable = content.blocksRaycasts = false;
        }
        private void OpenModal(bool isSettings)
        {
            if(loading || ModalOpen) return;
            Click(); returnFocus=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            content.interactable=false; content.blocksRaycasts=false; modal.SetActive(true);
            modalTitle.text=isSettings?"TÙY CHỈNH":"NHẬT KÝ HÀNH TRÌNH";
            modalTitle.alignment=TextAnchor.MiddleCenter;
            sound.gameObject.SetActive(isSettings); motion.gameObject.SetActive(isSettings);
            controlsButton.gameObject.SetActive(isSettings);
            modalBody.supportRichText=true;
            modalBody.text=isSettings?"Một nhịp nghỉ giữa những miền đất cổ.":JournalText();
            modalBody.fontSize=isSettings?23:19;
            modalBody.lineSpacing=isSettings?1.25f:1.15f;
            modalBody.alignment=TextAnchor.UpperCenter;
            UpdateSettingLabels();
            // Trap directional navigation inside the open dialog.
            Link(close,isSettings?motion:close,isSettings?sound:close);
            Link(sound,close,motion); Link(motion,sound,controlsButton);
            Link(controlsButton,motion,close);
            if (isSettings) Link(close,controlsButton,sound);
            close.Select();
        }
        private void OpenControls()
        {
            var module = EventSystem.current?.currentInputModule as InputSystemUIInputModule;
            var actions = module?.actionsAsset;
            if (actions == null || actions.FindActionMap("Gameplay") == null) return;
            Click();
            if (controlSettings == null)
                controlSettings = ControlSettingsPanel.Create(modalBody.canvas.rootCanvas, modalBody.font, actions);
            controlSettings.Open(null);
        }
        private static void Link(Selectable item,Selectable up,Selectable down)
        {
            item.navigation=new Navigation {mode=Navigation.Mode.Explicit,selectOnUp=up,selectOnDown=down,selectOnLeft=up,selectOnRight=down};
        }
        private string JournalText()
        {
            var result=new StringBuilder();
            for(int stage=1;stage<=StageCatalog.Count;stage++)
            {
                var record=CampaignProgress.GetRecord(stage);
                result.Append("<color=#F5E4B3>").Append(stage.ToString("00")).Append(" · ").Append(StageCatalog.Get(stage).Name).Append("</color>\n");
                result.Append("<color=#CBD5DC>");
                if(!record.completed) result.Append("Chưa hoàn thành · Có thể vào ải");
                else if(record.bestTimeMs<=0) result.Append("Đã qua · Chơi lại để ghi thành tích");
                else result.Append(StageCatalog.FormatTime(record.bestTimeMs)).Append(" · ").Append(record.bestRegularCoins)
                    .Append(" xu · ").Append(StageCatalog.CountSecrets(record.secretsMask)).Append("/3 bí mật")
                    .Append(record.dreamCompleted?" · Mộng cảnh ✓":"");
                result.Append("</color>\n\n");
            }
            return result.ToString().TrimEnd();
        }
        public void CloseModal()
        {
            Click(); modal.SetActive(false); content.interactable=true; content.blocksRaycasts=true;
            if(EventSystem.current!=null)
                EventSystem.current.SetSelectedGameObject(returnFocus!=null?returnFocus:nodes[Mathf.Clamp(SelectedStage-1,0,nodes.Length-1)].gameObject);
        }
        private static string RecordSummary(StageRecord record)
        {
            if(!record.completed) return "SẴN SÀNG KHÁM PHÁ · TẤT CẢ ẢI ĐÃ MỞ";
            if(record.bestTimeMs<=0) return "ĐÃ QUA · CHƠI LẠI ĐỂ GHI THÀNH TÍCH";
            return "ĐÃ QUA · "+StageCatalog.FormatTime(record.bestTimeMs)+"\n"+record.bestRegularCoins+" xu · "+
                StageCatalog.CountSecrets(record.secretsMask)+"/3 bí mật"+(record.dreamCompleted?" · Mộng cảnh ✓":"");
        }
        private void ConfigureDetailsLayout()
        {
            if (description != null && description.transform.parent != null)
            {
                var panel = description.transform.parent.GetComponent<RectTransform>();
                if (panel != null) panel.sizeDelta = new Vector2(500, 660);
            }

            if (stageNumber != null)
            {
                stageNumber.fontSize = 17;
                stageNumber.alignment = TextAnchor.MiddleCenter;
                stageNumber.rectTransform.anchoredPosition = new Vector2(0, 233);
                stageNumber.rectTransform.sizeDelta = new Vector2(310, 26);
            }
            if (stageTitle != null)
            {
                stageTitle.fontSize = 32;
                stageTitle.alignment = TextAnchor.MiddleCenter;
                stageTitle.rectTransform.anchoredPosition = new Vector2(0, 195);
                stageTitle.rectTransform.sizeDelta = new Vector2(310, 50);
            }
            if (preview != null)
            {
                preview.rectTransform.anchoredPosition = new Vector2(0, 69);
                preview.rectTransform.sizeDelta = new Vector2(310, 134);
            }
            if (description != null)
            {
                description.fontSize = 18;
                description.resizeTextForBestFit = true;
                description.resizeTextMinSize = 15;
                description.resizeTextMaxSize = 18;
                description.lineSpacing = 1.15f;
                description.alignment = TextAnchor.UpperLeft;
                description.rectTransform.anchoredPosition = new Vector2(0, -79);
                description.rectTransform.sizeDelta = new Vector2(310, 104);
            }
            if (status != null)
            {
                status.fontSize = 15;
                status.resizeTextForBestFit = true;
                status.resizeTextMinSize = 13;
                status.resizeTextMaxSize = 15;
                status.alignment = TextAnchor.MiddleLeft;
                status.rectTransform.anchoredPosition = new Vector2(0, -151);
                status.rectTransform.sizeDelta = new Vector2(310, 36);
                status.horizontalOverflow = HorizontalWrapMode.Wrap;
                status.verticalOverflow = VerticalWrapMode.Overflow;
            }
            if (play != null)
            {
                var playRt = play.GetComponent<RectTransform>();
                if (playRt != null)
                {
                    playRt.anchoredPosition = new Vector2(0, -218);
                    playRt.sizeDelta = new Vector2(280, 50);
                }
                if (playLabel != null)
                {
                    playLabel.fontSize = 23;
                    playLabel.alignment = TextAnchor.MiddleCenter;
                    playLabel.rectTransform.sizeDelta = new Vector2(280, 50);
                }
            }
        }
        private void SetLoading(bool value)
        {
            loading=value;
            play.interactable=!value; back.interactable=!value; settings.interactable=!value; journal.interactable=!value;
            foreach(var node in nodes) node.interactable=!value;
            if(value) { playLabel.text="ĐANG TẢI…"; status.text="Đang mở chặng đường…"; }
        }
        private void LoadFailed(System.Exception error)
        {
            Debug.LogException(error,this); SetLoading(false); SelectStage(SelectedStage);
            status.text="Chưa tải được ải. Nhấn Vào ải để thử lại."; play.Select();
        }
        public void ToggleSound()
        {
            PlayerPrefs.SetInt(MuteKey,PlayerPrefs.GetInt(MuteKey,0)==1?0:1);
            PlayerPrefs.Save(); ApplySound(); UpdateSettingLabels(); Click();
        }
        private void ApplySound()
        {
            bool muted=PlayerPrefs.GetInt(MuteKey,0)==1;
            AudioListener.pause=muted; AudioListener.volume=muted?0:1;
            if(LobbyMusicPlayer.Instance!=null)
                foreach(var voice in LobbyMusicPlayer.Instance.GetComponents<AudioSource>()) voice.mute=muted;
        }
        public void ToggleMotion()
        {
            ReducedMotion=!ReducedMotion; PlayerPrefs.SetInt(MotionKey,ReducedMotion?1:0); PlayerPrefs.Save();
            UpdateSettingLabels(); Click();
        }
        private void UpdateSettingLabels()
        {
            soundLabel.text="ÂM THANH     "+(PlayerPrefs.GetInt(MuteKey,0)==1?"TẮT":"BẬT");
            motionLabel.text="CHUYỂN ĐỘNG     "+(ReducedMotion?"GIẢM":"ĐẦY ĐỦ");
        }
        private void Click() { if(PlayerPrefs.GetInt(MuteKey,0)==0) UIClickAudio.Play(clickClip,.65f); }
    }
}
