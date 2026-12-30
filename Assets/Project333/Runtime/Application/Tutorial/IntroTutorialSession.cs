using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Tutorial
{
    public enum IntroTutorialStatus { InProgress, Completed, Skipped }

    // One instance per attempt. No global account, scene, real run or persistent state.
    public sealed class IntroTutorialSession
    {
        private int _index;
        public IntroTutorialStep Current => IntroTutorialStep.Script[_index];
        public IntroCue Cue => Current.Cue;
        public IntroTutorialStatus Status { get; private set; } = IntroTutorialStatus.InProgress;
        public bool IsActive => Status == IntroTutorialStatus.InProgress;
        public bool HasUnclaimedGift { get; }
        public IntroTutorialBattle Battle { get; private set; }
        public IReadOnlyList<string> DraftCardIds { get; private set; } = Array.Empty<string>();
        public IReadOnlyList<string> Offer => !IsActive ? Array.Empty<string>() :
            Cue == IntroCue.Legendary ? IntroTutorialDeck.LegendaryOffer :
            Cue == IntroCue.SecondPick ? IntroTutorialDeck.SecondOffer : Array.Empty<string>();

        public IntroTutorialSession(bool hasUnclaimedGift = false)
        {
            HasUnclaimedGift = hasUnclaimedGift;
        }

        public bool TrySkip()
        {
            if (!IsActive) return false;
            Status = IntroTutorialStatus.Skipped;
            return true;
        }

        public bool TryPick(string cardId)
        {
            foreach (var offered in Offer)
            {
                if (offered != cardId) continue;
                DraftCardIds = Cue == IntroCue.Legendary
                    ? Array.AsReadOnly(new[] { cardId })
                    : Array.AsReadOnly(new[] { DraftCardIds[0], cardId });
                return Advance();
            }
            return false;
        }

        public bool TryStartBattle(ICardDefinitionProvider provider)
        {
            if (!IsActive || Cue != IntroCue.StartBattle || provider == null) return false;
            Battle = new IntroTutorialBattle(provider, DraftCardIds);
            return Advance();
        }

        public bool TrySetMulligan(string cardId, bool selected)
        {
            if (!IsActive || cardId != "Goblin") return false;
            if (selected && Cue == IntroCue.Mulligan) return Advance();
            if (!selected && Cue == IntroCue.ConfirmMulligan) return TryCancelSelection();
            return false;
        }

        public bool TryConfirmMulligan(IReadOnlyList<string> selected)
        {
            if (!IsActive || Cue != IntroCue.ConfirmMulligan || selected == null ||
                selected.Count != 1 || selected[0] != "Goblin") return false;
            Battle.ExchangeGoblin();
            return Advance();
        }

        public bool TrySelectWeaver(string runtimeId) =>
            IsActive && Cue == IntroCue.SelectWeaver && !string.IsNullOrWhiteSpace(runtimeId) &&
            Battle.State.Player.Hand.Contains("ManaWeaver", runtimeId) && Advance();

        public bool TrySelectMaster(TileCoord playerTile) =>
            IsActive && Cue == IntroCue.SelectMaster && playerTile.Equals(IntroTutorialBattle.MasterTile) && Advance();

        public bool TryCancelSelection()
        {
            if (!IsActive || (Cue != IntroCue.ConfirmMulligan && Cue != IntroCue.SummonWeaver &&
                Cue != IntroCue.BlockedAttack)) return false;
            _index--;
            return true;
        }

        public bool Allows(IBattleCommand command) => IsActive && Battle != null && Battle.Allows(Cue, command);

        // The session owns command execution. Do not submit again through the scene's gateway.
        public bool TryExecute(IBattleCommand command)
        {
            if (!Allows(command)) return false;
            Battle.Execute(Cue, command);
            if (Cue == IntroCue.SelectWeaver) _index++; // Selection and drop in one gesture.
            return Advance();
        }

        // Pass the cue captured when binding the button or beginning the animation.
        // Never run Automatic cues in a loop: present each result before signaling the next.
        public bool TryProceed(IntroCue expected)
        {
            if (!IsActive || Cue != expected) return false;
            switch (Cue)
            {
                case IntroCue.CompleteDeck:
                    DraftCardIds = IntroTutorialDeck.Complete(DraftCardIds[0], DraftCardIds[1]);
                    break;
                case IntroCue.EndFirst:
                case IntroCue.EndSecond:
                case IntroCue.AfterGoblin:
                case IntroCue.AfterSpell:
                    Battle.ChangeTurn();
                    break;
                case IntroCue.EnemyGoblin:
                case IntroCue.EnemySpell:
                    Battle.PlayOpponentCard(Cue == IntroCue.EnemySpell);
                    break;
                case IntroCue.Assist:
                    Battle.Assist();
                    break;
                case IntroCue.WaitForCounter:
                case IntroCue.WaitForVictory:
                case IntroCue.StartRun:
                    break;
                case IntroCue.Victory:
                    if (!HasUnclaimedGift) return Complete();
                    break;
                case IntroCue.Gift:
                    return Complete();
                default:
                    if (Current.Input != IntroInput.Next) return false;
                    break;
            }
            return Advance();
        }

        private bool Advance()
        {
            _index++;
            return true;
        }

        private bool Complete()
        {
            Status = IntroTutorialStatus.Completed;
            return true;
        }
    }
}
