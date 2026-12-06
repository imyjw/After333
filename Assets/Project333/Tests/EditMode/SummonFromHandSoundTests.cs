using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // User request 2026-11-22: play the summon sound when the local player summons from hand.
    public sealed class SummonFromHandSoundTests
    {
        [Test]
        public void SummonSoundClip_IsLoadableFromResources()
        {
            Assert.That(Resources.Load<AudioClip>("Project333/Audio/Common/SummonFromHand"), Is.Not.Null);
        }

        [Test]
        public void OnlineCardPlayed_ByLocalPlayerOnly_TriggersSummonSound()
        {
            Assert.That(BattleBootstrapper.IsLocalSummonFromHandEvent(new BattleEventDto
            {
                EventType = BattleEventType.CardPlayed, SourceOwnerId = PlayerId.Player
            }), Is.True);
            Assert.That(BattleBootstrapper.IsLocalSummonFromHandEvent(new BattleEventDto
            {
                EventType = BattleEventType.CardPlayed, SourceOwnerId = PlayerId.AI
            }), Is.False, "opponent summons are silent");
            Assert.That(BattleBootstrapper.IsLocalSummonFromHandEvent(new BattleEventDto
            {
                EventType = BattleEventType.SpellCast, SourceOwnerId = PlayerId.Player
            }), Is.False, "spells are not summons");
            Assert.That(BattleBootstrapper.IsLocalSummonFromHandEvent(null), Is.False);
        }
    }
}
