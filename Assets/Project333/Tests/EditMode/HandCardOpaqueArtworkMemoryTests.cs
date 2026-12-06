using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Hand;
using Unity.Collections;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // Memory fix 2026-12-03 (CC-20261203-08): hand artwork copies are capped, GPU-only and released
    // together with the hand UI instead of staying as full-size readable textures for the whole session.
    public sealed class HandCardOpaqueArtworkMemoryTests
    {
        private const BindingFlags HiddenStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const string BilinearCardId = "BlueDragon";
        private const string PointFilteredCardId = "ExplosiveReactiveArmour";

        private static object CallStatic(string method, params object[] args) =>
            typeof(HandCardTextView).GetMethod(method, HiddenStatic).Invoke(null, args);

        private static void SetLiveViewCount(int value) =>
            typeof(HandCardTextView).GetField("s_liveHandCardViewCount", HiddenStatic).SetValue(null, value);

        private static Sprite GetCopy(string cardId)
        {
            var args = new object[] { cardId, null };
            var found = (bool)CallStatic("TryGetOpaqueRuntimeArtwork", args);
            Assert.IsTrue(found, $"{cardId} artwork copy should be created.");
            return (Sprite)args[1];
        }

        [SetUp]
        [TearDown]
        public void ResetCache()
        {
            CallStatic("ReleaseOpaqueRuntimeArtworkCache");
            SetLiveViewCount(0);
        }

        [Test]
        public void CopySizeIsCappedAndKeepsAspect()
        {
            Assert.AreEqual(new Vector2Int(768, 1024),
                (Vector2Int)CallStatic("ResolveOpaqueRuntimeArtworkSize", 1086, 1448, 1024));
            Assert.AreEqual(new Vector2Int(600, 800),
                (Vector2Int)CallStatic("ResolveOpaqueRuntimeArtworkSize", 600, 800, 1024));
            Assert.AreEqual(new Vector2Int(1024, 512),
                (Vector2Int)CallStatic("ResolveOpaqueRuntimeArtworkSize", 2000, 1000, 1024));
            Assert.AreEqual(new Vector2Int(1, 1024),
                (Vector2Int)CallStatic("ResolveOpaqueRuntimeArtworkSize", 1, 5000, 1024));
        }

        [Test]
        public void AnyVisiblePixelBecomesFullyOpaqueWithoutChangingColor()
        {
            var pixels = new NativeArray<Color32>(4, Allocator.Temp);
            try
            {
                pixels[0] = new Color32(10, 20, 30, 0);
                pixels[1] = new Color32(40, 50, 60, 1);
                pixels[2] = new Color32(70, 80, 90, 128);
                pixels[3] = new Color32(100, 110, 120, 255);
                CallStatic("ForceOpaqueAlpha", pixels);

                Assert.AreEqual(new Color32(10, 20, 30, 0), pixels[0]);
                Assert.AreEqual(new Color32(40, 50, 60, 255), pixels[1]);
                Assert.AreEqual(new Color32(70, 80, 90, 255), pixels[2]);
                Assert.AreEqual(new Color32(100, 110, 120, 255), pixels[3]);
            }
            finally
            {
                pixels.Dispose();
            }
        }

        [Test]
        public void HandCopyIsCappedGpuOnlyAndMatchesSourceShape()
        {
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork(BilinearCardId, out var source));
            var copy = GetCopy(BilinearCardId);
            var texture = copy.texture;

            Assert.AreNotSame(source.texture, texture);
            var maxSide = (int)typeof(HandCardTextView).GetField("OpaqueRuntimeArtworkMaxSide", HiddenStatic)
                .GetRawConstantValue();
            Assert.AreEqual(1024, maxSide);
            Assert.LessOrEqual(Mathf.Max(texture.width, texture.height), maxSide);
            Assert.IsFalse(texture.isReadable, "The CPU-side pixel copy must be dropped after upload.");
            Assert.AreEqual(TextureFormat.RGBA32, texture.format);
            Assert.AreEqual(source.rect.width / source.rect.height, copy.rect.width / copy.rect.height, 0.01f);
            Assert.LessOrEqual(copy.rect.xMax, texture.width + 0.01f);
            Assert.LessOrEqual(copy.rect.yMax, texture.height + 0.01f);
            Assert.AreSame(copy, GetCopy(BilinearCardId), "Repeated hand refreshes must reuse the cached copy.");
        }

        [Test]
        public void PointFilteredArtKeepsItsFilterModeOnSourceAndCopy()
        {
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork(PointFilteredCardId, out var source));
            Assume.That(source.texture.filterMode, Is.EqualTo(FilterMode.Point));

            var copy = GetCopy(PointFilteredCardId);

            Assert.AreEqual(FilterMode.Point, source.texture.filterMode, "Downscale sampling must restore the asset.");
            Assert.AreEqual(FilterMode.Point, copy.texture.filterMode);
        }

        [Test]
        public void ReleaseDestroysOnlyTheCopiesAndTheyAreRebuiltOnDemand()
        {
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork(BilinearCardId, out var source));
            var copy = GetCopy(BilinearCardId);
            var copyTexture = copy.texture;

            CallStatic("ReleaseOpaqueRuntimeArtworkCache");

            Assert.IsTrue(copy == null, "Released copy sprite should be destroyed.");
            Assert.IsTrue(copyTexture == null, "Released copy texture should be destroyed.");
            Assert.IsTrue(source != null && source.texture != null, "Shared source artwork must survive.");
            var rebuilt = GetCopy(BilinearCardId);
            Assert.IsTrue(rebuilt != null && rebuilt.texture != null);
        }

        [Test]
        public void CacheIsReleasedOnlyWhenTheLastHandViewIsDestroyed()
        {
            CallStatic("RegisterLiveHandCardView");
            CallStatic("RegisterLiveHandCardView");
            var copy = GetCopy(BilinearCardId);

            CallStatic("UnregisterLiveHandCardView");
            Assert.IsTrue(copy != null, "Another hand view is still alive.");

            CallStatic("UnregisterLiveHandCardView");
            Assert.IsTrue(copy == null, "Leaving the hand scene frees the copies.");

            // Extra unregister calls never drive the count negative.
            CallStatic("UnregisterLiveHandCardView");
            CallStatic("RegisterLiveHandCardView");
            var second = GetCopy(BilinearCardId);
            CallStatic("UnregisterLiveHandCardView");
            Assert.IsTrue(second == null);
        }
    }
}
