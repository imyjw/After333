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
    public sealed class FrostStormTests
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

            var record = database.Cards.Single(card => card.Id == FrostStormRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("서리폭풍"));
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
            Assert.That(record.EffectId, Is.EqualTo(FrostStormRules.EffectId));
            Assert.That(record.EffectAmount, Is.Zero);
            Assert.That(record.Damage, Is.Zero);
            Assert.That(record.DamageType, Is.EqualTo(DamageType.None));
            Assert.That(record.EffectText, Is.EqualTo("프로스트를 3마리 소환한다."));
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
                "Assets/Project333/ScriptableObjects/StarterTen/Cards/FrostStorm.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(FrostStormRules.CardId));
            Assert.That(asset.Cost.Mana, Is.EqualTo(8));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == FrostStormRules.CardId), Is.True);

            Assert.That(CardArtworkLibrary.TryGetArtwork(FrostStormRules.CardId, out var sprite), Is.True);
            Assert.That(sprite, Is.Not.Null);

            Assert.That(After333Localization.TryGetCardFaceText(FrostStormRules.CardId, GameLanguage.Korean, out var ko), Is.True);
            Assert.That(ko.Name, Is.EqualTo("서리폭풍"));
            Assert.That(ko.Effect, Is.EqualTo("프로스트를 3마리 소환한다."));
            Assert.That(ko.HasRace, Is.False);

            Assert.That(After333Localization.TryGetCardFaceText(FrostStormRules.CardId, GameLanguage.English, out var en), Is.True);
            Assert.That(en.Name, Is.EqualTo("Frost Storm"));
            Assert.That(en.Effect, Is.EqualTo("Summon 3 Frost units."));
            Assert.That(en.HasRace, Is.False);
        }

        [TestCase(PlayerId.Player)]
        [TestCase(PlayerId.AI)]
        public void Cast_SummonsThreeFrostUnitsFrontRowFirst_AndUsesManaOrGoldFallback(PlayerId actor)
        {
            var state = CreateState(actor, mana: 5, gold: 3);
            var caster = state.GetPlayer(actor);
            var selected = caster.Hand.Add(FrostStormRules.CardId);
            var sibling = caster.Hand.Add(FrostStormRules.CardId);

            // Pre-occupy front-row (0,0) and (2,0) so front-row priority picks (1,0), (3,0), (4,0).
            var board = state.GetBoard(actor);
            board.Place(new TileCoord(0, 0), CreateGoblin("g1", actor, new TileCoord(0, 0)));
            board.Place(new TileCoord(2, 0), CreateGoblin("g2", actor, new TileCoord(2, 0)));

            Cast(state, actor, selected.RuntimeId);

            Assert.That(caster.Resources.Mana, Is.Zero);
            Assert.That(caster.Resources.Gold, Is.Zero);
            Assert.That(caster.Hand.Contains(FrostStormRules.CardId, selected.RuntimeId), Is.False);
            Assert.That(caster.Hand.Contains(FrostStormRules.CardId, sibling.RuntimeId), Is.True);
            Assert.That(caster.Discard.CardIds, Is.EqualTo(new[] { FrostStormRules.CardId }));

            var expectedCoords = new[] { new TileCoord(1, 0), new TileCoord(3, 0), new TileCoord(4, 0) };
            foreach (var coord in expectedCoords)
            {
                var frost = board.GetOccupant(coord) as UnitState;
                Assert.That(frost, Is.Not.Null, $"Expected Frost at {coord}");
                Assert.That(frost.CardId, Is.EqualTo(FrostRules.CardId));
                Assert.That(frost.OwnerId, Is.EqualTo(actor));
                Assert.That(frost.Attack, Is.EqualTo(10));
                Assert.That(frost.MaxHp, Is.EqualTo(40));
                Assert.That(frost.CurrentHp, Is.EqualTo(40));
                Assert.That(frost.AttackType, Is.EqualTo(AttackType.Melee));
                Assert.That(frost.DamageType, Is.EqualTo(DamageType.Physical));
                Assert.That(frost.HasRace(UnitRace.Elemental), Is.True);
                Assert.That(frost.WasSummonedThisTurn, Is.True);
                Assert.That(frost.HasSummoningSickness, Is.True, "Frost does not have Rush.");
                Assert.That(frost.CanMove, Is.True);
            }
        }

        [Test]
        public void Cast_SpillsIntoBackRowWhenFrontRowHasFewerThanThreeEmptyTiles()
        {
            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            var board = state.PlayerBoard;
            // Occupy 4 front-row tiles, leaving only (3,0) in front row; back row has Master at (2,1).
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
            Assert.That(FrostStormRules.FindSummonCoords(state, PlayerId.Player), Is.EqualTo(expectedOrder));

            var handCard = state.Player.Hand.Add(FrostStormRules.CardId);
            Cast(state, PlayerId.Player, handCard.RuntimeId);

            var frostCoords = board.EnumerateOccupants()
                .Where(o => o.CardId == FrostRules.CardId)
                .Select(o => o.Position)
                .ToArray();
            Assert.That(frostCoords, Is.EquivalentTo(expectedOrder));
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

            // Fill everything except the last `emptyCount` tiles.
            for (var i = 0; i < allCoords.Count - emptyCount; i++)
            {
                board.Place(allCoords[i], CreateGoblin($"fill-{i}", PlayerId.Player, allCoords[i]));
            }

            var handCard = state.Player.Hand.Add(FrostStormRules.CardId);
            Cast(state, PlayerId.Player, handCard.RuntimeId);

            var frosts = board.EnumerateOccupants().Where(o => o.CardId == FrostRules.CardId).ToArray();
            Assert.That(frosts.Length, Is.EqualTo(emptyCount));
            Assert.That(state.Player.Resources.Mana, Is.Zero);
            Assert.That(state.Player.Hand.Count, Is.Zero);
        }

        [Test]
        public void Cast_OnFullBoard_ThrowsWithoutConsumingCardOrMana()
        {
            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            FillEntireBoard(state.PlayerBoard, PlayerId.Player);
            var handCard = state.Player.Hand.Add(FrostStormRules.CardId);

            Assert.That(FrostStormRules.CanCast(state, PlayerId.Player), Is.False);
            var ex = Assert.Throws<InvalidOperationException>(() => Cast(state, PlayerId.Player, handCard.RuntimeId));
            Assert.That(ex.Message, Is.EqualTo(FrostStormRules.NoEmptyTileErrorMessage));
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(8));
            Assert.That(state.Player.Hand.Contains(FrostStormRules.CardId, handCard.RuntimeId), Is.True);
            Assert.That(state.Player.Discard.Count, Is.Zero);
        }

        [Test]
        public void Cast_RejectsBoardTargetAndInsufficientManaWithoutConsuming()
        {
            var state = CreateState(PlayerId.Player, mana: 7, gold: 0);
            var handCard = state.Player.Hand.Add(FrostStormRules.CardId);
            var service = new SpellService(Database().CreateProvider());

            Assert.Throws<InvalidOperationException>(() =>
                service.CastScriptedSpell(state, PlayerId.Player, FrostStormRules.CardId, handCard.RuntimeId));
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(7));
            Assert.That(state.Player.Hand.Count, Is.EqualTo(1));

            state.Player.Resources.Add(new ResourceSet(1, 0, 0, 0));
            Assert.Throws<InvalidOperationException>(() =>
                service.CastScriptedSpell(state, PlayerId.Player, FrostStormRules.CardId, PlayerId.Player, new TileCoord(0, 0), handCard.RuntimeId));
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(8));
            Assert.That(state.Player.Hand.Count, Is.EqualTo(1));
        }

        [TestCase(0, 10, 40)]
        [TestCase(1, 11, 41)]
        [TestCase(2, 13, 43)]
        [TestCase(3, 16, 46)]
        public void Cast_UpgradesSummonedFrostUnitsToMatchFrostStormUpgradeLevel_IndependentOfOwnedFrostLevel(
            int frostStormLevel, int expectedAttack, int expectedHp)
        {
            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            var handCard = state.Player.Hand.Add(FrostStormRules.CardId);

            // Intentionally set owned Frost card to the opposite level to prove FrostStorm's own level drives the summon.
            var levels = new InMemoryCardUpgradeLevelProvider();
            levels.SetUpgradeLevel(PlayerId.Player, FrostStormRules.CardId, frostStormLevel);
            levels.SetUpgradeLevel(PlayerId.Player, FrostRules.CardId, 3 - frostStormLevel);

            var service = new SpellService(Database().CreateProvider(), levels);
            service.CastScriptedSpell(state, PlayerId.Player, FrostStormRules.CardId, handCard.RuntimeId);

            var frosts = state.PlayerBoard.EnumerateOccupants()
                .Where(o => o.CardId == FrostRules.CardId)
                .ToArray();
            Assert.That(frosts.Length, Is.EqualTo(3));
            foreach (var frost in frosts)
            {
                Assert.That(frost.Attack, Is.EqualTo(expectedAttack), $"FrostStorm Lv.{frostStormLevel} ATK");
                Assert.That(frost.MaxHp, Is.EqualTo(expectedHp), $"FrostStorm Lv.{frostStormLevel} MaxHp");
                Assert.That(frost.CurrentHp, Is.EqualTo(expectedHp), $"FrostStorm Lv.{frostStormLevel} CurrentHp");
            }
        }

        [Test]
        public void Cast_DoesNotTriggerOpponentSummonTrap_AndSummonedFrostStillFreezesOnHit()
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

            var handCard = state.Player.Hand.Add(FrostStormRules.CardId);
            Cast(state, PlayerId.Player, handCard.RuntimeId);

            Assert.That(state.ArmedTraps.Count, Is.EqualTo(1), "SummonTrap must NOT trigger on spell-summoned Frost units.");
            Assert.That(state.TrapEvents, Is.Empty);

            var summonedFrost = (UnitState)state.PlayerBoard.GetOccupant(new TileCoord(0, 0));
            Assert.That(summonedFrost.CurrentHp, Is.EqualTo(40));

            // Next turn, summoned Frost can attack and freezes damaged target for 2 turns via FrostRules.
            summonedFrost.HasSummoningSickness = false;
            var enemy = CreateGoblin("enemy-g", PlayerId.AI, new TileCoord(0, 0));
            state.AIBoard.Place(enemy.Position, enemy);
            new AttackService().Attack(state, PlayerId.Player, summonedFrost.Position, enemy.Position);
            Assert.That(enemy.IsFrozen, Is.True);
        }

        [Test]
        public void CardStatDisplayAndUpgradeTable_ShowZeroToThreeWithoutSpellPowerOrDamageClassification()
        {
            var savedLang = After333Localization.CurrentLanguage;
            try
            {
                var def = Database().CreateProvider().GetRequired(FrostStormRules.CardId);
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

                // Out-of-range stored levels normalize to Lv.0.
                Assert.That(FrostStormRules.GetSummonedFrostLevel(0, -1), Is.EqualTo(0));
                Assert.That(FrostStormRules.GetSummonedFrostLevel(0, 99), Is.EqualTo(0));

                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                var koTable = OwnedCardsUpgradeTableData.Build(def);
                Assert.That(koTable.IsUpgradeable, Is.True);
                Assert.That(koTable.EffectLabel, Is.EqualTo("소환 프로스트 레벨"));
                Assert.That(koTable.Rows.Select(r => r.EffectIncrease).ToArray(), Is.EqualTo(new[] { 1, 1, 1 }));
                Assert.That(koTable.Rows.Select(r => r.EffectText).ToArray(), Is.EqualTo(new[] { "+1", "+1", "+1" }));
                Assert.That(koTable.Rows.All(r => r.AttackText == "—" && r.HpText == "—"), Is.True);

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                var enTable = OwnedCardsUpgradeTableData.Build(def);
                Assert.That(enTable.EffectLabel, Is.EqualTo("Summoned Frost Lv."));
            }
            finally
            {
                After333Localization.SetLanguage(savedLang, persist: false);
            }
        }

        [Test]
        public void AiActionGenerator_ProposesFrostStormOnlyWhenEmptyTileExists()
        {
            var provider = Database().CreateProvider();
            var genType = typeof(AiDecisionService).Assembly.GetType(
                "Project333.Runtime.Application.Services.AiActionGenerator");
            Assert.That(genType, Is.Not.Null);
            var gen = Activator.CreateInstance(genType, new object[] { provider, new TargetingService() });
            var genMethod = genType.GetMethod("Generate");
            Assert.That(genMethod, Is.Not.Null);

            var state = CreateState(PlayerId.AI, mana: 8, gold: 0);
            state.AI.Hand.Add(FrostStormRules.CardId);
            var openActions = (System.Collections.IEnumerable)genMethod.Invoke(gen, new object[] { state });
            var hasOpenCast = false;
            foreach (var action in openActions)
            {
                var cmds = action.GetType().GetField("Commands")?.GetValue(action) as IBattleCommand[];
                if (cmds != null && cmds.OfType<CastScriptedSpellCommand>().Any(cmd => cmd.CardId == FrostStormRules.CardId && !cmd.HasTarget))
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
                if (cmds != null && cmds.OfType<CastScriptedSpellCommand>().Any(cmd => cmd.CardId == FrostStormRules.CardId))
                {
                    hasFullCast = true;
                    break;
                }
            }
            Assert.That(hasFullCast, Is.False,
                "AI must not propose FrostStorm when its board has zero empty tiles.");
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

        [Test]
        public void InputControllerBoardCondition_MatchesEmptyTileAvailability()
        {
            var def = Database().CreateProvider().GetRequired(FrostStormRules.CardId);
            var method = typeof(BattlePlayerInputController).GetMethod(
                "IsCardBoardConditionMet", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);

            var state = CreateState(PlayerId.Player, mana: 8, gold: 0);
            Assert.That((bool)method.Invoke(null, new object[] { state, def }), Is.True);

            FillEntireBoard(state.PlayerBoard, PlayerId.Player);
            Assert.That((bool)method.Invoke(null, new object[] { state, def }), Is.False);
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
            service.CastScriptedSpell(state, actor, FrostStormRules.CardId, runtimeId);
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
