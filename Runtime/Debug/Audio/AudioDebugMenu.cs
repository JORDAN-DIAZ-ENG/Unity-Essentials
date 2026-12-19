using Essential.Audio;
using UnityEngine;

namespace Essential.Debugging.AudioTools
{
    /// <summary>
    /// Adds an Audio menu to the debug bar: live volume sliders, a muffle test, the
    /// voice line queue with skip and stop, and a searchable browser that plays any
    /// sound, track or voice line in the bank, so it can be auditioned in game
    /// without wiring it to anything.
    /// </summary>
    internal static class AudioDebugMenu
    {
        const float ManualMuffleCutoffHz = 800f;
        const float BrowserHeight = 360f;
        const float MusicFadeSeconds = 0.5f;

        static string _search = string.Empty;
        static Vector2 _scroll;

        // AfterAssembliesLoaded runs after the core's SubsystemRegistration reset, so
        // these registrations survive it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register()
        {
            _search = string.Empty;
            _scroll = Vector2.zero;

#if UNITY_EDITOR || DEVELOPMENT_BUILD || UNITY_7000_0_OR_NEWER || ESSENTIAL_DEBUG_MENU
            DebugMenu.BuiltInSlider("Audio/Volume/Master", () => AudioManager.MasterVolume, value => AudioManager.MasterVolume = value, 0f, 1f);
            DebugMenu.BuiltInSlider("Audio/Volume/Effects", () => AudioManager.SfxVolume, value => AudioManager.SfxVolume = value, 0f, 1f);
            DebugMenu.BuiltInSlider("Audio/Volume/Music", () => AudioManager.BgmVolume, value => AudioManager.BgmVolume = value, 0f, 1f);
            DebugMenu.BuiltInSlider("Audio/Volume/Voice", () => AudioManager.VoiceVolume, value => AudioManager.VoiceVolume = value, 0f, 1f);

            DebugMenu.BuiltInButton("Audio/Voice/Skip line", AudioManager.SkipVoice);
            DebugMenu.BuiltInButton("Audio/Voice/Stop and clear queue", AudioManager.StopVoice);
            DebugMenu.BuiltInWatch("Audio/Voice/Playing", CurrentVoiceDescription);
            DebugMenu.BuiltInWatch("Audio/Voice/Subtitle", () => AudioManager.CurrentVoiceCue?.Text ?? "-");
            DebugMenu.BuiltInWatch("Audio/Voice/Queue", QueueDescription);

            DebugMenu.BuiltInPanel("Audio/Sound browser", DrawBrowser);
            DebugMenu.BuiltInButton("Audio/Music/Stop", () => AudioManager.StopBgm(MusicFadeSeconds));
            DebugMenu.BuiltInButton("Audio/Music/Pause", AudioManager.PauseBgm);
            DebugMenu.BuiltInButton("Audio/Music/Resume", AudioManager.ResumeBgm);

            DebugMenu.BuiltInToggle("Audio/Warp/Muffle everything",
                () => AudioManager.IsWarped,
                value =>
                {
                    if (value) AudioManager.SetWarp(1f, ManualMuffleCutoffHz, warpNewSounds: true);
                    else AudioManager.ClearWarp();
                });

            DebugMenu.BuiltInWatch("Audio/State/Bank", () => AudioManager.Bank != null ? AudioManager.Bank.name : "none");
            DebugMenu.BuiltInWatch("Audio/State/Music playing", () => AudioManager.IsBgmPlaying);
            DebugMenu.BuiltInWatch("Audio/State/Warped", () => AudioManager.IsWarped);
#endif
        }

        static void DrawBrowser()
        {
            var bank = AudioManager.Bank;
            if (bank == null)
            {
                GUILayout.Label("No AudioBank. Run Tools > Essential > Audio > Set Up Audio.");
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", GUILayout.ExpandWidth(false));
            _search = GUILayout.TextField(_search);
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(BrowserHeight));

            GUILayout.Label("Music");
            foreach (var entry in bank.BgmEntries)
            {
                if (Matches(entry.Key) && GUILayout.Button(entry.Key)) AudioManager.PlayBgm(entry.Key, fadeIn: MusicFadeSeconds, fadeOut: MusicFadeSeconds);
            }

            GUILayout.Space(8f);
            GUILayout.Label("Voice lines (queued)");
            foreach (var entry in bank.VoiceEntries)
            {
                if (Matches(entry.Key) && GUILayout.Button(entry.Key)) AudioManager.PlayVoice(entry.Key);
            }

            GUILayout.Space(8f);
            GUILayout.Label("Effects");
            foreach (var entry in bank.SfxEntries)
            {
                if (Matches(entry.Key) && GUILayout.Button(entry.Key)) AudioManager.PlaySfx(entry.Key);
            }

            GUILayout.EndScrollView();
        }

        static string CurrentVoiceDescription()
        {
            var line = AudioManager.CurrentVoice;
            if (line == null) return "-";

            var clip = line.GetClip(0);
            var length = clip != null ? clip.length : 0f;
            return $"{line.Key}  {AudioManager.CurrentVoiceTime:0.0} / {length:0.0} s";
        }

        static string QueueDescription()
        {
            if (AudioManager.VoiceQueueCount == 0) return "empty";

            var keys = new System.Text.StringBuilder();
            foreach (var line in AudioManager.QueuedVoices)
            {
                if (keys.Length > 0) keys.Append(", ");
                keys.Append(line.Key);
            }

            return keys.ToString();
        }

        static bool Matches(string key)
        {
            return _search.Length == 0 || key.IndexOf(_search, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
