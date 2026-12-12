using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class ScoutDroneTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/ScoutDrone.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string UnitFolderPath = "Assets/Unit/ScoutDrone";

        [Test]
        public void DataAndAssets_MatchConfirmedSpecAndAllSixAnimations()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join(Environment.NewLine, validation.Errors));

            var record = database.Cards.Single(c => c.Id == ScoutDroneRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("정찰 드론"));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.SpecialEffectText, Is.EqualTo(ScoutDroneRules.SpecialEffectText));

            var provider = database.CreateProvider();
            var unit = provider.GetRequired(ScoutDroneRules.CardId) as UnitCardDefinition;
            Assert.That(unit, Is.Not.Null);
            Assert.That(unit.Cost.Power, Is.EqualTo(2));
            Assert.That(unit.Cost.Mana, Is.EqualTo(0));
            Assert.That(unit.Cost.Qi, Is.EqualTo(0));
            Assert.That(unit.Cost.Gold, Is.EqualTo(0));
            Assert.That(unit.Attack, Is.EqualTo(10));
            Assert.That(unit.Health, Is.EqualTo(10));
            Assert.That(unit.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(unit.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(unit.PhysicalDefense, Is.EqualTo(0));
            Assert.That(unit.MagicDefense, Is.EqualTo(0));
            Assert.That(unit.CanMove, Is.True);
            Assert.That(unit.IsScience, Is.False);
            Assert.That(unit.SciencePowerUpkeep, Is.EqualTo(0));
            Assert.That(unit.Races, Is.EqualTo(new[] { UnitRace.Robot }));

            // 비행 (2026-12-03): same hasFlying path as FlyingEye; tooltip comes from the shared Flying entry.
            Assert.That(record.HasFlying, Is.True);
            Assert.That(unit.HasFlying, Is.True);
            Assert.That(record.SpecialEffectText, Is.EqualTo("내 턴 시작 시 드로우+1\n비행"));
            Assert.That(OccupantSpecialEffectTooltipCatalog.Build(unit).Select(t => t.Title), Does.Contain("비행"));

            // Upgrade (user 2026-12-11): standard ATK/HP +1/+2/+3, summed => Lv.3 16 / 16
            Assert.That(CardUpgradeRules.IsCardUpgradeable(unit), Is.True);
            for (var lv = 1; lv <= CardUpgradeRules.MaxLevel; lv++)
            {
                var bonus = CardLevelStatRules.CalculateBonus(ScoutDroneRules.CardId, lv);
                Assert.That(bonus.AttackBonus, Is.EqualTo(lv * (lv + 1) / 2), $"Lv.{lv} ATK bonus must be {lv * (lv + 1) / 2}");
                Assert.That(bonus.HpBonus, Is.EqualTo(lv * (lv + 1) / 2), $"Lv.{lv} HP bonus must be {lv * (lv + 1) / 2}");
            }

            // Native ScriptableObject, Catalog, Artwork
            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(CardAssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(ScoutDroneRules.CardId));
            Assert.That(asset.BoardSprite, Is.Not.Null);
            Assert.That(asset.BoardAnimatorController, Is.Not.Null);
            var assetDefinition = asset.ToDefinition() as UnitCardDefinition;
            Assert.That(assetDefinition, Is.Not.Null);
            Assert.That(assetDefinition.HasFlying, Is.True);
            Assert.That(asset.SpecialEffectText, Is.EqualTo(ScoutDroneRules.SpecialEffectText));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == ScoutDroneRules.CardId), Is.True);

            var artwork = Resources.Load<Sprite>("Project333/CardArtwork/ScoutDrone");
            Assert.That(artwork, Is.Not.Null, "CardArtwork/ScoutDrone.png should load as Sprite.");

            // Animator controller with all 6 states
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(UnitFolderPath + "/ScoutDrone.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(asset.BoardAnimatorController, Is.SameAs(controller));
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            foreach (var stateName in new[] { "Idle", "Run", "Attack", "BeAttacked", "Death", "Scan" })
            {
                Assert.That(states.ContainsKey(stateName), Is.True, $"Missing state '{stateName}'");
                var clip = states[stateName].motion as AnimationClip;
                Assert.That(clip, Is.Not.Null, $"Missing clip for '{stateName}'");
                var expectLoop = stateName == "Idle" || stateName == "Run";
                Assert.That(clip.isLooping, Is.EqualTo(expectLoop), $"Loop mismatch for '{stateName}'");
            }
        }

        [Test]
        public void TurnStart_ScoutDroneDrawsOneExtraCardUnlessSuppressedOrSealbound()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var battle = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            battle.SetPhase(PhaseType.TurnStart);

            var drone1 = new UnitState("p-drone-1", ScoutDroneRules.CardId, PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 10, true, false, 0, races: new[] { UnitRace.Robot });
            battle.PlayerBoard.Place(drone1.Position, drone1);

            var handBefore = battle.Player.Hand.Count;
            var turnStart = new TurnStartService();
            turnStart.ResolveTurnStart(battle);
            // Base draw (1) + ScoutDrone (1) = 2 cards drawn
            Assert.That(battle.Player.Hand.Count, Is.EqualTo(handBefore + 2));

            // Add a second ScoutDrone and suppress the first -> base (1) + second (1) = 2 cards drawn
            drone1.ApplyErasure();
            var drone2 = new UnitState("p-drone-2", ScoutDroneRules.CardId, PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 10, 10, true, false, 0, races: new[] { UnitRace.Robot });
            battle.PlayerBoard.Place(drone2.Position, drone2);
            battle.RestoreRuntimeState(battle.TurnNumber + 1, PlayerId.Player, PhaseType.TurnStart);

            var handBefore2 = battle.Player.Hand.Count;
            turnStart.ResolveTurnStart(battle);
            Assert.That(battle.Player.Hand.Count, Is.EqualTo(handBefore2 + 2));

            // When both drones are suppressed -> only base draw (1)
            drone2.ApplyErasure();
            battle.RestoreRuntimeState(battle.TurnNumber + 1, PlayerId.Player, PhaseType.TurnStart);
            var handBefore3 = battle.Player.Hand.Count;
            turnStart.ResolveTurnStart(battle);
            Assert.That(battle.Player.Hand.Count, Is.EqualTo(handBefore3 + 1));
        }
    }
}
