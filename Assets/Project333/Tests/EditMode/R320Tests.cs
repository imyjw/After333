using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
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

namespace Project333.Tests.EditMode
{
    public sealed class R320Tests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/R-320.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string UnitFolderPath = "Assets/Unit/R-320";

        [Test]
        public void DataAndAssets_MatchConfirmedSpecAndAllSixAnimations()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join(Environment.NewLine, validation.Errors));

            var record = database.Cards.Single(c => c.Id == R320Rules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("R-320"));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.SpecialEffectText, Is.EqualTo(R320Rules.SpecialEffectText));

            var provider = database.CreateProvider();
            var unit = provider.GetRequired(R320Rules.CardId) as UnitCardDefinition;
            Assert.That(unit, Is.Not.Null);
            Assert.That(unit.DisplayName, Is.EqualTo("R-320"));
            Assert.That(unit.Cost.Power, Is.EqualTo(4));
            Assert.That(unit.Cost.Mana, Is.EqualTo(0));
            Assert.That(unit.Cost.Qi, Is.EqualTo(0));
            Assert.That(unit.Cost.Gold, Is.EqualTo(0));
            Assert.That(unit.Attack, Is.EqualTo(3));
            Assert.That(unit.Health, Is.EqualTo(10));
            Assert.That(unit.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(unit.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(unit.PhysicalDefense, Is.EqualTo(0));
            Assert.That(unit.MagicDefense, Is.EqualTo(0));
            Assert.That(unit.CanMove, Is.True);
            Assert.That(unit.IsScience, Is.False);
            Assert.That(unit.SciencePowerUpkeep, Is.EqualTo(0));
            Assert.That(unit.Races, Is.EqualTo(new[] { UnitRace.Robot }));

            // Standard upgrade (user 2026-12-01): Lv.1/2 HP +3, Lv.3 ATK +3 => Lv.3 6 / 16 (base HP 10 since 2026-12-06)
            Assert.That(CardUpgradeRules.IsCardUpgradeable(unit), Is.True);
            var lv3Bonus = CardLevelStatRules.CalculateBonus(R320Rules.CardId, 3);
            Assert.That(unit.Attack + lv3Bonus.AttackBonus, Is.EqualTo(6));
            Assert.That(unit.Health + lv3Bonus.HpBonus, Is.EqualTo(16));

            // Native ScriptableObject & Catalog
            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(CardAssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(R320Rules.CardId));
            Assert.That(asset.BoardSprite, Is.Not.Null);
            Assert.That(asset.BoardAnimatorController, Is.Not.Null);

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == R320Rules.CardId), Is.True);

            // Animator controller with all 6 states
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(UnitFolderPath + "/R-320.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(asset.BoardAnimatorController, Is.SameAs(controller));
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            foreach (var stateName in new[] { "Idle", "Run", "Attack", "BeAttacked", "Death", "Repair" })
            {
                Assert.That(states.ContainsKey(stateName), Is.True, $"Missing state '{stateName}'");
                var clip = states[stateName].motion as AnimationClip;
                Assert.That(clip, Is.Not.Null, $"Missing clip for '{stateName}'");
                var expectLoop = stateName == "Idle" || stateName == "Run";
                Assert.That(clip.isLooping, Is.EqualTo(expectLoop), $"Loop mismatch for '{stateName}'");
            }

            // Repair (6f = 3072x512) and Death (5f = 2560x512) must not be downscaled below 4096
            var repairTex = AssetDatabase.LoadAssetAtPath<Texture2D>(UnitFolderPath + "/Repair.png");
            Assert.That(repairTex, Is.Not.Null);
            Assert.That(repairTex.width, Is.EqualTo(3072));
            Assert.That(repairTex.height, Is.EqualTo(512));
            var repairSprites = AssetDatabase.LoadAllAssetsAtPath(UnitFolderPath + "/Repair.png").OfType<Sprite>().ToArray();
            Assert.That(repairSprites.Length, Is.EqualTo(6));

            var deathTex = AssetDatabase.LoadAssetAtPath<Texture2D>(UnitFolderPath + "/Death.png");
            Assert.That(deathTex, Is.Not.Null);
            Assert.That(deathTex.width, Is.EqualTo(2560));
            Assert.That(deathTex.height, Is.EqualTo(512));

            // Tooltip
            var tooltips = OccupantSpecialEffectTooltipCatalog.Build(unit);
            Assert.That(tooltips.Any(t => t.Title == "액티브"), Is.True);
        }

        [Test]
        public void ActiveRepair_RequiresSameColumnLivingAffectableRobotUnit()
        {
            var state = CreateMainPhaseState(PlayerId.Player, power: 3, gold: 0);
            var r320 = CreateR320("r320", PlayerId.Player, new TileCoord(1, 1));
            state.PlayerBoard.Place(r320.Position, r320);

            // No occupant in opposite row (1, 0)
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, r320.Position), Is.False);

            // Robot in a DIFFERENT column (0, 0) does not qualify
            var otherColRobot = CreateRobot("other-col", PlayerId.Player, new TileCoord(0, 0), 30, 10);
            state.PlayerBoard.Place(otherColRobot.Position, otherColRobot);
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, r320.Position), Is.False);

            // Non-robot unit (Human) in same column (1, 0) does not qualify
            var human = new UnitState("human", "Gwangma", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 10, 30, true, false, 0, races: new[] { UnitRace.Human });
            state.PlayerBoard.Place(human.Position, human);
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, r320.Position), Is.False);
            state.PlayerBoard.Remove(human.Position);

            // Building (RobotFactory) in same column (1, 0) does not qualify
            var factory = new BuildingState("factory", "RobotFactory", PlayerId.Player, new TileCoord(1, 0), false, 0, 50);
            state.PlayerBoard.Place(factory.Position, factory);
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, r320.Position), Is.False);
            state.PlayerBoard.Remove(factory.Position);

            // Sealbound robot in same column (1, 0) does not qualify
            var robot = CreateRobot("target-robot", PlayerId.Player, new TileCoord(1, 0), 30, 10);
            robot.EnterSealbound(1);
            state.PlayerBoard.Place(robot.Position, robot);
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, r320.Position), Is.False);

            // Unsealed living robot in same column (1, 0) qualifies
            robot.ResolveSealboundOwnerTurnStart();
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, r320.Position), Is.True);
            Assert.That(ActiveEffectService.CanActivate(state, PlayerId.Player, r320.Position), Is.True);
        }

        [Test]
        public void ActiveRepair_IsFreeHeals20CappedEmitsRepairEventAndLimitsOncePerTurn()
        {
            var state = CreateMainPhaseState(PlayerId.Player, power: 2, gold: 0);
            var r320 = CreateR320("r320", PlayerId.Player, new TileCoord(1, 0));
            var target = CreateRobot("robot-back", PlayerId.Player, new TileCoord(1, 1), maxHp: 30, currentHp: 5);
            state.PlayerBoard.Place(r320.Position, r320);
            state.PlayerBoard.Place(target.Position, target);
            var resourceEventsBefore = state.ResourceChangeEvents.Count;

            ActiveEffectService.Activate(state, PlayerId.Player, r320.Position, r320.RuntimeId);

            // 2026-12-06: the repair is free; no resource is spent and no resource-change event is recorded.
            Assert.That(state.Player.Resources.Power, Is.EqualTo(2));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(resourceEventsBefore));
            Assert.That(target.CurrentHp, Is.EqualTo(25));
            Assert.That(r320.LastActiveEffectTurnNumber, Is.EqualTo(state.TurnNumber));
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, r320.Position), Is.False);

            Assert.That(state.ValuePopupEvents.Count, Is.EqualTo(1));
            Assert.That(state.ValuePopupEvents[0].IsHealing, Is.True);
            Assert.That(state.ValuePopupEvents[0].Amount, Is.EqualTo(20));
            Assert.That(state.ValuePopupEvents[0].SourceCardId, Is.EqualTo(R320Rules.CardId));
            Assert.That(state.ValuePopupEvents[0].RuntimeId, Is.EqualTo(target.RuntimeId));

            Assert.That(state.AreaSpellEffectEvents.Count, Is.EqualTo(1));
            Assert.That(state.AreaSpellEffectEvents[0].EffectId, Is.EqualTo(R320Rules.RepairEffectId));
            Assert.That(state.AreaSpellEffectEvents[0].TargetCoords, Is.EqualTo(new[] { r320.Position, target.Position }));

            // Duplicate activation in same turn is rejected
            Assert.Throws<InvalidOperationException>(() =>
                ActiveEffectService.Activate(state, PlayerId.Player, r320.Position, r320.RuntimeId));

            // Next owner turn refreshes and caps healing at MaxHp (25 -> 30 = +5)
            state.RestoreRuntimeState(state.TurnNumber + 2, PlayerId.Player, PhaseType.Main);
            state.ClearValuePopupEvents();
            state.ClearAreaSpellEffectEvents();
            Assert.That(ActiveEffectService.CanActivate(state, PlayerId.Player, r320.Position), Is.True);

            ActiveEffectService.Activate(state, PlayerId.Player, r320.Position, r320.RuntimeId);
            Assert.That(target.CurrentHp, Is.EqualTo(30));
            Assert.That(state.Player.Resources.Power, Is.EqualTo(2));
            Assert.That(state.ValuePopupEvents[0].Amount, Is.EqualTo(5));
        }

        [Test]
        public void ActiveRepair_IsUsableWithNoResourcesAndSpendsNothing()
        {
            var state = CreateMainPhaseState(PlayerId.Player, power: 0, gold: 0);
            var r320 = CreateR320("r320", PlayerId.Player, new TileCoord(0, 1));
            var target = CreateRobot("robot-front", PlayerId.Player, new TileCoord(0, 0), maxHp: 30, currentHp: 10);
            state.PlayerBoard.Place(r320.Position, r320);
            state.PlayerBoard.Place(target.Position, target);
            var resourceEventsBefore = state.ResourceChangeEvents.Count;

            // 2026-12-06: no Power/Gold needed.
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.Player, r320.Position), Is.True);
            Assert.That(ActiveEffectService.GetCostFailureMessage(state, PlayerId.Player, r320.Position), Is.Empty);
            Assert.That(ActiveEffectService.CanActivate(state, PlayerId.Player, r320.Position), Is.True);
            ActiveEffectService.Activate(state, PlayerId.Player, r320.Position, r320.RuntimeId);
            Assert.That(state.Player.Resources.Power, Is.EqualTo(0));
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(0));
            Assert.That(target.CurrentHp, Is.EqualTo(30));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(resourceEventsBefore));
        }

        [Test]
        public void ActiveRepair_BlockedByStatusDebuffsAndAiOnlyTriggersWhenDamaged()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();

            // Full HP: AI should not waste its once-per-turn Repair (free since 2026-12-06)
            var fullState = CreateMainPhaseState(PlayerId.AI, power: 3, gold: 0);
            while (fullState.AI.Hand.Count > 0)
            {
                var card = fullState.AI.Hand.Cards[0];
                fullState.AI.Hand.Remove(card.CardId, card.RuntimeId);
            }
            var fullR320 = CreateR320("ai-r320-full", PlayerId.AI, new TileCoord(1, 1));
            var fullRobot = CreateRobot("ai-robot-full", PlayerId.AI, new TileCoord(1, 0), maxHp: 50, currentHp: 50);
            fullState.AIBoard.Place(new TileCoord(2, 0), new BuildingState("ai-guard-full", "RobotFactory", PlayerId.AI, new TileCoord(2, 0), false, 0, 50));
            fullState.AIBoard.Place(fullR320.Position, fullR320);
            fullState.AIBoard.Place(fullRobot.Position, fullRobot);
            var fullAiService = new AiDecisionService(provider);
            var fullFlow = CreateFlow(provider);
            fullFlow.RestoreBattleState(fullState);
            var usedRepairWhenFull = false;
            for (var step = 0; step < 8 && !fullState.IsEnded && fullState.ActivePlayerId == PlayerId.AI; step++)
            {
                var cmd = fullAiService.GetNextCommand(fullState);
                if (cmd is ActivateEffectCommand) usedRepairWhenFull = true;
                if (cmd is EndTurnCommand) break;
                fullFlow.ExecuteCommand(PlayerId.AI, cmd);
            }
            Assert.That(usedRepairWhenFull, Is.False);

            // Damaged Robot: AI uses R-320 Repair to heal it (+20 HP)
            var state = CreateMainPhaseState(PlayerId.AI, power: 3, gold: 0);
            while (state.AI.Hand.Count > 0)
            {
                var card = state.AI.Hand.Cards[0];
                state.AI.Hand.Remove(card.CardId, card.RuntimeId);
            }
            var r320 = CreateR320("ai-r320", PlayerId.AI, new TileCoord(1, 1));
            var allyRobot = CreateRobot("ai-robot", PlayerId.AI, new TileCoord(1, 0), maxHp: 50, currentHp: 26);
            state.AIBoard.Place(new TileCoord(2, 0), new BuildingState("ai-guard", "RobotFactory", PlayerId.AI, new TileCoord(2, 0), false, 0, 50));
            state.AIBoard.Place(r320.Position, r320);
            state.AIBoard.Place(allyRobot.Position, allyRobot);
            var damagedAiService = new AiDecisionService(provider);
            var flow = CreateFlow(provider);
            flow.RestoreBattleState(state);
            var usedRepairWhenDamaged = false;
            for (var step = 0; step < 8 && !state.IsEnded && state.ActivePlayerId == PlayerId.AI; step++)
            {
                var cmd = damagedAiService.GetNextCommand(state);
                if (cmd is ActivateEffectCommand) usedRepairWhenDamaged = true;
                if (cmd is EndTurnCommand) break;
                flow.ExecuteCommand(PlayerId.AI, cmd);
            }
            Assert.That(usedRepairWhenDamaged, Is.True);
            Assert.That(allyRobot.CurrentHp, Is.EqualTo(46));

            // Blocked by Stun / Freeze / Erasure
            state.RestoreRuntimeState(state.TurnNumber + 2, PlayerId.AI, PhaseType.Main);
            r320.ApplyStun(1);
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.AI, r320.Position), Is.False);
            r320.ClearActionDebuffs();

            r320.ApplyFreeze(1);
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.AI, r320.Position), Is.False);
            r320.ClearActionDebuffs();

            r320.ApplyErasure();
            Assert.That(ActiveEffectService.CanOfferActivation(state, PlayerId.AI, r320.Position), Is.False);

            // Formatting checks
            var activeText = CombatLogFormatter.FormatActiveEffect(PlayerId.Player, R320Rules.CardId, new TileCoord(1, 0), _ => "R-320");
            // 2026-11-30/12-06: the heal is logged once, by its own heal line; the free activation line is bare.
            Assert.That(activeText, Is.EqualTo("플레이어의 R-320(1,0) 액티브 발동"));
            var healText = BattleCombatLogEntryFormatter.Format(new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.Healing,
                SourceOwnerId = PlayerId.Player,
                TargetOwnerId = PlayerId.Player,
                SourceCardId = R320Rules.CardId,
                TargetCardId = "A-111",
                ValueCause = BattleValueChangeCause.Spell,
                Amount = 20,
                TargetHpHistory = new System.Collections.Generic.List<int> { 10, 30 }
            }, id => id);
            Assert.That(healText, Does.Contain("R-320 효과로"));
        }

        private static BattleFlowController CreateFlow(ICardDefinitionProvider provider) =>
            new BattleFlowController(
                new BattleSetupService(),
                new MulliganService(),
                new TurnStartService(),
                new BattleCommandProcessor(
                    new PlayCardService(provider),
                    new SpellService(provider),
                    new MoveService(),
                    new AttackService(),
                    new EndTurnService()));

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

        private static UnitState CreateR320(string runtimeId, PlayerId owner, TileCoord coord) =>
            new UnitState(runtimeId, R320Rules.CardId, owner, coord, AttackType.Melee, 3, 10, true, false, 0,
                races: new[] { UnitRace.Robot });

        private static UnitState CreateRobot(string runtimeId, PlayerId owner, TileCoord coord, int maxHp, int currentHp)
        {
            var robot = new UnitState(runtimeId, "A-111", owner, coord, AttackType.Melee, 13, maxHp, true, true, 1,
                races: new[] { UnitRace.Robot });
            robot.CurrentHp = currentHp;
            return robot;
        }
    

        // Bug 2026-11-30: online, the empty-impact fallback marked the repair's first target (R-320's own
        // tile) as damaged, so R-320 played BeAttacked right after repairing.
        [Test]
        public void OnlineRepair_HasNoDamageImpactOnR320OrTheHealedRobot()
        {
            var root = new GameObject("R320OnlineRepairTest");
            root.SetActive(false);
            try
            {
                var bootstrapper = root.AddComponent<BattleBootstrapper>();
                var flow = new BattleFlowController();
                var gateway = new Project333.Runtime.Application.Gateways.LocalBattleGateway(flow);
                var deck = Enumerable.Repeat("unknown", 20).ToArray();
                gateway.StartBattle(new BattleSetupRequest(deck, deck, PlayerId.Player));
                typeof(BattleBootstrapper).GetField("_battleGateway",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(bootstrapper, gateway);
                var source = TileCoordDto.FromDomain(new TileCoord(1, 0));
                var robot = TileCoordDto.FromDomain(new TileCoord(1, 1));
                var repair = new BattleEventDto
                {
                    EventType = BattleEventType.AreaSpellEffectTriggered, EffectId = R320Rules.RepairEffectId,
                    CardId = R320Rules.CardId, SourceCardId = R320Rules.CardId, SourceOwnerId = PlayerId.Player,
                    TargetOwnerId = PlayerId.Player, TargetCoord = source,
                    TargetCoords = new System.Collections.Generic.List<TileCoordDto> { source, robot }
                };
                var heal = new BattleEventDto
                {
                    EventType = BattleEventType.HealingApplied, TargetOwnerId = PlayerId.Player, TargetCoord = robot,
                    RuntimeId = "robot", SourceCardId = R320Rules.CardId, Amount = 20, HpBefore = 5, HpAfter = 25,
                    ValueCause = BattleValueChangeCause.Spell
                };
                var request = typeof(BattleBootstrapper).GetMethod("BuildOnlineImpactAnimationRequest",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(bootstrapper, new object[] { R320Rules.CardId, repair, new[] { repair, heal } });
                Assert.That(request.GetType().GetProperty("SpellEffectId").GetValue(request), Is.EqualTo(R320Rules.RepairEffectId));
                var impacts = (System.Collections.IEnumerable)request.GetType().GetProperty("Impacts").GetValue(request);
                Assert.That(impacts.Cast<object>(), Is.Empty, "A repair has no damage impact: no BeAttacked.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
