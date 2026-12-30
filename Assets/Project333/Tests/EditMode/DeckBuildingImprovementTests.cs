using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Settings;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261210-04: deck-building screen — Korean text and errors, loading state, footer removal,
    // upgrade stars, composition summary, NeoDunggeunmo everywhere, abandon during deck building,
    // and the shared scene loading cover.
    public sealed class DeckBuildingImprovementTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();
        private readonly Dictionary<FieldInfo, object> _savedSession = new Dictionary<FieldInfo, object>();

        [SetUp]
        public void SetUp()
        {
            foreach (var field in typeof(AccountSessionState).GetFields(HiddenStatic)
                         .Where(f => f.Name.EndsWith(">k__BackingField", StringComparison.Ordinal)))
                _savedSession[field] = field.GetValue(null);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _created) if (item != null) Object.DestroyImmediate(item);
            _created.Clear();
            foreach (var item in _savedSession) item.Key.SetValue(null, item.Value);
            _savedSession.Clear();
        }

        [Test]
        public void ActualScene_RemovesFooterAndRule_AndUsesNeoDunggeunmoForEveryText()
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var presenter = Presenter(scene);
                presenter.RefreshEditableSceneUi();
                var root = (RectTransform)Field<CanvasGroup>(presenter, "_rootCanvasGroup").transform;
                Assert.That(root.Find("BottomRule"), Is.Null, "BottomRule is removed.");
                Assert.That(root.Find("DeckBuildingFooter"), Is.Null, "The footer is removed; its guide is the header line.");
                Assert.That(root.Find("DeckBuildingHeader"), Is.Not.Null);
                Assert.That(NoticeTheme.Font, Is.Not.Null);
                var texts = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Text>(true)).ToArray();
                Assert.That(texts, Is.Not.Empty);
                Assert.That(texts.Where(x => x.font != NoticeTheme.Font).Select(x => x.name), Is.Empty,
                    "Every text in the deck-building scene uses NeoDunggeunmo.");
                var scroll = (RectTransform)Field<ScrollRect>(presenter, "_deckListScrollRect").transform;
                Assert.That(scroll.anchorMax.y, Is.EqualTo(0.695f).Within(0.001f), "The list makes room for the summary.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void ActualScene_LoadingThenOffer_ShowsKoreanHeaderAndDeckTitle()
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var presenter = Presenter(scene);
                var host = new FakeHost();
                presenter.Bind(host);
                presenter.ShowLoading();
                Assert.That(presenter.IsShowingLoading, Is.True);
                Assert.That(presenter.TitleTextValue, Is.Empty, "No loading text (user 2026-12-10).");
                Assert.That(presenter.StatusTextValue, Is.Empty);
                Assert.That(Field<Text>(presenter, "_deckPanelTitleText").text, Is.EqualTo(DraftOverlayPresenter.DeckTitlePrefix), "No 0/33 flash while resuming.");
                Assert.That(Field<CanvasGroup>(presenter, "_rootCanvasGroup").alpha, Is.EqualTo(1f), "The empty frame still hides the development panel.");
                Assert.That(Buttons(presenter).All(x => !x.gameObject.activeSelf), Is.True, "No cards while loading.");

                var legend = host.Add(CreateCard<UnitCardDefinitionAsset>("legend_a", CardRarity.Legendary, CardAffiliation.Fantasy, 5));
                presenter.ShowOffer(new DraftOffer(new[] { legend, legend, legend }, 1, true), new List<string>());
                Assert.That(presenter.IsShowingLoading, Is.False);
                Assert.That(presenter.TitleTextValue, Is.EqualTo(DraftOverlayPresenter.LegendaryOfferTitle));
                Assert.That(presenter.StatusTextValue, Is.EqualTo(DraftOverlayPresenter.GuideText), "The footer guide now sits under the title.");
                Assert.That(Field<Text>(presenter, "_deckPanelTitleText").text, Is.EqualTo("현재 덱 (0/33)"));

                var common = host.Add(CreateCard<UnitCardDefinitionAsset>("common_a", CardRarity.Common, CardAffiliation.Murim, 1));
                presenter.ShowOffer(new DraftOffer(new[] { common, common, common }, 2, false), new List<string> { "legend_a" });
                Assert.That(presenter.TitleTextValue, Is.EqualTo(DraftOverlayPresenter.OfferTitle));
                Assert.That(Field<Text>(presenter, "_deckPanelTitleText").text, Is.EqualTo("현재 덱 (1/33)"));

                presenter.ShowValidationMessage(AccountErrorMessages.Describe(
                    new AccountHttpException("raw", 409, "stale_draft_pick_index"), AccountErrorContext.DeckBuilding));
                Assert.That(presenter.TitleTextValue, Is.EqualTo(DraftOverlayPresenter.ErrorTitle));
                Assert.That(presenter.StatusTextValue, Is.EqualTo("덱 빌딩 상태가 바뀌었습니다. 화면을 다시 불러와주세요."));
                Assert.That(AccountErrorMessages.Describe(new InvalidOperationException("Server draft pick failed"), AccountErrorContext.DeckBuilding),
                    Is.EqualTo("덱 빌딩 정보를 처리하지 못했습니다. 잠시 후 다시 시도해주세요."), "Raw exception text is never shown.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        public void OfferedCards_ShowUpgradeLevelAsStarsBelowTheCard(int level, int expectedStars)
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var presenter = Presenter(scene);
                var host = new FakeHost();
                presenter.BindTutorial(host, null, () => true, level);
                var unit = host.Add(CreateCard<UnitCardDefinitionAsset>("unit_a", CardRarity.Common, CardAffiliation.Fantasy, 2));
                var spell = host.Add(CreateCard<ScriptedSpellCardDefinitionAsset>("plain_spell", CardRarity.Common, CardAffiliation.Fantasy, 1));
                presenter.ShowOffer(new DraftOffer(new CardDefinitionAsset[] { unit, unit, spell }, 2, false), new List<string>());

                Assert.That(presenter.GetShownUpgradeStars(0), Is.EqualTo(expectedStars));
                Assert.That(presenter.GetShownUpgradeStars(1), Is.EqualTo(expectedStars));
                Assert.That(presenter.GetShownUpgradeStars(2), Is.EqualTo(0), "Cards that cannot be upgraded show no stars.");
                var button = Buttons(presenter).First();
                var stars = (RectTransform)button.transform.Find(DraftOverlayPresenter.UpgradeStarsName);
                Assert.That(stars, Is.Not.Null);
                Assert.That(stars.anchorMin, Is.EqualTo(new Vector2(0.5f, 0f)), "Centered under the card image.");
                Assert.That(stars.anchoredPosition.y, Is.LessThan(0f), "Below the card, in the old footer band.");
                Assert.That((stars.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True, "Never saved into the scene.");
                if (expectedStars > 1)
                {
                    var shown = Enumerable.Range(0, stars.childCount).Select(i => (RectTransform)stars.GetChild(i))
                        .Where(x => x.gameObject.activeSelf).ToArray();
                    Assert.That(shown.Average(x => x.anchoredPosition.x), Is.EqualTo(0f).Within(0.01f), "Stars stay centered.");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void DeckPanel_ShowsTypeCivilizationAndCostCurveSummary()
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var presenter = Presenter(scene);
                var host = new FakeHost();
                presenter.Bind(host);
                host.Add(CreateCard<UnitCardDefinitionAsset>("u1", CardRarity.Common, CardAffiliation.Fantasy, 2));
                host.Add(CreateCard<UnitCardDefinitionAsset>("u2", CardRarity.Common, CardAffiliation.Murim, 9));
                host.Add(CreateCard<BuildingCardDefinitionAsset>("b1", CardRarity.Rare, CardAffiliation.ScienceCivilization, 2));
                var offer = host.Add(CreateCard<ScriptedSpellCardDefinitionAsset>("s1", CardRarity.Common, CardAffiliation.Neutral, 0));
                presenter.ShowOffer(new DraftOffer(new[] { offer, offer, offer }, 5, false), new List<string> { "u1", "u1", "u2", "b1" });

                var background = presenter.GetComponentsInChildren<Image>(true).Single(x => x.name == "Library");
                Assert.That(background.material.shader.name, Is.EqualTo("Project333/UI/DeckCandlelight"));
                Assert.That(UnityEditor.ShaderUtil.ShaderHasError(background.material.shader), Is.False);
                Assert.That(background.raycastTarget, Is.False);
                var row = presenter.GetComponentsInChildren<Text>(true).Single(x => x.name == "TypeCounts");
                Assert.That(row.enabled, Is.False);
                var counts = new[] { "3", "1", "0" };
                for (int i = 0; i < counts.Length; i++)
                {
                    Assert.That(row.transform.Find("Type" + i).GetComponent<Image>().sprite, Is.Not.Null);
                    Assert.That(row.transform.Find("Part" + i).GetComponent<Text>().text, Is.EqualTo(counts[i]));
                }
                Assert.That(presenter.DeckSummaryTypeText, Is.EqualTo("유닛 3 · 건물 1 · 마법 0"));
                Assert.That(presenter.DeckSummaryCivilizationText, Is.EqualTo("판타지 2 · 무림 1 · 과학 1 · 중립 0"));
                Assert.That(presenter.GetCostCurveCount(2), Is.EqualTo(3));
                Assert.That(presenter.GetCostCurveCount(7), Is.EqualTo(1), "7 or more shares the last column.");
                Assert.That(presenter.GetCostCurveCount(0), Is.EqualTo(0));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void ActualScene_SettingsOffersAbandonDuringDeckBuilding()
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var menu = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<GlobalSettingsMenuController>(true)).Single();
                menu.EnsureEditableHierarchy();
                typeof(GlobalSettingsMenuController).GetField("_sceneName", Hidden).SetValue(menu, "DeckBuilding_VSlice");
                SetSession("SessionToken", "deck-session");
                SetSession("AccountId", "deck-account");
                SetSession("ActiveRunId", "run-deck");
                SetSession("ActiveRunStatus", "drafting");
                typeof(GlobalSettingsMenuController).GetMethod("RefreshContextButtons", Hidden).Invoke(menu, null);
                var abandon = (Button)typeof(GlobalSettingsMenuController).GetField("_abandonRunButton", Hidden).GetValue(menu);
                Assert.That(abandon, Is.Not.Null);
                Assert.That(abandon.gameObject.activeSelf, Is.True, "포기 is available while building the deck.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(1920, 1080)]
        [TestCase(1440, 1080)]
        [TestCase(2340, 1080)]
        public void BottomCandles_SitBottomLeftAndFlushLeftOfDeckPanelBelowOption2_WithoutOverlappingStars(int width, int height)
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var presenter = Presenter(scene);
                var host = new FakeHost();
                presenter.BindTutorial(host, null, () => true, 3);

                var canvas = Field<Canvas>(presenter, "_targetCanvas");
                if (canvas != null && canvas.TryGetComponent<CanvasScaler>(out var scaler)) scaler.enabled = false;
                var canvasRect = (RectTransform)canvas.transform;
                canvasRect.sizeDelta = new Vector2(width, height);
                var rootRect = (RectTransform)Field<CanvasGroup>(presenter, "_rootCanvasGroup").transform;
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
                Canvas.ForceUpdateCanvases();

                var unit = host.Add(CreateCard<UnitCardDefinitionAsset>("candle_test_unit", CardRarity.Rare, CardAffiliation.Fantasy, 3));
                presenter.ShowOffer(new DraftOffer(new CardDefinitionAsset[] { unit, unit, unit }, 2, false), new List<string>());
                typeof(DraftOverlayPresenter).GetMethod("RefreshResponsiveOptionLayout", Hidden).Invoke(presenter, new object[] { true });
                Canvas.ForceUpdateCanvases();

                var library = rootRect.Find("Library")?.GetComponent<Image>();
                var leftCandle = rootRect.Find(DraftOverlayPresenter.BottomCandlesLeftName)?.GetComponent<Image>();
                var rightCandle = rootRect.Find(DraftOverlayPresenter.BottomCandlesRightName)?.GetComponent<Image>();
                Assert.IsNotNull(library);
                Assert.IsNotNull(leftCandle);
                Assert.IsNotNull(rightCandle);
                Assert.That(leftCandle.sprite.name, Is.EqualTo("DeckBottomCandles"));
                Assert.That(rightCandle.sprite.name, Is.EqualTo("DeckBottomCandles"));
                Assert.That(leftCandle.raycastTarget, Is.False);
                Assert.That(rightCandle.raycastTarget, Is.False);
                Assert.That((leftCandle.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True);
                Assert.That((rightCandle.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True);
                Assert.That(leftCandle.material.shader.name, Is.EqualTo("Project333/UI/DeckCandlelight"));
                Assert.That(rightCandle.material.shader.name, Is.EqualTo("Project333/UI/DeckCandlelight"));
                Assert.That(leftCandle.material.IsKeywordEnabled("DECK_BOTTOM_CANDLE"), Is.True);
                Assert.That(rightCandle.material.IsKeywordEnabled("DECK_BOTTOM_CANDLE"), Is.True);
                Assert.That(UnityEditor.ShaderUtil.ShaderHasError(leftCandle.material.shader), Is.False);
                Assert.That(library.transform.GetSiblingIndex(), Is.EqualTo(0));
                Assert.That(leftCandle.transform.GetSiblingIndex(), Is.EqualTo(1));
                Assert.That(rightCandle.transform.GetSiblingIndex(), Is.EqualTo(2));

                var deckPanel = Field<RectTransform>(presenter, "_deckPanelRectTransform");
                var buttons = Buttons(presenter).ToArray();
                var opt0Rect = (RectTransform)buttons[0].transform;
                var opt2Rect = (RectTransform)buttons[2].transform;
                var opt0Stars = (RectTransform)opt0Rect.Find(DraftOverlayPresenter.UpgradeStarsName);
                var opt2Stars = (RectTransform)opt2Rect.Find(DraftOverlayPresenter.UpgradeStarsName);

                var opt0Bounds = BoundsInRoot(rootRect, opt0Rect);
                var opt2Bounds = BoundsInRoot(rootRect, opt2Rect);
                var opt0StarsBounds = BoundsInRoot(rootRect, opt0Stars);
                var opt2StarsBounds = BoundsInRoot(rootRect, opt2Stars);
                var deckBounds = BoundsInRoot(rootRect, deckPanel);

                // Solid candle+saucer bounds inside the 176x163 sprite (x=22..150, yBottom=28..139).
                var leftSolid = SolidCandleBoundsInRoot(rootRect, leftCandle.rectTransform, mirrored: false);
                var rightSolid = SolidCandleBoundsInRoot(rootRect, rightCandle.rectTransform, mirrored: true);

                // Left candle set sits at bottom-left, below DraftOption_0, with clear gap before Opt0's 3 stars.
                Assert.That(leftSolid.xMin, Is.GreaterThanOrEqualTo(0f).And.LessThanOrEqualTo(20f), $"{width}x{height} left margin");
                Assert.That(leftSolid.yMin, Is.GreaterThanOrEqualTo(0f).And.LessThanOrEqualTo(20f), $"{width}x{height} bottom margin");
                Assert.That(leftSolid.yMax, Is.LessThan(opt0Bounds.yMin), $"{width}x{height} below Opt0");
                Assert.That(leftSolid.xMax, Is.LessThan(opt0StarsBounds.xMin), $"{width}x{height} clear of Opt0 3-stars");

                // Right candle set sits below DraftOption_2, flush against DeckPanel's left edge, and clear of Opt2's 3 stars.
                Assert.That(rightSolid.yMax, Is.LessThan(opt2Bounds.yMin), $"{width}x{height} below Opt2");
                Assert.That(rightSolid.xMin, Is.LessThan(opt2Bounds.xMax), $"{width}x{height} aligned under Opt2");
                Assert.That(rightSolid.xMax, Is.EqualTo(deckBounds.xMin).Within(1.5f), $"{width}x{height} flush left of DeckPanel");
                Assert.That(rightSolid.xMin, Is.GreaterThan(opt2StarsBounds.xMax), $"{width}x{height} clear of Opt2 3-stars");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Rect BoundsInRoot(RectTransform root, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var minX = float.MaxValue;
            var minY = float.MaxValue;
            var maxX = float.MinValue;
            var maxY = float.MinValue;
            var rootRect = root.rect;
            for (var i = 0; i < 4; i++)
            {
                var local = root.InverseTransformPoint(corners[i]);
                var x = local.x - rootRect.xMin;
                var y = local.y - rootRect.yMin;
                if (x < minX) minX = x;
                if (y < minY) minY = y;
                if (x > maxX) maxX = x;
                if (y > maxY) maxY = y;
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static Rect SolidCandleBoundsInRoot(RectTransform root, RectTransform candleRect, bool mirrored)
        {
            var full = BoundsInRoot(root, candleRect);
            const float leftFrac = 22f / 176f;
            const float rightFrac = 150f / 176f;
            const float bottomFrac = 28f / 163f;
            const float topFrac = 139f / 163f;
            var x0 = mirrored ? full.xMax - full.width * rightFrac : full.xMin + full.width * leftFrac;
            var x1 = mirrored ? full.xMax - full.width * leftFrac : full.xMin + full.width * rightFrac;
            var y0 = full.yMin + full.height * bottomFrac;
            var y1 = full.yMin + full.height * topFrac;
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }


        private static DraftOverlayPresenter Presenter(UnityEngine.SceneManagement.Scene scene) =>
            scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<DraftOverlayPresenter>(true)).Single();

        private static IEnumerable<Button> Buttons(DraftOverlayPresenter presenter)
        {
            var bindings = (Array)typeof(DraftOverlayPresenter).GetField("_optionBindings", Hidden).GetValue(presenter);
            foreach (var binding in bindings)
                yield return (Button)binding.GetType().GetField("_button", Hidden).GetValue(binding);
        }

        private T CreateCard<T>(string id, CardRarity rarity, CardAffiliation affiliation, int mana) where T : CardDefinitionAsset
        {
            var asset = Track(ScriptableObject.CreateInstance<T>());
            var type = typeof(CardDefinitionAsset);
            type.GetField("_cardId", Hidden).SetValue(asset, id);
            type.GetField("_displayName", Hidden).SetValue(asset, id);
            type.GetField("_rarity", Hidden).SetValue(asset, rarity);
            type.GetField("_affiliation", Hidden).SetValue(asset, affiliation);
            type.GetField("_cost", Hidden).SetValue(asset, new ResourceSetData(mana, 0, 0, 0));
            return asset;
        }

        private void SetSession(string property, object value)
        {
            var field = typeof(AccountSessionState).GetField("<" + property + ">k__BackingField", HiddenStatic);
            Assert.IsNotNull(field, property);
            field.SetValue(null, value);
        }

        private T Track<T>(T item) where T : Object
        {
            _created.Add(item);
            return item;
        }

        private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Hidden).GetValue(owner);

        private sealed class FakeHost : IDraftOverlayHost
        {
            private readonly Dictionary<string, CardDefinitionAsset> _cards = new Dictionary<string, CardDefinitionAsset>();

            public T Add<T>(T card) where T : CardDefinitionAsset
            {
                _cards[card.CardId] = card;
                return card;
            }

            public void SelectDraftCard(string cardId) { }
            public void ReturnFromDraftOverlay() { }

            public bool TryGetCardDefinitionAsset(string cardId, out CardDefinitionAsset cardAsset) =>
                _cards.TryGetValue(cardId ?? string.Empty, out cardAsset);
        }
    }
}
