using System;
using System.Collections.Generic;
using System.IO;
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
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class JetpackTests
    {
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Jetpack.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void CanonicalDefinition_NativeAsset_AndCardTooltip_MatchConfirmedSpec()
        {
            var database = Database();
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));
            var record = database.Cards.Single(card => card.Id == JetpackRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("제트팩"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.Cost.Power, Is.EqualTo(5));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);

            var definition = (ScriptedSpellCardDefinition)database.CreateProvider().GetRequired(JetpackRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.False);
            Assert.That(SpellCardUseRules.IsUntargeted(definition), Is.False);
            var preview = OccupantSpecialEffectTooltipCatalog.Build(definition);
            Assert.That(preview.Select(entry => entry.Title), Is.EqualTo(new[] { "비행" }));

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            var native = (ScriptedSpellCardDefinition)asset.ToDefinition();
            Assert.That(native.EffectId, Is.EqualTo(JetpackRules.EffectId));
            Assert.That(native.Cost.Power, Is.EqualTo(5));
            Assert.That(AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath).Cards.Any(card => card == asset), Is.True);
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/Jetpack"), Is.Not.Null);
        }

        [TestCase(PlayerId.Player)]
        [TestCase(PlayerId.AI)]
        public void Cast_GrantsFlyingToOwnOrEnemyUnitAndShowsBoardTooltip(PlayerId targetOwner)
        {
            var state = Battle();
            var card = state.Player.Hand.Add(JetpackRules.CardId);
            var unit = Unit(state, targetOwner, new TileCoord(0, 0));

            Service().CastScriptedSpell(state, PlayerId.Player, JetpackRules.CardId, targetOwner, unit.Position, card.RuntimeId);

            Assert.That(unit.HasFlying, Is.True);
            Assert.That(unit.HasActiveFlying, Is.True);
            Assert.That(unit.HasGrantedFlying, Is.True);
            Assert.That(unit.DoesNotBlockFrontRow, Is.True, "Flying no longer blocks the front row.");
            Assert.That(state.Player.Resources.Power, Is.Zero);
            Assert.That(OccupantSpecialEffectTooltipCatalog.Build(null, unit).Select(entry => entry.Title), Has.Member("비행"));
            var attachedFlying = OccupantStatusTooltipCatalog.BuildAttached(null, unit, state).Single(entry => entry.Title == "비행");
            Assert.That(attachedFlying.Kind, Is.EqualTo(OccupantTooltipKind.Buff));
            Assert.That(attachedFlying.Description, Is.Empty);
        }

        [Test]
        public void RejectsMasterBuildingsFlyingSealboundEnemyHidingAndEmptyTiles()
        {
            var state = Battle();
            state.Player.Resources.Add(new ResourceSet(0, 0, 20, 0));
            var card = state.Player.Hand.Add(JetpackRules.CardId);
            var building = new BuildingState("bld", "PowerPlant", PlayerId.AI, new TileCoord(0, 0), false, 0, 30);
            state.AIBoard.Place(building.Position, building);
            var innateFlyer = new UnitState("flyer", "Phoenix", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 10, 100, true, false, 0, hasFlying: true);
            state.AIBoard.Place(innateFlyer.Position, innateFlyer);
            var granted = Unit(state, PlayerId.AI, new TileCoord(2, 0));
            granted.GrantFlying();
            var sealbound = Unit(state, PlayerId.AI, new TileCoord(3, 0));
            sealbound.EnterSealbound(2);
            var hiding = new UnitState("hiding", "hiding", PlayerId.AI, new TileCoord(4, 0),
                AttackType.Melee, 10, 100, true, false, 0, hasHiding: true);
            state.AIBoard.Place(hiding.Position, hiding);

            var illegal = new List<(PlayerId, TileCoord)>
            {
                (PlayerId.Player, state.Player.Master.Position), (PlayerId.AI, state.AI.Master.Position),
                (PlayerId.AI, building.Position), (PlayerId.AI, innateFlyer.Position), (PlayerId.AI, granted.Position),
                (PlayerId.AI, sealbound.Position), (PlayerId.AI, hiding.Position), (PlayerId.Player, new TileCoord(4, 0)),
            };
            foreach (var (owner, coord) in illegal)
            {
                Assert.That(JetpackRules.IsLegalTarget(state, PlayerId.Player, owner, coord), Is.False, $"{owner} {coord}");
                Assert.Throws<InvalidOperationException>(() => Service().CastScriptedSpell(
                    state, PlayerId.Player, JetpackRules.CardId, owner, coord, card.RuntimeId));
            }
            Assert.That(state.Player.Hand.Contains(JetpackRules.CardId, card.RuntimeId), Is.True);
            Assert.Throws<InvalidOperationException>(() => granted.GrantFlying(), "Does not stack.");
        }

        [Test]
        public void GrantedFlying_RemovedByErasure_InnateKept_AndSurvivesOnlineViewAndAiCopy()
        {
            var state = Battle();
            var unit = Unit(state, PlayerId.Player, new TileCoord(0, 0));
            unit.GrantFlying();

            var view = new BattleStateViewFactory().CreateForPlayer(state, "jetpack", PlayerId.Player);
            var unitView = view.Occupants.Single(o => o.RuntimeId == unit.RuntimeId);
            Assert.That(unitView.HasFlying, Is.True);
            Assert.That(unitView.HasGrantedFlying, Is.True);
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(view).PlayerBoard.GetOccupant(unit.Position);
            Assert.That(projected.HasFlying && projected.HasGrantedFlying, Is.True);
            var copied = AiBattleStateCopy.Create(state).PlayerBoard.GetOccupant(unit.Position);
            Assert.That(copied.HasFlying && copied.HasGrantedFlying, Is.True);

            unit.ApplyErasure();
            Assert.That(unit.HasFlying, Is.False, "Erasure removes Jetpack Flying.");
            Assert.That(unit.HasGrantedFlying, Is.False);

            var innate = new UnitState("innate", "Phoenix", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 10, 100, true, false, 0, hasFlying: true);
            innate.ApplyErasure();
            Assert.That(innate.HasFlying, Is.True, "Innate Flying stays (suppressed).");
            Assert.That(innate.HasActiveFlying, Is.False);
        }

        private static SpellService Service() => new SpellService(Database().CreateProvider());

        private static UnitState Unit(BattleState state, PlayerId owner, TileCoord coord)
        {
            var unit = new UnitState(Guid.NewGuid().ToString(), "Goblin", owner, coord, AttackType.Melee, 10, 100, true, false, 0)
                { HasSummoningSickness = false, RemainingAttacksThisTurn = 1 };
            state.GetBoard(owner).Place(coord, unit);
            return unit;
        }

        private static JsonCardDefinitionDatabase Database() =>
            JsonCardDefinitionDatabase.FromJson(File.ReadAllText(
                Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json")));

        private static BattleState Battle()
        {
            var deck = new List<string>();
            for (var i = 0; i < 20; i++) deck.Add($"Card-{i}");
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            state.Player.Resources.Add(new ResourceSet(0, 0, JetpackRules.PowerCost, 0));
            return state;
        }
    }
}
