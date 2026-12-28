using Project333.Runtime.Presentation.Online;

namespace Project333.Runtime.Presentation.PackOpening
{
    // Automatic return to an interrupted battle (AG-20261213-02): leaves pack opening only while idle,
    // never mid-tear, mid-API request, or mid-card reveal.
    public sealed partial class CardPackOpeningSceneController : IBattleAutoReturnHost
    {
        public bool CanLeaveForBattleAutoReturn =>
            !IsTutorialPackOpeningMode &&
            !_isBusy && _dialog == null &&
            (_altarView == null || (!_altarView.IsBusy && !_altarView.IsRevealing && _altarView.Phase != CardPackAltarPhase.BatchSummary));

        public bool ReportsBattleReconnectStatus => false;
    }
}
