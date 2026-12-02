using Essential.Audio;
using UnityEngine;

namespace Essential.Transitions.AudioBridge
{
    /// <summary>
    /// Fades the music out alongside the screen on every scene change, so the next
    /// scene starts its own track from silence. Off with
    /// <see cref="Transition.FadesMusic"/> or the settings asset.
    /// </summary>
    internal static class TransitionAudioBridge
    {
        // BeforeSceneLoad runs after the driver's SubsystemRegistration reset.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => TransitionDriver.LeavingScene += HandleLeavingScene;

        static void HandleLeavingScene(float coverSeconds)
        {
            if (!Transition.FadesMusic || !AudioManager.IsBgmPlaying) return;

            AudioManager.StopBgm(coverSeconds);
        }
    }
}
