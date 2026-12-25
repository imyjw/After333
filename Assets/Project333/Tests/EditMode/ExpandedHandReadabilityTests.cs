using System.Collections.Generic;
using NUnit.Framework;
using Project333.Runtime.Presentation.Hand;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class ExpandedHandReadabilityTests
    {
        private static readonly Vector2 BattleCardSize = new Vector2(277f, 370f);
        private static readonly Vector2 CardPivot = new Vector2(0.5f, 0.08f);

        [Test]
        public void AdaptiveFanAngle_ScalesSmoothlyWithCardCountAndCapsModerateTilt()
        {
            var angle1 = HandPresenterLayout.CalculateAdaptiveMaxRotationDegrees(1, 17f);
            var angle2 = HandPresenterLayout.CalculateAdaptiveMaxRotationDegrees(2, 17f);
            var angle6 = HandPresenterLayout.CalculateAdaptiveMaxRotationDegrees(6, 17f);
            var angle10 = HandPresenterLayout.CalculateAdaptiveMaxRotationDegrees(10, 17f);

            Assert.That(angle1, Is.EqualTo(0f));
            Assert.That(angle2, Is.GreaterThan(0f).And.LessThan(angle6));
            Assert.That(angle6, Is.LessThan(angle10));
            Assert.That(angle10, Is.LessThanOrEqualTo(HandPresenterLayout.ExpandedMaxRotationCapDegrees));
            Assert.That(HandPresenterLayout.CalculateAdaptiveMaxRotationDegrees(10, 6f), Is.EqualTo(6f).Within(0.001f));
        }

        [TestCase(2)]
        [TestCase(6)]
        [TestCase(10)]
        public void ExpandedHand_KeepsEveryCardCostVisibleAndBottomInsideScreen(int count)
        {
            var layouts = new List<HandCardFanLayout>();
            var pivots = BuildPivots(count);
            var configured = new HandCardCountSpacing().GetSpacing(count);

            HandPresenterLayout.ComputeHandLayouts(
                layouts,
                visibleCardCount: count,
                isExpanded: true,
                selectedVisibleIndex: -1,
                selectedCardAlwaysExpanded: false,
                configuredSpacing: configured,
                cardSize: BattleCardSize,
                pivots: pivots,
                configuredMaxRotationDegrees: 17f,
                configuredMinimumLargeHandScale: 0.82f,
                configuredSelectedLift: 110f,
                configuredSelectedScaleMultiplier: 1.75f,
                viewportWidth: 1920f,
                viewportHeight: 1080f,
                bottomPadding: 0f);

            Assert.That(layouts.Count, Is.EqualTo(count));

            for (var i = 0; i < count; i++)
            {
                var lowestY = HandPresenterLayout.CalculateLowestCornerY(layouts[i], BattleCardSize, CardPivot);
                Assert.That(lowestY, Is.GreaterThanOrEqualTo(0f), $"Card {i} bottom must stay inside the screen.");

                var topY = layouts[i].AnchoredPosition.y + (1f - CardPivot.y) * BattleCardSize.y * layouts[i].Scale;
                Assert.That(topY, Is.LessThan(390f), $"Unselected expanded card {i} must minimize lower battlefield occlusion.");

                if (i + 1 < count)
                {
                    var gap = layouts[i + 1].AnchoredPosition.x - layouts[i].AnchoredPosition.x;
                    var minCostExposure = BattleCardSize.x * layouts[i].Scale * 0.40f;
                    Assert.That(gap, Is.GreaterThanOrEqualTo(minCostExposure),
                        $"Card {i} top-left cost area must stay exposed from card {i + 1}.");
                }
            }
        }

        [TestCase(0, 1920f)]
        [TestCase(5, 1920f)]
        [TestCase(9, 1920f)]
        [TestCase(0, 1280f)]
        [TestCase(9, 1280f)]
        [TestCase(4, 1440f)]
        public void SelectedCard_StaysFullyInsideScreenAndPushesNeighborsApart(int selectedIndex, float viewportWidth)
        {
            const int count = 10;
            var pivots = BuildPivots(count);
            var baseline = new List<HandCardFanLayout>();
            var withSelection = new List<HandCardFanLayout>();

            HandPresenterLayout.ComputeHandLayouts(
                baseline, count, true, -1, false, 100f, BattleCardSize, pivots,
                17f, 0.82f, 110f, 1.75f, viewportWidth, 1080f, 0f);
            HandPresenterLayout.ComputeHandLayouts(
                withSelection, count, true, selectedIndex, false, 100f, BattleCardSize, pivots,
                17f, 0.82f, 110f, 1.75f, viewportWidth, 1080f, 0f);

            var sel = withSelection[selectedIndex];
            Assert.That(sel.RotationDegrees, Is.EqualTo(0f), "Selected card must stand upright.");
            Assert.That(sel.Scale, Is.GreaterThan(baseline[selectedIndex].Scale), "Selected card must enlarge cleanly.");

            // All 4 edges of the selected card stay strictly inside the screen.
            var halfW = BattleCardSize.x * sel.Scale * 0.5f;
            var bottomY = sel.AnchoredPosition.y - CardPivot.y * BattleCardSize.y * sel.Scale;
            var topY = sel.AnchoredPosition.y + (1f - CardPivot.y) * BattleCardSize.y * sel.Scale;
            Assert.That(sel.AnchoredPosition.x - halfW, Is.GreaterThanOrEqualTo(-viewportWidth * 0.5f));
            Assert.That(sel.AnchoredPosition.x + halfW, Is.LessThanOrEqualTo(viewportWidth * 0.5f));
            Assert.That(bottomY, Is.GreaterThanOrEqualTo(0f));
            Assert.That(topY, Is.LessThanOrEqualTo(1080f));

            // On wide enough screens (no viewport fit compression overriding push), immediate neighbors part away.
            if (viewportWidth >= 1920f)
            {
                if (selectedIndex > 0)
                {
                    Assert.That(withSelection[selectedIndex - 1].AnchoredPosition.x,
                        Is.LessThan(baseline[selectedIndex - 1].AnchoredPosition.x - 10f),
                        "Left neighbor should be pushed leftward away from the selected card.");
                }

                if (selectedIndex + 1 < count)
                {
                    Assert.That(withSelection[selectedIndex + 1].AnchoredPosition.x,
                        Is.GreaterThan(baseline[selectedIndex + 1].AnchoredPosition.x + 10f),
                        "Right neighbor should be pushed rightward away from the selected card.");
                }
            }
        }

        [Test]
        public void CompactMode_PreservesToggleRatioWithoutBreakingCompactBehavior()
        {
            var pivots = BuildPivots(6);
            var compact = new List<HandCardFanLayout>();
            var expanded = new List<HandCardFanLayout>();

            HandPresenterLayout.ComputeHandLayouts(
                compact, 6, false, -1, false, 150f, BattleCardSize, pivots,
                17f, 0.82f, 110f, 1.75f, 1920f, 1080f, 0f);
            HandPresenterLayout.ComputeHandLayouts(
                expanded, 6, true, -1, false, 150f, BattleCardSize, pivots,
                17f, 0.82f, 110f, 1.75f, 1920f, 1080f, 0f);

            for (var i = 0; i < 6; i++)
            {
                Assert.That(compact[i].Scale, Is.LessThan(0.51f));
                Assert.That(expanded[i].Scale, Is.GreaterThan(compact[i].Scale * 2f));
            }
        }

        private static Vector2[] BuildPivots(int count)
        {
            var pivots = new Vector2[count];
            for (var i = 0; i < count; i++) pivots[i] = CardPivot;
            return pivots;
        }
    }
}
