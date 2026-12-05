using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// How a piece of floating text moves over its life, as a pure function of how far
    /// through that life it is: it pops in oversized, rises fast then slows, and fades
    /// over its last stretch.
    /// </summary>
    internal static class FloatTextMotion
    {
        const float PopSeconds = 0.12f;
        const float PopStartScale = 1.7f;
        const float FadeStartFraction = 0.6f;

        /// <summary>Critical hits read bigger without a second set of numbers.</summary>
        public const float CriticalScale = 1.4f;

        public static float Rise(float lifeFraction) => Ease.OutCubic(Mathf.Clamp01(lifeFraction));

        public static float Scale(float ageSeconds)
        {
            float pop = Mathf.Clamp01(ageSeconds / PopSeconds);
            return Mathf.Lerp(PopStartScale, 1f, Ease.OutCubic(pop));
        }

        public static float Alpha(float lifeFraction)
        {
            if (lifeFraction <= FadeStartFraction) return 1f;

            return 1f - Mathf.Clamp01((lifeFraction - FadeStartFraction) / (1f - FadeStartFraction));
        }
    }
}
