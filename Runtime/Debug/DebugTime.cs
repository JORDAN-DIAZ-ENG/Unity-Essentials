using UnityEngine;

namespace Essential.Debugging
{
    /// <summary>
    /// Pause and single-step the game from the debug menu. Goes through
    /// <see cref="GameTime"/> under its own pause key, so the debug pause and a pause
    /// menu never release each other's pause.
    /// </summary>
    internal static class DebugTime
    {
        private static readonly object PauseRequester = new object();
        private static bool _isStepping;

        internal static bool IsPaused
        {
            get => GameTime.IsPausedBy(PauseRequester);
            set => GameTime.SetPaused(PauseRequester, value);
        }

        /// <summary>
        /// Advances a paused game by exactly one frame: time runs for the next frame
        /// only, then pauses again. Pauses first if the game is running.
        /// </summary>
        internal static void StepFrame()
        {
            if (!IsPaused)
            {
                IsPaused = true;
                return;
            }

            IsPaused = false;
            _isStepping = true;
        }

        /// <summary>Called once per frame by the runtime to close a step after its one frame.</summary>
        internal static void Tick()
        {
            if (!_isStepping) return;

            _isStepping = false;
            IsPaused = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _isStepping = false;
    }
}
