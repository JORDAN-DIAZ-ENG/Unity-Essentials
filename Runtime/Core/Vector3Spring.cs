using UnityEngine;

namespace Essential
{
    /// <summary>
    /// A point that chases a target on a damped spring: the lag, overshoot and settle of
    /// secondary motion, punches and camera kicks. Tuned by how fast it oscillates and
    /// how quickly that dies out, not by raw stiffness. Below a damping ratio of 1 it
    /// overshoots; at 1 it arrives as fast as it can without overshooting.
    ///
    /// A mutable struct: keep it in a plain field (not <c>readonly</c>, not a property)
    /// so each step changes the spring rather than a copy of it.
    /// </summary>
    public struct Vector3Spring
    {
        /// <summary>Close and slow enough to count as settled, in the spring's own units.</summary>
        public const float DefaultTolerance = 0.0001f;

        public Vector3 Value;
        public Vector3 Velocity;

        public Vector3Spring(Vector3 value)
        {
            Value = value;
            Velocity = Vector3.zero;
        }

        /// <summary>Jumps to a value at rest.</summary>
        public void Reset(Vector3 value)
        {
            Value = value;
            Velocity = Vector3.zero;
        }

        /// <summary>Advances toward the target and returns the new value.</summary>
        public Vector3 Step(Vector3 target, float deltaSeconds, float frequencyHz, float dampingRatio)
        {
            SpringMath.Coefficients(frequencyHz, dampingRatio, out float stiffness, out float damping);

            float remaining = SpringMath.ClampDelta(deltaSeconds);
            while (remaining > 0f)
            {
                float step = Mathf.Min(remaining, SpringMath.MaxStepSeconds);
                Vector3 acceleration = stiffness * (target - Value) - damping * Velocity;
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
        public bool StepUntilSettled(Vector3 target, float deltaSeconds, float frequencyHz, float dampingRatio, float tolerance = DefaultTolerance)
        {
            Step(target, deltaSeconds, frequencyHz, dampingRatio);
            if (!IsSettled(target, tolerance)) return true;

            Reset(target);
            return false;
        }

        public readonly bool IsSettled(Vector3 target, float tolerance = DefaultTolerance) =>
            (target - Value).sqrMagnitude < tolerance * tolerance && Velocity.sqrMagnitude < tolerance * tolerance;

        /// <summary>
        /// Knocks the spring so that, from rest, it first swings out to <paramref name="peak"/>
        /// away from where it sits. Kicks stack with whatever the spring is already doing.
        /// </summary>
        public void Kick(Vector3 peak, float frequencyHz, float dampingRatio)
        {
            Velocity += peak * SpringMath.LaunchSpeedPerPeak(frequencyHz, dampingRatio);
        }

        /// <summary>Keeps the value within a distance of a point, dropping the velocity that pushes it further out.</summary>
        public void ClampDistance(Vector3 center, float maximumDistance)
        {
            Vector3 offset = Value - center;
            float distance = offset.magnitude;
            if (distance <= maximumDistance || distance <= 0f) return;

            Vector3 outward = offset / distance;
            Value = center + outward * maximumDistance;
            float outwardSpeed = Vector3.Dot(Velocity, outward);
            if (outwardSpeed > 0f) Velocity -= outward * outwardSpeed;
        }
    }
}
