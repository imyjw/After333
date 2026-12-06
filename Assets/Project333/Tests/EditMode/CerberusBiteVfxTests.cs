using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class CerberusBiteVfxTests
    {
        private const string AttackClipPath = "Assets/Unit/Cerberus/Attack.anim";

        [Test]
        public void CerberusBiteSheet_LoadsFourSquareFramesAndMatchesAttackDuration()
        {
            var texture = Resources.Load<Texture2D>(SangunClawSlashVfx.CerberusBiteSheetResourcePath);
            Assert.That(texture, Is.Not.Null);
            Assert.That(texture.width, Is.EqualTo(1024));
            Assert.That(texture.height, Is.EqualTo(256));

            var frames = SangunClawSlashVfx.GetFrames(
                SangunClawSlashVfx.CerberusBiteSheetResourcePath,
                SangunClawSlashVfx.CerberusBiteFrameCount);
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Count, Is.EqualTo(4));
            foreach (var frame in frames)
            {
                Assert.That(frame, Is.Not.Null);
                Assert.That(frame.rect.width, Is.EqualTo(256f));
                Assert.That(frame.rect.height, Is.EqualTo(256f));
            }

            var attackClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AttackClipPath);
            Assert.That(attackClip, Is.Not.Null);
            Assert.That(SangunClawSlashVfx.CerberusBiteDurationSeconds, Is.EqualTo(attackClip.length).Within(0.01f));
            Assert.That(SangunClawSlashVfx.CerberusBiteBaseSize, Is.GreaterThan(0f));
        }

        [Test]
        public void PlayStrike_DefaultsToFixedTileSizeIndependentOfTargetOccupantSize()
        {
            var playStrike = typeof(SangunClawSlashVfx)
                .GetMethods(BindingFlags.Instance | BindingFlags.NonPublic)
                .Single(m => m.Name == "PlayStrike" && m.GetParameters().Length >= 7);
            var useFixedParam = playStrike.GetParameters().Single(p => p.Name == "useFixedTileSize");
            Assert.That(useFixedParam.HasDefaultValue, Is.True);
            Assert.That(useFixedParam.DefaultValue, Is.EqualTo(true));
        }
    }
}
