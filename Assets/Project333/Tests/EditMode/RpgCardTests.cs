using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class RpgCardTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/RPG.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void Rpg_JsonAssetCatalogAndUpgradeTable_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == "RPG");
            var provider = database.CreateProvider();
            var spell = (DamageSpellCardDefinition)provider.GetRequired("RPG");

            Assert.That(spell.DisplayName, Is.EqualTo("알라의 요술봉"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(spell.Cost.Power, Is.EqualTo(4));
            Assert.That(spell.Cost.Mana + spell.Cost.Qi + spell.Cost.Gold, Is.EqualTo(0));
            Assert.That(spell.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(spell.Damage, Is.EqualTo(40));
            Assert.That(record.EffectText, Is.EqualTo("선택한 소환물에게 물리 데미지를 입힌다."));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(spell), Is.True);

            for (var lv = 0; lv <= CardUpgradeRules.MaxLevel; lv++)
            {
                Assert.That(CardStatDisplay.TryCreate(spell, lv, out var stats, spellPower: 20), Is.True);
                Assert.That(stats.Attack, Is.EqualTo(40 + lv * (lv + 1) / 2), $"Lv.{lv} damage should not be amplified by SpellPower");
                Assert.That(stats.IsSpellPowerAmplified, Is.False);
            }

            var upgradeTable = OwnedCardsUpgradeTableData.Build(spell);
            Assert.That(upgradeTable.IsUpgradeable, Is.True);
            Assert.That(upgradeTable.EffectLabel, Is.EqualTo("물리 피해"));
            Assert.That(upgradeTable.Rows.Count, Is.EqualTo(CardUpgradeRules.MaxLevel));

            var asset = AssetDatabase.LoadAssetAtPath<DamageSpellCardDefinitionAsset>(CardAssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo("RPG"));
            var native = (DamageSpellCardDefinition)asset.ToDefinition();
            Assert.That(native.Damage, Is.EqualTo(40));
            Assert.That(native.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(native.Cost.Power, Is.EqualTo(4));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == "RPG"), Is.True);
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/RPG"), Is.Not.Null);
        }

        [Test]
        public void Rpg_DealsUpgradedPhysicalDamageToUnitBuildingOrMasterWithoutSpellPowerBonus()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var deck = Enumerable.Range(0, 20).Select(i => "Card-" + i).ToList();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            state.Player.Resources.Add(new ResourceSet(0, 0, 12, 0));

            // Add SpellPower +20 on player's board to confirm Physical damage is NOT amplified.
            var manaPond = new BuildingState("pond", "ManaPond", PlayerId.Player, new TileCoord(0, 1), false, 0, 20, spellPower: 20);
            state.PlayerBoard.Place(manaPond.Position, manaPond);

            var armoredEnemy = new UnitState("enemy-unit", "ArmoredVehicle", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 15, 60, true, false, 0, physicalDefense: 10);
            state.AIBoard.Place(armoredEnemy.Position, armoredEnemy);

            var ownBuilding = new BuildingState("own-bld", "PowerPlant", PlayerId.Player, new TileCoord(1, 1), false, 0, 50);
            state.PlayerBoard.Place(ownBuilding.Position, ownBuilding);

            var levelProvider = new MutableLevelProvider();
            var service = new SpellService(provider, levelProvider);

            // Lv.3 RPG = 46 Physical damage vs 10 PhysicalDefense -> 36 damage (60 -> 24 HP).
            levelProvider.Level = 3;
            var c1 = state.Player.Hand.Add("RPG");
            service.CastDamageSpell(state, PlayerId.Player, "RPG", PlayerId.AI, armoredEnemy.Position, c1.RuntimeId);
            Assert.That(armoredEnemy.CurrentHp, Is.EqualTo(24));
            Assert.That(state.Player.Resources.Power, Is.EqualTo(8));

            // Own building target: Lv.0 RPG = 40 Physical damage (50 -> 10 HP).
            levelProvider.Level = 0;
            var c2 = state.Player.Hand.Add("RPG");
            service.CastDamageSpell(state, PlayerId.Player, "RPG", PlayerId.Player, ownBuilding.Position, c2.RuntimeId);
            Assert.That(ownBuilding.CurrentHp, Is.EqualTo(10));

            // Enemy Master target: Lv.2 RPG = 43 Physical damage (333 -> 290 HP).
            levelProvider.Level = 2;
            var c3 = state.Player.Hand.Add("RPG");
            service.CastDamageSpell(state, PlayerId.Player, "RPG", PlayerId.AI, state.AI.Master.Position, c3.RuntimeId);
            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(290));
            Assert.That(state.Player.Resources.Power, Is.EqualTo(0));
        }

        private sealed class MutableLevelProvider : ICardUpgradeLevelProvider
        {
            public int Level { get; set; }
            public int GetUpgradeLevel(PlayerId playerId, string cardId) => Level;
        }
    }
}
