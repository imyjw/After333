using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class InnTests
    {
        [Test]
        public void Inn_IsRegisteredInCatalogWithArtworkAndBoardAnimator()
        {
            var artwork = Resources.Load<Sprite>("Project333/CardArtwork/Inn");
            Assert.That(artwork, Is.Not.Null);

            var asset = AssetDatabase.LoadAssetAtPath<BuildingCardDefinitionAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/Cards/Inn.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(InnRules.CardId));
            Assert.That(asset.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(asset.BoardSprite, Is.Not.Null);
            Assert.That(asset.BoardAnimatorController, Is.Not.Null);

            var definition = asset.ToDefinition() as BuildingCardDefinition;
            Assert.That(definition, Is.Not.Null);
            Assert.That(definition.Cost.Qi, Is.EqualTo(InnRules.QiCost));
            Assert.That(definition.Health, Is.EqualTo(InnRules.BaseHealth));
            Assert.That(definition.TurnStartResourceGain.Qi, Is.EqualTo(InnRules.TurnStartQiGain));
            Assert.That(definition.TurnStartResourceGain.Gold, Is.Zero);

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == InnRules.CardId), Is.EqualTo(1));
        }

        [Test]
        public void ResolveTurnStart_EachActiveInnGrantsOneQi()
        {
            var battleState = CreateTurnStartBattle();
            battleState.PlayerBoard.Place(
                new TileCoord(0, 0),
                CreateInn("inn-1", new TileCoord(0, 0)));
            battleState.PlayerBoard.Place(
                new TileCoord(4, 1),
                CreateInn("inn-2", new TileCoord(4, 1)));
            var qiBefore = battleState.Player.Resources.Qi;
            var goldBefore = battleState.Player.Resources.Gold;

            new TurnStartService().ResolveTurnStart(battleState);

            Assert.That(
                battleState.Player.Resources.Qi,
                Is.EqualTo(qiBefore + (InnRules.TurnStartQiGain * 2)));
            Assert.That(battleState.Player.Resources.Gold, Is.EqualTo(goldBefore));
        }

        [Test]
        public void ResolveTurnStart_SuppressedInnsDoNotGrantQi()
        {
            var battleState = CreateTurnStartBattle();
            var active = CreateInn("active", new TileCoord(0, 0));
            var drained = CreateInn("drained", new TileCoord(0, 1));
            var erased = CreateInn("erased", new TileCoord(1, 0));
            var sealbound = CreateInn("sealbound", new TileCoord(1, 1));
            drained.IsDrained = true;
            erased.ApplyErasure();
            sealbound.EnterSealbound(1);

            battleState.PlayerBoard.Place(active.Position, active);
            battleState.PlayerBoard.Place(drained.Position, drained);
            battleState.PlayerBoard.Place(erased.Position, erased);
            battleState.PlayerBoard.Place(sealbound.Position, sealbound);
            var qiBefore = battleState.Player.Resources.Qi;

            new TurnStartService().ResolveTurnStart(battleState);

            Assert.That(
                battleState.Player.Resources.Qi,
                Is.EqualTo(qiBefore + InnRules.TurnStartQiGain));
        }

        private static BuildingState CreateInn(string runtimeId, TileCoord position)
        {
            return new BuildingState(
                runtimeId,
                InnRules.CardId,
                PlayerId.Player,
                position,
                canAttack: false,
                attack: 0,
                maxHp: InnRules.BaseHealth,
                turnStartResourceGain: new ResourceSet(
                    mana: 0,
                    qi: InnRules.TurnStartQiGain,
                    power: 0,
                    gold: 0),
                damageType: DamageType.None);
        }

        private static BattleState CreateTurnStartBattle()
        {
            var battleState = new BattleSetupService().CreateInitialState(new BattleSetupRequest(
                CreateDeck("P"),
                CreateDeck("A"),
                PlayerId.Player));
            new MulliganService().PassMulligan(battleState, PlayerId.Player);
            return battleState;
        }

        private static IReadOnlyList<string> CreateDeck(string prefix)
        {
            var cards = new List<string>();
            for (var index = 0; index < 10; index++)
            {
                cards.Add($"{prefix}-{index:00}");
            }

            return cards;
        }
    }
}
