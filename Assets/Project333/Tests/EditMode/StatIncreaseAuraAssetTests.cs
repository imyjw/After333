using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class StatIncreaseAuraAssetTests
    {
        [TestCase(OccupantStatIncreaseKind.Attack, "Attack")]
        [TestCase(OccupantStatIncreaseKind.MaxHealth, "Health")]
        [TestCase(OccupantStatIncreaseKind.Both, "Both")]
        [TestCase(OccupantStatIncreaseKind.Revive, "Revive")]
        public void EachColourHasTenPointFilteredPixelFramesInOrder(OccupantStatIncreaseKind kind, string sheet)
        {
            var frames = StatIncreaseQiGraphic.GetFrames(kind);
            Assert.That(frames.Count, Is.EqualTo(StatIncreaseQiGraphic.FrameCount));
            for (var i = 0; i < frames.Count; i++)
            {
                Assert.That(frames[i].name, Is.EqualTo(sheet + "_" + i));
                Assert.That(frames[i].rect.width, Is.EqualTo(320f));
                Assert.That(frames[i].rect.height, Is.EqualTo(416f));
                Assert.That(frames[i].texture.filterMode, Is.EqualTo(FilterMode.Point));
            }
        }

        [Test]
        public void ColoursStayDistinct()
        {
            var host = new GameObject("aura", typeof(RectTransform), typeof(CanvasRenderer));
            try
            {
                var graphic = host.AddComponent<StatIncreaseQiGraphic>();
                var body = new Rect(0f, 0f, 70f, 100f);
                graphic.Present(body, 0.3f, OccupantStatIncreaseKind.Attack);
                var red = graphic.PrimaryColor;
                Assert.That(graphic.CurrentFrame, Is.Not.Null);
                Assert.That(graphic.CurrentFrame.name, Is.EqualTo("Attack_3"));
                graphic.Present(body, 0.3f, OccupantStatIncreaseKind.MaxHealth);
                var green = graphic.PrimaryColor;
                Assert.That(graphic.CurrentFrame.name, Is.EqualTo("Health_3"));
                graphic.Present(body, 0.3f, OccupantStatIncreaseKind.Both);
                var gold = graphic.PrimaryColor;
                Assert.That(graphic.CurrentFrame.name, Is.EqualTo("Both_3"));
                graphic.Present(body, 0.3f, OccupantStatIncreaseKind.Revive);
                var purple = graphic.PrimaryColor;
                Assert.That(graphic.CurrentFrame.name, Is.EqualTo("Revive_3"));
                Assert.That(red.r, Is.GreaterThan(red.g * 2f));
                Assert.That(green.g, Is.GreaterThan(green.r * 2f));
                Assert.That(gold.r, Is.GreaterThan(0.7f));
                Assert.That(gold.g, Is.GreaterThan(0.6f));
                Assert.That(gold.b, Is.LessThan(0.2f));
                Assert.That(purple.r, Is.GreaterThan(0.6f));
                Assert.That(purple.b, Is.GreaterThan(0.6f));
                Assert.That(purple.g, Is.LessThan(0.45f));
                graphic.ClearEffect();
                Assert.That(graphic.CurrentFrame, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void AuraSizeIsUniformForSmallAndLargeBodies()
        {
            // User decision 2026-11-25: the aura no longer scales with the body; one aura pixel = cell / 64.
            var host = new GameObject("aura", typeof(RectTransform), typeof(CanvasRenderer));
            try
            {
                var graphic = host.AddComponent<StatIncreaseQiGraphic>();
                const float cellSide = 256f;
                graphic.Present(new Rect(0f, 0f, 40f, 60f), 0.3f, OccupantStatIncreaseKind.Attack, cellSide);
                var small = graphic.PixelScale();
                graphic.Present(new Rect(0f, 0f, 200f, 180f), 0.3f, OccupantStatIncreaseKind.Attack, cellSide);
                var large = graphic.PixelScale();
                Assert.That(small, Is.EqualTo(cellSide / StatIncreaseQiGraphic.UnitCellArtPixels).Within(1e-4f));
                Assert.That(large, Is.EqualTo(small).Within(1e-4f));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
