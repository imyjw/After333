using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;

namespace Project333.Tests.EditMode
{
    // User decision 2026-12-08: spell/effect damage that removes no HP still leaves a combat-log line.
    // Blocked by defence = amount 0 with unchanged HP ("0" badge); Invincible = prevented + marked Invincible
    // ("무적" badge, "(100→100, 무적)"). Other prevented records keep "방어"/"방어됨".
    public sealed class ZeroDamageCombatLogTests
    {
        private static ICardDefinitionProvider Provider() => JsonCardDefinitionDatabase.FromJson(
            File.ReadAllText("Assets/Project333/Resources/Project333/Data/cards.json")).CreateProvider();

        [Test]
        public void BlockedAndInvincibleFirewallHitsAreNumberedAndReplaceTheEmptyTriggerFallback()
        {
            var state = State();
            var blocked = AddBlocked(state, 0);
            var invincible = AddInvincible(state, 1);

            new SpellService(Provider()).CastScriptedSpell(state, PlayerId.Player, "Firewall", PlayerId.AI, new TileCoord(2, 0));
            AssertZeroHits(state, blocked, invincible, 1);

            Tick(state, 2, PlayerId.AI);
            AssertZeroHits(state, blocked, invincible, 2);
            Assert.That(blocked.CurrentHp, Is.EqualTo(100));
            Assert.That(invincible.CurrentHp, Is.EqualTo(100));
        }

        [Test]
        public void TutorialRecorderLogsBlockedAndInvincibleEffectDamage()
        {
            var provider = Provider();
            var state = State();
            var blocked = AddBlocked(state, 0);
            var invincible = AddInvincible(state, 1);
            var recorder = new TutorialCombatLogRecorder(state, provider);

            new SpellService(provider).CastScriptedSpell(state, PlayerId.Player, "Firewall", PlayerId.AI, new TileCoord(2, 0));
            var damages = recorder.Capture(state).Where(e => e.EntryType == BattleCombatLogEntryType.Damage).ToList();

            var blockedLine = damages.Single(e => e.TargetPreview?.RuntimeId == blocked.RuntimeId);
            Assert.That(blockedLine.Amount, Is.Zero);
            Assert.That(blockedLine.TargetHpHistory, Is.EqualTo(new[] { 100, 100 }));
            Assert.That(blockedLine.TargetDamagePrevented, Is.False);
            Assert.That(blockedLine.TargetRemoved, Is.False);
            Assert.That(blockedLine.TriggerIndex, Is.EqualTo(1));
            Assert.That(blockedLine.TriggerCount, Is.EqualTo(3));

            var invincibleLine = damages.Single(e => e.TargetPreview?.RuntimeId == invincible.RuntimeId);
            Assert.That(invincibleLine.Amount, Is.Zero);
            Assert.That(invincibleLine.TargetDamagePrevented, Is.True);
            Assert.That(invincibleLine.TargetInvinciblePrevented, Is.True);
            Assert.That(invincibleLine.TargetRemoved, Is.False);
            Assert.That(blockedLine.TargetInvinciblePrevented, Is.False);
        }

        [Test]
        public void ZeroDamageLinesRenderZeroAndDefendedBadgesAndText()
        {
            var blocked = DamageEntry("Goblin", 100, prevented: false, invincible: false);
            var invincible = DamageEntry("Goblin", 100, prevented: true, invincible: true);
            var legacyPrevented = DamageEntry("Goblin", 100, prevented: true, invincible: false);
            var master = DamageEntry("Master", 333, prevented: false, invincible: false);

            Assert.That(BattleCombatLogEntryFormatter.Format(blocked, Name),
                Is.EqualTo("상대방의 고블린이 파이어월 효과로 0의 마법 피해를 입음 (100→100) (2/3)"));
            Assert.That(BattleCombatLogEntryFormatter.Format(invincible, Name),
                Is.EqualTo("상대방의 고블린이 파이어월 효과로 0의 마법 피해를 입음 (100→100, 무적) (2/3)"));
            Assert.That(BattleCombatLogEntryFormatter.Format(legacyPrevented, Name), Does.Contain("(100→100, 방어됨)"),
                "records without the Invincible flag keep the old wording");

            var blockedRow = SingleRow(blocked);
            Assert.That(blockedRow.BadgeText, Does.StartWith("0"));
            Assert.That(blockedRow.BadgeUsesSkullIcon, Is.False);
            Assert.That(SingleRow(invincible).BadgeText, Does.StartWith("무적"));
            Assert.That(SingleRow(legacyPrevented).BadgeText, Does.StartWith("방어"));
            Assert.That(SingleRow(master).IsKeyEvent, Is.False, "a Master line with no HP lost is not a key event");
        }

