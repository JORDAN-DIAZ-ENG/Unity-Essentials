using UnityEngine;
using UnityEngine.EventSystems;
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace Essential.Menus
{
    /// <summary>
    /// The few raw inputs menus need beyond what the EventSystem already routes:
    /// the back button, the pause button, and whether the player is currently
    /// driving with a pointer or with a pad or keyboard. That last one decides
    /// whether the focus guard should force a selection.
    /// </summary>
    internal static class MenuInput
    {
        const float StickNavigationThreshold = 0.5f;

        /// <summary>True when the last input was a pad or keyboard rather than a mouse or touch.</summary>
        public static bool IsNavigating { get; private set; } = true;

        public static void Tick()
        {
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 0f || mouse.leftButton.wasPressedThisFrame))
                IsNavigating = false;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) IsNavigating = true;

            var gamepad = Gamepad.current;
            if (gamepad != null && IsGamepadNavigating(gamepad)) IsNavigating = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetAxisRaw("Mouse X") != 0f || Input.GetAxisRaw("Mouse Y") != 0f || Input.GetMouseButtonDown(0)) IsNavigating = false;
            if (Input.anyKeyDown && !Input.GetMouseButtonDown(0)) IsNavigating = true;
#endif
        }

        /// <summary>The UI cancel action: Escape, or the pad's east button by default.</summary>
        public static bool WasBackPressed()
        {
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            // Prefer the UI module's own cancel action, so a game that rebinds it is respected.
            var eventSystem = EventSystem.current;
            if (eventSystem != null && eventSystem.currentInputModule is InputSystemUIInputModule module &&
                module.cancel != null && module.cancel.action != null)
                return module.cancel.action.WasPressedThisFrame();

            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                   (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetButtonDown("Cancel");
#else
            return false;
#endif
        }

        /// <summary>The conventional pause buttons: Escape, or the pad's start button.</summary>
        public static bool WasPausePressed()
        {
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                   (gamepad != null && gamepad.startButton.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        static bool IsGamepadNavigating(Gamepad gamepad)
        {
            return gamepad.leftStick.ReadValue().magnitude > StickNavigationThreshold ||
                   gamepad.dpad.ReadValue().sqrMagnitude > 0f ||
                   gamepad.buttonSouth.wasPressedThisFrame ||
                   gamepad.buttonEast.wasPressedThisFrame;
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsNavigating = true;
    }
}
