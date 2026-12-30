using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Tutorial
{
    // Local practice only. The presenter reads the same battle the session advances.
    public sealed class IntroTutorialBattle
    {
        public static readonly TileCoord MasterTile = TutorialResourceBattle.MasterTile;
        public static readonly TileCoord WeaverTile = new TileCoord(1, 1);
        public static readonly TileCoord ArcherTile = new TileCoord(3, 0);
        public static readonly TileCoord GoblinTile = new TileCoord(MasterTile.Column, 0);
        public const int AssistedHp = 20;

        private readonly TargetingService _targeting = new TargetingService();
        public LocalBattleGateway Gateway { get; }
        public BattleState State => Gateway.CurrentBattleState;
        public bool ArcherUsed { get; private set; }
        public bool FireballUsed { get; private set; }

        internal IntroTutorialBattle(ICardDefinitionProvider provider, IReadOnlyList<string> deck)
        {
            var processor = new BattleCommandProcessor(new PlayCardService(provider), new SpellService(provider),
                new MoveService(), new AttackService(), new EndTurnService());
            Gateway = new LocalBattleGateway(new BattleFlowController(
                new BattleSetupService(new TutorialResourceBattle.OrderedDeck()), new MulliganService(),
                new TurnStartService(provider), processor));
            Gateway.StartBattle(new BattleSetupRequest(IntroTutorialDeck.InDrawOrder(deck, false),
                IntroTutorialDeck.InDrawOrder(deck, true), PlayerId.Player));
        }

        internal void ExchangeGoblin()
        {
            Gateway.ApplyMulligan(PlayerId.Player, new[] { "Goblin" }, new TutorialResourceBattle.MulliganDeck());
            Gateway.ResolveTurnStart();
        }

        internal void ChangeTurn()
        {
            Gateway.EndTurn();
            Gateway.ResolveTurnStart();
        }

        internal void PlayOpponentCard(bool spell)
        {
            var card = State.AI.Hand.GetCardForPlay(spell ? "RPG" : "Goblin");
            if (card == null) throw new InvalidOperationException("Missing scripted opponent card.");
            if (spell)
                Gateway.ExecuteCommand(PlayerId.AI, new CastDamageSpellCommand(card.CardId, PlayerId.Player, WeaverTile, card.RuntimeId));
            else
                Gateway.ExecuteCommand(PlayerId.AI, new PlayUnitCardCommand(card.CardId, GoblinTile, card.RuntimeId));
        }

        internal void Assist()
        {
            // A single staging change, never a damage command or combat log event.
            State.AI.Master.CurrentHp = AssistedHp;
        }

        internal bool Allows(IntroCue cue, IBattleCommand command)
        {
            if (State.IsEnded || State.Phase != PhaseType.Main || State.ActivePlayerId != PlayerId.Player) return false;
            if (command is IHandCardCommand hand &&
                (string.IsNullOrWhiteSpace(hand.HandCardRuntimeId) ||
                 !State.Player.Hand.Contains(hand.CardId, hand.HandCardRuntimeId))) return false;

            switch (cue)
            {
                case IntroCue.SelectWeaver: // Direct drag also completes the selection.
                case IntroCue.SummonWeaver:
                    return command is PlayUnitCardCommand weaver && !weaver.HasDeployTarget &&
                        weaver.CardId == "ManaWeaver" && weaver.TargetCoord.Equals(WeaverTile);
                case IntroCue.SummonArcher:
                    return command is PlayUnitCardCommand archer && !archer.HasDeployTarget &&
                        archer.CardId == "SkeletonArcher" && archer.TargetCoord.Equals(ArcherTile);
                case IntroCue.BlockedAttack:
                    // Match only this specific rejection, never treat arbitrary exceptions as progress.
                    return IsAttack(command, MasterTile, MasterTile) &&
                        State.AIBoard.GetOccupant(GoblinTile)?.CardId == "Goblin" &&
                        State.Player.Master.RemainingAttacksThisTurn > 0 &&
                        !_targeting.CanTarget(State, PlayerId.Player, MasterTile, MasterTile) &&
                        _targeting.CanTarget(State, PlayerId.Player, MasterTile, GoblinTile);
                case IntroCue.AttackGoblin:
                    return IsAttack(command, MasterTile, GoblinTile);
                case IntroCue.FinishFight:
                case IntroCue.LastHit:
                    return (!ArcherUsed && IsAttack(command, ArcherTile, MasterTile)) ||
                        (!FireballUsed && command is CastDamageSpellCommand spell && spell.CardId == "firebolt" &&
                         spell.TargetOwnerId == PlayerId.AI && spell.TargetCoord.Equals(MasterTile));
                default:
                    return false;
            }
        }

        private static bool IsAttack(IBattleCommand command, TileCoord from, TileCoord to) =>
            command is AttackCommand attack && attack.AttackerCoord.Equals(from) && attack.TargetCoord.Equals(to);

        internal void Execute(IntroCue cue, IBattleCommand command)
        {
            if (cue == IntroCue.BlockedAttack) return; // TargetingService rejected it. Keep the attack.
            Gateway.ExecuteCommand(PlayerId.Player, command);
            if (cue != IntroCue.FinishFight && cue != IntroCue.LastHit) return;
            if (command is AttackCommand) ArcherUsed = true;
            else FireballUsed = true;
            if (cue == IntroCue.LastHit && (!State.IsEnded || State.Result.Winner != PlayerId.Player))
                throw new InvalidOperationException("Expected the two practice hits to defeat the enemy master.");
        }
    }
}
