using UnityEngine;

namespace Essential.Audio
{
    /// <summary>
    /// A looping sound effect you create once and play, stop and steer as often as
    /// you like, for engines, tread rumble, hydraulics or a reverse beeper:
    ///
    /// <code>
    /// readonly SfxLoop _engine = new SfxLoop(Sfx.ForkliftIdle);              // 2D
    /// readonly SfxLoop _hum = new SfxLoop(Sfx.MachineHum, new Vector3(4, 0, 2)); // at a point
    /// readonly SfxLoop _beeper = new SfxLoop(Sfx.ReverseBeep, transform);     // follows a transform
    ///
    /// _engine.Play(fadeIn: 0.2f);
    /// _engine.Pitch = Mathf.Lerp(0.8f, 1.6f, rpm);
    /// _beeper.SetPlaying(isReversing, fadeSeconds: 0.05f);
    /// </code>
    ///
    /// A loop holds a pooled source only while it plays, and loop sources are
    /// separate from the one-shot voices, so neither kind can steal from or starve
    /// the other. A missing or empty sound warns once and then does nothing, so a
    /// loop never has to be null-checked.
    /// </summary>
    public sealed class SfxLoop
    {
        Transform _followTarget;
        bool _hasFollowTarget;
        Vector3? _position;
        float _volume = 1f;
        float _pitch = 1f;
        float? _dopplerLevel;
        Vector2? _hearingRange;
        float _muffle;
        bool _hasWarnedCannotPlay;
        LoopPlayback _playback;

        /// <summary>A 2D loop, heard the same wherever the listener is.</summary>
        public SfxLoop(SfxRef sound) => Sound = sound;

        /// <summary>A 3D loop that follows a transform. Null makes it 2D.</summary>
        public SfxLoop(SfxRef sound, Transform followTarget) : this(sound) => FollowTarget = followTarget;

        /// <summary>A 3D loop at a fixed point in the world.</summary>
        public SfxLoop(SfxRef sound, Vector3 position) : this(sound) => Position = position;

        /// <summary>The sound this loop plays.</summary>
        public SfxRef Sound { get; }

        /// <summary>Which variant of the sound to play. Leave at -1 to pick at random on each play.</summary>
        public int ClipIndex { get; set; } = -1;

        /// <summary>
        /// The transform the loop plays at, in 3D, tracked every frame. Setting it
        /// clears <see cref="Position"/>; setting null (with no position) makes the
        /// loop 2D. If the transform is destroyed the loop stops, and further plays
        /// do nothing until a new target (or null) is assigned. Takes effect live.
        /// </summary>
        public Transform FollowTarget
        {
            get => _followTarget;
            set
            {
                _followTarget = value;
                _hasFollowTarget = value != null;
                if (_hasFollowTarget) _position = null;
                RefreshPlacement();
            }
        }

        /// <summary>
        /// A fixed world point the loop plays at, in 3D. Setting it clears
        /// <see cref="FollowTarget"/>; setting null (with no target) makes the loop
        /// 2D. Takes effect live.
        /// </summary>
        public Vector3? Position
        {
            get => _position;
            set
            {
                _position = value;
                if (value.HasValue)
                {
                    _followTarget = null;
                    _hasFollowTarget = false;
                }

                RefreshPlacement();
            }
        }

        /// <summary>True when the loop plays in 3D, at a follow target or a fixed position.</summary>
        public bool IsPositional => _hasFollowTarget || _position.HasValue;

        /// <summary>
        /// The loop's own volume, 1 by default. It is kept between plays and mixed
        /// live as <c>Volume * MasterVolume * SfxVolume * entry volume</c>.
        /// </summary>
        public float Volume
        {
            get => _volume;
            set
            {
                _volume = Mathf.Max(0f, value);
                if (IsPlaying) _playback.Runtime.RefreshLoopVolume(_playback);
            }
        }

        /// <summary>
        /// The loop's own pitch, 1 by default. It multiplies the pitch the bank entry
        /// rolls on each play, is kept between plays, and any warp from
        /// <see cref="AudioManager.SetWarp"/> applies on top.
        /// </summary>
        public float Pitch
        {
            get => _pitch;
            set
            {
                _pitch = value;
                if (IsPlaying) _playback.Runtime.RefreshLoopPitch(_playback);
            }
        }

