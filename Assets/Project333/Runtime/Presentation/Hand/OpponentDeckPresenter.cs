using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation.Hand
{
    public sealed class OpponentDeckPresenter : PlayerDeckPresenter
    {
        protected override bool PresentsOpponentDeck => true;
        protected override string SafeAreaRootName => "OpponentDeckSafeArea";
        protected override string DeckRootName => "OpponentDeckRoot";
        protected override string CardBackObjectPrefix => "OpponentDeckCardBack_";
        protected override string TooltipSubject => After333Localization.T("battle.deck_subject_opponent");
        protected override string GeneratedSpriteSuffix => "OpponentDeckRuntimeSprite";
    }
}
