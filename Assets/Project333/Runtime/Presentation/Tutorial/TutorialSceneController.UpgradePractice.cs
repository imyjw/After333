using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.Shop;
using UnityEngine;

namespace Project333.Runtime.Presentation.Tutorial
{
    public sealed partial class TutorialSceneController
    {
        private OwnedCardsSceneController _practiceCollection;
        private ShopSceneController _practiceShop;

        // Topic 4 (CC-20261218-07) explains over the real scenes only: no purchase, card-pack or upgrade practice.
        // Shop_VSlice (ShopIntro, ShopPacks) → OwnedCards_VSlice (CollectionIntro, CollectionDetail, UpgradeMaximum)
        // → conclusion on the start scene. Scene choice follows the cue, not step offsets.
        private bool IsShopLesson
        {
            get
            {
                var cue = _session.CurrentStep.Cue;
                return cue == TutorialCue.ShopIntro || cue == TutorialCue.ShopPacks;
            }
        }
        private bool IsConclusionLesson => _session.Chapter == TutorialSession.ShopChapter &&
            _session.CurrentStep.Cue == TutorialCue.TutorialConclusion;

        private static bool NoTopicFourAction(TutorialAction action) => false;

        private void PresentUpgradePracticeScene()
        {
            _practiceShop = FindInScene<ShopSceneController>(_practiceScene);
            _practiceCollection = FindInScene<OwnedCardsSceneController>(_practiceScene);
            // The borrowed scenes keep their local practice display; every purchase/upgrade control stays disabled.
            _practiceShop?.ConfigureTutorialShop(false, NoTopicFourAction, null);
            _practiceCollection?.ConfigureTutorialCollection(_session.UpgradePractice, NoTopicFourAction, null);
            var cue = _session.CurrentStep.Cue;
            if (_practiceCollection != null && (cue == TutorialCue.CollectionDetail || cue == TutorialCue.UpgradeMaximum))
                _practiceCollection.ShowTutorialCardDetail();
            ConfigurePracticeHighlights();
        }

        private void ConfigureUpgradePracticeHighlights()
        {
            if (_session.Chapter != TutorialSession.ShopChapter || IsConclusionLesson) return;
            var cue = _session.CurrentStep.Cue;
            if (_practiceShop != null)
            {
                if (cue == TutorialCue.ShopIntro)
                { AssignPracticeHighlight(0, _practiceShop.TutorialTicketPanel); AssignPracticeHighlight(1, _practiceShop.TutorialAdPanel); }
                else AssignPracticeHighlight(0, _practiceShop.TutorialPackPanel);
                return;
            }
            if (_practiceCollection == null) return;
            switch (cue)
            {
                case TutorialCue.CollectionIntro: AssignPracticeHighlight(0, _practiceCollection.TutorialGoblinCardRect); break;
                case TutorialCue.CollectionDetail: AssignPracticeHighlight(0, _practiceCollection.TutorialUpgradeButtonRect); break;
                case TutorialCue.UpgradeMaximum: AssignPracticeHighlight(0, _practiceCollection.TutorialOwnershipRect); break;
            }
        }

        // Topic 4 has no required practice, so the input blocker lets nothing through.
        private bool AllowsUpgradePracticePointer(Vector2 point) => false;

        private void RefreshUpgradeDialogueLayout(RectTransform panel)
        {
            if (IsConclusionLesson)
            {
                Place(panel, new Vector2(.31f, .32f), new Vector2(.94f, .57f));
                Place(_guidePortrait.rectTransform, new Vector2(.04f, .22f), new Vector2(.30f, .61f));
            }
            else
            {
                Place(panel, new Vector2(.15f, .008f), new Vector2(.985f, .18f));
                Place(_guidePortrait.rectTransform, new Vector2(.006f, .002f), new Vector2(.15f, .17f));
            }
        }
    }
}
