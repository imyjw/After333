using System;
using System.Collections;
using System.Threading;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    // Stage 6 (Items 30, 31, 33) + Stage 1 (CDX-20261228-04):
    // Buy copies of the selected card for account gold, strictly wired to SelectedCardQuote and existing methods
    // (SetCopyPurchaseQuantityToNextFromUi, SetCopyPurchaseQuantityToMaxFromUi, ChangeCopyPurchaseQuantityFromUi,
    // ConfirmCopyPurchaseFromUi). Server decides price, limit, and result; success VFX plays ONLY on server-confirmed
    // completion while the same card is open.
    public sealed partial class OwnedCardsSceneController
    {
        public const string CopyPurchaseButtonReadyResourcePath = "Project333/OwnedCards/CopyPurchaseButton_Ready";
        public const string CopyPurchaseButtonPressedResourcePath = "Project333/OwnedCards/CopyPurchaseButton_Pressed";
        public const string CardCopyIconResourcePath = "Project333/OwnedCards/CardCopyIcon";

        private static readonly Color CopyBuyTealButtonColor = new Color(.11f, .49f, .51f, .96f);
        private static readonly Color CopyBuyTealRimColor = new Color(.36f, .84f, .82f, .86f);
        private static readonly Color CopyBuyQuickButtonColor = new Color(.14f, .34f, .38f, .94f);
        private static readonly Color CopyBuyConfirmButtonColor = new Color(.12f, .52f, .50f, .98f);
        private static readonly Color CopyBuyCancelButtonColor = new Color(.16f, .21f, .26f, .94f);

        private static Sprite s_copyPurchaseReadySprite;
        private static Sprite s_copyPurchasePressedSprite;
        private static Sprite s_cardCopyIconSprite;
        private static bool s_copyPurchaseSpritesLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCopyPurchaseSpriteCache()
        {
            s_copyPurchaseSpritesLoaded = false;
            s_copyPurchaseReadySprite = null;
            s_copyPurchasePressedSprite = null;
            s_cardCopyIconSprite = null;
        }

        private static void EnsureCopyPurchaseSpritesLoaded()
        {
            EnsureLevelUpButtonSpritesLoaded();
            if (s_copyPurchaseSpritesLoaded && s_copyPurchaseReadySprite != null && s_cardCopyIconSprite != null) return;
            s_copyPurchaseSpritesLoaded = true;
            s_copyPurchaseReadySprite = Resources.Load<Sprite>(CopyPurchaseButtonReadyResourcePath);
            s_copyPurchasePressedSprite = Resources.Load<Sprite>(CopyPurchaseButtonPressedResourcePath);
            s_cardCopyIconSprite = Resources.Load<Sprite>(CardCopyIconResourcePath);
        }

        private static Sprite ResolveCardCopyIconSprite()
        {
            EnsureCopyPurchaseSpritesLoaded();
            return s_cardCopyIconSprite != null ? s_cardCopyIconSprite : OwnedCardsPixelIcons.MiniCard();
        }

        private Button _copyPurchaseButton;
        private Image _copyPurchaseButtonFrame;
        private RectTransform _copyPurchaseTitleRow;
        private Image _copyPurchaseButtonIcon;
        private Text _copyPurchaseButtonLabel;
        private RectTransform _copyPurchasePriceRow;
        private Text _copyPurchasePriceText;
        private RectTransform _copyPurchasePopup;
        private Text _copyPurchaseTitleText;
        private Text _copyPurchaseCardNameText;
        private Text _copyPurchaseInfoText;
        private Text _copyPurchaseQuantityText;
        private Text _copyPurchaseTotalText;
        private Text _copyPurchaseBalanceAfterText;
        private Text _copyPurchaseNextLabel;
        private Text _copyPurchaseMaxLabel;
        private Text _copyPurchaseConfirmLabel;
        private Text _copyPurchaseCancelLabel;
        private Button _copyPurchaseConfirmButton, _minusCopies, _plusCopies, _nextCopies, _maxCopies, _cancelCopies;
        private string _purchaseCardId;
        private int _copyPurchaseQuantity = 1;
        private bool _isPurchasingCopies;
        private CancellationTokenSource _copyPurchaseCancellation;

        // Stage 6 #33: pooled server-confirmed copy purchase success VFX elements (0-GC)
        private Coroutine _copyPurchaseVfxCoroutine;
        private readonly Image[] _copyFlyTokens = new Image[3];
        private Text _copyGainPopupText;
        private Image _copyNewlyReadyGlow;
        private bool _copyPurchaseVfxActive;

        public bool IsCopyPurchasePopupOpen => _copyPurchasePopup != null && _copyPurchasePopup.gameObject.activeSelf;
        public int CopyPurchaseQuantity => _copyPurchaseQuantity;
        public bool IsCopyPurchaseSuccessVfxActive => _copyPurchaseVfxActive;

        private void EnsureCopyPurchaseUi(RectTransform panel)
        {
            if (panel == null) return;

            EnsureCopyPurchaseSpritesLoaded();
            // Copy purchase button matches LevelUpButton's Clean Soft Bevel 9-slice design and 2-tier layout (user 2026-12-28).
            var button = GalleryRect(panel, "CopyPurchaseButton");
            Region(button, RightColumnMin, .042f, .716f, .204f);
            var squareOutline = button.GetComponent<Outline>();
            if (squareOutline != null) squareOutline.enabled = false;
            _copyPurchaseButtonFrame = DetailFrame(button, "BuyRim", 0f, 20, 4);
            _copyPurchaseButton = GalleryComponent<Button>(button);
            var buttonImage = GalleryComponent<Image>(button);
            _copyPurchaseButton.targetGraphic = buttonImage;
            _copyPurchaseButton.onClick.RemoveListener(OpenCopyPurchaseFromUi);
            _copyPurchaseButton.onClick.AddListener(OpenCopyPurchaseFromUi);

            var hasCustomSprites = s_copyPurchaseReadySprite != null && s_levelUpDisabledSprite != null;
            if (hasCustomSprites)
            {
                buttonImage.sprite = s_copyPurchaseReadySprite;
                buttonImage.type = Image.Type.Sliced;
                buttonImage.color = Color.white;
                _copyPurchaseButtonFrame.gameObject.SetActive(false);
                _copyPurchaseButton.transition = Selectable.Transition.SpriteSwap;
                var spriteState = _copyPurchaseButton.spriteState;
                spriteState.highlightedSprite = s_copyPurchaseReadySprite;
                spriteState.pressedSprite = s_copyPurchasePressedSprite != null ? s_copyPurchasePressedSprite : s_copyPurchaseReadySprite;
                spriteState.selectedSprite = s_copyPurchaseReadySprite;
                spriteState.disabledSprite = s_levelUpDisabledSprite;
                _copyPurchaseButton.spriteState = spriteState;
            }
            else
            {
                PaintCollectionPanel(button, CopyBuyTealButtonColor);
                RoundCorners(button, 20);
                _copyPurchaseButtonFrame.gameObject.SetActive(true);
                _copyPurchaseButtonFrame.color = CopyBuyTealRimColor;
                _copyPurchaseButton.transition = Selectable.Transition.ColorTint;
            }

            // Cleanly hide legacy single-row / vertical containers when re-materializing.
            var legacyRow = button.Find("ContentRow");
            var legacyBody = button.Find("ButtonBody");

            // Line 1 (matches LevelUpButton title row .45..83): uploaded pixel card icon + crisp title
            _copyPurchaseTitleRow = GalleryRect(button, "BuyTitleRow");
            Region(_copyPurchaseTitleRow, .06f, LevelUpTitleBottom, .94f, LevelUpTitleTop);
            var titleH = GalleryComponent<HorizontalLayoutGroup>(_copyPurchaseTitleRow);
            ConfigureIconRow(titleH, 8f, TextAnchor.MiddleCenter);

            var existingIcon = (legacyBody != null ? legacyBody.Find("BuyIcon") : null)
                ?? (legacyRow != null ? legacyRow.Find("BuyIcon") : null)
                ?? button.Find("BuyIcon");
            if (existingIcon != null && existingIcon.parent != _copyPurchaseTitleRow) existingIcon.SetParent(_copyPurchaseTitleRow, false);
            var btnIconRect = GalleryRect(_copyPurchaseTitleRow, "BuyIcon");
            _copyPurchaseButtonIcon = GalleryComponent<Image>(btnIconRect);
            _copyPurchaseButtonIcon.sprite = ResolveCardCopyIconSprite();
            _copyPurchaseButtonIcon.preserveAspect = true;
            _copyPurchaseButtonIcon.color = Color.white;
            _copyPurchaseButtonIcon.raycastTarget = false;
            var btnIconLayout = GalleryComponent<LayoutElement>(btnIconRect);
            btnIconLayout.preferredWidth = 28f;
            btnIconLayout.preferredHeight = 36f;

            var existingLabel = (legacyBody != null ? legacyBody.Find("Label") : null)
                ?? (legacyRow != null ? legacyRow.Find("Label") : null)
                ?? button.Find("Label");
            if (existingLabel != null && existingLabel.parent != _copyPurchaseTitleRow) existingLabel.SetParent(_copyPurchaseTitleRow, false);
            if (legacyRow != null) legacyRow.gameObject.SetActive(false);
            if (legacyBody != null) legacyBody.gameObject.SetActive(false);

            _copyPurchaseButtonLabel = DetailLabel(_copyPurchaseTitleRow, "Label", 30, TextAnchor.MiddleCenter);
            _copyPurchaseButtonLabel.text = After333Localization.T("collection.buy_title");
            _copyPurchaseButtonLabel.color = DetailTextColor;
            _copyPurchaseButtonLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _copyPurchaseButtonLabel.verticalOverflow = VerticalWrapMode.Overflow;
            _copyPurchaseButtonLabel.resizeTextForBestFit = false;
            var oldLabelLayout = _copyPurchaseButtonLabel.GetComponent<LayoutElement>();
            if (oldLabelLayout != null) oldLabelLayout.ignoreLayout = false;
            btnIconRect.SetSiblingIndex(0);
            _copyPurchaseButtonLabel.transform.SetSiblingIndex(1);

            // Line 2 (matches LevelUpButton gold/stardust row .17..51): server gold icon + unit price
            _copyPurchasePriceRow = GalleryRect(button, "BuyPriceRow");
            Region(_copyPurchasePriceRow, .06f, .17f, .94f, .51f);
            var priceH = GalleryComponent<HorizontalLayoutGroup>(_copyPurchasePriceRow);
            ConfigureIconRow(priceH, 6f, TextAnchor.MiddleCenter);
            var priceGoldIcon = GalleryRect(_copyPurchasePriceRow, "ServerGoldIcon");
            var priceGoldImg = GalleryComponent<RawImage>(priceGoldIcon);
            priceGoldImg.texture = Resources.Load<Texture2D>(AccountWalletView.GoldResourcePath);
            priceGoldImg.raycastTarget = false;
            var priceGoldLayout = GalleryComponent<LayoutElement>(priceGoldIcon);
            priceGoldLayout.preferredWidth = 36f;
            priceGoldLayout.preferredHeight = 36f;
            _copyPurchasePriceText = DetailLabel(_copyPurchasePriceRow, "PriceText", 28, TextAnchor.MiddleCenter);
            _copyPurchasePriceText.color = LevelUpReadyGoldColor;
            _copyPurchasePriceText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _copyPurchasePriceText.verticalOverflow = VerticalWrapMode.Overflow;
            priceGoldIcon.SetSiblingIndex(0);
            _copyPurchasePriceText.transform.SetSiblingIndex(1);

            // Stage 6 #31: Copy Purchase Modal
            _copyPurchasePopup = GalleryRect(panel, "CopyPurchasePopup");
            StretchFull(_copyPurchasePopup);
            PaintCollectionPanel(_copyPurchasePopup, new Color(.004f, .010f, .016f, .72f));
            var box = GalleryRect(_copyPurchasePopup, "Box");
            Region(box, .24f, .13f, .76f, .87f);
            StyleStonePanel(box, CollectionPopupPanel, 22, CollectionBronze);

            _copyPurchaseTitleText = DetailLabel(box, "Title", 30, TextAnchor.MiddleCenter);
            _copyPurchaseTitleText.text = After333Localization.T("collection.buy_title");
            Region(_copyPurchaseTitleText.rectTransform, .05f, .865f, .95f, .965f);

            _copyPurchaseCardNameText = DetailLabel(box, "CardName", 26, TextAnchor.MiddleCenter);
            _copyPurchaseCardNameText.color = DetailStarFilledColor;
            Region(_copyPurchaseCardNameText.rectTransform, .05f, .775f, .95f, .860f);

            _copyPurchaseInfoText = DetailLabel(box, "Info", 19, TextAnchor.MiddleCenter);
            _copyPurchaseInfoText.color = DetailMutedTextColor;
            _copyPurchaseInfoText.resizeTextForBestFit = true;
            _copyPurchaseInfoText.resizeTextMinSize = 14;
            _copyPurchaseInfoText.resizeTextMaxSize = 19;
            Region(_copyPurchaseInfoText.rectTransform, .05f, .615f, .95f, .770f);

            // Quantity selector row: [−]  quantity  [+]
            _minusCopies = CopyPurchaseButton(box, "MinusButton", "−", .14f, .475f, .30f, .595f, () => ChangeCopyPurchaseQuantityFromUi(-1));
            _copyPurchaseQuantityText = DetailLabel(box, "Quantity", 30, TextAnchor.MiddleCenter);
            _copyPurchaseQuantityText.text = After333Localization.Tf("collection.buy_qty", 1);
            Region(_copyPurchaseQuantityText.rectTransform, .32f, .475f, .68f, .595f);
            _plusCopies = CopyPurchaseButton(box, "PlusButton", "+", .70f, .475f, .86f, .595f, () => ChangeCopyPurchaseQuantityFromUi(1));

            // Quick-select row: [다음 강화]  [최대]
            _nextCopies = CopyPurchaseButton(box, "NextUpgradeButton", After333Localization.T("collection.buy_next"), .14f, .355f, .485f, .455f, SetCopyPurchaseQuantityToNextFromUi);
            _nextCopies.image.color = CopyBuyQuickButtonColor;
            _copyPurchaseNextLabel = _nextCopies.GetComponentInChildren<Text>(true);
            _maxCopies = CopyPurchaseButton(box, "MaxButton", After333Localization.T("collection.buy_max"), .515f, .355f, .86f, .455f, SetCopyPurchaseQuantityToMaxFromUi);
            _maxCopies.image.color = CopyBuyQuickButtonColor;
            _copyPurchaseMaxLabel = _maxCopies.GetComponentInChildren<Text>(true);

            // Total Gold + Balance After Purchase
            _copyPurchaseTotalText = DetailLabel(box, "Total", 22, TextAnchor.MiddleCenter);
            _copyPurchaseTotalText.color = LevelUpReadyGoldColor;
            _copyPurchaseTotalText.resizeTextForBestFit = true;
            _copyPurchaseTotalText.resizeTextMinSize = 15;
            _copyPurchaseTotalText.resizeTextMaxSize = 22;
            Region(_copyPurchaseTotalText.rectTransform, .05f, .255f, .95f, .340f);

            _copyPurchaseBalanceAfterText = DetailLabel(box, "BalanceAfter", 20, TextAnchor.MiddleCenter);
            _copyPurchaseBalanceAfterText.color = DetailMetGreenColor;
            _copyPurchaseBalanceAfterText.resizeTextForBestFit = true;
            _copyPurchaseBalanceAfterText.resizeTextMinSize = 14;
            _copyPurchaseBalanceAfterText.resizeTextMaxSize = 20;
            Region(_copyPurchaseBalanceAfterText.rectTransform, .05f, .185f, .95f, .255f);

            // Action buttons: [구매]  [취소]
            _copyPurchaseConfirmButton = CopyPurchaseButton(box, "ConfirmButton", After333Localization.T("collection.buy_confirm"), .12f, .045f, .485f, .165f, ConfirmCopyPurchaseFromUi);
            _copyPurchaseConfirmButton.image.color = CopyBuyConfirmButtonColor;
            _copyPurchaseConfirmLabel = _copyPurchaseConfirmButton.GetComponentInChildren<Text>(true);
            _cancelCopies = CopyPurchaseButton(box, "CancelButton", After333Localization.T("common.cancel"), .515f, .045f, .88f, .165f, CloseCopyPurchaseFromUi);
            _cancelCopies.image.color = CopyBuyCancelButtonColor;
            _copyPurchaseCancelLabel = _cancelCopies.GetComponentInChildren<Text>(true);

            EnsureCopyPurchaseVfxElements(panel);

            _copyPurchasePopup.SetAsLastSibling();
            _copyPurchasePopup.gameObject.SetActive(_purchaseCardId != null);
            RefreshCopyPurchaseButton();
        }

        private void EnsureCopyPurchaseVfxElements(RectTransform panel)
        {
            var vfxRoot = GalleryRect(panel, "CopyPurchaseVfxRoot");
            StretchFull(vfxRoot);
            vfxRoot.SetAsLastSibling();

            for (var i = 0; i < _copyFlyTokens.Length; i++)
            {
                var tokenRect = GalleryRect(vfxRoot, "FlyToken_" + i);
                tokenRect.anchorMin = tokenRect.anchorMax = new Vector2(.5f, .5f);
                tokenRect.pivot = new Vector2(.5f, .5f);
                tokenRect.sizeDelta = new Vector2(32f, 42f);
                var img = GalleryComponent<Image>(tokenRect);
                img.sprite = ResolveCardCopyIconSprite();
                img.preserveAspect = true;
                img.color = Color.white;
                img.raycastTarget = false;
                tokenRect.gameObject.SetActive(false);
                _copyFlyTokens[i] = img;
            }

            _copyGainPopupText = DetailLabel(vfxRoot, "CopyGainPopup", 30, TextAnchor.MiddleCenter);
            _copyGainPopupText.color = DetailMetGreenColor;
            _copyGainPopupText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _copyGainPopupText.verticalOverflow = VerticalWrapMode.Overflow;
            _copyGainPopupText.rectTransform.anchorMin = _copyGainPopupText.rectTransform.anchorMax = new Vector2(.5f, .5f);
            _copyGainPopupText.rectTransform.sizeDelta = new Vector2(140f, 44f);
            _copyGainPopupText.gameObject.SetActive(false);

            if (_detailCopyProgressRoot != null)
            {
                var glowRect = GalleryRect(_detailCopyProgressRoot, "CopyNewlyReadyGlow");
                StretchFull(glowRect, -12f);
                glowRect.SetAsFirstSibling();
                _copyNewlyReadyGlow = GalleryComponent<Image>(glowRect);
                OwnedCardRoundedSprites.ApplySliced(_copyNewlyReadyGlow, OwnedCardRoundedSprites.OuterGlow(10, 12));
                _copyNewlyReadyGlow.color = new Color(.36f, .98f, .58f, 0f);
                _copyNewlyReadyGlow.raycastTarget = false;
                glowRect.gameObject.SetActive(false);
            }
        }

        private void RefreshCopyPurchaseLocalizedLabels()
        {
            if (_copyPurchaseTitleText != null) _copyPurchaseTitleText.text = After333Localization.T("collection.buy_title");
            if (_copyPurchaseNextLabel != null) _copyPurchaseNextLabel.text = After333Localization.T("collection.buy_next");
            if (_copyPurchaseMaxLabel != null) _copyPurchaseMaxLabel.text = After333Localization.T("collection.buy_max");
            if (_copyPurchaseConfirmLabel != null) _copyPurchaseConfirmLabel.text = After333Localization.T("collection.buy_confirm");
            if (_copyPurchaseCancelLabel != null) _copyPurchaseCancelLabel.text = After333Localization.T("common.cancel");
            RefreshCopyPurchaseButton();
        }

        private Button CopyPurchaseButton(RectTransform parent, string name, string label, float x0, float y0, float x1, float y1,
            UnityEngine.Events.UnityAction onClick)
        {
            var rect = GalleryRect(parent, name);
            Region(rect, x0, y0, x1, y1);
            PaintCollectionPanel(rect, DetailBadgeColor);
            RoundCorners(rect, 12);
            DetailFrame(rect, "Rim", 0f, 12, 2).color = new Color(.44f, .60f, .62f, .45f);
            var button = GalleryComponent<Button>(rect);
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.disabledColor = new Color(.44f, .46f, .50f, .42f);
            button.colors = colors;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
            var text = DetailLabel(rect, "Label", 22, TextAnchor.MiddleCenter);
            text.text = label;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = 22;
            StretchFull(text.rectTransform, 4f);
            return button;
        }

        // Same rule as the server's RewardCardEligibility: reward-enabled, upgradeable, not the Master card.
        private bool TryGetSelectedCopyPurchase(out int remaining, out long unitGold, out CardRarity rarity)
        {
            remaining = 0; unitGold = 0; rarity = CardRarity.Common;
            if (IsTutorialCollectionMode || string.IsNullOrWhiteSpace(_selectedCardId)) return false;
            var record = ResolveCurrentRecord(_selectedCardId);
            if (record == null || !record.IncludeInRewards ||
                string.Equals(record.Id, "Master", StringComparison.OrdinalIgnoreCase)) return false;
            try { if (!CardUpgradeRules.IsCardUpgradeable(record.ToDefinition())) return false; }
            catch (Exception) { return false; }
            rarity = record.Rarity;
            unitGold = EconomyConfigState.CopyGoldCost(rarity);
            if (unitGold <= 0) return false;
            _ownedCardLookup.TryGetValue(_selectedCardId, out var owned);
            remaining = EconomyConfigState.RemainingCopiesToMax(owned?.ResolvedUpgradeLevel ?? 0, owned?.ResolvedCopyCount ?? 0);
            return true;
        }

        private void RefreshCopyPurchaseButton()
        {
            if (_copyPurchaseButton == null) return;
            EnsureCopyPurchaseSpritesLoaded();
            var purchasable = TryGetSelectedCopyPurchase(out var remaining, out var unitGold, out _);
            _copyPurchaseButton.gameObject.SetActive(purchasable);
            LayoutDetailActionButtons();
            if (!purchasable) { CloseCopyPurchasePopup(); return; }
            var busy = _isRefreshing || _isUpgradingCard || _isPurchasingCopies || PendingAccountOperation.HasAnyPending(AccountServerUrl);
            var hasRemaining = remaining > 0;
            var canBuy = hasRemaining && !busy;
            _copyPurchaseButton.interactable = canBuy;

            var buttonImage = _copyPurchaseButton.GetComponent<Image>();
            var hasCustomSprites = s_copyPurchaseReadySprite != null && s_levelUpDisabledSprite != null;
            if (hasCustomSprites && buttonImage != null)
            {
                buttonImage.sprite = canBuy ? s_copyPurchaseReadySprite : s_levelUpDisabledSprite;
                buttonImage.type = Image.Type.Sliced;
                buttonImage.color = Color.white;
                if (_copyPurchaseButtonFrame != null) _copyPurchaseButtonFrame.gameObject.SetActive(false);
            }
            else if (buttonImage != null)
            {
                buttonImage.color = canBuy ? CopyBuyTealButtonColor : LevelUpBlockedColor;
            }

            if (_copyPurchaseButtonIcon != null)
            {
                _copyPurchaseButtonIcon.sprite = ResolveCardCopyIconSprite();
                _copyPurchaseButtonIcon.color = canBuy ? Color.white : new Color(1f, 1f, 1f, .7f);
            }
            if (_copyPurchaseTitleRow != null)
                Region(_copyPurchaseTitleRow, .06f, hasRemaining ? LevelUpTitleBottom : .14f, .94f, hasRemaining ? LevelUpTitleTop : .86f);
            if (_copyPurchaseButtonLabel != null)
            {
                _copyPurchaseButtonLabel.text = hasRemaining
                    ? After333Localization.T("collection.buy_title")
                    : After333Localization.T("collection.buy_button_maxed");
                _copyPurchaseButtonLabel.fontSize = hasRemaining ? 30 : 19;
                var labelColor = DetailTextColor;
                labelColor.a = canBuy ? 1f : .82f;
                _copyPurchaseButtonLabel.color = labelColor;
            }
            if (_copyPurchasePriceRow != null) _copyPurchasePriceRow.gameObject.SetActive(hasRemaining);
            if (_copyPurchasePriceText != null && hasRemaining)
            {
                _copyPurchasePriceText.text = unitGold.ToString();
                _copyPurchasePriceText.color = canBuy ? LevelUpReadyGoldColor : DetailMutedTextColor;
            }
            if (IsCopyPurchasePopupOpen) RefreshCopyPurchasePopup();
        }

        // Quantities are server-configured. Zero affordable copies keeps a one-copy preview, never a payable order.
        public readonly struct CardPurchaseQuote
        {
            public readonly int Owned, NeededForNext, NeededForMax, Affordable, Quantity;
            public readonly long UnitGold, TotalGold, BalanceAfter, GoldShortfall, StardustShortfall;
            public bool CanPay => Quantity > 0 && Quantity <= Affordable && UnitGold > 0;
            public int NextQuantity => Math.Min(NeededForNext, Affordable);

            internal CardPurchaseQuote(int copies, int level, long gold, long stardust, long unit, int requested)
            {
                Owned = Math.Max(0, copies);
                NeededForMax = EconomyConfigState.RemainingCopiesToMax(level, Owned);
                UnitGold = unit;
                Affordable = unit > 0 ? (int)Math.Min(NeededForMax, Math.Max(0L, gold) / unit) : 0;
                Quantity = Math.Max(1, Math.Min(requested, Affordable));
                TotalGold = Quantity * unit;
                BalanceAfter = gold - TotalGold;
                NeededForNext = 0;
                GoldShortfall = StardustShortfall = 0;
                if (EconomyConfigState.TryGetNextUpgradeCost(level, out var cost))
                {
                    NeededForNext = Math.Max(0, cost.RequiredCopyCount - Owned);
                    GoldShortfall = Math.Max(0L, cost.RequiredResourceGold - gold);
                    StardustShortfall = Math.Max(0L, cost.RequiredStardust - stardust);
                }
            }
        }

        public CardPurchaseQuote SelectedCardQuote
        {
            get
            {
                _ownedCardLookup.TryGetValue(_selectedCardId, out var card);
                TryGetSelectedCopyPurchase(out _, out var unit, out _);
                return new CardPurchaseQuote(card?.ResolvedCopyCount ?? 0, card?.ResolvedUpgradeLevel ?? 0,
                    DisplayedCollectionGold, DisplayedCollectionStardust, unit, _copyPurchaseQuantity);
            }
        }

        public void OpenCopyPurchaseFromUi()
        {
            if (!_isCardDetailOpen || RequestBusy || IsCopyPurchasePopupOpen || _loadFailed ||
                PendingAccountOperation.HasAnyPending(AccountServerUrl) ||
                !TryGetSelectedCopyPurchase(out var remaining, out _, out _) || remaining <= 0) return;
            _copyPurchaseQuantity = 1;
            _purchaseCardId = _selectedCardId;
            _copyPurchasePopup.gameObject.SetActive(true);
            _copyPurchasePopup.SetAsLastSibling();
            RefreshDetailCardArrows();
            RefreshUpgradeButtonState();
        }

        private void SelectQuantity(int requested)
        {
            if (!IsCopyPurchasePopupOpen || RequestBusy) return;
            _copyPurchaseQuantity = Mathf.Clamp(requested, 1, Math.Max(1, SelectedCardQuote.Affordable));
            RefreshCopyPurchasePopup();
        }

        public void ChangeCopyPurchaseQuantityFromUi(int delta) => SelectQuantity(_copyPurchaseQuantity + delta);
        public void SetCopyPurchaseQuantityToMaxFromUi() => SelectQuantity(SelectedCardQuote.Affordable);
        public void SetCopyPurchaseQuantityToNextFromUi()
        {
            var quote = SelectedCardQuote;
            if (quote.NeededForNext > 0 && quote.Affordable >= quote.NeededForNext)
                SelectQuantity(quote.NextQuantity);
        }

        public void CloseCopyPurchaseFromUi()
        {
            if (_isPurchasingCopies || !IsCopyPurchasePopupOpen) return;
            CloseCopyPurchasePopup();
            RefreshUpgradeButtonState();
        }

        private void CloseCopyPurchasePopup()
        {
            _purchaseCardId = null;
            if (_copyPurchasePopup != null) _copyPurchasePopup.gameObject.SetActive(false);
            RefreshDetailCardArrows();
        }

        private void RefreshCopyPurchasePopup()
        {
            if (!IsCopyPurchasePopupOpen) return;
            var quote = SelectedCardQuote;
            if (_purchaseCardId != _selectedCardId || quote.NeededForMax <= 0 || quote.UnitGold <= 0)
            {
                CloseCopyPurchasePopup();
                return;
            }
            _copyPurchaseQuantity = quote.Quantity;
            var displayName = ResolveDisplayName(_selectedCardId);
            if (_copyPurchaseCardNameText != null) _copyPurchaseCardNameText.text = displayName;

            var ownedNextLine = quote.NeededForNext > 0
                ? After333Localization.Tf("collection.buy_owned_next", quote.Owned, quote.NeededForNext)
                : After333Localization.Tf("collection.buy_owned_ready", quote.Owned);
            var maxPriceLine = After333Localization.Tf("collection.buy_info", displayName, quote.NeededForMax, quote.UnitGold);
            // Strip duplicated card name first line from buy_info when dedicated CardName label is present
            var newlineIndex = maxPriceLine.IndexOf('\n');
            var priceSummary = newlineIndex >= 0 ? maxPriceLine.Substring(newlineIndex + 1) : maxPriceLine;
            _copyPurchaseInfoText.text = ownedNextLine + "\n" + priceSummary;

            _copyPurchaseQuantityText.text = After333Localization.Tf("collection.buy_qty", quote.Quantity);
            _copyPurchaseTotalText.text = _isPurchasingCopies ? After333Localization.T("collection.buying")
                : !quote.CanPay ? After333Localization.Tf("collection.buy_no_gold", 1, quote.UnitGold)
                : After333Localization.Tf("collection.buy_total", quote.TotalGold, DisplayedCollectionGold);
            _copyPurchaseTotalText.color = !quote.CanPay && !_isPurchasingCopies ? DetailShortageRedColor : LevelUpReadyGoldColor;

            if (_copyPurchaseBalanceAfterText != null)
            {
                if (_isPurchasingCopies)
                {
                    _copyPurchaseBalanceAfterText.text = string.Empty;
                }
                else if (quote.CanPay)
                {
                    _copyPurchaseBalanceAfterText.text = After333Localization.Tf("collection.buy_balance_after", quote.BalanceAfter);
                    _copyPurchaseBalanceAfterText.color = DetailMetGreenColor;
                }
                else
                {
                    // Never show a negative balance when gold cannot afford even 1 copy.
                    _copyPurchaseBalanceAfterText.text = After333Localization.Tf("collection.buy_insufficient_balance", DisplayedCollectionGold);
                    _copyPurchaseBalanceAfterText.color = DetailShortageRedColor;
                }
            }

            var editable = !RequestBusy && !PendingAccountOperation.HasAnyPending(AccountServerUrl);
            SetCopyButtonState(_minusCopies, editable && quote.Quantity > 1);
            SetCopyButtonState(_plusCopies, editable && quote.Quantity < quote.Affordable);
            SetCopyButtonState(_maxCopies, editable && quote.Quantity < quote.Affordable);
            SetCopyButtonState(_nextCopies, editable && quote.NeededForNext > 0 && quote.Affordable >= quote.NeededForNext);
            SetCopyButtonState(_cancelCopies, !_isPurchasingCopies);
            SetCopyButtonState(_copyPurchaseConfirmButton, editable && quote.CanPay);
        }

        private static void SetCopyButtonState(Button button, bool interactable)
        {
            if (button == null) return;
            button.interactable = interactable;
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                var c = DetailTextColor;
                c.a = interactable ? 1f : .42f;
                label.color = c;
            }
        }

        public async void ConfirmCopyPurchaseFromUi()
        {
            if (!IsCopyPurchasePopupOpen || !_isCardDetailOpen || _purchaseCardId != _selectedCardId ||
                RequestBusy || _loadFailed || PendingAccountOperation.HasAnyPending(AccountServerUrl)) return;
            if (!SessionMatches)
            {
                if (isActiveAndEnabled) StartCollectionSession();
                return;
            }
            var quote = SelectedCardQuote;
            if (!quote.CanPay || quote.Quantity != _copyPurchaseQuantity)
            {
                RefreshCopyPurchasePopup();
                return;
            }

            var cardId = _purchaseCardId;
            _ownedCardLookup.TryGetValue(cardId, out var beforeOwned);
            var cardAssetBefore = ResolveCardAsset(cardId);
            var wasUpgradeReadyBefore = IsGridCardUpgradeReady(beforeOwned?.ResolvedCopyCount ?? 0,
                beforeOwned?.ResolvedUpgradeLevel ?? 0, cardAssetBefore);
            var progressBefore = _detailModel != null && _detailModel.ShowsCopyProgressBar ? _detailModel.CopyProgress : 0f;

            var request = _copyPurchaseCancellation = new CancellationTokenSource();
            _isPurchasingCopies = true;
            SetStatus(After333Localization.T("collection.buying"));
            RefreshRequestControls();
            try
            {
                var response = await new ServerCardCollectionClient(_collectionUrl).PurchaseCardCopiesAsync(
                    _collectionToken, cardId, quote.Quantity, quote.UnitGold, request.Token);
                if (!IsCurrent(request, _copyPurchaseCancellation)) return;
                ApplyConfirmedCopyPurchaseResponse(response, cardId, progressBefore, wasUpgradeReadyBefore);
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            catch (Exception ex)
            {
                if (!IsCurrent(request, _copyPurchaseCancellation)) return;
                CloseCopyPurchasePopup();
                SetStatus(PendingAccountOperation.HasPending(_collectionUrl, ServerCardCollectionClient.CopyPurchaseOperation)
                    ? After333Localization.T("collection.pending_result") : After333Localization.Tf("collection.buy_failed", ex.Message));
            }
            finally
            {
                EndRequest(request, ref _copyPurchaseCancellation, ref _isPurchasingCopies);
            }
        }

        // Separated cleanly so both live server confirmation and EditMode/PlayMode tests exercise the exact same path
        // without double-applying wallet/copies or firing VFX on unconfirmed responses.
        private void ApplyConfirmedCopyPurchaseResponse(
            PurchaseCardCopiesResponse response,
            string cardId,
            float progressBefore,
            bool wasUpgradeReadyBefore)
        {
            if (response == null || response.ResolvedCard == null || response.ResolvedQuantity <= 0) return;
            AccountSessionState.ApplyPurchaseCardCopiesResponse(response);
            _ownedCardLookup[cardId] = response.ResolvedCard;
            CloseCopyPurchasePopup();
            SetAccountTextFromSession();
            RebuildCardGridEntries();
            RefreshSelectionAndPage();
            SetStatus(After333Localization.Tf("collection.bought", ResolveDisplayName(cardId),
                response.ResolvedQuantity, response.ResolvedResourceGoldCost));

            // Stage 6 #33: play success VFX ONLY if server confirmed AND the same card is currently open.
            if (_isCardDetailOpen && string.Equals(_selectedCardId, cardId, StringComparison.OrdinalIgnoreCase))
            {
                var isUpgradeReadyAfter = IsGridCardUpgradeReady(response.ResolvedCard.ResolvedCopyCount,
                    response.ResolvedCard.ResolvedUpgradeLevel, ResolveCardAsset(cardId));
                var newlyReady = !wasUpgradeReadyBefore && isUpgradeReadyAfter;
                var progressAfter = _detailModel != null && _detailModel.ShowsCopyProgressBar ? _detailModel.CopyProgress : progressBefore;
                PlayCopyPurchaseSuccessVfx(response.ResolvedQuantity, progressBefore, progressAfter, newlyReady);
            }
        }

        private void PlayCopyPurchaseSuccessVfx(int quantity, float fromProgress, float toProgress, bool newlyUpgradeReady)
        {
            StopCopyPurchaseSuccessVfx();
            if (quantity <= 0 || !_isCardDetailOpen || _detailPanelRoot == null) return;
            _copyPurchaseVfxActive = true;
            if (!CanAnimateDetail)
            {
                // In Edit Mode (non-playing tests), record cleanly without starting a coroutine.
                if (_copyGainPopupText != null)
                {
                    _copyGainPopupText.text = "+" + quantity;
                    _copyGainPopupText.gameObject.SetActive(true);
                }
                if (_copyNewlyReadyGlow != null) _copyNewlyReadyGlow.gameObject.SetActive(newlyUpgradeReady);
                return;
            }

            _copyPurchaseVfxCoroutine = StartCoroutine(AnimateCopyPurchaseSuccessVfx(quantity, fromProgress, toProgress, newlyUpgradeReady));
        }

        private IEnumerator AnimateCopyPurchaseSuccessVfx(int quantity, float fromProgress, float toProgress, bool newlyUpgradeReady)
        {
            var tokenCount = Mathf.Clamp(quantity, 1, _copyFlyTokens.Length);
            var panel = _detailPanelRoot;
            var startLocal = _copyPurchaseButton != null
                ? LocalCenterIn(panel, (RectTransform)_copyPurchaseButton.transform)
                : new Vector2(-280f, -340f);
            var targetLocal = _detailOwnershipText != null
                ? LocalCenterIn(panel, _detailOwnershipText.rectTransform)
                : new Vector2(-280f, -240f);

            const float flyDuration = .36f;
            const float stagger = .07f;
            const float postDuration = .72f;
            var totalFly = flyDuration + (tokenCount - 1) * stagger;
            var tStart = Time.unscaledTime;

            // Phase 1: fly 1..3 mini card tokens from purchase button toward owned copy count
            while (true)
            {
                var elapsed = Time.unscaledTime - tStart;
                for (var i = 0; i < _copyFlyTokens.Length; i++)
                {
                    var img = _copyFlyTokens[i];
                    if (img == null) continue;
                    if (i >= tokenCount) { img.gameObject.SetActive(false); continue; }
                    var localT = (elapsed - i * stagger) / flyDuration;
                    var visible = localT >= 0f && localT < 1f;
                    img.gameObject.SetActive(visible);
                    if (!visible) continue;
                    var u = Mathf.Clamp01(localT);
                    var eased = 1f - (1f - u) * (1f - u);
                    var pos = Vector2.Lerp(startLocal, targetLocal, eased);
                    pos.y += Mathf.Sin(u * Mathf.PI) * (54f + i * 10f);
                    pos.x += (i - (tokenCount - 1) * .5f) * 26f * Mathf.Sin(u * Mathf.PI);
                    img.rectTransform.anchoredPosition = pos;
                    img.rectTransform.localScale = Vector3.one * Mathf.Lerp(.95f, .62f, eased);
                    img.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(-12f + i * 10f, 6f, eased));
                }

                if (elapsed >= totalFly) break;
                yield return null;
            }
            for (var i = 0; i < _copyFlyTokens.Length; i++)
                if (_copyFlyTokens[i] != null) _copyFlyTokens[i].gameObject.SetActive(false);

            // Phase 2: arrival +N popup, animated copy progress bar update, and glow ONLY if newly upgrade-ready
            if (_copyGainPopupText != null)
            {
                _copyGainPopupText.text = "+" + quantity;
                _copyGainPopupText.color = DetailMetGreenColor;
                _copyGainPopupText.rectTransform.anchoredPosition = targetLocal + new Vector2(115f, 0f);
                _copyGainPopupText.gameObject.SetActive(true);
            }
            if (_copyNewlyReadyGlow != null) _copyNewlyReadyGlow.gameObject.SetActive(newlyUpgradeReady);

            var pStart = Time.unscaledTime;
            while (true)
            {
                var u = Mathf.Clamp01((Time.unscaledTime - pStart) / postDuration);
                if (_copyGainPopupText != null)
                {
                    _copyGainPopupText.rectTransform.anchoredPosition = targetLocal + new Vector2(115f, Mathf.Lerp(0f, 38f, u));
                    var c = DetailMetGreenColor;
                    c.a = 1f - Mathf.Clamp01((u - .45f) / .55f);
                    _copyGainPopupText.color = c;
                }
                if (_detailCopyProgressFill != null && _detailCopyProgressRoot != null && _detailModel != null && _detailModel.ShowsCopyProgressBar)
                {
                    var barU = Mathf.Clamp01(u / .52f);
                    var eased = 1f - (1f - barU) * (1f - barU);
                    var p = Mathf.Lerp(fromProgress, toProgress, eased);
                    var trackWidth = _detailCopyProgressRoot.rect.width;
                    var minSliver = trackWidth > 1f ? Mathf.Min(1f, 14f / trackWidth) : .04f;
                    _detailCopyProgressFill.anchorMax = new Vector2(p > 0f ? Mathf.Max(p, minSliver) : 0f, 1f);
                    _detailCopyProgressFill.gameObject.SetActive(p > 0f);
                }
                if (newlyUpgradeReady)
                {
                    var glowWave = Mathf.Sin(u * Mathf.PI);
                    if (_copyNewlyReadyGlow != null)
                        _copyNewlyReadyGlow.color = new Color(.36f, .98f, .58f, glowWave * .75f);
                    if (_upgradeButton != null)
                        ((RectTransform)_upgradeButton.transform).localScale = Vector3.one * (1f + glowWave * .055f);
                }
                if (u >= 1f) break;
                yield return null;
            }

            _copyPurchaseVfxCoroutine = null;
            ResetCopyPurchaseVfxVisuals();
        }

        private void StopCopyPurchaseSuccessVfx()
        {
            if (_copyPurchaseVfxCoroutine != null) StopCoroutine(_copyPurchaseVfxCoroutine);
            _copyPurchaseVfxCoroutine = null;
            ResetCopyPurchaseVfxVisuals();
        }

        private void ResetCopyPurchaseVfxVisuals()
        {
            _copyPurchaseVfxActive = false;
            for (var i = 0; i < _copyFlyTokens.Length; i++)
                if (_copyFlyTokens[i] != null) _copyFlyTokens[i].gameObject.SetActive(false);
            if (_copyGainPopupText != null) _copyGainPopupText.gameObject.SetActive(false);
            if (_copyNewlyReadyGlow != null) _copyNewlyReadyGlow.gameObject.SetActive(false);
            if (_upgradeButton != null) ((RectTransform)_upgradeButton.transform).localScale = Vector3.one;
        }

        private static Vector2 LocalCenterIn(RectTransform space, RectTransform target)
        {
            if (space == null || target == null) return Vector2.zero;
            var world = target.TransformPoint(target.rect.center);
            var local = space.InverseTransformPoint(world);
            return new Vector2(local.x, local.y);
        }
    }
}
