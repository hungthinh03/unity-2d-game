using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using NordicPlatformer.Core;
using NordicPlatformer.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    public sealed class LeaderboardView : MonoBehaviour
    {
        [SerializeField] private AdafruitIOManager transportPrefab;
        [SerializeField] private GameObject namePanel, table, rowTemplate;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button save, retry, close, rename;
        [SerializeField] private Button pageButton;
        private const int PageSize = 10;
        private int page;
        private readonly List<GameObject> rows = new List<GameObject>();
        private AdafruitIOManager transport;
        private Action closed;
        private bool loading, reloadAgain;
        private bool mapOwnsCancel;
        private bool editingName;
        private DateTimeOffset unlockAt;
        private string lastHistory;
        private List<Leaderboard.Score> scores;

        public static LeaderboardView Open(Canvas canvas, Action onClose)
        {
            var prefab = Resources.Load<LeaderboardView>("PF_Leaderboard");
            var panel = Instantiate(prefab, canvas.rootCanvas.transform, false);
            panel.transform.SetAsLastSibling();
            panel.closed = onClose;
            panel.mapOwnsCancel = canvas.GetComponentInParent<WorldMapUI>() != null;
            panel.transport = AdafruitIOManager.Instance ?? Instantiate(panel.transportPrefab);
            ChristmasTrimmings.DecoratePanel(panel.transform);
            panel.transport.Subscribe(Leaderboard.Feed, panel.OnScore);
            panel.save.onClick.AddListener(panel.SaveName);
            panel.retry.onClick.AddListener(panel.Reload);
            panel.close.onClick.AddListener(panel.Close);
            panel.rename.onClick.AddListener(panel.EditName);
            panel.pageButton.onClick.AddListener(() => { panel.page = 1 - panel.page; panel.Render(); });
            panel.nameInput.onValueChanged.AddListener(panel.FilterInput);
            panel.nameInput.onSubmit.AddListener(panel.SubmitName);
            bool ask = Leaderboard.PlayerName.Length == 0;
            panel.namePanel.SetActive(ask);
            panel.table.SetActive(!ask);
            panel.rename.gameObject.SetActive(!ask);
            panel.RefreshRename();
            panel.FilterInput(panel.nameInput.text);
            panel.Reload();
            if (ask) panel.nameInput.Select(); else panel.close.Select();
            return panel;
        }

        private void FilterInput(string text)
        {
            string clean = Leaderboard.CleanName(text, true);
            if (clean != text) nameInput.SetTextWithoutNotify(clean);
            save.interactable = clean.TrimEnd().Length > 0;
            UpdateNavigation();
        }

        private void SubmitName(string value) { if (namePanel.activeSelf) SaveName(); }
        private void EditName()
        {
            if (DateTimeOffset.UtcNow < Leaderboard.RenameAfter) { RefreshRename(); return; }
            editingName = true;
            table.SetActive(false);
            rename.gameObject.SetActive(false);
            namePanel.SetActive(true);
            close.GetComponentInChildren<TMP_Text>().text = "Hủy";
            nameInput.SetTextWithoutNotify(Leaderboard.PlayerName);
            FilterInput(nameInput.text);
            nameInput.Select();
            nameInput.ActivateInputField();
        }

        private void SaveName()
        {
            if (!Leaderboard.SaveName(nameInput.text))
            {
                if (editingName && DateTimeOffset.UtcNow < Leaderboard.RenameAfter) ShowTable();
                return;
            }
            if (lastHistory != null) scores = Leaderboard.PlayerRanking(lastHistory);
            ShowTable();
        }

        private void ShowTable()
        {
            editingName = false;
            namePanel.SetActive(false);
            table.SetActive(true);
            rename.gameObject.SetActive(true);
            close.GetComponentInChildren<TMP_Text>().text = "Đóng";
            RefreshRename();
            Render();
            if (rename.interactable) rename.Select(); else close.Select();
        }

        private void RefreshRename()
        {
            unlockAt = Leaderboard.RenameAfter;
            rename.interactable = DateTimeOffset.UtcNow >= unlockAt;
            var label = rename.GetComponentInChildren<TMP_Text>(true);
            label.text = rename.interactable ? "Đổi tên" :
                $"Đổi tên sau\n{unlockAt.ToLocalTime():dd/MM/yyyy HH:mm:ss}";
            label.color = rename.interactable
                ? new Color(0.96f, 0.92f, 0.84f, 1f)
                : new Color(0.72f, 0.75f, 0.76f, 0.85f);
            UpdateNavigation();
        }

        private void OnScore(string _) { if (isActiveAndEnabled) Reload(); }
        private void Reload()
        {
            if (loading) { reloadAgain = true; return; }
            StartCoroutine(Load());
        }

        private IEnumerator Load()
        {
            loading = true;
            do
            {
                reloadAgain = false;
                if (scores == null) Render();
                using var request = transport.GetLeaderboard();
                if (request != null) yield return request.SendWebRequest();
                scores = null;
                lastHistory = null;
                if (request != null && request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        string history = request.downloadHandler.text;
                        scores = Leaderboard.PlayerRanking(history);
                        lastHistory = history;
                    }
                    catch (JsonException) { /* The same retry control handles malformed responses. */ }
                }
            } while (reloadAgain);
            loading = false;
            Render();
        }

        private void Render()
        {
            foreach (var row in rows) { row.SetActive(false); Destroy(row); }
            rows.Clear();
            bool twoPages = scores != null && scores.Count > PageSize;
            if (!twoPages) page = 0;
            if (!twoPages && EventSystem.current?.currentSelectedGameObject == pageButton.gameObject) close.Select();
            pageButton.gameObject.SetActive(twoPages);
            if (twoPages) pageButton.GetComponentInChildren<TMP_Text>().text =
                page == 0 ? $"Xem hạng 11–{scores.Count}  ›" : "‹  Xem hạng 1–10";
            var container = (RectTransform)rowTemplate.transform.parent;
            container.anchorMin = new Vector2(container.anchorMin.x, twoPages ? .10f : 0f);
            bool failed = !loading && scores == null;
            bool moveFocus = !failed && EventSystem.current?.currentSelectedGameObject == retry.gameObject;
            retry.gameObject.SetActive(failed);
            if (moveFocus) close.Select();
            status.text = failed ? "Không tải được bảng xếp hạng" :
                scores == null ? "Đang tải bảng xếp hạng…" : scores.Count == 0 ? "Chưa có thành tích" : "";
            UpdateNavigation();
            if (scores == null || namePanel.activeSelf) return;
            int first = page * PageSize;
            for (int i = first; i < Math.Min(first + PageSize, scores.Count); i++)
            {
                var score = scores[i];
                var row = Instantiate(rowTemplate, rowTemplate.transform.parent, false);
                row.name = $"Rank{i + 1:00}";
                var rect = (RectTransform)row.transform;
                rect.anchorMin = new Vector2(0, 1 - (i - first + 1) / (float)PageSize);
                rect.anchorMax = new Vector2(1, 1 - (i - first) / (float)PageSize);
                bool mine = string.Equals(Leaderboard.PlayerName, score.ten, StringComparison.OrdinalIgnoreCase);
                row.GetComponent<Image>().color = mine ? new Color(0.16f, 0.25f, 0.28f, 0.95f) :
                    i % 2 == 0 ? new Color(0.09f, 0.13f, 0.17f, 0.82f) : new Color(0.11f, 0.16f, 0.21f, 0.82f);
                var cells = row.GetComponentsInChildren<TMP_Text>(true);
                cells[0].text = (i + 1).ToString();
                var medal = row.transform.Find("RankMedal").GetComponent<Image>();
                medal.gameObject.SetActive(i < 3);
                if (i < 3)
                {
                    medal.color = i == 0 ? new Color(0.96f, 0.80f, 0.34f) :
                        i == 1 ? new Color(0.80f, 0.85f, 0.89f) : new Color(0.86f, 0.56f, 0.36f);
                    cells[0].color = new Color(0.10f, 0.12f, 0.14f);
                }
                else if (mine)
                {
                    cells[0].color = new Color(0.96f, 0.82f, 0.44f, 1f);
                }
                cells[1].text = score.ten + (mine ? " (Bạn)" : "");
                cells[2].text = StageCatalog.Get(score.man).Name;
                cells[3].text = score.diem.ToString();
                int ms = score.thoigianMs;
                cells[4].text = $"{ms / 60000}:{ms / 1000 % 60:00}.{ms % 1000:000}";
                if (mine)
                {
                    var mineTint = new Color(0.96f, 0.82f, 0.44f, 1f);
                    for (int c = 1; c < cells.Length; c++) cells[c].color = mineTint;
                }
                row.SetActive(true);
                rows.Add(row);
            }
        }

        private void UpdateNavigation()
        {
            var controls = new List<Selectable>();
            if (namePanel.activeSelf) { controls.Add(nameInput); if (save.interactable) controls.Add(save); }
            else
            {
                if (rename.interactable) controls.Add(rename);
                if (pageButton.gameObject.activeSelf) controls.Add(pageButton);
                if (retry.gameObject.activeSelf) controls.Add(retry);
            }
            controls.Add(close);
            for (int i = 0; i < controls.Count; i++)
            {
                var prev = controls[(i + controls.Count - 1) % controls.Count];
                var next = controls[(i + 1) % controls.Count];
                controls[i].navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = prev, selectOnLeft = prev, selectOnDown = next, selectOnRight = next };
            }
        }

        public void Close()
        {
            if (editingName) { ShowTable(); return; }
            gameObject.SetActive(false);
            closed?.Invoke();
            Destroy(gameObject);
        }
        private void Update()
        {
            if (!rename.interactable && DateTimeOffset.UtcNow >= unlockAt) RefreshRename();
            // The world map owns its own Cancel input. The results screen delegates it here.
            if (mapOwnsCancel) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true) Close();
        }
        private void OnDestroy()
        {
            if (transport != null) transport.Unsubscribe(Leaderboard.Feed, OnScore);
        }
    }
}
