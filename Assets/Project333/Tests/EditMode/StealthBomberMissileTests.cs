using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class StealthBomberMissileTests
    {
        [Test]
        public void MissileAndExplosionSheetsLoadInOrderWithPointFilter()
        {
            var missile = StealthBomberPresentationAssets.MissileFrames;
            var explosion = StealthBomberPresentationAssets.ExplosionFrames;
            Assert.That(missile.Count, Is.EqualTo(StealthBomberPresentationAssets.MissileFrameCount));
            Assert.That(explosion.Count, Is.EqualTo(StealthBomberPresentationAssets.ExplosionFrameCount));
            for (var i = 0; i < missile.Count; i++)
            {
                Assert.That(missile[i].name, Is.EqualTo("Missile_" + i));
                Assert.That(missile[i].rect.size, Is.EqualTo(new Vector2(192f, 192f)));
                Assert.That(missile[i].texture.filterMode, Is.EqualTo(FilterMode.Point));
            }
            for (var i = 0; i < explosion.Count; i++)
            {
                Assert.That(explosion[i].name, Is.EqualTo("Explosion_" + i));
                Assert.That(explosion[i].rect.size, Is.EqualTo(new Vector2(384f, 384f)));
            }
        }

        [Test]
        public void MissileAppearsAfterTheBombBayReleaseAndHitsBeforeTheExplosionEnds()
        {
            Assert.That(StealthBomberPresentationAssets.SpawnDelay, Is.EqualTo(4f / 12f).Within(1e-4f));
            Assert.That(StealthBomberPresentationAssets.ContactDelay, Is.GreaterThan(StealthBomberPresentationAssets.SpawnDelay));
            Assert.That(StealthBomberPresentationAssets.TotalDuration,
                Is.EqualTo(StealthBomberPresentationAssets.ContactDelay + StealthBomberPresentationAssets.ExplosionDuration).Within(1e-4f));
            Assert.That(StealthBomberPresentationAssets.ReleasePoint.y, Is.LessThan(.3f), "Release point sits under the airframe.");
        }

        [Test]
        public void FlightPathStartsAtReleaseAndEndsOnTarget()
        {
            var start = new Vector2(0f, 100f);
            var end = new Vector2(400f, 60f);
            Assert.That(Vector2.Distance(StealthBomberPresentationAssets.FlightPoint(start, end, 200f, 0f, out _), start), Is.LessThan(.01f));
            Assert.That(Vector2.Distance(StealthBomberPresentationAssets.FlightPoint(start, end, 200f, 1f, out var tangent), end), Is.LessThan(.01f));
            Assert.That(tangent.x, Is.GreaterThan(0f), "Flies toward the target.");
            var mid = StealthBomberPresentationAssets.FlightPoint(start, end, 200f, .3f, out _);
            Assert.That(mid.y, Is.LessThan(start.y), "Sinks below the release point before diving in.");
        }
    }
}
