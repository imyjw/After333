using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    // CC-20261218-07: the Bonus Dungeon is explained by a small info button on the deck screen, not by the tutorial.
    public sealed class BonusDungeonInfoButtonTests
    {
        private const BindingFlags HiddenInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _canvasRoot;
        private DraftSceneController _controller;
        private Button _bonusButton;
        private int _bonusClicks;

        [SetUp]
        public void SetUp()
        {
            TutorialRuntimeIsolation.CancelEntry();
            DailyDungeonSessionState.Exit();
            _canvasRoot = new GameObject("DeckScreenCanvas", typeof(RectTransform), typeof(Canvas));
            _canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var controllerObject = new GameObject("DraftSceneController", typeof(RectTransform));
            controllerObject.SetActive(false); // No Awake/account lifecycle in EditMode.
            controllerObject.transform.SetParent(_canvasRoot.transform, false);
            _controller = controllerObject.AddComponent<DraftSceneController>();
            var buttonObject = new GameObject("StartBattleButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(_canvasRoot.transform, false);
            var rect = (RectTransform)buttonObject.transform;
            rect.sizeDelta = new Vector2(600f, 120f);
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(rect, false);
            _bonusButton = buttonObject.GetComponent<Button>();
            _bonusButton.onClick.AddListener(() => _bonusClicks++);
            typeof(DraftSceneController).GetField("_startPveBattleButton", HiddenInstance).SetValue(_controller, _bonusButton);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvasRoot);
            TutorialRuntimeIsolation.CancelEntry();
            DailyDungeonSessionState.Exit();
        }

        private void Refresh() =>
            typeof(DraftSceneController).GetMethod("RefreshBonusDungeonInfoButton", HiddenInstance).Invoke(_controller, null);

        [Test]
        public void InfoButtonSitsInsideTheBonusDungeonButtonAndOpensTheShortExplanationWithoutStartingIt()
        {
            Refresh();
            Assert.That(_controller.IsBonusDungeonInfoVisible, Is.True);
            var info = _controller.BonusDungeonInfoButton;
            Assert.That(info.transform.parent, Is.SameAs(_bonusButton.transform));
            Assert.That(info.transform.GetSiblingIndex(), Is.EqualTo(_bonusButton.transform.childCount - 1),
                "The original label stays the button's first Text.");
            Assert.That(_bonusButton.GetComponentInChildren<Text>(true).name, Is.EqualTo("Label"));
            var rect = (RectTransform)info.transform;
            Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(1f, .5f)));
            Assert.That(rect.anchoredPosition.x, Is.LessThan(0f), "Inside the right end of the Bonus Dungeon button.");
            Assert.That(info.GetComponentInChildren<Text>().text, Is.EqualTo("i"));

            // A tap on the icon's label bubbles to the icon's own Button, never to the Bonus Dungeon entry.
            var data = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.ExecuteHierarchy(info.GetComponentInChildren<Text>().gameObject, data, ExecuteEvents.pointerClickHandler);
            Assert.That(_bonusClicks, Is.Zero);
            Assert.That(_controller.IsBonusDungeonInfoOpen, Is.True);

            var popup = _canvasRoot.transform.Find(DraftSceneController.BonusDungeonInfoPopupName);
            Assert.That(popup, Is.Not.Null);
            var texts = popup.GetComponentsInChildren<Text>(true).Select(t => t.text).ToArray();
            Assert.That(After333Localization.T("draft.bonus_info_title"), Is.Not.EqualTo("draft.bonus_info_title"));
            Assert.That(After333Localization.T("draft.bonus_info_body"), Is.Not.EqualTo("draft.bonus_info_body"));
            Assert.That(texts, Does.Contain(After333Localization.T("draft.bonus_info_title")));
            Assert.That(texts, Does.Contain(After333Localization.T("draft.bonus_info_body")));

            // Tapping the panel keeps it open; the close button (or the shade) closes it.
            ExecuteEvents.ExecuteHierarchy(popup.Find("Panel").gameObject, data, ExecuteEvents.pointerClickHandler);
            Assert.That(_controller.IsBonusDungeonInfoOpen, Is.True);
            popup.Find("Panel/CloseButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.IsBonusDungeonInfoOpen, Is.False);
            Assert.That(_canvasRoot.transform.Find(DraftSceneController.BonusDungeonInfoPopupName), Is.Null);
            info.onClick.Invoke();
            _canvasRoot.transform.Find(DraftSceneController.BonusDungeonInfoPopupName + "/Shade").GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.IsBonusDungeonInfoOpen, Is.False);
            Assert.That(_bonusClicks, Is.Zero);

            Refresh(); Refresh();
            Assert.That(_bonusButton.GetComponentsInChildren<Button>(true).Count(b => b.name == DraftSceneController.BonusDungeonInfoButtonName), Is.EqualTo(1));
        }

        [Test]
        public void InfoButtonIsHiddenInTheTutorialAndTheDailyDungeonMode()
        {
            Refresh();
            _controller.OpenBonusDungeonInfo();
            Assert.That(_controller.IsBonusDungeonInfoOpen, Is.True);

            TutorialRuntimeIsolation.RequestEntry();
            Refresh();
            Assert.That(_controller.IsBonusDungeonInfoVisible, Is.False);
            Assert.That(_controller.IsBonusDungeonInfoOpen, Is.False);
            TutorialRuntimeIsolation.CancelEntry();
            Refresh();
            Assert.That(_controller.IsBonusDungeonInfoVisible, Is.True);

            DailyDungeonSessionState.Enter("bonus-info-fixture");
            Refresh();
            Assert.That(_controller.IsBonusDungeonInfoVisible, Is.False, "The same button builds the daily deck there.");
            DailyDungeonSessionState.Exit();
            Refresh();
            Assert.That(_controller.IsBonusDungeonInfoVisible, Is.True);
        }
    }
}
