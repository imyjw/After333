using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Draft;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class DeckListCardHoldPreviewTests
    {
        private GameObject _root;
        private GameObject _events;
        private Text _text;
        private readonly Dictionary<string, CardDefinitionAsset> _cards = new Dictionary<string, CardDefinitionAsset>();
        private DeckListCardHoldPreview Relay => _text.GetComponent<DeckListCardHoldPreview>();

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("DeckPreviewTestCanvas", typeof(RectTransform), typeof(Canvas));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _events = new GameObject("DeckPreviewTestEvents", typeof(EventSystem));
            var textObject = new GameObject("DeckList", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(_root.transform, false);
            _text = textObject.GetComponent<Text>();
            _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.fontSize = 20;
            _text.alignment = TextAnchor.UpperLeft;
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.verticalOverflow = VerticalWrapMode.Overflow;
            _text.rectTransform.sizeDelta = new Vector2(1200, 2000);
            AddCard("cheap", "Alpha", 1);
            AddCard("expensive", "Zulu", 9);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_events);
            foreach (var card in _cards.Values) Object.DestroyImmediate(card);
            _cards.Clear();
        }

        [Test]
        public void SortedGroupedRows_ResolveTheDisplayedCardRatherThanInputOrder()
        {
            Configure(new[] { "cheap", "expensive", "cheap" });
            Assert.That(_text.text.IndexOf("Alpha", StringComparison.Ordinal),
                Is.LessThan(_text.text.IndexOf("Zulu", StringComparison.Ordinal)), "Low cost first (2026-12-10).");
            Assert.That(_text.text, Does.Contain("2x Alpha"));
            AssertPressedCardAt("Zulu", "expensive");
            AssertPressedCardAt("Alpha", "cheap");
        }

        [Test]
        public void SummaryHeadersAndEmptyAreas_AreNotCardRows()
        {
            Configure(new[] { "cheap", "expensive" }, summary: true);
            AssertPressedCardAt("DECK", null);
            AssertPressedCardAt("CARD LIST", null);
            AssertPressedCardAt("Zulu", "expensive");
            AssertPressedCardAt("Alpha", "cheap");
            var point = PointForText("Alpha");
            point.x += 600;
            Relay.OnPointerDown(Pointer(point));
            Assert.That(HeldCard(), Is.Null, "Unused space after the card text is not a card.");
        }

        [Test]
        public void WrappedName_ResolvesItsContinuationLineToTheSameCard()
        {
            AddCard("long", "Bravo Charlie Delta Echo Foxtrot Golf Hotel India Juliet Kilo Lima", 5);
            _text.rectTransform.sizeDelta = new Vector2(135, 2000);
            Configure(new[] { "long", "cheap" });
            PopulateText();
            Assert.That(_text.cachedTextGenerator.lines.Count, Is.GreaterThan(3));
            AssertPressedCardAt("Bravo", "long");
            AssertPressedCardAt("Hotel", "long");
            AssertPressedCardAt("Lima", "long");
            AssertPressedCardAt("Alpha", "cheap");
        }

        [Test]
        public void CardBounds_IdentifyTheDisplayedGroupedRowAndAllWrappedLines()
        {
            AddCard("long", "Bravo Charlie Delta Echo Foxtrot Golf Hotel India Juliet Kilo Lima", 5);
            _text.rectTransform.sizeDelta = new Vector2(135, 2000);
            Configure(new[] { "cheap", "long", "long" }, summary: true);
            Assert.That(Relay.TryGetCardLocalBounds("long", out var bounds), Is.True);
            Assert.That(bounds.Contains(LocalPointForText("Bravo")), Is.True);
            Assert.That(bounds.Contains(LocalPointForText("Hotel")), Is.True);
            Assert.That(bounds.Contains(LocalPointForText("Lima")), Is.True);
            Assert.That(bounds.Contains(LocalPointForText("Alpha")), Is.False);
            Assert.That(bounds.Contains(LocalPointForText("CARD LIST")), Is.False);
            Assert.That(bounds.height, Is.GreaterThan(_text.fontSize * 3));
        }

        [Test]
        public void CardBounds_RejectMissingAndStaleEntriesWithoutChangingAnActiveHold()
        {
            Configure(new[] { "cheap" });
            Relay.OnPointerDown(Pointer(PointForText("Alpha")));
            Assert.That(Relay.TryGetCardLocalBounds("cheap", out _), Is.True);
            Assert.That(HeldCard(), Is.EqualTo("cheap"));
            Assert.That(Relay.TryGetCardLocalBounds("missing", out _), Is.False);
            Assert.That(Relay.TryGetCardLocalBounds(null, out _), Is.False);
            _text.text = "Unrelated";
            Assert.That(Relay.TryGetCardLocalBounds("cheap", out _), Is.False);
            Configure(Array.Empty<string>());
            Assert.That(Relay.TryGetCardLocalBounds("cheap", out _), Is.False);
        }

        [Test]
        public void KoreanCardNames_ResolveWithTheGameFontAndWrappedRows()
        {
            _text.font = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/TextMesh Pro/Fonts/Noto_Sans_KR/static/NotoSansKR-Regular.ttf");
            Assert.That(_text.font, Is.Not.Null);
            AddCard("mana", "마나의 샘", 5);
            AddCard("cerberus", "케르베로스", 8);
            AddCard("herb", "만년설삼", 2);
            _text.rectTransform.sizeDelta = new Vector2(110, 2000);
            Configure(new[] { "herb", "mana", "cerberus", "mana" }, summary: true);
            AssertPressedCardAt("CARD LIST", null);
            AssertPressedCardAt("마나", "mana");
            AssertPressedCardAt("샘", "mana");
            AssertPressedCardAt("케르", "cerberus");
            AssertPressedCardAt("로스", "cerberus");
            AssertPressedCardAt("만년설삼", "herb");
        }
        [Test]
        public void EmptyListAndUnrelatedText_DoNotStartAPreview()
        {
            Configure(Array.Empty<string>());
            AssertPressedCardAt("Empty", null);
            Configure(new[] { "cheap" });
            _text.text = "Unrelated";
            AssertPressedCardAt("Unrelated", null);
        }

        [Test]
        public void HoldDelay_QuickTapDoesNotShow_ReleaseHidesImmediately()
        {
            Configure(new[] { "cheap" });
            var pointer = Pointer(PointForText("Alpha"));
            Relay.OnPointerDown(pointer);
            Advance(0.39f);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
            Relay.OnPointerUp(pointer);
            Advance(0.5f);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
            Relay.OnPointerDown(pointer);
            Advance(0.41f);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.True);
            Relay.OnPointerUp(pointer);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
            Assert.That(HeldCard(), Is.Null);
        }

        [Test]
        public void OnlyPrimaryButtonAndOwningPointer_ControlThePreview()
        {
            Configure(new[] { "cheap" });
            var pointer = Pointer(PointForText("Alpha"), 11);
            pointer.button = PointerEventData.InputButton.Right;
            Relay.OnPointerDown(pointer);
            Assert.That(HeldCard(), Is.Null);
            pointer.button = PointerEventData.InputButton.Left;
            Relay.OnPointerDown(pointer);
            Advance(0.41f);
            var other = Pointer(pointer.position, 12);
            Relay.OnPointerUp(other);
            Relay.OnPointerExit(other);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.True);
            Relay.OnPointerUp(pointer);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
        }

        [Test]
        public void OptionalReleaseCallbackReportsDisplayedGroupedCardAfterClosing()
        {
            var released = new List<string>();
            DeckListCardHoldPreview.Configure(_text, new[] { "cheap", "expensive", "cheap" },
                id => _cards[id], "Empty", upgradeLevelOverride: 0,
                previewReleased: id =>
                {
                    Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
                    released.Add(id);
                });
            Canvas.ForceUpdateCanvases();
            var pointer = Pointer(PointForText("Alpha"));
            pointer.eligibleForClick = true;
            Relay.OnPointerDown(pointer); Advance(.41f);
            Assert.That(released, Is.Empty);
            Relay.OnPointerUp(pointer); Relay.OnPointerUp(pointer);
            Assert.That(released, Is.EqualTo(new[] { "cheap" }));
            Assert.That(pointer.eligibleForClick, Is.False);
        }

        [TestCase("quick")]
        [TestCase("move")]
        [TestCase("exit")]
        [TestCase("drag")]
        [TestCase("focus")]
        [TestCase("pause")]
        [TestCase("hide")]
        [TestCase("reconfigure")]
        public void OptionalReleaseCallbackDoesNotReportInterruptedListPreviews(string interruption)
        {
            var callbacks = 0;
            DeckListCardHoldPreview.Configure(_text, new[] { "cheap" }, id => _cards[id], "Empty",
                upgradeLevelOverride: 0, previewReleased: _ => callbacks++);
            Canvas.ForceUpdateCanvases();
            var pointer = Pointer(PointForText("Alpha"));
            Relay.OnPointerDown(pointer);
            if (interruption != "quick") Advance(.41f);
            switch (interruption)
            {
                case "move": pointer.position += Vector2.right * 100; Relay.OnPointerMove(pointer); break;
                case "exit": Relay.OnPointerExit(pointer); break;
                case "drag": Relay.OnBeginDrag(pointer); break;
                case "focus": Invoke("OnApplicationFocus", false); break;
                case "pause": Invoke("OnApplicationPause", true); break;
                case "hide": Relay.HidePreview(); break;
                case "reconfigure": Configure(new[] { "expensive" }); break;
            }
            Relay.OnPointerUp(pointer);
            Assert.That(callbacks, Is.Zero);
        }

        [TestCase("exit")]
        [TestCase("move")]
        [TestCase("drag")]
        [TestCase("focus")]
        [TestCase("pause")]

        [TestCase("hideGroup")]
        public void InterruptedHold_HidesImmediatelyAndDoesNotReappear(string interruption)
        {
            Configure(new[] { "cheap" });
            var pointer = Pointer(PointForText("Alpha"));
            Relay.OnPointerDown(pointer);
            Advance(0.41f);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.True);
            switch (interruption)
            {
                case "exit": Relay.OnPointerExit(pointer); break;
                case "move":
                    pointer.position += Vector2.right * 100;
                    Relay.OnPointerMove(pointer);
                    break;
                case "drag": Relay.OnBeginDrag(pointer); break;
                case "focus": Invoke("OnApplicationFocus", false); break;
                case "pause": Invoke("OnApplicationPause", true); break;

                case "hideGroup":
                    _root.AddComponent<CanvasGroup>().alpha = 0;
                    Advance(0.42f);
                    break;
            }
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
            Advance(1f);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
            Assert.That(HeldCard(), Is.Null);
        }

        [Test]
        public void UnchangedRefreshPreservesHold_ChangedRowsCancelIt()
        {
            Configure(new[] { "cheap" });
            var pointer = Pointer(PointForText("Alpha"));
            Relay.OnPointerDown(pointer);
            Configure(new[] { "cheap" });
            Assert.That(HeldCard(), Is.EqualTo("cheap"));
            Advance(0.41f);
            Configure(new[] { "cheap" });
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.True);
            Configure(new[] { "expensive", "cheap" });
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
            Assert.That(HeldCard(), Is.Null);
        }

        [Test]
        public void ScrollViewport_RejectsClippedRowsAndAcceptsTheSameRowAfterScrolling()
        {
            var scroll = CreateScrollView();
            var ids = new List<string>();
            for (var i = 0; i < 16; i++)
            {
                var id = "row" + i.ToString("00");
                AddCard(id, "Name" + i.ToString("00"), i + 1); // low cost first (2026-12-10): row00 on top
                ids.Add(id);
            }
            Configure(ids);
            Canvas.ForceUpdateCanvases();
            AssertPressedCardAt("Name00", "row00");
            AssertPressedCardAt("Name15", null);
            var pointer = Pointer(PointForText("Name00"));
            Relay.OnPointerDown(pointer);
            Advance(0.41f);
            scroll.onValueChanged.Invoke(Vector2.zero);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);

            var index = _text.text.IndexOf("Name15", StringComparison.Ordinal);
            var line = LineForCharacter(index);
            _text.rectTransform.anchoredPosition = new Vector2(0, -line.topY + 5);
            AssertPressedCardAt("Name15", "row15");
        }

        [Test]
        public void DragAndWheelEvents_ReachTheExistingScrollRect()
        {
            var scroll = CreateScrollView();
            Configure(new[] { "cheap" });
            Canvas.ForceUpdateCanvases();
            var pointer = Pointer(PointForText("Alpha"));
            Relay.OnPointerDown(pointer);
            Relay.OnInitializePotentialDrag(pointer);
            Relay.OnBeginDrag(pointer);
            pointer.position += Vector2.up * 60;
            pointer.delta = Vector2.up * 60;
            Relay.OnDrag(pointer);
            Relay.OnEndDrag(pointer);
            Assert.That(scroll.content.anchoredPosition.y, Is.GreaterThan(20));
            Assert.That(HeldCard(), Is.Null);
            var before = scroll.content.anchoredPosition.y;
            pointer.scrollDelta = Vector2.down;
            Relay.OnScroll(pointer);
            Assert.That(scroll.content.anchoredPosition.y, Is.GreaterThan(before));
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator RuntimeDisable_HidesPreviewInTheSameFrame()
        {
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);
            yield return new UnityEngine.TestTools.EnterPlayMode();
            VerifyRuntimeDisable();
            yield return new UnityEngine.TestTools.ExitPlayMode();
        }

        // Keep captured delegates outside the iterator that crosses EnterPlayMode's domain reload.
        private static void VerifyRuntimeDisable()
        {
            var canvasObject = new GameObject("RuntimeDeckPreviewCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var listObject = new GameObject("RuntimeDeckList", typeof(RectTransform), typeof(Text));
            listObject.transform.SetParent(canvasObject.transform, false);
            var text = listObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var card = ScriptableObject.CreateInstance<UnitCardDefinitionAsset>();
            card.ConfigureBaseForTests("runtime", "Runtime Card", new ResourceSetData(1, 0, 0, 0));
            DeckListCardHoldPreview.Configure(text, new[] { "runtime" }, _ => card, "Empty");
            var relay = listObject.GetComponent<DeckListCardHoldPreview>();
            try
            {
                DeckCardPreviewOverlay.ShowFor(relay, "runtime", card, text.font);
                Assert.That(DeckCardPreviewOverlay.IsVisibleFor(relay), Is.True);
                relay.enabled = false;
                Assert.That(DeckCardPreviewOverlay.IsVisibleFor(relay), Is.False,
                    "Disabling the component must hide the card without a later Update or pointer-up.");
                relay.enabled = true;
                DeckCardPreviewOverlay.ShowFor(relay, "runtime", card, text.font);
                listObject.SetActive(false);
                Assert.That(DeckCardPreviewOverlay.IsVisibleFor(relay), Is.False,
                    "Disabling the list hierarchy must also hide the card in the same frame.");
            }
            finally
            {
                Object.DestroyImmediate(canvasObject);
                Object.DestroyImmediate(card);
            }
        }

        [UnityEngine.TestTools.UnityTearDown]
        public System.Collections.IEnumerator LeavePlayModeAfterLifecycleTest()
        {
            if (UnityEngine.Application.isPlaying) yield return new UnityEngine.TestTools.ExitPlayMode();
        }
        private ScrollRect CreateScrollView()
        {
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image),
                typeof(RectMask2D), typeof(ScrollRect));
            viewport.transform.SetParent(_root.transform, false);
            var rect = viewport.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(400, 120);
            _text.rectTransform.SetParent(rect, false);
            _text.rectTransform.anchorMin = _text.rectTransform.anchorMax = new Vector2(0, 1);
            _text.rectTransform.pivot = new Vector2(0, 1);
            _text.rectTransform.sizeDelta = new Vector2(400, 2000);
            _text.rectTransform.anchoredPosition = Vector2.zero;
            var scroll = viewport.GetComponent<ScrollRect>();
            scroll.viewport = rect;
            scroll.content = _text.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;
            return scroll;
        }

        [TestCase(160f)]
        [TestCase(280f)]
        [TestCase(700f)]
        public void NameCostColumns_ShowOnlyGroupedNamesAndRightAlignedCosts(float width)
        {
            _text.rectTransform.sizeDelta = new Vector2(width, 2000);
            ConfigureColumns(new[] { "cheap", "expensive", "cheap" });
            var labels = _text.GetComponentsInChildren<Text>();
            Assert.That(Array.ConvertAll(labels, t => t.text), Is.EquivalentTo(new[]
                { "", "1x Zulu", "9M", "2x Alpha", "1M" }));
            foreach (var label in labels)
            {
                if (label.name != "CardCost") continue;
                Assert.That(label.alignment, Is.EqualTo(TextAnchor.UpperRight));
                var rect = label.rectTransform;
                Assert.That(rect.anchoredPosition.x + rect.rect.width, Is.EqualTo(width).Within(.01f));
                var pointer = Pointer(ScreenPoint(label, rect.rect.center));
                Relay.OnPointerDown(pointer);
                Assert.That(HeldCard(), Is.EqualTo(label.text == "9M" ? "expensive" : "cheap"));
                Advance(.41f);
                Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.True);
                Relay.OnPointerUp(pointer);
                Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
            }
        }

        [Test]
        public void NameCostColumns_ShowRarityStripLeftOfTheCount()
        {
            typeof(CardDefinitionAsset).GetField("_rarity", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(_cards["expensive"], CardRarity.Rare);
            _text.rectTransform.sizeDelta = new Vector2(400, 2000);
            ConfigureColumns(new[] { "cheap", "expensive" });
            foreach (Transform row in _text.transform)
            {
                if (!row.gameObject.activeSelf) continue;
                var strip = row.Find("RarityStrip") as RectTransform;
                var name = row.Find("CardName").GetComponent<Text>();
                Assert.That(strip, Is.Not.Null, "User 2026-12-02: rarity strip on every deck row.");
                Assert.That(strip.GetComponent<Image>().raycastTarget, Is.False);
                Assert.That(strip.anchoredPosition.x + strip.rect.width, Is.LessThan(name.rectTransform.anchoredPosition.x),
                    "The strip sits left of the \"Nx\" count.");
                var expected = CardRarityColors.Strip(name.text.EndsWith("Zulu") ? CardRarity.Rare : CardRarity.Common);
                Assert.That(strip.GetComponent<Image>().color, Is.EqualTo(expected));
            }
        }

        [Test]
        public void NameCostColumns_CanHideCostsForTheDraftScene()
        {
            _text.rectTransform.sizeDelta = new Vector2(400, 2000);
            DeckListCardHoldPreview.Configure(_text, new[] { "cheap", "expensive" }, id => _cards[id], "Empty",
                namesAndCostsOnly: true, showCosts: false);
            Canvas.ForceUpdateCanvases();
            var costs = _text.GetComponentsInChildren<Text>().Where(t => t.name == "CardCost").ToList();
            Assert.That(costs.All(c => c.text == string.Empty), Is.True);
            var name = _text.transform.GetChild(0).Find("CardName").GetComponent<Text>();
            Assert.That(name.rectTransform.anchoredPosition.x + name.rectTransform.rect.width, Is.EqualTo(400f).Within(.5f),
                "Without a cost column the name uses the full row width.");
            Assert.That(_text.GetComponent<DeckListColumnsView>().ContentHeight, Is.GreaterThan(0f));
        }

        [Test]
        public void NameCostColumns_LobbyStarsSitImmediatelyRightOfCardName()
        {
            var levels = (Dictionary<string, int>)typeof(Project333.Runtime.Application.Accounts.AccountSessionState)
                .GetField("OwnedCardUpgradeLevels", BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            var saved = new Dictionary<string, int>(levels, StringComparer.OrdinalIgnoreCase);
            try
            {
                AddCard("long_upgraded", "Bravo Charlie Delta", 2);
                levels.Clear();
                levels["cheap"] = 2;
                levels["long_upgraded"] = 3;
                levels["expensive"] = 0;

                _text.fontSize = 32;
                _text.rectTransform.sizeDelta = new Vector2(700f, 2000f);
                DeckListCardHoldPreview.Configure(_text, new[] { "cheap", "long_upgraded", "expensive" },
                    id => _cards[id], "Empty", namesAndCostsOnly: true, showCosts: false);
                var columns = _text.GetComponent<DeckListColumnsView>();
                typeof(DeckListColumnsView)
                    .GetMethod("ShowLobbyStars", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(columns, null);
                Canvas.ForceUpdateCanvases();

                var shortRow = _text.transform.GetChild(0);      // cheap (cost 1, Lv.2)
                var longRow = _text.transform.GetChild(1);       // long_upgraded (cost 2, Lv.3)
                var unupgradedRow = _text.transform.GetChild(2); // expensive (cost 9, Lv.0)

                var shortName = shortRow.Find("CardName").GetComponent<Text>();
                var shortStar0 = shortRow.Find("Upgrade0") as RectTransform;
                var shortStar1 = shortRow.Find("Upgrade1") as RectTransform;
                var shortStar2 = shortRow.Find("Upgrade2");
                Assert.That(shortStar0, Is.Not.Null);
                Assert.That(shortStar1, Is.Not.Null);
                Assert.That(shortStar0.gameObject.activeSelf, Is.True);
                Assert.That(shortStar1.gameObject.activeSelf, Is.True);
                Assert.That(shortStar2 == null || !shortStar2.gameObject.activeSelf, Is.True);

                var shortTextRight = shortName.rectTransform.anchoredPosition.x + Mathf.Ceil(shortName.preferredWidth);
                Assert.That(shortStar0.anchoredPosition.x - shortTextRight, Is.InRange(4f, 16f),
                    "Stars must sit immediately to the right of the card name, not pinned to the far right.");
                Assert.That(shortStar1.anchoredPosition.x, Is.GreaterThan(shortStar0.anchoredPosition.x));
                Assert.That(shortStar1.anchoredPosition.x + shortStar1.sizeDelta.x, Is.LessThan(500f));

                var longName = longRow.Find("CardName").GetComponent<Text>();
                var longStar0 = longRow.Find("Upgrade0") as RectTransform;
                var longStar2 = longRow.Find("Upgrade2") as RectTransform;
                Assert.That(longStar0, Is.Not.Null);
                Assert.That(longStar2, Is.Not.Null);
                var longTextRight = longName.rectTransform.anchoredPosition.x + Mathf.Ceil(longName.preferredWidth);
                Assert.That(longStar0.anchoredPosition.x - longTextRight, Is.InRange(4f, 16f));
                Assert.That(longStar0.anchoredPosition.x, Is.GreaterThan(shortStar0.anchoredPosition.x),
                    "Longer card names push their stars further right than shorter card names.");
                Assert.That(longStar2.anchoredPosition.x + longStar2.sizeDelta.x, Is.LessThanOrEqualTo(700f));

                Assert.That(unupgradedRow.Find("Upgrade0"), Is.Null);

                // Narrow width keeps stars inside row bounds without clipping.
                _text.rectTransform.sizeDelta = new Vector2(260f, 2000f);
                columns.RefreshLayout();
                Assert.That(longStar2.anchoredPosition.x + longStar2.sizeDelta.x, Is.LessThanOrEqualTo(260f));
            }
            finally
            {
                levels.Clear();
                foreach (var entry in saved) levels[entry.Key] = entry.Value;
            }
        }

        [Test]
        public void NameCostColumns_WrappedNamesHaveEnoughHeightAndDoNotOverlapCostColumn()
        {
            AddCard("long", "Bravo Charlie Delta Echo Foxtrot Golf Hotel India Juliet Kilo Lima", 0); // cheaper than "cheap": first row
            _text.rectTransform.sizeDelta = new Vector2(230, 2000);
            ConfigureColumns(new[] { "cheap", "long" });
            var view = _text.GetComponent<DeckListColumnsView>();
            Assert.That(Relay.TryGetCardLocalBounds("long", out var bounds), Is.True);
            Assert.That(bounds.height, Is.GreaterThan(_text.fontSize * 3));
            Assert.That(Relay.TryGetCardLocalBounds("cheap", out var cheapBounds), Is.True);
            Assert.That(cheapBounds.yMax, Is.LessThan(bounds.yMin));
            var row = _text.transform.GetChild(0);
            var name = row.Find("CardName").GetComponent<Text>();
            var cost = row.Find("CardCost").GetComponent<Text>();
            Assert.That(name.rectTransform.rect.width, Is.LessThan(cost.rectTransform.anchoredPosition.x));
            Assert.That(view.ContentHeight, Is.GreaterThan(bounds.height + cheapBounds.height));
            // A width change reflows rows and preserves the cost's right edge.
            _text.rectTransform.sizeDelta = new Vector2(500, 2000);
            view.RefreshLayout();
            Assert.That(Relay.TryGetCardLocalBounds("long", out var wideBounds), Is.True);
            Assert.That(wideBounds.height, Is.LessThan(bounds.height));
            Assert.That(cost.rectTransform.anchoredPosition.x + cost.rectTransform.rect.width,
                Is.EqualTo(500).Within(.01f));
        }

        [Test]
        public void NameCostColumns_RefreshKeepsHoldAndSwitchToEmptyRemovesRows()
        {
            ConfigureColumns(new[] { "cheap" });
            Relay.TryGetCardLocalBounds("cheap", out var bounds);
            var pointer = Pointer(ScreenPoint(_text, bounds.center));
            Relay.OnPointerDown(pointer);
            Advance(.41f);
            ConfigureColumns(new[] { "cheap" });
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.True);
            ConfigureColumns(Array.Empty<string>());
            Assert.That(_text.text, Is.EqualTo("Empty"));
            Assert.That(_text.transform.childCount, Is.Zero);
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(Relay), Is.False);
            Assert.That(Relay.TryGetCardLocalBounds("cheap", out _), Is.False);
        }

        [Test]
        public void NameCostColumns_CostFormattingIncludesMixedResourcesAndFree()
        {
            _cards["cheap"].ConfigureBaseForTests("cheap", "Alpha", new ResourceSetData(0, 3, 0, 1));
            _cards["expensive"].ConfigureBaseForTests("expensive", "Zulu", default);
            ConfigureColumns(new[] { "cheap", "expensive" });
            var labels = _text.GetComponentsInChildren<Text>();
            Assert.That(Array.ConvertAll(labels, t => t.text), Does.Contain("3Q 1G"));
            Assert.That(Array.ConvertAll(labels, t => t.text), Does.Contain("Free"));
        }

        [Test]
        public void NameCostColumns_ClippedRowsCannotStartHoldAndWheelStillScrolls()
        {
            var scroll = CreateScrollView();
            var ids = new List<string>();
            for (var i = 0; i < 20; i++) { AddCard("row" + i, "Row " + i, 20 - i); ids.Add("row" + i); } // row0 costliest: last, clipped
            ConfigureColumns(ids);
            Relay.TryGetCardLocalBounds("row0", out var hidden);
            Relay.OnPointerDown(Pointer(ScreenPoint(_text, hidden.center)));
            Assert.That(HeldCard(), Is.Null);
            var pointer = Pointer(Vector2.zero);
            pointer.scrollDelta = Vector2.down;
            Relay.OnScroll(pointer);
            Assert.That(scroll.content.anchoredPosition.y, Is.GreaterThan(0));
        }

        private void ConfigureColumns(IReadOnlyList<string> ids)
        {
            DeckListCardHoldPreview.Configure(_text, ids, id => _cards[id], "Empty", namesAndCostsOnly: true);
            Canvas.ForceUpdateCanvases();
        }

        private static Vector2 ScreenPoint(Text text, Vector2 local) =>
            RectTransformUtility.WorldToScreenPoint(null, text.rectTransform.TransformPoint(local));

        private void AddCard(string id, string displayName, int cost)
        {
            var card = ScriptableObject.CreateInstance<UnitCardDefinitionAsset>();
            card.ConfigureBaseForTests(id, displayName, new ResourceSetData(cost, 0, 0, 0));
            _cards.Add(id, card);
        }

        private void Configure(IReadOnlyList<string> ids, bool summary = false)
        {
            DeckListCardHoldPreview.Configure(_text, ids, id => _cards.TryGetValue(id, out var c) ? c : null,
                "Empty", includeSummary: summary);
            PopulateText();
        }

        private void PopulateText()
        {
            Canvas.ForceUpdateCanvases();
            _text.cachedTextGenerator.Populate(_text.text, _text.GetGenerationSettings(_text.rectTransform.rect.size));
        }

        private UILineInfo LineForCharacter(int index)
        {
            var lines = _text.cachedTextGenerator.lines;
            for (var i = lines.Count - 1; i >= 0; i--)
                if (lines[i].startCharIdx <= index) return lines[i];
            throw new InvalidOperationException("No rendered line for source character.");
        }

        private Vector2 PointForText(string word)
        {
            PopulateText();
            var index = _text.text.IndexOf(word, StringComparison.Ordinal);
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            var character = _text.cachedTextGenerator.characters[index];
            var line = LineForCharacter(index);
            var local = new Vector2(character.cursorPos.x + character.charWidth * 0.5f,
                line.topY - line.height * 0.5f) / _text.pixelsPerUnit;
            return RectTransformUtility.WorldToScreenPoint(null, _text.rectTransform.TransformPoint(local));
        }

        private Vector2 LocalPointForText(string word)
        {
            Assert.That(RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _text.rectTransform, PointForText(word), null, out var local), Is.True);
            return local;
        }

        private PointerEventData Pointer(Vector2 position, int id = -1) => new PointerEventData(_events.GetComponent<EventSystem>())
        {
            position = position,
            pressPosition = position,
            pointerId = id,
            button = PointerEventData.InputButton.Left,
        };

        private void AssertPressedCardAt(string word, string expected)
        {
            var pointer = Pointer(PointForText(word));
            Relay.OnPointerDown(pointer);
            Assert.That(HeldCard(), Is.EqualTo(expected), word);
            Relay.OnPointerUp(pointer);
        }

        private string HeldCard() => (string)typeof(DeckListCardHoldPreview)
            .GetField("_heldCardId", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Relay);

        private void Advance(float elapsed)
        {
            var started = (float)typeof(DeckListCardHoldPreview)
                .GetField("_pressedAt", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Relay);
            Invoke("AdvanceHold", started + elapsed);
        }

        private void Invoke(string name, object value) => typeof(DeckListCardHoldPreview)
            .GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Relay, new[] { value });
    }
}
