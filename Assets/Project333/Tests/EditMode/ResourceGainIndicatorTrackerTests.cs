using NUnit.Framework;
using Project333.Runtime.Presentation.HUD;

namespace Project333.Tests.EditMode
{
    // User request 2026-11-22: show "amount+n" for 3 seconds after each gain;
    // amount stays white, +n is blue (mana), green (qi), red (power), gold (gold).
    // User request 2026-12-20 (AG-20261220-03): also show red "-n" for 3 seconds when spending
    // (including when insufficient civilization resource falls back to gold).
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
            Assert.That(tracker.HasVisibleIndicator(12.9f), Is.True);

            Assert.That(tracker.Format(3, 13f), Is.EqualTo("6"));
            Assert.That(tracker.HasVisibleGain(13f), Is.False);
            Assert.That(tracker.HasVisibleIndicator(13f), Is.False);
        }

        [Test]
        public void Spend_ShowsRedMinusSuffixForThreeSeconds_IncludingGoldFallback()
        {
            var tracker = new ResourceGainIndicatorTracker();
            tracker.Observe(new[] { 1, 0, 0, 4 }, 0f);

            // Casting a 3-mana card with 1 mana pays 1 mana + 2 gold.
            Assert.That(tracker.Observe(new[] { 0, 0, 0, 2 }, 10f), Is.True);
            Assert.That(tracker.GetVisibleSpend(0, 10f), Is.EqualTo(1));
            Assert.That(tracker.GetVisibleSpend(3, 10f), Is.EqualTo(2));
            Assert.That(tracker.HasVisibleIndicator(12.9f), Is.True);
            Assert.That(tracker.HasVisibleGain(10f), Is.False);
            Assert.That(tracker.Format(0, 10f), Is.EqualTo($"0<color={ResourceGainIndicatorTracker.SpendColor}>-1</color>"));
            Assert.That(tracker.Format(3, 12.9f), Is.EqualTo($"2<color={ResourceGainIndicatorTracker.SpendColor}>-2</color>"));

            Assert.That(tracker.Format(0, 13f), Is.EqualTo("0"));
            Assert.That(tracker.Format(3, 13f), Is.EqualTo("2"));
            Assert.That(tracker.HasVisibleIndicator(13f), Is.False);
        }

        [Test]
        public void NewChange_ReplacesPreviousIndicatorAndRestartsTimer()
        {
            var tracker = new ResourceGainIndicatorTracker();
            tracker.Observe(new[] { 0, 0, 0, 5 }, 0f);

            tracker.Observe(new[] { 0, 0, 0, 8 }, 2f);
            Assert.That(tracker.Format(3, 2f), Is.EqualTo("8<color=#FFD23F>+3</color>"));

            // Spending while a gain is showing replaces +n with red -n and restarts the timer.
            tracker.Observe(new[] { 0, 0, 0, 4 }, 4f);
            Assert.That(tracker.Format(3, 6.5f), Is.EqualTo($"4<color={ResourceGainIndicatorTracker.SpendColor}>-4</color>"));
            Assert.That(tracker.Format(3, 7f), Is.EqualTo("4"));

            // Gaining while a spend is showing replaces -n with colored +n and restarts the timer.
            tracker.Observe(new[] { 0, 0, 0, 2 }, 10f);
            Assert.That(tracker.Format(3, 10.5f), Is.EqualTo($"2<color={ResourceGainIndicatorTracker.SpendColor}>-2</color>"));
            tracker.Observe(new[] { 0, 0, 0, 5 }, 11f);
            Assert.That(tracker.Format(3, 13.5f), Is.EqualTo("5<color=#FFD23F>+3</color>"));
            Assert.That(tracker.Format(3, 14f), Is.EqualTo("5"));
        }

        [Test]
        public void Reset_ClearsIndicatorsAndBaseline()
        {
            var tracker = new ResourceGainIndicatorTracker();
            tracker.Observe(new[] { 2, 0, 0, 5 }, 0f);
            tracker.Observe(new[] { 5, 0, 0, 2 }, 1f);
            Assert.That(tracker.HasVisibleIndicator(1f), Is.True);

            tracker.Reset();
            Assert.That(tracker.HasVisibleIndicator(1f), Is.False);
            Assert.That(tracker.HasVisibleGain(1f), Is.False);
            Assert.That(tracker.Observe(new[] { 0, 0, 0, 3 }, 2f), Is.False);
        }
    }
}
