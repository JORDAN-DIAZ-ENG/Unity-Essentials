using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Essential.Debugging
{
    /// <summary>
    /// The menus every game gets for free: Stats, Time and Scenes. Registered as
    /// built-ins so they sit to the right of the game's own menus.
    /// </summary>
    internal static class DebugBuiltIns
    {
        /// <summary>
        /// What the Scenes menu's buttons call. Essential.Debug.Transition swaps these
        /// so the debug bar loads behind a transition like the game does.
        /// </summary>
        internal static Action<int> SceneLoader = LoadScene;
        internal static Action SceneReloader = ReloadActiveScene;

        // AfterAssembliesLoaded runs after DebugMenu's SubsystemRegistration reset, so
        // these survive it, and before any scene object's Awake.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || UNITY_7000_0_OR_NEWER || ESSENTIAL_DEBUG_MENU
            RegisterStats();
            RegisterTime();
            RegisterScenes();
#endif
        }

        static void RegisterStats()
        {
            DebugMenu.BuiltInWatch("Stats/Frame/FPS", () => Stats.FramesPerSecond.ToString("0"));
            DebugMenu.BuiltInWatch("Stats/Frame/Average", () => Stats.AverageMilliseconds.ToString("0.00") + " ms");
            DebugMenu.BuiltInWatch("Stats/Frame/Best", () => Stats.MinMilliseconds.ToString("0.00") + " ms");
            DebugMenu.BuiltInWatch("Stats/Frame/Worst", () => Stats.MaxMilliseconds.ToString("0.00") + " ms");

            DebugMenu.BuiltInWatch("Stats/Memory/Mono used", () => Stats.MonoUsedMegabytes.ToString("0.0") + " MB");
            DebugMenu.BuiltInWatch("Stats/Memory/Total allocated", () => Stats.TotalAllocatedMegabytes.ToString("0.0") + " MB");
            DebugMenu.BuiltInWatch("Stats/Memory/GC collections", () => Stats.GarbageCollections);

            DebugMenu.BuiltInWatch("Stats/Display/Resolution", () => $"{Screen.width} x {Screen.height}");
            DebugMenu.BuiltInWatch("Stats/Display/Target frame rate", () => Application.targetFrameRate <= 0 ? "unlimited" : Application.targetFrameRate.ToString());
        }

        static void RegisterTime()
        {
            DebugMenu.BuiltInToggle("Time/Paused", () => DebugTime.IsPaused, value => DebugTime.IsPaused = value);
            DebugMenu.BuiltInButton("Time/Step one frame", DebugTime.StepFrame);
            DebugMenu.BuiltInSlider("Time/Time scale", () => GameTime.Scale, value => GameTime.Scale = value, 0f, 3f);

            DebugMenu.BuiltInButton("Time/Presets/0.1x", () => GameTime.Scale = 0.1f);
            DebugMenu.BuiltInButton("Time/Presets/0.25x", () => GameTime.Scale = 0.25f);
            DebugMenu.BuiltInButton("Time/Presets/0.5x", () => GameTime.Scale = 0.5f);
            DebugMenu.BuiltInButton("Time/Presets/1x", () => GameTime.Scale = 1f);
            DebugMenu.BuiltInButton("Time/Presets/2x", () => GameTime.Scale = 2f);

            DebugMenu.BuiltInWatch("Time/Clock/Unscaled time", () => Time.unscaledTime.ToString("0.0") + " s");
            DebugMenu.BuiltInWatch("Time/Clock/Game time", () => Time.time.ToString("0.0") + " s");
            DebugMenu.BuiltInWatch("Time/Clock/Frame", () => Time.frameCount);
        }

        static void RegisterScenes()
        {
            DebugMenu.BuiltInWatch("Scenes/Active", () => SceneManager.GetActiveScene().name);
            DebugMenu.BuiltInButton("Scenes/Reload active", () => SceneReloader());

            // The build list is fixed for the life of the player, so it is read once.
            int sceneCount = SceneManager.sceneCountInBuildSettings;
            for (int buildIndex = 0; buildIndex < sceneCount; buildIndex++)
            {
                int index = buildIndex;
                string name = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(index));
                DebugMenu.BuiltInButton($"Scenes/Load/{index}: {name}", () => SceneLoader(index));
            }
        }

        internal static void LoadScene(int buildIndex) => SceneManager.LoadScene(buildIndex);

        // A scene opened straight from the editor need not be in the build list, and
        // then has no build index to reload by; the editor can still load it by path.
        internal static void ReloadActiveScene()
        {
            var active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
                return;
            }

#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(active.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        }

        static DebugStats Stats => DebugMenuRuntime.Existing.Stats;
    }
}
