using UnityEngine;

namespace Essential.Cameras
{
    /// <summary>Yaw and pitch of an orbit, with pitch kept inside limits.</summary>
    public sealed class OrbitAngles
    {
        private readonly float _minimumPitchDegrees;
        private readonly float _maximumPitchDegrees;

        public OrbitAngles(float yawDegrees, float pitchDegrees, float minimumPitchDegrees, float maximumPitchDegrees)
        {
            _minimumPitchDegrees = minimumPitchDegrees;
            _maximumPitchDegrees = maximumPitchDegrees;
            YawDegrees = yawDegrees;
            PitchDegrees = Mathf.Clamp(pitchDegrees, minimumPitchDegrees, maximumPitchDegrees);
        }

        public float YawDegrees { get; private set; }
        public float PitchDegrees { get; private set; }

        public Quaternion Rotation => Quaternion.Euler(PitchDegrees, YawDegrees, 0f);

        /// <summary>Positive x turns right; positive y looks up.</summary>
        public void Rotate(Vector2 deltaDegrees)
        {
            YawDegrees = Mathf.Repeat(YawDegrees + deltaDegrees.x, 360f);
            PitchDegrees = Mathf.Clamp(PitchDegrees - deltaDegrees.y, _minimumPitchDegrees, _maximumPitchDegrees);
        }
    }
}
