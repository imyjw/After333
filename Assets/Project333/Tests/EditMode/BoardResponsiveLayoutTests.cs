using NUnit.Framework;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class BoardResponsiveLayoutTests
    {
        private static BoardResponsiveLayout Battle(int width, int height, Rect safe) =>
            BoardResponsiveLayoutCalculator.CalculateForBattle(
                width, height, safe, .9f, 24f, 48f, new Vector2(8f, 8f), 1f, 170f);

        [TestCase(1280, 720, 0, 0, 0, 0)]
        [TestCase(1600, 900, 0, 0, 0, 0)]
        [TestCase(1920, 1080, 0, 0, 0, 0)]
        [TestCase(2340, 1080, 0, 0, 0, 0)]
        [TestCase(3200, 1440, 0, 0, 0, 0)]
        [TestCase(2560, 1080, 0, 0, 0, 0)]
        [TestCase(1440, 1080, 0, 0, 0, 0)]
        [TestCase(2340, 1080, 132, 24, 8, 0)]
        [TestCase(2340, 1080, 0, 35, 144, 12)]
        [TestCase(1024, 768, 0, 0, 44, 22)]
        public void Battle_TileHitRectsStayBetweenSideControlsAndInsideSafeArea(
            int w, int h, int left, int bottom, int right, int top)
        {
            var safe = Rect.MinMaxRect(left, bottom, w - right, h - top);
            var layout = Battle(w, h, safe);
            var scale = h / 1080f;
            var half = layout.TileSize * .5f;
            foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
            for (var column = 0; column < BoardState.ColumnCount; column++)
            for (var row = 0; row < BoardState.RowCount; row++)
            {
                var center = layout.GetTileCenter(owner, new TileCoord(column, row)) + new Vector2(w, h) * .5f;
                Assert.That(center.x - half.x, Is.GreaterThanOrEqualTo(safe.xMin + 158f * scale));
                Assert.That(center.x + half.x, Is.LessThanOrEqualTo(safe.xMax - 150f * scale));
                Assert.That(center.y - half.y, Is.GreaterThanOrEqualTo(safe.yMin));
                Assert.That(center.y + half.y, Is.LessThanOrEqualTo(safe.yMax - safe.height * .05f + .01f));
            }
            var back = new TileCoord(2, 1);
            var leftEdge = w * .5f + layout.GetTileCenter(PlayerId.Player, back).x - half.x;
            var rightEdge = w * .5f + layout.GetTileCenter(PlayerId.AI, back).x + half.x;
            // Bound the clearance on both sides: overlap and excess empty space are regressions.
            Assert.That((leftEdge - safe.xMin) / scale - 158f, Is.InRange(5.9f, 6.1f));
            Assert.That((safe.xMax - rightEdge) / scale - 150f, Is.InRange(13.9f, 14.1f));
            var gap = layout.AIBoardCenter.x - layout.PlayerBoardCenter.x - 2f * layout.TileSize.x - layout.TileGap.x;
            Assert.That(gap, Is.GreaterThanOrEqualTo(Mathf.Min(448f * scale, safe.width * .34f) - .01f));
            Assert.That(layout.PlayerBoardCenter.x + layout.AIBoardCenter.x, Is.EqualTo(left - right).Within(.01f));
        }

        [Test]
        public void Battle_NarrowsCenterBeforeShrinkingTilesAndRestoresWideLayout()
        {
            var wide = Battle(2400, 1080, new Rect(0, 0, 2400, 1080));
            var standard = Battle(1920, 1080, new Rect(0, 0, 1920, 1080));
            var tablet = Battle(1440, 1080, new Rect(0, 0, 1440, 1080));
            Assert.That(wide.TileSize.x, Is.EqualTo(188f).Within(.01f));
            Assert.That(wide.PlayerBoardCenter.x, Is.EqualTo(-844f).Within(.01f));
            Assert.That(standard.TileSize, Is.EqualTo(wide.TileSize));
            Assert.That(tablet.TileSize.x, Is.LessThan(standard.TileSize.x));
            Assert.That(tablet.TileSize.x, Is.EqualTo(132f).Within(.01f));
            Assert.That(Battle(1920, 1080, Rect.zero).PlayerBoardCenter, Is.EqualTo(standard.PlayerBoardCenter));
        }

        [Test]
        public void Calculate_LandscapeScreen_FillsHeightAndKeepsBoardsOnTheirSides()
        {
            var layout = BoardResponsiveLayoutCalculator.Calculate(
                1920,
                1080,
                new Rect(0f, 0f, 1920f, 1080f),
                0.9f,
                24f,
                48f,
                new Vector2(8f, 8f),
                1f);

            Assert.That(layout.TileSize.x, Is.EqualTo(188f).Within(0.001f));
            Assert.That(layout.TileSize.y, Is.EqualTo(188f).Within(0.001f));

            var playerFrontTop = layout.GetTileCenter(PlayerId.Player, new TileCoord(0, 0));
            var playerBackTop = layout.GetTileCenter(PlayerId.Player, new TileCoord(0, 1));
            var aiFrontBottom = layout.GetTileCenter(PlayerId.AI, new TileCoord(0, 0));
            var aiBackBottom = layout.GetTileCenter(PlayerId.AI, new TileCoord(0, 1));

            Assert.That(playerFrontTop.x, Is.LessThan(0f));
            Assert.That(playerFrontTop.x, Is.GreaterThan(playerBackTop.x));
            Assert.That(aiFrontBottom.x, Is.GreaterThan(0f));
            Assert.That(aiFrontBottom.x, Is.LessThan(aiBackBottom.x));
            Assert.That(playerFrontTop.y, Is.EqualTo(-aiFrontBottom.y).Within(0.001f));
        }

        [Test]
        public void Calculate_PortraitScreen_UsesSideWidthAsSizeLimit()
        {
            var layout = BoardResponsiveLayoutCalculator.Calculate(
                720,
                1280,
                new Rect(0f, 0f, 720f, 1280f),
                0.9f,
                24f,
                48f,
                new Vector2(8f, 8f),
                1f);

            Assert.That(layout.TileSize, Is.EqualTo(new Vector2(152f, 152f)));

            var playerBack = layout.GetTileCenter(PlayerId.Player, new TileCoord(2, 1));
            var playerFront = layout.GetTileCenter(PlayerId.Player, new TileCoord(2, 0));
            Assert.That(playerBack.x - layout.TileSize.x * 0.5f, Is.GreaterThanOrEqualTo(-360f));
            Assert.That(playerFront.x + layout.TileSize.x * 0.5f, Is.LessThan(0f));
        }

        [Test]
        public void Calculate_NotchedSafeArea_CentersBothBoardsSymmetrically()
        {
            var layout = BoardResponsiveLayoutCalculator.Calculate(
                2400,
                1080,
                new Rect(100f, 0f, 2200f, 1080f),
                0.9f,
                24f,
                48f,
                new Vector2(8f, 8f),
                1f);

            Assert.That(layout.PlayerBoardCenter.x, Is.EqualTo(-layout.AIBoardCenter.x).Within(0.001f));
            Assert.That(layout.PlayerBoardCenter.y, Is.Zero.Within(0.001f));
            Assert.That(layout.AIBoardCenter.y, Is.Zero.Within(0.001f));
        }

        [Test]
        public void Calculate_OutwardOffset_MovesBoardsWithoutChangingTileSize()
        {
            var baseline = BoardResponsiveLayoutCalculator.Calculate(
                1920,
                1080,
                new Rect(0f, 0f, 1920f, 1080f),
                0.9f,
                24f,
                48f,
                new Vector2(8f, 8f),
                1f);
            var shifted = BoardResponsiveLayoutCalculator.Calculate(
                1920,
                1080,
                new Rect(0f, 0f, 1920f, 1080f),
                0.9f,
                24f,
                48f,
                new Vector2(8f, 8f),
                1f,
                32f);

            Assert.That(shifted.TileSize, Is.EqualTo(baseline.TileSize));
            Assert.That(shifted.PlayerBoardCenter.x, Is.EqualTo(baseline.PlayerBoardCenter.x - 32f));
            Assert.That(shifted.AIBoardCenter.x, Is.EqualTo(baseline.AIBoardCenter.x + 32f));
        }

        [Test]
        public void CalculateUniformTileScale_DoubledSquareTile_ReturnsTwo()
        {
            var scale = BoardResponsiveLayoutCalculator.CalculateUniformTileScale(
                new Vector2(160f, 160f),
                new Vector2(80f, 80f));

            Assert.That(scale, Is.EqualTo(2f).Within(0.001f));
        }

        [Test]
        public void CalculateUniformTileScale_NonSquareTile_UsesSmallerAxis()
        {
            var scale = BoardResponsiveLayoutCalculator.CalculateUniformTileScale(
                new Vector2(160f, 120f),
                new Vector2(80f, 80f));

            Assert.That(scale, Is.EqualTo(1.5f).Within(0.001f));
        }

        [Test]
        public void ScaleTileRelativeOffset_DoubledTile_DoublesOffset()
        {
            var scaledOffset = BoardResponsiveLayoutCalculator.ScaleTileRelativeOffset(
                new Vector2(0f, 50f),
                new Vector2(160f, 160f),
                new Vector2(80f, 80f));

            Assert.That(scaledOffset, Is.EqualTo(new Vector2(0f, 100f)));
        }
    }
}
