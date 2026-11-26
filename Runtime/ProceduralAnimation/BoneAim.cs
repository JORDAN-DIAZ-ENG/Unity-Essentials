using UnityEngine;

namespace Essential.ProceduralAnimation
{
    /// <summary>
    /// Turns a bone to face a direction whatever axes its rig happens to use. Remembers how
    /// the bone sat relative to a reference frame in the bind pose; later, give the frame
    /// you want and it returns the bone rotation that keeps that relationship.
    /// </summary>
    public readonly struct BoneAim
    {
        private readonly Quaternion _frameToBone;

        /// <param name="bindRotation">The bone's world rotation in the bind pose.</param>
        /// <param name="bindForward">The direction that counts as the bone's forward in the bind pose, e.g. along the bone.</param>
        /// <param name="bindUp">The direction that counts as its up in the bind pose. Must not be parallel to <paramref name="bindForward"/>.</param>
        public BoneAim(Quaternion bindRotation, Vector3 bindForward, Vector3 bindUp)
        {
            _frameToBone = Quaternion.Inverse(Quaternion.LookRotation(bindForward, bindUp)) * bindRotation;
        }

        /// <summary>The world rotation for the bone when its forward and up should be these.</summary>
        public Quaternion RotationFor(Vector3 forward, Vector3 up) => Quaternion.LookRotation(forward, up) * _frameToBone;

        /// <summary>The world rotation for the bone when its reference frame should be this rotation.</summary>
        public Quaternion RotationFor(Quaternion frame) => frame * _frameToBone;
    }
}
