using System;
using System.Collections.Generic;
using UnityEngine;
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Essential.Debugging
{
    /// <summary>
    /// Reads the open/close gesture and the pointer position from whichever input
    /// backend the project has switched on: the Input System, the legacy Input
    /// Manager, or both.
    /// </summary>
    internal static class DebugMenuInput
    {
        public static bool WasTogglePressed(DebugMenuSettings settings)
        {
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            if (WasTogglePressedInputSystem(settings)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (WasTogglePressedLegacy(settings)) return true;
#endif
            return false;
        }

        /// <summary>Pointer position in screen pixels, origin top-left like IMGUI, or null with no pointer.</summary>
        public static Vector2? PointerPosition()
        {
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var pointer = Pointer.current;
            if (pointer != null)
            {
                var position = pointer.position.ReadValue();
                return new Vector2(position.x, Screen.height - position.y);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            var legacy = Input.mousePosition;
            return new Vector2(legacy.x, Screen.height - legacy.y);
#else
            return null;
#endif
        }

#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        static readonly List<InputDevice> _blockedMice = new List<InputDevice>();
#endif

        /// <summary>
        /// Switches every enabled Input System mouse off, so game code and input
        /// actions stop seeing its clicks and movement. IMGUI reads the OS's own
        /// events, so the menu keeps working. Does nothing on the legacy Input
        /// Manager, which has no way to hide input from the game.
        /// </summary>
        public static void BlockGameMouse()
        {
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            foreach (var device in InputSystem.devices)
            {
                if (device is not Mouse || !device.enabled) continue;

                InputSystem.DisableDevice(device);
                _blockedMice.Add(device);
            }
#endif
        }

        /// <summary>Switches back on only the mice <see cref="BlockGameMouse"/> switched off.</summary>
        public static void UnblockGameMouse()
        {
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            foreach (var device in _blockedMice)
            {
                if (device.added) InputSystem.EnableDevice(device);
            }

            _blockedMice.Clear();
#endif
        }

        public static bool IsGameMouseBlocked
        {
            get
            {
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
                return _blockedMice.Count > 0;
#else
                return false;
#endif
            }
        }

#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        static bool WasTogglePressedInputSystem(DebugMenuSettings settings)
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && TryMapKey(settings.ToggleKey, out Key key) && keyboard[key].wasPressedThisFrame) return true;

            var gamepad = Gamepad.current;
            if (!settings.GamepadToggle || gamepad == null) return false;

            // Both sticks held, with one of them going down this frame, so the
            // combo fires once rather than every frame it is held.
            bool bothHeld = gamepad.leftStickButton.isPressed && gamepad.rightStickButton.isPressed;
            bool justCompleted = gamepad.leftStickButton.wasPressedThisFrame || gamepad.rightStickButton.wasPressedThisFrame;
            return bothHeld && justCompleted;
        }

        // KeyCode and Key share most names; the digit and keypad rows are the
        // common ones that differ.
        static bool TryMapKey(KeyCode keyCode, out Key key)
        {
            if (keyCode >= KeyCode.Alpha0 && keyCode <= KeyCode.Alpha9)
            {
                key = Key.Digit0 + (keyCode - KeyCode.Alpha0);
                return true;
            }

            if (keyCode >= KeyCode.Keypad0 && keyCode <= KeyCode.Keypad9)
            {
                key = Key.Numpad0 + (keyCode - KeyCode.Keypad0);
                return true;
            }

            return Enum.TryParse(keyCode.ToString(), ignoreCase: true, out key) && key != Key.None;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        // Joystick buttons 8 and 9 are the stick clicks on Xbox-layout pads.
        static bool WasTogglePressedLegacy(DebugMenuSettings settings)
        {
            if (Input.GetKeyDown(settings.ToggleKey)) return true;
            if (!settings.GamepadToggle) return false;

            bool bothHeld = Input.GetKey(KeyCode.JoystickButton8) && Input.GetKey(KeyCode.JoystickButton9);
            bool justCompleted = Input.GetKeyDown(KeyCode.JoystickButton8) || Input.GetKeyDown(KeyCode.JoystickButton9);
            return bothHeld && justCompleted;
        }
#endif
    }
}
