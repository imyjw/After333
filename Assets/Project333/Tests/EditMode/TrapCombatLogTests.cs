using System;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Battle;
namespace Project333.Tests.EditMode
{
    public sealed class TrapCombatLogTests
    {
        [Test]
        public void OpponentInstallationNeverLooksUpHiddenIdentityEvenForMalformedLog()
        {
            var log=new BattleCombatLogEntryDto{EntryType=BattleCombatLogEntryType.TrapInstalled,SourceOwnerId=PlayerId.AI,SourceCardId="secret",TargetCardId="also-secret"};
            var text=BattleCombatLogEntryFormatter.Format(log,id=>throw new InvalidOperationException("Hidden lookup: "+id));
            Assert.That(text,Does.Contain("트랩").And.Contain("설치").And.Not.Contain("secret"));
            Assert.That(CombatLogFormatter.FormatCommand(PlayerId.AI,new InstallTrapCommand("secret")),Does.Contain("트랩").And.Not.Contain("secret"));
        }
        [Test]
        public void OwnInstallationNamesTrapWhenProvidedAndFallsBackToGenericWhenEmpty()
        {
            var named=BattleCombatLogEntryFormatter.Format(
                new BattleCombatLogEntryDto{EntryType=BattleCombatLogEntryType.TrapInstalled,SourceOwnerId=PlayerId.Player,SourceCardId="TrapReturn"},
                id=>id=="TrapReturn"?"트랩-리턴":throw new InvalidOperationException("Unexpected lookup: "+id));
            Assert.That(named,Is.EqualTo("플레이어가 트랩-리턴을 설치"));

            var generic=BattleCombatLogEntryFormatter.Format(
                new BattleCombatLogEntryDto{EntryType=BattleCombatLogEntryType.TrapInstalled,SourceOwnerId=PlayerId.Player,SourceCardId=string.Empty},
                id=>throw new InvalidOperationException("Unexpected lookup: "+id));
            Assert.That(generic,Is.EqualTo("플레이어가 트랩을 설치"));
            Assert.That(CombatLogFormatter.FormatCommand(PlayerId.Player,new InstallTrapCommand("secret")),Does.Contain("트랩").And.Not.Contain("secret"));
        }
        [TestCase(PlayerId.Player)] [TestCase(PlayerId.AI)]
        public void MirrorActivationNamesReflectionWithoutReturningTheAttacker(PlayerId owner)
        {
            var text=BattleCombatLogEntryFormatter.Format(new BattleCombatLogEntryDto
                {EntryType=BattleCombatLogEntryType.TrapTriggered,SourceOwnerId=owner,SourceCardId="TrapMirrorField",TargetCardId="Skeleton"},
                id=>id=="TrapMirrorField"?"트랩-미러 필드":"스켈레톤");
            Assert.That(text,Does.Contain("트랩-미러 필드").And.Contain("스켈레톤").And.Contain("취소").And.Contain("마법 피해 반사").And.Not.Contain("패로"));
        }
        [Test] public void SuccessfulActivationNamesTheNowPublicCardAndReturnedUnit()
        {
            var text=BattleCombatLogEntryFormatter.Format(new BattleCombatLogEntryDto{EntryType=BattleCombatLogEntryType.TrapTriggered,SourceOwnerId=PlayerId.Player,SourceCardId="TrapReturn",TargetCardId="Skeleton"},id=>id=="TrapReturn"?"트랩-리턴":"스켈레톤");
            Assert.That(text,Does.Contain("트랩-리턴").And.Contain("스켈레톤").And.Contain("패").And.Contain("취소"));
        }
    }
}
