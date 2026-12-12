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
using Project333.Runtime.Presentation.Cards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class OrcShamanTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/OrcShaman.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void OrcShaman_MatchesConfirmedMetadataUpgradeAndBoardAssets()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == OrcShamanRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("오크 주술사"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Mana, Is.EqualTo(4));
            Assert.That(record.Cost.Qi + record.Cost.Power + record.Cost.Gold, Is.Zero);
            Assert.That(record.Attack, Is.EqualTo(20));
            Assert.That(record.Health, Is.EqualTo(20));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(10));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.EffectText, Is.EqualTo(OrcShamanRules.EffectText));
            Assert.That(record.SpecialEffectText, Is.Empty);
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Orc }));

            var definition = database.CreateProvider().GetRequired(OrcShamanRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(OrcShamanRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6), "Lv.3 ATK +6 (1+2+3, user 2026-12-11)");
            Assert.That(lv3.HpBonus, Is.EqualTo(6), "Lv.3 HP +6 (1+2+3)");

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(OrcShamanRules.CardId));
            var native = (UnitCardDefinition)asset.ToDefinition();
            Assert.That(native.Attack, Is.EqualTo(20));
            Assert.That(native.Health, Is.EqualTo(20));
            Assert.That(native.PhysicalDefense, Is.EqualTo(0));
            Assert.That(native.MagicDefense, Is.EqualTo(10));
            Assert.That(native.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(native.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(native.Races, Is.EqualTo(new[] { UnitRace.Orc }));

            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "BeAttacked", "Death", "Idle" }));
            Assert.That(controller.animationClips.Single(c => c.name == "Idle").length, Is.EqualTo(2f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Attack").length, Is.EqualTo(3f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "BeAttacked").length, Is.EqualTo(2f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Death").length, Is.EqualTo(5f / 12f).Within(.01f));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == OrcShamanRules.CardId), Is.EqualTo(1));
            CardArtworkLibrary.ClearCacheForTests();
            try
            {
                Assert.That(CardArtworkLibrary.TryGetArtwork(OrcShamanRules.CardId, out var art), Is.True);
                Assert.That(art, Is.Not.Null);
            }
            finally { CardArtworkLibrary.ClearCacheForTests(); }
        }

        [Test]
        public void OrcShamanAura_BuffsSelfAndAlliedOrcHpStacksAndClearsOnErasureOrRemoval()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.SetPhase(PhaseType.Main);
            state.Player.Resources.Add(new ResourceSet(30, 0, 0, 0));
            state.AI.Resources.Add(new ResourceSet(30, 0, 0, 0));

            var play = new PlayCardService(provider);
            state.Player.Hand.Add("OrcWarrior");
            var orcWarrior = play.PlayUnitCard(state, PlayerId.Player, "OrcWarrior", new TileCoord(0, 0));
            state.Player.Hand.Add("Goblin");
            var goblin = play.PlayUnitCard(state, PlayerId.Player, "Goblin", new TileCoord(1, 0));
            state.SetActivePlayer(PlayerId.AI);
            state.AI.Hand.Add("OrcWarrior");
            var enemyOrc = play.PlayUnitCard(state, PlayerId.AI, "OrcWarrior", new TileCoord(0, 0));
            state.SetActivePlayer(PlayerId.Player);

            Assert.That(orcWarrior.MaxHp, Is.EqualTo(40));
            Assert.That(orcWarrior.CurrentHp, Is.EqualTo(40));

            state.Player.Hand.Add(OrcShamanRules.CardId);
            var shaman1 = play.PlayUnitCard(state, PlayerId.Player, OrcShamanRules.CardId, new TileCoord(0, 1));

            Assert.That(shaman1.Attack, Is.EqualTo(20), "HP-only aura does not increase ATK");
            Assert.That(shaman1.MaxHp, Is.EqualTo(30), "Self base 20 + own aura 10");
            Assert.That(shaman1.CurrentHp, Is.EqualTo(30));
            Assert.That(orcWarrior.MaxHp, Is.EqualTo(50), "Allied Orc base 40 + aura 10");
            Assert.That(orcWarrior.CurrentHp, Is.EqualTo(50));
            Assert.That(goblin.MaxHp, Is.EqualTo(20), "Non-Orc allied unit unaffected");
            Assert.That(enemyOrc.MaxHp, Is.EqualTo(40), "Enemy Orc unaffected");

            state.Player.Hand.Add(OrcShamanRules.CardId);
            var shaman2 = play.PlayUnitCard(state, PlayerId.Player, OrcShamanRules.CardId, new TileCoord(1, 1));
            Assert.That(shaman1.MaxHp, Is.EqualTo(40), "Two Shamans stack (+20)");
            Assert.That(shaman2.MaxHp, Is.EqualTo(40));
            Assert.That(orcWarrior.MaxHp, Is.EqualTo(60));
            Assert.That(orcWarrior.CurrentHp, Is.EqualTo(60));

            // Erasure suppresses shaman2's aura
            new ErasureService().Apply(state, shaman2);
            Assert.That(orcWarrior.MaxHp, Is.EqualTo(50), "Only shaman1's aura remains");
            Assert.That(orcWarrior.CurrentHp, Is.EqualTo(50));
            Assert.That(shaman1.MaxHp, Is.EqualTo(30));
            Assert.That(shaman2.MaxHp, Is.EqualTo(20), "Erased shaman2 loses existing auras");

            // Removing shaman1 clears remaining aura
            state.PlayerBoard.Remove(shaman1.Position);
            Assert.That(orcWarrior.MaxHp, Is.EqualTo(40));
            Assert.That(orcWarrior.CurrentHp, Is.EqualTo(40));
        }

        [Test]
        public void OrcShamanAttackVfx_LoadsStaffAuraDarkOrbAndDarkBurstSheets()
        {
            Assert.That(OrcShamanPresentationAssets.CardId, Is.EqualTo(OrcShamanRules.CardId));
            var aura = OrcShamanPresentationAssets.AuraFrames;
            var orb = OrcShamanPresentationAssets.OrbFrames;
            var burst = OrcShamanPresentationAssets.BurstFrames;
            Assert.That(aura.Count, Is.EqualTo(OrcShamanPresentationAssets.AuraFrameCount));
            Assert.That(orb.Count, Is.EqualTo(OrcShamanPresentationAssets.OrbFrameCount));
            Assert.That(burst.Count, Is.EqualTo(OrcShamanPresentationAssets.BurstFrameCount));
            Assert.That(aura.All(s => s != null), Is.True);
            Assert.That(orb.All(s => s != null), Is.True);
            Assert.That(burst.All(s => s != null), Is.True);
            Assert.That(OrcShamanPresentationAssets.GetContactDelay(2f), Is.GreaterThan(OrcShamanPresentationAssets.LaunchDelay));
            Assert.That(OrcShamanPresentationAssets.MaxTotalDuration, Is.GreaterThan(OrcShamanPresentationAssets.LaunchDelay));
        }
    }
}
