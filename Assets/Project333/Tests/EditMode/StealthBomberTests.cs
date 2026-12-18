using System.IO;
using System.Linq;
using NUnit.Framework;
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
    public sealed class StealthBomberTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/StealthBomber.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void StealthBomber_MatchesConfirmedMetadataUpgradeAndBoardAssets()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));
            var record = database.Cards.Single(c => c.Id == StealthBomberRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("스텔스 폭격기"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Power, Is.EqualTo(4));
            Assert.That(record.Attack, Is.EqualTo(40));
            Assert.That(record.Health, Is.EqualTo(4));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.HasHiding, Is.True);
            Assert.That(record.HasFlying, Is.True);
            Assert.That(record.SciencePowerUpkeep, Is.EqualTo(StealthBomberRules.PowerUpkeep));
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Robot }));

            var definition = database.CreateProvider().GetRequired(StealthBomberRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(StealthBomberRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6), "Lv.3 ATK +6 (1+2+3, user 2026-12-11)");
            Assert.That(lv3.HpBonus, Is.EqualTo(6), "Lv.3 HP +6 (1+2+3)");

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(StealthBomberRules.CardId));
            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "BeAttacked", "Death", "Idle" }));
            var attack = controller.animationClips.Single(c => c.name == "Attack");
            Assert.That(attack.length, Is.EqualTo(5f / 12f).Within(.01f),
                "The missile VFX takes over from Attack frame 4, so the clip keeps 5 frames at 12 fps.");

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == StealthBomberRules.CardId), Is.EqualTo(1));
            Assert.That(StealthBomberPresentationAssets.CardId, Is.EqualTo(StealthBomberRules.CardId));
        }

        [Test]
        public void StealthBomber_ReentersHidingAfterAttackingBuilding()
        {
            var state = CreateBattleState();
            var bomber = SummonReadyBomber(state, new TileCoord(2, 0));
            Assert.That(bomber.IsHiding, Is.True);

            var building = new BuildingState("enemy-plant", "PowerPlant", PlayerId.AI, new TileCoord(1, 0), false, 0, 200);
            state.AIBoard.Place(new TileCoord(1, 0), building);

            new AttackService().Attack(state, PlayerId.Player, new TileCoord(2, 0), new TileCoord(1, 0));

            Assert.That(building.CurrentHp, Is.EqualTo(200 - 80), "The hidden opening attack is still a critical (40 x 2).");
            Assert.That(bomber.IsAlive, Is.True);
            Assert.That(bomber.IsHiding, Is.True);
        }

        [Test]
        public void StealthBomber_ReentersHidingEvenWhenTheBuildingIsDestroyed()
        {
            var state = CreateBattleState();
            var bomber = SummonReadyBomber(state, new TileCoord(2, 0));
            bomber.RevealHiding();
            var building = new BuildingState("enemy-plant", "PowerPlant", PlayerId.AI, new TileCoord(1, 0), false, 0, 20);
            state.AIBoard.Place(new TileCoord(1, 0), building);

            new AttackService().Attack(state, PlayerId.Player, new TileCoord(2, 0), new TileCoord(1, 0));

            Assert.That(state.AIBoard.GetOccupant(new TileCoord(1, 0)), Is.Null);
            Assert.That(bomber.IsHiding, Is.True);
        }

        [Test]
        public void StealthBomber_StaysRevealedAfterAttackingAUnit()
        {
            var state = CreateBattleState();
            var bomber = SummonReadyBomber(state, new TileCoord(2, 0));
            var target = new UnitState("enemy-golem", "Golem", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 0, 300, true, false, 0, races: new UnitRace[0]);
            state.AIBoard.Place(new TileCoord(1, 0), target);

            new AttackService().Attack(state, PlayerId.Player, new TileCoord(2, 0), new TileCoord(1, 0));

            Assert.That(bomber.IsAlive, Is.True);
            Assert.That(bomber.IsHiding, Is.False);
        }

        [Test]
        public void StealthBomber_DoesNotReenterHidingWhileErased()
        {
            var state = CreateBattleState();
            var bomber = SummonReadyBomber(state, new TileCoord(2, 0));
            bomber.ApplyErasure();
            var building = new BuildingState("enemy-plant", "PowerPlant", PlayerId.AI, new TileCoord(1, 0), false, 0, 200);
            state.AIBoard.Place(new TileCoord(1, 0), building);

            new AttackService().Attack(state, PlayerId.Player, new TileCoord(2, 0), new TileCoord(1, 0));

            Assert.That(bomber.IsHiding, Is.False);
        }

        private static UnitState SummonReadyBomber(BattleState state, TileCoord coord)
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            state.Player.Resources.Add(new ResourceSet(0, 0, 10, 0));
            state.Player.Hand.Add(StealthBomberRules.CardId);
            var bomber = new PlayCardService(provider).PlayUnitCard(state, PlayerId.Player, StealthBomberRules.CardId, coord);
            bomber.HasSummoningSickness = false;
            bomber.WasSummonedThisTurn = false;
            bomber.RemainingAttacksThisTurn = 1;
            return bomber;
        }

        private static BattleState CreateBattleState()
        {
            var deck = Enumerable.Repeat(StealthBomberRules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
