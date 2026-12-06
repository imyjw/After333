using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Cards;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    // 트랩-반탄강기, user-confirmed 2026-11-23 (see ReboundingQiCardRules).
    public sealed class ReboundingQiTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private static readonly TileCoord MasterCoord = new TileCoord(2, 1);
        private static readonly TileCoord AttackerCoord = new TileCoord(0, 1);
        private static readonly TileCoord UnitCoord = new TileCoord(1, 0);

        [Test]
        public void JsonNativeCatalogAndUpgradeAgree()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.Errors, Is.Empty);
            var record = database.Cards.Single(card => card.Id == ReboundingQiCardRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("트랩-반탄강기"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Murim));
            Assert.That(record.IncludeInDraft && record.IncludeInRewards, Is.True);
            Assert.That(record.SpecialEffectText, Is.EqualTo(ReboundingQiCardRules.SpecialEffectText));

            var shared = (TrapSpellCardDefinition)database.CreateProvider().GetRequired(ReboundingQiCardRules.CardId);
            var asset = AssetDatabase.LoadAssetAtPath<TrapSpellCardDefinitionAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/ReboundingQi.asset");
            Assert.That(asset, Is.Not.Null);
            var native = (TrapSpellCardDefinition)asset.ToDefinition();
            foreach (var definition in new[] { shared, native })
            {
                Assert.That(definition.Cost.Mana + definition.Cost.Qi + definition.Cost.Power + definition.Cost.Gold, Is.Zero, "free install");
                Assert.That(definition.ActivationCost.Qi, Is.EqualTo(2));
                Assert.That(definition.ActivationCost.Mana + definition.ActivationCost.Power + definition.ActivationCost.Gold, Is.Zero);
                Assert.That(definition.TriggerType, Is.EqualTo(TrapTriggerType.EnemyUnitAttacksUnit));
                Assert.That(definition.EffectType, Is.EqualTo(TrapEffectType.CancelAttackAndDamageAttackerPhysical));
                Assert.That(definition.Damage, Is.EqualTo(30));
                Assert.That(definition.DisplayName, Is.EqualTo(ReboundingQiCardRules.DisplayName));
                Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            }
            Assert.That(asset.SpecialEffectText, Is.EqualTo(ReboundingQiCardRules.SpecialEffectText));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == ReboundingQiCardRules.CardId), Is.EqualTo(1));
            Assert.That(CardArtworkLibrary.TryGetArtwork(ReboundingQiCardRules.CardId, out _), Is.True);

            Assert.That(CardStatDisplay.TryCreate(shared, 0, out var level0), Is.True);
            Assert.That(level0.Attack, Is.EqualTo(30));
            Assert.That(CardStatDisplay.TryCreate(shared, 3, out var level3), Is.True);
            Assert.That(level3.Attack, Is.EqualTo(39), "+3 damage per upgrade level (user 2026-12-01)");
        }

        [Test]
        public void InstallCapturesLevelDamageAndOnlyOneCopyMayBeArmed()
        {
            var state = State(PlayerId.Player);
            var definition = ReboundingQiCardRules.CreateDefinition();
            var levels = new InMemoryCardUpgradeLevelProvider();
            levels.SetUpgradeLevel(PlayerId.Player, definition.CardId, 2);
            state.Player.Hand.Add(definition.CardId, "first", false);
            state.Player.Hand.Add(definition.CardId, "second", false);
            var service = new TrapService(new InMemoryCardDefinitionProvider(new[] { definition }), levels);
            var installed = service.Install(state, PlayerId.Player, definition.CardId, "first");
            Assert.That(installed.UpgradeLevel, Is.EqualTo(2));
            Assert.That(installed.EffectAmount, Is.EqualTo(36));
            Assert.Throws<InvalidOperationException>(() => service.Install(state, PlayerId.Player, definition.CardId, "second"));
        }

        [TestCase(false, AttackType.Melee)]
        [TestCase(true, AttackType.Melee)]
        [TestCase(false, AttackType.Ranged)]
        [TestCase(true, AttackType.Ranged)]
        public void AttackOnOwnUnitOrMaster_IsCanceledAndAttackerTakesPhysicalDamage(bool masterTarget, AttackType attackType)
        {
            var state = State(PlayerId.Player);
            Arm(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, 2, 0, 0));
            var attacker = Attacker(state, PlayerId.AI, attackType, physicalDefense: 5);
            var target = Target(state, PlayerId.Player, masterTarget);
            var targetHp = target.CurrentHp;

            Attack(state, attacker, target);

            Assert.That(target.CurrentHp, Is.EqualTo(targetHp), "attack canceled");
            Assert.That(attacker.CurrentHp, Is.EqualTo(75), "30 physical minus physical defense 5");
            Assert.That(attacker.RemainingAttacksThisTurn, Is.Zero);
            Assert.That(state.LastAttackResolution.WasCancelledByTrap, Is.True);
            Assert.That(state.ArmedTraps, Is.Empty);
            Assert.That(state.Player.Resources.Qi, Is.Zero);
            Assert.That(state.Player.Discard.CardIds, Is.EqualTo(new[] { ReboundingQiCardRules.CardId }));
            var popup = state.ValuePopupEvents.Single();
            Assert.That(popup.Amount, Is.EqualTo(25));
            Assert.That(popup.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(popup.SourceCardId, Is.EqualTo(ReboundingQiCardRules.CardId));
            Assert.That(popup.RuntimeId, Is.EqualTo(attacker.RuntimeId));
            var trigger = state.TrapEvents.Single();
            Assert.That(trigger.CardId, Is.EqualTo(ReboundingQiCardRules.CardId));
            Assert.That(trigger.TargetRuntimeId, Is.EqualTo(attacker.RuntimeId));
            Assert.That(trigger.EffectAmount, Is.EqualTo(30));
        }

        [Test]
        public void QiShortfallIsPaidWithGold_AndUnaffordableTrapStaysArmedWhileAttackProceeds()
        {
            var state = State(PlayerId.Player);
            Arm(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, 1, 0, 1));
            var attacker = Attacker(state, PlayerId.AI, AttackType.Ranged);
            var target = Target(state, PlayerId.Player, master: false);
            Attack(state, attacker, target);
            Assert.That(state.LastAttackResolution.WasCancelledByTrap, Is.True);
            Assert.That(state.Player.Resources.Qi + state.Player.Resources.Gold, Is.Zero);

            var poor = State(PlayerId.Player);
            Arm(poor, PlayerId.Player);
            var poorAttacker = Attacker(poor, PlayerId.AI, AttackType.Ranged);
            var poorTarget = Target(poor, PlayerId.Player, master: false);
            var hp = poorTarget.CurrentHp;
            Attack(poor, poorAttacker, poorTarget);
            Assert.That(poor.LastAttackResolution.WasCancelledByTrap, Is.False);
            Assert.That(poorTarget.CurrentHp, Is.LessThan(hp), "the original attack resolves");
            Assert.That(poor.ArmedTraps.Count, Is.EqualTo(1));
        }

        [Test]
        public void LethalReboundDestroysAttacker_AndBuildingTargetsDoNotTrigger()
        {
            var state = State(PlayerId.Player);
            Arm(state, PlayerId.Player);
            state.Player.Resources.Add(new ResourceSet(0, 4, 0, 0));
            var attacker = Attacker(state, PlayerId.AI, AttackType.Ranged, hp: 30);
            var building = new BuildingState("wall", "Goblin", PlayerId.Player, new TileCoord(3, 0), false, 0, 50);
            state.PlayerBoard.Place(building.Position, building);
            Attack(state, attacker, building);
            Assert.That(state.LastAttackResolution.WasCancelledByTrap, Is.False, "buildings are not protected");
            Assert.That(state.ArmedTraps.Count, Is.EqualTo(1));

            attacker.RemainingAttacksThisTurn = 1;
            var unit = Target(state, PlayerId.Player, master: false);
            Attack(state, attacker, unit);
            Assert.That(state.LastAttackResolution.WasCancelledByTrap, Is.True);
            Assert.That(state.AIBoard.GetOccupant(AttackerCoord), Is.Null, "30 physical damage destroys a 30 HP attacker");
        }

        [Test]
        public void ArmedTrapTooltipShowsCapturedDamage()
        {
            var state = State(PlayerId.Player);
            Arm(state, PlayerId.Player);
            var entries = OccupantStatusTooltipCatalog.BuildAttached(null, state.Player.Master, state);
            Assert.That(entries.Any(entry => entry.Title.Contains("반탄강기") && entry.Description.Contains("물리 피해 30")), Is.True);
        }

        private static BattleState State(PlayerId owner)
        {
            var playerMaster = new MasterState("master-player", PlayerId.Player, MasterCoord, 3, 333);
            var aiMaster = new MasterState("master-ai", PlayerId.AI, MasterCoord, 3, 333);
            var player = new PlayerState(PlayerId.Player, new ResourceSet(), new DeckState(Array.Empty<string>()),
                new HandState(), new DiscardState(), playerMaster);
            var ai = new PlayerState(PlayerId.AI, new ResourceSet(), new DeckState(Array.Empty<string>()),
                new HandState(), new DiscardState(), aiMaster);
            var playerBoard = new BoardState(); playerBoard.Place(MasterCoord, playerMaster);
            var aiBoard = new BoardState(); aiBoard.Place(MasterCoord, aiMaster);
            var state = new BattleState(player, ai, playerBoard, aiBoard);
            state.RestoreRuntimeState(5, owner, PhaseType.Main);
            return state;
        }

        private static void Arm(BattleState state, PlayerId owner)
        {
            var definition = ReboundingQiCardRules.CreateDefinition();
            state.SetActivePlayer(owner);
            state.GetPlayer(owner).Hand.Add(definition.CardId, definition.CardId + "-armed", false);
            new TrapService(new InMemoryCardDefinitionProvider(new[] { definition }))
                .Install(state, owner, definition.CardId, definition.CardId + "-armed");
        }

        private static UnitState Attacker(BattleState state, PlayerId owner, AttackType attackType,
            int physicalDefense = 0, int hp = 100)
        {
            var result = new UnitState("attacker", "Golem", owner, AttackerCoord, attackType, 20, hp,
                true, false, 0, physicalDefense: physicalDefense);
            result.HasSummoningSickness = false;
            result.RemainingAttacksThisTurn = 1;
            state.GetBoard(owner).Place(result.Position, result);
            return result;
        }

        private static OccupantState Target(BattleState state, PlayerId owner, bool master)
        {
            if (master) return state.GetPlayer(owner).Master;
            var result = new UnitState("target", "Golem", owner, UnitCoord, AttackType.Melee, 50, 100, true, false, 0);
            state.GetBoard(owner).Place(result.Position, result);
            return result;
        }

        private static void Attack(BattleState state, OccupantState attacker, OccupantState target)
        {
            state.SetActivePlayer(attacker.OwnerId);
            state.ClearTrapEvents();
            state.ClearValuePopupEvents();
            new AttackService().Attack(state, attacker.OwnerId, attacker.Position, target.Position);
        }
    }
}
