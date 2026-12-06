using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class StarAbsorbingTomeVfxTests
    {
        [Test]
        public void CueSheetLoadsTenOrderedPointFilteredCells()
        {
            var frames = StarAbsorbingTomeVfx.LoadFramesForTests();
            Assert.That(frames.Length, Is.EqualTo(StarAbsorbingTomeVfx.FrameCount));
            for (var i = 0; i < frames.Length; i++)
            {
                Assert.That(frames[i].name, Is.EqualTo("Absorb_" + i));
                Assert.That(frames[i].rect.size, Is.EqualTo(new Vector2(512f, 512f)));
                Assert.That(frames[i].texture.filterMode, Is.EqualTo(FilterMode.Point));
            }
            Assert.That(StarAbsorbingTomeVfx.DurationSeconds,
                Is.EqualTo(StarAbsorbingTomeVfx.FrameCount / StarAbsorbingTomeVfx.FramesPerSecond + StarAbsorbingTomeVfx.FadeDurationSeconds)
                    .Within(1e-5f));
        }

        [Test]
        public void BootstrapperMapsTheCardToItsCueAndDuration()
        {
            var resolve = typeof(BattleBootstrapper).GetMethod("ResolveDamageSpellEffectId",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(resolve, Is.Not.Null);
            Assert.That(resolve.Invoke(null, new object[] { StarAbsorbingTomeRules.CardId }),
                Is.EqualTo(StarAbsorbingTomeRules.EffectId));

            var host = new GameObject("bootstrapper");
            try
            {
                host.SetActive(false);
                var bootstrapper = host.AddComponent<BattleBootstrapper>();
                var duration = typeof(BattleBootstrapper).GetMethod("GetSpellEffectDuration",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(duration, Is.Not.Null);
                Assert.That(duration.Invoke(bootstrapper, new object[] { StarAbsorbingTomeRules.EffectId }),
                    Is.EqualTo(StarAbsorbingTomeVfx.DurationSeconds));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
