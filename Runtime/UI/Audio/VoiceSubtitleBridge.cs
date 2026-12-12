using Essential.Audio;
using UnityEngine;

namespace Essential.UI.AudioBridge
{
    /// <summary>
    /// Shows a voice line's subtitles as it plays, so <c>AudioManager.PlayVoice</c>
    /// needs no second call. The speaker's colour comes from the bank's speaker list.
    /// </summary>
    internal static class VoiceSubtitleBridge
    {
        // AudioManager clears its events at SubsystemRegistration, which runs before
        // this, so there is never a stale or doubled subscription.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            AudioManager.VoiceCueChanged += HandleVoiceCueChanged;
            AudioManager.VoiceLineEnded += HandleVoiceLineEnded;
        }

        static void HandleVoiceCueChanged(VoiceCue? cue)
        {
            if (!cue.HasValue)
            {
                Subtitles.Hide();
                return;
            }

            var value = cue.Value;
            Subtitles.Show(value.Text, value.Speaker, SpeakerColorFor(value));
        }

        static void HandleVoiceLineEnded(AudioEntry line) => Subtitles.Hide();

        static Color? SpeakerColorFor(VoiceCue cue)
        {
            var bank = AudioManager.Bank;
            if (bank == null || !cue.HasSpeaker) return null;

            return bank.TryGetSpeakerColor(cue.Speaker, out var color) ? color : (Color?)null;
        }
    }
}
