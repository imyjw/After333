using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class KillingStarVfxTests
    {
        [Test]
        public void KillingStarVfx_LoadsEightSquareFramesFromResources()
        {
            var texture = Resources.Load<Texture2D>(KillingStarVfx.SheetResourcePath);
            Assert.That(texture, Is.Not.Null, "KillingStarSheet.png should load from Resources.");
            Assert.That(texture.width, Is.EqualTo(4096));
            Assert.That(texture.height, Is.EqualTo(512));

            var frames = KillingStarVfx.LoadFramesForTests();
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Length, Is.EqualTo(KillingStarVfx.FrameCount));
            foreach (var frame in frames)
            {
                Assert.That(frame, Is.Not.Null);
                Assert.That(frame.rect.width, Is.EqualTo(512f));
                Assert.That(frame.rect.height, Is.EqualTo(512f));
            }
        }

        [Test]
        public void BattleBootstrapper_ResolvesKillingStarEffectIdAndDuration()
        {
            var resolveMethod = typeof(BattleBootstrapper).GetMethod(
                "ResolveDamageSpellEffectId",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(resolveMethod, Is.Not.Null);
            var effectId = (string)resolveMethod.Invoke(null, new object[] { KillingStarRules.CardId });
            Assert.That(effectId, Is.EqualTo(KillingStarRules.EffectId));

            var go = new GameObject("KillingStarTestBootstrapper");
            try
            {
                var bootstrapper = go.AddComponent<BattleBootstrapper>();
                var durationMethod = typeof(BattleBootstrapper).GetMethod(
                    "GetSpellEffectDuration",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.That(durationMethod, Is.Not.Null);
                var duration = (float)durationMethod.Invoke(bootstrapper, new object[] { KillingStarRules.EffectId });
                Assert.That(duration, Is.EqualTo(KillingStarVfx.DurationSeconds).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
