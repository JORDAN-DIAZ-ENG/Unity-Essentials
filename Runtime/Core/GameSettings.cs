using System;
using System.Collections.Generic;
using UnityEngine;

namespace Essential
{
    /// <summary>
    /// The game's settings by key, saved to PlayerPrefs. One line registers a setting,
    /// and its saved value applies straight away, so a volume or quality level chosen
    /// last session is in effect before any menu opens:
    ///
    /// <code>
    /// GameSettings.Float("game.difficulty", () => _difficulty, v => _difficulty = v, 0f, 2f);
    /// GameSettings.Bool("game.subtitles", () => _subtitles, v => _subtitles = v);
    /// </code>
    ///
    /// Settings screens find settings by key (Essential.Menu's MenuBinding does this
    /// with no code). The package registers display settings, and the audio and juice
    /// settings when those modules are installed: see <see cref="SettingKeys"/>.
    /// </summary>
    public static class GameSettings
    {
        private static readonly Dictionary<string, GameSetting> _settings = new();

        /// <summary>A number in a range, for sliders.</summary>
        public static void Float(string key, Func<float> get, Action<float> set, float min, float max, bool persist = true)
        {
            Register(GameSetting.ForFloat(key, get, set, min, max, persist));
        }

        /// <summary>An on/off value, for toggles.</summary>
        public static void Bool(string key, Func<bool> get, Action<bool> set, bool persist = true)
        {
            Register(GameSetting.ForBool(key, get, set, persist));
        }

        /// <summary>One of a list of named options, saved by name so a changed list (such as screen resolutions) still finds it.</summary>
        public static void Choice(string key, Func<IReadOnlyList<string>> options, Func<int> get, Action<int> set, bool persist = true)
        {
            Register(GameSetting.ForChoice(key, options, get, set, persist));
        }

        /// <summary>The setting registered under <paramref name="key"/>, or null.</summary>
        public static GameSetting Find(string key)
        {
            if (key == null) return null;

            return _settings.TryGetValue(key, out GameSetting setting) ? setting : null;
        }

        public static bool IsRegistered(string key) => Find(key) != null;

        /// <summary>Forgets every saved setting, for a "Reset to defaults" button. Live values are untouched until the next launch.</summary>
        public static void DeleteSaved()
        {
            foreach (GameSetting setting in _settings.Values) setting.DeleteSaved();
            PlayerPrefs.Save();
        }

        private static void Register(GameSetting setting)
        {
            if (string.IsNullOrEmpty(setting.Key)) return;

            _settings[setting.Key] = setting;
            setting.LoadSaved();
        }

        // Domain reload can be switched off in Enter Play Mode settings; registrations
        // happen again in a later initialization phase.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _settings.Clear();
    }
}
