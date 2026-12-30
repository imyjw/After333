using System;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Draft
{
    /// <summary>
    /// External control bridge for Stage 7 (First Real Deck Building Guide — Option B).
    /// Stage 8 (account persistence) decides whether an account has seen this guide and configures
    /// <see cref="Configure"/> before real deck building begins, then persists completion on callback.
    /// </summary>
    public static class FirstRealDeckBuildingGuideBridge
    {
        private static bool s_shouldShow;
        private static Action s_onCompleted;

        private static Func<bool> s_isCurrent;

        public static bool ShouldShow => s_shouldShow && (s_isCurrent == null || s_isCurrent());

        public static event Action Completed;

        public static void Configure(bool shouldShow, Action onCompleted = null, Func<bool> isCurrent = null)
        {
            s_isCurrent = shouldShow ? isCurrent : null;
            s_shouldShow = shouldShow;
            s_onCompleted = shouldShow ? onCompleted : null;
        }

        public static void Clear()
        {
            s_shouldShow = false;
            s_onCompleted = null;
            s_isCurrent = null;
        }

        internal static void MarkCompletedOnce()
        {
            if (!ShouldShow) return;
            var callback = s_onCompleted;
            Clear();

            try { callback?.Invoke(); }
            catch (Exception ex) { Debug.LogException(ex); }

            try { Completed?.Invoke(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            Clear();
            Completed = null;
        }
    }

    /// <summary>
    /// Non-blocking 3-line guide shown ONLY during the player's first real (non-tutorial) deck building
    /// when <see cref="FirstRealDeckBuildingGuideBridge.ShouldShow"/> is true.
    /// Never alters real offers, picks, rerolls, odds, or costs, and never appears in practice or detailed tutorials.
    /// </summary>
    public sealed class FirstRealDeckBuildingGuide : MonoBehaviour
    {
        // Exact authored lines from docs/intro_tutorial_script_ko.md (Stage 7).
        public const string FirstOfferLine =
            "이제 자네만의 덱을 만들어 보세! 카드를 짧게 누르면 선택할 수 있고, 길게 누르면 자세한 정보를 확인할 수 있네.";
        public const string SecondOfferRerollLine =
            "마음에 드는 카드가 없다면 리롤을 이용하게. 새로운 카드 세 장을 볼 수 있네. 세 번까지는 무료라네!";
        public const string ClosingLine =
            "이런 식으로 총 33장의 카드를 선택하면 덱이 완성된다네. 행운을 빌겠네!";

        private enum GuideStage
        {
            None,
            FirstOfferTip,
            WaitingForSecondOffer,
            SecondOfferRerollTip,
            ClosingTip,
            Finished
        }

        private const int GuideCanvasSortingOrder = 28000;
        private static readonly Color GoldColor = new Color(0.96f, 0.81f, 0.42f, 1f);

        private DraftOverlayPresenter _presenter;
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _clusterRect;
        private Image _portraitImage;
        private Text _dialogueText;
        private Button _actionButton;
        private Text _actionButtonLabel;
        private RectTransform _rerollHighlightRect;
        private CanvasGroup _rerollHighlightGroup;
        private Texture2D _frameTexture;
        private Sprite _frameSprite;

        private GuideStage _stage = GuideStage.None;
        private int _lastSeenPickNumber = -1;

        public bool IsPanelVisible => _clusterRect != null && _clusterRect.gameObject.activeSelf;
        public bool IsRerollHighlighted => _rerollHighlightRect != null && _rerollHighlightRect.gameObject.activeSelf;
        public string CurrentText => _dialogueText != null ? _dialogueText.text : string.Empty;
        public Button ActionButton => _actionButton;

        public static void NotifyOfferShown(DraftOverlayPresenter presenter, DraftOffer offer, bool isTutorialMode)
        {
            if (presenter == null || offer == null) return;

            var existing = presenter.GetComponent<FirstRealDeckBuildingGuide>();
            if (isTutorialMode || TutorialRuntimeIsolation.IsActive)
            {
                existing?.HideAll();
                return;
            }

            if (!FirstRealDeckBuildingGuideBridge.ShouldShow)
            {
                if (existing != null && existing._stage != GuideStage.ClosingTip)
                {
                    existing.HideAll();
                }
                return;
            }

            if (existing == null)
            {
                existing = presenter.gameObject.AddComponent<FirstRealDeckBuildingGuide>();
                existing._presenter = presenter;
            }

            existing.HandleRealOffer(offer);
        }

        public static void NotifyHidden(DraftOverlayPresenter presenter)
        {
            if (presenter == null) return;
            var existing = presenter.GetComponent<FirstRealDeckBuildingGuide>();
            existing?.HideAll();
        }

        private void HandleRealOffer(DraftOffer offer)
        {
            if (_stage == GuideStage.Finished || offer == null) return;

            var pickNumber = offer.PickNumber;
            if (pickNumber == _lastSeenPickNumber)
            {
                // Reroll or re-present on the same pick number: preserve current guide state cleanly.
                RefreshRerollHighlight();
                return;
            }

            _lastSeenPickNumber = pickNumber;

            if (pickNumber <= 1)
            {
                _stage = GuideStage.FirstOfferTip;
                ShowTip(FirstOfferLine, "확인", highlightReroll: false);
            }
            else if (pickNumber == 2)
            {
                _stage = GuideStage.SecondOfferRerollTip;
                ShowTip(SecondOfferRerollLine, "다음", highlightReroll: true);
            }
            else if (_stage == GuideStage.SecondOfferRerollTip || _stage == GuideStage.FirstOfferTip || _stage == GuideStage.WaitingForSecondOffer)
            {
                _stage = GuideStage.ClosingTip;
                ShowTip(ClosingLine, "확인", highlightReroll: false);
            }
            else if (_stage == GuideStage.ClosingTip)
            {
                CompleteGuide();
            }
        }

        private void ShowTip(string text, string buttonLabel, bool highlightReroll)
        {
            EnsureView();
            if (_clusterRect == null) return;

            _dialogueText.text = text;
            if (_actionButtonLabel != null) _actionButtonLabel.text = buttonLabel;
            _clusterRect.gameObject.SetActive(true);
            RefreshPortraitSprite();
            RefreshLayout();
            SetRerollHighlightVisible(highlightReroll);
        }

        public void ClickActionFromUi()
        {
            switch (_stage)
            {
                case GuideStage.FirstOfferTip:
                    _stage = GuideStage.WaitingForSecondOffer;
                    if (_clusterRect != null) _clusterRect.gameObject.SetActive(false);
                    SetRerollHighlightVisible(false);
                    break;

                case GuideStage.SecondOfferRerollTip:
                    _stage = GuideStage.ClosingTip;
                    ShowTip(ClosingLine, "확인", highlightReroll: false);
                    break;

                case GuideStage.ClosingTip:
                    CompleteGuide();
                    break;
            }
        }

        private void CompleteGuide()
        {
            _stage = GuideStage.Finished;
            HideAll();
            FirstRealDeckBuildingGuideBridge.MarkCompletedOnce();
        }

        public void HideAll()
        {
            if (_clusterRect != null) _clusterRect.gameObject.SetActive(false);
            SetRerollHighlightVisible(false);
        }

        private void LateUpdate()
        {
            if (_clusterRect != null && _clusterRect.gameObject.activeSelf)
            {
                // Hide temporarily if player holds a card to view DeckCardPreviewOverlay.
                var previewOpen = DeckCardPreviewOverlay.IsAnyVisible;
                _clusterRect.localScale = previewOpen ? Vector3.zero : Vector3.one;
                if (!previewOpen) RefreshLayout();
            }

            if (_rerollHighlightRect != null && _rerollHighlightRect.gameObject.activeSelf)
            {
                RefreshRerollHighlight();
            }
        }

        private void EnsureView()
        {
            if (_safeRoot != null) return;

            var host = new GameObject(
                "FirstRealDeckBuildingGuideCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            if (!UnityEngine.Application.isPlaying)
            {
                host.hideFlags = HideFlags.DontSave;
            }
            else if (gameObject.scene.IsValid())
            {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host, gameObject.scene);
            }

            var hostRect = (RectTransform)host.transform;
            hostRect.anchorMin = Vector2.zero;
            hostRect.anchorMax = Vector2.one;
            hostRect.offsetMin = Vector2.zero;
            hostRect.offsetMax = Vector2.zero;

            _canvas = host.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = GuideCanvasSortingOrder;

            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _safeRoot = CreateRect(host.transform, "SafeAreaRoot", Vector2.zero, Vector2.one);
            _safeRoot.gameObject.AddComponent<SafeAreaFitter>().Configure();

            BuildHighlightFrame();

            // Non-blocking compact guide banner positioned below the 3 offered cards and left of DeckPanel.
            _clusterRect = CreateRect(_safeRoot, "FirstRealDeckGuideCluster", new Vector2(0.02f, 0.015f), new Vector2(0.74f, 0.165f));

            var portraitRect = CreateRect(_clusterRect, "ArkPortrait", new Vector2(0f, 0f), new Vector2(0.135f, 1.06f));
            _portraitImage = portraitRect.gameObject.AddComponent<Image>();
            _portraitImage.preserveAspect = true;
            _portraitImage.raycastTarget = false;
            RefreshPortraitSprite();

            var panel = CreateRect(_clusterRect, "GuidePanel", new Vector2(0.14f, 0f), new Vector2(1f, 1f));
            NoticeTheme.Panel(panel.gameObject.AddComponent<Image>(), false);

            var speaker = CreateLabel(panel, "Speaker", "개방 방주", 21, GoldColor, TextAnchor.MiddleLeft);
            PlaceRect(speaker.rectTransform, new Vector2(0f, 0.72f), new Vector2(0.55f, 1f));
            speaker.rectTransform.offsetMin = new Vector2(18f, 0f);

            _dialogueText = CreateLabel(panel, "GuideText", string.Empty, 23, Color.white, TextAnchor.MiddleLeft);
            PlaceRect(_dialogueText.rectTransform, new Vector2(0f, 0.06f), new Vector2(0.83f, 0.74f));
            _dialogueText.rectTransform.offsetMin = new Vector2(18f, 6f);
            _dialogueText.rectTransform.offsetMax = new Vector2(-10f, -2f);
            _dialogueText.resizeTextForBestFit = true;
            _dialogueText.resizeTextMinSize = 15;
            _dialogueText.resizeTextMaxSize = 23;

            var btnRect = CreateRect(panel, "GuideActionButton", new Vector2(0.845f, 0.16f), new Vector2(0.98f, 0.70f));
            btnRect.gameObject.AddComponent<Image>();
            _actionButton = btnRect.gameObject.AddComponent<Button>();
            _actionButtonLabel = CreateLabel(btnRect, "Label", "확인", 22, Color.white, TextAnchor.MiddleCenter);
            _actionButtonLabel.resizeTextForBestFit = true;
            _actionButtonLabel.resizeTextMinSize = 15;
            _actionButtonLabel.resizeTextMaxSize = 22;
            NoticeTheme.Button(_actionButton);
            _actionButton.onClick.AddListener(ClickActionFromUi);

            _clusterRect.gameObject.SetActive(false);
        }

        private void RefreshPortraitSprite()
        {
            if (_portraitImage == null || _portraitImage.sprite != null) return;
            var boardVisual = Project333.Runtime.Infrastructure.Data.CardBoardVisualLibrary.LoadNow("GaebangChief");
            if (boardVisual != null && boardVisual.BoardSprite != null)
            {
                _portraitImage.sprite = boardVisual.BoardSprite;
            }
            else if (CardArtworkLibrary.TryGetArtwork("GaebangChief", out var art) && art != null)
            {
                _portraitImage.sprite = art;
            }
            _portraitImage.enabled = _portraitImage.sprite != null;
        }

        private void RefreshLayout()
        {
            if (_clusterRect == null || _safeRoot == null || _presenter == null) return;
            var safe = _safeRoot.rect;
            if (safe.width <= 10f || safe.height <= 10f) return;

            var rightAnchor = 0.74f;
            var deckPanel = _presenter.TutorialDeckPanelRect;
            if (deckPanel != null && deckPanel.gameObject.activeInHierarchy)
            {
                var bounds = ToSafeBounds(deckPanel, null);
                var normalizedLeft = (bounds.xMin - 14f - safe.xMin) / safe.width;
                rightAnchor = Mathf.Clamp(normalizedLeft, 0.56f, 0.96f);
            }

            var topAnchor = 0.165f;
            for (var i = 0; i < _presenter.TutorialOfferRects.Count; i++)
            {
                var art = _presenter.GetTutorialOfferArtwork(i);
                var rect = art != null ? art.rectTransform : _presenter.TutorialOfferRects[i];
                if (rect == null || !rect.gameObject.activeInHierarchy) continue;
                var b = ToSafeBounds(rect, art);
                if (b.width <= 1f || b.height <= 1f) continue;
                var ceiling = (b.yMin - 10f - safe.yMin) / safe.height;
                topAnchor = Mathf.Min(topAnchor, Mathf.Clamp(ceiling, 0.115f, 0.165f));
            }

            PlaceRect(_clusterRect, new Vector2(0.015f, 0.012f), new Vector2(rightAnchor, Mathf.Max(0.12f, topAnchor)));
        }

        private void SetRerollHighlightVisible(bool visible)
        {
            if (_rerollHighlightRect == null) return;
            var canShow = visible && _presenter != null && _presenter.TutorialRerollButtonRect != null;
            _rerollHighlightRect.gameObject.SetActive(canShow);
            if (canShow) RefreshRerollHighlight();
        }

        private void RefreshRerollHighlight()
        {
            if (_rerollHighlightRect == null || _presenter == null || _safeRoot == null) return;
            var reroll = _presenter.TutorialRerollButtonRect;
            if (reroll == null || !reroll.gameObject.activeInHierarchy || DeckCardPreviewOverlay.IsAnyVisible)
            {
                _rerollHighlightRect.gameObject.SetActive(false);
                return;
            }

            Canvas.ForceUpdateCanvases();
            var b = ToSafeBounds(reroll, null);
            if (b.width > 1f && b.height > 1f)
            {
                _rerollHighlightRect.anchorMin = _rerollHighlightRect.anchorMax = _safeRoot.pivot;
                _rerollHighlightRect.anchoredPosition = b.center;
                _rerollHighlightRect.sizeDelta = b.size + new Vector2(14f, 14f);
            }
            if (_rerollHighlightGroup != null)
            {
                _rerollHighlightGroup.alpha = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 4f);
            }
        }

        private void BuildHighlightFrame()
        {
            const int size = 16;
            _frameTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "FirstRealDeckRerollFrame",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var border = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                    pixels[y * size + x] = border ? Color.white : Color.clear;
                }
            }
            _frameTexture.SetPixels(pixels);
            _frameTexture.Apply(false, true);
            _frameSprite = Sprite.Create(_frameTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
            _frameSprite.hideFlags = HideFlags.DontSave;

            var go = new GameObject("RerollGuideHighlight", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            if (!UnityEngine.Application.isPlaying) go.hideFlags = HideFlags.DontSave;
            _rerollHighlightRect = (RectTransform)go.transform;
            _rerollHighlightRect.SetParent(_safeRoot, false);
            _rerollHighlightGroup = go.GetComponent<CanvasGroup>();
            _rerollHighlightGroup.blocksRaycasts = false;
            _rerollHighlightGroup.interactable = false;
            var img = go.GetComponent<Image>();
            img.sprite = _frameSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.42f, 1f, 0.30f, 0.96f);
            img.raycastTarget = false;
            go.SetActive(false);
        }

        private Rect ToSafeBounds(RectTransform source, Image artwork)
        {
            var local = artwork != null
                ? Hand.HandCardStatOverlayLayout.CalculateRenderedSpriteRect(artwork)
                : source.rect;
            var srcCam = EventCameraFor(source);
            var dstCam = EventCameraFor(_safeRoot);
            var bl = ScreenToSafe(source, local.min, srcCam, dstCam);
            var tr = ScreenToSafe(source, local.max, srcCam, dstCam);
            return Rect.MinMaxRect(Mathf.Min(bl.x, tr.x), Mathf.Min(bl.y, tr.y), Mathf.Max(bl.x, tr.x), Mathf.Max(bl.y, tr.y));
        }

        private Vector2 ScreenToSafe(RectTransform source, Vector2 localPt, Camera srcCam, Camera dstCam)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(srcCam, source.TransformPoint(localPt));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_safeRoot, screen, dstCam, out var pt);
            return pt;
        }

        private static Camera EventCameraFor(RectTransform rect)
        {
            var canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (!UnityEngine.Application.isPlaying) go.hideFlags = HideFlags.DontSave;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            PlaceRect(rect, min, max);
            return rect;
        }

        private static void PlaceRect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Text CreateLabel(Transform parent, string name, string content, int size, Color color, TextAnchor anchor)
        {
            var label = CreateRect(parent, name, Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
            NoticeTheme.Text(label, size);
            if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = content;
            label.color = color;
            label.alignment = anchor;
            label.raycastTarget = false;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        private void OnDestroy()
        {
            if (_canvas != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_canvas.gameObject);
                else DestroyImmediate(_canvas.gameObject);
            }
            if (_frameSprite != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_frameSprite);
                else DestroyImmediate(_frameSprite);
            }
            if (_frameTexture != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_frameTexture);
                else DestroyImmediate(_frameTexture);
            }
        }
    }
}
