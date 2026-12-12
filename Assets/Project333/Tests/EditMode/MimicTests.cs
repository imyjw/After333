using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class MimicTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Mimic.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void Mimic_MatchesConfirmedMetadataUpgradeAndBoardAssets()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == MimicRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("미믹"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Mana, Is.EqualTo(1));
            Assert.That(record.Cost.Qi + record.Cost.Power + record.Cost.Gold, Is.Zero);
            Assert.That(record.Attack, Is.EqualTo(30));
            Assert.That(record.Health, Is.EqualTo(30));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.EffectText, Is.EqualTo(MimicRules.EffectText));
            Assert.That(record.SpecialEffectText, Is.Empty);
            Assert.That(record.Races, Is.Empty);

            var definition = database.CreateProvider().GetRequired(MimicRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(MimicRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6), "Lv.3 ATK +6 (1+2+3, user 2026-12-11)");
            Assert.That(lv3.HpBonus, Is.EqualTo(6), "Lv.3 HP +6 (1+2+3)");

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(MimicRules.CardId));
            var native = (UnitCardDefinition)asset.ToDefinition();
            Assert.That(native.Attack, Is.EqualTo(30));
            Assert.That(native.Health, Is.EqualTo(30));
            Assert.That(native.PhysicalDefense, Is.EqualTo(0));
            Assert.That(native.MagicDefense, Is.EqualTo(0));
            Assert.That(native.Races, Is.Empty);

            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "BeAttacked", "Death", "Idle", "Run", "Summon" }));
            Assert.That(controller.animationClips.Single(c => c.name == "Idle").length, Is.EqualTo(4f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Run").length, Is.EqualTo(6f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Attack").length, Is.EqualTo(6f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "BeAttacked").length, Is.EqualTo(2f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Death").length, Is.EqualTo(7f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Summon").length, Is.EqualTo(6f / 12f).Within(.01f));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == MimicRules.CardId), Is.EqualTo(1));
            CardArtworkLibrary.ClearCacheForTests();
            try
            {
                Assert.That(CardArtworkLibrary.TryGetArtwork(MimicRules.CardId, out var art), Is.True);
                Assert.That(art, Is.Not.Null);
            }
            finally { CardArtworkLibrary.ClearCacheForTests(); }
        }

        [Test]
        public void Mimic_GrantsOpponentOneGoldOnDestructionAndNotWhenErased()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.SetPhase(PhaseType.Main);
            state.Player.Resources.Add(new ResourceSet(10, 0, 0, 0));

            var play = new PlayCardService(provider);
            var opponentGoldBefore = state.AI.Resources.Gold;

            // 1. Defeated by lethal damage -> opponent gains +1 gold
            state.Player.Hand.Add(MimicRules.CardId);
            var mimic1 = play.PlayUnitCard(state, PlayerId.Player, MimicRules.CardId, new TileCoord(0, 0));
            DamageResolutionRules.ApplyEffectDamage(mimic1, 30, DamageType.Physical);
            OccupantDestructionService.ResolveDefeatedOccupants(state);

            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(0, 0)), Is.Null);
            Assert.That(state.AI.Resources.Gold, Is.EqualTo(opponentGoldBefore + 1));
            Assert.That(state.ResourceChangeEvents.Any(e => e.OwnerId == PlayerId.AI && e.SourceCardId == MimicRules.CardId && e.Gained.Gold == 1), Is.True);

            // 2. Direct destruction -> opponent gains another +1 gold
            state.Player.Hand.Add(MimicRules.CardId);
            var mimic2 = play.PlayUnitCard(state, PlayerId.Player, MimicRules.CardId, new TileCoord(1, 0));
            OccupantDestructionService.DestroyOccupant(state, PlayerId.Player, mimic2);
            Assert.That(state.AI.Resources.Gold, Is.EqualTo(opponentGoldBefore + 2));

            // 3. Erased Mimic -> suppressed, opponent does NOT gain gold
            state.Player.Hand.Add(MimicRules.CardId);
            var mimic3 = play.PlayUnitCard(state, PlayerId.Player, MimicRules.CardId, new TileCoord(2, 0));
            new ErasureService().Apply(state, mimic3);
            OccupantDestructionService.DestroyOccupant(state, PlayerId.Player, mimic3);
            Assert.That(state.AI.Resources.Gold, Is.EqualTo(opponentGoldBefore + 2));
        }
    }
}
