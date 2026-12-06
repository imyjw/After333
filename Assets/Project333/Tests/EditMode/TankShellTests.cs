using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class TankShellTests
    {
        [Test]
        public void ShellAndExplosionSheetsLoadInOrderWithPointFilter()
        {
            var shell = TankPresentationAssets.ShellFrames;
            var explosion = TankPresentationAssets.ExplosionFrames;
            Assert.That(shell.Count, Is.EqualTo(TankPresentationAssets.ShellFrameCount));
            Assert.That(explosion.Count, Is.EqualTo(TankPresentationAssets.ExplosionFrameCount));
            for (var i = 0; i < shell.Count; i++)
            {
                Assert.That(shell[i].name, Is.EqualTo("Shell_" + i));
                Assert.That(shell[i].rect.size, Is.EqualTo(new Vector2(128f, 128f)));
                Assert.That(shell[i].texture.filterMode, Is.EqualTo(FilterMode.Point));
            }
            for (var i = 0; i < explosion.Count; i++)
            {
                Assert.That(explosion[i].name, Is.EqualTo("Explosion_" + i));
                Assert.That(explosion[i].rect.size, Is.EqualTo(new Vector2(256f, 256f)));
            }
        }

        [Test]
        public void CannonFireSoundLoadsWithItsBlastAfterTheLaunchDelay()
        {
            var clip = TankPresentationAssets.AttackSound;
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.length, Is.InRange(1f, 2f), "short firing report with a fading rumble");
            var samples = new float[clip.samples * clip.channels];
            Assert.That(clip.GetData(samples, 0), Is.True);
            var peak = 0f;
            for (var i = 0; i < samples.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            var onset = -1;
            for (var i = 0; i < samples.Length; i++)
                if (Mathf.Abs(samples[i]) > peak * .3f) { onset = i / clip.channels; break; }
            Assert.That(onset / (float)clip.frequency, Is.EqualTo(TankPresentationAssets.LaunchDelay).Within(.02f),
                "the blast lands on the Attack firing frame");
        }

        [Test]
        public void ShellLeavesOnTheFiringFrameAndFlightScalesWithDistance()
        {
            Assert.That(TankPresentationAssets.LaunchDelay, Is.EqualTo(1f / 12f).Within(1e-5f), "Attack frame 1 muzzle blast");
            Assert.That(TankPresentationAssets.GetContactDelay(8f), Is.GreaterThan(TankPresentationAssets.GetContactDelay(1f)));
            Assert.That(TankPresentationAssets.GetFlightDuration(0f), Is.EqualTo(TankPresentationAssets.MinFlightDuration));
            Assert.That(TankPresentationAssets.GetFlightDuration(100f), Is.EqualTo(TankPresentationAssets.MaxFlightDuration));
            Assert.That(TankPresentationAssets.MaxTotalDuration, Is.EqualTo(TankPresentationAssets.LaunchDelay +
                TankPresentationAssets.MaxFlightDuration + TankPresentationAssets.ExplosionDuration).Within(1e-5f));
            var muzzle = TankPresentationAssets.MuzzlePoint;
            Assert.That(muzzle.x, Is.InRange(.8f, .9f));
            Assert.That(muzzle.y, Is.InRange(.25f, .33f));
        }
    }
}
