using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    // Collection screen rework (user 2026-12-02): tabs, filters, sort, 5x2 pages, slot captions, run deck panel.
    public sealed class OwnedCardCollectionQueryTests
    {
        private static OwnedCardCollectionItem Item(string id, CardAffiliation affiliation, int mana = 0, int gold = 0,
            OwnedCardDetailKind kind = OwnedCardDetailKind.Unit, CardRarity rarity = CardRarity.Common, int copies = 0,
            bool ready = false, params UnitRace[] races)
        {
            return new OwnedCardCollectionItem(id, id, affiliation, rarity, kind, mana, 0, 0, gold, races, copies, 0, true, ready);
        }

        [Test]
        public void SortsByCivilizationThenTotalCostThenCardId()
        {
            var items = new[]
            {
                Item("나", CardAffiliation.Neutral, mana: 1),
                Item("다", CardAffiliation.Fantasy, mana: 3),
                Item("가", CardAffiliation.Fantasy, mana: 3),
                Item("라", CardAffiliation.Murim, mana: 1),
                Item("마", CardAffiliation.Fantasy, mana: 1),
                Item("바", CardAffiliation.ScienceCivilization)
            };
            var ids = OwnedCardCollectionQuery.Apply(items, new OwnedCardCollectionFilter()).Select(i => i.CardId).ToArray();
            Assert.That(ids, Is.EqualTo(new[] { "마", "가", "다", "라", "바", "나" }));
        }

        [Test]
        public void TiesBreakOnCardIdSoEveryLanguageKeepsTheSameOrder()
        {
            // CC-20261219-01: the shown (localized) name must not reorder equal-cost cards of one civilization.
            OwnedCardCollectionItem Named(string id, string name) =>
                new OwnedCardCollectionItem(id, name, CardAffiliation.Fantasy, CardRarity.Common, OwnedCardDetailKind.Unit,
                    2, 0, 0, 0, null, 0, 0, true, false);
            var korean = new[] { Named("Golem", "골렘"), Named("Goblin", "고블린") };
            var english = new[] { Named("Golem", "Golem"), Named("Goblin", "Goblin") };
            var filter = new OwnedCardCollectionFilter();
            Assert.That(OwnedCardCollectionQuery.Apply(korean, filter).Select(i => i.CardId), Is.EqualTo(new[] { "Goblin", "Golem" }));
            Assert.That(OwnedCardCollectionQuery.Apply(english, filter).Select(i => i.CardId), Is.EqualTo(new[] { "Goblin", "Golem" }));
        }

        [Test]
        public void SectionsCombineWithAndValuesWithOr()
        {
            var items = new[]
            {
                Item("goblin", CardAffiliation.Fantasy, mana: 2, copies: 3, ready: true, races: UnitRace.Goblin),
                Item("pond", CardAffiliation.Fantasy, mana: 4, kind: OwnedCardDetailKind.Building, rarity: CardRarity.Rare),
                Item("trap", CardAffiliation.Neutral, kind: OwnedCardDetailKind.Spell),
                Item("robot", CardAffiliation.ScienceCivilization, gold: 3, copies: 1, races: UnitRace.Robot)
            };
            var filter = new OwnedCardCollectionFilter { Affiliation = CardAffiliation.Fantasy };
            Assert.That(OwnedCardCollectionQuery.Apply(items, filter).Select(i => i.CardId), Is.EquivalentTo(new[] { "goblin", "pond" }));

            filter.Affiliation = null;
            filter.Kinds.Add(OwnedCardDetailKind.Unit);
            filter.Kinds.Add(OwnedCardDetailKind.Building);
            Assert.That(OwnedCardCollectionQuery.Apply(items, filter).Count, Is.EqualTo(3));
            filter.Ownership = OwnedCardOwnershipFilter.Owned;
            Assert.That(OwnedCardCollectionQuery.Apply(items, filter).Select(i => i.CardId), Is.EquivalentTo(new[] { "goblin", "robot" }));
            filter.UpgradeReadyOnly = true;
            Assert.That(OwnedCardCollectionQuery.Apply(items, filter).Select(i => i.CardId), Is.EqualTo(new[] { "goblin" }));
            Assert.That(filter.ActiveSectionCount, Is.EqualTo(3));

            filter.ResetPopupSections();
            filter.FreeCost = true;
            Assert.That(OwnedCardCollectionQuery.Apply(items, filter).Select(i => i.CardId), Is.EqualTo(new[] { "trap" }));
            filter.CostResources.Add(OwnedCardCostResource.Gold);
            Assert.That(OwnedCardCollectionQuery.Apply(items, filter).Select(i => i.CardId), Is.EquivalentTo(new[] { "trap", "robot" }));

            filter.ResetPopupSections();
            filter.Races.Add(UnitRace.Robot);
            Assert.That(OwnedCardCollectionQuery.Apply(items, filter).Select(i => i.CardId), Is.EqualTo(new[] { "robot" }),
                "Races only match units.");
            filter.ResetPopupSections();
            filter.Ownership = OwnedCardOwnershipFilter.Unowned;
            Assert.That(OwnedCardCollectionQuery.Apply(items, filter).Select(i => i.CardId), Is.EquivalentTo(new[] { "pond", "trap" }));
            filter.ResetPopupSections();
            filter.Rarities.Add(CardRarity.Rare);
            Assert.That(OwnedCardCollectionQuery.Apply(items, filter).Select(i => i.CardId), Is.EqualTo(new[] { "pond" }));
        }
    }

    public sealed class OwnedCardsCollectionScreenTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private Scene _scene;
        private OwnedCardsSceneController _controller;
        private long _originalGold;
        private long _originalStardust;

        [SetUp]
        public void OpenPreviewScene()
        {
            _originalGold = AccountSessionState.ResourceGold;
            _originalStardust = AccountSessionState.Stardust;
            DetailWindowTestAccess.SetGold(100000);
            DetailWindowTestAccess.SetStardust(100000); // Upgrades also need Stardust (2026-12-12).
            _scene = EditorSceneManager.OpenPreviewScene("Assets/OwnedCards_VSlice.unity");
            _controller = _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<OwnedCardsSceneController>(true)).Single();
            _controller.enabled = false;
            _controller.MaterializeOwnedCardsUiForEditor();
            Present(new[] { "Goblin", "Goblin", "Kraken" },
                new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 1 },
                new OwnedCardDto { CardId = "Kraken", CopyCount = 9, UpgradeLevel = 1 },
                new OwnedCardDto { CardId = "firebolt", CopyCount = 2, UpgradeLevel = 3 });
        }

        [TearDown]
        public void ClosePreviewScene()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            DetailWindowTestAccess.SetGold(_originalGold);
            DetailWindowTestAccess.SetStardust(_originalStardust);
        }

        private void Present(string[] deck, params OwnedCardDto[] cards) =>
            typeof(OwnedCardsSceneController).GetMethod("PresentOwnedCards", Hidden).Invoke(_controller, new object[]
            {
                new MeResponse
                {
                    CollectionSummary = new CollectionSummaryDto { OwnedCards = cards },
                    ActiveDeckCardIds = deck,
                    ActiveRun = deck.Length > 0 ? new RunSummaryDto { Wins = 12, Losses = 1 } : null
                }
            });

        private T Field<T>(string name) => DetailWindowTestAccess.Field<T>(_controller, name);

        [Test]
        public void OpeningTheCollectionHasEveryGridArtworkReadyBeforeTheFirstPage()
        {
            // CC-20261219-05: page-by-page loading (CC-20261219-02) made page turns stutter; every card of the tab is
            // ready before the first page shows, and the start screen's warmup usually cached them already.
            Project333.Runtime.Presentation.Cards.CardArtworkLibrary.ClearCacheForTests();
            Present(new[] { "Goblin", "Goblin", "Kraken" },
                new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 1 },
                new OwnedCardDto { CardId = "Kraken", CopyCount = 9, UpgradeLevel = 1 });
            var entries = (System.Collections.IList)typeof(OwnedCardsSceneController).GetField("_cardGridEntries", Hidden).GetValue(_controller);
            Assert.That(entries.Count, Is.GreaterThan(30), "The All tab spans several pages.");
            foreach (var entry in entries)
            {
                var cardId = (string)entry.GetType().GetProperty("CardId").GetValue(entry);
                Assert.That(Project333.Runtime.Presentation.Cards.CardArtworkLibrary.IsResolved(cardId), Is.True, cardId);
            }

            var loaded = Project333.Runtime.Presentation.Cards.CardArtworkLibrary.ResolvedArtworkCount;
            GoToPage(1);
            GoToPage(2);
            Assert.That(Project333.Runtime.Presentation.Cards.CardArtworkLibrary.ResolvedArtworkCount, Is.EqualTo(loaded),
                "Turning pages loads nothing new.");
        }

        private void GoToPage(int page)
        {
            typeof(OwnedCardsSceneController).GetField("_currentPageIndex", Hidden).SetValue(_controller, page);
            typeof(OwnedCardsSceneController).GetMethod("RenderCurrentPage", Hidden).Invoke(_controller, null);
        }
        private RectTransform Root => (RectTransform)_controller.transform;
        private RectTransform Collection => (RectTransform)Field<RectTransform>("_cardGridRoot").parent;
        private RectTransform Header => (RectTransform)Root.Find("HeaderPanel");
        private OwnedCardCollectionFilter Filter => Field<OwnedCardCollectionFilter>("_collectionFilter");
        private IReadOnlyList<string> Entries => DetailWindowTestAccess.EntryIds(_controller);

        private static List<JsonCardDefinitionRecord> Records() =>
            JsonCardDefinitionDatabase.FromJson(Resources.Load<TextAsset>("Project333/Data/cards").text).Cards.ToList();

        [Test]
        public void TabsFilterByCivilization()
        {
            var all = Entries.Count;
            _controller.SelectCollectionTabFromUi(CardAffiliation.Fantasy);
            var records = Records();
            var fantasy = Entries;
            Assert.That(fantasy.Count, Is.LessThan(all));
            Assert.That(fantasy.All(id => records.Single(r => r.Id == id).Affiliation == CardAffiliation.Fantasy), Is.True);
            Assert.That(Header.Find("CivilizationTabs/Tab_Fantasy").GetComponent<Image>().color.r, Is.GreaterThan(.7f), "Selected tab is gold.");
            Assert.That(Field<Text>("_pageText").gameObject.activeSelf, Is.False, "User 2026-12-02: page dots only.");
            Assert.That(Field<int>("_currentPageIndex"), Is.Zero);
        }

        [Test]
        public void TabsAndFilterSitInTheHeader()
        {
            Assert.That(Header, Is.Not.Null);
            Assert.That(Header.Find("CivilizationTabs"), Is.Not.Null, "User 2026-12-02: tabs moved to HeaderPanel.");
            Assert.That(Header.Find("FilterButton"), Is.Not.Null);
            Assert.That(Collection.Find("CivilizationTabs"), Is.Null);
            Assert.That(Collection.Find("FilterButton"), Is.Null);
            var tabs = (RectTransform)Header.Find("CivilizationTabs");
            var filter = (RectTransform)Header.Find("FilterButton");
            Assert.That(tabs.anchorMax.x, Is.LessThanOrEqualTo(filter.anchorMin.x), "Filter sits right of the tabs.");
        }

        [Test]
        public void OwnedCountAndLegendAreGoneAndTheGridTakesTheTopStrip()
        {
            var owned = Collection.Find("CollectionOwnedCount");
            Assert.That(owned == null || !owned.gameObject.activeSelf, Is.True, "User 2026-12-02: no owned-card count.");
            var legend = Collection.Find("UpgradeLegend");
            Assert.That(legend == null || !legend.gameObject.activeSelf, Is.True, "User 2026-12-02: green-border legend removed.");
            var grid = Field<RectTransform>("_cardGridRoot");
            Assert.That(-grid.offsetMax.y, Is.LessThanOrEqualTo(16f), "The grid uses the freed top strip.");
            Assert.That(grid.offsetMin.y, Is.LessThan(84f));
        }

        [Test]
        public void PanelsReachTheBottomAndStatusSitsInsideThePanel()
        {
            Assert.That(Collection.anchorMin.y, Is.LessThanOrEqualTo(.03f), "User 2026-12-02: no empty strip under the panel.");
            Assert.That(Root.Find("RunDeckPanel").GetComponent<RectTransform>().anchorMin.y, Is.EqualTo(Collection.anchorMin.y).Within(.001f));
            var status = Field<Text>("_statusText");
            if (status != null) Assert.That(status.transform.parent, Is.EqualTo(Collection), "Notices stay visible inside the panel.");
            var dots = (RectTransform)Collection.Find("PageDots");
            Assert.That(dots.anchorMin.y, Is.LessThan(.05f));
        }

        [Test]
        public void GridSlotsHaveRoundedCornersAndFiveColumnsFitThePanelHeight()
        {
            var grid = Field<RectTransform>("_cardGridRoot");
            var slot = grid.GetChild(0).GetComponent<Image>();
            Assert.That(slot.sprite, Is.Not.Null, "User 2026-12-02: rounded card slots.");
            Assert.That(slot.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(grid.offsetMin.x, Is.LessThanOrEqualTo(60f), "Narrower side insets leave room for five full-height columns.");
            // Five columns at the height-limited size must fit the grid width (1920x1080 panel about 1382 px).
            const float panelWidth = 1382f, panelHeight = 902f;
            var height = panelHeight - grid.offsetMin.y + grid.offsetMax.y;
            var scale = (height) / (2 * 494f + 24f);
            var needed = 5 * 300f * scale + 4 * 6f * scale;
            Assert.That(needed, Is.LessThanOrEqualTo(panelWidth - 2 * grid.offsetMin.x + .5f));
        }

        [Test]
        public void CollectionPanelHasRoundedCornersLikeTheRunDeckPanel()
        {
            var panelSprite = Collection.GetComponent<Image>().sprite;
            var deckSprite = Root.Find("RunDeckPanel").GetComponent<Image>().sprite;
            Assert.That(panelSprite, Is.Not.Null, "User 2026-12-02: rounded OwnedCardsPanel.");
            Assert.That(panelSprite.border, Is.EqualTo(deckSprite.border), "Same corner radius as RunDeckPanel.");
            var outline = Collection.GetComponent<Outline>();
            Assert.That(outline == null || !outline.enabled, Is.True, "The square outline is off.");
            var frame = Collection.Find("PanelFrame");
            Assert.That(frame, Is.Not.Null, "The gold border stays as a rounded ring.");
            Assert.That(frame.GetComponent<Image>().raycastTarget, Is.False);
        }

        [Test]
        public void CardsAreSortedByCivilizationThenCostThenName()
        {
            var records = Records().ToDictionary(r => r.Id);
            var keys = Entries.Select(id => records[id]).Select(r => (
                Rank: OwnedCardCollectionQuery.AffiliationRank(r.Affiliation),
                Cost: r.Cost.Mana + r.Cost.Qi + r.Cost.Power + r.Cost.Gold)).ToList();
            for (var i = 1; i < keys.Count; i++)
                Assert.That(keys[i].Rank > keys[i - 1].Rank || keys[i].Rank == keys[i - 1].Rank && keys[i].Cost >= keys[i - 1].Cost, Is.True, Entries[i]);
        }

        [Test]
        public void FilterPopupAppliesChipsAndCountsActiveSections()
        {
            Assert.That(_controller.IsCollectionFilterPopupOpen, Is.False);
            Header.Find("FilterButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.IsCollectionFilterPopupOpen, Is.True);
            var popup = Root.Find("CollectionFilterPopup/Panel");
            popup.Find("OwnershipChips/Ownership_1").GetComponent<Button>().onClick.Invoke(); // 보유
            Assert.That(Entries, Is.EquivalentTo(new[] { "Goblin", "Kraken", "firebolt" }));
            popup.Find("KindsChips/Kinds_2").GetComponent<Button>().onClick.Invoke(); // 마법
            Assert.That(Entries, Is.EqualTo(new[] { "firebolt" }));
            Assert.That(Header.Find("FilterButton/Label").GetComponent<Text>().text, Is.EqualTo("필터 (2)"));
            popup.Find("ResetButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(Filter.ActiveSectionCount, Is.Zero);
            Assert.That(Header.Find("FilterButton/Label").GetComponent<Text>().text, Is.EqualTo("필터"));
            Present(new string[0], new OwnedCardDto { CardId = "Goblin", CopyCount = 33, UpgradeLevel = 1 },
                new OwnedCardDto { CardId = "Kraken", CopyCount = 9, UpgradeLevel = 1 });
            popup.Find("UpgradeChips/Upgrade_0").GetComponent<Button>().onClick.Invoke(); // 강화 가능만
            Assert.That(Entries, Is.EqualTo(new[] { "Goblin" }), "Only cards that can level up now (enough copies, gold and Stardust).");
        }

        [Test]
        public void SlotsShowStarsCopyBarAndDimUnownedCards()
        {
            _controller.SelectCollectionTabFromUi(null);
            Filter.Ownership = OwnedCardOwnershipFilter.All;
            var grid = Field<RectTransform>("_cardGridRoot");
            var entries = Entries.ToList();
            var krakenIndex = entries.IndexOf("Kraken");
            GoToPage(krakenIndex / 10);
            var slot = grid.GetChild(krakenIndex % 10);
            var caption = slot.Find("CountLevelText").GetComponent<Text>().text;
            Assert.That(caption, Does.Contain("★").And.Contain("9/10"));
            var bar = slot.Find("CopyBar");
            Assert.That(bar.gameObject.activeSelf, Is.True);
            Assert.That(((RectTransform)bar.Find("Fill")).anchorMax.x, Is.EqualTo(9f / 10f).Within(.001f)); // Lv.2 needs 10 copies since 2026-12-13.
            var track = bar.GetComponent<Image>().color;
            Assert.That(track.a, Is.EqualTo(1f), "User 2026-12-02: the empty track is a visible dark gray.");
            Assert.That(track.r, Is.InRange(.2f, .4f));

            var unowned = entries.First(id =>
            {
                if (id == "Goblin" || id == "Kraken" || id == "firebolt") return false;
                var asset = DetailWindowTestAccess.Asset(_controller, id);
                return asset != null && CardUpgradeRules.IsCardUpgradeable(asset.ToDefinition());
            });
            var unownedIndex = entries.IndexOf(unowned);
            GoToPage(unownedIndex / 10);
            var dim = grid.GetChild(unownedIndex % 10);
            Assert.That(dim.Find("CountLevelText").GetComponent<Text>().text, Is.EqualTo("미보유"));
            Assert.That(dim.Find("Artwork").GetComponent<Image>().color.r, Is.InRange(.6f, .8f), "Unowned obtainable card is dimmed (~70%).");
            Assert.That(dim.Find("CopyBar").gameObject.activeSelf, Is.False);

            // Stage 4: Draft-only non-upgradeable cards are NOT dimmed as unowned; they display "강화 불가" at full brightness.
            var draftOnly = entries.First(id =>
            {
                var asset = DetailWindowTestAccess.Asset(_controller, id);
                return asset != null && !CardUpgradeRules.IsCardUpgradeable(asset.ToDefinition());
            });
            var draftOnlyIndex = entries.IndexOf(draftOnly);
            GoToPage(draftOnlyIndex / 10);
            var draftSlot = grid.GetChild(draftOnlyIndex % 10);
            Assert.That(draftSlot.Find("CountLevelText").GetComponent<Text>().text, Is.EqualTo("강화 불가"));
            Assert.That(draftSlot.Find("Artwork").GetComponent<Image>().color.r, Is.GreaterThanOrEqualTo(.99f), "Draft-only card stays full brightness.");
            Assert.That(draftSlot.Find("CopyBar").gameObject.activeSelf, Is.False);
        }

        [Test]
        public void RunDeckPanelListsTheActiveDeckReadOnly()
        {
            var panel = Root.Find("RunDeckPanel");
            Assert.That(panel.gameObject.activeSelf, Is.True);
            Assert.That(panel.Find("Summary").GetComponent<Text>().text, Is.EqualTo("3장 · 12승 1패"));
            var rows = panel.Find("DeckList/Viewport/Content").Cast<Transform>().Where(r => r.gameObject.activeSelf).ToList();
            Assert.That(rows.Count, Is.EqualTo(2));
            var goblin = rows.Single(r => r.Find("Name").GetComponent<Text>().text == "고블린");
            Assert.That(goblin.Find("Count").GetComponent<Text>().text, Is.EqualTo("×2"));
            Assert.That(goblin.Find("Count").GetComponent<Text>().color, Is.EqualTo(Color.white), "User 2026-12-02: white copy count.");
            Assert.That(goblin.Find("Name").GetComponent<Text>().color, Is.EqualTo(Color.white), "User 2026-12-02: white card name.");
            Assert.That(goblin.Find("Name").GetComponent<Text>().fontSize, Is.EqualTo(24));
            Assert.That(goblin.Find("Count").GetComponent<Text>().fontSize, Is.EqualTo(24));
            Assert.That(panel.Find("DeckList/EmptyText").gameObject.activeSelf, Is.False);

            _controller.SelectCollectionTabFromUi(CardAffiliation.Neutral);
            goblin.GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.IsCardDetailOpen, Is.True, "A deck row opens the card even when the tab hides it.");
            Assert.That(Field<string>("_selectedCardId"), Is.EqualTo("Goblin"));

            _controller.CloseCardDetailFromUi();
            Present(new string[0], new OwnedCardDto { CardId = "Goblin", CopyCount = 3, UpgradeLevel = 1 });
            Assert.That(panel.Find("DeckList/EmptyText").gameObject.activeSelf, Is.True);
            Assert.That(panel.Find("Summary").GetComponent<Text>().text, Is.Empty);
        }

        [Test]
        public void RunDeckRowsMarkCardsThatCanBeUpgradedNow()
        {
            var panel = Root.Find("RunDeckPanel");
            var rows = panel.Find("DeckList/Viewport/Content").Cast<Transform>().Where(r => r.gameObject.activeSelf).ToList();
            Assert.That(rows.All(r => !r.Find("UpgradeArrow").gameObject.activeSelf && !r.Find("UpgradeFrame").gameObject.activeSelf),
                Is.True, "Goblin 3/10 and Kraken 9/10 are not ready (Lv.2 needs 10 copies since 2026-12-13).");

            Present(new[] { "Goblin", "Kraken" },
                new OwnedCardDto { CardId = "Goblin", CopyCount = 40, UpgradeLevel = 1 },
                new OwnedCardDto { CardId = "Kraken", CopyCount = 9, UpgradeLevel = 1 });
            rows = panel.Find("DeckList/Viewport/Content").Cast<Transform>().Where(r => r.gameObject.activeSelf).ToList();
            var goblin = rows.Single(r => r.Find("Name").GetComponent<Text>().text == "고블린");
            var kraken = rows.Single(r => r.Find("Name").GetComponent<Text>().text == "크라켄");
            Assert.That(goblin.Find("UpgradeArrow").gameObject.activeSelf, Is.True, "User 2026-12-02: green up arrow on an upgrade-ready deck card.");
            Assert.That(goblin.Find("UpgradeFrame").gameObject.activeSelf, Is.True, "User 2026-12-02: green border on an upgrade-ready deck card.");
            Assert.That(goblin.Find("UpgradeFrame").GetComponent<Image>().color.g, Is.GreaterThan(.8f));
            var arrow = goblin.Find("UpgradeArrow");
            Assert.That(arrow.GetComponent<OwnedCardUpgradeArrowMotion>(), Is.Not.Null, "User 2026-12-02: the arrow is animated.");
            Assert.That(arrow.Find("Motion/Head"), Is.Not.Null);
            Assert.That(arrow.Find("Echo/Head"), Is.Not.Null);
            Assert.That(((RectTransform)arrow.Find("Motion")).anchoredPosition.y, Is.EqualTo(0f), "Edit Mode shows the arrow at rest.");
            Assert.That(arrow.Find("Echo").GetComponent<CanvasGroup>().alpha, Is.EqualTo(0f), "Edit Mode hides the echo.");
            Assert.That(kraken.Find("UpgradeArrow").gameObject.activeSelf, Is.False);
            Assert.That(kraken.Find("UpgradeFrame").gameObject.activeSelf, Is.False);

            DetailWindowTestAccess.SetGold(0);
            Present(new[] { "Goblin", "Kraken" },
                new OwnedCardDto { CardId = "Goblin", CopyCount = 40, UpgradeLevel = 1 },
                new OwnedCardDto { CardId = "Kraken", CopyCount = 9, UpgradeLevel = 1 });
            goblin = panel.Find("DeckList/Viewport/Content").Cast<Transform>().Where(r => r.gameObject.activeSelf)
                .Single(r => r.Find("Name").GetComponent<Text>().text == "고블린");
            Assert.That(goblin.Find("UpgradeArrow").gameObject.activeSelf, Is.False, "Not enough gold: not upgradeable now.");
        }

        [Test]
        public void UpgradeArrowMotionBobsAndTheEchoRisesAndFades()
        {
            var samples = Enumerable.Range(0, 24).Select(i => i * OwnedCardUpgradeArrowMotion.Period / 24f).ToList();
            var bobs = samples.Select(OwnedCardUpgradeArrowMotion.BobOffsetAt).ToList();
            Assert.That(bobs.Max(), Is.EqualTo(OwnedCardUpgradeArrowMotion.BobAmplitude).Within(.2f));
            Assert.That(bobs.Min(), Is.EqualTo(-OwnedCardUpgradeArrowMotion.BobAmplitude).Within(.2f));
            OwnedCardUpgradeArrowMotion.EchoAt(0f, out var startRise, out var startAlpha);
            OwnedCardUpgradeArrowMotion.EchoAt(OwnedCardUpgradeArrowMotion.Period * .9f, out var lateRise, out var lateAlpha);
            Assert.That(startRise, Is.EqualTo(0f).Within(.01f));
            Assert.That(startAlpha, Is.EqualTo(OwnedCardUpgradeArrowMotion.EchoStartAlpha).Within(.01f));
            Assert.That(lateRise, Is.GreaterThan(OwnedCardUpgradeArrowMotion.EchoRise * .95f).And.LessThanOrEqualTo(OwnedCardUpgradeArrowMotion.EchoRise));
            Assert.That(OwnedCardUpgradeArrowMotion.BobAmplitude, Is.EqualTo(2f), "User 2026-12-02: bob +-2 px.");
            Assert.That(OwnedCardUpgradeArrowMotion.EchoRise, Is.EqualTo(6f), "User 2026-12-02: echo rises 6 px.");
            Assert.That(lateAlpha, Is.LessThan(.1f), "The echo fades out as it rises.");
            OwnedCardUpgradeArrowMotion.EchoAt(OwnedCardUpgradeArrowMotion.Period, out var loopRise, out _);
            Assert.That(loopRise, Is.EqualTo(0f).Within(.01f), "Loops every period.");
        }

        [Test]
        public void LegacyTotalAndHeadingAreHiddenAndPageDotsFollowThePage()
        {
            Assert.That(Collection.Find("CollectionTotal") == null || !Collection.Find("CollectionTotal").gameObject.activeSelf, Is.True,
                "User 2026-12-02: the bottom total count is removed.");
            var dots = Collection.Find("PageDots");
            var pageCount = (Entries.Count + 9) / 10;
            Assert.That(dots.Cast<Transform>().Count(d => d.gameObject.activeSelf), Is.EqualTo(pageCount <= 16 ? pageCount : 0));
            _controller.ShowNextPageFromUi();
            if (pageCount <= 16) Assert.That(dots.GetChild(1).GetComponent<Image>().color.r, Is.GreaterThan(dots.GetChild(0).GetComponent<Image>().color.r));
        }

        [Test]
        public void GridSlotsHaveTheSharedLongPressPreview()
        {
            var slot = Field<RectTransform>("_cardGridRoot").GetChild(0);
            var hold = slot.GetComponent<Project333.Runtime.Presentation.Draft.CardHoldPreview>();
            Assert.That(hold, Is.Not.Null);
            try
            {
                typeof(OwnedCardsSceneController).GetMethod("ShowGridHoldPreview", Hidden).Invoke(_controller, new object[] { hold, Entries[0] });
                Assert.That(Project333.Runtime.Presentation.Draft.DeckCardPreviewOverlay.IsVisibleFor(hold), Is.True);
            }
            finally
            {
                hold.CancelHold();
            }
        }

        [Test]
        public void OpeningCardDetailKeepsAccountWalletBrightAboveBackdropWithoutOverlappingPanel()
        {
            var accountText = Field<Text>("_accountText");
            Assert.That(accountText, Is.Not.Null);
            _controller.SelectCardFromGrid(Entries[0]);
            Assert.That(_controller.IsCardDetailOpen, Is.True);

            var walletCanvas = accountText.GetComponent<Canvas>();
            Assert.That(walletCanvas, Is.Not.Null);
            Assert.That(walletCanvas.overrideSorting, Is.True,
                "Wallet must render above CardDetailModal's dark backdrop while detail window is open.");
            Assert.That(walletCanvas.sortingOrder, Is.GreaterThan(0).And.LessThan(30000));

            Canvas.ForceUpdateCanvases();
            var root = Root;
            var corners = new Vector3[4];
            Rect BoundsInRoot(RectTransform target)
            {
                target.GetWorldCorners(corners);
                var bl = root.InverseTransformPoint(corners[0]);
                var tr = root.InverseTransformPoint(corners[2]);
                return Rect.MinMaxRect(bl.x, bl.y, tr.x, tr.y);
            }

            var walletBounds = BoundsInRoot(accountText.rectTransform);
            var panelBounds = BoundsInRoot(Field<RectTransform>("_detailPanelRoot"));
            Assert.That(walletBounds.Overlaps(panelBounds), Is.False,
                $"Wallet {walletBounds} must not overlap CardDetailPanel {panelBounds}.");

            _controller.CloseCardDetailFromUi();
            Assert.That(_controller.IsCardDetailOpen, Is.False);
            Assert.That(walletCanvas.overrideSorting, Is.False,
                "Closing CardDetailModal restores normal wallet sorting.");
        }
    }
}
