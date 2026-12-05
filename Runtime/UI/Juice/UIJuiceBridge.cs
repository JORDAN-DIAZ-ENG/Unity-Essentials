using UnityEngine;

namespace Essential.UI.JuiceBridge
{
    /// <summary>
    /// Gives the camera a light shake as a banner lands, so "WAVE 3" hits like an
    /// event rather than a caption. Off with the theme's Banner Shakes.
    /// </summary>
    internal static class UIJuiceBridge
    {
        // BeforeSceneLoad runs after the queue's SubsystemRegistration reset.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => BannerQueue.Landed += HandleBannerLanded;

        static void HandleBannerLanded()
        {
            if (UITheme.Current.BannerShakes) Essential.Juice.Juice.Shake(Essential.Juice.ShakeStrength.Light);
        }
    }
}
