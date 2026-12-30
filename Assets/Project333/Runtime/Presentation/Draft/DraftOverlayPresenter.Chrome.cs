using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;
using Style = Project333.Runtime.Presentation.Startup.StartMenuStyle;

namespace Project333.Runtime.Presentation.Draft
{
    public sealed partial class DraftOverlayPresenter
    {
        public const string BottomCandlesLeftName = "BottomCandlesLeft";
        public const string BottomCandlesRightName = "BottomCandlesRight";
        private const string BottomCandlesResourcePath = "Project333/UI/DeckBottomCandles";
        // Extracted 176x163 sprite from 1672x941 DeckLibrary.png (solid candle+saucer bounds: x=22..149, y=24..134 top-down).
        private const float BottomCandleBaseWidth = 176f * (1920f / 1672f);
        private const float BottomCandleBaseHeight = 163f * (1080f / 941f);
        private const float BottomCandleSolidLeftFrac = 22f / 176f;
        private const float BottomCandleSolidRightFrac = 150f / 176f;
        private const float BottomCandleSolidBottomFrac = 28f / 163f;
        private const float BottomCandleSolidTopFrac = 139f / 163f;
        private const float BottomCandleSolidHeightRef =
            BottomCandleBaseHeight * (BottomCandleSolidTopFrac - BottomCandleSolidBottomFrac);

        private Material _candlelight;
        private Material _bottomCandlelightLeft;
        private Material _bottomCandlelightRight;
        private Image _library, _bottomCandlesLeft, _bottomCandlesRight, _scrollThumb, _topFade, _bottomFade, _preview;
        private RectTransform _notice;
        private Button _retry;
        private Text _noticeText, _retryLabel, _exitLabel;
        private bool _dayReset, _hasError;
        private float _rerollStart = -10, _completedAt = -10;
        private readonly int[] _counts = new int[8];
        public bool HasDeckError => _hasError;

        private void ResetDeckChrome()
        {
            ClearDeckNotice();
            ClearCurvePreview();
            _completedAt = -10;
            if (_optionsRoot != null && _optionsRoot.TryGetComponent<CanvasGroup>(out var group)) group.alpha = 1;
            if (_deckBuildingVisualVersion < 1 || _library != null || _rootRectTransform == null) return;
            var root = _rootRectTransform;
            _library = Style.Decoration(root,"Library",Vector2.one*.5f,Vector2.zero, Vector2.one,
                Resources.Load<Sprite>("Project333/UI/DeckLibrary"),Color.white);
            _library.transform.SetAsFirstSibling();
            SetRegion(_library.rectTransform,0,0,1,1);
            _library.preserveAspect = false;
            var shader = Resources.Load<Shader>("Project333/UI/DeckCandlelight");
            if (_library.sprite != null && shader != null && shader.isSupported)
            {
                _candlelight = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                _library.material = _candlelight;
            }
            EnsureBottomCandles(root, shader);
            RefreshBottomCandleLayout();
            if (_deckPanelRectTransform != null)
            {
                Style.Frame(_deckPanelRectTransform.GetComponent<Image>());
                var bar = _deckPanelRectTransform.Find("DeckHeadingBar");
                if (bar != null) bar.gameObject.SetActive(false);
            }
            Fit(_titleText, 18);
            Fit(_statusText, 14);
            FitHeader();
            if (_deckListScrollRect == null) return;
            var view = _deckListScrollRect.viewport;
            if (view == null) return;
            _scrollThumb = Style.Decoration(view,"ScrollPosition",Vector2.one,new Vector2(-3,0),new Vector2(4,64),null,Style.Gold);
            _scrollThumb.rectTransform.pivot = new Vector2(.5f,1);
            _topFade = Fade(view,true);
            _bottomFade = Fade(view,false);
            RefreshScrollCue();
        }

