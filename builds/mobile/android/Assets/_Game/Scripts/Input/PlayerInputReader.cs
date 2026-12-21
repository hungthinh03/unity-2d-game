using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;
#endif

namespace NordicPlatformer.Input
{
    public sealed class PlayerInputReader : MonoBehaviour
    {
#if ENABLE_INPUT_SYSTEM
        [SerializeField] private InputActionAsset controls;
        private InputActionAsset instance;
        [NonSerialized] private InputAction move, climb, jump, pause, attack, dive, grab;
        private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
        public InputActionAsset Controls => controls;
        public bool UsingGamepad { get; private set; }
        public int BindingVersion { get; private set; }
#endif
        public float Horizontal { get; private set; }
        public bool JumpHeld { get; private set; }
        public float Vertical { get; private set; }
        public bool InteractHeld { get; private set; }
        private float virtualMove;
        private float virtualVertical;
        private readonly System.Collections.Generic.Dictionary<object, Vector2> virtualAxes = new System.Collections.Generic.Dictionary<object, Vector2>();
        public void VirtualAxis(object source, Vector2 value)
        {
            if (value == Vector2.zero) virtualAxes.Remove(source);
            else if (GameplayEnabled) virtualAxes[source] = value;
            Vector2 sum = Vector2.zero; foreach (var axis in virtualAxes.Values) sum += axis;
            virtualMove = Mathf.Clamp(sum.x, -1, 1); virtualVertical = Mathf.Clamp(sum.y, -1, 1);
        }
        private bool virtualJump, virtualInteract, diveRequested;
        public void VirtualMove(float value) { if (GameplayEnabled) virtualMove = Mathf.Clamp(value, -1, 1); }
        public void VirtualJump(bool value) { if (!GameplayEnabled) return; virtualJump = value; JumpHeld = value; if (value) jumpAt = Time.time; else released = true; }
        public void VirtualAttack() { if (GameplayEnabled) AttackPressed?.Invoke(); }
        public void VirtualDive() { if (GameplayEnabled) diveRequested = true; }
        public void VirtualInteract(bool value) { if (GameplayEnabled) virtualInteract = value; }
        public bool ConsumeDive() { bool value = diveRequested; diveRequested = false; return value; }
        public event Action PausePressed;
        public event Action AttackPressed;
        public event Action GameplayDisabled;
        private bool gameplayEnabled = true;
        public bool GameplayEnabled => gameplayEnabled && isActiveAndEnabled;
        private float jumpAt = float.NegativeInfinity;
        private bool released;

        private void Awake()
        {
#if ENABLE_INPUT_SYSTEM
            if (controls == null) { Debug.LogError("PlayerInputReader requires GameControls.", this); enabled = false; return; }
            instance = Instantiate(controls);
#endif
        }
        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            if (instance == null && controls != null) instance = Instantiate(controls);
            if (instance != null)
            {
                // Rebind after script reload: serializing an InputAction cache creates a
                // detached action which is no longer part of the enabled asset instance.
                move = instance.FindActionMap("Gameplay", true).FindAction("Move", true);
                climb = instance.FindAction("Gameplay/Climb", true);
                jump = instance.FindActionMap("Gameplay", true).FindAction("Jump", true);
                pause = instance.FindActionMap("System", true).FindAction("Pause", true);
                attack = instance.FindAction("Gameplay/Attack", true);
                dive = instance.FindAction("Gameplay/Dive", true);
                grab = instance.FindAction("Gameplay/Grab", true);
                InputBindingPreferences.Changed += ReloadBindings;
                ReloadBindings();
                jump.performed += OnJump;
                jump.canceled += OnJumpReleased;
                pause.performed += OnPause;
                attack.performed += OnAttack;
                dive.performed += OnDive;
                move.actionMap.actionTriggered += TrackDevice;
                instance.FindActionMap("System").Enable(); SetGameplayEnabled(gameplayEnabled);
            }
#endif
        }
        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            if (jump != null) { jump.performed -= OnJump; jump.canceled -= OnJumpReleased; }
            if (pause != null) pause.performed -= OnPause;
            if (attack != null) attack.performed -= OnAttack;
            if (dive != null) dive.performed -= OnDive;
            if (move != null) move.actionMap.actionTriggered -= TrackDevice;
            InputBindingPreferences.Changed -= ReloadBindings;
            instance?.Disable();
#endif
            ClearPending();
            GameplayDisabled?.Invoke();
        }
        private void OnDestroy()
        {
#if ENABLE_INPUT_SYSTEM
            if (instance != null) Destroy(instance);
#endif
        }
        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (!gameplayEnabled || jump == null) return;
            Horizontal = Mathf.Clamp(move.ReadValue<float>(), -1f, 1f);
            JumpHeld = jump.IsPressed();
            Vertical = Mathf.Clamp(climb.ReadValue<float>(), -1f, 1f);
            InteractHeld = grab.IsPressed();
