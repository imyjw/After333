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
using Project333.Runtime.Presentation.Cards;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    // 폐관수련, user-confirmed 2026-11-23 (see ClosedDoorTrainingRules).
    public sealed class ClosedDoorTrainingTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";

        [Test]
        public void JsonNativeCatalogArtworkAndTooltipAgree()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            Assert.That(CardDatabaseValidator.Validate(database).Errors, Is.Empty);
            var record = database.Cards.Single(card => card.Id == ClosedDoorTrainingRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("폐관수련"));
            Assert.That(record.EffectText, Is.EqualTo(ClosedDoorTrainingRules.EffectText));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);

            var shared = (ScriptedSpellCardDefinition)database.CreateProvider().GetRequired(ClosedDoorTrainingRules.CardId);
            Assert.That(shared.Cost.Qi, Is.EqualTo(3));
            Assert.That(shared.Cost.Mana + shared.Cost.Gold + shared.Cost.Power, Is.Zero);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(shared), Is.False);
            Assert.That(SpellCardUseRules.IsUntargeted(shared), Is.True);

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/Cards/ClosedDoorTraining.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.EffectText, Is.EqualTo(ClosedDoorTrainingRules.EffectText));
            var native = (ScriptedSpellCardDefinition)asset.ToDefinition();
            Assert.That(native.EffectId, Is.EqualTo(ClosedDoorTrainingRules.EffectId));
            Assert.That(native.Cost.Qi, Is.EqualTo(3));
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == ClosedDoorTrainingRules.CardId), Is.EqualTo(1));
            Assert.That(CardArtworkLibrary.TryGetArtwork(ClosedDoorTrainingRules.CardId, out _), Is.True);

            var tooltip = OccupantSpecialEffectTooltipCatalog.Build(shared).Single(entry => entry.Title == "생산");
            Assert.That(tooltip.Description, Is.EqualTo("내 턴 시작 시, 자원을 획득한다."));
        }

        [Test]
        public void SevenTurnEndsLockTheMasterAndGrantQiAtThreeOwnTurnStarts()
        {
            var flow = Flow(out var state);
            state.Player.Resources.Add(new ResourceSet(0, 3, 0, 0));
            state.Player.Hand.Add(ClosedDoorTrainingRules.CardId, "training", false);
            var master = state.Player.Master;

            flow.ExecuteCommand(PlayerId.Player, new CastScriptedSpellCommand(ClosedDoorTrainingRules.CardId, "training"));
            Assert.That(master.IsInClosedDoorTraining, Is.True);
            Assert.That(master.CannotAttack && master.CannotCounterattack && master.CannotMoveDueToState, Is.True);
            Assert.That(state.Player.Resources.Qi, Is.Zero);
            Assert.That(state.Player.Hand.Cards.Any(card => card.CardId == ClosedDoorTrainingRules.CardId), Is.False);

            var qiGains = 0;
            for (var turnEnd = 1; turnEnd <= ClosedDoorTrainingRules.TurnEnds; turnEnd++)
            {
                Assert.That(master.IsInClosedDoorTraining, Is.True, "still locked before turn end " + turnEnd);
                var qiBefore = state.Player.Resources.Qi;
                flow.EndTurn();
                flow.ResolveTurnStart();
                if (state.ActivePlayerId == PlayerId.Player && state.Player.Resources.Qi > qiBefore) qiGains++;
            }
            Assert.That(master.IsInClosedDoorTraining, Is.False, "released after 7 turn ends of both players");
            Assert.That(master.CannotAttack || master.CannotMoveDueToState, Is.False);
            Assert.That(qiGains, Is.EqualTo(3), "Qi +2 only at the caster's own turn starts");
            Assert.That(state.Player.Resources.Qi, Is.EqualTo(6));
        }

        [Test]
        public void LockedMasterCannotAttackMoveSwapOrCounterattack()
        {
            var state = State();
            var master = state.Player.Master;
            master.StartClosedDoorTraining(ClosedDoorTrainingRules.TurnEnds);
            master.HasSummoningSickness = false;
            master.RemainingAttacksThisTurn = 1;
            var enemy = Unit(state, PlayerId.AI, new TileCoord(2, 0), "enemy");

            Assert.Throws<InvalidOperationException>(() =>
                new AttackService().Attack(state, PlayerId.Player, master.Position, enemy.Position));
            Assert.Throws<InvalidOperationException>(() =>
                new MoveService().Move(state, PlayerId.Player, master.Position, new TileCoord(1, 1)));
            var ally = Unit(state, PlayerId.Player, new TileCoord(3, 1), "ally");
            Assert.Throws<InvalidOperationException>(() =>
                new MoveService().Move(state, PlayerId.Player, ally.Position, master.Position), "swap with the master is blocked");

            // An enemy melee attack on the master gets no counterattack.
            state.SetActivePlayer(PlayerId.AI);
            var attacker = Unit(state, PlayerId.AI, new TileCoord(1, 1), "attacker");
            state.AIBoard.Remove(enemy.Position);
            new AttackService().Attack(state, PlayerId.AI, attacker.Position, master.Position);
            Assert.That(master.CurrentHp, Is.EqualTo(313));
            Assert.That(attacker.CurrentHp, Is.EqualTo(attacker.MaxHp), "no counterattack from the locked master");
        }

        [Test]
        public void CannotCastAgainWhileActive_AndStateSurvivesOnlineProjectionAndAiCopy()
        {
            var flow = Flow(out var state);
            state.Player.Resources.Add(new ResourceSet(0, 6, 0, 0));
            state.Player.Hand.Add(ClosedDoorTrainingRules.CardId, "first", false);
            state.Player.Hand.Add(ClosedDoorTrainingRules.CardId, "second", false);
            flow.ExecuteCommand(PlayerId.Player, new CastScriptedSpellCommand(ClosedDoorTrainingRules.CardId, "first"));
            Assert.Throws<InvalidOperationException>(() =>
                flow.ExecuteCommand(PlayerId.Player, new CastScriptedSpellCommand(ClosedDoorTrainingRules.CardId, "second")));
            Assert.That(state.Player.Resources.Qi, Is.EqualTo(3), "a rejected cast pays nothing");
            Assert.That(state.Player.Hand.Cards.Any(card => card.RuntimeId == "second"), Is.True);

            var dto = new BattleStateViewFactory().CreateForPlayer(state, "closed-door", PlayerId.Player);
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(dto);
            Assert.That(projected.Player.Master.ClosedDoorTurnEndsRemaining, Is.EqualTo(7));
            Assert.That(AiBattleStateCopy.Create(state).Player.Master.ClosedDoorTurnEndsRemaining, Is.EqualTo(7));

            var tooltip = OccupantStatusTooltipCatalog.BuildAttached(null, state.Player.Master, state)
                .Single(entry => entry.Title == "폐관수련 (남은 7턴)");
            Assert.That(tooltip.Description, Is.EqualTo("공격·반격·이동 불가, 내 턴 시작 시 기+2"));
            Assert.That(tooltip.Description, Does.Not.Contain("남은"));
        }

        private static BattleFlowController Flow(out BattleState state)
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath)).CreateProvider();
            var flow = new BattleFlowController(
                new BattleSetupService(),
                new MulliganService(),
                new TurnStartService(),
                new BattleCommandProcessor(
                    new PlayCardService(provider),
                    new SpellService(provider),
                    new MoveService(),
                    new AttackService(new TargetingService()),
                    new EndTurnService()));
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            state = flow.StartBattle(new BattleSetupRequest(deck, deck, PlayerId.Player));
            flow.PassMulligan(PlayerId.Player);
            if (state.Phase == PhaseType.Mulligan) flow.PassMulligan(PlayerId.AI);
            if (state.Phase == PhaseType.TurnStart) flow.ResolveTurnStart();
            Assert.That(state.ActivePlayerId, Is.EqualTo(PlayerId.Player));
            Assert.That(state.Phase, Is.EqualTo(PhaseType.Main));
            return flow;
        }

        private static BattleState State()
        {
            var deck = Enumerable.Range(0, 10).Select(i => "deck-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.SetPhase(PhaseType.Main);
            return state;
        }

        private static UnitState Unit(BattleState state, PlayerId owner, TileCoord coord, string id)
        {
            var unit = new UnitState(id, "Goblin", owner, coord, AttackType.Melee, 20, 50, true, false, 0);
            unit.HasSummoningSickness = false;
            unit.RemainingAttacksThisTurn = 1;
            state.GetBoard(owner).Place(coord, unit);
            return unit;
        }
    }
}
