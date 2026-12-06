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
    public sealed class A113CardAndVfxTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/A-113.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string ControllerPath = "Assets/Unit/A-113/A-113.controller";

        [Test]
        public void A113_JsonAndUpgradeRules_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == "A-113");
            var provider = database.CreateProvider();
            var unit = (UnitCardDefinition)provider.GetRequired("A-113");

            Assert.That(unit.DisplayName, Is.EqualTo("A-113"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(unit.Cost.Power, Is.EqualTo(5));
            Assert.That(unit.Cost.Mana + unit.Cost.Qi + unit.Cost.Gold, Is.EqualTo(0));
            Assert.That(unit.Attack, Is.EqualTo(40));
            Assert.That(unit.Health, Is.EqualTo(30));
            Assert.That(unit.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(unit.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(unit.PhysicalDefense, Is.EqualTo(0));
            Assert.That(unit.MagicDefense, Is.EqualTo(0));
            Assert.That(unit.CanMove, Is.True);
            Assert.That(unit.HasPiercing, Is.True);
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
                var bonus = CardLevelStatRules.CalculateBonus("A-113", lv);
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

            Assert.That(unit.Attack + prevAtk, Is.EqualTo(43));
            Assert.That(unit.Health + prevHp, Is.EqualTo(36));
        }

        [Test]
        public void A113_NativeCardAssetControllerAndFlamethrowerVfx_AreRegisteredAndComplete()
        {
            var cardAsset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(CardAssetPath);
            Assert.That(cardAsset, Is.Not.Null);
            Assert.That(cardAsset.CardId, Is.EqualTo("A-113"));
            Assert.That(((UnitCardDefinition)cardAsset.ToDefinition()).HasPiercing, Is.True);
            Assert.That(cardAsset.BoardSprite, Is.Not.Null);
            Assert.That(cardAsset.BoardAnimatorController, Is.Not.Null);

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == "A-113"), Is.True);

            var cardArt = Resources.Load<Sprite>("Project333/CardArtwork/A-113");
            Assert.That(cardArt, Is.Not.Null);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null);
            Assert.That(cardAsset.BoardAnimatorController, Is.SameAs(controller));
            var states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
            Assert.That(states, Is.EquivalentTo(new[] { "Idle", "Run", "Attack", "BeAttacked", "Death" }));

            var singleTex = Resources.Load<Texture2D>(A113FlamethrowerVfx.SingleSheetResourcePath);
            Assert.That(singleTex, Is.Not.Null);
            Assert.That(singleTex.width, Is.EqualTo(3072));
            Assert.That(singleTex.height, Is.EqualTo(192));
            Assert.That(A113FlamethrowerVfx.SingleFrames, Is.Not.Null);
            Assert.That(A113FlamethrowerVfx.SingleFrames.Length, Is.EqualTo(A113FlamethrowerVfx.FrameCount));

            var pierceTex = Resources.Load<Texture2D>(A113FlamethrowerVfx.PierceSheetResourcePath);
            Assert.That(pierceTex, Is.Not.Null);
            Assert.That(pierceTex.width, Is.EqualTo(5376));
            Assert.That(pierceTex.height, Is.EqualTo(224));
            Assert.That(A113FlamethrowerVfx.PierceFrames, Is.Not.Null);
            Assert.That(A113FlamethrowerVfx.PierceFrames.Length, Is.EqualTo(A113FlamethrowerVfx.FrameCount));
        }

        [Test]
        public void A113FlamethrowerVfx_SelectsPierceOnlyWhenFrontAndRearBothExist()
        {
            var frontGo = new GameObject("FrontTile");
            var rearGo = new GameObject("RearTile");
            try
            {
                var front = frontGo.AddComponent<TileTextView>();
                var rear = rearGo.AddComponent<TileTextView>();
                var runtimeField = typeof(TileTextView).GetField("_lastVisualRuntimeId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.That(runtimeField, Is.Not.Null);

                runtimeField.SetValue(front, "front-1");
                runtimeField.SetValue(rear, "rear-1");
                Assert.That(A113FlamethrowerVfx.ShouldUsePierceStream(front, rear, 0, canPierce: true), Is.True);
                Assert.That(A113FlamethrowerVfx.ShouldUsePierceStream(front, rear, 0, canPierce: false), Is.False);
                Assert.That(A113FlamethrowerVfx.ShouldUsePierceStream(front, rear, 1, canPierce: true), Is.False);

                runtimeField.SetValue(rear, null);
                Assert.That(A113FlamethrowerVfx.ShouldUsePierceStream(front, rear, 0, canPierce: true), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(frontGo);
                Object.DestroyImmediate(rearGo);
            }
        }
    }
}
