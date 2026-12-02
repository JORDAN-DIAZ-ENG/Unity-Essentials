using NUnit.Framework;
using UnityEngine;

namespace Essential.Tests
{
    public sealed class CoreMathTests
    {
        [Test]
        public void SmoothFactor_CoversTheSameGroundAtAnyFrameRate()
        {
            float at30 = 0f;
            float at240 = 0f;

            for (int frame = 0; frame < 30; frame++) at30 = Mathf.Lerp(at30, 1f, Smooth.Factor(5f, 1f / 30f));
            for (int frame = 0; frame < 240; frame++) at240 = Mathf.Lerp(at240, 1f, Smooth.Factor(5f, 1f / 240f));

            Assert.That(at30, Is.EqualTo(at240).Within(1e-4f));
        }

        [Test]
        public void SmoothFactor_ZeroSharpnessSnaps()
        {
            Assert.That(Smooth.Factor(0f, 1f / 60f), Is.EqualTo(1f));
        }

        [TestCase(EaseType.Linear)]
        [TestCase(EaseType.OutQuad)]
        [TestCase(EaseType.OutCubic)]
        [TestCase(EaseType.OutBack)]
        [TestCase(EaseType.OutExpo)]
        [TestCase(EaseType.InOutQuad)]
        [TestCase(EaseType.InOutCubic)]
        public void Ease_StartsAtZeroAndEndsAtOne(EaseType ease)
        {
            Assert.That(Ease.Evaluate(ease, 0f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(Ease.Evaluate(ease, 1f), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void Ease_OutBackOvershoots()
        {
            float furthest = 0f;
            for (float t = 0f; t <= 1f; t += 0.01f) furthest = Mathf.Max(furthest, Ease.OutBack(t));

            Assert.That(furthest, Is.GreaterThan(1.05f));
        }

        [Test]
        public void Kick_FirstPeakLandsWhereAsked()
        {
            var spring = new Vector3Spring(Vector3.zero);
            spring.Kick(Vector3.right * 0.5f, frequencyHz: 4f, dampingRatio: 0.4f);

            float furthest = 0f;
            for (int frame = 0; frame < 240; frame++) furthest = Mathf.Max(furthest, spring.Step(Vector3.zero, 1f / 240f, 4f, 0.4f).x);

            // The analytic peak is exact; the fixed-step integrator lands a few percent
            // short of it, which reads the same in play.
            Assert.That(furthest, Is.EqualTo(0.5f).Within(0.05f));
        }

        [Test]
        public void Kick_WorksWhenCriticallyDamped()
        {
            var spring = new Vector3Spring(Vector3.zero);
            spring.Kick(Vector3.up, frequencyHz: 3f, dampingRatio: 1f);

            Assert.That(float.IsNaN(spring.Velocity.y), Is.False);
            Assert.That(spring.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void StepUntilSettled_SnapsOntoTheTargetAndStops()
        {
            var spring = new Vector4Spring(Vector4.zero);
            bool isMoving = true;

            for (int frame = 0; frame < 600 && isMoving; frame++) isMoving = spring.StepUntilSettled(Vector4.one, 1f / 60f, 4f, 0.7f);

            Assert.That(isMoving, Is.False);
            Assert.That(spring.Value, Is.EqualTo(Vector4.one));
            Assert.That(spring.Velocity, Is.EqualTo(Vector4.zero));
        }
    }
}
