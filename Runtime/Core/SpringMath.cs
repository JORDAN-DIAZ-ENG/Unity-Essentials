using System.Runtime.CompilerServices;
using UnityEngine;

namespace Essential
{
    /// <summary>The numbers every spring type shares, so the types differ only in their vector width.</summary>
    internal static class SpringMath
    {
        // Semi-implicit Euler goes unstable once the step is large relative to the
        // spring's period; fixed substeps keep it stable at any frame rate.
        public const float MaxStepSeconds = 1f / 120f;

        // A frame longer than this (a scene load, a breakpoint) counts as this long, so
        // a spring does not lurch from one huge step.
        public const float MaxDeltaSeconds = 0.1f;

        // FirstPeakFraction has no underdamped form at or above 1; its limit there is
        // 1/e, the critically damped peak, which a value just below 1 reaches.
        private const float MaxPeakDampingRatio = 0.999f;
        private const float MinPeakDampingRatio = 0.0001f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Coefficients(float frequencyHz, float dampingRatio, out float stiffness, out float damping)
        {
            float angularFrequency = 2f * Mathf.PI * frequencyHz;
            stiffness = angularFrequency * angularFrequency;
            damping = 2f * dampingRatio * angularFrequency;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float ClampDelta(float deltaSeconds) => Mathf.Clamp(deltaSeconds, 0f, MaxDeltaSeconds);

        /// <summary>The launch speed per unit of peak: a spring at rest kicked at <c>peak * this</c> first peaks at <c>peak</c>.</summary>
        public static float LaunchSpeedPerPeak(float frequencyHz, float dampingRatio)
        {
            float angularFrequency = 2f * Mathf.PI * frequencyHz;
            return angularFrequency / FirstPeakFraction(Mathf.Clamp(dampingRatio, MinPeakDampingRatio, MaxPeakDampingRatio));
        }

        // An underdamped spring launched from rest at speed v first peaks at
        // (v / angularFrequency) times this factor.
        private static float FirstPeakFraction(float dampingRatio)
        {
            float dampedRatio = Mathf.Sqrt(1f - dampingRatio * dampingRatio);
            return Mathf.Exp(-dampingRatio / dampedRatio * Mathf.Atan(dampedRatio / dampingRatio));
        }
    }
}
