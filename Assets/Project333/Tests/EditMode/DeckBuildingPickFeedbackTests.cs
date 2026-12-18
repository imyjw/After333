using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261218-02: the just-picked card's row is scrolled into view and glows; Daily Dungeon deck building is named.
    public sealed class DeckBuildingPickFeedbackTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();
        private UnityEngine.SceneManagement.Scene _scene;
        private DraftOverlayPresenter _presenter;
        private FakeHost _host;
        private string[] _ids;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.OpenScene("Assets/DeckBuilding_VSlice.unity", OpenSceneMode.Additive);
            _presenter = _scene.GetRootGameObjects()
                .SelectMany(x => x.GetComponentsInChildren<DraftOverlayPresenter>(true)).Single();
            _host = new FakeHost();
            _presenter.Bind(_host);
            // Costs 1..30, so the list order is the id order.
            _ids = Enumerable.Range(1, 30).Select(i => "card_" + i.ToString("00")).ToArray();
            for (var i = 0; i < _ids.Length; i++) _host.Cards[_ids[i]] = CreateCard(_ids[i], i + 1);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.CloseScene(_scene, true);
            foreach (var item in _created) if (item != null) Object.DestroyImmediate(item);
            _created.Clear();
        }

        [Test]
        public void PickedCard_HighlightsOnlyWhenOneCardIsAddedToTheShownDeck()
        {
            _presenter.ShowLoading();
            Show(_ids[0]);
            Assert.That(_presenter.HighlightedDeckCardId, Is.Null, "Resuming a deck with one card is not a pick.");
            Show(_ids[0]);
            Assert.That(_presenter.HighlightedDeckCardId, Is.Null, "The same deck again (reroll) is not a pick.");
            Show(_ids[0], _ids[4]);
            Assert.That(_presenter.HighlightedDeckCardId, Is.EqualTo(_ids[4]));
            Show(_ids[0], _ids[4], _ids[0]);
            Assert.That(_presenter.HighlightedDeckCardId, Is.EqualTo(_ids[0]), "A further copy marks its existing row.");

            _presenter.ShowValidationMessage("error");
            Show(_ids[0], _ids[4], _ids[0], _ids[5]);
            Assert.That(_presenter.HighlightedDeckCardId, Is.Null, "Recovering from an error is not a pick.");
        }

        [Test]
        public void FirstPick_IsHighlighted_AndGlowFadesOut()
        {
            _presenter.ShowLoading();
            Show();
            Show(_ids[2]);
            Assert.That(_presenter.HighlightedDeckCardId, Is.EqualTo(_ids[2]));
            var columns = Columns;
            var background = columns.transform.Find("DeckCardRow").GetComponent<Image>();
            Assert.That(background.color.a, Is.GreaterThan(0.4f));
            columns.AdvanceHighlight(DeckListColumnsView.HighlightDurationSeconds * 0.7f);
            Assert.That(background.color.a, Is.InRange(0.01f, 0.4f));
            columns.AdvanceHighlight(DeckListColumnsView.HighlightDurationSeconds);
            Assert.That(background.color.a, Is.Zero);
            Assert.That(_presenter.HighlightedDeckCardId, Is.Null);
        }

        [Test]
        public void PickedCardOutsideTheList_ScrollsIntoView_VisibleOneDoesNotMoveTheList()
        {
            _presenter.ShowLoading();
            Show(_ids.Take(28).ToArray());
            var scroll = Scroll;
            Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height + 50f), "The list scrolls.");
            Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(0f).Within(0.5f));

            Show(_ids.Take(29).ToArray());
            _presenter.AdvanceDeckListAutoScroll(0.1f);
            _presenter.AdvanceDeckListAutoScroll(1f);
            AssertRowVisible(_ids[28]);

            var offset = scroll.content.anchoredPosition.y;
            Assert.That(offset, Is.GreaterThan(1f));
            Show(_ids.Take(29).Append(_ids[28]).ToArray());
            _presenter.AdvanceDeckListAutoScroll(1f);
            Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(offset).Within(0.5f), "An already visible row keeps the list still.");
        }

        [Test]
        public void AutoScroll_StopsWhenThePlayerMovesTheList()
        {
            _presenter.ShowLoading();
            Show(_ids.Take(28).ToArray());
            Show(_ids.Take(29).ToArray());
            _presenter.AdvanceDeckListAutoScroll(0.05f);
            Scroll.content.anchoredPosition = new Vector2(Scroll.content.anchoredPosition.x, 3f);
            _presenter.AdvanceDeckListAutoScroll(1f);
            Assert.That(Scroll.content.anchoredPosition.y, Is.EqualTo(3f).Within(0.01f));
        }

        [Test]
        public void Tutorial_DoesNotHighlightOrScroll()
        {
            _presenter.BindTutorial(_host, null, () => true, 0);
            Show();
            Show(_ids[0]);
            Assert.That(_presenter.HighlightedDeckCardId, Is.Null);
        }

        [Test]
        public void DailyDungeon_ShowsNameAndTimeLeft_RunDeckShowsNone()
        {
            Show();
            Assert.That(_presenter.IsModeBadgeVisible, Is.False, "The paid run's deck has no tag.");

            var controller = _scene.GetRootGameObjects()
                .SelectMany(x => x.GetComponentsInChildren<DraftSceneController>(true)).Single();
            var type = typeof(DraftSceneController);
            type.GetField("_draftOverlayPresenter", Hidden).SetValue(controller, _presenter);
            var now = new DateTimeOffset(2026, 12, 18, 9, 0, 0, TimeSpan.Zero);
            type.GetField("_dailyStatus", Hidden).SetValue(controller,
                new DailyDungeonStatusResponse { ServerNowUtc = now, NextResetUtc = now.AddHours(6).AddMinutes(1) });
            type.GetField("_dailyStatusReceivedAt", Hidden).SetValue(controller, Time.unscaledTime);
            type.GetMethod("RefreshDailyDeckBuildingBadge", Hidden).Invoke(controller, null);

            Assert.That(_presenter.ModeBadgeTitleText, Is.EqualTo(After333Localization.T("start.daily_dungeon")));
            Assert.That(_presenter.ModeBadgeDetailText, Does.Match("06:0[01]:[0-5][0-9]"));
            Assert.That(_presenter.ModeBadgeDetailText, Is.Not.EqualTo("daily.reset_in"));

            var badge = (RectTransform)((CanvasGroup)typeof(DraftOverlayPresenter)
                .GetField("_rootCanvasGroup", Hidden).GetValue(_presenter)).transform.Find(DraftOverlayPresenter.ModeBadgeName);
            Assert.That((badge.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True, "Never saved into the scene.");
            foreach (var text in badge.GetComponentsInChildren<Text>())
                Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(badge.sizeDelta.x), text.name + " fits the tag.");

            _presenter.SetModeBadge(null, null);
            Assert.That(_presenter.IsModeBadgeVisible, Is.False);
        }

        private DeckListColumnsView Columns => _presenter.GetComponentInChildren<DeckListColumnsView>(true);
        private ScrollRect Scroll =>
            (ScrollRect)typeof(DraftOverlayPresenter).GetField("_deckListScrollRect", Hidden).GetValue(_presenter);

        private void Show(params string[] picks)
        {
            var card = _host.Cards[_ids[0]];
            _presenter.ShowOffer(new DraftOffer(new[] { card, card, card }, picks.Length + 1, picks.Length == 0), picks);
        }

        private void AssertRowVisible(string cardId)
        {
            Assert.That(Columns.TryGetRowSpan(cardId, out var top, out var height), Is.True);
            var offset = Scroll.content.anchoredPosition.y;
            Assert.That(top, Is.GreaterThanOrEqualTo(offset - 0.5f));
            Assert.That(top + height, Is.LessThanOrEqualTo(offset + Scroll.viewport.rect.height + 0.5f));
        }

        private CardDefinitionAsset CreateCard(string id, int mana)
        {
            var asset = ScriptableObject.CreateInstance<UnitCardDefinitionAsset>();
            _created.Add(asset);
            var type = typeof(CardDefinitionAsset);
            type.GetField("_cardId", Hidden).SetValue(asset, id);
            type.GetField("_displayName", Hidden).SetValue(asset, id);
            type.GetField("_cost", Hidden).SetValue(asset, new ResourceSetData(mana, 0, 0, 0));
            return asset;
        }

        private sealed class FakeHost : IDraftOverlayHost
        {
            public readonly Dictionary<string, CardDefinitionAsset> Cards = new Dictionary<string, CardDefinitionAsset>();
            public void SelectDraftCard(string cardId) { }
            public void ReturnFromDraftOverlay() { }
            public bool TryGetCardDefinitionAsset(string cardId, out CardDefinitionAsset cardAsset) =>
                Cards.TryGetValue(cardId ?? string.Empty, out cardAsset);
        }
    }
}
