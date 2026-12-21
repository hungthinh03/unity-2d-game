using NordicPlatformer.Input;
using UnityEngine;
using UnityEngine.EventSystems;
namespace NordicPlatformer.World.Midgard
{
    public sealed class MidgardTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public PlayerInputReader input;
        public string action;
        private int? pointer;
        private PlayerInputReader subscribed;
        private void OnEnable()
        {
            subscribed = input;
            if (subscribed != null) subscribed.GameplayDisabled += Release;
        }
        public void OnPointerDown(PointerEventData e)
        {
            if (input == null || !input.GameplayEnabled || pointer.HasValue) return;
            pointer = e.pointerId;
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
        private void OnDisable()
        {
            if (subscribed != null) subscribed.GameplayDisabled -= Release;
            subscribed = null; Release();
        }
        private void OnApplicationFocus(bool focused) { if (!focused) Release(); }
        private void Release()
        {
            if (input == null || !pointer.HasValue) return;
            pointer = null;
            if (action == "left" || action == "right" || action == "up" || action == "down") input.VirtualAxis(this, Vector2.zero);
            if (action == "jump") input.VirtualJump(false);
            if (action == "interact") input.VirtualInteract(false);
        }
    }
}
