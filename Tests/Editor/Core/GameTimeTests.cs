using NUnit.Framework;
using UnityEngine;

namespace Essential.Tests
{
    public sealed class GameTimeTests
    {
        private static readonly object Menu = new object();
        private static readonly object Debugger = new object();

        [TearDown]
        public void RestoreTime()
        {
            GameTime.Resume(Menu);
            GameTime.Resume(Debugger);
            GameTime.EffectScale = 1f;
            GameTime.Scale = 1f;
        }

        [Test]
        public void Scale_DrivesTimeScale()
        {
            GameTime.Scale = 0.5f;

            Assert.That(Time.timeScale, Is.EqualTo(0.5f));
        }

        [Test]
        public void Pause_HoldsTimeAtZeroWithoutChangingScale()
        {
            GameTime.Scale = 0.5f;
            GameTime.Pause(Menu);

            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(GameTime.Scale, Is.EqualTo(0.5f));

            GameTime.Resume(Menu);

            Assert.That(Time.timeScale, Is.EqualTo(0.5f));
        }

        [Test]
        public void Reset_ClearsEveryPauseAndTheScale()
        {
            GameTime.Scale = 0.3f;
            GameTime.Pause(Menu);
            GameTime.Pause(Debugger);

            GameTime.Reset();

            Assert.That(GameTime.IsPaused, Is.False);
            Assert.That(GameTime.Scale, Is.EqualTo(1f));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void Reset_KeepsHitEffects()
        {
            GameTime.EffectScale = 0f;

            GameTime.Reset();

            Assert.That(Time.timeScale, Is.EqualTo(0f));
        }

        [Test]
        public void Resume_OnlyReleasesItsOwnPause()
        {
            GameTime.Pause(Menu);
            GameTime.Pause(Debugger);

            GameTime.Resume(Menu);

            Assert.That(GameTime.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(0f));
        }

        [Test]
        public void EffectScale_MultipliesOnTopAndHandsScaleBack()
        {
            GameTime.Scale = 0.5f;
            GameTime.EffectScale = 0.2f;

            Assert.That(Time.timeScale, Is.EqualTo(0.1f).Within(1e-6f));

            GameTime.EffectScale = 1f;

            Assert.That(Time.timeScale, Is.EqualTo(0.5f));
        }

        [Test]
        public void EffectEndingUnderAPause_StaysPaused()
        {
            GameTime.EffectScale = 0f;
            GameTime.Pause(Menu);

            GameTime.EffectScale = 1f;

            Assert.That(Time.timeScale, Is.EqualTo(0f));
        }
    }
}
