using NordicPlatformer.Input;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NordicPlatformer.World.Midgard
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MidgardTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public PlayerInputReader input;
        public string action;

        [Header("Độ trong suốt")]
        [Range(0f, 1f)] public float normalAlpha = 1f;
        [Range(0f, 1f)] public float pressedAlpha = 0.5f;

        [Header("Ẩn khi hoàn thành hoặc tạm dừng")]
        [Tooltip("Kéo object CompletePanel vào đây. Khi panel này bật, nút sẽ ẩn.")]
        public GameObject completePanel;
        [Tooltip("Kéo object PausePanel vào đây. Khi panel này bật, nút sẽ ẩn.")]
        public GameObject pausePanel;

        private CanvasGroup group;
        private int? pointer;
        private PlayerInputReader subscribed;
        private bool hidden;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = normalAlpha;
        }

        private void OnEnable()
        {
            subscribed = input;
            if (subscribed != null) subscribed.GameplayDisabled += Release;
        }

        private void OnDisable()
        {
            if (subscribed != null) subscribed.GameplayDisabled -= Release;
            subscribed = null;
            Release();
        }

        private void OnApplicationFocus(bool focused) { if (!focused) Release(); }

        private void Update()
        {
            bool shouldHide = (completePanel != null && completePanel.activeInHierarchy)
                        || (pausePanel != null && pausePanel.activeInHierarchy);
            if (shouldHide == hidden) return;

            hidden = shouldHide;
            if (hidden) Release();

            group.alpha = hidden ? 0f : normalAlpha;
            group.blocksRaycasts = !hidden;
            group.interactable = !hidden;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (hidden || input == null || !input.GameplayEnabled || pointer.HasValue) return;

            pointer = e.pointerId;
            group.alpha = pressedAlpha;

            if (action == "left") input.VirtualAxis(this, Vector2.left);
            if (action == "right") input.VirtualAxis(this, Vector2.right);
            if (action == "up") input.VirtualAxis(this, Vector2.up);
            if (action == "down") input.VirtualAxis(this, Vector2.down);
            if (action == "jump") input.VirtualJump(true);
            if (action == "attack") input.VirtualAttack();
            if (action == "dive") input.VirtualDive();
            if (action == "interact") input.VirtualInteract(true);
        }

        public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) Release(); }
        public void OnPointerExit(PointerEventData e) { if (pointer == e.pointerId) Release(); }

        private void Release()
        {
            if (!pointer.HasValue) return;
            pointer = null;

            if (group != null && !hidden) group.alpha = normalAlpha;
            if (input == null) return;

            if (action == "left" || action == "right" || action == "up" || action == "down") input.VirtualAxis(this, Vector2.zero);
            if (action == "jump") input.VirtualJump(false);
            if (action == "interact") input.VirtualInteract(false);
        }
    }
}