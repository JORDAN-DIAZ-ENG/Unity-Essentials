using Essential.Audio;
using UnityEngine;

namespace Essential.Debugging.AudioTools
{
    /// <summary>
    /// Adds an Audio menu to the debug bar: live volume sliders, a muffle test, and a
    /// searchable browser that plays any sound or track in the bank, so a sound can be
    /// auditioned in game without wiring it to anything.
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

#if UNITY_EDITOR || DEVELOPMENT_BUILD || ESSENTIAL_DEBUG_MENU
            DebugMenu.BuiltInSlider("Audio/Volume/Master", () => AudioManager.MasterVolume, value => AudioManager.MasterVolume = value, 0f, 1f);
            DebugMenu.BuiltInSlider("Audio/Volume/Effects", () => AudioManager.SfxVolume, value => AudioManager.SfxVolume = value, 0f, 1f);
            DebugMenu.BuiltInSlider("Audio/Volume/Music", () => AudioManager.BgmVolume, value => AudioManager.BgmVolume = value, 0f, 1f);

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
            GUILayout.Label("Effects");
            foreach (var entry in bank.SfxEntries)
            {
                if (Matches(entry.Key) && GUILayout.Button(entry.Key)) AudioManager.PlaySfx(entry.Key);
            }

            GUILayout.EndScrollView();
        }

        static bool Matches(string key)
        {
            return _search.Length == 0 || key.IndexOf(_search, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
