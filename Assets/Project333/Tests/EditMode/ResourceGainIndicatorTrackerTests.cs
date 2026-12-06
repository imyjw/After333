using NUnit.Framework;
using Project333.Runtime.Presentation.HUD;

namespace Project333.Tests.EditMode
{
    // User request 2026-11-22: show "amount+n" for 3 seconds after each gain;
    // amount stays white, +n is blue (mana), green (qi), red (power), gold (gold).
    public sealed class ResourceGainIndicatorTrackerTests
    {
        [Test]
        public void Gain_ShowsColoredSuffixForThreeSeconds()
        {
            var tracker = new ResourceGainIndicatorTracker();
            Assert.That(tracker.Observe(new[] { 0, 0, 0, 3 }, 0f), Is.False, "first values are the baseline");
            Assert.That(tracker.Format(3, 0f), Is.EqualTo("3"));

            Assert.That(tracker.Observe(new[] { 3, 1, 2, 6 }, 10f), Is.True);
            Assert.That(tracker.Format(0, 10f), Is.EqualTo("3<color=#4DA6FF>+3</color>"));
            Assert.That(tracker.Format(1, 10f), Is.EqualTo("1<color=#4CE65A>+1</color>"));
            Assert.That(tracker.Format(2, 10f), Is.EqualTo("2<color=#FF4D4D>+2</color>"));
            Assert.That(tracker.Format(3, 12.9f), Is.EqualTo("6<color=#FFD23F>+3</color>"));
            Assert.That(tracker.HasVisibleGain(12.9f), Is.True);

            Assert.That(tracker.Format(3, 13f), Is.EqualTo("6"));
            Assert.That(tracker.HasVisibleGain(13f), Is.False);
        }

        [Test]
        public void Spending_DoesNotShow_AndNewGainRestartsTimerWithLatestAmount()
        {
            var tracker = new ResourceGainIndicatorTracker();
            tracker.Observe(new[] { 0, 0, 0, 5 }, 0f);
            Assert.That(tracker.Observe(new[] { 0, 0, 0, 2 }, 1f), Is.False);
            Assert.That(tracker.Format(3, 1f), Is.EqualTo("2"));

            tracker.Observe(new[] { 0, 0, 0, 5 }, 2f);
            tracker.Observe(new[] { 0, 0, 0, 7 }, 4f);
            Assert.That(tracker.Format(3, 6.5f), Is.EqualTo("7<color=#FFD23F>+2</color>"));
            Assert.That(tracker.Format(3, 7f), Is.EqualTo("7"));

            // Spending while a gain is showing updates the amount but keeps the +n until it expires.
            tracker.Observe(new[] { 0, 0, 0, 9 }, 10f);
            tracker.Observe(new[] { 0, 0, 0, 4 }, 11f);
            Assert.That(tracker.Format(3, 11f), Is.EqualTo("4<color=#FFD23F>+2</color>"));
        }

        [Test]
        public void Reset_ClearsIndicatorsAndBaseline()
        {
            var tracker = new ResourceGainIndicatorTracker();
            tracker.Observe(new[] { 0, 0, 0, 0 }, 0f);
            tracker.Observe(new[] { 3, 0, 0, 0 }, 1f);
            tracker.Reset();
            Assert.That(tracker.HasVisibleGain(1f), Is.False);
            Assert.That(tracker.Observe(new[] { 0, 0, 0, 3 }, 2f), Is.False);
        }
    }
}