#endif
            if (gameplayEnabled)
            {
                if (Mathf.Abs(virtualMove) > .01f) Horizontal = virtualMove;
                if (Mathf.Abs(virtualVertical) > .01f) Vertical = virtualVertical;
                JumpHeld |= virtualJump; InteractHeld |= virtualInteract;
            }
        }
#if ENABLE_INPUT_SYSTEM
        private void OnJump(InputAction.CallbackContext context) { if (gameplayEnabled) { jumpAt = Time.time; JumpHeld = true; } }
        private void OnJumpReleased(InputAction.CallbackContext context) { if (gameplayEnabled) { released = true; JumpHeld = false; } }
        private void OnPause(InputAction.CallbackContext context) => PausePressed?.Invoke();
        private void OnDive(InputAction.CallbackContext context)
        {
            if (!gameplayEnabled) return;
            if (context.control.device is Mouse mouse && ClickTargetsUI(mouse)) return;
            diveRequested = true;
        }

        private void OnAttack(InputAction.CallbackContext context)
        {
            if (!gameplayEnabled) return;
            if (context.control.device is Mouse mouse && ClickTargetsUI(mouse)) return;
            AttackPressed?.Invoke();
        }

        private bool ClickTargetsUI(Mouse mouse)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;
            eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = mouse.position.ReadValue() }, pointerHits);
            bool targetsUI = false;
            foreach (var hit in pointerHits)
            {
                if (hit.module is GraphicRaycaster &&
                    ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject) != null)
                {
                    targetsUI = true;
                    break;
                }
            }
            pointerHits.Clear();
            return targetsUI;
        }

        private void ReloadBindings()
        {
            if (instance == null) return;
            InputBindingPreferences.Load(instance);
            BindingVersion++;
        }

        private void TrackDevice(InputAction.CallbackContext context)
        {
            if (context.performed) UsingGamepad = context.control.device is Gamepad;
        }

        public string InteractionKeycap(bool grabAction, bool moveLeft)
        {
            return Keycap(grabAction ? "Grab" : "Move", moveLeft);
        }

        private static string MobileKeycap(string actionName) => actionName switch
        {
            "Grab" => "^",
            _ => "^"
        };

        public string Keycap(string actionName, bool negative = false, bool arrows = false)
        {
            return MobileKeycap(actionName);
            var action = instance?.FindAction("Gameplay/" + actionName);
            if (action == null) return string.Empty;
            bool axis = action == move || action == climb;
            if (axis && UsingGamepad) return "LS";
            string layout = UsingGamepad ? "<Gamepad>" : "<Keyboard>";
            string direction = negative ? "Negative" : "Positive";
            string first = string.Empty;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (string.IsNullOrEmpty(binding.effectivePath) ||
                    !binding.path.StartsWith(layout, StringComparison.OrdinalIgnoreCase)) continue;
                if (axis && !string.Equals(binding.name, direction, StringComparison.OrdinalIgnoreCase)) continue;
                string label = action.GetBindingDisplayString(i);
                if (first.Length == 0) first = label;
                if (!axis || !arrows) return label;
                if (!binding.path.EndsWith("Arrow", StringComparison.OrdinalIgnoreCase)) continue;
                return binding.effectivePath switch
                {
                    "<Keyboard>/upArrow" => "↑",
                    "<Keyboard>/downArrow" => "↓",
                    "<Keyboard>/leftArrow" => "←",
                    "<Keyboard>/rightArrow" => "→",
                    _ => label
                };
            }
            return first;
        }

        public void SetPauseInputEnabled(bool enabled)
        {
            if (pause == null) return;
            if (enabled) pause.Enable();
            else pause.Disable();
        }
#endif
        public bool HasBufferedJump(float seconds) => gameplayEnabled && Time.time - jumpAt <= seconds;
        public void ConsumeJump() => jumpAt = float.NegativeInfinity;
        public void SetCinematicMove(float axis)
        {
            if (!gameplayEnabled) Horizontal = Mathf.Clamp(axis, -1f, 1f);
        }
        public bool ConsumeRelease() { bool value = released; released = false; return value; }
        public void ClearPending() { ConsumeJump(); released = false; virtualAxes.Clear(); Horizontal = Vertical = virtualMove = virtualVertical = 0; JumpHeld = virtualJump = virtualInteract = InteractHeld = diveRequested = false; }
        public void SetGameplayEnabled(bool value)
        {
            gameplayEnabled = value;
            ClearPending();
            if (!value) GameplayDisabled?.Invoke();
#if ENABLE_INPUT_SYSTEM
            if (instance != null) { if (value) instance.FindActionMap("Gameplay").Enable(); else instance.FindActionMap("Gameplay").Disable(); }
#endif
        }
    }
}
