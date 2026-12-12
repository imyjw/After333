using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class TankTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Tank.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void Tank_MatchesConfirmedMetadataUpgradeAndBoardAssets()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));
            var record = database.Cards.Single(c => c.Id == TankRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("탱크"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Power, Is.EqualTo(8));
            Assert.That(record.Attack, Is.EqualTo(60));
            Assert.That(record.Health, Is.EqualTo(60));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.PhysicalDefense, Is.EqualTo(10));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.HitsPerAttack, Is.EqualTo(1));
            Assert.That(record.SciencePowerUpkeep, Is.EqualTo(2));
            Assert.That(record.SpecialEffectText, Is.EqualTo("전력 소모:2"));
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Robot }));

            var definition = database.CreateProvider().GetRequired(TankRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(TankRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6), "Lv.3 ATK +6 (1+2+3, user 2026-12-11)");
            Assert.That(lv3.HpBonus, Is.EqualTo(6), "Lv.3 HP +6 (1+2+3)");

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(TankRules.CardId));
            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            Assert.That(serialized.FindProperty("_physicalDefense").intValue, Is.EqualTo(10));
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "BeAttacked", "Death", "Idle" }));
            Assert.That(controller.animationClips.Single(c => c.name == "Attack").length, Is.EqualTo(5f / 12f).Within(.01f),
                "The shell leaves the muzzle on Attack frame 1 of 5 at 12 fps.");
            Assert.That(controller.animationClips.Single(c => c.name == "Death").length, Is.EqualTo(8f / 12f).Within(.01f),
                "User-edited Death sheet has 8 frames.");

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == TankRules.CardId), Is.EqualTo(1));
            Assert.That(TankPresentationAssets.CardId, Is.EqualTo(TankRules.CardId));
        }
    }
}
