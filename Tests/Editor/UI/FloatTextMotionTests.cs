using Essential.UI;
using NUnit.Framework;

namespace Essential.Tests
{
    public sealed class FloatTextMotionTests
    {
        [Test]
        public void Rise_StartsAtZeroAndEndsAtFullHeight()
        {
            Assert.That(FloatTextMotion.Rise(0f), Is.EqualTo(0f));
            Assert.That(FloatTextMotion.Rise(1f), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void Rise_IsFastFirst()
        {
            Assert.That(FloatTextMotion.Rise(0.5f), Is.GreaterThan(0.5f));
        }

        [Test]
        public void Scale_PopsBigThenSettlesToOne()
        {
            Assert.That(FloatTextMotion.Scale(0f), Is.GreaterThan(1f));
            Assert.That(FloatTextMotion.Scale(1f), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void Alpha_HoldsThenFadesToZero()
        {
            Assert.That(FloatTextMotion.Alpha(0.3f), Is.EqualTo(1f));
            Assert.That(FloatTextMotion.Alpha(0.8f), Is.InRange(0f, 1f));
            Assert.That(FloatTextMotion.Alpha(1f), Is.EqualTo(0f).Within(1e-5f));
        }
    }
}
