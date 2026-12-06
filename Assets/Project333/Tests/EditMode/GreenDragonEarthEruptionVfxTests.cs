using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class GreenDragonEarthEruptionVfxTests
    {
        [Test]
        public void EarthEruptionAtlas_LoadsAndSlicesSixFrames()
        {
            var frames = GreenDragonEarthEruptionVfx.Frames;
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Count, Is.EqualTo(6));
            foreach (var frame in frames)
            {
                Assert.That(frame, Is.Not.Null);
                Assert.That(frame.rect.width, Is.GreaterThan(100f));
                Assert.That(frame.rect.height, Is.EqualTo(170f));
            }
        }

        [Test]
        public void PlayEruption_UsesFixedTileSizeRegardlessOfTargetVisualSizeAndCancelsCleanly()
        {
            var canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            var tileObject = new GameObject("TargetTile", typeof(RectTransform), typeof(TileTextView));
            tileObject.transform.SetParent(canvasObject.transform, false);
            var tile = tileObject.GetComponent<TileTextView>();
            var host = new GameObject("VfxHost");
            var vfx = host.AddComponent<GreenDragonEarthEruptionVfx>();

            try
            {
                vfx.PlayEruption(tile);
                var overlay = canvasObject.transform.Find("GreenDragonEarthEruptionOverlay");
                Assert.That(overlay, Is.Not.Null);
                var image = overlay.Find("EarthEruption")?.GetComponent<Image>();
                Assert.That(image, Is.Not.Null);
                Assert.That(image.gameObject.activeSelf, Is.True);
                Assert.That(image.rectTransform.sizeDelta,
                    Is.EqualTo(Vector2.one * (GreenDragonEarthEruptionVfx.BaseTileEffectSize * tile.GetResponsiveTileScale())));

                vfx.Cancel();
                Assert.That(image.gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(canvasObject);
            }
        }

        [Test]
        public void PlayEruption_PositionsAtVisualImpactAnchorWhenTileRootIsOutsideCanvas()
        {
            var tileRoot = new GameObject("TargetTileRoot");
            tileRoot.transform.position = Vector3.zero;
            var tile = tileRoot.AddComponent<TileTextView>();

            var childCanvasObject = new GameObject("TileCanvas", typeof(RectTransform), typeof(Canvas));
            childCanvasObject.transform.SetParent(tileRoot.transform, false);
            var childCanvasRect = childCanvasObject.GetComponent<RectTransform>();
            childCanvasRect.sizeDelta = new Vector2(1920f, 1080f);

            var bgObject = new GameObject("TileBackground", typeof(RectTransform), typeof(Image));
            var bgRect = bgObject.GetComponent<RectTransform>();
            bgRect.SetParent(childCanvasRect, false);
            bgRect.sizeDelta = new Vector2(80f, 80f);
            bgRect.anchoredPosition = new Vector2(320f, 180f);

            var visualRootObject = new GameObject("OccupantVisualRoot", typeof(RectTransform));
            var visualRoot = visualRootObject.GetComponent<RectTransform>();
            visualRoot.SetParent(childCanvasRect, false);
            visualRoot.sizeDelta = new Vector2(130f, 130f);
            visualRoot.anchoredPosition = new Vector2(320f, 240f);
            var visualImageObject = new GameObject("OccupantVisualImage", typeof(RectTransform), typeof(Image));
            visualImageObject.transform.SetParent(visualRoot, false);

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(TileTextView).GetField("_occupantVisualRoot", flags)?.SetValue(tile, visualRoot);
            typeof(TileTextView).GetField("_occupantVisualImage", flags)?.SetValue(tile, visualImageObject.GetComponent<Image>());

            var host = new GameObject("VfxHost");
            var vfx = host.AddComponent<GreenDragonEarthEruptionVfx>();

            try
            {
                vfx.PlayEruption(tile);
                var overlay = childCanvasObject.transform.Find("GreenDragonEarthEruptionOverlay") as RectTransform;
                Assert.That(overlay, Is.Not.Null);
                var image = overlay.Find("EarthEruption")?.GetComponent<Image>();
                Assert.That(image, Is.Not.Null);
                Assert.That(image.gameObject.activeSelf, Is.True);

                var expectedLocal = overlay.InverseTransformPoint(tile.GetVisualImpactWorldPosition());
                expectedLocal.z = 0f;
                Assert.That(image.rectTransform.localPosition.x, Is.EqualTo(expectedLocal.x).Within(0.01f));
                Assert.That(image.rectTransform.localPosition.y, Is.EqualTo(expectedLocal.y).Within(0.01f));
                Assert.That(Vector2.Distance(image.rectTransform.localPosition, Vector2.zero), Is.GreaterThan(100f));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(tileRoot);
            }
        }
    }
}