        private void EnsureBottomCandles(RectTransform root, Shader shader)
        {
            var candleSprite = Resources.Load<Sprite>(BottomCandlesResourcePath);
            if (candleSprite == null || root == null) return;

            _bottomCandlesLeft = CreateBottomCandleImage(root, BottomCandlesLeftName, candleSprite, shader, 0f, ref _bottomCandlelightLeft);
            _bottomCandlesRight = CreateBottomCandleImage(root, BottomCandlesRightName, candleSprite, shader, 2.35f, ref _bottomCandlelightRight);

            if (_library != null) _library.transform.SetAsFirstSibling();
            if (_bottomCandlesLeft != null) _bottomCandlesLeft.transform.SetSiblingIndex(1);
            if (_bottomCandlesRight != null) _bottomCandlesRight.transform.SetSiblingIndex(2);
        }

        private static Image CreateBottomCandleImage(
            RectTransform root,
            string name,
            Sprite sprite,
            Shader shader,
            float phaseOffset,
            ref Material material)
        {
            var image = Style.Decoration(root, name, Vector2.zero, Vector2.zero,
                new Vector2(BottomCandleBaseWidth, BottomCandleBaseHeight), sprite, Color.white);
            image.gameObject.hideFlags = HideFlags.DontSave;
            image.preserveAspect = false;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            if (shader != null && shader.isSupported)
            {
                if (material == null)
                {
                    material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    material.EnableKeyword("DECK_BOTTOM_CANDLE");
                }
                material.SetFloat("_PhaseOffset", phaseOffset);
                image.material = material;
            }

            return image;
        }

        private void RefreshBottomCandleLayout()
        {
            if (_rootRectTransform == null || (_bottomCandlesLeft == null && _bottomCandlesRight == null)) return;
            var rootRect = _rootRectTransform.rect;
            if (rootRect.width <= 1f || rootRect.height <= 1f) return;

            var referenceWidth = Mathf.Max(1f, _referenceResolution.x);
            var referenceHeight = Mathf.Max(1f, _referenceResolution.y);
            var layoutScale = Mathf.Max(
                0.1f,
                Mathf.Min(rootRect.width / referenceWidth, rootRect.height / referenceHeight));
            var rightPadding = Mathf.Max(0f, _deckPanelRightPadding) * layoutScale;
            var deckPanelWidth = ResolveDeckPanelWidth(layoutScale, rootRect);
            var deckPanelLeft = rootRect.xMax - rightPadding - deckPanelWidth;
            var optionScale = _baseScale > 0.05f ? _baseScale : layoutScale;
            var cardHeight = Mathf.Max(1f, _cardSize.y) * optionScale;
            var optionCenterY = _optionVerticalOffset * layoutScale;
            var cardBottomFromBottom = (optionCenterY - cardHeight * 0.5f) - rootRect.yMin;

            ApplyBottomCandleLayout(layoutScale, rootRect, deckPanelLeft, cardBottomFromBottom);
        }

