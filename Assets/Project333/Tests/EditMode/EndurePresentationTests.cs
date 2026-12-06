using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;

namespace Project333.Tests.EditMode
{
    // Bug 2026-11-27: a unit at HP 1 whose 불굴 triggered lost no HP, so its hit was dropped:
    // no popup, no combat log and no BeAttacked. The Endure trigger is now always recorded, and
    // (same day) every other zero-damage hit is recorded as blocked instead of being dropped.
    public sealed class EndurePresentationTests
    {
        [Test]
        public void EndureAtHpOne_KeepsAZeroDamagePacketFlaggedAsEndure()
        {
            var state = State();
            var unit = Unit(state, endure: true, hp: 1);
            var actual = DamageResolutionRules.ApplyEffectDamage(unit, 20, DamageType.Magic);
            Record(state, unit, actual);
            Assert.That(actual, Is.Zero);
            Assert.That(unit.CurrentHp, Is.EqualTo(1));
            Assert.That(unit.EndureUsed, Is.True);
            var packet = state.ValuePopupEvents.Single();
            Assert.That(packet.Amount, Is.Zero);
            Assert.That(packet.IsEndureTriggered, Is.True);
            Assert.That(packet.HasPresentationValue, Is.True);
        }

        [Test]
        public void EndureWithHpLoss_FlagsThePacket_AndLaterHitsAreNormal()
        {
            var state = State();
            var unit = Unit(state, endure: true, hp: 15);
            Record(state, unit, DamageResolutionRules.ApplyEffectDamage(unit, 20, DamageType.Magic));
            var first = state.ValuePopupEvents.Single();
            Assert.That(first.Amount, Is.EqualTo(14));
            Assert.That(first.IsEndureTriggered, Is.True);

            state.ClearValuePopupEvents();
            Record(state, unit, DamageResolutionRules.ApplyEffectDamage(unit, 20, DamageType.Magic));
            var second = state.ValuePopupEvents.Single();
            Assert.That(second.IsEndureTriggered, Is.False, "Endure is spent; the unit dies normally");
            Assert.That(unit.CurrentHp, Is.LessThanOrEqualTo(0));
        }

        // User decision 2026-11-27: a hit fully blocked (no HP lost, no Endure) is recorded as a grey "0".
        [Test]
        public void ZeroDamageWithoutEndureIsRecordedAsBlocked()
        {
            var state = State();
            var unit = Unit(state, endure: false, hp: 10, magicDefense: 50);
            Record(state, unit, DamageResolutionRules.ApplyEffectDamage(unit, 20, DamageType.Magic));
            var packet = state.ValuePopupEvents.Single();
            Assert.That(packet.Amount, Is.Zero);
            Assert.That(packet.IsBlocked, Is.True);
            Assert.That(packet.IsEndureTriggered, Is.False);
            Assert.That(packet.IsInvinciblePrevented, Is.False);
            Assert.That(packet.HasPresentationValue, Is.True);
        }

        [Test]
        public void EndureAndInvincibleAreNeverAlsoMarkedBlocked()
        {
            var state = State();
            var unit = Unit(state, endure: true, hp: 1);
            Record(state, unit, DamageResolutionRules.ApplyEffectDamage(unit, 20, DamageType.Magic));
            Assert.That(state.ValuePopupEvents.Single().IsBlocked, Is.False);
        }

        [Test]
        public void CombatLogShowsEndureTriggered()
        {
            var entry = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.EndureTriggered,
                SourceOwnerId = PlayerId.AI,
                TargetOwnerId = PlayerId.AI,
                TargetCardId = "Shaolin_1st_Disciple"
            };
            Assert.That(BattleCombatLogEntryFormatter.Format(entry, id => id == "Shaolin_1st_Disciple" ? "소림 1대 제자" : id),
                Is.EqualTo("상대방의 소림 1대 제자 불굴 발동"));
        }

        private static void Record(BattleState state, OccupantState unit, int actual)
        {
            var recorder = typeof(DamageResolutionRules).Assembly.GetType(
                "Project333.Runtime.Application.Services.BattleValuePopupRecorder", true);
            recorder.GetMethod("RecordDamage").Invoke(null, new object[]
            {
                state, unit, actual, BattleValueChangeCause.RedDragon, DamageType.Magic, (PlayerId?)PlayerId.Player,
                "red-dragon", "RedDragon", false
            });
        }

        private static UnitState Unit(BattleState state, bool endure, int hp, int magicDefense = 0)
        {
            var unit = new UnitState("disciple", "Shaolin_1st_Disciple", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 40, true, false, 0, hasEndure: endure, magicDefense: magicDefense);
            unit.CurrentHp = hp;
            state.AIBoard.Place(unit.Position, unit);
            return unit;
        }

        private static BattleState State()
        {
            var deck = Enumerable.Range(0, 10).Select(i => "deck-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.SetPhase(PhaseType.Main);
            state.ClearValuePopupEvents();
            return state;
        }
    }
}
