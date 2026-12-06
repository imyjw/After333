using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class A413BulletBurstTests
    {
        [Test]
        public void BulletAndImpactSheetsLoadInOrderWithPointFilter()
        {
            var bullet = A413PresentationAssets.BulletFrames;
            var impact = A413PresentationAssets.ImpactFrames;
            Assert.That(bullet.Count, Is.EqualTo(A413PresentationAssets.BulletFrameCount));
            Assert.That(impact.Count, Is.EqualTo(A413PresentationAssets.ImpactFrameCount));
            for (var i = 0; i < bullet.Count; i++)
            {
                Assert.That(bullet[i].name, Is.EqualTo("Bullet_" + i));
                Assert.That(bullet[i].rect.size, Is.EqualTo(new Vector2(128f, 128f)));
                Assert.That(bullet[i].texture.filterMode, Is.EqualTo(FilterMode.Point));
            }
            for (var i = 0; i < impact.Count; i++)
            {
                Assert.That(impact[i].name, Is.EqualTo("Impact_" + i));
                Assert.That(impact[i].rect.size, Is.EqualTo(new Vector2(128f, 128f)));
            }
        }

        [Test]
        public void TripleAttackFiresSixRoundsInsideTheMuzzleFlashFrames()
        {
            var rounds = A413PresentationAssets.GetRoundCount(3);
            Assert.That(rounds, Is.EqualTo(6));
            Assert.That(A413PresentationAssets.GetShotTime(0, rounds), Is.EqualTo(1f / 12f).Within(1e-4f), "first round on Attack frame 1");
            Assert.That(A413PresentationAssets.GetShotInterval(rounds), Is.EqualTo(1f / 24f).Within(1e-5f),
                "one round per RifleBurst.wav gunshot, 1/24 s apart");
            Assert.That(A413PresentationAssets.GetShotTime(rounds - 1, rounds), Is.LessThan(4f / 12f), "last round before the recover frame");
            Assert.That(A413PresentationAssets.GetRoundCount(0), Is.EqualTo(2));
            Assert.That(A413PresentationAssets.GetRoundCount(99), Is.EqualTo(A413PresentationAssets.MaxRounds));
            Assert.That(A413PresentationAssets.GetShotTime(A413PresentationAssets.MaxRounds - 1, A413PresentationAssets.MaxRounds),
                Is.LessThan(4f / 12f), "dense bursts compress into the same firing window");
        }

        [Test]
        public void RifleBurstSoundLoadsAndCoversTheSixShots()
        {
            var clip = A413PresentationAssets.AttackSound;
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.length, Is.GreaterThan(A413PresentationAssets.GetShotTime(5, 6)));
            Assert.That(clip.length, Is.LessThan(1.5f), "trimmed burst, not the raw recording");
        }

        [Test]
        public void ContactDelayGrowsWithDistanceWithinFlightBounds()
        {
            var near = A413PresentationAssets.GetContactDelay(3, 0.2f);
            var far = A413PresentationAssets.GetContactDelay(3, 8f);
            Assert.That(far, Is.GreaterThan(near));
            Assert.That(far, Is.LessThanOrEqualTo(A413PresentationAssets.GetMaxTotalDuration(3) - A413PresentationAssets.ImpactDuration + 1e-4f));
            Assert.That(A413PresentationAssets.GetFlightDuration(0f), Is.EqualTo(A413PresentationAssets.MinFlightDuration));
            Assert.That(A413PresentationAssets.GetFlightDuration(100f), Is.EqualTo(A413PresentationAssets.MaxFlightDuration));
        }
    }
}
