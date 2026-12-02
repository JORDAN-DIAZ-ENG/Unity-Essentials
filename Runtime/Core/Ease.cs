using UnityEngine;

namespace Essential
{
    /// <summary>An easing curve, for picking one in the inspector. Evaluate it with <see cref="Ease.Evaluate"/>.</summary>
    public enum EaseType
    {
        // Serialized by index on existing assets (menu themes): append, never reorder.
        Linear,
        OutQuad,
        OutCubic,
        OutBack,
        OutExpo,
        InOutQuad,
        InOutCubic,
    }

    /// <summary>
    /// Easing curves: progress 0 to 1 in, eased progress out. Inputs are clamped to 0..1;
    /// <see cref="OutBack"/> overshoots past 1 on the way.
    /// </summary>
    public static class Ease
    {
        // The standard OutBack overshoot constant: about a 10% overshoot.
        private const float BackOvershoot = 1.70158f;

        public static float Evaluate(EaseType ease, float t)
        {
            switch (ease)
            {
                case EaseType.OutQuad: return OutQuad(t);
                case EaseType.OutCubic: return OutCubic(t);
                case EaseType.OutBack: return OutBack(t);
                case EaseType.OutExpo: return OutExpo(t);
                case EaseType.InOutQuad: return InOutQuad(t);
                case EaseType.InOutCubic: return InOutCubic(t);
                default: return Mathf.Clamp01(t);
            }
        }

        public static float InOutQuad(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < 0.5f) return 2f * t * t;

            float inverse = 1f - t;
            return 1f - 2f * inverse * inverse;
        }

        public static float InOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < 0.5f) return 4f * t * t * t;

            float inverse = 1f - t;
            return 1f - 4f * inverse * inverse * inverse;
        }

        public static float OutQuad(float t)
        {
            float inverse = 1f - Mathf.Clamp01(t);
            return 1f - inverse * inverse;
        }

        public static float OutCubic(float t)
        {
            float inverse = 1f - Mathf.Clamp01(t);
            return 1f - inverse * inverse * inverse;
        }

        public static float OutBack(float t)
        {
            float shifted = Mathf.Clamp01(t) - 1f;
            return 1f + (BackOvershoot + 1f) * shifted * shifted * shifted + BackOvershoot * shifted * shifted;
        }

        public static float OutExpo(float t)
        {
            t = Mathf.Clamp01(t);
            return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
        }
    }
}
