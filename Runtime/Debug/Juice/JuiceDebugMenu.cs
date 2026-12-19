using Essential.Juice;
using UnityEngine;
using JuiceApi = Essential.Juice.Juice;

namespace Essential.Debugging.JuiceTools
{
    /// <summary>
    /// Adds a Juice menu to the debug bar for firing and tuning every effect.
    /// </summary>
    internal static class JuiceDebugMenu
    {
        const float KickDistance = 0.3f;

        // AfterAssembliesLoaded runs after the core's SubsystemRegistration reset, so
        // these registrations survive it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || UNITY_7000_0_OR_NEWER || ESSENTIAL_DEBUG_MENU
            DebugMenu.BuiltInButton("Juice/Shake/Light", () => JuiceApi.Shake(ShakeStrength.Light));
            DebugMenu.BuiltInButton("Juice/Shake/Medium", () => JuiceApi.Shake(ShakeStrength.Medium));
            DebugMenu.BuiltInButton("Juice/Shake/Heavy", () => JuiceApi.Shake(ShakeStrength.Heavy));
            DebugMenu.BuiltInButton("Juice/Shake/Kick", () => JuiceApi.Kick(Random.onUnitSphere, KickDistance));
            DebugMenu.BuiltInButton("Juice/Shake/Stop", JuiceApi.StopShake);

            DebugMenu.BuiltInButton("Juice/Hitstop/Light", () => JuiceApi.Hitstop(HitstopStrength.Light));
            DebugMenu.BuiltInButton("Juice/Hitstop/Medium", () => JuiceApi.Hitstop(HitstopStrength.Medium));
            DebugMenu.BuiltInButton("Juice/Hitstop/Heavy", () => JuiceApi.Hitstop(HitstopStrength.Heavy));

            DebugMenu.BuiltInButton("Juice/Slow motion/0.5x", () => JuiceApi.SlowMotion(0.5f, 1f));
            DebugMenu.BuiltInButton("Juice/Slow motion/0.2x", () => JuiceApi.SlowMotion(0.2f, 1f));
            DebugMenu.BuiltInButton("Juice/Slow motion/End", () => JuiceApi.EndSlowMotion(0.3f));

            DebugMenu.BuiltInButton("Juice/Combos/Big hit", () =>
            {
                JuiceApi.Shake(ShakeStrength.Heavy);
                JuiceApi.Hitstop(HitstopStrength.Heavy);
            });
            DebugMenu.BuiltInButton("Juice/Combos/Final kill", () =>
            {
                JuiceApi.Shake(ShakeStrength.Heavy);
                JuiceApi.Hitstop(HitstopStrength.Heavy);
                JuiceApi.SlowMotion(0.15f, 0.8f, 0.8f);
            });

            DebugMenu.BuiltInSlider("Juice/Accessibility/Shake intensity", () => JuiceApi.ShakeIntensity, value => JuiceApi.ShakeIntensity = value, 0f, 1f);
            DebugMenu.BuiltInToggle("Juice/Accessibility/Hitstop enabled", () => JuiceApi.HitstopEnabled, value => JuiceApi.HitstopEnabled = value);

            DebugMenu.BuiltInWatch("Juice/State/Trauma", () => JuiceApi.Trauma.ToString("0.00"));
            DebugMenu.BuiltInWatch("Juice/State/Hitstop", () => JuiceApi.IsHitstopActive ? "active" : "-");
            DebugMenu.BuiltInWatch("Juice/State/Slow motion", () => JuiceApi.SlowMotionTimeScale.ToString("0.00") + "x");
            DebugMenu.BuiltInWatch("Juice/State/Shaking camera", () => JuiceApi.Camera != null ? JuiceApi.Camera.name : "none");
            DebugMenu.BuiltInWatch("Juice/State/Settings", () => JuiceApi.Settings.name);
#endif
        }
    }
}
