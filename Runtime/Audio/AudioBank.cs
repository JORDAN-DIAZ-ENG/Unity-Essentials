using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Essential.Audio
{
    /// <summary>
    /// The project's audio database: every sound, addressed by a stable string key.
    ///
    /// The bank is a plain asset rather than a scene object, so nothing has to be
    /// dragged into a scene for audio to work. <see cref="AudioManager"/> finds it
    /// through <see cref="Resources"/> at <see cref="ResourcePath"/>.
    ///
    /// Keys come from folder names under the source folders and are turned into
    /// compile-time constants by the editor generator, so call sites read
    /// <c>AudioManager.PlaySfx(Sfx.FootstepsGrass)</c> with full autocomplete.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioBank", menuName = "Essential/Audio Bank")]
    public sealed class AudioBank : ScriptableObject
    {
        /// <summary>
        /// Where the runtime looks for the active bank. Relative to any Resources
        /// folder, so the asset belongs at <c>Assets/Resources/Essential/AudioBank.asset</c>.
        /// </summary>
        public const string ResourcePath = "Essential/AudioBank";

        [SerializeField] internal AudioEntry[] _sfx = new AudioEntry[0];
        [SerializeField] internal AudioEntry[] _bgm = new AudioEntry[0];
        [SerializeField] internal AudioEntry[] _voice = new AudioEntry[0];

        [Header("Mixing")]
        [Range(0f, 1f)]
        [SerializeField] internal float _masterVolume = 1f;
        [Range(0f, 1f)]
        [SerializeField] internal float _sfxVolume = 1f;
        [Range(0f, 1f)]
        [SerializeField] internal float _bgmVolume = 1f;
        [Range(0f, 1f)]
        [SerializeField] internal float _voiceVolume = 1f;

        [Tooltip("How many sound effects can overlap before the oldest one is cut off.")]
        [Range(1, 64)]
        [SerializeField] internal int _sfxVoiceCount = 16;

        [Tooltip("Optional. Leave empty to play straight out to the default mixer.")]
        [SerializeField] internal AudioMixerGroup _sfxMixerGroup;
        [SerializeField] internal AudioMixerGroup _bgmMixerGroup;
        [SerializeField] internal AudioMixerGroup _voiceMixerGroup;

        [Header("Voice Lines")]
        [Tooltip("Music volume while a voice line plays, as a fraction of its normal volume. 1 turns ducking off.")]
        [Range(0f, 1f)]
        [SerializeField] internal float _duckBgmTo = 0.35f;

        [Tooltip("Seconds the music takes to dip when a line starts and to recover after the last line.")]
        [Min(0f)]
        [SerializeField] internal float _duckFadeSeconds = 0.25f;

        [Tooltip("A line that follows a speaker is fully positional within this many metres of the listener.")]
        [Min(0f)]
        [SerializeField] internal float _voiceNearDistance = 5f;

        [Tooltip("Past this many metres a following line plays as plain 2D, so it is never too far away to hear.")]
        [Min(0f)]
        [SerializeField] internal float _voiceFarDistance = 20f;

        [Tooltip("Speaker names offered in the Voice Line Editor, and the colour each name shows in.")]
        [SerializeField] internal SpeakerStyle[] _speakers = new SpeakerStyle[0];

        [Header("Generation")]
        [Tooltip("Folder scanned for sound effects. Each subfolder becomes one sound; loose clips become one sound each.")]
        [SerializeField] internal string _sfxSourceFolder = "Assets/AudioBank/SFX";

        [Tooltip("Folder scanned for music. Each subfolder becomes one track; loose clips become one track each.")]
        [SerializeField] internal string _bgmSourceFolder = "Assets/AudioBank/BGM";

        [Tooltip("Folder scanned for voice lines. Each subfolder becomes one line and should hold exactly one clip; loose clips become one line each.")]
        [SerializeField] internal string _voiceSourceFolder = "Assets/AudioBank/Voicelines";

        [Tooltip("Where the generated Sfx/Bgm/Voice constant classes are written. Must live under Assets.")]
        [SerializeField] internal string _generatedScriptFolder = "Assets/Essential/Generated";

        [Tooltip("Optional namespace for the generated classes. Leave empty to put Sfx and Bgm in the global namespace.")]
        [SerializeField] internal string _generatedNamespace = "";

        [Tooltip("Rebuild automatically when clips are added to or removed from the source folders.")]
        [SerializeField] internal bool _rebuildOnAudioImport = true;

        Dictionary<string, AudioEntry> _sfxLookup;
        Dictionary<string, AudioEntry> _bgmLookup;
        Dictionary<string, AudioEntry> _voiceLookup;

        public IReadOnlyList<AudioEntry> SfxEntries => _sfx;
        public IReadOnlyList<AudioEntry> BgmEntries => _bgm;
        public IReadOnlyList<AudioEntry> VoiceEntries => _voice;

        public float MasterVolume => _masterVolume;
        public float SfxVolume => _sfxVolume;
        public float BgmVolume => _bgmVolume;
        public float VoiceVolume => _voiceVolume;
        public int SfxVoiceCount => _sfxVoiceCount;
        public AudioMixerGroup SfxMixerGroup => _sfxMixerGroup;
        public AudioMixerGroup BgmMixerGroup => _bgmMixerGroup;
        public AudioMixerGroup VoiceMixerGroup => _voiceMixerGroup;

        public float DuckBgmTo => _duckBgmTo;
        public float DuckFadeSeconds => _duckFadeSeconds;
        public float VoiceNearDistance => _voiceNearDistance;
        public float VoiceFarDistance => Mathf.Max(_voiceNearDistance, _voiceFarDistance);
        public IReadOnlyList<SpeakerStyle> Speakers => _speakers;

        /// <summary>The colour set for a speaker name. False when the name is empty or not on the list.</summary>
        public bool TryGetSpeakerColor(string speaker, out Color color)
        {
            color = default;
            if (string.IsNullOrEmpty(speaker) || _speakers == null) return false;

            foreach (var style in _speakers)
            {
                if (style._name != speaker) continue;

                color = style.Color;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Looks up a sound effect. Returns null for unknown keys; callers are
        /// expected to warn rather than throw, because a missing sound should never
        /// take down a jam build mid-playtest.
        /// </summary>
        public AudioEntry GetSfx(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            EnsureLookups();
            return _sfxLookup.TryGetValue(key, out var entry) ? entry : null;
        }

        /// <summary>Looks up a music track. Returns null for unknown keys.</summary>
        public AudioEntry GetBgm(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            EnsureLookups();
            return _bgmLookup.TryGetValue(key, out var entry) ? entry : null;
        }

        /// <summary>Looks up a voice line. Returns null for unknown keys.</summary>
        public AudioEntry GetVoice(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            EnsureLookups();
            return _voiceLookup.TryGetValue(key, out var entry) ? entry : null;
        }

        void OnEnable() => InvalidateLookups();

        void OnValidate() => InvalidateLookups();

        internal void InvalidateLookups()
        {
            _sfxLookup = null;
            _bgmLookup = null;
            _voiceLookup = null;
        }

        void EnsureLookups()
        {
            if (_sfxLookup != null) return;

            _sfxLookup = BuildLookup(_sfx);
            _bgmLookup = BuildLookup(_bgm);
            _voiceLookup = BuildLookup(_voice);
        }

        static Dictionary<string, AudioEntry> BuildLookup(AudioEntry[] entries)
        {
            var lookup = new Dictionary<string, AudioEntry>(
                entries == null ? 0 : entries.Length);

            if (entries == null) return lookup;

            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry._key)) continue;
                lookup[entry._key] = entry;
            }

            return lookup;
        }
    }
}
