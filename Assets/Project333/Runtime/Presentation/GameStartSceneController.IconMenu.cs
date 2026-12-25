using System;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.PackOpening;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // Two-row interactive icon menu for GameStart_VSlice (AG-20261214-03):
    // Top row (2 hero icons): Start Game (crossed swords) & Daily Dungeon (dynamic daily reward icon).
    // Bottom row (3 icons): Shop, Card Pack Opening (sealed -> glowing tear-open on press), Owned Cards.
    public sealed partial class GameStartSceneController
    {
        public const string IconMenuResourcePrefix = "Project333/StartScene/Icons/";
        private const string IconMenuRimName = "IconMenuRim";
        private const string IconMenuGlowName = "IconMenuGlow";
        private const string IconMenuArtName = "IconMenuArt";
        private const string IconMenuPackBadgeName = "IconMenuPackBadge";
        private const string IconMenuPackBadgeLabelName = "IconMenuPackBadgeLabel";

        // Geometry inside MainButtonStack (648 x 412) sitting cleanly within CenterPanel (680 x 552).
        private const float IconStackWidth = 648f;
        private const float IconStackHeight = 412f;
        private const float IconStackOffsetY = -138f;

        private const float TopRowButtonWidth = 220f;
        private const float TopRowButtonHeight = 188f;
        private const float TopRowCenterY = 100f;
        private const float TopRowHalfOffsetX = 124f;
        private const float TopRowArtSize = 124f;
        private const float TopRowArtOffsetY = 18f;
        private const float TopRowGlowSize = 148f;
        private const float TopRowLabelBandHeight = 40f;
        private const float TopRowLabelBottomInset = 8f;
        private const float TopRowTicketLabelCenterY = -66f;

        private const float BottomRowButtonWidth = 192f;
        private const float BottomRowButtonHeight = 174f;
        private const float BottomRowCenterY = -98f;
        private const float BottomRowStepX = 212f;
        private const float BottomRowArtSize = 112f;
        private const float BottomRowArtOffsetY = 16f;
        private const float BottomRowGlowSize = 132f;
        private const float BottomRowLabelBandHeight = 36f;
        private const float BottomRowLabelBottomInset = 8f;

        private static readonly Color PlateNormalColor = new Color(0.11f, 0.14f, 0.21f, 0.86f);
        private static readonly Color TopRimColor = new Color(0.84f, 0.70f, 0.38f, 0.82f);
        private static readonly Color BottomRimColor = new Color(0.76f, 0.64f, 0.37f, 0.74f);
        private static readonly Color IconLabelColor = new Color(1.00f, 0.96f, 0.88f, 1f);
        private static readonly Color StartGameGlowColor = new Color(0.45f, 0.82f, 1.00f, 1f);
        private static readonly Color ShopGlowColor = new Color(1.00f, 0.78f, 0.34f, 1f);
        private static readonly Color CardPacksGlowColor = new Color(1.00f, 0.85f, 0.42f, 1f);
        private static readonly Color OwnedCardsGlowColor = new Color(0.55f, 0.80f, 1.00f, 1f);
        private static readonly Color DailyGoldGlowColor = new Color(1.00f, 0.80f, 0.28f, 1f);
        private static readonly Color DailyStardustGlowColor = new Color(1.00f, 0.86f, 0.36f, 1f);
        private static readonly Color DailyCardPackGlowColor = new Color(0.32f, 0.92f, 0.86f, 1f);
        private static readonly Color DailyTicketGlowColor = new Color(1.00f, 0.86f, 0.48f, 1f);
        private enum StartAction { NewRun, Draft, Continue, Claim, Review }
        private StartAction _displayedAction;
        private Sprite _closedChest, _openChest;
        private Image _dailyDoneMark;

        private StartAction CurrentStartAction
        {
            get
            {
                if (IsTutorialPracticeMode || !_useServerAccount || !AccountSessionState.IsAuthenticated)
                    return StartAction.NewRun;
                if (AccountSessionState.HasResumableRun)
                    return AccountSessionState.HasSavedDraftDeck ? StartAction.Continue : StartAction.Draft;
                if (HasPendingRunRewardPresentation) return StartAction.Review;
                return AccountSessionState.HasUnclaimedLatestRunRewards ? StartAction.Claim : StartAction.NewRun;
            }
        }

        private void RefreshStartActionIcon()
        {
            if (_startGameIconAnimator == null) return;
            var action = CurrentStartAction;
            if (_displayedAction == action) return;
            _displayedAction = action;
            if (action == StartAction.Claim || action == StartAction.Review)
            {
                if (_closedChest == null || _openChest == null)
                {
                    foreach (var sprite in Resources.LoadAll<Sprite>("Project333/UI/RunRewards/RewardChestStates"))
                    {
                        if (sprite.name == "RewardChestClosed") _closedChest = sprite;
                        if (sprite.name == "RewardChestOpen") _openChest = sprite;
                    }
                }
                if (_closedChest != null && _openChest != null)
                {
                    _startGameIconAnimator.SetSprites(action == StartAction.Claim ? _closedChest : _openChest,
                        _openChest, CardPacksGlowColor);
                    return;
                }
            }
            var icon = action == StartAction.Draft ? "StartIcon_Draft" :
                action == StartAction.Continue ? "StartIcon_Continue" : "StartIcon_StartGame";
            _startGameIconAnimator.SetSprites(LoadStartMenuIconSprite(icon + "_Normal"),
                LoadStartMenuIconSprite(icon + "_Pressed"), StartGameGlowColor);
        }

        private static Sprite s_startIconRadialGlow;

        private bool _isIconMenuApplied;
        private StartIconButtonAnimator _startGameIconAnimator;
        private StartIconButtonAnimator _dailyDungeonIconAnimator;
        private StartIconButtonAnimator _shopIconAnimator;
        private StartIconButtonAnimator _cardPacksIconAnimator;
        private StartIconButtonAnimator _ownedCardsIconAnimator;
        private RectTransform _cardPacksCountBadge;
        private Text _cardPacksCountBadgeLabel;
        private string _appliedDailyDungeonIconKind = string.Empty;

        public bool IsIconMenuApplied => _isIconMenuApplied;
        public string AppliedDailyDungeonIconKind => _appliedDailyDungeonIconKind;

        public static string GetDailyDungeonIconBaseName(string rewardKind)
        {
            switch (rewardKind)
            {
                case DailyDungeonClient.RewardGold:
                    return "StartIcon_DailyGold";
                case DailyDungeonClient.RewardStardust:
                    return "StartIcon_DailyStardust";
                case DailyDungeonClient.RewardCardPack:
                    return "StartIcon_DailyCardPack";
                case DailyDungeonClient.RewardTickets:
                    return "StartIcon_DailyTicket";
                default:
                    return "StartIcon_DailyGold";
            }
        }

        public static string ResolveFallbackDailyDungeonRewardKind(DateTimeOffset utcNow)
        {
            // Korean Standard Time (UTC+9): matches docs/daily_dungeon.md & server DailyDungeonSchedule.
            var kstDay = utcNow.ToOffset(TimeSpan.FromHours(9)).DayOfWeek;
            switch (kstDay)
            {
                case DayOfWeek.Monday:
                case DayOfWeek.Thursday:
                    return DailyDungeonClient.RewardGold;
                case DayOfWeek.Tuesday:
                case DayOfWeek.Friday:
                    return DailyDungeonClient.RewardCardPack;
                case DayOfWeek.Wednesday:
                case DayOfWeek.Saturday:
                    return DailyDungeonClient.RewardStardust;
                case DayOfWeek.Sunday:
                    return DailyDungeonClient.RewardTickets;
                default:
                    return DailyDungeonClient.RewardGold;
            }
        }

        public static Color GetDailyDungeonGlowColor(string rewardKind)
        {
            switch (rewardKind)
            {
                case DailyDungeonClient.RewardGold:
                    return DailyGoldGlowColor;
                case DailyDungeonClient.RewardStardust:
                    return DailyStardustGlowColor;
                case DailyDungeonClient.RewardCardPack:
                    return DailyCardPackGlowColor;
                case DailyDungeonClient.RewardTickets:
                    return DailyTicketGlowColor;
                default:
                    return DailyGoldGlowColor;
            }
        }

        private void ApplyStartIconMenuLayout()
        {
            if (_startGameButton == null || _shopButton == null)
            {
                return;
            }

            var stackParent = _startGameButton.transform.parent as RectTransform;
            if (stackParent == null)
            {
                return;
            }

            // Disable vertical stacking so all 5 buttons stay direct children (preserving sibling order
            // invariants for existing tests) while arranged cleanly in 2 rows over the stone altar.
            var verticalLayout = stackParent.GetComponent<VerticalLayoutGroup>();
            if (verticalLayout != null && verticalLayout.enabled)
            {
                verticalLayout.enabled = false;
            }

            if (string.Equals(stackParent.name, "MainButtonStack", StringComparison.Ordinal))
            {
                stackParent.anchorMin = new Vector2(0.5f, 1f);
                stackParent.anchorMax = new Vector2(0.5f, 1f);
                stackParent.pivot = new Vector2(0.5f, 1f);
                stackParent.anchoredPosition = new Vector2(0f, IconStackOffsetY);
                stackParent.sizeDelta = new Vector2(IconStackWidth, IconStackHeight);
            }

            // Top row (2 hero icons): Start Game (left) & Daily Dungeon (right).
            ConfigureIconMenuButton(
                _startGameButton,
                _startGameButtonLabel,
                new Vector2(-TopRowHalfOffsetX, TopRowCenterY),
                new Vector2(TopRowButtonWidth, TopRowButtonHeight),
                TopRowArtSize,
                TopRowArtOffsetY,
                TopRowGlowSize,
                TopRowLabelBandHeight,
                TopRowLabelBottomInset,
                21,
                13,
                TopRimColor,
                "StartIcon_StartGame",
                StartGameGlowColor,
                ref _startGameIconAnimator);

            _displayedAction = StartAction.NewRun;
            var dailyKind = ResolveEffectiveDailyDungeonRewardKind();
            _appliedDailyDungeonIconKind = dailyKind;
            if (_dailyDungeonButton != null)
            {
                ConfigureIconMenuButton(
                    _dailyDungeonButton,
                    _dailyDungeonButtonLabel,
                    new Vector2(TopRowHalfOffsetX, TopRowCenterY),
                    new Vector2(TopRowButtonWidth, TopRowButtonHeight),
                    112f,
                    27f,
                    TopRowGlowSize,
                    54f,
                    7f,
                    20,
                    16,
                    TopRimColor,
                    GetDailyDungeonIconBaseName(dailyKind),
                    GetDailyDungeonGlowColor(dailyKind),
                    ref _dailyDungeonIconAnimator);
            }

            // Bottom row (3 icons): Shop (left), Card Packs (center), Owned Cards (right).
            ConfigureIconMenuButton(
                _shopButton,
                _shopButtonLabel,
                new Vector2(-BottomRowStepX, BottomRowCenterY),
                new Vector2(BottomRowButtonWidth, BottomRowButtonHeight),
                BottomRowArtSize,
                BottomRowArtOffsetY,
                BottomRowGlowSize,
                BottomRowLabelBandHeight,
                BottomRowLabelBottomInset,
                20,
                13,
                BottomRimColor,
                "StartIcon_Shop",
                ShopGlowColor,
                ref _shopIconAnimator);

            if (_cardPacksButton != null)
            {
                ConfigureIconMenuButton(
                    _cardPacksButton,
                    _cardPacksButtonLabel,
                    new Vector2(0f, BottomRowCenterY),
                    new Vector2(BottomRowButtonWidth, BottomRowButtonHeight),
                    BottomRowArtSize,
                    BottomRowArtOffsetY+10f,
                    BottomRowGlowSize,
                    BottomRowLabelBandHeight,
                    BottomRowLabelBottomInset,
                    20,
                    13,
                    BottomRimColor,
                    "StartIcon_CardPacks",
                    CardPacksGlowColor,
                    ref _cardPacksIconAnimator);
                EnsureCardPacksCountBadge(_cardPacksButton.transform as RectTransform);
            }

            if (_ownedCardsButton != null)
            {
                ConfigureIconMenuButton(
                    _ownedCardsButton,
                    _ownedCardsButtonLabel,
                    new Vector2(BottomRowStepX, BottomRowCenterY),
                    new Vector2(BottomRowButtonWidth, BottomRowButtonHeight),
                    BottomRowArtSize,
                    BottomRowArtOffsetY+10f,
                    BottomRowGlowSize,
                    BottomRowLabelBandHeight,
                    BottomRowLabelBottomInset,
                    20,
                    13,
                    BottomRimColor,
                    "StartIcon_OwnedCards",
                    OwnedCardsGlowColor,
                    ref _ownedCardsIconAnimator,
                    normalExtraOffsetY: 0f,
                    pressedExtraOffsetY: -10f);
            }

            _isIconMenuApplied = true;
            _startGameButtonLabelOriginalLayoutCaptured = false;
            RefreshCardPacksCountBadge();
        }

        private void ConfigureIconMenuButton(
            Button button,
            Text label,
            Vector2 anchoredPosition,
            Vector2 size,
            float artSize,
            float artOffsetY,
            float glowSize,
            float labelBandHeight,
            float labelBottomInset,
            int labelFontSize,
            int labelMinFontSize,
            Color rimColor,
            string iconBaseName,
            Color glowColor,
            ref StartIconButtonAnimator animatorSlot,
            float normalExtraOffsetY = 0f,
            float pressedExtraOffsetY = 0f)
        {
            if (button == null)
            {
                return;
            }

            var buttonRect = button.transform as RectTransform;
            if (buttonRect != null)
            {
                buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
                buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
                buttonRect.pivot = new Vector2(0.5f, 0.5f);
                buttonRect.anchoredPosition = anchoredPosition;
                buttonRect.sizeDelta = size;
            }

            // Root Image becomes the crisp 9-Slice rounded medallion plate.
            var plateImage = button.GetComponent<Image>();
            if (plateImage == null)
            {
                plateImage = button.gameObject.AddComponent<Image>();
            }

            CardPackRoundedUiSprites.ApplyRoundedFill(plateImage, PlateNormalColor, pill: false);
            plateImage.raycastTarget = true;

            var legacyOutline = plateImage.GetComponent<Outline>();
            if (legacyOutline != null)
            {
                legacyOutline.enabled = false;
            }

            button.targetGraphic = plateImage;
            button.transition = Selectable.Transition.None;

            // Rounded metallic rim around the medallion plate.
            var rimImage = EnsureIconMenuChildImage(
                buttonRect,
                IconMenuRimName,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                stretch: true);
            rimImage.sprite = CardPackRoundedUiSprites.RoundedBorder;
            rimImage.type = Image.Type.Sliced;
            rimImage.preserveAspect = false;
            rimImage.color = rimColor;
            rimImage.transform.SetSiblingIndex(0);

            // Soft radial backlight behind the icon art.
            var glowImage = EnsureIconMenuChildImage(
                buttonRect,
                IconMenuGlowName,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, artOffsetY),
                new Vector2(glowSize, glowSize),
                stretch: false);
            glowImage.sprite = GetOrCreateRadialGlowSprite();
            glowImage.type = Image.Type.Simple;
            glowImage.preserveAspect = true;
            glowImage.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0.14f);
            glowImage.transform.SetSiblingIndex(1);

            // Main icon sprite (Normal <-> Pressed swapped by StartIconButtonAnimator).
            var artImage = EnsureIconMenuChildImage(
                buttonRect,
                IconMenuArtName,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, artOffsetY),
                new Vector2(artSize, artSize),
                stretch: false);
            artImage.type = Image.Type.Simple;
            artImage.preserveAspect = true;
            artImage.color = Color.white;
            artImage.transform.SetSiblingIndex(2);

            if (label != null)
            {
                ApplyIconMenuLabelStyle(label, labelBandHeight, labelBottomInset, labelFontSize, labelMinFontSize);
                label.transform.SetAsLastSibling();
            }

            var normalSprite = LoadStartMenuIconSprite(iconBaseName + "_Normal");
            var pressedSprite = LoadStartMenuIconSprite(iconBaseName + "_Pressed");

            var animator = button.GetComponent<StartIconButtonAnimator>();
            if (animator == null)
            {
                animator = button.gameObject.AddComponent<StartIconButtonAnimator>();
            }

            animator.Configure(
                button,
                artImage,
                glowImage,
                plateImage,
                normalSprite,
                pressedSprite,
                glowColor,
                normalExtraOffsetY,
                pressedExtraOffsetY);
            animatorSlot = animator;
        }

        private Image EnsureIconMenuChildImage(
            RectTransform parent,
            string childName,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosOrOffsetMin,
            Vector2 sizeOrOffsetMax,
            bool stretch)
        {
            var existing = parent.Find(childName);
            RectTransform rt;
            Image img;
            if (existing != null)
            {
                rt = existing as RectTransform;
                img = existing.GetComponent<Image>() ?? existing.gameObject.AddComponent<Image>();
            }
            else
            {
                var go = new GameObject(childName, typeof(RectTransform), typeof(Image));
                RegisterEditorCreatedObject(go);
                rt = go.GetComponent<RectTransform>();
                rt.SetParent(parent, false);
                go.layer = parent.gameObject.layer;
                img = go.GetComponent<Image>();
            }

            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (stretch)
            {
                rt.offsetMin = anchoredPosOrOffsetMin;
                rt.offsetMax = sizeOrOffsetMax;
            }
            else
            {
                rt.anchoredPosition = anchoredPosOrOffsetMin;
                rt.sizeDelta = sizeOrOffsetMax;
            }

            img.raycastTarget = false;
            return img;
        }

        private void ApplyIconMenuLabelStyle(
            Text label,
            float bandHeight,
            float bottomInset,
            int fontSize,
            int minFontSize)
        {
            if (label == null)
            {
                return;
            }

            if (label.font == null)
            {
                label.font = ResolveRuntimeFont();
            }

            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = IconLabelColor;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minFontSize;
            label.resizeTextMaxSize = fontSize;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = false;
            label.raycastTarget = false;

            var labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.anchoredPosition = new Vector2(0f, bottomInset);
            labelRect.sizeDelta = new Vector2(-16f, bandHeight);

            var shadow = label.GetComponent<Shadow>();
            if (shadow == null)
            {
                shadow = label.gameObject.AddComponent<Shadow>();
            }

            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private void EnsureCardPacksCountBadge(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            var existing = parent.Find(IconMenuPackBadgeName) as RectTransform;
            if (existing != null)
            {
                _cardPacksCountBadge = existing;
                _cardPacksCountBadgeLabel = existing.Find(IconMenuPackBadgeLabelName)?.GetComponent<Text>()
                    ?? existing.GetComponentInChildren<Text>(true);
            }
            else
            {
                var badgeGo = new GameObject(IconMenuPackBadgeName, typeof(RectTransform), typeof(Image));
                RegisterEditorCreatedObject(badgeGo);
                _cardPacksCountBadge = badgeGo.GetComponent<RectTransform>();
                _cardPacksCountBadge.SetParent(parent, false);
                badgeGo.layer = parent.gameObject.layer;

                var labelGo = new GameObject(IconMenuPackBadgeLabelName, typeof(RectTransform), typeof(Text));
                RegisterEditorCreatedObject(labelGo);
                var labelRect = labelGo.GetComponent<RectTransform>();
                labelRect.SetParent(_cardPacksCountBadge, false);
                labelGo.layer = parent.gameObject.layer;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(4f, 1f);
                labelRect.offsetMax = new Vector2(-4f, -1f);
                _cardPacksCountBadgeLabel = labelGo.GetComponent<Text>();
            }

            _cardPacksCountBadge.anchorMin = new Vector2(1f, 1f);
            _cardPacksCountBadge.anchorMax = new Vector2(1f, 1f);
            _cardPacksCountBadge.pivot = new Vector2(1f, 1f);
            _cardPacksCountBadge.anchoredPosition = new Vector2(-10f, -10f);
            _cardPacksCountBadge.sizeDelta = new Vector2(54f, 28f);
            _cardPacksCountBadge.SetAsLastSibling();

            var bg = _cardPacksCountBadge.GetComponent<Image>();
            CardPackRoundedUiSprites.ApplyRoundedFill(bg, StartMenuStyle.Badge, pill: true);
            bg.raycastTarget = false;

            if (_cardPacksCountBadgeLabel != null)
            {
                _cardPacksCountBadgeLabel.font = _cardPacksButtonLabel != null && _cardPacksButtonLabel.font != null
                    ? _cardPacksButtonLabel.font
                    : ResolveRuntimeFont();
                _cardPacksCountBadgeLabel.fontSize = 16;
                _cardPacksCountBadgeLabel.fontStyle = FontStyle.Bold;
                _cardPacksCountBadgeLabel.alignment = TextAnchor.MiddleCenter;
                _cardPacksCountBadgeLabel.color = Color.white;
                _cardPacksCountBadgeLabel.resizeTextForBestFit = true;
                _cardPacksCountBadgeLabel.resizeTextMinSize = 11;
                _cardPacksCountBadgeLabel.resizeTextMaxSize = 16;
                _cardPacksCountBadgeLabel.raycastTarget = false;
            }
        }

        private void RefreshCardPacksCountBadge()
        {
            if (_cardPacksCountBadge == null)
            {
                return;
            }

            var count = !IsTutorialPracticeMode && AccountSessionState.IsAuthenticated
                ? AccountSessionState.TotalUnopenedPackCount
                : 0;
            var visible = count > 0;
            _cardPacksCountBadge.gameObject.SetActive(visible);
            _cardPacksIconAnimator?.SetIdleGlow(visible);
            if (visible && _cardPacksCountBadgeLabel != null)
            {
                _cardPacksCountBadgeLabel.text = count > 99 ? "99+" : count.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        private string ResolveEffectiveDailyDungeonRewardKind()
        {
            var statusKind = DailyDungeonSessionState.LastStatus?.RewardKind;
            if (!string.IsNullOrWhiteSpace(statusKind))
            {
                return statusKind;
            }

            return ResolveFallbackDailyDungeonRewardKind(DateTimeOffset.UtcNow);
        }

        private void RefreshDailyDungeonIconVisual()
        {
            if (!_isIconMenuApplied || _dailyDungeonIconAnimator == null)
            {
                return;
            }

            var rewardKind = ResolveEffectiveDailyDungeonRewardKind();
            if (!string.Equals(_appliedDailyDungeonIconKind, rewardKind, StringComparison.Ordinal))
            {
                _appliedDailyDungeonIconKind = rewardKind;
                var baseName = GetDailyDungeonIconBaseName(rewardKind);
                _dailyDungeonIconAnimator.SetSprites(
                    LoadStartMenuIconSprite(baseName + "_Normal"),
                    LoadStartMenuIconSprite(baseName + "_Pressed"),
                    GetDailyDungeonGlowColor(rewardKind));
            }
            else
            {
                _dailyDungeonIconAnimator.ApplyVisualStateImmediate();
            }
        }

        private void RefreshAllIconMenuStates()
        {
            if (!_isIconMenuApplied)
            {
                return;
            }

            RefreshStartActionIcon();
            _startGameIconAnimator?.ApplyVisualStateImmediate();
            RefreshDailyDungeonIconVisual();
            _shopIconAnimator?.ApplyVisualStateImmediate();
            _cardPacksIconAnimator?.ApplyVisualStateImmediate();
            _ownedCardsIconAnimator?.ApplyVisualStateImmediate();
            RefreshCardPacksCountBadge();
        }

        public static Sprite LoadStartMenuIconSprite(string iconName)
        {
            return LoadSpriteFromResources(IconMenuResourcePrefix + iconName);
        }

        private static Sprite GetOrCreateRadialGlowSprite()
        {
            if (s_startIconRadialGlow != null)
            {
                return s_startIconRadialGlow;
            }

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "StartIconRadialGlow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            var half = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - half) / half;
                    var dy = (y - half) / half;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var falloff = Mathf.Clamp01(1f - dist);
                    var alpha = falloff * falloff * (3f - 2f * falloff);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s_startIconRadialGlow = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            s_startIconRadialGlow.name = "StartIconRadialGlow";
            s_startIconRadialGlow.hideFlags = HideFlags.HideAndDontSave;
            return s_startIconRadialGlow;
        }
    }
}
