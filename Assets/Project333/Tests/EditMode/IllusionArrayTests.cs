using System;
using System.IO;
using System.Linq;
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

namespace Project333.Tests.EditMode
{
    // 트랩-진법 (IllusionArray), user-confirmed 2026-11-27.
    public sealed class IllusionArrayTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardPath = "Assets/Project333/ScriptableObjects/StarterTen/IllusionArray.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private static readonly TileCoord MasterCoord = new TileCoord(2, 1);
        private static readonly TileCoord AttackerCoord = new TileCoord(0, 0);
        private static readonly TileCoord AllyCoord = new TileCoord(1, 0);
        private static readonly TileCoord DefenderCoord = new TileCoord(0, 0);

        [Test]
        public void JsonNativeCatalogValidatorAndUpgradeRulesAgree()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join(Environment.NewLine, validation.Errors));

            var record = database.Cards.Single(card => card.Id == IllusionArrayCardRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("트랩-진법"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.TrapSpell));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.ChargeTileFootprint, Is.EqualTo(ChargeTileFootprint.None));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);
            Assert.That(record.EffectText, Is.Empty);
            Assert.That(record.SpecialEffectText, Is.EqualTo(IllusionArrayCardRules.SpecialEffectText));
            Assert.That(record.Damage, Is.Zero);
            Assert.That(record.DamageType, Is.EqualTo(DamageType.None));
            Assert.That(record.HasTrap, Is.True);

            var shared = (TrapSpellCardDefinition)database.CreateProvider().GetRequired(IllusionArrayCardRules.CardId);
            var asset = AssetDatabase.LoadAssetAtPath<TrapSpellCardDefinitionAsset>(CardPath);
            Assert.That(asset, Is.Not.Null);
            var native = (TrapSpellCardDefinition)asset.ToDefinition();
            foreach (var definition in new[] { shared, native })
            {
                Assert.That(definition.CardType, Is.EqualTo(CardType.Spell));
                Assert.That(definition.HasTrap, Is.True);
                Assert.That(definition.HasReplicate, Is.False);
                Assert.That(new[] { definition.Cost.Mana, definition.Cost.Qi, definition.Cost.Power, definition.Cost.Gold },
                    Is.EqualTo(new[] { 0, 0, 0, 0 }));
                Assert.That(new[] { definition.ActivationCost.Mana, definition.ActivationCost.Qi,
                    definition.ActivationCost.Power, definition.ActivationCost.Gold }, Is.EqualTo(new[] { 0, 4, 0, 0 }));
                Assert.That(definition.TriggerType, Is.EqualTo(TrapTriggerType.EnemyUnitAttacksOccupant));
                Assert.That(definition.EffectType, Is.EqualTo(TrapEffectType.RedirectAttackToRandomEnemyOccupant));
                Assert.That(definition.Damage, Is.Zero);
                Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.False);
                var table = OwnedCardsUpgradeTableData.Build(definition);
                Assert.That(table.IsUpgradeable, Is.False);
                Assert.That(table.Rows, Is.Empty);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == IllusionArrayCardRules.CardId), Is.EqualTo(1));
        }

        [TestCase("qiCost")]
        [TestCase("setupCost")]
        [TestCase("trigger")]
        [TestCase("effect")]
        [TestCase("rewards")]
        [TestCase("damage")]
        public void ValidatorRejectsIllusionArrayMetadataDrift(string mutation)
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var record = database.Cards.Single(card => card.Id == IllusionArrayCardRules.CardId);
            switch (mutation)
            {
                case "qiCost": record.TrapActivationCost.Qi = 3; break;
                case "setupCost": record.Cost.Qi = 1; break;
                case "trigger": record.TrapTrigger = TrapTriggerType.EnemyUnitAttacksUnit; break;
                case "effect": record.TrapEffect = TrapEffectType.ReturnAttackerToHand; break;
                case "rewards": record.IncludeInRewards = true; break;
                case "damage": record.Damage = 10; record.DamageType = DamageType.Physical; break;
                default: throw new InvalidOperationException("Unknown mutation: " + mutation);
            }

            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.False);
        }

        [TestCase(PlayerId.Player)]
        [TestCase(PlayerId.AI)]
        public void FreeInstallRejectsDuplicateAndStoresQi4Cost(PlayerId owner)
        {
            var state = CreateState(owner);
            var definition = IllusionArrayCardRules.CreateDefinition();
            state.GetPlayer(owner).Hand.Add(definition.CardId, "first", false);
            state.GetPlayer(owner).Hand.Add(definition.CardId, "second", false);
            var service = new TrapService(new InMemoryCardDefinitionProvider(new[] { definition }));

            var installed = service.Install(state, owner, definition.CardId, "first");
            Assert.That(installed.ActivationCost.Qi, Is.EqualTo(4));
            Assert.That(installed.UpgradeLevel, Is.Zero);
            Assert.That(state.GetPlayer(owner).Resources.Qi, Is.Zero);
            Assert.That(state.ArmedTraps.Count, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => service.Install(state, owner, definition.CardId, "second"));
            Assert.That(state.ArmedTraps.Count, Is.EqualTo(1));
        }

        [TestCase("unit")]
        [TestCase("master")]
        [TestCase("building")]
        public void MeleeAttackOnOwnUnitMasterOrBuilding_RedirectsToRandomEnemyMeleeAndTriggersCounterattack(string targetKind)
        {
            var state = CreateState(PlayerId.AI);
            ArmIllusionArray(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, 4, 0, 0));

            var attacker = PlaceUnit(state, PlayerId.AI, AttackerCoord, "attacker", AttackType.Melee, 25, 100);
            var enemyAlly = PlaceUnit(state, PlayerId.AI, AllyCoord, "enemy-ally", AttackType.Melee, 15, 100);
            var protectedTarget = PlaceProtectedTarget(state, PlayerId.Player, targetKind);
            var protectedHpBefore = protectedTarget.CurrentHp;

            // EnumerateOccupants order on AIBoard: (1,0) enemyAlly before (2,1) Master, so index 0 picks enemyAlly.
            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.AI, attacker.Position, protectedTarget.Position);

            Assert.That(protectedTarget.CurrentHp, Is.EqualTo(protectedHpBefore), "original attack on trap owner's occupant is canceled");
            Assert.That(enemyAlly.CurrentHp, Is.EqualTo(75), "redirected melee attacker deals 25 to its own ally");
            Assert.That(attacker.CurrentHp, Is.EqualTo(85), "melee ally counterattacks for 15");
            Assert.That(attacker.RemainingAttacksThisTurn, Is.Zero);
            Assert.That(state.ArmedTraps, Is.Empty);
            Assert.That(state.Player.Resources.Qi, Is.Zero);
            Assert.That(state.Player.Discard.CardIds, Is.EqualTo(new[] { IllusionArrayCardRules.CardId }));
            Assert.That(state.LastAttackResolution.WasCancelledByTrap, Is.False);
            Assert.That(state.LastAttackResolution.WasRedirectedByTrap, Is.True);
            Assert.That(state.LastAttackResolution.ResolvedTargetOwnerId, Is.EqualTo(PlayerId.AI));
            Assert.That(state.LastAttackResolution.ResolvedTargetCoord, Is.EqualTo(AllyCoord));
            Assert.That(state.TrapEvents.Single().CardId, Is.EqualTo(IllusionArrayCardRules.CardId));
            Assert.That(state.ValuePopupEvents.Any(v => v.Cause == BattleValueChangeCause.NormalAttack && v.RuntimeId == enemyAlly.RuntimeId && v.Amount == 25), Is.True);
            Assert.That(state.ValuePopupEvents.Any(v => v.Cause == BattleValueChangeCause.Counterattack && v.RuntimeId == attacker.RuntimeId && v.Amount == 15), Is.True);
        }

        [Test]
        public void RedirectedMeleeVsMultiHitMeleeCounterattackResolvesAllCounterHits()
        {
            var state = CreateState(PlayerId.AI);
            ArmIllusionArray(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, 4, 0, 0));

            var attacker = PlaceUnit(state, PlayerId.AI, AttackerCoord, "attacker", AttackType.Melee, 10, 100);
            var multiHitAlly = PlaceUnit(state, PlayerId.AI, AllyCoord, "ally-double", AttackType.Melee, 12, 100, hitsPerAttack: 2);

            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.AI, attacker.Position, MasterCoord);

            Assert.That(multiHitAlly.CurrentHp, Is.EqualTo(90));
            Assert.That(attacker.CurrentHp, Is.EqualTo(76), "2-hit melee counterattack deals 12 x 2");
        }

        [Test]
        public void RangedRedirectedAttackDoesNotReceiveCounterattack_AndCanKillOwnMasterToLoseBattle()
        {
            var state = CreateState(PlayerId.AI);
            ArmIllusionArray(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, 4, 0, 0));
            state.AI.Master.CurrentHp = 20;

            var rangedAttacker = PlaceUnit(state, PlayerId.AI, AttackerCoord, "ranged", AttackType.Ranged, 25, 50);

            // Only candidate on AI board besides attacker is AI's Master.
            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.AI, rangedAttacker.Position, MasterCoord);

            Assert.That(state.Player.Master.CurrentHp, Is.EqualTo(333));
            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(-5));
            Assert.That(rangedAttacker.CurrentHp, Is.EqualTo(50), "ranged attack gets no counterattack");
            Assert.That(state.IsEnded, Is.True);
            Assert.That(state.Result.Winner, Is.EqualTo(PlayerId.Player));
        }

        [TestCase(4, 0, 0, 0)]
        [TestCase(2, 3, 0, 1)]
        [TestCase(0, 4, 0, 0)]
        public void ActivationPaysQiFirstWithOneToOneGoldSubstitution(int qi, int gold, int expectedQi, int expectedGold)
        {
            var state = CreateState(PlayerId.AI);
            ArmIllusionArray(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, qi, 0, gold));

            var attacker = PlaceUnit(state, PlayerId.AI, AttackerCoord, "attacker", AttackType.Ranged, 10, 50);
            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.AI, attacker.Position, MasterCoord);

            Assert.That(state.Player.Resources.Qi, Is.EqualTo(expectedQi));
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(expectedGold));
            Assert.That(state.LastAttackResolution.WasRedirectedByTrap, Is.True);
            Assert.That(state.ArmedTraps, Is.Empty);
        }

        [Test]
        public void UnaffordableTrapStaysArmedAndOriginalAttackResolves()
        {
            var state = CreateState(PlayerId.AI);
            ArmIllusionArray(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, 3, 0, 0));

            var attacker = PlaceUnit(state, PlayerId.AI, AttackerCoord, "attacker", AttackType.Ranged, 20, 50);
            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.AI, attacker.Position, MasterCoord);

            Assert.That(state.Player.Master.CurrentHp, Is.EqualTo(313));
            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(333));
            Assert.That(state.ArmedTraps.Count, Is.EqualTo(1));
            Assert.That(state.Player.Resources.Qi, Is.EqualTo(3));
            Assert.That(state.TrapEvents, Is.Empty);
            Assert.That(state.LastAttackResolution.WasRedirectedByTrap, Is.False);
        }

        [Test]
        public void CandidatePoolIncludesEnemyBuildingHidingAndFlying_ExcludesSelfAndSealbound()
        {
            var state = CreateState(PlayerId.AI);
            ArmIllusionArray(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, 4, 0, 0));

            var attacker = PlaceUnit(state, PlayerId.AI, new TileCoord(0, 0), "attacker", AttackType.Melee, 10, 50);
            var hiding = PlaceUnit(state, PlayerId.AI, new TileCoord(1, 0), "hiding", AttackType.Melee, 5, 50, hasHiding: true);
            var flying = PlaceUnit(state, PlayerId.AI, new TileCoord(2, 0), "flying", AttackType.Ranged, 5, 50, hasFlying: true);
            var building = new BuildingState("bldg", "PowerPlant", PlayerId.AI, new TileCoord(3, 0), false, 0, 30);
            state.AIBoard.Place(building.Position, building);
            var sealedUnit = PlaceUnit(state, PlayerId.AI, new TileCoord(4, 0), "sealed", AttackType.Melee, 5, 50);
            sealedUnit.EnterSealbound(2);

            var observedCount = 0;
            new AttackService(new TargetingService(), count =>
            {
                observedCount = count;
                return 0;
            }).Attack(state, PlayerId.AI, attacker.Position, MasterCoord);

            // Eligible on AIBoard: hiding, flying, building, AI Master (4 total; excludes attacker self and sealedUnit).
            Assert.That(observedCount, Is.EqualTo(4));
            Assert.That(state.LastAttackResolution.WasRedirectedByTrap, Is.True);
            Assert.That(hiding.CurrentHp, Is.EqualTo(40));
            Assert.That(hiding.IsHiding, Is.False, "taking HP damage reveals hiding ally");
        }

        [Test]
        public void OpposingMasterAttackingAloneWithoutOtherOccupantsDoesNotTriggerAndKeepsTrapArmed()
        {
            var state = CreateState(PlayerId.AI);
            ArmIllusionArray(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, 4, 0, 0));
            state.AI.Master.RemainingAttacksThisTurn = 1;

            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.AI, MasterCoord, MasterCoord);

            Assert.That(state.Player.Master.CurrentHp, Is.EqualTo(330));
            Assert.That(state.ArmedTraps.Count, Is.EqualTo(1));
            Assert.That(state.Player.Resources.Qi, Is.EqualTo(4));
            Assert.That(state.TrapEvents, Is.Empty);
        }

        [Test]
        public void FollowsInstallationOrderWithOtherTrapsAndConsumesOnlyFirstMatching()
        {
            var state = CreateState(PlayerId.AI);
            ArmIllusionArray(state, PlayerId.Player);
            var mirror = TrapMirrorFieldCardRules.CreateDefinition();
            state.ArmedTraps.Add(new ArmedTrapState("mirror-1", PlayerId.Player, mirror.CardId,
                mirror.TriggerType, mirror.EffectType, mirror.ActivationCost, 1));
            state.Player.Resources.Add(new ResourceSet(2, 4, 0, 0));

            var attacker = PlaceUnit(state, PlayerId.AI, AttackerCoord, "attacker", AttackType.Ranged, 20, 100);
            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.AI, attacker.Position, MasterCoord);

            Assert.That(state.TrapEvents.Single().CardId, Is.EqualTo(IllusionArrayCardRules.CardId));
            Assert.That(state.ArmedTraps.Single().CardId, Is.EqualTo(TrapMirrorFieldCardRules.CardId));
            Assert.That(state.Player.Resources.Qi, Is.Zero);
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(2));
            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(313));
        }

        [Test]
        public void CombatLogAndTooltipCatalogDescribeIllusionArray()
        {
            var logText = BattleCombatLogEntryFormatter.Format(
                new BattleCombatLogEntryDto
                {
                    EntryType = BattleCombatLogEntryType.TrapTriggered,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = IllusionArrayCardRules.CardId,
                    TargetCardId = "Goblin"
                },
                id => id == IllusionArrayCardRules.CardId ? IllusionArrayCardRules.DisplayName : "고블린");
            Assert.That(logText, Does.Contain("트랩-진법").And.Contain("고블린").And.Contain("취소").And.Contain("무작위"));

            var state = CreateState(PlayerId.Player);
            ArmIllusionArray(state, PlayerId.Player);
            var tooltips = OccupantStatusTooltipCatalog.BuildAttached(null, state.Player.Master, state, _ => IllusionArrayCardRules.CreateDefinition());
            var trapTooltip = tooltips.Single(entry => entry.Title.Contains("트랩-진법"));
            Assert.That(trapTooltip.Description, Does.Contain("기 4").And.Contain("내 소환물").And.Contain("무작위"));
        }

        private static BattleState CreateState(PlayerId activePlayer)
        {
            var playerBoard = new BoardState();
            var aiBoard = new BoardState();
            var playerMaster = new MasterState("p-master", PlayerId.Player, MasterCoord, 3, 333);
            var aiMaster = new MasterState("a-master", PlayerId.AI, MasterCoord, 3, 333);
            playerBoard.Place(MasterCoord, playerMaster);
            aiBoard.Place(MasterCoord, aiMaster);
            var state = new BattleState(
                new PlayerState(PlayerId.Player, new ResourceSet(), new DeckState(Array.Empty<string>()), new HandState(), new DiscardState(), playerMaster),
                new PlayerState(PlayerId.AI, new ResourceSet(), new DeckState(Array.Empty<string>()), new HandState(), new DiscardState(), aiMaster),
                playerBoard,
                aiBoard);
            state.StartNextTurn(activePlayer);
            state.SetPhase(PhaseType.Main);
            return state;
        }

        private static void ArmIllusionArray(BattleState state, PlayerId owner)
        {
            var definition = IllusionArrayCardRules.CreateDefinition();
            state.ArmedTraps.Add(new ArmedTrapState(
                "illusion-" + owner,
                owner,
                definition.CardId,
                definition.TriggerType,
                definition.EffectType,
                definition.ActivationCost,
                1));
        }

        private static UnitState PlaceUnit(
            BattleState state,
            PlayerId owner,
            TileCoord coord,
            string runtimeId,
            AttackType attackType,
            int attack,
            int hp,
            int hitsPerAttack = 1,
            bool hasHiding = false,
            bool hasFlying = false)
        {
            var unit = new UnitState(
                runtimeId,
                "Goblin",
                owner,
                coord,
                attackType,
                attack,
                hp,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0,
                hitsPerAttack: hitsPerAttack,
                hasHiding: hasHiding,
                hasFlying: hasFlying);
            unit.HasSummoningSickness = false;
            unit.RemainingAttacksThisTurn = 1;
            state.GetBoard(owner).Place(coord, unit);
            return unit;
        }

        private static OccupantState PlaceProtectedTarget(BattleState state, PlayerId owner, string targetKind)
        {
            if (targetKind == "master")
            {
                return state.GetPlayer(owner).Master;
            }

            if (targetKind == "building")
            {
                var building = new BuildingState("protected-bldg", "PowerPlant", owner, DefenderCoord, false, 0, 50);
                state.GetBoard(owner).Place(DefenderCoord, building);
                return building;
            }

            return PlaceUnit(state, owner, DefenderCoord, "protected-unit", AttackType.Melee, 10, 50);
        }
    }
}
