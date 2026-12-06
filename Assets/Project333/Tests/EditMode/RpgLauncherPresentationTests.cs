using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class RpgLauncherPresentationTests
    {
        private const BindingFlags StaticHidden = BindingFlags.Static | BindingFlags.NonPublic;
        private const BindingFlags InstanceHidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void RpgSheets_HaveExpectedDimensionsPointUncompressedImportAndExactSlices()
        {
            AssertSheet(RpgLauncherVfx.LauncherSheetResourcePath, 4096, 512, RpgLauncherVfx.LauncherFrameCount, 1024f, RpgLauncherVfx.LauncherFrames);
            AssertSheet(RpgLauncherVfx.RocketSheetResourcePath, 2048, 512, RpgLauncherVfx.RocketFrameCount, 512f, RpgLauncherVfx.RocketFrames);
            AssertSheet(RpgLauncherVfx.ExplosionSheetResourcePath, 4096, 512, RpgLauncherVfx.ExplosionFrameCount, 512f, RpgLauncherVfx.ExplosionFrames);
        }

        [Test]
        public void RpgLauncherVfx_SpawnsAtScreenCenterOnTargetY_FacesTarget_FliesStraight_AndExplodesOnTarget()
        {
            var canvasGo = new GameObject("RpgTestCanvas", typeof(RectTransform), typeof(Canvas));
            var canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1280f, 720f);
            var boardGo = new GameObject("RpgTestBoard", typeof(BoardPresenter));
            var board = boardGo.GetComponent<BoardPresenter>();
            var hostGo = new GameObject("RpgVfxHost", typeof(RpgLauncherVfx));
            var vfx = hostGo.GetComponent<RpgLauncherVfx>();

            try
            {
                // Horizontal battlefield: Player board on left (x < 0), AI board on right (x > 0).
                var playerTiles = CreateHorizontalBoardTiles(canvasRect, PlayerId.Player, boardCenterX: -380f);
                var aiTiles = CreateHorizontalBoardTiles(canvasRect, PlayerId.AI, boardCenterX: 380f);
                typeof(BoardPresenter).GetField("_playerTileViews", InstanceHidden).SetValue(board, playerTiles);
                typeof(BoardPresenter).GetField("_aiTileViews", InstanceHidden).SetValue(board, aiTiles);
                Canvas.ForceUpdateCanvases();

                // 1) Target on RIGHT board (AI coord (1, 1), y = +96, x > 0) -> faces RIGHT (+1)
                var rightTargetCoord = new TileCoord(1, 1);
                var rightTargetPos = FindTileLocalPosition(aiTiles, rightTargetCoord);
                var duration = vfx.Play(board, PlayerId.AI, rightTargetCoord);
                Assert.That(duration, Is.EqualTo(RpgLauncherVfx.DurationSeconds).Within(0.0001f));
                Assert.That(vfx.IsPlaying, Is.True);
                Assert.That(vfx.FacingDirection, Is.EqualTo(1f));
                Assert.That(vfx.LauncherImage.enabled, Is.True);
                Assert.That(vfx.LauncherImage.sprite, Is.EqualTo(RpgLauncherVfx.LauncherFrames[0]));
                Assert.That(vfx.LauncherImage.rectTransform.localScale.x, Is.EqualTo(1f));
                Assert.That(vfx.LauncherImage.rectTransform.localPosition.x, Is.EqualTo(0f).Within(1f));
                Assert.That(vfx.LauncherImage.rectTransform.localPosition.y, Is.EqualTo(rightTargetPos.y).Within(1f));
                Assert.That(vfx.RocketImage.enabled, Is.False);
                Assert.That(vfx.ExplosionImage.enabled, Is.False);

                // Mid-flight straight horizontal motion toward right target
                vfx.EvaluateAtElapsedForTest(RpgLauncherVfx.LauncherAimHoldSeconds + 0.04f);
                var rocketXEarly = vfx.RocketImage.rectTransform.localPosition.x;
                Assert.That(vfx.RocketImage.enabled, Is.True);
                Assert.That(vfx.RocketImage.rectTransform.localScale.x, Is.EqualTo(1f));
                Assert.That(vfx.RocketImage.rectTransform.localPosition.y, Is.EqualTo(rightTargetPos.y).Within(1f));
                Assert.That(vfx.LauncherImage.sprite, Is.EqualTo(RpgLauncherVfx.LauncherFrames[1]));

                vfx.EvaluateAtElapsedForTest(RpgLauncherVfx.LauncherAimHoldSeconds + RpgLauncherVfx.RocketFlightSeconds * 0.75f);
                var rocketXLate = vfx.RocketImage.rectTransform.localPosition.x;
                Assert.That(rocketXLate, Is.GreaterThan(rocketXEarly));
                Assert.That(vfx.RocketImage.rectTransform.localPosition.y, Is.EqualTo(rightTargetPos.y).Within(1f));

                // Impact detonation on target tile
                vfx.EvaluateAtElapsedForTest(RpgLauncherVfx.ImpactDelaySeconds + 0.02f);
                Assert.That(vfx.HasImpacted, Is.True);
                Assert.That(vfx.LauncherImage.enabled, Is.False);
                Assert.That(vfx.RocketImage.enabled, Is.False);
                Assert.That(vfx.ExplosionImage.enabled, Is.True);
                Assert.That(vfx.ExplosionImage.sprite, Is.EqualTo(RpgLauncherVfx.ExplosionFrames[0]));
                Assert.That(vfx.ExplosionImage.rectTransform.localPosition.x, Is.EqualTo(rightTargetPos.x).Within(1f));
                Assert.That(vfx.ExplosionImage.rectTransform.localPosition.y, Is.EqualTo(rightTargetPos.y).Within(1f));

                // 2) Target on LEFT board (Player coord (3, 0), x < 0) -> faces LEFT (-1) and flies straight left!
                var leftTargetCoord = new TileCoord(3, 0);
                var leftTargetPos = FindTileLocalPosition(playerTiles, leftTargetCoord);
                var leftDuration = vfx.Play(board, PlayerId.Player, leftTargetCoord);
                Assert.That(leftDuration, Is.EqualTo(RpgLauncherVfx.DurationSeconds).Within(0.0001f));
                Assert.That(vfx.FacingDirection, Is.EqualTo(-1f));
                Assert.That(vfx.LauncherImage.rectTransform.localScale.x, Is.EqualTo(-1f));
                Assert.That(vfx.LauncherImage.rectTransform.localPosition.x, Is.EqualTo(0f).Within(1f));
                Assert.That(vfx.LauncherImage.rectTransform.localPosition.y, Is.EqualTo(leftTargetPos.y).Within(1f));

                vfx.EvaluateAtElapsedForTest(RpgLauncherVfx.LauncherAimHoldSeconds + 0.04f);
                var leftRocketEarly = vfx.RocketImage.rectTransform.localPosition.x;
                Assert.That(vfx.RocketImage.rectTransform.localScale.x, Is.EqualTo(-1f));
                Assert.That(vfx.RocketImage.rectTransform.localPosition.y, Is.EqualTo(leftTargetPos.y).Within(1f));

                vfx.EvaluateAtElapsedForTest(RpgLauncherVfx.LauncherAimHoldSeconds + RpgLauncherVfx.RocketFlightSeconds * 0.75f);
                Assert.That(vfx.RocketImage.rectTransform.localPosition.x, Is.LessThan(leftRocketEarly));
                Assert.That(vfx.RocketImage.rectTransform.localPosition.y, Is.EqualTo(leftTargetPos.y).Within(1f));

                vfx.Cancel();
                Assert.That(vfx.IsPlaying, Is.False);
                Assert.That(vfx.OverlayRoot.gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(hostGo);
                Object.DestroyImmediate(boardGo);
                Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void BattleBootstrapper_ResolvesRpgEffectDurationAndOnlineSpellCastTarget()
        {
            var resolveMethod = typeof(BattleBootstrapper).GetMethod("ResolveDamageSpellEffectId", StaticHidden);
            Assert.That(resolveMethod, Is.Not.Null);
            Assert.That((string)resolveMethod.Invoke(null, new object[] { RpgLauncherVfx.CardId }), Is.EqualTo(RpgLauncherVfx.EffectId));

            var hostGo = new GameObject("BootstrapperRpgTest");
            try
            {
                hostGo.SetActive(false);
                var bootstrapper = hostGo.AddComponent<BattleBootstrapper>();

                var durationMethod = typeof(BattleBootstrapper).GetMethod("GetSpellEffectDuration", InstanceHidden);
                Assert.That(durationMethod, Is.Not.Null);
                var duration = (float)durationMethod.Invoke(bootstrapper, new object[] { RpgLauncherVfx.EffectId });
                Assert.That(duration, Is.EqualTo(RpgLauncherVfx.DurationSeconds).Within(0.0001f));

                var buildOnlineMethod = typeof(BattleBootstrapper).GetMethod("BuildOnlineImpactAnimationRequest", InstanceHidden);
                Assert.That(buildOnlineMethod, Is.Not.Null);
                var events = new List<BattleEventDto>
                {
                    new BattleEventDto
                    {
                        EventType = BattleEventType.SpellCast,
                        SourceCardId = RpgLauncherVfx.CardId,
                        SourceOwnerId = PlayerId.Player,
                        TargetOwnerId = PlayerId.AI,
                        TargetCoord = new TileCoordDto { Column = 2, Row = 0 },
                    },
                    new BattleEventDto
                    {
                        EventType = BattleEventType.DamageApplied,
                        SourceCardId = RpgLauncherVfx.CardId,
                        TargetOwnerId = PlayerId.AI,
                        TargetCoord = new TileCoordDto { Column = 2, Row = 0 },
                        Amount = 40,
                    },
                };

                var request = buildOnlineMethod.Invoke(bootstrapper, new object[] { RpgLauncherVfx.CardId, events[0], events });
                Assert.That(request, Is.Not.Null);
                var reqType = request.GetType();
                Assert.That(reqType.GetProperty("SpellEffectId")?.GetValue(request), Is.EqualTo(RpgLauncherVfx.EffectId));
                var targets = reqType.GetProperty("SpellEffectTargets")?.GetValue(request) as System.Collections.ICollection;
                Assert.That(targets, Is.Not.Null);
                Assert.That(targets.Count, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(hostGo);
            }
        }

        private static void AssertSheet(string resourcePath, int expectedW, int expectedH, int frameCount, float cellWidth, IReadOnlyList<Sprite> frames)
        {
            var texture = Resources.Load<Texture2D>(resourcePath);
            Assert.That(texture, Is.Not.Null, resourcePath);
            Assert.That(texture.width, Is.EqualTo(expectedW), resourcePath);
            Assert.That(texture.height, Is.EqualTo(expectedH), resourcePath);

            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
            Assert.That(importer, Is.Not.Null, resourcePath);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point), resourcePath);
            Assert.That(importer.mipmapEnabled, Is.False, resourcePath);
            Assert.That(importer.alphaIsTransparency, Is.True, resourcePath);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), resourcePath);

            Assert.That(frames, Is.Not.Null, resourcePath);
            Assert.That(frames.Count, Is.EqualTo(frameCount), resourcePath);
            for (var i = 0; i < frameCount; i++)
            {
                Assert.That(frames[i], Is.Not.Null, resourcePath);
                Assert.That(frames[i].rect, Is.EqualTo(new Rect(i * cellWidth, 0f, cellWidth, 512f)), resourcePath);
            }
        }

        private static TileView[] CreateHorizontalBoardTiles(RectTransform parent, PlayerId ownerId, float boardCenterX)
        {
            var tiles = new TileView[BoardState.ColumnCount * BoardState.RowCount];
            var index = 0;
            for (var col = 0; col < BoardState.ColumnCount; col++)
            {
                for (var row = 0; row < BoardState.RowCount; row++)
                {
                    var go = new GameObject($"Tile_{ownerId}_{col}_{row}", typeof(RectTransform), typeof(TileView));
                    var rect = go.GetComponent<RectTransform>();
                    rect.SetParent(parent, false);
                    rect.sizeDelta = new Vector2(96f, 96f);
                    // Columns laid vertically (y), rows laid horizontally (front row closer to screen center).
                    var rowOffsetX = ownerId == PlayerId.Player ? (row == 0 ? 52f : -52f) : (row == 0 ? -52f : 52f);
                    var colOffsetY = (col - 2) * 96f;
                    rect.localPosition = new Vector3(boardCenterX + rowOffsetX, colOffsetY, 0f);
                    var tile = go.GetComponent<TileView>();
                    tile.Configure(ownerId, col, row);
                    tiles[index++] = tile;
                }
            }

            return tiles;
        }

        private static Vector3 FindTileLocalPosition(TileView[] tiles, TileCoord coord)
        {
            foreach (var tile in tiles)
            {
                if (tile != null && tile.Coord == coord)
                {
                    return ((RectTransform)tile.transform).localPosition;
                }
            }

            Assert.Fail($"Tile {coord} not found.");
            return Vector3.zero;
        }
    }
}
