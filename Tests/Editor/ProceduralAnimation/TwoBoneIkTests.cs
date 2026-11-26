using NUnit.Framework;
using UnityEngine;

namespace Essential.ProceduralAnimation.Tests
{
    public sealed class TwoBoneIkTests
    {
        private const float Tolerance = 1e-4f;
        private const float Upper = 0.23f;
        private const float Lower = 0.28f;

        [Test]
        public void ReachableTarget_EndLandsOnTargetAndBonesKeepTheirLengths()
        {
            var root = new Vector3(0.1f, 1f, -0.2f);
            var target = root + new Vector3(0.2f, -0.3f, 0.1f);

            TwoBoneIkSolution solution = TwoBoneIk.Solve(root, target, root + Vector3.forward, Upper, Lower);

            Assert.That(solution.IsReachable, Is.True);
            Assert.That(Vector3.Distance(solution.End, target), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(root, solution.Middle), Is.EqualTo(Upper).Within(Tolerance));
            Assert.That(Vector3.Distance(solution.Middle, solution.End), Is.EqualTo(Lower).Within(Tolerance));
        }

        [Test]
        public void MiddleJoint_BendsTowardThePole()
        {
            Vector3 root = Vector3.zero;
            var target = new Vector3(0f, -0.4f, 0f);

            TwoBoneIkSolution forward = TwoBoneIk.Solve(root, target, new Vector3(0f, -0.2f, 1f), Upper, Lower);
            TwoBoneIkSolution backward = TwoBoneIk.Solve(root, target, new Vector3(0f, -0.2f, -1f), Upper, Lower);

            Assert.That(forward.Middle.z, Is.GreaterThan(0.05f));
            Assert.That(backward.Middle.z, Is.LessThan(-0.05f));
        }

        [Test]
        public void OutOfReachTarget_ExtendsStraightTowardIt()
        {
            Vector3 root = Vector3.zero;
            var target = new Vector3(2f, 0f, 0f);

            TwoBoneIkSolution solution = TwoBoneIk.Solve(root, target, Vector3.up, Upper, Lower);

            Assert.That(solution.IsReachable, Is.False);
            Assert.That(solution.End.y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(solution.End.x, Is.EqualTo(Upper + Lower).Within(0.001f));
            Assert.That(solution.Middle.y, Is.GreaterThan(0f), "even at full stretch the elbow stays on the pole side");
        }

        [Test]
        public void TargetInsideTheShortestReach_IsClampedOutward()
        {
            TwoBoneIkSolution solution = TwoBoneIk.Solve(Vector3.zero, new Vector3(0f, 0f, 0.01f), Vector3.up, Upper, Lower);

            Assert.That(solution.IsReachable, Is.False);
            Assert.That(solution.End.magnitude, Is.EqualTo(Lower - Upper).Within(Tolerance));
        }

        [Test]
        public void PoleOnTheLimbAxis_StillGivesAValidBend()
        {
            var target = new Vector3(0f, -0.4f, 0f);

            TwoBoneIkSolution solution = TwoBoneIk.Solve(Vector3.zero, target, new Vector3(0f, -1f, 0f), Upper, Lower);

            Assert.That(Vector3.Distance(solution.End, target), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(Vector3.zero, solution.Middle), Is.EqualTo(Upper).Within(Tolerance));
            Assert.That(solution.BendNormal.magnitude, Is.EqualTo(1f).Within(Tolerance));
        }
    }
}
