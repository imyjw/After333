using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class ElfArrowVfxTests
    {
        [Test]
        public void ArrowResources_LoadBothScoutAndElderSpritesWithExpectedDimensions()
        {
            var scoutTex = Resources.Load<Texture2D>(ElfArrowVfx.ScoutArrowResourcePath);
            Assert.That(scoutTex, Is.Not.Null);
            Assert.That(scoutTex.width, Is.EqualTo(156));
            Assert.That(scoutTex.height, Is.EqualTo(60));

            var elderTex = Resources.Load<Texture2D>(ElfArrowVfx.ElderArrowResourcePath);
            Assert.That(elderTex, Is.Not.Null);
            Assert.That(elderTex.width, Is.EqualTo(145));
            Assert.That(elderTex.height, Is.EqualTo(64));

            var scoutSprite = ElfArrowVfx.GetArrowSprite(ElfArrowVfx.ScoutArrowResourcePath);
            var elderSprite = ElfArrowVfx.GetArrowSprite(ElfArrowVfx.ElderArrowResourcePath);
            Assert.That(scoutSprite, Is.Not.Null);
            Assert.That(elderSprite, Is.Not.Null);

            Assert.That(ElfArrowVfx.IsElfArrowAttacker(ElfArrowVfx.ElfLongbowScoutCardId), Is.True);
            Assert.That(ElfArrowVfx.IsElfArrowAttacker(ElfArrowVfx.ElfElderCardId), Is.True);
            Assert.That(ElfArrowVfx.IsElfArrowAttacker("Goblin"), Is.False);
            Assert.That(ElfArrowVfx.GetArrowResourcePath(ElfArrowVfx.ElfLongbowScoutCardId), Is.EqualTo(ElfArrowVfx.ScoutArrowResourcePath));
            Assert.That(ElfArrowVfx.GetArrowResourcePath(ElfArrowVfx.ElfElderCardId), Is.EqualTo(ElfArrowVfx.ElderArrowResourcePath));
            Assert.That(ElfArrowVfx.GetArrowBaseWidth(ElfArrowVfx.ElfLongbowScoutCardId), Is.EqualTo(60f).Within(0.001f), "2026-11-30: width 60");
            Assert.That(ElfArrowVfx.GetArrowBaseWidth(ElfArrowVfx.ElfElderCardId), Is.EqualTo(60f).Within(0.001f), "2026-11-30: width 60");
        }

        [Test]
        public void EvaluateStraightPoint_FliesStrictlyCollinearlyFromStartToEnd()
        {
            var start = new Vector2(100f, 50f);
            var end = new Vector2(400f, 200f);
            var expectedDir = (end - start).normalized;

            for (var i = 0; i <= 10; i++)
            {
                var t = i / 10f;
                var point = ElfArrowVfx.EvaluateStraightPoint(start, end, t, out var dir);
                var expectedPoint = Vector2.Lerp(start, end, t);
                Assert.That(Vector2.Distance(point, expectedPoint), Is.LessThan(0.001f));
                Assert.That(Vector2.Distance(dir, expectedDir), Is.LessThan(0.001f));
            }
        }

        [Test]
        public void EvaluatePiercingPoint_FliesStraightToFrontThenBendsStraightToRear()
        {
            var start = new Vector2(0f, 0f);
            var front = new Vector2(300f, 150f);
            var rear = new Vector2(300f, 350f);
            const float firstDuration = 0.20f;
            const float secondDuration = 0.10f;

            // Midpoint of first segment: straight from start to front
            var p1 = ElfArrowVfx.EvaluatePiercingPoint(start, front, rear, firstDuration, secondDuration, 0.10f, out var dir1);
            Assert.That(Vector2.Distance(p1, new Vector2(150f, 75f)), Is.LessThan(0.001f));
            Assert.That(Vector2.Distance(dir1, (front - start).normalized), Is.LessThan(0.001f));

            // Transition at front: now heading straight from front to rear (bent upward along +Y)
            var pBend = ElfArrowVfx.EvaluatePiercingPoint(start, front, rear, firstDuration, secondDuration, firstDuration, out var dirBend);
            Assert.That(Vector2.Distance(pBend, front), Is.LessThan(0.001f));
            Assert.That(Vector2.Distance(dirBend, Vector2.up), Is.LessThan(0.001f));

            // Midpoint of second segment: straight from front to rear
            var p2 = ElfArrowVfx.EvaluatePiercingPoint(start, front, rear, firstDuration, secondDuration, firstDuration + 0.05f, out var dir2);
            Assert.That(Vector2.Distance(p2, new Vector2(300f, 250f)), Is.LessThan(0.001f));
            Assert.That(Vector2.Distance(dir2, Vector2.up), Is.LessThan(0.001f));

            // End of second segment: arrives at rear
            var pEnd = ElfArrowVfx.EvaluatePiercingPoint(start, front, rear, firstDuration, secondDuration, firstDuration + secondDuration, out _);
            Assert.That(Vector2.Distance(pEnd, rear), Is.LessThan(0.001f));
        }
    }
}
