using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Hiệu ứng con trỏ chuột và đèn soi sáng (Spotlight / Lantern Illumination)
    /// khi focus / hover vào các mục chọn menu.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuSpotlightEffect : MonoBehaviour
    {
        [Header("Màu sắc đèn soi")]
        [SerializeField] private Color ambientBacklightColor = new Color(1f, 0.86f, 0.62f, 0.16f); // Quầng sáng vàng nhạt bên trong nút
        [SerializeField] private Color frontSpotlightColor = new Color(1f, 0.94f, 0.80f, 0.055f);  // Lớp sáng mỏng, giữ rõ chữ
        [SerializeField] private Color pointerFlareColor = new Color(1f, 0.97f, 0.88f, 0.08f);     // Tâm sáng dịu, không chói trắng

        [Header("Kích thước & Chuyển động")]
        [Tooltip("Chiều rộng tối đa; ánh sáng luôn co vừa ô đang chọn.")]
        [SerializeField] private float backGlowSize = 320f;
        [SerializeField] private float frontSpotlightSize = 180f;
        [SerializeField] private float cursorFlareSize = 26f;
        [SerializeField, Min(0f)] private float glowInset = 4f;
        [SerializeField, Min(0.1f)] private float followSpeed = 8f;
        [SerializeField, Min(0.1f)] private float fadeSpeed = 5f;
        [SerializeField] private float buttonHoverScale = 1.012f;
        [SerializeField, Range(0f, 1f)] private float pointerFollowStrength = 0.15f;

        [Header("Dao động ánh sáng chậm (tùy chọn)")]
        [SerializeField] private bool enableTorchFlicker = false;
        [SerializeField, Range(0f, 0.1f)] private float flickerIntensity = 0.012f;

        // Visual containers & components
        private RectTransform canvasRect;
        private Camera eventCamera;
        private RectTransform focusClipRoot;
        private RectTransform backGlowRoot;
        private RectTransform frontGlowRoot;
        private RectTransform flareRect;
        private CanvasGroup backCanvasGroup;
        private CanvasGroup frontCanvasGroup;
        private Vector2 pointerMoveLimit;

        // Runtime procedural textures & sprites
        private Texture2D softRadialTexture;
        private Texture2D coreRadialTexture;
        private Sprite softRadialSprite;
        private Sprite coreRadialSprite;

        // Interaction state
        private readonly List<MenuButtonSpotlightTarget> targets = new List<MenuButtonSpotlightTarget>();
        private bool isHovered;
        private Vector2 targetLocalPos;
        private Vector2 currentLocalPos;
        private float currentAlpha;
        private MenuButtonSpotlightTarget currentTarget;
        private MainMenuUI menuUI;

        private void Awake()
        {
            menuUI = GetComponent<MainMenuUI>();
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                canvasRect = canvas.transform as RectTransform;
                eventCamera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            }
            if (canvasRect == null) canvasRect = transform as RectTransform;
            if (canvasRect == null)
            {
                enabled = false;
                return;
            }

            GenerateTextures();
            BuildSpotlightVisuals();
            RegisterButtons();
        }

        private void OnEnable()
        {
            currentAlpha = 0f;
            SetAlpha(0f);
        }

        private void OnDisable()
        {
            isHovered = false;
            currentTarget = null;
            currentAlpha = 0f;
            SetAlpha(0f);
            if (focusClipRoot != null) focusClipRoot.gameObject.SetActive(false);
            foreach (var target in targets)
            {
                if (target != null) target.ResetVisuals();
            }
        }

        private void OnDestroy()
        {
            if (focusClipRoot != null) Destroy(focusClipRoot.gameObject);
            if (softRadialSprite != null) Destroy(softRadialSprite);
            if (coreRadialSprite != null) Destroy(coreRadialSprite);
            if (softRadialTexture != null) Destroy(softRadialTexture);
            if (coreRadialTexture != null) Destroy(coreRadialTexture);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool hasPointer = TryGetCurrentPointerPosition(out Vector2 screenPos);

            Transform activeModal = menuUI != null ? menuUI.ActiveDialogTransform : null;

            // 1. Kiểm tra phát hiện hover trực tiếp từ con trỏ chuột
            MenuButtonSpotlightTarget hoveredTarget = null;
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (hasPointer && CanSpotlightTarget(target, activeModal))
                {
                    if (RectTransformUtility.RectangleContainsScreenPoint(target.TargetRect, screenPos, eventCamera))
                    {
                        hoveredTarget = target;
                        break;
                    }
                }
            }

            bool pointerIsOverButton = hoveredTarget != null;

            // 2. Kiểm tra nếu đang focus bằng bàn phím / gamepad
            if (hoveredTarget == null && EventSystem.current != null)
            {
                var selectedGo = EventSystem.current.currentSelectedGameObject;
                if (selectedGo != null)
                {
                    for (int i = 0; i < targets.Count; i++)
                    {
                        if (CanSpotlightTarget(targets[i], activeModal) && targets[i].gameObject == selectedGo)
                        {
                            hoveredTarget = targets[i];
                            break;
                        }
                    }
                }
            }

            // 3. Cập nhật mục tiêu hiện tại
            if (hoveredTarget != null)
            {
                if (currentTarget != hoveredTarget)
                {
                    currentTarget?.SetFocused(false);
                    currentTarget = hoveredTarget;
                    currentTarget.SetFocused(true);
                    BindLightToButton(currentTarget);
                }
                isHovered = true;

                // Tất cả vị trí/kích thước tính trong ô đang chọn, không tính trên canvas.
                UpdateLightBounds(currentTarget.TargetRect);
                targetLocalPos = Vector2.zero;
                if (pointerIsOverButton && RectTransformUtility.ScreenPointToLocalPointInRectangle(focusClipRoot, screenPos, eventCamera, out Vector2 localPt))
                {
                    Vector2 delta = localPt * Mathf.Clamp01(pointerFollowStrength);
                    delta.x = Mathf.Clamp(delta.x, -pointerMoveLimit.x, pointerMoveLimit.x);
                    delta.y = Mathf.Clamp(delta.y, -pointerMoveLimit.y, pointerMoveLimit.y);
                    targetLocalPos = delta;
                }

                if (currentAlpha <= 0.001f)
                {
                    currentLocalPos = targetLocalPos;
                    if (backGlowRoot != null) backGlowRoot.anchoredPosition = currentLocalPos;
                    if (frontGlowRoot != null) frontGlowRoot.anchoredPosition = currentLocalPos;
                }
            }
            else
            {
                if (currentTarget != null)
                {
                    currentTarget.SetFocused(false);
                    currentTarget = null;
                }
                isHovered = false;
            }

            // 4. Di chuyển mượt mà bám theo con trỏ
            float moveBlend = 1f - Mathf.Exp(-Mathf.Max(0.1f, followSpeed) * dt);
            currentLocalPos = Vector2.Lerp(currentLocalPos, targetLocalPos, moveBlend);
            currentLocalPos.x = Mathf.Clamp(currentLocalPos.x, -pointerMoveLimit.x, pointerMoveLimit.x);
            currentLocalPos.y = Mathf.Clamp(currentLocalPos.y, -pointerMoveLimit.y, pointerMoveLimit.y);
            if (backGlowRoot != null) backGlowRoot.anchoredPosition = currentLocalPos;
            if (frontGlowRoot != null) frontGlowRoot.anchoredPosition = currentLocalPos;

            // 5. Điều chỉnh độ sáng đèn soi (Fade in / out)
            float targetAlpha = isHovered ? 1f : 0f;
            float fadeBlend = 1f - Mathf.Exp(-Mathf.Max(0.1f, fadeSpeed) * dt);
            currentAlpha = Mathf.Lerp(currentAlpha, targetAlpha, fadeBlend);
            if (Mathf.Abs(currentAlpha - targetAlpha) < 0.001f) currentAlpha = targetAlpha;

            // 6. Dao động rất chậm; nhân với alpha để không lóe sáng khi fade.
            float lightMultiplier = 1f;
            if (enableTorchFlicker)
            {
                float t = Time.unscaledTime;
                float breathing = Mathf.Sin(t * 0.9f) * 0.5f + 0.5f;
                lightMultiplier = 1f - breathing * Mathf.Clamp01(flickerIntensity);
            }

            float finalAlpha = Mathf.Clamp01(currentAlpha * lightMultiplier);
            SetAlpha(finalAlpha);
            if (!isHovered && currentAlpha == 0f && focusClipRoot != null)
                focusClipRoot.gameObject.SetActive(false);
        }

        private static bool CanSpotlightTarget(MenuButtonSpotlightTarget target, Transform activeModal)
        {
            return target != null && target.CanFocus && (activeModal == null || target.transform.IsChildOf(activeModal));
        }

        private void SetAlpha(float alpha)
        {
            if (backCanvasGroup != null) backCanvasGroup.alpha = alpha;
            if (frontCanvasGroup != null) frontCanvasGroup.alpha = alpha;
        }

        private void BindLightToButton(MenuButtonSpotlightTarget target)
        {
            // Đổi ô là đổi luôn vùng cắt; không quét quầng sáng qua các ô khác.
            focusClipRoot.SetParent(target.TargetRect, false);
            focusClipRoot.SetAsFirstSibling(); // Trên nền nút, dưới chữ và viền.
            focusClipRoot.localScale = Vector3.one;
            focusClipRoot.localRotation = Quaternion.identity;
            currentLocalPos = targetLocalPos = Vector2.zero;
            currentAlpha = 0f;
            SetAlpha(0f);
            focusClipRoot.gameObject.SetActive(true);
        }

        private void UpdateLightBounds(RectTransform buttonRect)
        {
            Vector2 buttonSize = buttonRect.rect.size;
            float inset = Mathf.Clamp(glowInset, 0f, Mathf.Max(0f, Mathf.Min(buttonSize.x, buttonSize.y) * 0.5f));
            focusClipRoot.offsetMin = new Vector2(inset, inset);
            focusClipRoot.offsetMax = new Vector2(-inset, -inset);
            Vector2 innerSize = new Vector2(Mathf.Max(0f, buttonSize.x - inset * 2f), Mathf.Max(0f, buttonSize.y - inset * 2f));

            // Quầng dẹt theo ô chọn; thông số kích thước cũ cũng bị giới hạn trong ô.
            backGlowRoot.sizeDelta = new Vector2(Mathf.Min(Mathf.Max(0f, backGlowSize), innerSize.x * 0.9f), innerSize.y * 0.9f);
            frontGlowRoot.sizeDelta = new Vector2(Mathf.Min(Mathf.Max(0f, frontSpotlightSize), innerSize.x * 0.7f), innerSize.y * 0.75f);
            float flareSize = Mathf.Min(Mathf.Max(0f, cursorFlareSize), Mathf.Min(innerSize.x, innerSize.y) * 0.5f);
            flareRect.sizeDelta = new Vector2(flareSize, flareSize);

            Vector2 largestLayer = new Vector2(
                Mathf.Max(backGlowRoot.sizeDelta.x, Mathf.Max(frontGlowRoot.sizeDelta.x, flareSize)),
                Mathf.Max(backGlowRoot.sizeDelta.y, Mathf.Max(frontGlowRoot.sizeDelta.y, flareSize)));
            pointerMoveLimit = new Vector2(Mathf.Max(0f, (innerSize.x - largestLayer.x) * 0.5f), Mathf.Max(0f, (innerSize.y - largestLayer.y) * 0.5f));
        }

        private bool TryGetCurrentPointerPosition(out Vector2 screenPosition)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                screenPosition = Mouse.current.position.ReadValue();
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (UnityEngine.Input.mousePresent)
            {
                screenPosition = UnityEngine.Input.mousePosition;
                return true;
            }
