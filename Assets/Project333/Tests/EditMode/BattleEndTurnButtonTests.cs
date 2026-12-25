using NUnit.Framework;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class BattleEndTurnButtonTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            After333Localization.ResetForTests();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
                _root = null;
            }

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            After333Localization.ResetForTests();
        }

        [Test]
        public void Assets_ShaderAndNineSlicePlateLoadCleanly()
        {
            var shader = BattleEndTurnButtonView.LoadButtonShader();
            Assert.That(shader, Is.Not.Null, "BattleEndTurnButton.shader should load from Resources.");

            var plate = BattleEndTurnButtonView.LoadSlicedPlateSprite();
            Assert.That(plate, Is.Not.Null, "9-slice PixelEndTurnButton sprite should build cleanly.");
            Assert.That(plate.border.x, Is.GreaterThan(0f));
            Assert.That(plate.border.y, Is.GreaterThan(0f));
            Assert.That(plate.texture.filterMode, Is.EqualTo(FilterMode.Point));
        }

        [Test]
        public void EndTurnButtonView_LocalizesCaptionAppliesActiveInactiveStatesAndImmediatePressFeedback()
        {
            var button = CreateButtonFixture();
            button.interactable = true;
            var view = BattleEndTurnButtonView.Attach(button);

            // Korean & English live localization with Korean-capable pixel font.
            Assert.That(view.CaptionText, Is.Not.Null);
            Assert.That(view.CaptionText.enabled, Is.True);
            Assert.That(view.CaptionText.font, Is.SameAs(CardFaceTmpResources.CardFontAsset));
            Assert.That(view.CaptionText.text, Is.EqualTo("턴 종료"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(view.CaptionText.text, Is.EqualTo("END TURN"));

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(view.CaptionText.text, Is.EqualTo("턴 종료"));

            // Enlarged visual size + expanded touch raycast padding.
            var rect = (RectTransform)button.transform;
            Assert.That(rect.sizeDelta, Is.EqualTo(BattleEndTurnButtonView.ButtonVisualSize));
            Assert.That(view.HitImage.raycastTarget, Is.True);
            Assert.That(view.HitImage.raycastPadding, Is.EqualTo(BattleEndTurnButtonView.TouchRaycastPadding));
            Assert.That(view.PlateImage.raycastTarget, Is.False);
            Assert.That(view.CaptionText.raycastTarget, Is.False);

            // Active state: full saturation, bright rim boost.
            view.SetInteractableState(true);
            if (view.ButtonMaterial != null)
            {
                Assert.That(view.ButtonMaterial.GetFloat("_Saturation"), Is.GreaterThan(0.95f));
                Assert.That(view.ButtonMaterial.GetFloat("_Brightness"), Is.GreaterThan(0.95f));
                Assert.That(view.ButtonMaterial.GetFloat("_RimBoost"), Is.GreaterThan(0.4f));
            }

            // Pointer down gives immediate depression while hitbox stays stationary.
            view.OnPointerDown(new PointerEventData(EventSystem.current));
            Assert.That(view.CurrentPressAmount, Is.EqualTo(1f).Within(0.001f));
            Assert.That(view.VisualRoot.localScale.x, Is.LessThan(0.96f));
            Assert.That(view.VisualRoot.anchoredPosition.y, Is.LessThan(-1f));
            Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(-BattleEndTurnButtonView.RightEdgeInset, 0f)));

            view.OnPointerUp(new PointerEventData(EventSystem.current));
            Assert.That(view.CurrentPressAmount, Is.EqualTo(0f).Within(0.001f));

            // Request press feedback fires immediately even when interactable immediately flips false.
            view.TriggerRequestPressFeedback();
            view.SetInteractableState(false);
            Assert.That(view.IsPressPulseActive, Is.True);
            Assert.That(view.VisualRoot.localScale.x, Is.LessThan(0.96f));

            // Opponent turn settled state: desaturated and dimmed, rim boost off.
            view.ResetPressFeedback();
            view.SetInteractableState(false);
            if (view.ButtonMaterial != null)
            {
                Assert.That(view.ButtonMaterial.GetFloat("_Saturation"), Is.LessThan(0.35f));
                Assert.That(view.ButtonMaterial.GetFloat("_Brightness"), Is.LessThan(0.70f));
                Assert.That(view.ButtonMaterial.GetFloat("_RimBoost"), Is.EqualTo(0f).Within(0.001f));
            }
        }

        [TestCase(1280, 720, 0, 0, 0, 0)]
        [TestCase(1600, 900, 0, 0, 0, 0)]
        [TestCase(1920, 1080, 0, 0, 0, 0)]
        [TestCase(2340, 1080, 0, 0, 0, 0)]
        [TestCase(1440, 1080, 0, 0, 0, 0)]
        [TestCase(1024, 768, 0, 0, 44, 22)]
        [TestCase(2340, 1080, 132, 24, 8, 0)]
        [TestCase(2340, 1080, 0, 35, 144, 12)]
        public void ExpandedTouchArea_NeverOverlapsOpponentBackTilesAcrossResolutions(
            int width, int height, int leftInset, int bottomInset, int rightInset, int topInset)
        {
            var safe = Rect.MinMaxRect(leftInset, bottomInset, width - rightInset, height - topInset);
            var layout = BoardResponsiveLayoutCalculator.CalculateForBattle(
                width, height, safe, 0.9f, 24f, 48f, new Vector2(8f, 8f), 1f, 170f);
            var hudScale = height / 1080f;

            var aiBackCenter = layout.GetTileCenter(PlayerId.AI, new TileCoord(2, 1)) + new Vector2(width, height) * 0.5f;
            var aiRightEdgeFromSafeRightCanvas = (safe.xMax - (aiBackCenter.x + layout.TileSize.x * 0.5f)) / hudScale;

            // Visual button left edge + expanded left raycastPadding must stay clear of opponent's back tile.
            var touchLeftFromSafeRightCanvas =
                BattleEndTurnButtonView.RightEdgeInset +
                BattleEndTurnButtonView.ButtonVisualSize.x -
                BattleEndTurnButtonView.TouchRaycastPadding.x;

            Assert.That(touchLeftFromSafeRightCanvas, Is.LessThan(aiRightEdgeFromSafeRightCanvas),
                "Expanded End Turn touch area must stay strictly to the right of opponent's back tiles.");
        }

        private Button CreateButtonFixture()
        {
            _root = new GameObject("EndTurnButtonTestCanvas", typeof(RectTransform), typeof(Canvas));
            _root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _root.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);

            var buttonGo = new GameObject("EndTurnButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(_root.transform, false);

            var legacyLabelGo = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            legacyLabelGo.transform.SetParent(buttonGo.transform, false);
            legacyLabelGo.GetComponent<TextMeshProUGUI>().enabled = false;

            return buttonGo.GetComponent<Button>();
        }
    }
}
