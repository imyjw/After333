using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class TrollTests
    {
        private const string CardId = "Troll";
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Troll.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void Troll_MatchesConfirmedMetadataUpgradeAndBoardAssets()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == CardId);
            Assert.That(record.DisplayName, Is.EqualTo("트롤"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Mana, Is.EqualTo(6));
            Assert.That(record.Cost.Qi + record.Cost.Power + record.Cost.Gold, Is.Zero);
            Assert.That(record.Attack, Is.EqualTo(40));
            Assert.That(record.Health, Is.EqualTo(60));
            Assert.That(record.PhysicalDefense, Is.EqualTo(10));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.EffectText, Is.Empty);
            Assert.That(record.SpecialEffectText, Is.Empty);
            Assert.That(record.Races, Is.Empty);

            var definition = database.CreateProvider().GetRequired(CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6), "Lv.3 ATK +6 (1+2+3, user 2026-12-11)");
            Assert.That(lv3.HpBonus, Is.EqualTo(6), "Lv.3 HP +6 (1+2+3)");

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(CardId));
            var native = (UnitCardDefinition)asset.ToDefinition();
            Assert.That(native.Attack, Is.EqualTo(40));
            Assert.That(native.Health, Is.EqualTo(60));
            Assert.That(native.PhysicalDefense, Is.EqualTo(10));
            Assert.That(native.MagicDefense, Is.EqualTo(0));
            Assert.That(native.Races, Is.Empty);

            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "BeAttacked", "Death", "Idle", "Run" }));
            Assert.That(controller.animationClips.Single(c => c.name == "Idle").length, Is.EqualTo(4f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Run").length, Is.EqualTo(6f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Attack").length, Is.EqualTo(6f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "BeAttacked").length, Is.EqualTo(2f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Death").length, Is.EqualTo(7f / 12f).Within(.01f));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == CardId), Is.EqualTo(1));
            CardArtworkLibrary.ClearCacheForTests();
            try
            {
                Assert.That(CardArtworkLibrary.TryGetArtwork(CardId, out var art), Is.True);
                Assert.That(art, Is.Not.Null);
            }
            finally { CardArtworkLibrary.ClearCacheForTests(); }

            // Verify HandCardTextView resets its static card-definition cache and reads Troll ATK 40 / HP 60.
            var resetCache = typeof(Project333.Runtime.Presentation.Hand.HandCardTextView)
                .GetMethod("ResetOpaqueRuntimeArtworkCache", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(resetCache, Is.Not.Null);
            resetCache.Invoke(null, null);
            var getProvider = typeof(Project333.Runtime.Presentation.Hand.HandCardTextView)
                .GetMethod("GetRuntimeCardDefinitionProvider", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var handProvider = getProvider.Invoke(null, null) as ICardDefinitionProvider;
            Assert.That(handProvider, Is.Not.Null);
            var handTroll = (UnitCardDefinition)handProvider.GetRequired(CardId);
            Assert.That(handTroll.Attack, Is.EqualTo(40));
            Assert.That(handTroll.Health, Is.EqualTo(60));
        }
    }
}
