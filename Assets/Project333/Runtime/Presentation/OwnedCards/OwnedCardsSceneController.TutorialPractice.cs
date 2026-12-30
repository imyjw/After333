using System;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    public sealed partial class OwnedCardsSceneController
    {
        private bool _tutorialCollectionLoaded, _tutorialCollectionAllowDismiss;
        private TutorialUpgradePractice _tutorialUpgrade;
        private Func<TutorialAction, bool> _tutorialCollectionAllowed;
        private Action<TutorialAction> _tutorialCollectionCompleted;
        private bool IsTutorialCollectionMode => _tutorialCollectionLoaded || TutorialRuntimeIsolation.IsActive;
        private long DisplayedCollectionGold => IsTutorialCollectionMode ? _tutorialUpgrade?.Gold ?? 10 : AccountSessionState.ResourceGold;
        private long DisplayedCollectionStardust => IsTutorialCollectionMode ? _tutorialUpgrade?.Stardust ?? 1 : AccountSessionState.Stardust;
        public RectTransform TutorialGoblinCardRect => _gridSlots.Count > 0 ? _gridSlots[0].Root : null;
        public RectTransform TutorialCollectionGridRect => _cardGridRoot;
        public RectTransform TutorialArtworkRect => _detailTriangleRoot != null ? _detailTriangleRoot : _detailArtworkImage?.rectTransform;
        public Image TutorialArtwork => _detailArtworkImage;
        public RectTransform TutorialOwnershipRect => _detailOwnershipText?.rectTransform;
        public RectTransform TutorialMetaRect => _detailMetaText?.GetComponentInParent<ScrollRect>()?.GetComponent<RectTransform>();
        public RectTransform TutorialUpgradeButtonRect => _upgradeButton?.GetComponent<RectTransform>();
        public RectTransform TutorialHpRect => FindDetailStatCellRect(OwnedCardDetailModel.HpStatLabel);

        private bool TryInitializeTutorialCollection()
        {
            if (!IsTutorialCollectionMode) return false;
            if (_tutorialCollectionLoaded) { SetBackButtonInteractable(false); RefreshTutorialCollectionWallet(); return true; }
            _tutorialCollectionLoaded = true;
            AutoAssignSceneReferences(); EnsureCardGridUi(); ApplyStaticVisuals();
            SetBackButtonInteractable(false);
            if (_backButton != null) _backButton.gameObject.SetActive(false);
            if (_titleText != null) _titleText.gameObject.SetActive(false);
            RefreshTutorialCollectionWallet();
            SetStatus(After333Localization.T("collection.tutorial_notice"));
            return true;
        }
        public void ConfigureTutorialCollection(TutorialUpgradePractice practice, Func<TutorialAction, bool> allowed, Action<TutorialAction> completed)
        {
            if (!TutorialRuntimeIsolation.IsActive) throw new InvalidOperationException("A tutorial host must be active.");
            TryInitializeTutorialCollection();
            _tutorialCollectionAllowed = allowed; _tutorialCollectionCompleted = completed;
            if (!ReferenceEquals(_tutorialUpgrade, practice))
            {
                _tutorialUpgrade = practice ?? throw new ArgumentNullException(nameof(practice));
                _selectedCardId = string.Empty; _currentPageIndex = 0;
                _tutorialCollectionAllowDismiss = true; CloseCardDetailFromUi(); _tutorialCollectionAllowDismiss = false;
                PresentTutorialInventory();
                _lastModalAvailableSize = Vector2.zero; ResizeCardDetailWindow();
            }
            RefreshUpgradeButtonState();
        }
        // CC-20261218-07: the tutorial explains the detail window without an upgrade practice, so it opens
        // the practice Goblin itself. Display only: no action is reported and Level Up stays disabled.
        public void ShowTutorialCardDetail()
        {
            if (!IsTutorialCollectionMode || _tutorialUpgrade == null) return;
            if (_isCardDetailOpen && string.Equals(_selectedCardId, TutorialUpgradePractice.CardId, StringComparison.Ordinal)) return;
            _selectedCardId = TutorialUpgradePractice.CardId;
            RenderCurrentPage(); RenderSelectedCardDetail(); OpenCardDetail();
            RefreshUpgradeButtonState();
        }
        private void PresentTutorialInventory()
        {
            RebuildOwnedCardLookup(new[]
            {
                new OwnedCardDto { CardId = TutorialUpgradePractice.CardId, CopyCount = _tutorialUpgrade.Copies, UpgradeLevel = _tutorialUpgrade.Level },
                new OwnedCardDto { CardId = "ManaShield", CopyCount = 1 },
                new OwnedCardDto { CardId = "ManaPond", CopyCount = 1 },
                new OwnedCardDto { CardId = "firebolt", CopyCount = 1 }
            });
            RebuildCardGridEntries(); RenderCurrentPage(); RenderSelectedCardDetail(); RefreshTutorialCollectionWallet();
        }
        private void RebuildTutorialCardEntries()
        {
            foreach (var id in new[] { "Goblin", "ManaShield", "ManaPond", "firebolt" })
            {
                var asset = ResolveCardAsset(id);
                if (asset != null) _cardGridEntries.Add(new CardGridEntry(id, asset.DisplayName, asset));
            }
        }
        private void RefreshTutorialCollectionWallet()
        {
            if (_accountText != null) AccountWalletView.Attach(_accountText, false, true)?.Render(true, 3, DisplayedCollectionGold, After333Localization.T("common.tutorial_only"));
        }
        private bool TutorialCollectionActionAllowed(TutorialAction action) => _tutorialCollectionAllowed?.Invoke(action) == true;
        private void UpgradeTutorialCard()
        {
            if (_tutorialUpgrade == null || _selectedCardId != TutorialUpgradePractice.CardId || !TutorialCollectionActionAllowed(TutorialAction.UpgradePracticeCard)) return;
            var asset = ResolveCardAsset(_selectedCardId);
            var modelBeforeUpgrade = _detailModel;
            if (asset == null || !_tutorialUpgrade.TryUpgrade(ResolveCurrentDefinition(asset))) return;
            PlayLevelUpButtonPress();
            PresentTutorialInventory();
            PlayUpgradeCelebration(modelBeforeUpgrade, _detailModel);
            SetStatus(After333Localization.T("collection.tutorial_upgraded"));
            _tutorialCollectionCompleted?.Invoke(TutorialAction.UpgradePracticeCard);
        }
    }
}
