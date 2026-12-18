using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Online;

namespace Project333.Runtime.Presentation.Draft
{
    // Automatic return to an interrupted battle (CC-20261212-05). The deck screen already polls
    // /battle/reconnect-status every few seconds for its battle buttons, so it hands what it finds to the
    // shared coordinator instead of being polled a second time. The deck-building screen does not poll and
    // leaves the checks to the coordinator.
    public sealed partial class DraftSceneController : IBattleAutoReturnHost
    {
        public bool CanLeaveForBattleAutoReturn =>
            !IsTutorialPracticeMode &&
            !_isLoadingBattleScene &&
            !_isPreparingBattle &&
            !_isPvpMatchmakingActive &&
            !_isCancellingPvpMatchmaking &&
            !_isSavingDraftPicks &&
            !_isSavingCompletedDeck &&
            !_isClaimingRewards &&
            !_isAbandoningRun &&
            !_isReturningToStartFromDeckBuilding &&
            !_isDailyBusy;

        // In Daily Dungeon mode (CC-20261212-08) the deck screen does not poll; the coordinator checks for it.
        public bool ReportsBattleReconnectStatus => !IsTutorialPracticeMode && !IsDeckBuildingScene() && !IsDailyDungeonMode;

        private void OnEnable()
        {
            Project333.Runtime.Presentation.Localization.After333Localization.LanguageChanged -= HandleLanguageChanged;
            Project333.Runtime.Presentation.Localization.After333Localization.LanguageChanged += HandleLanguageChanged;
            if (IsTutorialPracticeMode) return;
            BattleAutoReturnCoordinator.Register(this);
        }

        // Called whenever this screen learns that the server still holds a battle for the account.
        // A screen that is busy (or a manual launch already under way) keeps its own flow; the next poll
        // tries again.
        private void TryStartBattleAutoReturn()
        {
            if (!_hasReconnectableBattle || !ReportsBattleReconnectStatus || !CanLeaveForBattleAutoReturn)
            {
                return;
            }

            // A reserved Bonus Dungeon has no reconnect reservation yet: resolve it from the challenge
            // status so the battle starts as the reserved attempt, as the Bonus Dungeon button would.
            var status = _pendingAiChallengeReservation ? null : _battleReconnectStatus;
            var challenge = _pendingAiChallengeReservation ? CurrentRunAiChallengeStatus : null;
            if (BattleAutoReturnRules.TryResolve(
                    AccountSessionState.AccountId,
                    AccountSessionState.ActiveRunId,
                    status,
                    challenge,
                    out var target))
            {
                BattleAutoReturnCoordinator.TryStart(target);
            }
        }
    }
}
