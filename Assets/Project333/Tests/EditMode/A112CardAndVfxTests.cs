using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class A112CardAndVfxTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/A-112.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string ControllerPath = "Assets/Unit/A-112/A-112.controller";

        [Test]
        public void A112_JsonAndUpgradeRules_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == "A-112");
            var provider = database.CreateProvider();
            var unit = (UnitCardDefinition)provider.GetRequired("A-112");

            Assert.That(unit.DisplayName, Is.EqualTo("A-112"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(unit.Cost.Power, Is.EqualTo(4));
            Assert.That(unit.Cost.Mana + unit.Cost.Qi + unit.Cost.Gold, Is.EqualTo(0));
            Assert.That(unit.Attack, Is.EqualTo(60));
            Assert.That(unit.Health, Is.EqualTo(30));
            Assert.That(unit.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(unit.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(unit.PhysicalDefense, Is.EqualTo(0));
            Assert.That(unit.MagicDefense, Is.EqualTo(0));
            Assert.That(unit.CanMove, Is.True);
            Assert.That(unit.IsScience, Is.True);
            Assert.That(unit.SciencePowerUpkeep, Is.EqualTo(1));
            Assert.That(unit.Races, Is.EqualTo(new[] { UnitRace.Robot }));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(unit), Is.True);

            var expectedAtkLevels = new[] { 3 }; // User 2026-12-01 standard: Lv.1/2 HP +3, Lv.3 ATK +3.
            var prevAtk = 0;
            var prevHp = 0;
            for (var lv = 1; lv <= CardUpgradeRules.MaxLevel; lv++)
            {
                var bonus = CardLevelStatRules.CalculateBonus("A-112", lv);
                var dAtk = bonus.AttackBonus - prevAtk;
                var dHp = bonus.HpBonus - prevHp;
                if (expectedAtkLevels.Contains(lv))
                {
                    Assert.That(dAtk, Is.EqualTo(3), $"Lv.{lv} ATK delta");
                    Assert.That(dHp, Is.EqualTo(0), $"Lv.{lv} HP delta");
                }
                else
                {
                    Assert.That(dAtk, Is.EqualTo(0), $"Lv.{lv} ATK delta");
                    Assert.That(dHp, Is.EqualTo(3), $"Lv.{lv} HP delta");
                }

                prevAtk = bonus.AttackBonus;
                prevHp = bonus.HpBonus;
            }

            Assert.That(unit.Attack + prevAtk, Is.EqualTo(63));
            Assert.That(unit.Health + prevHp, Is.EqualTo(36));
        }

        [Test]
        public void A112_NativeCardAssetControllerAndBeamSlashVfx_AreRegisteredAndComplete()
        {
            var cardAsset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(CardAssetPath);
            Assert.That(cardAsset, Is.Not.Null);
            Assert.That(cardAsset.CardId, Is.EqualTo("A-112"));
            Assert.That(cardAsset.BoardSprite, Is.Not.Null);
            Assert.That(cardAsset.BoardAnimatorController, Is.Not.Null);

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == "A-112"), Is.True);

            var cardArt = Resources.Load<Sprite>("Project333/CardArtwork/A-112");
            Assert.That(cardArt, Is.Not.Null);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null);
            var states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
            Assert.That(states, Is.EquivalentTo(new[] { "Idle", "Run", "Attack", "BeAttacked", "Death" }));

            var slashFrames = SangunClawSlashVfx.GetFrames(SangunClawSlashVfx.A112BeamSlashSheetResourcePath);
            Assert.That(slashFrames, Is.Not.Null);
            Assert.That(slashFrames.Count, Is.EqualTo(SangunClawSlashVfx.FrameCount));
            Assert.That(SangunClawSlashVfx.A112BeamSlashBaseSize, Is.GreaterThan(0f));
        }
    }
}