#endif
            screenPosition = Vector2.zero;
            return false;
        }

        private void RegisterButtons()
        {
            targets.Clear();
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons)
            {
                // Bỏ qua các nút tiện ích như nút âm lượng (VolumeButton), chỉ áp dụng cho danh sách menu chọn
                if (btn.GetComponent<MenuVolumeToggle>() != null || btn.gameObject.name == "VolumeButton")
                {
                    var strayTarget = btn.GetComponent<MenuButtonSpotlightTarget>();
                    if (strayTarget != null) Destroy(strayTarget);
                    continue;
                }

                var target = btn.GetComponent<MenuButtonSpotlightTarget>();
                if (target == null) target = btn.gameObject.AddComponent<MenuButtonSpotlightTarget>();
                target.Initialize(buttonHoverScale);
                targets.Add(target);
            }
        }

        private void BuildSpotlightVisuals()
        {
            var oldBack = canvasRect.Find("MenuSpotlight_BackGlow");
            if (oldBack != null) DestroyImmediate(oldBack.gameObject);
            var oldFront = canvasRect.Find("MenuSpotlight_FrontOverlay");
            if (oldFront != null) DestroyImmediate(oldFront.gameObject);
            var oldContainer = canvasRect.Find("MenuSpotlightContainer");
            if (oldContainer != null) DestroyImmediate(oldContainer.gameObject);

            // Vùng cắt sẽ được gắn trực tiếp vào ô chọn. Không có lớp sáng ngoài ô.
            var clipGo = new GameObject("MenuSpotlightContainer", typeof(RectTransform), typeof(RectMask2D), typeof(LayoutElement));
            clipGo.transform.SetParent(canvasRect, false);
            focusClipRoot = (RectTransform)clipGo.transform;
            focusClipRoot.anchorMin = Vector2.zero;
            focusClipRoot.anchorMax = Vector2.one;
            focusClipRoot.pivot = new Vector2(0.5f, 0.5f);
            clipGo.GetComponent<LayoutElement>().ignoreLayout = true;
            clipGo.SetActive(false);

            // 1. Quầng vàng mềm bên trong ô, nằm trên ảnh nền của nút.
            var backGo = new GameObject("MenuSpotlight_BackGlow", typeof(RectTransform), typeof(CanvasGroup));
            backGo.transform.SetParent(focusClipRoot, false);
            backGlowRoot = (RectTransform)backGo.transform;
            backGlowRoot.anchorMin = backGlowRoot.anchorMax = new Vector2(0.5f, 0.5f);
            backGlowRoot.pivot = new Vector2(0.5f, 0.5f);
            backGlowRoot.sizeDelta = Vector2.zero;

            backCanvasGroup = backGo.GetComponent<CanvasGroup>();
            backCanvasGroup.alpha = 0f;
            backCanvasGroup.interactable = false;
            backCanvasGroup.blocksRaycasts = false;

            var backImageGo = new GameObject("Image", typeof(RectTransform), typeof(Image));
            backImageGo.transform.SetParent(backGlowRoot, false);
            var backImgRect = (RectTransform)backImageGo.transform;
            backImgRect.anchorMin = Vector2.zero; backImgRect.anchorMax = Vector2.one;
            backImgRect.offsetMin = backImgRect.offsetMax = Vector2.zero;
            var backImg = backImageGo.GetComponent<Image>();
            backImg.sprite = softRadialSprite;
            backImg.color = ambientBacklightColor;
            backImg.raycastTarget = false;
            backImg.maskable = true;

            // 2. Tầng đèn soi phủ trên bề mặt nút + Con trỏ chuột (Front Spotlight & Pointer Flare)
            var frontGo = new GameObject("MenuSpotlight_FrontOverlay", typeof(RectTransform), typeof(CanvasGroup));
            frontGo.transform.SetParent(focusClipRoot, false);
            frontGlowRoot = (RectTransform)frontGo.transform;
            frontGlowRoot.anchorMin = frontGlowRoot.anchorMax = new Vector2(0.5f, 0.5f);
            frontGlowRoot.pivot = new Vector2(0.5f, 0.5f);
            frontGlowRoot.sizeDelta = Vector2.zero;

            frontCanvasGroup = frontGo.GetComponent<CanvasGroup>();
            frontCanvasGroup.alpha = 0f;
            frontCanvasGroup.interactable = false;
            frontCanvasGroup.blocksRaycasts = false;

            // Ánh đèn soi phủ trên mặt nút
            var frontImgGo = new GameObject("SpotlightCover", typeof(RectTransform), typeof(Image));
            frontImgGo.transform.SetParent(frontGlowRoot, false);
            var frontImgRect = (RectTransform)frontImgGo.transform;
            frontImgRect.anchorMin = Vector2.zero; frontImgRect.anchorMax = Vector2.one;
            frontImgRect.offsetMin = frontImgRect.offsetMax = Vector2.zero;
            var frontImg = frontImgGo.GetComponent<Image>();
            frontImg.sprite = coreRadialSprite;
            frontImg.color = frontSpotlightColor;
            frontImg.raycastTarget = false;
            frontImg.maskable = true;

            // Đốm sáng tâm con trỏ chuột
            var flareGo = new GameObject("PointerFlare", typeof(RectTransform), typeof(Image));
            flareGo.transform.SetParent(frontGlowRoot, false);
            flareRect = (RectTransform)flareGo.transform;
            flareRect.anchorMin = flareRect.anchorMax = new Vector2(0.5f, 0.5f);
            flareRect.sizeDelta = Vector2.zero;
            flareRect.anchoredPosition = Vector2.zero;
            var flareImg = flareGo.GetComponent<Image>();
            flareImg.sprite = coreRadialSprite;
            flareImg.color = pointerFlareColor;
            flareImg.raycastTarget = false;
            flareImg.maskable = true;

            // Hai lớp cùng nằm trong vùng cắt của ô và dưới chữ.
            frontGlowRoot.SetAsLastSibling();
        }

        private void GenerateTextures()
        {
            // Texture quầng sáng rộng mềm mại (Soft Radial Gradient)
            const int size = 256;
            softRadialTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Spotlight_SoftRadial"
            };

            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist >= 1f)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else
                    {
                        float t = 1f - dist;
                        float alpha = t * t * (3f - 2f * t);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
            }
            softRadialTexture.SetPixels(pixels);
            softRadialTexture.Apply();
            softRadialSprite = Sprite.Create(softRadialTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));

            // Texture tâm sáng tập trung (Core Focus Gradient)
            coreRadialTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Spotlight_CoreRadial"
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist >= 1f)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else
                    {
                        // Taper về alpha 0 ở mép, tránh viền tròn bị cắt đột ngột.
                        float t = 1f - dist;
                        float edgeFade = t * t * (3f - 2f * t);
                        float alpha = Mathf.Exp(-dist * dist * 2.4f) * edgeFade;
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
            }
            coreRadialTexture.SetPixels(pixels);
            coreRadialTexture.Apply();
            coreRadialSprite = Sprite.Create(coreRadialTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }

    /// <summary>
    /// Component hỗ trợ gắn trên từng nút menu để nhận biết tương tác chuột/bàn phím
    /// và tạo hiệu ứng phản ứng ánh sáng (surface glow, text brightness, edge shine).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuButtonSpotlightTarget : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Button button;
        private Text labelText;
        private Image goldEdgeImage;
        private RectTransform goldEdgeRect;

        // Lưu trữ trạng thái ban đầu
        private Vector3 initialScale;
        private Color initialLabelColor;
        private Color initialEdgeColor;
        private Vector2 initialEdgeSize;

        private float targetScale = 1f;
        private float currentScale = 1f;
        private float hoverScaleMultiplier = 1.012f;
        private bool isFocused;

        public RectTransform TargetRect => rectTransform != null ? rectTransform : (rectTransform = transform as RectTransform);
        public bool CanFocus => isActiveAndEnabled && button != null && button.isActiveAndEnabled && button.IsInteractable();

        public void Initialize(float scaleMultiplier)
        {
            hoverScaleMultiplier = scaleMultiplier;
            rectTransform = transform as RectTransform;

            initialScale = rectTransform != null ? rectTransform.localScale : Vector3.one;
            currentScale = targetScale = 1f;

            button = GetComponent<Button>();
            labelText = GetComponentInChildren<Text>(true);
            if (labelText != null) initialLabelColor = labelText.color;

            var goldEdge = transform.Find("GoldEdge");
            if (goldEdge != null)
            {
                goldEdgeRect = goldEdge as RectTransform;
                goldEdgeImage = goldEdge.GetComponent<Image>();
                if (goldEdgeImage != null) initialEdgeColor = goldEdgeImage.color;
                if (goldEdgeRect != null) initialEdgeSize = goldEdgeRect.sizeDelta;
            }
        }

        public void SetFocused(bool focused)
        {
            isFocused = focused;
            targetScale = focused ? hoverScaleMultiplier : 1f;
        }

        internal void ResetVisuals()
        {
            isFocused = false;
            currentScale = targetScale = 1f;
            if (rectTransform != null) rectTransform.localScale = initialScale;
            if (labelText != null) labelText.color = initialLabelColor;
            if (goldEdgeImage != null) goldEdgeImage.color = initialEdgeColor;
            if (goldEdgeRect != null) goldEdgeRect.sizeDelta = initialEdgeSize;
        }

        private void OnDisable()
        {
            ResetVisuals();
        }

        private void Update()
        {
            if (rectTransform == null) return;

            float dt = Time.unscaledDeltaTime;
            float blend = 1f - Mathf.Exp(-8f * dt);
            currentScale = Mathf.Lerp(currentScale, targetScale, blend);
            rectTransform.localScale = initialScale * currentScale;

            if (isFocused)
            {
                // Chữ và viền chỉ sáng thêm nhẹ, giữ màu và độ trong suốt ban đầu.
                if (labelText != null)
                {
                    Color targetColor = Color.Lerp(initialLabelColor, new Color(1f, 0.98f, 0.90f, initialLabelColor.a), 0.2f);
                    labelText.color = Color.Lerp(labelText.color, targetColor, blend);
                }
                if (goldEdgeImage != null)
                {
                    Color targetEdgeColor = Color.Lerp(initialEdgeColor, new Color(1f, 0.90f, 0.66f, initialEdgeColor.a), 0.22f);
                    goldEdgeImage.color = Color.Lerp(goldEdgeImage.color, targetEdgeColor, blend);
                }
                if (goldEdgeRect != null)
                {
                    Vector2 targetEdgeSize = new Vector2(initialEdgeSize.x * 1.12f, initialEdgeSize.y);
                    goldEdgeRect.sizeDelta = Vector2.Lerp(goldEdgeRect.sizeDelta, targetEdgeSize, blend);
                }
            }
            else
            {
                if (labelText != null)
                {
                    labelText.color = Color.Lerp(labelText.color, initialLabelColor, blend);
                }
                if (goldEdgeImage != null)
                {
                    goldEdgeImage.color = Color.Lerp(goldEdgeImage.color, initialEdgeColor, blend);
                }
                if (goldEdgeRect != null)
                {
                    goldEdgeRect.sizeDelta = Vector2.Lerp(goldEdgeRect.sizeDelta, initialEdgeSize, blend);
                }
            }
        }
    }
}
