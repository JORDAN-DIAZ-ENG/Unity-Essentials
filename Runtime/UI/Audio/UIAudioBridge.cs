using Essential.Audio;
using UnityEngine;

namespace Essential.UI.AudioBridge
{
    /// <summary>
    /// Plays menu sounds through Essential.Audio, so a theme's sound keys are the
    /// same names as the generated Sfx constants. Voice line subtitles are wired up
    /// by <see cref="VoiceSubtitleBridge"/>.
    /// </summary>
    internal static class UIAudioBridge
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            UISounds.Player = key => AudioManager.PlaySfx(key);
        }
    }
}
