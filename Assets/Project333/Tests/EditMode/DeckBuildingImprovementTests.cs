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
            SceneLoadingCover.DestroyAll();
            SceneLoadingCover.AllowInEditMode = false;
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
                Assert.That(presenter.TitleTextValue, Is.EqualTo(DraftOverlayPresenter.LoadingTitle));
                Assert.That(presenter.StatusTextValue, Is.EqualTo(DraftOverlayPresenter.LoadingMessage));
                Assert.That(Field<CanvasGroup>(presenter, "_rootCanvasGroup").alpha, Is.EqualTo(1f), "The loading state covers the development panel.");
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

        [Test]
        public void LoadingCover_ShowsKoreanPixelMessage_HidesAndHasFailsafe()
        {
            SceneLoadingCover.AllowInEditMode = true;
            var owner = Track(new GameObject("CoverOwner"));
            var cover = SceneLoadingCover.Show(owner.transform, "상점 정보를 불러오는 중");
            Assert.That(cover, Is.Not.Null);
            Assert.That(SceneLoadingCover.IsVisible(owner.scene), Is.True);
            Assert.That(cover.GetComponent<Canvas>().sortingOrder, Is.EqualTo(SceneLoadingCover.SortingOrder));
            Assert.That(SceneLoadingCover.SortingOrder, Is.LessThan(30000), "The settings gear stays usable.");
            Assert.That(cover.Message, Does.StartWith("상점 정보를 불러오는 중"));
            Assert.That(cover.GetComponentInChildren<Text>().font, Is.EqualTo(NoticeTheme.Font));
            Assert.That((cover.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True);
            Assert.That(SceneLoadingCover.Show(owner.transform), Is.SameAs(cover), "One cover per scene.");

            SceneLoadingCover.Hide(owner.transform);
            Assert.That(SceneLoadingCover.IsVisible(owner.scene), Is.False);

            SceneLoadingCover.Show(owner.transform);
            typeof(SceneLoadingCover).GetField("_shownAt", Hidden).SetValue(cover, Time.unscaledTime - SceneLoadingCover.FailsafeSeconds - 1f);
            typeof(SceneLoadingCover).GetMethod("Update", Hidden).Invoke(cover, null);
            Assert.That(SceneLoadingCover.IsVisible(owner.scene), Is.False, "A forgotten cover never locks the scene.");

            SceneLoadingCover.AllowInEditMode = false;
            Assert.That(SceneLoadingCover.Show(owner.transform), Is.Null, "Edit mode does not create covers by default.");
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
