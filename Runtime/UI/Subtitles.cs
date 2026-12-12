using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// The subtitle line at the bottom of the screen. With Essential.Audio installed,
    /// voice lines drive it on their own; call it yourself for a cutscene or for a
    /// game without recorded voice:
    ///
    /// <code>
    /// Subtitles.Show("Get to the ship!", speaker: "Captain");
    /// Subtitles.Show("Hurry!", seconds: 2f);
    /// Subtitles.Hide();
    /// </code>
    ///
    /// It sits under menus, so a pause screen covers it. Whether subtitles show and
    /// how big they are are game settings (see <see cref="SettingKeys"/>).
    /// </summary>
    public static class Subtitles
    {
        static readonly string[] SizeNames = { "Small", "Medium", "Large" };

        static bool _enabled = true;
        static SubtitleSize _size = SubtitleSize.Medium;

        /// <summary>Whether subtitles show at all. Turning it back on shows the current line again.</summary>
        public static bool Enabled
        {
            get => _enabled;
            set => _enabled = value;
        }

        /// <summary>How big subtitles are drawn. Changes apply to the line on screen straight away.</summary>
        public static SubtitleSize Size
        {
            get => _size;
            set
            {
                _size = value;

                var runtime = UIRuntime.Existing;
                if (runtime != null) runtime.Subtitles.Restyle();
            }
        }

        /// <summary>True while a line is up, even if subtitles are turned off.</summary>
        public static bool IsShowing
        {
            get
            {
                var runtime = UIRuntime.Existing;
                return runtime != null && runtime.Subtitles.HasLine;
            }
        }

        /// <summary>Shows a line, replacing the one on screen.</summary>
        /// <param name="line">The words. TextMeshPro rich text works, such as &lt;i&gt; for italics.</param>
        /// <param name="speaker">Shown in bold before the line. Leave null for no name.</param>
        /// <param name="speakerColor">The name's colour. Leave null for the theme's accent colour.</param>
        /// <param name="seconds">Real-time seconds before it hides itself. 0 keeps it up until <see cref="Hide"/>.</param>
        public static void Show(string line, string speaker = null, Color? speakerColor = null, float seconds = 0f)
        {
            if (string.IsNullOrEmpty(line)) return;

            var runtime = UIRuntime.Get();
            if (runtime != null) runtime.Subtitles.Show(line, speaker, speakerColor, seconds);
        }

        /// <summary>Fades the line out.</summary>
        public static void Hide()
        {
            var runtime = UIRuntime.Existing;
            if (runtime != null) runtime.Subtitles.Hide();
        }

        // BeforeSceneLoad: saved settings apply before the first line can show.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSettings()
        {
            GameSettings.Bool(SettingKeys.Subtitles, () => Enabled, value => Enabled = value);
            GameSettings.Choice(SettingKeys.SubtitleSize, () => SizeNames, () => (int)Size,
                                index => Size = (SubtitleSize)Mathf.Clamp(index, 0, SizeNames.Length - 1));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _enabled = true;
            _size = SubtitleSize.Medium;
        }
    }
}
