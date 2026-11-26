using System;
using System.Collections.Generic;
using UnityEngine;

namespace Essential
{
    public enum GameSettingKind
    {
        Float,
        Bool,
        Choice,
    }

    /// <summary>
    /// One registered setting, for building a settings UI: read it, write it (which
    /// saves it), and its range or options. Register settings with <see cref="GameSettings"/>.
    /// </summary>
    public sealed class GameSetting
    {
        private const string PrefsPrefix = "Essential.Settings.";

        private Func<float> _getFloat;
        private Action<float> _setFloat;
        private Func<bool> _getBool;
        private Action<bool> _setBool;
        private Func<IReadOnlyList<string>> _getOptions;
        private Func<int> _getIndex;
        private Action<int> _setIndex;

        private GameSetting(string key, GameSettingKind kind, bool isPersistent)
        {
            Key = key;
            Kind = kind;
            IsPersistent = isPersistent;
        }

        public string Key { get; }
        public GameSettingKind Kind { get; }

        /// <summary>Whether the value survives a restart, through PlayerPrefs.</summary>
        public bool IsPersistent { get; }

        public float Min { get; private set; }
        public float Max { get; private set; }

        private string PrefsKey => PrefsPrefix + Key;

        internal static GameSetting ForFloat(string key, Func<float> get, Action<float> set, float min, float max, bool persist) =>
            new(key, GameSettingKind.Float, persist) { _getFloat = get, _setFloat = set, Min = Mathf.Min(min, max), Max = Mathf.Max(min, max) };

        internal static GameSetting ForBool(string key, Func<bool> get, Action<bool> set, bool persist) =>
            new(key, GameSettingKind.Bool, persist) { _getBool = get, _setBool = set };

        internal static GameSetting ForChoice(string key, Func<IReadOnlyList<string>> options, Func<int> get, Action<int> set, bool persist) =>
            new(key, GameSettingKind.Choice, persist) { _getOptions = options, _getIndex = get, _setIndex = set };

        public float GetFloat() => _getFloat();
        public bool GetBool() => _getBool();
        public IReadOnlyList<string> GetOptions() => _getOptions();
        public int GetIndex() => _getIndex();

        public void SetFloat(float value)
        {
            float clamped = Mathf.Clamp(value, Min, Max);
            _setFloat(clamped);
            if (IsPersistent) PlayerPrefs.SetFloat(PrefsKey, clamped);
        }

        public void SetBool(bool value)
        {
            _setBool(value);
            if (IsPersistent) PlayerPrefs.SetInt(PrefsKey, value ? 1 : 0);
        }

        public void SetIndex(int index)
        {
            _setIndex(index);

            // Saved by label rather than index: an option list such as screen
            // resolutions differs between machines, so an index would point at the
            // wrong entry after the list changes.
            IReadOnlyList<string> options = _getOptions();
            if (IsPersistent && index >= 0 && index < options.Count) PlayerPrefs.SetString(PrefsKey, options[index]);
        }

        /// <summary>Applies the saved value, if any, so settings take effect at startup rather than when a menu opens.</summary>
        internal void LoadSaved()
        {
            if (!IsPersistent || !PlayerPrefs.HasKey(PrefsKey)) return;

            switch (Kind)
            {
                case GameSettingKind.Float:
                    _setFloat(Mathf.Clamp(PlayerPrefs.GetFloat(PrefsKey), Min, Max));
                    break;
                case GameSettingKind.Bool:
                    _setBool(PlayerPrefs.GetInt(PrefsKey) != 0);
                    break;
                case GameSettingKind.Choice:
                    LoadSavedChoice();
                    break;
            }
        }

        internal void DeleteSaved()
        {
            if (IsPersistent) PlayerPrefs.DeleteKey(PrefsKey);
        }

        private void LoadSavedChoice()
        {
            string saved = PlayerPrefs.GetString(PrefsKey);
            IReadOnlyList<string> options = _getOptions();
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] != saved) continue;

                _setIndex(i);
                return;
            }
        }
    }
}
