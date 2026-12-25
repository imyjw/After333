using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Draft;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Tutorial;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261212-01: deck-building offer reroll — 3 per run, free, Legendary opening offer included.
    // The reroll button replaces the "스크롤해서 전체 목록 보기" hint under the current-deck panel and
    // shows "리롤 n/3"; at 0 it stays visible, grey and disabled. The server decides every reroll
    // (isolated DB checks: Server/Project333.RunAuthorityChecks/DraftRerollChecks.cs).
    public sealed class DeckBuildingRerollTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _created) if (item != null) Object.DestroyImmediate(item);
            _created.Clear();
        }

        [TestCase(0, 3, 3)]
        [TestCase(1, 3, 2)]
        [TestCase(2, 3, 1)]
        [TestCase(3, 3, 0)]
        [TestCase(5, 3, 0)]
        [TestCase(-1, 3, 3)]
        [TestCase(0, 0, 0)]
        public void RerollRules_RemainingIsLimitMinusUsed(int used, int limit, int expected)
        {
            Assert.That(DraftRerollRules.MaxRerollsPerRun, Is.EqualTo(3), "User decision: 3 rerolls per run.");
            Assert.That(DraftRerollRules.GetRemaining(used, limit), Is.EqualTo(expected));
        }

        [Test]
        public void ActualScene_ScrollHintIsReplacedByRerollButtonUnderTheDeckList()
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var presenter = Presenter(scene);
                presenter.RefreshEditableSceneUi();
                var deckPanel = Field<RectTransform>(presenter, "_deckPanelRectTransform");
                Assert.That(deckPanel.Find(DraftOverlayPresenter.DeckScrollHintName), Is.Null,
                    "The '스크롤해서 전체 목록 보기' hint is removed from the deck panel.");
                Assert.That(deckPanel.Find(DraftOverlayPresenter.RerollButtonName), Is.Null,
                    "The Editor layout never creates (or saves) the runtime reroll button.");

                var host = new FakeRerollHost();
                presenter.Bind(host);
                presenter.SetRerollState(0, 3);
                var legend = host.Add(CreateCard("legend_a", CardRarity.Legendary));
                presenter.ShowOffer(new DraftOffer(new[] { legend, legend, legend }, 1, true), new List<string>());

                Assert.That(presenter.IsRerollButtonVisible, Is.True, "The Legendary opening offer can be rerolled.");
                Assert.That(presenter.IsRerollButtonInteractable, Is.True);
                Assert.That(presenter.RerollLabelText, Is.EqualTo("리롤 3/3"));
                var button = (RectTransform)deckPanel.Find(DraftOverlayPresenter.RerollButtonName);
                Assert.That(button, Is.Not.Null, "The button lives in the current-deck panel.");
                Assert.That((button.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True, "Never saved into the scene.");
                var scroll = (RectTransform)Field<ScrollRect>(presenter, "_deckListScrollRect").transform;
                Assert.That(button.anchorMax.y, Is.LessThanOrEqualTo(scroll.anchorMin.y + 0.001f), "Below the deck list, where the hint was.");
                Assert.That(button.anchorMin.y, Is.GreaterThanOrEqualTo(0f));
                var icon = button.Find("Icon").GetComponent<Image>();
                Assert.That(icon.sprite, Is.Not.Null, "The pixel reroll icon is loaded.");
                var label = button.Find("Label").GetComponent<Text>();
                Assert.That(label.font, Is.EqualTo(NoticeTheme.Font), "NeoDunggeunmo like the rest of the scene.");
                Assert.That(((RectTransform)icon.transform).anchoredPosition.x,
                    Is.LessThan(((RectTransform)label.transform).anchoredPosition.x), "The icon sits left of '리롤'.");

                button.GetComponent<Button>().onClick.Invoke();
                Assert.That(host.RerollRequests, Is.EqualTo(1), "A click asks the host (server) for a reroll.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void OfferChange_CancelsOldPress_AndNetworkErrorPreservesRows()
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var presenter = Presenter(scene);
                var host = new FakeRerollHost();
                presenter.Bind(host);
                var a = host.Add(CreateCard("old_pick", CardRarity.Common));
                var b = host.Add(CreateCard("next_pick", CardRarity.Common));
                presenter.SetRerollState(0, 3);
                presenter.ShowOffer(new DraftOffer(new[] { a, a, a }, 2, false), new[] { a.CardId });
                Assert.That(presenter.TitleTextValue, Is.EqualTo("카드 1장을 선택해 덱을 완성하세요."));
                Assert.That(presenter.StatusTextValue, Is.EqualTo("카드를 길게 누르면 상세 정보를 확인할 수 있습니다."));
                var hold = presenter.GetComponentsInChildren<CardHoldPreview>().First();
                var pointer = new UnityEngine.EventSystems.PointerEventData(null) { eligibleForClick = true };
                hold.OnPointerDown(pointer);
                Assert.That(presenter.GetCostCurveCount(1), Is.EqualTo(1));
                var row = presenter.TutorialDeckListTextRect.Find("DeckCardRow");
                Assert.That(row.Find("Mana").GetComponent<RawImage>().texture, Is.Not.Null);
                presenter.SetRerollBusy(true);
                Assert.That(hold.GetComponent<Button>().interactable, Is.False);
                presenter.ShowOffer(new DraftOffer(new[] { b, b, b }, 2, false), new[] { a.CardId });
                presenter.SetRerollBusy(false);
                hold.OnPointerUp(pointer);
                Assert.That(pointer.eligibleForClick, Is.False);
                Assert.That(hold.SuppressClick, Is.True);
                presenter.ShowOffer(new DraftOffer(new[] { b, b, b }, 3, false), new[] { a.CardId, a.CardId });
                presenter.ShowNetworkError("offline");
                Assert.That(presenter.HasDeckError, Is.True);
                Assert.That(presenter.TutorialDeckListTextRect.Find("DeckCardRow"), Is.SameAs(row));
                Assert.That(presenter.GetCostCurveCount(1), Is.EqualTo(2));
                Assert.That(presenter.GetCostCurveCount(0), Is.Zero);
                presenter.ShowDayReset();
                Assert.That(presenter.IsRerollButtonVisible, Is.False);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void RerollButton_ShowsRemainingCount_AndGreysOutAtZero()
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var presenter = Presenter(scene);
                var host = new FakeRerollHost();
                presenter.Bind(host);
                var common = host.Add(CreateCard("common_a", CardRarity.Common));
                presenter.SetRerollState(1, 3);
                presenter.ShowOffer(new DraftOffer(new[] { common, common, common }, 2, false), new List<string> { "legend_a" });
                Assert.That(presenter.RerollLabelText, Is.EqualTo("리롤 2/3"));
                Assert.That(presenter.IsRerollButtonInteractable, Is.True);

                presenter.SetRerollBusy(true);
                Assert.That(presenter.IsRerollButtonVisible, Is.True);
                Assert.That(presenter.IsRerollButtonInteractable, Is.False, "No second request while one is being sent.");
                presenter.SetRerollBusy(false);
                Assert.That(presenter.IsRerollButtonInteractable, Is.True);

                presenter.SetRerollState(3, 3);
                Assert.That(presenter.IsRerollButtonVisible, Is.True, "At 0 the button stays visible.");
                Assert.That(presenter.IsRerollButtonInteractable, Is.False, "At 0 the button is disabled.");
                Assert.That(presenter.RerollLabelText, Is.EqualTo("리롤 0/3"));
                var deckPanel = Field<RectTransform>(presenter, "_deckPanelRectTransform");
                var button = deckPanel.Find(DraftOverlayPresenter.RerollButtonName);
                var icon = button.Find("Icon").GetComponent<Image>();
                Assert.That(icon.color.g, Is.LessThan(0.6f), "The icon is greyed out.");
                Assert.That(Mathf.Abs(icon.color.r - icon.color.g) + Mathf.Abs(icon.color.g - icon.color.b), Is.LessThan(0.01f), "Grey, not tinted.");
                button.GetComponent<Button>().onClick.Invoke();
                Assert.That(host.RerollRequests, Is.EqualTo(0), "No request once all rerolls are used.");

                presenter.SetRerollState(0, 0);
                Assert.That(presenter.RerollLabelText, Is.EqualTo("리롤 0/3"), "An older server without reroll support shows a disabled button.");
                Assert.That(presenter.IsRerollButtonInteractable, Is.False);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RerollButton_HiddenForOtherHostsLoadingErrorsAndUnknownState_AndLocalInTheTutorial()
        {
            var scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var presenter = Presenter(scene);
                var host = new FakeRerollHost();
                var common = host.Add(CreateCard("common_a", CardRarity.Common));
                var offer = new DraftOffer(new[] { common, common, common }, 2, false);

                presenter.Bind(host);
                presenter.ShowOffer(offer, new List<string>());
                Assert.That(presenter.IsRerollButtonVisible, Is.False, "No server reroll state yet.");

                presenter.SetRerollState(0, 3);
                Assert.That(presenter.IsRerollButtonVisible, Is.True);
                presenter.ShowLoading();
                Assert.That(presenter.IsRerollButtonVisible, Is.False, "Hidden on the empty loading frame.");
                presenter.ShowOffer(offer, new List<string>());
                presenter.ShowValidationMessage("오류");
                Assert.That(presenter.IsRerollButtonVisible, Is.False, "Hidden with an error message.");

                presenter.BindTutorial(host, null, () => true);
                presenter.ShowOffer(offer, new List<string>());
                Assert.That(presenter.IsRerollButtonVisible, Is.False, "A real run's reroll state never carries into the tutorial.");
                // CC-20261218-07: the tutorial shows the real button with its local practice count.
                var tutorialRerolls = 0;
                presenter.ConfigureTutorialReroll(0, 3, false, () => tutorialRerolls++);
                Assert.That(presenter.IsRerollButtonVisible, Is.True);
                Assert.That(presenter.RerollLabelText, Is.EqualTo("리롤 3/3"));
                Assert.That(presenter.IsRerollButtonInteractable, Is.False, "Only the reroll practice step accepts the press.");
                Assert.That(presenter.TutorialRerollButtonRect, Is.Not.Null);
                presenter.TutorialRerollButtonRect.GetComponent<Button>().onClick.Invoke();
                Assert.That(tutorialRerolls, Is.Zero);
                presenter.ConfigureTutorialReroll(0, 3, true, () => tutorialRerolls++);
                Assert.That(presenter.IsRerollButtonInteractable, Is.True);
                presenter.TutorialRerollButtonRect.GetComponent<Button>().onClick.Invoke();
                Assert.That(tutorialRerolls, Is.EqualTo(1));
                Assert.That(host.RerollRequests, Is.Zero, "The tutorial never asks the server to reroll.");
                presenter.ConfigureTutorialReroll(1, 3, false, () => tutorialRerolls++);
                Assert.That(presenter.RerollLabelText, Is.EqualTo("리롤 2/3"));
                presenter.TutorialRerollButtonRect.GetComponent<Button>().onClick.Invoke();
                Assert.That(tutorialRerolls, Is.EqualTo(1));

                var plainHost = new FakePlainHost(host);
                presenter.Bind(plainHost);
                presenter.SetRerollState(0, 3);
                presenter.ShowOffer(offer, new List<string>());
                Assert.That(presenter.IsRerollButtonVisible, Is.False, "Only a reroll-capable host gets the button.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void OnlyTheDeckBuildingControllerIsARerollHost()
        {
            Assert.That(typeof(IDraftOfferRerollHost).IsAssignableFrom(typeof(DraftSceneController)), Is.True);
            Assert.That(typeof(IDraftOfferRerollHost).IsAssignableFrom(typeof(TutorialSceneController)), Is.False,
                "The tutorial keeps its fixed local practice offers.");
        }

        [Test]
        public void RerollIcon_IsAPointFilteredPixelSprite()
        {
            var sprite = Resources.Load<Sprite>(DraftOverlayPresenter.RerollIconResourcePath);
            Assert.That(sprite, Is.Not.Null);
            Assert.That(sprite.texture.width, Is.EqualTo(128));
            Assert.That(sprite.texture.height, Is.EqualTo(128));
            Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), "Crisp pixel art.");
        }

        [Test]
        public void RerollErrorCodes_ShowKoreanMessages()
        {
            Assert.That(AccountErrorMessages.Describe(new AccountHttpException("raw", 409, "draft_reroll_limit_reached"), AccountErrorContext.DeckBuilding),
                Is.EqualTo("이번 런의 리롤을 모두 사용했습니다."));
            Assert.That(AccountErrorMessages.Describe(new AccountHttpException("raw", 409, "stale_draft_reroll"), AccountErrorContext.DeckBuilding),
                Is.EqualTo("덱 빌딩 상태가 바뀌었습니다. 화면을 다시 불러와주세요."));
        }

        [Test]
        public void ServerDtos_CarryRerollStateInBothCasings_AndOldServersReadAsZero()
        {
            var reroll = JsonUtility.FromJson<RerollDraftOfferResponse>(
                "{\"ActiveRun\":{\"Id\":\"run\"},\"DraftPickCardIds\":[\"a\"],\"CurrentOfferCardIds\":[\"b\",\"c\",\"d\"]," +
                "\"DraftRerollsUsed\":2,\"DraftRerollLimit\":3,\"RequestId\":\"r\",\"Replayed\":true}");
            Assert.That(reroll.ResolvedDraftRerollsUsed, Is.EqualTo(2));
            Assert.That(reroll.ResolvedDraftRerollLimit, Is.EqualTo(3));
            Assert.That(reroll.ResolvedCurrentOfferCardIds, Is.EqualTo(new[] { "b", "c", "d" }));
            Assert.That(reroll.ResolvedRequestId, Is.EqualTo("r"));
            Assert.That(reroll.ResolvedReplayed, Is.True);

            var camel = JsonUtility.FromJson<DraftStateResponse>("{\"draftRerollsUsed\":1,\"draftRerollLimit\":3}");
            Assert.That(camel.ResolvedDraftRerollsUsed, Is.EqualTo(1));
            Assert.That(camel.ResolvedDraftRerollLimit, Is.EqualTo(3));
            var select = JsonUtility.FromJson<SelectDraftCardResponse>("{\"DraftRerollsUsed\":3,\"DraftRerollLimit\":3}");
            Assert.That(select.ResolvedDraftRerollsUsed, Is.EqualTo(3));
            var old = JsonUtility.FromJson<DraftStateResponse>("{\"CurrentOfferCardIds\":[\"b\",\"c\",\"d\"]}");
            Assert.That(old.ResolvedDraftRerollLimit, Is.EqualTo(0), "An older server sends no limit.");
            Assert.That(DraftRerollRules.GetRemaining(old.ResolvedDraftRerollsUsed, old.ResolvedDraftRerollLimit), Is.EqualTo(0));

            var request = JsonUtility.ToJson(new RerollDraftOfferRequest { RunId = "run", PickIndex = 4, RerollsUsed = 1, RequestId = "id" });
            Assert.That(request, Does.Contain("\"PickIndex\":4").And.Contain("\"RerollsUsed\":1").And.Contain("\"RequestId\":\"id\""));
        }

        private static DraftOverlayPresenter Presenter(UnityEngine.SceneManagement.Scene scene) =>
            scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<DraftOverlayPresenter>(true)).Single();

        private UnitCardDefinitionAsset CreateCard(string id, CardRarity rarity)
        {
            var asset = ScriptableObject.CreateInstance<UnitCardDefinitionAsset>();
            _created.Add(asset);
            var type = typeof(CardDefinitionAsset);
            type.GetField("_cardId", Hidden).SetValue(asset, id);
            type.GetField("_displayName", Hidden).SetValue(asset, id);
            type.GetField("_rarity", Hidden).SetValue(asset, rarity);
            type.GetField("_affiliation", Hidden).SetValue(asset, CardAffiliation.Fantasy);
            type.GetField("_cost", Hidden).SetValue(asset, new ResourceSetData(1, 0, 0, 0));
            return asset;
        }

        private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Hidden).GetValue(owner);

        private class FakePlainHost : IDraftOverlayHost
        {
            private readonly FakeRerollHost _cards;

            public FakePlainHost(FakeRerollHost cards) => _cards = cards;

            public void SelectDraftCard(string cardId) { }
            public void ReturnFromDraftOverlay() { }

            public bool TryGetCardDefinitionAsset(string cardId, out CardDefinitionAsset cardAsset) =>
                _cards.TryGetCardDefinitionAsset(cardId, out cardAsset);
        }

        private sealed class FakeRerollHost : IDraftOverlayHost, IDraftOfferRerollHost
        {
            private readonly Dictionary<string, CardDefinitionAsset> _cards = new Dictionary<string, CardDefinitionAsset>();

            public int RerollRequests { get; private set; }

            public T Add<T>(T card) where T : CardDefinitionAsset
            {
                _cards[card.CardId] = card;
                return card;
            }

            public void SelectDraftCard(string cardId) { }
            public void ReturnFromDraftOverlay() { }
            public void RerollDraftOffer() => RerollRequests++;

            public bool TryGetCardDefinitionAsset(string cardId, out CardDefinitionAsset cardAsset) =>
                _cards.TryGetValue(cardId ?? string.Empty, out cardAsset);
        }
    }
}
