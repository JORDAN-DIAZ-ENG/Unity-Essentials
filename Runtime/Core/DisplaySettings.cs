using System.Collections.Generic;
using UnityEngine;

namespace Essential
{
    /// <summary>
    /// Registers the display settings every PC game's options screen has:
    /// fullscreen, resolution, vsync and quality level.
    /// </summary>
    internal static class DisplaySettings
    {
        static readonly List<string> _resolutionLabels = new List<string>();
        static readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

        // BeforeSceneLoad, so saved values such as quality level apply before the
        // first scene renders.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            CollectResolutions();

            // Unity remembers fullscreen and resolution itself, so only vsync and
            // quality are saved here.
            GameSettings.Bool(SettingKeys.Fullscreen, () => Screen.fullScreen, value => Screen.fullScreen = value, persist: false);
            GameSettings.Choice(SettingKeys.Resolution, () => _resolutionLabels, CurrentResolutionIndex, ApplyResolution, persist: false);
            GameSettings.Bool(SettingKeys.VSync, () => QualitySettings.vSyncCount > 0, value => QualitySettings.vSyncCount = value ? 1 : 0);
            GameSettings.Choice(SettingKeys.Quality, () => QualitySettings.names, QualitySettings.GetQualityLevel,
                                index => QualitySettings.SetQualityLevel(index, true));
        }

        // Screen.resolutions lists every refresh rate separately; a menu wants each
        // size once, largest first.
        static void CollectResolutions()
        {
            _resolutions.Clear();
            _resolutionLabels.Clear();

            foreach (var resolution in Screen.resolutions)
            {
                var size = new Vector2Int(resolution.width, resolution.height);
                if (!_resolutions.Contains(size)) _resolutions.Add(size);
            }

            _resolutions.Sort((a, b) => (b.x * b.y).CompareTo(a.x * a.y));
            foreach (var size in _resolutions) _resolutionLabels.Add($"{size.x} x {size.y}");
        }

        static int CurrentResolutionIndex()
        {
            int index = _resolutions.IndexOf(new Vector2Int(Screen.width, Screen.height));
            return Mathf.Max(0, index);
        }

        static void ApplyResolution(int index)
        {
            if (index < 0 || index >= _resolutions.Count) return;

            var size = _resolutions[index];
            Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
        }
    }
}
