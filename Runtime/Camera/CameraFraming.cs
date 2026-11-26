using UnityEngine;

namespace Essential.Cameras
{
    /// <summary>
    /// How the game wants an <see cref="OrbitCamera"/> to frame its target right now, on top
    /// of the camera's own settings. The camera eases toward it, so a game can set it every
    /// frame from whatever the target is doing.
    /// </summary>
    public readonly struct CameraFraming
    {
        public CameraFraming(float extraDistanceMeters, Vector3 lookAheadOffset, float extraFieldOfViewDegrees)
        {
            ExtraDistanceMeters = extraDistanceMeters;
            LookAheadOffset = lookAheadOffset;
            ExtraFieldOfViewDegrees = extraFieldOfViewDegrees;
        }

        public static CameraFraming Default => default;

        /// <summary>Pulls the camera further back (or, negative, closer).</summary>
        public float ExtraDistanceMeters { get; }

        /// <summary>Moves the orbit's focus, in world space, e.g. ahead of where the target is going.</summary>
        public Vector3 LookAheadOffset { get; }

        /// <summary>Widens the view, e.g. for a sense of speed.</summary>
        public float ExtraFieldOfViewDegrees { get; }

        public static CameraFraming Lerp(in CameraFraming from, in CameraFraming to, float t) => new(
            Mathf.Lerp(from.ExtraDistanceMeters, to.ExtraDistanceMeters, t),
            Vector3.Lerp(from.LookAheadOffset, to.LookAheadOffset, t),
            Mathf.Lerp(from.ExtraFieldOfViewDegrees, to.ExtraFieldOfViewDegrees, t));
    }
}
