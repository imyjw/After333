using System.Reflection;
using System.Collections;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NUnit.Framework;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class SettingsGearPlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator GearOpensAfterRepeatedSetupAndDeferredDestruction()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var root = new GameObject("Settings", typeof(RectTransform));
            var menu = root.AddComponent<GlobalSettingsMenuController>();
            var modal = root.transform.Find("SafeAreaRoot/ModalRoot");
            var account = typeof(GlobalSettingsMenuController).GetField("_accountButton",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var original = (Button)account.GetValue(menu);
            // Awake creates the controls. Scene setup may request the same hierarchy again.
            menu.EnsureEditableHierarchy();
            yield return PlayerLoopFrames.Next(2);
            var gear = (Button)typeof(GlobalSettingsMenuController).GetField("_gearButton",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(menu);
            gear.onClick.Invoke();
            Assert.That(modal.gameObject.activeSelf, Is.True);
            Assert.That(original != null, Is.True);
            Assert.That(account.GetValue(menu), Is.SameAs(original));
            modal.Find("MainPanel/MainButtonStack/SettingsButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(modal.Find("AudioPanel").gameObject.activeSelf, Is.True);
            menu.CloseMenu();
            gear.onClick.Invoke();
            Assert.That(modal.Find("MainPanel").gameObject.activeSelf, Is.True);
            yield return new ExitPlayMode();
        }
    }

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
            Assert.That(buttons.Length, Is.EqualTo(9));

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
                "SettingsButton", "AccountManagementButton", "QuitButton");
            AssertButtonsAboveLabel(stack, buttons, labelBounds, "Account",
                "NicknameButton", "LogoutButton", "DeleteAccountButton", "AccountBack");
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
            labelBounds = BoundsIn(_panel, EnsureLabel().rectTransform);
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
            Assert.That(panelImage.sprite, Is.SameAs(SettingsGrimoireTheme.WoodFrame));
            Assert.That(panelImage.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(panelImage.color, Is.EqualTo(Color.white));
            Assert.That(_panel.Find("ParchmentPage")?.GetComponent<Image>()?.sprite, Is.SameAs(SettingsGrimoireTheme.ParchmentPage));
            Assert.That(_panel.Find("HeaderPlaque")?.GetComponent<Image>()?.sprite, Is.SameAs(SettingsGrimoireTheme.HeaderPlaque));
            Assert.That(_panel.Find("HeaderCrest")?.GetComponent<Image>()?.sprite, Is.SameAs(SettingsGrimoireTheme.HeaderCrest));

            var title = _panel.Find("TitleText").GetComponent<Text>();
            Assert.That(title.fontSize, Is.EqualTo(36));
            Assert.That(title.color, Is.EqualTo(SettingsGrimoireTheme.InkDark));

            var expectedButtons = new[]
            {
                ("CloseButton", SettingsGrimoireTheme.CloseButtonSprite, SettingsGrimoireTheme.IvoryText),
                ("MainButtonStack/SurrenderButton", SettingsGrimoireTheme.ButtonCrimson, SettingsGrimoireTheme.IvoryText),
                ("MainButtonStack/SettingsButton", SettingsGrimoireTheme.ButtonEmerald, SettingsGrimoireTheme.IvoryText),
                ("MainButtonStack/LogoutButton", SettingsGrimoireTheme.ButtonParchment, SettingsGrimoireTheme.InkDark),
                ("MainButtonStack/QuitButton", SettingsGrimoireTheme.ButtonParchment, SettingsGrimoireTheme.InkDark),
            };
            foreach (var (buttonName, expectedSprite, expectedLabelColor) in expectedButtons)
            {
                var button = _panel.Find(buttonName).GetComponent<Button>();
                var image = button.GetComponent<Image>();
                Assert.That(image.sprite, Is.SameAs(expectedSprite), buttonName);
                Assert.That(image.color, Is.EqualTo(Color.white), buttonName);
                var label = button.GetComponentInChildren<Text>(true);
                Assert.That(label.color, Is.EqualTo(expectedLabelColor), buttonName);
            }

            var abandonButton = _panel.Find("MainButtonStack/AbandonRunButton").GetComponent<Button>();
            Assert.That(abandonButton.transform.GetSiblingIndex(), Is.EqualTo(0));
            Assert.That(abandonButton.GetComponent<Image>().sprite, Is.SameAs(SettingsGrimoireTheme.ButtonCrimson));
            Assert.That(abandonButton.GetComponentInChildren<Text>(true).text, Is.EqualTo("런 포기"));
        }

        [Test]
        public void AudioPanel_UsesGothicParchmentHeader_PlainBrassBarSliders_AndRowIcons()
        {
            var audioPanel = (RectTransform)_root.transform.Find("SafeAreaRoot/ModalRoot/AudioPanel");
            Assert.That(audioPanel, Is.Not.Null);
            Assert.That(audioPanel.GetComponent<Image>().sprite, Is.SameAs(SettingsGrimoireTheme.WoodFrame));
            Assert.That(audioPanel.Find("ParchmentPage")?.GetComponent<Image>()?.sprite, Is.SameAs(SettingsGrimoireTheme.ParchmentPage));
            Assert.That(audioPanel.Find("HeaderPlaque")?.GetComponent<Image>()?.sprite, Is.SameAs(SettingsGrimoireTheme.HeaderPlaque));
            Assert.That(audioPanel.Find("SectionDivider")?.GetComponent<Image>()?.sprite, Is.SameAs(SettingsGrimoireTheme.ParchmentDivider));

            var generalTab = audioPanel.Find("GeneralTab").GetComponent<Button>();
            var logTab = audioPanel.Find("LogTab").GetComponent<Button>();
            Assert.That(generalTab.GetComponent<Image>().sprite, Is.SameAs(SettingsGrimoireTheme.TabActive));
            Assert.That(logTab.GetComponent<Image>().sprite, Is.SameAs(SettingsGrimoireTheme.TabInactive));

            foreach (var sliderName in new[] { "MasterVolumeSlider", "MusicVolumeSlider", "EffectsVolumeSlider" })
            {
                var slider = audioPanel.Find(sliderName).GetComponent<Slider>();
                Assert.That(slider.transform.Find("Background").GetComponent<Image>().sprite, Is.SameAs(SettingsGrimoireTheme.SliderTrack), sliderName);
                Assert.That(slider.fillRect.GetComponent<Image>().sprite, Is.SameAs(SettingsGrimoireTheme.SliderFill), sliderName);
                Assert.That(slider.handleRect.GetComponent<Image>().sprite, Is.SameAs(SettingsGrimoireTheme.SliderHandle), sliderName);
            }

            foreach (var iconName in new[]
            {
                "RowIcon_MasterVolume", "RowIcon_MusicVolume", "RowIcon_EffectsVolume",
                "RowIcon_Language", "RowIcon_Vibration", "RowIcon_FrameRate",
                "RowIcon_CombatLogWindow", "RowIcon_CombatLogFont", "RowIcon_CombatLogOpacity"
            })
            {
                var icon = audioPanel.Find(iconName)?.GetComponent<Image>();
                Assert.That(icon, Is.Not.Null, iconName);
                Assert.That(icon.sprite, Is.Not.Null, iconName);
                Assert.That(icon.raycastTarget, Is.False, iconName);
            }

            Assert.That(audioPanel.Find("BackButton").GetComponent<Image>().sprite, Is.SameAs(SettingsGrimoireTheme.ButtonCrimson));
        }
    }
}
