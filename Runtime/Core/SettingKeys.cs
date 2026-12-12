namespace Essential
{
    /// <summary>
    /// The setting keys the package registers with <see cref="GameSettings"/>. Display
    /// keys always exist; audio, subtitle and juice keys exist when those modules are installed.
    /// </summary>
    public static class SettingKeys
    {
        public const string Fullscreen = "display.fullscreen";
        public const string VSync = "display.vsync";
        public const string Resolution = "display.resolution";
        public const string Quality = "display.quality";

        public const string MasterVolume = "audio.master";
        public const string EffectsVolume = "audio.effects";
        public const string MusicVolume = "audio.music";
        public const string VoiceVolume = "audio.voice";

        public const string Subtitles = "ui.subtitles";
        public const string SubtitleSize = "ui.subtitleSize";

        public const string ShakeIntensity = "juice.shake";
        public const string Hitstop = "juice.hitstop";
    }
}
