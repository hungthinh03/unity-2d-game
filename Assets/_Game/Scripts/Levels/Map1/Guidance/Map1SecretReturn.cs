using NordicPlatformer.Core;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Midgard;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;

namespace NordicPlatformer.World.Map1
{
    /// <summary>Return from the end gate to a safe checkpoint without starting a new run.</summary>
    public sealed class Map1SecretReturn : MonoBehaviour
    {
        public MidgardRun run;
        public Font font;
        public Vector2[] safeReturns = { new Vector2(87, .85f), new Vector2(190, .85f), new Vector2(312, .85f) };
        private static readonly string[] Locations = { "Xu 1 · Hốc sáng trong hang", "Xu 2 · Giàn cao trên tán cây", "Xu 3 · Gờ nghỉ giữa vực" };
        private RespawnController player;
        private GameObject overlay, previousFocus;
        private GameSession session;
        private float allowOfferAt;
        public bool IsOpen => overlay != null && overlay.activeSelf;

        public void Offer(RespawnController target)
        {
            if (IsOpen || Time.unscaledTime < allowOfferAt || target == null || run == null || run.Secrets >= 3) return;
            player = target; session = target.Session;
            if (session == null || !session.BeginModal()) return;
            previousFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            BuildDialog();
        }

        private void BuildDialog()
        {
            overlay = new GameObject("FindMissingSecrets", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = overlay.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 2000;
            var scaler = overlay.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 1;
            var shade = Rect(overlay.transform, "Shade", Vector2.zero, Vector2.zero);
            shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one; shade.offsetMin = shade.offsetMax = Vector2.zero;
            shade.gameObject.AddComponent<Image>().color = new Color(.02f, .07f, .09f, .9f);
            var panel = Rect(shade, "Panel", Vector2.zero, new Vector2(650, 475));
            panel.gameObject.AddComponent<Image>().color = new Color(.075f, .18f, .19f);
            Label(panel, "Title", "TÌM XU CÒN THIẾU", new Vector2(0, 185), new Vector2(590, 45), 30);
            Label(panel, "Description", "Cổng cần đủ 3 xu bí mật. Chọn vùng để quay lại.\nXu đã nhặt và tiến độ trong lượt được giữ.", new Vector2(0, 120), new Vector2(590, 75), 23);
            var available = new List<Button>();
            for (int i = 0; i < 3; i++)
            {
                int index = i; bool found = (run.SecretMask & (1 << i)) != 0;
                var button = ButtonAt(panel, Locations[i] + (found ? "  ✓" : "  →"), new Vector2(0, 40 - 69 * i), () => ReturnToSecret(index));
                button.interactable = !found && i < safeReturns.Length;
                if (button.interactable) available.Add(button);
            }
            var close = ButtonAt(panel, "Ở LẠI CỔNG", new Vector2(0, -179), Close);
            available.Add(close);
            // Keep keyboard/gamepad focus inside this dialog and skip already collected secrets.
            for (int i = 0; i < available.Count; i++)
                available[i].navigation = new Navigation {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = available[(i + available.Count - 1) % available.Count],
                    selectOnDown = available[(i + 1) % available.Count],
                    selectOnLeft = available[(i + available.Count - 1) % available.Count],
                    selectOnRight = available[(i + 1) % available.Count]
                };
            if (EventSystem.current != null) available[0].Select();
        }

        public bool ReturnToSecret(int index)
        {
            if (!IsOpen || player == null || run == null || index < 0 || index >= safeReturns.Length || (run.SecretMask & (1 << index)) != 0) return false;
            var target = player; var point = safeReturns[index];
            Close();
            bool moved = target.ReturnToCheckpoint(point);
            if (moved) run.Notify(Locations[index] + " · Đi theo vệt xu sáng.");
            return moved;
        }

        public void Close()
        {
            if (overlay != null) { overlay.SetActive(false); Destroy(overlay); overlay = null; }
            session?.EndModal(); allowOfferAt = Time.unscaledTime + 1;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousFocus != null && previousFocus.activeInHierarchy ? previousFocus : null);
        }
        private void Update()
        {
            if (IsOpen && ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))) Close();
        }
        private void OnDisable() { if (IsOpen) Close(); }
        private static RectTransform Rect(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var result = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            result.SetParent(parent, false); result.anchorMin = result.anchorMax = result.pivot = Vector2.one * .5f;
            result.anchoredPosition = at; result.sizeDelta = size; return result;
        }
        private Text Label(Transform parent, string name, string text, Vector2 at, Vector2 size, int fontSize)
        {
            var label = Rect(parent, name, at, size).gameObject.AddComponent<Text>();
            label.font = font; label.fontSize = fontSize; label.text = text; label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(1, .93f, .75f); label.raycastTarget = false; return label;
        }
        private Button ButtonAt(Transform parent, string text, Vector2 at, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(parent, "Action", at, new Vector2(570, 57));
            var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.2f, .39f, .35f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            var label = Label(rect, "Label", text, Vector2.zero, new Vector2(550, 55), 23);
            var colors = button.colors; colors.selectedColor = colors.highlightedColor = new Color(1, .78f, .36f); button.colors = colors;
            return button;
        }
    }
}
