using UnityEngine;

namespace Essential
{
    /// <summary>
    /// <see cref="Vector3Spring"/> with four components, for springing several values
    /// together on one spring, such as a position plus a scale, or a rect's position
    /// and size. A mutable struct: keep it in a plain field.
    /// </summary>
    public struct Vector4Spring
    {
        public const float DefaultTolerance = Vector3Spring.DefaultTolerance;

        public Vector4 Value;
        public Vector4 Velocity;

        public Vector4Spring(Vector4 value)
        {
            Value = value;
            Velocity = Vector4.zero;
        }

        /// <summary>Jumps to a value at rest.</summary>
        public void Reset(Vector4 value)
        {
            Value = value;
            Velocity = Vector4.zero;
        }

        /// <summary>Advances toward the target and returns the new value.</summary>
        public Vector4 Step(Vector4 target, float deltaSeconds, float frequencyHz, float dampingRatio)
        {
            SpringMath.Coefficients(frequencyHz, dampingRatio, out float stiffness, out float damping);

            float remaining = SpringMath.ClampDelta(deltaSeconds);
            while (remaining > 0f)
            {
                float step = Mathf.Min(remaining, SpringMath.MaxStepSeconds);
                Vector4 acceleration = stiffness * (target - Value) - damping * Velocity;
                Velocity += acceleration * step;
                Value += Velocity * step;
                remaining -= step;
            }

            return Value;
        }

        /// <summary>
        /// Advances toward the target, then snaps onto it once close and slow enough.
        /// Returns true while still moving, so callers can skip work once it settles.
        /// </summary>
        public bool StepUntilSettled(Vector4 target, float deltaSeconds, float frequencyHz, float dampingRatio, float tolerance = DefaultTolerance)
        {
            Step(target, deltaSeconds, frequencyHz, dampingRatio);
            if (!IsSettled(target, tolerance)) return true;

            Reset(target);
            return false;
        }

        public readonly bool IsSettled(Vector4 target, float tolerance = DefaultTolerance) =>
            (target - Value).sqrMagnitude < tolerance * tolerance && Velocity.sqrMagnitude < tolerance * tolerance;

        /// <summary>Knocks the spring so that, from rest, it first swings out to <paramref name="peak"/>. Kicks stack.</summary>
        public void Kick(Vector4 peak, float frequencyHz, float dampingRatio)
        {
            Velocity += peak * SpringMath.LaunchSpeedPerPeak(frequencyHz, dampingRatio);
        }
    }
}
