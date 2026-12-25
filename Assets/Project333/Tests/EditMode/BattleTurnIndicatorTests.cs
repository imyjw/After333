using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.HUD;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class BattleTurnIndicatorTests
    {
        private static readonly Regex RichTagRegex = new Regex("<[^>]+>", RegexOptions.Compiled);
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
        public void StyleTurnSummary_KeepsTurnNumberPrefixAndLocalizesOwnerOnly()
        {
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(StripTags(BattleRichTextStyler.StyleTurnSummary("Turn 6 / Player")), Is.EqualTo("TURN 6 · 내 턴"));
            Assert.That(StripTags(BattleRichTextStyler.StyleTurnSummary("Turn 6 / Opponent")), Is.EqualTo("TURN 6 · 상대 턴"));
            Assert.That(BattleRichTextStyler.StyleTurnSummary("Turn 6 / Player"), Does.Contain("#5CF2EC"));
            Assert.That(BattleRichTextStyler.StyleTurnSummary("Turn 6 / Opponent"), Does.Contain("#FF6B73"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(StripTags(BattleRichTextStyler.StyleTurnSummary("Turn 6 / Player")), Is.EqualTo("TURN 6 · MY TURN"));
            Assert.That(StripTags(BattleRichTextStyler.StyleTurnSummary("Turn 6 / Opponent")), Is.EqualTo("TURN 6 · OPPONENT"));
            Assert.That(BattleRichTextStyler.StyleTurnSummary("Turn 6 / Player"), Does.Contain("#5CF2EC"));
            Assert.That(BattleRichTextStyler.StyleTurnSummary("Turn 6 / Opponent"), Does.Contain("#FF6B73"));
        }

        [Test]
        public void TurnIndicatorFrame_UpdatesThemeFontAndSwitchesLiveOnLanguageChange()
        {
            var view = CreateResourceBarFixture(1920f, 1080f, out var turnText);

            view.SetResourceSummary("Turn 6 / Player", "M:3 Q:1 P:0 G:4", "M:2 Q:0 P:1 G:3");
            var frame = view.TurnIndicatorFrame;
            Assert.That(frame, Is.Not.Null);
            Assert.That(frame.CurrentTone, Is.EqualTo(BattleTurnIndicatorTone.Player));
            Assert.That(frame.FrameImage, Is.Not.Null);
            Assert.That(frame.FrameImage.sprite, Is.Not.Null);
            Assert.That(frame.FrameImage.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(frame.FrameImage.raycastTarget, Is.False);
            Assert.That(frame.PipImage.gameObject.activeSelf, Is.True);
            Assert.That(frame.PipImage.raycastTarget, Is.False);
            Assert.That(turnText.raycastTarget, Is.False);
            Assert.That(turnText.font, Is.SameAs(CardFaceTmpResources.CardFontAsset));
            Assert.That(StripTags(turnText.text), Is.EqualTo("TURN 6 · 내 턴"));

            var playerSprite = frame.FrameImage.sprite;

            // Live language switch refreshes immediately without waiting for the next turn update.
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(StripTags(turnText.text), Is.EqualTo("TURN 6 · MY TURN"));
            Assert.That(frame.CurrentTone, Is.EqualTo(BattleTurnIndicatorTone.Player));

            // Opponent turn switches pixel frame sprite and pip to crimson theme.
            view.SetResourceSummary("Turn 6 / Opponent", "M:3 Q:1 P:0 G:4", "M:2 Q:0 P:1 G:3");
            Assert.That(frame.CurrentTone, Is.EqualTo(BattleTurnIndicatorTone.Opponent));
            Assert.That(frame.FrameImage.sprite, Is.Not.SameAs(playerSprite));
            Assert.That(StripTags(turnText.text), Is.EqualTo("TURN 6 · OPPONENT"));

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(StripTags(turnText.text), Is.EqualTo("TURN 6 · 상대 턴"));

            // Inactive / neutral summary uses neutral frame without active pip.
            view.SetResourceSummary("No active battle.", "M:0 Q:0 P:0 G:0", "M:0 Q:0 P:0 G:0");
            Assert.That(frame.CurrentTone, Is.EqualTo(BattleTurnIndicatorTone.Neutral));
            Assert.That(frame.PipImage.gameObject.activeSelf, Is.False);
        }

        [TestCase(1280, 720, 0, 0, 0, 0)]
        [TestCase(1600, 900, 0, 0, 0, 0)]
        [TestCase(1920, 1080, 0, 0, 0, 0)]
        [TestCase(2340, 1080, 0, 0, 0, 0)]
        [TestCase(1440, 1080, 0, 0, 0, 0)]
        [TestCase(1024, 768, 0, 0, 44, 22)]
        [TestCase(2340, 1080, 132, 24, 8, 0)]
        [TestCase(2340, 1080, 0, 35, 144, 12)]
        public void TurnIndicatorFrame_StaysClearOfOpponentHandSettingsAndTopTilesAcrossResolutions(
            int width, int height, int leftInset, int bottomInset, int rightInset, int topInset)
        {
            var safe = Rect.MinMaxRect(leftInset, bottomInset, width - rightInset, height - topInset);
            var layout = BoardResponsiveLayoutCalculator.CalculateForBattle(
                width, height, safe, 0.9f, 24f, 48f, new Vector2(8f, 8f), 1f, 170f);
            var hudScale = height / 1080f;
            var safeCanvasWidth = safe.width / hudScale;
            var safeCanvasHeight = safe.height / hudScale;

            var aiFrontCenter = layout.GetTileCenter(PlayerId.AI, new TileCoord(0, 0)) + new Vector2(width, height) * 0.5f;
            var aiLeftEdgePx = aiFrontCenter.x - layout.TileSize.x * 0.5f;
            var aiLeftFromSafeRightCanvas = (safe.xMax - aiLeftEdgePx) / hudScale;

            var frameWidth = BattleTurnIndicatorFrame.CalculateFrameWidth(safeCanvasWidth, aiLeftFromSafeRightCanvas);
            var frameRightFromSafeRight = BattleTurnIndicatorFrame.RightClearanceFromSafeEdge;
            var frameLeftFromSafeRight = frameRightFromSafeRight + frameWidth;

            // Settings gear occupies [24..110] from safe right edge.
            Assert.That(frameRightFromSafeRight, Is.GreaterThanOrEqualTo(120f), "Must leave clear margin left of Settings button.");

            // Opponent hand is docked strictly left of (opponent tiles left edge - 14px).
            Assert.That(frameLeftFromSafeRight, Is.LessThanOrEqualTo(aiLeftFromSafeRightCanvas + 0.01f),
                "Frame must stay to the right of opponent's front column so it never touches the Opponent Hand.");

            // Top tiles sit at or below safeTop - safeHeight * 5% (~54px at 1080p).
            var topTileClearanceCanvas = safeCanvasHeight * 0.05f;
            var frameHeight = BattleTurnIndicatorFrame.CalculateFrameHeight(safeCanvasHeight);
            var topClearance = BattleTurnIndicatorFrame.CalculateTopClearance(safeCanvasHeight, frameHeight);
            var frameBottomFromSafeTop = topClearance + frameHeight;
            Assert.That(frameBottomFromSafeTop, Is.LessThanOrEqualTo(topTileClearanceCanvas + 0.01f),
                "Frame must stay strictly above the opponent's top-row tiles.");
        }

        private ResourceBarTextView CreateResourceBarFixture(float width, float height, out TMP_Text turnText)
        {
            _root = new GameObject("TurnIndicatorTestCanvas", typeof(RectTransform), typeof(Canvas));
            _root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _root.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            var safeGo = new GameObject("BattleResourcesSafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(_root.transform, false);
            var safeRect = safeGo.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;

            var turnGo = new GameObject("TurnText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            turnGo.transform.SetParent(_root.transform, false);
            turnText = turnGo.GetComponent<TextMeshProUGUI>();

            var view = _root.AddComponent<ResourceBarTextView>();
            typeof(ResourceBarTextView)
                .GetField("_turnText", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(view, turnText);
            view.EnsureTurnIndicatorFrame();
            return view;
        }

        private static string StripTags(string richText) => RichTagRegex.Replace(richText ?? string.Empty, string.Empty);
    }
}
