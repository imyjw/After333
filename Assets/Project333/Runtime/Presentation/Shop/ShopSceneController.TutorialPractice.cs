using System;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;

namespace Project333.Runtime.Presentation.Shop
{
    public sealed partial class ShopSceneController
    {
        private bool _tutorialShopLoaded;
        private Func<TutorialAction, bool> _tutorialActionAllowed;
        private Action<TutorialAction> _tutorialActionCompleted;
        private long _tutorialShopGold = EconomyConfigState.DefaultCardPackGoldCost;
        private bool _tutorialPackPurchased;

        private bool IsTutorialShopMode => _tutorialShopLoaded || TutorialRuntimeIsolation.IsActive;
        public RectTransform TutorialTicketPanel => transform.Find("TicketProductPanel") as RectTransform;
        public RectTransform TutorialAdPanel => transform.Find("RewardedTicketProductPanel") as RectTransform;
        public RectTransform TutorialPackPanel => transform.Find("CardPackProductPanel") as RectTransform;
        public RectTransform TutorialPurchasePackButtonRect => _purchaseCardPackButton != null ? _purchaseCardPackButton.transform as RectTransform : null;
        public RectTransform TutorialWalletRect => _accountText?.rectTransform;

        private bool TryInitializeTutorialShop()
        {
            if (!IsTutorialShopMode) return false;
            _tutorialShopLoaded = true;
            EnsureShopProducts();
            BindButtons();
            RefreshTutorialShopUi();
            return true;
        }

        public void ConfigureTutorialShop() => ConfigureTutorialShop(false, null, null);

        public void ConfigureTutorialShop(
            bool packAlreadyPurchased,
            Func<TutorialAction, bool> actionAllowed,
            Action<TutorialAction> actionCompleted)
        {
            if (!TutorialRuntimeIsolation.IsActive) throw new InvalidOperationException("A tutorial host must be active.");
            _tutorialActionAllowed = actionAllowed;
            _tutorialActionCompleted = actionCompleted;
            TryInitializeTutorialShop();
            _tutorialPackPurchased = packAlreadyPurchased;
            _tutorialShopGold = packAlreadyPurchased ? 0L : EconomyConfigState.DefaultCardPackGoldCost;
            foreach (var panel in new[] { TutorialTicketPanel, TutorialPackPanel, TutorialStardustPanel, TutorialAdPanel })
                if (panel != null) { panel.anchorMin = new Vector2(panel.anchorMin.x, .24f); panel.anchorMax = new Vector2(panel.anchorMax.x, .80f); }
            if (!_tutorialPackPurchased)
                SetStatus(After333Localization.T("shop.tutorial_notice"));
            RefreshTutorialShopUi();
        }

        private void HandleTutorialCardPackPurchase()
        {
            if (_tutorialPackPurchased) return;
            if (_tutorialActionAllowed == null || !_tutorialActionAllowed(TutorialAction.PurchasePracticeCardPack)) return;
            _tutorialPackPurchased = true;
            GoldSound.Play();
            _tutorialShopGold = Math.Max(0L, _tutorialShopGold - EconomyConfigState.DefaultCardPackGoldCost);
            SetStatus(After333Localization.T("shop.tutorial_pack_bought"));
            RefreshTutorialShopUi();
            _tutorialActionCompleted?.Invoke(TutorialAction.PurchasePracticeCardPack);
        }

        private void RefreshTutorialShopUi()
        {
            if (_accountText != null) AccountWalletView.Attach(_accountText, false, true)?.Render(true, 3, _tutorialShopGold, After333Localization.T("common.tutorial_only"));
            if (_purchaseTicketButton != null) _purchaseTicketButton.interactable = false;
            if (_purchaseTicketButtonLabel != null) _purchaseTicketButtonLabel.text = After333Localization.T("shop.buy_ticket");
            SyncButtonLabelColor(_purchaseTicketButton, _purchaseTicketButtonLabel);
            var canBuyPack = !_tutorialPackPurchased &&
                _tutorialActionAllowed != null &&
                _tutorialActionAllowed(TutorialAction.PurchasePracticeCardPack);
            if (_purchaseCardPackButton != null) _purchaseCardPackButton.interactable = canBuyPack;
            if (_cardPackButtonLabel != null) _cardPackButtonLabel.text = After333Localization.T("shop.buy_pack");
            SyncButtonLabelColor(_purchaseCardPackButton, _cardPackButtonLabel);
            if (_purchaseStardustButton != null) _purchaseStardustButton.interactable = false;
            if (_stardustButtonLabel != null) _stardustButtonLabel.text = After333Localization.T("shop.buy_stardust");
            SyncButtonLabelColor(_purchaseStardustButton, _stardustButtonLabel);
            if (_openCardPacksButton != null) _openCardPacksButton.gameObject.SetActive(false);
            // CC-20261213-02: the scene may still hold the earlier "10장" text. The tutorial is a fixed local
            // practice, so it shows the built-in pack size and prices, never the live server values.
            if (_cardPackDescriptionText != null) _cardPackDescriptionText.text = CardPackDescription(EconomyConfigState.DefaultCardPackCardCount);
            RefreshCardPackOddsUi();
            SetNumericPriceText(_ticketPriceText, EconomyConfigState.DefaultTicketGoldCost);
            SetNumericPriceText(_cardPackPriceText, EconomyConfigState.DefaultCardPackGoldCost);
            SetNumericPriceText(_stardustPriceText, EconomyConfigState.DefaultStardustGoldCost);
            RefreshRewardedRemainingUi();
            PositionStatusBarForCurrentMode();
            SyncStatusBarVisibility();
            if (_backButton != null)
            {
                _backButton.interactable = false;
                _backButton.gameObject.SetActive(false);
            }
            if (_titleText != null) _titleText.gameObject.SetActive(false);
            _rewardedTicketController?.RefreshUi();
        }
    }
}
