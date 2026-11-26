using NUnit.Framework;
using UnityEngine;

namespace Essential.Tests
{
    public sealed class Vector3SpringTests
    {
        private const float FrameSeconds = 1f / 60f;

        [Test]
        public void SettlesOnAStillTarget()
        {
            var spring = new Vector3Spring(Vector3.zero);
            var target = new Vector3(1f, 2f, 3f);

            for (int frame = 0; frame < 120; frame++) spring.Step(target, FrameSeconds, frequencyHz: 3f, dampingRatio: 0.5f);

            Assert.That(Vector3.Distance(spring.Value, target), Is.LessThan(0.01f));
        }

        [Test]
        public void CriticalDamping_NeverOvershoots()
        {
            var spring = new Vector3Spring(Vector3.zero);
            float furthest = 0f;

            for (int frame = 0; frame < 120; frame++)
            {
                furthest = Mathf.Max(furthest, spring.Step(Vector3.right, FrameSeconds, frequencyHz: 4f, dampingRatio: 1f).x);
            }

            Assert.That(furthest, Is.LessThanOrEqualTo(1.0001f));
        }

        [Test]
        public void Underdamped_Overshoots()
        {
            var spring = new Vector3Spring(Vector3.zero);
            float furthest = 0f;

            for (int frame = 0; frame < 120; frame++)
            {
                furthest = Mathf.Max(furthest, spring.Step(Vector3.right, FrameSeconds, frequencyHz: 4f, dampingRatio: 0.3f).x);
            }

            Assert.That(furthest, Is.GreaterThan(1.2f));
        }

        [Test]
        public void ResultDoesNotDependOnFrameRate()
        {
            var at30 = new Vector3Spring(Vector3.zero);
            var at240 = new Vector3Spring(Vector3.zero);

            for (int frame = 0; frame < 15; frame++) at30.Step(Vector3.up, 1f / 30f, 3f, 0.6f);
            for (int frame = 0; frame < 120; frame++) at240.Step(Vector3.up, 1f / 240f, 3f, 0.6f);

            Assert.That(Vector3.Distance(at30.Value, at240.Value), Is.LessThan(0.01f));
        }

        [Test]
        public void ClampDistance_KeepsItCloseAndDropsOutwardSpeed()
        {
            var spring = new Vector3Spring(new Vector3(1f, 0f, 0f)) { Velocity = new Vector3(5f, 2f, 0f) };

            spring.ClampDistance(Vector3.zero, 0.25f);

            Assert.That(spring.Value.magnitude, Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(spring.Velocity.x, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(spring.Velocity.y, Is.EqualTo(2f).Within(1e-5f));
        }
    }
}
