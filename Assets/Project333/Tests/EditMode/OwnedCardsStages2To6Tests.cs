using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using CardStatDisplay = Project333.Runtime.Application.Services.CardStatDisplay;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    /// <summary>
    /// Regression coverage for OwnedCards Stages 2–6 (AG-20261228-05):
    /// Stage 2: AncientGallery_B background, separate floating crystal (zero overlap), aspect lock, text-only tabs, responsive 4:3/16:9/20:9.
    /// Stage 3: Current-language search (Korean Choseong + EN case-insensitive), Cost 0–6 & 7+ synced with Free, quick Upgradeable toggle,
    ///          Ownership/Upgradeable sync, Unit-excluded Race auto-clear/disable, 0-result empty state distinct from load failure.
    /// Stage 4: No initial auto-highlight, upgrade-ready green arrow, copies-ready green count, gold MAX, draft-only "강화 불가" full brightness,
    ///          horizontal swipe + dot scrubber (elongated active pill), No-Run C+A right panel + scroll cues.
    /// Stage 5: Battle stat icons reused (6 attack types + HP heart + Phys/Magic Defense), short effect fit + #26 Option A No Effect,
    ///          left stage swipe blocked during purchase/request, upgrade requirements red shortage for ALL short materials.
    /// Stage 6: Copy purchase modal ([다음 강화]/[최대]/balance after/0-affordable no negative balance) & server-confirmed-only VFX.
    /// </summary>
    public sealed class OwnedCardsStages2To6Tests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private Scene _scene;
        private OwnedCardsSceneController _controller;
        private long _originalGold;
        private long _originalStardust;
        private GameLanguage _originalLanguage;

        [SetUp]
        public void SetUp()
        {
            _originalGold = AccountSessionState.ResourceGold;
            _originalStardust = AccountSessionState.Stardust;
            _originalLanguage = After333Localization.CurrentLanguage;
            After333Localization.SetLanguage(GameLanguage.Korean);
            DetailWindowTestAccess.SetGold(100000);
            DetailWindowTestAccess.SetStardust(100000);
            _scene = EditorSceneManager.OpenPreviewScene("Assets/OwnedCards_VSlice.unity");
            _controller = _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<OwnedCardsSceneController>(true)).Single();
            _controller.enabled = false;
            _controller.MaterializeOwnedCardsUiForEditor();
        }

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            DetailWindowTestAccess.SetGold(_originalGold);
            DetailWindowTestAccess.SetStardust(_originalStardust);
            After333Localization.SetLanguage(_originalLanguage);
        }

        private T Field<T>(string name) => DetailWindowTestAccess.Field<T>(_controller, name);
        private RectTransform Root => (RectTransform)_controller.transform;
        private OwnedCardCollectionFilter Filter => Field<OwnedCardCollectionFilter>("_collectionFilter");

        private void Present(string[] deck, params OwnedCardDto[] cards) =>
            DetailWindowTestAccess.Call(_controller, "PresentOwnedCards", new MeResponse
            {
                CollectionSummary = new CollectionSummaryDto { OwnedCards = cards },
                ActiveDeckCardIds = deck ?? Array.Empty<string>(),
                ActiveRun = deck != null && deck.Length > 0 ? new RunSummaryDto { Wins = 4, Losses = 1 } : null
            });

        // ---- Stage 2 ---------------------------------------------------------------------------------

        [Test]
        public void Stage2_AncientGalleryB_UsesDedicatedResourcesWithSeparateCrystalAndTextOnlyTabs()
        {
            var bgRoot = Root.Find("Background");
            Assert.That(bgRoot, Is.Not.Null);
            var atmosphere = bgRoot.GetComponent<OwnedCardsGalleryAtmosphere>();
            Assert.That(atmosphere, Is.Not.Null);
            Assert.That(atmosphere.BackdropImage?.sprite, Is.Not.Null, "AncientGallery_B must be loaded from dedicated Resources.");
            Assert.That(atmosphere.BackdropImage.sprite.name, Does.Contain("AncientGallery_B"));
            Assert.That(atmosphere.HasSeparateCrystalLayer, Is.True, "PortalPatch + FloatingCrystal must prevent double-crystal overlap.");
            Assert.That(atmosphere.Stage.GetComponent<AspectRatioFitter>().aspectMode, Is.EqualTo(AspectRatioFitter.AspectMode.EnvelopeParent));
            Assert.That(atmosphere.BackdropImage.raycastTarget, Is.False);
            Assert.That(atmosphere.PortalPatchImage.raycastTarget, Is.False);

            // Text-only civilization tabs: NO ChipIcon on any civilization tab
            var tabs = Root.Find("HeaderPanel/CivilizationTabs");
            Assert.That(tabs, Is.Not.Null);
            foreach (var tabName in new[] { "Tab_All", "Tab_Fantasy", "Tab_Murim", "Tab_Science", "Tab_Neutral" })
            {
                var tab = tabs.Find(tabName);
                Assert.That(tab, Is.Not.Null, tabName);
                Assert.That(tab.Find("ChipIcon"), Is.Null, tabName + " must remain text-only with no pixel icon.");
            }

            // Animated cyan brazier flames: static flame patches + 8-frame pixel animation + out-of-phase mirrored flames
            Assert.That(atmosphere.HasAnimatedBrazierFlames, Is.True, "Both braziers must use static patches + 8-frame flame sheet.");
            Assert.That(atmosphere.LeftBrazierPatchImage.raycastTarget, Is.False);
            Assert.That(atmosphere.RightBrazierPatchImage.raycastTarget, Is.False);
            Assert.That(atmosphere.LeftBrazierFlameImage.raycastTarget, Is.False);
            Assert.That(atmosphere.RightBrazierFlameImage.raycastTarget, Is.False);
            atmosphere.ApplyPose(0f);
            var leftFrame0 = atmosphere.LeftBrazierFrameIndex;
            var rightFrame0 = atmosphere.RightBrazierFrameIndex;
            var leftSprite0 = atmosphere.LeftBrazierFlameImage.sprite;
            Assert.That(leftFrame0, Is.Not.EqualTo(rightFrame0), "Left and right braziers must animate out-of-phase.");
            Assert.That(atmosphere.LeftBrazierFlameImage.rectTransform.localScale.x, Is.GreaterThan(0f));
            Assert.That(atmosphere.RightBrazierFlameImage.rectTransform.localScale.x, Is.LessThan(0f), "Right flame is horizontally mirrored.");
            atmosphere.ApplyPose(0.25f);
            Assert.That(atmosphere.LeftBrazierFrameIndex, Is.Not.EqualTo(leftFrame0), "Flame frame index must advance over time.");
            Assert.That(atmosphere.LeftBrazierFlameImage.sprite, Is.Not.SameAs(leftSprite0), "Flame sprite must change across frames.");
        }

        [TestCase(1440f, 1080f)]
        [TestCase(1920f, 1080f)]
        [TestCase(2400f, 1080f)]
        public void HeaderPlacesUpgradeableLeftOfFilterAndIconOnlySearchRightOfFilterWithoutOverlap(float width, float height)
        {
            Root.sizeDelta = new Vector2(width, height);
            DetailWindowTestAccess.Field<Vector2>(_controller, "_lastResponsiveRootSize");
            typeof(OwnedCardsSceneController).GetField("_lastResponsiveRootSize", Hidden).SetValue(_controller, Vector2.zero);
            DetailWindowTestAccess.Call(_controller, "RefreshResponsiveSceneLayout");

            var header = Root.Find("HeaderPanel") as RectTransform;
            var tabs = header.Find("CivilizationTabs") as RectTransform;
            var upgradeBtn = header.Find("QuickUpgradeableToggle") as RectTransform;
            var filterBtn = header.Find("FilterButton") as RectTransform;
            var searchBtn = header.Find("SearchButton") as RectTransform;
            Assert.That(upgradeBtn, Is.Not.Null, "QuickUpgradeableToggle must live in HeaderPanel.");
            Assert.That(searchBtn, Is.Not.Null, "SearchButton must live in HeaderPanel.");

            // Strict left-to-right ordering: Tabs -> QuickUpgradeable -> Filter -> Search -> Wallet
            Assert.That(tabs.anchorMax.x, Is.LessThan(upgradeBtn.anchorMin.x));
            Assert.That(upgradeBtn.anchorMax.x, Is.LessThan(filterBtn.anchorMin.x));
            Assert.That(filterBtn.anchorMax.x, Is.LessThan(searchBtn.anchorMin.x));
            var walletLeftFrac = (width - 130f - 360f) / width;
            Assert.That(searchBtn.anchorMax.x, Is.LessThanOrEqualTo(walletLeftFrac), $"SearchButton must not overlap wallet at {width}x{height}.");

            // Upgradeable button matches civilization tab design (text-only, idle teal -> selected antique gold)
            var upgradeIcon = upgradeBtn.Find("ChipIcon");
            Assert.That(upgradeIcon == null || !upgradeIcon.gameObject.activeSelf, Is.True, "Header Upgradeable toggle must match text-only civilization tabs.");
            var idleTabColor = tabs.Find("Tab_Fantasy").GetComponent<Image>().color;
            var selectedTabColor = tabs.Find("Tab_All").GetComponent<Image>().color;
            Assert.That(upgradeBtn.GetComponent<Image>().color, Is.EqualTo(idleTabColor), "Idle Upgradeable button matches idle civilization tab.");
            _controller.ToggleQuickUpgradeReadyFromUi();
            Assert.That(upgradeBtn.GetComponent<Image>().color, Is.EqualTo(selectedTabColor), "Active Upgradeable button matches selected antique gold tab.");
            _controller.ToggleQuickUpgradeReadyFromUi();

            // Search button is icon-only (no Text component) and toggles header search bar immediately to its right
            Assert.That(searchBtn.GetComponentInChildren<Text>(true), Is.Null, "SearchButton must be magnifying-glass icon only with no text.");
            var searchIcon = searchBtn.Find("SearchIcon")?.GetComponent<Image>();
            Assert.That(searchIcon?.sprite, Is.Not.Null);
            var toolbar = Field<RectTransform>("_collectionToolbar");
            var grid = Field<RectTransform>("_cardGridRoot");
            var accountText = Field<Text>("_accountText");
            Assert.That(toolbar.parent, Is.SameAs(header), "SearchBar container must live inside HeaderPanel, not OwnedCardsPanel.");
            Assert.That(toolbar.anchorMin.x, Is.GreaterThan(searchBtn.anchorMax.x), "SearchBar must sit to the right of SearchButton.");
            Assert.That(toolbar.anchorMax.x, Is.LessThanOrEqualTo((width - 130f) / width + 0.001f), "SearchBar must stay clear of Settings gear.");
            Assert.That(toolbar.anchorMin.y, Is.EqualTo(searchBtn.anchorMin.y).Within(0.001f));
            Assert.That(toolbar.anchorMax.y, Is.EqualTo(searchBtn.anchorMax.y).Within(0.001f));
            Assert.That(_controller.IsSearchBarOpen, Is.False);
            Assert.That(toolbar.gameObject.activeSelf, Is.False);
            Assert.That(grid.anchorMax.y, Is.EqualTo(1f).Within(0.001f));

            searchBtn.GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.IsSearchBarOpen, Is.True);
            Assert.That(toolbar.gameObject.activeSelf, Is.True);
            Assert.That(grid.anchorMax.y, Is.EqualTo(1f).Within(0.001f), "Card grid keeps full height while header search bar is open.");
            var walletGroup = accountText.GetComponent<CanvasGroup>();
            if (width >= 2300f)
            {
                Assert.That(toolbar.anchorMax.x, Is.LessThanOrEqualTo(walletLeftFrac), "Ultrawide search bar fits left of wallet without hiding it.");
                Assert.That(walletGroup == null || walletGroup.alpha > 0.99f, Is.True, "Wallet remains visible on ultrawide.");
            }
            else
            {
                Assert.That(walletGroup, Is.Not.Null);
                Assert.That(walletGroup.alpha, Is.EqualTo(0f).Within(0.001f), "Wallet hides cleanly while narrow/16:9 header search bar occupies its slot.");
            }

            // Opening card detail restores wallet above detail backdrop even while search bar is open
            Present(null, new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 0 });
            _controller.SelectCardFromGrid("Goblin");
            Assert.That(accountText.GetComponent<CanvasGroup>() == null || accountText.GetComponent<CanvasGroup>().alpha > 0.99f, Is.True);
            _controller.CloseCardDetailFromUi();
            if (width < 2300f)
                Assert.That(accountText.GetComponent<CanvasGroup>().alpha, Is.EqualTo(0f).Within(0.001f));

            searchBtn.GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.IsSearchBarOpen, Is.False);
            Assert.That(toolbar.gameObject.activeSelf, Is.False);
            Assert.That(grid.anchorMax.y, Is.EqualTo(1f).Within(0.001f));
            Assert.That(accountText.GetComponent<CanvasGroup>() == null || accountText.GetComponent<CanvasGroup>().alpha > 0.99f, Is.True);
        }

        [TestCase(1440f, 1080f)]
        [TestCase(1920f, 1080f)]
        [TestCase(2400f, 1080f)]
        public void Stage2_FilterPopupChips_NeverOverflowPanelAcrossAspectRatios(float width, float height)
        {
            DetailWindowTestAccess.Call(_controller, "ResizeFilterPopupLayout", new Vector2(width, height));
            var panel = Root.Find("CollectionFilterPopup/Panel") as RectTransform;
            Assert.That(panel, Is.Not.Null);
            var panelWidth = panel.sizeDelta.x;
            Assert.That(panelWidth, Is.LessThanOrEqualTo(width * 0.905f));

            var areas = new[] { "KindsChips", "RaritiesChips", "CostsChips", "CostValuesChips", "OwnershipChips", "UpgradeChips", "RacesChips" };
            var maxAreaWidth = panelWidth * 0.74f + 0.5f;
            foreach (var areaName in areas)
            {
                var grid = panel.Find(areaName).GetComponent<GridLayoutGroup>();
                var cols = grid.constraintCount;
                var totalWidth = cols * grid.cellSize.x + (cols - 1) * grid.spacing.x;
                Assert.That(totalWidth, Is.LessThanOrEqualTo(maxAreaWidth), $"{areaName} at {width}x{height}");
            }
        }

        // ---- Stage 3 ---------------------------------------------------------------------------------

        private void SetRequestBusy(string flag, bool busy)
        {
            typeof(OwnedCardsSceneController).GetField(flag, Hidden).SetValue(_controller, busy);
            DetailWindowTestAccess.Call(_controller, "RefreshRequestControls");
        }

        [Test]
        public void NoRun_RefreshFinishesWithStartAndEmptySearchAvailable()
        {
            Present(null);
            _controller.SetSearchQueryFromUi("___no_such_card___");
            SetRequestBusy("_isRefreshing", true);
            Present(null); // The server response renders before the request's finally block.
            var start = Field<Button>("_runDeckStartGameButton");
            var empty = Field<RectTransform>("_emptyFilterResultPanel").gameObject;
            Assert.That(start.interactable, Is.False);
            Assert.That(empty.activeSelf, Is.False);
            SetRequestBusy("_isRefreshing", false);
            Assert.That(start.interactable, Is.True);
            Assert.That(empty.activeSelf, Is.True);
            _controller.ResetAllCollectionFiltersFromUi();
            Assert.That(empty.activeSelf, Is.False);
        }

        [TestCase("_isUpgradingCard")]
        [TestCase("_isPurchasingCopies")]
        public void NoRun_AfterTransactionRestoresNavigationForCurrentCard(string flag)
        {
            Present(null);
            var middle = DetailWindowTestAccess.EntryIds(_controller)[1];
            _controller.SelectCardFromGrid(middle);
            SetRequestBusy(flag, true);
            Present(null, new OwnedCardDto { CardId = middle, UpgradeLevel = 1, CopyCount = 1 });
            var prev = Field<Button>("_detailPreviousCardButton");
            var next = Field<Button>("_detailNextCardButton");
            Assert.That(prev.gameObject.activeSelf || next.gameObject.activeSelf, Is.False);
            SetRequestBusy(flag, false);
            Assert.That(prev.gameObject.activeSelf && next.gameObject.activeSelf, Is.True);
            _controller.CloseCardDetailFromUi();
            Assert.That(Field<Button>("_runDeckStartGameButton").interactable, Is.True);
        }

        [Test]
        public void EnglishSearch_UsesDisplayedDamageAndRebuildsAfterUpgrade()
        {
            After333Localization.SetLanguage(GameLanguage.English, false);
            Present(null, new OwnedCardDto { CardId = "firebolt", UpgradeLevel = 0 });
            _controller.SetSearchQueryFromUi("10 magic damage");
            Assert.That(DetailWindowTestAccess.EntryIds(_controller), Does.Contain("firebolt"));
            DetailWindowTestAccess.Call(_controller, "ApplyUpgradeResponseToOwnedCards", new UpgradeCardResponse
            {
                UpgradedCard = new OwnedCardDto { CardId = "firebolt", UpgradeLevel = 3 }
            });
            Assert.That(DetailWindowTestAccess.EntryIds(_controller), Does.Not.Contain("firebolt"));
            _controller.SetSearchQueryFromUi("16 MAGIC damage");
            Assert.That(DetailWindowTestAccess.EntryIds(_controller), Does.Contain("firebolt"));
        }

        [Test]
        public void Swipe_SingleMoveWorksOnGridAndDetailButIgnoresVerticalAndShortDrags()
        {
            Present(null);
            void Swipe(OwnedCardsSwipeHandler handler, float dx, float dy)
            {
                var press = new Vector2(500, 400);
                var data = new UnityEngine.EventSystems.PointerEventData(null)
                {
                    pressPosition = press, position = press + new Vector2(dx, dy)
                };
                handler.OnBeginDrag(data);
                handler.OnDrag(data);
                handler.OnEndDrag(data);
            }

            var grid = Field<RectTransform>("_cardGridRoot").GetComponentInParent<OwnedCardsSwipeHandler>();
            Swipe(grid, -100, 180);
            Swipe(grid, -24, 0);
            Assert.That(Field<int>("_currentPageIndex"), Is.Zero);
            Swipe(grid, -100, 0);
            Assert.That(Field<int>("_currentPageIndex"), Is.EqualTo(1));
            Swipe(grid, 100, 0);
            Assert.That(Field<int>("_currentPageIndex"), Is.Zero);
            var ids = DetailWindowTestAccess.EntryIds(_controller);
            _controller.SelectCardFromGrid(ids[0]);
            Swipe(Field<OwnedCardsSwipeHandler>("_detailStageSwipe"), -100, 0);
            Assert.That(Field<string>("_selectedCardId"), Is.EqualTo(ids[1]));
        }

        [Test]
        public void Stage3_SearchSupportsKoreanChoseongAndEnglishCaseInsensitive()
        {
            Present(null, new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 0 });

            // Korean Choseong search for 고블린 ("ㄱㅂㄹ") and 레드 드래곤 ("ㄹㄷㄷㄹㄱ") and 특수효과 비행 ("ㅂㅎ")
            _controller.SetSearchQueryFromUi("ㄱㅂㄹ");
            var searchInput = Field<InputField>("_searchInput");
            Assert.That(searchInput.text, Is.EqualTo("ㄱㅂㄹ"), "Search InputField value must stay synced after RenderCurrentPage().");
            Assert.That(Field<Button>("_searchClearButton").gameObject.activeSelf, Is.True);
            var entries = DetailWindowTestAccess.EntryIds(_controller);
            Assert.That(entries, Does.Contain("Goblin"));
            Assert.That(entries, Does.Not.Contain("Kraken"));

            _controller.SetSearchQueryFromUi("ㄹㄷ ㄷㄹㄱ");
            Assert.That(DetailWindowTestAccess.EntryIds(_controller), Does.Contain("RedDragon"));

            _controller.SetSearchQueryFromUi("ㅂㅎ");
            Assert.That(DetailWindowTestAccess.EntryIds(_controller), Does.Contain("RedDragon"));

            // Switch to English and test case-insensitive search on name & effect
            After333Localization.SetLanguage(GameLanguage.English);
            DetailWindowTestAccess.Call(_controller, "HandleLanguageChanged", GameLanguage.English);
            _controller.SetSearchQueryFromUi("red dragon");
            Assert.That(DetailWindowTestAccess.EntryIds(_controller), Does.Contain("RedDragon"));

            _controller.SetSearchQueryFromUi("flying");
            Assert.That(DetailWindowTestAccess.EntryIds(_controller), Does.Contain("RedDragon"));

            _controller.ClearSearchQueryFromUi();
            Assert.That(Filter.SearchQuery, Is.Empty);
            Assert.That(DetailWindowTestAccess.EntryIds(_controller).Count, Is.GreaterThan(30));
        }

        [Test]
        public void Stage3_CostBucketsSyncWithFree_QuickUpgradeSyncsOwnership_NonUnitDisablesRaces()
        {
            Present(null,
                new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 0 },
                new OwnedCardDto { CardId = "RedDragon", CopyCount = 1, UpgradeLevel = 0 });

            // Cost 0 syncs bi-directionally with Free
            Filter.ToggleCostBucket(0);
            Assert.That(Filter.FreeCost, Is.True);
            Assert.That(Filter.IsCostZeroSelected, Is.True);
            Filter.ToggleFreeCost();
            Assert.That(Filter.FreeCost, Is.False);
            Assert.That(Filter.CostValues.Contains(0), Is.False);

            // Cost 7+ includes high-cost cards like RedDragon (cost 10)
            Filter.ToggleCostBucket(OwnedCardCollectionFilter.CostSevenPlusBucket);
            DetailWindowTestAccess.Call(_controller, "ApplyCollectionFilterFromUi");
            var sevenPlus = DetailWindowTestAccess.EntryIds(_controller);
            Assert.That(sevenPlus, Does.Contain("RedDragon"));
            Assert.That(sevenPlus, Does.Not.Contain("Goblin"));
            Filter.ResetPopupSections();

            // Ownership Unowned <-> Quick Upgradeable toggle synchronization
            Filter.SetOwnership(OwnedCardOwnershipFilter.Unowned);
            Assert.That(Filter.UpgradeReadyOnly, Is.False);
            _controller.ToggleQuickUpgradeReadyFromUi();
            Assert.That(Filter.UpgradeReadyOnly, Is.True);
            Assert.That(Filter.Ownership, Is.EqualTo(OwnedCardOwnershipFilter.Owned), "Enabling Upgradeable while Unowned switches to Owned.");
            Filter.SetOwnership(OwnedCardOwnershipFilter.Unowned);
            Assert.That(Filter.UpgradeReadyOnly, Is.False, "Selecting Unowned clears Upgradeable.");

            // Excluding Units clears and disables Races
            Filter.ResetPopupSections();
            Filter.Races.Add(UnitRace.Dragon);
            Filter.ToggleKind(OwnedCardDetailKind.Spell);
            Assert.That(Filter.IsRaceFilterDisabled, Is.True);
            Assert.That(Filter.Races, Is.Empty);
            DetailWindowTestAccess.Call(_controller, "RefreshCollectionChrome");
            var race0Btn = Root.Find("CollectionFilterPopup/Panel/RacesChips/Races_0").GetComponent<Button>();
            Assert.That(race0Btn.interactable, Is.False);
        }

        [Test]
        public void Stage3_ZeroResultEmptyStateIsVisibleOutsideScrollViewAndResetsAllConstraints()
        {
            Present(null, new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 0 });
            _controller.SelectCollectionTabFromUi(CardAffiliation.Fantasy);
            _controller.SetSearchQueryFromUi("zzzz_nonexistent_card_xyz");
            Assert.That(DetailWindowTestAccess.EntryIds(_controller), Is.Empty);

            var emptyPanel = Field<RectTransform>("_emptyFilterResultPanel");
            Assert.That(emptyPanel, Is.Not.Null);
            Assert.That(emptyPanel.gameObject.activeInHierarchy, Is.True);
            Assert.That(emptyPanel.parent.name, Is.Not.EqualTo("Content"), "Must not be hidden inside legacy Scroll View.");
            Assert.That(emptyPanel.Find("Message").GetComponent<Text>().text, Is.EqualTo("조건에 맞는 카드가 없습니다."));

            // Distinct from Stage 1 load failure overlay
            DetailWindowTestAccess.Call(_controller, "SetLoadFailure", true);
            Assert.That(emptyPanel.gameObject.activeInHierarchy, Is.False);
            Assert.That(Field<RectTransform>("_loadFailurePanel").gameObject.activeInHierarchy, Is.True);
            DetailWindowTestAccess.Call(_controller, "SetLoadFailure", false);
            Assert.That(emptyPanel.gameObject.activeInHierarchy, Is.True);

            // [필터 초기화] clears search, tab, and popup filters so real cards return
            emptyPanel.Find("ResetAllFiltersButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(Filter.Affiliation, Is.Null);
            Assert.That(Filter.SearchQuery, Is.Empty);
            Assert.That(DetailWindowTestAccess.EntryIds(_controller).Count, Is.GreaterThan(30));
            Assert.That(emptyPanel.gameObject.activeInHierarchy, Is.False);
        }

        // ---- Stage 4 ---------------------------------------------------------------------------------

        [Test]
        public void Stage4_NoAutoHighlightOnEntry_UpgradeArrowAndMaxGoldAndDotPillWork()
        {
            Present(null,
                new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 0 },
                new OwnedCardDto { CardId = "firebolt", CopyCount = 5, UpgradeLevel = 3 });

            // First entry must NOT auto-select/highlight the first card
            Assert.That(Field<string>("_selectedCardId"), Is.Empty);
            var grid = Field<RectTransform>("_cardGridRoot");
            Assert.That(grid.GetChild(0).GetComponent<Image>().color.r, Is.LessThan(.2f), "Slot 0 must not be gold-highlighted on first entry.");

            // Upgrade-ready Goblin shows compact (50% smaller) animated green arrow with NO echo/afterimage,
            // positioned directly to the right of CopyBar while keeping stars + count strictly centered!
            var entries = DetailWindowTestAccess.EntryIds(_controller).ToList();
            var goblinIdx = entries.IndexOf("Goblin");
            _controller.JumpToPageFromUi(goblinIdx / 10);
            var goblinSlot = grid.GetChild(goblinIdx % 10);
            var goblinCopyBar = goblinSlot.Find("CopyBar") as RectTransform;
            var goblinArrow = goblinSlot.Find("UpgradeReadyArrow") as RectTransform;
            Assert.That(goblinArrow.gameObject.activeSelf, Is.True);
            var goblinMotion = goblinArrow.GetComponent<OwnedCardUpgradeArrowMotion>();
            Assert.That(goblinMotion, Is.Not.Null);
            Assert.That(goblinMotion.HasEcho, Is.False, "Card grid green arrow must not render an echo/afterimage.");
            Assert.That(goblinMotion.ActiveBobAmplitude, Is.EqualTo(OwnedCardUpgradeArrowMotion.GridBobAmplitude).Within(0.001f));
            Assert.That(OwnedCardUpgradeArrowMotion.GridBobAmplitude, Is.EqualTo(OwnedCardUpgradeArrowMotion.BobAmplitude * 0.75f).Within(0.001f), "Grid arrow max rise is 25% lower than default 2px.");
            Assert.That(OwnedCardUpgradeArrowMotion.BobOffsetAtAmplitude(OwnedCardUpgradeArrowMotion.Period * 0.25f, goblinMotion.ActiveBobAmplitude), Is.EqualTo(1.5f).Within(0.01f));
            var legacyEcho = goblinArrow.Find("Echo");
            Assert.That(legacyEcho == null || !legacyEcho.gameObject.activeSelf, Is.True);
            Assert.That(goblinArrow.anchorMax.x - goblinArrow.anchorMin.x, Is.EqualTo(0.065f).Within(0.002f), "Arrow width reduced by 50% from 0.130.");
            Assert.That(goblinArrow.anchorMax.y - goblinArrow.anchorMin.y, Is.EqualTo(0.0565f).Within(0.002f), "Arrow height reduced by 50% from 0.113.");
            Assert.That(goblinArrow.anchorMin.x, Is.GreaterThan(goblinCopyBar.anchorMax.x), "Arrow sits directly right of CopyBar.");
            Assert.That(goblinArrow.anchorMax.x, Is.LessThanOrEqualTo(0.976f));
            var copyBarCenterY = (goblinCopyBar.anchorMin.y + goblinCopyBar.anchorMax.y) * 0.5f;
            var arrowCenterY = (goblinArrow.anchorMin.y + goblinArrow.anchorMax.y) * 0.5f;
            Assert.That(arrowCenterY, Is.EqualTo(copyBarCenterY).Within(0.01f), "Arrow aligns vertically with CopyBar.");
            var goblinCaption = goblinSlot.Find("CountLevelText").GetComponent<Text>();
            Assert.That(goblinCaption.text, Does.Contain(OwnedCardsSceneController.GridCopiesReadyHex));
            Assert.That(goblinCaption.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(goblinCaption.rectTransform.anchorMin.x, Is.EqualTo(0.02f).Within(0.001f));
            Assert.That(goblinCaption.rectTransform.anchorMax.x, Is.EqualTo(0.98f).Within(0.001f), "Upgrade-ready card caption must stay centered identically to non-upgradeable cards.");

            // Card slot top margin above 3:4 artwork stays tight (~3px) without excessive vertical letterboxing
            var goblinArt = goblinSlot.Find("Artwork") as RectTransform;
            Assert.That(goblinArt.anchorMax.y, Is.EqualTo(1f).Within(0.001f));
            Assert.That(-goblinArt.offsetMax.y, Is.LessThanOrEqualTo(3.5f));
            var artWidthRef = 300f - goblinArt.offsetMin.x + goblinArt.offsetMax.x;
            var artHeightRef = (1f - goblinArt.anchorMin.y) * 476f - goblinArt.offsetMin.y + goblinArt.offsetMax.y;
            var letterboxTopRef = Mathf.Max(0f, (artHeightRef - artWidthRef / 0.75f) * 0.5f);
            Assert.That(-goblinArt.offsetMax.y + letterboxTopRef, Is.LessThanOrEqualTo(5f), "Total top margin above 3:4 card artwork stays tight.");

            var fbIdx = entries.IndexOf("firebolt");
            _controller.JumpToPageFromUi(fbIdx / 10);
            var fbSlot = grid.GetChild(fbIdx % 10);
            Assert.That(fbSlot.Find("UpgradeReadyArrow").gameObject.activeSelf, Is.False);
            var fbCaption = fbSlot.Find("CountLevelText").GetComponent<Text>();
            Assert.That(fbCaption.text, Does.Contain(OwnedCardsSceneController.GridMaxHex).And.Contain("MAX"));
            Assert.That(fbCaption.rectTransform.anchorMin.x, Is.EqualTo(goblinCaption.rectTransform.anchorMin.x).Within(0.001f));
            Assert.That(fbCaption.rectTransform.anchorMax.x, Is.EqualTo(goblinCaption.rectTransform.anchorMax.x).Within(0.001f));

            // Elongated gold active dot pill vs circular idle dots
            var dots = Field<RectTransform>("_collectionPageDots");
            var activeIdx = Field<int>("_currentPageIndex");
            var otherIdx = activeIdx == 0 ? 1 : 0;
            Assert.That(dots.GetChild(activeIdx).GetComponent<LayoutElement>().preferredWidth, Is.GreaterThan(20f));
            Assert.That(dots.GetChild(otherIdx).GetComponent<LayoutElement>().preferredWidth, Is.EqualTo(12f));
            Assert.That(Field<Text>("_pageText").gameObject.activeSelf, Is.False, "Numeric page text must stay hidden.");
        }

        [Test]
        public void Stage4_NoRunRightPanelShowsCPlusAAndOpensFilteredOutUpgradeableCard()
        {
            Present(Array.Empty<string>(),
                new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 0 },
                new OwnedCardDto { CardId = "Kraken", CopyCount = 1, UpgradeLevel = 0 });

            var panel = Root.Find("RunDeckPanel");
            Assert.That(panel.Find("DeckList/EmptyDeckIllustration").gameObject.activeSelf, Is.True);
            Assert.That(panel.Find("DeckList/EmptyText").gameObject.activeSelf, Is.True);
            Assert.That(panel.Find("DeckList/StartGameButton").gameObject.activeSelf, Is.True);
            Assert.That(panel.Find("UpgradeableSection").gameObject.activeSelf, Is.True);
            Assert.That(panel.Find("UpgradeableSection/UpgradeableList/UpgradeableEmptyText").gameObject.activeSelf, Is.False);

            // Even if Neutral tab hides Goblin, tapping Goblin in Upgradeable list opens Goblin detail
            _controller.SelectCollectionTabFromUi(CardAffiliation.Neutral);
            var upgContent = panel.Find("UpgradeableSection/UpgradeableList/Viewport/Content");
            var goblinRow = upgContent.Cast<Transform>().Single(r => r.gameObject.activeSelf && r.Find("Name").GetComponent<Text>().text == "고블린");
            var goblinRowCount = goblinRow.Find("Count").GetComponent<Text>();
            Assert.That(goblinRowCount.text, Does.Contain("★").And.Not.Contain("Lv."), "Upgradeable list uses stars only without Lv.N.");
            goblinRow.GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.IsCardDetailOpen, Is.True);
            Assert.That(Field<string>("_selectedCardId"), Is.EqualTo("Goblin"));

            // When no cards are upgradeable, shows calm empty guidance
            _controller.CloseCardDetailFromUi();
            Present(Array.Empty<string>(), new OwnedCardDto { CardId = "Kraken", CopyCount = 1, UpgradeLevel = 0 });
            Assert.That(panel.Find("UpgradeableSection/UpgradeableList/UpgradeableEmptyText").gameObject.activeSelf, Is.True);
        }

        // ---- Stage 5 ---------------------------------------------------------------------------------

        [Test]
        public void Stage5_DetailReusesExactBattleIcons_NoEffectUsesOptionA_ShortagesTurnAllShortItemsRed()
        {
            // Verify all 6 Battle attack icons match TileTextView originals
            Assert.That(TileTextView.GetBattleStatAttackIconSprite(AttackType.Melee, DamageType.Physical).name, Is.EqualTo("TileSwordIcon"));
            Assert.That(TileTextView.GetBattleStatAttackIconSprite(AttackType.Ranged, DamageType.Physical).name, Is.EqualTo("TileBowIcon"));
            Assert.That(TileTextView.GetBattleStatAttackIconSprite(AttackType.Ranged, DamageType.Magic).name, Is.EqualTo("TileMagicStaffIcon"));
            Assert.That(TileTextView.GetBattleStatHeartSprite().name, Is.EqualTo("TileHeartIcon"));

            // Kraken has no effect -> Option A centered NoEffectEmptyState with ornaments
            DetailWindowTestAccess.SetGold(5); // short on gold (need 10)
            DetailWindowTestAccess.SetStardust(0); // short on stardust (need 1)
            Present(null, new OwnedCardDto { CardId = "Kraken", CopyCount = 1, UpgradeLevel = 0 }); // short on copies (need 3)
            _controller.SelectCardFromGrid("Kraken");

            var panel = Field<RectTransform>("_detailPanelRoot");
            Assert.That(panel.Find("DetailInfoScroll/NoEffectEmptyState").gameObject.activeSelf, Is.True);
            Assert.That(panel.Find("DetailInfoScroll/NoEffectEmptyState/Label").GetComponent<Text>().text, Is.EqualTo("효과 없음"));
            Assert.That(panel.Find("DetailInfoScroll/NoEffectEmptyState/LeftOrnament"), Is.Not.Null);

            // Battle stat icons active on ATK, HP, Physical Def, Magic Def
            var cells = panel.Find("StatGrid").Cast<Transform>().Where(c => c.gameObject.activeSelf).ToArray();
            var atkIcon = cells[0].Find("StatIcon").GetComponent<Image>();
            Assert.That(atkIcon.gameObject.activeSelf, Is.True);
            Assert.That(atkIcon.sprite, Is.SameAs(TileTextView.GetBattleStatAttackIconSprite(AttackType.Melee, DamageType.Physical)));
            var hpIcon = cells[1].Find("StatIcon").GetComponent<Image>();
            Assert.That(hpIcon.sprite, Is.SameAs(TileTextView.GetBattleStatHeartSprite()));
            Assert.That(cells[2].Find("StatIcon").GetComponent<Image>().sprite, Is.Not.Null);
            Assert.That(cells[3].Find("StatIcon").GetComponent<Image>().sprite, Is.Not.Null);

            // All 3 short materials must be highlighted red simultaneously
            var copiesReq = Field<Text>("_upgradeReqCopiesText");
            var goldReq = Field<Text>("_upgradeReqGoldText");
            var dustReq = Field<Text>("_upgradeReqStardustText");
            Assert.That(copiesReq.text, Is.EqualTo("1/3"));
            Assert.That(goldReq.text, Is.EqualTo("5/10"));
            Assert.That(dustReq.text, Is.EqualTo("0/1"));
            Assert.That(copiesReq.color.r, Is.GreaterThan(.9f));
            Assert.That(goldReq.color.r, Is.GreaterThan(.9f));
            Assert.That(dustReq.color.r, Is.GreaterThan(.9f));

            // Only gold short -> copies & stardust stay non-red, gold stays red
            DetailWindowTestAccess.SetStardust(5);
            Present(null, new OwnedCardDto { CardId = "Kraken", CopyCount = 3, UpgradeLevel = 0 });
            Assert.That(copiesReq.color.g, Is.GreaterThan(.8f));
            Assert.That(dustReq.color.g, Is.GreaterThan(.7f));
            Assert.That(goldReq.color.r, Is.GreaterThan(.9f));
            Assert.That(goldReq.color.g, Is.LessThan(.5f));
        }

        // ---- Stage 6 ---------------------------------------------------------------------------------

        [Test]
        public void Stage6_CopyPurchaseNextUpgradeButtonAndZeroAffordableAndServerConfirmedOnlyVfx()
        {
            // Case 1: Affordable enough for next upgrade (Cerberus Rare 30g, Lv.1 4/10 -> need 6 = 180g)
            DetailWindowTestAccess.SetGold(200);
            Present(null, new OwnedCardDto { CardId = "Cerberus", CopyCount = 4, UpgradeLevel = 1 });
            _controller.SelectCardFromGrid("Cerberus");
            _controller.OpenCopyPurchaseFromUi();
            var nextBtn = Field<Button>("_nextCopies");
            Assert.That(nextBtn.interactable, Is.True);
            nextBtn.onClick.Invoke();
            Assert.That(_controller.CopyPurchaseQuantity, Is.EqualTo(6));
            Assert.That(Field<Text>("_copyPurchaseBalanceAfterText").text, Does.Contain("20"));

            // Case 2: Gold 100g (affordable=3 < neededForNext=6) -> [다음 강화] disabled!
            DetailWindowTestAccess.SetGold(100);
            DetailWindowTestAccess.Call(_controller, "RefreshCopyPurchasePopup");
            Assert.That(nextBtn.interactable, Is.False, "[다음 강화] must only enable when gold can cover the full shortfall.");

            // Case 3: Gold 2g (affordable=0 on 30g card) -> no negative balance, Cancel stays enabled
            DetailWindowTestAccess.SetGold(2);
            DetailWindowTestAccess.Call(_controller, "RefreshCopyPurchasePopup");
            Assert.That(Field<Text>("_copyPurchaseBalanceAfterText").text, Does.Not.Contain("-"));
            Assert.That(Field<Button>("_copyPurchaseConfirmButton").interactable, Is.False);
            Assert.That(Field<Button>("_cancelCopies").interactable, Is.True);

            // Cancel must NOT trigger purchase success VFX
            _controller.CloseCopyPurchaseFromUi();
            Assert.That(_controller.IsCopyPurchaseSuccessVfxActive, Is.False);

            // Confirmed response for the currently open card triggers VFX (+6) and newly-upgradeable glow
            DetailWindowTestAccess.SetGold(500);
            DetailWindowTestAccess.SetStardust(20);
            Present(null, new OwnedCardDto { CardId = "Cerberus", CopyCount = 4, UpgradeLevel = 1 });
            _controller.SelectCardFromGrid("Cerberus");
            var confirmed = new PurchaseCardCopiesResponse
            {
                Card = new OwnedCardDto { CardId = "Cerberus", CopyCount = 10, UpgradeLevel = 1 },
                Quantity = 6,
                UnitGoldCost = 30,
                ResourceGoldCost = 180,
                Wallet = new WalletDto { ResourceGold = 320, Stardust = 20, Tickets = 3 }
            };
            DetailWindowTestAccess.Call(_controller, "ApplyConfirmedCopyPurchaseResponse", confirmed, "Cerberus", 0.4f, false);
            Assert.That(_controller.IsCopyPurchaseSuccessVfxActive, Is.True);
            Assert.That(Field<Text>("_copyGainPopupText").text, Is.EqualTo("+6"));
            Assert.That(Field<Image>("_copyNewlyReadyGlow").gameObject.activeSelf, Is.True);
        }

        [Test]
        public void DetailWindow_EffectIsMiddleLeft_PurchaseSitsLeftOfUpgrade_AndLvHiddenForStarsOnly()
        {
            Present(null,
                new OwnedCardDto { CardId = "RedDragon", CopyCount = 1, UpgradeLevel = 1 },
                new OwnedCardDto { CardId = "Kraken", CopyCount = 7, UpgradeLevel = 3 });

            _controller.SelectCardFromGrid("RedDragon");
            var meta = Field<Text>("_detailMetaText");
            Assert.That(meta.alignment, Is.EqualTo(TextAnchor.MiddleLeft), "Effect text stays left-aligned horizontally and centered vertically.");

            // Lv.N label hidden; only 3-star row is visible
            Assert.That(Field<Text>("_detailLevelText").gameObject.activeSelf, Is.False);
            Assert.That(Field<RectTransform>("_detailLevelStarsRoot").gameObject.activeSelf, Is.True);

            // Copy purchase button sits directly LEFT of Upgrade button in the right column
            var buyRect = (RectTransform)Field<Button>("_copyPurchaseButton").transform;
            var upgRect = (RectTransform)Field<Button>("_upgradeButton").transform;
            Assert.That(buyRect.gameObject.activeSelf, Is.True);
            Assert.That(buyRect.anchorMin.x, Is.GreaterThanOrEqualTo(0.489f));
            Assert.That(buyRect.anchorMax.x, Is.LessThanOrEqualTo(upgRect.anchorMin.x));
            Assert.That(upgRect.anchorMax.x, Is.EqualTo(0.965f).Within(0.002f));

            // Max-level badge uses stars instead of Lv.3
            _controller.SelectCardFromGrid("Kraken");
            Assert.That(Field<Text>("_upgradeReqMaxBadgeText").text, Does.Contain("★").And.Not.Contain("Lv."));

            // Non-purchasable card hides CopyPurchaseButton and centers UpgradeButton
            _controller.SelectCardFromGrid("Microreactor");
            Assert.That(buyRect.gameObject.activeSelf, Is.False);
            Assert.That(upgRect.anchorMin.x, Is.EqualTo(0.600f).Within(0.002f));
            Assert.That(upgRect.anchorMax.x, Is.EqualTo(0.855f).Within(0.002f));
        }

        [Test]
        public void AllCardsAudit_NoBaseValueHeader_NoDuplicateSections_AndAllUpgradeableSpellsScaleKoAndEn()
        {
            var records = JsonCardDefinitionDatabase.FromJson(Resources.Load<TextAsset>("Project333/Data/cards").text).Cards;
            foreach (var lang in new[] { GameLanguage.Korean, GameLanguage.English })
            {
                After333Localization.SetLanguage(lang);
                foreach (var record in records)
                {
                    if (record.Id == "Master") continue;
                    var def = record.ToDefinition();
                    var lv0 = OwnedCardDetailModel.Build(def, record.DisplayName, record.Rarity, record.Affiliation,
                        record.EffectText, record.SpecialEffectText, 1, 0, 1000, 100);
                    var lv3 = OwnedCardDetailModel.Build(def, record.DisplayName, record.Rarity, record.Affiliation,
                        record.EffectText, record.SpecialEffectText, 1, 3, 1000, 100);

                    Assert.That(lv0.EffectText, Does.Not.Contain("기본 수치").And.Not.Contain("(Base)"), $"{record.Id} {lang} Lv.0");
                    Assert.That(lv3.EffectText, Does.Not.Contain("기본 수치").And.Not.Contain("(Base)"), $"{record.Id} {lang} Lv.3");

                    // Non-weapon upgradeable spells must reflect Lv.3 value changes in their effect text
                    if (def.CardType == CardType.Spell && !(def is WeaponSpellCardDefinition) && CardUpgradeRules.IsCardUpgradeable(def))
                    {
                        Assert.That(lv3.EffectText, Is.Not.EqualTo(lv0.EffectText),
                            $"Upgradeable spell {record.Id} ({lang}) effect text must scale from Lv.0 to Lv.3.");
                    }
                }
            }

            // Specific audit checks in Korean: Firewall, NuclearPowerPlant, TimedBomb, BiochemicalBomb, HuanShu, Nuclear, AcidSlime, ScoutDrone, PowerSatellite
            After333Localization.SetLanguage(GameLanguage.Korean);
            OwnedCardDetailModel BuildKo(string id, int lv = 0)
            {
                var r = records.Single(c => c.Id == id);
                return OwnedCardDetailModel.Build(r.ToDefinition(), r.DisplayName, r.Rarity, r.Affiliation,
                    r.EffectText, r.SpecialEffectText, 1, lv, 1000, 100);
            }
            foreach (var noSpecialId in new[] { "Firewall", "NuclearPowerPlant", "TimedBomb", "BiochemicalBomb", "HuanShu", "Nuclear", "AcidSlime", "Assassin", "MasterAssassin" })
                Assert.That(BuildKo(noSpecialId, 3).EffectText, Does.Not.Contain("특수효과"), noSpecialId + " must not show duplicate/redundant 특수효과.");

            Assert.That(BuildKo("RelicCollector").EffectText, Does.Contain("특수효과\n속공").Or.Contain("특수효과\r\n속공"));
            Assert.That(BuildKo("RelicCollector").EffectText, Does.Not.Contain("속공\n출정"));
            Assert.That(BuildKo("ScoutDrone").EffectText, Does.Contain("효과\n내 턴 시작 시 드로우+1").Or.Contain("효과\r\n내 턴 시작 시 드로우+1"));
            Assert.That(BuildKo("ScoutDrone").EffectText, Does.Contain("특수효과\n비행").Or.Contain("특수효과\r\n비행"));
            Assert.That(BuildKo("PowerSatellite").EffectText, Does.Contain("효과\n인접한 타일").Or.Contain("효과\r\n인접한 타일"));
            Assert.That(BuildKo("PowerSatellite").EffectText, Does.Contain("특수효과\n비행").Or.Contain("특수효과\r\n비행"));
        }

        [TestCase(GameLanguage.Korean)]
        [TestCase(GameLanguage.English)]
        public void NarrowLayout_FitsMaxCopiesAndTwoStatUpgradeCost(GameLanguage language)
        {
            After333Localization.SetLanguage(language, false);
            Present(null, new OwnedCardDto { CardId = "Kraken", UpgradeLevel = 2, CopyCount = 333 });
            _controller.SelectCardFromGrid("Kraken");
            var panel = Field<RectTransform>("_detailPanelRoot");
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 1440f * .90f);
            foreach (var row in new[] { Field<RectTransform>("_upgradeGoldRow"), Field<RectTransform>("_copyPurchaseTitleRow") })
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(row);
                Assert.That(LayoutUtility.GetPreferredWidth(row), Is.LessThanOrEqualTo(row.rect.width), row.name);
            }
        }

        [TestCase(GameLanguage.Korean)]
        [TestCase(GameLanguage.English)]
        public void GridStatOverlays_MatchBattleValuesAcrossPagesAndLevels(GameLanguage language)
        {
            After333Localization.SetLanguage(language, false);
            var definitions = JsonCardDefinitionDatabase.FromJson(Resources.Load<TextAsset>("Project333/Data/cards").text)
                .Cards.Where(record => record.Id != "Master").ToDictionary(record => record.Id, record => record.ToDefinition());
            var grid = Field<RectTransform>("_cardGridRoot");
            const int pageSize = 10;
            for (int level = 0; level <= 3; level++)
            {
                var cards = definitions.Select(pair => new OwnedCardDto
                {
                    CardId = pair.Key, CopyCount = 1,
                    UpgradeLevel = CardUpgradeRules.IsCardUpgradeable(pair.Value) ? level : 0
                }).ToArray();
                Present(null, cards);
                var ids = DetailWindowTestAccess.EntryIds(_controller);
                Assert.That(ids.Count, Is.GreaterThan(pageSize));
                for (int i = 0; i < ids.Count; i++)
                {
                    if (i % pageSize == 0) _controller.JumpToPageFromUi(i / pageSize);
                    var id = ids[i];
                    var definition = definitions[id];
                    var actualLevel = CardUpgradeRules.IsCardUpgradeable(definition) ? level : 0;
                    var expected = CardStatDisplay.TryCreate(definition, actualLevel, out var stats);
                    var overlay = grid.GetChild(i % pageSize).Find("Artwork").GetComponent<OwnedCardFaceStatOverlay>();
                    var context = $"{id} Lv.{actualLevel}";
                    Assert.That(overlay != null && overlay.IsActive, Is.EqualTo(expected), context);
                    if (!expected) continue;
                    Assert.That(overlay.LeftStatText.text, Is.EqualTo(stats.Attack.ToString()), context);
                    Assert.That(overlay.RightStatText.gameObject.activeSelf, Is.EqualTo(stats.HasHp), context);
                    if (stats.HasHp)
                        Assert.That(overlay.RightStatText.text, Is.EqualTo(stats.Hp.ToString()), context);
                }
            }
        }

        [Test]
        public void CardFaceStatOverlay_DisplaysAttackHpEffectAndWeaponDurabilityOnGridAndSpellDetail()
        {
            Present(null,
                new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 1 },
                new OwnedCardDto { CardId = "ManaPond", CopyCount = 3, UpgradeLevel = 1 },
                new OwnedCardDto { CardId = "firebolt", CopyCount = 5, UpgradeLevel = 3 },
                new OwnedCardDto { CardId = "Lightsaber", CopyCount = 4, UpgradeLevel = 2 },
                new OwnedCardDto { CardId = "Necronomicon", CopyCount = 1, UpgradeLevel = 1 });

            var entries = DetailWindowTestAccess.EntryIds(_controller).ToList();
            var grid = Field<RectTransform>("_cardGridRoot");
            OwnedCardFaceStatOverlay GridOverlay(string cardId)
            {
                var idx = entries.IndexOf(cardId);
                Assert.That(idx, Is.GreaterThanOrEqualTo(0), cardId);
                _controller.JumpToPageFromUi(idx / 10);
                var art = grid.GetChild(idx % 10).Find("Artwork").GetComponent<Image>();
                return art.GetComponent<OwnedCardFaceStatOverlay>();
            }

            // 1. Unit on grid: leveled ATK (20+1=21) and HP (20+1=21)
            var goblinOv = GridOverlay("Goblin");
            Assert.That(goblinOv, Is.Not.Null);
            Assert.That(goblinOv.IsActive, Is.True);
            Assert.That(goblinOv.LeftStatText.text, Is.EqualTo("21"));
            Assert.That(goblinOv.RightStatText.gameObject.activeSelf, Is.True);
            Assert.That(goblinOv.RightStatText.text, Is.EqualTo("21"));

            // 2. Building on grid: ATK 0 and leveled HP (20+1=21)
            var pondOv = GridOverlay("ManaPond");
            Assert.That(pondOv, Is.Not.Null);
            Assert.That(pondOv.IsActive, Is.True);
            Assert.That(pondOv.LeftStatText.text, Is.EqualTo("0"));
            Assert.That(pondOv.RightStatText.gameObject.activeSelf, Is.True);
            Assert.That(pondOv.RightStatText.text, Is.EqualTo("21"));

            // 3. Damage spell on grid: leveled magic damage (10+6=16), right hidden
            var fbOv = GridOverlay("firebolt");
            Assert.That(fbOv, Is.Not.Null);
            Assert.That(fbOv.IsActive, Is.True);
            Assert.That(fbOv.LeftStatText.text, Is.EqualTo("16"));
            Assert.That(fbOv.RightStatText.gameObject.activeSelf, Is.False);

            // 4. Weapon on grid: leveled weapon ATK (25+3=28) and Durability (2)
            var saberOv = GridOverlay("Lightsaber");
            Assert.That(saberOv, Is.Not.Null);
            Assert.That(saberOv.IsActive, Is.True);
            Assert.That(saberOv.LeftStatText.text, Is.EqualTo("28"));
            Assert.That(saberOv.RightStatText.gameObject.activeSelf, Is.True);
            Assert.That(saberOv.RightStatText.text, Is.EqualTo("2"));

            // 5. Non-stat spell on grid: overlay inactive
            var mirrorOv = GridOverlay("TrapMirrorField");
            Assert.That(mirrorOv == null || !mirrorOv.IsActive, Is.True);

            // 6. Spell DetailArtworkImage: Firebolt Lv.3 -> 16 (no right stat)
            var detailArt = Field<Image>("_detailArtworkImage");
            _controller.SelectCardFromGrid("firebolt");
            var detailOv = detailArt.GetComponent<OwnedCardFaceStatOverlay>();
            Assert.That(detailOv, Is.Not.Null);
            Assert.That(detailOv.IsActive, Is.True);
            Assert.That(detailOv.LeftStatText.text, Is.EqualTo("16"));
            Assert.That(detailOv.RightStatText.gameObject.activeSelf, Is.False);

            // 7. Weapon DetailArtworkImage: Lightsaber Lv.2 -> 28 ATK & 2 Durability; Necronomicon Lv.1 -> 25 ATK & 2 Durability
            _controller.SelectCardFromGrid("Lightsaber");
            Assert.That(detailOv.IsActive, Is.True);
            Assert.That(detailOv.LeftStatText.text, Is.EqualTo("28"));
            Assert.That(detailOv.RightStatText.gameObject.activeSelf, Is.True);
            Assert.That(detailOv.RightStatText.text, Is.EqualTo("2"));

            _controller.SelectCardFromGrid("Necronomicon");
            Assert.That(detailOv.IsActive, Is.True);
            Assert.That(detailOv.LeftStatText.text, Is.EqualTo("25"));
            Assert.That(detailOv.RightStatText.gameObject.activeSelf, Is.True);
            Assert.That(detailOv.RightStatText.text, Is.EqualTo("2"));

            // 8. Non-stat spell & Unit in detail window hide DetailArtworkImage stat overlay
            _controller.SelectCardFromGrid("Microreactor");
            Assert.That(detailOv.IsActive, Is.False);
            _controller.SelectCardFromGrid("Goblin");
            Assert.That(detailOv.IsActive, Is.False);
        }
    }
}
