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
using UnityEditor.Animations;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class GaebangBeggarTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/GaebangBeggar.asset";
        private const string ControllerPath = "Assets/Unit/GaebangBeggar/GaebangBeggar.controller";

        [Test]
        public void GaebangBeggar_MatchesConfirmedMetadataUpgradeAndUnitSprites()
        {
            var jsonDatabase = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var record = jsonDatabase.Cards.Single(c => c.Id == GaebangBeggarRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("개방 거지"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Mana, Is.EqualTo(0));
            Assert.That(record.Cost.Qi, Is.EqualTo(2));
            Assert.That(record.Cost.Power, Is.EqualTo(0));
            Assert.That(record.Cost.Gold, Is.EqualTo(0));
            Assert.That(record.Attack, Is.EqualTo(10));
            Assert.That(record.Health, Is.EqualTo(5));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.EffectText, Is.EqualTo("상대 마스터에게 피해를 입힐 시 골드+1"));
            Assert.That(record.SpecialEffectText, Is.Empty);
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Human }));

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(GaebangBeggarRules.CardId));
            Assert.That(asset.BoardSprite, Is.Not.Null);
            Assert.That(asset.BoardSprite.name, Is.EqualTo("Idle_0"));
            Assert.That(asset.BoardAnimatorController, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(asset.BoardAnimatorController), Is.EqualTo(ControllerPath));

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null);
            var states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
            Assert.That(states, Is.EquivalentTo(new[] { "Idle", "Run", "Attack", "BeAttacked", "Death" }));
            foreach (var state in controller.layers[0].stateMachine.states)
            {
                Assert.That(state.state.motion, Is.Not.Null, state.state.name);
            }

            var definition = jsonDatabase.CreateProvider().GetRequired(GaebangBeggarRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            for (var lv = 1; lv <= CardUpgradeRules.MaxLevel; lv++)
            {
                var prev = CardLevelStatRules.CalculateBonus(GaebangBeggarRules.CardId, lv - 1);
                var curr = CardLevelStatRules.CalculateBonus(GaebangBeggarRules.CardId, lv);
                var isAtkLevel = lv == 3;
                Assert.That(curr.AttackBonus - prev.AttackBonus, Is.EqualTo(isAtkLevel ? 3 : 0), $"Lv.{lv} ATK");
                Assert.That(curr.HpBonus - prev.HpBonus, Is.EqualTo(isAtkLevel ? 0 : 3), $"Lv.{lv} HP");
            }
            var lv3 = CardLevelStatRules.CalculateBonus(GaebangBeggarRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(3));
            Assert.That(lv3.HpBonus, Is.EqualTo(6));
        }

        [Test]
        public void GaebangBeggar_GainsOneGoldWhenDealingDamageToEnemyMaster()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var attackerCoord = new TileCoord(2, 0);
            var enemyMasterCoord = new TileCoord(2, 1);

            var beggar = SummonReadyBeggar(state, provider, attackerCoord);
            var goldBefore = state.Player.Resources.Gold;
            var enemyMasterHpBefore = state.AI.Master.CurrentHp;
            state.ClearResourceChangeEvents();

            new AttackService().Attack(state, PlayerId.Player, attackerCoord, enemyMasterCoord);

            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(enemyMasterHpBefore - 10));
            Assert.That(beggar.IsAlive, Is.True);
            Assert.That(beggar.CurrentHp, Is.EqualTo(2)); // Master counterattacks for 3
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore + 1));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(1));
            Assert.That(state.ResourceChangeEvents[0].OwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(state.ResourceChangeEvents[0].SourceCardId, Is.EqualTo(GaebangBeggarRules.CardId));
            Assert.That(state.ResourceChangeEvents[0].Gained.Gold, Is.EqualTo(1));
        }

        [Test]
        public void GaebangBeggar_GainsOneGoldWhenCounterattackingEnemyMaster()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var beggarCoord = new TileCoord(2, 0);
            var enemyMasterCoord = new TileCoord(2, 1);

            var beggar = SummonReadyBeggar(state, provider, beggarCoord);
            state.RestoreRuntimeState(2, PlayerId.AI, PhaseType.Main);
            state.AI.Master.RemainingAttacksThisTurn = 1;
            var goldBefore = state.Player.Resources.Gold;
            var aiMasterHpBefore = state.AI.Master.CurrentHp;
            state.ClearResourceChangeEvents();

            new AttackService().Attack(state, PlayerId.AI, enemyMasterCoord, beggarCoord);

            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(aiMasterHpBefore - 10));
            Assert.That(beggar.IsAlive, Is.True);
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore + 1));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(1));
            Assert.That(state.ResourceChangeEvents[0].OwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(state.ResourceChangeEvents[0].SourceCardId, Is.EqualTo(GaebangBeggarRules.CardId));
            Assert.That(state.ResourceChangeEvents[0].Gained.Gold, Is.EqualTo(1));
        }

        [Test]
        public void GaebangBeggar_StillGainsOneGoldWhenDyingToMasterCounterattack()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            var attackerCoord = new TileCoord(2, 0);
            var enemyMasterCoord = new TileCoord(2, 1);

            var beggar = SummonReadyBeggar(state, provider, attackerCoord);
            state.AI.Master.ApplyCombatStatBuff("Daehwandan", attackBonus: 5); // 8 ATK kills 5 HP beggar
            var goldBefore = state.Player.Resources.Gold;
            state.ClearResourceChangeEvents();

            new AttackService().Attack(state, PlayerId.Player, attackerCoord, enemyMasterCoord);

            Assert.That(beggar.IsAlive, Is.False);
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore + 1));
            Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(1));
        }

        [Test]
        public void GaebangBeggar_GainsNoGoldWhenHittingUnitOrBuildingOrOwnMasterOrShielderAbsorbsAll()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();

            // Case 1: Attacking an enemy Unit
            var state1 = CreateBattleState();
            var coord = new TileCoord(1, 0);
            SummonReadyBeggar(state1, provider, coord);
            var goblin = new UnitState(
                "enemy-goblin", "Goblin", PlayerId.AI, coord,
                AttackType.Melee, 1, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            state1.AIBoard.Place(coord, goblin);
            var gold1 = state1.Player.Resources.Gold;
            state1.ClearResourceChangeEvents();

            new AttackService().Attack(state1, PlayerId.Player, coord, coord);
            Assert.That(state1.Player.Resources.Gold, Is.EqualTo(gold1));
            Assert.That(state1.ResourceChangeEvents, Is.Empty);

            // Case 2: Attacking an enemy Building
            var state2 = CreateBattleState();
            SummonReadyBeggar(state2, provider, coord);
            var inn = new BuildingState("enemy-inn", "Inn", PlayerId.AI, coord, false, 0, 20);
            state2.AIBoard.Place(coord, inn);
            var gold2 = state2.Player.Resources.Gold;
            state2.ClearResourceChangeEvents();

            new AttackService().Attack(state2, PlayerId.Player, coord, coord);
            Assert.That(state2.Player.Resources.Gold, Is.EqualTo(gold2));
            Assert.That(state2.ResourceChangeEvents, Is.Empty);

            // Case 3: HuanShu redirects attack onto OWN Master -> Gold +0 (must be enemy Master only)
            var state3 = CreateBattleState();
            var frontCoord = new TileCoord(2, 0);
            var masterCoord = new TileCoord(2, 1);
            var huanShuBeggar = SummonReadyBeggar(state3, provider, frontCoord);
            huanShuBeggar.ApplyHuanShu();
            var gold3 = state3.Player.Resources.Gold;
            var ownMasterHpBefore = state3.Player.Master.CurrentHp;
            state3.ClearResourceChangeEvents();

            // Candidate order for HuanShu: PlayerBoard occupants first (own master is index 0), then AIBoard.
            new AttackService(new TargetingService(), count => 0).Attack(state3, PlayerId.Player, frontCoord, masterCoord);
            Assert.That(state3.Player.Master.CurrentHp, Is.EqualTo(ownMasterHpBefore - 10));
            Assert.That(state3.Player.Resources.Gold, Is.EqualTo(gold3));
            Assert.That(state3.ResourceChangeEvents, Is.Empty);

            // Case 4: Shielder at (2, 0) absorbs all damage redirected by HuanShu onto enemy Master (2, 1) -> Gold +0
            var state4 = CreateBattleState();
            var beggar4 = SummonReadyBeggar(state4, provider, frontCoord);
            beggar4.ApplyHuanShu();
            var shielder = new UnitState(
                "enemy-shielder", "A-112", PlayerId.AI, frontCoord,
                AttackType.Melee, 1, 30, true, false, 0, hasShielder: true, races: new[] { UnitRace.Robot });
            state4.AIBoard.Place(frontCoord, shielder);
            var gold4 = state4.Player.Resources.Gold;
            var aiMasterHp4 = state4.AI.Master.CurrentHp;
            state4.ClearResourceChangeEvents();

            // Candidates: [0]=PlayerMaster, [1]=AIShielder(2,0), [2]=AIMaster(2,1)
            new AttackService(new TargetingService(), count => count - 1).Attack(state4, PlayerId.Player, frontCoord, frontCoord);
            Assert.That(state4.AI.Master.CurrentHp, Is.EqualTo(aiMasterHp4));
            Assert.That(state4.Player.Resources.Gold, Is.EqualTo(gold4));
            Assert.That(state4.ResourceChangeEvents, Is.Empty);

            // Case 5: Shielder at (2, 0) has 4 HP so 6 overflow damage hits enemy Master (2, 1) -> Gold +1
            var state5 = CreateBattleState();
            var beggar5 = SummonReadyBeggar(state5, provider, frontCoord);
            beggar5.ApplyHuanShu();
            var weakShielder = new UnitState(
                "enemy-weak-shielder", "A-112", PlayerId.AI, frontCoord,
                AttackType.Melee, 1, 4, true, false, 0, hasShielder: true, races: new[] { UnitRace.Robot });
            state5.AIBoard.Place(frontCoord, weakShielder);
            var gold5 = state5.Player.Resources.Gold;
            var aiMasterHp5 = state5.AI.Master.CurrentHp;
            state5.ClearResourceChangeEvents();

            new AttackService(new TargetingService(), count => count - 1).Attack(state5, PlayerId.Player, frontCoord, frontCoord);
            Assert.That(state5.AI.Master.CurrentHp, Is.EqualTo(aiMasterHp5 - 6));
            Assert.That(state5.Player.Resources.Gold, Is.EqualTo(gold5 + 1));
        }

        [Test]
        public void GaebangBeggar_GainsNoGoldWhenErasedOrMasterTakesZeroDamage()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var frontCoord = new TileCoord(2, 0);
            var masterCoord = new TileCoord(2, 1);

            // Case 1: Under Erasure (망각)
            var state1 = CreateBattleState();
            var beggar1 = SummonReadyBeggar(state1, provider, frontCoord);
            beggar1.ApplyErasure();
            var gold1 = state1.Player.Resources.Gold;
            state1.ClearResourceChangeEvents();

            new AttackService().Attack(state1, PlayerId.Player, frontCoord, masterCoord);
            Assert.That(state1.Player.Resources.Gold, Is.EqualTo(gold1));
            Assert.That(state1.ResourceChangeEvents, Is.Empty);

            // Case 2: Enemy Master takes 0 damage (invincible)
            var state2 = CreateBattleState();
            SummonReadyBeggar(state2, provider, frontCoord);
            state2.AI.Master.AddInvincibleEffect(InvincibleDurationType.OwnerTurns, 1);
            var gold2 = state2.Player.Resources.Gold;
            var aiMasterHp2 = state2.AI.Master.CurrentHp;
            state2.ClearResourceChangeEvents();

            new AttackService().Attack(state2, PlayerId.Player, frontCoord, masterCoord);
            Assert.That(state2.AI.Master.CurrentHp, Is.EqualTo(aiMasterHp2));
            Assert.That(state2.Player.Resources.Gold, Is.EqualTo(gold2));
            Assert.That(state2.ResourceChangeEvents, Is.Empty);
        }

        private static UnitState SummonReadyBeggar(
            BattleState state,
            ICardDefinitionProvider provider,
            TileCoord coord)
        {
            state.Player.Resources.Add(new ResourceSet(0, 10, 0, 0));
            state.Player.Hand.Add(GaebangBeggarRules.CardId);
            var unit = new PlayCardService(provider).PlayUnitCard(state, PlayerId.Player, GaebangBeggarRules.CardId, coord);
            unit.HasSummoningSickness = false;
            unit.WasSummonedThisTurn = false;
            unit.RemainingAttacksThisTurn = 1;
            return unit;
        }

        private static BattleState CreateBattleState()
        {
            var deck = Enumerable.Repeat(GaebangBeggarRules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
