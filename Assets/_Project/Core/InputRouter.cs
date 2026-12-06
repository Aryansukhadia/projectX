using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectX.Core
{
    public enum GameButton { Sprint, Jump, Dodge, Attack, Aim, Block, Interact, Special }

    /// <summary>
    /// Single entry point for player input. Merges the Input System actions (keyboard and mouse, gamepad)
    /// with the on-screen touch controls, and tracks which device is in use so the HUD can show matching hints.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class InputRouter : MonoBehaviour
    {
        const int ButtonCount = 8;
        const float MouseDegreesPerPixel = 0.1f;
        const float StickDegreesPerSecond = 150f;
        const float TouchDegreesPerPixel = 0.22f;

        static readonly string[] ButtonActionNames =
            { "Sprint", "Jump", "Dodge", "Attack", "Aim", "Block", "Interact", "Special" };

        InputActionMap map;
        InputAction moveAction, lookAction, pauseAction;
        readonly InputAction[] buttonActions = new InputAction[ButtonCount];
        readonly bool[] held = new bool[ButtonCount];
        readonly bool[] previous = new bool[ButtonCount];
        readonly bool[] virtualHeld = new bool[ButtonCount];
        readonly bool[] virtualLatch = new bool[ButtonCount];
        Vector2 virtualMove, virtualLook, lookDelta;

        public InputScheme Scheme { get; private set; } = InputScheme.KeyboardMouse;
        public bool GameplayEnabled { get; set; }
        public float Sensitivity { get; set; } = 1f;
        public bool InvertY { get; set; }

        /// <summary>Raised on the pause button, whether or not gameplay input is enabled.</summary>
        public event Action PausePressed;

        public void Init(InputActionAsset asset)
        {
            map = asset.FindActionMap("Gameplay", true);
            moveAction = map.FindAction("Move", true);
            lookAction = map.FindAction("Look", true);
            pauseAction = map.FindAction("Pause", true);
            for (int i = 0; i < ButtonCount; i++) buttonActions[i] = map.FindAction(ButtonActionNames[i], true);
            map.Enable();
            if (Application.isMobilePlatform) SetScheme(InputScheme.Touch);
        }

        void OnDestroy() => map?.Disable();

        void Update()
        {
            if (map == null) return;
            DetectScheme();

            for (int i = 0; i < ButtonCount; i++)
            {
                previous[i] = held[i];
                held[i] = buttonActions[i].IsPressed() || virtualHeld[i] || virtualLatch[i];
                virtualLatch[i] = false;
            }

            Vector2 raw = lookAction.ReadValue<Vector2>();
            bool pointer = lookAction.activeControl != null && lookAction.activeControl.device is Pointer;
            lookDelta = pointer
                ? raw * MouseDegreesPerPixel
                : raw * (StickDegreesPerSecond * Time.unscaledDeltaTime);
            lookDelta += virtualLook * TouchDegreesPerPixel;
            lookDelta *= Sensitivity;
            if (InvertY) lookDelta.y = -lookDelta.y;
            virtualLook = Vector2.zero;

            if (pauseAction.WasPressedThisFrame()) PausePressed?.Invoke();
        }

        public Vector2 Move
        {
            get
            {
                if (!GameplayEnabled || map == null) return Vector2.zero;
                return Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>() + virtualMove, 1f);
            }
        }

        /// <summary>Look input for this frame in degrees: x is yaw, y is pitch.</summary>
        public Vector2 LookDelta => GameplayEnabled ? lookDelta : Vector2.zero;

        public bool Held(GameButton button) => GameplayEnabled && held[(int)button];
        public bool Pressed(GameButton button) => GameplayEnabled && RawPressed(button);
        public bool Released(GameButton button) => GameplayEnabled && !held[(int)button] && previous[(int)button];

        /// <summary>Button edge that ignores gameplay gating. Used to advance dialogue and cutscenes.</summary>
        public bool RawPressed(GameButton button) => held[(int)button] && !previous[(int)button];

        public bool SubmitPressed =>
            RawPressed(GameButton.Interact) || RawPressed(GameButton.Attack) || RawPressed(GameButton.Jump);

        // Touch controls write here.
        public void SetVirtualMove(Vector2 value) => virtualMove = value;
        public void AddVirtualLook(Vector2 pixels) => virtualLook += pixels;

        public void SetVirtualButton(GameButton button, bool down)
        {
            virtualHeld[(int)button] = down;
            if (down) virtualLatch[(int)button] = true;
            SetScheme(InputScheme.Touch);
        }

        public void RequestPause() => PausePressed?.Invoke();

        /// <summary>Human readable name of the control bound to a button on the active device.</summary>
        public string Hint(GameButton button)
        {
            switch (Scheme)
            {
                case InputScheme.Gamepad: return GamepadHints[(int)button];
                case InputScheme.Touch: return TouchHints[(int)button];
                default: return KeyboardHints[(int)button];
            }
        }

        static readonly string[] KeyboardHints = { "Shift", "Space", "E", "Left click", "Right click", "Q", "F", "R" };
        static readonly string[] GamepadHints = { "L3", "A", "B", "X", "LT", "RB", "Y", "LB" };
        static readonly string[] TouchHints = { "Run", "Jump", "Roll", "Strike", "Bow", "Shield", "Act", "Insight" };

        void DetectScheme()
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                SetScheme(InputScheme.Touch);
                return;
            }

            var pad = Gamepad.current;
            if (pad != null && pad.wasUpdatedThisFrame &&
                (pad.leftStick.ReadValue().sqrMagnitude > 0.2f || pad.rightStick.ReadValue().sqrMagnitude > 0.2f ||
                 pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed ||
                 pad.buttonNorth.isPressed || pad.startButton.isPressed))
            {
                SetScheme(InputScheme.Gamepad);
                return;
            }

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if ((keyboard != null && keyboard.anyKey.wasPressedThisFrame) ||
                (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)))
                SetScheme(InputScheme.KeyboardMouse);
        }

        void SetScheme(InputScheme scheme)
        {
            if (Scheme == scheme) return;
            Scheme = scheme;
            EventBus.Publish(new InputSchemeChanged { Scheme = scheme });
        }
    }
}
