using UnityEngine;

namespace Essential.ProceduralAnimation
{
    /// <summary>Where a solved two-bone limb puts its middle joint and its end.</summary>
    public readonly struct TwoBoneIkSolution
    {
        public TwoBoneIkSolution(Vector3 middle, Vector3 end, Vector3 bendNormal, bool isReachable)
        {
            Middle = middle;
            End = end;
            BendNormal = bendNormal;
            IsReachable = isReachable;
        }

        /// <summary>The elbow or knee.</summary>
        public Vector3 Middle { get; }

        /// <summary>The wrist or ankle. Equals the target when it is reachable; otherwise the closest point the limb can reach toward it.</summary>
        public Vector3 End { get; }

        /// <summary>Unit normal of the plane the limb bends in, the same side as the pole for any solution.</summary>
        public Vector3 BendNormal { get; }

        public bool IsReachable { get; }
    }

    /// <summary>
    /// Analytic two-bone inverse kinematics (shoulder-elbow-wrist, hip-knee-ankle) by the
    /// law of cosines. Pure math on positions, so it can be tested and reused without a rig.
    /// </summary>
    public static class TwoBoneIk
    {
        // A fully straight limb has no bend plane, so its orientation would flip between
        // frames; staying a hair short of full extension keeps the elbow on the pole side.
        private const float MaximumExtension = 0.9995f;

        private const float DegenerateLengthSquared = 1e-10f;

        /// <param name="root">Shoulder or hip.</param>
        /// <param name="target">Where the end should go.</param>
        /// <param name="pole">A point the middle joint bends toward, e.g. in front of the knee.</param>
        public static TwoBoneIkSolution Solve(Vector3 root, Vector3 target, Vector3 pole, float upperLengthMeters, float lowerLengthMeters)
        {
            Vector3 toTarget = target - root;
            float distance = toTarget.magnitude;
            Vector3 axis = distance * distance > DegenerateLengthSquared ? toTarget / distance : AnyPerpendicular(pole - root);
            Vector3 bendDirection = BendDirection(axis, pole - root);

            float longest = upperLengthMeters + lowerLengthMeters;
            float shortest = Mathf.Abs(upperLengthMeters - lowerLengthMeters);
            bool isReachable = distance <= longest && distance >= shortest;
            float reach = Mathf.Clamp(distance, shortest, longest * MaximumExtension);

            float cosRootAngle = (upperLengthMeters * upperLengthMeters + reach * reach - lowerLengthMeters * lowerLengthMeters)
                / (2f * upperLengthMeters * reach);
            cosRootAngle = Mathf.Clamp(cosRootAngle, -1f, 1f);
            float sinRootAngle = Mathf.Sqrt(1f - cosRootAngle * cosRootAngle);

            Vector3 middle = root + (axis * cosRootAngle + bendDirection * sinRootAngle) * upperLengthMeters;
            Vector3 end = root + axis * reach;
            return new TwoBoneIkSolution(middle, end, Vector3.Cross(axis, bendDirection), isReachable);
        }

        /// <summary>The unit direction, perpendicular to the limb's axis, that the middle joint bends toward.</summary>
        internal static Vector3 BendDirection(Vector3 axis, Vector3 towardPole)
        {
            Vector3 onPlane = Vector3.ProjectOnPlane(towardPole, axis);
            return onPlane.sqrMagnitude > DegenerateLengthSquared ? onPlane.normalized : AnyPerpendicular(axis);
        }

        private static Vector3 AnyPerpendicular(Vector3 direction)
        {
            Vector3 reference = Mathf.Abs(direction.normalized.y) < 0.9f ? Vector3.up : Vector3.forward;
            Vector3 perpendicular = Vector3.Cross(direction, reference);
            return perpendicular.sqrMagnitude > DegenerateLengthSquared ? perpendicular.normalized : Vector3.right;
        }
    }
}
