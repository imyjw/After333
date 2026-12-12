using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class GigaFactoryTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/GigaFactory.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string BuildingFolderPath = "Assets/Building/GigaFactory";
        private const string ArtworkResourcePath = "Project333/CardArtwork/GigaFactory";

        private sealed class DictionaryUpgradeProvider : ICardUpgradeLevelProvider
        {
            private readonly Dictionary<string, int> _levels;
            public DictionaryUpgradeProvider(Dictionary<string, int> levels) => _levels = levels;
            public int GetUpgradeLevel(PlayerId ownerId, string cardId) =>
                _levels.TryGetValue(cardId, out var lv) ? lv : 0;
        }

        [Test]
        public void DataAssetsAndUpgrades_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join(Environment.NewLine, validation.Errors));

            var record = database.Cards.Single(c => c.Id == GigaFactoryRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("기가 팩토리"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Building));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.SpecialEffectText, Is.EqualTo(GigaFactoryRules.SpecialEffectText));

            var building = database.CreateProvider().GetRequired(GigaFactoryRules.CardId) as BuildingCardDefinition;
            Assert.That(building, Is.Not.Null);
            Assert.That(building.Cost.Power, Is.EqualTo(3));
            Assert.That(building.Cost.Mana, Is.EqualTo(0));
            Assert.That(building.Cost.Qi, Is.EqualTo(0));
            Assert.That(building.Cost.Gold, Is.EqualTo(0));
            Assert.That(building.Health, Is.EqualTo(20));
            Assert.That(building.Attack, Is.EqualTo(0));
            Assert.That(building.CanAttack, Is.False);
            Assert.That(building.DamageType, Is.EqualTo(DamageType.None));
            Assert.That(building.PhysicalDefense, Is.EqualTo(0));
            Assert.That(building.MagicDefense, Is.EqualTo(0));
            Assert.That(building.SciencePowerUpkeep, Is.EqualTo(0));

            // Upgrade (user 2026-12-01): HP +3 every level (Lv.1..3), ATK +0
            Assert.That(CardUpgradeRules.IsCardUpgradeable(building), Is.True);
            for (var lv = 1; lv <= CardUpgradeRules.MaxLevel; lv++)
            {
                var bonus = CardLevelStatRules.CalculateBonus(GigaFactoryRules.CardId, lv);
                Assert.That(bonus.AttackBonus, Is.EqualTo(0), $"Lv.{lv} ATK bonus must be 0");
                Assert.That(bonus.HpBonus, Is.EqualTo(lv * (lv + 1) / 2), $"Lv.{lv} HP bonus must be {lv * (lv + 1) / 2}");
            }

            // Native asset, catalog, artwork, and 3-clip building Animator Controller
            var asset = AssetDatabase.LoadAssetAtPath<BuildingCardDefinitionAsset>(CardAssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(GigaFactoryRules.CardId));
            Assert.That(asset.BoardSprite, Is.Not.Null);
            Assert.That(asset.BoardAnimatorController, Is.Not.Null);

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == GigaFactoryRules.CardId), Is.True);

            var artwork = Resources.Load<Sprite>(ArtworkResourcePath);
            Assert.That(artwork, Is.Not.Null);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BuildingFolderPath + "/GigaFactory.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(asset.BoardAnimatorController, Is.SameAs(controller));
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            foreach (var stateName in new[] { "Idle", "BeAttacked", "Death" })
            {
                Assert.That(states.ContainsKey(stateName), Is.True, $"Missing state '{stateName}'");
                var clip = states[stateName].motion as AnimationClip;
                Assert.That(clip, Is.Not.Null);
                Assert.That(clip.isLooping, Is.EqualTo(stateName == "Idle"));
            }

            // Tooltip
            var tooltips = OccupantSpecialEffectTooltipCatalog.Build(building);
            Assert.That(tooltips.Any(t => t.Title == "액티브"), Is.True);
        }

        [Test]
        public void ActiveCopy_IsFreeButRequiresAlliedRobot_RejectsWhenMissing()
        {
            // 2026-12-07: the active costs nothing, so it is tested with zero resources throughout.
            var state = CreateMainPhaseState(PlayerId.Player, power: 0, gold: 0);
            var factory = new BuildingState("giga", GigaFactoryRules.CardId, PlayerId.Player, new TileCoord(0, 1), false, 0, 20);
            state.PlayerBoard.Place(factory.Position, factory);

            // Button is still offered so clicking it rejects cleanly with failure reason (no Robot, not resources)
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, factory.Position), Is.True);
            Assert.That(ActiveEffectService.CanActivate(state, PlayerId.Player, factory.Position), Is.False);
            Assert.That(ActiveEffectService.GetCostFailureMessage(state, PlayerId.Player, factory.Position),
                Is.EqualTo(GigaFactoryRules.MissingRobotFailureMessage));

            // Human unit on player board & enemy robot on AI board do NOT satisfy the precondition
            state.PlayerBoard.Place(new TileCoord(1, 0), new UnitState("human", "Gwangma", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 10, 30, true, false, 0, races: new[] { UnitRace.Human }));
            state.AIBoard.Place(new TileCoord(1, 0), new UnitState("enemy-bot", "A-112", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 60, 30, true, true, 1, races: new[] { UnitRace.Robot }));
            Assert.That(ActiveEffectService.GetCostFailureMessage(state, PlayerId.Player, factory.Position),
                Is.EqualTo(GigaFactoryRules.MissingRobotFailureMessage));
            Assert.Throws<InvalidOperationException>(() =>
                ActiveEffectService.Activate(state, PlayerId.Player, factory.Position, factory.RuntimeId, true, new TileCoord(1, 0)));

            // Sealbound allied robot does not qualify
            var sealedBot = new UnitState("sealed-bot", "A-112", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, 60, 30, true, true, 1, races: new[] { UnitRace.Robot });
            sealedBot.EnterSealbound(1);
            state.PlayerBoard.Place(sealedBot.Position, sealedBot);
            Assert.That(ActiveEffectService.CanActivate(state, PlayerId.Player, factory.Position), Is.False);

            // Unsealing enables activation with no Power or Gold; activation spends nothing
            sealedBot.ResolveSealboundOwnerTurnStart();
            Assert.That(ActiveEffectService.GetCostFailureMessage(state, PlayerId.Player, factory.Position), Is.Empty);
            Assert.That(ActiveEffectService.CanActivate(state, PlayerId.Player, factory.Position), Is.True);
            var resourceEventsBefore = state.ResourceChangeEvents.Count;
            ActiveEffectService.Activate(state, PlayerId.Player, factory.Position, factory.RuntimeId, true, sealedBot.Position);
            Assert.That(state.Player.Resources.Power, Is.EqualTo(0));
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(0));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(resourceEventsBefore));
        }

        [Test]
        public void ActiveCopy_CopiesCardWithAccountUpgradeOnly_IgnoringBoardBuffs()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var upgrades = new DictionaryUpgradeProvider(new Dictionary<string, int> { { "A-112", 2 } });
            var playService = new PlayCardService(provider, new SummonService(), upgrades);
            var flow = new BattleFlowController(
                new BattleSetupService(),
                new MulliganService(),
                new TurnStartService(),
                new BattleCommandProcessor(playService, new SpellService(provider), new MoveService(), new AttackService(), new EndTurnService()));

            var state = CreateMainPhaseState(PlayerId.Player, power: 5, gold: 0);
            flow.RestoreBattleState(state);

            var factory = new BuildingState("giga", GigaFactoryRules.CardId, PlayerId.Player, new TileCoord(0, 1), false, 0, 20);
            state.PlayerBoard.Place(factory.Position, factory);

            // Simulate Lv.2 A-112 (base 60/30 + Lv.2 HP+2 = 60/32) on board, buffed by Life Injector (+8 HP -> 60/40)
            var a112OnBoard = new UnitState("a112-board", "A-112", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 60, 32, true, true, 1, races: new[] { UnitRace.Robot });
            a112OnBoard.IncreaseMaxHpAndCurrentHp(8);
            Assert.That(a112OnBoard.Attack, Is.EqualTo(60));
            Assert.That(a112OnBoard.MaxHp, Is.EqualTo(40));
            state.PlayerBoard.Place(a112OnBoard.Position, a112OnBoard);

            var handCountBefore = state.Player.Hand.Count;
            flow.ExecuteCommand(PlayerId.Player, new ActivateEffectCommand(factory.Position, factory.RuntimeId, a112OnBoard.Position));

            Assert.That(state.Player.Resources.Power, Is.EqualTo(5)); // free active (2026-12-07)
            Assert.That(state.Player.Hand.Count, Is.EqualTo(handCountBefore + 1));
            var copiedCard = state.Player.Hand.Cards[state.Player.Hand.Count - 1];
            Assert.That(copiedCard.CardId, Is.EqualTo("A-112"));
            Assert.That(copiedCard.IsTemporaryReplicate, Is.False);

            // Playing the copied A-112 from hand yields original + Lv.2 upgrade stats (63/33, user 2026-12-11), NOT the board buff
            flow.ExecuteCommand(PlayerId.Player, new PlayUnitCardCommand("A-112", new TileCoord(3, 0), copiedCard.RuntimeId));
            var summonedCopy = state.PlayerBoard.GetOccupant(new TileCoord(3, 0));
            Assert.That(summonedCopy, Is.Not.Null);
            Assert.That(summonedCopy.Attack, Is.EqualTo(63));
            Assert.That(summonedCopy.MaxHp, Is.EqualTo(33));
            Assert.That(summonedCopy.CurrentHp, Is.EqualTo(33));

            // Once-per-turn limit
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, factory.Position), Is.False);

            // Combat log formatter checks
            var logText = BattleCombatLogEntryFormatter.Format(new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.CardGenerated,
                SourceOwnerId = PlayerId.Player,
                TargetOwnerId = PlayerId.Player,
                SourceCardId = GigaFactoryRules.CardId,
                TargetCardId = "A-112"
            }, id => id);
            Assert.That(logText, Does.Contain("기가 팩토리").And.Contain("A-112"));
        }

        [Test]
        public void InputController_GigaFactoryButtonEntersTargetSelectionAndCopiesClickedRobot()
        {
            var root = new GameObject("GigaFactoryInputTest", typeof(RectTransform), typeof(Canvas));
            try
            {
                var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
                var flow = new BattleFlowController(
                    new BattleSetupService(),
                    new MulliganService(),
                    new TurnStartService(),
                    new BattleCommandProcessor(new PlayCardService(provider), new SpellService(provider), new MoveService(), new AttackService(), new EndTurnService()));
                var state = CreateMainPhaseState(PlayerId.Player, power: 0, gold: 0);
                flow.RestoreBattleState(state);

                var bootstrapper = root.AddComponent<BattleBootstrapper>();
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(BattleBootstrapper).GetField("_battleGateway", flags).SetValue(bootstrapper, new LocalBattleGateway(flow));
                typeof(BattleBootstrapper).GetField("_cardDefinitionProvider", flags).SetValue(bootstrapper, provider);
                typeof(BattleBootstrapper).GetField("_sendPlayerActionsToOnlineGateway", flags).SetValue(bootstrapper, false);
                typeof(BattleBootstrapper).GetField("_startOnAwake", flags).SetValue(bootstrapper, false);
                typeof(BattleBootstrapper).GetField("_startWithDraftBeforeBattle", flags).SetValue(bootstrapper, false);

                var boardGo = new GameObject("Board", typeof(RectTransform));
                boardGo.transform.SetParent(root.transform, false);
                var board = boardGo.AddComponent<BoardPresenter>();
                var factoryTileGo = new GameObject("FactoryTile", typeof(RectTransform));
                factoryTileGo.transform.SetParent(boardGo.transform, false);
                var factoryTile = factoryTileGo.AddComponent<TileView>();
                factoryTile.Configure(PlayerId.Player, 0, 1);

                var robotTileGo = new GameObject("RobotTile", typeof(RectTransform));
                robotTileGo.transform.SetParent(boardGo.transform, false);
                var robotTile = robotTileGo.AddComponent<TileView>();
                robotTile.Configure(PlayerId.Player, 1, 0);

                typeof(BoardPresenter).GetField("_playerTileViews", flags).SetValue(board, new[] { factoryTile, robotTile });
                typeof(BoardPresenter).GetField("_aiTileViews", flags).SetValue(board, Array.Empty<TileView>());

                var controller = root.AddComponent<BattlePlayerInputController>();
                typeof(BattlePlayerInputController).GetField("_battleBootstrapper", flags).SetValue(controller, bootstrapper);
                typeof(BattlePlayerInputController).GetField("_boardPresenter", flags).SetValue(controller, board);
                controller.RebindViews();

                var factory = new BuildingState("giga-ui", GigaFactoryRules.CardId, PlayerId.Player, factoryTile.Coord, false, 0, 20);
                state.PlayerBoard.Place(factory.Position, factory);

                // Click GigaFactory -> Active button appears; with no resources (free active, 2026-12-07)
                // and no Robot, clicking rejects with the missing robot message and stays out of target mode
                factoryTile.NotifyClicked();
                var button = factoryTile.GetComponentInChildren<Button>(true);
                Assert.That(button, Is.Not.Null);
                Assert.That(button.gameObject.activeSelf, Is.True);
                button.onClick.Invoke();
                Assert.That(controller.IsActiveEffectTargetSelectionMode, Is.False);
                Assert.That(controller.InteractionStatus, Is.EqualTo(GigaFactoryRules.MissingRobotFailureMessage));

                // Place allied Robot -> clicking Active button enters target selection mode
                var robot = new UnitState("a111-ui", "A-111", PlayerId.Player, robotTile.Coord,
                    AttackType.Melee, 13, 13, true, true, 1, races: new[] { UnitRace.Robot });
                state.PlayerBoard.Place(robot.Position, robot);
                button.onClick.Invoke();
                Assert.That(controller.IsActiveEffectTargetSelectionMode, Is.True);
                Assert.That(button.gameObject.activeSelf, Is.False);

                // Click Robot tile -> executes ActivateEffectCommand and copies A-111 to hand
                var handBefore = state.Player.Hand.Count;
                robotTile.NotifyClicked();
                Assert.That(controller.IsActiveEffectTargetSelectionMode, Is.False);
                Assert.That(state.Player.Resources.Power, Is.EqualTo(0));
                Assert.That(state.Player.Hand.Count, Is.EqualTo(handBefore + 1));
                Assert.That(state.Player.Hand.Cards[state.Player.Hand.Count - 1].CardId, Is.EqualTo("A-111"));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static BattleState CreateMainPhaseState(PlayerId activePlayer, int power, int gold)
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, activePlayer));
            state.SetPhase(PhaseType.Main);
            var resources = state.GetPlayer(activePlayer).Resources;
            resources.Spend(resources.Clone());
            resources.Add(new ResourceSet(0, 0, power, gold));
            return state;
        }
    }
}
