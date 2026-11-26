using Essential.Audio;
using UnityEngine;

namespace Essential.Menus.AudioBridge
{
    /// <summary>
    /// Plays menu sounds through Essential.Audio, so a theme's sound keys are the
    /// same names as the generated Sfx constants.
    /// </summary>
    internal static class MenuAudioBridge
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            MenuSounds.Player = key => AudioManager.PlaySfx(key);
        }
    }
}
