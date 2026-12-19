using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261219-06: only the own turn ending on time gets a notice; the 10-second idle turns show none (user 2026-12-19).
    public sealed class IdleTurnNoticeTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _owner;
        private BattleBootstrapper _bootstrapper;

        [SetUp]
        public void CreateBootstrapper()
        {
            _owner = new GameObject("IdleTurnBootstrapper");
            _owner.SetActive(false);
            _bootstrapper = _owner.AddComponent<BattleBootstrapper>();
            _bootstrapper.enabled = false;
        }

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(_owner);

        [Test]
        public void OwnTurnTimeoutEventShowsANotice_TheOpponentsDoesNot()
        {
            _bootstrapper.PlayOnlineBattleEventAnimations(new List<BattleEventDto>
            {
                new BattleEventDto { EventType = BattleEventType.TurnTimerExpired, SourceOwnerId = PlayerId.AI, TargetOwnerId = PlayerId.AI }
            });
            Assert.That(_bootstrapper.IdleTurnNoticeCount, Is.Zero);
            _bootstrapper.PlayOnlineBattleEventAnimations(new List<BattleEventDto>
            {
                new BattleEventDto { EventType = BattleEventType.TurnTimerExpired, SourceOwnerId = PlayerId.Player, TargetOwnerId = PlayerId.Player }
            });
            Assert.That(_bootstrapper.IdleTurnNoticeCount, Is.EqualTo(1));
        }
    }
}
