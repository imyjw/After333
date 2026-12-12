using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // 플라잉 아이즈 (user-confirmed 2026-12-02).
    public sealed class FlyingEyesTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/FlyingEyes.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string UnitFolderPath = "Assets/Unit/FlyingEyes";

        [Test]
        public void Data_MatchesTheConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join(Environment.NewLine, validation.Errors));

            var record = database.Cards.Single(c => c.Id == FlyingEyesRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("플라잉 아이즈"));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.EffectText, Is.EqualTo("내 턴 시작 시 카드 2장 드로우"));
            Assert.That(record.SpecialEffectText, Is.EqualTo("비행"));

            var unit = database.CreateProvider().GetRequired(FlyingEyesRules.CardId) as UnitCardDefinition;
            Assert.That(unit, Is.Not.Null);
            Assert.That(unit.Cost.Gold, Is.EqualTo(4));
            Assert.That(unit.Cost.Mana + unit.Cost.Qi + unit.Cost.Power, Is.Zero);
            Assert.That(unit.Attack, Is.EqualTo(35));
            Assert.That(unit.Health, Is.EqualTo(35));
            Assert.That(unit.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(unit.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(unit.PhysicalDefense, Is.Zero);
            Assert.That(unit.MagicDefense, Is.Zero);
            Assert.That(unit.CanMove, Is.True);
            Assert.That(unit.HasFlying, Is.True);
            Assert.That(unit.Races, Is.Empty, "User 2026-12-02: no race.");

            // Standard upgrade (user 2026-12-11): ATK/HP +1/+2/+3, summed.
            Assert.That(CardUpgradeRules.IsCardUpgradeable(unit), Is.True);
            Assert.That(CardLevelStatRules.CalculateBonus(FlyingEyesRules.CardId, 1).HpBonus, Is.EqualTo(1));
            Assert.That(CardLevelStatRules.CalculateBonus(FlyingEyesRules.CardId, 1).AttackBonus, Is.EqualTo(1));
            Assert.That(CardLevelStatRules.CalculateBonus(FlyingEyesRules.CardId, 2).HpBonus, Is.EqualTo(3));
            Assert.That(CardLevelStatRules.CalculateBonus(FlyingEyesRules.CardId, 2).AttackBonus, Is.EqualTo(3));
            Assert.That(CardLevelStatRules.CalculateBonus(FlyingEyesRules.CardId, 3).HpBonus, Is.EqualTo(6));
            Assert.That(CardLevelStatRules.CalculateBonus(FlyingEyesRules.CardId, 3).AttackBonus, Is.EqualTo(6));
        }

        [Test]
        public void NativeAssetCatalogArtworkAndFiveAnimations()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(CardAssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(FlyingEyesRules.CardId));
            Assert.That(asset.DisplayName, Is.EqualTo("플라잉 아이즈"));
            Assert.That(asset.Cost.Gold, Is.EqualTo(4));
            Assert.That(asset.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(new SerializedObject(asset).FindProperty("_hasFlying").boolValue, Is.True);
            Assert.That(asset.BoardSprite, Is.Not.Null);
            Assert.That(asset.BoardSprite.rect.size, Is.EqualTo(new Vector2(512f, 512f)));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog.Cards.Count(c => c != null && c.CardId == FlyingEyesRules.CardId), Is.EqualTo(1));
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/FlyingEyes"), Is.Not.Null, "CardArtwork/FlyingEyes.png should load as Sprite.");

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(UnitFolderPath + "/FlyingEyes.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(asset.BoardAnimatorController, Is.SameAs(controller));
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            Assert.That(controller.layers[0].stateMachine.defaultState.name, Is.EqualTo("Idle"));
            var frames = new[] { ("Idle", 4), ("Run", 6), ("Attack", 6), ("BeAttacked", 2), ("Death", 7) };
            foreach (var (stateName, frameCount) in frames)
            {
                Assert.That(states.ContainsKey(stateName), Is.True, $"Missing state '{stateName}'");
                var clip = states[stateName].motion as AnimationClip;
                Assert.That(clip, Is.Not.Null, $"Missing clip for '{stateName}'");
                Assert.That(clip.isLooping, Is.EqualTo(stateName == "Idle" || stateName == "Run"), $"Loop mismatch for '{stateName}'");
                var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).Single();
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                Assert.That(keys.Length, Is.EqualTo(frameCount), stateName);
                Assert.That(keys.All(k => k.value is Sprite sprite && sprite.rect.width == 512f && sprite.rect.height == 512f), Is.True, stateName);
            }
        }

        [Test]
        public void TurnStart_FlyingEyesDrawsTwoExtraCardsUnlessSuppressedOrSealbound()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var battle = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            battle.SetPhase(PhaseType.TurnStart);
            var eye = new UnitState("p-eye-1", FlyingEyesRules.CardId, PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 30, 30, true, false, 0);
            battle.PlayerBoard.Place(eye.Position, eye);
            var enemyEye = new UnitState("a-eye-1", FlyingEyesRules.CardId, PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 30, 30, true, false, 0);
            battle.AIBoard.Place(enemyEye.Position, enemyEye);
            var turnStart = new TurnStartService();

            var before = battle.Player.Hand.Count;
            var enemyBefore = battle.AI.Hand.Count;
            turnStart.ResolveTurnStart(battle);
            Assert.That(battle.Player.Hand.Count, Is.EqualTo(before + 3), "Base draw 1 + 플라잉 아이즈 2.");
            Assert.That(battle.AI.Hand.Count, Is.EqualTo(enemyBefore), "The opponent's 플라잉 아이즈 only triggers on its owner's turn.");

            eye.EnterSealbound(2);
            battle.RestoreRuntimeState(battle.TurnNumber + 1, PlayerId.Player, PhaseType.TurnStart);
            before = battle.Player.Hand.Count;
            turnStart.ResolveTurnStart(battle);
            Assert.That(battle.Player.Hand.Count, Is.EqualTo(before + 1), "Sealbound suppresses the draw.");

            var eye2 = new UnitState("p-eye-2", FlyingEyesRules.CardId, PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 30, 30, true, false, 0);
            battle.PlayerBoard.Place(eye2.Position, eye2);
            eye2.ApplyErasure();
            battle.RestoreRuntimeState(battle.TurnNumber + 1, PlayerId.Player, PhaseType.TurnStart);
            before = battle.Player.Hand.Count;
            turnStart.ResolveTurnStart(battle);
            Assert.That(battle.Player.Hand.Count, Is.EqualTo(before + 1), "Erasure suppresses the draw.");
        }
    }
}
