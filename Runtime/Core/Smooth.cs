using System.Runtime.CompilerServices;
using UnityEngine;

namespace Essential
{
    /// <summary>
    /// Exponential smoothing that looks the same at any frame rate. A plain
    /// <c>Lerp(current, target, 0.1f)</c> every frame moves twice as fast at 120 fps as at
    /// 60; this does not:
    ///
    /// <code>
    /// _position = Vector3.Lerp(_position, target, Smooth.Factor(10f, Time.deltaTime));
    /// </code>
    /// </summary>
    public static class Smooth
    {
        /// <summary>
        /// The fraction of the remaining distance to cover this frame.
        /// </summary>
        /// <param name="sharpness">How tightly to follow, roughly 1 / seconds. Higher is tighter; 0 or less snaps.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Factor(float sharpness, float deltaSeconds) =>
            sharpness <= 0f ? 1f : 1f - Mathf.Exp(-sharpness * deltaSeconds);
    }
}
