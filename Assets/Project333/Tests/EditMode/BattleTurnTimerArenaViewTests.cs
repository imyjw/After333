using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class BattleTurnTimerArenaViewTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
                _root = null;
            }
        }

        [Test]
        public void Assets_BorderShaderMaskAnd26HourglassSpritesLoadCleanly()
        {
            var shader = BattleTurnTimerArenaView.LoadBorderShader();
            Assert.That(shader, Is.Not.Null, "BattleTurnTimerBorder.shader should load from Resources.");

            var mask = BattleTurnTimerArenaView.LoadBorderMaskTexture();
            Assert.That(mask, Is.Not.Null, "TurnTimerBorderMask.png should load from Resources.");
            Assert.That(mask.width, Is.EqualTo(960));
            Assert.That(mask.height, Is.EqualTo(540));

            var frames = BattleTurnTimerArenaView.LoadHourglassFrames();
            Assert.That(frames.Length, Is.EqualTo(BattleTurnTimerArenaView.HourglassFrameCount));
            Assert.That(frames[0].name, Is.EqualTo("TurnTimerHourglass_0"));
            Assert.That(frames[frames.Length - 1].name, Is.EqualTo("TurnTimerHourglass_25"));
            Assert.That(frames[0].rect.size, Is.EqualTo(new Vector2(48f, 48f)));
            Assert.That(frames[0].texture.width, Is.LessThanOrEqualTo(512));
            Assert.That(frames[0].texture.filterMode, Is.EqualTo(FilterMode.Point));
        }

        [Test]
        public void ArenaView_DrivesBorderGlowAndCleanHourglassAcrossOrangeRedAndHide()
        {
            var bgImage = CreateBackgroundFixture(1920f, 1080f);
            var originalMaterial = bgImage.material;
            var view = bgImage.gameObject.AddComponent<BattleTurnTimerArenaView>();
            view.BindBackground(bgImage);

            // >20s: stays hidden and leaves original material untouched.
            view.Present(remainingSeconds: 25f, revealThresholdSeconds: 20f, dangerThresholdSeconds: 10f, redThresholdSeconds: 5f, unscaledTime: 1f);
            Assert.That(view.IsVisible, Is.False);
            Assert.That(bgImage.material, Is.SameAs(originalMaterial));

            // 16s: visible, warm amber-orange zone, burnProgress = 0.20, clean falling sand with zero shake.
            view.Present(remainingSeconds: 16f, revealThresholdSeconds: 20f, dangerThresholdSeconds: 10f, redThresholdSeconds: 5f, unscaledTime: 1.0f);
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.IsRedZone, Is.False);
            Assert.That(view.BurnProgress, Is.EqualTo(0.20f).Within(0.001f));
            Assert.That(view.DisplayedSeconds, Is.EqualTo(16));
            Assert.That(view.DisplayedSecondsText, Is.EqualTo("16"));
            Assert.That(view.HourglassRoot.anchoredPosition, Is.EqualTo(Vector2.zero));
            var spritePhase0 = view.CurrentHourglassSprite;
            Assert.That(spritePhase0, Is.Not.Null);

            // Advancing unscaledTime by 1/8s switches the falling-sand grain frame while staying at same fill level.
            view.Present(remainingSeconds: 16f, revealThresholdSeconds: 20f, dangerThresholdSeconds: 10f, redThresholdSeconds: 5f, unscaledTime: 1.15f);
            Assert.That(view.CurrentHourglassSprite, Is.Not.SameAs(spritePhase0));
            Assert.That(view.HourglassRoot.anchoredPosition, Is.EqualTo(Vector2.zero));

            if (view.BorderMaterial != null)
            {
                Assert.That(bgImage.material, Is.SameAs(view.BorderMaterial));
                Assert.That(view.BorderMaterial.GetFloat("_TimerActive"), Is.EqualTo(1f).Within(0.001f));
                Assert.That(view.BorderMaterial.GetFloat("_RedBlend"), Is.EqualTo(0f).Within(0.001f));
                Assert.That(view.BorderMaterial.GetFloat("_BurnProgress"), Is.EqualTo(0.20f).Within(0.001f));
            }

            // 4s: transitions to red zone (<=5s), still zero shake on hourglass.
            view.Present(remainingSeconds: 4f, revealThresholdSeconds: 20f, dangerThresholdSeconds: 10f, redThresholdSeconds: 5f, unscaledTime: 2.0f);
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.IsRedZone, Is.True);
            Assert.That(view.BurnProgress, Is.EqualTo(0.80f).Within(0.001f));
            Assert.That(view.DisplayedSeconds, Is.EqualTo(4));
            Assert.That(view.HourglassRoot.anchoredPosition, Is.EqualTo(Vector2.zero));
            if (view.BorderMaterial != null)
            {
                Assert.That(view.BorderMaterial.GetFloat("_RedBlend"), Is.EqualTo(1f).Within(0.001f));
            }

            // Hide restores original material and hides hourglass cleanly.
            view.Hide();
            Assert.That(view.IsVisible, Is.False);
            Assert.That(bgImage.material, Is.SameAs(originalMaterial));
            Assert.That(view.HourglassRoot.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void BattleBootstrapper_UsesArenaTimerDuringBattleTurnsAndKeepsFloatingPanelForMulligan()
        {
            var bgImage = CreateBackgroundFixture(1920f, 1080f);
            var presenter = _root.AddComponent<BattleScreenPresenter>();
            SetPrivateField(presenter, "_backgroundImage", bgImage);

            var bootstrapper = _root.AddComponent<BattleBootstrapper>();
            SetPrivateField(bootstrapper, "_battleScreenPresenter", presenter);

            var timerCanvasGo = new GameObject("OnlineTurnTimerCanvas", typeof(RectTransform), typeof(CanvasGroup));
            timerCanvasGo.transform.SetParent(_root.transform, false);
            var canvasGroup = timerCanvasGo.GetComponent<CanvasGroup>();
            var panelGo = new GameObject("OnlineTurnTimerPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(timerCanvasGo.transform, false);
            var textGo = new GameObject("OnlineTurnTimerText", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(panelGo.transform, false);

            SetPrivateField(bootstrapper, "_onlineTurnTimerCanvasGroup", canvasGroup);
            SetPrivateField(bootstrapper, "_onlineTurnTimerPanelRect", panelGo.GetComponent<RectTransform>());
            SetPrivateField(bootstrapper, "_onlineTurnTimerPanelImage", panelGo.GetComponent<Image>());
            SetPrivateField(bootstrapper, "_onlineTurnTimerTextRect", textGo.GetComponent<RectTransform>());
            SetPrivateField(bootstrapper, "_onlineTurnTimerText", textGo.GetComponent<Text>());
            SetPrivateField(bootstrapper, "_onlineTurnTimerUsesSceneLayout", true);

            var applyMethod = typeof(BattleBootstrapper).GetMethod(
                "ApplyOnlineTurnTimerValue",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(applyMethod, Is.Not.Null);

            // Battle turn (Player 9s): arena view shown, old floating box hidden (alpha=0), tick still fires!
            applyMethod.Invoke(bootstrapper, new object[] { false, false, true, 9, 60 });
            var arenaView = bgImage.GetComponent<BattleTurnTimerArenaView>();
            Assert.That(arenaView, Is.Not.Null);
            Assert.That(arenaView.IsVisible, Is.True);
            Assert.That(arenaView.IsRedZone, Is.False);
            Assert.That(arenaView.DisplayedSeconds, Is.EqualTo(9));
            Assert.That(canvasGroup.alpha, Is.EqualTo(0f), "Old floating turn timer box must stay hidden during battle turns so it never covers combat log or opponent hand.");
            Assert.That(bootstrapper.TurnTimerTickCount, Is.EqualTo(1));

            // Battle turn (Opponent 4s): same arena view in red zone, no tick sound for opponent turn.
            applyMethod.Invoke(bootstrapper, new object[] { false, false, false, 4, 60 });
            Assert.That(arenaView.IsVisible, Is.True);
            Assert.That(arenaView.IsRedZone, Is.True);
            Assert.That(arenaView.DisplayedSeconds, Is.EqualTo(4));
            Assert.That(canvasGroup.alpha, Is.EqualTo(0f));
            Assert.That(bootstrapper.TurnTimerTickCount, Is.EqualTo(1));

            // Mulligan (15s): keeps floating panel visible and hides battle arena timer.
            applyMethod.Invoke(bootstrapper, new object[] { true, false, true, 15, 33 });
            Assert.That(arenaView.IsVisible, Is.False);
            Assert.That(canvasGroup.alpha, Is.EqualTo(1f));

            bootstrapper.HideOnlineTurnTimer();
            Assert.That(arenaView.IsVisible, Is.False);
        }

        private Image CreateBackgroundFixture(float width, float height)
        {
            _root = new GameObject("TurnTimerArenaFixture", typeof(RectTransform), typeof(Canvas));
            _root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _root.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = bgGo.GetComponent<RectTransform>();
            rect.SetParent(_root.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = bgGo.GetComponent<Image>();
            image.sprite = Resources.Load<Sprite>("Project333/BattleScene/BattleBackground");
            image.color = Color.white;
            image.preserveAspect = false;
            return image;
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Field '{name}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }
    }
}
