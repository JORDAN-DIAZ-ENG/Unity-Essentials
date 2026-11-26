using UnityEngine;

namespace Essential.Audio
{
    /// <summary>
    /// A looping sound effect started by <see cref="AudioManager.StartLoop"/>, such
    /// as an engine, a tread rumble or a charging beam. Drive it every frame:
    ///
    /// <code>
    /// SfxLoop engine = AudioManager.StartLoop(Sfx.ForkliftIdle, transform, fadeIn: 0.2f);
    /// engine.Pitch = Mathf.Lerp(0.8f, 1.6f, rpm);
    /// engine.Volume = throttle;
    /// engine.Stop(fadeOut: 0.3f);
    /// </code>
    ///
    /// Loops play on their own sources, never on the one-shot voices, so a burst of
    /// effects can never steal a loop and a pile of loops can never silence effects.
    ///
    /// Once <see cref="Stop"/> has been called (or the loop stopped itself because
    /// its follow target was destroyed) every member is a harmless no-op, so a stale
    /// reference can never touch the source after it has been handed to another loop.
    /// </summary>
    public sealed class SfxLoop
    {
        readonly AudioRuntime _runtime;
        float _pitch = 1f;
        float _volume;

        internal SfxLoop(AudioRuntime runtime, string key, AudioSource source, Transform followTarget,
                         float entryPitch, float entryVolume, float volume)
        {
            _runtime = runtime;
            Key = key;
            Source = source;
            FollowTarget = followTarget;
            HasFollowTarget = followTarget != null;
            EntryPitch = entryPitch;
            EntryVolume = entryVolume;
            _volume = Mathf.Max(0f, volume);
        }

        /// <summary>The sound this loop was started with.</summary>
        public string Key { get; }

        /// <summary>
        /// True until <see cref="Stop"/> is called or the loop stops itself. A loop
        /// that is fading out after Stop already reports false.
        /// </summary>
        public bool IsPlaying => !IsStopRequested && Source != null;

        /// <summary>
        /// The loop's own pitch, 1 by default. It multiplies the pitch the bank entry
        /// rolled when the loop started, and any warp from
        /// <see cref="AudioManager.SetWarp"/> is applied on top, so setting this
        /// every frame never fights a hitstop or slow motion.
        /// </summary>
        public float Pitch
        {
            get => _pitch;
            set
            {
                if (!IsPlaying) return;

                _pitch = value;
                _runtime.RefreshLoopPitch(this);
            }
        }

        /// <summary>
        /// The loop's own volume. The source plays at
        /// <c>Volume * MasterVolume * SfxVolume * entry volume</c>, and changes to the
        /// global volumes reach a playing loop straight away.
        /// </summary>
        public float Volume
        {
            get => _volume;
            set
            {
                if (!IsPlaying) return;

                _volume = Mathf.Max(0f, value);
                _runtime.RefreshLoopVolume(this);
            }
        }

        /// <summary>
        /// Stops the loop, fading it out first over unscaled seconds. The loop
        /// reports not playing at once; its source goes back to the pool when the
        /// fade lands. Safe to call more than once.
        /// </summary>
        public void Stop(float fadeOut = 0f)
        {
            if (!IsPlaying) return;

            _runtime.StopLoop(this, fadeOut);
        }

        internal AudioSource Source { get; set; }
        internal Transform FollowTarget { get; }
        internal bool HasFollowTarget { get; }
        internal float EntryPitch { get; }
        internal float EntryVolume { get; }
        internal bool IsStopRequested { get; set; }

        /// <summary>0 to 1, multiplied into the volume while fading in or out.</summary>
        internal float Fade { get; set; } = 1f;

        internal float FadeTarget { get; set; } = 1f;
        internal float FadePerSecond { get; set; }
    }
}
