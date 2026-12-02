using System;
using System.Collections.Generic;
using UnityEngine;

namespace Essential
{
    /// <summary>
    /// The one owner of <see cref="Time.timeScale"/>, so pause menus, debug tools and
    /// hit effects never undo each other. Three layers combine:
    ///
    /// - <see cref="Scale"/>: the game's own speed, such as a lasting slow-motion power-up.
    /// - Pauses: any open request holds time at 0. Each pauser resumes only its own
    ///   request, so closing a pause menu cannot unpause the debug menu's pause.
    /// - Effects: hitstop and slow motion from Essential.Juice, multiplied on top and
    ///   handed back intact when they end.
    ///
    /// <code>
    /// GameTime.Scale = 0.5f;                 // half speed
    /// GameTime.Pause(this);                  // hold time
    /// GameTime.Resume(this);
    /// </code>
    ///
    /// Write these rather than <see cref="Time.timeScale"/>, which is rewritten whenever
    /// any layer changes.
    /// </summary>
    public static class GameTime
    {
        // Unity rejects time scales above this.
        private const float MaxScale = 100f;

        private static readonly HashSet<object> _pauseRequests = new();
        private static float _scale = 1f;
        private static float _effectScale = 1f;

        /// <summary>The game's own time scale, 0 to 100. Pausing and effects apply on top without changing it.</summary>
        public static float Scale
        {
            get => _scale;
            set
            {
                _scale = Mathf.Clamp(value, 0f, MaxScale);
                Apply();
            }
        }

        /// <summary>True while anything holds the game paused.</summary>
        public static bool IsPaused => _pauseRequests.Count > 0;

        /// <summary>
        /// Holds time at 0 until <paramref name="requester"/> resumes. Pausing again with
        /// the same requester does nothing. Use a long-lived key (the pausing object, or a
        /// static readonly object): a requester destroyed without resuming keeps the game paused.
        /// </summary>
        public static void Pause(object requester)
        {
            if (requester == null) throw new ArgumentNullException(nameof(requester));
            if (_pauseRequests.Add(requester)) Apply();
        }

        /// <summary>Withdraws <paramref name="requester"/>'s pause. Time runs again once no pause remains.</summary>
        public static void Resume(object requester)
        {
            if (requester != null && _pauseRequests.Remove(requester)) Apply();
        }

        public static void SetPaused(object requester, bool isPaused)
        {
            if (isPaused) Pause(requester);
            else Resume(requester);
        }

        public static bool IsPausedBy(object requester) => requester != null && _pauseRequests.Contains(requester);

        /// <summary>
        /// Withdraws every pause and puts <see cref="Scale"/> back to 1. Hit effects are
        /// left to Essential.Juice, which ends them on its own. Essential.Transition calls
        /// this on every scene change, so a level never starts paused or in slow motion.
        /// </summary>
        public static void Reset()
        {
            _pauseRequests.Clear();
            _scale = 1f;
            Apply();
        }

        /// <summary>What hit effects multiply time by right now. Written by Essential.Juice.</summary>
        internal static float EffectScale
        {
            get => _effectScale;
            set
            {
                _effectScale = Mathf.Max(0f, value);
                Apply();
            }
        }

        private static void Apply() => Time.timeScale = IsPaused ? 0f : Mathf.Min(_scale * _effectScale, MaxScale);

        // Domain reload can be switched off in Enter Play Mode settings, so statics
        // survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _pauseRequests.Clear();
            _scale = 1f;
            _effectScale = 1f;
            Time.timeScale = 1f;
        }
    }
}
