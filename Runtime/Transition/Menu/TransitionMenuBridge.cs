using Essential.Menus;
using UnityEngine;

namespace Essential.Transitions.MenuBridge
{
    /// <summary>
    /// Closes every menu once a scene change has covered the screen, which also lifts
    /// the menus' pause. Waiting for the cover means the game stays paused, and the
    /// menu stays on screen, until nobody can see either. Off with
    /// <see cref="Transition.ClearsMenus"/> or the settings asset.
    /// </summary>
    internal static class TransitionMenuBridge
    {
        // BeforeSceneLoad runs after the driver's SubsystemRegistration reset.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => TransitionDriver.SceneCovered += HandleSceneCovered;

        static void HandleSceneCovered()
        {
            if (Transition.ClearsMenus) MenuStack.Clear();
        }
    }
}
