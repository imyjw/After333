using System.Collections.Generic;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;

namespace Project333.Runtime.Presentation.Battle
{
    public static class OpponentPlayedCardRevealRules
    {
        public static bool ShouldReveal(BattleEventDto battleEvent)
        {
            if (battleEvent == null) return false;
            // Installation has no public card identity; activation publicly reveals the card to both seats.
            if (battleEvent.EventType == BattleEventType.TrapInstalled)
                return battleEvent.SourceOwnerId == PlayerId.AI;
            if (battleEvent.EventType == BattleEventType.TrapTriggered)
                return !string.IsNullOrWhiteSpace(battleEvent.CardId);
            if (battleEvent.SourceOwnerId != PlayerId.AI || string.IsNullOrWhiteSpace(battleEvent.CardId)) return false;
            return battleEvent.EventType == BattleEventType.CardPlayed ||
                   battleEvent.EventType == BattleEventType.SpellCast;
        }

        // An opponent's card play or spell: its reveal is shown first and the card's own result waits for it.
        public static bool LeadsItsPresentation(BattleEventDto battleEvent)
        {
            return ShouldReveal(battleEvent) &&
                   (battleEvent.EventType == BattleEventType.CardPlayed || battleEvent.EventType == BattleEventType.SpellCast);
        }

        public static bool HasLeadingCardPlay(IReadOnlyList<BattleEventDto> battleEvents)
        {
            if (battleEvents == null) return false;
            for (var index = 0; index < battleEvents.Count; index++)
                if (LeadsItsPresentation(battleEvents[index])) return true;
            return false;
        }

        public static bool HasBoardCardPlay(IReadOnlyList<BattleEventDto> battleEvents)
        {
            if (battleEvents == null) return false;
            for (var index = 0; index < battleEvents.Count; index++)
                if (IsBoardCardPlay(battleEvents[index])) return true;
            return false;
        }

        public static bool IsBoardCardPlay(BattleEventDto battleEvent)
        {
            return ShouldReveal(battleEvent) && battleEvent.EventType == BattleEventType.CardPlayed;
        }

        public static float ResolveDisplayDuration(bool hasWaitingCards, float normalDisplaySeconds, float queuedDisplaySeconds)
        {
            var normal = normalDisplaySeconds < 0f ? 0f : normalDisplaySeconds;
            var queued = queuedDisplaySeconds < 0f ? 0f : queuedDisplaySeconds;
            return hasWaitingCards ? queued : normal;
        }
    }
}
