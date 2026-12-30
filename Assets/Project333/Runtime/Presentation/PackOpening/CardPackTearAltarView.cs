using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.PackOpening
{
    public enum CardPackAltarPhase
    {
        Empty,
        Staged,
        Tearing,
        Committing,
        Bursting,
        Revealing,
        BatchSummary
    }

    public sealed class CardPackOpenedDisplayItem
    {
        public string CardId { get; }
        public string CardName { get; }
        public CardRarity Rarity { get; }
        public Sprite Artwork { get; }
        public bool IsNew { get; }
        public int CopyCountBefore { get; }
        public int UpgradeLevelBefore { get; }
        public bool IsUpgradeable { get; }
        public bool ConvertedToGold { get; }
        public long ConversionGold { get; }

        public CardPackOpenedDisplayItem(
            string cardId,
            string cardName,
            CardRarity rarity,
            Sprite artwork,
            bool isNew,
            int copyCountBefore,
            bool convertedToGold,
            long conversionGold,
            int upgradeLevelBefore = 0,
            bool isUpgradeable = true)
        {
            CardId = string.IsNullOrWhiteSpace(cardId) ? "Unknown" : cardId.Trim();
            CardName = string.IsNullOrWhiteSpace(cardName) ? CardId : cardName.Trim();
            Rarity = rarity;
            Artwork = artwork;
            IsNew = isNew;
            CopyCountBefore = Math.Max(0, copyCountBefore);
            UpgradeLevelBefore = Math.Max(0, upgradeLevelBefore);
            IsUpgradeable = isUpgradeable;
            ConvertedToGold = convertedToGold;
            ConversionGold = Math.Max(0, conversionGold);
        }
    }

    /// <summary>
    /// Interactive right-side pack opening altar (AG-20261213-02):
    /// - Shows staged pack large with a dashed top tear line.
    /// - Left-to-right drag along the tear line tears the pack progressively following hand X while
    ///   leaking light rays & sparkling motes intensify from the opening.
    /// - Completing the tear at the right edge invokes TearCompleted (server draw moment!).
    /// - Upgraded Hearthstone-style reveal: burst + 5 flying cards -> face-down anticipation aura ->
    ///   1-by-1 2.5D flip (or ascending-rarity Flip All) with rarity beams, shockwaves, foil shimmer & SFX.
    /// - Also renders the rarity-sorted visual card grid for Mass Open ("모두 열기").
    /// </summary>
    public sealed partial class CardPackTearAltarView : MonoBehaviour
    {
        public const float TearCommitThreshold = 0.88f;
        private const int CardsPerSinglePack = 5;
        private const int TearDashCount = 14;
        private const int LeakRayCount = 8;
        private const int LeakMoteCount = 22;
        private const int BurstRayCount = 12;
        private const int BurstSparkCount = 32;
        private const int RevealSparkPoolCount = 44;
        private const int LegendaryEmberCount = 14;
        private const float BurstChargeDuration = 0.16f;
        private const float BurstDuration = 0.94f;
        private const string CardBackResourcePath = "Project333/CardArtwork/OpponentCardBack2";
        private const string CardBackFallbackResourcePath = "Project333/CardArtwork/OpponentCardBack";

        // Exact booster pack visual size (matches tight-cropped CardPackClosed aspect ratio 370:618).
        private const float PackHeight = 440f;
        private const float PackWidth = PackHeight * CardPackTearMeshGraphic.ClosedPackAspectRatio;
        private const float PackCenterY = -26f;
        private const float TearSeamLocalY = (CardPackTearMeshGraphic.TearSeamBaseV - 0.5f) * PackHeight;

        private sealed class TearDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public CardPackTearAltarView Owner;
            public void OnBeginDrag(PointerEventData eventData) => Owner?.HandleTearBeginDrag(eventData);
            public void OnDrag(PointerEventData eventData) => Owner?.HandleTearDrag(eventData);
            public void OnEndDrag(PointerEventData eventData) => Owner?.HandleTearEndDrag(eventData);
        }

        private sealed class FlipCardPointer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
        {
            public CardPackTearAltarView Owner;
            public int SlotIndex;
            public void OnPointerEnter(PointerEventData eventData) => Owner?.HandleCardHover(SlotIndex, true);
            public void OnPointerExit(PointerEventData eventData) => Owner?.HandleCardHover(SlotIndex, false);
            public void OnPointerClick(PointerEventData eventData) => Owner?.RequestFlipCard(SlotIndex);
        }

        private sealed class RevealSlot
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public RectTransform CardPivot;
            public RectTransform BackFace;
            public Image BackImage;
            public Image BackSheen;
            public RectTransform FrontFace;
            public Image Artwork;
            public Text FallbackText;
            public Image Coin, Ribbon, Spark;
            public float NewAge;
            public Text RarityText;
            public Text StatusText;
            public Image OuterAuraFrame;
            public Image InnerRimFrame;
            public Image EdgeFlash;
            public RectTransform FoilMask;
            public Image FoilSweep;
            public Image LightPillarUp;
            public Image LightPillarDown;
            public Image ShockRing;
            public Image ShockRing2;
            public CardPackOpenedDisplayItem Item;
            public Vector2 RestPos;
            public float RestTilt;
            public bool LandedFromBurst;
            public float LandBounceElapsed;
            public bool IsHovered;
            public bool FlipRequested;
            public bool FaceRevealed;
            public bool FlipComplete;
            public float FlipElapsed;
            public float ChargeDuration;
            public float HitStopDuration;
            public float FlipDuration;
            public float AutoFlipDelay;
        }

        private sealed class FlyingCardView
        {
            public RectTransform Root;
            public Image TrailGlow;
            public RectTransform Ghost1Rect;
            public Image Ghost1Image;
            public RectTransform Ghost2Rect;
            public Image Ghost2Image;
            public Image CardImage;
            public CanvasGroup Group;
            public bool Launched;
            public Vector2 PrevPos1;
            public Vector2 PrevPos2;
        }

        private sealed class SparkMote
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
            public float Seed;
        }

        private RectTransform _root;
        private RectTransform _shakeContainer;
        private RectTransform _packStage;
        private RectTransform _packVisualRoot;
        private Image _stageBackdropGlow;
        private Image _altarFloorGlow;
        private Image _altarRingOuter;
        private Image _altarRingInner;
        private Image _altarDropHighlight;
        private CardPackTearMeshGraphic _packInteriorMouthGraphic;
        private CardPackTearMeshGraphic _packBodyBottomGraphic;
        private CardPackTearMeshGraphic _packTopStripGraphic;
        private RectTransform _packTopStripRect;
        private Image _packAmbientGlow;
        private Image _tearTipGlow;
        private Image _tearTipFlare;
        private readonly Image[] _leakRays = new Image[LeakRayCount];
        private readonly SparkMote[] _leakMotes = new SparkMote[LeakMoteCount];
        private readonly Image[] _tearDashes = new Image[TearDashCount];
        private RectTransform _tearLineRoot;
        private RectTransform _tearDragZone;
        private RectTransform _tearHandle;
        private Image _tearHandleImage;
        private Text _packTitleText;
        private Text _packSubtitleText;
        private Text _tearHintText;
        private RectTransform _emptyStage;
        private Text _emptyText;
        private Button _emptyShopButton;

        // Burst & Reveal elements
        private RectTransform _burstStage;
        private Image _burstFlash;
        private Image _burstRingInner;
        private Image _burstRingOuter;
        private Image _legendarySpotlight;
        private Image _legendaryFocusGlow;
        private readonly Image[] _burstRays = new Image[BurstRayCount];
        private readonly SparkMote[] _burstSparks = new SparkMote[BurstSparkCount];
        private RectTransform _revealStage;
        private RectTransform _flyingCardLayer;
        private RectTransform _revealSparkLayer;
        private RectTransform _legendaryEmberLayer;
        private readonly FlyingCardView[] _flyingCards = new FlyingCardView[CardsPerSinglePack];
        private readonly RevealSlot[] _slots = new RevealSlot[CardsPerSinglePack];
        private readonly SparkMote[] _revealSparks = new SparkMote[RevealSparkPoolCount];
        private readonly SparkMote[] _legendaryEmbers = new SparkMote[LegendaryEmberCount];
        private int _revealSparkCursor;
        private bool _burstPeakFired;
        private float _legendarySpotlightTarget;
        private Vector2 _legendarySpotlightPos;
        private Sprite _cardBackSprite;

        // Batch ("모두 열기") visual summary
        private RectTransform _batchStage;
        private Text _batchHeaderText;
        private Text _batchSurplusText;
        private RectTransform _batchGridContent;
        private readonly List<GameObject> _batchRowObjects = new List<GameObject>();
        private readonly List<(Text NameText, CardPackOpenedDisplayItem Item)> _batchNameBindings =
            new List<(Text NameText, CardPackOpenedDisplayItem Item)>();

        // Procedural VFX sprites (UI/Default compatible — no custom shaders needed on Android/Windows)
        private Sprite _glowSprite;
        private Texture2D _glowTexture;
        private Sprite _shimmerSprite;
        private Texture2D _shimmerTexture;
        private Sprite _ringSprite;
        private Texture2D _ringTexture;
        private Sprite _sharpRaySprite;
        private Texture2D _sharpRayTexture;
        private Sprite _diamondSparkSprite;
        private Texture2D _diamondSparkTexture;
        private Sprite _tearDashSprite;
        private Texture2D _tearDashTexture;
        private Sprite _pullTabSprite;
        private Texture2D _pullTabTexture;
        private Sprite _roundedGlowFrameSprite;
        private Texture2D _roundedGlowFrameTexture;

        private CardPackSoundPlayer _sound;
        private string _stagedPackId = string.Empty;
        private CardPackVisualSpec _stagedSpec;
        private float _tearProgress;
        private float _lastTickProgress;
        private bool _isDraggingTear;
        private float _phaseElapsed;
        private float _ambientTime;
        private float _shakeIntensity;
        private Vector2 _detachedVelocity;
        private float _detachedSpin;
        private CardRarity _burstMaxRarity = CardRarity.Common;
        private bool _allRevealedFired;
        private bool _dropHoverHighlighted;
        private bool _tutorialTearEnabled = true;
        private float _altarRingsVisibility = 1f;
        private Color _stageBackdropGlowBaseColor = new Color(0.96f, 0.78f, 0.50f, 1f);
        private Color _altarRingOuterBaseColor = new Color(0.95f, 0.81f, 0.55f, 1f);
        private Color _altarRingInnerBaseColor = new Color(1.00f, 0.90f, 0.68f, 1f);
        private const float AltarRingsFadeOutSpeed = 2.4f;
        private const float AltarRingsFadeInSpeed = 2.6f;

        public CardPackAltarPhase Phase { get; private set; } = CardPackAltarPhase.Empty;
        public string StagedPackId => _stagedPackId;
        public float TearProgress => _tearProgress;
        public CardPackTearMeshGraphic PackLowerBodyGraphic => _packBodyBottomGraphic;
        public CardPackTearMeshGraphic PackUpperStripGraphic => _packTopStripGraphic;
        public CardPackTearMeshGraphic PackInteriorMouthGraphic => _packInteriorMouthGraphic;
        public Sprite CardBackSprite => _cardBackSprite;
        public bool IsRevealing => Phase == CardPackAltarPhase.Revealing;
        public bool IsAllFlipped
        {
            get
            {
                if (Phase != CardPackAltarPhase.Revealing) return false;
                for (var i = 0; i < CardsPerSinglePack; i++)
                    if (_slots[i].Item != null && !_slots[i].FlipComplete) return false;
                return true;
            }
        }
        public bool IsBusy => Phase == CardPackAltarPhase.Tearing || Phase == CardPackAltarPhase.Committing ||
                              Phase == CardPackAltarPhase.Bursting;
        public RectTransform TearLineHighlightTarget => _tearDragZone;
        public RectTransform RevealHighlightTarget => _revealStage;
        public RectTransform AltarDropRect => _root;

        public event Action<string> TearCompleted;
        public event Action<long> SurplusGoldRevealed;
        public event Action AllCardsRevealed;
        public event Action EmptyGoToShopClicked;

        public static CardPackTearAltarView Create(RectTransform parent, CardPackSoundPlayer sound)
        {
            var go = new GameObject("CardPackTearAltar", typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Stretch(rt);
            var view = go.AddComponent<CardPackTearAltarView>();
            view._sound = sound;
            view.Build();
            view.SubscribeLanguageChanged();
            return view;
        }

        private void SubscribeLanguageChanged()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            After333Localization.LanguageChanged += HandleLanguageChanged;
        }

        private void OnEnable()
        {
            SubscribeLanguageChanged();
            RefreshLocalizedCardLabels();
        }

        private void OnDisable()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            DestroyProcedural(_glowSprite, _glowTexture);
            DestroyProcedural(_shimmerSprite, _shimmerTexture);
            DestroyProcedural(_ringSprite, _ringTexture);
            DestroyProcedural(_sharpRaySprite, _sharpRayTexture);
            DestroyProcedural(_diamondSparkSprite, _diamondSparkTexture);
            DestroyProcedural(_tearDashSprite, _tearDashTexture);
            DestroyProcedural(_pullTabSprite, _pullTabTexture);
            DestroyProcedural(_roundedGlowFrameSprite, _roundedGlowFrameTexture);
        }

        public void SetTutorialTearEnabled(bool enabled) => _tutorialTearEnabled = enabled;

        public void SetDropTargetHighlighted(bool highlighted)
        {
            _dropHoverHighlighted = highlighted;
            if (_altarDropHighlight != null)
                _altarDropHighlight.gameObject.SetActive(highlighted);
        }

        public void ShowEmpty(string message, bool showShopButton)
        {
            Phase = CardPackAltarPhase.Empty;
            _stagedPackId = string.Empty;
            _stagedSpec = null;
            _tearProgress = 0f;
            _isDraggingTear = false;
            HideAllStages();
            ResetRevealParticles();
            if (_altarFloorGlow != null) _altarFloorGlow.gameObject.SetActive(false);
            _emptyStage.gameObject.SetActive(true);
            _emptyText.text = string.IsNullOrWhiteSpace(message) ? After333Localization.T("pack.empty_default") : message;
            _emptyShopButton.gameObject.SetActive(showShopButton);
        }

        public void StagePack(string packId, bool playSound = true)
        {
            _stagedSpec = CardPackVisualCatalog.Resolve(packId);
            _stagedPackId = _stagedSpec.PackId;
            _tearProgress = 0f;
            _lastTickProgress = 0f;
            _isDraggingTear = false;
            _phaseElapsed = 0f;
            _allRevealedFired = false;
            Phase = CardPackAltarPhase.Staged;
            _switchTime = playSound ? .2f : 0f;
            _packOpacity.alpha = playSound ? 0f : 1f;

            HideAllStages();
            ResetRevealParticles();
            if (_altarFloorGlow != null) _altarFloorGlow.gameObject.SetActive(true);
            _packStage.gameObject.SetActive(true);
            _packVisualRoot.localScale = Vector3.one;
            _packVisualRoot.anchoredPosition = new Vector2(0f, PackCenterY);

            var sprites = CardPackVisualCatalog.LoadSprites(_stagedPackId);
            ApplyPackSprites(sprites);

            _packTitleText.text = _stagedSpec.DisplayName;
            _packTitleText.color = Color.Lerp(Color.white, _stagedSpec.AccentColor, 0.35f);
            _packSubtitleText.text = _stagedSpec.AltarSubtitle;
            _tearHintText.text = After333Localization.T("pack.tear_hint");
            _tearHintText.gameObject.SetActive(_openingEnabled);
            _tearLineRoot.gameObject.SetActive(true);
            _tearDragZone.gameObject.SetActive(true);

            if (_packBodyBottomGraphic != null)
            {
                _packBodyBottomGraphic.gameObject.SetActive(true);
                _packBodyBottomGraphic.DetachedMode = false;
                _packBodyBottomGraphic.LightLeakColor = _stagedSpec.LightLeakColor;
                _packBodyBottomGraphic.color = Color.white;
            }
            if (_packInteriorMouthGraphic != null)
            {
                _packInteriorMouthGraphic.gameObject.SetActive(true);
                _packInteriorMouthGraphic.DetachedMode = false;
                _packInteriorMouthGraphic.LightLeakColor = _stagedSpec.LightLeakColor;
                _packInteriorMouthGraphic.color = Color.white;
            }
            if (_packTopStripGraphic != null && _packTopStripRect != null)
            {
                _packTopStripGraphic.gameObject.SetActive(true);
                _packTopStripGraphic.DetachedMode = false;
                _packTopStripGraphic.LightLeakColor = _stagedSpec.LightLeakColor;
                _packTopStripGraphic.color = Color.white;
                _packTopStripRect.anchoredPosition = Vector2.zero;
                _packTopStripRect.localEulerAngles = Vector3.zero;
                _packTopStripRect.localScale = Vector3.one;
            }
            if (_tearTipGlow != null) _tearTipGlow.gameObject.SetActive(false);
            if (_tearTipFlare != null) _tearTipFlare.gameObject.SetActive(false);
            for (var i = 0; i < LeakMoteCount; i++)
                if (_leakMotes[i]?.Rect != null) _leakMotes[i].Rect.gameObject.SetActive(false);

            UpdateAltarColors(_stagedSpec.AccentColor, _stagedSpec.LightLeakColor);
            ApplyTearVisuals(0f);
            if (playSound) _sound?.PlaySelect();
        }

        public void CancelCommitAndRestoreStaged()
        {
            if (string.IsNullOrEmpty(_stagedPackId))
            {
                ShowEmpty(After333Localization.T("pack.empty_default"), true);
                return;
            }
            StagePack(_stagedPackId, playSound: false);
        }

        /// <summary>
        /// Deterministic entry point for tests or tutorial verification to advance tear progress [0..1].
        /// </summary>
        public void SimulateTearProgress(float normalizedProgress, bool release = false)
        {
            if (Phase != CardPackAltarPhase.Staged && Phase != CardPackAltarPhase.Tearing) return;
            if (!_tutorialTearEnabled || !_openingEnabled) return;
            Phase = CardPackAltarPhase.Tearing;
            _isDraggingTear = !release;
            SetTearProgressInternal(Mathf.Clamp01(normalizedProgress));
            if (release)
            {
                if (_tearProgress >= TearCommitThreshold) CommitTear();
                else Phase = CardPackAltarPhase.Staged;
            }
            else if (_tearProgress >= 0.985f)
            {
                CommitTear();
            }
        }

        /// <summary>
        /// Plays the upgraded 5-card burst and places 5 face-down cards ready for individual or batch flip.
        /// </summary>
        public void PresentSinglePackResults(IReadOnlyList<CardPackOpenedDisplayItem> items)
        {
            if (items == null || items.Count == 0)
            {
                CancelCommitAndRestoreStaged();
                return;
            }

            _burstMaxRarity = CardRarity.Common;
            for (var i = 0; i < CardsPerSinglePack; i++)
            {
                var slot = _slots[i];
                slot.Item = i < items.Count ? items[i] : null;
                slot.LandedFromBurst = false;
                slot.LandBounceElapsed = 0f;
                slot.IsHovered = false;
                slot.FlipRequested = false;
                slot.FaceRevealed = false;
                slot.FlipComplete = false;
                slot.FlipElapsed = 0f;
                slot.AutoFlipDelay = -1f;
                ResetSlotVisualEffects(slot);
                if (slot.Item != null)
                {
                    if (slot.Item.Rarity > _burstMaxRarity) _burstMaxRarity = slot.Item.Rarity;
                    ConfigureSlotForItem(slot, slot.Item);
                }
                slot.Root.gameObject.SetActive(false);
            }

            _allRevealedFired = false;
            _burstPeakFired = false;
            _legendarySpotlightTarget = 0f;
            ResetRevealParticles();
            Phase = CardPackAltarPhase.Bursting;
            _phaseElapsed = 0f;

            _tearLineRoot.gameObject.SetActive(false);
            _tearDragZone.gameObject.SetActive(false);
            _tearHintText.gameObject.SetActive(false);
            _burstStage.gameObject.SetActive(true);
            _revealStage.gameObject.SetActive(true);
            LayoutRevealSlots();
            PrepareBurstFlight();
            _sound?.PlayBurst();
        }

        /// <summary>
        /// Displays the rarity-sorted summary for the confirmed batch.
        /// </summary>
        public void PresentBatchResults(string packId, int openedCount, IReadOnlyList<CardPackOpenedDisplayItem> items,
            long totalSurplusGold, int totalSurplusCopies)
        {
            _stagedSpec = CardPackVisualCatalog.Resolve(packId);
            HideAllStages();
            if (_altarFloorGlow != null) _altarFloorGlow.gameObject.SetActive(false);
            _burstStage.gameObject.SetActive(true);
            _batchStage.gameObject.SetActive(true);
            Phase = CardPackAltarPhase.BatchSummary;
            _phaseElapsed = 0f;

            var maxRarity = CardRarity.Common;
            if (items != null)
            {
                for (var i = 0; i < items.Count; i++)
                    if (items[i] != null && items[i].Rarity > maxRarity) maxRarity = items[i].Rarity;
            }
            _burstMaxRarity = maxRarity;
            _burstPeakFired = true;
            _legendarySpotlightTarget = 0f;
            ResetRevealParticles();
            _shakeIntensity = maxRarity >= CardRarity.Legendary ? 14f : maxRarity == CardRarity.Unique ? 9f : 5f;
            TriggerBurstExplosion(maxRarity);
            _sound?.PlayBurst();
            if (maxRarity >= CardRarity.Unique) _sound?.PlayFlip(maxRarity);
            if (totalSurplusGold > 0) _sound?.PlaySurplusGold();

            BuildSummary(items, openedCount, totalSurplusGold);
            ResizeBatchGrid();
            RebuildBatchGrid(items);
            _batchScroll.StopMovement();
            _batchGridContent.anchoredPosition = Vector2.zero;
        }

        public void RequestFlipCard(int slotIndex)
        {
            if (Phase != CardPackAltarPhase.Revealing) return;
            if (slotIndex < 0 || slotIndex >= CardsPerSinglePack) return;
            var slot = _slots[slotIndex];
            if (slot.Item == null || slot.FlipRequested) return;
            BeginSlotFlip(slot);
        }

        /// <summary>
        /// Flips all remaining face-down cards in ascending rarity order so the rarest card lands last!
        /// </summary>
        public void FlipAllRemaining()
        {
            if (Phase != CardPackAltarPhase.Revealing) return;
            var pending = new List<RevealSlot>(CardsPerSinglePack);
            for (var i = 0; i < CardsPerSinglePack; i++)
            {
                var slot = _slots[i];
                if (slot.Item != null && !slot.FlipRequested)
                    pending.Add(slot);
            }
            pending.Sort((a, b) => a.Item.Rarity.CompareTo(b.Item.Rarity));
            for (var i = 0; i < pending.Count; i++)
                pending[i].AutoFlipDelay = i * 0.14f;
        }

        /// <summary>
        /// Instantly completes any in-progress burst or flip animations (useful for tests).
        /// </summary>
        public void CompleteRevealImmediatelyForTests()
        {
            if (Phase == CardPackAltarPhase.Bursting)
            {
                FinishBurstToReveal();
            }
            if (Phase == CardPackAltarPhase.Revealing)
            {
                for (var i = 0; i < CardsPerSinglePack; i++)
                {
                    var slot = _slots[i];
                    if (slot.Item == null) continue;
                    if (!slot.FlipRequested) BeginSlotFlip(slot);
                    FinishSlotFlip(slot);
                }
                _legendarySpotlightTarget = 0f;
                CheckAllCardsRevealed();
            }
        }

        private void Update()
        {
            var dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            _ambientTime += dt;
            _phaseElapsed += dt;
            TickWorkshop(dt);

            UpdateAltarAmbient(dt);
            UpdateScreenShake(dt);

            if (Phase == CardPackAltarPhase.Staged)
            {
                if (!_isDraggingTear && _tearProgress > 0f)
                {
                    _tearProgress = Mathf.MoveTowards(_tearProgress, 0f, dt * 5.2f);
                    ApplyTearVisuals(_tearProgress);
                }
                UpdateIdleTearCue();
                UpdateLeakMotes(dt, _tearProgress);
            }
            else if (Phase == CardPackAltarPhase.Tearing)
            {
                _packTopStripGraphic?.SetFlutterTime(_ambientTime);
                UpdateLeakMotes(dt, _tearProgress);
                UpdateTearTipSpark(dt);
                UpdateLeakRaysShimmer();
            }
            else if (Phase == CardPackAltarPhase.Committing)
            {
                _packInteriorMouthGraphic?.SetFlutterTime(_ambientTime);
                UpdateDetachedTop(dt);
                UpdateLeakMotes(dt, 1f);
                UpdateLeakRaysShimmer();
                var leakCol = _stagedSpec != null ? _stagedSpec.LightLeakColor : Color.white;
                _packAmbientGlow.color = WithAlpha(Color.Lerp(leakCol, Color.white, 0.35f),
                    0.76f + 0.20f * Mathf.Sin(_ambientTime * 14f));
                if (_stageBackdropGlow != null)
                    _stageBackdropGlow.color = WithAlpha(Color.Lerp(leakCol, Color.white, 0.25f),
                        0.68f + 0.16f * Mathf.Sin(_ambientTime * 12f));
            }
            else if (Phase == CardPackAltarPhase.Bursting)
            {
                UpdateDetachedTop(dt);
                UpdateBurstAnimation(dt);
                UpdateRevealSparks(dt);
            }
            else if (Phase == CardPackAltarPhase.Revealing)
            {
                UpdateBurstDecay(dt);
                UpdateRevealSlots(dt);
                UpdateRevealSparks(dt);
                UpdateLegendaryEmbers(dt);
                UpdateLegendarySpotlight(dt);
            }
            else if (Phase == CardPackAltarPhase.BatchSummary)
            {
                UpdateBurstDecay(dt);
                UpdateRevealSparks(dt);
            }
        }

        private void HandleTearBeginDrag(PointerEventData eventData)
        {
            if (Phase != CardPackAltarPhase.Staged || !_tutorialTearEnabled || !_openingEnabled) return;
            // Require grabbing the left pull-tab / left side of the tear seam so a stray tap on the right cannot instantly open.
            if (TryReadPointerTearNormalized(eventData, out var startNorm) && startNorm > Mathf.Max(0.45f, _tearProgress + 0.35f))
                return;
            Phase = CardPackAltarPhase.Tearing;
            _isDraggingTear = true;
            _lastTickProgress = _tearProgress;
            UpdateTearFromPointer(eventData);
        }

        private void HandleTearDrag(PointerEventData eventData)
        {
            if (Phase != CardPackAltarPhase.Tearing || !_isDraggingTear) return;
            UpdateTearFromPointer(eventData);
        }

        private void HandleTearEndDrag(PointerEventData eventData)
        {
            if (Phase != CardPackAltarPhase.Tearing) return;
            _isDraggingTear = false;
            UpdateTearFromPointer(eventData);
            if (Phase != CardPackAltarPhase.Tearing) return;
            if (_tearProgress >= TearCommitThreshold)
            {
                CommitTear();
            }
            else
            {
                Phase = CardPackAltarPhase.Staged;
            }
        }

        private bool TryReadPointerTearNormalized(PointerEventData eventData, out float normalized)
        {
            normalized = 0f;
            if (_tearLineRoot == null || eventData == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _tearLineRoot, eventData.position, eventData.pressEventCamera, out var localPoint))
                return false;
            var width = Mathf.Max(1f, _tearLineRoot.rect.width);
            normalized = Mathf.Clamp01((localPoint.x - _tearLineRoot.rect.xMin) / width);
            return true;
        }

        private void UpdateTearFromPointer(PointerEventData eventData)
        {
            if (!TryReadPointerTearNormalized(eventData, out var normalized))
                return;
            SetTearProgressInternal(normalized);
            if (_tearProgress >= 0.985f)
            {
                _isDraggingTear = false;
                CommitTear();
            }
        }

        private void SetTearProgressInternal(float progress)
        {
            _tearProgress = Mathf.Clamp01(progress);
            if (_tearProgress - _lastTickProgress >= 0.10f)
            {
                _lastTickProgress = _tearProgress;
                _sound?.PlayTearTick(_tearProgress);
            }
            else if (_tearProgress < _lastTickProgress - 0.10f)
            {
                _lastTickProgress = _tearProgress;
            }
            ApplyTearVisuals(_tearProgress);
        }

        private void CommitTear()
        {
            if (Phase != CardPackAltarPhase.Tearing || string.IsNullOrEmpty(_stagedPackId)) return;
            if (!_openingEnabled || !_tutorialTearEnabled) { CancelCommitAndRestoreStaged(); return; }
            _tearProgress = 1f;
            _isDraggingTear = false;
            ApplyTearVisuals(1f);

            Phase = CardPackAltarPhase.Committing;
            _phaseElapsed = 0f;
            _sound?.PlayTearTick(1f);

            // Lower body stays fixed with radiant open mouth; the exact peeled upper strip detaches seamlessly from its current pose!
            if (_packBodyBottomGraphic != null) _packBodyBottomGraphic.DetachedMode = true;
            if (_packInteriorMouthGraphic != null) _packInteriorMouthGraphic.DetachedMode = true;
            if (_packTopStripGraphic != null && _packTopStripRect != null)
            {
                _packTopStripGraphic.gameObject.SetActive(true);
                _packTopStripGraphic.TearProgress = 1f;
                _detachedVelocity = new Vector2(240f, 430f);
                _detachedSpin = -125f;
            }

            if (_tearTipGlow != null) _tearTipGlow.gameObject.SetActive(false);
            if (_tearTipFlare != null) _tearTipFlare.gameObject.SetActive(false);
            _tearLineRoot.gameObject.SetActive(false);
            _tearDragZone.gameObject.SetActive(false);
            _tearHintText.text = After333Localization.T("pack.opening_status");

            TearCompleted?.Invoke(_stagedPackId);
        }

        private void ApplyTearVisuals(float progress)
        {
            // Single-source jagged UV split:
            // - LowerBody stays 100% stationary (zero movement, zero double-pack overlap).
            // - UpperTearStrip locks seamlessly on [progress..1] and curls smoothly upward on [0..progress].
            // - InteriorMouth fills the exact opened wedge between them with radiant pack light.
            if (_packBodyBottomGraphic != null)
                _packBodyBottomGraphic.TearProgress = progress;
            if (_packTopStripGraphic != null)
                _packTopStripGraphic.TearProgress = progress;
            if (_packInteriorMouthGraphic != null)
                _packInteriorMouthGraphic.TearProgress = progress;

            // Dashed tear line: intact right dashes remain cleanly visible; torn left dashes vanish right behind the tear tip.
            var leakColor = _stagedSpec != null ? _stagedSpec.LightLeakColor : Color.white;
            for (var i = 0; i < TearDashCount; i++)
            {
                var dashPos = (i + 0.5f) / TearDashCount;
                var torn = dashPos <= progress + 0.01f;
                var dash = _tearDashes[i];
                if (dash == null) continue;
                dash.gameObject.SetActive(!torn);
                if (!torn)
                    dash.color = Color.Lerp(new Color(1f, 1f, 1f, 0.90f), leakColor, 0.32f);
            }

            // Pull-tab handle tracks exact 1:1 tear position across the tight pack width and softens while tearing.
            if (_tearHandle != null && _tearLineRoot != null)
            {
                var seamYOffset = (CardPackTearMeshGraphic.EvaluateTearV(progress) - CardPackTearMeshGraphic.TearSeamBaseV) * PackHeight;
                var x = Mathf.Lerp(-PackWidth * 0.5f, PackWidth * 0.5f, progress);
                _tearHandle.anchoredPosition = new Vector2(x, seamYOffset);
                var scale = _isDraggingTear ? 0.92f : (1f + 0.08f * progress);
                _tearHandle.localScale = new Vector3(scale, scale, 1f);
                if (_tearHandleImage != null)
                {
                    var handleAlpha = _isDraggingTear ? Mathf.Lerp(0.85f, 0.45f, progress) : 0.96f;
                    _tearHandleImage.color = WithAlpha(Color.Lerp(leakColor, Color.white, 0.45f), handleAlpha);
                }
            }

            // Crisp star flare directly on the active foil tear tip!
            var showTip = progress > 0.012f && progress < 0.995f && Phase == CardPackAltarPhase.Tearing;
            if (_tearTipGlow != null)
            {
                _tearTipGlow.gameObject.SetActive(showTip);
                if (showTip)
                {
                    var tipPos = EvaluateSeamPackLocalPos(progress);
                    _tearTipGlow.rectTransform.anchoredPosition = tipPos;
                    var gSize = Mathf.Lerp(48f, 84f, progress);
                    _tearTipGlow.rectTransform.sizeDelta = new Vector2(gSize, gSize);
                    _tearTipGlow.color = WithAlpha(Color.Lerp(leakColor, Color.white, 0.65f), 0.82f + 0.18f * progress);
                }
            }
            if (_tearTipFlare != null)
            {
                _tearTipFlare.gameObject.SetActive(showTip);
                if (showTip)
                {
                    var tipPos = EvaluateSeamPackLocalPos(progress);
                    _tearTipFlare.rectTransform.anchoredPosition = tipPos;
                    var fSize = Mathf.Lerp(42f, 76f, progress);
                    _tearTipFlare.rectTransform.sizeDelta = new Vector2(fSize, fSize);
                    _tearTipFlare.color = WithAlpha(Color.Lerp(Color.white, leakColor, 0.20f), 0.92f + 0.08f * progress);
                }
            }

            // Sharp god-rays fanning upward out of the torn gap (rendered BEHIND LowerBody so they emerge from inside the pack!).
            for (var i = 0; i < LeakRayCount; i++)
            {
                var ray = _leakRays[i];
                if (ray == null) continue;
                var rayNorm = Mathf.Lerp(0.08f, 0.92f, i / (float)(LeakRayCount - 1));
                var active = progress > rayNorm * 0.90f && progress > 0.03f;
                ray.gameObject.SetActive(active);
                if (!active) continue;
                var localStrength = Mathf.Clamp01((progress - rayNorm * 0.85f) / 0.28f);
                var origin = EvaluateSeamPackLocalPos(rayNorm);
                ray.rectTransform.anchoredPosition = new Vector2(origin.x, origin.y - 6f);
                var rayW = Mathf.Lerp(36f, 68f, localStrength);
                var rayH = Mathf.Lerp(74f, 245f, localStrength * (0.40f + 0.60f * progress));
                ray.rectTransform.sizeDelta = new Vector2(rayW, rayH);
                ray.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(19f, -19f, rayNorm));
                ray.color = WithAlpha(Color.Lerp(leakColor, Color.white, 0.45f), localStrength * (0.55f + 0.43f * progress));
            }

            // Ambient pack halo & altar spotlight brighten dramatically as inner light escapes; lower body stays completely still!
            if (Phase == CardPackAltarPhase.Staged || Phase == CardPackAltarPhase.Tearing)
            {
                var accent = _stagedSpec != null ? _stagedSpec.AccentColor : Color.white;
                var glowCol = Color.Lerp(accent, Color.Lerp(leakColor, Color.white, 0.35f), progress);
                if (_packAmbientGlow != null)
                    _packAmbientGlow.color = WithAlpha(glowCol, 0.50f + 0.45f * progress);
                if (_stageBackdropGlow != null)
                {
                    var vis = progress > 0.01f ? 1f : _altarRingsVisibility;
                    _stageBackdropGlow.color = WithAlpha(glowCol, (0.36f + 0.38f * progress) * vis);
                    var showGlow = vis > 0.002f;
                    if (_stageBackdropGlow.enabled != showGlow) _stageBackdropGlow.enabled = showGlow;
                }
                if (_altarFloorGlow != null)
                    _altarFloorGlow.color = WithAlpha(Color.Lerp(accent, Color.white, 0.30f), 0.42f + 0.34f * progress);
            }
        }

        private Vector2 EvaluateSeamPackLocalPos(float u)
        {
            u = Mathf.Clamp01(u);
            var x = Mathf.Lerp(-PackWidth * 0.5f, PackWidth * 0.5f, u);
            var y = (CardPackTearMeshGraphic.EvaluateTearV(u) - 0.5f) * PackHeight;
            return new Vector2(x, y);
        }

        private void UpdateTearTipSpark(float dt)
        {
            if (_tearTipFlare == null || !_tearTipFlare.gameObject.activeSelf) return;
            _tearTipFlare.rectTransform.localEulerAngles += new Vector3(0f, 0f, dt * 115f);
            var pulse = 0.88f + 0.24f * Mathf.Sin(_ambientTime * 28f);
            _tearTipFlare.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
        }

        private void UpdateLeakRaysShimmer()
        {
            var leakColor = _stagedSpec != null ? _stagedSpec.LightLeakColor : Color.white;
            var intensity = Phase == CardPackAltarPhase.Committing ? 1f : _tearProgress;
            for (var i = 0; i < LeakRayCount; i++)
            {
                var ray = _leakRays[i];
                if (ray == null || !ray.gameObject.activeSelf) continue;
                var rayNorm = Mathf.Lerp(0.08f, 0.92f, i / (float)(LeakRayCount - 1));
                var localStrength = Mathf.Clamp01((intensity - rayNorm * 0.85f) / 0.28f);
                var shimmer = 0.84f + 0.16f * Mathf.Sin(_ambientTime * (5.2f + i * 0.7f) + i * 1.3f);
                ray.color = WithAlpha(Color.Lerp(leakColor, Color.white, 0.45f), localStrength * (0.55f + 0.43f * intensity) * shimmer);
            }
        }

        private void UpdateIdleTearCue()
        {
            var bob = 0.5f + 0.5f * Mathf.Sin(_ambientTime * 4.2f);
            var accent = _stagedSpec != null ? _stagedSpec.LightLeakColor : Color.white;

            // Flowing left -> right light shimmer guiding the player along the perforated tear line!
            if (_tearProgress < 0.02f)
            {
                var wavePos = Mathf.Repeat(_ambientTime * 0.85f, 1.35f) - 0.15f;
                for (var i = 0; i < TearDashCount; i++)
                {
                    var dash = _tearDashes[i];
                    if (dash == null || !dash.gameObject.activeSelf) continue;
                    var u = (i + 0.5f) / TearDashCount;
                    var wave = Mathf.Exp(-Mathf.Pow((u - wavePos) / 0.14f, 2f));
                    dash.color = Color.Lerp(WithAlpha(accent, 0.58f), new Color(1f, 1f, 1f, 0.98f), wave * 0.92f);
                    var sy = 1f + 0.35f * wave;
                    dash.rectTransform.localScale = new Vector3(1f, sy, 1f);
                }
            }

            if (_tearHandle != null && _tearProgress < 0.01f && _tearHandleImage != null)
            {
                _tearHandleImage.color = Color.Lerp(accent, Color.white, 0.35f + bob * 0.45f);
                var s = 1f + 0.12f * bob;
                _tearHandle.localScale = new Vector3(s, s, 1f);
                var nudgeX = Mathf.Sin(_ambientTime * 4.2f) * 3.5f;
                _tearHandle.anchoredPosition = new Vector2(-PackWidth * 0.5f + nudgeX, 0f);
            }
            if (_tearHintText != null)
            {
                var c = _tearHintText.color;
                c.a = 0.68f + 0.32f * bob;
                _tearHintText.color = c;
            }
        }

        private void UpdateLeakMotes(float dt, float intensity)
        {
            var leakColor = _stagedSpec != null ? _stagedSpec.LightLeakColor : Color.white;
            for (var i = 0; i < LeakMoteCount; i++)
            {
                var m = _leakMotes[i];
                if (m.Rect == null) continue;
                if (intensity <= 0.04f)
                {
                    if (m.Rect.gameObject.activeSelf) m.Rect.gameObject.SetActive(false);
                    continue;
                }
                m.Age += dt;
                if (!m.Rect.gameObject.activeSelf || m.Age >= m.Lifetime)
                {
                    m.Age = 0f;
                    m.Lifetime = 0.40f + (m.Seed * 0.52f);
                    // Half of sparks spray right off the active tear tip; the other half rise across the opened gap!
                    var fromTip = Phase == CardPackAltarPhase.Tearing && (i % 2 == 0);
                    var spawnU = fromTip
                        ? Mathf.Clamp01(intensity - m.Seed * 0.05f)
                        : Mathf.Clamp01(intensity * ((m.Seed * 3.7f) % 1f));
                    var origin = EvaluateSeamPackLocalPos(spawnU);
                    m.Rect.anchoredPosition = origin + new Vector2(0f, 3f);
                    var spreadX = fromTip ? (m.Seed - 0.35f) * 140f : (m.Seed - 0.5f) * 85f;
                    var liftY = (fromTip ? 145f : 115f) + m.Seed * 175f * intensity;
                    m.Velocity = new Vector2(spreadX, liftY);
                    m.Rect.localEulerAngles = new Vector3(0f, 0f, m.Seed * 90f);
                    m.Rect.gameObject.SetActive(true);
                }
                m.Rect.anchoredPosition += m.Velocity * dt;
                m.Velocity *= Mathf.Pow(0.65f, dt);
                m.Rect.localEulerAngles += new Vector3(0f, 0f, dt * (80f + m.Seed * 90f));
                var norm = Mathf.Clamp01(m.Age / Mathf.Max(0.01f, m.Lifetime));
                var alpha = Mathf.Sin(norm * Mathf.PI) * Mathf.Clamp01(intensity * 1.35f) * 0.96f;
                m.Image.color = WithAlpha(Color.Lerp(leakColor, Color.white, 0.52f), alpha);
                var sz = Mathf.Lerp(18f, 6f, norm);
                m.Rect.sizeDelta = new Vector2(sz, sz);
            }
        }

        private void UpdateDetachedTop(float dt)
        {
            if (_packTopStripGraphic == null || _packTopStripRect == null || !_packTopStripGraphic.gameObject.activeSelf) return;
            _detachedVelocity.y -= 1150f * dt;
            _packTopStripRect.anchoredPosition += _detachedVelocity * dt;
            _packTopStripRect.localEulerAngles += new Vector3(0f, 0f, _detachedSpin * dt);
            var c = _packTopStripGraphic.color;
            c.a = Mathf.MoveTowards(c.a, 0f, dt * 1.65f);
            _packTopStripGraphic.color = c;
            if (c.a <= 0.01f) _packTopStripGraphic.gameObject.SetActive(false);
        }

        private void PrepareBurstFlight()
        {
            var mouthOrigin = new Vector2(0f, PackCenterY + TearSeamLocalY - 12f);
            for (var i = 0; i < CardsPerSinglePack; i++)
            {
                var fc = _flyingCards[i];
                var slot = _slots[i];
                fc.Launched = false;
                fc.PrevPos1 = mouthOrigin;
                fc.PrevPos2 = mouthOrigin;
                fc.Root.gameObject.SetActive(false);
                fc.Root.anchoredPosition = mouthOrigin;
                fc.Root.sizeDelta = slot.CardPivot != null ? slot.CardPivot.sizeDelta : new Vector2(180f, 258f);
                fc.Root.localScale = new Vector3(0.32f, 0.32f, 1f);
                fc.Group.alpha = 0f;
                fc.Ghost1Rect.gameObject.SetActive(false);
                fc.Ghost2Rect.gameObject.SetActive(false);
                if (slot.Item != null)
                {
                    var trailCol = slot.Item.Rarity >= CardRarity.Rare
                        ? Color.Lerp(CardPackVisualCatalog.RarityColor(slot.Item.Rarity), Color.white, 0.35f)
                        : (_stagedSpec != null ? _stagedSpec.LightLeakColor : Color.white);
                    fc.TrailGlow.color = WithAlpha(trailCol, 0.78f);
                    fc.Ghost1Image.color = WithAlpha(Color.Lerp(Color.white, trailCol, 0.45f), 0.36f);
                    fc.Ghost2Image.color = WithAlpha(Color.Lerp(Color.white, trailCol, 0.60f), 0.18f);
                }
            }
        }

        private void TriggerBurstExplosion(CardRarity maxRarity)
        {
            _burstPeakFired = true;
            var burstColor = maxRarity >= CardRarity.Rare
                ? CardPackVisualCatalog.RarityColor(maxRarity)
                : (_stagedSpec != null ? _stagedSpec.LightLeakColor : new Color(0.95f, 0.97f, 1f, 1f));
            var mouthOrigin = new Vector2(0f, PackCenterY + TearSeamLocalY * 0.45f);

            _shakeIntensity = maxRarity >= CardRarity.Legendary ? 14f :
                              maxRarity == CardRarity.Unique ? 10f :
                              maxRarity == CardRarity.Rare ? 6f : 3.5f;

            _burstFlash.color = WithAlpha(Color.Lerp(burstColor, Color.white, 0.68f), maxRarity >= CardRarity.Unique ? 0.82f : 0.62f);

            if (_burstRingInner != null)
            {
                _burstRingInner.gameObject.SetActive(true);
                _burstRingInner.rectTransform.anchoredPosition = mouthOrigin;
                _burstRingInner.rectTransform.localScale = Vector3.one * 0.25f;
                _burstRingInner.color = WithAlpha(Color.white, 0.95f);
            }
            if (_burstRingOuter != null)
            {
                _burstRingOuter.gameObject.SetActive(true);
                _burstRingOuter.rectTransform.anchoredPosition = mouthOrigin;
                _burstRingOuter.rectTransform.localScale = Vector3.one * 0.15f;
                _burstRingOuter.color = WithAlpha(Color.Lerp(burstColor, Color.white, 0.28f), 0.88f);
            }

            for (var i = 0; i < _burstRays.Length; i++)
            {
                var ray = _burstRays[i];
                ray.gameObject.SetActive(true);
                ray.rectTransform.anchoredPosition = mouthOrigin;
                ray.rectTransform.localEulerAngles = new Vector3(0f, 0f, i * (360f / _burstRays.Length));
                var len = (i % 2 == 0) ? 560f : 430f;
                ray.rectTransform.sizeDelta = new Vector2((i % 2 == 0) ? 62f : 44f, len);
                ray.color = WithAlpha(Color.Lerp(burstColor, Color.white, 0.35f), 0.78f);
            }

            for (var i = 0; i < BurstSparkCount; i++)
            {
                var sp = _burstSparks[i];
                var angle = (i / (float)BurstSparkCount) * Mathf.PI * 2f + sp.Seed * 0.45f;
                var speed = 280f + sp.Seed * 520f;
                sp.Age = 0f;
                sp.Lifetime = 0.55f + sp.Seed * 0.45f;
                sp.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
                sp.Rect.anchoredPosition = mouthOrigin;
                sp.Rect.localEulerAngles = new Vector3(0f, 0f, sp.Seed * 90f);
                sp.Rect.sizeDelta = Vector2.one * Mathf.Lerp(14f, 28f, sp.Seed);
                sp.Rect.gameObject.SetActive(true);
                sp.Image.color = WithAlpha(Color.Lerp(burstColor, Color.white, 0.35f + sp.Seed * 0.45f), 1f);
            }
        }

        private void UpdateBurstAnimation(float dt)
        {
            var elapsed = _phaseElapsed;
            var t = Mathf.Clamp01(elapsed / BurstDuration);

            // Beat 1 (0..0.16s): Pack swells with rising luminous pressure before exploding open.
            if (elapsed < BurstChargeDuration)
            {
                var chargeT = Mathf.Clamp01(elapsed / BurstChargeDuration);
                var ease = chargeT * chargeT;
                _packVisualRoot.localScale = new Vector3(1f + 0.09f * ease, 1f + 0.05f * ease, 1f);
                _packVisualRoot.anchoredPosition = new Vector2(0f, PackCenterY + 6f * ease);
                var leakCol = _stagedSpec != null ? _stagedSpec.LightLeakColor : Color.white;
                if (_packAmbientGlow != null)
                    _packAmbientGlow.color = WithAlpha(Color.Lerp(leakCol, Color.white, 0.55f), Mathf.Lerp(0.75f, 1f, ease));
                if (_stageBackdropGlow != null)
                {
                    _stageBackdropGlow.enabled = true;
                    _stageBackdropGlow.color = WithAlpha(Color.Lerp(leakCol, Color.white, 0.35f), Mathf.Lerp(0.65f, 0.92f, ease));
                }
                UpdateLeakMotes(dt, 1f);
                UpdateBurstDecay(dt);
                return;
            }

            // Beat 2 (at 0.16s): Trigger radiant shockwave explosion & launch the 5 OpponentCardBack2 cards!
            if (!_burstPeakFired)
            {
                TriggerBurstExplosion(_burstMaxRarity);
            }

            var postT = Mathf.Clamp01((elapsed - BurstChargeDuration) / Mathf.Max(0.01f, BurstDuration - BurstChargeDuration));

            // Lower pack recoils briskly downward and fades cleanly as cards burst upward.
            var exitT = Mathf.Clamp01(postT * 2.6f);
            var exitEase = exitT * exitT;
            _packVisualRoot.anchoredPosition = new Vector2(0f, PackCenterY - 128f * exitEase);
            _packVisualRoot.localScale = Vector3.one * Mathf.Lerp(1.08f, 0.76f, exitEase);
            SetPackBodyAlpha(Mathf.Clamp01(1f - exitT * 1.15f));

            UpdateBurstDecay(dt);

            // Beat 3: Staggered 5-card OpponentCardBack2 arc flight with motion-trail ghosts and seamless per-slot handoff!
            var mouthStart = new Vector2(0f, PackCenterY + TearSeamLocalY - 10f);
            var flightDuration = Mathf.Max(0.28f, (BurstDuration - BurstChargeDuration) - 0.24f);
            for (var i = 0; i < CardsPerSinglePack; i++)
            {
                var slot = _slots[i];
                if (slot.Item == null) continue;
                var fc = _flyingCards[i];
                var delay = BurstChargeDuration + i * 0.055f;
                if (elapsed < delay) continue;

                var localT = Mathf.Clamp01((elapsed - delay) / flightDuration);
                if (!slot.LandedFromBurst)
                {
                    if (!fc.Launched)
                    {
                        fc.Launched = true;
                        fc.Root.gameObject.SetActive(true);
                        fc.Group.alpha = 1f;
                        fc.PrevPos1 = mouthStart;
                        fc.PrevPos2 = mouthStart;
                    }

                    // Smooth cubic ease-out with graceful parabolic height arc straight onto exact CardPivot center!
                    var eased = 1f - Mathf.Pow(1f - localT, 3f);
                    var targetCenter = slot.RestPos + new Vector2(0f, 36f);
                    var pos = Vector2.Lerp(mouthStart, targetCenter, eased);
                    pos.y += Mathf.Sin(localT * Mathf.PI) * 172f;

                    var curScale = Mathf.Lerp(0.34f, 1.0f, eased);
                    var curTilt = Mathf.Lerp((i - 2) * 24f, slot.RestTilt, eased);
                    fc.Root.anchoredPosition = pos;
                    fc.Root.localScale = Vector3.one * curScale;
                    fc.Root.localEulerAngles = new Vector3(0f, 0f, curTilt);
                    fc.Group.alpha = Mathf.Clamp01(localT * 6f);

                    // Position 2 trailing afterimage ghosts behind flight path for fluid speed feel.
                    var showGhosts = localT > 0.06f && localT < 0.90f;
                    fc.Ghost1Rect.gameObject.SetActive(showGhosts);
                    fc.Ghost2Rect.gameObject.SetActive(showGhosts);
                    if (showGhosts)
                    {
                        fc.Ghost1Rect.anchoredPosition = fc.PrevPos1;
                        fc.Ghost1Rect.sizeDelta = fc.Root.sizeDelta;
                        fc.Ghost1Rect.localScale = Vector3.one * (curScale * 0.95f);
                        fc.Ghost1Rect.localEulerAngles = new Vector3(0f, 0f, curTilt);

                        fc.Ghost2Rect.anchoredPosition = fc.PrevPos2;
                        fc.Ghost2Rect.sizeDelta = fc.Root.sizeDelta;
                        fc.Ghost2Rect.localScale = Vector3.one * (curScale * 0.90f);
                        fc.Ghost2Rect.localEulerAngles = new Vector3(0f, 0f, curTilt);
                    }
                    fc.PrevPos2 = fc.PrevPos1;
                    fc.PrevPos1 = pos;

                    if (localT >= 1f)
                    {
                        LandFlyingCardIntoSlot(i);
                    }
                }
                else
                {
                    UpdateSlotLandBounce(slot, dt);
                }
            }

            if (t >= 1f)
            {
                FinishBurstToReveal();
            }
        }

        private void LandFlyingCardIntoSlot(int index)
        {
            var slot = _slots[index];
            var fc = _flyingCards[index];
            slot.LandedFromBurst = true;
            slot.LandBounceElapsed = 0f;
            fc.Root.gameObject.SetActive(false);
            fc.Ghost1Rect.gameObject.SetActive(false);
            fc.Ghost2Rect.gameObject.SetActive(false);

            slot.Root.gameObject.SetActive(true);
            slot.Root.anchoredPosition = slot.RestPos;
            slot.Root.localEulerAngles = new Vector3(0f, 0f, slot.RestTilt);
            slot.CardPivot.localScale = new Vector3(1.08f, 1.08f, 1f);
            slot.BackFace.gameObject.SetActive(true);
            slot.FrontFace.gameObject.SetActive(false);
            slot.RarityText.gameObject.SetActive(false);
            slot.StatusText.gameObject.SetActive(false);

            // Crisp micro spark puff right where each card touches down!
            var landCol = slot.Item != null && slot.Item.Rarity >= CardRarity.Rare
                ? CardPackVisualCatalog.RarityColor(slot.Item.Rarity)
                : (_stagedSpec != null ? _stagedSpec.LightLeakColor : Color.white);
            SpawnRevealSparks(slot.RestPos + new Vector2(0f, 36f), landCol, 4, 150f, 260f, 0.34f);
        }

        private static void UpdateSlotLandBounce(RevealSlot slot, float dt)
        {
            if (slot.LandBounceElapsed >= 0.18f) return;
            slot.LandBounceElapsed += dt;
            var u = Mathf.Clamp01(slot.LandBounceElapsed / 0.18f);
            var s = 1f + 0.08f * (1f - u) * Mathf.Cos(u * Mathf.PI * 1.5f);
            slot.CardPivot.localScale = new Vector3(s, s, 1f);
        }

        private void FinishBurstToReveal()
        {
            Phase = CardPackAltarPhase.Revealing;
            _phaseElapsed = 0f;
            _packStage.gameObject.SetActive(false);
            if (_altarFloorGlow != null) _altarFloorGlow.gameObject.SetActive(false);
            _packVisualRoot.anchoredPosition = new Vector2(0f, PackCenterY);
            _packVisualRoot.localScale = Vector3.one;
            SetPackBodyAlpha(1f);

            for (var i = 0; i < CardsPerSinglePack; i++)
            {
                var fc = _flyingCards[i];
                fc.Root.gameObject.SetActive(false);
                fc.Ghost1Rect.gameObject.SetActive(false);
                fc.Ghost2Rect.gameObject.SetActive(false);

                var slot = _slots[i];
                if (slot.Item == null) continue;
                slot.LandedFromBurst = true;
                slot.LandBounceElapsed = 0.2f;
                slot.Root.gameObject.SetActive(true);
                slot.Root.anchoredPosition = slot.RestPos;
                slot.Root.localEulerAngles = new Vector3(0f, 0f, slot.RestTilt);
                slot.CardPivot.localScale = Vector3.one;
                slot.BackFace.gameObject.SetActive(true);
                slot.FrontFace.gameObject.SetActive(false);
                slot.RarityText.gameObject.SetActive(false);
                slot.StatusText.gameObject.SetActive(false);
            }
        }

        private void UpdateBurstDecay(float dt)
        {
            if (_burstFlash != null && _burstFlash.color.a > 0.005f)
            {
                var c = _burstFlash.color;
                c.a = Mathf.MoveTowards(c.a, 0f, dt * 2.4f);
                _burstFlash.color = c;
            }
            if (_burstRingInner != null && _burstRingInner.gameObject.activeSelf)
            {
                _burstRingInner.rectTransform.localScale += Vector3.one * (dt * 4.4f);
                var c = _burstRingInner.color;
                c.a = Mathf.MoveTowards(c.a, 0f, dt * 2.3f);
                _burstRingInner.color = c;
                if (c.a <= 0.01f) _burstRingInner.gameObject.SetActive(false);
            }
            if (_burstRingOuter != null && _burstRingOuter.gameObject.activeSelf)
            {
                _burstRingOuter.rectTransform.localScale += Vector3.one * (dt * 3.1f);
                var c = _burstRingOuter.color;
                c.a = Mathf.MoveTowards(c.a, 0f, dt * 1.65f);
                _burstRingOuter.color = c;
                if (c.a <= 0.01f) _burstRingOuter.gameObject.SetActive(false);
            }
            for (var i = 0; i < _burstRays.Length; i++)
            {
                var ray = _burstRays[i];
                if (!ray.gameObject.activeSelf) continue;
                ray.rectTransform.localEulerAngles += new Vector3(0f, 0f, dt * 34f);
                var c = ray.color;
                c.a = Mathf.MoveTowards(c.a, 0f, dt * 1.15f);
                ray.color = c;
                if (c.a <= 0.01f) ray.gameObject.SetActive(false);
            }
            for (var i = 0; i < BurstSparkCount; i++)
            {
                var sp = _burstSparks[i];
                if (!sp.Rect.gameObject.activeSelf) continue;
                sp.Age += dt;
                sp.Velocity *= Mathf.Pow(0.22f, dt);
                sp.Rect.anchoredPosition += sp.Velocity * dt;
                sp.Rect.localEulerAngles += new Vector3(0f, 0f, dt * (110f + sp.Seed * 120f));
                var alpha = Mathf.Clamp01(1f - sp.Age / Mathf.Max(0.01f, sp.Lifetime));
                sp.Image.color = WithAlpha(sp.Image.color, alpha);
                if (alpha <= 0.01f) sp.Rect.gameObject.SetActive(false);
            }
        }

        private void HandleCardHover(int slotIndex, bool hovered)
        {
            if (slotIndex < 0 || slotIndex >= CardsPerSinglePack) return;
            _slots[slotIndex].IsHovered = hovered;
        }

        private void BeginSlotFlip(RevealSlot slot)
        {
            slot.FlipRequested = true;
            slot.FlipElapsed = 0f;
            slot.AutoFlipDelay = -1f;
            slot.ChargeDuration = slot.Item.Rarity == CardRarity.Legendary ? 0.26f :
                                  slot.Item.Rarity == CardRarity.Unique ? 0.13f : 0f;
            slot.HitStopDuration = slot.Item.Rarity == CardRarity.Legendary ? 0.055f : 0f;
            slot.FlipDuration = slot.Item.Rarity == CardRarity.Legendary ? 0.36f :
                                slot.Item.Rarity == CardRarity.Unique ? 0.30f :
                                slot.Item.Rarity == CardRarity.Rare ? 0.26f : 0.22f;
            if (slot.Item.Rarity == CardRarity.Legendary)
            {
                _legendarySpotlightTarget = 1f;
                _legendarySpotlightPos = slot.RestPos + new Vector2(0f, 36f);
            }
            _sound?.PlayFlip(slot.Item.Rarity);
        }

        private void UpdateRevealSlots(float dt)
        {
            var anyLegendaryFlipping = false;
            for (var i = 0; i < CardsPerSinglePack; i++)
            {
                var slot = _slots[i];
                if (slot.Item == null || !slot.Root.gameObject.activeSelf) continue;

                if (!slot.FlipRequested && slot.AutoFlipDelay >= 0f)
                {
                    slot.AutoFlipDelay -= dt;
                    if (slot.AutoFlipDelay <= 0f) BeginSlotFlip(slot);
                }

                if (!slot.FlipRequested)
                {
                    // Face-down breathing float + interactive hover tilt & anticipation glow
                    var breath = Mathf.Sin(_ambientTime * 2.8f + i * 0.9f);
                    var hoverLift = slot.IsHovered ? 16f : 0f;
                    var targetPos = slot.RestPos + new Vector2(0f, breath * 4.5f + hoverLift);
                    slot.Root.anchoredPosition = Vector2.Lerp(slot.Root.anchoredPosition, targetPos, dt * 14f);
                    var targetScale = slot.IsHovered ? 1.08f : 1f;
                    slot.CardPivot.localScale = Vector3.Lerp(slot.CardPivot.localScale, Vector3.one * targetScale, dt * 14f);
                    var targetTilt = slot.IsHovered ? slot.RestTilt * 0.35f : slot.RestTilt;
                    slot.Root.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(slot.Root.localEulerAngles.z, targetTilt, dt * 12f));

                    if (slot.BackSheen != null)
                        slot.BackSheen.color = WithAlpha(Color.white, slot.IsHovered ? 0.24f + 0.08f * Mathf.Sin(_ambientTime * 7f) : 0f);

                    var auraAlpha = ResolveFaceDownAuraAlpha(slot.Item.Rarity, slot.IsHovered, breath);
                    SetSlotAuraAlpha(slot, auraAlpha);
                    continue;
                }

                if (slot.BackSheen != null && slot.BackSheen.color.a > 0.005f)
                    slot.BackSheen.color = Color.clear;

                if (!slot.FlipComplete)
                {
                    if (slot.Item.Rarity == CardRarity.Legendary)
                    {
                        anyLegendaryFlipping = true;
                        _legendarySpotlightPos = slot.RestPos + new Vector2(0f, 36f);
                    }
                    slot.FlipElapsed += dt;

                    // Pre-flip charge shudder (Unique & Legendary)
                    if (slot.FlipElapsed < slot.ChargeDuration)
                    {
                        var p = slot.FlipElapsed / Mathf.Max(0.01f, slot.ChargeDuration);
                        var vib = (slot.Item.Rarity == CardRarity.Legendary ? 7f : 4f) * p;
                        slot.Root.anchoredPosition = slot.RestPos + new Vector2(Mathf.Sin(_ambientTime * 98f) * vib, p * 20f);
                        slot.CardPivot.localScale = Vector3.one * (1f + 0.12f * p);
                        SetSlotAuraAlpha(slot, 0.72f + 0.28f * p);
                        continue;
                    }

                    // Brief dramatic hit-stop freeze right before Legendary snaps open!
                    var postCharge = slot.FlipElapsed - slot.ChargeDuration;
                    if (postCharge < slot.HitStopDuration)
                    {
                        slot.Root.anchoredPosition = slot.RestPos + new Vector2(0f, 22f);
                        slot.CardPivot.localScale = Vector3.one * 1.13f;
                        SetSlotAuraAlpha(slot, 1f);
                        continue;
                    }

                    var flipT = Mathf.Clamp01((postCharge - slot.HitStopDuration) / Mathf.Max(0.01f, slot.FlipDuration));
                    var liftY = Mathf.Sin(flipT * Mathf.PI) * 30f;
                    slot.Root.anchoredPosition = slot.RestPos + new Vector2(0f, liftY);
                    slot.Root.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(slot.Root.localEulerAngles.z, slot.RestTilt, dt * 14f));

                    // Bright 90-degree vertical spine flash right as card crosses edge-on!
                    if (slot.EdgeFlash != null)
                    {
                        var edgeProximity = Mathf.Exp(-Mathf.Pow((flipT - 0.5f) / 0.085f, 2f));
                        slot.EdgeFlash.gameObject.SetActive(edgeProximity > 0.03f);
                        var flashCol = slot.Item.Rarity >= CardRarity.Rare
                            ? Color.Lerp(CardPackVisualCatalog.RarityColor(slot.Item.Rarity), Color.white, 0.65f)
                            : Color.white;
                        slot.EdgeFlash.color = WithAlpha(flashCol, edgeProximity * 0.96f);
                    }

                    if (flipT < 0.5f)
                    {
                        var sx = Mathf.Cos(flipT * Mathf.PI);
                        var sy = 1f + 0.09f * Mathf.Sin(flipT * Mathf.PI);
                        slot.CardPivot.localScale = new Vector3(Mathf.Max(0.025f, sx), sy, 1f);
                    }
                    else
                    {
                        if (!slot.FaceRevealed) OnSlotFaceRevealed(slot);
                        var openT = (flipT - 0.5f) * 2f;
                        var sx = Mathf.Sin(openT * Mathf.PI * 0.5f);
                        // Elastic landing overshoot pop (peaks ~1.13x then settles cleanly to 1.0x)
                        var pop = 1f + 0.13f * Mathf.Sin(openT * Mathf.PI) * (1f - 0.35f * openT);
                        slot.CardPivot.localScale = new Vector3(Mathf.Max(0.025f, sx) * pop, pop, 1f);
                    }

                    if (flipT >= 1f)
                    {
                        FinishSlotFlip(slot);
                    }
                }
                else
                {
                    if (slot.EdgeFlash != null && slot.EdgeFlash.gameObject.activeSelf)
                        slot.EdgeFlash.gameObject.SetActive(false);

                    // Post-flip continuous shimmer & rich rarity halo
                    var pulse = 0.74f + 0.26f * Mathf.Sin(_ambientTime * 3.8f + i * 0.7f);
                    var postAura = slot.Item.Rarity >= CardRarity.Rare ? pulse : (slot.Item.Rarity == CardRarity.Uncommon ? 0.45f : 0.16f);
                    SetSlotAuraAlpha(slot, postAura);
                    AnimateSlotFoilSweep(slot, i);
                }

                // Fade upper/lower sharp light pillars & dual expanding shockwave rings smoothly
                FadePillar(slot.LightPillarUp, dt);
                FadePillar(slot.LightPillarDown, dt);
                FadeShockRing(slot.ShockRing, dt, 3.0f, 1.9f);
                FadeShockRing(slot.ShockRing2, dt, 2.2f, 1.45f);
            }

            if (!anyLegendaryFlipping)
                _legendarySpotlightTarget = 0f;
        }

        private static void FadePillar(Image pillar, float dt)
        {
            if (pillar == null || !pillar.gameObject.activeSelf) return;
            var c = pillar.color;
            c.a = Mathf.MoveTowards(c.a, 0f, dt * 1.15f);
            pillar.color = c;
            if (c.a <= 0.01f) pillar.gameObject.SetActive(false);
        }

        private static void FadeShockRing(Image ring, float dt, float expandSpeed, float fadeSpeed)
        {
            if (ring == null || !ring.gameObject.activeSelf) return;
            ring.rectTransform.localScale += Vector3.one * (dt * expandSpeed);
            var c = ring.color;
            c.a = Mathf.MoveTowards(c.a, 0f, dt * fadeSpeed);
            ring.color = c;
            if (c.a <= 0.01f) ring.gameObject.SetActive(false);
        }

        private void OnSlotFaceRevealed(RevealSlot slot)
        {
            slot.FaceRevealed = true;
            slot.BackFace.gameObject.SetActive(false);
            slot.FrontFace.gameObject.SetActive(true);
            slot.NewAge = 0f;
            slot.RarityText.gameObject.SetActive(true);
            slot.StatusText.gameObject.SetActive(true);

            var rColor = CardPackVisualCatalog.RarityColor(slot.Item.Rarity);
            var center = slot.RestPos + new Vector2(0f, 36f);

            // Sharp vertical dual light pillar (Rare / Unique / Legendary)
            if (slot.Item.Rarity >= CardRarity.Rare)
            {
                var pAlpha = slot.Item.Rarity == CardRarity.Legendary ? 0.96f :
                             slot.Item.Rarity == CardRarity.Unique ? 0.85f : 0.68f;
                var pCol = WithAlpha(Color.Lerp(rColor, Color.white, 0.25f), pAlpha);
                if (slot.LightPillarUp != null) { slot.LightPillarUp.gameObject.SetActive(true); slot.LightPillarUp.color = pCol; }
                if (slot.LightPillarDown != null) { slot.LightPillarDown.gameObject.SetActive(true); slot.LightPillarDown.color = pCol; }
            }

            // Dual expanding shockwave rings (Unique / Legendary)
            if (slot.Item.Rarity >= CardRarity.Unique)
            {
                if (slot.ShockRing != null)
                {
                    slot.ShockRing.gameObject.SetActive(true);
                    slot.ShockRing.rectTransform.localScale = Vector3.one * 0.42f;
                    slot.ShockRing.color = WithAlpha(Color.white, 0.96f);
                }
                if (slot.ShockRing2 != null)
                {
                    slot.ShockRing2.gameObject.SetActive(true);
                    slot.ShockRing2.rectTransform.localScale = Vector3.one * 0.26f;
                    slot.ShockRing2.color = WithAlpha(rColor, 0.94f);
                }
            }

            // Escalating radial diamond star sparks per rarity tier
            if (slot.Item.Rarity == CardRarity.Legendary)
            {
                _shakeIntensity = Mathf.Max(_shakeIntensity, 12f);
                _burstFlash.color = WithAlpha(new Color(1f, 0.95f, 0.66f, 1f), 0.50f);
                SpawnRevealSparks(center, new Color(1f, 0.88f, 0.30f, 1f), 22, 210f, 440f, 0.72f);
            }
            else if (slot.Item.Rarity == CardRarity.Unique)
            {
                _shakeIntensity = Mathf.Max(_shakeIntensity, 6.5f);
                SpawnRevealSparks(center, rColor, 16, 180f, 360f, 0.58f);
            }
            else if (slot.Item.Rarity == CardRarity.Rare)
            {
                SpawnRevealSparks(center, rColor, 10, 150f, 290f, 0.48f);
            }
            else
            {
                SpawnRevealSparks(center, Color.Lerp(rColor, Color.white, 0.55f), 5, 110f, 200f, 0.36f);
            }

            // Extra upward golden coin-star fountain when a maxed card converts to surplus gold!
            if (slot.Item.ConvertedToGold && slot.Item.ConversionGold > 0)
            {
                SpawnUpwardGoldSparks(center, 8);
                _sound?.PlaySurplusGold();
                SurplusGoldRevealed?.Invoke(slot.Item.ConversionGold);
                GoldOrigin?.Invoke(slot.StatusText.rectTransform);
            }
        }

        private void FinishSlotFlip(RevealSlot slot)
        {
            if (!slot.FaceRevealed) OnSlotFaceRevealed(slot);
            slot.FlipComplete = true;
            slot.CardPivot.localScale = Vector3.one;
            slot.Root.anchoredPosition = slot.RestPos;
            slot.Root.localEulerAngles = new Vector3(0f, 0f, slot.RestTilt);
            if (slot.EdgeFlash != null) slot.EdgeFlash.gameObject.SetActive(false);
            CheckAllCardsRevealed();
        }

        private void SpawnRevealSparks(Vector2 origin, Color color, int count, float minSpeed, float maxSpeed, float life)
        {
            if (_revealSparks == null) return;
            for (var i = 0; i < count; i++)
            {
                var sp = _revealSparks[_revealSparkCursor];
                _revealSparkCursor = (_revealSparkCursor + 1) % RevealSparkPoolCount;
                if (sp == null || sp.Rect == null) continue;
                var angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + sp.Seed * 0.7f;
                var speed = Mathf.Lerp(minSpeed, maxSpeed, sp.Seed);
                sp.Age = 0f;
                sp.Lifetime = life * (0.75f + sp.Seed * 0.50f);
                sp.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
                sp.Rect.anchoredPosition = origin;
                sp.Rect.localEulerAngles = new Vector3(0f, 0f, sp.Seed * 90f);
                sp.Rect.sizeDelta = Vector2.one * Mathf.Lerp(14f, 26f, sp.Seed);
                sp.Image.color = WithAlpha(Color.Lerp(color, Color.white, sp.Seed * 0.48f), 1f);
                sp.Rect.gameObject.SetActive(true);
            }
        }

        private void SpawnUpwardGoldSparks(Vector2 origin, int count)
        {
            if (_revealSparks == null) return;
            var gold = new Color(1f, 0.88f, 0.28f, 1f);
            for (var i = 0; i < count; i++)
            {
                var sp = _revealSparks[_revealSparkCursor];
                _revealSparkCursor = (_revealSparkCursor + 1) % RevealSparkPoolCount;
                if (sp == null || sp.Rect == null) continue;
                var spreadX = ((i / (float)Mathf.Max(1, count - 1)) - 0.5f) * 160f;
                sp.Age = 0f;
                sp.Lifetime = 0.55f + sp.Seed * 0.30f;
                sp.Velocity = new Vector2(spreadX, 200f + sp.Seed * 190f);
                sp.Rect.anchoredPosition = origin + new Vector2(spreadX * 0.18f, -18f);
                sp.Rect.localEulerAngles = new Vector3(0f, 0f, sp.Seed * 60f);
                sp.Rect.sizeDelta = Vector2.one * Mathf.Lerp(16f, 26f, sp.Seed);
                sp.Image.color = WithAlpha(Color.Lerp(gold, Color.white, 0.30f), 1f);
                sp.Rect.gameObject.SetActive(true);
            }
        }

        private void UpdateRevealSparks(float dt)
        {
            for (var i = 0; i < RevealSparkPoolCount; i++)
            {
                var sp = _revealSparks[i];
                if (sp == null || sp.Rect == null || !sp.Rect.gameObject.activeSelf) continue;
                sp.Age += dt;
                sp.Velocity *= Mathf.Pow(0.26f, dt);
                sp.Rect.anchoredPosition += sp.Velocity * dt;
                sp.Rect.localEulerAngles += new Vector3(0f, 0f, dt * (100f + sp.Seed * 130f));
                var norm = Mathf.Clamp01(sp.Age / Mathf.Max(0.01f, sp.Lifetime));
                var alpha = Mathf.Clamp01(1f - norm * norm);
                sp.Image.color = WithAlpha(sp.Image.color, alpha);
                if (norm >= 1f) sp.Rect.gameObject.SetActive(false);
            }
        }

        private void UpdateLegendaryEmbers(float dt)
        {
            // Find revealed Legendary slots and emit subtle rising golden embers behind them!
            var legCount = 0;
            for (var s = 0; s < CardsPerSinglePack; s++)
                if (_slots[s].Item != null && _slots[s].FaceRevealed && _slots[s].Item.Rarity == CardRarity.Legendary)
                    legCount++;

            if (legCount == 0)
            {
                for (var i = 0; i < LegendaryEmberCount; i++)
                    if (_legendaryEmbers[i]?.Rect != null && _legendaryEmbers[i].Rect.gameObject.activeSelf)
                        _legendaryEmbers[i].Rect.gameObject.SetActive(false);
                return;
            }

            var emberCol = new Color(1f, 0.88f, 0.36f, 1f);
            for (var i = 0; i < LegendaryEmberCount; i++)
            {
                var e = _legendaryEmbers[i];
                if (e == null || e.Rect == null) continue;
                e.Age += dt;
                if (!e.Rect.gameObject.activeSelf || e.Age >= e.Lifetime)
                {
                    // Pick one of the revealed Legendary slots round-robin
                    var pick = i % legCount;
                    var seen = 0;
                    RevealSlot target = null;
                    for (var s = 0; s < CardsPerSinglePack; s++)
                    {
                        if (_slots[s].Item == null || !_slots[s].FaceRevealed || _slots[s].Item.Rarity != CardRarity.Legendary) continue;
                        if (seen == pick) { target = _slots[s]; break; }
                        seen++;
                    }
                    if (target == null) continue;
                    e.Age = 0f;
                    e.Lifetime = 0.85f + e.Seed * 0.75f;
                    var spanW = target.CardPivot != null ? target.CardPivot.sizeDelta.x * 0.55f : 90f;
                    var offsetX = (e.Seed - 0.5f) * 2f * spanW;
                    e.Rect.anchoredPosition = target.RestPos + new Vector2(offsetX, -40f + e.Seed * 50f);
                    e.Velocity = new Vector2((e.Seed - 0.5f) * 28f, 65f + e.Seed * 75f);
                    e.Rect.gameObject.SetActive(true);
                }
                e.Rect.anchoredPosition += e.Velocity * dt;
                e.Rect.localEulerAngles += new Vector3(0f, 0f, dt * 65f);
                var norm = Mathf.Clamp01(e.Age / Mathf.Max(0.01f, e.Lifetime));
                var alpha = Mathf.Sin(norm * Mathf.PI) * 0.90f;
                e.Image.color = WithAlpha(Color.Lerp(emberCol, Color.white, 0.35f), alpha);
                var sz = Mathf.Lerp(14f, 6f, norm);
                e.Rect.sizeDelta = new Vector2(sz, sz);
            }
        }

        private void UpdateLegendarySpotlight(float dt)
        {
            if (_legendarySpotlight != null)
            {
                var cur = _legendarySpotlight.color.a;
                var target = _legendarySpotlightTarget * 0.28f;
                var next = Mathf.MoveTowards(cur, target, dt * (target > cur ? 2.4f : 0.95f));
                _legendarySpotlight.color = new Color(0.10f, 0.06f, 0.04f, next);
                _legendarySpotlight.gameObject.SetActive(next > 0.005f);
            }
            if (_legendaryFocusGlow != null)
            {
                var cur = _legendaryFocusGlow.color.a;
                var target = _legendarySpotlightTarget * 0.78f;
                var next = Mathf.MoveTowards(cur, target, dt * (target > cur ? 3.2f : 1.15f));
                _legendaryFocusGlow.rectTransform.anchoredPosition = _legendarySpotlightPos;
                _legendaryFocusGlow.color = new Color(1f, 0.88f, 0.42f, next);
                _legendaryFocusGlow.gameObject.SetActive(next > 0.005f);
            }
        }

        private void ResetSlotVisualEffects(RevealSlot slot)
        {
            if (slot == null) return;
            if (slot.OuterAuraFrame != null) slot.OuterAuraFrame.gameObject.SetActive(false);
            if (slot.InnerRimFrame != null) slot.InnerRimFrame.gameObject.SetActive(false);
            if (slot.EdgeFlash != null) slot.EdgeFlash.gameObject.SetActive(false);
            if (slot.FoilMask != null) slot.FoilMask.gameObject.SetActive(false);
            if (slot.LightPillarUp != null) slot.LightPillarUp.gameObject.SetActive(false);
            if (slot.LightPillarDown != null) slot.LightPillarDown.gameObject.SetActive(false);
            if (slot.ShockRing != null) slot.ShockRing.gameObject.SetActive(false);
            if (slot.ShockRing2 != null) slot.ShockRing2.gameObject.SetActive(false);
            if (slot.BackSheen != null) slot.BackSheen.color = Color.clear;
        }

        private void ResetRevealParticles()
        {
            _legendarySpotlightTarget = 0f;
            if (_legendarySpotlight != null) { _legendarySpotlight.color = Color.clear; _legendarySpotlight.gameObject.SetActive(false); }
            if (_legendaryFocusGlow != null) { _legendaryFocusGlow.color = Color.clear; _legendaryFocusGlow.gameObject.SetActive(false); }
            if (_burstRingInner != null) _burstRingInner.gameObject.SetActive(false);
            if (_burstRingOuter != null) _burstRingOuter.gameObject.SetActive(false);
            for (var i = 0; i < RevealSparkPoolCount; i++)
                if (_revealSparks[i]?.Rect != null) _revealSparks[i].Rect.gameObject.SetActive(false);
            for (var i = 0; i < LegendaryEmberCount; i++)
                if (_legendaryEmbers[i]?.Rect != null) _legendaryEmbers[i].Rect.gameObject.SetActive(false);
        }

        private void CheckAllCardsRevealed()
        {
            if (_allRevealedFired || !IsAllFlipped) return;
            _allRevealedFired = true;
            AllCardsRevealed?.Invoke();
        }

        private static float ResolveFaceDownAuraAlpha(CardRarity rarity, bool hovered, float breath)
        {
            if (hovered) return rarity >= CardRarity.Rare ? 0.98f : 0.65f;
            return rarity switch
            {
                CardRarity.Legendary => 0.68f + 0.30f * (0.5f + 0.5f * breath),
                CardRarity.Unique => 0.50f + 0.30f * (0.5f + 0.5f * breath),
                CardRarity.Rare => 0.30f + 0.22f * (0.5f + 0.5f * breath),
                _ => 0.10f + 0.06f * (0.5f + 0.5f * breath),
            };
        }

        private void SetSlotAuraAlpha(RevealSlot slot, float alpha)
        {
            if (slot.Item == null) return;
            var color = CardPackVisualCatalog.RarityColor(slot.Item.Rarity);
            var isDoubleGlow = slot.Item.Rarity == CardRarity.Unique || slot.Item.Rarity == CardRarity.Legendary;
            if (slot.OuterAuraFrame != null)
            {
                slot.OuterAuraFrame.gameObject.SetActive(alpha > 0.01f);
                slot.OuterAuraFrame.color = WithAlpha(color, alpha);
            }
            if (slot.InnerRimFrame != null)
            {
                slot.InnerRimFrame.gameObject.SetActive(isDoubleGlow && alpha > 0.01f);
                var coreColor = slot.Item.Rarity == CardRarity.Legendary
                    ? new Color(1f, 0.95f, 0.62f, 1f)
                    : new Color(1f, 0.42f, 0.34f, 1f);
                slot.InnerRimFrame.color = WithAlpha(coreColor, alpha);
            }
        }

        private void AnimateSlotFoilSweep(RevealSlot slot, int index)
        {
            var hasSweep = slot.Item != null && (slot.Item.Rarity == CardRarity.Unique || slot.Item.Rarity == CardRarity.Legendary);
            if (slot.FoilMask != null) slot.FoilMask.gameObject.SetActive(hasSweep);
            if (!hasSweep || slot.FoilSweep == null) return;
            var period = slot.Item.Rarity == CardRarity.Legendary ? 2.4f : 3.0f;
            var phase = ((_ambientTime + index * 0.45f) % period) / period;
            var sweepX = Mathf.Lerp(-240f, 240f, phase);
            slot.FoilSweep.rectTransform.anchoredPosition = new Vector2(sweepX, 0f);
            var color = slot.Item.Rarity == CardRarity.Legendary
                ? new Color(1f, 0.94f, 0.56f, 0.42f)
                : new Color(1f, 0.48f, 0.42f, 0.34f);
            slot.FoilSweep.color = color;
        }

        private void ConfigureSlotForItem(RevealSlot slot, CardPackOpenedDisplayItem item)
        {
            CardLocalizedFaceOverlay.Apply(slot.Artwork, item.CardId, item.Artwork);
            var hasArt = slot.Artwork.sprite != null;
            slot.Artwork.gameObject.SetActive(hasArt);
            var frontBg = slot.FrontFace != null ? slot.FrontFace.GetComponent<Image>() : null;
            if (frontBg != null)
                frontBg.color = hasArt
                    ? new Color(0.14f, 0.18f, 0.28f, 0.01f)
                    : new Color(0.16f, 0.21f, 0.34f, 0.96f);
            var displayName = After333Localization.ResolveUiCardName(item.CardId, item.CardName);
            slot.FallbackText.gameObject.SetActive(!hasArt);
            slot.FallbackText.text = displayName;

            slot.Coin.gameObject.SetActive(item.ConvertedToGold && item.ConversionGold > 0);
            slot.Ribbon.gameObject.SetActive(item.IsNew && !item.ConvertedToGold);
            slot.Ribbon.rectTransform.localScale = Vector3.one;
            slot.Spark.color = Color.clear;
            slot.RarityText.text = After333Localization.IsEnglish
                ? After333Localization.GetLocalizedRarity(item.Rarity)
                : CardPackVisualCatalog.RarityKorean(item.Rarity);
            slot.RarityText.color = CardPackVisualCatalog.RarityColor(item.Rarity);

            ApplySlotStatusDisplay(slot, item);
        }

        public static string FormatSlotStatusText(CardPackOpenedDisplayItem item, out Color color)
        {
            if (item == null)
            {
                color = Color.white;
                return string.Empty;
            }

            if (item.ConvertedToGold && item.ConversionGold > 0)
            {
                color = new Color(1f, 0.85f, 0.28f, 1f);
                return After333Localization.Tf("pack.slot_surplus", item.ConversionGold);
            }

            if (item.IsNew)
            {
                color = new Color(1f, 0.90f, 0.36f, 1f);
                return string.Empty;
            }

            var copiesAfter = item.CopyCountBefore + 1;
            if (item.IsUpgradeable &&
                EconomyConfigState.TryGetNextUpgradeCost(item.UpgradeLevelBefore, out var upgradeCost) &&
                upgradeCost.RequiredCopyCount > 0)
            {
                color = copiesAfter >= upgradeCost.RequiredCopyCount
                    ? new Color(0.56f, 0.96f, 0.58f, 1f)
                    : new Color(0.80f, 0.92f, 1f, 1f);
                return $"{copiesAfter}/{upgradeCost.RequiredCopyCount}";
            }

            color = new Color(0.80f, 0.92f, 1f, 1f);
            return After333Localization.Tf("pack.slot_owned", copiesAfter);
        }

        private static void ApplySlotStatusDisplay(RevealSlot slot, CardPackOpenedDisplayItem item)
        {
            if (slot?.StatusText == null) return;
            slot.StatusText.text = FormatSlotStatusText(item, out var color);
            slot.StatusText.color = color;
        }

        private void RebuildBatchGrid(IReadOnlyList<CardPackOpenedDisplayItem> items)
        {
            for (var i = 0; i < _batchRowObjects.Count; i++)
            {
                if (_batchRowObjects[i] == null) continue;
                _batchRowObjects[i].SetActive(false);
                if (UnityEngine.Application.isPlaying) Destroy(_batchRowObjects[i]);
                else DestroyImmediate(_batchRowObjects[i]);
            }
            _batchRowObjects.Clear();
            _batchNameBindings.Clear();

            if (items == null || items.Count == 0) return;

            // Group by CardId while preserving highest rarity first, NEW! status, and gold conversion totals.
            var grouped = new Dictionary<string, (CardPackOpenedDisplayItem Sample, int Count, bool AnyNew, long ConvGold)>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null) continue;
                if (grouped.TryGetValue(item.CardId, out var cur))
                    grouped[item.CardId] = (cur.Sample, cur.Count + 1, cur.AnyNew || item.IsNew, cur.ConvGold + item.ConversionGold);
                else
                    grouped[item.CardId] = (item, 1, item.IsNew, item.ConversionGold);
            }

            var ordered = new List<(CardPackOpenedDisplayItem Sample, int Count, bool AnyNew, long ConvGold)>(grouped.Values);
            ordered.Sort((a, b) =>
            {
                var r = b.Sample.Rarity.CompareTo(a.Sample.Rarity);
                if (r != 0) return r;
                var nameA = After333Localization.ResolveUiCardName(a.Sample.CardId, a.Sample.CardName);
                var nameB = After333Localization.ResolveUiCardName(b.Sample.CardId, b.Sample.CardName);
                return string.Compare(nameA, nameB, StringComparison.Ordinal);
            });

            foreach (var entry in ordered)
            {
                var cell = new GameObject("BatchCard_" + entry.Sample.CardId, typeof(RectTransform), typeof(Image));
                var rt = cell.GetComponent<RectTransform>();
                rt.SetParent(_batchGridContent, false);
                var bg = cell.GetComponent<Image>();
                var rCol = CardPackVisualCatalog.RarityColor(entry.Sample.Rarity);
                CardPackRoundedUiSprites.ApplyRoundedFill(bg,
                    Color.Lerp(new Color(0.227f, 0.165f, 0.122f, 0.96f), rCol, entry.Sample.Rarity >= CardRarity.Rare ? 0.24f : 0.10f));
                CardPackRoundedUiSprites.EnsureRoundedBorder(rt, "CardBorder",
                    Color.Lerp(rCol, new Color(0.95f, 0.88f, 0.72f, 1f), 0.25f));

                // Rounded top rarity accent pill bar
                var accent = CreateImage("RarityBar", rt, new Vector2(0.14f, 0.93f), new Vector2(0.86f, 0.975f), rCol);
                CardPackRoundedUiSprites.ApplyRoundedFill(accent, rCol, pill: true);
                accent.raycastTarget = false;

                var artRt = CreateRect("Artwork", rt, new Vector2(0.08f, 0.29f), new Vector2(0.92f, 0.875f));
                var artImg = artRt.gameObject.AddComponent<Image>();
                artImg.preserveAspect = true;
                artImg.raycastTarget = false;
                CardLocalizedFaceOverlay.Apply(artImg, entry.Sample.CardId, entry.Sample.Artwork);
                artImg.gameObject.SetActive(artImg.sprite != null);

                var localizedName = After333Localization.ResolveUiCardName(entry.Sample.CardId, entry.Sample.CardName);
                var nameTxt = CreateText("Name", rt, localizedName, 17, TextAnchor.MiddleCenter,
                    new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.29f), Color.white);
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 12;
                nameTxt.resizeTextMaxSize = 18;
                _batchNameBindings.Add((nameTxt, entry.Sample));

                BuildBatchFooter(rt, entry.Sample, entry.AnyNew, entry.Count, entry.ConvGold);

                _batchRowObjects.Add(cell);
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshLocalizedCardLabels();
        }

        private void RefreshLocalizedCardLabels()
        {
            if (_owned != null) SetOwnedCount(_ownedCount);
            if (_emptyText != null && Phase == CardPackAltarPhase.Empty)
                _emptyText.text = After333Localization.Relocalize(_emptyText.text, "pack.");
            if (Phase == CardPackAltarPhase.BatchSummary) RefreshSummary();
            if (_stagedSpec != null)
            {
                if (_packTitleText != null) _packTitleText.text = _stagedSpec.DisplayName;
                if (_packSubtitleText != null) _packSubtitleText.text = _stagedSpec.AltarSubtitle;
            }
            if (_tearHintText != null)
            {
                _tearHintText.text = Phase == CardPackAltarPhase.Committing
                    ? After333Localization.T("pack.opening_status")
                    : After333Localization.T("pack.tear_hint");
            }
            if (_emptyShopButton != null)
            {
                var shopLabel = _emptyShopButton.GetComponentInChildren<Text>(true);
                if (shopLabel != null) shopLabel.text = After333Localization.T("pack.go_to_shop");
            }

            for (var i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (slot == null || slot.Item == null) continue;
                var displayName = After333Localization.ResolveUiCardName(slot.Item.CardId, slot.Item.CardName);
                if (slot.FallbackText != null) slot.FallbackText.text = displayName;
                if (slot.RarityText != null)
                {
                    slot.RarityText.text = After333Localization.IsEnglish
                        ? After333Localization.GetLocalizedRarity(slot.Item.Rarity)
                        : CardPackVisualCatalog.RarityKorean(slot.Item.Rarity);
                }
                if (slot.StatusText != null)
                {
                    ApplySlotStatusDisplay(slot, slot.Item);
                }
            }

            for (var i = 0; i < _batchNameBindings.Count; i++)
            {
                var binding = _batchNameBindings[i];
                if (binding.NameText == null || binding.Item == null) continue;
                binding.NameText.text = After333Localization.ResolveUiCardName(binding.Item.CardId, binding.Item.CardName);
            }
        }

        private void UpdateAltarAmbient(float dt)
        {
            var speedMul = Phase == CardPackAltarPhase.Tearing ? (1f + _tearProgress * 2.5f)
                         : Phase == CardPackAltarPhase.Committing ? 3.5f : 1f;
            if (_altarRingOuter != null)
                _altarRingOuter.rectTransform.localEulerAngles += new Vector3(0f, 0f, dt * 10f * speedMul);
            if (_altarRingInner != null)
                _altarRingInner.rectTransform.localEulerAngles -= new Vector3(0f, 0f, dt * 16f * speedMul);

            // Fade out the dual spinning altar rings and central spotlight smoothly once the pack opens
            // so card rarity auras read cleanly, and fade them back in once confirmed back to Staged/Empty.
            var hideRings = Phase == CardPackAltarPhase.Empty || Phase == CardPackAltarPhase.Bursting
                         || Phase == CardPackAltarPhase.Revealing
                         || Phase == CardPackAltarPhase.BatchSummary;
            var targetVis = hideRings ? 0f : 1f;
            var fadeSpeed = hideRings ? AltarRingsFadeOutSpeed : AltarRingsFadeInSpeed;
            _altarRingsVisibility = Mathf.MoveTowards(_altarRingsVisibility, targetVis, dt * fadeSpeed);
            ApplyAltarRingsVisibility();

            // Fade _stageBackdropGlow smoothly to 0 after Beat 1 charge completes, and fade back in with the rings.
            var fadeBackdropOut = (Phase == CardPackAltarPhase.Bursting && _phaseElapsed >= BurstChargeDuration)
                               || Phase == CardPackAltarPhase.Revealing
                               || Phase == CardPackAltarPhase.BatchSummary;
            if (_stageBackdropGlow != null && fadeBackdropOut)
            {
                var cur = _stageBackdropGlow.color;
                var nextA = Mathf.MoveTowards(cur.a, 0f, dt * AltarRingsFadeOutSpeed);
                _stageBackdropGlow.color = WithAlpha(cur, nextA);
                var showGlow = nextA > 0.002f;
                if (_stageBackdropGlow.enabled != showGlow) _stageBackdropGlow.enabled = showGlow;
            }
            else if (_stageBackdropGlow != null && Phase == CardPackAltarPhase.Empty)
            {
                var showGlow = _altarRingsVisibility > 0.002f;
                _stageBackdropGlow.color = WithAlpha(_stageBackdropGlowBaseColor, 0.36f * _altarRingsVisibility);
                if (_stageBackdropGlow.enabled != showGlow) _stageBackdropGlow.enabled = showGlow;
            }

            if (Phase == CardPackAltarPhase.Staged && _tearProgress < 0.01f)
            {
                var c = _stagedSpec != null ? _stagedSpec.AccentColor : Color.white;
                var pulse = Mathf.Sin(_ambientTime * 2.5f);
                if (_packAmbientGlow != null)
                    _packAmbientGlow.color = WithAlpha(Color.Lerp(c, Color.white, 0.22f), 0.48f + 0.14f * pulse);
                if (_stageBackdropGlow != null)
                {
                    var showGlow = _altarRingsVisibility > 0.002f;
                    _stageBackdropGlow.color = WithAlpha(Color.Lerp(c, Color.white, 0.18f), (0.34f + 0.08f * pulse) * _altarRingsVisibility);
                    if (_stageBackdropGlow.enabled != showGlow) _stageBackdropGlow.enabled = showGlow;
                }
                if (_altarFloorGlow != null)
                    _altarFloorGlow.color = WithAlpha(Color.Lerp(c, Color.white, 0.30f), 0.40f + 0.10f * pulse);
            }
        }

        private void ApplyAltarRingsVisibility()
        {
            var visible = _altarRingsVisibility > 0.002f;
            if (_altarRingOuter != null)
            {
                _altarRingOuter.color = WithAlpha(_altarRingOuterBaseColor, (.56f + .09f * Mathf.Sin(_ambientTime * 1.7f)) * _altarRingsVisibility);
                if (_altarRingOuter.enabled != visible) _altarRingOuter.enabled = visible;
            }
            if (_altarRingInner != null)
            {
                _altarRingInner.color = WithAlpha(_altarRingInnerBaseColor, 0.50f * _altarRingsVisibility);
                if (_altarRingInner.enabled != visible) _altarRingInner.enabled = visible;
            }
        }

        private void UpdateScreenShake(float dt)
        {
            if (_shakeContainer == null) return;
            if (_shakeIntensity > 0.05f)
            {
                _shakeContainer.anchoredPosition = new Vector2(
                    Mathf.Sin(_ambientTime * 95f) * _shakeIntensity,
                    Mathf.Cos(_ambientTime * 82f) * _shakeIntensity * 0.7f);
                _shakeIntensity = Mathf.MoveTowards(_shakeIntensity, 0f, dt * 36f);
            }
            else
            {
                _shakeContainer.anchoredPosition = Vector2.zero;
            }
        }

        private void UpdateAltarColors(Color accent, Color lightLeak)
        {
            _stageBackdropGlowBaseColor = Color.Lerp(accent, Color.white, 0.18f);
            if (_stageBackdropGlow != null)
            {
                var showGlow = _altarRingsVisibility > 0.002f;
                _stageBackdropGlow.color = WithAlpha(_stageBackdropGlowBaseColor, 0.36f * _altarRingsVisibility);
                if (_stageBackdropGlow.enabled != showGlow) _stageBackdropGlow.enabled = showGlow;
            }
            if (_altarFloorGlow != null) _altarFloorGlow.color = WithAlpha(Color.Lerp(accent, Color.white, 0.30f), 0.42f);
            _altarRingOuterBaseColor = Color.Lerp(accent, Color.white, 0.25f);
            _altarRingInnerBaseColor = Color.Lerp(lightLeak, Color.white, 0.30f);
            ApplyAltarRingsVisibility();
            if (_packAmbientGlow != null) _packAmbientGlow.color = WithAlpha(Color.Lerp(accent, Color.white, 0.22f), 0.50f);
        }

        private void ApplyPackSprites(CardPackSpriteSet sprites)
        {
            if (_packBodyBottomGraphic != null)
            {
                _packBodyBottomGraphic.PackSprite = sprites.Closed;
                _packBodyBottomGraphic.color = Color.white;
            }
            if (_packTopStripGraphic != null)
            {
                _packTopStripGraphic.PackSprite = sprites.Closed;
                _packTopStripGraphic.color = Color.white;
            }
            if (_packInteriorMouthGraphic != null)
            {
                _packInteriorMouthGraphic.color = Color.white;
            }
        }

        private void SetPackBodyAlpha(float alpha)
        {
            if (_packBodyBottomGraphic != null) _packBodyBottomGraphic.color = WithAlpha(Color.white, alpha);
            if (_packInteriorMouthGraphic != null) _packInteriorMouthGraphic.color = WithAlpha(Color.white, alpha);
            if (_packAmbientGlow != null) _packAmbientGlow.color = WithAlpha(_packAmbientGlow.color, alpha * 0.45f);
            for (var i = 0; i < LeakRayCount; i++)
                if (_leakRays[i] != null && _leakRays[i].gameObject.activeSelf)
                    _leakRays[i].color = WithAlpha(_leakRays[i].color, 0.72f * alpha);
        }

        private void HideAllStages()
        {
            if (_emptyStage != null) _emptyStage.gameObject.SetActive(false);
            if (_packStage != null) _packStage.gameObject.SetActive(false);
            if (_burstStage != null) _burstStage.gameObject.SetActive(false);
            if (_revealStage != null) _revealStage.gameObject.SetActive(false);
            if (_batchStage != null) _batchStage.gameObject.SetActive(false);
        }

        private void LayoutRevealSlots()
        {
            var width = _revealStage != null && _revealStage.rect.width > 100f ? _revealStage.rect.width : 1240f;
            var cardW = Mathf.Clamp((width - 82f) / 5f, 90f, 254f);
            _revealWidth = width;
            var cardH = cardW * 1.37f;
            var spacing = cardW + Mathf.Clamp((width - cardW * 5f) / 6f, 12f, 28f);

            for (var i = 0; i < CardsPerSinglePack; i++)
            {
                var offset = i - 2;
                var x = offset * spacing;
                var archY = -Mathf.Abs(offset) * 14f + 22f;
                var slot = _slots[i];
                slot.RestPos = new Vector2(x, archY);
                slot.RestTilt = -offset * 2.4f;
                slot.Root.sizeDelta = new Vector2(cardW, cardH + 86f);
                slot.CardPivot.sizeDelta = new Vector2(cardW, cardH);
                if (slot.EdgeFlash != null)
                    slot.EdgeFlash.rectTransform.sizeDelta = new Vector2(56f, cardH * 1.18f);
            }
        }

        private void Build()
        {
            _root = GetComponent<RectTransform>();
            _cardBackSprite = Resources.Load<Sprite>(CardBackResourcePath) ?? Resources.Load<Sprite>(CardBackFallbackResourcePath);
            CreateProceduralSprites();
            _starSprite = Resources.Load<Sprite>("Project333/UI/PackWorkshop/Star");
            _coinSprite = Resources.Load<Sprite>(AccountWalletView.GoldResourcePath);

            _shakeContainer = CreateRect("AltarShakeRoot", _root, Vector2.zero, Vector2.one);

            // Luminous ambient stage spotlight behind pack, magic rings, and revealed cards (Warm Tavern Bronze)
            var stageGlowRt = CreateCentered("StageBackdropGlow", _shakeContainer, new Vector2(1060f, 860f), new Vector2(0f, -10f));
            _stageBackdropGlow = stageGlowRt.gameObject.AddComponent<Image>();
            _stageBackdropGlow.sprite = _glowSprite;
            _stageBackdropGlow.color = new Color(0.96f, 0.78f, 0.50f, 0.36f);
            _stageBackdropGlow.raycastTarget = false;

            // Soft glowing floor reflection pad beneath the staged booster pack
            var floorGlowRt = CreateCentered("AltarFloorGlow", _shakeContainer, new Vector2(460f, 120f), new Vector2(0f, PackCenterY - PackHeight * 0.47f));
            _altarFloorGlow = floorGlowRt.gameObject.AddComponent<Image>();
            _altarFloorGlow.sprite = _glowSprite;
            _altarFloorGlow.color = new Color(0.96f, 0.82f, 0.56f, 0.42f);
            _altarFloorGlow.raycastTarget = false;

            // Drop highlight frame when dragging a pack from the shelf (rounded corners + golden border)
            _altarDropHighlight = CreateImage("AltarDropHighlight", _shakeContainer, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f),
                new Color(0.98f, 0.82f, 0.48f, 0.18f));
            CardPackRoundedUiSprites.ApplyRoundedFill(_altarDropHighlight, new Color(0.98f, 0.82f, 0.48f, 0.18f));
            CardPackRoundedUiSprites.EnsureRoundedBorder(_altarDropHighlight.rectTransform, "DropBorder", new Color(1f, 0.88f, 0.52f, 0.85f));
            _altarDropHighlight.raycastTarget = false;
            _altarDropHighlight.gameObject.SetActive(false);

            // Bright rotating altar magic rings centered behind the pack
            var ringOuterRt = CreateCentered("AltarRingOuter", _shakeContainer, new Vector2(540f, 540f), new Vector2(0f, PackCenterY + 6f));
            _altarRingOuter = ringOuterRt.gameObject.AddComponent<Image>();
            _altarRingOuter.sprite = Resources.Load<Sprite>("Project333/UI/PackWorkshop/Sigil");
            _altarRingOuter.color = new Color(0.95f, 0.81f, 0.55f, 0.58f);
            _altarRingOuter.raycastTarget = false;

            var ringInnerRt = CreateCentered("AltarRingInner", _shakeContainer, new Vector2(405f, 405f), new Vector2(0f, PackCenterY + 6f));
            _altarRingInner = ringInnerRt.gameObject.AddComponent<Image>();
            _altarRingInner.sprite = _ringSprite;
            _altarRingInner.color = new Color(1.00f, 0.90f, 0.68f, 0.46f);
            _altarRingInner.raycastTarget = false;

            BuildEmptyStage();
            BuildPackStage();
            BuildBurstStage();
            BuildRevealStage();
            BuildBatchStage();
            HideAllStages();
        }

        private void BuildEmptyStage()
        {
            _emptyStage = CreateRect("EmptyStage", _shakeContainer, Vector2.zero, Vector2.one);
            var emptyPack = CreateImage("EmptyWrapper", _emptyStage, new Vector2(.32f,.57f), new Vector2(.68f,.92f), Color.white);
            emptyPack.sprite = Resources.Load<Sprite>("Project333/UI/PackWorkshop/Wrapper");
            emptyPack.preserveAspect = true;
            emptyPack.raycastTarget = false;
            _emptyText = CreateText("EmptyText", _emptyStage, After333Localization.T("pack.empty_default"), 30, TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.32f), new Vector2(0.90f, 0.57f), new Color(0.94f, 0.88f, 0.78f, 1f));
            AddTextShade(_emptyText);
            var btnRt = CreateCentered("GoToShopButton", _emptyStage, new Vector2(300f, 70f), new Vector2(0f, -200f));
            btnRt.gameObject.AddComponent<Image>();
            _emptyShopButton = btnRt.gameObject.AddComponent<Button>();
            CreateText("Label", btnRt, After333Localization.T("pack.go_to_shop"), 26, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Color.white);
            CardPackOpeningSceneController.StylePackButton(_emptyShopButton);
            _emptyShopButton.onClick.AddListener(() => EmptyGoToShopClicked?.Invoke());
        }

        private void BuildPackStage()
        {
            _packStage = CreateRect("PackStage", _shakeContainer, Vector2.zero, Vector2.one);

            _packTitleText = CreateText("PackTitle", _packStage, string.Empty, 32, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.918f), new Vector2(0.94f, 0.994f), Color.white);
            _owned = CreateText("SelectedPackCount", _packStage, "", 23, TextAnchor.MiddleCenter,
                new Vector2(.15f,.87f), new Vector2(.85f,.922f), new Color(1f,.86f,.46f));
            _packSubtitleText = CreateText("PackSubtitle", _packStage, string.Empty, 21, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.81f), new Vector2(0.94f, 0.87f), new Color(0.82f, 0.88f, 0.96f, 1f));

            // Tight booster pack frame (exact 370:618 aspect ratio, centered cleanly so lifted top strip never hits title).
            _packVisualRoot = CreateCentered("PackVisualRoot", _packStage, new Vector2(PackWidth, PackHeight), new Vector2(0f, PackCenterY));

            // Layer 0: Back radial ambient glow behind pack (wide & bright so pack pops cleanly off the altar)
            _packOpacity = _packVisualRoot.gameObject.AddComponent<CanvasGroup>();
            var glowRt = CreateCentered("PackAmbientGlow", _packVisualRoot, new Vector2(PackHeight * 1.45f, PackHeight * 1.45f), Vector2.zero);
            _packAmbientGlow = glowRt.gameObject.AddComponent<Image>();
            _packAmbientGlow.sprite = _glowSprite;
            _packAmbientGlow.raycastTarget = false;

            // Layer 1: Sharp god-rays behind LowerBody so their bases emerge genuinely from inside the torn pack mouth!
            for (var i = 0; i < LeakRayCount; i++)
            {
                var rayRt = CreateCentered("LeakRay_" + i, _packVisualRoot, new Vector2(36f, 140f), Vector2.zero);
                rayRt.pivot = new Vector2(0.5f, 0f);
                var img = rayRt.gameObject.AddComponent<Image>();
                img.sprite = _sharpRaySprite;
                img.raycastTarget = false;
                img.gameObject.SetActive(false);
                _leakRays[i] = img;
            }

            // Layer 2: Radiant interior mouth wedge strictly spanning the exact gap between LowerBody and UpperTearStrip
            var mouthRt = CreateRect("PackInteriorMouth", _packVisualRoot, Vector2.zero, Vector2.one);
            _packInteriorMouthGraphic = mouthRt.gameObject.AddComponent<CardPackTearMeshGraphic>();
            _packInteriorMouthGraphic.Part = CardPackTearPart.InteriorMouth;
            _packInteriorMouthGraphic.raycastTarget = false;

            // Layer 3: Stationary lower body (single CardPackClosed UV crop below jagged tear seam — never shifts or doubles!)
            var lowerRt = CreateRect("PackBodyBottom", _packVisualRoot, Vector2.zero, Vector2.one);
            _packBodyBottomGraphic = lowerRt.gameObject.AddComponent<CardPackTearMeshGraphic>();
            _packBodyBottomGraphic.Part = CardPackTearPart.LowerBody;
            _packBodyBottomGraphic.raycastTarget = false;

            // Layer 4: Upper crimp tear strip (same CardPackClosed UV crop above seam — 36x4 real-time peel & curl, flies off at commit!)
            _packTopStripRect = CreateRect("PackTopTearStrip", _packVisualRoot, Vector2.zero, Vector2.one);
            _packTopStripGraphic = _packTopStripRect.gameObject.AddComponent<CardPackTearMeshGraphic>();
            _packTopStripGraphic.Part = CardPackTearPart.UpperTearStrip;
            _packTopStripGraphic.raycastTarget = false;

            // Layer 5: Crisp perforated dashed tear line along the exact tight pack width
            _tearLineRoot = CreateCentered("TearLineRoot", _packVisualRoot, new Vector2(PackWidth, 16f),
                new Vector2(0f, TearSeamLocalY));
            var dashW = (PackWidth / TearDashCount) * 0.60f;
            for (var i = 0; i < TearDashCount; i++)
            {
                var u = (i + 0.5f) / TearDashCount;
                var x = Mathf.Lerp(-PackWidth * 0.5f, PackWidth * 0.5f, u);
                var yOff = (CardPackTearMeshGraphic.EvaluateTearV(u) - CardPackTearMeshGraphic.TearSeamBaseV) * PackHeight;
                var dashRt = CreateCentered("TearDash_" + i, _tearLineRoot, new Vector2(dashW, 6f), new Vector2(x, yOff));
                var dashImg = dashRt.gameObject.AddComponent<Image>();
                dashImg.sprite = _tearDashSprite;
                dashImg.color = new Color(1f, 1f, 1f, 0.92f);
                dashImg.raycastTarget = false;
                _tearDashes[i] = dashImg;
            }

            // Sleek luminous pull-tab handle at the left edge of the tear line
            _tearHandle = CreateCentered("TearHandle", _tearLineRoot, new Vector2(44f, 44f), new Vector2(-PackWidth * 0.5f, 0f));
            _tearHandleImage = _tearHandle.gameObject.AddComponent<Image>();
            _tearHandleImage.sprite = _pullTabSprite;
            _tearHandleImage.color = Color.white;
            _tearHandleImage.raycastTarget = false;
            _guide = CreateCentered("TearGuide", _tearLineRoot, Vector2.one * 34f, Vector2.zero).gameObject.AddComponent<Image>();
            _guide.sprite = _starSprite;
            _guide.raycastTarget = false;

            // Layer 6: Active foil tear-tip soft glow + sharp 4-point diamond star flare
            var tipGlowRt = CreateCentered("TearTipGlow", _packVisualRoot, new Vector2(48f, 48f), Vector2.zero);
            _tearTipGlow = tipGlowRt.gameObject.AddComponent<Image>();
            _tearTipGlow.sprite = _glowSprite;
            _tearTipGlow.raycastTarget = false;
            _tearTipGlow.gameObject.SetActive(false);

            var tipFlareRt = CreateCentered("TearTipFlare", _packVisualRoot, new Vector2(44f, 44f), Vector2.zero);
            _tearTipFlare = tipFlareRt.gameObject.AddComponent<Image>();
            _tearTipFlare.sprite = _diamondSparkSprite;
            _tearTipFlare.raycastTarget = false;
            _tearTipFlare.gameObject.SetActive(false);

            // Layer 7: Crisp diamond star sparks rising from the open mouth & spraying off the active tear tip
            for (var i = 0; i < LeakMoteCount; i++)
            {
                var moteRt = CreateCentered("LeakMote_" + i, _packVisualRoot, new Vector2(14f, 14f), Vector2.zero);
                var img = moteRt.gameObject.AddComponent<Image>();
                img.sprite = _diamondSparkSprite;
                img.raycastTarget = false;
                img.gameObject.SetActive(false);
                _leakMotes[i] = new SparkMote { Rect = moteRt, Image = img, Seed = (i + 0.37f) / LeakMoteCount, Lifetime = 0.55f, Age = (i * 0.09f) % 0.55f };
            }

            // Generous touch/drag hitbox centered over the tear seam
            _tearDragZone = CreateCentered("TearDragZone", _packVisualRoot, new Vector2(PackWidth + 112f, 128f),
                new Vector2(0f, TearSeamLocalY));
            var hitImg = _tearDragZone.gameObject.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0.001f); // invisible raycast target
            hitImg.raycastTarget = true;
            var handler = _tearDragZone.gameObject.AddComponent<TearDragHandle>();
            handler.Owner = this;

            _tearHintText = CreateText("TearHintText", _packStage, After333Localization.T("pack.tear_hint"), 25,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.112f), new Color(1f, .94f, .73f));
            AddTextShade(_tearHintText);
            AddTextShade(_packSubtitleText);
            AddTextShade(_packTitleText);
            AddTextShade(_owned);
        }

        private void BuildBurstStage()
        {
            _burstStage = CreateRect("BurstStage", _shakeContainer, Vector2.zero, Vector2.one);

            // Sharp radial burst god-rays using _sharpRaySprite (pivot at bottom-center so they radiate outward cleanly)
            for (var i = 0; i < _burstRays.Length; i++)
            {
                var rt = CreateCentered("BurstRay_" + i, _burstStage, new Vector2(54f, 520f), new Vector2(0f, 30f));
                rt.pivot = new Vector2(0.5f, 0f);
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = _sharpRaySprite;
                img.raycastTarget = false;
                img.gameObject.SetActive(false);
                _burstRays[i] = img;
            }

            // Dual expanding burst shockwave rings
            var ringInRt = CreateCentered("BurstRingInner", _burstStage, new Vector2(220f, 220f), Vector2.zero);
            _burstRingInner = ringInRt.gameObject.AddComponent<Image>();
            _burstRingInner.sprite = _ringSprite;
            _burstRingInner.raycastTarget = false;
            _burstRingInner.gameObject.SetActive(false);

            var ringOutRt = CreateCentered("BurstRingOuter", _burstStage, new Vector2(280f, 280f), Vector2.zero);
            _burstRingOuter = ringOutRt.gameObject.AddComponent<Image>();
            _burstRingOuter.sprite = _ringSprite;
            _burstRingOuter.raycastTarget = false;
            _burstRingOuter.gameObject.SetActive(false);

            // Crisp 4-point diamond star sparks
            for (var i = 0; i < BurstSparkCount; i++)
            {
                var rt = CreateCentered("BurstSpark_" + i, _burstStage, new Vector2(18f, 18f), Vector2.zero);
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = _diamondSparkSprite;
                img.raycastTarget = false;
                img.gameObject.SetActive(false);
                _burstSparks[i] = new SparkMote { Rect = rt, Image = img, Seed = (i + 0.23f) / BurstSparkCount };
            }

            _burstFlash = CreateImage("BurstFlash", _burstStage, Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0f));
            _burstFlash.raycastTarget = false;
        }

        private void BuildRevealStage()
        {
            _revealStage = CreateRect("RevealStage", _shakeContainer, new Vector2(0.02f, 0.12f), new Vector2(0.98f, 0.92f));

            // Gentle focus vignette + blazing warm golden spotlight behind flipping Legendary cards
            _legendarySpotlight = CreateImage("LegendarySpotlight", _revealStage, new Vector2(-0.04f, -0.16f), new Vector2(1.04f, 1.12f), Color.clear);
            _legendarySpotlight.raycastTarget = false;
            _legendarySpotlight.gameObject.SetActive(false);

            var focusGlowRt = CreateCentered("LegendaryFocusGlow", _revealStage, new Vector2(480f, 560f), Vector2.zero);
            _legendaryFocusGlow = focusGlowRt.gameObject.AddComponent<Image>();
            _legendaryFocusGlow.sprite = _glowSprite;
            _legendaryFocusGlow.color = Color.clear;
            _legendaryFocusGlow.raycastTarget = false;
            _legendaryFocusGlow.gameObject.SetActive(false);

            // Continuous rising golden embers behind revealed Legendary cards
            _legendaryEmberLayer = CreateRect("LegendaryEmberLayer", _revealStage, Vector2.zero, Vector2.one);
            for (var i = 0; i < LegendaryEmberCount; i++)
            {
                var eRt = CreateCentered("LegendaryEmber_" + i, _legendaryEmberLayer, new Vector2(12f, 12f), Vector2.zero);
                var eImg = eRt.gameObject.AddComponent<Image>();
                eImg.sprite = _diamondSparkSprite;
                eImg.raycastTarget = false;
                eImg.gameObject.SetActive(false);
                _legendaryEmbers[i] = new SparkMote { Rect = eRt, Image = eImg, Seed = (i + 0.19f) / LegendaryEmberCount, Lifetime = 1f, Age = (i * 0.13f) % 1f };
            }

            // 5 Reveal card slots
            for (var i = 0; i < CardsPerSinglePack; i++)
                _slots[i] = BuildRevealSlot(i);

            // Flying OpponentCardBack2 cards live inside _revealStage so landing handoff is 0px seamless!
            _flyingCardLayer = CreateRect("FlyingCardLayer", _revealStage, Vector2.zero, Vector2.one);
            for (var i = 0; i < CardsPerSinglePack; i++)
                _flyingCards[i] = BuildFlyingCardView(i);

            // Front spark layer for card landing puffs, rarity flip bursts, and surplus gold coin stars
            _revealSparkLayer = CreateRect("RevealSparkLayer", _revealStage, Vector2.zero, Vector2.one);
            for (var i = 0; i < RevealSparkPoolCount; i++)
            {
                var spRt = CreateCentered("RevealSpark_" + i, _revealSparkLayer, new Vector2(18f, 18f), Vector2.zero);
                var spImg = spRt.gameObject.AddComponent<Image>();
                spImg.sprite = _diamondSparkSprite;
                spImg.raycastTarget = false;
                spImg.gameObject.SetActive(false);
                _revealSparks[i] = new SparkMote { Rect = spRt, Image = spImg, Seed = (i + 0.31f) / RevealSparkPoolCount };
            }

            LayoutRevealSlots();
        }

        private FlyingCardView BuildFlyingCardView(int index)
        {
            // Motion-trail ghost 2 (furthest behind)
            var g2Rt = CreateCentered("FlyingCardGhost2_" + index, _flyingCardLayer, new Vector2(180f, 258f), Vector2.zero);
            var g2Img = g2Rt.gameObject.AddComponent<Image>();
            g2Img.sprite = _cardBackSprite;
            g2Img.preserveAspect = true;
            g2Img.raycastTarget = false;
            g2Rt.gameObject.SetActive(false);

            // Motion-trail ghost 1
            var g1Rt = CreateCentered("FlyingCardGhost1_" + index, _flyingCardLayer, new Vector2(180f, 258f), Vector2.zero);
            var g1Img = g1Rt.gameObject.AddComponent<Image>();
            g1Img.sprite = _cardBackSprite;
            g1Img.preserveAspect = true;
            g1Img.raycastTarget = false;
            g1Rt.gameObject.SetActive(false);

            // Main flying card carrying OpponentCardBack2 + luminous aura halo behind it
            var rt = CreateCentered("FlyingCard_" + index, _flyingCardLayer, new Vector2(180f, 258f), Vector2.zero);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;

            var trailRt = CreateRect("TrailGlow", rt, Vector2.zero, Vector2.one);
            trailRt.offsetMin = new Vector2(-34f, -34f);
            trailRt.offsetMax = new Vector2(34f, 34f);
            var trailImg = trailRt.gameObject.AddComponent<Image>();
            trailImg.sprite = _roundedGlowFrameSprite;
            trailImg.type = Image.Type.Sliced;
            trailImg.raycastTarget = false;

            var cardRt = CreateRect("CardBackArt", rt, Vector2.zero, Vector2.one);
            var cardImg = cardRt.gameObject.AddComponent<Image>();
            cardImg.sprite = _cardBackSprite;
            cardImg.preserveAspect = true;
            cardImg.color = Color.white;
            cardImg.raycastTarget = false;

            rt.gameObject.SetActive(false);
            return new FlyingCardView
            {
                Root = rt,
                TrailGlow = trailImg,
                Ghost1Rect = g1Rt,
                Ghost1Image = g1Img,
                Ghost2Rect = g2Rt,
                Ghost2Image = g2Img,
                CardImage = cardImg,
                Group = cg
            };
        }

        private RevealSlot BuildRevealSlot(int index)
        {
            var slot = new RevealSlot();
            slot.Root = CreateCentered("RevealCardSlot_" + index, _revealStage, new Vector2(190f, 356f), Vector2.zero);
            slot.Group = slot.Root.gameObject.AddComponent<CanvasGroup>();

            // Sharp dual vertical light pillars (up & down) behind card (flares on Rare/Unique/Legendary reveal)
            var pillarUpRt = CreateCentered("LightPillarUp", slot.Root, new Vector2(128f, 360f), new Vector2(0f, 36f));
            pillarUpRt.pivot = new Vector2(0.5f, 0f);
            slot.LightPillarUp = pillarUpRt.gameObject.AddComponent<Image>();
            slot.LightPillarUp.sprite = _sharpRaySprite;
            slot.LightPillarUp.raycastTarget = false;
            slot.LightPillarUp.gameObject.SetActive(false);

            var pillarDownRt = CreateCentered("LightPillarDown", slot.Root, new Vector2(128f, 300f), new Vector2(0f, 36f));
            pillarDownRt.pivot = new Vector2(0.5f, 0f);
            pillarDownRt.localEulerAngles = new Vector3(0f, 0f, 180f);
            slot.LightPillarDown = pillarDownRt.gameObject.AddComponent<Image>();
            slot.LightPillarDown.sprite = _sharpRaySprite;
            slot.LightPillarDown.raycastTarget = false;
            slot.LightPillarDown.gameObject.SetActive(false);

            // Dual expanding shockwave rings (Unique / Legendary)
            var ringRt = CreateCentered("ShockRing", slot.Root, new Vector2(220f, 220f), new Vector2(0f, 36f));
            slot.ShockRing = ringRt.gameObject.AddComponent<Image>();
            slot.ShockRing.sprite = _ringSprite;
            slot.ShockRing.raycastTarget = false;
            slot.ShockRing.gameObject.SetActive(false);

            var ring2Rt = CreateCentered("ShockRing2", slot.Root, new Vector2(240f, 240f), new Vector2(0f, 36f));
            slot.ShockRing2 = ring2Rt.gameObject.AddComponent<Image>();
            slot.ShockRing2.sprite = _ringSprite;
            slot.ShockRing2.raycastTarget = false;
            slot.ShockRing2.gameObject.SetActive(false);

            slot.CardPivot = CreateCentered("CardPivot", slot.Root, new Vector2(190f, 272f), new Vector2(0f, 36f));

            // Soft 9-Slice rounded glow outer aura + hot inner rim (replaces crude 4-bar rectangles!)
            var outerAuraRt = CreateRect("OuterAuraFrame", slot.CardPivot, Vector2.zero, Vector2.one);
            outerAuraRt.offsetMin = new Vector2(-26f, -26f);
            outerAuraRt.offsetMax = new Vector2(26f, 26f);
            slot.OuterAuraFrame = outerAuraRt.gameObject.AddComponent<Image>();
            slot.OuterAuraFrame.sprite = _roundedGlowFrameSprite;
            slot.OuterAuraFrame.type = Image.Type.Sliced;
            slot.OuterAuraFrame.raycastTarget = false;
            slot.OuterAuraFrame.gameObject.SetActive(false);

            var innerRimRt = CreateRect("InnerRimFrame", slot.CardPivot, Vector2.zero, Vector2.one);
            innerRimRt.offsetMin = new Vector2(-10f, -10f);
            innerRimRt.offsetMax = new Vector2(10f, 10f);
            slot.InnerRimFrame = innerRimRt.gameObject.AddComponent<Image>();
            slot.InnerRimFrame.sprite = _roundedGlowFrameSprite;
            slot.InnerRimFrame.type = Image.Type.Sliced;
            slot.InnerRimFrame.raycastTarget = false;
            slot.InnerRimFrame.gameObject.SetActive(false);

            // Back face using official pixel-art OpponentCardBack2.png
            slot.BackFace = CreateRect("BackFace", slot.CardPivot, Vector2.zero, Vector2.one);
            var backImg = slot.BackFace.gameObject.AddComponent<Image>();
            backImg.sprite = _cardBackSprite;
            backImg.preserveAspect = true;
            backImg.color = _cardBackSprite != null ? Color.white : new Color(0.14f, 0.22f, 0.38f, 1f);
            backImg.raycastTarget = true;
            slot.BackImage = backImg;

            var backSheenRt = CreateRect("BackSheen", slot.BackFace, Vector2.zero, Vector2.one);
            slot.BackSheen = backSheenRt.gameObject.AddComponent<Image>();
            slot.BackSheen.sprite = _glowSprite;
            slot.BackSheen.color = Color.clear;
            slot.BackSheen.raycastTarget = false;

            // Front face (transparent raycast backing when real artwork is loaded; rounded when fallback is shown)
            slot.FrontFace = CreateRect("FrontFace", slot.CardPivot, Vector2.zero, Vector2.one);
            var frontBg = slot.FrontFace.gameObject.AddComponent<Image>();
            CardPackRoundedUiSprites.ApplyRoundedFill(frontBg, new Color(0.14f, 0.18f, 0.28f, 0.01f));
            frontBg.raycastTarget = true;

            var artRt = CreateRect("Artwork", slot.FrontFace, Vector2.zero, Vector2.one);
            slot.Artwork = artRt.gameObject.AddComponent<Image>();
            slot.Artwork.preserveAspect = true;
            slot.Artwork.raycastTarget = false;

            slot.FallbackText = CreateText("CardName", slot.FrontFace, string.Empty, 20, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.90f), Color.white);

            // Clipped diagonal foil shimmer sweep for Unique & Legendary
            slot.FoilMask = CreateRect("FoilMask", slot.FrontFace, Vector2.zero, Vector2.one);
            slot.FoilMask.gameObject.AddComponent<RectMask2D>();
            var sweepRt = CreateCentered("FoilSweep", slot.FoilMask, new Vector2(96f, 440f), Vector2.zero);
            sweepRt.localEulerAngles = new Vector3(0f, 0f, -26f);
            slot.FoilSweep = sweepRt.gameObject.AddComponent<Image>();
            slot.FoilSweep.sprite = _shimmerSprite;
            slot.FoilSweep.raycastTarget = false;
            slot.FoilMask.gameObject.SetActive(false);
            slot.FrontFace.gameObject.SetActive(false);

            // Bright vertical 90-degree spine flash right at midpoint of 2.5D card flip
            var edgeFlashRt = CreateCentered("EdgeFlash", slot.Root, new Vector2(54f, 320f), new Vector2(0f, 36f));
            slot.EdgeFlash = edgeFlashRt.gameObject.AddComponent<Image>();
            slot.EdgeFlash.sprite = _glowSprite;
            slot.EdgeFlash.color = Color.clear;
            slot.EdgeFlash.raycastTarget = false;
            slot.EdgeFlash.gameObject.SetActive(false);

            // Pointer handler on CardPivot for hover anticipation + click-to-flip
            var pointer = slot.CardPivot.gameObject.AddComponent<FlipCardPointer>();
            pointer.Owner = this;
            pointer.SlotIndex = index;

            // Footer labels under the card

            slot.RarityText = CreateText("CardRarity", slot.Root, string.Empty, 15, TextAnchor.MiddleCenter,
                new Vector2(0f, .085f), new Vector2(1f, .156f), Color.white);

            slot.StatusText = CreateText("CardStatus", slot.Root, string.Empty, 16, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, .085f), new Color(1f, 0.88f, 0.36f, 1f));
            AddResultDetails(slot);

            slot.Root.gameObject.SetActive(false);
            return slot;
        }

        private void BuildBatchStage()
        {
            _batchStage = CreateRect("BatchSummaryStage", _shakeContainer, new Vector2(0.03f, 0.12f), new Vector2(0.97f, 0.96f));
            var bg = _batchStage.gameObject.AddComponent<Image>();
            CardPackRoundedUiSprites.ApplyRoundedFill(bg, new Color(0.157f, 0.110f, 0.082f, 0.92f));
            CardPackRoundedUiSprites.EnsureRoundedBorder(_batchStage, "BatchBorder", new Color(0.804f, 0.659f, 0.447f, 0.58f));

            _batchHeaderText = CreateText("BatchHeader", _batchStage, string.Empty, 28, TextAnchor.MiddleCenter,
                new Vector2(0.03f, 0.89f), new Vector2(0.97f, 0.98f), Color.white);
            _batchSurplusText = CreateText("BatchSurplus", _batchStage, string.Empty, 22, TextAnchor.MiddleCenter,
                new Vector2(0.03f, 0.82f), new Vector2(0.97f, 0.89f), new Color(1f, 0.85f, 0.30f, 1f));

            var scrollRt = CreateRect("BatchScroll", _batchStage, new Vector2(0.02f, 0.02f), new Vector2(0.966f, 0.81f));
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 36f;

            var viewport = CreateRect("Viewport", scrollRt, Vector2.zero, Vector2.one);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.01f);
            scroll.viewport = viewport;

            _batchGridContent = CreateRect("Content", viewport, new Vector2(0f, 1f), new Vector2(1f, 1f));
            _batchGridContent.pivot = new Vector2(0.5f, 1f);
            var grid = _batchGridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(196f, 256f);
            grid.spacing = new Vector2(14f, 14f);
            grid.padding = new RectOffset(14, 14, 12, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperCenter;

            var fitter = _batchGridContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = _batchGridContent;
            SetupBatchScroll(scroll, grid);
        }

        private void CreateProceduralSprites()
        {
            // Soft radial glow sprite
            const int glowDim = 64;
            _glowTexture = new Texture2D(glowDim, glowDim, TextureFormat.RGBA32, false);
            var pixels = new Color[glowDim * glowDim];
            var half = (glowDim - 1) * 0.5f;
            for (var y = 0; y < glowDim; y++)
            {
                for (var x = 0; x < glowDim; x++)
                {
                    var d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    var a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                    pixels[y * glowDim + x] = new Color(1f, 1f, 1f, a);
                }
            }
            _glowTexture.SetPixels(pixels);
            _glowTexture.Apply(false, true);
            _glowSprite = Sprite.Create(_glowTexture, new Rect(0, 0, glowDim, glowDim), new Vector2(0.5f, 0.5f));

            // Soft diagonal shimmer bar
            const int shW = 32;
            _shimmerTexture = new Texture2D(shW, 2, TextureFormat.RGBA32, false);
            var shPixels = new Color[shW * 2];
            for (var x = 0; x < shW; x++)
            {
                var u = x / (float)(shW - 1);
                var a = Mathf.Sin(u * Mathf.PI);
                a *= a;
                shPixels[x] = new Color(1f, 1f, 1f, a);
                shPixels[shW + x] = new Color(1f, 1f, 1f, a);
            }
            _shimmerTexture.SetPixels(shPixels);
            _shimmerTexture.Apply(false, true);
            _shimmerSprite = Sprite.Create(_shimmerTexture, new Rect(0, 0, shW, 2), new Vector2(0.5f, 0.5f));

            // Crisp glowing magic ring sprite
            const int ringDim = 128;
            _ringTexture = new Texture2D(ringDim, ringDim, TextureFormat.RGBA32, false);
            var ringPixels = new Color[ringDim * ringDim];
            var rHalf = (ringDim - 1) * 0.5f;
            for (var y = 0; y < ringDim; y++)
            {
                for (var x = 0; x < ringDim; x++)
                {
                    var dx = (x - rHalf) / rHalf;
                    var dy = (y - rHalf) / rHalf;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var band = Mathf.Exp(-Mathf.Pow((dist - 0.86f) / 0.045f, 2f));
                    var angle = Mathf.Atan2(dy, dx);
                    var tick = 0.72f + 0.28f * Mathf.Sin(angle * 16f);
                    ringPixels[y * ringDim + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(band * tick));
                }
            }
            _ringTexture.SetPixels(ringPixels);
            _ringTexture.Apply(false, true);
            _ringSprite = Sprite.Create(_ringTexture, new Rect(0, 0, ringDim, ringDim), new Vector2(0.5f, 0.5f));

            // Crisp tapered god-ray beam (narrow hot core at base, fans out softly upward to 0)
            const int rayW = 64;
            const int rayH = 128;
            _sharpRayTexture = new Texture2D(rayW, rayH, TextureFormat.RGBA32, false);
            _sharpRayTexture.wrapMode = TextureWrapMode.Clamp;
            var rayPixels = new Color[rayW * rayH];
            for (var y = 0; y < rayH; y++)
            {
                var v = y / (float)(rayH - 1);
                var vFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v / 0.12f)) * Mathf.Pow(1f - v, 1.55f);
                var halfCone = Mathf.Lerp(0.16f, 0.50f, v);
                for (var x = 0; x < rayW; x++)
                {
                    var nx = Mathf.Abs((x / (float)(rayW - 1)) - 0.5f) / Mathf.Max(0.05f, halfCone);
                    var halo = Mathf.Pow(Mathf.Clamp01(1f - nx), 2.0f);
                    var spine = Mathf.Exp(-Mathf.Pow(nx * 3.4f, 2f));
                    var alpha = Mathf.Clamp01((halo * 0.55f + spine * 0.85f) * vFade);
                    rayPixels[y * rayW + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            _sharpRayTexture.SetPixels(rayPixels);
            _sharpRayTexture.Apply(false, true);
            _sharpRaySprite = Sprite.Create(_sharpRayTexture, new Rect(0, 0, rayW, rayH), new Vector2(0.5f, 0f));

            // Sharp 4-pointed diamond star spark
            const int spDim = 64;
            _diamondSparkTexture = new Texture2D(spDim, spDim, TextureFormat.RGBA32, false);
            _diamondSparkTexture.wrapMode = TextureWrapMode.Clamp;
            var spPixels = new Color[spDim * spDim];
            var spHalf = (spDim - 1) * 0.5f;
            for (var y = 0; y < spDim; y++)
            {
                for (var x = 0; x < spDim; x++)
                {
                    var dx = Mathf.Abs((x - spHalf) / spHalf);
                    var dy = Mathf.Abs((y - spHalf) / spHalf);
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var spikeH = Mathf.Exp(-dy * 15f) * Mathf.Clamp01(1f - dx);
                    var spikeV = Mathf.Exp(-dx * 15f) * Mathf.Clamp01(1f - dy);
                    var core = Mathf.Exp(-r * r * 18f);
                    var a = Mathf.Clamp01(core + (spikeH + spikeV) * 0.92f) * Mathf.Clamp01(1f - r * 0.95f);
                    spPixels[y * spDim + x] = new Color(1f, 1f, 1f, a);
                }
            }
            _diamondSparkTexture.SetPixels(spPixels);
            _diamondSparkTexture.Apply(false, true);
            _diamondSparkSprite = Sprite.Create(_diamondSparkTexture, new Rect(0, 0, spDim, spDim), new Vector2(0.5f, 0.5f));

            // Sleek rounded pill perforation dash
            const int dW = 32;
            const int dH = 12;
            _tearDashTexture = new Texture2D(dW, dH, TextureFormat.RGBA32, false);
            _tearDashTexture.wrapMode = TextureWrapMode.Clamp;
            var dPixels = new Color[dW * dH];
            for (var y = 0; y < dH; y++)
            {
                var ny = ((y + 0.5f) / dH - 0.5f) * 2f;
                for (var x = 0; x < dW; x++)
                {
                    var nx = ((x + 0.5f) / dW - 0.5f) * 2f;
                    var capX = Mathf.Max(0f, Mathf.Abs(nx) - 0.58f) / 0.42f;
                    var dist = Mathf.Sqrt(capX * capX + ny * ny);
                    var a = Mathf.Clamp01((1f - dist) * 2.4f);
                    dPixels[y * dW + x] = new Color(1f, 1f, 1f, a);
                }
            }
            _tearDashTexture.SetPixels(dPixels);
            _tearDashTexture.Apply(false, true);
            _tearDashSprite = Sprite.Create(_tearDashTexture, new Rect(0, 0, dW, dH), new Vector2(0.5f, 0.5f));

            // Crisp luminous circular pull-tab with embedded dark right-pointing chevron
            const int tabDim = 96;
            _pullTabTexture = new Texture2D(tabDim, tabDim, TextureFormat.RGBA32, false);
            _pullTabTexture.wrapMode = TextureWrapMode.Clamp;
            var tabPixels = new Color[tabDim * tabDim];
            var tabHalf = (tabDim - 1) * 0.5f;
            for (var y = 0; y < tabDim; y++)
            {
                var ny = (y - tabHalf) / tabHalf;
                for (var x = 0; x < tabDim; x++)
                {
                    var nx = (x - tabHalf) / tabHalf;
                    var r = Mathf.Sqrt(nx * nx + ny * ny);
                    var outerHalo = Mathf.Exp(-Mathf.Pow(Mathf.Max(0f, r - 0.58f) / 0.24f, 2f)) * 0.55f * Mathf.Clamp01(1f - r);
                    var disc = Mathf.Clamp01((0.64f - r) * 16f);
                    var rim = Mathf.Exp(-Mathf.Pow((r - 0.62f) / 0.055f, 2f));
                    // Sleek right-pointing chevron '>' centered slightly right
                    var cx = nx - 0.04f;
                    var cy = Mathf.Abs(ny);
                    var chevDist = Mathf.Abs(cx + cy * 0.85f - 0.16f);
                    var inChev = cy <= 0.30f && cx >= -0.18f && cx <= 0.22f && chevDist <= 0.075f;
                    var alpha = Mathf.Clamp01(Mathf.Max(outerHalo, disc));
                    var col = inChev
                        ? new Color(0.10f, 0.14f, 0.24f, alpha)
                        : Color.Lerp(new Color(0.96f, 0.97f, 1f, alpha), new Color(1f, 1f, 1f, alpha), rim);
                    tabPixels[y * tabDim + x] = col;
                }
            }
            _pullTabTexture.SetPixels(tabPixels);
            _pullTabTexture.Apply(false, true);
            _pullTabSprite = Sprite.Create(_pullTabTexture, new Rect(0, 0, tabDim, tabDim), new Vector2(0.5f, 0.5f));

            // Soft 9-Slice rounded glow frame for smooth corner-rounded card rarity auras (zero rectangular bar seams!)
            const int gfDim = 128;
            _roundedGlowFrameTexture = new Texture2D(gfDim, gfDim, TextureFormat.RGBA32, false);
            _roundedGlowFrameTexture.wrapMode = TextureWrapMode.Clamp;
            var gfPixels = new Color[gfDim * gfDim];
            const float boxHalf = 32f;
            const float cornerR = 8f;
            const float center = (gfDim - 1) * 0.5f;
            for (var y = 0; y < gfDim; y++)
            {
                for (var x = 0; x < gfDim; x++)
                {
                    var qx = Mathf.Abs(x - center) - (boxHalf - cornerR);
                    var qy = Mathf.Abs(y - center) - (boxHalf - cornerR);
                    var outDist = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    var inDist = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    var sd = outDist + inDist - cornerR; // 0 right on rounded card border, >0 outside, <0 inside
                    float alpha;
                    if (sd >= 0f)
                    {
                        var bloom = Mathf.Exp(-Mathf.Pow(sd / 13.5f, 1.55f)) * 0.82f;
                        var rim = Mathf.Exp(-Mathf.Pow(sd / 3.6f, 2f)) * 0.95f;
                        alpha = Mathf.Clamp01(Mathf.Max(bloom, rim)) * Mathf.Clamp01((31f - sd) / 6f);
                    }
                    else
                    {
                        // Soft gentle inner wrap fading rapidly to transparent so card art stays crisp
                        alpha = Mathf.Exp(-Mathf.Pow(sd / 3.2f, 2f)) * 0.72f;
                    }
                    gfPixels[y * gfDim + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            _roundedGlowFrameTexture.SetPixels(gfPixels);
            _roundedGlowFrameTexture.Apply(false, true);
            _roundedGlowFrameSprite = Sprite.Create(
                _roundedGlowFrameTexture,
                new Rect(0, 0, gfDim, gfDim),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(44f, 44f, 44f, 44f));
        }

        private static void DestroyProcedural(Sprite sprite, Texture2D tex)
        {
            if (sprite != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(sprite);
                else DestroyImmediate(sprite);
            }
            if (tex != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(tex);
                else DestroyImmediate(tex);
            }
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform CreateCentered(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        private static Image CreateImage(string name, Transform parent, Vector2 aMin, Vector2 aMax, Color color)
        {
            var rt = CreateRect(name, parent, aMin, aMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text CreateText(string name, Transform parent, string text, int fontSize, TextAnchor alignment,
            Vector2 aMin, Vector2 aMax, Color color)
        {
            var rt = CreateRect(name, parent, aMin, aMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = alignment;
            t.color = color;
            t.supportRichText = false;
            t.raycastTarget = false;
            if (NoticeTheme.Font != null) t.font = NoticeTheme.Font;
            return t;
        }
    }
}
