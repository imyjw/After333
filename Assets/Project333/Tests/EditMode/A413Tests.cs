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
    public sealed class A413Tests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/A-413.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void A413_MatchesConfirmedMetadataAndBoardAssets()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));
            var record = database.Cards.Single(c => c.Id == A413Rules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("A-413"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Power, Is.EqualTo(5));
            Assert.That(record.Attack, Is.EqualTo(10));
            Assert.That(record.Health, Is.EqualTo(10));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.HitsPerAttack, Is.EqualTo(3));
            Assert.That(record.SciencePowerUpkeep, Is.EqualTo(1));
            Assert.That(record.SpecialEffectText, Is.EqualTo("3연타\n전력 소모:1"));
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Robot }));

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(A413Rules.CardId));
            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            Assert.That(serialized.FindProperty("_hitsPerAttack").intValue, Is.EqualTo(3));
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "BeAttacked", "Death", "Idle" }));
            Assert.That(controller.animationClips.Single(c => c.name == "Attack").length,
                Is.EqualTo(A413PresentationAssets.AttackClipDuration).Within(.01f),
                "5 frames at 12 fps: the bullet burst and RifleBurst.wav follow the muzzle flashes on frames 1-3.");
            Assert.That(controller.animationClips.Single(c => c.name == "Death").length, Is.EqualTo(6f / 12f).Within(.01f));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == A413Rules.CardId), Is.EqualTo(1));
            Assert.That(A413PresentationAssets.CardId, Is.EqualTo(A413Rules.CardId));
        }

        // User 2026-12-01: Lv.1 HP +3, Lv.2 HP +3, Lv.3 ATK +1 (max level 3).
        [TestCase(0, 0, 0)]
        // User 2026-12-11: Lv.1 HP +1, Lv.2 ATK +1/HP +2, Lv.3 ATK +1/HP +3 (summed).
        [TestCase(1, 0, 1)]
        [TestCase(2, 1, 3)]
        [TestCase(3, 2, 6)]
        public void A413_UpgradeGivesHpThenOneAttackAtLevelThree(int level, int attackBonus, int hpBonus)
        {
            var bonus = CardLevelStatRules.CalculateBonus(A413Rules.CardId, level);
            Assert.That(bonus.AttackBonus, Is.EqualTo(attackBonus));
            Assert.That(bonus.HpBonus, Is.EqualTo(hpBonus));
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            Assert.That(CardUpgradeRules.IsCardUpgradeable(provider.GetRequired(A413Rules.CardId)), Is.True);
        }

        [Test]
        public void A413_OrdinaryAttackHitsThreeTimes()
        {
            var deck = Enumerable.Repeat(A413Rules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            state.Player.Resources.Add(new ResourceSet(0, 0, 10, 0));
            state.Player.Hand.Add(A413Rules.CardId);
            var dog = new PlayCardService(provider).PlayUnitCard(state, PlayerId.Player, A413Rules.CardId, new TileCoord(2, 0));
            dog.HasSummoningSickness = false;
            dog.WasSummonedThisTurn = false;
            dog.RemainingAttacksThisTurn = 1;
            Assert.That(dog.HitsPerAttack, Is.EqualTo(3));

            var target = new UnitState("enemy-golem", "Golem", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 0, 300, true, false, 0, races: new UnitRace[0]);
            state.AIBoard.Place(new TileCoord(1, 0), target);

            new AttackService().Attack(state, PlayerId.Player, new TileCoord(2, 0), new TileCoord(1, 0));

            Assert.That(target.CurrentHp, Is.EqualTo(300 - 3 * 10));
        }
    }
}
