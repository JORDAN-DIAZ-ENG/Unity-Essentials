using Essential.UI;
using UnityEngine;

namespace Essential.Debugging.UITools
{
    /// <summary>
    /// A UI menu on the debug bar for firing every kind of popup and reading what
    /// the menu stack and popups are doing.
    /// </summary>
    internal static class UIDebugMenu
    {
        const float FloatDistanceMeters = 4f;

        // AfterAssembliesLoaded runs after the core's SubsystemRegistration reset, so
        // these registrations survive it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || UNITY_7000_0_OR_NEWER || ESSENTIAL_DEBUG_MENU
            DebugMenu.BuiltInButton("UI/Popups/Toast", () => Popup.Toast("Game saved"));
            DebugMenu.BuiltInButton("UI/Popups/Banner", () => Popup.Banner("WAVE 3", "Survive 60 seconds"));
            DebugMenu.BuiltInButton("UI/Popups/Confirm", () => Popup.Confirm("Is this dialog working?", () => Popup.Toast("Yes"), () => Popup.Toast("No")));
            DebugMenu.BuiltInButton("UI/Floating text/Damage", () => FloatInFront("-25", FloatStyle.Damage));
            DebugMenu.BuiltInButton("UI/Floating text/Critical", () => FloatInFront("CRIT! -80", FloatStyle.Critical));
            DebugMenu.BuiltInButton("UI/Floating text/Heal", () => FloatInFront("+40", FloatStyle.Heal));
            DebugMenu.BuiltInButton("UI/Clear", Popup.Clear);

            DebugMenu.BuiltInWatch("UI/State/Menus open", () => MenuStack.Count);
            DebugMenu.BuiltInWatch("UI/State/Top menu", () => MenuStack.Top != null ? MenuStack.Top.name : "-");
            DebugMenu.BuiltInWatch("UI/State/Toasts", () => Popup.ToastCount);
            DebugMenu.BuiltInWatch("UI/State/Floating text", () => Popup.FloatCount);
            DebugMenu.BuiltInWatch("UI/State/Theme", () => UITheme.Current.name);
#endif
        }

        static void FloatInFront(string text, FloatStyle style)
        {
            var camera = Popup.Camera;
            if (camera == null) return;

            var spread = Random.insideUnitCircle * 0.5f;
            var position = camera.transform.position + camera.transform.forward * FloatDistanceMeters +
                           camera.transform.right * spread.x + camera.transform.up * spread.y;
            Popup.Float(text, position, style);
        }
    }
}
