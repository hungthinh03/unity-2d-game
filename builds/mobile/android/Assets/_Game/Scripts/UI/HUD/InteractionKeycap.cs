using System;
using System.Collections.Generic;
using TMPro;
using NordicPlatformer.Core;
using NordicPlatformer.Input;
using NordicPlatformer.World;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Map1;
using NordicPlatformer.World.Mechanisms;
using NordicPlatformer.World.Midgard;
using NordicPlatformer.World.Puzzles;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    [DefaultExecutionOrder(200)]
    public sealed class InteractionKeycap : MonoBehaviour
    {
        private sealed class Target
        {
            public MonoBehaviour Source;
            public Collider2D Shape;
            public SpriteRenderer[] Art;
            public float Range;
            public string Caption;
            public bool Grab;
            public bool UseCenter;
            public Transform Position;
            public Func<bool> Available;
        }

        private static readonly Color Gold = new Color(1f, .83f, .49f);
        private static readonly Color Ink = new Color(.13f, .09f, .06f, .96f);
        private readonly List<Target> targets = new();
        private readonly List<Map1Hint> lessons = new();
        private GameSession session;
        private PlayerInputReader input;
        private Camera view;
        private Canvas canvas;
        private RectTransform canvasRect;
        private RectTransform position;
        private RectTransform badge;
        private RectTransform keyFace;
        private RectTransform secondFace;
        private TMP_Text key;
        private TMP_Text secondKey;
        private TMP_Text caption;
        private Target previous;
        private int bindingVersion = -1;
        private bool wasGamepad;
        private bool wasLeft;

        public static void Create(Canvas owner, GameSession session, TMP_FontAsset font, Material material)
        {
            if (owner == null || font == null) return;
            var root = new GameObject("WorldInteractionHints", typeof(RectTransform));
            root.transform.SetParent(owner.transform, false);
            root.transform.SetAsFirstSibling();
            var hints = root.AddComponent<InteractionKeycap>();
            hints.session = session;
            hints.input = session.Input;
            hints.canvas = owner.rootCanvas;
            hints.canvasRect = (RectTransform)hints.canvas.transform;
            hints.position = (RectTransform)root.transform;
            hints.position.anchorMin = hints.position.anchorMax = hints.position.pivot = Vector2.one * .5f;
            hints.position.sizeDelta = Vector2.zero;
            hints.Build(font, material);
            hints.FindTargets();
        }

        private void FindTargets()
        {
            foreach (var root in session.gameObject.scene.GetRootGameObjects())
            {
                lessons.AddRange(root.GetComponentsInChildren<Map1Hint>(true));
                foreach (var cart in root.GetComponentsInChildren<MidgardRailCart>(true))
                {
                    Add(cart, "Kéo xe", 1.25f, true, () => !cart.Activated);
                    if (cart.plate != null)
                        Add(cart, "Đưa xe lên", 1.45f, false, () => !cart.Activated, cart.plate, plate: true);
                }
                foreach (var valve in root.GetComponentsInChildren<WaterValveBridge2D>(true))
                    Add(valve, "Mở van", valve.InteractionRadius, true, () => !valve.IsActivated, useCenter: true);
                foreach (var stone in root.GetComponentsInChildren<RuneSeal2D>(true))
                    Add(stone, "Chạm đá rune", 1.6f, false, () => !stone.IsActivated, stone.Visual);
                foreach (var stone in root.GetComponentsInChildren<Checkpoint>(true))
                    Add(stone, "Chạm để lưu", 1.6f, false, () => !stone.Activated, stone.Activation?.Dormant);
                foreach (var goal in root.GetComponentsInChildren<LevelGoal>(true))
                    Add(goal, "Tiến đến cột", 2.4f, false, art: goal.Activation?.Dormant);
                foreach (var pressure in root.GetComponentsInChildren<PressureSwitch>(true))
                    Add(pressure, "Bước lên", 1.45f, false, () => !pressure.Activated, pressure.Visual);
                foreach (var ordered in root.GetComponentsInChildren<OrderSwitch>(true))
                    Add(ordered, "Bước lên", 1.45f, false, () => !ordered.Activated, ordered.Visual);
                foreach (var weight in root.GetComponentsInChildren<CounterweightLatch2D>(true))
                    Add(weight, "Đưa xe lên", 1.45f, false, () => !weight.IsLatched);
                foreach (var fisher in root.GetComponentsInChildren<Map1Fisherman>(true))
                    Add(fisher, "Trò chuyện", fisher.radius, true, () => !fisher.HasGivenGift, fisher.visual, useCenter: true);
                foreach (var item in root.GetComponentsInChildren<MidgardInteractable>(true))
                    if (item.kind == MidgardObject.DreamEntrance)
                        Add(item, "Vào Mộng Cảnh", 1.5f, true, () => !item.Used);
            }
        }

        private void Add(MonoBehaviour source, string label, float range, bool grab,
            Func<bool> available = null, SpriteRenderer art = null, bool useCenter = false, bool plate = false)
        {
            targets.Add(new Target
            {
                Source = source,
                Position = plate ? art.transform : source.transform,
                Shape = plate ? null : source.GetComponent<Collider2D>(),
                Art = art != null ? new[] { art } : source.GetComponentsInChildren<SpriteRenderer>(true),
                Range = range,
                Caption = label,
                Grab = grab,
                UseCenter = useCenter,
                Available = available
            });
        }

        private void LateUpdate()
        {
            if (session == null || input == null || !input.GameplayEnabled || session.State != SessionState.Playing)
            {
                badge.gameObject.SetActive(false);
                return;
            }

            if (view == null) view = Camera.main;
            if (view == null)
            {
                badge.gameObject.SetActive(false);
                return;
            }

            if (TryShowLesson()) return;

            Target best = null;
            Vector3 bestPoint = default;
            float bestScore = float.PositiveInfinity;
            Vector2 player = input.transform.position;
            foreach (var target in targets)
            {
                if (target.Source == null || !target.Source.isActiveAndEnabled ||
                    target.Position == null || !target.Position.gameObject.activeInHierarchy) continue;
                // Skip distant objects before evaluating their colliders or animated art.
                if (((Vector2)target.Position.position - player).sqrMagnitude > 64) continue;
                if (target.Available != null && !target.Available()) continue;
                if (!TryPlace(target, player, out Vector3 point, out float distance)) continue;
                // Keep the current hint when two nearby objects have nearly equal priority.
                float score = distance - (target == previous ? .18f : 0f);
                if (score >= bestScore) continue;
                best = target;
                bestPoint = point;
                bestScore = score;
            }

            if (best == null)
            {
                previous = null;
                badge.gameObject.SetActive(false);
                return;
            }

            bool left = bestPoint.x < player.x;
            if (best != previous || wasLeft != left || bindingVersion != input.BindingVersion || wasGamepad != input.UsingGamepad)
            {
                SetLabel(input.InteractionKeycap(best.Grab, left), string.Empty, best.Caption);
                previous = best;
                wasLeft = left;
                bindingVersion = input.BindingVersion;
                wasGamepad = input.UsingGamepad;
            }

            PlaceBadge(bestPoint);
            badge.gameObject.SetActive(!string.IsNullOrEmpty(key.text));
        }

        private bool TryShowLesson()
        {
            float bestDistance = float.PositiveInfinity;
            Vector3 bestPoint = default;
            string text = null, primary = null, secondary = null;
            foreach (var lesson in lessons)
            {
                if (lesson == null || !lesson.isActiveAndEnabled || !lesson.IsShowing ||
                    !lesson.TryGetPrompt(input, out var point, out var label, out var first, out var second) ||
                    !InView(point)) continue;
                float distance = ((Vector2)(point - input.transform.position)).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                bestPoint = point;
                text = label;
                primary = first;
                secondary = second;
            }
            if (text == null) return false;
            previous = null;
            SetLabel(primary, secondary, text);
            PlaceBadge(bestPoint);
            badge.gameObject.SetActive(true);
            return true;
        }

        private void SetLabel(string primary, string secondary, string text)
        {
            bool pair = !string.IsNullOrEmpty(secondary);
            if (key.text == primary && secondKey.text == secondary && caption.text == text &&
                secondFace.gameObject.activeSelf == pair) return;
            key.text = primary;
            secondKey.text = secondary;
            caption.text = text;
            float width = Mathf.Clamp(key.preferredWidth + 24, 48, 160);
            float secondWidth = Mathf.Clamp(secondKey.preferredWidth + 24, 48, 160);
            keyFace.sizeDelta = new Vector2(width, 48);
            secondFace.sizeDelta = new Vector2(secondWidth, 48);
            keyFace.anchoredPosition = new Vector2(pair ? -(secondWidth + 8) / 2 : 0, 53);
            secondFace.anchoredPosition = new Vector2((width + 8) / 2, 53);
            secondFace.gameObject.SetActive(pair);
        }

        private void PlaceBadge(Vector3 point)
        {
            var canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 screen = view.WorldToScreenPoint(point);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, canvasCamera, out var local);
            Rect area = canvasRect.rect;
            float keysWidth = keyFace.rect.width + (secondFace.gameObject.activeSelf ? 8 + secondFace.rect.width : 0);
            float halfWidth = Mathf.Max(caption.rectTransform.rect.width, keysWidth) * .5f;
            local.x = Mathf.Clamp(local.x, area.xMin + halfWidth + 16, area.xMax - halfWidth - 16);
            // The upper 154 reference pixels belong to the title, objective and corner HUD.
            float top = area.yMax - 154;
            float bottom = area.yMin + 16;
            badge.anchoredPosition = new Vector2(local.x,
                local.y + 82 > top ? Mathf.Clamp(local.y - 92, bottom, top - 82) : Mathf.Max(local.y, bottom));
        }

        private bool TryPlace(Target target, Vector2 player, out Vector3 anchor, out float distance)
        {
            anchor = target.Position.position;
            var shape = target.Shape;
            if (target.UseCenter)
                distance = Vector2.Distance(player, anchor);
            else if (shape != null && shape.enabled)
                distance = Vector2.Distance(player, shape.ClosestPoint(player));
            else if (target.Art.Length == 1 && target.Art[0] != null)
                distance = Vector2.Distance(player, target.Art[0].bounds.ClosestPoint(player));
            else distance = Vector2.Distance(player, anchor);
            if (distance > target.Range + (target == previous ? .18f : 0)) return false;

            Bounds bounds = default;
            bool found = false;
            foreach (var sprite in target.Art)
            {
                if (sprite == null || sprite.sprite == null || !sprite.enabled || !sprite.gameObject.activeInHierarchy) continue;
                if (found) bounds.Encapsulate(sprite.bounds);
                else bounds = sprite.bounds;
                found = true;
            }
            if (found) anchor = new Vector3(bounds.center.x, bounds.max.y + .24f, anchor.z);
            else if (shape != null) anchor.y = shape.bounds.max.y + .28f;
            else return false;

            return InView(anchor);
        }

        private bool InView(Vector3 point)
        {
            Vector3 viewport = view.WorldToViewportPoint(point);
            return viewport.z > 0 && viewport.x >= 0 && viewport.x <= 1 &&
                viewport.y >= 0 && viewport.y <= 1;
        }

        private void Build(TMP_FontAsset font, Material material)
        {
            badge = Rect("InteractionKeycap", position, Vector2.zero, new Vector2(200, 80));
            caption = Label(Rect("Caption", badge, new Vector2(0, 14), new Vector2(200, 28)), font, material, 22);
            keyFace = BuildKey(font, material, "KeyFace", "Binding", out key);
            secondFace = BuildKey(font, material, "SecondKeyFace", "SecondBinding", out secondKey);
            secondFace.gameObject.SetActive(false);
            badge.gameObject.SetActive(false);
        }

        private RectTransform BuildKey(TMP_FontAsset font, Material material, string faceName, string labelName, out TMP_Text binding)
        {
            // Chỉnh ở đây
            const float labelSize = 60f;   // kích thước hộp chứa ký hiệu (lớn hơn khung 48 để chữ to hơn)
            const float labelY = 16f;       // > 0 là đẩy lên, < 0 là đẩy xuống
            const int labelFontSize = 60;  // cỡ chữ (trước đây 29)

            var keyRect = Rect(faceName, badge, new Vector2(0, 53), new Vector2(48, 48));
            var frame = keyRect.gameObject.AddComponent<Image>();
            frame.color = Gold;
            frame.raycastTarget = false;
            var shadow = keyRect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Ink;
            shadow.effectDistance = new Vector2(0, -4);

            var face = Rect("Inset", keyRect, Vector2.zero, Vector2.zero);
            face.anchorMin = Vector2.zero;
            face.anchorMax = Vector2.one;
            face.offsetMin = new Vector2(3, 5);
            face.offsetMax = new Vector2(-3, -3);
            var fill = face.gameObject.AddComponent<Image>();
            fill.color = Ink;
            fill.raycastTarget = false;

            // Hộp chữ cố định, đặt giữa Inset và đẩy lên theo labelY
            var label = Rect(labelName, face, new Vector2(0, labelY), new Vector2(labelSize, labelSize));
            binding = Label(label, font, material, labelFontSize);
            label.localRotation = Quaternion.Euler(0f, 0f, 180f);
            return keyRect;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 center, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
            return rect;
        }

        private static TMP_Text Label(RectTransform rect, TMP_FontAsset font, Material material, int size)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSharedMaterial = material;
            label.fontSize = size;
            label.color = new Color(.98f, .98f, .95f);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.extraPadding = true;
            label.richText = false;
            label.raycastTarget = false;
            return label;
        }
    }
}
