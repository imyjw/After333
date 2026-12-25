using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class MasterAssassinTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/MasterAssassin.asset";

        [Test]
        public void MasterAssassin_MatchesConfirmedMetadataUpgradeAndArtwork()
        {
            var jsonDatabase = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var record = jsonDatabase.Cards.Single(c => c.Id == MasterAssassinRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("살문주"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Qi, Is.EqualTo(7));
            Assert.That(record.Attack, Is.EqualTo(35));
            Assert.That(record.Health, Is.EqualTo(20));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.HasHiding, Is.False);
            Assert.That(record.SpecialEffectText, Is.EqualTo(MasterAssassinRules.SpecialEffectText));
            Assert.That(record.EffectText, Is.EqualTo(MasterAssassinRules.EffectText));
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Human }));

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(MasterAssassinRules.CardId));
            Assert.That(Resources.Load<Texture2D>("Project333/CardArtwork/MasterAssassin"), Is.Not.Null);

            var definition = jsonDatabase.CreateProvider().GetRequired(MasterAssassinRules.CardId);
            Assert.That(definition.HasDeploy, Is.True);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(MasterAssassinRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6));
            Assert.That(lv3.HpBonus, Is.EqualTo(6));
        }

        [Test]
        public void MasterAssassin_DeployKillsUnitGrantsGoldAndHiding_AndNonKillStaysRevealed()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();

            // Case 1: Deploy 30 physical damage kills a 30 HP enemy unit -> +1 Gold and enters Hiding.
            var stateKill = CreateBattleState();
            var victimCoord = new TileCoord(0, 0);
            var victim = new UnitState(
                "enemy-target", "Goblin", PlayerId.AI, victimCoord,
                AttackType.Melee, 10, 30, true, false, 0, races: new[] { UnitRace.Goblin });
            stateKill.AIBoard.Place(victimCoord, victim);
            stateKill.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            var goldBefore = stateKill.Player.Resources.Gold;
            stateKill.ClearResourceChangeEvents();

            stateKill.Player.Hand.Add(MasterAssassinRules.CardId);
            var maHidden = new PlayCardService(provider).PlayUnitCard(
                stateKill,
                PlayerId.Player,
                MasterAssassinRules.CardId,
                new TileCoord(1, 0),
                hasDeployTarget: true,
                deployTargetOwnerId: PlayerId.AI,
                deployTargetCoord: victimCoord);

            Assert.That(stateKill.AIBoard.GetOccupant(victimCoord), Is.Null);
            Assert.That(maHidden.IsAlive, Is.True);
            Assert.That(maHidden.IsHiding, Is.True);
            Assert.That(stateKill.Player.Resources.Gold, Is.EqualTo(goldBefore + 1));
            Assert.That(stateKill.ResourceChangeEvents.Count, Is.EqualTo(1));
            Assert.That(stateKill.ResourceChangeEvents[0].SourceCardId, Is.EqualTo(MasterAssassinRules.CardId));
            Assert.That(stateKill.ResourceChangeEvents[0].Gained.Gold, Is.EqualTo(1));

            // Case 2: Deploy hits enemy Master -> deals 30 physical damage, no gold and stays revealed.
            var stateNoKill = CreateBattleState();
            var masterHpBefore = stateNoKill.AI.Master.CurrentHp;
            var goldBefore2 = stateNoKill.Player.Resources.Gold;
            stateNoKill.ClearResourceChangeEvents();

            var maRevealed = SummonReadyMasterAssassin(stateNoKill, provider, new TileCoord(1, 0), PlayerId.AI, stateNoKill.AI.Master.Position);

            Assert.That(stateNoKill.AI.Master.CurrentHp, Is.EqualTo(masterHpBefore - MasterAssassinRules.DeployPhysicalDamage));
            Assert.That(maRevealed.IsAlive, Is.True);
            Assert.That(maRevealed.IsHiding, Is.False);
            Assert.That(stateNoKill.Player.Resources.Gold, Is.EqualTo(goldBefore2));
            Assert.That(stateNoKill.ResourceChangeEvents, Is.Empty);
        }

        [Test]
        public void MasterAssassin_GainsOneGoldAndReentersHidingWhenKillingEnemyUnitAndSurviving()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var coord = new TileCoord(1, 0);

            var masterAssassin = SummonReadyMasterAssassin(state, provider, coord);
            masterAssassin.ReenterHiding();
            var goldBefore = state.Player.Resources.Gold;
            state.ClearResourceChangeEvents();
            Assert.That(masterAssassin.IsHiding, Is.True);

            var target = new UnitState(
                "enemy-goblin", "Goblin", PlayerId.AI, coord,
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            state.AIBoard.Place(coord, target);

            new AttackService().Attack(state, PlayerId.Player, coord, coord);

            Assert.That(state.AIBoard.GetOccupant(coord), Is.Null);
            Assert.That(masterAssassin.IsAlive, Is.True);
            Assert.That(masterAssassin.CurrentHp, Is.EqualTo(10));
            Assert.That(masterAssassin.IsHiding, Is.True);
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore + 1));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(1));
            Assert.That(state.ResourceChangeEvents[0].SourceCardId, Is.EqualTo(MasterAssassinRules.CardId));
            Assert.That(state.ResourceChangeEvents[0].Gained.Gold, Is.EqualTo(1));
        }

        [Test]
        public void MasterAssassin_StillGainsOneGoldWhenKillingEnemyUnitAndDyingToCounterattack()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var coord = new TileCoord(1, 0);

            var masterAssassin = SummonReadyMasterAssassin(state, provider, coord);
            masterAssassin.ReenterHiding();
            var goldBefore = state.Player.Resources.Gold;
            state.ClearResourceChangeEvents();

            // Target has ATK 20 (lethal counterattack on MasterAssassin's 20 HP) and HP 40 (dies to MasterAssassin's 70 crit).
            var target = new UnitState(
                "enemy-orc", "OrcWarrior", PlayerId.AI, coord,
                AttackType.Melee, 20, 40, true, false, 0, races: new[] { UnitRace.Orc });
            state.AIBoard.Place(coord, target);

            new AttackService().Attack(state, PlayerId.Player, coord, coord);

            Assert.That(state.AIBoard.GetOccupant(coord), Is.Null);
            Assert.That(state.PlayerBoard.GetOccupant(coord), Is.Null);
            Assert.That(masterAssassin.IsAlive, Is.False);
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore + 1));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(1));
            Assert.That(state.ResourceChangeEvents[0].Gained.Gold, Is.EqualTo(1));
        }

        [Test]
        public void MasterAssassin_GainsNoGoldAndStaysRevealedWhenTargetSurvivesOrIsBuilding()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();

            // Case 1: Target survives (35 * 2 = 70 critical damage vs 120 HP).
            var state1 = CreateBattleState();
            var coord = new TileCoord(0, 0);
            var ma1 = SummonReadyMasterAssassin(state1, provider, coord);
            ma1.ReenterHiding();
            var goldBefore1 = state1.Player.Resources.Gold;
            state1.ClearResourceChangeEvents();
            var tank = new UnitState(
                "enemy-tank", "Shieldbearer", PlayerId.AI, coord,
                AttackType.Melee, 0, 120, true, false, 0, races: new[] { UnitRace.Human });
            state1.AIBoard.Place(coord, tank);

            new AttackService().Attack(state1, PlayerId.Player, coord, coord);

            Assert.That(tank.IsAlive, Is.True);
            Assert.That(tank.CurrentHp, Is.EqualTo(50));
            Assert.That(ma1.IsHiding, Is.False);
            Assert.That(state1.Player.Resources.Gold, Is.EqualTo(goldBefore1));
            Assert.That(state1.ResourceChangeEvents, Is.Empty);

            // Case 2: Destroying a building grants neither gold nor re-hiding.
            var state2 = CreateBattleState();
            var ma2 = SummonReadyMasterAssassin(state2, provider, coord);
            ma2.ReenterHiding();
            var goldBefore2 = state2.Player.Resources.Gold;
            state2.ClearResourceChangeEvents();
            var building = new BuildingState(
                "enemy-plant", "PowerPlant", PlayerId.AI, coord, false, 0, 20);
            state2.AIBoard.Place(coord, building);

            new AttackService().Attack(state2, PlayerId.Player, coord, coord);

            Assert.That(state2.AIBoard.GetOccupant(coord), Is.Null);
            Assert.That(ma2.IsAlive, Is.True);
            Assert.That(ma2.IsHiding, Is.False);
            Assert.That(state2.Player.Resources.Gold, Is.EqualTo(goldBefore2));
            Assert.That(state2.ResourceChangeEvents, Is.Empty);
        }

        [Test]
        public void MasterAssassin_GainsNoGoldAndDoesNotRehideWhenSuppressedByErasure()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var coord = new TileCoord(2, 0);

            var masterAssassin = SummonReadyMasterAssassin(state, provider, coord);
            masterAssassin.ApplyErasure();
            var goldBefore = state.Player.Resources.Gold;
            state.ClearResourceChangeEvents();

            var rangedTarget = new UnitState(
                "enemy-archer", "ElfLongbowScout", PlayerId.AI, coord,
                AttackType.Ranged, 20, 20, true, false, 0, races: new[] { UnitRace.Elf });
            state.AIBoard.Place(coord, rangedTarget);

            new AttackService().Attack(state, PlayerId.Player, coord, coord);

            Assert.That(state.AIBoard.GetOccupant(coord), Is.Null);
            Assert.That(masterAssassin.IsAlive, Is.True);
            Assert.That(masterAssassin.IsHiding, Is.False);
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore));
            Assert.That(state.ResourceChangeEvents, Is.Empty);
        }

        [Test]
        public void MasterAssassin_CounterattackKillOnPhoenix_GrantsGoldEvenWhenBothDieAndPhoenixRevives()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var coord = new TileCoord(1, 0);

            // Player's revealed MasterAssassin (Lv.3 ATK 41 -> halved to 20 vs Flying Phoenix's 20 HP).
            var masterAssassin = SummonReadyMasterAssassin(state, provider, coord);
            masterAssassin.ApplyCombatStatBuff("TestUpgrade", attackBonus: 6);
            Assert.That(masterAssassin.IsHiding, Is.False);

            // AI's Phoenix (30/20, Melee, Flying) attacks MasterAssassin on AI's turn.
            var phoenix = new UnitState(
                "ai-phoenix", PhoenixRules.CardId, PlayerId.AI, coord,
                AttackType.Melee, PhoenixRules.BaseAttack, PhoenixRules.BaseHealth,
                true, false, 0, hasFlying: true);
            phoenix.HasSummoningSickness = false;
            phoenix.WasSummonedThisTurn = false;
            phoenix.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(coord, phoenix);
            state.RestoreRuntimeState(2, PlayerId.AI, PhaseType.Main);

            var goldBefore = state.Player.Resources.Gold;
            state.ClearResourceChangeEvents();

            new AttackService().Attack(state, PlayerId.AI, coord, coord);

            // MasterAssassin died to Phoenix's 30 ATK, Phoenix died to counterattack 20 dmg and revived,
            // and MasterAssassin's owner still received +1 Gold for killing another unit.
            Assert.That(masterAssassin.IsAlive, Is.False);
            Assert.That(state.PlayerBoard.GetOccupant(coord), Is.Null);
            Assert.That(phoenix.IsAlive, Is.True);
            Assert.That(phoenix.LastPhoenixRevivalTurnNumber, Is.EqualTo(state.TurnNumber));
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore + 1));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(1));
            Assert.That(state.ResourceChangeEvents[0].OwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(state.ResourceChangeEvents[0].SourceCardId, Is.EqualTo(MasterAssassinRules.CardId));
            Assert.That(state.ResourceChangeEvents[0].Gained.Gold, Is.EqualTo(1));
        }

        [Test]
        public void MasterAssassin_CounterattackKillAndSurvive_GrantsGoldAndEntersHiding()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var coord = new TileCoord(1, 0);

            var masterAssassin = SummonReadyMasterAssassin(state, provider, coord);
            Assert.That(masterAssassin.IsHiding, Is.False);

            var attacker = new UnitState(
                "ai-goblin", "Goblin", PlayerId.AI, coord,
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            attacker.HasSummoningSickness = false;
            attacker.WasSummonedThisTurn = false;
            attacker.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(coord, attacker);
            state.RestoreRuntimeState(2, PlayerId.AI, PhaseType.Main);

            var goldBefore = state.Player.Resources.Gold;
            state.ClearResourceChangeEvents();

            new AttackService().Attack(state, PlayerId.AI, coord, coord);

            Assert.That(attacker.IsAlive, Is.False);
            Assert.That(state.AIBoard.GetOccupant(coord), Is.Null);
            Assert.That(masterAssassin.IsAlive, Is.True);
            Assert.That(masterAssassin.CurrentHp, Is.EqualTo(10));
            Assert.That(masterAssassin.IsHiding, Is.True);
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore + 1));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(1));
            Assert.That(state.ResourceChangeEvents[0].Gained.Gold, Is.EqualTo(1));
        }

        [Test]
        public void MasterAssassin_CounterattackKillSuppressedByErasure_GrantsNoGoldAndDoesNotHide()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var coord = new TileCoord(1, 0);

            var masterAssassin = SummonReadyMasterAssassin(state, provider, coord);
            masterAssassin.ApplyErasure();

            var attacker = new UnitState(
                "ai-goblin", "Goblin", PlayerId.AI, coord,
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            attacker.HasSummoningSickness = false;
            attacker.WasSummonedThisTurn = false;
            attacker.RemainingAttacksThisTurn = 1;
            state.AIBoard.Place(coord, attacker);
            state.RestoreRuntimeState(2, PlayerId.AI, PhaseType.Main);

            var goldBefore = state.Player.Resources.Gold;
            state.ClearResourceChangeEvents();

            new AttackService().Attack(state, PlayerId.AI, coord, coord);

            Assert.That(attacker.IsAlive, Is.False);
            Assert.That(masterAssassin.IsAlive, Is.True);
            Assert.That(masterAssassin.IsHiding, Is.False);
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore));
            Assert.That(state.ResourceChangeEvents, Is.Empty);
        }

        private static UnitState SummonReadyMasterAssassin(
            BattleState state,
            ICardDefinitionProvider provider,
            TileCoord coord,
            PlayerId? deployTargetOwnerId = null,
            TileCoord? deployTargetCoord = null)
        {
            state.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state.Player.Hand.Add(MasterAssassinRules.CardId);
            var targetOwner = deployTargetOwnerId ?? PlayerId.AI;
            var targetCoord = deployTargetCoord ?? state.AI.Master.Position;
            var unit = new PlayCardService(provider).PlayUnitCard(
                state,
                PlayerId.Player,
                MasterAssassinRules.CardId,
                coord,
                hasDeployTarget: true,
                deployTargetOwnerId: targetOwner,
                deployTargetCoord: targetCoord);
            unit.HasSummoningSickness = false;
            unit.WasSummonedThisTurn = false;
            unit.RemainingAttacksThisTurn = 1;
            return unit;
        }

        private static BattleState CreateBattleState()
        {
            var deck = Enumerable.Repeat(MasterAssassinRules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
