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
    public sealed class OrcWarchiefTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/OrcWarchief.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void OrcWarchief_MatchesConfirmedMetadataUpgradeAssetsAndWhiteSlashVfx()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == OrcWarchiefRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("오크 대족장"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Unique));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Mana, Is.EqualTo(8));
            Assert.That(record.Cost.Qi + record.Cost.Power + record.Cost.Gold, Is.Zero);
            Assert.That(record.Attack, Is.EqualTo(60));
            Assert.That(record.Health, Is.EqualTo(70));
            Assert.That(record.PhysicalDefense, Is.EqualTo(10));
            Assert.That(record.MagicDefense, Is.EqualTo(10));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.HasEndure, Is.True);
            Assert.That(record.EffectText, Is.EqualTo(OrcWarchiefRules.EffectText));
            Assert.That(record.SpecialEffectText, Is.EqualTo("불굴"));
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Orc }));

            var definition = database.CreateProvider().GetRequired(OrcWarchiefRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(OrcWarchiefRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6), "Lv.3 ATK +6 (1+2+3, user 2026-12-11)");
            Assert.That(lv3.HpBonus, Is.EqualTo(6), "Lv.3 HP +6 (1+2+3)");

            Assert.That(SangunClawSlashVfx.UsesWhiteDiagonalSlashVfx(OrcWarchiefRules.CardId), Is.True);

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(OrcWarchiefRules.CardId));
            var native = (UnitCardDefinition)asset.ToDefinition();
            Assert.That(native.Attack, Is.EqualTo(60));
            Assert.That(native.Health, Is.EqualTo(70));
            Assert.That(native.PhysicalDefense, Is.EqualTo(10));
            Assert.That(native.MagicDefense, Is.EqualTo(10));
            Assert.That(native.HasEndure, Is.True);
            Assert.That(native.Races, Is.EqualTo(new[] { UnitRace.Orc }));

            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "BeAttacked", "Death", "Idle", "Run" }));
            Assert.That(controller.animationClips.Single(c => c.name == "Idle").length, Is.EqualTo(2f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Run").length, Is.EqualTo(4f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Attack").length, Is.EqualTo(4f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "BeAttacked").length, Is.EqualTo(2f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Death").length, Is.EqualTo(5f / 12f).Within(.01f));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == OrcWarchiefRules.CardId), Is.EqualTo(1));
            CardArtworkLibrary.ClearCacheForTests();
            try
            {
                Assert.That(CardArtworkLibrary.TryGetArtwork(OrcWarchiefRules.CardId, out var art), Is.True);
                Assert.That(art, Is.Not.Null);
            }
            finally { CardArtworkLibrary.ClearCacheForTests(); }
        }

        [Test]
        public void OrcWarchiefAura_BuffsSelfAndAlliedOrcsStacksAndClearsOnErasureOrRemoval()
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

            Assert.That(orcWarrior.Attack, Is.EqualTo(20));

            state.Player.Hand.Add(OrcWarchiefRules.CardId);
            var warchief1 = play.PlayUnitCard(state, PlayerId.Player, OrcWarchiefRules.CardId, new TileCoord(2, 0));

            Assert.That(warchief1.Attack, Is.EqualTo(90), "Self base 60 + own aura 30");
            Assert.That(warchief1.MaxHp, Is.EqualTo(70));
            Assert.That(orcWarrior.Attack, Is.EqualTo(50), "Allied Orc base 20 + aura 30");
            Assert.That(goblin.Attack, Is.EqualTo(20), "Non-Orc allied unit unaffected");
            Assert.That(enemyOrc.Attack, Is.EqualTo(20), "Enemy Orc unaffected");

            state.Player.Hand.Add(OrcWarchiefRules.CardId);
            var warchief2 = play.PlayUnitCard(state, PlayerId.Player, OrcWarchiefRules.CardId, new TileCoord(3, 0));
            Assert.That(warchief1.Attack, Is.EqualTo(120), "Two Warchiefs stack (+60)");
            Assert.That(warchief2.Attack, Is.EqualTo(120));
            Assert.That(orcWarrior.Attack, Is.EqualTo(80));

            // Endure survives first lethal hit at 1 HP
            DamageResolutionRules.ApplyEffectDamage(warchief1, 200, DamageType.Fixed);
            Assert.That(warchief1.IsAlive, Is.True);
            Assert.That(warchief1.CurrentHp, Is.EqualTo(1));

            // Erasure suppresses warchief2's aura
            new ErasureService().Apply(state, warchief2);
            Assert.That(orcWarrior.Attack, Is.EqualTo(50), "Only warchief1's aura remains");
            Assert.That(warchief1.Attack, Is.EqualTo(90));
            Assert.That(warchief2.Attack, Is.EqualTo(60), "Erased warchief2 loses existing auras");

            // Second lethal hit kills warchief1 (Endure already spent) and clears remaining aura
            DamageResolutionRules.ApplyEffectDamage(warchief1, 10, DamageType.Fixed);
            Assert.That(warchief1.IsAlive, Is.False);
            state.PlayerBoard.Remove(warchief1.Position);
            Assert.That(orcWarrior.Attack, Is.EqualTo(20));
        }
    }
}
