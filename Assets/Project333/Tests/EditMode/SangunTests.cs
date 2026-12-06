using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class SangunTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Sangun.asset";

        [Test]
        public void Sangun_MatchesConfirmedMetadataUpgradeAndArtwork()
        {
            var jsonDatabase = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var record = jsonDatabase.Cards.Single(c => c.Id == SangunRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("영물:산군"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Qi, Is.EqualTo(4));
            Assert.That(record.Attack, Is.EqualTo(30));
            Assert.That(record.Health, Is.EqualTo(30));
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Beast }));

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(SangunRules.CardId));
            Assert.That(asset.BoardSprite, Is.Not.Null);
            Assert.That(asset.BoardAnimatorController, Is.Not.Null);

            var clawSheet = Resources.Load<Texture2D>(SangunClawSlashVfx.SheetResourcePath);
            Assert.That(clawSheet, Is.Not.Null);
            var clawFrames = SangunClawSlashVfx.ImpactFrames;
            Assert.That(clawFrames, Is.Not.Null);
            Assert.That(clawFrames.Count, Is.EqualTo(SangunClawSlashVfx.FrameCount));

            var werewolfClawSheet = Resources.Load<Texture2D>(SangunClawSlashVfx.WerewolfSheetResourcePath);
            Assert.That(werewolfClawSheet, Is.Not.Null);
            var werewolfClawFrames = SangunClawSlashVfx.GetFrames(SangunClawSlashVfx.WerewolfSheetResourcePath);
            Assert.That(werewolfClawFrames, Is.Not.Null);
            Assert.That(werewolfClawFrames.Count, Is.EqualTo(SangunClawSlashVfx.FrameCount));

            var whiteSlashSheet = Resources.Load<Texture2D>(SangunClawSlashVfx.WhiteDiagonalSlashSheetResourcePath);
            Assert.That(whiteSlashSheet, Is.Not.Null);
            var whiteSlashFrames = SangunClawSlashVfx.GetFrames(SangunClawSlashVfx.WhiteDiagonalSlashSheetResourcePath);
            Assert.That(whiteSlashFrames, Is.Not.Null);
            Assert.That(whiteSlashFrames.Count, Is.EqualTo(SangunClawSlashVfx.FrameCount));

            foreach (var cardId in new[] { "Goblin", "OrcWarrior", "OrcBerserker", "OrcChieftain", "ShaolinAbbot", "GoldMiner", "GaebangBeggar", "master", "Master" })
            {
                Assert.That(SangunClawSlashVfx.UsesWhiteDiagonalSlashVfx(cardId), Is.True, cardId);
            }

            foreach (var excludedId in new[] { SangunRules.CardId, WerewolfRules.CardId, "Skeleton", "Shaolin_1st_Disciple", "Emei_1st_Disciple", "A-111", "Zombie", "Golem", "Vampire" })
            {
                Assert.That(SangunClawSlashVfx.UsesWhiteDiagonalSlashVfx(excludedId), Is.False, excludedId);
            }

            var fistImpactSheet = Resources.Load<Texture2D>(SangunClawSlashVfx.CommonFistImpactSheetResourcePath);
            Assert.That(fistImpactSheet, Is.Not.Null);
            Assert.That(fistImpactSheet.width, Is.EqualTo(512 * SangunClawSlashVfx.CommonFistImpactFrameCount));
            Assert.That(fistImpactSheet.height, Is.EqualTo(512));
            var fistImpactFrames = SangunClawSlashVfx.GetFrames(
                SangunClawSlashVfx.CommonFistImpactSheetResourcePath,
                SangunClawSlashVfx.CommonFistImpactFrameCount);
            Assert.That(fistImpactFrames, Is.Not.Null);
            Assert.That(fistImpactFrames.Count, Is.EqualTo(SangunClawSlashVfx.CommonFistImpactFrameCount));
            Assert.That(SangunClawSlashVfx.CommonFistImpactBaseSize, Is.GreaterThan(0f));

            foreach (var fistCardId in new[] { "Shaolin_1st_Disciple", "Emei_1st_Disciple", "A-111", "Skeleton" })
            {
                Assert.That(SangunClawSlashVfx.UsesCommonFistImpactVfx(fistCardId), Is.True, fistCardId);
            }

            foreach (var nonFistCardId in new[] { "Goblin", "A-112", "ShaolinAbbot", "EmeiAbbot", SangunRules.CardId })
            {
                Assert.That(SangunClawSlashVfx.UsesCommonFistImpactVfx(nonFistCardId), Is.False, nonFistCardId);
            }

            var definition = jsonDatabase.CreateProvider().GetRequired(SangunRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(SangunRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(3));
            Assert.That(lv3.HpBonus, Is.EqualTo(6));
        }

        [Test]
        public void Sangun_BuffsAlliedBeastsIncludingSelf_StacksAndClearsOnRemoval()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(CreateDeck(), CreateDeck(), PlayerId.Player));
            state.SetPhase(PhaseType.Main);
            state.Player.Resources.Add(new ResourceSet(0, 20, 0, 0));
            state.Player.Hand.Add(SangunRules.CardId);
            state.Player.Hand.Add(SangunRules.CardId);

            var alliedBeast = new UnitState(
                "beast-ally", "Werewolf", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 30, true, false, 0, races: new[] { UnitRace.Beast });
            var nonBeast = new UnitState(
                "non-beast", "Goblin", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 10, 10, true, false, 0);
            var enemyBeast = new UnitState(
                "enemy-beast", "Werewolf", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 30, true, false, 0, races: new[] { UnitRace.Beast });
            state.PlayerBoard.Place(alliedBeast.Position, alliedBeast);
            state.PlayerBoard.Place(nonBeast.Position, nonBeast);
            state.AIBoard.Place(enemyBeast.Position, enemyBeast);

            var playService = new PlayCardService(provider);
            var firstSangun = playService.PlayUnitCard(state, PlayerId.Player, SangunRules.CardId, new TileCoord(2, 0));
            Assert.That(firstSangun, Is.Not.Null);
            Assert.That(firstSangun.BaseAttack, Is.EqualTo(40));
            Assert.That(firstSangun.MaxHp, Is.EqualTo(30));
            Assert.That(alliedBeast.BaseAttack, Is.EqualTo(20));
            Assert.That(alliedBeast.MaxHp, Is.EqualTo(30));
            Assert.That(nonBeast.BaseAttack, Is.EqualTo(10));
            Assert.That(enemyBeast.BaseAttack, Is.EqualTo(10));

            var secondSangun = playService.PlayUnitCard(state, PlayerId.Player, SangunRules.CardId, new TileCoord(3, 0));
            Assert.That(secondSangun, Is.Not.Null);
            Assert.That(alliedBeast.BaseAttack, Is.EqualTo(30));
            Assert.That(firstSangun.BaseAttack, Is.EqualTo(50));

            var tooltips = OccupantStatusTooltipCatalog.BuildAttached(null, alliedBeast, null);
            Assert.That(tooltips.Any(t => t.Title == "영물:산군 ×2: 공격력 +20"), Is.True);

            state.PlayerBoard.Remove(new TileCoord(2, 0));
            Assert.That(alliedBeast.BaseAttack, Is.EqualTo(20));

            alliedBeast.ApplyErasure();
            Assert.That(alliedBeast.BaseAttack, Is.EqualTo(10));
            state.PlayerBoard.RefreshOrcChieftainAuras();
            Assert.That(alliedBeast.BaseAttack, Is.EqualTo(10));
        }

        private static List<string> CreateDeck() => Enumerable.Repeat("Goblin", 33).ToList();
    }
}