        [Test]
        public void AttackIntoInvincibleReadsInvincibleInTextAndBadge()
        {
            var attack = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.Attack,
                SourceOwnerId = PlayerId.Player,
                TargetOwnerId = PlayerId.AI,
                SourceCardId = "Goblin",
                TargetCardId = "Goblin",
                TargetHpHistory = new List<int> { 100 },
                SourceDamagePrevented = true,
                TargetDamagePrevented = true,
                TargetInvinciblePrevented = true,
                DamageType = DamageType.Physical
            };
            Assert.That(BattleCombatLogEntryFormatter.Format(attack, Name), Does.Contain("고블린(100, 무적)"));
            Assert.That(SingleRow(attack).BadgeText, Is.EqualTo("무적"));
        }

        private static void AssertZeroHits(BattleState state, UnitState blocked, UnitState invincible, int trigger)
        {
            var blockedHit = state.ValuePopupEvents.Single(e => e.RuntimeId == blocked.RuntimeId);
            Assert.That(blockedHit.IsBlocked, Is.True);
            Assert.That(blockedHit.Amount, Is.Zero);
            Assert.That(blockedHit.TriggerIndex, Is.EqualTo(trigger));
            Assert.That(blockedHit.TriggerCount, Is.EqualTo(3));

            var invincibleHit = state.ValuePopupEvents.Single(e => e.RuntimeId == invincible.RuntimeId);
            Assert.That(invincibleHit.IsInvinciblePrevented, Is.True);
            Assert.That(invincibleHit.TriggerIndex, Is.EqualTo(trigger));

            Assert.That(state.PersistentTriggerEvents.Any(e => e.SourceCardId == "Firewall"), Is.False,
                "numbered zero-damage lines already show this trigger, so no fallback line is added");
        }

        private static BattleCombatLogEntryDto DamageEntry(string targetCardId, int hp, bool prevented, bool invincible) => new BattleCombatLogEntryDto
        {
            EntryType = BattleCombatLogEntryType.Damage,
            SourceOwnerId = PlayerId.Player,
            TargetOwnerId = PlayerId.AI,
            SourceCardId = "Firewall",
            TargetCardId = targetCardId,
            Amount = 0,
            DamageType = DamageType.Magic,
            ValueCause = BattleValueChangeCause.Firewall,
            TargetHpHistory = new List<int> { hp, hp },
            TargetDamagePrevented = prevented,
            TargetInvinciblePrevented = invincible,
            TriggerIndex = 2,
            TriggerCount = 3
        };

        private static CombatLogCompactRowModel SingleRow(BattleCombatLogEntryDto entry) =>
            CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto> { entry }, null, Name)
                .Single(row => row.Kind == CombatLogRowKind.Normal);

        private static BattleState State()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.ClearCardDrawEvents();
            state.Player.Hand.Add("Firewall");
            state.Player.Resources.Add(new ResourceSet(4, 0, 0, 0));
            return state;
        }

        private static UnitState AddBlocked(BattleState state, int column)
        {
            var unit = new UnitState("zero-blocked", "Goblin", PlayerId.AI, new TileCoord(column, 0),
                AttackType.Melee, 1, 100, true, false, 0, magicDefense: 50);
            state.AIBoard.Place(unit.Position, unit);
            return unit;
        }

        private static UnitState AddInvincible(BattleState state, int column)
        {
            var unit = new UnitState("zero-invincible", "Goblin", PlayerId.AI, new TileCoord(column, 0),
                AttackType.Melee, 1, 100, true, false, 0);
            unit.AddInvincibleEffect(InvincibleDurationType.Always);
            state.AIBoard.Place(unit.Position, unit);
            return unit;
        }

        private static void Tick(BattleState state, int turn, PlayerId active)
        {
            state.ClearValuePopupEvents();
            state.RestoreRuntimeState(turn, active, PhaseType.TurnStart);
            new TurnStartService().ResolveTurnStart(state);
        }

        private static string Name(string cardId) => cardId switch
        {
            "Goblin" => "고블린",
            "Firewall" => "파이어월",
            "Master" => "마스터",
            _ => cardId
        };
    }
}
