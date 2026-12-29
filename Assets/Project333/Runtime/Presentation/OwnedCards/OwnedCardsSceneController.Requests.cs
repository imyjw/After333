using System;
using System.Threading;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    public sealed partial class OwnedCardsSceneController
    {
        private string _collectionOwner, _collectionToken, _collectionUrl;
        private bool _loadFailed;
        private RectTransform _loadFailurePanel;
        private Text _failureMessage, _retryLabel, _returnLabel;

        private bool RequestBusy => _isRefreshing || _isUpgradingCard || _isPurchasingCopies;
        private bool AccountChanged => _collectionOwner != AccountSessionState.AccountId ||
            _collectionToken != AccountSessionState.SessionToken;

        private bool SessionMatches => this != null && isActiveAndEnabled && !IsTutorialCollectionMode &&
            AccountSessionState.IsAuthenticated && !AccountChanged && _collectionUrl == AccountServerUrl;

        private bool IsCurrent(CancellationTokenSource request, CancellationTokenSource active) =>
            ReferenceEquals(request, active) && !request.IsCancellationRequested && SessionMatches;

        private void StartCollectionSession()
        {
            CancelCollectionRequests();
            CloseCopyPurchasePopup();
            CloseCardDetailFromUi();
            CloseCollectionFilterPopupFromUi();
            _collectionOwner = AccountSessionState.AccountId;
            _collectionToken = AccountSessionState.SessionToken;
            _collectionUrl = AccountServerUrl;
            _selectedCardId = string.Empty;
            _currentPageIndex = 0;
            _ownedCardLookup.Clear();
            _cardGridEntries.Clear();
            _collectionItems.Clear();
            _collectionFilter.ResetAll();
            _searchBarOpen = false;
            SyncSearchInputWithoutNotify(string.Empty);
            SetActiveRunDeck(null);
            SetLoadFailure(false);
            SetOwnedCardsText(string.Empty);
            foreach (var slot in _gridSlots) slot.SetEmpty(_gridSlotEmptyArtworkColor);
            RefreshPageControls();
            SetAccountTextFromSession();
            if (!AccountSessionState.IsAuthenticated)
            {
                ReturnToStartSceneFromUi();
                return;
            }
            RefreshOwnedCardsFromUi();
        }

        private void CancelCollectionRequests()
        {
            CancelRequest(ref _refreshCancellation);
            CancelRequest(ref _upgradeCancellation);
            CancelRequest(ref _copyPurchaseCancellation);
            _isRefreshing = _isUpgradingCard = _isPurchasingCopies = false;
        }

        private static void CancelRequest(ref CancellationTokenSource active)
        {
            // Unlink first. Cancellation may synchronously invoke the old finally block.
            var old = active;
            active = null;
            if (old == null) return;
            old.Cancel();
            old.Dispose();
        }

        private void EndRequest(CancellationTokenSource request, ref CancellationTokenSource active, ref bool busy)
        {
            if (!ReferenceEquals(request, active)) return;
            active = null;
            busy = false;
            request.Dispose();
            if (this == null || !isActiveAndEnabled) return;
            RefreshRequestControls();
        }

        // Results can rebuild the UI while the request is still busy. Reapply only state-dependent controls.
        private void RefreshRequestControls()
        {
            SetBackButtonInteractable(!RequestBusy);
            RefreshUpgradeButtonState();
            RefreshDetailCardArrows();
            RefreshRunDeckStartButton();
            RefreshEmptyFilterResultState();
            RefreshLoadFailure();
        }

        private void RefreshSelectionAndPage()
        {
            // Keep a just-upgraded or purchased card in the detail view even if it left the filter.
            // On initial entry (before inspecting any card), leave _selectedCardId empty so no card auto-highlights.
            if (!string.IsNullOrEmpty(_selectedCardId) &&
                !HasCardEntry(_selectedCardId) &&
                !(_isCardDetailOpen && HasCollectionItem(_selectedCardId)))
            {
                _selectedCardId = string.Empty;
            }
            _currentPageIndex = Mathf.Clamp(_currentPageIndex, 0, CalculatePageCount() - 1);
            RenderCurrentPage();
            RenderSelectedCardDetail();
        }

        private Button _retryButton;

        private void SetLoadFailure(bool failed)
        {
            _loadFailed = failed;
            if (failed && _loadFailurePanel == null)
            {
                var panel = _loadFailurePanel = GalleryRect((RectTransform)transform, "CollectionLoadFailure");
                StretchFull(panel);
                PaintCollectionPanel(panel, new Color(.01f,.03f,.04f,.86f));
                var box = GalleryRect(panel, "MessageBox");
                Region(box, .27f,.33f,.73f,.67f);
                PaintCollectionPanel(box, CollectionPopupPanel);
                RoundCorners(box, 22);
                DetailFrame(box, "Frame", 0, 22, 2).color = CollectionBronze;
                _failureMessage = GalleryLabel(box, "Message", "", 30, CollectionCream, TextAnchor.MiddleCenter);
                Region(_failureMessage.rectTransform,.04f,.44f,.96f,.94f);
                _retryButton = CopyPurchaseButton(box,"Retry","",.08f,.12f,.48f,.38f,RefreshOwnedCardsFromUi);
                _retryButton.image.color = new Color(.09f,.42f,.42f);
                _retryLabel = _retryButton.GetComponentInChildren<Text>(true);
                var back = CopyPurchaseButton(box,"Return","",.52f,.12f,.92f,.38f,ReturnToStartSceneFromUi);
                _returnLabel = back.GetComponentInChildren<Text>(true);
            }
            if (_loadFailurePanel == null) return;
            _loadFailurePanel.gameObject.SetActive(failed);
            RefreshEmptyFilterResultState();
            if (failed) RefreshLoadFailure();
        }

        private void RefreshLoadFailure()
        {
            if (!_loadFailed) return;
            _loadFailurePanel.SetAsLastSibling();
            _failureMessage.text = After333Localization.T(_isRefreshing ? "collection.loading" : "collection.retry_message");
            _retryLabel.text = After333Localization.T("collection.retry");
            _returnLabel.text = After333Localization.T("common.back");
            _retryButton.interactable = !RequestBusy;
        }
    }
}
