using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class RandomMachineTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/RandomMachine.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string ControllerPath = "Assets/Building/RandomMachine/RandomMachine.controller";

        [Test]
        public void CanonicalDefinitionNativeAssetUpgradesAndAnimationAssetsMatchSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join(Environment.NewLine, validation.Errors));

            var record = database.Cards.Single(card => card.Id == RandomMachineRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo(RandomMachineRules.DisplayName));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Building));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.ChargeTileFootprint, Is.EqualTo(ChargeTileFootprint.OneByOne));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.EffectText, Is.EqualTo(RandomMachineRules.EffectDescription));
            Assert.That(record.Attack, Is.Zero);
            Assert.That(record.Health, Is.EqualTo(RandomMachineRules.BaseHealth));
            Assert.That(record.PhysicalDefense, Is.Zero);
            Assert.That(record.MagicDefense, Is.Zero);
            Assert.That(record.CanAttack, Is.False);
            Assert.That(record.DamageType, Is.EqualTo(DamageType.None));
            Assert.That(new[] { record.Cost.Mana, record.Cost.Qi, record.Cost.Power, record.Cost.Gold },
                Is.EqualTo(new[] { 0, 0, 0, 3 }));

            var definition = (BuildingCardDefinition)database.CreateProvider().GetRequired(RandomMachineRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            for (var level = 1; level <= CardUpgradeRules.MaxLevel; level++)
            {
                var bonus = CardLevelStatRules.CalculateBonus(RandomMachineRules.CardId, level);
                Assert.That(bonus.AttackBonus, Is.Zero, "Lv." + level);
                Assert.That(bonus.HpBonus, Is.EqualTo(level * (level + 1) / 2), "Lv." + level);
            }

            var upgradeTable = OwnedCardsUpgradeTableData.Build(definition);
            Assert.That(upgradeTable.IsUpgradeable, Is.True);
            Assert.That(upgradeTable.Rows.Count, Is.EqualTo(CardUpgradeRules.MaxLevel));
            Assert.That(upgradeTable.Rows.Sum(row => row.HpIncrease), Is.EqualTo(6));
            Assert.That(upgradeTable.Rows.Sum(row => row.AttackIncrease), Is.Zero);

            var nativeAsset = AssetDatabase.LoadAssetAtPath<BuildingCardDefinitionAsset>(AssetPath);
            Assert.That(nativeAsset, Is.Not.Null);
            Assert.That(nativeAsset.CardId, Is.EqualTo(RandomMachineRules.CardId));
            Assert.That(nativeAsset.DisplayName, Is.EqualTo(RandomMachineRules.DisplayName));
            Assert.That(nativeAsset.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(nativeAsset.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(nativeAsset.EffectText, Is.EqualTo(RandomMachineRules.EffectDescription));
            Assert.That(nativeAsset.BoardSprite, Is.Not.Null);
            Assert.That(nativeAsset.BoardAnimatorController, Is.Not.Null);

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Single(card => card.CardId == RandomMachineRules.CardId), Is.SameAs(nativeAsset));
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/RandomMachine"), Is.Not.Null);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null);
            Assert.That(nativeAsset.BoardAnimatorController, Is.SameAs(controller));
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            Assert.That(controller.layers[0].stateMachine.defaultState.name, Is.EqualTo("Idle"));
            foreach (var stateName in new[] { "Idle", "BeAttacked", "Death", "Drained", "Run", "Win_Mana", "Win_Qi", "Win_Power" })
            {
                Assert.That(states.ContainsKey(stateName), Is.True, "Missing state " + stateName);
                Assert.That(states[stateName].motion, Is.Not.Null, "Missing motion on " + stateName);
            }

            Assert.That(((AnimationClip)states["Win_Mana"].motion).length, Is.EqualTo(RandomMachineRules.WinAnimationDurationSeconds).Within(0.01f));
            Assert.That(((AnimationClip)states["Win_Qi"].motion).length, Is.EqualTo(RandomMachineRules.WinAnimationDurationSeconds).Within(0.01f));
            Assert.That(((AnimationClip)states["Win_Power"].motion).length, Is.EqualTo(RandomMachineRules.WinAnimationDurationSeconds).Within(0.01f));

            AssertSheet("Assets/Building/RandomMachine/Idle.png", 6);
            AssertSheet("Assets/Building/RandomMachine/BeAttacked.png", 4);
            AssertSheet("Assets/Building/RandomMachine/Death.png", 6);
            AssertSheet("Assets/Building/RandomMachine/Win_Mana.png", 6);
            AssertSheet("Assets/Building/RandomMachine/Win_Qi.png", 6);
            AssertSheet("Assets/Building/RandomMachine/Win_Power.png", 6);
        }

        [TestCase("cost")]
        [TestCase("hp")]
        [TestCase("attack")]
        [TestCase("fixedGain")]
        [TestCase("rewards")]
        [TestCase("draft")]
        public void ValidatorRejectsDriftedRandomMachineRecord(string mutation)
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var record = database.Cards.Single(card => card.Id == RandomMachineRules.CardId);
            switch (mutation)
            {
                case "cost": record.Cost.Gold = 2; break;
                case "hp": record.Health = 25; break;
                case "attack": record.Attack = 5; break;
                case "fixedGain": record.TurnStartResourceGain = new JsonResourceSet { Mana = 3 }; break;
                case "rewards": record.IncludeInRewards = false; break;
                case "draft": record.IncludeInDraft = false; break;
                default: throw new InvalidOperationException("Unknown mutation.");
            }

            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.False);
            Assert.That(validation.Errors.Any(error => error.Contains(RandomMachineRules.CardId)), Is.True);
        }

        // 2026-12-09: every card whose effect text says 생산 shows the 생산 tooltip in the long-press window,
        // including RandomMachine whose gain is scripted instead of TurnStartResourceGain.
        [Test]
        public void LongPressTooltip_ShowsProductionForRandomMachineAndEveryProductionCard()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var provider = database.CreateProvider();

            var randomMachine = provider.GetRequired(RandomMachineRules.CardId);
            Assert.That(OccupantSpecialEffectTooltipCatalog.Build(randomMachine).Select(t => t.Title),
                Does.Contain(ProductionRules.Title));

            var productionCards = database.Cards
                .Where(card => (card.EffectText ?? string.Empty).Contains(ProductionRules.Title) ||
                               (card.SpecialEffectText ?? string.Empty).Contains(ProductionRules.Title))
                .Select(card => card.Id)
                .ToArray();
            Assert.That(productionCards, Does.Contain(RandomMachineRules.CardId));
            foreach (var cardId in productionCards)
            {
                var titles = OccupantSpecialEffectTooltipCatalog.Build(provider.GetRequired(cardId)).Select(t => t.Title).ToArray();
                Assert.That(titles.Count(title => title == ProductionRules.Title), Is.EqualTo(1),
                    $"{cardId} long-press tooltip must show 생산 exactly once.");
            }
        }

        [Test]
        public void TurnStartProbabilityDistributionProduces33Mana33Qi34PowerAndEmitsWinCues()
        {
            var manaCount = 0;
            var qiCount = 0;
            var powerCount = 0;

            var evaluatorType = typeof(TurnStartService).Assembly.GetType(
                "Project333.Runtime.Application.Services.AiPositionEvaluator");
            var isProducerMethod = evaluatorType.GetMethod(
                "IsResourceProducer",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(isProducerMethod, Is.Not.Null);

            for (var roll = 0; roll < RandomMachineRules.TotalWeight; roll++)
            {
                var capturedRoll = roll;
                var state = CreateTurnStartBattle(PlayerId.Player);
                var machine = PlaceRandomMachine(state, PlayerId.Player, new TileCoord(1, 1));
                Assert.That(isProducerMethod.Invoke(null, new object[] { machine }), Is.True);

                var service = new TurnStartService(
                    new ScienceUpkeepService(),
                    new RobotFactoryService(new InMemoryCardDefinitionProvider(Array.Empty<CardDefinition>())),
                    (min, max) =>
                    {
                        Assert.That(min, Is.EqualTo(0));
                        Assert.That(max, Is.EqualTo(RandomMachineRules.TotalWeight));
                        return capturedRoll;
                    });

                service.ResolveTurnStart(state);

                var expectedOutcome = RandomMachineRules.ResolveOutcome(roll);
                var expectedToken = RandomMachineRules.ToOutcomeToken(expectedOutcome);

                Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(1));
                Assert.That(state.ResourceChangeEvents[0].OwnerId, Is.EqualTo(PlayerId.Player));
                Assert.That(state.ResourceChangeEvents[0].SourceCardId, Is.EqualTo(RandomMachineRules.CardId));
                Assert.That(
                    RandomMachineRules.ResolveOutcomeFromResourceGain(state.ResourceChangeEvents[0].Gained),
                    Is.EqualTo(expectedOutcome));

                Assert.That(state.AreaSpellEffectEvents.Count, Is.EqualTo(1));
                var cue = state.AreaSpellEffectEvents[0];
                Assert.That(cue.EffectId, Is.EqualTo(expectedToken));
                Assert.That(cue.SourceCardId, Is.EqualTo(RandomMachineRules.CardId));
                Assert.That(cue.SourceOwnerId, Is.EqualTo(PlayerId.Player));
                Assert.That(cue.TargetOwnerId, Is.EqualTo(PlayerId.Player));
                Assert.That(cue.TargetCoords, Is.EqualTo(new[] { new TileCoord(1, 1) }));

                switch (expectedOutcome)
                {
                    case RandomMachineOutcome.Mana:
                        manaCount++;
                        Assert.That(new[] { state.Player.Resources.Mana, state.Player.Resources.Qi, state.Player.Resources.Power },
                            Is.EqualTo(new[] { 3, 0, 0 }));
                        break;
                    case RandomMachineOutcome.Qi:
                        qiCount++;
                        Assert.That(new[] { state.Player.Resources.Mana, state.Player.Resources.Qi, state.Player.Resources.Power },
                            Is.EqualTo(new[] { 0, 3, 0 }));
                        break;
                    case RandomMachineOutcome.Power:
                        powerCount++;
                        Assert.That(new[] { state.Player.Resources.Mana, state.Player.Resources.Qi, state.Player.Resources.Power },
                            Is.EqualTo(new[] { 0, 0, 3 }));
                        break;
                    default:
                        Assert.Fail("Unexpected RandomMachine outcome: " + expectedOutcome);
                        break;
                }
            }

            Assert.That(manaCount, Is.EqualTo(33));
            Assert.That(qiCount, Is.EqualTo(33));
            Assert.That(powerCount, Is.EqualTo(34));
        }

        [Test]
        public void SuppressedOrOpponentTurnStartDoesNotProduceAndMultipleMachinesRollIndependently()
        {
            var opponentTurnState = CreateTurnStartBattle(PlayerId.AI);
            PlaceRandomMachine(opponentTurnState, PlayerId.Player, new TileCoord(0, 1));
            new TurnStartService(
                new ScienceUpkeepService(),
                new RobotFactoryService(new InMemoryCardDefinitionProvider(Array.Empty<CardDefinition>())),
                (_, __) => 0).ResolveTurnStart(opponentTurnState);
            Assert.That(opponentTurnState.Player.Resources.Mana, Is.Zero);
            Assert.That(opponentTurnState.AreaSpellEffectEvents, Is.Empty);

            var suppressedState = CreateTurnStartBattle(PlayerId.Player);
            var erasedMachine = PlaceRandomMachine(suppressedState, PlayerId.Player, new TileCoord(0, 1));
            var drainedMachine = PlaceRandomMachine(suppressedState, PlayerId.Player, new TileCoord(1, 1));
            var sealboundMachine = PlaceRandomMachine(suppressedState, PlayerId.Player, new TileCoord(3, 1));
            erasedMachine.ApplyErasure();
            drainedMachine.IsDrained = true;
            sealboundMachine.EnterSealbound(1);
            new TurnStartService(
                new ScienceUpkeepService(),
                new RobotFactoryService(new InMemoryCardDefinitionProvider(Array.Empty<CardDefinition>())),
                (_, __) => 0).ResolveTurnStart(suppressedState);
            Assert.That(suppressedState.Player.Resources.Mana, Is.Zero);
            Assert.That(suppressedState.AreaSpellEffectEvents, Is.Empty);

            var multiState = CreateTurnStartBattle(PlayerId.Player);
            PlaceRandomMachine(multiState, PlayerId.Player, new TileCoord(0, 1));
            PlaceRandomMachine(multiState, PlayerId.Player, new TileCoord(4, 1));
            var rolls = new[] { 0, 66 };
            var rollIndex = 0;
            new TurnStartService(
                new ScienceUpkeepService(),
                new RobotFactoryService(new InMemoryCardDefinitionProvider(Array.Empty<CardDefinition>())),
                (_, __) => rolls[rollIndex++]).ResolveTurnStart(multiState);

            Assert.That(multiState.Player.Resources.Mana, Is.EqualTo(3));
            Assert.That(multiState.Player.Resources.Power, Is.EqualTo(3));
            Assert.That(multiState.AreaSpellEffectEvents.Count, Is.EqualTo(2));
            Assert.That(multiState.AreaSpellEffectEvents[0].EffectId, Is.EqualTo(RandomMachineRules.ManaOutcomeToken));
            Assert.That(multiState.AreaSpellEffectEvents[0].TargetCoords, Is.EqualTo(new[] { new TileCoord(0, 1) }));
            Assert.That(multiState.AreaSpellEffectEvents[1].EffectId, Is.EqualTo(RandomMachineRules.PowerOutcomeToken));
            Assert.That(multiState.AreaSpellEffectEvents[1].TargetCoords, Is.EqualTo(new[] { new TileCoord(4, 1) }));
        }

        [Test]
        public void BattleBootstrapperResolvesAllWinOutcomeTokensAndDurations()
        {
            var resolveAreaMethod = typeof(BattleBootstrapper).GetMethod(
                "ResolveAreaSpellEffectId",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(resolveAreaMethod, Is.Not.Null);

            var bootstrapperObject = new GameObject("TestRandomMachineBootstrapper", typeof(BattleBootstrapper));
            try
            {
                var durationMethod = typeof(BattleBootstrapper).GetMethod(
                    "GetSpellEffectDuration",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(durationMethod, Is.Not.Null);
                var bootstrapper = bootstrapperObject.GetComponent<BattleBootstrapper>();

                foreach (var outcome in new[] { RandomMachineOutcome.Mana, RandomMachineOutcome.Qi, RandomMachineOutcome.Power })
                {
                    var token = RandomMachineRules.ToOutcomeToken(outcome);
                    Assert.That(resolveAreaMethod.Invoke(null, new object[] { token }), Is.EqualTo(token));
                    Assert.That(
                        durationMethod.Invoke(bootstrapper, new object[] { token }),
                        Is.EqualTo(RandomMachineRules.WinAnimationDurationSeconds));
                }

                var buildOnlineImpactMethod = typeof(BattleBootstrapper).GetMethod(
                    "BuildOnlineImpactAnimationRequest",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(buildOnlineImpactMethod, Is.Not.Null);

                var estimateImpactMethod = typeof(BattleBootstrapper).GetMethod(
                    "EstimateImpactAnimationDuration",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(estimateImpactMethod, Is.Not.Null);

                foreach (var outcome in new[] { RandomMachineOutcome.Mana, RandomMachineOutcome.Qi, RandomMachineOutcome.Power })
                {
                    var token = RandomMachineRules.ToOutcomeToken(outcome);
                    var coordDto = new TileCoordDto { Column = 1, Row = 1 };
                    var areaEvent = new BattleEventDto
                    {
                        EventType = BattleEventType.AreaSpellEffectTriggered,
                        SourceOwnerId = PlayerId.Player,
                        TargetOwnerId = PlayerId.Player,
                        TargetCoord = coordDto,
                        TargetCoords = new List<TileCoordDto> { coordDto },
                        CardId = RandomMachineRules.CardId,
                        SourceCardId = RandomMachineRules.CardId,
                        EffectId = token
                    };

                    var request = buildOnlineImpactMethod.Invoke(
                        bootstrapper,
                        new object[] { RandomMachineRules.CardId, areaEvent, new List<BattleEventDto> { areaEvent } });
                    Assert.That(request, Is.Not.Null);

                    var requestType = request.GetType();
                    var spellEffectId = requestType.GetProperty("SpellEffectId").GetValue(request) as string;
                    var targets = requestType.GetProperty("SpellEffectTargets").GetValue(request) as System.Collections.ICollection;
                    var impacts = requestType.GetProperty("Impacts").GetValue(request) as System.Collections.ICollection;

                    Assert.That(spellEffectId, Is.EqualTo(token));
                    Assert.That(targets.Count, Is.EqualTo(1));
                    Assert.That(impacts.Count, Is.EqualTo(0),
                        $"RandomMachine {token} must not synthesize a BeAttacked damage impact.");
                    Assert.That(estimateImpactMethod.Invoke(bootstrapper, new object[] { request }), Is.EqualTo(0f),
                        $"RandomMachine {token} win animation must not block turn start.");
                }
            }
            finally
            {
                Object.DestroyImmediate(bootstrapperObject);
            }
        }

        private static BattleState CreateTurnStartBattle(PlayerId activePlayer)
        {
            var deck = Enumerable.Range(0, 20).Select(index => "Card-" + index).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, activePlayer));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(3, activePlayer, PhaseType.TurnStart);
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            state.AI.Resources.Spend(state.AI.Resources.Clone());
            state.ClearResourceChangeEvents();
            state.ClearAreaSpellEffectEvents();
            return state;
        }

        private static BuildingState PlaceRandomMachine(BattleState state, PlayerId owner, TileCoord coord)
        {
            var building = new BuildingState(
                "rm-" + owner + "-" + coord.Column + "-" + coord.Row,
                RandomMachineRules.CardId,
                owner,
                coord,
                canAttack: false,
                attack: 0,
                maxHp: RandomMachineRules.BaseHealth,
                damageType: DamageType.None);
            state.GetBoard(owner).Place(coord, building);
            return building;
        }

        private static void AssertSheet(string assetPath, int expectedFrames)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToArray();
            Assert.That(sprites.Length, Is.EqualTo(expectedFrames), assetPath);
            foreach (var sprite in sprites)
            {
                Assert.That(sprite.rect.width, Is.EqualTo(512f), sprite.name);
                Assert.That(sprite.rect.height, Is.EqualTo(512f), sprite.name);
            }
        }
    }
}
