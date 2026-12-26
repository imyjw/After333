using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.Settings;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class SupereruptionTests
    {
        private static JsonCardDefinitionDatabase Database()
        {
            var path = Path.Combine(Application.dataPath, "Project333/Resources/Project333/Data/cards.json");
            return JsonCardDefinitionDatabase.FromJson(File.ReadAllText(path));
        }

        [Test]
        public void ActualDefinition_IsFantasyRareEightManaUpgradeableDraftAndRewardIncluded()
        {
            var database = Database();
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.Errors, Is.Empty);

            var record = database.Cards.Single(card => card.Id == SupereruptionRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("대분화"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.ScriptedSpell));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.ChargeTileFootprint, Is.EqualTo(ChargeTileFootprint.None));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Mana, Is.EqualTo(8));
            Assert.That(record.Cost.Qi, Is.Zero);
            Assert.That(record.Cost.Power, Is.Zero);
            Assert.That(record.Cost.Gold, Is.Zero);
            Assert.That(record.EffectId, Is.EqualTo(SupereruptionRules.EffectId));
            Assert.That(record.EffectAmount, Is.Zero);
            Assert.That(record.Damage, Is.Zero);
            Assert.That(record.DamageType, Is.EqualTo(DamageType.None));
            Assert.That(record.EffectText, Is.EqualTo("이그니스를 3마리 소환한다."));
            Assert.That(record.SpecialEffectText, Is.Null.Or.Empty);

            var definition = record.ToDefinition();
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            Assert.That(SpellCardUseRules.IsUntargeted(definition), Is.True);
            Assert.That(SpellCardUseRules.RequiresBoardTarget((ScriptedSpellCardDefinition)definition), Is.False);
        }

        [Test]
        public void NativeAssetAndCatalogAndArtworkAndLocalization_AreRegistered()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/Cards/Supereruption.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(SupereruptionRules.CardId));
            Assert.That(asset.Cost.Mana, Is.EqualTo(8));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == SupereruptionRules.CardId), Is.True);

            Assert.That(CardArtworkLibrary.TryGetArtwork(SupereruptionRules.CardId, out var sprite), Is.True);
            Assert.That(sprite, Is.Not.Null);

            Assert.That(After333Localization.TryGetCardFaceText(SupereruptionRules.CardId, GameLanguage.Korean, out var ko), Is.True);
            Assert.That(ko.Name, Is.EqualTo("대분화"));
            Assert.That(ko.Effect, Is.EqualTo("이그니스를 3마리 소환한다."));
            Assert.That(ko.HasRace, Is.False);

            Assert.That(After333Localization.TryGetCardFaceText(SupereruptionRules.CardId, GameLanguage.English, out var en), Is.True);
            Assert.That(en.Name, Is.EqualTo("Supereruption"));
            Assert.That(en.Effect, Is.EqualTo("Summon 3 Ignis units."));
            Assert.That(en.HasRace, Is.False);
        }

        [TestCase(PlayerId.Player)]
        [TestCase(PlayerId.AI)]
        public void Cast_SummonsThreeIgnisUnitsFrontRowFirst_AndUsesManaOrGoldFallback(PlayerId actor)
        {
            var state = CreateState(actor, mana: 5, gold: 3);
            var caster = state.GetPlayer(actor);
            var selected = caster.Hand.Add(SupereruptionRules.CardId);
            var sibling = caster.Hand.Add(SupereruptionRules.CardId);

            // Pre-occupy front-row (0,0) and (2,0) so front-row priority picks (1,0), (3,0), (4,0).
            var board = state.GetBoard(actor);
            board.Place(new TileCoord(0, 0), CreateGoblin("g1", actor, new TileCoord(0, 0)));
            board.Place(new TileCoord(2, 0), CreateGoblin("g2", actor, new TileCoord(2, 0)));

            Cast(state, actor, selected.RuntimeId);

            Assert.That(caster.Resources.Mana, Is.Zero);
            Assert.That(caster.Resources.Gold, Is.Zero);
            Assert.That(caster.Hand.Contains(SupereruptionRules.CardId, selected.RuntimeId), Is.False);
            Assert.That(caster.Hand.Contains(SupereruptionRules.CardId, sibling.RuntimeId), Is.True);
            Assert.That(caster.Discard.CardIds, Is.EqualTo(new[] { SupereruptionRules.CardId }));

            var expectedCoords = new[] { new TileCoord(1, 0), new TileCoord(3, 0), new TileCoord(4, 0) };
            foreach (var coord in expectedCoords)
            {
                var ignis = board.GetOccupant(coord) as UnitState;
                Assert.That(ignis, Is.Not.Null, $"Expected Ignis at {coord}");
                Assert.That(ignis.CardId, Is.EqualTo(SupereruptionRules.SummonedUnitCardId));
                Assert.That(ignis.OwnerId, Is.EqualTo(actor));
                Assert.That(ignis.Attack, Is.EqualTo(45));
                Assert.That(ignis.MaxHp, Is.EqualTo(20));
                Assert.That(ignis.CurrentHp, Is.EqualTo(20));
                Assert.That(ignis.AttackType, Is.EqualTo(AttackType.Melee));
                Assert.That(ignis.DamageType, Is.EqualTo(DamageType.Magic));
                Assert.That(ignis.HasRace(UnitRace.Elemental), Is.True);
                Assert.That(ignis.WasSummonedThisTurn, Is.True);
                Assert.That(ignis.HasSummoningSickness, Is.True, "Ignis does not have Rush.");
                Assert.That(ignis.CanMove, Is.True);
            }
        }

        [Test]
        public void Cast_SpillsIntoBackRowWhenFrontRowHasFewerThanThreeEmptyTiles()
        {
            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            var board = state.PlayerBoard;
            foreach (var col in new[] { 0, 1, 2, 4 })
            {
                board.Place(new TileCoord(col, 0), CreateGoblin($"front-{col}", PlayerId.Player, new TileCoord(col, 0)));
            }

            var expectedOrder = new[]
            {
                new TileCoord(3, 0),
                new TileCoord(0, 1),
                new TileCoord(1, 1),
            };
            Assert.That(SupereruptionRules.FindSummonCoords(state, PlayerId.Player), Is.EqualTo(expectedOrder));

            var handCard = state.Player.Hand.Add(SupereruptionRules.CardId);
            Cast(state, PlayerId.Player, handCard.RuntimeId);

            var ignisCoords = board.EnumerateOccupants()
                .Where(o => o.CardId == SupereruptionRules.SummonedUnitCardId)
                .Select(o => o.Position)
                .ToArray();
            Assert.That(ignisCoords, Is.EquivalentTo(expectedOrder));
        }

        [TestCase(2)]
        [TestCase(1)]
        public void Cast_WithFewerThanThreeEmptyTiles_StillSucceedsAndSummonsUpToAvailableSpace(int emptyCount)
        {
            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            var board = state.PlayerBoard;
            var allCoords = new List<TileCoord>();
            for (var row = 0; row < BoardState.RowCount; row++)
                for (var col = 0; col < BoardState.ColumnCount; col++)
                    if (board.IsEmpty(new TileCoord(col, row)))
                        allCoords.Add(new TileCoord(col, row));

            for (var i = 0; i < allCoords.Count - emptyCount; i++)
            {
                board.Place(allCoords[i], CreateGoblin($"fill-{i}", PlayerId.Player, allCoords[i]));
            }

            var handCard = state.Player.Hand.Add(SupereruptionRules.CardId);
            Cast(state, PlayerId.Player, handCard.RuntimeId);

            var ignises = board.EnumerateOccupants().Where(o => o.CardId == SupereruptionRules.SummonedUnitCardId).ToArray();
            Assert.That(ignises.Length, Is.EqualTo(emptyCount));
            Assert.That(state.Player.Resources.Mana, Is.Zero);
            Assert.That(state.Player.Hand.Count, Is.Zero);
        }

        [Test]
        public void Cast_OnFullBoard_ThrowsWithoutConsumingCardOrMana()
        {
            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            FillEntireBoard(state.PlayerBoard, PlayerId.Player);
            var handCard = state.Player.Hand.Add(SupereruptionRules.CardId);

            Assert.That(SupereruptionRules.CanCast(state, PlayerId.Player), Is.False);
            var ex = Assert.Throws<InvalidOperationException>(() => Cast(state, PlayerId.Player, handCard.RuntimeId));
            Assert.That(ex.Message, Is.EqualTo(SupereruptionRules.NoEmptyTileErrorMessage));
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(8));
            Assert.That(state.Player.Hand.Contains(SupereruptionRules.CardId, handCard.RuntimeId), Is.True);
            Assert.That(state.Player.Discard.Count, Is.Zero);
        }

        [Test]
        public void Cast_RejectsBoardTargetAndInsufficientManaWithoutConsuming()
        {
            var state = CreateState(PlayerId.Player, mana: 7, gold: 0);
            var handCard = state.Player.Hand.Add(SupereruptionRules.CardId);
            var service = new SpellService(Database().CreateProvider());

            Assert.Throws<InvalidOperationException>(() =>
                service.CastScriptedSpell(state, PlayerId.Player, SupereruptionRules.CardId, handCard.RuntimeId));
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(7));
            Assert.That(state.Player.Hand.Count, Is.EqualTo(1));

            state.Player.Resources.Add(new ResourceSet(1, 0, 0, 0));
            Assert.Throws<InvalidOperationException>(() =>
                service.CastScriptedSpell(state, PlayerId.Player, SupereruptionRules.CardId, PlayerId.Player, new TileCoord(0, 0), handCard.RuntimeId));
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(8));
            Assert.That(state.Player.Hand.Count, Is.EqualTo(1));
        }

        [TestCase(0, 45, 20)]
        [TestCase(1, 46, 21)]
        [TestCase(2, 48, 23)]
        [TestCase(3, 51, 26)]
        public void Cast_UpgradesSummonedIgnisUnitsToMatchSupereruptionUpgradeLevel_IndependentOfOwnedIgnisLevel(
            int supereruptionLevel, int expectedAttack, int expectedHp)
        {
            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            var handCard = state.Player.Hand.Add(SupereruptionRules.CardId);

            // Set owned Ignis card to the opposite level to prove Supereruption's own level drives the summon.
            var levels = new InMemoryCardUpgradeLevelProvider();
            levels.SetUpgradeLevel(PlayerId.Player, SupereruptionRules.CardId, supereruptionLevel);
            levels.SetUpgradeLevel(PlayerId.Player, SupereruptionRules.SummonedUnitCardId, 3 - supereruptionLevel);

            var service = new SpellService(Database().CreateProvider(), levels);
            service.CastScriptedSpell(state, PlayerId.Player, SupereruptionRules.CardId, handCard.RuntimeId);

            var ignises = state.PlayerBoard.EnumerateOccupants()
                .Where(o => o.CardId == SupereruptionRules.SummonedUnitCardId)
                .ToArray();
            Assert.That(ignises.Length, Is.EqualTo(3));
            foreach (var ignis in ignises)
            {
                Assert.That(ignis.Attack, Is.EqualTo(expectedAttack), $"Supereruption Lv.{supereruptionLevel} ATK");
                Assert.That(ignis.MaxHp, Is.EqualTo(expectedHp), $"Supereruption Lv.{supereruptionLevel} MaxHp");
                Assert.That(ignis.CurrentHp, Is.EqualTo(expectedHp), $"Supereruption Lv.{supereruptionLevel} CurrentHp");
            }
        }

        [Test]
        public void Cast_DoesNotTriggerOpponentSummonTrap()
        {
            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            state.AI.Resources.Add(new ResourceSet(0, 0, 0, 10));
            state.ArmedTraps.Add(new ArmedTrapState(
                "ai-trap-1",
                PlayerId.AI,
                SummonTrapCardRules.CardId,
                TrapTriggerType.EnemyUnitSummoned,
                TrapEffectType.DamageSummonedUnitPhysical,
                new ResourceSet(0, 0, 0, 1),
                installedTurn: 1,
                effectAmount: 20));

            var handCard = state.Player.Hand.Add(SupereruptionRules.CardId);
            Cast(state, PlayerId.Player, handCard.RuntimeId);

            Assert.That(state.ArmedTraps.Count, Is.EqualTo(1), "SummonTrap must NOT trigger on spell-summoned Ignis units.");
            Assert.That(state.TrapEvents, Is.Empty);

            var summonedIgnis = (UnitState)state.PlayerBoard.GetOccupant(new TileCoord(0, 0));
            Assert.That(summonedIgnis.CurrentHp, Is.EqualTo(20));
        }

        [Test]
        public void CardStatDisplayAndUpgradeTable_ShowZeroToThreeWithoutSpellPowerOrDamageClassification()
        {
            var savedLang = After333Localization.CurrentLanguage;
            try
            {
                var def = Database().CreateProvider().GetRequired(SupereruptionRules.CardId);
                for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
                {
                    Assert.That(CardStatDisplay.TryCreate(def, level, out var stats, spellPower: 99), Is.True);
                    Assert.That(stats.Attack, Is.EqualTo(level));
                    Assert.That(stats.HasHp, Is.False);
                    Assert.That(stats.IsSpellPowerAmplified, Is.False);

                    Assert.That(CardStatDisplay.TryGetSpellBadge(def, level, 99, out var badge, out var amplified), Is.True);
                    Assert.That(badge, Is.EqualTo(level));
                    Assert.That(amplified, Is.False);

                    Assert.That(CardStatDisplay.TryGetSpellDamage(def, level, 99, out _), Is.False);
                }

                Assert.That(SupereruptionRules.GetSummonedIgnisLevel(0, -1), Is.EqualTo(0));
                Assert.That(SupereruptionRules.GetSummonedIgnisLevel(0, 99), Is.EqualTo(0));

                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                var koTable = OwnedCardsUpgradeTableData.Build(def);
                Assert.That(koTable.IsUpgradeable, Is.True);
                Assert.That(koTable.EffectLabel, Is.EqualTo("소환 이그니스 레벨"));
                Assert.That(koTable.Rows.Select(r => r.EffectIncrease).ToArray(), Is.EqualTo(new[] { 1, 1, 1 }));
                Assert.That(koTable.Rows.Select(r => r.EffectText).ToArray(), Is.EqualTo(new[] { "+1", "+1", "+1" }));
                Assert.That(koTable.Rows.All(r => r.AttackText == "—" && r.HpText == "—"), Is.True);

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                var enTable = OwnedCardsUpgradeTableData.Build(def);
                Assert.That(enTable.EffectLabel, Is.EqualTo("Summoned Ignis Lv."));
            }
            finally
            {
                After333Localization.SetLanguage(savedLang, persist: false);
            }
        }

        [Test]
        public void AiActionGenerator_ProposesSupereruptionOnlyWhenEmptyTileExists()
        {
            var provider = Database().CreateProvider();
            var genType = typeof(AiDecisionService).Assembly.GetType(
                "Project333.Runtime.Application.Services.AiActionGenerator");
            Assert.That(genType, Is.Not.Null);
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() });
            var genMethod = genType.GetMethod("Generate");
            Assert.That(genMethod, Is.Not.Null);

            var state = CreateState(PlayerId.AI, mana: 8, gold: 0);
            state.AI.Hand.Add(SupereruptionRules.CardId);
            var openActions = (System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { state });
            var hasOpenCast = false;
            foreach (var action in openActions)
            {
                var cmds = action.GetType().GetField("Commands")?.GetValue(action) as IBattleCommand[];
                if (cmds != null && cmds.OfType<CastScriptedSpellCommand>().Any(cmd => cmd.CardId == SupereruptionRules.CardId && !cmd.HasTarget))
                {
                    hasOpenCast = true;
                    break;
                }
            }
            Assert.That(hasOpenCast, Is.True);

            FillEntireBoard(state.AIBoard, PlayerId.AI);
            var fullActions = (System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { state });
            var hasFullCast = false;
            foreach (var action in fullActions)
            {
                var cmds = action.GetType().GetField("Commands")?.GetValue(action) as IBattleCommand[];
                if (cmds != null && cmds.OfType<CastScriptedSpellCommand>().Any(cmd => cmd.CardId == SupereruptionRules.CardId))
                {
                    hasFullCast = true;
                    break;
                }
            }
            Assert.That(hasFullCast, Is.False,
                "AI must not propose Supereruption when its board has zero empty tiles.");
        }

        [Test]
        public void InputControllerBoardCondition_MatchesEmptyTileAvailability()
        {
            var def = Database().CreateProvider().GetRequired(SupereruptionRules.CardId);
            var method = typeof(BattlePlayerInputController).GetMethod(
                "IsCardBoardConditionMet", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);

            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            Assert.That((bool)method.Invoke(null, new object[] { state, def }), Is.True);

            FillEntireBoard(state.PlayerBoard, PlayerId.Player);
            Assert.That((bool)method.Invoke(null, new object[] { state, def }), Is.False);
        }

        [Test]
        public void CardAndUiLocalizationValidation_PassWithZeroErrorsAndZeroWarnings()
        {
            var cardErrors = new List<string>();
            var cardWarnings = new List<string>();
            Project333.Editor.Project333CardLocalizationValidatorMenu.RunValidation(cardErrors, cardWarnings);
            Assert.That(cardErrors, Is.Empty, string.Join("\n", cardErrors));
            Assert.That(cardWarnings, Is.Empty, string.Join("\n", cardWarnings));

            var uiErrors = new List<string>();
            var uiWarnings = new List<string>();
            Project333.Editor.Project333CardLocalizationValidatorMenu.RunUiValidation(uiErrors, uiWarnings);
            Assert.That(uiErrors, Is.Empty, string.Join("\n", uiErrors));
            Assert.That(uiWarnings, Is.Empty, string.Join("\n", uiWarnings));
        }

        private static BattleState CreateState(PlayerId activePlayer, int mana, int gold)
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, activePlayer));
            state.RestoreRuntimeState(3, activePlayer, PhaseType.Main);
            foreach (var c in state.Player.Hand.Cards.ToArray()) state.Player.Hand.Remove(c.CardId, c.RuntimeId);
            foreach (var c in state.AI.Hand.Cards.ToArray()) state.AI.Hand.Remove(c.CardId, c.RuntimeId);
            var actor = state.GetPlayer(activePlayer);
            actor.Resources.Spend(actor.Resources.Clone());
            actor.Resources.Add(new ResourceSet(mana, 0, 0, gold));
            return state;
        }

        private static void Cast(BattleState state, PlayerId actor, string runtimeId)
        {
            var service = new SpellService(Database().CreateProvider());
            service.CastScriptedSpell(state, actor, SupereruptionRules.CardId, runtimeId);
        }

        private static UnitState CreateGoblin(string runtimeId, PlayerId owner, TileCoord coord)
        {
            return new UnitState(runtimeId, "Goblin", owner, coord, AttackType.Melee, 10, 20, true, false, 0,
                races: new[] { UnitRace.Goblin });
        }

        private static void FillEntireBoard(BoardState board, PlayerId owner)
        {
            var idx = 0;
            for (var row = 0; row < BoardState.RowCount; row++)
            {
                for (var col = 0; col < BoardState.ColumnCount; col++)
                {
                    var coord = new TileCoord(col, row);
                    if (board.IsEmpty(coord))
                    {
                        board.Place(coord, CreateGoblin($"full-{idx++}", owner, coord));
                    }
                }
            }
        }
    }
}
