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
    public sealed class SalamanderTests
    {
        private const string CardId = "Salamander";
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Salamander.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void Salamander_MatchesConfirmedMetadataUpgradeBoardAssetsAndFireVfx()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == CardId);
            Assert.That(record.DisplayName, Is.EqualTo("샐러맨더"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Mana, Is.EqualTo(3));
            Assert.That(record.Cost.Qi + record.Cost.Power + record.Cost.Gold, Is.Zero);
            Assert.That(record.Attack, Is.EqualTo(30));
            Assert.That(record.Health, Is.EqualTo(30));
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
            Assert.That(native.Attack, Is.EqualTo(30));
            Assert.That(native.Health, Is.EqualTo(30));
            Assert.That(native.PhysicalDefense, Is.EqualTo(0));
            Assert.That(native.MagicDefense, Is.EqualTo(0));
            Assert.That(native.Races, Is.EqualTo(new[] { UnitRace.Beast }));

            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "Death", "Idle", "Run" }));
            Assert.That(controller.animationClips.Single(c => c.name == "Idle").length, Is.EqualTo(4f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Run").length, Is.EqualTo(6f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Attack").length, Is.EqualTo(6f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Death").length, Is.EqualTo(7f / 12f).Within(.01f));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == CardId), Is.EqualTo(1));

            CardArtworkLibrary.ClearCacheForTests();
            SalamanderFireBreathVfx.ClearCacheForTests();
            try
            {
                Assert.That(CardArtworkLibrary.TryGetArtwork(CardId, out var art), Is.True);
                Assert.That(art, Is.Not.Null);

                var fireFrames = SalamanderFireBreathVfx.FireFrames;
                Assert.That(fireFrames.Count, Is.EqualTo(SalamanderFireBreathVfx.FrameCount));
                Assert.That(fireFrames.All(frame => frame != null), Is.True);
                Assert.That(SalamanderFireBreathVfx.WindupDuration, Is.EqualTo(2f / 12f).Within(0.0001f));
                Assert.That(SalamanderFireBreathVfx.BreathDuration, Is.EqualTo(5f / 12f).Within(0.0001f));
                // 2026-11-30 user art: five 512x512 frames, in order, starting with Attack.png frame 3.
                Assert.That(fireFrames.Select(frame => frame.name).ToArray(),
                    Is.EqualTo(new[] { "Fire_0", "Fire_1", "Fire_2", "Fire_3", "Fire_4" }));
                Assert.That(fireFrames.All(frame => frame.rect.width == 512f && frame.rect.height == 512f), Is.True,
                    "The 2560-wide sheet must not be downscaled by the import max size.");
            }
            finally
            {
                CardArtworkLibrary.ClearCacheForTests();
                SalamanderFireBreathVfx.ClearCacheForTests();
            }
        }

        // Bug 2026-11-30: the flame burned far beyond the target (like Piercing). The Salamander now stops
        // where the fully developed flame (Fire.png frame 3, centred at x 147 of 512) lands on the target body.
        [Test]
        public void MeleeContact_PlacesTheMainFlameOnTheTargetBody()
        {
            Assert.That(SalamanderFireBreathVfx.FlameBodyCenterFraction,
                Is.EqualTo(SalamanderFireBreathVfx.HorizontalOffsetFraction + (147f - 256f) / 512f).Within(0.0001f));
            Assert.That(SalamanderFireBreathVfx.MouthX, Is.EqualTo(355f));
            Assert.That(SalamanderFireBreathVfx.MouthYFromTop, Is.EqualTo(421f));
            Assert.That(SalamanderFireBreathVfx.ContactStandoffFraction,
                Is.EqualTo(SalamanderFireBreathVfx.FlameBodyCenterFraction - 0.1f).Within(0.0001f));
            const float cell = 200f;
            var targetBody = new Vector3(1000f, 300f, 0f);
            var ordinaryStop = new Vector3(970f, 250f, 0f); // the shared melee stop: almost on the target
            var right = SalamanderFireBreathVfx.ResolveMeleeContactPosition(ordinaryStop, targetBody, cell);
            Assert.That(right.y, Is.EqualTo(ordinaryStop.y), "The approach keeps its ground line.");
            Assert.That(right.x + cell * SalamanderFireBreathVfx.ContactStandoffFraction, Is.EqualTo(targetBody.x).Within(0.01f),
                "Stops at the standoff: flame body on the target, a little closer (user 2026-11-30).");
            Assert.That(right.x, Is.LessThan(ordinaryStop.x), "It stands further back than the ordinary melee stop.");

            var leftStop = new Vector3(1030f, 250f, 0f);
            var left = SalamanderFireBreathVfx.ResolveMeleeContactPosition(leftStop, targetBody, cell);
            Assert.That(left.x - cell * SalamanderFireBreathVfx.ContactStandoffFraction, Is.EqualTo(targetBody.x).Within(0.01f));
        }

        // 2026-11-30: the flame's start point (Fire.png x 0, y 312 from top) sits on the open mouth
        // (Attack.png x 355, y 421 from top, user-specified), for both facings.
        [Test]
        public void FlameOriginIsPlacedOnTheMouth()
        {
            foreach (var facing in new[] { 1f, -1f })
            {
                // Flame cell centre relative to the Salamander centre, in cells (as SalamanderFireBreathVfx places it).
                var flameCenterX = facing * SalamanderFireBreathVfx.HorizontalOffsetFraction;
                var flameCenterY = SalamanderFireBreathVfx.VerticalOffsetFraction;
                // The flame origin inside its (possibly mirrored) cell, relative to that cell's centre.
                var originX = flameCenterX + facing * (SalamanderFireBreathVfx.FlameOriginX - 256f) / 512f;
                var originY = flameCenterY + (256f - SalamanderFireBreathVfx.FlameOriginYFromTop) / 512f;
                // The mouth relative to the Salamander centre (mirrored with the body).
                var mouthX = facing * (SalamanderFireBreathVfx.MouthX - 256f) / 512f;
                var mouthY = (256f - SalamanderFireBreathVfx.MouthYFromTop) / 512f;
                Assert.That(originX, Is.EqualTo(mouthX).Within(0.0001f), "facing " + facing);
                Assert.That(originY, Is.EqualTo(mouthY).Within(0.0001f), "facing " + facing);
            }
        }
    }
}
