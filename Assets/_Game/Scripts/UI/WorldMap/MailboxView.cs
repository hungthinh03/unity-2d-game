using System.Collections.Generic;
using NordicPlatformer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    public sealed class MailboxView : MonoBehaviour
    {
        [SerializeField] private AdafruitIOManager transportPrefab;
        [SerializeField] private Button envelope, close, claim, rowTemplate;
        [SerializeField] private GameObject badge, panel;
        [SerializeField] private TMP_Text count, category, title, body, reward;
        [SerializeField] private ScrollRect listScroll, bodyScroll;
        [Header("Nordic Theme Optional References")]
        [SerializeField] private Sprite rowDefaultSprite;
        [SerializeField] private Sprite rowOpenedSprite;
        [SerializeField] private Image rewardIcon;
        [SerializeField] private GameObject detailRule, emptyState, emptyListNotice;
        [Header("Delete Read Mail Optional References")]
        [SerializeField] private Button deleteSingle, deleteAllRead, confirmDelete, cancelDelete;
        [SerializeField] private GameObject confirmDialog;
        [SerializeField] private TMP_Text confirmTitle, confirmMessage;

        private const string MuteKey = "Nordic_Audio_Muted";
        private static readonly Color OpenedRowColor = new Color(1f, 0.96f, 0.85f, 1f);
        private static readonly Color UnreadRowColor = new Color(1f, 0.91f, 0.67f, 1f);
        private static readonly Color ReadRowColor = new Color(0.74f, 0.83f, 0.81f, 1f);
        private static readonly Color UnclaimedRewardColor = new Color(1f, 0.83f, 0.43f, 1f);
        private static readonly Color ClaimedRewardColor = new Color(0.52f, 0.89f, 0.76f, 1f);
        private static readonly Color ActiveButtonText = new Color(1f, 0.945f, 0.81f, 1f);
        private static readonly Color DisabledButtonText = new Color(1f, 0.945f, 0.81f, 0.42f);

        private readonly Dictionary<string, Button> rows = new Dictionary<string, Button>();
        private InputAction toggle;
        private MailboxManager mailbox;
        private WorldMapUI map;
        private WoodyMail opened;
        private GameObject previousFocus, lastFocus, confirmReturnFocus;
        private string pendingDeleteId;
        private bool ownsModal, confirmBulk;
        private bool IsConfirmOpen => confirmDialog != null && confirmDialog.activeSelf;
        public bool IsOpen => ownsModal;
        public Button Envelope => envelope;

        private void Awake()
        {
            toggle = new InputAction("Hòm thư", InputActionType.Button);
            toggle.AddBinding("<Keyboard>/m");
            toggle.AddBinding("<Gamepad>/select");
            envelope.onClick.AddListener(Open);
            close.onClick.AddListener(Close);
            claim.onClick.AddListener(Claim);
            if (deleteSingle != null) deleteSingle.onClick.AddListener(RequestDeleteSingle);
            if (deleteAllRead != null) deleteAllRead.onClick.AddListener(RequestDeleteAllRead);
            if (confirmDelete != null) confirmDelete.onClick.AddListener(ConfirmPendingDelete);
            if (cancelDelete != null) cancelDelete.onClick.AddListener(CancelPendingDelete);
        }

        private void Start()
        {
            map = GetComponentInParent<WorldMapUI>();
            var dock = (RectTransform)map.content.transform.Find("MailBadge");
            // Use the map's authored icon position and its responsive design scaling.
            var icon = (RectTransform)envelope.transform;
            icon.SetParent(dock, false);
            icon.anchorMin = Vector2.zero;
            icon.anchorMax = Vector2.one;
            icon.offsetMin = icon.offsetMax = Vector2.zero;
            dock.GetComponent<Image>().enabled = false;
            var journalNav = map.journal.navigation;
            var envelopeNav = envelope.navigation;
            envelopeNav.selectOnLeft = map.back;
            envelopeNav.selectOnRight = map.RankingButton != null ? map.RankingButton : map.journal;
            envelopeNav.selectOnDown = map.nodes[0];
            envelope.navigation = envelopeNav;
            journalNav.selectOnLeft = map.RankingButton != null ? map.RankingButton : envelope;
            map.journal.navigation = journalNav;
            var transport = AdafruitIOManager.Instance;
            if (transport == null) transport = Instantiate(transportPrefab);
            mailbox = transport.GetComponent<MailboxManager>();
            mailbox.Initialize();
            Bind();
        }

        private void OnEnable() { toggle.Enable(); if (mailbox != null) Bind(); }
        private void Bind()
        {
            mailbox.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            toggle.Disable();
            if (mailbox != null) mailbox.Changed -= Refresh;
            Close(false);
        }

        private void OnDestroy()
        {
            toggle?.Dispose();
            if (envelope != null) Destroy(envelope.gameObject);
        }

        private void Open()
        {
            if (ownsModal || mailbox == null || !map.CanOpenMailbox) return;
            PlayClick();
            ownsModal = true;
            previousFocus = EventSystem.current?.currentSelectedGameObject;
            map.content.interactable = false;
            map.content.blocksRaycasts = false;
            opened = null;
            HideConfirm(false);
            panel.SetActive(true);
            Refresh();
            Canvas.ForceUpdateCanvases();
            listScroll.verticalNormalizedPosition = 1;
            Focus(FirstRowOrClose());
            mailbox.RefreshHistory();
        }

        private void Close() => Close(true);

        private void Close(bool playAudio)
        {
            if (!ownsModal) return;
            if (playAudio) PlayClick();
            HideConfirm(false);
            ownsModal = false;
            panel.SetActive(false);
            opened = null;
            lastFocus = null;
            if (map != null && map.content != null)
            {
                map.content.interactable = true;
                map.content.blocksRaycasts = true;
            }
            var events = EventSystem.current;
            if (events != null) events.SetSelectedGameObject(previousFocus != null && previousFocus.activeInHierarchy
                ? previousFocus : envelope != null ? envelope.gameObject : null);
        }

        public void CloseFromMap()
        {
            if (IsConfirmOpen) CancelPendingDelete();
            else Close();
        }

        private void Update()
        {
            if (toggle.WasPressedThisFrame()) { if (ownsModal) Close(); else Open(); return; }
            if (!ownsModal) return;
            var keys = Keyboard.current;
            var pad = Gamepad.current;

            var selected = EventSystem.current?.currentSelectedGameObject;
            if (IsConfirmOpen)
            {
                if (selected == null || !selected.transform.IsChildOf(confirmDialog.transform) || !selected.activeInHierarchy)
                    Focus(cancelDelete ?? confirmDelete);
                lastFocus = selected;
                return;
            }

            if (selected == null || !selected.transform.IsChildOf(panel.transform) || !selected.activeInHierarchy)
                Focus(FirstRowOrClose());
            else if (selected != lastFocus && selected.transform.parent == listScroll.content)
                RevealRow((RectTransform)selected.transform);
            lastFocus = selected;

            float axis = pad?.rightStick.y.ReadValue() ?? 0;
            if (keys?.pageUpKey.isPressed == true) axis = 1;
            if (keys?.pageDownKey.isPressed == true) axis = -1;
            float overflow = bodyScroll.content.rect.height - bodyScroll.viewport.rect.height;
            if (Mathf.Abs(axis) > .2f && overflow > 0)
                bodyScroll.verticalNormalizedPosition = Mathf.Clamp01(bodyScroll.verticalNormalizedPosition +
                    axis * 600f * Time.unscaledDeltaTime / overflow);
        }

        private void RevealRow(RectTransform row)
        {
            Canvas.ForceUpdateCanvases();
            var viewport = listScroll.viewport;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, row);
            float shift = bounds.min.y < viewport.rect.yMin ? viewport.rect.yMin - bounds.min.y :
                Mathf.Min(0, viewport.rect.yMax - bounds.max.y);
            listScroll.StopMovement();
            listScroll.content.anchoredPosition += Vector2.up * shift;
        }

        private Button FirstRowOrClose() => mailbox.Letters.Count == 0 ? close : rows[mailbox.Letters[0].id];
        private static void Focus(Button button) { if (EventSystem.current != null) button.Select(); }

        private void Refresh()
        {
            count.text = mailbox.Unread.ToString();
            badge.SetActive(mailbox.Unread > 0);
            if (!ownsModal) return;

            var activeIds = new HashSet<string>();
            bool openedStillExists = false;
            for (int i = 0; i < mailbox.Letters.Count; i++)
            {
                string id = mailbox.Letters[i].id;
                activeIds.Add(id);
                if (opened != null && opened.id == id) openedStillExists = true;
            }
            if (!openedStillExists) opened = null;

            var removedIds = new List<string>();
            foreach (var pair in rows)
                if (!activeIds.Contains(pair.Key)) removedIds.Add(pair.Key);
            foreach (var id in removedIds)
            {
                Button stale = rows[id];
                rows.Remove(id);
                if (stale != null)
                {
                    stale.gameObject.SetActive(false);
                    stale.transform.SetParent(null, false);
                    Destroy(stale.gameObject);
                }
            }

            bool hasLetter = opened != null;
            bool hasReward = hasLetter && opened.phanthuong > 0;
            bool canClaim = hasReward && !mailbox.IsClaimed(opened.id);
            int deletableCount = mailbox.DeletableReadCount;

            claim.gameObject.SetActive(canClaim);
            if (deleteSingle != null) deleteSingle.gameObject.SetActive(hasLetter);
            if (deleteAllRead != null)
            {
                deleteAllRead.interactable = deletableCount > 0;
                var bulkLabel = deleteAllRead.GetComponentInChildren<TMP_Text>();
                if (bulkLabel != null) bulkLabel.color = deletableCount > 0 ? ActiveButtonText : DisabledButtonText;
            }
            if (rewardIcon != null) rewardIcon.gameObject.SetActive(hasReward);
            if (detailRule != null) detailRule.SetActive(hasLetter);
            if (emptyState != null) emptyState.SetActive(!hasLetter);
            if (emptyListNotice != null) emptyListNotice.SetActive(mailbox.Letters.Count == 0);
            if (bodyScroll != null)
            {
                var bodyRt = (RectTransform)bodyScroll.transform;
                var min = bodyRt.anchorMin;
                min.y = hasReward ? 0.184f : 0.06f;
                bodyRt.anchorMin = min;
            }

            category.text = opened?.Category ?? "";
            if (hasLetter) category.color = CategoryColor(opened.loai);
            title.text = opened?.tieude ?? (mailbox.Letters.Count == 0 ? "Chưa có thư" : "Chọn thư để đọc");
            body.text = opened?.DisplayBody ?? "";
            reward.text = !hasReward ? "" : (canClaim ? "Quà tặng: " : "Đã nhận: ") + opened.phanthuong + " xu";
            reward.color = canClaim ? UnclaimedRewardColor : ClaimedRewardColor;

            Button headerLeft = (deleteAllRead != null && deleteAllRead.interactable) ? deleteAllRead : close;
            Button detailTop = (deleteSingle != null && deleteSingle.gameObject.activeSelf) ? deleteSingle : null;
            Button detailBottom = canClaim ? claim : null;
            Button rowRight = detailBottom ?? detailTop ?? headerLeft;

            Button previous = null;
            for (int i = 0; i < mailbox.Letters.Count; i++)
            {
                WoodyMail mail = mailbox.Letters[i];
                if (!rows.TryGetValue(mail.id, out Button row))
                {
                    row = Instantiate(rowTemplate, listScroll.content);
                    row.name = "Mail " + mail.id;
                    row.onClick.AddListener(() => Read(mail));
                    rows.Add(mail.id, row);
                    row.gameObject.SetActive(true);
                }
                row.transform.SetSiblingIndex(i);
                bool isRead = mailbox.IsRead(mail.id);
                bool isOpened = hasLetter && opened.id == mail.id;
                bool hasGift = mail.phanthuong > 0 && !mailbox.IsClaimed(mail.id);
                StyleRow(row, mail, isRead, isOpened, hasGift);
                Navigate(row, previous ?? headerLeft, null, null, rowRight);
                if (previous != null)
                {
                    var nav = previous.navigation; nav.selectOnDown = row; previous.navigation = nav;
                }
                previous = row;
            }
            var back = opened != null && rows.TryGetValue(opened.id, out var openedRow) ? openedRow : FirstRowOrClose();
            Navigate(close, detailBottom ?? detailTop ?? previous, detailTop ?? detailBottom ?? FirstRowOrClose(), headerLeft != close ? headerLeft : back, null);
            if (deleteAllRead != null)
                Navigate(deleteAllRead, detailBottom ?? previous, FirstRowOrClose(), back, close);
            if (deleteSingle != null)
                Navigate(deleteSingle, headerLeft, detailBottom ?? close, back, close);
            Navigate(claim, detailTop ?? close, close, back, close);
        }

        private void StyleRow(Button row, WoodyMail mail, bool isRead, bool isOpened, bool hasGift)
        {
            if (rowDefaultSprite != null && rowOpenedSprite != null && row.image != null)
                row.image.sprite = isOpened ? rowOpenedSprite : rowDefaultSprite;

            var dot = row.transform.Find("UnreadDot");
            if (dot != null) dot.gameObject.SetActive(!isRead);

            var gift = row.transform.Find("GiftIcon");
            if (gift != null) gift.gameObject.SetActive(hasGift);

            var label = row.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = dot != null ? mail.tieude : (isRead ? "" : "•  ") + mail.tieude;
                label.color = isOpened ? OpenedRowColor : isRead ? ReadRowColor : UnreadRowColor;
                var rt = label.rectTransform;
                var offMax = rt.offsetMax;
                offMax.x = gift != null && hasGift ? -62f : -36f;
                rt.offsetMax = offMax;
            }
        }

        private static Color CategoryColor(string type) => type switch
        {
            "thuong" => new Color(1f, 0.82f, 0.38f, 1f),
            "goiy" => new Color(0.52f, 0.90f, 0.74f, 1f),
            "caudo" => new Color(0.53f, 0.84f, 0.95f, 1f),
            _ => new Color(0.90f, 0.82f, 0.62f, 1f)
        };

        private static void Navigate(Button button, Button up, Button down, Button left, Button right)
        {
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        }

        private void Read(WoodyMail mail)
        {
            PlayClick();
            opened = mail;
            if (mailbox.IsRead(mail.id)) Refresh();
            else mailbox.MarkRead(mail.id);
            Canvas.ForceUpdateCanvases();
            bodyScroll.StopMovement();
            bodyScroll.verticalNormalizedPosition = 1;
        }

        private void Claim()
        {
            if (opened == null) return;
            PlayClick();
            if (mailbox.TryClaim(opened.id)) Focus(rows[opened.id]);
        }

        private void RequestDeleteSingle()
        {
            if (opened == null || !mailbox.IsRead(opened.id)) return;
            PlayClick();
            if (opened.phanthuong > 0 && !mailbox.IsClaimed(opened.id))
            {
                OpenConfirm(false, opened.id, "Xác nhận xóa thư",
                    $"Lá thư này còn {opened.phanthuong} xu chưa nhận.\nBạn có chắc chắn muốn xóa không?",
                    "Vẫn xóa", "Giữ lại");
                return;
            }
            ExecuteDeleteSingle(opened.id, false);
        }

        private void RequestDeleteAllRead()
        {
            int deletable = mailbox.DeletableReadCount;
            if (deletable <= 0) return;
            PlayClick();
            OpenConfirm(true, null, "Xóa thư đã xem",
                $"Xóa {deletable} lá thư đã xem khỏi hòm thư?\nThư chưa đọc và thư còn quà chưa nhận sẽ được giữ lại.",
                "Xóa tất cả", "Hủy");
        }

        private void ExecuteDeleteSingle(string id, bool allowUnclaimed)
        {
            int idx = IndexOfLetter(id);
            var previousOpened = opened;
            opened = null;
            if (!mailbox.DeleteRead(id, allowUnclaimed))
            {
                opened = previousOpened;
                return;
            }
            Canvas.ForceUpdateCanvases();
            if (bodyScroll != null)
            {
                bodyScroll.StopMovement();
                bodyScroll.verticalNormalizedPosition = 1;
            }
            Button nextFocus = close;
            if (mailbox.Letters.Count > 0)
            {
                string nextId = mailbox.Letters[Mathf.Clamp(idx, 0, mailbox.Letters.Count - 1)].id;
                if (rows.TryGetValue(nextId, out var nextRow)) nextFocus = nextRow;
            }
            Focus(nextFocus);
        }

        private int IndexOfLetter(string id)
        {
            for (int i = 0; i < mailbox.Letters.Count; i++)
                if (mailbox.Letters[i].id == id) return i;
            return 0;
        }

        private void OpenConfirm(bool bulk, string targetId, string heading, string message, string confirmLabel, string cancelLabel)
        {
            if (confirmDialog == null || confirmDelete == null || cancelDelete == null)
            {
                if (bulk) mailbox.DeleteAllRead();
                else if (!string.IsNullOrEmpty(targetId)) ExecuteDeleteSingle(targetId, true);
                return;
            }
            confirmReturnFocus = EventSystem.current?.currentSelectedGameObject;
            confirmBulk = bulk;
            pendingDeleteId = targetId;
            if (confirmTitle != null) confirmTitle.text = heading;
            if (confirmMessage != null) confirmMessage.text = message;
            var confirmText = confirmDelete.GetComponentInChildren<TMP_Text>();
            if (confirmText != null) confirmText.text = confirmLabel;
            var cancelText = cancelDelete.GetComponentInChildren<TMP_Text>();
            if (cancelText != null) cancelText.text = cancelLabel;
            Navigate(cancelDelete, null, null, confirmDelete, confirmDelete);
            Navigate(confirmDelete, null, null, cancelDelete, cancelDelete);
            confirmDialog.SetActive(true);
            confirmDialog.transform.SetAsLastSibling();
            Focus(cancelDelete);
        }

        private void HideConfirm(bool restoreFocus)
        {
            confirmBulk = false;
            pendingDeleteId = null;
            if (confirmDialog != null) confirmDialog.SetActive(false);
            if (restoreFocus && confirmReturnFocus != null && confirmReturnFocus.activeInHierarchy)
            {
                var button = confirmReturnFocus.GetComponent<Button>();
                if (button != null && button.interactable) Focus(button);
                else Focus(FirstRowOrClose());
            }
            confirmReturnFocus = null;
        }

        private void ConfirmPendingDelete()
        {
            PlayClick();
            bool bulk = confirmBulk;
            string id = pendingDeleteId;
            HideConfirm(false);
            if (bulk)
            {
                if (opened != null && mailbox.CanDelete(opened.id)) opened = null;
                mailbox.DeleteAllRead();
                Canvas.ForceUpdateCanvases();
                if (opened == null && bodyScroll != null)
                {
                    bodyScroll.StopMovement();
                    bodyScroll.verticalNormalizedPosition = 1;
                }
                Focus(opened != null && rows.TryGetValue(opened.id, out var activeRow) ? activeRow : FirstRowOrClose());
            }
            else if (!string.IsNullOrEmpty(id))
            {
                ExecuteDeleteSingle(id, true);
            }
        }

        private void CancelPendingDelete()
        {
            PlayClick();
            HideConfirm(true);
        }

        private static void PlayClick()
        {
            if (PlayerPrefs.GetInt(MuteKey, 0) == 0) UIClickAudio.Play(null, 0.65f);
        }
    }
}
