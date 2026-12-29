using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    // Landscape card window (user 2026-12-02): rarity background, two-tier triangle with the Idle animation
    // (or the spell image), level/affiliation, type-specific stat cells, effect box and the Level Up button.
    public sealed partial class OwnedCardsSceneController
    {
        public const string SpellDetailResourceFolder = "Project333/SpellDetail/";
        public const string LevelUpButtonReadyResourcePath = "Project333/OwnedCards/LevelUpButton_Ready";
        public const string LevelUpButtonPressedResourcePath = "Project333/OwnedCards/LevelUpButton_Pressed";
        public const string LevelUpButtonDisabledResourcePath = "Project333/OwnedCards/LevelUpButton_Disabled";
        public const string LevelUpButtonArrowResourcePath = "Project333/OwnedCards/LevelUpButton_Arrow";
        private const string ResourceIconFolder = "Project333/BattleUI/ResourceIcons/";
        private const string IdleStateName = "Idle";
        private const int MaxCostParts = 4;
        private const float StatGridTop = .892f;
        private const float StatRowHeight = .080f;
        private const float StatGap = .011f;
        private const float RightColumnMin = .49f;
        private const float RightColumnMax = .965f;
        private const float EffectBoxBottom = .272f;
        private const int WindowCornerRadius = 40;
        private const int WindowFrameThickness = 8;
        private const int WindowRimThickness = 3;
        // LevelUpButton_{Ready,Pressed,Disabled}.png (512x230, 9-sliced) has a 14 px transparent drop-shadow margin
        // around a 28 px rounded body, so ReadyGlow hugs the visible border at (14 - glowSpread) = -2.
        private const float LevelUpSpriteVisualInset = 14f;
        private const int LevelUpSpriteCornerRadius = 28;
        private const int LevelUpGlowSpread = 16;

        private static readonly Color DetailTextColor = new Color(1f, .98f, .93f, 1f);
        private static readonly Color DetailMutedTextColor = new Color(1f, .98f, .93f, .78f);
        private static readonly Color DetailCellColor = new Color(0f, 0f, 0f, .24f);
        private static readonly Color DetailBadgeColor = new Color(0f, 0f, 0f, .40f);
        private static readonly Color DetailProgressFillColor = new Color(1f, .83f, .3f, 1f);
        private static readonly Color DetailProgressCompleteColor = new Color(.36f, .9f, .48f, 1f);
        private static readonly Color DetailStarFilledColor = new Color(1f, .86f, .34f, 1f);
        private static readonly Color DetailStarEmptyColor = new Color(1f, .98f, .93f, .24f);
        private static readonly Color DetailShortageRedColor = new Color(1f, .42f, .42f, 1f);
        private static readonly Color DetailMetGreenColor = new Color(.48f, .98f, .60f, 1f);
        private static readonly Color LevelUpReadyColor = new Color(.72f, .16f, .15f, 1f);
        private static readonly Color LevelUpBlockedColor = new Color(.42f, .42f, .45f, 1f);
        private static readonly Color LevelUpArrowColor = new Color(1f, .83f, .3f, 1f);
        private static readonly Color LevelUpReadyIncreaseColor = new Color(.71f, 1f, .67f, 1f);
        private static readonly Color LevelUpReadyGoldColor = new Color(1f, .89f, .46f, 1f);
        // 2026-12-12 (CC-20261212-07): Stardust cost shown after the gold cost.
        private static readonly Color LevelUpReadyStardustColor = new Color(1f, .82f, .32f, 1f);

        private static readonly Dictionary<string, Sprite> s_spellDetailSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static Sprite s_levelUpReadySprite;
        private static Sprite s_levelUpPressedSprite;
        private static Sprite s_levelUpDisabledSprite;
        private static Sprite s_levelUpArrowSprite;
        private static bool s_levelUpSpritesLoaded;

        private OwnedCardDetailModel _detailModel;
        private Text _detailRarityText;
        private Image _detailRarityBadge;
        private RectTransform _detailTriangleRoot;
        private OwnedCardTriangleGraphic _detailOuterTriangle;
        private OwnedCardTriangleGraphic _detailInnerTriangle;
        private Image _detailIdleImage;
        private Animator _detailIdleAnimator;
        private SpriteRenderer _detailIdleSpriteRenderer;
        private Text _detailLevelText;
        private Text _detailAffiliationText;
        private RectTransform _detailCopyProgressRoot;
        private RectTransform _detailCopyProgressFill;
        private RectTransform _detailStatGrid;
        private readonly List<DetailStatCellView> _detailStatCells = new List<DetailStatCellView>();
        private RectTransform _detailEffectBox;
        private Image _detailWindowFrameOuter;
        private Image _detailWindowFrameInner;
        private Image _upgradeButtonFrame;
        private Image _upgradeReadyGlow;
        private Text _detailTypeText;
        private Project333.Runtime.Presentation.Draft.CardHoldPreview _detailHoldPreview;
        private OwnedCardsSwipeHandler _detailStageSwipe;
        private OwnedCardKeywordHoldPreview _detailKeywordHoldPreview;
        private RectTransform _detailLevelStarsRoot;
        private Text[] _detailLevelStars;
        private RectTransform _detailCopyProgressShimmer;
        private RectTransform _detailUpgradeWaveRoot;
        private Image _detailUpgradeWavePrimary;
        private Image _detailUpgradeWaveSecondary;
        private Image _detailUpgradeWaveGlow;
        private RectTransform _detailEffectScrollHint;
        private RectTransform _detailEffectScrollTopHint;
        private RectTransform _detailNoEffectContainer;
        private Text _detailNoEffectText;
        private RectTransform _upgradeReqStrip;
        private RectTransform _upgradeReqItemsGroup;
        private Text _upgradeReqCopiesText;
        private Text _upgradeReqGoldText;
        private Text _upgradeReqStardustText;
        private Text _upgradeReqMaxBadgeText;
        private Text _upgradeIncreaseText;
        private RectTransform _upgradeCostSpacer;
        private const int LevelUpDetailFontSize = 30;
        private const float LevelUpTitleBottom = .45f;
        private const float LevelUpTitleTop = .83f;
        private const float LevelUpTitleArrowSize = 30f; // user 2026-12-02
        private const float LevelUpGoldIconSize = 40f;
        private RectTransform _upgradeGoldRow;
        private Text _upgradeGoldText;
        private Text _upgradeStardustText;
        private RectTransform _upgradeStardustIcon;
        private RectTransform _upgradeArrowBadge;
        private Button _detailPreviousCardButton;
        private Button _detailNextCardButton;
        private Text _detailCloseButtonLabel;

        private void BuildDetailWindowLayout()
        {
            var panel = _detailPanelRoot;
            // Rounded window with a two-tone bezel (user 2026-12-02): the square offset outline is retired.
            var squareOutline = panel.GetComponent<Outline>();
            if (squareOutline != null) squareOutline.enabled = false;
            RoundCorners(panel, WindowCornerRadius);
            _detailWindowFrameInner = DetailFrame(panel, "WindowFrameInner", WindowFrameThickness,
                WindowCornerRadius - WindowFrameThickness, WindowRimThickness);
            _detailWindowFrameOuter = DetailFrame(panel, "WindowFrameOuter", 0f, WindowCornerRadius, WindowFrameThickness);
            // Soft depth: top-lit gradient on the window itself plus an inset shadow inside the bezel.
            GalleryComponent<OwnedCardVerticalGradient>(panel).Configure(.12f, .22f);
            var innerShadow = GalleryRect(panel, "WindowInnerShadow");
            StretchFull(innerShadow, WindowFrameThickness);
            innerShadow.SetAsFirstSibling();
            var innerShadowImage = GalleryComponent<Image>(innerShadow);
            innerShadowImage.raycastTarget = false;
            innerShadowImage.color = new Color(0f, 0f, 0f, .3f);
            OwnedCardRoundedSprites.ApplySliced(innerShadowImage,
                OwnedCardRoundedSprites.InnerShadow(WindowCornerRadius - WindowFrameThickness, 44));
            HideLegacyDetailObjects();

            // Left column: rarity, name, triangle + Idle/spell image, level, affiliation, owned copies.
            var badge = GalleryRect(panel, "RarityBadge");
            // Type chip and rarity badge sit side by side above the name (user 2026-12-02).
            Region(badge, .24f, .905f, .39f, .965f);
            _detailRarityBadge = GalleryComponent<Image>(badge);
            _detailRarityBadge.color = DetailBadgeColor;
            _detailRarityBadge.raycastTarget = false;
            RoundCorners(badge, 18);
            _detailRarityText = DetailLabel(badge, "RarityText", 22, TextAnchor.MiddleCenter);
            StretchFull(_detailRarityText.rectTransform, 2f);

            Region(_detailTitleText.rectTransform, .05f, .815f, .44f, .905f);
            GalleryText(_detailTitleText, 40, DetailTextColor, TextAnchor.MiddleCenter);
            _detailTitleText.resizeTextForBestFit = true;
            _detailTitleText.resizeTextMinSize = 24;
            _detailTitleText.resizeTextMaxSize = 40;
            AddTextShadow(_detailTitleText);

            _detailTriangleRoot = GalleryRect(panel, "TriangleStage");
            // Lowered to give breathing room under the title and allow 30% larger spell card artwork (user 2026-12-29).
            Region(_detailTriangleRoot, .07f, .252f, .42f, .768f);
            _detailOuterTriangle = Triangle(_detailTriangleRoot, "OuterTriangle", 0f, 0f, 1f, 1f);
            _detailInnerTriangle = Triangle(_detailTriangleRoot, "InnerTriangle", .19f, .04f, .81f, .62f);

            _detailUpgradeWaveRoot = GalleryRect(_detailTriangleRoot, "UpgradeWaveRoot");
            Region(_detailUpgradeWaveRoot, .1f, .02f, .9f, .82f);
            _detailUpgradeWaveGlow = CreateUpgradeWaveImage(_detailUpgradeWaveRoot, "WaveGlow", OwnedCardRoundedSprites.SoftEllipse(), new Color(1f, .84f, .32f, 0f));
            Region(_detailUpgradeWaveGlow.rectTransform, .12f, .05f, .88f, .45f);
            _detailUpgradeWavePrimary = CreateUpgradeWaveImage(_detailUpgradeWaveRoot, "WaveRingPrimary", OwnedCardRoundedSprites.SoftCircleRing(), new Color(1f, .89f, .45f, 0f));
            Region(_detailUpgradeWavePrimary.rectTransform, .15f, .1f, .85f, .8f);
            _detailUpgradeWaveSecondary = CreateUpgradeWaveImage(_detailUpgradeWaveRoot, "WaveRingSecondary", OwnedCardRoundedSprites.SoftCircleRing(), new Color(1f, .95f, .68f, 0f));
            Region(_detailUpgradeWaveSecondary.rectTransform, .2f, .14f, .8f, .74f);
            _detailUpgradeWaveRoot.gameObject.SetActive(false);

            _detailIdleShadow = GalleryRect(_detailTriangleRoot, "IdleGroundShadow");
            var groundShadow = GalleryComponent<Image>(_detailIdleShadow);
            groundShadow.sprite = OwnedCardRoundedSprites.SoftEllipse();
            groundShadow.type = Image.Type.Simple;
            groundShadow.color = new Color(0f, 0f, 0f, .38f);
            groundShadow.raycastTarget = false;
            var idle = GalleryRect(_detailTriangleRoot, "IdleVisual");
            Region(idle, .14f, .02f, .86f, .74f);
            _detailIdleImage = GalleryComponent<Image>(idle);
            _detailIdleImage.preserveAspect = true;
            _detailIdleImage.raycastTarget = false;

            if (_detailArtworkImage.transform.parent != _detailTriangleRoot)
                _detailArtworkImage.transform.SetParent(_detailTriangleRoot, false);
            // Spell card artwork scaled +30% in rendered size over previous (.82 * .455 = .3731 -> .940 * .516 = .4850 panel height; user 2026-12-29).
            Region(_detailArtworkImage.rectTransform, .05f, .010f, .95f, .950f);
            _detailArtworkImage.rectTransform.localScale = Vector3.one;
            _detailArtworkImage.preserveAspect = true;
            _detailArtworkImage.raycastTarget = false;
            // Draw order inside the stage: triangles, ground shadow, unit, spell image, upgrade wave, hold preview.
            _detailIdleShadow.SetAsLastSibling();
            idle.SetAsLastSibling();
            _detailArtworkImage.transform.SetAsLastSibling();
            _detailUpgradeWaveRoot.SetAsLastSibling();
            EnsureDetailHoldPreview();

            // Level text is kept hidden for legacy test state parity; only the 3-star display is shown (user 2026-12-28).
            _detailLevelText = DetailLabel(panel, "LevelText", 34, TextAnchor.MiddleCenter);
            Region(_detailLevelText.rectTransform, .05f, .230f, .44f, .244f);
            _detailLevelText.gameObject.SetActive(false);

            // Compacted & lowered bottom-left stack directly beneath TriangleStage (user 2026-12-29).
            _detailLevelStarsRoot = GalleryRect(panel, "LevelStars");
            Region(_detailLevelStarsRoot, .11f, .180f, .38f, .230f);
            var starsRow = GalleryComponent<HorizontalLayoutGroup>(_detailLevelStarsRoot);
            ConfigureIconRow(starsRow, 10f);
            _detailLevelStars = new Text[CardUpgradeRules.MaxLevel];
            for (var i = 0; i < CardUpgradeRules.MaxLevel; i++)
            {
                var star = DetailLabel(_detailLevelStarsRoot, "Star_" + i, 32, TextAnchor.MiddleCenter);
                star.text = "★";
                star.raycastTarget = false;
                var starLayout = GalleryComponent<LayoutElement>(star.rectTransform);
                starLayout.preferredWidth = 36f;
                starLayout.preferredHeight = 36f;
                _detailLevelStars[i] = star;
            }

            _detailAffiliationText = DetailLabel(panel, "AffiliationText", 24, TextAnchor.MiddleCenter);
            Region(_detailAffiliationText.rectTransform, .05f, .132f, .44f, .176f);

            Region(_detailOwnershipText.rectTransform, .07f, .088f, .42f, .130f);
            GalleryText(_detailOwnershipText, 21, DetailTextColor, TextAnchor.MiddleCenter);
            _detailOwnershipText.resizeTextForBestFit = false;
            _detailOwnershipText.supportRichText = false;
            AddTextShadow(_detailOwnershipText);
            _detailCopyProgressRoot = GalleryRect(panel, "CopyProgressBar");
            Region(_detailCopyProgressRoot, .10f, .048f, .39f, .082f);
            // Full-length track (100%) with a light outline, so the fill reads as a share of it.
            PaintCollectionPanel(_detailCopyProgressRoot, new Color(0f, 0f, 0f, .45f), false);
            RoundCorners(_detailCopyProgressRoot, 10);
            var trackOutline = DetailFrame(_detailCopyProgressRoot, "TrackOutline", 0f, 10, 2);
            trackOutline.color = new Color(1f, 1f, 1f, .55f);
            _detailCopyProgressFill = GalleryRect(_detailCopyProgressRoot, "Fill");
            Region(_detailCopyProgressFill, 0f, 0f, 0f, 1f, 3f);
            PaintCollectionPanel(_detailCopyProgressFill, DetailProgressFillColor, false);
            RoundCorners(_detailCopyProgressFill, 10);
            if (_detailCopyProgressFill.GetComponent<RectMask2D>() == null)
                _detailCopyProgressFill.gameObject.AddComponent<RectMask2D>();
            _detailCopyProgressShimmer = GalleryRect(_detailCopyProgressFill, "ProgressShimmer");
            var shimmerImage = GalleryComponent<Image>(_detailCopyProgressShimmer);
            shimmerImage.sprite = OwnedCardRoundedSprites.HorizontalShimmerBand();
            shimmerImage.type = Image.Type.Simple;
            shimmerImage.color = new Color(1f, 1f, 1f, .55f);
            shimmerImage.raycastTarget = false;
            GalleryComponent<OwnedCardProgressShimmer>(_detailCopyProgressShimmer);
            _detailCopyProgressShimmer.gameObject.SetActive(false);

            // Right column: card type chip, stat cells, scrolling effect box, Level Up button and status line.
            var typeChip = GalleryRect(panel, "CardTypeChip");
            Region(typeChip, .10f, .905f, .23f, .965f);
            PaintCollectionPanel(typeChip, DetailBadgeColor, false);
            RoundCorners(typeChip, 18);
            _detailTypeText = DetailLabel(typeChip, "TypeText", 22, TextAnchor.MiddleCenter);
            StretchFull(_detailTypeText.rectTransform, 2f);
            _detailStatGrid = GalleryRect(panel, "StatGrid");
            Region(_detailStatGrid, RightColumnMin, .54f, RightColumnMax, StatGridTop);
            EnsureDetailEffectBox(panel);
            BuildUpgradeRequirementsStrip(panel);
            BuildLevelUpButton();
            EnsureCopyPurchaseUi(panel);

            _detailStatusText = GalleryLabel(panel, "DetailStatusText", _statusText != null ? _statusText.text : string.Empty,
                16, DetailMutedTextColor, TextAnchor.MiddleCenter);
            Region(_detailStatusText.rectTransform, RightColumnMin, .003f, RightColumnMax, .04f);
            RefreshDetailStatusVisibility();

            var close = GalleryRect(panel, "CloseButton");
            Region(close, .885f, .905f, .965f, .97f);
            PaintCollectionPanel(close, DetailBadgeColor);
            RoundCorners(close, 16);
            _detailCloseButton = GalleryComponent<Button>(close);
            _detailCloseButton.targetGraphic = close.GetComponent<Image>();
            _detailCloseButton.onClick.RemoveListener(CloseCardDetailFromUi);
            _detailCloseButton.onClick.AddListener(CloseCardDetailFromUi);
            _detailCloseButtonLabel = GalleryLabel(close, "Label", After333Localization.T("common.close"), 23, DetailTextColor, TextAnchor.MiddleCenter);
            StretchFull(_detailCloseButtonLabel.rectTransform);

            _detailPreviousCardButton = DetailCardArrow(panel, "PreviousCardButton", "<", false);
            _detailPreviousCardButton.onClick.RemoveListener(ShowPreviousCardDetailFromUi);
            _detailPreviousCardButton.onClick.AddListener(ShowPreviousCardDetailFromUi);
            _detailNextCardButton = DetailCardArrow(panel, "NextCardButton", ">", true);
            _detailNextCardButton.onClick.RemoveListener(ShowNextCardDetailFromUi);
            _detailNextCardButton.onClick.AddListener(ShowNextCardDetailFromUi);
            RefreshDetailCardArrows();

            // The gallery re-runs this layout on every page render; keep the current card's colors and cells.
            ApplyDetailRarityColors(_detailModel != null ? _detailModel.Rarity : CardRarity.Common);
            RenderDetailStatCells(_detailModel?.StatCells ?? Array.Empty<OwnedCardStatCell>());
        }

        // Holding anywhere on the triangle stage (unit, building or spell image included) opens the shared
        // card long-press preview used by deck building/draft (user 2026-12-02). Off in the tutorial.
        private void EnsureDetailHoldPreview()
        {
            var area = GalleryRect(_detailTriangleRoot, "HoldPreviewArea");
            StretchFull(area);
            area.SetAsLastSibling();
            PaintCollectionPanel(area, Color.clear, true);
            _detailHoldPreview = GalleryComponent<Project333.Runtime.Presentation.Draft.CardHoldPreview>(area);
            _detailHoldPreview.Configure(
                () => _isCardDetailOpen && !IsTutorialCollectionMode && !IsCopyPurchasePopupOpen ? _selectedCardId : null,
                ShowDetailHoldPreview);
            // Stage 5 #27: horizontal swipe on left character stage switches prev/next card, disambiguated from tap & long-press.
            _detailStageSwipe = GalleryComponent<OwnedCardsSwipeHandler>(area);
            _detailStageSwipe.Configure(
                () => _isCardDetailOpen && !IsTutorialCollectionMode && !IsCopyPurchasePopupOpen && !RequestBusy,
                ShowNextCardDetailFromUi,
                ShowPreviousCardDetailFromUi,
                () => _detailHoldPreview?.CancelHold(),
                thresholdPx: 54f);
            // A short tap (not a hold or swipe) plays the unit's Attack once (user 2026-12-02).
            var tap = GalleryComponent<Button>(area);
            tap.transition = Selectable.Transition.None;
            tap.navigation = new Navigation { mode = Navigation.Mode.None };
            tap.targetGraphic = area.GetComponent<Image>();
            tap.onClick.RemoveListener(OnDetailStageTapped);
            tap.onClick.AddListener(OnDetailStageTapped);
        }

        private void OnDetailStageTapped()
        {
            if ((_detailHoldPreview != null && _detailHoldPreview.SuppressClick) ||
                (_detailStageSwipe != null && _detailStageSwipe.SuppressClick) ||
                IsCopyPurchasePopupOpen) return;
            PlayDetailTapAnimation();
        }

        private void ShowDetailHoldPreview(Component owner)
        {
            var cardAsset = ResolveCardAsset(_selectedCardId);
            if (cardAsset == null) return;
            CardDefinition definition;
            try { definition = ResolveCurrentDefinition(cardAsset); }
            catch (Exception) { definition = null; }
            _ownedCardLookup.TryGetValue(_selectedCardId, out var ownedCard);
            Project333.Runtime.Presentation.Draft.DeckCardPreviewOverlay.ShowFor(owner, cardAsset.CardId, cardAsset,
                _detailTitleText != null ? _detailTitleText.font : ResolveRuntimeFont(), definition: definition,
                upgradeLevelOverride: Mathf.Max(0, ownedCard?.ResolvedUpgradeLevel ?? 0));
        }

        private void ApplyDetailRarityColors(CardRarity rarity)
        {
            var background = ResolveRarityColor(rarity);
            var panelImage = _detailPanelRoot != null ? _detailPanelRoot.GetComponent<Image>() : null;
            if (panelImage != null) panelImage.color = background;
            if (_detailOuterTriangle != null) _detailOuterTriangle.color = Color.Lerp(background, Color.white, .12f);
            if (_detailInnerTriangle != null) _detailInnerTriangle.color = Color.Lerp(background, Color.white, .26f);
            // Bezel: a dark band of the rarity color with a light inner rim.
            if (_detailWindowFrameOuter != null) _detailWindowFrameOuter.color = Color.Lerp(background, Color.black, .5f);
            if (_detailWindowFrameInner != null)
            {
                var rim = Color.Lerp(background, Color.white, .45f);
                rim.a = .85f;
                _detailWindowFrameInner.color = rim;
            }
        }

        private Image CreateUpgradeWaveImage(RectTransform parent, string name, Sprite sprite, Color color)
        {
            var rect = GalleryRect(parent, name);
            var image = GalleryComponent<Image>(rect);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void EnsureDetailEffectBox(RectTransform panel)
        {
            _detailEffectBox = GalleryRect(panel, "DetailInfoScroll");
            PaintCollectionPanel(_detailEffectBox, new Color(0f, 0f, 0f, .32f)); // darker for colored keywords
            RoundCorners(_detailEffectBox, 16);
            var viewport = GalleryRect(_detailEffectBox, "Viewport");
            StretchFull(viewport, 10f);
            PaintCollectionPanel(viewport, Color.clear);
            if (viewport.GetComponent<RectMask2D>() == null) viewport.gameObject.AddComponent<RectMask2D>();
            var initializeScrollContent = _detailScroll == null || _detailMetaText.transform.parent != viewport;
            if (_detailMetaText.transform.parent != viewport) _detailMetaText.transform.SetParent(viewport, false);
            if (initializeScrollContent)
            {
                Region(_detailMetaText.rectTransform, 0f, 1f, 1f, 1f);
                _detailMetaText.rectTransform.pivot = new Vector2(.5f, 1f);
            }

            // Horizontal left-aligned, vertical centered inside the effect box (user 2026-12-28).
            // Long effects still expand beyond viewport height and scroll smoothly from top to bottom.
            GalleryText(_detailMetaText, OwnedCardEffectTextFormatter.BodySize, DetailTextColor, TextAnchor.MiddleLeft);
            _detailMetaText.lineSpacing = 1.06f;
            _detailMetaText.supportRichText = true;
            _detailMetaText.verticalOverflow = VerticalWrapMode.Overflow;
            _detailMetaText.raycastTarget = true;
            _detailKeywordHoldPreview = GalleryComponent<OwnedCardKeywordHoldPreview>(_detailMetaText.rectTransform);
            _detailKeywordHoldPreview.Configure(
                () => _isCardDetailOpen && !IsTutorialCollectionMode && !IsCopyPurchasePopupOpen ? _selectedCardId : null,
                ShowDetailHoldPreview);

            // Height is sized explicitly to max(viewportHeight, preferredHeight) so short text centers vertically
            // while tall text scrolls cleanly without ContentSizeFitter collapsing short text to the top edge.
            var existingFitter = _detailMetaText.GetComponent<ContentSizeFitter>();
            if (existingFitter != null) existingFitter.enabled = false;
            _detailScroll = GalleryComponent<ScrollRect>(_detailEffectBox);
            _detailScroll.viewport = viewport;
            _detailScroll.content = _detailMetaText.rectTransform;
            _detailScroll.horizontal = false;
            _detailScroll.vertical = true;
            _detailScroll.movementType = ScrollRect.MovementType.Clamped;
            _detailScroll.scrollSensitivity = 36f;
            _detailScroll.onValueChanged.RemoveListener(OnDetailEffectScrolled);
            _detailScroll.onValueChanged.AddListener(OnDetailEffectScrolled);

            // Stage 5 #26 Option A: centered "효과 없음" / "No Effect" with subtle pixel diamond ornaments inside preserved box height.
            _detailNoEffectContainer = GalleryRect(_detailEffectBox, "NoEffectEmptyState");
            StretchFull(_detailNoEffectContainer, 12f);
            var noEffRow = GalleryComponent<HorizontalLayoutGroup>(_detailNoEffectContainer);
            ConfigureIconRow(noEffRow, 14f, TextAnchor.MiddleCenter);
            var leftOrn = GalleryRect(_detailNoEffectContainer, "LeftOrnament");
            var leftOrnImg = GalleryComponent<Image>(leftOrn);
            leftOrnImg.sprite = OwnedCardsPixelIcons.DiamondOrnament();
            leftOrnImg.preserveAspect = true;
            leftOrnImg.color = new Color(.86f, .76f, .52f, .62f);
            leftOrnImg.raycastTarget = false;
            var leftOrnLayout = GalleryComponent<LayoutElement>(leftOrn);
            leftOrnLayout.preferredWidth = leftOrnLayout.preferredHeight = 16f;
            _detailNoEffectText = DetailLabel(_detailNoEffectContainer, "Label", 24, TextAnchor.MiddleCenter);
            _detailNoEffectText.color = new Color(1f, .96f, .88f, .68f);
            _detailNoEffectText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _detailNoEffectText.verticalOverflow = VerticalWrapMode.Overflow;
            var rightOrn = GalleryRect(_detailNoEffectContainer, "RightOrnament");
            var rightOrnImg = GalleryComponent<Image>(rightOrn);
            rightOrnImg.sprite = OwnedCardsPixelIcons.DiamondOrnament();
            rightOrnImg.preserveAspect = true;
            rightOrnImg.color = new Color(.86f, .76f, .52f, .62f);
            rightOrnImg.raycastTarget = false;
            var rightOrnLayout = GalleryComponent<LayoutElement>(rightOrn);
            rightOrnLayout.preferredWidth = rightOrnLayout.preferredHeight = 16f;
            _detailNoEffectContainer.gameObject.SetActive(false);

            // Top scroll hint (shown ONLY when scrolled down from top)
            _detailEffectScrollTopHint = GalleryRect(_detailEffectBox, "ScrollHintTopOverlay");
            Region(_detailEffectScrollTopHint, 0f, .76f, 1f, 1f);
            _detailEffectScrollTopHint.SetAsLastSibling();
            var topHintImage = GalleryComponent<Image>(_detailEffectScrollTopHint);
            topHintImage.sprite = OwnedCardRoundedSprites.BottomFadeGradient();
            topHintImage.type = Image.Type.Simple;
            topHintImage.color = new Color(0f, 0f, 0f, .58f);
            topHintImage.raycastTarget = false;
            // Flip top fade vertically so opaque edge sits at top of box
            _detailEffectScrollTopHint.localScale = new Vector3(1f, -1f, 1f);
            var topArrow = DetailLabel(_detailEffectScrollTopHint, "Arrow", 16, TextAnchor.LowerCenter);
            topArrow.text = "▼";
            topArrow.color = DetailMutedTextColor;
            topArrow.raycastTarget = false;
            Region(topArrow.rectTransform, 0f, .06f, 1f, .9f);
            _detailEffectScrollTopHint.gameObject.SetActive(false);

            // Bottom scroll hint (shown ONLY when more text exists below)
            _detailEffectScrollHint = GalleryRect(_detailEffectBox, "ScrollHintOverlay");
            Region(_detailEffectScrollHint, 0f, 0f, 1f, .24f);
            _detailEffectScrollHint.SetAsLastSibling();
            var hintImage = GalleryComponent<Image>(_detailEffectScrollHint);
            hintImage.sprite = OwnedCardRoundedSprites.BottomFadeGradient();
            hintImage.type = Image.Type.Simple;
            hintImage.color = new Color(0f, 0f, 0f, .62f);
            hintImage.raycastTarget = false;
            var hintArrow = DetailLabel(_detailEffectScrollHint, "Arrow", 16, TextAnchor.LowerCenter);
            hintArrow.text = "▼";
            hintArrow.color = DetailMutedTextColor;
            hintArrow.raycastTarget = false;
            Region(hintArrow.rectTransform, 0f, .06f, 1f, .9f);
            _detailEffectScrollHint.gameObject.SetActive(false);
        }

        private void BuildUpgradeRequirementsStrip(RectTransform panel)
        {
            _upgradeReqStrip = GalleryRect(panel, "UpgradeRequirementsRow");
            Region(_upgradeReqStrip, RightColumnMin, .212f, RightColumnMax, .262f);
            PaintCollectionPanel(_upgradeReqStrip, new Color(0f, 0f, 0f, .44f), false);
            RoundCorners(_upgradeReqStrip, 10);

            _upgradeReqItemsGroup = GalleryRect(_upgradeReqStrip, "MaterialItems");
            StretchFull(_upgradeReqItemsGroup, 4f);
            var h = GalleryComponent<HorizontalLayoutGroup>(_upgradeReqItemsGroup);
            ConfigureIconRow(h, 16f, TextAnchor.MiddleCenter);

            _upgradeReqCopiesText = CreateRequirementItem(_upgradeReqItemsGroup, "CopiesReq",
                ResolveCardCopyIconSprite(), null, Color.white);
            _upgradeReqGoldText = CreateRequirementItem(_upgradeReqItemsGroup, "GoldReq",
                null, Resources.Load<Texture2D>(AccountWalletView.GoldResourcePath), Color.white);
            _upgradeReqStardustText = CreateRequirementItem(_upgradeReqItemsGroup, "StardustReq",
                null, Resources.Load<Texture2D>(AccountWalletView.StardustResourcePath), Color.white);

            _upgradeReqMaxBadgeText = DetailLabel(_upgradeReqStrip, "MaxLevelBadge", 21, TextAnchor.MiddleCenter);
            _upgradeReqMaxBadgeText.color = DetailStarFilledColor;
            StretchFull(_upgradeReqMaxBadgeText.rectTransform, 4f);
            _upgradeReqMaxBadgeText.gameObject.SetActive(false);
            _upgradeReqStrip.gameObject.SetActive(false);
        }

        private Text CreateRequirementItem(RectTransform parent, string name, Sprite sprite, Texture2D texture, Color iconTint)
        {
            var group = GalleryRect(parent, name);
            var row = GalleryComponent<HorizontalLayoutGroup>(group);
            ConfigureIconRow(row, 6f, TextAnchor.MiddleCenter);
            var iconRect = GalleryRect(group, "Icon");
            var iconLayout = GalleryComponent<LayoutElement>(iconRect);
            iconLayout.preferredWidth = 24f;
            iconLayout.preferredHeight = 24f;
            if (texture != null)
            {
                var raw = GalleryComponent<RawImage>(iconRect);
                raw.texture = texture;
                raw.color = iconTint;
                raw.raycastTarget = false;
            }
            else
            {
                var img = GalleryComponent<Image>(iconRect);
                img.sprite = sprite;
                img.preserveAspect = true;
                img.color = iconTint;
                img.raycastTarget = false;
            }

            var value = DetailLabel(group, "Value", 21, TextAnchor.MiddleLeft);
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            value.verticalOverflow = VerticalWrapMode.Overflow;
            return value;
        }

        private void OnDetailEffectScrolled(Vector2 _)
        {
            RefreshDetailEffectScrollHint();
        }

        public static bool ShouldShowEffectScrollHint(float contentHeight, float viewportHeight, float verticalNormalizedPosition)
        {
            return contentHeight > viewportHeight + 6f && verticalNormalizedPosition > .03f;
        }

        public static bool ShouldShowEffectScrollTopHint(float contentHeight, float viewportHeight, float verticalNormalizedPosition)
        {
            return contentHeight > viewportHeight + 6f && verticalNormalizedPosition < .97f;
        }

        private void RefreshDetailEffectScrollHint()
        {
            if (_detailScroll == null || _detailScroll.viewport == null || _detailMetaText == null)
                return;
            var isNoEffect = _detailModel != null && _detailModel.IsNoEffect;
            var viewportHeight = _detailScroll.viewport.rect.height;
            var textHeight = _detailMetaText.preferredHeight;
            var targetHeight = viewportHeight > 1f ? Mathf.Max(viewportHeight, textHeight) : textHeight;
            if (Mathf.Abs(_detailMetaText.rectTransform.rect.height - targetHeight) > 0.5f)
            {
                var savedPos = _detailMetaText.rectTransform.anchoredPosition;
                _detailMetaText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);
                _detailMetaText.rectTransform.anchoredPosition = savedPos;
            }
            var scrollable = !isNoEffect && viewportHeight > 1f && textHeight > viewportHeight + 6f;
            _detailScroll.vertical = scrollable;
            var showBottom = scrollable && ShouldShowEffectScrollHint(textHeight, viewportHeight, _detailScroll.verticalNormalizedPosition);
            var showTop = scrollable && ShouldShowEffectScrollTopHint(textHeight, viewportHeight, _detailScroll.verticalNormalizedPosition);
            if (_detailEffectScrollHint != null) _detailEffectScrollHint.gameObject.SetActive(showBottom);
            if (_detailEffectScrollTopHint != null) _detailEffectScrollTopHint.gameObject.SetActive(showTop);
        }

        private void LayoutDetailActionButtons()
        {
            if (_upgradeButton == null) return;
            var upgradeRect = (RectTransform)_upgradeButton.transform;
            var showCopyBuy = _copyPurchaseButton != null && _copyPurchaseButton.gameObject.activeSelf;
            if (showCopyBuy)
            {
                // Reserve space for two stat gains and both currency costs even at 4:3.
                const float upgradeLeft = .705f;
                var buyRect = (RectTransform)_copyPurchaseButton.transform;
                Region(buyRect, RightColumnMin, .042f, upgradeLeft - .004f, .204f);
                Region(upgradeRect, upgradeLeft, .042f, RightColumnMax, .204f);
            }
            else
            {
                Region(upgradeRect, .600f, .042f, .855f, .204f);
            }
        }

        private static void EnsureLevelUpButtonSpritesLoaded()
        {
            if (s_levelUpSpritesLoaded && s_levelUpReadySprite != null) return;
            s_levelUpSpritesLoaded = true;
            s_levelUpReadySprite = Resources.Load<Sprite>(LevelUpButtonReadyResourcePath);
            s_levelUpPressedSprite = Resources.Load<Sprite>(LevelUpButtonPressedResourcePath);
            s_levelUpDisabledSprite = Resources.Load<Sprite>(LevelUpButtonDisabledResourcePath);
            s_levelUpArrowSprite = Resources.Load<Sprite>(LevelUpButtonArrowResourcePath);
        }

        private void BuildLevelUpButton()
        {
            EnsureLevelUpButtonSpritesLoaded();
            var button = (RectTransform)_upgradeButton.transform;
            Region(button, .6f, .042f, .855f, .204f);
            var squareOutline = button.GetComponent<Outline>();
            if (squareOutline != null) squareOutline.enabled = false;
            _upgradeButtonFrame = DetailFrame(button, "ButtonFrame", 0f, 20, 4);

            var buttonImage = GalleryComponent<Image>(button);
            var hasCustomSprites = s_levelUpReadySprite != null && s_levelUpDisabledSprite != null;
            if (hasCustomSprites)
            {
                buttonImage.sprite = s_levelUpReadySprite;
                buttonImage.type = Image.Type.Sliced;
                buttonImage.color = Color.white;
                _upgradeButtonFrame.gameObject.SetActive(false);
                _upgradeButton.transition = Selectable.Transition.SpriteSwap;
                var spriteState = _upgradeButton.spriteState;
                spriteState.highlightedSprite = s_levelUpReadySprite;
                spriteState.pressedSprite = s_levelUpPressedSprite != null ? s_levelUpPressedSprite : s_levelUpReadySprite;
                spriteState.selectedSprite = s_levelUpReadySprite;
                spriteState.disabledSprite = s_levelUpDisabledSprite;
                _upgradeButton.spriteState = spriteState;
            }
            else
            {
                RoundCorners(button, 20);
                _upgradeButtonFrame.gameObject.SetActive(true);
                _upgradeButton.transition = Selectable.Transition.ColorTint;
                var colors = _upgradeButton.colors;
                colors.disabledColor = new Color(.82f, .82f, .82f, 1f);
                _upgradeButton.colors = colors;
            }

            // Soft warm glow around the button that breathes only while Level Up is possible (user 2026-12-02).
            var glow = GalleryRect(button, "ReadyGlow");
            var glowInset = hasCustomSprites ? LevelUpSpriteVisualInset - LevelUpGlowSpread : -LevelUpGlowSpread;
            var glowRadius = hasCustomSprites ? LevelUpSpriteCornerRadius : 20;
            StretchFull(glow, glowInset);
            glow.SetAsFirstSibling();
            _upgradeReadyGlow = GalleryComponent<Image>(glow);
            _upgradeReadyGlow.raycastTarget = false;
            _upgradeReadyGlow.color = new Color(1f, .62f, .38f, .6f);
            OwnedCardRoundedSprites.ApplySliced(_upgradeReadyGlow, OwnedCardRoundedSprites.OuterGlow(glowRadius, LevelUpGlowSpread));
            GalleryComponent<OwnedCardGlowPulse>(glow);

            Region(_upgradeButtonLabel.rectTransform, .03f, LevelUpTitleBottom, .97f, LevelUpTitleTop);
            GalleryText(_upgradeButtonLabel, 36, DetailTextColor, TextAnchor.MiddleCenter);
            _upgradeButtonLabel.resizeTextForBestFit = false;
            AddTextShadow(_upgradeButtonLabel);
            // Second line: next-level increase and the gold cost side by side, larger (user 2026-12-02).
            _upgradeGoldRow = GalleryRect(button, "GoldCostRow");
            // Line centers 30% of the button height apart (user 2026-12-02): title .45–.83, gain + cost .17–.51.
            Region(_upgradeGoldRow, .03f, .17f, .97f, .51f);
            var row = GalleryComponent<HorizontalLayoutGroup>(_upgradeGoldRow);
            ConfigureIconRow(row, 2f);
            var legacyIncrease = button.Find("IncreaseText");
            if (legacyIncrease != null && legacyIncrease.parent != _upgradeGoldRow) legacyIncrease.SetParent(_upgradeGoldRow, false);
            _upgradeIncreaseText = DetailLabel(_upgradeGoldRow, "IncreaseText", LevelUpDetailFontSize, TextAnchor.MiddleCenter);
            _upgradeIncreaseText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _upgradeIncreaseText.verticalOverflow = VerticalWrapMode.Overflow;
            _upgradeCostSpacer = GalleryRect(_upgradeGoldRow, "CostSpacer");
            GalleryComponent<LayoutElement>(_upgradeCostSpacer).preferredWidth = 2f;
            var goldIcon = GalleryRect(_upgradeGoldRow, "ServerGoldIcon");
            var goldImage = GalleryComponent<RawImage>(goldIcon);
            goldImage.texture = Resources.Load<Texture2D>(AccountWalletView.GoldResourcePath);
            goldImage.raycastTarget = false;
            var goldLayout = GalleryComponent<LayoutElement>(goldIcon);
            goldLayout.preferredWidth = LevelUpGoldIconSize;
            goldLayout.preferredHeight = LevelUpGoldIconSize;
            _upgradeGoldText = DetailLabel(_upgradeGoldRow, "GoldCostText", LevelUpDetailFontSize, TextAnchor.MiddleCenter);
            _upgradeGoldText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _upgradeGoldText.verticalOverflow = VerticalWrapMode.Overflow;
            _upgradeStardustIcon = GalleryRect(_upgradeGoldRow, "StardustIcon");
            var stardustImage = GalleryComponent<RawImage>(_upgradeStardustIcon);
            stardustImage.texture = Resources.Load<Texture2D>(AccountWalletView.StardustResourcePath);
            stardustImage.raycastTarget = false;
            var stardustLayout = GalleryComponent<LayoutElement>(_upgradeStardustIcon);
            stardustLayout.preferredWidth = LevelUpGoldIconSize;
            stardustLayout.preferredHeight = LevelUpGoldIconSize;
            _upgradeStardustText = DetailLabel(_upgradeGoldRow, "StardustCostText", LevelUpDetailFontSize, TextAnchor.MiddleCenter);
            _upgradeStardustText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _upgradeStardustText.verticalOverflow = VerticalWrapMode.Overflow;
            _upgradeIncreaseText.transform.SetSiblingIndex(0);
            _upgradeCostSpacer.SetSiblingIndex(1);
            goldIcon.SetSiblingIndex(2);
            _upgradeGoldText.transform.SetSiblingIndex(3);
            _upgradeStardustIcon.SetSiblingIndex(4);
            _upgradeStardustText.transform.SetSiblingIndex(5);

            _upgradeArrowBadge = GalleryRect(button, "LevelUpArrow");
            _upgradeArrowBadge.anchorMin = _upgradeArrowBadge.anchorMax = new Vector2(1f, 1f);
            _upgradeArrowBadge.pivot = new Vector2(.5f, .5f);
            _upgradeArrowBadge.sizeDelta = new Vector2(46f, 46f);
            _upgradeArrowBadge.anchoredPosition = hasCustomSprites ? new Vector2(-16f, -16f) : new Vector2(-4f, -4f);
            var head = Triangle(_upgradeArrowBadge, "ArrowHead", .14f, .44f, .86f, .9f);
            head.color = LevelUpArrowColor;
            var stem = GalleryRect(_upgradeArrowBadge, "ArrowStem");
            Region(stem, .36f, .1f, .64f, .46f);
            PaintCollectionPanel(stem, LevelUpArrowColor, false);
            if (s_levelUpArrowSprite != null)
            {
                var badgeImage = GalleryComponent<Image>(_upgradeArrowBadge);
                badgeImage.sprite = s_levelUpArrowSprite;
                badgeImage.type = Image.Type.Simple;
                badgeImage.preserveAspect = true;
                badgeImage.color = Color.white;
                badgeImage.raycastTarget = false;
                head.gameObject.SetActive(false);
                stem.gameObject.SetActive(false);
            }
            else
            {
                PaintCollectionPanel(_upgradeArrowBadge, new Color(.2f, .03f, .03f, .95f), false);
                RoundCorners(_upgradeArrowBadge, 12);
                head.gameObject.SetActive(true);
                stem.gameObject.SetActive(true);
            }
        }

        private void HideLegacyDetailObjects()
        {
            // Former portrait/flip-table objects saved in OwnedCards_VSlice stay in the scene but are retired.
            foreach (var name in new[] { "ModalGoldRule", "ScrollHint" })
                SetChildActive(_detailPanelRoot, name, false);
            if (_detailArtworkImage != null)
            {
                foreach (var name in new[] { "UpgradeTableBack", "ArtworkFlipHitArea", "AttackValueText", "HpValueText" })
                    SetChildActive(_detailArtworkImage.rectTransform, name, false);
                var flip = _detailArtworkImage.GetComponent<Button>();
                if (flip != null) flip.enabled = false;
            }
        }

        private static void SetChildActive(Transform parent, string name, bool active)
        {
            var child = parent != null ? parent.Find(name) : null;
            if (child != null && child.gameObject.activeSelf != active) child.gameObject.SetActive(active);
        }

        private void RenderDetailWindow(OwnedCardDetailModel model, CardDefinitionAsset cardAsset)
        {
            _detailModel = model;
            if (_detailPanelRoot == null || model == null) return;

            ApplyDetailRarityColors(model.Rarity);
            if (_detailRarityText != null) _detailRarityText.text = model.RarityLabel;
            if (_detailRarityBadge != null) _detailRarityBadge.gameObject.SetActive(!string.IsNullOrEmpty(model.RarityLabel));
            if (_detailTitleText != null) _detailTitleText.text = model.DisplayName;
            if (_detailTypeText != null)
            {
                _detailTypeText.text = model.TypeLabel;
                _detailTypeText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(model.TypeLabel));
            }
            if (_detailLevelText != null)
            {
                _detailLevelText.text = model.LevelText;
                _detailLevelText.gameObject.SetActive(false);
            }
            if (_detailLevelStarsRoot != null)
            {
                _detailLevelStarsRoot.gameObject.SetActive(model.IsUpgradeable);
                if (model.IsUpgradeable && _detailLevelStars != null)
                {
                    for (var i = 0; i < _detailLevelStars.Length; i++)
                    {
                        if (_detailLevelStars[i] == null) continue;
                        var filled = i < model.UpgradeLevel;
                        _detailLevelStars[i].color = filled ? DetailStarFilledColor : DetailStarEmptyColor;
                    }
                }
            }
            if (_detailAffiliationText != null) _detailAffiliationText.text = model.AffiliationLine;
            if (_detailOwnershipText != null) _detailOwnershipText.text = model.CopyProgressText;
            if (_detailCopyProgressRoot != null)
            {
                _detailCopyProgressRoot.gameObject.SetActive(model.ShowsCopyProgressBar);
                if (_detailCopyProgressFill != null)
                {
                    // A small but non-zero count (3 / 333) still shows a visible sliver beyond the 3 px insets.
                    var trackWidth = _detailCopyProgressRoot.rect.width;
                    var minimum = trackWidth > 1f ? Mathf.Min(1f, 14f / trackWidth) : .04f;
                    var progress = Mathf.Clamp01(model.CopyProgress);
                    var completed = model.ShowsCopyProgressBar && progress >= 1f;
                    _detailCopyProgressFill.anchorMax = new Vector2(progress > 0f ? Mathf.Max(progress, minimum) : 0f, 1f);
                    _detailCopyProgressFill.gameObject.SetActive(model.CopyProgress > 0f);
                    var fillImage = _detailCopyProgressFill.GetComponent<Image>();
                    if (fillImage != null) fillImage.color = completed ? DetailProgressCompleteColor : DetailProgressFillColor;
                    if (_detailCopyProgressShimmer != null) _detailCopyProgressShimmer.gameObject.SetActive(completed);
                }
            }

            if (_detailMetaText != null)
            {
                var effectText = OwnedCardEffectTextFormatter.Format(model.EffectText);
                if (_detailMetaText.text != effectText && _detailScroll != null)
                {
                    _detailMetaText.rectTransform.anchoredPosition = Vector2.zero;
                    _detailScroll.verticalNormalizedPosition = 1f;
                }
                _detailMetaText.text = effectText;
                var metaGroup = GalleryComponent<CanvasGroup>(_detailMetaText.rectTransform);
                metaGroup.alpha = model.IsNoEffect ? 0f : 1f;
                metaGroup.blocksRaycasts = !model.IsNoEffect;
            }
            if (_detailNoEffectContainer != null)
            {
                _detailNoEffectContainer.gameObject.SetActive(model.IsNoEffect);
                if (model.IsNoEffect && _detailNoEffectText != null)
                    _detailNoEffectText.text = model.EffectText;
            }

            RenderDetailVisual(model, cardAsset);
            RenderDetailStatCells(model.StatCells);
            RefreshUpgradeRequirementsStrip(model);
            if (_detailMetaText != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_detailMetaText.rectTransform);
            RefreshDetailEffectScrollHint();
            RefreshDetailCardArrows();
        }

        private void RefreshUpgradeRequirementsStrip(OwnedCardDetailModel model)
        {
            if (_upgradeReqStrip == null) return;
            if (model == null || !model.IsUpgradeable)
            {
                _upgradeReqStrip.gameObject.SetActive(false);
                return;
            }

            _upgradeReqStrip.gameObject.SetActive(true);
            var isMax = model.ButtonState == OwnedCardUpgradeButtonState.MaxLevel || !model.HasNextLevel;
            if (_upgradeReqItemsGroup != null) _upgradeReqItemsGroup.gameObject.SetActive(!isMax);
            if (_upgradeReqMaxBadgeText != null)
            {
                _upgradeReqMaxBadgeText.gameObject.SetActive(isMax);
                if (isMax)
                    _upgradeReqMaxBadgeText.text = After333Localization.Tf("collection.detail_max_level_badge", CardUpgradeRules.MaxLevel);
            }
            if (isMax) return;

            var copiesShort = model.CopyCount < model.RequiredCopies;
            var goldShort = DisplayedCollectionGold < model.RequiredGold;
            var stardustShort = DisplayedCollectionStardust < model.RequiredStardust;

            if (_upgradeReqCopiesText != null)
            {
                _upgradeReqCopiesText.text = $"{model.CopyCount}/{model.RequiredCopies}";
                _upgradeReqCopiesText.color = copiesShort ? DetailShortageRedColor : DetailMetGreenColor;
            }
            if (_upgradeReqGoldText != null)
            {
                _upgradeReqGoldText.text = $"{DisplayedCollectionGold}/{model.RequiredGold}";
                _upgradeReqGoldText.color = goldShort ? DetailShortageRedColor : LevelUpReadyGoldColor;
            }
            if (_upgradeReqStardustText != null)
            {
                _upgradeReqStardustText.text = $"{DisplayedCollectionStardust}/{model.RequiredStardust}";
                _upgradeReqStardustText.color = stardustShort ? DetailShortageRedColor : LevelUpReadyStardustColor;
            }
        }

        private void RenderDetailVisual(OwnedCardDetailModel model, CardDefinitionAsset cardAsset)
        {
            var usesIdle = model.Kind != OwnedCardDetailKind.Spell && cardAsset != null &&
                           (cardAsset.BoardAnimatorController != null || cardAsset.BoardSprite != null);
            if (_detailIdleImage != null) _detailIdleImage.gameObject.SetActive(usesIdle);
            if (usesIdle)
            {
                BindDetailIdle(cardAsset.BoardSprite, cardAsset.BoardAnimatorController);
                LayoutDetailIdleVisual(cardAsset.BoardAnimatorController, cardAsset.CardId);
            }
            else
            {
                BindDetailIdle(null, null);
                SetDetailIdleShadow(false, 0f);
            }

            if (_detailArtworkImage == null) return;
            CardDefinition resolvedSpellDefinition = null;
            if (usesIdle || cardAsset == null)
            {
                CardLocalizedFaceOverlay.Clear(_detailArtworkImage);
                OwnedCardFaceStatOverlay.Clear(_detailArtworkImage);
                _detailArtworkImage.sprite = null;
            }
            else
            {
                var dedicated = ResolveDedicatedSpellDetailSprite(cardAsset);
                if (dedicated != null)
                {
                    CardLocalizedFaceOverlay.Clear(_detailArtworkImage);
                    OwnedCardFaceStatOverlay.Clear(_detailArtworkImage);
                    _detailArtworkImage.sprite = dedicated;
                }
                else
                {
                    // The card artwork is text-free since the localization work; draw the card face (name, effect
                    // box) in the current language on top, exactly like the grid slots (CC-20261219-03).
                    CardLocalizedFaceOverlay.Apply(_detailArtworkImage, cardAsset.CardId, ResolveCardArtwork(cardAsset.CardId, cardAsset));
                    try { resolvedSpellDefinition = ResolveCurrentDefinition(cardAsset); }
                    catch (Exception) { resolvedSpellDefinition = null; }
                }
            }

            _detailArtworkImage.enabled = _detailArtworkImage.sprite != null;
            _detailArtworkImage.color = Color.white;
            _detailArtworkImage.gameObject.SetActive(!usesIdle);
            if (!usesIdle && resolvedSpellDefinition != null && _detailArtworkImage.sprite != null)
            {
                OwnedCardFaceStatOverlay.Apply(_detailArtworkImage, resolvedSpellDefinition, model.UpgradeLevel, ResolveCardStatOverlayFont());
            }
            else
            {
                OwnedCardFaceStatOverlay.Clear(_detailArtworkImage);
            }
        }

        private void BindDetailIdle(Sprite boardSprite, RuntimeAnimatorController controller)
        {
            if (_detailIdleImage == null) return;
            if (UnityEngine.Application.isPlaying)
            {
                // Same technique as the battlefield: the clips animate a transparent SpriteRenderer.
                if (_detailIdleAnimator == null) _detailIdleAnimator = GalleryComponent<Animator>(_detailIdleImage.rectTransform);
                if (_detailIdleSpriteRenderer == null)
                    _detailIdleSpriteRenderer = GalleryComponent<SpriteRenderer>(_detailIdleImage.rectTransform);
                _detailIdleSpriteRenderer.color = new Color(1f, 1f, 1f, 0f);
                _detailIdleAnimator.runtimeAnimatorController = null;
                _detailIdleSpriteRenderer.sprite = boardSprite;
                _detailIdleAnimator.runtimeAnimatorController = controller;
                _detailIdleAnimator.enabled = controller != null;
                _detailIdleAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (controller != null && _detailIdleAnimator.isActiveAndEnabled)
                {
                    _detailIdleAnimator.Rebind();
                    var idleHash = Animator.StringToHash(IdleStateName);
                    if (_detailIdleAnimator.HasState(0, idleHash)) _detailIdleAnimator.Play(idleHash, 0, 0f);
                    _detailIdleAnimator.Update(0f);
                }
            }

            _detailIdleImage.sprite = boardSprite;
            _detailIdleImage.enabled = boardSprite != null;
            SyncDetailIdleSprite();
        }

        private void SyncDetailIdleSprite()
        {
            if (_detailIdleImage == null || _detailIdleSpriteRenderer == null || !_detailIdleImage.gameObject.activeInHierarchy) return;
            var sprite = _detailIdleSpriteRenderer.sprite;
            if (sprite == null || _detailIdleImage.sprite == sprite) return;
            _detailIdleImage.sprite = sprite;
            _detailIdleImage.enabled = true;
        }

        // A dedicated full-art spell image (Resources/Project333/SpellDetail/<CardId>), when one exists.
        private Sprite ResolveDedicatedSpellDetailSprite(CardDefinitionAsset cardAsset)
        {
            var cardId = cardAsset.CardId;
            if (!string.IsNullOrWhiteSpace(cardId))
            {
                if (!s_spellDetailSprites.TryGetValue(cardId, out var sprite) || sprite == null)
                {
                    var path = SpellDetailResourceFolder + cardId;
                    sprite = Resources.Load<Sprite>(path);
                    if (sprite == null)
                    {
                        var texture = Resources.Load<Texture2D>(path);
                        if (texture != null)
                            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), 100f);
                    }

                    s_spellDetailSprites[cardId] = sprite;
                }

                if (sprite != null) return sprite;
            }

            // Until the dedicated spell images arrive, the localized card face is shown instead.
            return null;
        }

        private void RenderDetailStatCells(IReadOnlyList<OwnedCardStatCell> cells)
        {
            if (_detailStatGrid == null) return;
            var count = cells?.Count ?? 0;
            while (_detailStatCells.Count < count)
                _detailStatCells.Add(CreateStatCellView(_detailStatGrid, _detailStatCells.Count));

            var rows = Mathf.Max(1, (count + 1) / 2);
            var gridBottom = StatGridTop - rows * StatRowHeight - (rows - 1) * StatGap;
            Region(_detailStatGrid, RightColumnMin, gridBottom, RightColumnMax, StatGridTop);
            if (_detailEffectBox != null)
                Region(_detailEffectBox, RightColumnMin, EffectBoxBottom, RightColumnMax, gridBottom - .015f);

            var gridHeight = StatGridTop - gridBottom;
            var rowFraction = StatRowHeight / gridHeight;
            var gapFraction = StatGap / gridHeight;
            var columnGap = StatGap / (RightColumnMax - RightColumnMin);
            var columnWidth = (1f - columnGap) * .5f;
            for (var i = 0; i < _detailStatCells.Count; i++)
            {
                var view = _detailStatCells[i];
                var visible = i < count;
                view.Root.gameObject.SetActive(visible);
                if (!visible) continue;

                var row = i / 2;
                var column = i % 2;
                var top = 1f - row * (rowFraction + gapFraction);
                var left = count == 1 ? (1f - columnWidth) * .5f : column * (columnWidth + columnGap);
                Region(view.Root, left, top - rowFraction, left + columnWidth, top);
                view.Render(cells[i]);
            }
        }

        private DetailStatCellView CreateStatCellView(RectTransform parent, int index)
        {
            var root = GalleryRect(parent, "StatCell" + index);
            PaintCollectionPanel(root, DetailCellColor, false);
            RoundCorners(root, 12);
            var label = DetailLabel(root, "Label", 22, TextAnchor.MiddleLeft);
            Region(label.rectTransform, .05f, .54f, .97f, .97f);
            label.color = DetailMutedTextColor;

            // Stage 5 #23: Battle scene stat icon placed directly left of the stat value.
            var iconRect = GalleryRect(root, "StatIcon");
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(.05f, .29f);
            iconRect.pivot = new Vector2(0f, .5f);
            iconRect.sizeDelta = new Vector2(26f, 26f);
            iconRect.anchoredPosition = Vector2.zero;
            var statIcon = GalleryComponent<Image>(iconRect);
            statIcon.preserveAspect = true;
            statIcon.raycastTarget = false;
            iconRect.gameObject.SetActive(false);

            var value = DetailLabel(root, "Value", 26, TextAnchor.MiddleLeft);
            Region(value.rectTransform, .05f, .03f, .97f, .56f);
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            var costRow = GalleryRect(root, "CostRow");
            Region(costRow, .05f, .03f, .97f, .56f);
            ConfigureIconRow(GalleryComponent<HorizontalLayoutGroup>(costRow), 4f, TextAnchor.MiddleLeft);
            var icons = new RawImage[MaxCostParts];
            var amounts = new Text[MaxCostParts];
            var pluses = new Text[MaxCostParts - 1];
            for (var i = 0; i < MaxCostParts; i++)
            {
                var icon = GalleryRect(costRow, "CostIcon" + i);
                icons[i] = GalleryComponent<RawImage>(icon);
                icons[i].raycastTarget = false;
                var layout = GalleryComponent<LayoutElement>(icon);
                layout.preferredWidth = 28f;
                layout.preferredHeight = 28f;
                amounts[i] = DetailLabel(costRow, "CostAmount" + i, 26, TextAnchor.MiddleLeft);
                amounts[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                amounts[i].verticalOverflow = VerticalWrapMode.Overflow;
                if (i < MaxCostParts - 1)
                {
                    pluses[i] = DetailLabel(costRow, "CostPlus" + i, 22, TextAnchor.MiddleCenter);
                    pluses[i].text = "+";
                    pluses[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                    pluses[i].verticalOverflow = VerticalWrapMode.Overflow;
                }
            }

            return new DetailStatCellView(root, label, statIcon, value, costRow, icons, amounts, pluses);
        }

        private void RefreshLevelUpButtonVisual(bool canUpgradeNow)
        {
            EnsureLevelUpButtonSpritesLoaded();
            var model = _detailModel;
            RefreshUpgradeRequirementsStrip(model);
            var ready = model != null && model.ButtonState == OwnedCardUpgradeButtonState.Ready;
            if (_upgradeButtonLabel != null) _upgradeButtonLabel.text = model?.ButtonTitle ?? After333Localization.T("collection.not_upgradeable");
            var hasDetailLines = model != null && model.ButtonShowsGoldCost;
            if (_upgradeIncreaseText != null)
            {
                _upgradeIncreaseText.text = model?.ButtonIncreaseText ?? string.Empty;
                _upgradeIncreaseText.fontSize = _upgradeIncreaseText.text.Length > 7 ? 20 : LevelUpDetailFontSize;
                _upgradeIncreaseText.color = ready ? LevelUpReadyIncreaseColor : DetailMutedTextColor;
                _upgradeIncreaseText.gameObject.SetActive(hasDetailLines);
            }

            var goldShort = hasDetailLines && DisplayedCollectionGold < model.RequiredGold;
            var stardustShort = hasDetailLines && DisplayedCollectionStardust < model.RequiredStardust;
            if (_upgradeGoldRow != null) _upgradeGoldRow.gameObject.SetActive(hasDetailLines);
            if (_upgradeGoldText != null)
            {
                _upgradeGoldText.text = hasDetailLines ? model.RequiredGold.ToString() : string.Empty;
                _upgradeGoldText.color = goldShort ? DetailShortageRedColor : (ready ? LevelUpReadyGoldColor : DetailMutedTextColor);
            }
            if (_upgradeStardustText != null)
            {
                _upgradeStardustText.text = hasDetailLines ? model.RequiredStardust.ToString() : string.Empty;
                _upgradeStardustText.color = stardustShort ? DetailShortageRedColor : (ready ? LevelUpReadyStardustColor : DetailMutedTextColor);
            }
            if (_upgradeButtonLabel != null)
                Region(_upgradeButtonLabel.rectTransform, .03f, hasDetailLines ? LevelUpTitleBottom : .1f, .97f, hasDetailLines ? LevelUpTitleTop : .9f);
            if (_upgradeCostSpacer != null)
                _upgradeCostSpacer.gameObject.SetActive(hasDetailLines && !string.IsNullOrEmpty(model.ButtonIncreaseText));
            if (_upgradeArrowBadge != null) _upgradeArrowBadge.gameObject.SetActive(ready && canUpgradeNow);
            LayoutLevelUpTitleArrow(ready && canUpgradeNow, hasDetailLines);
            if (_upgradeReadyGlow != null) _upgradeReadyGlow.gameObject.SetActive(ready && canUpgradeNow);
            var image = _upgradeButton != null ? _upgradeButton.GetComponent<Image>() : null;
            var hasCustomSprites = s_levelUpReadySprite != null && s_levelUpDisabledSprite != null;
            if (hasCustomSprites)
            {
                if (image != null)
                {
                    image.sprite = ready ? s_levelUpReadySprite : s_levelUpDisabledSprite;
                    image.type = Image.Type.Sliced;
                    image.color = Color.white;
                }
                if (_upgradeButtonFrame != null) _upgradeButtonFrame.gameObject.SetActive(false);
            }
            else
            {
                if (image != null) image.color = ready ? LevelUpReadyColor : LevelUpBlockedColor;
                if (_upgradeButtonFrame != null)
                {
                    _upgradeButtonFrame.gameObject.SetActive(true);
                    _upgradeButtonFrame.color = ready ? new Color(.36f, .05f, .05f, 1f) : new Color(.22f, .22f, .25f, 1f);
                }
            }
        }

        // "Level Up" stays exactly centered; the up arrow sits just right of it on the same line (user 2026-12-02).
        private void LayoutLevelUpTitleArrow(bool showArrow, bool hasDetailLines)
        {
            if (_upgradeButtonLabel == null || _upgradeArrowBadge == null) return;
            const float gap = 1f;
            var size = LevelUpTitleArrowSize;
            const float shift = 0f;
            var label = _upgradeButtonLabel.rectTransform;
            label.anchoredPosition = new Vector2(shift, label.anchoredPosition.y);
            var lineCenter = hasDetailLines ? (LevelUpTitleBottom + LevelUpTitleTop) * .5f : .5f;
            _upgradeArrowBadge.anchorMin = _upgradeArrowBadge.anchorMax = new Vector2(.5f, lineCenter);
            _upgradeArrowBadge.pivot = new Vector2(.5f, .5f);
            _upgradeArrowBadge.sizeDelta = new Vector2(size, size);
            _upgradeArrowBadge.anchoredPosition = new Vector2(shift + _upgradeButtonLabel.preferredWidth * .5f + gap + size * .5f, 0f);
        }

        public void ShowPreviousCardDetailFromUi() => ShowAdjacentCardDetail(-1);

        public void ShowNextCardDetailFromUi() => ShowAdjacentCardDetail(1);

        private void ShowAdjacentCardDetail(int direction)
        {
            if (!_isCardDetailOpen || IsTutorialCollectionMode || IsCopyPurchasePopupOpen || RequestBusy) return;
            var index = FindCardEntryIndex(_selectedCardId);
            var target = index + direction;
            if (index < 0 || target < 0 || target >= _cardGridEntries.Count) return;
            StopUpgradeCelebration();
            StopCopyPurchaseSuccessVfx();
            _selectedCardId = _cardGridEntries[target].CardId;
            _currentPageIndex = target / CardsPerPage;
            RenderCurrentPage();
            RenderSelectedCardDetail();
            // The next card slides in from the arrow's side (user 2026-12-02).
            PlayDetailPanelEntrance(1f, direction * 70f, .35f);
            if (_detailScroll != null)
            {
                _detailScroll.StopMovement();
                _detailScroll.verticalNormalizedPosition = 1f;
            }
            RefreshDetailEffectScrollHint();
        }

        private int FindCardEntryIndex(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId)) return -1;
            for (var i = 0; i < _cardGridEntries.Count; i++)
            {
                if (string.Equals(_cardGridEntries[i].CardId, cardId, StringComparison.OrdinalIgnoreCase)) return i;
            }

            return -1;
        }

        private void RefreshDetailCardArrows()
        {
            var index = FindCardEntryIndex(_selectedCardId);
            var allowed = !IsTutorialCollectionMode && !IsCopyPurchasePopupOpen && !RequestBusy && index >= 0;
            if (_detailPreviousCardButton != null) _detailPreviousCardButton.gameObject.SetActive(allowed && index > 0);
            if (_detailNextCardButton != null) _detailNextCardButton.gameObject.SetActive(allowed && index < _cardGridEntries.Count - 1);
        }

        private Button DetailCardArrow(RectTransform panel, string name, string glyph, bool right)
        {
            var rect = GalleryRect(panel, name);
            rect.anchorMin = rect.anchorMax = new Vector2(right ? 1f : 0f, .5f);
            rect.pivot = new Vector2(right ? 0f : 1f, .5f);
            rect.sizeDelta = new Vector2(56f, 112f);
            rect.anchoredPosition = new Vector2(right ? 10f : -10f, 0f);
            PaintCollectionPanel(rect, new Color(0f, 0f, 0f, .45f));
            RoundCorners(rect, 16);
            var button = GalleryComponent<Button>(rect);
            button.targetGraphic = rect.GetComponent<Image>();
            var label = GalleryLabel(rect, "Label", glyph, 40, DetailTextColor, TextAnchor.MiddleCenter);
            ApplyDetailFont(label);
            StretchFull(label.rectTransform);
            return button;
        }

        private static void RoundCorners(RectTransform rect, int radius)
        {
            OwnedCardRoundedSprites.ApplySliced(GalleryComponent<Image>(rect), OwnedCardRoundedSprites.Filled(radius));
        }

        // A stretched, non-interactive rounded ring drawn behind the parent's content.
        private Image DetailFrame(RectTransform parent, string name, float inset, int radius, int thickness)
        {
            var rect = GalleryRect(parent, name);
            StretchFull(rect, inset);
            rect.SetAsFirstSibling();
            var image = GalleryComponent<Image>(rect);
            image.raycastTarget = false;
            OwnedCardRoundedSprites.ApplySliced(image, OwnedCardRoundedSprites.Ring(radius, thickness));
            return image;
        }

        private OwnedCardTriangleGraphic Triangle(RectTransform parent, string name, float x0, float y0, float x1, float y1)
        {
            var rect = GalleryRect(parent, name);
            Region(rect, x0, y0, x1, y1);
            var triangle = GalleryComponent<OwnedCardTriangleGraphic>(rect);
            triangle.raycastTarget = false;
            return triangle;
        }

        private Text DetailLabel(RectTransform parent, string name, int size, TextAnchor alignment)
        {
            var label = GalleryLabel(parent, name, string.Empty, size, DetailTextColor, alignment);
            ApplyDetailFont(label);
            label.supportRichText = false;
            AddTextShadow(label);
            return label;
        }

        private Font ResolveCardStatOverlayFont()
        {
            if (_detailTitleText != null && _detailTitleText.font != null) return _detailTitleText.font;
            if (_titleText != null && _titleText.font != null) return _titleText.font;
            return NoticeTheme.Font ?? ResolveRuntimeFont();
        }

        // Labels created by the editor materialize step receive Unity's default font; use the window's pixel font.
        private void ApplyDetailFont(Text text)
        {
            var font = _detailTitleText != null && _detailTitleText.font != null ? _detailTitleText.font
                : _titleText != null && _titleText.font != null ? _titleText.font
                : ResolveRuntimeFont();
            if (text != null && font != null) text.font = font;
        }

        private static void ConfigureIconRow(HorizontalLayoutGroup row, float spacing, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            row.spacing = spacing;
            row.childAlignment = alignment;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.padding = new RectOffset();
        }

        private static void AddTextShadow(Text text)
        {
            if (text == null) return;
            var shadow = text.GetComponent<Shadow>();
            if (shadow == null) shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .45f);
            shadow.effectDistance = new Vector2(2f, -2f);
        }

        internal static Color ResolveRarityColor(CardRarity rarity) => Project333.Runtime.Presentation.CardRarityColors.Strip(rarity);

        private static Texture2D LoadCostIcon(OwnedCardCostResource resource)
        {
            switch (resource)
            {
                case OwnedCardCostResource.Mana: return Resources.Load<Texture2D>(ResourceIconFolder + "Mana");
                case OwnedCardCostResource.Qi: return Resources.Load<Texture2D>(ResourceIconFolder + "Qi");
                case OwnedCardCostResource.Power: return Resources.Load<Texture2D>(ResourceIconFolder + "Power");
                default: return Resources.Load<Texture2D>(ResourceIconFolder + "ServerGoldIcon256");
            }
        }

        private RectTransform FindDetailStatCellRect(string label)
        {
            var cells = _detailModel?.StatCells;
            if (cells == null) return null;
            for (var i = 0; i < cells.Count && i < _detailStatCells.Count; i++)
            {
                if (cells[i].Label == label) return _detailStatCells[i].Root;
            }

            return null;
        }

        private static Sprite s_physicalDefIconSprite;
        private static Sprite s_magicDefIconSprite;
        private static Sprite s_moveStatIconSprite;

        private static Sprite LoadBattleDefenseIcon(bool isMagic)
        {
            if (isMagic)
            {
                if (s_magicDefIconSprite == null)
                    s_magicDefIconSprite = LoadUiSprite(Project333.Runtime.Presentation.Battle.TileTextView.MagicDefenseIconResourcePath);
                return s_magicDefIconSprite;
            }
            if (s_physicalDefIconSprite == null)
                s_physicalDefIconSprite = LoadUiSprite(Project333.Runtime.Presentation.Battle.TileTextView.PhysicalDefenseIconResourcePath);
            return s_physicalDefIconSprite;
        }

        private static Sprite LoadMoveStatIcon()
        {
            if (s_moveStatIconSprite == null)
                s_moveStatIconSprite = LoadUiSprite(CombatLogIconFolder + "IconMove");
            return s_moveStatIconSprite;
        }

        private sealed class DetailStatCellView
        {
            private readonly Text _label;
            private readonly Image _statIcon;
            private readonly Text _value;
            private readonly RectTransform _costRow;
            private readonly RawImage[] _icons;
            private readonly Text[] _amounts;
            private readonly Text[] _pluses;

            public DetailStatCellView(RectTransform root, Text label, Image statIcon, Text value, RectTransform costRow,
                RawImage[] icons, Text[] amounts, Text[] pluses)
            {
                Root = root;
                _label = label;
                _statIcon = statIcon;
                _value = value;
                _costRow = costRow;
                _icons = icons;
                _amounts = amounts;
                _pluses = pluses;
            }

            public RectTransform Root { get; }

            public void Render(OwnedCardStatCell cell)
            {
                _label.text = cell.Label;
                var parts = cell.IsCost ? cell.CostParts : null;
                var showsIcons = parts != null && parts.Count > 0;
                _value.gameObject.SetActive(!showsIcons);
                _value.supportRichText = true;
                _value.text = cell.HasBonus
                    ? cell.Value + "(" + cell.BaseValue + "<color=" + BonusTextColorHex + ">+" + cell.Bonus + "</color>)"
                    : cell.Value;

                Sprite iconSprite = null;
                var iconColor = Color.white;
                var valueColor = DetailTextColor;
                var showStatIcon = !showsIcons && TryResolveStatIcon(cell, out iconSprite, out iconColor, out valueColor);
                _value.color = valueColor;
                if (_statIcon != null)
                {
                    _statIcon.gameObject.SetActive(showStatIcon);
                    if (showStatIcon)
                    {
                        _statIcon.sprite = iconSprite;
                        _statIcon.color = iconColor;
                    }
                }
                // Shift value smoothly right of the battle icon when shown; otherwise keep flush left.
                if (!showsIcons)
                {
                    var rt = _value.rectTransform;
                    rt.anchorMin = new Vector2(.05f, .03f);
                    rt.anchorMax = new Vector2(.97f, .56f);
                    rt.offsetMin = new Vector2(showStatIcon ? 32f : 0f, 0f);
                    rt.offsetMax = Vector2.zero;
                }

                _costRow.gameObject.SetActive(showsIcons);
                for (var i = 0; i < _icons.Length; i++)
                {
                    var used = showsIcons && i < parts.Count;
                    _icons[i].gameObject.SetActive(used);
                    _amounts[i].gameObject.SetActive(used);
                    if (i < _pluses.Length) _pluses[i].gameObject.SetActive(showsIcons && i < parts.Count - 1);
                    if (!used) continue;
                    _icons[i].texture = LoadCostIcon(parts[i].Resource);
                    _amounts[i].text = parts[i].Amount.ToString();
                }
            }

            private static bool TryResolveStatIcon(OwnedCardStatCell cell, out Sprite sprite, out Color iconColor, out Color valueColor)
            {
                sprite = null;
                iconColor = Color.white;
                valueColor = DetailTextColor;
                switch (cell.IconKind)
                {
                    case OwnedCardStatIconKind.Attack:
                        sprite = Project333.Runtime.Presentation.Battle.TileTextView.GetBattleStatAttackIconSprite(cell.AttackTypeHint, cell.DamageTypeHint);
                        iconColor = Project333.Runtime.Presentation.Battle.TileTextView.GetBattleStatAttackIconColor(cell.DamageTypeHint);
                        return sprite != null;

                    case OwnedCardStatIconKind.Health:
                        sprite = Project333.Runtime.Presentation.Battle.TileTextView.GetBattleStatHeartSprite();
                        iconColor = Color.white; // Heart sprite bakes its battle red pixel color
                        return sprite != null;

                    case OwnedCardStatIconKind.PhysicalDefense:
                        sprite = LoadBattleDefenseIcon(isMagic: false);
                        iconColor = Color.white;
                        return sprite != null;

                    case OwnedCardStatIconKind.MagicDefense:
                        sprite = LoadBattleDefenseIcon(isMagic: true);
                        iconColor = Color.white;
                        return sprite != null;

                    case OwnedCardStatIconKind.AttackType:
                        sprite = Project333.Runtime.Presentation.Battle.TileTextView.GetBattleStatAttackIconSprite(cell.AttackTypeHint, cell.DamageTypeHint);
                        iconColor = cell.DamageTypeHint == DamageType.None
                            ? new Color(.78f, .82f, .86f, .78f)
                            : Project333.Runtime.Presentation.Battle.TileTextView.GetBattleStatAttackIconColor(cell.DamageTypeHint);
                        return sprite != null;

                    case OwnedCardStatIconKind.DamageType:
                        sprite = OwnedCardsPixelIcons.DamageDot();
                        iconColor = Project333.Runtime.Presentation.Battle.TileTextView.GetBattleStatAttackIconColor(cell.DamageTypeHint);
                        valueColor = Color.Lerp(DetailTextColor, iconColor, .35f);
                        return sprite != null;

                    case OwnedCardStatIconKind.Move:
                        sprite = LoadMoveStatIcon();
                        iconColor = cell.CanMoveHint ? DetailMetGreenColor : new Color(.74f, .64f, .64f, .72f);
                        valueColor = cell.CanMoveHint ? new Color(.84f, 1f, .88f, 1f) : DetailMutedTextColor;
                        return sprite != null;

                    case OwnedCardStatIconKind.Durability:
                        valueColor = LevelUpReadyGoldColor;
                        return false;

                    default:
                        return false;
                }
            }
        }
    }
}
