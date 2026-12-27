using System;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Shop
{
    // AG-20261227-01: Shop Steps 3–4 visual theme, dedicated Shop art references,
    // calm flat charcoal panels/buttons, aligned baselines, and Step 5/6 handoff hooks.
    public sealed partial class ShopSceneController
    {
        public const string ShopBackgroundResourcePath = "Project333/UI/Shop/ShopBackground";
        public const string ShopBackgroundLightsResourcePath = "Project333/UI/Shop/ShopBackgroundLights";
        public const string ShopPanelFlatResourcePath = "Project333/UI/Shop/ShopPanelFlat";
        public const string ShopButtonFlatResourcePath = "Project333/UI/Shop/ShopButtonFlat";
        public const string ShopHeaderPackButtonResourcePath = "Project333/UI/Shop/MerchantPackOpen";
        public const string ShopPackBadgeResourcePath = "Project333/UI/Shop/MerchantBadge";
        public const string TicketProductArtResourcePath = "Project333/UI/Shop/ShopProduct_Ticket";
        public const string CardPackProductArtResourcePath = "Project333/UI/Shop/ShopProduct_CardPack";
        public const string StardustProductArtResourcePath = "Project333/UI/Shop/ShopProduct_Stardust";
        public const string RewardedAdProductArtResourcePath = "Project333/UI/Shop/ShopProduct_RewardedAd";

        private const string ShopBackgroundArtName = "ShopBackgroundArt";
        private const string ShopBackgroundLightsName = "ShopBackgroundLights";
        private const string ShopStatusBarName = "ShopStatusBar";
        private const string PriceRowName = "PriceRow";
        private const string PriceGoldIconName = "PriceGoldIcon";
        private const string TitleDividerName = "TitleDivider";
        private const string CardPackOddsLine1Name = "CardPackOddsLine1";
        private const string CardPackOddsLine2Name = "CardPackOddsLine2";
        private const string RewardedRemainingTextName = "RewardedRemainingText";
        private const string OpenPackButtonIconName = "PackButtonIcon";

        internal static readonly Color ShopBackdropFallbackColor = new Color32(0x0E, 0x11, 0x16, 0xFF);
        internal static readonly Color ShopHeaderFillColor = new Color32(0x10, 0x15, 0x1B, 0xEC);
        internal static readonly Color ShopBorderColor = new Color32(0x41, 0x4B, 0x56, 0xFF);
        internal static readonly Color ShopDividerColor = new Color32(0x41, 0x4B, 0x56, 0x99);
        internal static readonly Color ShopPanelFallbackColor = new Color32(0x15, 0x1A, 0x21, 0xE8);
        internal static readonly Color ShopTitleColor = new Color32(0xF5, 0xEB, 0xD5, 0xFF);
        internal static readonly Color ShopBodyColor = new Color32(0xD0, 0xD5, 0xDB, 0xFF);
        internal static readonly Color ShopPriceColor = new Color32(0xF5, 0xEB, 0xD5, 0xFF);
        internal static readonly Color ShopRemainingActiveColor = new Color32(0x8E, 0xDF, 0x95, 0xFF);
        internal static readonly Color ShopRemainingUnknownColor = new Color32(0xA4, 0xAE, 0xB8, 0xFF);
        internal static readonly Color ShopRemainingEmptyColor = new Color32(0xDF, 0x84, 0x84, 0xFF);
        internal static readonly Color ShopPaidButtonNormalColor = new Color32(0x28, 0x5B, 0x61, 0xFF);
        internal static readonly Color ShopPaidButtonHighlightedColor = new Color32(0x34, 0x72, 0x79, 0xFF);
        internal static readonly Color ShopPaidButtonPressedColor = new Color32(0x1B, 0x41, 0x46, 0xFF);
        internal static readonly Color ShopAdButtonNormalColor = new Color32(0x36, 0x5D, 0x48, 0xFF);
        internal static readonly Color ShopAdButtonHighlightedColor = new Color32(0x43, 0x73, 0x59, 0xFF);
        internal static readonly Color ShopAdButtonPressedColor = new Color32(0x24, 0x41, 0x32, 0xFF);
        internal static readonly Color ShopHeaderButtonNormalColor = new Color32(0x26, 0x42, 0x4E, 0xFF);
        internal static readonly Color ShopHeaderButtonHighlightedColor = new Color32(0x31, 0x54, 0x63, 0xFF);
        internal static readonly Color ShopHeaderButtonPressedColor = new Color32(0x1A, 0x2F, 0x38, 0xFF);
        internal static readonly Color ShopButtonDisabledColor = new Color32(0x29, 0x2F, 0x36, 0xF0);
        internal static readonly Color ShopButtonLabelEnabledColor = new Color32(0xF8, 0xF1, 0xE2, 0xFF);
        internal static readonly Color ShopButtonLabelDisabledColor = new Color32(0x88, 0x91, 0x9B, 0xFF);
        internal static readonly Color ShopStatusTextColor = new Color32(0xD8, 0xDE, 0xE4, 0xFF);
        internal static readonly Color ShopAdStatusTextColor = new Color32(0xB4, 0xBF, 0xCB, 0xFF);

        // Unified 4-column anchors (leaving side room for Option A-inspired shelves, lanterns, and candles).
        private static readonly Vector2[] ProductColumnX =
        {
            new Vector2(0.058f, 0.267f),
            new Vector2(0.283f, 0.492f),
            new Vector2(0.508f, 0.717f),
            new Vector2(0.733f, 0.942f)
        };

        private const float ProductPanelBottomY = 0.115f;
        private const float ProductPanelTopY = 0.825f;

        private Text _cardPackOddsLine1Text;
        private Text _cardPackOddsLine2Text;
        private Text _rewardedRemainingText;
        private Image _ticketArtworkImage;
        private Image _cardPackArtworkImage;
        private Image _stardustArtworkImage;
        private Image _rewardedArtworkImage;
        private Image _backgroundLightsImage;
        private Image _openCardPacksButtonIcon;
        private RectTransform _statusBarContainer;

        // Step 5 (Codex quantity modal) & Step 6 (Gemini animations) clean read-only references.
        public Button PurchaseTicketButton => _purchaseTicketButton;
        public Button PurchaseCardPackButton => _purchaseCardPackButton;
        public Button PurchaseStardustButton => _purchaseStardustButton;
        public Button WatchRewardedAdButton => _rewardedTicketController != null ? _rewardedTicketController.WatchAdButton : null;
        public Button OpenCardPacksButton => _openCardPacksButton;
        public Image TicketArtworkImage => _ticketArtworkImage;
        public Image CardPackArtworkImage => _cardPackArtworkImage;
        public Image StardustArtworkImage => _stardustArtworkImage;
        public Image RewardedArtworkImage => _rewardedArtworkImage;
        public Image BackgroundLightsImage => _backgroundLightsImage;

        private static Sprite LoadShopSprite(string resourcePath)
        {
            var sprite = Resources.Load<Sprite>(resourcePath);
#if UNITY_EDITOR
            if (sprite == null)
            {
                sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project333/Resources/" + resourcePath + ".png");
            }
#endif
            return sprite;
        }

        private void BindV4VisualReferences(
            RectTransform root,
            RectTransform ticketPanel,
            RectTransform cardPackPanel,
            RectTransform stardustPanel,
            RectTransform rewardedPanel)
        {
            if (root != null)
            {
                _backgroundLightsImage = root.Find($"Background/{ShopBackgroundArtName}/{ShopBackgroundLightsName}")?.GetComponent<Image>()
                    ?? root.Find($"Background/{ShopBackgroundLightsName}")?.GetComponent<Image>();
                _statusBarContainer = root.Find(ShopStatusBarName) as RectTransform;
            }

            if (ticketPanel != null)
            {
                _ticketTitleText = ticketPanel.Find("ProductTitleText")?.GetComponent<Text>();
                _ticketDescriptionText = ticketPanel.Find("ProductDescriptionText")?.GetComponent<Text>();
                _ticketArtworkImage = ticketPanel.Find("TicketIllustration")?.GetComponent<Image>();
                _ticketPriceText = FindPriceText(ticketPanel, "TicketPriceText") ?? _ticketPriceText;
                NormalizePriceRowLayout(ticketPanel, _ticketPriceText);
            }

            if (cardPackPanel != null)
            {
                _cardPackTitleText = cardPackPanel.Find("CardPackTitle")?.GetComponent<Text>();
                _cardPackDescriptionText = cardPackPanel.Find("CardPackDescription")?.GetComponent<Text>();
                _cardPackOddsLine1Text = cardPackPanel.Find(CardPackOddsLine1Name)?.GetComponent<Text>();
                _cardPackOddsLine2Text = cardPackPanel.Find(CardPackOddsLine2Name)?.GetComponent<Text>();
                _cardPackArtworkImage = cardPackPanel.Find("CardPackArtwork")?.GetComponent<Image>();
                _cardPackPriceText = FindPriceText(cardPackPanel, "CardPackPrice") ?? _cardPackPriceText;
                NormalizePriceRowLayout(cardPackPanel, _cardPackPriceText);
                _purchaseCardPackButton = cardPackPanel.Find("PurchaseCardPackButton")?.GetComponent<Button>() ?? _purchaseCardPackButton;
                _cardPackButtonLabel = _purchaseCardPackButton != null ? _purchaseCardPackButton.GetComponentInChildren<Text>(true) : _cardPackButtonLabel;
            }

            if (stardustPanel != null)
            {
                _stardustTitleText = stardustPanel.Find("StardustTitle")?.GetComponent<Text>();
                _stardustDescriptionText = stardustPanel.Find("StardustDescription")?.GetComponent<Text>();
                _stardustArtworkImage = stardustPanel.Find("StardustArtwork")?.GetComponent<Image>();
                _stardustPriceText = FindPriceText(stardustPanel, "StardustPrice") ?? _stardustPriceText;
                NormalizePriceRowLayout(stardustPanel, _stardustPriceText);
                _purchaseStardustButton = stardustPanel.Find("PurchaseStardustButton")?.GetComponent<Button>() ?? _purchaseStardustButton;
                _stardustButtonLabel = _purchaseStardustButton != null ? _purchaseStardustButton.GetComponentInChildren<Text>(true) : _stardustButtonLabel;
            }

            if (rewardedPanel != null)
            {
                _rewardedTitleText = rewardedPanel.Find("RewardedProductTitleText")?.GetComponent<Text>();
                _rewardedDescriptionText = rewardedPanel.Find("RewardedProductDescriptionText")?.GetComponent<Text>();
                _rewardedRemainingText = rewardedPanel.Find(RewardedRemainingTextName)?.GetComponent<Text>();
                _rewardedArtworkImage = rewardedPanel.Find("TicketIllustration")?.GetComponent<Image>();
            }

            StyleOpenCardPacksButton();
        }

        private void StyleMerchantProducts(RectTransform ticketPanel, RectTransform cardPackPanel,
            RectTransform stardustPanel, RectTransform rewardedPanel)
        {
            // Only the four product slots use walnut frames. Keep the header, notices and order dialog quiet.
            var frame = LoadShopSprite("Project333/UI/Shop/MerchantPanel");
            var buy = LoadShopSprite("Project333/UI/Shop/MerchantBuy");
            StyleMerchantSlot(ticketPanel, _purchaseTicketButton, frame, buy);
            StyleMerchantSlot(cardPackPanel, _purchaseCardPackButton, frame, buy);
            StyleMerchantSlot(stardustPanel, _purchaseStardustButton, frame, buy);
            StyleMerchantSlot(rewardedPanel, rewardedPanel?.Find("WatchRewardedAdButton")?.GetComponent<Button>(),
                frame, LoadShopSprite("Project333/UI/Shop/MerchantAd"));
        }

        private static void StyleMerchantSlot(RectTransform panel, Button button, Sprite frame, Sprite face)
        {
            if (panel == null) return;
            if (frame != null && panel.TryGetComponent<Image>(out var background))
            {
                background.sprite = frame;
                background.color = Color.white;
                background.type = Image.Type.Sliced;
                // The inlaid brass rule is part of the frame.
                var divider = panel.Find(TitleDividerName);
                if (divider != null) divider.gameObject.SetActive(false);
            }

            if (button == null || button.image == null || face == null) return;
            button.image.sprite = face;
            button.image.type = Image.Type.Sliced;
            button.image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(1.10f, 1.10f, 1.10f);
            colors.pressedColor = new Color(.72f, .72f, .72f);
            colors.disabledColor = new Color(.52f, .52f, .52f, .90f);
            button.colors = colors;
        }

        private static Text FindPriceText(RectTransform panel, string priceTextName)
        {
            if (panel == null) return null;
            return panel.Find($"{PriceRowName}/{priceTextName}")?.GetComponent<Text>()
                ?? panel.Find(priceTextName)?.GetComponent<Text>();
        }

        private void ApplyV4ShopPresentation(
            RectTransform root,
            RectTransform ticketPanel,
            RectTransform cardPackPanel,
            RectTransform stardustPanel,
            RectTransform rewardedPanel)
        {
            if (root == null) return;

            RemoveObsoleteShopElements(root, rewardedPanel);
            EnsureShopBackgroundLayers(root);
            StyleShopHeader(root);
            EnsureShopStatusBar(root);

            var panels = new[] { ticketPanel, cardPackPanel, stardustPanel, rewardedPanel };
            for (var i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null) continue;
                panels[i].anchorMin = new Vector2(ProductColumnX[i].x, ProductPanelBottomY);
                panels[i].anchorMax = new Vector2(ProductColumnX[i].y, ProductPanelTopY);
                panels[i].pivot = new Vector2(0.5f, 0.5f);
                panels[i].offsetMin = Vector2.zero;
                panels[i].offsetMax = Vector2.zero;
                panels[i].localScale = Vector3.one;
                ApplyFlatPanelStyle(panels[i]);
            }

            ApplyTicketPanelV4(ticketPanel);
            ApplyCardPackPanelV4(cardPackPanel);
            ApplyStardustPanelV4(stardustPanel);
            ApplyRewardedPanelV4(rewardedPanel);

            StyleOpenCardPacksButton();

            BindV4VisualReferences(root, ticketPanel, cardPackPanel, stardustPanel, rewardedPanel);
            StyleMerchantProducts(ticketPanel, cardPackPanel, stardustPanel, rewardedPanel);
            ClearLegacyIdleStatusText();
            SyncStatusBarVisibility();
        }

        private void RemoveObsoleteShopElements(RectTransform root, RectTransform rewardedPanel)
        {
            DestroyChildIfPresent(root, "ShopHeading");
            DestroyChildIfPresent(root, "ShopFooter");
            var header = root.Find("HeaderPanel") as RectTransform;
            if (header != null)
            {
                DestroyChildIfPresent(header, "ShopSubtitle");
            }

            if (rewardedPanel != null)
            {
                DestroyChildIfPresent(rewardedPanel, "AdPriceText");
                DestroyChildIfPresent(rewardedPanel, PriceRowName);
            }
        }

        private void EnsureShopBackgroundLayers(RectTransform root)
        {
            var backgroundRect = root.Find("Background") as RectTransform;
            if (backgroundRect == null)
            {
                backgroundRect = Rect("Background", root, Vector2.zero, Vector2.one);
                backgroundRect.SetAsFirstSibling();
            }

            var bgContainerImage = backgroundRect.GetComponent<Image>() ?? backgroundRect.gameObject.AddComponent<Image>();
            bgContainerImage.sprite = null;
            bgContainerImage.color = ShopBackdropFallbackColor;
            bgContainerImage.raycastTarget = false;
            if (backgroundRect.GetComponent<RectMask2D>() == null)
                backgroundRect.gameObject.AddComponent<RectMask2D>();

            var fitter = GetComponentInParent<SafeAreaFitter>();
            if (fitter == null)
            {
                fitter = gameObject.AddComponent<SafeAreaFitter>();
                fitter.Configure(backgroundRect);
            }

            var artRect = backgroundRect.Find(ShopBackgroundArtName) as RectTransform;
            if (artRect == null)
            {
                artRect = Rect(ShopBackgroundArtName, backgroundRect, Vector2.zero, Vector2.one);
            }
            artRect.anchorMin = Vector2.zero;
            artRect.anchorMax = Vector2.one;
            artRect.pivot = new Vector2(0.5f, 0.5f);
            artRect.offsetMin = Vector2.zero;
            artRect.offsetMax = Vector2.zero;
            artRect.localScale = Vector3.one;

            var artImage = artRect.GetComponent<Image>() ?? artRect.gameObject.AddComponent<Image>();
            var bgSprite = LoadShopSprite(ShopBackgroundResourcePath);
            if (bgSprite != null)
            {
                artImage.sprite = bgSprite;
                artImage.color = Color.white;
            }
            else
            {
                artImage.color = ShopBackdropFallbackColor;
            }
            artImage.type = Image.Type.Simple;
            artImage.preserveAspect = false;
            artImage.raycastTarget = false;

            var aspectFitter = artRect.GetComponent<AspectRatioFitter>() ?? artRect.gameObject.AddComponent<AspectRatioFitter>();
            aspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspectFitter.aspectRatio = 16f / 9f;

            var lightsRect = artRect.Find(ShopBackgroundLightsName) as RectTransform;
            if (lightsRect == null)
            {
                lightsRect = Rect(ShopBackgroundLightsName, artRect, Vector2.zero, Vector2.one);
            }
            lightsRect.anchorMin = Vector2.zero;
            lightsRect.anchorMax = Vector2.one;
            lightsRect.pivot = new Vector2(0.5f, 0.5f);
            lightsRect.offsetMin = Vector2.zero;
            lightsRect.offsetMax = Vector2.zero;
            lightsRect.localScale = Vector3.one;

            var lightsImage = lightsRect.GetComponent<Image>() ?? lightsRect.gameObject.AddComponent<Image>();
            var lightsSprite = LoadShopSprite(ShopBackgroundLightsResourcePath);
            lightsImage.sprite = lightsSprite;
            lightsImage.color = lightsSprite != null ? Color.white : Color.clear;
            lightsImage.type = Image.Type.Simple;
            lightsImage.preserveAspect = false;
            lightsImage.raycastTarget = false;
            _backgroundLightsImage = lightsImage;
        }

        private void StyleShopHeader(RectTransform root)
        {
            var header = root.Find("HeaderPanel") as RectTransform;
            if (header == null) return;
            var headerImage = header.GetComponent<Image>();
            if (headerImage != null)
            {
                headerImage.sprite = null;
                headerImage.color = ShopHeaderFillColor;
                headerImage.raycastTarget = false;
            }

            var headerRule = header.Find("HeaderRule")?.GetComponent<Image>();
            if (headerRule != null)
            {
                headerRule.color = ShopBorderColor;
                headerRule.raycastTarget = false;
                SetProductRegion(headerRule.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.018f));
            }

            if (_titleText != null)
            {
                StyleShopText(_titleText, 40, 22, ShopTitleColor, TextAnchor.MiddleLeft);
            }
        }

        private void EnsureShopStatusBar(RectTransform root)
        {
            _statusBarContainer = root.Find(ShopStatusBarName) as RectTransform;
            if (_statusBarContainer == null)
            {
                _statusBarContainer = Rect(ShopStatusBarName, root, new Vector2(0.14f, 0.022f), new Vector2(0.86f, 0.095f));
            }
            else
            {
                SetProductRegion(_statusBarContainer, new Vector2(0.14f, 0.022f), new Vector2(0.86f, 0.095f));
            }

            var barImage = _statusBarContainer.GetComponent<Image>() ?? _statusBarContainer.gameObject.AddComponent<Image>();
            ApplyFlatPanelImage(barImage);

            if (_statusText == null)
            {
                _statusText = _statusBarContainer.Find("StatusText")?.GetComponent<Text>();
            }
            if (_statusText == null)
            {
                _statusText = ProductText("StatusText", _statusBarContainer, string.Empty, 20, Vector2.zero, Vector2.one, ShopStatusTextColor);
            }
            else if (_statusText.transform.parent != _statusBarContainer)
            {
                _statusText.transform.SetParent(_statusBarContainer, false);
            }

            _statusText.gameObject.SetActive(true);
            SetProductRegion(_statusText.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f));
            StyleShopText(_statusText, 21, 13, ShopStatusTextColor, TextAnchor.MiddleCenter);
            _statusText.supportRichText = false;
        }

        private void PositionStatusBarForCurrentMode()
        {
            if (_statusBarContainer == null) return;
            if (IsTutorialShopMode)
                SetProductRegion(_statusBarContainer, new Vector2(0.16f, 0.810f), new Vector2(0.84f, 0.862f));
            else
                SetProductRegion(_statusBarContainer, new Vector2(0.14f, 0.022f), new Vector2(0.86f, 0.095f));
        }

        private void ApplyTicketPanelV4(RectTransform panel)
        {
            if (panel == null) return;
            DeactivateLegacyDecor(panel);

            var title = EnsureTextChild(panel, "ProductTitleText", After333Localization.T("shop.product_ticket_title"));
            SetProductRegion(title.rectTransform, new Vector2(0.06f, 0.855f), new Vector2(0.94f, 0.955f));
            StyleShopText(title, 34, 18, ShopTitleColor, TextAnchor.MiddleCenter);

            EnsureTitleDivider(panel);

            var art = EnsureProductArtwork(panel, "TicketIllustration", TicketProductArtResourcePath);
            _ticketArtworkImage = art;

            var desc = EnsureTextChild(panel, "ProductDescriptionText", After333Localization.T("shop.product_ticket_desc"));
            SetProductRegion(desc.rectTransform, new Vector2(0.06f, 0.415f), new Vector2(0.94f, 0.495f));
            StyleShopText(desc, 22, 13, ShopBodyColor, TextAnchor.MiddleCenter);

            _ticketPriceText = EnsurePriceRow(panel, "TicketPriceText", _ticketPriceText, TicketGoldCost);

            var button = _purchaseTicketButton ?? panel.Find("PurchaseTicketButton")?.GetComponent<Button>();
            if (button != null)
            {
                SetProductRegion((RectTransform)button.transform, new Vector2(0.09f, 0.085f), new Vector2(0.91f, 0.195f));
                ApplyFlatButtonStyle(button, ShopPaidButtonNormalColor, ShopPaidButtonHighlightedColor, ShopPaidButtonPressedColor);
                var label = _purchaseTicketButtonLabel ?? button.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    SetProductRegion(label.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
                    StyleShopText(label, 25, 14, ShopButtonLabelEnabledColor, TextAnchor.MiddleCenter);
                    label.text = After333Localization.T("shop.buy_ticket");
                }
            }
        }

        private void ApplyCardPackPanelV4(RectTransform panel)
        {
            if (panel == null) return;
            DeactivateLegacyDecor(panel);

            var title = EnsureTextChild(panel, "CardPackTitle", After333Localization.T("shop.product_pack_title"));
            SetProductRegion(title.rectTransform, new Vector2(0.06f, 0.855f), new Vector2(0.94f, 0.955f));
            StyleShopText(title, 34, 18, ShopTitleColor, TextAnchor.MiddleCenter);

            EnsureTitleDivider(panel);

            var art = EnsureProductArtwork(panel, "CardPackArtwork", CardPackProductArtResourcePath);
            _cardPackArtworkImage = art;

            var desc = EnsureTextChild(panel, "CardPackDescription", CardPackDescription());
            SetProductRegion(desc.rectTransform, new Vector2(0.05f, 0.415f), new Vector2(0.95f, 0.495f));
            StyleShopText(desc, 21, 13, ShopBodyColor, TextAnchor.MiddleCenter);

            var odds1 = EnsureTextChild(panel, CardPackOddsLine1Name, After333Localization.T("shop.product_pack_odds_line1"));
            SetProductRegion(odds1.rectTransform, new Vector2(0.04f, 0.365f), new Vector2(0.96f, 0.412f));
            StyleShopText(odds1, 17, 10, ShopBodyColor, TextAnchor.MiddleCenter);
            odds1.supportRichText = true;

            var odds2 = EnsureTextChild(panel, CardPackOddsLine2Name, After333Localization.T("shop.product_pack_odds_line2"));
            SetProductRegion(odds2.rectTransform, new Vector2(0.04f, 0.318f), new Vector2(0.96f, 0.364f));
            StyleShopText(odds2, 17, 10, ShopBodyColor, TextAnchor.MiddleCenter);
            odds2.supportRichText = true;

            _cardPackOddsLine1Text = odds1;
            _cardPackOddsLine2Text = odds2;

            _cardPackPriceText = EnsurePriceRow(panel, "CardPackPrice", _cardPackPriceText, EconomyConfigState.CardPackGoldCost);

            var button = _purchaseCardPackButton ?? panel.Find("PurchaseCardPackButton")?.GetComponent<Button>();
            if (button != null)
            {
                SetProductRegion((RectTransform)button.transform, new Vector2(0.09f, 0.085f), new Vector2(0.91f, 0.195f));
                ApplyFlatButtonStyle(button, ShopPaidButtonNormalColor, ShopPaidButtonHighlightedColor, ShopPaidButtonPressedColor);
                var label = _cardPackButtonLabel ?? button.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    SetProductRegion(label.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
                    StyleShopText(label, 25, 14, ShopButtonLabelEnabledColor, TextAnchor.MiddleCenter);
                    label.text = After333Localization.T("shop.buy_pack");
                }
            }
        }

        private void ApplyStardustPanelV4(RectTransform panel)
        {
            if (panel == null) return;
            DeactivateLegacyDecor(panel);

            var title = EnsureTextChild(panel, "StardustTitle", After333Localization.T("shop.product_stardust_title"));
            SetProductRegion(title.rectTransform, new Vector2(0.06f, 0.855f), new Vector2(0.94f, 0.955f));
            StyleShopText(title, 34, 18, ShopTitleColor, TextAnchor.MiddleCenter);

            EnsureTitleDivider(panel);

            var art = EnsureProductArtwork(panel, "StardustArtwork", StardustProductArtResourcePath);
            _stardustArtworkImage = art;

            var desc = EnsureTextChild(panel, "StardustDescription", After333Localization.T("shop.product_stardust_desc"));
            SetProductRegion(desc.rectTransform, new Vector2(0.05f, 0.415f), new Vector2(0.95f, 0.495f));
            StyleShopText(desc, 21, 13, ShopBodyColor, TextAnchor.MiddleCenter);

            _stardustPriceText = EnsurePriceRow(panel, "StardustPrice", _stardustPriceText, StardustPurchaseGoldCost);

            var button = _purchaseStardustButton ?? panel.Find("PurchaseStardustButton")?.GetComponent<Button>();
            if (button != null)
            {
                SetProductRegion((RectTransform)button.transform, new Vector2(0.09f, 0.085f), new Vector2(0.91f, 0.195f));
                ApplyFlatButtonStyle(button, ShopPaidButtonNormalColor, ShopPaidButtonHighlightedColor, ShopPaidButtonPressedColor);
                var label = _stardustButtonLabel ?? button.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    SetProductRegion(label.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
                    StyleShopText(label, 25, 14, ShopButtonLabelEnabledColor, TextAnchor.MiddleCenter);
                    label.text = After333Localization.T("shop.buy_stardust");
                }
            }
        }

        private void ApplyRewardedPanelV4(RectTransform panel)
        {
            if (panel == null) return;
            DeactivateLegacyDecor(panel);
            DestroyChildIfPresent(panel, "AdPriceText");
            DestroyChildIfPresent(panel, PriceRowName);

            var title = EnsureTextChild(panel, "RewardedProductTitleText", After333Localization.T("shop.product_ad_title"));
            SetProductRegion(title.rectTransform, new Vector2(0.06f, 0.855f), new Vector2(0.94f, 0.955f));
            StyleShopText(title, 34, 18, ShopTitleColor, TextAnchor.MiddleCenter);

            EnsureTitleDivider(panel);

            var art = EnsureProductArtwork(panel, "TicketIllustration", RewardedAdProductArtResourcePath);
            _rewardedArtworkImage = art;

            var desc = EnsureTextChild(panel, "RewardedProductDescriptionText", After333Localization.T("shop.product_ad_desc_server"));
            SetProductRegion(desc.rectTransform, new Vector2(0.05f, 0.415f), new Vector2(0.95f, 0.495f));
            StyleShopText(desc, 21, 13, ShopBodyColor, TextAnchor.MiddleCenter);

            var remaining = EnsureTextChild(panel, RewardedRemainingTextName, After333Localization.T("shop.product_ad_remaining_unknown"));
            SetProductRegion(remaining.rectTransform, new Vector2(0.05f, 0.345f), new Vector2(0.95f, 0.410f));
            StyleShopText(remaining, 20, 13, ShopRemainingUnknownColor, TextAnchor.MiddleCenter);
            _rewardedRemainingText = remaining;

            var adButton = panel.Find("WatchRewardedAdButton")?.GetComponent<Button>();
            if (adButton != null)
            {
                SetProductRegion((RectTransform)adButton.transform, new Vector2(0.09f, 0.085f), new Vector2(0.91f, 0.195f));
                ApplyFlatButtonStyle(adButton, ShopAdButtonNormalColor, ShopAdButtonHighlightedColor, ShopAdButtonPressedColor);
                var label = adButton.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    SetProductRegion(label.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
                    StyleShopText(label, 25, 14, ShopButtonLabelEnabledColor, TextAnchor.MiddleCenter);
                }
            }

            var adStatus = panel.Find("RewardedAdStatusText")?.GetComponent<Text>();
            if (adStatus != null)
            {
                SetProductRegion(adStatus.rectTransform, new Vector2(0.05f, 0.012f), new Vector2(0.95f, 0.075f));
                StyleShopText(adStatus, 15, 11, ShopAdStatusTextColor, TextAnchor.MiddleCenter);
            }
        }

        private static void ApplyFlatPanelStyle(RectTransform panel)
        {
            if (panel == null) return;
            var image = panel.GetComponent<Image>() ?? panel.gameObject.AddComponent<Image>();
            ApplyFlatPanelImage(image);
            var outline = panel.GetComponent<Outline>();
            if (outline != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(outline);
                else DestroyImmediate(outline);
            }
        }

        private static void ApplyFlatPanelImage(Image image)
        {
            if (image == null) return;
            var sprite = LoadShopSprite(ShopPanelFlatResourcePath);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.sprite = null;
                image.type = Image.Type.Simple;
                image.color = ShopPanelFallbackColor;
            }
            image.raycastTarget = false;
        }

        private static void ApplyFlatButtonStyle(Button button, Color normal, Color highlighted, Color pressed)
        {
            if (button == null) return;
            var image = button.GetComponent<Image>() ?? button.gameObject.AddComponent<Image>();
            var sprite = LoadShopSprite(ShopButtonFlatResourcePath);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }
            else
            {
                image.sprite = null;
                image.type = Image.Type.Simple;
            }
            image.color = Color.white;
            image.raycastTarget = true;

            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = highlighted;
            colors.pressedColor = pressed;
            colors.selectedColor = highlighted;
            colors.disabledColor = ShopButtonDisabledColor;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        private static Image EnsureProductArtwork(RectTransform panel, string childName, string spriteResourcePath)
        {
            var rect = panel.Find(childName) as RectTransform;
            if (rect == null)
            {
                rect = Rect(childName, panel, new Vector2(0.14f, 0.515f), new Vector2(0.86f, 0.815f));
            }
            else
            {
                SetProductRegion(rect, new Vector2(0.14f, 0.515f), new Vector2(0.86f, 0.815f));
                // Clean out legacy procedural rectangle ticket pieces (Paper, LeftNotch, Perforation_*, etc.).
                for (var i = rect.childCount - 1; i >= 0; i--)
                {
                    var child = rect.GetChild(i).gameObject;
                    if (UnityEngine.Application.isPlaying) Destroy(child);
                    else DestroyImmediate(child);
                }
            }

            var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            var sprite = LoadShopSprite(spriteResourcePath);
            if (sprite != null) image.sprite = sprite;
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private Text EnsurePriceRow(RectTransform panel, string priceTextName, Text existingPrice, long defaultPrice)
        {
            // Remove legacy direct PriceGoldIcon outside PriceRow to prevent duplicate coin icons.
            var legacyGoldIcon = panel.Find(PriceGoldIconName);
            if (legacyGoldIcon != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(legacyGoldIcon.gameObject);
                else DestroyImmediate(legacyGoldIcon.gameObject);
            }

            var priceRow = panel.Find(PriceRowName) as RectTransform;
            if (priceRow == null)
            {
                priceRow = Rect(PriceRowName, panel, new Vector2(0.08f, 0.215f), new Vector2(0.92f, 0.305f));
            }
            else
            {
                SetProductRegion(priceRow, new Vector2(0.08f, 0.215f), new Vector2(0.92f, 0.305f));
            }

            var hlg = priceRow.GetComponent<HorizontalLayoutGroup>() ?? priceRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 10f;
            hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var iconRect = priceRow.Find(PriceGoldIconName) as RectTransform;
            if (iconRect == null)
            {
                iconRect = new GameObject(PriceGoldIconName, typeof(RectTransform)).GetComponent<RectTransform>();
                iconRect.SetParent(priceRow, false);
            }
            iconRect.SetSiblingIndex(0);
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(36f, 36f);
            iconRect.localScale = Vector3.one;

            var iconImage = iconRect.GetComponent<Image>() ?? iconRect.gameObject.AddComponent<Image>();
            iconImage.sprite = Resources.Load<Sprite>(AccountWalletView.GoldResourcePath);
            iconImage.color = Color.white;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            var iconLayout = iconRect.GetComponent<LayoutElement>() ?? iconRect.gameObject.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = 36f;
            iconLayout.preferredHeight = 36f;
            iconLayout.minWidth = 36f;
            iconLayout.minHeight = 36f;
            iconLayout.flexibleWidth = 0f;
            iconLayout.flexibleHeight = 0f;

            var priceText = existingPrice
                ?? priceRow.Find(priceTextName)?.GetComponent<Text>()
                ?? panel.Find(priceTextName)?.GetComponent<Text>();
            if (priceText == null)
            {
                priceText = new GameObject(priceTextName, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            }
            if (priceText.transform.parent != priceRow)
            {
                priceText.transform.SetParent(priceRow, false);
            }
            priceText.transform.SetSiblingIndex(1);
            priceText.gameObject.SetActive(true);
            priceText.font = ResolveShopFont();
            priceText.fontSize = 34;
            priceText.fontStyle = FontStyle.Normal;
            priceText.color = ShopPriceColor;
            priceText.supportRichText = false;
            priceText.raycastTarget = false;
            priceText.text = FormatUnitGoldNumber(defaultPrice);

            NormalizePriceRowLayout(panel, priceText);
            return priceText;
        }

        // AG-20261227-06: Drive PriceRow child sizing strictly through HorizontalLayoutGroup (no child ContentSizeFitter
        // and no stale stretch anchors) so the gold coin and price digits share an exact, uniform gap on frame 1
        // regardless of digit count (3, 33, 50, etc.) or aspect ratio.
        private static void NormalizePriceRowLayout(RectTransform panel, Text priceText)
        {
            if (panel == null) return;
            var priceRow = panel.Find(PriceRowName) as RectTransform;
            if (priceRow == null) return;

            var hlg = priceRow.GetComponent<HorizontalLayoutGroup>() ?? priceRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 10f;
            hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var iconRect = priceRow.Find(PriceGoldIconName) as RectTransform;
            if (iconRect != null)
            {
                iconRect.SetSiblingIndex(0);
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.sizeDelta = new Vector2(36f, 36f);
                iconRect.localScale = Vector3.one;
                var iconLayout = iconRect.GetComponent<LayoutElement>() ?? iconRect.gameObject.AddComponent<LayoutElement>();
                iconLayout.preferredWidth = 36f;
                iconLayout.preferredHeight = 36f;
                iconLayout.minWidth = 36f;
                iconLayout.minHeight = 36f;
                iconLayout.flexibleWidth = 0f;
                iconLayout.flexibleHeight = 0f;
            }

            if (priceText != null && priceText.transform.parent == priceRow)
            {
                var conflictingFitter = priceText.GetComponent<ContentSizeFitter>();
                if (conflictingFitter != null)
                {
                    conflictingFitter.enabled = false;
                    if (UnityEngine.Application.isPlaying) Destroy(conflictingFitter);
                    else DestroyImmediate(conflictingFitter);
                }

                priceText.transform.SetSiblingIndex(iconRect != null ? 1 : 0);
                priceText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                priceText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                priceText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                priceText.rectTransform.localScale = Vector3.one;
                priceText.alignment = TextAnchor.MiddleLeft;
                priceText.resizeTextForBestFit = false;
                priceText.horizontalOverflow = HorizontalWrapMode.Overflow;
                priceText.verticalOverflow = VerticalWrapMode.Overflow;
            }

            LayoutRebuilder.MarkLayoutForRebuild(priceRow);
        }

        private static void EnsureTitleDivider(RectTransform panel)
        {
            var divider = panel.Find(TitleDividerName)?.GetComponent<Image>();
            if (divider == null)
            {
                var rect = Rect(TitleDividerName, panel, new Vector2(0.14f, 0.840f), new Vector2(0.86f, 0.844f));
                divider = rect.gameObject.AddComponent<Image>();
            }
            else
            {
                SetProductRegion(divider.rectTransform, new Vector2(0.14f, 0.840f), new Vector2(0.86f, 0.844f));
            }
            divider.sprite = null;
            divider.color = ShopDividerColor;
            divider.raycastTarget = false;
        }

        private static void DeactivateLegacyDecor(RectTransform panel)
        {
            DestroyChildIfPresent(panel, "TopAccent");
            DestroyChildIfPresent(panel, "ProductCategory");
        }

        private Text EnsureTextChild(RectTransform parent, string name, string defaultText)
        {
            var text = parent.Find(name)?.GetComponent<Text>();
            if (text == null)
            {
                text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                text.transform.SetParent(parent, false);
                text.text = defaultText;
            }
            return text;
        }

        private Font ResolveShopFont() =>
            NoticeTheme.Font ?? (_titleText != null && _titleText.font != null
                ? _titleText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        private void StyleShopText(Text text, int maxSize, int minSize, Color color, TextAnchor alignment)
        {
            if (text == null) return;
            text.font = ResolveShopFont();
            text.fontSize = maxSize;
            text.fontStyle = FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minSize;
            text.resizeTextMaxSize = maxSize;
        }

        private static void DestroyChildIfPresent(Transform parent, string childName)
        {
            if (parent == null) return;
            var child = parent.Find(childName);
            if (child == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);
        }

        private static string FormatUnitGoldNumber(long gold) => Math.Max(0L, gold).ToString();

        private void SetNumericPriceText(Text priceText, long gold)
        {
            if (priceText == null) return;
            var formatted = FormatUnitGoldNumber(gold);
            if (priceText.text != formatted)
            {
                priceText.text = formatted;
                if (priceText.transform.parent is RectTransform row)
                    LayoutRebuilder.MarkLayoutForRebuild(row);
            }
        }

        private void RefreshCardPackOddsUi()
        {
            var maxOddsSize = After333Localization.IsEnglish ? 16 : 18;
            if (_cardPackOddsLine1Text != null)
            {
                _cardPackOddsLine1Text.supportRichText = true;
                _cardPackOddsLine1Text.resizeTextMaxSize = maxOddsSize;
                _cardPackOddsLine1Text.fontSize = maxOddsSize;
                _cardPackOddsLine1Text.text = After333Localization.T("shop.product_pack_odds_line1");
            }
            if (_cardPackOddsLine2Text != null)
            {
                _cardPackOddsLine2Text.supportRichText = true;
                _cardPackOddsLine2Text.resizeTextMaxSize = maxOddsSize;
                _cardPackOddsLine2Text.fontSize = maxOddsSize;
                _cardPackOddsLine2Text.text = After333Localization.T("shop.product_pack_odds_line2");
            }
        }

        private void RefreshRewardedRemainingUi()
        {
            if (_rewardedRemainingText == null) return;
            if (!IsTutorialShopMode && RemainingDailyRewards.HasValue && DailyRewardLimit > 0)
            {
                var remaining = RemainingDailyRewards.Value;
                _rewardedRemainingText.text = After333Localization.Tf("shop.product_ad_remaining", remaining, DailyRewardLimit);
                _rewardedRemainingText.color = remaining > 0 ? ShopRemainingActiveColor : ShopRemainingEmptyColor;
            }
            else
            {
                _rewardedRemainingText.text = After333Localization.T("shop.product_ad_remaining_unknown");
                _rewardedRemainingText.color = ShopRemainingUnknownColor;
            }
        }

        internal static void SyncButtonLabelColor(Button button, Text label)
        {
            if (button == null || label == null) return;
            label.color = button.interactable ? ShopButtonLabelEnabledColor : ShopButtonLabelDisabledColor;
        }

        // AG-20261227-07: Style the header OpenCardPacksButton in the Shop's walnut/brass Merchant* pixel-art family
        // with a royal-sapphire chamfered face, mini card-pack icon, and subtle pixel drop-shadow label.
        private void StyleOpenCardPacksButton()
        {
            if (_openCardPacksButton == null) return;
            var buttonRect = _openCardPacksButton.transform as RectTransform;
            if (buttonRect == null) return;

            var face = LoadShopSprite(ShopHeaderPackButtonResourcePath);
            if (_openCardPacksButton.image != null && face != null)
            {
                _openCardPacksButton.image.sprite = face;
                _openCardPacksButton.image.type = Image.Type.Sliced;
                _openCardPacksButton.image.color = Color.white;
                _openCardPacksButton.targetGraphic = _openCardPacksButton.image;
                _openCardPacksButton.transition = Selectable.Transition.ColorTint;
                var colors = _openCardPacksButton.colors;
                colors.normalColor = colors.selectedColor = Color.white;
                colors.highlightedColor = new Color(1.10f, 1.10f, 1.10f);
                colors.pressedColor = new Color(.72f, .72f, .72f);
                colors.disabledColor = new Color(.52f, .52f, .52f, .90f);
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.08f;
                _openCardPacksButton.colors = colors;
            }
            else
            {
                ApplyFlatButtonStyle(_openCardPacksButton, ShopHeaderButtonNormalColor,
                    ShopHeaderButtonHighlightedColor, ShopHeaderButtonPressedColor);
            }

            var hlg = buttonRect.GetComponent<HorizontalLayoutGroup>() ?? buttonRect.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 7f;
            hlg.padding = new RectOffset(14, 14, 8, 8);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var iconRect = buttonRect.Find(OpenPackButtonIconName) as RectTransform;
            if (iconRect == null)
            {
                iconRect = new GameObject(OpenPackButtonIconName, typeof(RectTransform)).GetComponent<RectTransform>();
                iconRect.SetParent(buttonRect, false);
            }
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(26f, 36f);
            iconRect.localScale = Vector3.one;
            iconRect.SetSiblingIndex(0);
            var iconLayout = iconRect.GetComponent<LayoutElement>() ?? iconRect.gameObject.AddComponent<LayoutElement>();
            iconLayout.minWidth = 26f;
            iconLayout.preferredWidth = 26f;
            iconLayout.minHeight = 36f;
            iconLayout.preferredHeight = 36f;
            iconLayout.flexibleWidth = 0f;
            iconLayout.flexibleHeight = 0f;
            _openCardPacksButtonIcon = iconRect.GetComponent<Image>() ?? iconRect.gameObject.AddComponent<Image>();
            var packSprite = LoadShopSprite(CardPackProductArtResourcePath);
            if (packSprite != null) _openCardPacksButtonIcon.sprite = packSprite;
            _openCardPacksButtonIcon.preserveAspect = true;
            _openCardPacksButtonIcon.raycastTarget = false;
            _openCardPacksButtonIcon.enabled = _openCardPacksButtonIcon.sprite != null;
            var iconShadow = iconRect.GetComponent<Shadow>() ?? iconRect.gameObject.AddComponent<Shadow>();
            iconShadow.effectColor = new Color(0.04f, 0.02f, 0.01f, 0.85f);
            iconShadow.effectDistance = new Vector2(1.5f, -2f);

            var openLabel = FindOpenCardPacksLabel();
            if (openLabel != null)
            {
                _openCardPacksButtonLabel = openLabel;
                openLabel.transform.SetSiblingIndex(1);
                openLabel.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                openLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                openLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                openLabel.rectTransform.localScale = Vector3.one;
                openLabel.font = ResolveShopFont();
                openLabel.fontSize = 23;
                openLabel.fontStyle = FontStyle.Normal;
                openLabel.color = ShopButtonLabelEnabledColor;
                openLabel.alignment = TextAnchor.MiddleLeft;
                openLabel.resizeTextForBestFit = false;
                openLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
                openLabel.verticalOverflow = VerticalWrapMode.Overflow;
                openLabel.supportRichText = false;
                openLabel.raycastTarget = false;
                var shadow = openLabel.GetComponent<Shadow>() ?? openLabel.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.85f);
                shadow.effectDistance = new Vector2(1f, -2f);
            }

            var badge = buttonRect.Find("PackCountBadge");
            if (badge != null)
            {
                var badgeLayout = badge.GetComponent<LayoutElement>() ?? badge.gameObject.AddComponent<LayoutElement>();
                badgeLayout.ignoreLayout = true;
                badge.SetAsLastSibling();
            }
            LayoutRebuilder.MarkLayoutForRebuild(buttonRect);
            SyncOpenCardPacksButtonVisualState();
        }

        private Text FindOpenCardPacksLabel()
        {
            if (_openCardPacksButton == null) return null;
            for (var i = 0; i < _openCardPacksButton.transform.childCount; i++)
            {
                var child = _openCardPacksButton.transform.GetChild(i);
                if (child.name == "PackCountBadge") continue;
                var text = child.GetComponent<Text>();
                if (text != null) return text;
            }
            return _openCardPacksButton.GetComponentInChildren<Text>(true);
        }

        private void SyncOpenCardPacksButtonVisualState()
        {
            if (_openCardPacksButton == null) return;
            SyncButtonLabelColor(_openCardPacksButton, _openCardPacksButtonLabel);
            if (_openCardPacksButtonIcon != null)
            {
                _openCardPacksButtonIcon.color = _openCardPacksButton.interactable
                    ? Color.white
                    : new Color(0.55f, 0.55f, 0.55f, 0.85f);
            }
        }

        private void ClearLegacyIdleStatusText()
        {
            if (_statusText == null) return;
            var text = _statusText.text;
            if (string.IsNullOrWhiteSpace(text) ||
                string.Equals(text, "구매할 상품을 선택해주세요.", StringComparison.Ordinal) ||
                string.Equals(text, "Select an item to purchase.", StringComparison.Ordinal))
            {
                _statusText.text = string.Empty;
            }
        }

        private void SyncStatusBarVisibility()
        {
            var hasStatus = _statusText != null && !string.IsNullOrWhiteSpace(_statusText.text);
            if (_statusBarContainer != null)
            {
                if (_statusBarContainer.gameObject.activeSelf != hasStatus)
                    _statusBarContainer.gameObject.SetActive(hasStatus);
            }
            else if (_statusText != null)
            {
                if (_statusText.gameObject.activeSelf != hasStatus)
                    _statusText.gameObject.SetActive(hasStatus);
            }
        }
    }
}
