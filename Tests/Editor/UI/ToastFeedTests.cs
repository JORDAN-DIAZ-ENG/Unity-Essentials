using System.Collections.Generic;
using Essential.UI;
using NUnit.Framework;

namespace Essential.Tests
{
    public sealed class ToastFeedTests
    {
        private const float LifeSeconds = 2f;

        private readonly List<ToastFeed.Entry> _expired = new List<ToastFeed.Entry>();
        private readonly List<ToastFeed.Entry> _promoted = new List<ToastFeed.Entry>();

        private void Tick(ToastFeed feed, float seconds)
        {
            _expired.Clear();
            _promoted.Clear();
            feed.Tick(seconds, _expired, _promoted);
        }

        [Test]
        public void Add_WaitsUntilTheNextTick()
        {
            var feed = new ToastFeed(maxShown: 3, LifeSeconds);
            feed.Add("Saved", out _);

            Assert.That(feed.Shown, Is.Empty);

            Tick(feed, 0f);

            Assert.That(feed.Shown.Count, Is.EqualTo(1));
            Assert.That(_promoted.Count, Is.EqualTo(1));
        }

        [Test]
        public void Add_SameMessageWhileShowing_CountsAndRestartsLife()
        {
            var feed = new ToastFeed(maxShown: 3, LifeSeconds);
            feed.Add("Saved", out _);
            Tick(feed, 0f);
            Tick(feed, 1.5f);

            var entry = feed.Add("Saved", out bool mergedIntoShown);

            Assert.That(mergedIntoShown, Is.True);
            Assert.That(entry.Count, Is.EqualTo(2));
            Assert.That(entry.DisplayText, Is.EqualTo("Saved \u00d72"));
            Assert.That(entry.AgeSeconds, Is.EqualTo(0f));
            Assert.That(feed.Shown.Count, Is.EqualTo(1));
        }

        [Test]
        public void Add_SameMessageWhileWaiting_CountsWithoutQueueingAgain()
        {
            var feed = new ToastFeed(maxShown: 3, LifeSeconds);
            for (int i = 0; i < 10; i++) feed.Add("Coin", out _);

            Assert.That(feed.WaitingCount, Is.EqualTo(1));

            Tick(feed, 0f);

            Assert.That(feed.Shown[0].Count, Is.EqualTo(10));
        }

        [Test]
        public void Tick_ShowsAtMostMaxShown_AndPromotesAsOthersExpire()
        {
            var feed = new ToastFeed(maxShown: 2, LifeSeconds);
            feed.Add("A", out _);
            feed.Add("B", out _);
            feed.Add("C", out _);

            Tick(feed, 0f);

            Assert.That(feed.Shown.Count, Is.EqualTo(2));
            Assert.That(feed.WaitingCount, Is.EqualTo(1));

            Tick(feed, LifeSeconds);

            Assert.That(_expired.Count, Is.EqualTo(2));
            Assert.That(feed.Shown.Count, Is.EqualTo(1));
            Assert.That(feed.Shown[0].Message, Is.EqualTo("C"));
        }

        [Test]
        public void Tick_KeepsShownInArrivalOrder()
        {
            var feed = new ToastFeed(maxShown: 3, LifeSeconds);
            feed.Add("First", out _);
            Tick(feed, 0.5f);
            feed.Add("Second", out _);
            Tick(feed, 0f);

            Assert.That(feed.Shown[0].Message, Is.EqualTo("First"));
            Assert.That(feed.Shown[1].Message, Is.EqualTo("Second"));
        }

        [Test]
        public void Clear_DropsShownAndWaiting()
        {
            var feed = new ToastFeed(maxShown: 1, LifeSeconds);
            feed.Add("A", out _);
            feed.Add("B", out _);
            Tick(feed, 0f);

            feed.Clear();

            Assert.That(feed.Shown, Is.Empty);
            Assert.That(feed.WaitingCount, Is.EqualTo(0));
        }
    }
}
