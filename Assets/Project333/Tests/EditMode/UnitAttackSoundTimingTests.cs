using System;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class UnitAttackSoundTimingTests
    {
        [TestCase("A-212")]
        [TestCase("GaebangChief")]
        [TestCase("A-301")]
        [TestCase("ManaCannon")]
        [TestCase("BlueDragon")]
        [TestCase("Gwangma")]
        [TestCase("RedDragon")]
        [TestCase("Phoenix")]
        [TestCase("A-413")]
        [TestCase("Tank")]
        public void DedicatedAttackSoundUnitsReportPositiveSoundEndOffset(string cardId)
        {
            var offset = BattleBootstrapper.GetUnitAttackSoundEndOffset(cardId);
            Assert.That(offset, Is.GreaterThan(0.2f), cardId + " should report a positive attack sound end offset.");
        }

        [Test]
        public void SoundEndOffsetsMatchLoadedClipLengthsAndStartDelays()
        {
            var a212Clip = Resources.Load<AudioClip>("Project333/Units/A-212/Audio/SawAttack");
            var chiefClip = Resources.Load<AudioClip>("Project333/Units/GaebangChief/Audio/CoinPunch");
            var a301Clip = Resources.Load<AudioClip>("Project333/Units/A-301/Audio/LaserShot");
            var manaShot = Resources.Load<AudioClip>("Project333/Units/ManaCannon/Audio/ManaShot");
            var manaExplosion = Resources.Load<AudioClip>("Project333/Units/ManaCannon/Audio/ManaExplosion");
            var blueLaunch = Resources.Load<AudioClip>("Project333/Audio/BlueDragon/WaterCannonLaunch");
            var gwangmaSwing = Resources.Load<AudioClip>("Project333/Audio/Gwangma/SwordSwing");
            var fireBreath = Resources.Load<AudioClip>("Project333/Audio/RedDragon/FireBreath");
            var a413Clip = Resources.Load<AudioClip>("Project333/Units/A-413/Audio/RifleBurst");
            var tankClip = Resources.Load<AudioClip>("Project333/Units/Tank/Audio/CannonFire");

            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("A-212"),
                Is.EqualTo(0.25f + a212Clip.length).Within(0.01f));
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("GaebangChief"),
                Is.EqualTo(chiefClip.length).Within(0.01f));
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("A-301"),
                Is.EqualTo(0.20f + a301Clip.length).Within(0.01f));
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("ManaCannon"),
                Is.EqualTo(Mathf.Max(manaShot.length, (3f / 10f) + 0.35f + manaExplosion.length)).Within(0.01f));
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("BlueDragon"),
                Is.EqualTo(0.25f + blueLaunch.length).Within(0.01f));
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("Gwangma"),
                Is.EqualTo((0.25f - 0.09f) + gwangmaSwing.length).Within(0.01f));
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("RedDragon"),
                Is.EqualTo((2f / 12f) + fireBreath.length).Within(0.01f));
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("Phoenix"),
                Is.EqualTo((1f / 12f) + fireBreath.length).Within(0.01f));
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("A-413"),
                Is.EqualTo(a413Clip.length).Within(0.01f));
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset("Tank"),
                Is.EqualTo(tankClip.length).Within(0.01f));
        }

        [TestCase("Goblin")]
        [TestCase("Skeleton")]
        [TestCase("OrcWarrior")]
        [TestCase("SkyBattleship")]
        [TestCase("master")]
        [TestCase("")]
        [TestCase(null)]
        public void UnitsWithoutDedicatedAttackSoundReturnZeroOffset(string cardId)
        {
            Assert.That(BattleBootstrapper.GetUnitAttackSoundEndOffset(cardId), Is.EqualTo(0f));
        }

        [Test]
        public void ContactEffectDurationCoversFullAttackSoundForBothA212AndGaebangChief()
        {
            var method = typeof(BattleBootstrapper).GetMethod(
                "GetContactEffectDuration",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);

            var a212Duration = (float)method.Invoke(null, new object[] { "A-212", 4 });
            var chiefDuration = (float)method.Invoke(null, new object[] { "GaebangChief", 1 });

            Assert.That(0.25f + a212Duration,
                Is.GreaterThan(BattleBootstrapper.GetUnitAttackSoundEndOffset("A-212")));
            Assert.That(0.25f + chiefDuration,
                Is.GreaterThan(BattleBootstrapper.GetUnitAttackSoundEndOffset("GaebangChief")));
        }
    }
}
