using UnityEngine;

namespace Essential.Audio
{
    /// <summary>
    /// Plays a sound without writing a script for it. Drop it on a button and hook
    /// <see cref="Play"/> to onClick, or set <see cref="_playOn"/> so a pickup makes
    /// its noise the moment it spawns. Set the kind to Voice Line to queue a line
    /// with its subtitles instead, such as from a dialogue zone's enter event.
    ///
    /// The sound field draws as a searchable dropdown of everything in the bank.
    /// </summary>
    [AddComponentMenu("Essential/Audio/Audio Trigger")]
    public sealed class AudioTrigger : MonoBehaviour
    {
        /// <summary>Which lifecycle moment fires the sound, if any.</summary>
        public enum TriggerMoment
        {
            /// <summary>Nothing automatic. Call <see cref="Play"/> yourself.</summary>
            Manual,
            Awake,
            Start,
            OnEnable,
            OnDisable,
            OnDestroy
        }

        /// <summary>Whether the trigger plays a sound effect or queues a voice line.</summary>
        public enum SoundKind
        {
            SoundEffect,
            /// <summary>Queued behind any line already playing, with its subtitles.</summary>
            VoiceLine
        }

        [SerializeField] SoundKind _kind = SoundKind.SoundEffect;

        [SerializeField] SfxRef _sound;

        [SerializeField] VoiceRef _voice;

        [Tooltip("When the sound fires. Leave on Manual to drive it from a UnityEvent or from code.")]
        [SerializeField] TriggerMoment _playOn = TriggerMoment.Manual;

        [Range(0f, 2f)]
        [SerializeField] float _volume = 1f;

        [Tooltip("Sound effect: play at this object's position so it pans and attenuates with distance. " +
                 "Voice line: play from this object, positional up close and plain 2D far away.")]
        [SerializeField] bool _positional;

        [Tooltip("Voice lines only: play this line once, then ignore later calls, such as a dialogue zone the player walks back into. " +
                 "Resets when the object is loaded again.")]
        [SerializeField] bool _playOnce;

        bool _hasPlayed;

        public SoundKind Kind
        {
            get => _kind;
            set => _kind = value;
        }

        /// <summary>The sound effect this trigger plays. Assign to swap it at runtime.</summary>
        public SfxRef Sound
        {
            get => _sound;
            set => _sound = value;
        }

        /// <summary>The voice line this trigger queues when its kind is <see cref="SoundKind.VoiceLine"/>.</summary>
        public VoiceRef Voice
        {
            get => _voice;
            set => _voice = value;
        }

        void Awake()
        {
            if (_playOn == TriggerMoment.Awake) Play();
        }

        void Start()
        {
            if (_playOn == TriggerMoment.Start) Play();
        }

        void OnEnable()
        {
            if (_playOn == TriggerMoment.OnEnable) Play();
        }

        void OnDisable()
        {
            if (_playOn == TriggerMoment.OnDisable) Play();
        }

        void OnDestroy()
        {
            // A sound fired here outlives this object because the pooled voice lives
            // on the persistent audio runtime, so destruction stingers work.
            if (_playOn == TriggerMoment.OnDestroy) Play();
        }

        /// <summary>Fires the sound or queues the voice line. Safe to wire directly to a UnityEvent.</summary>
        public void Play()
        {
            if (_kind == SoundKind.VoiceLine)
            {
                PlayVoiceLine();
                return;
            }

            if (_sound.IsEmpty) return;

            if (_positional)
                AudioManager.PlaySfxAt(_sound, transform.position, _volume);
            else
                AudioManager.PlaySfx(_sound, _volume);
        }

        void PlayVoiceLine()
        {
            if (_voice.IsEmpty) return;
            if (_playOnce && _hasPlayed) return;

            _hasPlayed = true;
            AudioManager.PlayVoice(_voice, _positional ? transform : null, _volume);
        }
    }
}
