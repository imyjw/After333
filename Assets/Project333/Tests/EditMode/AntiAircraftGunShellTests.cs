using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class AntiAircraftGunShellTests
    {
        [Test]
        public void ShellAndFlakSheetsLoadInOrderWithPointFilter()
        {
            var shell = AntiAircraftGunPresentationAssets.ShellFrames;
            var burst = AntiAircraftGunPresentationAssets.BurstFrames;
            Assert.That(shell.Count, Is.EqualTo(AntiAircraftGunPresentationAssets.ShellFrameCount));
            Assert.That(burst.Count, Is.EqualTo(AntiAircraftGunPresentationAssets.BurstFrameCount));
            for (var i = 0; i < shell.Count; i++)
            {
                Assert.That(shell[i].name, Is.EqualTo("Shell_" + i));
                Assert.That(shell[i].rect.size, Is.EqualTo(new Vector2(128f, 128f)));
                Assert.That(shell[i].texture.filterMode, Is.EqualTo(FilterMode.Point));
            }
            for (var i = 0; i < burst.Count; i++)
            {
                Assert.That(burst[i].name, Is.EqualTo("FlakBurst_" + i));
                Assert.That(burst[i].rect.size, Is.EqualTo(new Vector2(256f, 256f)));
            }
        }

        [Test]
        public void FlightIsNearlyStraightAndEndsOnTheTarget()
        {
            var start = new Vector2(0f, 100f);
            var end = new Vector2(400f, 60f);
            const float cellSide = 100f;
            Assert.That(AntiAircraftGunPresentationAssets.FlightPoint(start, end, cellSide, 0f, out _), Is.EqualTo(start));
            Assert.That(Vector2.Distance(AntiAircraftGunPresentationAssets.FlightPoint(start, end, cellSide, 1f, out _), end),
                Is.LessThan(.01f));
            var maxDeviation = 0f;
            for (var i = 0; i <= 20; i++)
            {
                var t = i / 20f;
                var p = AntiAircraftGunPresentationAssets.FlightPoint(start, end, cellSide, t, out _);
                maxDeviation = Mathf.Max(maxDeviation, Mathf.Abs(p.y - Mathf.Lerp(start.y, end.y, t)));
            }
            Assert.That(maxDeviation, Is.LessThanOrEqualTo(cellSide * AntiAircraftGunPresentationAssets.ArcLift + .01f),
                "user request: almost straight, not a lob");
            Assert.That(maxDeviation, Is.GreaterThan(0f));
        }

        [Test]
        public void ShellLeavesOnTheFiringFrameAndFlightScalesWithDistance()
        {
            Assert.That(AntiAircraftGunPresentationAssets.LaunchDelay, Is.EqualTo(1f / 12f).Within(1e-5f));
            Assert.That(AntiAircraftGunPresentationAssets.GetContactDelay(6f),
                Is.GreaterThan(AntiAircraftGunPresentationAssets.GetContactDelay(1f)));
            Assert.That(AntiAircraftGunPresentationAssets.GetFlightDuration(0f),
                Is.EqualTo(AntiAircraftGunPresentationAssets.MinFlightDuration));
            Assert.That(AntiAircraftGunPresentationAssets.GetFlightDuration(100f),
                Is.EqualTo(AntiAircraftGunPresentationAssets.MaxFlightDuration));
        }
    }
}
