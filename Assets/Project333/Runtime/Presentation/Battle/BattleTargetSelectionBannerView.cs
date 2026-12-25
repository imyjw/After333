using System;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    public enum BattleTargetSelectionKind
    {
        None = 0,
        Deploy = 1,
        Active = 2,
    }

    /// <summary>
    /// Persistent battlefield-center guidance banner displayed while the player is choosing a target
    /// for a Deploy or Active effect. Stays visible until a legal target is chosen or selection is
    /// cancelled by clicking/tapping anywhere outside legal targets.
    /// Non-raycasted so it never blocks board tiles or background cancellation clicks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleTargetSelectionBannerView : MonoBehaviour
    {
        public const string BannerObjectName = "BattleTargetSelectionBanner";
        public const float DefaultBannerWidth = 460f;
        public const float MinBannerWidth = 280f;
        public const float MaxBannerWidth = 520f;
        public const float BannerHeight = 138f;
        public const float CenterGapHorizontalMargin = 36f;
        public const float CenterAnchorY = 0.52f;
        private const int BannerSortingOrder = 420;

        private static readonly Color32 DeployOutline = new Color32(10, 7, 4, 255);
        private static readonly Color32 DeployRimMain = new Color32(236, 186, 72, 255);
        private static readonly Color32 DeployRimHighlight = new Color32(255, 236, 158, 255);
        private static readonly Color32 DeployRimShadow = new Color32(142, 94, 26, 255);
        private static readonly Color32 DeployInnerTrench = new Color32(34, 24, 12, 245);
        private static readonly Color32 DeployFillTop = new Color32(24, 34, 46, 238);
        private static readonly Color32 DeployFillBottom = new Color32(12, 20, 30, 244);
        private static readonly Color DeployTitleColor = new Color(1f, 0.87f, 0.45f, 1f);

        private static readonly Color32 ActiveOutline = new Color32(4, 11, 16, 255);
        private static readonly Color32 ActiveRimMain = new Color32(54, 214, 214, 255);
        private static readonly Color32 ActiveRimHighlight = new Color32(148, 248, 246, 255);
        private static readonly Color32 ActiveRimShadow = new Color32(24, 118, 130, 255);
        private static readonly Color32 ActiveInnerTrench = new Color32(10, 40, 48, 245);
        private static readonly Color32 ActiveFillTop = new Color32(14, 44, 54, 238);
        private static readonly Color32 ActiveFillBottom = new Color32(8, 24, 34, 244);
        private static readonly Color ActiveTitleColor = new Color(0.54f, 0.96f, 0.96f, 1f);

        private static readonly Color BodyTextColor = new Color(0.96f, 0.95f, 0.90f, 1f);
        private static readonly Color CancelHintColor = new Color(0.62f, 0.76f, 0.82f, 0.92f);

        private static Sprite s_deployFrameSprite;
        private static Sprite s_activeFrameSprite;

        private RectTransform _parentRect;
        private RectTransform _bannerRect;
        private Image _frameImage;
        private TMP_Text _titleText;
        private TMP_Text _bodyText;
        private TMP_Text _cancelHintText;
        private BoardPresenter _boardPresenter;

        private BattleTargetSelectionKind _currentKind = BattleTargetSelectionKind.None;
        private string _currentCardId = string.Empty;
        private string _currentFallbackName = string.Empty;
        private bool _languageSubscribed;
        private Vector2 _lastParentSize = new Vector2(-1f, -1f);

        public bool IsVisible => gameObject.activeSelf && _currentKind != BattleTargetSelectionKind.None;
        public BattleTargetSelectionKind CurrentKind => _currentKind;
        public string CurrentCardId => _currentCardId;
        public RectTransform BannerRect => _bannerRect;
        public string TitleTextValue => _titleText != null ? _titleText.text : string.Empty;
        public string BodyTextValue => _bodyText != null ? _bodyText.text : string.Empty;
        public string CancelHintTextValue => _cancelHintText != null ? _cancelHintText.text : string.Empty;

        public static BattleTargetSelectionBannerView Create(Transform parent, BoardPresenter boardPresenter)
        {
            if (parent == null)
            {
                return null;
            }

            var existing = parent.Find(BannerObjectName);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(
                    BannerObjectName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Canvas),
                    typeof(BattleTargetSelectionBannerView));
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
            }

            var view = go.GetComponent<BattleTargetSelectionBannerView>() ?? go.AddComponent<BattleTargetSelectionBannerView>();
            view.Initialize(parent as RectTransform, boardPresenter);
            return view;
        }

        public static string ResolveTitle(BattleTargetSelectionKind kind, string cardId, string fallbackDisplayName = null)
        {
            var cardName = After333Localization.ResolveUiCardName(cardId, fallbackDisplayName);
            if (kind == BattleTargetSelectionKind.Active)
            {
                return After333Localization.Tf("battle.target_select_title_active", cardName);
            }

            return After333Localization.Tf("battle.target_select_title_deploy", cardName);
        }

        public static string ResolveBody(BattleTargetSelectionKind kind, string cardId)
        {
            if (kind == BattleTargetSelectionKind.Deploy)
            {
                switch (DeployRules.GetEffectKind(cardId))
                {
                    case DeployEffectKind.TargetedUnitOrMasterPhysicalDamage:
                        return After333Localization.Tf(
                            "battle.target_select_body_deploy_damage",
                            DeployRules.GetDamageAmount(cardId));
                    case DeployEffectKind.TargetedUnitGrantRevive:
                        return After333Localization.T("battle.target_select_body_deploy_revive");
                    default:
                        return After333Localization.T("battle.deploy_select");
                }
            }

            if (kind == BattleTargetSelectionKind.Active)
            {
                if (string.Equals(cardId, GigaFactoryRules.CardId, StringComparison.Ordinal))
                {
                    return After333Localization.T("battle.giga_select");
                }

                return After333Localization.T("battle.target_select_body_active_generic");
            }

            return string.Empty;
        }

        public static string ResolveCancelHint() => After333Localization.T("battle.target_select_cancel_hint");

        private void Initialize(RectTransform parentRect, BoardPresenter boardPresenter)
        {
            _parentRect = parentRect;
            _boardPresenter = boardPresenter;
            _bannerRect = (RectTransform)transform;

            var canvas = GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = BannerSortingOrder;
            }

            _frameImage = GetComponent<Image>();
            _frameImage.type = Image.Type.Sliced;
            _frameImage.pixelsPerUnitMultiplier = 0.5f;
            _frameImage.color = Color.white;
            _frameImage.raycastTarget = false;

            _titleText = EnsureLabel("Title", 25f, FontStyles.Bold, DeployTitleColor, 0f, 38f, 32f);
            _bodyText = EnsureLabel("Body", 22f, FontStyles.Normal, BodyTextColor, 0f, -1f, 50f);
            _cancelHintText = EnsureLabel("CancelHint", 16f, FontStyles.Normal, CancelHintColor, 0f, -43f, 24f);

            _bannerRect.anchorMin = new Vector2(0.5f, CenterAnchorY);
            _bannerRect.anchorMax = new Vector2(0.5f, CenterAnchorY);
            _bannerRect.pivot = new Vector2(0.5f, 0.5f);
            _bannerRect.anchoredPosition = Vector2.zero;
            _bannerRect.sizeDelta = new Vector2(DefaultBannerWidth, BannerHeight);

            gameObject.SetActive(false);
        }

        public void Show(BattleTargetSelectionKind kind, string cardId, string fallbackDisplayName = null)
        {
            if (kind == BattleTargetSelectionKind.None)
            {
                Hide();
                return;
            }

            _currentKind = kind;
            _currentCardId = cardId ?? string.Empty;
            _currentFallbackName = fallbackDisplayName ?? string.Empty;
            EnsureLanguageSubscribed();
            ApplyThemeAndContent();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            UpdateLayout(force: true);
        }

        public void Hide()
        {
            _currentKind = BattleTargetSelectionKind.None;
            _currentCardId = string.Empty;
            _currentFallbackName = string.Empty;
            UnsubscribeLanguage();
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!IsVisible)
            {
                return;
            }

            UpdateLayout(force: false);
        }

        private void OnDisable() => UnsubscribeLanguage();
        private void OnDestroy() => UnsubscribeLanguage();

        private void EnsureLanguageSubscribed()
        {
            if (_languageSubscribed) return;
            After333Localization.LanguageChanged += HandleLanguageChanged;
            _languageSubscribed = true;
        }

        private void UnsubscribeLanguage()
        {
            if (!_languageSubscribed) return;
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            _languageSubscribed = false;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (!IsVisible) return;
            ApplyThemeAndContent();
            UpdateLayout(force: true);
        }

        private void ApplyThemeAndContent()
        {
            var isDeploy = _currentKind == BattleTargetSelectionKind.Deploy;
            if (_frameImage != null)
            {
                _frameImage.sprite = isDeploy ? GetDeployFrameSprite() : GetActiveFrameSprite();
            }

            if (_titleText != null)
            {
                _titleText.color = isDeploy ? DeployTitleColor : ActiveTitleColor;
                _titleText.text = ResolveTitle(_currentKind, _currentCardId, _currentFallbackName);
            }

            if (_bodyText != null)
            {
                _bodyText.text = ResolveBody(_currentKind, _currentCardId);
            }

            if (_cancelHintText != null)
            {
                _cancelHintText.text = ResolveCancelHint();
            }
        }

        public void UpdateLayout(bool force)
        {
            if (_bannerRect == null) return;
            var parentSize = _parentRect != null ? _parentRect.rect.size : new Vector2(1920f, 1080f);
            if (!force && (parentSize - _lastParentSize).sqrMagnitude < 0.25f)
            {
                return;
            }

            _lastParentSize = parentSize;
            float width = DefaultBannerWidth;
            float centerX = 0f;

            if (_boardPresenter != null &&
                _parentRect != null &&
                _boardPresenter.TryGetPlayerTilesRightEdgeWorldPosition(out var leftWorld) &&
                _boardPresenter.TryGetOpponentTilesLeftEdgeWorldPosition(out var rightWorld))
            {
                var leftLocal = _parentRect.InverseTransformPoint(leftWorld).x;
                var rightLocal = _parentRect.InverseTransformPoint(rightWorld).x;
                var gap = rightLocal - leftLocal;
                if (gap > 120f)
                {
                    width = Mathf.Clamp(gap - CenterGapHorizontalMargin, MinBannerWidth, MaxBannerWidth);
                    centerX = (leftLocal + rightLocal) * 0.5f;
                }
            }
            else if (parentSize.x > 1f)
            {
                width = Mathf.Clamp(parentSize.x * 0.28f, MinBannerWidth, MaxBannerWidth);
            }

            _bannerRect.anchorMin = new Vector2(0.5f, CenterAnchorY);
            _bannerRect.anchorMax = new Vector2(0.5f, CenterAnchorY);
            _bannerRect.pivot = new Vector2(0.5f, 0.5f);
            _bannerRect.sizeDelta = new Vector2(Mathf.Round(width), BannerHeight);
            _bannerRect.anchoredPosition = new Vector2(Mathf.Round(centerX), 0f);
        }

        private TMP_Text EnsureLabel(
            string childName,
            float fontSize,
            FontStyles fontStyle,
            Color color,
            float offsetX,
            float offsetY,
            float height)
        {
            var existing = transform.Find(childName);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
            }

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(22f, 0f);
            rt.offsetMax = new Vector2(-22f, 0f);
            rt.anchoredPosition = new Vector2(offsetX, offsetY);
            rt.sizeDelta = new Vector2(-44f, height);

            var tmp = go.GetComponent<TextMeshProUGUI>() ?? go.AddComponent<TextMeshProUGUI>();
            var font = CardFaceTmpResources.CardFontAsset;
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.fontSize = fontSize;
            tmp.fontStyle = fontStyle;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(12f, fontSize - 7f);
            tmp.fontSizeMax = fontSize;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Sprite GetDeployFrameSprite()
        {
            if (s_deployFrameSprite != null) return s_deployFrameSprite;
            s_deployFrameSprite = BuildPixelFrameSprite(
                DeployOutline, DeployRimMain, DeployRimHighlight, DeployRimShadow,
                DeployInnerTrench, DeployFillTop, DeployFillBottom);
            return s_deployFrameSprite;
        }

        private static Sprite GetActiveFrameSprite()
        {
            if (s_activeFrameSprite != null) return s_activeFrameSprite;
            s_activeFrameSprite = BuildPixelFrameSprite(
                ActiveOutline, ActiveRimMain, ActiveRimHighlight, ActiveRimShadow,
                ActiveInnerTrench, ActiveFillTop, ActiveFillBottom);
            return s_activeFrameSprite;
        }

        private static Sprite BuildPixelFrameSprite(
            Color32 outline,
            Color32 rimMain,
            Color32 rimHighlight,
            Color32 rimShadow,
            Color32 innerTrench,
            Color32 fillTop,
            Color32 fillBottom)
        {
            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var clear = new Color32(0, 0, 0, 0);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Min(x, size - 1 - x);
                    var dy = Mathf.Min(y, size - 1 - y);
                    var corner = dx + dy;
                    Color32 c;
                    if (corner <= 1)
                    {
                        c = clear;
                    }
                    else if (dx == 0 || dy == 0 || corner == 2)
                    {
                        c = outline;
                    }
                    else if (dx == 1 || dy == 1 || corner == 3)
                    {
                        c = (y >= size - 3 || x <= 2) ? rimHighlight : (y <= 2 || x >= size - 3) ? rimShadow : rimMain;
                    }
                    else if (dx == 2 || dy == 2)
                    {
                        c = rimMain;
                    }
                    else if (dx == 3 || dy == 3)
                    {
                        c = innerTrench;
                    }
                    else
                    {
                        var t = Mathf.InverseLerp(4f, size - 5f, y);
                        c = Color32.Lerp(fillBottom, fillTop, t);
                    }

                    texture.SetPixel(x, y, c);
                }
            }

            texture.Apply(false, true);
            var sprite = Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(6f, 6f, 6f, 6f));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
