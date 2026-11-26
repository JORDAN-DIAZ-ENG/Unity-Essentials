using System;
using UnityEngine;

namespace Essential.ProceduralAnimation
{
    /// <summary>
    /// Drives three transforms of a rig (e.g. upper arm, forearm, hand) with
    /// <see cref="TwoBoneIk"/>. Bone lengths and axes are read from the bind pose, so it works
    /// on any skeleton; the bind pose must be bent so the limb's bend plane is known.
    /// Rotates only the upper and lower bones; the end bone's rotation is left to the caller.
    /// </summary>
    public sealed class TwoBoneIkChain
    {
        private const float MinimumBindBend = 1e-4f;

        private readonly Transform _upper;
        private readonly Transform _lower;
        private readonly BoneAim _upperAim;
        private readonly BoneAim _lowerAim;

        /// <summary>Reads the bind pose from where the bones are now.</summary>
        public TwoBoneIkChain(Transform upper, Transform lower, Transform end)
        {
            if (upper == null) throw new ArgumentNullException(nameof(upper));
            if (lower == null) throw new ArgumentNullException(nameof(lower));
            if (end == null) throw new ArgumentNullException(nameof(end));

            _upper = upper;
            _lower = lower;

            Vector3 root = upper.position;
            Vector3 middle = lower.position;
            Vector3 tip = end.position;
            UpperLengthMeters = Vector3.Distance(root, middle);
            LowerLengthMeters = Vector3.Distance(middle, tip);

            Vector3 axis = (tip - root).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(middle - root, axis);
            if (bend.magnitude < MinimumBindBend)
                throw new ArgumentException($"'{upper.name}' to '{end.name}' is straight in the bind pose; bend it so the IK knows which way it folds.");

            Vector3 bendNormal = Vector3.Cross(axis, bend.normalized);
            _upperAim = new BoneAim(upper.rotation, middle - root, bendNormal);
            _lowerAim = new BoneAim(lower.rotation, tip - middle, bendNormal);
        }

        public float UpperLengthMeters { get; }
        public float LowerLengthMeters { get; }
        public float ReachMeters => UpperLengthMeters + LowerLengthMeters;

        /// <summary>Poses the upper and lower bones so the end reaches for the target, bending toward the pole.</summary>
        public TwoBoneIkSolution Solve(Vector3 target, Vector3 pole)
        {
            Vector3 root = _upper.position;
            TwoBoneIkSolution solution = TwoBoneIk.Solve(root, target, pole, UpperLengthMeters, LowerLengthMeters);

            _upper.rotation = _upperAim.RotationFor(solution.Middle - root, solution.BendNormal);
            _lower.rotation = _lowerAim.RotationFor(solution.End - solution.Middle, solution.BendNormal);
            return solution;
        }
    }
}
