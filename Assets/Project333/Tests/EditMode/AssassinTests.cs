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
    public sealed class AssassinTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Assassin.asset";

        [Test]
        public void Assassin_MatchesConfirmedMetadataUpgradeAndArtwork()
        {
            var jsonDatabase = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var record = jsonDatabase.Cards.Single(c => c.Id == AssassinRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("살수"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Qi, Is.EqualTo(4));
            Assert.That(record.Attack, Is.EqualTo(25));
            Assert.That(record.Health, Is.EqualTo(10));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.HasHiding, Is.False);
            Assert.That(record.SpecialEffectText, Is.EqualTo(AssassinRules.SpecialEffectText));
            Assert.That(record.EffectText, Is.EqualTo(AssassinRules.EffectText));
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Human }));

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(AssassinRules.CardId));
            Assert.That(Resources.Load<Texture2D>("Project333/CardArtwork/Assassin"), Is.Not.Null);

            var definition = jsonDatabase.CreateProvider().GetRequired(AssassinRules.CardId);
            Assert.That(definition.HasDeploy, Is.True);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(AssassinRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6));
            Assert.That(lv3.HpBonus, Is.EqualTo(6));
        }

        [Test]
        public void Assassin_DeployKillsUnitEntersHiding_AndNonKillStaysRevealed()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();

            // Case 1: Deploy 10 physical damage kills a 10 HP enemy unit -> enters Hiding.
            var stateKill = CreateBattleState();
            var victimCoord = new TileCoord(0, 0);
            var victim = new UnitState(
                "enemy-weak", "Goblin", PlayerId.AI, victimCoord,
                AttackType.Melee, 10, 10, true, false, 0, races: new[] { UnitRace.Goblin });
            stateKill.AIBoard.Place(victimCoord, victim);

            var hiddenAssassin = SummonReadyAssassin(stateKill, provider, new TileCoord(1, 0), PlayerId.AI, victimCoord);

            Assert.That(stateKill.AIBoard.GetOccupant(victimCoord), Is.Null);
            Assert.That(hiddenAssassin.IsAlive, Is.True);
            Assert.That(hiddenAssassin.IsHiding, Is.True);

            // Case 2: Deploy hits enemy Master (does not kill a Unit) -> stays revealed.
            var stateNoKill = CreateBattleState();
            var masterHpBefore = stateNoKill.AI.Master.CurrentHp;

            var revealedAssassin = SummonReadyAssassin(stateNoKill, provider, new TileCoord(1, 0), PlayerId.AI, stateNoKill.AI.Master.Position);

            Assert.That(stateNoKill.AI.Master.CurrentHp, Is.EqualTo(masterHpBefore - AssassinRules.DeployPhysicalDamage));
            Assert.That(revealedAssassin.IsAlive, Is.True);
            Assert.That(revealedAssassin.IsHiding, Is.False);
        }

        [Test]
        public void Assassin_ReentersHidingAfterKillingEnemyUnitAndSurviving()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var assassinCoord = new TileCoord(1, 0);
            var targetCoord = new TileCoord(1, 0);

            var assassin = SummonReadyAssassin(state, provider, assassinCoord);
            assassin.ReenterHiding();
            Assert.That(assassin.IsHiding, Is.True);

            // Target has ATK 3 (counterattack leaves Assassin alive at 7 HP) and HP 15 (dies to Assassin).
            var target = new UnitState(
                "enemy-miner", "GoldMiner", PlayerId.AI, targetCoord,
                AttackType.Melee, 3, 15, true, false, 0, races: new[] { UnitRace.Human });
            state.AIBoard.Place(targetCoord, target);

            new AttackService().Attack(state, PlayerId.Player, assassinCoord, targetCoord);

            Assert.That(state.AIBoard.GetOccupant(targetCoord), Is.Null);
            Assert.That(assassin.IsAlive, Is.True);
            Assert.That(assassin.CurrentHp, Is.EqualTo(7));
            Assert.That(assassin.IsHiding, Is.True);
        }

        [Test]
        public void Assassin_ReentersHidingEvenWhenStartingRevealedIfItKillsEnemyUnitAndSurvives()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var assassinCoord = new TileCoord(1, 0);
            var targetCoord = new TileCoord(1, 0);

            var assassin = SummonReadyAssassin(state, provider, assassinCoord);
            Assert.That(assassin.IsHiding, Is.False);

            var rangedTarget = new UnitState(
                "enemy-archer", "ElfLongbowScout", PlayerId.AI, targetCoord,
                AttackType.Ranged, 20, 20, true, false, 0, races: new[] { UnitRace.Elf });
            state.AIBoard.Place(targetCoord, rangedTarget);

            new AttackService().Attack(state, PlayerId.Player, assassinCoord, targetCoord);

            Assert.That(state.AIBoard.GetOccupant(targetCoord), Is.Null);
            Assert.That(assassin.IsAlive, Is.True);
            Assert.That(assassin.IsHiding, Is.True);
        }

        [Test]
        public void Assassin_StaysRevealedWhenTargetUnitSurvives()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var assassinCoord = new TileCoord(1, 0);
            var targetCoord = new TileCoord(1, 0);

            var assassin = SummonReadyAssassin(state, provider, assassinCoord);
            assassin.ReenterHiding();
            Assert.That(assassin.IsHiding, Is.True);

            // 25 * 2 critical = 50 damage, so 100 HP target survives at 50 HP.
            var tank = new UnitState(
                "enemy-tank", "Shieldbearer", PlayerId.AI, targetCoord,
                AttackType.Melee, 0, 100, true, false, 0, races: new[] { UnitRace.Human });
            state.AIBoard.Place(targetCoord, tank);

            new AttackService().Attack(state, PlayerId.Player, assassinCoord, targetCoord);

            Assert.That(tank.IsAlive, Is.True);
            Assert.That(tank.CurrentHp, Is.EqualTo(50));
            Assert.That(assassin.IsAlive, Is.True);
            Assert.That(assassin.IsHiding, Is.False);
        }

        [Test]
        public void Assassin_DoesNotReenterHidingWhenDestroyingBuilding()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var assassinCoord = new TileCoord(1, 0);
            var buildingCoord = new TileCoord(1, 0);

            var assassin = SummonReadyAssassin(state, provider, assassinCoord);
            assassin.ReenterHiding();
            Assert.That(assassin.IsHiding, Is.True);

            var building = new BuildingState(
                "enemy-plant", "PowerPlant", PlayerId.AI, buildingCoord, false, 0, 20);
            state.AIBoard.Place(buildingCoord, building);

            new AttackService().Attack(state, PlayerId.Player, assassinCoord, buildingCoord);

            Assert.That(state.AIBoard.GetOccupant(buildingCoord), Is.Null);
            Assert.That(assassin.IsAlive, Is.True);
            Assert.That(assassin.IsHiding, Is.False);
        }

        [Test]
        public void Assassin_DoesNotReenterHidingWhenSuppressedByErasureOrWhenKilledByCounterattack()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();

            // Case 1: Suppressed by Erasure -> kills ranged unit and survives, but cannot re-hide.
            var state1 = CreateBattleState();
            var coord = new TileCoord(0, 0);
            var erasedAssassin = SummonReadyAssassin(state1, provider, coord);
            erasedAssassin.ApplyErasure();
            Assert.That(erasedAssassin.IsHiding, Is.False);
            var rangedTarget = new UnitState(
                "enemy-archer", "ElfLongbowScout", PlayerId.AI, coord,
                AttackType.Ranged, 20, 20, true, false, 0, races: new[] { UnitRace.Elf });
            state1.AIBoard.Place(coord, rangedTarget);

            new AttackService().Attack(state1, PlayerId.Player, coord, coord);

            Assert.That(state1.AIBoard.GetOccupant(coord), Is.Null);
            Assert.That(erasedAssassin.IsAlive, Is.True);
            Assert.That(erasedAssassin.IsHiding, Is.False);

            // Case 2: Dies to simultaneous counterattack -> removed from board.
            var state2 = CreateBattleState();
            var fragileAssassin = SummonReadyAssassin(state2, provider, coord);
            var meleeTarget = new UnitState(
                "enemy-goblin", "Goblin", PlayerId.AI, coord,
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            state2.AIBoard.Place(coord, meleeTarget);

            new AttackService().Attack(state2, PlayerId.Player, coord, coord);

            Assert.That(state2.AIBoard.GetOccupant(coord), Is.Null);
            Assert.That(state2.PlayerBoard.GetOccupant(coord), Is.Null);
            Assert.That(fragileAssassin.IsAlive, Is.False);
        }

        [Test]
        public void Assassin_CounterattackKillAndSurvive_EntersHiding_AndSuppressedDoesNot()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();

            // Case 1: Revealed Assassin (25/10) survives GoldMiner (3/15) melee attack and kills via counterattack -> hides.
            var state1 = CreateBattleState();
            var coord = new TileCoord(1, 0);
            var assassin = SummonReadyAssassin(state1, provider, coord);
            Assert.That(assassin.IsHiding, Is.False);
            var miner = new UnitState(
                "ai-miner", "GoldMiner", PlayerId.AI, coord,
                AttackType.Melee, 3, 15, true, false, 0, races: new[] { UnitRace.Human });
            miner.HasSummoningSickness = false;
            miner.WasSummonedThisTurn = false;
            miner.RemainingAttacksThisTurn = 1;
            state1.AIBoard.Place(coord, miner);
            state1.RestoreRuntimeState(2, PlayerId.AI, PhaseType.Main);

            new AttackService().Attack(state1, PlayerId.AI, coord, coord);

            Assert.That(miner.IsAlive, Is.False);
            Assert.That(assassin.IsAlive, Is.True);
            Assert.That(assassin.CurrentHp, Is.EqualTo(7));
            Assert.That(assassin.IsHiding, Is.True);

            // Case 2: Silenced Assassin kills via counterattack -> does not hide.
            var state2 = CreateBattleState();
            var silencedAssassin = SummonReadyAssassin(state2, provider, coord);
            silencedAssassin.ApplyErasure();
            var miner2 = new UnitState(
                "ai-miner-2", "GoldMiner", PlayerId.AI, coord,
                AttackType.Melee, 3, 15, true, false, 0, races: new[] { UnitRace.Human });
            miner2.HasSummoningSickness = false;
            miner2.WasSummonedThisTurn = false;
            miner2.RemainingAttacksThisTurn = 1;
            state2.AIBoard.Place(coord, miner2);
            state2.RestoreRuntimeState(2, PlayerId.AI, PhaseType.Main);

            new AttackService().Attack(state2, PlayerId.AI, coord, coord);

            Assert.That(miner2.IsAlive, Is.False);
            Assert.That(silencedAssassin.IsAlive, Is.True);
            Assert.That(silencedAssassin.IsHiding, Is.False);
        }

        private static UnitState SummonReadyAssassin(
            BattleState state,
            ICardDefinitionProvider provider,
            TileCoord coord,
            PlayerId? deployTargetOwnerId = null,
            TileCoord? deployTargetCoord = null)
        {
            state.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state.Player.Hand.Add(AssassinRules.CardId);
            var targetOwner = deployTargetOwnerId ?? PlayerId.AI;
            var targetCoord = deployTargetCoord ?? state.AI.Master.Position;
            var assassin = new PlayCardService(provider).PlayUnitCard(
                state,
                PlayerId.Player,
                AssassinRules.CardId,
                coord,
                hasDeployTarget: true,
                deployTargetOwnerId: targetOwner,
                deployTargetCoord: targetCoord);
            assassin.HasSummoningSickness = false;
            assassin.WasSummonedThisTurn = false;
            assassin.RemainingAttacksThisTurn = 1;
            return assassin;
        }

        private static BattleState CreateBattleState()
        {
            var deck = Enumerable.Repeat(AssassinRules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
