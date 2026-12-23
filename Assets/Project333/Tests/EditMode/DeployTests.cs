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
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class DeployTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            for (var i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void Deploy_OnlyTriggersWhenSummonedFromHand_NotEffectSummon()
        {
            var provider = LoadRealProvider();
            var state = CreateMainState();
            var enemyCoord = new TileCoord(0, 0);
            var enemy = new UnitState(
                "enemy-weak", "Skeleton", PlayerId.AI, enemyCoord,
                AttackType.Melee, 10, 10, true, false, 0, races: new[] { UnitRace.Undead });
            state.AIBoard.Place(enemyCoord, enemy);
            var masterHpBefore = state.AI.Master.CurrentHp;

            // Summoning directly through SummonService (effect summon) must NOT trigger Deploy.
            var definition = (UnitCardDefinition)provider.GetRequired(AssassinRules.CardId);
            var summoned = new UnitState(
                "effect-summoned-assassin",
                definition.CardId,
                PlayerId.Player,
                new TileCoord(1, 0),
                definition.AttackType,
                definition.Attack,
                definition.Health,
                definition.CanMove,
                definition.CanAttackOnSummon,
                definition.SciencePowerUpkeep);
            new SummonService().Summon(state, PlayerId.Player, summoned, new TileCoord(1, 0));

            Assert.That(summoned.IsAlive, Is.True);
            Assert.That(summoned.IsHiding, Is.False);
            Assert.That(enemy.IsAlive, Is.True);
            Assert.That(enemy.CurrentHp, Is.EqualTo(10));
            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(masterHpBefore));
            Assert.That(state.ValuePopupEvents, Is.Empty);
        }

        [Test]
        public void Deploy_ResolvesBeforeSummonTrap_SoDeployKillsAndMasterAssassinKeepsGoldEvenWhenKilledBySummonTrap()
        {
            var provider = LoadRealProvider();

            // Case 1: Assassin (10 HP) vs AI's SummonTrap (20 dmg) -> Deploy (4-2) kills 10 HP enemy BEFORE SummonTrap (4-3) kills Assassin.
            var state1 = CreateMainState();
            var victimCoord1 = new TileCoord(0, 0);
            state1.AIBoard.Place(victimCoord1, new UnitState(
                "enemy-10", "Goblin", PlayerId.AI, victimCoord1,
                AttackType.Melee, 10, 10, true, false, 0));
            state1.AI.Resources.Add(new ResourceSet(0, 0, 0, 5));
            state1.ArmedTraps.Add(new ArmedTrapState(
                "trap-summon-1",
                PlayerId.AI,
                SummonTrapCardRules.CardId,
                TrapTriggerType.EnemyUnitSummoned,
                TrapEffectType.DamageSummonedUnitPhysical,
                new ResourceSet(0, 0, 0, 1),
                installedTurn: 1,
                upgradeLevel: 0,
                isTemporaryReplicate: false,
                effectAmount: 20));
            state1.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state1.Player.Hand.Add(AssassinRules.CardId);
            state1.ClearValuePopupEvents();
            state1.ClearTrapEvents();

            var assassin = new PlayCardService(provider).PlayUnitCard(
                state1,
                PlayerId.Player,
                AssassinRules.CardId,
                new TileCoord(1, 0),
                hasDeployTarget: true,
                deployTargetOwnerId: PlayerId.AI,
                deployTargetCoord: victimCoord1);

            Assert.That(state1.AIBoard.GetOccupant(victimCoord1), Is.Null, "Deploy must resolve before SummonTrap kills the Assassin.");
            Assert.That(assassin.IsAlive, Is.False, "SummonTrap resolves at step 4-3 and kills the 10 HP Assassin.");
            Assert.That(state1.PlayerBoard.GetOccupant(new TileCoord(1, 0)), Is.Null);
            Assert.That(state1.TrapEvents.Count, Is.EqualTo(1));
            var deployIdx = state1.ValuePopupEvents.ToList().FindIndex(e => e.Cause == BattleValueChangeCause.Deploy);
            var trapIdx = state1.ValuePopupEvents.ToList().FindIndex(e => e.SourceCardId == SummonTrapCardRules.CardId);
            Assert.That(deployIdx, Is.GreaterThanOrEqualTo(0));
            Assert.That(trapIdx, Is.GreaterThan(deployIdx), "Deploy damage must be recorded before SummonTrap damage.");

            // Case 2: MasterAssassin (20 HP) vs AI's SummonTrap (20 dmg) -> Deploy kills 30 HP enemy AND grants +1 Gold before SummonTrap kills MasterAssassin.
            var state2 = CreateMainState();
            var victimCoord2 = new TileCoord(0, 0);
            state2.AIBoard.Place(victimCoord2, new UnitState(
                "enemy-30", "Goblin", PlayerId.AI, victimCoord2,
                AttackType.Melee, 10, 30, true, false, 0));
            state2.AI.Resources.Add(new ResourceSet(0, 0, 0, 5));
            state2.ArmedTraps.Add(new ArmedTrapState(
                "trap-summon-2",
                PlayerId.AI,
                SummonTrapCardRules.CardId,
                TrapTriggerType.EnemyUnitSummoned,
                TrapEffectType.DamageSummonedUnitPhysical,
                new ResourceSet(0, 0, 0, 1),
                installedTurn: 1,
                upgradeLevel: 0,
                isTemporaryReplicate: false,
                effectAmount: 20));
            state2.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            var goldBefore = state2.Player.Resources.Gold;
            state2.Player.Hand.Add(MasterAssassinRules.CardId);

            var masterAssassin = new PlayCardService(provider).PlayUnitCard(
                state2,
                PlayerId.Player,
                MasterAssassinRules.CardId,
                new TileCoord(1, 0),
                hasDeployTarget: true,
                deployTargetOwnerId: PlayerId.AI,
                deployTargetCoord: victimCoord2);

            Assert.That(state2.AIBoard.GetOccupant(victimCoord2), Is.Null);
            Assert.That(masterAssassin.IsAlive, Is.False);
            Assert.That(state2.Player.Resources.Gold, Is.EqualTo(goldBefore + 1), "MasterAssassin keeps its Deploy kill +1 Gold even when SummonTrap kills it at 4-3.");
        }

        [Test]
        public void Deploy_DoesNotTriggerWhenSummonedUnitIsSilencedBeforeStep4_2()
        {
            var state = CreateMainState();
            var enemyCoord = new TileCoord(0, 0);
            var enemy = new UnitState(
                "enemy-unit", "Skeleton", PlayerId.AI, enemyCoord,
                AttackType.Melee, 10, 10, true, false, 0);
            state.AIBoard.Place(enemyCoord, enemy);

            var silencedAssassin = new UnitState(
                "silenced-assn", AssassinRules.CardId, PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 25, 10, true, false, 0);
            state.PlayerBoard.Place(silencedAssassin.Position, silencedAssassin);
            silencedAssassin.ApplyErasure();

            DeployEffectService.Resolve(
                state,
                silencedAssassin,
                hasDeployTarget: true,
                deployTargetOwnerId: PlayerId.AI,
                deployTargetCoord: enemyCoord);

            Assert.That(enemy.IsAlive, Is.True);
            Assert.That(enemy.CurrentHp, Is.EqualTo(10));
            Assert.That(state.ValuePopupEvents, Is.Empty);
        }

        [Test]
        public void Deploy_TargetLegality_IncludesAlliedAndEnemyUnitsAndMasters_ExcludesBuildingsHidingSealboundAndSelf()
        {
            var state = CreateMainState();
            var allyUnit = new UnitState("ally-u", "Goblin", PlayerId.Player, new TileCoord(0, 0), AttackType.Melee, 10, 20, true, false, 0);
            var allyHidden = new UnitState("ally-h", "StealthBomber", PlayerId.Player, new TileCoord(1, 0), AttackType.Ranged, 40, 4, true, false, 0, hasHiding: true);
            var allySealed = new UnitState("ally-s", "Goblin", PlayerId.Player, new TileCoord(3, 0), AttackType.Melee, 10, 20, true, false, 0);
            allySealed.EnterSealbound(2);
            var allyBuilding = new BuildingState("ally-b", "PowerPlant", PlayerId.Player, new TileCoord(4, 0), false, 0, 20);
            state.PlayerBoard.Place(allyUnit.Position, allyUnit);
            state.PlayerBoard.Place(allyHidden.Position, allyHidden);
            state.PlayerBoard.Place(allySealed.Position, allySealed);
            state.PlayerBoard.Place(allyBuilding.Position, allyBuilding);

            var enemyUnit = new UnitState("enemy-u", "Goblin", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 10, 20, true, false, 0);
            var enemyHidden = new UnitState("enemy-h", "StealthBomber", PlayerId.AI, new TileCoord(1, 0), AttackType.Ranged, 40, 4, true, false, 0, hasHiding: true);
            var enemySealed = new UnitState("enemy-s", "Goblin", PlayerId.AI, new TileCoord(3, 0), AttackType.Melee, 10, 20, true, false, 0);
            enemySealed.EnterSealbound(2);
            var enemyBuilding = new BuildingState("enemy-b", "PowerPlant", PlayerId.AI, new TileCoord(4, 0), false, 0, 20);
            state.AIBoard.Place(enemyUnit.Position, enemyUnit);
            state.AIBoard.Place(enemyHidden.Position, enemyHidden);
            state.AIBoard.Place(enemySealed.Position, enemySealed);
            state.AIBoard.Place(enemyBuilding.Position, enemyBuilding);

            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.Player, allyUnit.Position), Is.True);
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.Player, state.Player.Master.Position), Is.True);
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.AI, enemyUnit.Position), Is.True);
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.AI, state.AI.Master.Position), Is.True);

            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.Player, allyHidden.Position), Is.False, "Allied Hiding is excluded.");
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.Player, allySealed.Position), Is.False);
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.Player, allyBuilding.Position), Is.False);
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.AI, enemyHidden.Position), Is.False);
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.AI, enemySealed.Position), Is.False);
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.AI, enemyBuilding.Position), Is.False);
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.AI, new TileCoord(4, 1)), Is.False, "Empty tile is excluded.");
            Assert.That(DeployRules.IsLegalTarget(state, PlayerId.Player, AssassinRules.CardId, PlayerId.Player, allyUnit.Position, excludedRuntimeId: allyUnit.RuntimeId), Is.False, "Self is excluded.");
        }

        [Test]
        public void Deploy_RejectsMissingOrIllegalTargetWithoutSpendingResourcesOrHandCard()
        {
            var provider = LoadRealProvider();
            var state = CreateMainState();
            var buildingCoord = new TileCoord(4, 0);
            state.AIBoard.Place(buildingCoord, new BuildingState("enemy-b", "PowerPlant", PlayerId.AI, buildingCoord, false, 0, 20));
            state.Player.Resources.Add(new ResourceSet(0, 6, 0, 0));
            var qiBefore = state.Player.Resources.Qi;
            var card = state.Player.Hand.Add(AssassinRules.CardId);
            var handCountBefore = state.Player.Hand.Count;

            var playService = new PlayCardService(provider);

            // Missing target while Masters are legal targets -> rejected before spend.
            Assert.Throws<InvalidOperationException>(() =>
                playService.PlayUnitCard(state, PlayerId.Player, AssassinRules.CardId, new TileCoord(1, 0), card.RuntimeId));
            Assert.That(state.Player.Resources.Qi, Is.EqualTo(qiBefore));
            Assert.That(state.Player.Hand.Count, Is.EqualTo(handCountBefore));
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(1, 0)), Is.Null);

            // Illegal Building target -> rejected before spend.
            Assert.Throws<InvalidOperationException>(() =>
                playService.PlayUnitCard(state, PlayerId.Player, AssassinRules.CardId, new TileCoord(1, 0), card.RuntimeId,
                    hasDeployTarget: true, deployTargetOwnerId: PlayerId.AI, deployTargetCoord: buildingCoord));
            Assert.That(state.Player.Resources.Qi, Is.EqualTo(qiBefore));
            Assert.That(state.Player.Hand.Count, Is.EqualTo(handCountBefore));
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(1, 0)), Is.Null);
        }

        [Test]
        public void Deploy_AllowsSummonWithoutTargetWhenNoLegalTargetExistsOnBoard()
        {
            var provider = LoadRealProvider();
            var state = CreateMainState();
            // Remove Masters from the boards and place only Buildings / Hiding / Sealbound so zero legal Deploy targets exist.
            state.PlayerBoard.Remove(state.Player.Master.Position);
            state.AIBoard.Remove(state.AI.Master.Position);
            var sealedUnit = new UnitState("enemy-sealed", "Goblin", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, 10, 20, true, false, 0);
            sealedUnit.EnterSealbound(2);
            state.AIBoard.Place(sealedUnit.Position, sealedUnit);
            state.AIBoard.Place(new TileCoord(2, 0), new UnitState("enemy-hidden", "StealthBomber", PlayerId.AI, new TileCoord(2, 0), AttackType.Ranged, 40, 4, true, false, 0, hasHiding: true));
            state.AIBoard.Place(new TileCoord(0, 0), new BuildingState("enemy-b", "PowerPlant", PlayerId.AI, new TileCoord(0, 0), false, 0, 20));
            state.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state.Player.Hand.Add(AssassinRules.CardId);

            Assert.That(DeployRules.HasAnyLegalTarget(state, PlayerId.Player, AssassinRules.CardId), Is.False);

            var summoned = new PlayCardService(provider).PlayUnitCard(
                state, PlayerId.Player, AssassinRules.CardId, new TileCoord(1, 0), hasDeployTarget: false);

            Assert.That(summoned.IsAlive, Is.True);
            Assert.That(summoned.IsHiding, Is.False);
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(1, 0)), Is.SameAs(summoned));
        }

        [Test]
        public void Deploy_AppliesDefenseInvincibleDrained_AndUpgradesDoNotChangeDeployDamage()
        {
            var provider = LoadRealProvider();
            var lv3Provider = new FixedUpgradeProvider(3);

            // Physical defense 10 reduces MasterAssassin's 30 physical Deploy to 20, and Lv.3 gives +6/+6 stats only (Deploy stays 30).
            var state = CreateMainState();
            var armoredCoord = new TileCoord(0, 0);
            var armored = new UnitState("enemy-armored", "Troll", PlayerId.AI, armoredCoord, AttackType.Melee, 20, 60, true, false, 0, physicalDefense: 10);
            state.AIBoard.Place(armoredCoord, armored);
            state.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state.Player.Hand.Add(MasterAssassinRules.CardId);

            var lv3Ma = new PlayCardService(provider, new SummonService(), lv3Provider).PlayUnitCard(
                state, PlayerId.Player, MasterAssassinRules.CardId, new TileCoord(1, 0),
                hasDeployTarget: true, deployTargetOwnerId: PlayerId.AI, deployTargetCoord: armoredCoord);

            Assert.That(lv3Ma.Attack, Is.EqualTo(MasterAssassinRules.BaseAttack + 6));
            Assert.That(lv3Ma.MaxHp, Is.EqualTo(MasterAssassinRules.BaseHealth + 6));
            Assert.That(armored.CurrentHp, Is.EqualTo(40), "30 Deploy physical damage - 10 physical defense = 20 damage (not boosted by Lv.3).");
            Assert.That(lv3Ma.IsHiding, Is.False);

            // Drained unit takes 3x Deploy physical damage (10 * 3 = 30 -> kills 30 HP drained robot and Assassin hides).
            var drainedCoord = new TileCoord(1, 0);
            var drained = new UnitState("enemy-drained", "A-111", PlayerId.AI, drainedCoord, AttackType.Melee, 10, 30, true, false, 0, physicalDefense: 10);
            drained.IsDrained = true;
            state.AIBoard.Place(drainedCoord, drained);
            state.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state.Player.Hand.Add(AssassinRules.CardId);

            var lv3Assassin = new PlayCardService(provider, new SummonService(), lv3Provider).PlayUnitCard(
                state, PlayerId.Player, AssassinRules.CardId, new TileCoord(3, 0),
                hasDeployTarget: true, deployTargetOwnerId: PlayerId.AI, deployTargetCoord: drainedCoord);

            Assert.That(state.AIBoard.GetOccupant(drainedCoord), Is.Null);
            Assert.That(lv3Assassin.IsHiding, Is.True);
        }

        [Test]
        public void Deploy_TooltipsEffectFormattingAndCombatLog_SupportKoreanAndEnglish()
        {
            var provider = LoadRealProvider();
            var assassinDef = provider.GetRequired(AssassinRules.CardId);

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            var koTooltips = OccupantSpecialEffectTooltipCatalog.Build(assassinDef);
            Assert.That(koTooltips.Any(t => t.Title == "출정" && t.Description.Contains("손패")), Is.True);
            Assert.That(koTooltips.Any(t => t.Title == "은신"), Is.True);
            Assert.That(OwnedCardEffectTextFormatter.Format(AssassinRules.EffectText), Does.Contain("<color=" + OwnedCardEffectTextFormatter.KeywordColor + ">출정</color>"));

            var logEntry = new BattleCombatLogEntryDto
            {
                Sequence = 1,
                EntryType = BattleCombatLogEntryType.Damage,
                SourceOwnerId = PlayerId.Player,
                TargetOwnerId = PlayerId.AI,
                SourceCardId = AssassinRules.CardId,
                TargetCardId = "Goblin",
                Amount = 10,
                DamageType = DamageType.Physical,
                ValueCause = BattleValueChangeCause.Deploy,
                TargetHpHistory = new List<int> { 10, 0 },
                TargetRemoved = true,
            };
            var koLine = BattleCombatLogEntryFormatter.Format(logEntry, id => id == AssassinRules.CardId ? "살수" : "고블린");
            Assert.That(koLine, Does.Contain("살수의 출정 효과"));
            var koRows = CombatLogCompactRowModel.BuildRows(new[] { logEntry }, Array.Empty<string>(), id => id == AssassinRules.CardId ? "살수" : "고블린");
            Assert.That(koRows.Single().PrimaryText, Does.Contain("살수 (출정)"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var enTooltips = OccupantSpecialEffectTooltipCatalog.Build(assassinDef);
            Assert.That(enTooltips.Any(t => t.Title == "Deploy" && t.Description.Contains("hand")), Is.True);
            Assert.That(OwnedCardEffectTextFormatter.Format("Deploy: Deal 10 physical damage to a chosen unit."), Does.Contain("<color=" + OwnedCardEffectTextFormatter.KeywordColor + ">Deploy</color>"));
            var enLine = BattleCombatLogEntryFormatter.Format(logEntry, id => id == AssassinRules.CardId ? "Assassin" : "Goblin");
            Assert.That(enLine, Does.Contain("Assassin's Deploy"));
            var enRows = CombatLogCompactRowModel.BuildRows(new[] { logEntry }, Array.Empty<string>(), id => id == AssassinRules.CardId ? "Assassin" : "Goblin");
            Assert.That(enRows.Single().PrimaryText, Does.Contain("Assassin (Deploy)"));
        }

        [Test]
        public void Deploy_OnlineBattleGateway_TranslatesDeployTargetOwnerForSeat1AndSeat2()
        {
            var sender1 = new CapturingMessageSender();
            var seat1Gateway = new OnlineBattleGateway("m1", "tok1", PlayerId.Player, sender1);
            seat1Gateway.ExecuteCommand(PlayerId.Player, new PlayUnitCardCommand(
                AssassinRules.CardId, new TileCoord(1, 0), "hand-1",
                hasDeployTarget: true, deployTargetOwnerId: PlayerId.AI, deployTargetCoord: new TileCoord(2, 1)));

            Assert.That(sender1.Messages.Count, Is.EqualTo(1));
            Assert.That(sender1.Messages[0].HasDeployTarget, Is.True);
            Assert.That(sender1.Messages[0].DeployTargetOwnerId, Is.EqualTo(PlayerId.AI));
            Assert.That(sender1.Messages[0].DeployTargetCoord.ToDomain(), Is.EqualTo(new TileCoord(2, 1)));

            // Seat 2 (localPlayerId == AI): local PlayerId.AI means enemy Seat 1 (PlayerId.Player) on the server!
            var sender2 = new CapturingMessageSender();
            var seat2Gateway = new OnlineBattleGateway("m1", "tok2", PlayerId.AI, sender2);
            seat2Gateway.ExecuteCommand(PlayerId.Player, new PlayUnitCardCommand(
                MasterAssassinRules.CardId, new TileCoord(0, 1), "hand-2",
                hasDeployTarget: true, deployTargetOwnerId: PlayerId.AI, deployTargetCoord: new TileCoord(3, 0)));

            Assert.That(sender2.Messages.Count, Is.EqualTo(1));
            Assert.That(sender2.Messages[0].ActorId, Is.EqualTo(PlayerId.AI));
            Assert.That(sender2.Messages[0].HasDeployTarget, Is.True);
            Assert.That(sender2.Messages[0].DeployTargetOwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(sender2.Messages[0].DeployTargetCoord.ToDomain(), Is.EqualTo(new TileCoord(3, 0)));
        }

        [Test]
        public void Deploy_AiPlanner_TargetsKillableEnemyUnitForStealth_AndFindsMasterDeployLethal()
        {
            var provider = LoadRealProvider();

            // Case 1: AI has Assassin in hand; enemy has a 10 HP unit -> AI summons Assassin targeting the 10 HP unit to kill & hide.
            var stateKill = CreateMainState();
            stateKill.RestoreRuntimeState(5, PlayerId.AI, PhaseType.Main);
            var weakCoord = new TileCoord(1, 0);
            stateKill.PlayerBoard.Place(weakCoord, new UnitState("pl-weak", "Skeleton", PlayerId.Player, weakCoord, AttackType.Melee, 10, 10, true, false, 0));
            ClearHand(stateKill.AI.Hand);
            stateKill.AI.Hand.Add(AssassinRules.CardId);
            stateKill.AI.Resources.Add(new ResourceSet(0, 4, 0, 0));

            var planner = new AiDecisionService(provider, new TargetingService(), ZeroCardUpgradeLevelProvider.Instance,
                AiSearchOptions.CreatePhaseTwoNeural(model: null));
            var cmd = planner.GetNextCommand(stateKill) as PlayUnitCardCommand;

            Assert.That(cmd, Is.Not.Null);
            Assert.That(cmd.CardId, Is.EqualTo(AssassinRules.CardId));
            Assert.That(cmd.HasDeployTarget, Is.True);
            Assert.That(cmd.DeployTargetOwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(cmd.DeployTargetCoord, Is.EqualTo(weakCoord));

            // Case 2: Enemy Master is at 25 HP; AI has MasterAssassin (30 Deploy physical damage) -> AI finds direct lethal!
            var stateLethal = CreateMainState();
            stateLethal.RestoreRuntimeState(8, PlayerId.AI, PhaseType.Main);
            DamageResolutionRules.ApplyEffectDamage(stateLethal.Player.Master, stateLethal.Player.Master.CurrentHp - 25, DamageType.Fixed);
            ClearHand(stateLethal.AI.Hand);
            stateLethal.AI.Hand.Add(MasterAssassinRules.CardId);
            stateLethal.AI.Resources.Add(new ResourceSet(0, 7, 0, 0));

            var lethalCmd = planner.GetNextCommand(stateLethal) as PlayUnitCardCommand;

            Assert.That(lethalCmd, Is.Not.Null);
            Assert.That(lethalCmd.CardId, Is.EqualTo(MasterAssassinRules.CardId));
            Assert.That(lethalCmd.HasDeployTarget, Is.True);
            Assert.That(lethalCmd.DeployTargetOwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(lethalCmd.DeployTargetCoord, Is.EqualTo(stateLethal.Player.Master.Position));
        }

        [Test]
        public void Deploy_BattlePlayerInputController_TwoStepSelectionCommitsOrCancelsCleanly()
        {
            var provider = LoadRealProvider();
            var root = Track(new GameObject("DeployInputTest"));
            var controller = root.AddComponent<BattlePlayerInputController>();
            var bootstrapper = root.AddComponent<BattleBootstrapper>();
            var boardPresenter = root.AddComponent<BoardPresenter>();
            var handPresenter = root.AddComponent<HandPresenter>();

            var playerTiles = CreateBoardTiles(root.transform, PlayerId.Player);
            var aiTiles = CreateBoardTiles(root.transform, PlayerId.AI);
            SetPrivateField(boardPresenter, "_playerTileViews", playerTiles);
            SetPrivateField(boardPresenter, "_aiTileViews", aiTiles);

            var handCardObject = Track(new GameObject("HandCard0", typeof(RectTransform)));
            var handCardView = handCardObject.AddComponent<HandCardView>();
            handCardView.Configure(0);
            SetPrivateField(handPresenter, "_handCardViews", new[] { handCardView });

            var flow = new BattleFlowController(
                new BattleSetupService(),
                new MulliganService(),
                new TurnStartService(),
                new BattleCommandProcessor(
                    new PlayCardService(provider),
                    new SpellService(provider),
                    new MoveService(),
                    new AttackService(),
                    new EndTurnService()));
            var deck = Enumerable.Repeat(AssassinRules.CardId, 33).ToList();
            flow.StartBattle(new BattleSetupRequest(deck, deck, PlayerId.Player));
            flow.PassMulligan(PlayerId.Player);
            flow.ResolveTurnStart();
            var state = flow.CurrentBattleState;
            state.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            ClearHand(state.Player.Hand);
            var handCard = state.Player.Hand.Add(AssassinRules.CardId);

            var victimCoord = new TileCoord(0, 0);
            state.AIBoard.Place(victimCoord, new UnitState("enemy-weak", "Goblin", PlayerId.AI, victimCoord, AttackType.Melee, 10, 10, true, false, 0));
            var buildingCoord = new TileCoord(4, 0);
            state.AIBoard.Place(buildingCoord, new BuildingState("enemy-bldg", "PowerPlant", PlayerId.AI, buildingCoord, false, 0, 20));
            var hiddenCoord = new TileCoord(3, 0);
            state.AIBoard.Place(hiddenCoord, new UnitState("enemy-hidden", "StealthBomber", PlayerId.AI, hiddenCoord, AttackType.Ranged, 40, 4, true, false, 0, hasHiding: true));

            SetPrivateField(bootstrapper, "_battleFlowController", flow);
            SetPrivateField(bootstrapper, "_battleGateway", new LocalBattleGateway(flow));
            SetPrivateField(bootstrapper, "_autoRunAiTurns", false);
            SetPrivateField(bootstrapper, "_animateAttackSequences", false);
            SetPrivateField(bootstrapper, "_cardDefinitionProvider", provider);
            SetPrivateField(controller, "_battleBootstrapper", bootstrapper);
            SetPrivateField(controller, "_boardPresenter", boardPresenter);
            SetPrivateField(controller, "_handPresenter", handPresenter);
            controller.RebindViews();

            handCardView.Present(AssassinRules.CardId, handCard.RuntimeId, false);
            handPresenter.SetExpanded(true);

            // Step 1: Select Assassin in hand, click empty player tile (1,0) -> enters Deploy target selection mode.
            handCardView.NotifyClicked();
            FindTile(playerTiles, new TileCoord(1, 0)).NotifyClicked();

            Assert.That(controller.IsDeployTargetSelectionMode, Is.True);
            Assert.That(handPresenter.IsExpanded, Is.False, "Hand collapses while selecting a Deploy target.");
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(1, 0)), Is.Null, "Summon must not execute until Deploy target is chosen.");
            Assert.That(FindTile(playerTiles, new TileCoord(1, 0)).HighlightState, Is.EqualTo(BattleHighlightState.Selected));
            Assert.That(FindTile(aiTiles, victimCoord).HighlightState, Is.EqualTo(BattleHighlightState.SpellTarget));
            Assert.That(FindTile(aiTiles, state.AI.Master.Position).HighlightState, Is.EqualTo(BattleHighlightState.SpellTarget));
            Assert.That(FindTile(playerTiles, state.Player.Master.Position).HighlightState, Is.EqualTo(BattleHighlightState.SpellTarget));
            Assert.That(FindTile(aiTiles, buildingCoord).HighlightState, Is.EqualTo(BattleHighlightState.None));
            Assert.That(FindTile(aiTiles, hiddenCoord).HighlightState, Is.EqualTo(BattleHighlightState.None));

            // Clicking illegal Building tile cancels Deploy target selection cleanly without summoning.
            FindTile(aiTiles, buildingCoord).NotifyClicked();
            Assert.That(controller.IsDeployTargetSelectionMode, Is.False);
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(1, 0)), Is.Null);

            // Re-enter Deploy target selection via drag onto tile (1,0) and click the legal 10 HP enemy unit -> commits summon + Deploy kill + Hiding!
            var summonPoint = RectTransformUtility.WorldToScreenPoint(null, FindTile(playerTiles, new TileCoord(1, 0)).transform.position);
            handPresenter.SetExpanded(true);
            handCardView.NotifyDragStarted(new Vector2(500f, 100f));
            handCardView.NotifyDragged(summonPoint);
            handCardView.NotifyDragEnded(summonPoint);
            Assert.That(controller.IsDeployTargetSelectionMode, Is.True);
            Assert.That(handPresenter.IsExpanded, Is.False);

            FindTile(aiTiles, victimCoord).NotifyClicked();

            Assert.That(controller.IsDeployTargetSelectionMode, Is.False);
            var summoned = state.PlayerBoard.GetOccupant(new TileCoord(1, 0));
            Assert.That(summoned, Is.Not.Null);
            Assert.That(summoned.CardId, Is.EqualTo(AssassinRules.CardId));
            Assert.That(summoned.IsHiding, Is.True);
            Assert.That(state.AIBoard.GetOccupant(victimCoord), Is.Null);
        }

        private static ICardDefinitionProvider LoadRealProvider() =>
            JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();

        private static BattleState CreateMainState()
        {
            var deck = Enumerable.Repeat(AssassinRules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }

        private static void ClearHand(HandState hand)
        {
            while (hand.Count > 0)
            {
                var card = hand.Cards[0];
                hand.Remove(card.CardId, card.RuntimeId);
            }
        }

        private GameObject Track(GameObject obj)
        {
            _createdObjects.Add(obj);
            return obj;
        }

        private static TileView[] CreateBoardTiles(Transform parent, PlayerId owner)
        {
            var tiles = new TileView[10];
            for (var index = 0; index < tiles.Length; index++)
            {
                var col = index % 5;
                var row = index / 5;
                var go = new GameObject($"Tile_{owner}_{col}_{row}", typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.sizeDelta = new Vector2(80f, 80f);
                rect.position = new Vector3(100f + col * 100f, 100f + row * 100f + (owner == PlayerId.Player ? 0f : 400f), 0f);
                var view = go.AddComponent<TileView>();
                view.Configure(owner, col, row);
                var textView = go.AddComponent<TileTextView>();
                SetPrivateField(textView, "_interactionSurfaceRoot", rect);
                tiles[index] = view;
            }
            return tiles;
        }

        private static TileView FindTile(TileView[] tiles, TileCoord coord) =>
            tiles.Single(t => t.Coord == coord);

        private static void SetPrivateField<TTarget, TValue>(TTarget target, string fieldName, TValue value)
            where TTarget : class
        {
            var field = typeof(TTarget).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new InvalidOperationException($"Field '{fieldName}' not found on {typeof(TTarget).Name}.");
            field.SetValue(target, value);
        }

        private sealed class CapturingMessageSender : IOnlineBattleMessageSender
        {
            public List<ClientBattleCommandMessage> Messages { get; } = new List<ClientBattleCommandMessage>();
            public void Send(ClientBattleCommandMessage message) => Messages.Add(message);
        }

        private sealed class FixedUpgradeProvider : ICardUpgradeLevelProvider
        {
            private readonly int _level;
            public FixedUpgradeProvider(int level) => _level = level;
            public int GetUpgradeLevel(PlayerId ownerId, string cardId) => _level;
        }
    }
}