        /// <summary>
        /// Doppler pitch shift for this loop: 0 is off, 1 is Unity's realistic
        /// amount. Leave null to use the sound's own setting on the bank, which is
        /// off unless tuned. It is kept between plays and applied live.
        /// </summary>
        public float? DopplerLevel
        {
            get => _dopplerLevel;
            set
            {
                _dopplerLevel = value.HasValue ? Mathf.Max(0f, value.Value) : (float?)null;
                if (IsPlaying) _playback.Runtime.RefreshLoopDoppler(_playback);
            }
        }

        /// <summary>
        /// How far a positional loop carries, in meters: full volume within
        /// <c>x</c>, fading linearly to silence at <c>y</c>. Use it for a machine
        /// hum or a fan that should fill its own corner and not the whole level.
        /// Leave null for Unity's default falloff, which is loud only up close but
        /// stays faintly audible out to 500 m. It is kept between plays and
        /// applied live.
        /// </summary>
        public Vector2? HearingRange
        {
            get => _hearingRange;
            set
            {
                _hearingRange = value.HasValue ? ClampRange(value.Value) : (Vector2?)null;
                if (IsPlaying) _playback.Runtime.RefreshLoopHearingRange(_playback);
            }
        }

        /// <summary>
        /// How muffled the loop sounds, from 0 (clear) to 1 (heard through a wall).
        /// It cuts the high frequencies, so ease it in and out over a few frames
        /// rather than snapping. A warp from <see cref="AudioManager.SetWarp"/>
        /// still applies; whichever cuts more wins. It is kept between plays and
        /// applied live.
        /// </summary>
        public float Muffle
        {
            get => _muffle;
            set
            {
                _muffle = Mathf.Clamp01(value);
                if (IsPlaying) _playback.Runtime.RefreshLoopMuffle(_playback);
            }
        }

        static Vector2 ClampRange(Vector2 range)
        {
            var full = Mathf.Max(0.01f, range.x);
            return new Vector2(full, Mathf.Max(full + 0.01f, range.y));
        }

        /// <summary>True from <see cref="Play"/> until <see cref="Stop"/>, even while fading in. False during a fade-out.</summary>
        public bool IsPlaying => _playback != null && _playback.Source != null;

        /// <summary>Starts the loop, fading up over unscaled seconds. Does nothing if it is already playing.</summary>
        public void Play(float fadeIn = 0f)
        {
            if (IsPlaying) return;
            if (HasLostFollowTarget) return;

            _playback = null;

            var entry = AudioManager.FindSfx(Sound, warn: !_hasWarnedCannotPlay);
            if (entry == null)
            {
                _hasWarnedCannotPlay = true;
                return;
            }

            var runtime = AudioRuntime.Get();
            if (runtime == null) return;

            _playback = runtime.StartLoop(this, entry, fadeIn);
            if (_playback == null) WarnOnceNoClip();
        }

        /// <summary>
        /// Stops the loop, fading down over unscaled seconds. The loop can be played
        /// again straight away, even mid fade. Does nothing if it is not playing.
        /// </summary>
        public void Stop(float fadeOut = 0f)
        {
            var playback = _playback;
            _playback = null;
            if (playback == null || playback.Source == null) return;

            playback.Runtime.StopLoop(playback, fadeOut);
        }

        /// <summary>Plays or stops the loop to match a condition. Safe to call every frame.</summary>
        public void SetPlaying(bool shouldPlay, float fadeSeconds = 0f)
        {
            if (shouldPlay) Play(fadeSeconds);
            else Stop(fadeSeconds);
        }

        internal bool HasLostFollowTarget => _hasFollowTarget && _followTarget == null;

        /// <summary>The source the current play borrowed, or null when not playing. For tests and debugging.</summary>
        internal AudioSource CurrentSource => _playback != null ? _playback.Source : null;

        /// <summary>Called by the runtime when a playback ends without Stop, such as when its target is destroyed.</summary>
        internal void ForgetPlayback(LoopPlayback playback)
        {
            if (_playback == playback) _playback = null;
        }

        void RefreshPlacement()
        {
            if (IsPlaying) _playback.Runtime.PlaceLoop(_playback);
        }

        void WarnOnceNoClip()
        {
            if (_hasWarnedCannotPlay) return;

            _hasWarnedCannotPlay = true;
            Debug.LogWarning($"[Essential.Audio] Sound effect '{Sound.Key}' has no clip at index {ClipIndex}.");
        }
    }
}
