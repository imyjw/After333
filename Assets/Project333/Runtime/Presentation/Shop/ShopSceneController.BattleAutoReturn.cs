using Project333.Runtime.Presentation.Online;

namespace Project333.Runtime.Presentation.Shop
{
    // Automatic return to an interrupted battle (CC-20261212-05): the shop is left only between
    // requests, never while a purchase or a rewarded ad is in progress.
    public sealed partial class ShopSceneController : IBattleAutoReturnHost
    {
        public bool CanLeaveForBattleAutoReturn => !IsTutorialShopMode && !_isBusy && !RewardedAdIsActive;

        public bool ReportsBattleReconnectStatus => false;
    }
}
