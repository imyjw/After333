using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class OpponentHandPresenterTests
    {
        [Test]
        public void PresentCount_CreatesHiddenCardBackSlotsAndShowsRequestedCount()
        {
            var presenterObject = new GameObject(
                "OpponentHandPresenterTest",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(OpponentHandPresenter));

            try
            {
                var presenter = presenterObject.GetComponent<OpponentHandPresenter>();

                presenter.PresentCount(5);

                var cardBackImages = presenterObject.GetComponentsInChildren<Image>(includeInactive: true);
                var activeCardBackCount = 0;
                foreach (var image in cardBackImages)
                {
                    Assert.That(image.raycastTarget, Is.False);
                    if (image.gameObject.activeSelf)
                    {
                        activeCardBackCount++;
                    }
                }

                Assert.That(cardBackImages.Length, Is.EqualTo(PlayerState.AbsoluteMaxHandSize));
                Assert.That(activeCardBackCount, Is.EqualTo(5));
                Assert.That(presenter.VisibleCardCount, Is.EqualTo(5));
            }
            finally
            {
                Object.DestroyImmediate(presenterObject);
            }
        }

        [Test]
        public void PresentCount_ClampsToAbsoluteMaximumHandSize()
        {
            var presenterObject = new GameObject(
                "OpponentHandPresenterClampTest",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(OpponentHandPresenter));

            try
            {
                var presenter = presenterObject.GetComponent<OpponentHandPresenter>();

                presenter.PresentCount(PlayerState.AbsoluteMaxHandSize + 10);

                Assert.That(presenter.VisibleCardCount, Is.EqualTo(PlayerState.AbsoluteMaxHandSize));
            }
            finally
            {
                Object.DestroyImmediate(presenterObject);
            }
        }

        [Test]
        public void TopCenterLayout_PlacesCombatLogOnTopLeftAndOpponentHandOnTopRightWithoutOverlap()
        {
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var canvasGo = new GameObject("BattleCanvas", typeof(RectTransform), typeof(Canvas));
            var canvasRect = (RectTransform)canvasGo.transform;
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);

            var boardGo = new GameObject("Board", typeof(RectTransform), typeof(BoardPresenter));
            boardGo.transform.SetParent(canvasRect, false);
            var playerRoot = new GameObject("PlayerBoard", typeof(RectTransform));
            playerRoot.transform.SetParent(boardGo.transform, false);
            var aiRoot = new GameObject("AIBoard", typeof(RectTransform));
            aiRoot.transform.SetParent(boardGo.transform, false);

            var playerTileGo = new GameObject("PlayerTile", typeof(RectTransform), typeof(TileView), typeof(TileTextView));
            playerTileGo.transform.SetParent(playerRoot.transform, false);
            var playerTileRect = (RectTransform)playerTileGo.transform;
            playerTileRect.sizeDelta = new Vector2(160f, 160f);
            playerTileRect.anchoredPosition = new Vector2(-560f, 0f); // right edge at x = -480
            typeof(TileTextView).GetField("_interactionSurfaceRoot", Hidden).SetValue(playerTileGo.GetComponent<TileTextView>(), playerTileRect);

            var aiTileGo = new GameObject("AITile", typeof(RectTransform), typeof(TileView), typeof(TileTextView));
            aiTileGo.transform.SetParent(aiRoot.transform, false);
            var aiTileRect = (RectTransform)aiTileGo.transform;
            aiTileRect.sizeDelta = new Vector2(160f, 160f);
            aiTileRect.anchoredPosition = new Vector2(560f, 0f); // left edge at x = +480 (center span = 960)
            typeof(TileTextView).GetField("_interactionSurfaceRoot", Hidden).SetValue(aiTileGo.GetComponent<TileTextView>(), aiTileRect);

            var board = boardGo.GetComponent<BoardPresenter>();
            typeof(BoardPresenter).GetField("_playerBoardRoot", Hidden).SetValue(board, playerRoot.transform);
            typeof(BoardPresenter).GetField("_aiBoardRoot", Hidden).SetValue(board, aiRoot.transform);
            typeof(BoardPresenter).GetField("_useResponsiveLayout", Hidden).SetValue(board, false);
            board.RebuildTileRegistry();

            var logTextGo = new GameObject("CombatLogText", typeof(RectTransform), typeof(TextMeshProUGUI));
            logTextGo.transform.SetParent(canvasRect, false);
            var logTextRect = (RectTransform)logTextGo.transform;
            logTextRect.sizeDelta = new Vector2(540f, 180f);
            var logViewGo = new GameObject("CombatLogView", typeof(CombatLogTextView));
            logViewGo.transform.SetParent(canvasRect, false);
            var logView = logViewGo.GetComponent<CombatLogTextView>();
            typeof(CombatLogTextView).GetField("_text", Hidden).SetValue(logView, logTextGo.GetComponent<TMP_Text>());
            typeof(CombatLogTextView).GetField("_boardPresenter", Hidden).SetValue(logView, board);

            var opponentHandGo = new GameObject(
                "OpponentHand",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(OpponentHandPresenter));
            var opponentHandRect = (RectTransform)opponentHandGo.transform;
            opponentHandRect.sizeDelta = new Vector2(1920f, 1080f);
            var opponentHand = opponentHandGo.GetComponent<OpponentHandPresenter>();
            typeof(OpponentHandPresenter).GetField("_boardPresenter", Hidden).SetValue(opponentHand, board);
            typeof(OpponentHandPresenter).GetField("_combatLogTextView", Hidden).SetValue(opponentHand, logView);

            try
            {
                Canvas.ForceUpdateCanvases();
                Assert.That(board.TryGetPlayerTilesRightEdgeWorldPosition(out var pRight), Is.True);
                Assert.That(board.TryGetOpponentTilesLeftEdgeWorldPosition(out var aiLeft), Is.True);
                Assert.That(aiLeft.x, Is.GreaterThan(pRight.x));

                logView.ApplyRightOfPlayerTilesBelowOpponentHandLayout(force: true);
                var logViewport = logTextGo.GetComponentInParent<ScrollRect>(true)?.viewport ?? logTextRect;
                Assert.That(logViewport.anchoredPosition.y, Is.EqualTo(-14f).Within(1f),
                    "Combat log docks at the very top of the center space instead of below opponent hand.");

                Assert.That(logView.TryGetRightEdgeWorldPosition(out var logRightWorld), Is.True);
                Assert.That(logViewport.sizeDelta.x, Is.LessThanOrEqualTo(392.5f),
                    "Combat log width is reduced to ~70% of the previous 560px cap.");

                opponentHand.PresentCount(10);
                Assert.That(opponentHand.IsDockedTopRight, Is.True);
                Assert.That(opponentHand.CurrentAppliedScale, Is.GreaterThan(0.80f).And.LessThanOrEqualTo(0.94f),
                    "With narrower combat log freeing right-side space, opponent hand scales larger while staying inside its slot.");

                var activeCards = opponentHandGo.GetComponentsInChildren<Image>(includeInactive: false);
                Assert.That(activeCards.Length, Is.EqualTo(10));
                var corners = new Vector3[4];
                foreach (var card in activeCards)
                {
                    card.rectTransform.GetWorldCorners(corners);
                    var cardMinX = Mathf.Min(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
                    var cardMaxX = Mathf.Max(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
                    Assert.That(cardMinX, Is.GreaterThanOrEqualTo(logRightWorld.x - 1f),
                        "Opponent hand card must stay to the right of the combat log.");
                    Assert.That(cardMaxX, Is.LessThanOrEqualTo(aiLeft.x + 1f),
                        "Opponent hand card must stay to the left of the opponent tiles.");
                }
            }
            finally
            {
                Object.DestroyImmediate(opponentHandGo);
                Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void CountBadge_TapHoldLiveUpdatesLocalizationAndSuppression_WorkWithoutExposingPrivateInfo()
        {
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var savedLang = Project333.Runtime.Presentation.Localization.After333Localization.CurrentLanguage;
            var hostGo = new GameObject("OppHandCountTestHost", typeof(RectTransform));
            var presenterGo = new GameObject(
                "OpponentHand",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(OpponentHandPresenter));
            presenterGo.transform.SetParent(hostGo.transform, false);
            var presenter = presenterGo.GetComponent<OpponentHandPresenter>();

            try
            {
                Project333.Runtime.Presentation.Localization.After333Localization.SetLanguage(
                    Project333.Runtime.Presentation.Localization.GameLanguage.Korean, persist: false);

                presenter.PresentCount(7);
                presenter.EnsureCountOverlayForInteraction();
                Assert.That(presenter.IsCountBadgeVisible, Is.False, "Hand count must never be permanently visible by default.");

                // Authored card-back hierarchy remains untouched (overlay lives on sibling runtime GameObject).
                var childImages = presenterGo.GetComponentsInChildren<Image>(includeInactive: true);
                Assert.That(childImages.Length, Is.EqualTo(PlayerState.AbsoluteMaxHandSize));
                foreach (var img in childImages) Assert.That(img.raycastTarget, Is.False);

                // Short tap displays badge with localized count and auto-hides after 1.5s.
                var down = typeof(OpponentHandPresenter).GetMethod("HandleCountAreaPointerDown", Hidden);
                var up = typeof(OpponentHandPresenter).GetMethod("HandleCountAreaPointerUp", Hidden);
                var tick = typeof(OpponentHandPresenter).GetMethod("TickCountBadgeForTests", Hidden);

                down.Invoke(presenter, new object[] { null });
                Assert.That(presenter.IsCountBadgeVisible, Is.True);
                Assert.That(presenter.DisplayedCountBadgePlainText, Is.EqualTo("상대 손패 7장"));
                Assert.That(presenter.DisplayedCountBadgeText, Does.Contain("7"));
                Assert.That(presenter.DisplayedCountBadgeText, Does.Not.Contain("Goblin"));

                up.Invoke(presenter, new object[] { null });
                var now = Time.unscaledTime;
                tick.Invoke(presenter, new object[] { now + 1.0f });
                Assert.That(presenter.IsCountBadgeVisible, Is.True, "Short tap badge stays visible before 1.5s.");

                // Live count update while visible (draw, play, 0, 1, max hand) + KO/EN singular/plural switch!
                presenter.PresentCount(1);
                Assert.That(presenter.DisplayedCountBadgePlainText, Is.EqualTo("상대 손패 1장"));
                Project333.Runtime.Presentation.Localization.After333Localization.SetLanguage(
                    Project333.Runtime.Presentation.Localization.GameLanguage.English, persist: false);
                Assert.That(presenter.DisplayedCountBadgePlainText, Is.EqualTo("Opponent's Hand: 1 Card"),
                    "English singular must use '1 Card'.");

                presenter.PresentCount(0);
                Assert.That(presenter.DisplayedCountBadgePlainText, Is.EqualTo("Opponent's Hand: 0 Cards"));

                presenter.PresentCount(PlayerState.AbsoluteMaxHandSize);
                Assert.That(presenter.DisplayedCountBadgePlainText,
                    Is.EqualTo($"Opponent's Hand: {PlayerState.AbsoluteMaxHandSize} Cards"));

                // Repeated taps never duplicate overlays or badges.
                presenter.ShowCountInfoTemporarily();
                presenter.ShowCountInfoTemporarily();
                var overlayCount = 0;
                for (var i = 0; i < hostGo.transform.childCount; i++)
                {
                    if (hostGo.transform.GetChild(i).name == OpponentHandPresenter.CountOverlayObjectName)
                    {
                        overlayCount++;
                    }
                }
                Assert.That(overlayCount, Is.EqualTo(1));

                // Auto-hide after TapDisplayDurationSeconds + fade.
                tick.Invoke(presenter, new object[] { Time.unscaledTime + OpponentHandPresenter.TapDisplayDurationSeconds + 0.35f });
                Assert.That(presenter.IsCountBadgeVisible, Is.False);

                // Long press holds badge open indefinitely while pressed, then hides on release.
                down.Invoke(presenter, new object[] { null });
                typeof(OpponentHandPresenter).GetField("_countPointerDownAt", Hidden)
                    .SetValue(presenter, Time.unscaledTime - 1.0f);
                tick.Invoke(presenter, new object[] { Time.unscaledTime + 5.0f });
                Assert.That(presenter.IsCountBadgeVisible, Is.True, "Long press must stay open while held.");
                up.Invoke(presenter, new object[] { null });
                Assert.That(presenter.IsCountBadgeVisible, Is.False, "Releasing long press closes the badge.");

                // Suppressed during Mulligan or Battle End -> cannot show and immediately hides.
                presenter.ShowCountInfoTemporarily();
                Assert.That(presenter.IsCountBadgeVisible, Is.True);
                presenter.SetCountInfoSuppressed(true);
                Assert.That(presenter.IsCountBadgeVisible, Is.False);
                presenter.ShowCountInfoTemporarily();
                Assert.That(presenter.IsCountBadgeVisible, Is.False);

                // Unsuppressing restores clean tap behavior; BattleOutcomeBannerView.Show also dismisses it.
                presenter.SetCountInfoSuppressed(false);
                presenter.ShowCountInfoTemporarily();
                Assert.That(presenter.IsCountBadgeVisible, Is.True);
                OpponentHandPresenter.HideAnyCountInfo();
                Assert.That(presenter.IsCountBadgeVisible, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(hostGo);
                Project333.Runtime.Presentation.Localization.After333Localization.SetLanguage(savedLang, persist: false);
            }
        }
    }
}
