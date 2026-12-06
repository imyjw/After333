using System;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;

namespace Project333.Tests.EditMode
{
    public sealed class KillingStarTests
    {
        [Test]
        public void GrantedBerserker_UsesCurrentHpAtCastTimeAsBaseline()
        {
            // Lv.2 ShaolinAbbot (former ShaolinElder) example: Max HP 62, damaged to 40 before the cast.
            var state = Battle();
            var (service, _) = Service(state);
            var unit = Unit("elder", PlayerId.Player, new TileCoord(0, 0), attack: 10, maxHp: 62);
            unit.CurrentHp = 40;
            state.PlayerBoard.Place(unit.Position, unit);

            service.CastScriptedSpell(state, PlayerId.Player, KillingStarRules.CardId, PlayerId.Player, unit.Position);

            Assert.That(state.Player.Resources.Qi, Is.EqualTo(1));
            Assert.That(unit.HasBerserker, Is.True);
            Assert.That(unit.HasInnateBerserker, Is.False);
            Assert.That(unit.GrantedBerserkerBaselineHp, Is.EqualTo(40));
            Assert.That(unit.Attack, Is.EqualTo(10), "Missing HP before the cast is not counted.");

            unit.CurrentHp = 33;
            Assert.That(unit.Attack, Is.EqualTo(17));
            Assert.That(unit.BerserkerAttackBonus, Is.EqualTo(7));

            unit.Heal(20);
            Assert.That(unit.CurrentHp, Is.EqualTo(53));
            Assert.That(unit.Attack, Is.EqualTo(10), "Healing above the baseline never reduces ATK.");
        }

        [TestCase(PlayerId.Player)]
        [TestCase(PlayerId.AI)]
        public void CanTargetOwnOrEnemyUnit(PlayerId targetOwner)
        {
            var state = Battle();
            var (service, _) = Service(state);
            OccupantState target = Unit("target", targetOwner, new TileCoord(1, 0));
            state.GetBoard(targetOwner).Place(target.Position, target);

            target.CurrentHp -= 5;
            var hpAtCast = target.CurrentHp;
            var attackAtCast = target.Attack;
            service.CastScriptedSpell(state, PlayerId.Player, KillingStarRules.CardId, targetOwner, target.Position);

            Assert.That(target.GrantedBerserkerBaselineHp, Is.EqualTo(hpAtCast));
            target.CurrentHp -= 4;
            Assert.That(target.Attack, Is.EqualTo(attackAtCast + 4));
        }

        // User decision 2026-11-30: 천살성 cannot target either master (마스터 제외).
        [TestCase(PlayerId.Player)]
        [TestCase(PlayerId.AI)]
        public void RejectsOwnAndEnemyMaster(PlayerId targetOwner)
        {
            var state = Battle();
            var (service, _) = Service(state);
            var master = state.GetPlayer(targetOwner).Master;

            Assert.That(KillingStarRules.IsLegalTarget(state, PlayerId.Player, targetOwner, master.Position), Is.False);
            Assert.Throws<InvalidOperationException>(() => service.CastScriptedSpell(
                state, PlayerId.Player, KillingStarRules.CardId, targetOwner, master.Position));
            Assert.That(master.HasBerserker, Is.False);
            Assert.That(state.Player.Hand.Cards.Count(card => card.CardId == KillingStarRules.CardId), Is.EqualTo(1),
                "A rejected master cast must not consume the card.");
        }

        [Test]
        public void RejectsInnateOrGrantedBerserkerBuildingsSealboundAndEnemyHiding()
        {
            var state = Battle();
            var (service, _) = Service(state);
            state.Player.Resources.Add(new ResourceSet(0, 20, 0, 0));
            var innate = new UnitState("innate", OrcBerserkerRules.CardId, PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 20, 50, true, false, 0, hasBerserker: true);
            var granted = Unit("granted", PlayerId.AI, new TileCoord(1, 0));
            granted.GrantBerserker();
            var building = new BuildingState("bld", "ManaPond", PlayerId.AI, new TileCoord(2, 0), false, 0, 20);
            var sealbound = Unit("sealed", PlayerId.AI, new TileCoord(3, 0));
            sealbound.EnterSealbound(2);
            var hiding = new UnitState("hiding", "hiding", PlayerId.AI, new TileCoord(4, 0),
                AttackType.Melee, 10, 100, true, false, 0, hasHiding: true);
            foreach (var occupant in new OccupantState[] { innate, granted, building, sealbound, hiding })
                state.AIBoard.Place(occupant.Position, occupant);

            foreach (var occupant in new OccupantState[] { innate, granted, building, sealbound, hiding })
            {
                Assert.That(KillingStarRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, occupant.Position),
                    Is.False, occupant.RuntimeId);
                Assert.Throws<InvalidOperationException>(() => service.CastScriptedSpell(
                    state, PlayerId.Player, KillingStarRules.CardId, PlayerId.AI, occupant.Position));
            }

