using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class ClientBuildSettingsLabelTests
    {
        private GameObject _root;
        private GlobalSettingsMenuController _controller;
        private RectTransform _panel;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("ClientBuildSettingsTest", typeof(RectTransform));
            _root.SetActive(false);
            _controller = _root.AddComponent<GlobalSettingsMenuController>();
            _controller.EnsureEditableHierarchy();
            _panel = (RectTransform)_root.transform.Find("SafeAreaRoot/ModalRoot/MainPanel");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void EnsureBuildInfoLabel_IsRuntimeOnlyAndReusesOneCurrentLabel()
        {
            Assert.That(_panel.Find("BuildInfoText"), Is.Null,
                "Edit-time hierarchy materialization must not save a build label into scenes.");
            var label = EnsureLabel();
            label.text = "stale build";
            Assert.That(EnsureLabel(), Is.SameAs(label));
            Assert.That(label.text, Is.EqualTo(Project333ClientBuildInfo.BuildDisplayText));
            Assert.That(label.raycastTarget, Is.False);
            Assert.That(label.supportRichText, Is.False);
            var labels = 0;
            foreach (var text in _panel.GetComponentsInChildren<Text>(true))
                if (text.name == "BuildInfoText") labels++;
            Assert.That(labels, Is.EqualTo(1));
        }

        [Test]
        public void BuildInfoLabel_ThreeLinesFitBelowAllFourMenuButtons()
        {
            var label = EnsureLabel();
            label.text = Project333ClientBuildInfo.FormatDisplay(new ClientBuildMetadata
            {
                ApplicationVersion = "1.0",
                BuildId = "20260913-235959-ffffffff",
                BuiltAtUtc = "2026-09-13T23:59:59.0000000+00:00"
            });

            _controller.enabled = false;
            _root.SetActive(true);
            _panel.parent.gameObject.SetActive(true);
            _panel.gameObject.SetActive(true);
            var stack = (RectTransform)_panel.Find("MainButtonStack");
            var buttons = stack.GetComponentsInChildren<Button>(true);
            // 포기·게임 항복·설정·닉네임 변경·로그아웃·계정 삭제·게임 종료 (CC-20261209-02 / CC-20261210-01).
            Assert.That(buttons.Length, Is.EqualTo(7));

            Assert.That(label.text.Split('\n').Length, Is.EqualTo(3));
            Assert.That(label.preferredHeight, Is.GreaterThan(0f));
            Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height));
            Assert.That(label.preferredWidth, Is.GreaterThan(0f));
            Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width));
            Assert.That(label.raycastTarget, Is.False);
            var labelBounds = BoundsIn(_panel, label.rectTransform);
            Assert.That(labelBounds.xMin, Is.GreaterThanOrEqualTo(_panel.rect.xMin));
            Assert.That(labelBounds.xMax, Is.LessThanOrEqualTo(_panel.rect.xMax));
            Assert.That(labelBounds.yMin, Is.GreaterThanOrEqualTo(_panel.rect.yMin));
            Assert.That(labelBounds.yMax, Is.LessThanOrEqualTo(_panel.rect.yMax));

            // Each scene's real button set (RefreshContextButtons) must leave the build label clear.
            AssertButtonsAboveLabel(stack, buttons, labelBounds, "Battle", "SurrenderButton", "SettingsButton", "QuitButton");
            AssertButtonsAboveLabel(stack, buttons, labelBounds, "Draft", "AbandonRunButton", "SettingsButton", "QuitButton");
            AssertButtonsAboveLabel(stack, buttons, labelBounds, "GameStart",
                "SettingsButton", "NicknameButton", "LogoutButton", "DeleteAccountButton", "QuitButton");
        }

        private void AssertButtonsAboveLabel(RectTransform stack, Button[] buttons, Rect labelBounds, string sceneName, params string[] visibleNames)
        {
            foreach (var button in buttons)
            {
                button.gameObject.SetActive(System.Array.IndexOf(visibleNames, button.name) >= 0);
            }

            typeof(GlobalSettingsMenuController)
                .GetMethod("FitMainButtonStackSpacing", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_controller, null);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(stack);
            foreach (var button in buttons)
            {
                if (!button.gameObject.activeSelf) continue;
                var buttonBounds = BoundsIn(_panel, (RectTransform)button.transform);
                Assert.That(labelBounds.yMax, Is.LessThan(buttonBounds.yMin),
                    "Build identity must sit below " + button.name + " with the " + sceneName + " menu buttons visible.");
                Assert.That(buttonBounds.height, Is.GreaterThanOrEqualTo(60f), button.name + " stays easy to tap.");
            }
        }

        private Text EnsureLabel()
        {
            typeof(GlobalSettingsMenuController)
                .GetMethod("EnsureBuildInfoLabel", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_controller, null);
            return _panel.Find("BuildInfoText").GetComponent<Text>();
        }

        private static Rect BoundsIn(RectTransform parent, RectTransform child)
        {
            var corners = new Vector3[4];
            child.GetWorldCorners(corners);
            var bottomLeft = parent.InverseTransformPoint(corners[0]);
            var topRight = parent.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
        }

        [Test]
        public void MainPanel_UsesNoticeThemeDialogStyleForPanelAndButtons()
        {
            var panelImage = _panel.GetComponent<Image>();
            Assert.That(panelImage.color, Is.EqualTo(NoticeTheme.PanelColor));
            Assert.That(panelImage.GetComponent<Outline>()?.enabled, Is.True);

            var title = _panel.Find("TitleText").GetComponent<Text>();
            Assert.That(title.fontSize, Is.EqualTo(36));
            Assert.That(title.color, Is.EqualTo(new Color(.96f, .97f, .99f, 1)));

            foreach (var buttonName in new[] { "CloseButton", "MainButtonStack/SurrenderButton", "MainButtonStack/SettingsButton", "MainButtonStack/LogoutButton", "MainButtonStack/QuitButton" })
            {
                var button = _panel.Find(buttonName).GetComponent<Button>();
                var image = button.GetComponent<Image>();
                Assert.That(image.color, Is.EqualTo(NoticeTheme.PanelColor), buttonName);
                Assert.That(image.GetComponent<Outline>()?.enabled, Is.True, buttonName);
                var label = button.GetComponentInChildren<Text>(true);
                Assert.That(label.color, Is.EqualTo(new Color(.96f, .97f, .99f, 1)), buttonName);
            }

            var abandonButton = _panel.Find("MainButtonStack/AbandonRunButton").GetComponent<Button>();
            Assert.That(abandonButton.transform.GetSiblingIndex(), Is.EqualTo(0));
            Assert.That(abandonButton.GetComponent<Image>().color, Is.EqualTo(new Color(0.65f, 0.055f, 0.045f, 1f)));
            Assert.That(abandonButton.GetComponentInChildren<Text>(true).text, Is.EqualTo("포기"));
        }
    }
}
