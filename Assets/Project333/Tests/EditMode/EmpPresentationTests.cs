using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class EmpPresentationTests
    {
        private const BindingFlags StaticHidden = BindingFlags.Static | BindingFlags.NonPublic;
        private const BindingFlags InstanceHidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void EmpExplosionSheet_HasEightFullCellsWithPointUncompressedImport()
        {
            var texture = Resources.Load<Texture2D>(EmpVfx.SheetResourcePath);
            Assert.That(texture, Is.Not.Null);
            Assert.That(texture.width, Is.EqualTo(4096));
            Assert.That(texture.height, Is.EqualTo(512));

            var assetPath = AssetDatabase.GetAssetPath(texture);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.alphaIsTransparency, Is.True);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));

            var frames = EmpVfx.ImpactFrames;
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Count, Is.EqualTo(EmpVfx.FrameCount));
            for (var i = 0; i < frames.Count; i++)
            {
                Assert.That(frames[i], Is.Not.Null);
                Assert.That(frames[i].rect, Is.EqualTo(new Rect(i * 512f, 0f, 512f, 512f)));
            }
        }

        [Test]
        public void EmpVfx_PlaysCenteredOnOpponentBoardAndCancelsCleanly()
        {
            var canvasGo = new GameObject("EmpTestCanvas", typeof(RectTransform), typeof(Canvas));
            var canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1280f, 720f);
            var boardGo = new GameObject("EmpTestBoard", typeof(BoardPresenter));
            var board = boardGo.GetComponent<BoardPresenter>();
            var hostGo = new GameObject("EmpVfxHost", typeof(EmpVfx));
            var vfx = hostGo.GetComponent<EmpVfx>();

            try
            {
                var playerTiles = CreateBoardTiles(canvasRect, PlayerId.Player, centerY: -160f);
                var aiTiles = CreateBoardTiles(canvasRect, PlayerId.AI, centerY: 160f);
                typeof(BoardPresenter).GetField("_playerTileViews", InstanceHidden).SetValue(board, playerTiles);
                typeof(BoardPresenter).GetField("_aiTileViews", InstanceHidden).SetValue(board, aiTiles);
                Canvas.ForceUpdateCanvases();

                // Player casts EMP -> detonates at center of AI (opponent) board (y = +160)
                var playerDuration = vfx.Play(board, PlayerId.Player);
                Assert.That(playerDuration, Is.EqualTo(EmpVfx.DurationSeconds).Within(0.0001f));
                Assert.That(vfx.IsPlaying, Is.True);
                Assert.That(vfx.OverlayRoot, Is.Not.Null);
                Assert.That(vfx.OverlayRoot.gameObject.activeSelf, Is.True);
                Assert.That(vfx.BurstImage.sprite, Is.EqualTo(EmpVfx.ImpactFrames[0]));
                Assert.That(vfx.BurstImage.rectTransform.localPosition.x, Is.EqualTo(0f).Within(1f));
                Assert.That(vfx.BurstImage.rectTransform.localPosition.y, Is.EqualTo(160f).Within(1f));

                // AI casts EMP -> detonates at center of Player (opponent) board (y = -160)
                var aiDuration = vfx.Play(board, PlayerId.AI);
                Assert.That(aiDuration, Is.EqualTo(EmpVfx.DurationSeconds).Within(0.0001f));
                Assert.That(vfx.BurstImage.rectTransform.localPosition.x, Is.EqualTo(0f).Within(1f));
                Assert.That(vfx.BurstImage.rectTransform.localPosition.y, Is.EqualTo(-160f).Within(1f));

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
        public void BattleBootstrapper_ResolvesEmpSpellEffectAndDuration()
        {
            var resolveMethod = typeof(BattleBootstrapper).GetMethod("ResolveDamageSpellEffectId", StaticHidden);
            Assert.That(resolveMethod, Is.Not.Null);
            var resolved = (string)resolveMethod.Invoke(null, new object[] { EmpRules.CardId });
            Assert.That(resolved, Is.EqualTo(EmpRules.EffectId));

            var hostGo = new GameObject("BootstrapperEmpDurationTest");
            try
            {
                hostGo.SetActive(false);
                var bootstrapper = hostGo.AddComponent<BattleBootstrapper>();
                var durationMethod = typeof(BattleBootstrapper).GetMethod("GetSpellEffectDuration", InstanceHidden);
                Assert.That(durationMethod, Is.Not.Null);
                var duration = (float)durationMethod.Invoke(bootstrapper, new object[] { EmpRules.EffectId });
                Assert.That(duration, Is.EqualTo(EmpVfx.DurationSeconds).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(hostGo);
            }
        }

        private static TileView[] CreateBoardTiles(RectTransform parent, PlayerId ownerId, float centerY)
        {
            var tiles = new TileView[BoardState.ColumnCount * BoardState.RowCount];
            var index = 0;
            for (var row = 0; row < BoardState.RowCount; row++)
            {
                for (var col = 0; col < BoardState.ColumnCount; col++)
                {
                    var go = new GameObject($"Tile_{ownerId}_{col}_{row}", typeof(RectTransform), typeof(TileView));
                    var rect = go.GetComponent<RectTransform>();
                    rect.SetParent(parent, false);
                    rect.sizeDelta = new Vector2(100f, 100f);
                    var x = (col - 2) * 110f;
                    var y = centerY + (row == 0 ? -55f : 55f);
                    rect.anchoredPosition = new Vector2(x, y);
                    tiles[index++] = go.GetComponent<TileView>();
                }
            }

            return tiles;
        }
    }
}