        private void ApplyBottomCandleLayout(float layoutScale, Rect rootRect, float deckPanelLeft, float cardBottomFromBottom)
        {
            if (_bottomCandlesLeft == null && _bottomCandlesRight == null) return;

            var maxHeightScale = cardBottomFromBottom > 24f
                ? (cardBottomFromBottom - 12f) / BottomCandleSolidHeightRef
                : layoutScale;
            var candleScale = Mathf.Clamp(Mathf.Min(layoutScale, maxHeightScale), 0.25f, layoutScale);

            var spriteW = BottomCandleBaseWidth * candleScale;
            var spriteH = BottomCandleBaseHeight * candleScale;
            var solidLeftPad = spriteW * BottomCandleSolidLeftFrac;
            var solidBottomPad = spriteH * BottomCandleSolidBottomFrac;
            var solidHeight = spriteH * (BottomCandleSolidTopFrac - BottomCandleSolidBottomFrac);
            var bottomMargin = Mathf.Min(14f * candleScale, Mathf.Max(4f, cardBottomFromBottom - solidHeight - 6f));

            if (_bottomCandlesLeft != null)
            {
                var leftRect = _bottomCandlesLeft.rectTransform;
                leftRect.anchorMin = Vector2.zero;
                leftRect.anchorMax = Vector2.zero;
                leftRect.pivot = Vector2.zero;
                leftRect.localScale = Vector3.one;
                leftRect.sizeDelta = new Vector2(spriteW, spriteH);
                var leftMargin = 12f * candleScale;
                leftRect.anchoredPosition = new Vector2(leftMargin - solidLeftPad, bottomMargin - solidBottomPad);
            }

            if (_bottomCandlesRight != null)
            {
                var rightRect = _bottomCandlesRight.rectTransform;
                rightRect.anchorMin = Vector2.zero;
                rightRect.anchorMax = Vector2.zero;
                rightRect.pivot = Vector2.zero;
                // Mirror horizontally so the tallest candle frames DeckPanel's left edge and slopes away from DraftOption_2's stars.
                rightRect.localScale = new Vector3(-1f, 1f, 1f);
                rightRect.sizeDelta = new Vector2(spriteW, spriteH);
                var deckPanelLeftFromLeft = deckPanelLeft - rootRect.xMin;
                rightRect.anchoredPosition = new Vector2(deckPanelLeftFromLeft + solidLeftPad, bottomMargin - solidBottomPad);
            }
        }

        private void DestroyCandlelightMaterials()
        {
            DestroyRuntimeMaterial(ref _candlelight);
            DestroyRuntimeMaterial(ref _bottomCandlelightLeft);
            DestroyRuntimeMaterial(ref _bottomCandlelightRight);
        }

