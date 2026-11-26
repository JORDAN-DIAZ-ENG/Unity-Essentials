using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Essential.Debugging
{
    /// <summary>
    /// Which groups are pinned as floating panels, and where each panel sits.
    /// Saved to PlayerPrefs, so a debugging layout survives between play sessions:
    /// pin the frame stats once and they are there every time.
    /// </summary>
    internal static class DebugPins
    {
        const string PinnedPrefsKey = "Essential.Debug.Pinned";
        const string PositionPrefsPrefix = "Essential.Debug.Pin.";
        const char KeySeparator = '\n';

        static readonly List<string> _pinned = new List<string>();
        static readonly Dictionary<string, Vector2> _positions = new Dictionary<string, Vector2>();
        static bool _isLoaded;
        static bool _isDirty;

        /// <summary>Pinned keys in the order they were pinned, which is also their default stacking order.</summary>
        public static IReadOnlyList<string> Pinned
        {
            get
            {
                EnsureLoaded();
                return _pinned;
            }
        }

        /// <summary>True when no layout has ever been saved, so first-run defaults may apply.</summary>
        public static bool HasSavedLayout => PlayerPrefs.HasKey(PinnedPrefsKey);

        public static string KeyFor(string menu, string group) => group.Length > 0 ? menu + "/" + group : menu;

        public static void Pin(string key)
        {
            EnsureLoaded();
            key = Normalize(key);
            if (key.Length == 0 || _pinned.Contains(key)) return;

            _pinned.Add(key);
            _isDirty = true;
        }

        public static void Unpin(string key)
        {
            EnsureLoaded();
            if (_pinned.Remove(Normalize(key))) _isDirty = true;
        }

        public static bool IsPinned(string key)
        {
            EnsureLoaded();
            return _pinned.Contains(Normalize(key));
        }

        public static bool TryGetPosition(string key, out Vector2 position)
        {
            EnsureLoaded();
            return _positions.TryGetValue(key, out position);
        }

        public static void SetPosition(string key, Vector2 position)
        {
            if (_positions.TryGetValue(key, out var current) && (current - position).sqrMagnitude < 0.25f) return;

            _positions[key] = position;
            _isDirty = true;
        }

        /// <summary>Writes the layout if it changed. Called from Update, never every OnGUI pass.</summary>
        public static void SaveIfDirty()
        {
            if (!_isDirty) return;

            _isDirty = false;
            PlayerPrefs.SetString(PinnedPrefsKey, string.Join(KeySeparator.ToString(), _pinned));
            foreach (var pair in _positions)
                PlayerPrefs.SetString(PositionPrefsPrefix + pair.Key,
                    pair.Value.x.ToString("R", CultureInfo.InvariantCulture) + "," + pair.Value.y.ToString("R", CultureInfo.InvariantCulture));
        }

        static void EnsureLoaded()
        {
            if (_isLoaded) return;

            _isLoaded = true;
            string saved = PlayerPrefs.GetString(PinnedPrefsKey, string.Empty);
            foreach (var key in saved.Split(KeySeparator))
            {
                if (key.Length == 0 || _pinned.Contains(key)) continue;

                _pinned.Add(key);
                if (TryParsePosition(PlayerPrefs.GetString(PositionPrefsPrefix + key, string.Empty), out var position))
                    _positions[key] = position;
            }
        }

        static bool TryParsePosition(string text, out Vector2 position)
        {
            position = default;
            var parts = text.Split(',');
            return parts.Length == 2 &&
                   float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out position.x) &&
                   float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out position.y);
        }

        static string Normalize(string key) => (key ?? string.Empty).Trim().Trim('/');

        // Domain reload can be switched off in Enter Play Mode settings; the layout is
        // re-read from PlayerPrefs at the start of every session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _pinned.Clear();
            _positions.Clear();
            _isLoaded = false;
            _isDirty = false;
        }
    }
}
