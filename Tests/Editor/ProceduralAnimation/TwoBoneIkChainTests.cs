using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Essential.ProceduralAnimation.Tests
{
    public sealed class TwoBoneIkChainTests
    {
        private const float Tolerance = 1e-4f;

        private GameObject _root;
        private Transform _upper;
        private Transform _lower;
        private Transform _end;

        [SetUp]
        public void BuildBentArm()
        {
            // Bones with arbitrary local axes, as an imported skeleton would have.
            _root = new GameObject("Root");
            _upper = Bone("Upper", _root.transform, new Vector3(0f, 1f, 0f), Quaternion.Euler(10f, 70f, -30f));
            _lower = Bone("Lower", _upper, new Vector3(0f, 0.7f, 0.15f), Quaternion.Euler(-40f, 5f, 90f));
            _end = Bone("End", _lower, new Vector3(0f, 0.45f, 0.45f), Quaternion.identity);
        }

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(_root);

        [Test]
        public void Lengths_AreReadFromTheBindPose()
        {
            var chain = new TwoBoneIkChain(_upper, _lower, _end);

            Assert.That(chain.UpperLengthMeters, Is.EqualTo(Vector3.Distance(_upper.position, _lower.position)).Within(Tolerance));
            Assert.That(chain.LowerLengthMeters, Is.EqualTo(Vector3.Distance(_lower.position, _end.position)).Within(Tolerance));
        }

        [Test]
        public void Solve_MovesTheEndBoneOntoTheTarget()
        {
            var chain = new TwoBoneIkChain(_upper, _lower, _end);
            Vector3 target = _upper.position + new Vector3(0.3f, -0.4f, 0.2f);

            chain.Solve(target, _upper.position + Vector3.right + Vector3.forward);

            Assert.That(Vector3.Distance(_end.position, target), Is.LessThan(Tolerance));
        }

        [Test]
        public void Solve_BendsTheMiddleTowardThePole()
        {
            var chain = new TwoBoneIkChain(_upper, _lower, _end);
            Vector3 target = _upper.position + Vector3.down * 0.4f;

            chain.Solve(target, _upper.position + new Vector3(-1f, -0.2f, 0f));

            Assert.That(_lower.position.x - _upper.position.x, Is.LessThan(-0.05f));
        }

        [Test]
        public void SolvingTheBindTarget_RestoresTheBindPose()
        {
            Quaternion upperBind = _upper.rotation;
            Quaternion lowerBind = _lower.rotation;
            Vector3 bindEnd = _end.position;
            Vector3 bindPole = _lower.position;
            var chain = new TwoBoneIkChain(_upper, _lower, _end);

            chain.Solve(_upper.position + Vector3.down * 0.3f, _upper.position + Vector3.back);
            chain.Solve(bindEnd, bindPole);

            Assert.That(Quaternion.Angle(_upper.rotation, upperBind), Is.LessThan(0.05f));
            Assert.That(Quaternion.Angle(_lower.rotation, lowerBind), Is.LessThan(0.05f));
        }

        [Test]
        public void StraightBindPose_IsRejected()
        {
            _lower.position = _upper.position + Vector3.up * 0.5f;
            _end.position = _upper.position + Vector3.up * 1f;

            Assert.Throws<ArgumentException>(() => new TwoBoneIkChain(_upper, _lower, _end));
        }

        private static Transform Bone(string name, Transform parent, Vector3 worldPosition, Quaternion worldRotation)
        {
            var bone = new GameObject(name).transform;
            bone.SetParent(parent, worldPositionStays: false);
            bone.SetPositionAndRotation(worldPosition, worldRotation);
            return bone;
        }
    }
}
