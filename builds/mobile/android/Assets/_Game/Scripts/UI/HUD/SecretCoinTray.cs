using NordicPlatformer.Items;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    [DefaultExecutionOrder(150)]
    public sealed class SecretCoinTray : MonoBehaviour
    {
        private const float FlightTime = .46f;
        private const float IconSize = 46;
        private const float HoldUntil = 4.55f;

        private sealed class Slot
        {
            public RectTransform plate;
            public Image medal;
            public SecretCoinSocket glint;
            public Vector3 world;
            public Vector2 takeoff;
            public float pickedAt, diameter, takeoffSize;
            public bool pending, inFlight, filled;
        }
        private readonly Slot[] slots = new Slot[3];
        private RectTransform surface, currency;
        private CanvasGroup group;
        private Camera worldCamera, uiCamera;
        private float showAt, lastPickup;

        public static SecretCoinTray Create(HUDController hud)
        {
            var root = new GameObject("Secret Coin Tray", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)root.transform;
            rect.SetParent(hud.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            // Pause and result dialogs retain their normal drawing priority.
            if (hud.CoinIcon != null) rect.SetSiblingIndex(hud.CoinIcon.transform.GetSiblingIndex() + 1);
            var tray = root.AddComponent<SecretCoinTray>();
            tray.surface = rect;
            tray.currency = hud.CoinIcon != null ? hud.CoinIcon.rectTransform : null;
            var canvas = hud.GetComponentInParent<Canvas>().rootCanvas;
            tray.uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            tray.group = root.GetComponent<CanvasGroup>();
            tray.group.blocksRaycasts = tray.group.interactable = false;
            for (int i = 0; i < tray.slots.Length; i++)
            {
                var plate = Make<SecretCoinSocket>(rect, "Hex " + (i + 1), 62).rectTransform;
                plate.SetAsFirstSibling();
                var medal = Make<Image>(rect, "Secret Medal " + (i + 1), IconSize);
                medal.preserveAspect = true;
                medal.enabled = false;
                var glint = Make<SecretCoinSocket>(rect, "Rim Glint " + (i + 1), 32);
                glint.glint = true;
                glint.enabled = false;
                tray.slots[i] = new Slot { plate = plate, medal = medal, glint = glint };
            }
            root.SetActive(false);
            return tray;
        }

        private static T Make<T>(RectTransform parent, string name, float size) where T : Graphic
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = Vector2.one * size;
            var graphic = obj.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        public void Collect(int count, Vector3 world, Sprite sprite, float diameter)
        {
            if (count < 1 || count > slots.Length || sprite == null) return;
            if (!gameObject.activeSelf)
            {
                showAt = Time.time + SecretCoinVisual.FlightStart - .15f;
                group.alpha = 0;
                gameObject.SetActive(true);
            }
            lastPickup = Time.time;
            for (int i = 0; i < count; i++)
            {
                var slot = slots[i];
                slot.medal.sprite = sprite;
                if (i < count - 1)
                {
                    // Covers a HUD enabled after an earlier pickup.
                    if (!slot.pending) slot.filled = true;
                    continue;
                }
                slot.pickedAt = lastPickup;
                slot.world = world;
                slot.diameter = diameter;
                slot.pending = true;
                slot.inFlight = slot.filled = false;
            }
        }

        private void LateUpdate()
        {
            float now = Time.time;
            float fade = 1 - Mathf.SmoothStep(0, 1, (now - lastPickup - HoldUntil) / .50f);
            group.alpha = Mathf.SmoothStep(0, 1, (now - showAt) / .15f) * fade;
            if (fade <= 0) { gameObject.SetActive(false); return; }
            Vector2 start = currency != null
                ? (Vector2)surface.InverseTransformPoint(currency.TransformPoint(currency.rect.min))
                : new Vector2(surface.rect.xMin + 48, surface.rect.yMax - 96);
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                Vector2 target = start + new Vector2(32 + 66 * i, -40);
                slot.plate.anchoredPosition = target;
                float age = now - slot.pickedAt - SecretCoinVisual.FlightStart;
                if (slot.pending && age >= 0)
                {
                    if (!slot.inFlight) BeginFlight(slot, target);
                    float t = Mathf.Clamp01(age / FlightTime);
                    float ease = t*t*(3-2*t);
                    Vector2 bend = Vector2.up * (Mathf.Min(125, .24f*Vector2.Distance(slot.takeoff,target)) * 4*t*(1-t));
                    slot.medal.rectTransform.anchoredPosition = Vector2.Lerp(slot.takeoff, target, ease) + bend;
                    slot.medal.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(slot.takeoffSize, IconSize, ease);
                    slot.medal.enabled = true;
                    if (t >= 1) { slot.pending = false; slot.filled = true; }
                }
                if (!slot.filled) { slot.glint.enabled = false; continue; }
                slot.medal.enabled = true;
                slot.medal.rectTransform.anchoredPosition = target;
                slot.medal.rectTransform.sizeDelta = Vector2.one * IconSize;
                float landed = age - FlightTime;
                float blink = Mathf.Repeat(Mathf.Max(0,landed), .84f) / .30f;
                slot.glint.enabled = landed >= 0 && landed < 3 && blink < 1;
                if (slot.glint.enabled)
                {
                    float strength = Mathf.Sin(blink * Mathf.PI);
                    slot.glint.rectTransform.anchoredPosition = target + new Vector2(13, 15);
                    slot.glint.rectTransform.localScale = Vector3.one * (.45f + .75f * strength);
                    slot.glint.canvasRenderer.SetAlpha(strength);
                }
            }
        }

        private void BeginFlight(Slot slot, Vector2 target)
        {
            slot.inFlight = true;
            if (worldCamera == null) worldCamera = Camera.main;
            slot.takeoff = target;
            slot.takeoffSize = IconSize;
            if (worldCamera == null) return;
            float diameter = slot.diameter * SecretCoinVisual.RevealScale;
            Vector3 center = worldCamera.WorldToScreenPoint(slot.world);
            Vector3 edge = worldCamera.WorldToScreenPoint(slot.world + worldCamera.transform.up * diameter);
            if (center.z <= 0) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(surface, center, uiCamera, out slot.takeoff);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(surface, edge, uiCamera, out var end);
            slot.takeoffSize = Vector2.Distance(slot.takeoff, end);
        }
    }
}
