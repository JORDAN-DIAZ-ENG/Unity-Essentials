using System;
using UnityEngine;

namespace Essential.Transitions
{
    /// <summary>
    /// One direction of a transition: how the screen covers, or how it uncovers.
    /// A <see cref="TransitionStyle"/> holds one for each.
    /// </summary>
    [Serializable]
    public struct TransitionLook
    {
        const float DefaultDurationSeconds = 0.4f;
        const float DefaultSoftness = 0.15f;

        [SerializeField] TransitionShape _shape;

        [Tooltip("Greyscale mask for the Texture shape: dark pixels cover first, white ones last.")]
        [SerializeField] Texture _mask;

        [SerializeField] Color _color;

        [Tooltip("Real-time seconds to cover (or uncover) the whole screen.")]
        [Min(0f)]
        [SerializeField] float _durationSeconds;

        [SerializeField] EaseType _ease;

        [Tooltip("Width of the soft edge on wipes, as a fraction of the sweep. 0 is a hard edge. Ignored by Fade.")]
        [Range(0f, 1f)]
        [SerializeField] float _softness;

        [Tooltip("Run the shape the other way round: the circle opens out from the centre, the wipe comes from the right, and so on.")]
        [SerializeField] bool _isInverted;

        public TransitionLook(TransitionShape shape, Color color, float durationSeconds,
                              EaseType ease = EaseType.InOutQuad, float softness = DefaultSoftness,
                              bool isInverted = false, Texture mask = null)
        {
            _shape = shape;
            _mask = mask;
            _color = color;
            _durationSeconds = Mathf.Max(0f, durationSeconds);
            _ease = ease;
            _softness = Mathf.Clamp01(softness);
            _isInverted = isInverted;
        }

        /// <summary>A plain fade to black: what transitions look like with no style set anywhere.</summary>
        public static TransitionLook Default => new TransitionLook(TransitionShape.Fade, Color.black, DefaultDurationSeconds);

        public TransitionShape Shape => _shape;
        public Texture Mask => _mask;
        public Color Color => _color;
        public float DurationSeconds => _durationSeconds;
        public EaseType Ease => _ease;
        public float Softness => _softness;
        public bool IsInverted => _isInverted;

        /// <summary>This look with any of the given values swapped in. Null keeps the original.</summary>
        public TransitionLook With(float? durationSeconds, Color? color, TransitionShape? shape, Texture mask)
        {
            var result = this;
            if (durationSeconds.HasValue) result._durationSeconds = Mathf.Max(0f, durationSeconds.Value);
            if (color.HasValue) result._color = color.Value;
            if (shape.HasValue) result._shape = shape.Value;

            // Passing a mask only makes sense with the shape that reads it.
            if (mask != null)
            {
                result._mask = mask;
                result._shape = TransitionShape.Texture;
            }

            return result;
        }
    }
}
