using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class SkyBattleshipCannonPresentationTests
    {
        private const BindingFlags InstanceHidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void BeamAndImpactSheets_LoadWithPointUncompressedImportAndFullCells()
        {
            AssertSheet(SkyBattleshipPresentationAssets.BeamSheetResourcePath, 2048, 512, SkyBattleshipPresentationAssets.BeamFrameCount);
            AssertSheet(SkyBattleshipPresentationAssets.ImpactSheetResourcePath, 3072, 512, SkyBattleshipPresentationAssets.ImpactFrameCount);

            var beamFrames = SkyBattleshipPresentationAssets.BeamFrames;
            Assert.That(beamFrames, Is.Not.Null);
            Assert.That(beamFrames.Count, Is.EqualTo(SkyBattleshipPresentationAssets.BeamFrameCount));
            for (var i = 0; i < beamFrames.Count; i++)
            {
                Assert.That(beamFrames[i].rect, Is.EqualTo(new Rect(i * 512f, 0f, 512f, 512f)));
            }

            var impactFrames = SkyBattleshipPresentationAssets.ImpactFrames;
            Assert.That(impactFrames, Is.Not.Null);
            Assert.That(impactFrames.Count, Is.EqualTo(SkyBattleshipPresentationAssets.ImpactFrameCount));
            for (var i = 0; i < impactFrames.Count; i++)
            {
                Assert.That(impactFrames[i].rect, Is.EqualTo(new Rect(i * 512f, 0f, 512f, 512f)));
            }
        }

        [Test]
        public void WindupSyncsToFirstTwoSixthsOfAttackClipWithSafeFallback()
        {
            Assert.That(SkyBattleshipPresentationAssets.ResolveWindupDuration(0f),
                Is.EqualTo(SkyBattleshipPresentationAssets.DefaultWindupDuration).Within(0.0001f));
            Assert.That(SkyBattleshipPresentationAssets.ResolveWindupDuration(0.60f),
                Is.EqualTo(0.20f).Within(0.0001f));
            Assert.That(SkyBattleshipPresentationAssets.ResolveWindupDuration(0.50f),
                Is.EqualTo(0.50f * (2f / 6f)).Within(0.0001f));
            Assert.That(SkyBattleshipPresentationAssets.ResolveWindupDuration(2.0f),
                Is.EqualTo(0.35f).Within(0.0001f));
        }

        [Test]
        public void PlayShot_SpansMuzzleToTargetImpactInBothDirectionsAndCancelsCleanly()
        {
            var canvasGo = new GameObject("SkyBattleshipVfxCanvas", typeof(RectTransform), typeof(Canvas));
            var canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1280f, 720f);
            var hostGo = new GameObject("SkyBattleshipCannonHost", typeof(SkyBattleshipCannonAttack));
            var cannon = hostGo.GetComponent<SkyBattleshipCannonAttack>();

            try
            {
                var left = CreateMockTile(canvasRect, "LeftTile", new Vector2(-240f, 0f), faceLeft: false, runtimeId: "ship-left");
                var right = CreateMockTile(canvasRect, "RightTile", new Vector2(240f, 0f), faceLeft: true, runtimeId: "target-right");
                Canvas.ForceUpdateCanvases();

                // Player -> AI shot
                cannon.PlayShot(left, right);
                Assert.That(cannon.IsPlaying, Is.True);
                Assert.That(cannon.BeamSpriteImage, Is.Not.Null);
                Assert.That(cannon.BeamSpriteImage.gameObject.activeSelf, Is.True);
                Assert.That(cannon.BeamSpriteImage.raycastTarget, Is.False);
                Assert.That(cannon.OverlayRoot.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
                Assert.That(cannon.ImpactBurstImage.gameObject.activeSelf, Is.True);

                var expectedStart = cannon.OverlayRoot.InverseTransformPoint(
                    left.GetVisualNormalizedWorldPosition(SkyBattleshipPresentationAssets.FireEmitterPoint));
                var expectedEnd = cannon.OverlayRoot.InverseTransformPoint(right.GetVisualImpactWorldPosition());
                Assert.That(Vector3.Distance(cannon.BeamSpriteImage.rectTransform.localPosition, expectedStart), Is.LessThan(1f));
                Assert.That(Vector3.Distance(cannon.ImpactBurstImage.rectTransform.localPosition, expectedEnd), Is.LessThan(1f));
                Assert.That(cannon.BeamSpriteImage.rectTransform.sizeDelta.x,
                    Is.EqualTo(Vector3.Distance(expectedStart, expectedEnd)).Within(1.5f));

                // AI -> Player reverse shot (flipped attacker)
                cannon.PlayShot(right, left);
                var revStart = cannon.OverlayRoot.InverseTransformPoint(
                    right.GetVisualNormalizedWorldPosition(SkyBattleshipPresentationAssets.FireEmitterPoint));
                var revEnd = cannon.OverlayRoot.InverseTransformPoint(left.GetVisualImpactWorldPosition());
                Assert.That(Vector3.Distance(cannon.BeamSpriteImage.rectTransform.localPosition, revStart), Is.LessThan(1f));
                Assert.That(Vector3.Distance(cannon.ImpactBurstImage.rectTransform.localPosition, revEnd), Is.LessThan(1f));

                cannon.Cancel();
                Assert.That(cannon.IsPlaying, Is.False);
                Assert.That(cannon.BeamSpriteImage.gameObject.activeSelf, Is.False);
                Assert.That(cannon.ImpactBurstImage.gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(hostGo);
                Object.DestroyImmediate(canvasGo);
            }
        }

        private static void AssertSheet(string resourcePath, int expectedW, int expectedH, int expectedFrames)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            Assert.That(tex, Is.Not.Null, resourcePath);
            Assert.That(tex.width, Is.EqualTo(expectedW), resourcePath);
            Assert.That(tex.height, Is.EqualTo(expectedH), resourcePath);
            Assert.That(expectedW / expectedH, Is.EqualTo(expectedFrames), resourcePath);

            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
            Assert.That(importer, Is.Not.Null, resourcePath);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point), resourcePath);
            Assert.That(importer.mipmapEnabled, Is.False, resourcePath);
            Assert.That(importer.alphaIsTransparency, Is.True, resourcePath);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), resourcePath);
        }

        private static TileTextView CreateMockTile(RectTransform parent, string name, Vector2 pos, bool faceLeft, string runtimeId)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TileTextView));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(120f, 120f);
            rect.anchoredPosition = pos;

            var visualGo = new GameObject("OccupantVisual", typeof(RectTransform), typeof(Image));
            var visualRect = visualGo.GetComponent<RectTransform>();
            visualRect.SetParent(rect, false);
            visualRect.sizeDelta = new Vector2(120f, 120f);
            visualRect.localScale = new Vector3(faceLeft ? -1f : 1f, 1f, 1f);

            var view = go.GetComponent<TileTextView>();
            typeof(TileTextView).GetField("_occupantVisualRoot", InstanceHidden).SetValue(view, visualRect);
            typeof(TileTextView).GetField("_visualRuntimeId", InstanceHidden)?.SetValue(view, runtimeId);
            return view;
        }
    }
}
