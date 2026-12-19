using Essential.Transitions;
using UnityEngine;

namespace Essential.Debugging.TransitionTools
{
    /// <summary>
    /// Sends the debug bar's scene loads through transitions, unless
    /// <see cref="Transition.RoutesDebugScenes"/> is off, and adds a Transition menu
    /// for trying fades and reading the current state.
    /// </summary>
    internal static class TransitionDebugMenu
    {
        // AfterAssembliesLoaded runs after the core's SubsystemRegistration reset, so
        // these registrations survive it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || UNITY_7000_0_OR_NEWER || ESSENTIAL_DEBUG_MENU
            DebugBuiltIns.SceneLoader = LoadScene;
            DebugBuiltIns.SceneReloader = ReloadScene;

            DebugMenu.BuiltInButton("Transition/Fade/Out", () => Fade.Out());
            DebugMenu.BuiltInButton("Transition/Fade/In", () => Fade.In());
            DebugMenu.BuiltInButton("Transition/Fade/Out and in", FadeOutAndIn);

            DebugMenu.BuiltInButton("Transition/Scene/Reload", () => Transition.Reload());
            DebugMenu.BuiltInButton("Transition/Scene/Next", () => Transition.Next());

            DebugMenu.BuiltInToggle("Transition/Bridges/Fade music", () => Transition.FadesMusic, value => Transition.FadesMusic = value);
            DebugMenu.BuiltInToggle("Transition/Bridges/Clear menus", () => Transition.ClearsMenus, value => Transition.ClearsMenus = value);
            DebugMenu.BuiltInToggle("Transition/Bridges/Route debug scenes", () => Transition.RoutesDebugScenes, value => Transition.RoutesDebugScenes = value);

            DebugMenu.BuiltInWatch("Transition/State/Running", () => Transition.IsRunning ? "yes" : "-");
            DebugMenu.BuiltInWatch("Transition/State/Cover", () => Fade.Amount.ToString("0.00"));
            DebugMenu.BuiltInWatch("Transition/State/Load progress", () => Transition.Progress.ToString("0.00"));
            DebugMenu.BuiltInWatch("Transition/State/Settings", () => Transition.Settings.name);
#endif
        }

        static void LoadScene(int buildIndex)
        {
            if (Transition.RoutesDebugScenes) Transition.To(buildIndex);
            else DebugBuiltIns.LoadScene(buildIndex);
        }

        static void ReloadScene()
        {
            if (Transition.RoutesDebugScenes) Transition.Reload();
            else DebugBuiltIns.ReloadActiveScene();
        }

        static async void FadeOutAndIn()
        {
            await Fade.Out();
            await Fade.In();
        }
    }
}