            Assert.That(state.Player.Hand.Cards.Count(card => card.CardId == KillingStarRules.CardId), Is.EqualTo(1),
                "Rejected casts must not consume the card.");
            Assert.Throws<InvalidOperationException>(() => granted.GrantBerserker());
            Assert.That(KillingStarRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, hiding.Position), Is.True,
                "The owner may target its own hidden unit.");
        }

        [Test]
        public void ErasureRemovesGrantedBerserkerButKeepsInnate()
        {
            var granted = Unit("granted", PlayerId.Player, new TileCoord(0, 0));
            granted.CurrentHp = 60;
            granted.GrantBerserker();
            granted.ApplyErasure();
            Assert.That(granted.HasBerserker, Is.False);
            Assert.That(granted.GrantedBerserkerBaselineHp, Is.EqualTo(0));

            var innate = new UnitState("innate", OrcBerserkerRules.CardId, PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 20, 50, true, false, 0, hasBerserker: true);
            innate.ApplyErasure();
            Assert.That(innate.HasBerserker, Is.True);
            Assert.That(innate.BerserkerAttackBonus, Is.EqualTo(0));
        }

        [Test]
        public void OnlineViewAndDetachedCopyPreserveGrantedBaseline()
        {
            var state = Battle();
            var unit = Unit("granted", PlayerId.Player, new TileCoord(0, 0), maxHp: 62);
            unit.CurrentHp = 40;
            state.PlayerBoard.Place(unit.Position, unit);
            unit.GrantBerserker();
            unit.CurrentHp = 30;

            var view = new BattleStateViewFactory().CreateForPlayer(state, "killing-star", PlayerId.Player);
            var unitView = view.Occupants.Find(candidate => candidate.RuntimeId == unit.RuntimeId);
            Assert.That(unitView.HasBerserker, Is.True);
            Assert.That(unitView.GrantedBerserkerBaselineHp, Is.EqualTo(40));

            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(view)
                .PlayerBoard.GetOccupant(unit.Position);
            Assert.That(projected.HasInnateBerserker, Is.False);
            Assert.That(projected.GrantedBerserkerBaselineHp, Is.EqualTo(40));
            Assert.That(projected.Attack, Is.EqualTo(unit.Attack));

            var copy = unit.CloneDetached();
            Assert.That(copy.GrantedBerserkerBaselineHp, Is.EqualTo(40));
            Assert.That(copy.Attack, Is.EqualTo(unit.Attack));
        }

        [Test]
        public void Tooltips_ShowBerserkerOnSpellCardAndGrantedUnit()
        {
            var spellEntries = OccupantSpecialEffectTooltipCatalog.Build(Definition());
            Assert.That(spellEntries.Select(entry => entry.Title), Is.EqualTo(new[] { "버서커" }));
            Assert.That(spellEntries[0].Description, Is.EqualTo(KillingStarRules.SpellCardBerserkerTooltip));

            var unit = Unit("granted", PlayerId.Player, new TileCoord(0, 0), maxHp: 62);
            unit.CurrentHp = 40;
            unit.GrantBerserker();
            var unitEntries = OccupantSpecialEffectTooltipCatalog.Build(null, unit);
            var berserker = unitEntries.Single(entry => entry.Title == "버서커");
            Assert.That(berserker.Description, Is.EqualTo(KillingStarRules.GrantedBerserkerTooltip(40)));

            unit.CurrentHp = 35;
            var status = OccupantStatusTooltipCatalog.BuildAttached(null, unit, null);
            Assert.That(status.Select(entry => entry.Title), Has.Member("버서커: 공격력 +5"));
        }

        private static ScriptedSpellCardDefinition Definition() =>
            new ScriptedSpellCardDefinition(
                KillingStarRules.CardId,
                KillingStarRules.DisplayName,
                new ResourceSet(0, KillingStarRules.QiCost, 0, 0),
                KillingStarRules.EffectId);

        private static (SpellService, ScriptedSpellCardDefinition) Service(BattleState state)
        {
            var spell = Definition();
            state.Player.Resources.Add(new ResourceSet(0, 5, 0, 0));
            state.Player.Hand.Add(KillingStarRules.CardId);
            return (new SpellService(new InMemoryCardDefinitionProvider(new CardDefinition[] { spell })), spell);
        }

        private static UnitState Unit(string id, PlayerId owner, TileCoord position, int attack = 10, int maxHp = 100) =>
            new UnitState(id, id, owner, position, AttackType.Melee, attack, maxHp, true, false, 0)
            { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };

        private static BattleState Battle()
        {
            var deck = Enumerable.Range(0, 13).Select(i => "unused-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(3, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
