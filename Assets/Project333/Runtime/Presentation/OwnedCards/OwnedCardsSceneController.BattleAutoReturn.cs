using Project333.Runtime.Presentation.Online;

namespace Project333.Runtime.Presentation.OwnedCards
{
    // Automatic return to an interrupted battle (CC-20261212-05): the collection is left only between
    // requests, never while a card upgrade is in progress.
    public sealed partial class OwnedCardsSceneController : IBattleAutoReturnHost
    {
        public bool CanLeaveForBattleAutoReturn => !IsTutorialCollectionMode && !RequestBusy && !IsCopyPurchasePopupOpen;

        public bool ReportsBattleReconnectStatus => false;
    }
}
