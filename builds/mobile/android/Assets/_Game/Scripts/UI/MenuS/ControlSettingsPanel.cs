using System;
using System.Collections.Generic;
using NordicPlatformer.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    public sealed class ControlSettingsPanel : MonoBehaviour
    {
        private static readonly Color Gold = new Color(.98f, .79f, .45f);
        private static readonly Color Ink = new Color(.035f, .075f, .09f);
        private static readonly Color Wood = new Color(.26f, .17f, .11f);
        private static readonly (string label, string action, string part)[] Rows =
        {
            ("Đi trái", "Move", "Negative"),
            ("Đi phải", "Move", "Positive"),
            ("Leo lên", "Climb", "Positive"),
            ("Leo xuống", "Climb", "Negative"),
            ("Nhảy", "Jump", ""),
            ("Đánh", "Attack", ""),
            ("Đập", "Dive", ""),
            ("Giữ để bám / kéo", "Grab", "")
        };
        private static readonly string[] Devices = { "<Keyboard>", "<Keyboard>", "<Mouse>", "<Gamepad>" };

        private readonly List<(InputAction action, int index, Button button)> fields = new();
        private InputActionAsset actions;
        private InputActionRebindingExtensions.RebindingOperation capture;
        private EventSystem eventSystem;
        private GameObject returnFocus;
        private Action onClose;
        private Text status;
        private bool sendNavigationEvents;
        private int closedFrame = -1;
        private int captureFinishedFrame = -1;

        public bool IsOpen => gameObject.activeInHierarchy;
        public bool HandlesCancel => IsOpen || closedFrame == Time.frameCount;

        public static ControlSettingsPanel Create(Canvas canvas, Font font, InputActionAsset source)
        {
            var root = Rect("ControlSettings", canvas.transform, Vector2.zero, Vector2.one);
            root.gameObject.SetActive(false);
            root.gameObject.AddComponent<Image>().color = new Color(.015f, .03f, .04f, .96f);
            var panel = root.gameObject.AddComponent<ControlSettingsPanel>();
            var card = Rect("Card", root, new Vector2(.11f, .06f), new Vector2(.89f, .94f));
            card.gameObject.AddComponent<Image>().color = Ink;
            panel.actions = Instantiate(source);
            panel.Build(card, font);
            ChristmasTrimmings.DecoratePanel(root);
            return panel;
        }

        public void Open(Action closed)
        {
            if (IsOpen) return;
            eventSystem = EventSystem.current;
            returnFocus = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            onClose = closed;
            InputBindingPreferences.Load(actions);
            RefreshLabels();
            status.text = "Chọn một ô để đổi phím hoặc nút.";
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            fields[0].button.Select();
        }

        private void Build(RectTransform card, Font font)
        {
            Label(card, font, "ĐIỀU KHIỂN", 37, .04f, .86f, .96f, .98f, TextAnchor.MiddleLeft);
            float[] columns = { .04f, .28f, .45f, .62f, .79f, .96f };
            string[] headers = { "THAO TÁC", "PHÍM 1", "PHÍM 2", "CHUỘT", "TAY CẦM" };
            for (int i = 0; i < headers.Length; i++)
                Label(card, font, headers[i], 23, columns[i], .795f, columns[i + 1], .855f,
                    i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);

            var navigation = new List<Button>[Rows.Length + 1];
            for (int i = 0; i < Rows.Length; i++)
            {
                var row = Rows[i];
                float top = .787f - i * .075f;
                float bottom = top - .067f;
                Label(card, font, row.label, 26, columns[0], bottom, columns[1], top, TextAnchor.MiddleLeft);
                var buttons = navigation[i] = new List<Button>();
                for (int column = 0; column < Devices.Length; column++)
                {
                    string device = Devices[column];
                    int slot = column == 1 ? 1 : 0;
                    float left = columns[column + 1] + .004f;
                    float right = columns[column + 2] - .004f;
                    bool axis = !string.IsNullOrEmpty(row.part);
                    if ((column == 1 && !axis && row.action != "Grab" && row.action != "Attack") ||
                        (device == "<Mouse>" && row.action != "Attack" && row.action != "Dive") || (device == "<Gamepad>" && axis))
                    {
                        string hint = device == "<Gamepad>" && axis ? "Stick trái" : "—";
                        Label(card, font, hint, 23, left, bottom, right, top, TextAnchor.MiddleCenter);
                        continue;
                    }
                    Button field = MakeButton(card, font, "…", left, bottom, right, top);
                    buttons.Add(field);
                    BindField(row.action, row.part, device, slot, field);
                }
            }

            status = Label(card, font, "", 23, .04f, .112f, .96f, .186f, TextAnchor.MiddleLeft);
            Button reset = MakeButton(card, font, "KHÔI PHỤC MẶC ĐỊNH", .04f, .03f, .39f, .105f);
            Button back = MakeButton(card, font, "TRỞ VỀ", .76f, .03f, .96f, .105f);
            reset.onClick.AddListener(ResetBindings);
            back.onClick.AddListener(Close);
            navigation[Rows.Length] = new List<Button> { reset, back };
            for (int row = 0; row < navigation.Length; row++)
            {
                var items = navigation[row];
                var above = navigation[(row + navigation.Length - 1) % navigation.Length];
                var below = navigation[(row + 1) % navigation.Length];
                for (int col = 0; col < items.Count; col++)
                    items[col].navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        selectOnLeft = items[(col + items.Count - 1) % items.Count],
                        selectOnRight = items[(col + 1) % items.Count],
                        selectOnUp = above[Mathf.Min(col, above.Count - 1)],
                        selectOnDown = below[Mathf.Min(col, below.Count - 1)]
                    };
            }
        }

        private void BindField(string actionName, string part, string device, int slot, Button button)
        {
            var action = actions.FindAction("Gameplay/" + actionName, true);
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (!binding.path.StartsWith(device, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(binding.name ?? string.Empty, part, StringComparison.OrdinalIgnoreCase)) continue;
                if (slot-- != 0) continue;
                int index = i;
                fields.Add((action, index, button));
                button.onClick.AddListener(() => BeginCapture(action, index, device));
                return;
            }
            button.interactable = false;
        }

        private void Update()
        {
            if (capture != null || captureFinishedFrame == Time.frameCount) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true) Close();
        }

        public void Close()
        {
            if (!IsOpen) return;
            closedFrame = Time.frameCount;
            gameObject.SetActive(false);
            if (returnFocus != null && returnFocus.activeInHierarchy)
                eventSystem?.SetSelectedGameObject(returnFocus);
            onClose?.Invoke();
            onClose = null;
        }

        private void BeginCapture(InputAction action, int index, string device)
        {
            if (capture != null) return;
            if (eventSystem != null)
            {
                sendNavigationEvents = eventSystem.sendNavigationEvents;
                eventSystem.sendNavigationEvents = false;
            }
            status.text = device == "<Gamepad>"
                ? "Bấm nút tay cầm mới. Esc để hủy, hoặc chờ 8 giây."
                : "Bấm phím hoặc nút mới. Esc để hủy.";
            string result = "Đã lưu điều khiển.";
            capture = action.PerformInteractiveRebinding(index)
                .WithExpectedControlType("Button")
                .WithControlsHavingToMatchPath(device)
                .WithCancelingThrough("<Keyboard>/escape")
                .WithTimeout(8)
                .OnApplyBinding((operation, path) =>
                {
                    if (HasConflict(action, index, path))
                    {
                        result = "Phím hoặc nút này đã được dùng. Hãy chọn nút khác.";
                        return;
                    }
                    action.ApplyBindingOverride(index, path);
                    InputBindingPreferences.Save(actions);
                })
                .OnComplete(operation => FinishCapture(result))
                .OnCancel(operation => FinishCapture("Đã hủy đổi phím."));
            capture.Start();
        }

        private bool HasConflict(InputAction selected, int index, string path)
        {
            foreach (var action in actions.FindActionMap("Gameplay", true).actions)
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (action == selected && i == index) continue;
                    string used = action.bindings[i].effectivePath;
                    if (string.Equals(used, path, StringComparison.OrdinalIgnoreCase)) return true;
                    if ((IsShift(used) && path.Equals("<Keyboard>/shift", StringComparison.OrdinalIgnoreCase)) ||
                        (IsShift(path) && used.Equals("<Keyboard>/shift", StringComparison.OrdinalIgnoreCase))) return true;
                }
            return false;
        }

        private static bool IsShift(string path) =>
            path.Equals("<Keyboard>/leftShift", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("<Keyboard>/rightShift", StringComparison.OrdinalIgnoreCase);

        private void FinishCapture(string message)
        {
            capture.Dispose();
            capture = null;
            captureFinishedFrame = Time.frameCount;
            if (eventSystem != null) eventSystem.sendNavigationEvents = sendNavigationEvents;
            RefreshLabels();
            status.text = message;
        }

        private void ResetBindings()
        {
            if (capture != null) return;
            actions.RemoveAllBindingOverrides();
            InputBindingPreferences.Save(actions);
            RefreshLabels();
            status.text = "Đã khôi phục sơ đồ mặc định.";
        }

        private void RefreshLabels()
        {
            foreach (var field in fields)
                field.button.GetComponentInChildren<Text>().text = field.action.GetBindingDisplayString(field.index);
        }

        private void OnDisable()
        {
            capture?.Cancel();
        }

        private void OnDestroy()
        {
            if (actions != null) Destroy(actions);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Text Label(Transform parent, Font font, string value, int size, float left,
            float bottom, float right, float top, TextAnchor alignment)
        {
            var rect = Rect("Label", parent, new Vector2(left, bottom), new Vector2(right, top));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
            text.alignment = alignment;
            text.color = Gold;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        private static Button MakeButton(Transform parent, Font font, string value, float left,
            float bottom, float right, float top)
        {
            var rect = Rect(value, parent, new Vector2(left, bottom), new Vector2(right, top));
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = new ColorBlock
            {
                normalColor = Wood,
                highlightedColor = new Color(.47f, .31f, .15f),
                selectedColor = new Color(.47f, .31f, .15f),
                pressedColor = new Color(.17f, .11f, .08f),
                disabledColor = Ink,
                colorMultiplier = 1,
                fadeDuration = .08f
            };
            Label(rect, font, value, 23, .04f, .03f, .96f, .97f, TextAnchor.MiddleCenter);
            return button;
        }
    }
}
