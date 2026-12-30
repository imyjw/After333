using System;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;

namespace Project333.Runtime.Presentation.PackOpening
{
    // Isolated local Tutorial Chapter 6 card pack opening practice (AG-20261213-02).
    // Never touches server endpoints, account wallets, or real pack inventory.
    public sealed partial class CardPackOpeningSceneController
    {
        private static readonly string[] TutorialDeterministicPackCards =
        {
            "Goblin",
            "SkeletonArcher",
            "Goblin",
            "ManaPond",
            "Goblin"
        };

        private bool _tutorialPackOpeningLoaded;
        private bool _tutorialPackStaged;
        private bool _tutorialPackTorn;
        private Func<TutorialAction, bool> _tutorialActionAllowed;
        private Action<TutorialAction> _tutorialActionCompleted;

        private bool IsTutorialPackOpeningMode => _tutorialPackOpeningLoaded || TutorialRuntimeIsolation.IsActive;

        public RectTransform TutorialShelfPackRect => _shelfRows.Count > 0 ? _shelfRows[0].Rect : null;
        public RectTransform TutorialAltarRect => _altarView != null ? _altarView.AltarDropRect : null;
        public RectTransform TutorialTearLineRect => _altarView != null ? _altarView.TearLineHighlightTarget : null;
        public RectTransform TutorialRevealAreaRect => _altarView != null ? _altarView.RevealHighlightTarget : null;
        public RectTransform TutorialFlipAllButtonRect => _flipAllButton != null ? _flipAllButton.transform as RectTransform : null;

        private bool TryInitializeTutorialPackOpening()
        {
            if (!IsTutorialPackOpeningMode) return false;
            _tutorialPackOpeningLoaded = true;
            SetupTutorialPracticeLayout();
            return true;
        }

        public void ConfigureTutorialPackOpening(
            Func<TutorialAction, bool> actionAllowed,
            Action<TutorialAction> actionCompleted) =>
            ConfigureTutorialPackOpening(false, actionAllowed, actionCompleted);

        public void ConfigureTutorialPackOpening(
            bool packAlreadyStaged,
            Func<TutorialAction, bool> actionAllowed,
            Action<TutorialAction> actionCompleted)
        {
            if (!TutorialRuntimeIsolation.IsActive)
                throw new InvalidOperationException("A tutorial host must be active.");
            EnsureUiBuilt();
            LoadCardDisplayData();
            _tutorialActionAllowed = actionAllowed;
            _tutorialActionCompleted = actionCompleted;

            var needsReset = !_tutorialPackOpeningLoaded || (!packAlreadyStaged && (_tutorialPackStaged || _tutorialPackTorn));
            _tutorialPackOpeningLoaded = true;
            if (needsReset)
            {
                SetupTutorialPracticeLayout();
            }

            // Enable tear drag only when the tutorial step actually asks the player to tear the pack.
            var canTear = _tutorialPackStaged && !_tutorialPackTorn && IsTutorialActionAllowed(TutorialAction.TearPracticePack);
            _altarView?.SetTutorialTearEnabled(canTear);
            RefreshChromeUi();
        }

        private void SetupTutorialPracticeLayout()
        {
            _tutorialPackStaged = false;
            _tutorialPackTorn = false;
            _inventory.Clear();
            _inventory[CardPackVisualCatalog.GeneralPackId] = 1;

            // Leave clean room at bottom for Tutorial's dialogue bar (y = 0..0.18).
            if (_safeRoot != null)
            {
                var shelfPanel = _safeRoot.Find("OwnedPackShelfPanel") as RectTransform;
                var altarPanel = _safeRoot.Find("PackAltarPanel") as RectTransform;
                var bottomBar = _safeRoot.Find("BottomBar") as RectTransform;
                if (shelfPanel != null) shelfPanel.anchorMin = new Vector2(shelfPanel.anchorMin.x, 0.21f);
                if (altarPanel != null) altarPanel.anchorMin = new Vector2(altarPanel.anchorMin.x, 0.21f);
                if (bottomBar != null)
                {
                    bottomBar.anchorMin = new Vector2(0.318f, 0.195f);
                    bottomBar.anchorMax = new Vector2(0.982f, 0.255f);
                    bottomBar.gameObject.SetActive(false);
                }
            }

            RebuildShelfVisualsOnly();
            _altarView?.ShowEmpty(After333Localization.T("pack.tutorial_empty"), false);
            _altarView?.SetTutorialTearEnabled(false);
            SetStatus(After333Localization.T("pack.tutorial_notice"));
            RefreshChromeUi();
        }

        private bool IsTutorialActionAllowed(TutorialAction action) =>
            _tutorialActionAllowed != null && _tutorialActionAllowed(action);

        private void HandleTutorialShelfPackSelected(string packId)
        {
            if (_tutorialPackStaged || !IsTutorialActionAllowed(TutorialAction.SelectPracticePack)) return;
            _tutorialPackStaged = true;
            _altarView?.StagePack(CardPackVisualCatalog.GeneralPackId, playSound: true);
            _altarView?.SetTutorialTearEnabled(false);
            UpdateShelfSelectionHighlights();
            RefreshChromeUi();
            _tutorialActionCompleted?.Invoke(TutorialAction.SelectPracticePack);
        }

        private void HandleTutorialTearCompleted(string packId)
        {
            if (_tutorialPackTorn || !IsTutorialActionAllowed(TutorialAction.TearPracticePack))
            {
                _altarView?.CancelCommitAndRestoreStaged();
                return;
            }
            _tutorialPackTorn = true;
            _inventory.Clear();
            RebuildShelfVisualsOnly();

            var items = new CardPackOpenedDisplayItem[TutorialDeterministicPackCards.Length];
            var seenCounts = new System.Collections.Generic.Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < TutorialDeterministicPackCards.Length; i++)
            {
                var id = TutorialDeterministicPackCards[i];
                seenCounts.TryGetValue(id, out var before);
                seenCounts[id] = before + 1;
                _cards.TryGetValue(id, out var def);
                CardArtworkLibrary.TryGetArtwork(id, out var art);
                items[i] = new CardPackOpenedDisplayItem(
                    id,
                    After333Localization.ResolveUiCardName(id, def?.DisplayName),
                    def?.Rarity ?? CardRarity.Common,
                    art,
                    isNew: before == 0,
                    copyCountBefore: before,
                    convertedToGold: false,
                    conversionGold: 0,
                    upgradeLevelBefore: 0,
                    isUpgradeable: IsCardUpgradeableRecord(def));
            }

            _altarView?.PresentSinglePackResults(items);
            RefreshChromeUi();
            _tutorialActionCompleted?.Invoke(TutorialAction.TearPracticePack);
        }

        private void HandleTutorialAllCardsRevealed()
        {
            if (!IsTutorialActionAllowed(TutorialAction.RevealPracticePackCards)) return;
            RefreshChromeUi();
            _tutorialActionCompleted?.Invoke(TutorialAction.RevealPracticePackCards);
        }
    }
}