        private static void DestroyRuntimeMaterial(ref Material material)
        {
            if (material == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
            material = null;
        }

        private void FitHeader()
        {
            if (_library == null) return;
            foreach (var label in new[] { _titleText, _statusText })
            {
                if (label == null) continue;
                var rect = label.rectTransform;
                rect.anchorMin = new Vector2(0,rect.anchorMin.y);
                rect.anchorMax = new Vector2(1,rect.anchorMax.y);
                rect.offsetMin = new Vector2(IsModeBadgeVisible ? 404 : 140,rect.offsetMin.y);
                rect.offsetMax = new Vector2(-420,rect.offsetMax.y);
            }
        }

        private static void Fit(Text text, int minimum)
        {
            if (text == null) return;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = Mathf.Min(minimum,text.fontSize);
            text.resizeTextForBestFit = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private static Image Fade(RectTransform parent, bool top)
        {
            var fade = CreateSummaryImage(top ? "Above" : "Below",parent,Color.clear);
            var rect = fade.rectTransform;
            SetRegion(rect,0,top?1:0, .98f,top?1:0);
            rect.pivot = new Vector2(.5f, top?1:0);
            rect.sizeDelta = new Vector2(0,18);
            for(int i=0;i<6;i++)
            {
                var band = CreateSummaryImage("Shade",rect,new Color(.06f,.1f,.16f,.11f*(top?i+1:6-i)));
                SetRegion(band.rectTransform,0,i/6f,1,(i+1)/6f);
            }
            return fade;
        }

        private void RefreshScrollCue()
        {
            if (_scrollThumb == null || _deckListScrollRect.content == null) return;
            var h = _deckListScrollRect.viewport.rect.height;
            var total = _deckListScrollRect.content.rect.height;
            var overflow = total > h+1 && h > 1;
            var t = overflow ? Mathf.Clamp01(_deckListScrollRect.content.anchoredPosition.y/(total-h)) : 0;
            _topFade.gameObject.SetActive(t > .001f);
            _bottomFade.gameObject.SetActive(overflow && t < .999f);
            _scrollThumb.enabled = overflow;
            if (!overflow) return;
            var length = Mathf.Max(30,h*h/total);
            _scrollThumb.rectTransform.sizeDelta = new Vector2(4,length);
            _scrollThumb.rectTransform.anchoredPosition = new Vector2(-3,-t*(h-length));
        }

        private void PreviewCost(CardDefinitionAsset asset)
        {
            if (asset == null || _costBars.Count != 8 || _tutorialMode) return;
            var cost = asset.Cost;
            int index = Mathf.Clamp(cost.Mana + cost.Qi + cost.Power + cost.Gold,0,7);
            var track = (RectTransform)_costBars[index].transform.parent;
            if (_preview == null)
            {
                _preview = CreateSummaryImage("ProjectedCost",track,new Color(1,.9f,.45f,.55f));
                var rim = _preview.gameObject.AddComponent<Outline>();
                rim.effectColor = Style.Gold;
                rim.useGraphicAlpha = false;
                var border = CreateSummaryImage("Bucket",track,new Color(1,.9f,.45f,.15f));
                PackOpening.CardPackRoundedUiSprites.EnsureRoundedBorder(border.rectTransform,"Outline",Style.Gold);
                SetRegion(border.rectTransform,0,0,1,1);
                _previewTrack = border;
            }
            _previewTrack.transform.SetParent(track,false);
            _previewTrack.gameObject.SetActive(true);
            _preview.transform.SetParent(track,false);
            _preview.gameObject.SetActive(true);
            var max = Mathf.Max(Mathf.Max(_counts),_counts[index]+1);
            for(int i=0;i<8;i++) _costBars[i].rectTransform.anchorMax = new Vector2(1,_counts[i]/(float)max);
            SetRegion(_preview.rectTransform,0,_counts[index]/(float)max,1,(_counts[index]+1)/(float)max);
        }

        private Image _previewTrack;
        private void ClearCurvePreview()
        {
            if (_preview == null || !_preview.gameObject.activeSelf) return;
            _previewTrack.gameObject.SetActive(false);
            _preview.gameObject.SetActive(false);
            var max = Mathf.Max(1,Mathf.Max(_counts));
            for(int i=0;i<8;i++) _costBars[i].rectTransform.anchorMax = new Vector2(1,_counts[i]==0?0:Mathf.Max(.08f,_counts[i]/(float)max));
        }

        private void StartRerollMotion()
        {
            _rerollStart = Time.unscaledTime;
        }

        private void CelebrateDeck()
        {
            ClearCurvePreview();
            _completedAt = Time.unscaledTime;
            _titleText.text = After333Localization.T("draft.complete_banner");
            _titleText.color = Style.Gold;
            _statusText.text = string.Empty;
            if (_deckPanelTitleText != null) _deckPanelTitleText.color = Style.Gold;
        }

        private void TickDeckChrome()
        {
            RefreshScrollCue();
            if (_optionsRoot == null) return;
            float elapsed = Time.unscaledTime - _rerollStart;
            if (_rerollStart >= 0)
            {
                float t = Mathf.Clamp01(elapsed/.36f);
                if (_rerollIcon != null) _rerollIcon.rectTransform.localRotation = Quaternion.Euler(0,0,-360*t);
                if (_rerollLabel != null) _rerollLabel.transform.localScale = Vector3.one * (1+.12f*Mathf.Sin(t*Mathf.PI));
                if (t>=1) _rerollStart = -10;
            }
            if (_completedAt < 0 && _rerollStart < 0 && !_moving) return;
            var group = _optionsRoot.GetComponent<CanvasGroup>();
            if (group == null) group = _optionsRoot.gameObject.AddComponent<CanvasGroup>();
            _moving = _rerollStart >= 0 || _completedAt >= 0;
            float fade = _completedAt >= 0 ? Mathf.SmoothStep(0,1,(Time.unscaledTime-_completedAt)/.48f) :
                _rerollBusy && _rerollStart>=0 ? Mathf.Clamp01(elapsed/.15f)*.6f : 0;
            group.alpha = 1-fade;
            if (fade == 0 && _baseScale > 0) _optionsRoot.localScale = Vector3.one*_baseScale;
            if (!_moving || fade == 0) return;
            if (_baseScale > 0) _optionsRoot.localScale = Vector3.one*(_baseScale*(1-.13f*fade));
        }
        private float _baseScale;
        private bool _moving;

        public void SetResetWarning(double seconds)
        {
            if (_modeBadgeDetail != null) _modeBadgeDetail.color = seconds<=60 ? new Color(1,.32f,.3f) :
                seconds<=300 ? Style.Gold : SummaryTextColor;
        }

        private void ClearDeckNotice()
        {
            if (_notice != null) _notice.gameObject.SetActive(false);
            _dayReset = _hasError = false;
        }

        public void ShowNetworkError(string message) => ShowDeckNotice(message,false);
        public void ShowDayReset() => ShowDeckNotice(After333Localization.T("draft.day_new"),true);

        private void ShowDeckNotice(string message,bool reset)
        {
            ShowValidationMessage(message);
            _hasError = true;
            _dayReset = reset;
            if (_notice == null)
            {
                var face = Style.Decoration(_rootRectTransform,"StateNotice",Vector2.one*.5f,Vector2.zero,new Vector2(830,330),null,Color.white);
                Style.Frame(face);
                face.color = new Color32(20,28,46,250);
                _notice = face.rectTransform;
                _noticeText = CreateSummaryText("Message",_notice,.46f,.95f,28,Color.white);
                SetRegion(_noticeText.rectTransform,.06f,.46f,.94f,.93f);
                Fit(_noticeText,18);
                _retry = NoticeButton("Retry",-165,out _retryLabel);
                _retry.onClick.AddListener(() =>
                {
                    if (_host is DraftSceneController controller && !_dayReset && _retry.interactable)
                    {
                        _retry.interactable = false;
                        controller.RetryDeckState();
                    }
                });
                NoticeButton("Leave",185,out _exitLabel).onClick.AddListener(NotifyBackButtonClicked);
            }
            _notice.gameObject.SetActive(true);
            _notice.SetAsLastSibling();
            _notice.anchoredPosition = new Vector2(-_deckPanelRectTransform.rect.width*.5f,0);
            _notice.sizeDelta = new Vector2(Mathf.Clamp(_rootRectTransform.rect.width-_deckPanelRectTransform.rect.width-60,680,830),330);
            _retry.interactable = true;
            _retry.gameObject.SetActive(!reset);
            _exitLabel.transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(reset?0:165,-78);
            _noticeText.text = message;
            _statusText.text = string.Empty;
            RefreshNoticeLabels();
        }

        private Button NoticeButton(string name,float x,out Text label)
        {
            var face = Style.Decoration(_notice,name,Vector2.one*.5f,new Vector2(x,-78),new Vector2(300,82),null,Color.white);
            Style.Frame(face);
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            Style.PressTint(button);
            label = CreateSummaryText("Label",face.rectTransform,0,1,26,Style.Gold);
            return button;
        }

        private void RefreshNoticeLabels()
        {
            if (!_hasError) return;
            if (_shownDraftCardIds.Length == 0)
            {
                _deckListText.text = string.Empty;
                if (_deckSummaryRoot != null) _deckSummaryRoot.gameObject.SetActive(false);
                _deckPanelTitleText.text = After333Localization.T("draft.deck_title");
            }
            _retryLabel.text = After333Localization.T("draft.retry_state");
            _exitLabel.text = After333Localization.T(IsModeBadgeVisible || _dayReset || (_host is DraftSceneController host && host.IsDailyDungeonModeActive) ? "draft.to_daily":"draft.back_to_start");
            if (_dayReset)
            {
                _titleText.text = After333Localization.T("draft.day_reset");
                _noticeText.text = After333Localization.T("draft.day_new");
            }
            else _noticeText.text = After333Localization.Relocalize(_noticeText.text,"draft.","daily.","error.");
        }
    }
}
