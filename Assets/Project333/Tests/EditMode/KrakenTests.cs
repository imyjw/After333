using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Cards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // 크라켄 (user-confirmed 2026-12-01): Neutral Uncommon Beast unit, gold 4, melee Physical 40/50, no effect.
    // Board art is drawn 1.5x inside 512 cells; the split-off white slash (AttackEffect.png) plays as a separate VFX.
    public sealed class KrakenTests
    {
        private const string CardId = "Kraken";
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Kraken.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void Kraken_MatchesConfirmedMetadataUpgradeAndBoardAssets()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == CardId);
            Assert.That(record.DisplayName, Is.EqualTo("크라켄"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Gold, Is.EqualTo(4));
            Assert.That(record.Cost.Mana + record.Cost.Qi + record.Cost.Power, Is.Zero);
            Assert.That(record.Attack, Is.EqualTo(40));
            Assert.That(record.Health, Is.EqualTo(50));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.EffectText, Is.Empty);
            Assert.That(record.SpecialEffectText, Is.Empty);
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Beast }));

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
            Assert.That(native.Health, Is.EqualTo(50));
            Assert.That(native.PhysicalDefense, Is.EqualTo(0));
            Assert.That(native.MagicDefense, Is.EqualTo(0));
            Assert.That(native.Races, Is.EqualTo(new[] { UnitRace.Beast }));
            Assert.That(native.DamageType, Is.EqualTo(DamageType.Physical));

            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.SupersetOf(new[] { "Attack", "Death", "Idle", "Run" }));
            Assert.That(controller.animationClips.Single(c => c.name == "Idle").length, Is.EqualTo(4f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Run").length, Is.EqualTo(6f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Attack").length, Is.EqualTo(6f / 12f).Within(.01f));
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
        }

        [Test]
        public void AttackEffectPlaysFromAttackFrameThreeAtMeasuredOffset()
        {
            var spec = KrakenPresentationAssets.AttackEffect;
            Assert.That(KrakenPresentationAssets.CardId, Is.EqualTo(CardId));
            Assert.That(SplitAttackEffectVfx.TryGetSpec(CardId, out var registered), Is.True);
            Assert.That(registered, Is.SameAs(spec));
            SplitAttackEffectVfx.ClearCacheForTests();
            try
            {
                var frames = SplitAttackEffectVfx.GetFrames(spec);
                Assert.That(frames.Count, Is.EqualTo(4));
                for (var i = 0; i < frames.Count; i++)
                {
                    Assert.That(frames[i].name, Is.EqualTo("AttackEffect_" + i));
                    Assert.That(frames[i].rect.size, Is.EqualTo(new Vector2(512f, 512f)));
                }
            }
            finally { SplitAttackEffectVfx.ClearCacheForTests(); }

            Assert.That(spec.WindupDuration, Is.EqualTo(2f / 12f).Within(0.0001f));
            Assert.That(spec.WindupDuration + spec.EffectDuration, Is.EqualTo(0.5f).Within(0.0001f),
                "The slash ends with Kraken's 6-frame Attack clip.");
            // Measured from BeforeAttack.png scaled 1.5x: 68 px forward, 16 px up.
            Assert.That(spec.GetCenterOffsetFraction(1f), Is.EqualTo(new Vector2(68f / 512f, 16f / 512f)));
            Assert.That(spec.GetCenterOffsetFraction(-1f), Is.EqualTo(new Vector2(-68f / 512f, 16f / 512f)));
        }
    }
}
