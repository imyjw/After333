using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class PrimordialQiTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/PrimordialQi.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [TearDown]
        public void TearDown()
        {
            After333Localization.ResetForTests(GameLanguage.Korean);
        }

        private static ICardDefinitionProvider LoadProvider()
        {
            return JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
        }

        private static BattleState CreateBattleState(int playerQi = 4)
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            if (playerQi > 0)
            {
                state.Player.Resources.Add(new ResourceSet(mana: 0, qi: playerQi, power: 0, gold: 0));
            }

            return state;
        }

        private static BattleCommandProcessor CreateProcessor(ICardDefinitionProvider provider)
        {
            return new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider),
                new MoveService(),
                new AttackService(new TargetingService()),
                new EndTurnService());
        }

        private static UnitState CreateHumanUnit(
            string runtimeId,
            PlayerId ownerId,
            TileCoord coord,
            int attack = 20,
            int maxHp = 40,
            int physicalDefense = 0,
            int magicDefense = 0,
            bool hasEndure = false,
            bool hasHiding = false)
        {
            return new UnitState(
                runtimeId,
                "Hero",
                ownerId,
                coord,
                AttackType.Melee,
                attack,
                maxHp,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0,
                hasEndure: hasEndure,
                physicalDefense: physicalDefense,
                magicDefense: magicDefense,
                races: new[] { UnitRace.Human },
                hasHiding: hasHiding);
        }

        [Test]
        public void PrimordialQi_ReducesFriendlyHumanHpAndMaxHpToOne_AddsLostHpToAttack_AndRecordsPopup()
        {
            var provider = LoadProvider();
            var processor = CreateProcessor(provider);
            var state = CreateBattleState(playerQi: 4);
            var card = state.Player.Hand.Add(PrimordialQiRules.CardId);

            var targetCoord = new TileCoord(0, 0);
            var unit = CreateHumanUnit("p-human", PlayerId.Player, targetCoord, attack: 20, maxHp: 50);
            unit.CurrentHp = 35;
            state.PlayerBoard.Place(targetCoord, unit);

            processor.Execute(state, PlayerId.Player,
                new CastScriptedSpellCommand(PrimordialQiRules.CardId, PlayerId.Player, targetCoord, card.RuntimeId));

            Assert.That(state.Player.Resources.Qi, Is.EqualTo(0));
            Assert.That(state.Player.Hand.Contains(PrimordialQiRules.CardId, card.RuntimeId), Is.False);
            Assert.That(unit.MaxHp, Is.EqualTo(1));
            Assert.That(unit.CurrentHp, Is.EqualTo(1));
            Assert.That(unit.OriginalMaxHp, Is.EqualTo(50));
            Assert.That(unit.BaseAttack, Is.EqualTo(54));
            Assert.That(unit.Attack, Is.EqualTo(54));
            Assert.That(unit.CombatStatBuffs.Any(b =>
                b.SourceCardId == PrimordialQiRules.CardId && b.AttackBonus == 34), Is.True);

            var popup = state.ValuePopupEvents.Single();
            Assert.That(popup.RuntimeId, Is.EqualTo(unit.RuntimeId));
            Assert.That(popup.OwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(popup.Coord, Is.EqualTo(targetCoord));
            Assert.That(popup.IsHealing, Is.False);
            Assert.That(popup.Amount, Is.EqualTo(34));
            Assert.That(popup.HpBefore, Is.EqualTo(35));
            Assert.That(popup.HpAfter, Is.EqualTo(1));
            Assert.That(popup.DamageType, Is.EqualTo(DamageType.None));
            Assert.That(popup.Cause, Is.EqualTo(BattleValueChangeCause.Spell));
            Assert.That(popup.SourceCardId, Is.EqualTo(PrimordialQiRules.CardId));
        }

        [Test]
        public void PrimordialQi_BypassesDefenseInvincibleAndEndure_AsDirectHpSetting()
        {
            var provider = LoadProvider();
            var processor = CreateProcessor(provider);
            var state = CreateBattleState(playerQi: 4);
            var card = state.Player.Hand.Add(PrimordialQiRules.CardId);

            var targetCoord = new TileCoord(0, 0);
            var unit = CreateHumanUnit(
                "p-human-tank",
                PlayerId.Player,
                targetCoord,
                attack: 15,
                maxHp: 40,
                physicalDefense: 50,
                magicDefense: 50,
                hasEndure: true);
            unit.AddInvincibleEffect(InvincibleDurationType.GlobalTurnEnds, 2);
            state.PlayerBoard.Place(targetCoord, unit);

            Assert.That(unit.IsInvincible, Is.True);
            processor.Execute(state, PlayerId.Player,
                new CastScriptedSpellCommand(PrimordialQiRules.CardId, PlayerId.Player, targetCoord, card.RuntimeId));

            Assert.That(unit.MaxHp, Is.EqualTo(1));
            Assert.That(unit.CurrentHp, Is.EqualTo(1));
            Assert.That(unit.Attack, Is.EqualTo(54));
            Assert.That(unit.EndureUsed, Is.False);
            Assert.That(state.ValuePopupEvents.Count, Is.EqualTo(1));
            Assert.That(state.ValuePopupEvents[0].Amount, Is.EqualTo(39));
        }

        [Test]
        public void PrimordialQi_TargetValidation_FiltersNonHumanMasterBuildingEnemySealboundAndHpOne()
        {
            var state = CreateBattleState(playerQi: 4);

            var friendlyHuman = CreateHumanUnit("p-human", PlayerId.Player, new TileCoord(0, 0), maxHp: 30);
            var friendlyHumanHpOne = CreateHumanUnit("p-human-1hp", PlayerId.Player, new TileCoord(1, 0), maxHp: 30);
            friendlyHumanHpOne.CurrentHp = 1;
            var friendlyHidingHuman = CreateHumanUnit("p-hiding-human", PlayerId.Player, new TileCoord(2, 0), maxHp: 25, hasHiding: true);
            var friendlySilencedHuman = CreateHumanUnit("p-silenced-human", PlayerId.Player, new TileCoord(3, 0), maxHp: 25);
            friendlySilencedHuman.ApplyErasure();
            var friendlySealboundHuman = CreateHumanUnit("p-sealed-human", PlayerId.Player, new TileCoord(4, 0), maxHp: 25);
            friendlySealboundHuman.EnterSealbound(2);

            var friendlyGoblin = new UnitState("p-gob", "Goblin", PlayerId.Player, new TileCoord(0, 1), AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            var friendlyBuilding = new BuildingState("p-bld", "ManaPond", PlayerId.Player, new TileCoord(1, 1), canAttack: false, attack: 0, maxHp: 25);
            var enemyHuman = CreateHumanUnit("ai-human", PlayerId.AI, new TileCoord(0, 0), maxHp: 30);

            state.PlayerBoard.Place(friendlyHuman.Position, friendlyHuman);
            state.PlayerBoard.Place(friendlyHumanHpOne.Position, friendlyHumanHpOne);
            state.PlayerBoard.Place(friendlyHidingHuman.Position, friendlyHidingHuman);
            state.PlayerBoard.Place(friendlySilencedHuman.Position, friendlySilencedHuman);
            state.PlayerBoard.Place(friendlySealboundHuman.Position, friendlySealboundHuman);
            state.PlayerBoard.Place(friendlyGoblin.Position, friendlyGoblin);
            state.PlayerBoard.Place(friendlyBuilding.Position, friendlyBuilding);
            state.AIBoard.Place(enemyHuman.Position, enemyHuman);

            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, friendlyHuman.Position), Is.True);
            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, friendlyHidingHuman.Position), Is.True);
            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, friendlySilencedHuman.Position), Is.True);

            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, friendlyHumanHpOne.Position), Is.False);
            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, friendlySealboundHuman.Position), Is.False);
            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, friendlyGoblin.Position), Is.False);
            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, friendlyBuilding.Position), Is.False);
            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, state.Player.Master.Position), Is.False);
            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, enemyHuman.Position), Is.False);
        }

        [Test]
        public void PrimordialQi_BlocksRecastAtHpOne_AndAllowsRecastAfterMaxHpIncrease()
        {
            var provider = LoadProvider();
            var processor = CreateProcessor(provider);
            var state = CreateBattleState(playerQi: 12);
            state.Player.Resources.Add(new ResourceSet(mana: 0, qi: 0, power: 3, gold: 0));
            var firstQi = state.Player.Hand.Add(PrimordialQiRules.CardId);
            var secondQi = state.Player.Hand.Add(PrimordialQiRules.CardId);
            var injector = state.Player.Hand.Add(LifeInjectorRules.CardId);

            var coord = new TileCoord(0, 0);
            var unit = CreateHumanUnit("p-human", PlayerId.Player, coord, attack: 10, maxHp: 30);
            state.PlayerBoard.Place(coord, unit);

            processor.Execute(state, PlayerId.Player,
                new CastScriptedSpellCommand(PrimordialQiRules.CardId, PlayerId.Player, coord, firstQi.RuntimeId));
            Assert.That(unit.MaxHp, Is.EqualTo(1));
            Assert.That(unit.CurrentHp, Is.EqualTo(1));
            Assert.That(unit.Attack, Is.EqualTo(39));

            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, coord), Is.False);
            Assert.Throws<InvalidOperationException>(() =>
                processor.Execute(state, PlayerId.Player,
                    new CastScriptedSpellCommand(PrimordialQiRules.CardId, PlayerId.Player, coord, secondQi.RuntimeId)));

            processor.Execute(state, PlayerId.Player,
                new CastScriptedSpellCommand(LifeInjectorRules.CardId, PlayerId.Player, coord, injector.RuntimeId));
            Assert.That(unit.MaxHp, Is.EqualTo(11));
            Assert.That(unit.CurrentHp, Is.EqualTo(11));
            Assert.That(PrimordialQiRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, coord), Is.True);

            processor.Execute(state, PlayerId.Player,
                new CastScriptedSpellCommand(PrimordialQiRules.CardId, PlayerId.Player, coord, secondQi.RuntimeId));
            Assert.That(unit.MaxHp, Is.EqualTo(1));
            Assert.That(unit.CurrentHp, Is.EqualTo(1));
            Assert.That(unit.Attack, Is.EqualTo(49));
        }

        [Test]
        public void PrimordialQi_JsonValidatorAssetCatalogLocalizationAndArtwork_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == PrimordialQiRules.CardId);
            var provider = database.CreateProvider();
            var spell = (ScriptedSpellCardDefinition)provider.GetRequired(PrimordialQiRules.CardId);

            Assert.That(spell.DisplayName, Is.EqualTo(PrimordialQiRules.DisplayName));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.ScriptedSpell));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(spell.Cost.Qi, Is.EqualTo(4));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);
            Assert.That(SpellCardUseRules.RequiresBoardTarget(spell), Is.True);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(spell), Is.False);

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(PrimordialQiRules.CardId, null), Is.EqualTo("선천진기"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(PrimordialQiRules.CardId, GameLanguage.Korean, out var koEffect), Is.True);
            Assert.That(koEffect, Is.EqualTo(PrimordialQiRules.EffectDescription));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(PrimordialQiRules.CardId, null), Is.EqualTo("Primordial Qi"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(PrimordialQiRules.CardId, GameLanguage.English, out var enEffect), Is.True);
            Assert.That(enEffect, Is.EqualTo("Set a chosen friendly Human unit's HP to 1 and increase its ATK by the HP lost."));

            var cardAsset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(CardAssetPath);
            Assert.That(cardAsset, Is.Not.Null);
            Assert.That(cardAsset.CardId, Is.EqualTo(PrimordialQiRules.CardId));
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == PrimordialQiRules.CardId), Is.True);
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/PrimordialQi"), Is.Not.Null);
        }

        [Test]
        public void PrimordialQi_OnlineSnapshotProjection_PreservesMaxHpOneAndAttackBuff()
        {
            var provider = LoadProvider();
            var processor = CreateProcessor(provider);
            var state = CreateBattleState(playerQi: 4);
            var card = state.Player.Hand.Add(PrimordialQiRules.CardId);

            var coord = new TileCoord(0, 0);
            var unit = CreateHumanUnit("p-human", PlayerId.Player, coord, attack: 18, maxHp: 45);
            state.PlayerBoard.Place(coord, unit);

            processor.Execute(state, PlayerId.Player,
                new CastScriptedSpellCommand(PrimordialQiRules.CardId, PlayerId.Player, coord, card.RuntimeId));

            var viewDto = new BattleStateViewFactory().CreateForPlayer(state, "match-primordial-qi", PlayerId.Player);
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(viewDto);
            var projectedUnit = projected.PlayerBoard.GetOccupant(coord);

            Assert.That(projectedUnit, Is.Not.Null);
            Assert.That(projectedUnit.MaxHp, Is.EqualTo(1));
            Assert.That(projectedUnit.CurrentHp, Is.EqualTo(1));
            Assert.That(projectedUnit.OriginalMaxHp, Is.EqualTo(45));
            Assert.That(projectedUnit.BaseAttack, Is.EqualTo(62));
            Assert.That(projectedUnit.Attack, Is.EqualTo(62));
            Assert.That(projectedUnit.CombatStatBuffs.Any(b =>
                b.SourceCardId == PrimordialQiRules.CardId && b.AttackBonus == 44), Is.True);
        }

        [Test]
        public void PrimordialQi_AiDecisionService_CastsOnFriendlyHumanForLethalSetup()
        {
            var provider = LoadProvider();
            var state = CreateBattleState(playerQi: 0);
            state.RestoreRuntimeState(3, PlayerId.AI, PhaseType.Main);
            state.AI.Resources.Add(new ResourceSet(mana: 0, qi: 4, power: 0, gold: 0));
            while (state.AI.Hand.Count > 0)
            {
                var existing = state.AI.Hand.Cards[0];
                state.AI.Hand.Remove(existing.CardId, existing.RuntimeId);
            }
            state.AI.Hand.Add(PrimordialQiRules.CardId);

            // Player Master at 50 HP; AI has a ready-to-attack Human Hero with 20 ATK / 45 HP -> PrimordialQi gives 64 ATK lethal!
            state.Player.Master.CurrentHp = 50;
            var heroCoord = new TileCoord(0, 0);
            var aiHero = CreateHumanUnit("ai-hero", PlayerId.AI, heroCoord, attack: 20, maxHp: 45);
            aiHero.HasSummoningSickness = false;
            aiHero.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(heroCoord, aiHero);

            var command = new AiDecisionService(provider).GetNextCommand(state);
            var cast = command as CastScriptedSpellCommand;
            Assert.That(cast, Is.Not.Null, "Expected AI to cast PrimordialQi on Hero for lethal setup, got: " + command);
            Assert.That(cast.CardId, Is.EqualTo(PrimordialQiRules.CardId));
            Assert.That(cast.TargetOwnerId, Is.EqualTo(PlayerId.AI));
            Assert.That(cast.TargetCoord, Is.EqualTo(heroCoord));
        }
    }
}
