using Project333.Runtime.Presentation.Settings;
using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Hand;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    public sealed partial class TileTextView : MonoBehaviour
    {
        private TileTargetPulse _cardTargetPulse;
        private TilePiercingPreviewOverlay _piercingPreviewOverlay;
        private TrapStatusMarker _trapStatusMarker;

        private const string AutoVisualName = "OccupantVisual";
        private const string AutoStatBarName = "OccupantStatBar";
        private const string AutoAttackReadyIndicatorName = "AttackReadyIndicator";
        private const string AutoHuanShuIconName = "HuanShuStatusIcon";
        private const string AutoSpellEffectName = "SpellEffectVisual";
        private const string AutoSpellEffectOverlayName = "SpellEffectOverlay";
        private const string AutoValuePopupOverlayName = "ValuePopupOverlay";
        private const string AutoPersistentMarkName = "PersistentMarkVisual";
        private const string AutoPreviewOverlayName = "CardPreviewOverlay";
        private const string AutoPreviewBackdropName = "PreviewBackdrop";
        private const string AutoPreviewImageName = "PreviewCardImage";
        private const string AutoPreviewTooltipRootName = "PreviewSpecialEffectTooltips";
        private const string AutoPreviewTooltipPanelPrefix = "SpecialEffectTooltip";
        private const string AutoPreviewTooltipTitleName = "Title";
        private const string AutoPreviewTooltipDescriptionName = "Description";
        private const string AutoInteractionSurfaceName = "TileInteractionSurface";
        private const string CheonraJimangEffectId = "cheonra_jimang";
        private const string CheonraJimangMarkResourcePath = "Project333/SpellEffects/CheonraJimangMark";
        // Pixel-art net loop authored on the unit grid (512px cells, ground y=488); replaces the old single image.
        private const string CheonraJimangNetResourcePath = "Project333/SpellEffects/CheonraJimangNet";
        private const float CheonraJimangNetFramesPerSecond = 6f;
        private static readonly Vector2 DefaultOccupantVisualLiftOffset = new Vector2(0f, 60f);
        private static readonly Vector2 DefaultOccupantVisualReferenceTileSize = new Vector2(80f, 80f);
        private static readonly Color PhysicalAttackIconColor = new Color(0.96f, 0.22f, 0.18f, 1f);
        private static readonly Color MagicAttackIconColor = new Color(0.22f, 0.62f, 1f, 1f);
        public static readonly Color SpellPowerStatTextColor = MagicAttackIconColor;
        public static readonly Color StatAttackBuffedTextColor = new Color(0.56f, 0.98f, 0.42f, 1f);
        public static readonly Color StatAttackDebuffedTextColor = new Color(1f, 0.36f, 0.34f, 1f);
        public static readonly Color StatHpDamagedTextColor = new Color(1f, 0.68f, 0.24f, 1f);
        public static readonly Color StatHpCriticalTextColor = new Color(1f, 0.34f, 0.32f, 1f);
        private static readonly Color FixedAttackIconColor = new Color(1f, 0.84f, 0.16f, 1f);
        private static readonly Color NeutralAttackIconColor = new Color(0.9f, 0.9f, 0.96f, 1f);

        private static RectTransform s_previewOverlayRoot;
        private static Image s_previewBackdropImage;
        private static Image s_previewCardImage;
        private static TMP_Text s_previewAttackText;
        private static TMP_Text s_previewHpText;
        private static TileTextView s_previewOwner;

        // CC-20261219-11: the summon being read by long-press right now (relayed to the opponent as Inspect).
        public static TileView CurrentCardPreviewTile =>
            s_previewOwner != null && s_previewOverlayRoot != null && s_previewOverlayRoot.gameObject.activeInHierarchy
                ? s_previewOwner._tileView
                : null;
        private static RectTransform s_previewTooltipRoot;
        // Current (effective) physical/magic defense strip directly under the long-press card.
        private static RectTransform s_previewDefenseStrip;
        private static TMP_Text s_previewPhysicalDefenseText;
        private static TMP_Text s_previewMagicDefenseText;
        public const string PreviewDefenseStripName = "DefenseStatsStrip";
        public const string PhysicalDefenseIconResourcePath = "Project333/BattleUI/StatIcons/PhysicalDefense";
        public const string MagicDefenseIconResourcePath = "Project333/BattleUI/StatIcons/MagicDefense";
        // In card-preview reference units (card 660x930); shrinks together with the card.
        public const float PreviewDefenseStripHeight = 84f;
        public const float PreviewDefenseStripGap = 10f;
        public static readonly Color DefenseRaisedTextColor = new Color(0.58f, 1f, 0.66f, 1f);
        public static readonly Color DefenseLoweredTextColor = new Color(1f, 0.62f, 0.59f, 1f);
        private static readonly List<PreviewTooltipPanel> PreviewTooltipPanels =
            new List<PreviewTooltipPanel>();
        private static readonly List<PreviewTooltipPanel> PreviewAttachedPanels =
            new List<PreviewTooltipPanel>();
        private static readonly List<PreviewTooltipPanel> PreviewInfluencePanels =
            new List<PreviewTooltipPanel>();
        private static RectTransform s_spellEffectOverlayRoot;
        private static RectTransform s_valuePopupOverlayRoot;
        private static Sprite s_cheonraJimangMarkSprite;
        private static Sprite[] s_cheonraJimangNetFrames;
        private bool _persistentMarkUsesUnitCell;
        private static Sprite s_heartIconSprite;
        private static Sprite s_attackReadyIndicatorSprite;
        private static Sprite s_swordIconSprite;
        private static Sprite s_bowIconSprite;
        private static Sprite s_magicStaffIconSprite;
        private static Sprite s_masterIconSprite;
        private static Sprite s_fallbackOccupantSprite;

        [SerializeField] private TileView _tileView;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private string _emptyContent = "Empty";
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _selectedColor = new Color(0.55f, 1f, 1f);
        [SerializeField] private Color _playableColor = new Color(0.65f, 1f, 0.65f);
        [SerializeField] private Color _moveTargetColor = new Color(0.65f, 0.9f, 1f);
        [SerializeField] private Color _swapTargetColor = new Color(1f, 0.95f, 0.6f);
        [SerializeField] private Color _attackTargetColor = new Color(1f, 0.7f, 0.7f);
        [SerializeField] private Color _spellTargetColor = new Color(1f, 0.78f, 0.55f);
        [SerializeField] private Color _tileBackgroundNormalColor = Color.white;
        [SerializeField] private Color _tileBackgroundSelectedTint = new Color(1f, 0.82f, 0.82f, 1f);
        [SerializeField] private Color _tileBackgroundDragHoverTint = new Color(1f, 0.78f, 0.78f, 1f);
        [SerializeField] private float _pulseScale = 1.035f;
        [SerializeField] private float _pulseSpeed = 5f;
        [Header("Tile Text")]
        [SerializeField] private bool _showTileText;
        [SerializeField] private bool _hideTextWhenVisualIsActive = true;
        [Header("Tile Interaction")]
        [SerializeField] private bool _useTileImageClickSurface = true;
        [SerializeField] private Vector2 _fallbackClickSurfaceSize = new Vector2(140f, 140f);
        [Header("Occupant Visual")]
        [SerializeField] private BattleBootstrapper _battleBootstrapper;
        [SerializeField] private RectTransform _occupantVisualRoot;
        [SerializeField] private Image _occupantVisualImage;
        [SerializeField] private Animator _occupantVisualAnimator;
        [SerializeField] private SpriteRenderer _occupantVisualSpriteRenderer;
        [SerializeField] private bool _showOccupantVisual = true;
        [SerializeField] private Vector2 _occupantVisualSize = new Vector2(96f, 96f);
        [SerializeField] private Vector2 _occupantVisualAnchoredPosition = Vector2.zero;
        [SerializeField] private Vector2 _occupantVisualFineOffset = Vector2.zero;
        [SerializeField] private float _occupantVisualScaleMultiplier = 1.5f;
        [Tooltip("Tile size at which Occupant Visual Size is used without additional responsive scaling.")]
        [SerializeField] private Vector2 _occupantVisualReferenceTileSize = new Vector2(80f, 80f);
        [SerializeField] private bool _overrideOccupantVisualSorting = true;
        [SerializeField] private int _occupantVisualSortingOrder = 250;
        [Header("Occupant Stats")]
        [SerializeField] private bool _showOccupantStats = true;
        [SerializeField] private Vector2 _occupantStatBarSize = new Vector2(112f, 26f);
        [SerializeField] private Vector2 _occupantStatBarOffset = new Vector2(0f, -64f);
        [SerializeField] private Vector2 _occupantStatIconSize = new Vector2(16f, 16f);
        [SerializeField] private int _occupantStatFontSize = 18;
        [SerializeField] private Color _occupantStatBarColor = new Color(0.08f, 0.08f, 0.1f, 0.82f);
        [SerializeField] private Color _occupantStatTextColor = Color.white;
        [SerializeField] private Color _occupantStatIconColor = Color.white;
        [FormerlySerializedAs("_occupantStatDisabledBarColor")]
        [SerializeField] private Color _occupantStatErasureBarColor = new Color(0.18f, 0.18f, 0.2f, 0.88f);
        [FormerlySerializedAs("_occupantStatDisabledTextColor")]
        [SerializeField] private Color _occupantStatErasureTextColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        [FormerlySerializedAs("_occupantStatDisabledIconColor")]
        [SerializeField] private Color _occupantStatErasureIconColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        [Header("Attack Ready Indicator")]
        [Tooltip("Show a green dot inside the right edge of allied stat bars while attacks remain on your turn.")]
        [SerializeField] private bool _showAttackReadyIndicator = true;
        [Min(2f)] [SerializeField] private float _attackReadyIndicatorSize = 8f;
        [SerializeField] private Color _attackReadyIndicatorColor = new Color(0.2f, 1f, 0.32f, 1f);
        [Header("HuanShu Status Icon")]
        [SerializeField] private bool _showHuanShuStatusIcon = true;
        [SerializeField] private Vector2 _huanShuStatusIconSize = new Vector2(22f, 22f);
        [SerializeField] private Vector2 _huanShuStatusIconOffset = new Vector2(52f, 22f);
        [SerializeField] private Color _huanShuStatusIconColor = new Color(0.45f, 0.12f, 0.72f, 0.96f);
        [SerializeField] private Color _huanShuStatusGlyphColor = new Color(0.9f, 0.72f, 1f, 1f);
        [Header("Spell Effects")]
        [SerializeField] private Vector2 _spellEffectSize = new Vector2(220f, 220f);
        [SerializeField] private Vector2 _spellEffectOffset = Vector2.zero;
        [SerializeField] private int _spellEffectSortingOrder = 4900;
        [Header("Value Popups")]
        [SerializeField] private Vector2 _valuePopupOffset = new Vector2(40f, 96f);
        [SerializeField] private float _valuePopupDuration = 1f;
        [SerializeField] private float _valuePopupRiseDistance = 26f;
        [SerializeField] private int _valuePopupFontSize = 28;
        [SerializeField] private int _valuePopupSortingOrder = 4975;
        [SerializeField] private Color _damagePopupColor = new Color(1f, 0.32f, 0.32f, 1f);
        [SerializeField] private Color _healingPopupColor = new Color(0.45f, 1f, 0.45f, 1f);

        [Header("Damage Number Style")]
        // User decision 2026-11-24: ThaleahFat pixel digits with a black outline and drop shadow,
        // +/- sign, a colour per damage type and a pop-in punch with a hop (damage) or rise (heal).
        [SerializeField] private TMP_FontAsset _valuePopupFont;
        [SerializeField, Min(0.1f)] private float _valuePopupNumberScale = 1.5f;
        [SerializeField] private Color _physicalPopupColor = new Color(1f, 0.45f, 0.2f, 1f);
        [SerializeField] private Color _magicPopupColor = new Color(0.74f, 0.47f, 1f, 1f);
        [SerializeField] private Color _fixedPopupColor = new Color(0.84f, 0.84f, 0.88f, 1f);
        // 강약 표현 (2026-11-25): bigger numbers for bigger hits, yellow shaking "-n!" for 치명타, grey "0" when blocked.
        [SerializeField] private Color _criticalPopupColor = new Color(1f, 0.87f, 0.18f, 1f);
        [SerializeField] private Color _blockedPopupColor = new Color(0.6f, 0.6f, 0.64f, 1f);
        // Tuned 2026-11-27 to the real damage range (most hits 10-50): 1x at 5 or less, 2x at 60+.
        internal const int ValuePopupSizeMinAmount = 5;
        internal const int ValuePopupSizeMaxAmount = 60;
        internal const float ValuePopupMaxSizeBonus = 1f;
        internal const float ValuePopupCriticalSizeMultiplier = 1.3f;
        internal const float ValuePopupShakeSeconds = 0.4f;
        internal const string ValuePopupFontResourcePath = "Project333/Fonts/ThaleahFat_TTF SDF";
        internal const float ValuePopupPunchSeconds = 0.14f;
        internal const float ValuePopupHoldFraction = 0.65f;
        private static TMP_FontAsset s_defaultValuePopupFont;
        private static Material s_valuePopupNumberMaterial;
        private static TMP_FontAsset s_valuePopupNumberMaterialFont;
        [Header("Persistent Marks")]
        [SerializeField] private Vector2 _persistentMarkSize = new Vector2(150f, 180f);
        [SerializeField] private Vector2 _persistentMarkOffset = new Vector2(0f, 0f);
        [SerializeField] private int _persistentMarkSortingOrder = 360;
        [Header("Card Preview")]
        [SerializeField] private float _longPressPreviewHoldSeconds = 0.4f;
        [SerializeField] private Vector2 _cardPreviewSize = new Vector2(660f, 930f);
        [SerializeField] private Color _cardPreviewBackdropColor = new Color(0f, 0f, 0f, 0.74f);
        [SerializeField] private int _cardPreviewSortingOrder = 5000;
        [Header("Card Preview Stats")]
        [SerializeField] private TMP_FontAsset _cardPreviewStatFont;
        [SerializeField] private Vector2 _cardPreviewAttackNormalizedPosition = HandCardStatOverlayLayout.DefaultAttackPosition;
        [SerializeField] private Vector2 _cardPreviewHpNormalizedPosition = HandCardStatOverlayLayout.DefaultHpPosition;
        [SerializeField] private Vector2 _cardPreviewStatTextSize = new Vector2(96f, 72f);
        [SerializeField] private int _cardPreviewStatFontSize = 44;
        [SerializeField] private Color _cardPreviewStatTextColor = Color.white;
        [Header("Card Preview Special Effect Tooltips")]
        [SerializeField] private TMP_FontAsset _cardPreviewTooltipFont;
        [SerializeField] private Vector2 _cardPreviewTooltipSize = new Vector2(442f, 151f);
        [SerializeField] private float _cardPreviewTooltipSideGap = 28f;
        [SerializeField] private float _cardPreviewTooltipVerticalGap = 12f;
        [SerializeField] private float _cardPreviewTooltipEdgePadding = 24f;
        [SerializeField] private int _cardPreviewTooltipTitleFontSize = 28;
        [SerializeField] private int _cardPreviewTooltipDescriptionFontSize = 21;
        [SerializeField] private Color _cardPreviewTooltipPanelColor = new Color(0.055f, 0.07f, 0.085f, 0.96f);
        [SerializeField] private Color _cardPreviewTooltipBorderColor = new Color(0.88f, 0.7f, 0.32f, 0.95f);
        [SerializeField] private Color _cardPreviewTooltipTitleColor = new Color(1f, 0.88f, 0.5f, 1f);
        [SerializeField] private Color _cardPreviewTooltipDescriptionColor = new Color(0.95f, 0.96f, 1f, 1f);
        [Header("Animation States")]
        [SerializeField] private string _idleStateName = "Idle";
        [SerializeField] private string _drainedStateName = "Drained";
        [SerializeField] private string _runStateName = "Run";
        [SerializeField] private string _attackStateName = "Attack";
        [SerializeField] private string _beAttackedStateName = "BeAttacked";
        [SerializeField] private string _deathStateName = "Death";

        private string _title = string.Empty;
        private string _content = "Empty";
        private bool _isOccupied;
        [NonSerialized] private string _presentedHpRuntimeId;
        [NonSerialized] private int _presentedHp;
        [NonSerialized] private string _presentedAttackRuntimeId;
        [NonSerialized] private int _presentedAttack;
        private BattleHighlightState _lastHighlightState = BattleHighlightState.None;
        private string _lastRenderedText = string.Empty;
        private Vector3 _baseScale = Vector3.one;
        private string _lastVisualCardId = string.Empty;
        private string _lastVisualRuntimeId = string.Empty;
        private string _lastVisualWeaponKey = string.Empty;
        private Sprite _lastVisualSprite;
        private RuntimeAnimatorController _lastVisualController;
        private string _lastVisualControllerName = string.Empty;
        private bool _lastVisualWasDrained;
        private bool _blueDragonUsesScaledMotion;
        private bool _isVisualActive;
        private bool _isDeathPresentation;
        private DrainedStatusVfx _drainedStatusVfx;
        private HidingStatusVfx _hidingStatusVfx;
        private ClosedDoorTrainingVfx _closedDoorTrainingVfx;
        private ActionDebuffStatusVfx _actionDebuffStatusVfx;
        private OccupantGroundShadow _groundShadow;
        private Animator _frozenBodyAnimator;
        private RuntimeAnimatorController _frozenBodyController;
        private string _frozenBodyRuntimeId;
        private float _frozenBodyPreviousSpeed;
        private bool _isFrozenBodyPaused;
        // RuntimeId whose pose was held by freeze (Animator or sampled clip); cleared on thaw.
        private string _frozenHoldRuntimeId;
        // Last state actually started by PlayAnimationState (requests dropped while frozen are excluded).
        private string _lastPlayedStateName;
        private const float StuckTransientCombatGraceSeconds = 0.35f;
        private float _lastAnimationPlayedAt = float.NegativeInfinity;
        private bool _isBindingVisual;
        private Canvas _occupantVisualCanvas;
        private SpriteAnimationSequence _activeSpriteSequence;
        private int _activeSequenceFrameIndex;
        private float _activeSequenceFrameTimer;
        private GameObject _sampleAnimationObject;
        private SpriteRenderer _sampleSpriteRenderer;
        private RectTransform _occupantStatRoot;
        private Canvas _occupantStatCanvas;
        // Above occupants (250) and the opponent card reveal (1000), below the player's hand cards (1200+): at 4950 the
        // stat bars drew over the hand (user 2026-12-19, CC-20261219-18).
        public const int OccupantStatSortingOrder = 1150;
        private Image _occupantStatBackgroundImage;
        private Image _occupantStatHeartImage;
        private TMP_Text _occupantStatHpText;
        private Image _occupantStatAttackTypeImage;
        private TMP_Text _occupantStatAttackText;
        private Image _attackReadyIndicator;
        private BattleState _attackIndicatorBattleState;
        private TMP_FontAsset _occupantStatFontOverride;
        private RectTransform _huanShuStatusIconRoot;
        private Image _huanShuStatusIconBackground;
        private Image _huanShuStatusIconGlyph;
        private Image _huanShuStatusIconCore;
        private RectTransform _spellEffectRoot;
        private Canvas _spellEffectCanvas;
        private Image _spellEffectImage;
        private Coroutine _spellEffectCoroutine;
        private RectTransform _persistentMarkRoot;
        private Canvas _persistentMarkCanvas;
        private Image _persistentMarkImage;
        private TileLongPressRelay _longPressRelay;
        private RectTransform _interactionSurfaceRoot;
        private Image _interactionSurfaceImage;
        private RectTransform _cachedSurfaceRefRect;
        private Vector2 _cachedSurfaceRefPos;
        private Vector2 _cachedSurfaceRefSize;
        private int _cachedSurfaceParentChildCount = -1;
        private bool _cachedSurfaceUseClick;
        private bool _interactionSurfaceCacheValid;
        private RectTransform _cachedTileBackgroundRect;
        private Image _cachedTileBackgroundImage;
        private bool _textCacheValid;
        private string _cachedTextTitle;
        private string _cachedTextResolvedContent;
        private bool _cachedTextOccupied;
        private BattleHighlightState _cachedTextHighlightState;
        private GameLanguage _cachedTextLanguage;
        private bool _statBarCacheValid;
        private int _cachedStatBarHp;
        private int _cachedStatBarMaxHp;
        private int _cachedStatBarAttack;
        private int _cachedStatBarBaselineAttack;
        private bool _cachedStatBarSpellPowerAmplified;
        private bool _cachedStatBarSuppressed;
        private Color _cachedStatBarHpTextColor;
        private Color _cachedStatBarAttackTextColor;
        private AttackType _cachedStatBarAttackType;
        private DamageType _cachedStatBarDamageType;
        private bool _cachedStatBarHasPhysDef;
        private bool _cachedStatBarHasMagDef;
        private Image _cachedStatBarPhysIconObj;
        private Image _cachedStatBarMagIconObj;
        private float _cachedStatBarFacingScaleX;
        private float _cachedStatBarResponsiveTileScale;
        private float _responsiveTileWidth;
        private float _cachedStatBarVisualScaleMultiplier;
        private Vector2 _cachedStatBarOffset;
        private Vector2 _cachedStatBarSize;
        private Vector2 _cachedStatBarIconSize;
        private float _cachedStatBarFontSize;
        private bool _cachedStatBarShowAttackReadyIndicator;
        private float _cachedStatBarAttackReadyIndicatorSize;
        private Vector2 _cachedStatBarDefenseIconSize;
        private float _cachedStatBarDefenseIconOverlap;
        private float _cachedStatBarDefenseIconMaxBarGrowth;
        private TMP_FontAsset _cachedStatBarFontOverride;
        private Color _cachedStatBarColor;
        private bool _hasTutorialHpOverride;
        private int _tutorialOverrideHp;
        private bool _tutorialHpGoldHighlight;
        private bool _cachedStatBarTutorialHpOverride;
        private int _cachedStatBarTutorialOverrideHp;
        private bool _cachedStatBarTutorialHpGoldHighlight;
        private static readonly Color TutorialAssistGoldColor = new Color(1f, 0.87f, 0.28f, 1f);
        internal int StatBarLayoutCount { get; private set; }
        internal int InteractionSurfaceLayoutCount { get; private set; }
        private string _previewOccupantRuntimeId;
        private Vector2 _previewLayoutSize;
        private IReadOnlyList<OccupantSpecialEffectTooltip> _previewAbilityEntries =
            Array.Empty<OccupantSpecialEffectTooltip>();
        private IReadOnlyList<OccupantSpecialEffectTooltip> _previewAttachedEntries =
            Array.Empty<OccupantSpecialEffectTooltip>();
        private IReadOnlyList<OccupantSpecialEffectTooltip> _previewInfluenceEntries =
            Array.Empty<OccupantSpecialEffectTooltip>();
        private OccupantState _previewBoundOccupant;
        private BattleState _previewBoundBattle;
        private GameLanguage _previewBoundLanguage;
        private float _nextPreviewTooltipRefreshTime;

        public float LongPressPreviewHoldSeconds => Mathf.Max(0.05f, _longPressPreviewHoldSeconds);

        // BoardPresenter supplies the same authoritative/projected snapshot used to bind the occupant.
        public void SetAttackIndicatorBattle(BattleState battleState)
        {
            _attackIndicatorBattleState = battleState;
        }

        public void ConfigureOccupantStatFont(TMP_FontAsset fontAsset)
        {
            _occupantStatFontOverride = fontAsset;
            _statBarCacheValid = false;
            ApplyOccupantStatFont(_occupantStatHpText);
            ApplyOccupantStatFont(_occupantStatAttackText);
        }

        private void Awake()
        {
            AutoAssignView();
            AutoAssignBootstrapper();
            AutoAssignVisualReferences();
            CacheBaseScale();
            ApplyVisualLayout();
            ApplyStatBarLayout();
            EnsureInteractionSurface();
        }

        private void OnValidate()
        {
            if (_occupantVisualReferenceTileSize.x <= 0f || _occupantVisualReferenceTileSize.y <= 0f)
            {
                _occupantVisualReferenceTileSize = DefaultOccupantVisualReferenceTileSize;
            }

            AutoAssignView();
            AutoAssignBootstrapper();
            AutoAssignVisualReferences();
            _statBarCacheValid = false;
            ApplyVisualLayout();
            ApplyStatBarLayout();
            ApplyInteractionSurfaceLayout();
        }

        public RectTransform ActiveEffectButtonAnchor
        {
            get
            {
                if (_text == null) return null;
                return _text.rectTransform.parent?.Find("TileBackground") as RectTransform ?? _text.rectTransform;
            }
        }

        private void OnEnable() => RefreshFrozenBodyPause();

        // Pause before Unity evaluates native Animator motion; SetTile/Refresh also pause immediately.
        private Image _combatLogLocatePulseOverlay;
        private float _combatLogLocatePulseRemaining;
        // 2026-12-11 user decisions (CC-20261211-05): the golden locate ring lasts 2 s and blinks exactly twice.
        // Shared by a combat log tap and the summon marker, which marks only the opponent's new occupants.
        public const float LocatePulseDurationSeconds = 2f;
        public const int LocatePulseBlinkCount = 2;
        private const float LocatePulseMaxAlpha = 0.95f;
        public bool IsCombatLogLocatePulseActive => _combatLogLocatePulseRemaining > 0f;

        // Brightness 0..1 at a fraction of the pulse: sin² gives LocatePulseBlinkCount smooth flashes that
        // start and end dark (peaks at 1/4 and 3/4 for two blinks).
        public static float EvaluateLocatePulseBrightness(float progress)
        {
            var wave = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI * LocatePulseBlinkCount);
            return wave * wave;
        }

        // A newly summoned occupant's tile: rings once the occupant is actually drawn (after its sheets load).
        private string _pendingSummonPulseRuntimeId;
        public bool HasPendingSummonPulse => !string.IsNullOrEmpty(_pendingSummonPulseRuntimeId);

        public void QueueSummonLocatePulse(string runtimeId)
        {
            if (string.IsNullOrEmpty(runtimeId)) return;
            _pendingSummonPulseRuntimeId = runtimeId;
            TryPlayPendingSummonPulse();
        }

        private void TryPlayPendingSummonPulse()
        {
            if (string.IsNullOrEmpty(_pendingSummonPulseRuntimeId)) return;
            var currentRuntimeId = _tileView == null ? string.Empty : _tileView.CurrentOccupantRuntimeId;
            if (!string.Equals(currentRuntimeId, _pendingSummonPulseRuntimeId, StringComparison.Ordinal))
            {
                // The summoned occupant left this tile (died or was removed) before it was ever drawn: no marker.
                _pendingSummonPulseRuntimeId = null;
                return;
            }

            if (!_isVisualActive || _isHiddenUntilBoardVisualLoads ||
                !string.Equals(_lastVisualRuntimeId, _pendingSummonPulseRuntimeId, StringComparison.Ordinal)) return;
            _pendingSummonPulseRuntimeId = null;
            PlayCombatLogLocatePulse();
        }

        public void PlayCombatLogLocatePulse()
        {
            var host = GetTileImageRectTransform();
            if (host == null) host = transform as RectTransform;
            if (host == null) return;

            if (_combatLogLocatePulseOverlay == null)
            {
                var go = new GameObject("CombatLogLocatePulseOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.layer = host.gameObject.layer;
                var rect = (RectTransform)go.transform;
                rect.SetParent(host, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                _combatLogLocatePulseOverlay = go.GetComponent<Image>();
                Project333.Runtime.Presentation.OwnedCards.OwnedCardRoundedSprites.ApplySliced(
                    _combatLogLocatePulseOverlay,
                    Project333.Runtime.Presentation.OwnedCards.OwnedCardRoundedSprites.Ring(8, 5));
                _combatLogLocatePulseOverlay.raycastTarget = false;
            }

            _combatLogLocatePulseRemaining = LocatePulseDurationSeconds;
            _combatLogLocatePulseOverlay.gameObject.SetActive(true);
            _combatLogLocatePulseOverlay.color = new Color(1f, 0.86f, 0.34f, 0f); // fades in to the first blink
            _combatLogLocatePulseOverlay.transform.SetAsLastSibling();
        }

        private void Update()
        {
            RefreshFrozenBodyPause();
            if (_combatLogLocatePulseRemaining > 0f && _combatLogLocatePulseOverlay != null)
            {
                _combatLogLocatePulseRemaining = Mathf.Max(0f, _combatLogLocatePulseRemaining - Time.unscaledDeltaTime);
                if (_combatLogLocatePulseRemaining <= 0f)
                {
                    _combatLogLocatePulseOverlay.gameObject.SetActive(false);
                }
                else
                {
                    var progress = 1f - _combatLogLocatePulseRemaining / LocatePulseDurationSeconds;
                    _combatLogLocatePulseOverlay.color = new Color(1f, 0.86f, 0.34f,
                        LocatePulseMaxAlpha * EvaluateLocatePulseBrightness(progress));
                }
            }
        }

        private void LateUpdate()
        {
            RefreshCore(refreshStatusVfx: false, useFrameSpellPowerCache: UnityEngine.Application.isPlaying);
            RecoverStuckTransientCombatAnimation();
            EnsureInteractionSurface();
            AdvanceSampledAnimation();
            SyncAnimatedVisualSprite();
            ApplyPulse();
            RefreshCurrentCardPreview();
            RefreshDrainedStatusVfx();
            RefreshHidingStatusVfx();
            RefreshClosedDoorTrainingVfx();
            RefreshActionDebuffStatusVfx();
            RefreshGroundShadow();
        }

        private void OnDestroy()
        {
            ReleaseFrozenBodyPause();
            if (_actionDebuffStatusVfx != null)
            {
                _actionDebuffStatusVfx.Cancel();
                if (UnityEngine.Application.isPlaying) Destroy(_actionDebuffStatusVfx);
                else DestroyImmediate(_actionDebuffStatusVfx);
                _actionDebuffStatusVfx = null;
            }
            if (_drainedStatusVfx != null)
            {
                _drainedStatusVfx.Cancel();
                if (UnityEngine.Application.isPlaying) Destroy(_drainedStatusVfx);
                else DestroyImmediate(_drainedStatusVfx);
                _drainedStatusVfx = null;
            }
            if (_hidingStatusVfx != null)
            {
                _hidingStatusVfx.Cancel();
                if (UnityEngine.Application.isPlaying) Destroy(_hidingStatusVfx);
                else DestroyImmediate(_hidingStatusVfx);
                _hidingStatusVfx = null;
            }
            if (_closedDoorTrainingVfx != null)
            {
                _closedDoorTrainingVfx.Cancel();
                if (UnityEngine.Application.isPlaying) Destroy(_closedDoorTrainingVfx);
                else DestroyImmediate(_closedDoorTrainingVfx);
                _closedDoorTrainingVfx = null;
            }
            if (_defenseGuardVfx != null)
            {
                _defenseGuardVfx.Cancel();
                if (UnityEngine.Application.isPlaying) Destroy(_defenseGuardVfx);
                else DestroyImmediate(_defenseGuardVfx);
                _defenseGuardVfx = null;
            }
            if (_groundShadow != null)
            {
                _groundShadow.Hide();
                if (UnityEngine.Application.isPlaying) Destroy(_groundShadow);
                else DestroyImmediate(_groundShadow);
                _groundShadow = null;
            }

            if (_spellEffectCoroutine != null)
            {
                StopCoroutine(_spellEffectCoroutine);
                _spellEffectCoroutine = null;
            }

            if (_sampleAnimationObject != null)
            {
                Destroy(_sampleAnimationObject);
                _sampleAnimationObject = null;
                _sampleSpriteRenderer = null;
            }

            if (_spellEffectRoot != null)
            {
                Destroy(_spellEffectRoot.gameObject);
                _spellEffectRoot = null;
                _spellEffectCanvas = null;
                _spellEffectImage = null;
            }

            if (_persistentMarkRoot != null)
            {
                Destroy(_persistentMarkRoot.gameObject);
                _persistentMarkRoot = null;
                _persistentMarkCanvas = null;
                _persistentMarkImage = null;
            }

            if (_cardTargetPulse != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_cardTargetPulse.gameObject);
                else DestroyImmediate(_cardTargetPulse.gameObject);
            }
            if (_piercingPreviewOverlay != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_piercingPreviewOverlay.gameObject);
                else DestroyImmediate(_piercingPreviewOverlay.gameObject);
            }
            DestroyStatusDurationObjects();
            HideCurrentCardPreview();
        }

        public void SetTile(string title, string content, bool isOccupied)
        {
            ClearPresentedHp();
            _title = title ?? string.Empty;
            _content = content ?? string.Empty;
            _isOccupied = isOccupied;
            Refresh();
        }

        // A presentation hold never changes the occupant or survives a replacement/authoritative refresh.
        internal void SetPresentedHp(string runtimeId, int hp)
        {
            if (string.IsNullOrWhiteSpace(runtimeId) || _tileView == null ||
                !string.Equals(runtimeId, VisualRuntimeId, StringComparison.Ordinal) ||
                !string.Equals(runtimeId, _tileView.CurrentOccupantRuntimeId, StringComparison.Ordinal)) return;
            _presentedHpRuntimeId = runtimeId;
            _presentedHp = Mathf.Max(0, hp);
            RefreshOccupantStats();
        }

        internal void SetPresentedAttack(string runtimeId, int attack)
        {
            if (string.IsNullOrWhiteSpace(runtimeId) || _tileView == null ||
                !string.Equals(runtimeId, VisualRuntimeId, StringComparison.Ordinal) ||
                !string.Equals(runtimeId, _tileView.CurrentOccupantRuntimeId, StringComparison.Ordinal)) return;
            _presentedAttackRuntimeId = runtimeId;
            _presentedAttack = Mathf.Max(0, attack);
            RefreshOccupantStats();
        }

        private void ClearPresentedHp()
        {
            _presentedHpRuntimeId = null;
            _presentedHp = 0;
            _presentedAttackRuntimeId = null;
            _presentedAttack = 0;
        }

        public Vector3 GetVisualWorldPosition()
        {
            AutoAssignVisualReferences();

            if (_occupantVisualRoot != null)
            {
                return _occupantVisualRoot.position;
            }

            if (_text != null)
            {
                return _text.rectTransform.position;
            }

            return transform.position;
        }

        public float GetResponsiveTileScale()
        {
            var tileBackgroundRect = FindTileBackgroundRect();
            return tileBackgroundRect == null
                ? 1f
                : BoardResponsiveLayoutCalculator.CalculateUniformTileScale(
                    tileBackgroundRect.rect.size,
                    _occupantVisualReferenceTileSize);
        }

        public RectTransform GetTileImageRectTransform()
        {
            var tileBackgroundRect = FindTileBackgroundRect();
            if (tileBackgroundRect != null)
            {
                return tileBackgroundRect;
            }

            if (_interactionSurfaceRoot != null)
            {
                return _interactionSurfaceRoot;
            }

            return _text != null ? _text.rectTransform : null;
        }

        public Vector3 GetTileAnchorWorldPosition()
        {
            return GetTileAnchorWorldPosition(Vector2.zero);
        }

        public Vector3 GetTileAnchorWorldPosition(Vector2 localOffset)
        {
            var tileBackgroundRect = FindTileBackgroundRect();
            if (tileBackgroundRect != null)
            {
                var scaledOffset = localOffset * GetResponsiveTileScale();
                return tileBackgroundRect.TransformPoint(scaledOffset);
            }

            if (_interactionSurfaceRoot != null)
            {
                return _interactionSurfaceRoot.TransformPoint(localOffset);
            }

            if (_text != null)
            {
                return _text.rectTransform.TransformPoint(localOffset);
            }

            return transform.TransformPoint(localOffset);
        }

        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            var targetRect = _interactionSurfaceRoot;
            if (targetRect == null)
            {
                targetRect = FindTileBackgroundRect();
            }

            if (targetRect == null && _text != null)
            {
                targetRect = _text.rectTransform;
            }

            return targetRect != null && RectTransformUtility.RectangleContainsScreenPoint(targetRect, screenPoint, null);
        }

        public void ApplyResponsiveTileLayout(Vector2 anchoredPosition, Vector2 tileSize)
        {
            AutoAssignView();
            AutoAssignVisualReferences();

            var resolvedSize = new Vector2(
                Mathf.Max(1f, tileSize.x),
                Mathf.Max(1f, tileSize.y));
            var tileBackgroundRect = FindTileBackgroundRect();
            _responsiveTileWidth = resolvedSize.x;
            ApplyCenteredRectLayout(tileBackgroundRect, anchoredPosition, resolvedSize);

            if (_text != null)
            {
                ApplyCenteredRectLayout(_text.rectTransform, anchoredPosition, resolvedSize);
            }

            ApplyInteractionSurfaceLayout();
            ApplyVisualLayout();
            _statBarCacheValid = false;
            ApplyStatBarLayout();
            ApplyPersistentMarkLayout();
        }

        public void SetVisualWorldPosition(Vector3 worldPosition)
        {
            EnsureRuntimeVisualObjects();
            AutoAssignVisualReferences();

            if (_occupantVisualRoot == null)
            {
                return;
            }

            _occupantVisualRoot.position = worldPosition;
        }

        public void RestoreVisualLayout()
        {
            _visualFacingScaleXOverride = null;
            AutoAssignVisualReferences();
            ApplyVisualLayout();
            _statBarCacheValid = false;
            ApplyStatBarLayout();
        }

        private float? _visualFacingScaleXOverride;

        public void SetTutorialHpDisplayOverride(int? displayedHp, bool goldHighlight)
        {
            var hasOverride = displayedHp.HasValue;
            var value = hasOverride ? Mathf.Max(0, displayedHp.Value) : 0;
            if (_hasTutorialHpOverride == hasOverride &&
                _tutorialOverrideHp == value &&
                _tutorialHpGoldHighlight == goldHighlight)
            {
                return;
            }

            _hasTutorialHpOverride = hasOverride;
            _tutorialOverrideHp = value;
            _tutorialHpGoldHighlight = hasOverride && goldHighlight;
            _statBarCacheValid = false;
            RefreshOccupantStats();
        }

        public void SetVisualFacingRightOverride(bool? forceRight)
        {
            _visualFacingScaleXOverride = forceRight.HasValue
                ? (forceRight.Value ? 1f : -1f)
                : (float?)null;
            _statBarCacheValid = false;
            var facingScaleX = GetOccupantFacingScaleX();
            if (_occupantVisualRoot != null)
            {
                _occupantVisualRoot.localScale = new Vector3(facingScaleX, 1f, 1f);
            }

            if (_occupantStatRoot != null)
            {
                _occupantStatRoot.localScale = new Vector3(facingScaleX, 1f, 1f);
            }
        }

        public string VisualRuntimeId => _lastVisualRuntimeId;
        public OccupantGroundShadow GroundShadow => _groundShadow;
        internal Image OccupantVisualImage => _occupantVisualImage;
        internal RectTransform OccupantVisualRoot => _occupantVisualRoot;
        internal string VisualControllerName => _lastVisualControllerName;
        internal bool IsDeathPresentation => _isDeathPresentation;

        internal int PresentedHitsPerAttack => _tileView?.CurrentOccupant?.EffectiveHitsPerAttack ?? 1;

        internal Canvas GetVisualRootCanvas()
        {
            // Battle tiles own a child Canvas; the TileTextView itself has no Canvas ancestor.
            var canvas = _occupantVisualImage != null ? _occupantVisualImage.GetComponentInParent<Canvas>(true) : null;
            if (canvas == null && _text != null) canvas = _text.GetComponentInParent<Canvas>(true);
            if (canvas == null) canvas = GetComponentInParent<Canvas>(true);
            return canvas == null ? null : (canvas.rootCanvas != null ? canvas.rootCanvas : canvas);
        }

        public void ResetCombatPresentation()
        {
            var hadPresentedStatHold = _presentedHpRuntimeId != null || _presentedAttackRuntimeId != null;
            ClearPresentedHp();
            if (hadPresentedStatHold) RefreshOccupantStats();
            RestoreVisualLayout();
            ApplyPassiveAnimationState(_tileView == null ? null : _tileView.CurrentOccupant);
            StopCharacterSound();
            _defenseGuardVfx?.Cancel();
        }

        public Vector3 GetVisualNormalizedWorldPosition(Vector2 point)
        {
            if (_occupantVisualRoot == null) return GetVisualWorldPosition();
            var rect = _occupantVisualRoot.rect;
            var side = Mathf.Min(rect.width, rect.height);
            return _occupantVisualRoot.TransformPoint(rect.center + (point - Vector2.one * 0.5f) * side);
        }

        // Shared arrival/impact anchor for all character VFX. Offset is in reference-tile
        // UI units, so both board scaling and Canvas transforms preserve the lower hit point.
        public Vector3 GetVisualImpactWorldPosition()
        {
            var bodyPosition = GetVisualNormalizedWorldPosition(new Vector2(0.5f,
                ((_lastVisualCardId == BlueDragonPresentationAssets.CardId && _blueDragonUsesScaledMotion) || _lastVisualCardId == GwangmaPresentationAssets.CardId) ? 0.4f : 0.25f));
            return bodyPosition + GetTileAnchorWorldPosition(new Vector2(0f, -10f))
                - GetTileAnchorWorldPosition();
        }

        private AudioSource _characterAudio;
        private static AudioClip _commonUnitHitSound;
        private static AudioSource _commonHitSettings;
        private static bool _commonHitSettingsLoaded;
        private static AudioSource _lastCommonHitSource;
        private static int _lastCommonHitFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCommonHitPlayback()
        {
            _commonUnitHitSound = null;
            _commonHitSettings = null;
            _commonHitSettingsLoaded = false;
            _lastCommonHitSource = null;
            _lastCommonHitFrame = -1;
        }

        private void OnDisable()
        {
            _hasTutorialHpOverride = false;
            _tutorialOverrideHp = 0;
            _tutorialHpGoldHighlight = false;
            _statBarCacheValid = false;
            ClearPresentedHp();
            StopCharacterSound();
            _drainedStatusVfx?.Cancel();
            _hidingStatusVfx?.Cancel();
            _closedDoorTrainingVfx?.Cancel();
            _actionDebuffStatusVfx?.Cancel();
            _defenseGuardVfx?.Cancel();
            _groundShadow?.Hide();
            ReleaseFrozenBodyPause();
            if (_cardTargetPulse != null) _cardTargetPulse.GetComponent<Image>().enabled = false;
            if (_piercingPreviewOverlay != null) _piercingPreviewOverlay.Hide();
        }

        private void StopCharacterSound()
        {
            if (_characterAudio != null) _characterAudio.Stop();
            if (_lastCommonHitSource == _characterAudio)
            {
                _lastCommonHitSource = null;
                _lastCommonHitFrame = -1;
            }
        }
        private void PlayGwangmaSound(string name, float volume)
        {
            if (_lastVisualCardId != GwangmaPresentationAssets.CardId || !UnityEngine.Application.isPlaying) return;
            PlayCharacterSound(GwangmaPresentationAssets.GetSound(name), volume);
        }

        private void PlayCharacterSound(AudioClip clip, float volume)
        {
            if (clip == null) return;
            if (_characterAudio == null)
            {
                _characterAudio = gameObject.AddComponent<AudioSource>();
                _characterAudio.playOnAwake = false;
                _characterAudio.spatialBlend = 0f;
            }
            After333SoundEffects.PlayOneShot(_characterAudio, clip, volume);
        }

        public void PlayIdleAnimation()
        {
            PlayAnimationState(_idleStateName);
        }

        public void RestorePassiveAnimation()
        {
            ApplyPassiveAnimationState(_tileView == null ? null : _tileView.CurrentOccupant);
        }

        public void PlayDrainedAnimation()
        {
            PlayAnimationState(_drainedStateName);
        }

        public void PlayRunAnimation()
        {
            PlayAnimationState(_runStateName);
        }

        public void PlayAttackAnimation()
        {
            // A combat attack owns its own Idle restore; drop any pending one-shot return first.
            CancelScanReturnCoroutine();
            PlayAnimationState(_attackStateName);
        }

        /// <summary>
        /// Plays the non-looping Attack clip for a self-contained effect (e.g. BlueDragon's end-of-turn
        /// Ice Breath) that has no combat sequence to restore Idle, then returns to the passive pose.
        /// Any other action (Run/Attack/BeAttacked/Death/Idle) cancels the pending return.
        /// </summary>
        public float PlayAttackAnimationThenIdle()
        {
            if (!isActiveAndEnabled || _isDeathPresentation || string.IsNullOrEmpty(_lastVisualRuntimeId))
            {
                return 0f;
            }

            PlayOneShotThenIdle(_attackStateName, AttackOneShotFallbackDurationSeconds);
            var duration = GetAnimationDurationSeconds(_attackStateName);
            return duration > 0f ? duration : AttackOneShotFallbackDurationSeconds;
        }

        private const float AttackOneShotFallbackDurationSeconds = 0.5f;

        public float PlayRandomMachineWinAnimation(RandomMachineOutcome outcome)
        {
            var stateName = RandomMachineRules.GetWinAnimationStateName(outcome);
            if (string.IsNullOrWhiteSpace(stateName))
            {
                return 0f;
            }

            PlayAnimationState(stateName);
            var duration = GetAnimationDurationSeconds(stateName);
            return duration > 0f ? duration : RandomMachineRules.WinAnimationDurationSeconds;
        }

        public float GetRandomMachineWinAnimationDurationSeconds(RandomMachineOutcome outcome)
        {
            var stateName = RandomMachineRules.GetWinAnimationStateName(outcome);
            if (string.IsNullOrWhiteSpace(stateName))
            {
                return 0f;
            }

            var duration = GetAnimationDurationSeconds(stateName);
            return duration > 0f ? duration : RandomMachineRules.WinAnimationDurationSeconds;
        }

        public float PlayRepairAnimation()
        {
            PlayAnimationState(R320Rules.RepairAnimationStateName);
            var duration = GetAnimationDurationSeconds(R320Rules.RepairAnimationStateName);
            return duration > 0f ? duration : R320Rules.RepairAnimationDurationSeconds;
        }

        public float GetRepairAnimationDurationSeconds()
        {
            var duration = GetAnimationDurationSeconds(R320Rules.RepairAnimationStateName);
            return duration > 0f ? duration : R320Rules.RepairAnimationDurationSeconds;
        }

        private Coroutine _scanReturnCoroutine;
        private string _scanRuntimeId;
        private string _oneShotStateName;

        /// <summary>
        /// Plays ScoutDrone's turn-start Scan clip non-blockingly and returns to Idle when finished.
        /// Any player or combat action (Run/Attack/BeAttacked/Death/Idle) cancels it immediately.
        /// </summary>
        public void PlayScanAnimation()
        {
            if (!isActiveAndEnabled || _isDeathPresentation || ShouldPauseFrozenBody() ||
                string.IsNullOrEmpty(_lastVisualRuntimeId))
            {
                return;
            }

            PlayOneShotThenIdle(ScoutDroneRules.ScanAnimationStateName, ScoutDroneRules.ScanAnimationDurationSeconds);
        }

        /// <summary>
        /// Plays PowerSatellite's turn-start Transmit clip non-blockingly and returns to Idle when finished.
        /// Any player or combat action (Run/Attack/BeAttacked/Death/Idle) cancels it immediately.
        /// </summary>
        public void PlayTransmitAnimation()
        {
            if (!isActiveAndEnabled || _isDeathPresentation || ShouldPauseFrozenBody() ||
                string.IsNullOrEmpty(_lastVisualRuntimeId))
            {
                return;
            }

            PlayOneShotThenIdle(PowerSatelliteRules.TransmitAnimationStateName, PowerSatelliteRules.TransmitAnimationDurationSeconds);
        }

        /// <summary>
        /// Plays PowerPlant's Active clip once on activation (non-blocking), then returns to Idle.
        /// Shares Scan's one-shot handling: any other action cancels it immediately.
        /// </summary>
        public void PlayActiveAnimation()
        {
            if (!isActiveAndEnabled || _isDeathPresentation || ShouldPauseFrozenBody() ||
                string.IsNullOrEmpty(_lastVisualRuntimeId))
            {
                return;
            }

            PlayOneShotThenIdle(PowerPlantRules.ActiveAnimationStateName, PowerPlantRules.ActiveAnimationDurationSeconds);
        }

        private void PlayOneShotThenIdle(string stateName, float fallbackDurationSeconds)
        {
            CancelScanReturnCoroutine();
            _scanRuntimeId = _lastVisualRuntimeId;
            _oneShotStateName = stateName;
            PlayAnimationState(stateName);
            var duration = GetAnimationDurationSeconds(stateName);
            if (duration <= 0f) duration = fallbackDurationSeconds;
            _scanReturnCoroutine = StartCoroutine(ReturnToIdleAfterScan(_scanRuntimeId, duration));
        }

        private void CancelScanReturnCoroutine()
        {
            if (_scanReturnCoroutine != null)
            {
                StopCoroutine(_scanReturnCoroutine);
                _scanReturnCoroutine = null;
            }

            _scanRuntimeId = null;
            _oneShotStateName = null;
        }

        private IEnumerator ReturnToIdleAfterScan(string runtimeId, float duration)
        {
            yield return new WaitForSecondsRealtime(duration);
            _scanReturnCoroutine = null;
            if (string.IsNullOrEmpty(runtimeId) || _scanRuntimeId != runtimeId) yield break;
            _scanRuntimeId = null;
            _oneShotStateName = null;
            if (!isActiveAndEnabled || _isDeathPresentation || _lastVisualRuntimeId != runtimeId) yield break;
            ApplyPassiveAnimationState(_tileView == null ? null : _tileView.CurrentOccupant);
        }

        private DefenseGuardVfx _defenseGuardVfx;

        public void PlayBeAttackedAnimation()
        {
            PlayAnimationState(_beAttackedStateName);
            PlayDamageSound();
            TryPlayDefenseGuardVfx();
        }

        internal void PlayDamageReactionAnimation()
        {
            // Timed multi-hit presentation has already played the shared hit cue.
            PlayAnimationState(_beAttackedStateName);
            TryPlayDefenseGuardVfx();
        }

        private void TryPlayDefenseGuardVfx()
        {
            if (!isActiveAndEnabled || !DefenseGuardVfx.UsesDefenseGuardVfx(_lastVisualCardId))
            {
                return;
            }

            if (_defenseGuardVfx == null)
            {
                _defenseGuardVfx = gameObject.AddComponent<DefenseGuardVfx>();
            }

            _defenseGuardVfx.Play(this);
        }

        public void PlayDamageSound()
        {
            // Every damaged occupant, including the master, uses the same impact sound.
            // Death follows this reaction and must not trigger another hit sound.
            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled) return;
            // AoE reactions in one frame share one audible cue instead of summing
            // identical waveforms. A hit on the next frame remains a separate cue.
            if (_lastCommonHitFrame == Time.frameCount && _lastCommonHitSource != null &&
                _lastCommonHitSource.isActiveAndEnabled) return;
            // Read the prefab as settings only; never instantiate an extra sound emitter.
            if (!_commonHitSettingsLoaded)
            {
                var settings = Resources.Load<GameObject>("Project333/Audio/Common/HitSoundSettings");
                _commonHitSettings = settings == null ? null : settings.GetComponent<AudioSource>();
                _commonHitSettingsLoaded = true;
            }
            if (_commonHitSettings == null && _commonUnitHitSound == null)
                _commonUnitHitSound = Resources.Load<AudioClip>("Project333/Audio/Common/UnitHit");
            var clip = _commonHitSettings != null ? _commonHitSettings.clip : _commonUnitHitSound;
            if (clip == null) return;
            PlayCharacterSound(clip, _commonHitSettings != null ? _commonHitSettings.volume : 0.52f);
            _lastCommonHitSource = _characterAudio;
            _lastCommonHitFrame = Time.frameCount;
        }

        public void PlayDeathAnimation()
        {
            _defenseGuardVfx?.Cancel();
            PlayAnimationState(_deathStateName);
            PlayGwangmaSound("GwangmaDeath", 0.48f);
            _deathPresentationStartedAt = Time.realtimeSinceStartup;
            if (_reviveAfterDeathCoroutine != null) StopCoroutine(_reviveAfterDeathCoroutine);
            if (isActiveAndEnabled)
                _reviveAfterDeathCoroutine = StartCoroutine(ReviveAfterDeathSequence(_lastVisualRuntimeId));
        }

        // 소생/Phoenix: after the full Death clip (plus a short hold) a unit that is still on this tile,
        // alive and revived stands back up in its passive pose. Real deaths are cleared by
        // the next render first (or are not alive), so they keep the Death pose until removal.
        private const float ReviveAfterDeathHoldSeconds = 0.45f;
        private float _deathPresentationStartedAt = float.NegativeInfinity;
        private Coroutine _reviveAfterDeathCoroutine;

        private IEnumerator ReviveAfterDeathSequence(string runtimeId)
        {
            yield return new WaitForSecondsRealtime(GetDeathAnimationDurationSeconds() + ReviveAfterDeathHoldSeconds);
            _reviveAfterDeathCoroutine = null;
            TryReviveFromDeathPresentation(runtimeId);
        }

        // 소생 consumed or Phoenix revived at least once; a removed (truly dead) occupant never reaches here.
        private static bool HasRevivedInPlace(OccupantState occupant) =>
            occupant.ReviveUsed || occupant.LastPhoenixRevivalTurnNumber >= 0;

        private bool IsDeathPresentationFinished() =>
            Time.realtimeSinceStartup - _deathPresentationStartedAt >=
            GetDeathAnimationDurationSeconds() + ReviveAfterDeathHoldSeconds;

        internal bool TryReviveFromDeathPresentation(string runtimeId)
        {
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (!_isDeathPresentation || occupant == null || !occupant.IsAlive || !HasRevivedInPlace(occupant) ||
                !string.Equals(occupant.RuntimeId, runtimeId, StringComparison.Ordinal) ||
                !string.Equals(_lastVisualRuntimeId, runtimeId, StringComparison.Ordinal))
                return false;
            // A lethal counterattack plays Death at the attack contact spot (no return); a unit that
            // revives there must stand back up on its own tile, not in front of the enemy (2026-11-24 fix).
            RestoreVisualLayout();
            ApplyPassiveAnimationState(occupant);
            return true;
        }

        public float GetIdleAnimationDurationSeconds()
        {
            return GetAnimationDurationSeconds(_idleStateName);
        }

        public float GetDrainedAnimationDurationSeconds()
        {
            return GetAnimationDurationSeconds(_drainedStateName);
        }

        public float GetRunAnimationDurationSeconds()
        {
            return GetAnimationDurationSeconds(_runStateName);
        }

        public float GetAttackAnimationDurationSeconds()
        {
            return GetAnimationDurationSeconds(_attackStateName);
        }

        public float GetBeAttackedAnimationDurationSeconds()
        {
            return GetAnimationDurationSeconds(_beAttackedStateName);
        }

        public float GetDeathAnimationDurationSeconds()
        {
            return GetAnimationDurationSeconds(_deathStateName);
        }

        public float PlayTransientSpriteEffect(IReadOnlyList<Sprite> frames, float framesPerSecond, Vector2 size)
        {
            if (frames == null || frames.Count == 0 || !UnityEngine.Application.isPlaying)
            {
                return 0f;
            }

            RestoreVisualLayout();
            EnsureRuntimeSpellEffectObjects();
            if (_spellEffectRoot == null || _spellEffectImage == null)
            {
                return 0f;
            }

            if (_spellEffectCoroutine != null)
            {
                StopCoroutine(_spellEffectCoroutine);
            }

            var resolvedSize = size == Vector2.zero ? _spellEffectSize : size;
            _spellEffectCoroutine = StartCoroutine(PlayTransientSpriteEffectSequence(frames, framesPerSecond, resolvedSize));
            return frames.Count / Mathf.Max(1f, framesPerSecond);
        }

        public void QueueFloatingValuePopup(int amount, bool isHealing, float delaySeconds = 0f, int stackIndex = 0,
            DamageType damageType = DamageType.None, bool isCritical = false)
        {
            if (!UnityEngine.Application.isPlaying || amount <= 0)
            {
                return;
            }

            StartCoroutine(PlayFloatingValuePopupSequence(amount, isHealing, delaySeconds, stackIndex, damageType,
                isCritical && !isHealing));
        }

        // 불굴 triggered (the unit stayed at HP 1): orange "불굴" text, shown with the hit (2026-11-27).
        public void QueueEndurePopup(float delaySeconds = 0f, int stackIndex = 0)
        {
            if (!UnityEngine.Application.isPlaying) return;
            StartCoroutine(PlayFloatingPopupSequence(After333Localization.T("battle.keyword_endure"), new Color(1f, 0.58f, 0.18f, 1f), false, delaySeconds,
                stackIndex + 1));
        }

        // A hit that landed but dealt no damage (defence, Sealbound...): grey "0", no hit sound.
        public void QueueBlockedPopup(float delaySeconds = 0f, int stackIndex = 0)
        {
            if (!UnityEngine.Application.isPlaying) return;
            StartCoroutine(PlayFloatingPopupSequence("0", _blockedPopupColor, false, delaySeconds, stackIndex,
                numeric: true, sizeMultiplier: 1f, isCritical: false));
        }

        internal static string FormatValuePopup(int amount, bool isHealing, bool isCritical = false) =>
            (isHealing ? "+" : "-") + amount.ToString() + (isCritical && !isHealing ? "!" : string.Empty);

        // 1x up to 5, growing linearly to 2x at 60+; 치명타 multiplies the result.
        internal static float ResolveValuePopupSizeMultiplier(int amount, bool isCritical)
        {
            var growth = Mathf.Clamp01((amount - ValuePopupSizeMinAmount) /
                (float)(ValuePopupSizeMaxAmount - ValuePopupSizeMinAmount));
            var size = 1f + ValuePopupMaxSizeBonus * growth;
            return isCritical ? size * ValuePopupCriticalSizeMultiplier : size;
        }

        internal Color ResolveValuePopupColor(bool isHealing, DamageType damageType, bool isCritical = false)
        {
            if (isHealing) return _healingPopupColor;
            if (isCritical) return _criticalPopupColor;
            switch (damageType)
            {
                case DamageType.Physical: return _physicalPopupColor;
                case DamageType.Magic: return _magicPopupColor;
                case DamageType.Fixed: return _fixedPopupColor;
                default: return _damagePopupColor;
            }
        }

        // Normalized time t (0..1) of a popup; returns scale, offset and alpha for that moment.
        internal static void EvaluateValuePopupMotion(float elapsed, float duration, float riseDistance, bool isHealing,
            int stackIndex, out float scale, out Vector2 offset, out float alpha, bool isCritical = false)
        {
            duration = Mathf.Max(0.05f, duration);
            var t = Mathf.Clamp01(elapsed / duration);
            // Pop-in punch: 0.3x -> 1.35x -> 1x during the first ValuePopupPunchSeconds.
            var punch = Mathf.Clamp01(elapsed / ValuePopupPunchSeconds);
            scale = punch < 0.45f
                ? Mathf.Lerp(0.3f, 1.35f, punch / 0.45f)
                : Mathf.Lerp(1.35f, 1f, (punch - 0.45f) / 0.55f);
            if (isHealing)
            {
                // Heal rises softly and keeps drifting up.
                offset = new Vector2(0f, riseDistance * 1.3f * (1f - Mathf.Pow(1f - t, 2f)));
            }
            else
            {
                // Damage hops up, then falls back a little; stacked hits drift left/right alternately.
                const float peakAt = 0.35f;
                var hop = t < peakAt
                    ? riseDistance * 1.25f * (1f - Mathf.Pow(1f - t / peakAt, 2f))
                    : riseDistance * 1.25f - riseDistance * 0.55f * Mathf.Pow((t - peakAt) / (1f - peakAt), 2f);
                var side = (stackIndex % 2 == 0 ? 1f : -1f) * riseDistance * 0.35f * t;
                offset = new Vector2(side, hop);
            }

            if (isCritical && elapsed < ValuePopupShakeSeconds)
            {
                // 치명타 shake: fast horizontal jitter that dies out over ValuePopupShakeSeconds.
                var decay = 1f - elapsed / ValuePopupShakeSeconds;
                offset += new Vector2(Mathf.Sin(elapsed * 70f) * riseDistance * 0.3f * decay,
                    Mathf.Cos(elapsed * 55f) * riseDistance * 0.12f * decay);
            }

            alpha = t <= ValuePopupHoldFraction ? 1f : 1f - (t - ValuePopupHoldFraction) / (1f - ValuePopupHoldFraction);
        }

        public void QueueInvinciblePopup(float delaySeconds = 0f, int stackIndex = 0)
        {
            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            StartCoroutine(PlayFloatingPopupSequence(
                After333Localization.T("battle.keyword_invincible"),
                new Color(1f, 0.82f, 0.2f, 1f),
                false,
                delaySeconds,
                stackIndex));
        }

        public static Image VisibleCardPreviewArtwork => s_previewOverlayRoot != null && s_previewOverlayRoot.gameObject.activeInHierarchy ? s_previewCardImage : null;
        public static RectTransform VisibleCardPreviewTooltip(bool influence)
        {
            if (VisibleCardPreviewArtwork == null) return null;
            var panels = influence ? PreviewInfluencePanels : PreviewTooltipPanels;
            foreach (var panel in panels) if (panel.Root != null && panel.Root.gameObject.activeInHierarchy) return panel.Root;
            return null;
        }

        public bool CanShowCurrentCardPreview()
        {
            return TryGetPreviewSprite(out _);
        }

        internal static CardFaceEffectDisplayFlags ResolveCardFaceEffectDisplayFlags(OccupantState occupant)
        {
            if (occupant == null)
            {
                return CardFaceEffectDisplayFlags.None;
            }

            var flags = CardFaceEffectDisplayFlags.None;
            if (occupant.IsErasure)
            {
                flags |= CardFaceEffectDisplayFlags.StrikethroughAll;
            }

            if (occupant.ReviveUsed && !occupant.HasGrantedRevive && ReviveRules.HasRevive(occupant.CardId))
            {
                flags |= CardFaceEffectDisplayFlags.StrikethroughRevive;
            }

            if (occupant.HasGrantedFlying)
            {
                flags |= CardFaceEffectDisplayFlags.GrantedFlying;
            }

            if (occupant.HasGrantedLifeSteal)
            {
                flags |= CardFaceEffectDisplayFlags.GrantedLifeSteal;
            }

            if (occupant.HasGrantedBerserker)
            {
                flags |= CardFaceEffectDisplayFlags.GrantedBerserker;
            }

            if (occupant.HasGrantedRevive && !occupant.ReviveUsed && !ReviveRules.HasRevive(occupant.CardId))
            {
                flags |= CardFaceEffectDisplayFlags.GrantedRevive;
            }

            return flags;
        }

        public bool TryShowCurrentCardPreview()
        {
            if (!TryGetPreviewSprite(out var previewSprite))
            {
                return false;
            }

            EnsurePreviewOverlay();
            if (s_previewOverlayRoot == null || s_previewCardImage == null)
            {
                return false;
            }

            var cardId = _tileView == null ? string.Empty : _tileView.CurrentOccupantCardId;
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            var effectDisplayFlags = ResolveCardFaceEffectDisplayFlags(occupant);
            s_previewCardImage.color = Color.white;
            CardLocalizedFaceOverlay.Apply(s_previewCardImage, cardId, previewSprite, effectDisplayFlags);
            s_previewCardImage.enabled = s_previewCardImage.sprite != null;
            s_previewOwner = this;
            _previewOccupantRuntimeId = _tileView.CurrentOccupantRuntimeId;
            ShowCurrentSpecialEffectTooltips();
            s_previewOverlayRoot.SetAsLastSibling();
            s_previewOverlayRoot.gameObject.SetActive(true);
            RefreshPreviewStats();
            return true;
        }

        public static bool IsAnyCardPreviewVisible =>
            s_previewOverlayRoot != null && s_previewOverlayRoot.gameObject.activeInHierarchy;

        public static void HideAnyActiveCardPreview()
        {
            if (s_previewOwner != null)
            {
                s_previewOwner.HideCurrentCardPreview();
                return;
            }

            if (s_previewOverlayRoot != null && s_previewOverlayRoot.gameObject.activeSelf)
            {
                s_previewOverlayRoot.gameObject.SetActive(false);
            }
        }

        public void HideCurrentCardPreview()
        {
            // Each tile shares one overlay. Releasing another tile must not close it.
            if (s_previewOwner != null && s_previewOwner != this)
            {
                return;
            }

            s_previewOwner = null;
            if (s_previewAttackText != null)
            {
                s_previewAttackText.text = string.Empty;
                s_previewAttackText.gameObject.SetActive(false);
            }

            if (s_previewHpText != null)
            {
                s_previewHpText.text = string.Empty;
                s_previewHpText.gameObject.SetActive(false);
            }

            if (s_previewCardImage != null)
            {
                CardLocalizedFaceOverlay.Clear(s_previewCardImage);
                s_previewCardImage.sprite = null;
                s_previewCardImage.enabled = false;
            }

            HideSpecialEffectTooltips();

            if (s_previewOverlayRoot != null)
            {
                s_previewOverlayRoot.gameObject.SetActive(false);
            }
        }

        [ContextMenu("Refresh")]
        public void Refresh()
        {
            RefreshCore(refreshStatusVfx: true, useFrameSpellPowerCache: false);
        }

        private void RefreshCore(bool refreshStatusVfx, bool useFrameSpellPowerCache = false)
        {
            RefreshOccupantVisual();
            RefreshFrozenBodyPause();
            RefreshPersistentMark();
            RefreshOccupantStats(useFrameSpellPowerCache);
            RefreshTrapStatusMarker();
            RefreshText();
            RefreshTileBackgroundHighlight();
            if (refreshStatusVfx)
            {
                RefreshDrainedStatusVfx();
                RefreshHidingStatusVfx();
                RefreshClosedDoorTrainingVfx();
                RefreshActionDebuffStatusVfx();
            }
            RefreshGroundShadow();
            TryPlayPendingSummonPulse();
        }

        private void RefreshGroundShadow()
        {
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (!isActiveAndEnabled || !UnityEngine.Application.isPlaying)
            {
                _groundShadow?.Hide();
                return;
            }

            if (_groundShadow == null)
            {
                if (!OccupantGroundShadow.Enabled || !_isVisualActive || occupant == null ||
                    _occupantVisualRoot == null || !_occupantVisualRoot.gameObject.activeInHierarchy)
                {
                    return;
                }

                _groundShadow = GetComponent<OccupantGroundShadow>();
                if (_groundShadow == null)
                {
                    _groundShadow = gameObject.AddComponent<OccupantGroundShadow>();
                }
            }

            var deathFade = 1f;
            if (_isDeathPresentation)
            {
                var deathDuration = Mathf.Max(0.25f, GetDeathAnimationDurationSeconds());
                var progress = Mathf.Clamp01((Time.realtimeSinceStartup - _deathPresentationStartedAt) / deathDuration);
                deathFade = progress <= 0.60f ? 1f : Mathf.Clamp01(1f - (progress - 0.60f) / 0.35f);
            }

            var visualKey = string.IsNullOrEmpty(_lastVisualControllerName) ? _lastVisualCardId : _lastVisualControllerName;
            _groundShadow.Refresh(
                occupant,
                _occupantVisualRoot,
                _occupantVisualCanvas,
                _occupantVisualImage,
                _isVisualActive,
                _isDeathPresentation,
                deathFade,
                visualKey,
                _responsiveTileWidth);
        }

        private void RefreshDrainedStatusVfx()
        {
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (!isActiveAndEnabled)
            {
                _drainedStatusVfx?.Cancel();
                return;
            }
            if (_drainedStatusVfx == null)
            {
                if (!UnityEngine.Application.isPlaying || !_isVisualActive || _isDeathPresentation ||
                    occupant == null || !occupant.IsDrained || !occupant.IsAlive || occupant.IsSealbound ||
                    (occupant.OwnerId == PlayerId.AI && occupant.IsHiding)) return;
                _drainedStatusVfx = GetComponent<DrainedStatusVfx>();
                if (_drainedStatusVfx == null) _drainedStatusVfx = gameObject.AddComponent<DrainedStatusVfx>();
            }
            _drainedStatusVfx.Refresh(occupant, _occupantVisualRoot, _occupantVisualImage,
                _isVisualActive, _isDeathPresentation);
        }

        // 폐관수련: meditation pose, darker body and green qi on the training Master.
        private void RefreshClosedDoorTrainingVfx()
        {
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (!isActiveAndEnabled)
            {
                _closedDoorTrainingVfx?.Cancel();
                return;
            }
            if (_closedDoorTrainingVfx == null)
            {
                if (!UnityEngine.Application.isPlaying || !_isVisualActive || _isDeathPresentation ||
                    occupant == null || !occupant.IsInClosedDoorTraining || !occupant.IsAlive) return;
                _closedDoorTrainingVfx = GetComponent<ClosedDoorTrainingVfx>();
                if (_closedDoorTrainingVfx == null) _closedDoorTrainingVfx = gameObject.AddComponent<ClosedDoorTrainingVfx>();
            }
            _closedDoorTrainingVfx.Refresh(occupant, _occupantVisualRoot, _occupantVisualImage,
                _isVisualActive, _isDeathPresentation);
        }

        // Hiding smoke is shown on both players' hidden units (user decision 2026-11-22).
        private void RefreshHidingStatusVfx()
        {
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (!isActiveAndEnabled)
            {
                _hidingStatusVfx?.Cancel();
            _closedDoorTrainingVfx?.Cancel();
                return;
            }
            if (_hidingStatusVfx == null)
            {
                if (!UnityEngine.Application.isPlaying || !_isVisualActive || _isDeathPresentation ||
                    occupant == null || !occupant.IsHiding || !occupant.IsAlive) return;
                _hidingStatusVfx = GetComponent<HidingStatusVfx>();
                if (_hidingStatusVfx == null) _hidingStatusVfx = gameObject.AddComponent<HidingStatusVfx>();
            }
            _hidingStatusVfx.Refresh(occupant, _occupantVisualRoot, _occupantVisualImage,
                _isVisualActive, _isDeathPresentation);
        }

        private void RefreshActionDebuffStatusVfx()
        {
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (!isActiveAndEnabled)
            {
                _actionDebuffStatusVfx?.Cancel();
                return;
            }
            if (_actionDebuffStatusVfx == null)
            {
                if (!UnityEngine.Application.isPlaying || !_isVisualActive || _isDeathPresentation ||
                    occupant == null || (!occupant.IsStunned && !occupant.IsFrozen) || !occupant.IsAlive ||
                    (occupant.OwnerId == PlayerId.AI && occupant.IsHiding)) return;
                _actionDebuffStatusVfx = GetComponent<ActionDebuffStatusVfx>();
                if (_actionDebuffStatusVfx == null)
                    _actionDebuffStatusVfx = gameObject.AddComponent<ActionDebuffStatusVfx>();
            }
            _actionDebuffStatusVfx.Refresh(occupant, _occupantVisualRoot, _occupantVisualImage,
                _isVisualActive, _isDeathPresentation, _lastVisualControllerName, _lastVisualCardId,
                FindTileBackgroundRect(), _occupantStatRoot);
        }

        private bool ShouldPauseFrozenBody()
        {
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            return UnityEngine.Application.isPlaying && isActiveAndEnabled && !_isBindingVisual &&
                _isVisualActive && !_isDeathPresentation && occupant != null && occupant.IsAlive &&
                occupant.IsFrozen && !(occupant.OwnerId == PlayerId.AI && occupant.IsHiding) &&
                string.Equals(occupant.RuntimeId, _lastVisualRuntimeId, StringComparison.Ordinal) &&
                _occupantVisualRoot != null && _occupantVisualRoot.gameObject.activeInHierarchy;
        }

        private void RefreshFrozenBodyPause()
        {
            var animator = _occupantVisualAnimator;
            var shouldPause = ShouldPauseFrozenBody();
            if (shouldPause) _frozenHoldRuntimeId = _lastVisualRuntimeId;
            if (!shouldPause || animator == null || !animator.isActiveAndEnabled ||
                animator.runtimeAnimatorController == null)
            {
                ReleaseFrozenBodyPause();
                if (!shouldPause) RestorePassivePoseAfterThaw();
                return;
            }
            if (_isFrozenBodyPaused &&
                (_frozenBodyAnimator != animator || _frozenBodyController != animator.runtimeAnimatorController ||
                 !string.Equals(_frozenBodyRuntimeId, _lastVisualRuntimeId, StringComparison.Ordinal)))
                ReleaseFrozenBodyPause();
            if (!_isFrozenBodyPaused)
            {
                _frozenBodyAnimator = animator;
                _frozenBodyController = animator.runtimeAnimatorController;
                _frozenBodyRuntimeId = _lastVisualRuntimeId;
                _frozenBodyPreviousSpeed = animator.speed;
                _isFrozenBodyPaused = true;
            }
            animator.speed = 0f;
        }

        /// <summary>
        /// Freeze holds whatever pose was playing (e.g. a melee attacker's Run back, Attack or
        /// BeAttacked when a counter freezes it) and drops Idle/Run/hit requests meanwhile. When the
        /// same body thaws, resuming that held state would leave Run looping or a one-shot stuck on
        /// its last frame, so the passive pose (Idle, or Drained) is applied instead. A body that was
        /// already holding its passive loop keeps resuming from the held frame.
        /// </summary>
        private void RestorePassivePoseAfterThaw()
        {
            if (_frozenHoldRuntimeId == null) return;
            // Transient conditions: keep the marker and restore once the view is usable again.
            if (!isActiveAndEnabled || _isBindingVisual) return;
            var heldRuntimeId = _frozenHoldRuntimeId;
            _frozenHoldRuntimeId = null;
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (!_isVisualActive || _isDeathPresentation || occupant == null || !occupant.IsAlive ||
                !string.Equals(occupant.RuntimeId, heldRuntimeId, StringComparison.Ordinal) ||
                !string.Equals(_lastVisualRuntimeId, heldRuntimeId, StringComparison.Ordinal))
            {
                return; // Died, rebound or replaced: those paths choose their own pose.
            }

            // A held Idle/Drained loop simply continues from its frozen frame without rewinding.
            var passiveStateName = occupant.IsDrained ? _drainedStateName : _idleStateName;
            if (string.Equals(_lastPlayedStateName, passiveStateName, StringComparison.OrdinalIgnoreCase)) return;
            ApplyPassiveAnimationState(occupant);
        }

        private bool IsTransientCombatAnimationState(string stateName) =>
            string.Equals(stateName, _attackStateName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(stateName, _beAttackedStateName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(stateName, _runStateName, StringComparison.OrdinalIgnoreCase);

        // Defensive safeguard: if a living, non-frozen occupant ever remains on a completed non-looping
        // combat clip (Attack/BeAttacked/Run) after all combat presentations have ended, restore its passive pose.
        private void RecoverStuckTransientCombatAnimation()
        {
            if (!UnityEngine.Application.isPlaying || !_isVisualActive || _isDeathPresentation ||
                _scanReturnCoroutine != null || ShouldPauseFrozenBody() ||
                _battleBootstrapper == null || _battleBootstrapper.HasActiveCombatPresentation ||
                !IsTransientCombatAnimationState(_lastPlayedStateName))
            {
                return;
            }

            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (occupant == null || !occupant.IsAlive ||
                !string.Equals(occupant.RuntimeId, _lastVisualRuntimeId, StringComparison.Ordinal))
            {
                return;
            }

            var minHoldSeconds = Mathf.Max(0.5f, GetAnimationDurationSeconds(_lastPlayedStateName) + StuckTransientCombatGraceSeconds);
            if (Time.realtimeSinceStartup - _lastAnimationPlayedAt < minHoldSeconds)
            {
                return;
            }

            RestoreVisualLayout();
            ApplyPassiveAnimationState(occupant);
        }

        private void ReleaseFrozenBodyPause()
        {
            if (_isFrozenBodyPaused && _frozenBodyAnimator != null)
                _frozenBodyAnimator.speed = _frozenBodyPreviousSpeed;
            _isFrozenBodyPaused = false;
            _frozenBodyAnimator = null;
            _frozenBodyController = null;
            _frozenBodyRuntimeId = null;
        }

        private void RefreshText()
        {
            if (_text == null)
            {
                return;
            }

            var resolvedContent = _isOccupied || !string.IsNullOrWhiteSpace(_content)
                ? _content
                : _emptyContent;

            var highlightState = _tileView == null ? BattleHighlightState.None : _tileView.HighlightState;
            var currentLanguage = After333Localization.CurrentLanguage;
            var textInputsChanged =
                !_textCacheValid ||
                _cachedTextOccupied != _isOccupied ||
                _cachedTextHighlightState != highlightState ||
                _cachedTextLanguage != currentLanguage ||
                !string.Equals(_cachedTextTitle, _title, StringComparison.Ordinal) ||
                !string.Equals(_cachedTextResolvedContent, resolvedContent, StringComparison.Ordinal);

            if (textInputsChanged)
            {
                var highlightLabel = BattleUiFormatter.FormatHighlightLabel(highlightState);
                var renderedText = BattleRichTextStyler.StyleTile(_title, resolvedContent, highlightLabel, _isOccupied);

                if (_lastRenderedText != renderedText)
                {
                    _text.text = renderedText;
                    _lastRenderedText = renderedText;
                }

                _textCacheValid = true;
                _cachedTextTitle = _title;
                _cachedTextResolvedContent = resolvedContent;
                _cachedTextOccupied = _isOccupied;
                _cachedTextHighlightState = highlightState;
                _cachedTextLanguage = currentLanguage;
            }

            if (_lastHighlightState != highlightState)
            {
                _lastHighlightState = highlightState;
            }

            UpdateTextVisibility(_isVisualActive);
        }

        private void RefreshOccupantVisual()
        {
            _isHiddenUntilBoardVisualLoads = false;
            if (!_showOccupantVisual && !_showOccupantStats)
            {
                ClearVisual();
                UpdateTextVisibility(false);
                return;
            }

            var occupantCardId = _tileView == null ? string.Empty : _tileView.CurrentOccupantCardId;
            var occupantRuntimeId = _tileView == null ? string.Empty : _tileView.CurrentOccupantRuntimeId;

            if (!_isOccupied || string.IsNullOrWhiteSpace(occupantCardId) || string.IsNullOrWhiteSpace(occupantRuntimeId))
            {
                ClearVisual();
                UpdateTextVisibility(false);
                return;
            }

            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            var weaponVisualKey = ResolveMasterWeaponVisualKey(occupant);

            // Fast path for steady-state occupied tiles during Play Mode: avoids per-frame
            // asset/weapon/Canvas/SpriteRenderer re-checks across all 20 board tiles.
            if (UnityEngine.Application.isPlaying &&
                _isVisualActive &&
                !_isDeathPresentation &&
                occupant != null &&
                _occupantVisualRoot != null &&
                _occupantVisualRoot.gameObject.activeSelf &&
                _occupantVisualImage != null &&
                _occupantVisualAnimator != null &&
                string.IsNullOrEmpty(_pendingBoardVisualCardId) &&
                string.IsNullOrEmpty(_pendingMasterWeaponVisualKey) &&
                _lastVisualWasDrained == occupant.IsDrained &&
                string.Equals(_lastVisualCardId, occupantCardId, StringComparison.Ordinal) &&
                string.Equals(_lastVisualRuntimeId, occupantRuntimeId, StringComparison.Ordinal) &&
                string.Equals(_lastVisualWeaponKey, weaponVisualKey, StringComparison.Ordinal))
            {
                ApplyDrainedVisualBrightness(occupant.IsDrained);
                UpdateTextVisibility(true);
                return;
            }

            AutoAssignBootstrapper();
            EnsureRuntimeVisualObjects();
            AutoAssignVisualReferences();

            if (_occupantVisualRoot == null || _occupantVisualImage == null || _occupantVisualAnimator == null)
            {
                UpdateTextVisibility(false);
                return;
            }

            EnsureOccupantVisualCanvas();

            CardDefinitionAsset cardAsset = null;
            var hasCardAsset = _battleBootstrapper != null &&
                               _battleBootstrapper.TryGetCardDefinitionAsset(occupantCardId, out cardAsset);

            // 2026-12-11 (CC-20261211-03/04): in Play the unit's sheets load in the background. User decision:
            // a unit is not drawn at all (no stand-in card picture) until they are ready; the tile then redraws.
            Sprite boardSprite = null;
            RuntimeAnimatorController boardAnimatorController = null;
            if (hasCardAsset && cardAsset != null)
            {
                if (!UnityEngine.Application.isPlaying)
                {
                    boardSprite = cardAsset.BoardSprite;
                    boardAnimatorController = cardAsset.BoardAnimatorController;
                }
                else if (!cardAsset.TryGetLoadedBoardVisuals(out boardSprite, out boardAnimatorController))
                {
                    RequestBoardVisualLoad(occupantCardId);
                    // A load that completed inside the request is picked up here.
                    if (!cardAsset.TryGetLoadedBoardVisuals(out boardSprite, out boardAnimatorController))
                    {
                        _isHiddenUntilBoardVisualLoads = true;
                        ClearVisual();
                        SetStatBarActive(false);
                        UpdateTextVisibility(false);
                        return;
                    }
                }
            }

            if (boardSprite == null && CardArtworkLibrary.TryGetArtwork(occupantCardId, out var fallbackArtwork))
            {
                boardSprite = fallbackArtwork;
            }

            if (boardSprite == null)
            {
                boardSprite = GetFallbackOccupantSprite(occupant);
            }

            TryApplyMasterWeaponVisual(occupant, ref boardSprite, ref boardAnimatorController);

            var hasVisual = boardSprite != null || boardAnimatorController != null || _showOccupantStats;

            if (!hasVisual)
            {
                ClearVisual();
                UpdateTextVisibility(false);
                return;
            }

            var shouldRebind =
                !_isVisualActive ||
                _lastVisualCardId != occupantCardId ||
                _lastVisualRuntimeId != occupantRuntimeId ||
                _lastVisualSprite != boardSprite ||
                _lastVisualController != boardAnimatorController;

            SetVisualActive(true);

            if (shouldRebind)
            {
                _isVisualAlreadyCleared = false;
                _lastVisualCardId = occupantCardId;
                _lastVisualRuntimeId = occupantRuntimeId;
                _lastVisualWeaponKey = weaponVisualKey;
                _lastVisualSprite = boardSprite;
                _lastVisualController = boardAnimatorController;
                _lastVisualControllerName = boardAnimatorController == null ? string.Empty : boardAnimatorController.name;
                BindVisual(boardSprite, boardAnimatorController, occupant);
                _isVisualActive = true;
            }
            else
            {
                _lastVisualWeaponKey = weaponVisualKey;
                if (_isDeathPresentation && occupant.IsAlive && HasRevivedInPlace(occupant) && IsDeathPresentationFinished())
                {
                    // A render that arrives after the Death clip finishes restores a revived (소생) unit.
                    TryReviveFromDeathPresentation(occupantRuntimeId);
                }
                else if (!_isDeathPresentation && _lastVisualWasDrained != occupant.IsDrained && !ShouldPauseFrozenBody())
                {
                    ApplyPassiveAnimationState(occupant);
                }
            }

            ApplyDrainedVisualBrightness(occupant.IsDrained);

            UpdateTextVisibility(true);
        }

        private void RefreshOccupantStats(bool useFrameSpellPowerCache = false)
        {
            if (!_showOccupantStats || _isHiddenUntilBoardVisualLoads)
            {
                SetStatBarActive(false);
                return;
            }

            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (!_isOccupied || occupant == null)
            {
                SetStatBarActive(false);
                return;
            }

            if (_occupantVisualRoot == null)
            {
                EnsureRuntimeVisualObjects();
            }
            EnsureRuntimeStatObjects();

            if (_occupantStatRoot == null)
            {
                return;
            }

            BindStatBar(occupant, useFrameSpellPowerCache);
            SetStatBarActive(true);
        }

        private void RefreshTrapStatusMarker()
        {
            var occupant = _tileView?.CurrentOccupant;
            var battle = _battleBootstrapper?.CurrentBattleState;
            var count = _showOccupantStats && _isOccupied && occupant != null && occupant.Kind == OccupantKind.Master &&
                        battle != null && _occupantStatRoot != null
                ? battle.GetArmedTrapCount(occupant.OwnerId) : 0;
            if (count <= 0) { _trapStatusMarker?.Present(0, null); return; }
            if (_trapStatusMarker == null)
            {
                var markerObject = new GameObject("TrapStatusMarker", typeof(RectTransform), typeof(TrapStatusMarker));
                markerObject.transform.SetParent(_occupantStatRoot, false);
                _trapStatusMarker = markerObject.GetComponent<TrapStatusMarker>();
            }
            _trapStatusMarker.Present(count, _occupantStatHpText != null ? _occupantStatHpText.font : _occupantStatFontOverride);
        }

        private void RefreshPersistentMark()
        {
            if (!TryShouldShowCheonraJimangMark())
            {
                SetPersistentMarkActive(false);
                return;
            }

            EnsureRuntimePersistentMarkObjects();
            if (_persistentMarkRoot == null || _persistentMarkImage == null)
            {
                return;
            }

            var netFrames = GetCheonraJimangNetFrames();
            _persistentMarkUsesUnitCell = netFrames.Length > 0;
            var markSprite = _persistentMarkUsesUnitCell
                ? netFrames[Mathf.FloorToInt(Time.unscaledTime * CheonraJimangNetFramesPerSecond) % netFrames.Length]
                : GetCheonraJimangMarkSprite();
            if (markSprite == null)
            {
                SetPersistentMarkActive(false);
                return;
            }

            if (_persistentMarkImage.sprite != markSprite)
            {
                _persistentMarkImage.sprite = markSprite;
            }

            if (!_persistentMarkImage.enabled)
            {
                _persistentMarkImage.enabled = true;
            }

            ApplyPersistentMarkLayout();
            SetPersistentMarkActive(true);
        }

        private void BindVisual(Sprite boardSprite, RuntimeAnimatorController boardAnimatorController, OccupantState occupant)
        {
            if (_occupantVisualImage == null || _occupantVisualAnimator == null)
            {
                return;
            }

            ReleaseFrozenBodyPause();
            _actionDebuffStatusVfx?.Cancel();
            _isBindingVisual = true;
            _isDeathPresentation = false;
            StopCharacterSound();
            // Release the previous controller before setting the incoming occupant sprite.
            // Animator teardown can restore its old sprite when the new controller has no states.
            _occupantVisualAnimator.runtimeAnimatorController = null;
            EnsureOccupantVisualSpriteRenderer();
            _occupantVisualImage.sprite = boardSprite;
            _occupantVisualImage.enabled = boardSprite != null;
            if (_occupantVisualSpriteRenderer != null)
            {
                _occupantVisualSpriteRenderer.sprite = boardSprite;
            }

            _occupantVisualAnimator.runtimeAnimatorController = boardAnimatorController;
            _occupantVisualAnimator.enabled = boardAnimatorController != null;
            _occupantVisualAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _blueDragonUsesScaledMotion = false;
            RestoreVisualLayout();

            if (boardAnimatorController != null)
            {
                _occupantVisualAnimator.Rebind();

                if (_occupantVisualAnimator.isActiveAndEnabled)
                {
                    _occupantVisualAnimator.Update(0f);
                }

                ApplyPassiveAnimationState(occupant);
            }
            else
            {
                _activeSpriteSequence = null;
                _activeSequenceFrameIndex = 0;
                _activeSequenceFrameTimer = 0f;
            }
            _isBindingVisual = false;
        }

        private void ApplyPassiveAnimationState(OccupantState occupant)
        {
            // Preserve the marker of the state actually playing while frozen.
            if (ShouldPauseFrozenBody()) return;
            if (_scanReturnCoroutine != null && occupant != null && occupant.IsAlive &&
                !occupant.IsDrained && occupant.RuntimeId == _scanRuntimeId)
            {
                return;
            }
            _lastVisualWasDrained = occupant != null && occupant.IsDrained;

            if (_lastVisualWasDrained)
            {
                PlayDrainedAnimation();
                return;
            }

            PlayIdleAnimation();
        }

        private void BindStatBar(OccupantState occupant, bool useFrameSpellPowerCache = false)
        {
            if (_occupantStatHeartImage == null || _occupantStatHpText == null || _occupantStatAttackTypeImage == null || _occupantStatAttackText == null)
            {
                return;
            }

            var shouldUseSuppressedStatColors = occupant.IsDrained || occupant.IsErasure || occupant.IsSealbound;
            var barColor = shouldUseSuppressedStatColors
                ? _occupantStatErasureBarColor
                : _occupantStatBarColor;
            var textColor = shouldUseSuppressedStatColors
                ? _occupantStatErasureTextColor
                : _occupantStatTextColor;
            var iconColor = shouldUseSuppressedStatColors
                ? _occupantStatErasureIconColor
                : _occupantStatIconColor;
            var attackIconColor = shouldUseSuppressedStatColors
                ? _occupantStatErasureIconColor
                : GetAttackIconColor(occupant.DamageType);

            var hp = _hasTutorialHpOverride
                ? _tutorialOverrideHp
                : (_presentedHpRuntimeId != null &&
                string.Equals(_presentedHpRuntimeId, occupant.RuntimeId, StringComparison.Ordinal) &&
                string.Equals(_presentedHpRuntimeId, VisualRuntimeId, StringComparison.Ordinal) &&
                string.Equals(_presentedHpRuntimeId, _tileView?.CurrentOccupantRuntimeId, StringComparison.Ordinal)
                ? _presentedHp : occupant.CurrentHp);
            var clampedHp = Mathf.Max(0, hp);
            var effectiveMaxHp = Mathf.Max(1, occupant.MaxHp);
            var baselineAttack = Mathf.Max(0, occupant.OriginalAttack);

            var battleState = _attackIndicatorBattleState;
            if (battleState == null)
            {
                AutoAssignBootstrapper();
                battleState = _battleBootstrapper == null ? null : _battleBootstrapper.CurrentBattleState;
            }

            var isSpellPowerAmplified = false;
            var attackValue = _presentedAttackRuntimeId != null &&
                string.Equals(_presentedAttackRuntimeId, occupant.RuntimeId, StringComparison.Ordinal) &&
                string.Equals(_presentedAttackRuntimeId, VisualRuntimeId, StringComparison.Ordinal) &&
                string.Equals(_presentedAttackRuntimeId, _tileView?.CurrentOccupantRuntimeId, StringComparison.Ordinal)
                ? _presentedAttack
                : ResolveOccupantAttackStatValue(
                    occupant,
                    battleState,
                    out isSpellPowerAmplified,
                    useFrameSpellPowerCache || s_boardPresentSpellPowerScopeDepth > 0);
            var resolvedHpTextColor = _hasTutorialHpOverride && _tutorialHpGoldHighlight
                ? TutorialAssistGoldColor
                : ResolveOccupantHpStatColor(
                    clampedHp,
                    effectiveMaxHp,
                    shouldUseSuppressedStatColors,
                    _occupantStatTextColor,
                    _occupantStatErasureTextColor);
            if (_hasTutorialHpOverride && _tutorialHpGoldHighlight)
            {
                iconColor = TutorialAssistGoldColor;
            }
            var resolvedAttackTextColor = ResolveOccupantAttackStatColor(
                attackValue,
                baselineAttack,
                isSpellPowerAmplified,
                shouldUseSuppressedStatColors,
                _occupantStatTextColor,
                _occupantStatErasureTextColor);

            var hasPhysicalDefense = _showDefenseIcons && occupant.EffectivePhysicalDefense > 0;
            var hasMagicDefense = _showDefenseIcons && occupant.EffectiveMagicDefense > 0;
            var weaponDurability = occupant.Kind == OccupantKind.Master && occupant.HasEquippedWeapon
                ? occupant.EquippedWeaponDurability
                : 0;
            ResolveDisplayedStatusDurations(
                occupant,
                out var stunTurns,
                out var freezeTurns,
                out var sealTurns,
                out var closedDoorTurns);
            var isAttackReadyVisible = _showAttackReadyIndicator &&
                OccupantAttackReadiness.ShouldShow(_attackIndicatorBattleState, occupant);
            var hasAnyTimedStatus = stunTurns > 0 || freezeTurns > 0 || sealTurns > 0 || closedDoorTurns > 0;
            var attackReadyForLayout = hasAnyTimedStatus && isAttackReadyVisible;
            var facingScaleX = GetOccupantFacingScaleX();
            var responsiveTileScale = GetResponsiveTileScale();

            var statBarChanged =
                !_statBarCacheValid ||
                _cachedStatBarHp != clampedHp ||
                _cachedStatBarMaxHp != effectiveMaxHp ||
                _cachedStatBarAttack != attackValue ||
                _cachedStatBarBaselineAttack != baselineAttack ||
                _cachedStatBarSpellPowerAmplified != isSpellPowerAmplified ||
                _cachedStatBarSuppressed != shouldUseSuppressedStatColors ||
                _cachedStatBarHpTextColor != resolvedHpTextColor ||
                _cachedStatBarAttackTextColor != resolvedAttackTextColor ||
                _cachedStatBarAttackType != occupant.AttackType ||
                _cachedStatBarDamageType != occupant.DamageType ||
                _cachedStatBarWeaponDurability != weaponDurability ||
                _cachedStatBarWeaponDurabilityObj != _weaponDurabilityText ||
                _cachedStatBarHasPhysDef != hasPhysicalDefense ||
                _cachedStatBarHasMagDef != hasMagicDefense ||
                _cachedStatBarPhysIconObj != _physicalDefenseIcon ||
                _cachedStatBarMagIconObj != _magicDefenseIcon ||
                _cachedStatBarStunTurns != stunTurns ||
                _cachedStatBarFreezeTurns != freezeTurns ||
                _cachedStatBarSealTurns != sealTurns ||
                _cachedStatBarClosedDoorTurns != closedDoorTurns ||
                _cachedStatBarAttackReadyForLayout != attackReadyForLayout ||
                !Mathf.Approximately(_cachedStatBarFacingScaleX, facingScaleX) ||
                !Mathf.Approximately(_cachedStatBarResponsiveTileScale, responsiveTileScale) ||
                !Mathf.Approximately(_cachedStatBarVisualScaleMultiplier, _occupantVisualScaleMultiplier) ||
                _cachedStatBarOffset != _occupantStatBarOffset ||
                _cachedStatBarSize != _occupantStatBarSize ||
                _cachedStatBarIconSize != _occupantStatIconSize ||
                !Mathf.Approximately(_cachedStatBarFontSize, _occupantStatFontSize) ||
                _cachedStatBarShowAttackReadyIndicator != _showAttackReadyIndicator ||
                !Mathf.Approximately(_cachedStatBarAttackReadyIndicatorSize, _attackReadyIndicatorSize) ||
                _cachedStatBarDefenseIconSize != _defenseIconSize ||
                !Mathf.Approximately(_cachedStatBarDefenseIconOverlap, _defenseIconOverlap) ||
                !Mathf.Approximately(_cachedStatBarDefenseIconMaxBarGrowth, _defenseIconMaxBarGrowth) ||
                _cachedStatBarFontOverride != _occupantStatFontOverride ||
                _cachedStatBarColor != barColor ||
                _cachedStatBarTutorialHpOverride != _hasTutorialHpOverride ||
                _cachedStatBarTutorialOverrideHp != _tutorialOverrideHp ||
                _cachedStatBarTutorialHpGoldHighlight != _tutorialHpGoldHighlight;

            if (statBarChanged)
            {
                var heartSprite = GetHeartIconSprite();
                if (_occupantStatHeartImage.sprite != heartSprite)
                {
                    _occupantStatHeartImage.sprite = heartSprite;
                }

                var attackSprite = GetAttackIconSprite(occupant.AttackType, occupant.DamageType);
                if (_occupantStatAttackTypeImage.sprite != attackSprite)
                {
                    _occupantStatAttackTypeImage.sprite = attackSprite;
                }

                var hpText = clampedHp.ToString();
                if (!string.Equals(_occupantStatHpText.text, hpText, StringComparison.Ordinal))
                {
                    _occupantStatHpText.text = hpText;
                }

                var attackText = attackValue.ToString();
                if (!string.Equals(_occupantStatAttackText.text, attackText, StringComparison.Ordinal))
                {
                    _occupantStatAttackText.text = attackText;
                }

                RefreshDefenseIconState(occupant);
                RefreshWeaponDurabilityState(occupant);
                RefreshStatusDurationState(stunTurns, freezeTurns, sealTurns, closedDoorTurns);
                ApplyStatBarLayout(barColor, isAttackReadyVisible);

                if (_occupantStatHeartImage.color != iconColor)
                {
                    _occupantStatHeartImage.color = iconColor;
                }

                ApplyDefenseIconColor(shouldUseSuppressedStatColors);
                ApplyWeaponDurabilityColor(occupant);

                if (_occupantStatAttackTypeImage.color != attackIconColor)
                {
                    _occupantStatAttackTypeImage.color = attackIconColor;
                }

                if (_occupantStatHpText.color != resolvedHpTextColor)
                {
                    _occupantStatHpText.color = resolvedHpTextColor;
                }

                if (_occupantStatAttackText.color != resolvedAttackTextColor)
                {
                    _occupantStatAttackText.color = resolvedAttackTextColor;
                }

                _statBarCacheValid = true;
                _cachedStatBarHp = clampedHp;
                _cachedStatBarMaxHp = effectiveMaxHp;
                _cachedStatBarAttack = attackValue;
                _cachedStatBarBaselineAttack = baselineAttack;
                _cachedStatBarSpellPowerAmplified = isSpellPowerAmplified;
                _cachedStatBarSuppressed = shouldUseSuppressedStatColors;
                _cachedStatBarHpTextColor = resolvedHpTextColor;
                _cachedStatBarAttackTextColor = resolvedAttackTextColor;
                _cachedStatBarAttackType = occupant.AttackType;
                _cachedStatBarDamageType = occupant.DamageType;
                _cachedStatBarWeaponDurability = weaponDurability;
                _cachedStatBarWeaponDurabilityObj = _weaponDurabilityText;
                _cachedStatBarHasPhysDef = hasPhysicalDefense;
                _cachedStatBarHasMagDef = hasMagicDefense;
                _cachedStatBarPhysIconObj = _physicalDefenseIcon;
                _cachedStatBarMagIconObj = _magicDefenseIcon;
                _cachedStatBarStunTurns = stunTurns;
                _cachedStatBarFreezeTurns = freezeTurns;
                _cachedStatBarSealTurns = sealTurns;
                _cachedStatBarClosedDoorTurns = closedDoorTurns;
                _cachedStatBarTutorialHpOverride = _hasTutorialHpOverride;
                _cachedStatBarTutorialOverrideHp = _tutorialOverrideHp;
                _cachedStatBarTutorialHpGoldHighlight = _tutorialHpGoldHighlight;
                _cachedStatBarAttackReadyForLayout = attackReadyForLayout;
                _cachedStatBarFacingScaleX = facingScaleX;
                _cachedStatBarResponsiveTileScale = responsiveTileScale;
                _cachedStatBarVisualScaleMultiplier = _occupantVisualScaleMultiplier;
                _cachedStatBarOffset = _occupantStatBarOffset;
                _cachedStatBarSize = _occupantStatBarSize;
                _cachedStatBarIconSize = _occupantStatIconSize;
                _cachedStatBarFontSize = _occupantStatFontSize;
                _cachedStatBarShowAttackReadyIndicator = _showAttackReadyIndicator;
                _cachedStatBarAttackReadyIndicatorSize = _attackReadyIndicatorSize;
                _cachedStatBarDefenseIconSize = _defenseIconSize;
                _cachedStatBarDefenseIconOverlap = _defenseIconOverlap;
                _cachedStatBarDefenseIconMaxBarGrowth = _defenseIconMaxBarGrowth;
                _cachedStatBarFontOverride = _occupantStatFontOverride;
                _cachedStatBarColor = barColor;
            }

            SetAttackReadyIndicatorActive(isAttackReadyVisible);
            SetHuanShuStatusIconActive(
                _showHuanShuStatusIcon && occupant.IsUnderHuanShu);
        }

        private static BattleState s_cachedSpellPowerBattleState;
        private static int s_cachedSpellPowerFrame = -1;
        private static bool s_hasCachedPlayerSpellPower;
        private static int s_cachedPlayerSpellPower;
        private static bool s_hasCachedAiSpellPower;
        private static int s_cachedAiSpellPower;
        private static int s_boardPresentSpellPowerScopeDepth;

        internal static int SpellPowerScanCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetSpellPowerCacheForTests()
        {
            s_cachedSpellPowerBattleState = null;
            s_cachedSpellPowerFrame = -1;
            s_hasCachedPlayerSpellPower = false;
            s_cachedPlayerSpellPower = 0;
            s_hasCachedAiSpellPower = false;
            s_cachedAiSpellPower = 0;
            s_boardPresentSpellPowerScopeDepth = 0;
            SpellPowerScanCount = 0;
        }

        internal static void BeginBoardPresentSpellPowerScope(BattleState battleState)
        {
            s_boardPresentSpellPowerScopeDepth++;
            s_cachedSpellPowerBattleState = battleState;
            s_cachedSpellPowerFrame = Time.frameCount;
            s_hasCachedPlayerSpellPower = false;
            s_hasCachedAiSpellPower = false;
        }

        internal static void EndBoardPresentSpellPowerScope()
        {
            if (s_boardPresentSpellPowerScopeDepth > 0)
            {
                s_boardPresentSpellPowerScopeDepth--;
            }
        }

        private static int ResolveSpellPowerTotal(BattleState battleState, PlayerId ownerId, bool useFrameCache)
        {
            if (!useFrameCache)
            {
                SpellPowerScanCount++;
                return Project333.Runtime.Application.Services.SpellPowerRules.GetTotal(battleState, ownerId);
            }

            var frame = Time.frameCount;
            if (!ReferenceEquals(s_cachedSpellPowerBattleState, battleState) || s_cachedSpellPowerFrame != frame)
            {
                s_cachedSpellPowerBattleState = battleState;
                s_cachedSpellPowerFrame = frame;
                s_hasCachedPlayerSpellPower = false;
                s_hasCachedAiSpellPower = false;
            }

            if (ownerId == PlayerId.Player)
            {
                if (!s_hasCachedPlayerSpellPower)
                {
                    SpellPowerScanCount++;
                    s_cachedPlayerSpellPower = Project333.Runtime.Application.Services.SpellPowerRules.GetTotal(battleState, PlayerId.Player);
                    s_hasCachedPlayerSpellPower = true;
                }

                return s_cachedPlayerSpellPower;
            }

            if (!s_hasCachedAiSpellPower)
            {
                SpellPowerScanCount++;
                s_cachedAiSpellPower = Project333.Runtime.Application.Services.SpellPowerRules.GetTotal(battleState, PlayerId.AI);
                s_hasCachedAiSpellPower = true;
            }

            return s_cachedAiSpellPower;
        }

        private static int ResolveOccupantAttackStatValue(
            OccupantState occupant,
            BattleState battleState,
            out bool isSpellPowerAmplified,
            bool useFrameSpellPowerCache = false)
        {
            isSpellPowerAmplified = false;
            if (occupant == null)
            {
                return 0;
            }

            var baseAttack = Mathf.Max(0, occupant.Attack);
            if (battleState != null &&
                occupant.Kind == OccupantKind.Unit &&
                occupant.MaxAttacksPerTurn > 0 &&
                baseAttack > 0 &&
                occupant.DamageType == DamageType.Magic &&
                (occupant.AttackType == AttackType.Melee || occupant.AttackType == AttackType.Ranged) &&
                !occupant.IsDrained &&
                !occupant.IsSealbound)
            {
                var spellPower = ResolveSpellPowerTotal(battleState, occupant.OwnerId, useFrameSpellPowerCache);
                if (spellPower > 0)
                {
                    isSpellPowerAmplified = true;
                    return baseAttack + spellPower;
                }
            }

            return baseAttack;
        }

        public static Color ResolveOccupantAttackStatColor(
            int displayedAttack,
            int baselineAttack,
            bool isSpellPowerAmplified,
            bool isSuppressed,
            Color normalColor,
            Color suppressedColor)
        {
            if (isSuppressed)
            {
                return suppressedColor;
            }

            if (isSpellPowerAmplified)
            {
                return SpellPowerStatTextColor;
            }

            if (displayedAttack > baselineAttack)
            {
                return StatAttackBuffedTextColor;
            }

            if (displayedAttack < baselineAttack)
            {
                return StatAttackDebuffedTextColor;
            }

            return normalColor;
        }

        public static Color ResolveOccupantHpStatColor(
            int displayedHp,
            int effectiveMaxHp,
            bool isSuppressed,
            Color normalColor,
            Color suppressedColor)
        {
            if (isSuppressed)
            {
                return suppressedColor;
            }

            var safeMaxHp = Mathf.Max(1, effectiveMaxHp);
            if (displayedHp >= safeMaxHp)
            {
                return normalColor;
            }

            if ((long)displayedHp * 4L <= safeMaxHp)
            {
                return StatHpCriticalTextColor;
            }

            return StatHpDamagedTextColor;
        }

        public static string FormatOccupantAttackStatText(
            OccupantState occupant,
            BattleState battleState,
            out bool isSpellPowerAmplified)
        {
            return ResolveOccupantAttackStatValue(occupant, battleState, out isSpellPowerAmplified).ToString();
        }

        private void SetAttackReadyIndicatorActive(bool isActive)
        {
            if (_attackReadyIndicator != null && _attackReadyIndicator.gameObject.activeSelf != isActive)
                _attackReadyIndicator.gameObject.SetActive(isActive);
        }

        private void SetHuanShuStatusIconActive(bool isActive)
        {
            if (_huanShuStatusIconRoot != null &&
                _huanShuStatusIconRoot.gameObject.activeSelf != isActive)
            {
                _huanShuStatusIconRoot.gameObject.SetActive(isActive);
            }
        }

        private bool _isVisualAlreadyCleared;
        internal int ClearVisualExecutionCount { get; private set; }

        private void ClearVisual()
        {
            if (_isVisualAlreadyCleared && !_isVisualActive && !_isDeathPresentation &&
                string.IsNullOrEmpty(_lastVisualRuntimeId) &&
                (_occupantVisualRoot == null || !_occupantVisualRoot.gameObject.activeSelf) &&
                (_occupantStatRoot == null || !_occupantStatRoot.gameObject.activeSelf) &&
                (_persistentMarkRoot == null || !_persistentMarkRoot.gameObject.activeSelf))
            {
                return;
            }

            ClearVisualExecutionCount++;
            _isVisualAlreadyCleared = true;
            ReleaseFrozenBodyPause();
            _isBindingVisual = false;
            _isDeathPresentation = false;
            _drainedStatusVfx?.Cancel();
            _hidingStatusVfx?.Cancel();
            _closedDoorTrainingVfx?.Cancel();
            _actionDebuffStatusVfx?.Cancel();
            _defenseGuardVfx?.Cancel();
            _groundShadow?.Hide();
            ClearPresentedHp();
            StopCharacterSound();
            _lastVisualCardId = string.Empty;
            _lastVisualRuntimeId = string.Empty;
            _lastVisualWeaponKey = string.Empty;
            _lastVisualSprite = null;
            _lastVisualController = null;
            _lastVisualControllerName = string.Empty;
            _lastVisualWasDrained = false;
            _isVisualActive = false;
            _activeSpriteSequence = null;
            _activeSequenceFrameIndex = 0;
            _activeSequenceFrameTimer = 0f;

            if (_occupantVisualAnimator != null)
            {
                _occupantVisualAnimator.runtimeAnimatorController = null;
                _occupantVisualAnimator.enabled = false;
            }

            if (_occupantVisualSpriteRenderer != null)
            {
                _occupantVisualSpriteRenderer.sprite = null;
            }

            if (_occupantVisualImage != null)
            {
                _occupantVisualImage.sprite = null;
                _occupantVisualImage.enabled = false;
            }

            SetStatBarActive(false);
            _trapStatusMarker?.Present(0, null);
            SetPersistentMarkActive(false);
            SetVisualActive(false);
        }

        private void SetVisualActive(bool isActive)
        {
            if (_occupantVisualRoot == null)
            {
                return;
            }

            if (_occupantVisualRoot.gameObject.activeSelf != isActive)
            {
                _occupantVisualRoot.gameObject.SetActive(isActive);
            }
        }

        private void SetStatBarActive(bool isActive)
        {
            if (!isActive)
            {
                _statBarCacheValid = false;
                SetAttackReadyIndicatorActive(false);
                HideStatusDurationBadges();
            }
            if (_occupantStatRoot == null)
            {
                return;
            }

            if (_occupantStatRoot.gameObject.activeSelf != isActive)
            {
                _occupantStatRoot.gameObject.SetActive(isActive);
            }
        }

        private void SetPersistentMarkActive(bool isActive)
        {
            if (_persistentMarkRoot == null)
            {
                return;
            }

            if (_persistentMarkRoot.gameObject.activeSelf != isActive)
            {
                _persistentMarkRoot.gameObject.SetActive(isActive);
            }
        }

        private void UpdateTextVisibility(bool hasActiveVisual)
        {
            if (_text == null)
            {
                return;
            }

            var shouldShowText = _showTileText && (!_hideTextWhenVisualIsActive || !hasActiveVisual);
            var displayColor = ResolveColor(_lastHighlightState);
            displayColor.a = shouldShowText ? displayColor.a : 0f;
            if (_text.color != displayColor)
            {
                _text.color = displayColor;
            }
        }

        private void SetBlueDragonMotionLayout(bool usesScaledMotion)
        {
            if (_blueDragonUsesScaledMotion == usesScaledMotion) return;
            var previousScale = _blueDragonUsesScaledMotion ? BlueDragonPresentationAssets.BoardScale : 1f;
            _blueDragonUsesScaledMotion = usesScaledMotion;
            if (_occupantVisualRoot == null) return;
            var nextScale = usesScaledMotion ? BlueDragonPresentationAssets.BoardScale : 1f;
            var previousHeight = _occupantVisualRoot.sizeDelta.y;
            _occupantVisualRoot.sizeDelta *= nextScale / previousScale;
            // Preserve the ground line and any current combat travel offset.
            _occupantVisualRoot.anchoredPosition += Vector2.up *
                (_occupantVisualRoot.sizeDelta.y - previousHeight) * 0.5f;
            RefreshGroundShadow();
        }

        private void PlayAnimationState(string stateName)
        {
            if (string.IsNullOrWhiteSpace(stateName) || _occupantVisualAnimator == null)
            {
                return;
            }

            if (!string.Equals(stateName, _oneShotStateName, StringComparison.OrdinalIgnoreCase))
            {
                CancelScanReturnCoroutine();
            }

            var requestsDeath = string.Equals(stateName, _deathStateName, StringComparison.OrdinalIgnoreCase);
            if (requestsDeath)
            {
                ReleaseFrozenBodyPause();
                _actionDebuffStatusVfx?.Cancel();
            }
            else
            {
                RefreshFrozenBodyPause();
                // A hit/idle/run request must not reset the pose held inside the ice.
                if (ShouldPauseFrozenBody()) return;
            }
            _isDeathPresentation = requestsDeath;
            _lastPlayedStateName = stateName;
            _lastAnimationPlayedAt = Time.realtimeSinceStartup;
            if (_isDeathPresentation) { _drainedStatusVfx?.Cancel(); _hidingStatusVfx?.Cancel(); _closedDoorTrainingVfx?.Cancel(); }

            // All motion frames and playback timing come from the card's controller.
            // Keep the existing BlueDragon artwork-size correction independent of playback.
            if (_lastVisualCardId == BlueDragonPresentationAssets.CardId)
                SetBlueDragonMotionLayout(stateName != _idleStateName && stateName != _drainedStateName);
            if (!_occupantVisualAnimator.isActiveAndEnabled || !_occupantVisualAnimator.isInitialized ||
                _occupantVisualAnimator.runtimeAnimatorController == null)
            {
                PlaySampledClip(stateName, false);
                return;
            }

            var animatorStateWasPlayed = false;

            foreach (var candidateStateName in EnumerateStateNameCandidates(stateName))
            {
                var stateHash = Animator.StringToHash(candidateStateName);
                if (!_occupantVisualAnimator.HasState(0, stateHash))
                {
                    continue;
                }

                _occupantVisualAnimator.Play(stateHash, 0, 0f);

                if (_occupantVisualAnimator.isActiveAndEnabled)
                {
                    _occupantVisualAnimator.Update(0f);
                }

                animatorStateWasPlayed = true;
                break;
            }

            if (animatorStateWasPlayed && _occupantVisualSpriteRenderer != null)
            {
                _activeSpriteSequence = null;
                _activeSequenceFrameIndex = 0;
                _activeSequenceFrameTimer = 0f;
                SyncAnimatedVisualSprite(true);
                return;
            }

            PlaySampledClip(stateName, animatorStateWasPlayed);
        }

        private IEnumerable<string> EnumerateStateNameCandidates(string stateName)
        {
            yield return stateName;

            if (_tileView == null || string.IsNullOrWhiteSpace(_tileView.CurrentOccupantCardId))
            {
                yield break;
            }

            yield return $"{_tileView.CurrentOccupantCardId}_{stateName}";
            yield return $"{_tileView.CurrentOccupantCardId}{stateName}";
        }

        private void PlaySampledClip(string stateName, bool animatorStateWasPlayed)
        {
            if (_lastVisualController == null)
            {
                _activeSpriteSequence = null;
                return;
            }

            var matchingClip = FindMatchingClip(stateName);
            if (matchingClip == null)
            {
                if (!animatorStateWasPlayed)
                {
                    _activeSpriteSequence = null;
                }

                return;
            }

            var spriteSequence = CreateSpriteSequence(matchingClip, stateName);
            if (spriteSequence == null || spriteSequence.Frames.Count == 0)
            {
                return;
            }

            _activeSpriteSequence = spriteSequence;
            _activeSequenceFrameIndex = 0;
            _activeSequenceFrameTimer = 0f;
            ApplySequenceFrame(0);
        }

        private AnimationClip FindMatchingClip(string stateName)
        {
            if (_lastVisualController == null || string.IsNullOrWhiteSpace(stateName))
            {
                return null;
            }

            foreach (var candidateName in EnumerateStateNameCandidates(stateName))
            {
                foreach (var clip in _lastVisualController.animationClips)
                {
                    if (clip != null && clip.name == candidateName)
                    {
                        return clip;
                    }
                }
            }

            return null;
        }

        private void AdvanceSampledAnimation()
        {
            if (ShouldPauseFrozenBody()) return;
            if (_activeSpriteSequence == null || _activeSpriteSequence.Frames.Count == 0)
            {
                return;
            }

            if (_activeSpriteSequence.Frames.Count == 1)
            {
                ApplySequenceFrame(0);
                return;
            }

            var frameDuration = 1f / Mathf.Max(1f, _activeSpriteSequence.FramesPerSecond);
            _activeSequenceFrameTimer += Time.unscaledDeltaTime;

            while (_activeSequenceFrameTimer >= frameDuration)
            {
                _activeSequenceFrameTimer -= frameDuration;
                var nextFrameIndex = _activeSequenceFrameIndex + 1;

                if (nextFrameIndex >= _activeSpriteSequence.Frames.Count)
                {
                    nextFrameIndex = _activeSpriteSequence.IsLooping
                        ? 0
                        : _activeSpriteSequence.Frames.Count - 1;
                }

                if (nextFrameIndex == _activeSequenceFrameIndex && !_activeSpriteSequence.IsLooping)
                {
                    break;
                }

                _activeSequenceFrameIndex = nextFrameIndex;
                ApplySequenceFrame(_activeSequenceFrameIndex);
            }
        }

        private void ApplySequenceFrame(int frameIndex)
        {
            if (_activeSpriteSequence == null || _occupantVisualImage == null)
            {
                return;
            }

            if (frameIndex < 0 || frameIndex >= _activeSpriteSequence.Frames.Count)
            {
                return;
            }

            var sprite = _activeSpriteSequence.Frames[frameIndex];
            if (sprite != null)
            {
                _occupantVisualImage.sprite = sprite;
                _occupantVisualImage.enabled = true;
            }
        }

        private void SyncAnimatedVisualSprite(bool force = false)
        {
            if (_occupantVisualImage == null || _occupantVisualSpriteRenderer == null)
            {
                return;
            }

            if (!force && _activeSpriteSequence != null)
            {
                return;
            }

            var sprite = _occupantVisualSpriteRenderer.sprite;
            if (sprite == null)
            {
                return;
            }

            if (_occupantVisualImage.sprite != sprite)
            {
                _occupantVisualImage.sprite = sprite;
            }

            if (!_occupantVisualImage.enabled)
            {
                _occupantVisualImage.enabled = true;
            }
        }

        private SpriteAnimationSequence CreateSpriteSequence(AnimationClip matchingClip, string stateName)
        {
            if (matchingClip == null)
            {
                return null;
            }

#if UNITY_EDITOR
            var frames = new List<Sprite>();
            var bindings = UnityEditor.AnimationUtility.GetObjectReferenceCurveBindings(matchingClip);
            foreach (var binding in bindings)
            {
                if (binding.propertyName != "m_Sprite")
                {
                    continue;
                }

                var keyframes = UnityEditor.AnimationUtility.GetObjectReferenceCurve(matchingClip, binding);
                foreach (var keyframe in keyframes)
                {
                    if (keyframe.value is Sprite sprite)
                    {
                        frames.Add(sprite);
                    }
                }

                break;
            }

            if (frames.Count > 0)
            {
                return new SpriteAnimationSequence(frames, matchingClip.frameRate, ShouldLoopState(stateName, matchingClip));
            }
#endif

            EnsureSampleAnimationObjects();
            if (_sampleAnimationObject == null || _sampleSpriteRenderer == null)
            {
                return null;
            }

            var sampledFrames = new List<Sprite>();
            var clipLength = Mathf.Max(0.0001f, matchingClip.length);
            var sampleRate = Mathf.Max(1f, matchingClip.frameRate);
            var estimatedFrameCount = Mathf.Max(1, Mathf.RoundToInt(clipLength * sampleRate));
            for (var frameIndex = 0; frameIndex < estimatedFrameCount; frameIndex++)
            {
                var sampleTime = Mathf.Min(clipLength, frameIndex / sampleRate);
                matchingClip.SampleAnimation(_sampleAnimationObject, sampleTime);
                if (_sampleSpriteRenderer.sprite != null)
                {
                    sampledFrames.Add(_sampleSpriteRenderer.sprite);
                }
            }

            return sampledFrames.Count == 0
                ? null
                : new SpriteAnimationSequence(sampledFrames, sampleRate, ShouldLoopState(stateName, matchingClip));
        }

        private void EnsureSampleAnimationObjects()
        {
            if (_sampleAnimationObject != null && _sampleSpriteRenderer != null)
            {
                return;
            }

            _sampleAnimationObject = new GameObject($"{AutoVisualName}_Sampler", typeof(SpriteRenderer));
            _sampleAnimationObject.hideFlags = HideFlags.HideAndDontSave;
            _sampleAnimationObject.transform.position = new Vector3(100000f, 100000f, 0f);
            _sampleSpriteRenderer = _sampleAnimationObject.GetComponent<SpriteRenderer>();
            _sampleSpriteRenderer.enabled = true;
            _sampleSpriteRenderer.color = new Color(1f, 1f, 1f, 0f);
        }

        private void EnsureOccupantVisualSpriteRenderer()
        {
            if (_occupantVisualRoot == null)
            {
                return;
            }

            if (_occupantVisualSpriteRenderer == null)
            {
                _occupantVisualSpriteRenderer = _occupantVisualRoot.GetComponent<SpriteRenderer>();
            }

            if (_occupantVisualSpriteRenderer == null && UnityEngine.Application.isPlaying)
            {
                _occupantVisualSpriteRenderer = _occupantVisualRoot.gameObject.AddComponent<SpriteRenderer>();
            }

            ConfigureOccupantVisualSpriteRenderer();
        }

        private void ConfigureOccupantVisualSpriteRenderer()
        {
            if (_occupantVisualSpriteRenderer == null)
            {
                return;
            }

            if (!_occupantVisualSpriteRenderer.enabled)
            {
                _occupantVisualSpriteRenderer.enabled = true;
            }

            var invisibleWhite = new Color(1f, 1f, 1f, 0f);
            if (_occupantVisualSpriteRenderer.color != invisibleWhite)
            {
                _occupantVisualSpriteRenderer.color = invisibleWhite;
            }
        }

        private void EnsureInteractionSurface()
        {
            if (_text == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying &&
                _interactionSurfaceCacheValid &&
                _interactionSurfaceRoot != null &&
                _interactionSurfaceImage != null &&
                _longPressRelay != null &&
                _cachedSurfaceUseClick == _useTileImageClickSurface)
            {
                var refRect = FindTileBackgroundRect();
                var parent = _interactionSurfaceRoot.parent;
                var childCount = parent != null ? parent.childCount : -1;
                if (refRect == _cachedSurfaceRefRect &&
                    childCount == _cachedSurfaceParentChildCount &&
                    (refRect == null
                        ? (_text.rectTransform.anchoredPosition == _cachedSurfaceRefPos &&
                           _fallbackClickSurfaceSize == _cachedSurfaceRefSize)
                        : (refRect.anchoredPosition == _cachedSurfaceRefPos &&
                           refRect.sizeDelta == _cachedSurfaceRefSize)))
                {
                    return;
                }
            }

            AutoAssignVisualReferences();

            if (_interactionSurfaceRoot == null)
            {
                var surfaceTransform = _text.rectTransform.parent == null
                    ? null
                    : _text.rectTransform.parent.Find(AutoInteractionSurfaceName);
                if (surfaceTransform is RectTransform surfaceRectTransform)
                {
                    _interactionSurfaceRoot = surfaceRectTransform;
                    _interactionSurfaceImage = surfaceRectTransform.GetComponent<Image>();
                }
            }

            if (_interactionSurfaceRoot == null && UnityEngine.Application.isPlaying)
            {
                var surfaceObject = new GameObject(AutoInteractionSurfaceName, typeof(RectTransform), typeof(Image));
                var interactionParent = _text.rectTransform.parent != null
                    ? _text.rectTransform.parent
                    : _text.rectTransform;
                surfaceObject.transform.SetParent(interactionParent, false);
                _interactionSurfaceRoot = surfaceObject.GetComponent<RectTransform>();
                _interactionSurfaceImage = surfaceObject.GetComponent<Image>();
            }

            ApplyInteractionSurfaceLayout();

            if (_interactionSurfaceImage != null)
            {
                var surfaceColor = new Color(1f, 1f, 1f, 0.001f);
                if (_interactionSurfaceImage.color != surfaceColor)
                {
                    _interactionSurfaceImage.color = surfaceColor;
                }

                if (_interactionSurfaceImage.raycastTarget != _useTileImageClickSurface)
                {
                    _interactionSurfaceImage.raycastTarget = _useTileImageClickSurface;
                }

                if (_interactionSurfaceImage.sprite != null)
                {
                    _interactionSurfaceImage.sprite = null;
                }

                if (_interactionSurfaceImage.type != Image.Type.Simple)
                {
                    _interactionSurfaceImage.type = Image.Type.Simple;
                }
            }

            if (!UnityEngine.Application.isPlaying || _interactionSurfaceRoot == null)
            {
                return;
            }

            if (_longPressRelay == null)
            {
                _longPressRelay = _interactionSurfaceRoot.GetComponent<TileLongPressRelay>();
            }

            if (_longPressRelay == null)
            {
                _longPressRelay = _interactionSurfaceRoot.gameObject.AddComponent<TileLongPressRelay>();
            }

            _longPressRelay.Initialize(this, _tileView);

            if (_text != null && _text.raycastTarget)
            {
                _text.raycastTarget = false;
            }

            var currentRefRect = FindTileBackgroundRect();
            _cachedSurfaceRefRect = currentRefRect;
            _cachedSurfaceRefPos = currentRefRect != null ? currentRefRect.anchoredPosition : _text.rectTransform.anchoredPosition;
            _cachedSurfaceRefSize = currentRefRect != null ? currentRefRect.sizeDelta : _fallbackClickSurfaceSize;
            _cachedSurfaceParentChildCount = _interactionSurfaceRoot.parent != null ? _interactionSurfaceRoot.parent.childCount : -1;
            _cachedSurfaceUseClick = _useTileImageClickSurface;
            _interactionSurfaceCacheValid = true;
        }

        private void ApplyInteractionSurfaceLayout()
        {
            if (_interactionSurfaceRoot == null || _text == null)
            {
                return;
            }

            var referenceRect = FindTileBackgroundRect();
            Vector2 targetAnchorMin;
            Vector2 targetAnchorMax;
            Vector2 targetPivot;
            Vector2 targetAnchoredPosition;
            Vector2 targetSizeDelta;
            Quaternion targetLocalRotation;
            Vector3 targetLocalScale;

            if (referenceRect != null)
            {
                targetAnchorMin = referenceRect.anchorMin;
                targetAnchorMax = referenceRect.anchorMax;
                targetPivot = referenceRect.pivot;
                targetAnchoredPosition = referenceRect.anchoredPosition;
                targetSizeDelta = referenceRect.sizeDelta;
                targetLocalRotation = referenceRect.localRotation;
                targetLocalScale = referenceRect.localScale;
            }
            else
            {
                targetAnchorMin = _text.rectTransform.anchorMin;
                targetAnchorMax = _text.rectTransform.anchorMax;
                targetPivot = _text.rectTransform.pivot;
                targetAnchoredPosition = _text.rectTransform.anchoredPosition;
                targetSizeDelta = _fallbackClickSurfaceSize;
                targetLocalRotation = Quaternion.identity;
                targetLocalScale = Vector3.one;
            }

            var changed = false;
            if (_interactionSurfaceRoot.anchorMin != targetAnchorMin)
            {
                _interactionSurfaceRoot.anchorMin = targetAnchorMin;
                changed = true;
            }

            if (_interactionSurfaceRoot.anchorMax != targetAnchorMax)
            {
                _interactionSurfaceRoot.anchorMax = targetAnchorMax;
                changed = true;
            }

            if (_interactionSurfaceRoot.pivot != targetPivot)
            {
                _interactionSurfaceRoot.pivot = targetPivot;
                changed = true;
            }

            if (_interactionSurfaceRoot.anchoredPosition != targetAnchoredPosition)
            {
                _interactionSurfaceRoot.anchoredPosition = targetAnchoredPosition;
                changed = true;
            }

            if (_interactionSurfaceRoot.sizeDelta != targetSizeDelta)
            {
                _interactionSurfaceRoot.sizeDelta = targetSizeDelta;
                changed = true;
            }

            if (_interactionSurfaceRoot.localRotation != targetLocalRotation)
            {
                _interactionSurfaceRoot.localRotation = targetLocalRotation;
                changed = true;
            }

            if (_interactionSurfaceRoot.localScale != targetLocalScale)
            {
                _interactionSurfaceRoot.localScale = targetLocalScale;
                changed = true;
            }

            var parent = _interactionSurfaceRoot.parent;
            if (parent != null && _interactionSurfaceRoot.GetSiblingIndex() != parent.childCount - 1)
            {
                _interactionSurfaceRoot.SetAsLastSibling();
                changed = true;
            }

            if (changed)
            {
                InteractionSurfaceLayoutCount++;
            }
        }

        private string _pendingBoardVisualCardId;
        private bool _isRequestingBoardVisual;
        private bool _isHiddenUntilBoardVisualLoads;

        public bool IsWaitingForBoardVisual => !string.IsNullOrEmpty(_pendingBoardVisualCardId);

        // The current occupant is on the board but not drawn yet: its sheets are still loading.
        public bool IsHiddenUntilBoardVisualLoads => _isHiddenUntilBoardVisualLoads;

        private void RequestBoardVisualLoad(string cardId)
        {
            if (string.Equals(_pendingBoardVisualCardId, cardId, StringComparison.Ordinal)) return;
            _pendingBoardVisualCardId = cardId;
            _isRequestingBoardVisual = true;
            try
            {
                CardBoardVisualLibrary.RequestLoad(cardId, _ => OnBoardVisualLoaded(cardId));
            }
            finally
            {
                _isRequestingBoardVisual = false;
            }
        }

        private void OnBoardVisualLoaded(string cardId)
        {
            if (this == null || !string.Equals(_pendingBoardVisualCardId, cardId, StringComparison.Ordinal)) return;
            _pendingBoardVisualCardId = null;
            if (_isRequestingBoardVisual) return; // finished inside the request; the caller re-reads it
            // Redraw only while the same card still stands here (not during another unit's death clip).
            if (_tileView == null || !string.Equals(_tileView.CurrentOccupantCardId, cardId, StringComparison.Ordinal)) return;
            Refresh(); // body (in its Idle/Drained state), HP/ATK bar and status effects appear together
        }

        private bool TryGetPreviewSprite(out Sprite previewSprite)
        {
            previewSprite = null;

            var cardId = _tileView == null ? string.Empty : _tileView.CurrentOccupantCardId;
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return false;
            }

            if (CardArtworkLibrary.TryGetArtwork(cardId, out previewSprite) && previewSprite != null)
            {
                return true;
            }

            AutoAssignBootstrapper();
            if (_battleBootstrapper != null &&
                _battleBootstrapper.TryGetCardDefinitionAsset(cardId, out var cardAsset) &&
                cardAsset.TryGetLoadedBoardVisuals(out var loadedSprite, out _) &&
                loadedSprite != null)
            {
                previewSprite = loadedSprite;
                return true;
            }

            previewSprite = _occupantVisualImage == null ? null : _occupantVisualImage.sprite;
            return previewSprite != null;
        }

        private void EnsurePreviewOverlay()
        {
            if (s_previewOverlayRoot == null)
            {
                s_previewBackdropImage = null;
                s_previewCardImage = null;
                s_previewAttackText = null;
                s_previewHpText = null;
                s_previewTooltipRoot = null;
                s_previewDefenseStrip = null;
                s_previewPhysicalDefenseText = null;
                s_previewMagicDefenseText = null;
                PreviewTooltipPanels.Clear();
                PreviewAttachedPanels.Clear();
                PreviewInfluencePanels.Clear();
            }
            else if (s_previewTooltipRoot == null)
            {
                PreviewTooltipPanels.Clear();
                PreviewAttachedPanels.Clear();
                PreviewInfluencePanels.Clear();
            }

            if (s_previewOverlayRoot != null &&
                s_previewBackdropImage != null &&
                s_previewCardImage != null &&
                s_previewTooltipRoot != null)
            {
                EnsurePreviewStatTexts();
                ApplyPreviewOverlayLayout();
                return;
            }

            var overlayCanvasTransform = ResolveOverlayCanvasTransform();
            if (overlayCanvasTransform == null)
            {
                return;
            }

            var existingOverlayTransform = overlayCanvasTransform.Find(AutoPreviewOverlayName);
            if (existingOverlayTransform is RectTransform existingOverlayRoot)
            {
                s_previewOverlayRoot = existingOverlayRoot;
                s_previewBackdropImage = existingOverlayRoot.Find(AutoPreviewBackdropName)?.GetComponent<Image>();
                s_previewCardImage = existingOverlayRoot.Find(AutoPreviewImageName)?.GetComponent<Image>();
                s_previewTooltipRoot = existingOverlayRoot.Find(AutoPreviewTooltipRootName) as RectTransform;
            }

            if (s_previewOverlayRoot == null)
            {
                var overlayObject = new GameObject(
                    AutoPreviewOverlayName,
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(GraphicRaycaster));
                overlayObject.transform.SetParent(overlayCanvasTransform, false);
                s_previewOverlayRoot = overlayObject.GetComponent<RectTransform>();

            }

            if (s_previewBackdropImage == null)
            {
                var backdropObject = new GameObject(AutoPreviewBackdropName, typeof(RectTransform), typeof(Image));
                backdropObject.transform.SetParent(s_previewOverlayRoot, false);
                s_previewBackdropImage = backdropObject.GetComponent<Image>();
            }

            if (s_previewCardImage == null)
            {
                var previewImageObject = new GameObject(AutoPreviewImageName, typeof(RectTransform), typeof(Image));
                previewImageObject.transform.SetParent(s_previewOverlayRoot, false);
                s_previewCardImage = previewImageObject.GetComponent<Image>();
            }

            if (s_previewTooltipRoot == null)
            {
                var tooltipRootObject = new GameObject(AutoPreviewTooltipRootName, typeof(RectTransform));
                tooltipRootObject.transform.SetParent(s_previewOverlayRoot, false);
                s_previewTooltipRoot = tooltipRootObject.GetComponent<RectTransform>();
            }

            if (s_previewOverlayRoot == null ||
                s_previewBackdropImage == null ||
                s_previewCardImage == null ||
                s_previewTooltipRoot == null)
            {
                return;
            }

            var overlayCanvas = s_previewOverlayRoot.GetComponent<Canvas>();
            if (overlayCanvas != null)
            {
                overlayCanvas.overrideSorting = true;
                overlayCanvas.sortingOrder = _cardPreviewSortingOrder;
            }

            s_previewOverlayRoot.anchorMin = Vector2.zero;
            s_previewOverlayRoot.anchorMax = Vector2.one;
            s_previewOverlayRoot.pivot = new Vector2(0.5f, 0.5f);
            s_previewOverlayRoot.offsetMin = Vector2.zero;
            s_previewOverlayRoot.offsetMax = Vector2.zero;
            s_previewOverlayRoot.localScale = Vector3.one;

            var backdropRect = s_previewBackdropImage.rectTransform;
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.pivot = new Vector2(0.5f, 0.5f);
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            s_previewBackdropImage.color = _cardPreviewBackdropColor;
            s_previewBackdropImage.raycastTarget = false;

            var previewRect = s_previewCardImage.rectTransform;
            previewRect.anchorMin = new Vector2(0.5f, 0.5f);
            previewRect.anchorMax = new Vector2(0.5f, 0.5f);
            previewRect.pivot = new Vector2(0.5f, 0.5f);
            previewRect.anchoredPosition = Vector2.zero;
            previewRect.sizeDelta = _cardPreviewSize;
            s_previewCardImage.color = Color.white;
            s_previewCardImage.preserveAspect = true;
            s_previewCardImage.raycastTarget = false;

            s_previewTooltipRoot.anchorMin = Vector2.zero;
            s_previewTooltipRoot.anchorMax = Vector2.one;
            s_previewTooltipRoot.pivot = new Vector2(0.5f, 0.5f);
            s_previewTooltipRoot.offsetMin = Vector2.zero;
            s_previewTooltipRoot.offsetMax = Vector2.zero;
            s_previewTooltipRoot.localScale = Vector3.one;
            s_previewTooltipRoot.SetAsLastSibling();

            EnsurePreviewStatTexts();
            ApplyPreviewOverlayLayout();
            s_previewOverlayRoot.gameObject.SetActive(false);
        }

        [ContextMenu("Ensure Editable Card Preview")]
        public void EnsureEditableCardPreview()
        {
            AutoAssignView();
            EnsurePreviewOverlay();
        }

        private void EnsurePreviewStatTexts()
        {
            if (s_previewCardImage == null)
            {
                return;
            }

            s_previewAttackText = FindOrCreatePreviewStatText("AttackValueText");
            s_previewHpText = FindOrCreatePreviewStatText("HpValueText");
            EnsurePreviewDefenseStrip();
        }

        private void EnsurePreviewDefenseStrip()
        {
            if (s_previewOverlayRoot == null)
            {
                return;
            }

            if (s_previewDefenseStrip == null)
            {
                s_previewDefenseStrip = s_previewOverlayRoot.Find(PreviewDefenseStripName) as RectTransform;
            }

            if (s_previewDefenseStrip == null)
            {
                var stripObject = new GameObject(PreviewDefenseStripName, typeof(RectTransform),
                    typeof(Image), typeof(UnityEngine.UI.Outline));
                stripObject.transform.SetParent(s_previewOverlayRoot, false);
                s_previewDefenseStrip = stripObject.GetComponent<RectTransform>();
                stripObject.SetActive(false);
            }

            var background = s_previewDefenseStrip.GetComponent<Image>();
            if (background != null)
            {
                background.color = _cardPreviewTooltipPanelColor;
                background.raycastTarget = false;
            }

            var outline = s_previewDefenseStrip.GetComponent<UnityEngine.UI.Outline>();
            if (outline != null)
            {
                outline.effectColor = _cardPreviewTooltipBorderColor;
                outline.effectDistance = new Vector2(2f, -2f);
            }

            // Keep it above the backdrop and card, below the tooltip root.
            if (s_previewTooltipRoot != null)
            {
                s_previewDefenseStrip.SetAsLastSibling();
                s_previewTooltipRoot.SetAsLastSibling();
            }

            s_previewPhysicalDefenseText = FindOrCreatePreviewDefenseHalf(
                "PhysicalDefense", PhysicalDefenseIconResourcePath, 0f);
            s_previewMagicDefenseText = FindOrCreatePreviewDefenseHalf(
                "MagicDefense", MagicDefenseIconResourcePath, 0.5f);
        }

        private TMP_Text FindOrCreatePreviewDefenseHalf(string objectName, string iconResourcePath, float anchorLeft)
        {
            var half = s_previewDefenseStrip.Find(objectName) as RectTransform;
            if (half == null)
            {
                half = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
                half.SetParent(s_previewDefenseStrip, false);
            }

            half.anchorMin = new Vector2(anchorLeft, 0f);
            half.anchorMax = new Vector2(anchorLeft + 0.5f, 1f);
            half.pivot = new Vector2(0.5f, 0.5f);
            half.offsetMin = Vector2.zero;
            half.offsetMax = Vector2.zero;
            half.localScale = Vector3.one;

            var icon = half.Find("Icon")?.GetComponent<Image>();
            if (icon == null)
            {
                var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObject.transform.SetParent(half, false);
                icon = iconObject.GetComponent<Image>();
            }

            if (icon.sprite == null)
            {
                icon.sprite = Resources.Load<Sprite>(iconResourcePath);
            }

            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = Color.white;
            icon.enabled = icon.sprite != null;

            var value = half.Find("Value")?.GetComponent<TMP_Text>();
            if (value == null)
            {
                var valueObject = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
                valueObject.transform.SetParent(half, false);
                value = valueObject.GetComponent<TMP_Text>();
            }

            value.alignment = TextAlignmentOptions.MidlineLeft;
            value.fontStyle = FontStyles.Bold;
            value.enableAutoSizing = false;
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.overflowMode = TextOverflowModes.Overflow;
            value.raycastTarget = false;
            return value;
        }

        private void ApplyPreviewDefenseStripLayout(CardPreviewTooltipRect box)
        {
            if (s_previewDefenseStrip == null)
            {
                return;
            }

            SetPreviewRect(s_previewDefenseStrip, box);
            var height = Mathf.Max(1f, box.Height);
            var iconSize = height * 0.78f;
            foreach (var text in new[] { s_previewPhysicalDefenseText, s_previewMagicDefenseText })
            {
                if (text == null)
                {
                    continue;
                }

                var half = text.transform.parent as RectTransform;
                var icon = half == null ? null : half.Find("Icon") as RectTransform;
                if (icon != null)
                {
                    icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
                    icon.pivot = new Vector2(1f, 0.5f);
                    icon.anchoredPosition = new Vector2(-height * 0.06f, 0f);
                    icon.sizeDelta = new Vector2(iconSize, iconSize);
                    icon.localScale = Vector3.one;
                }

                var rect = text.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(height * 0.08f, 0f);
                rect.sizeDelta = new Vector2(Mathf.Max(1f, box.Width * 0.5f * 0.5f), height);
                rect.localScale = Vector3.one;
                text.fontSize = height * 0.56f;
                var font = _cardPreviewStatFont != null ? _cardPreviewStatFont : _occupantStatFontOverride;
                if (font == null && _text != null)
                {
                    font = _text.font;
                }

                if (font != null && text.font != font)
                {
                    text.font = font;
                }
            }
        }

        // Effective value (drain zeroes defense); green above the card's original value, red below.
        public static Color ResolveDefenseTextColor(int effective, int original)
        {
            return effective > original ? DefenseRaisedTextColor
                : effective < original ? DefenseLoweredTextColor
                : Color.white;
        }

        private static void RefreshPreviewDefenseStrip(OccupantState occupant)
        {
            if (s_previewDefenseStrip == null)
            {
                return;
            }

            var show = occupant != null && s_previewPhysicalDefenseText != null && s_previewMagicDefenseText != null;
            s_previewDefenseStrip.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }

            s_previewPhysicalDefenseText.text = occupant.EffectivePhysicalDefense.ToString();
            s_previewPhysicalDefenseText.color = ResolveDefenseTextColor(
                occupant.EffectivePhysicalDefense, occupant.OriginalPhysicalDefense);
            s_previewMagicDefenseText.text = occupant.EffectiveMagicDefense.ToString();
            s_previewMagicDefenseText.color = ResolveDefenseTextColor(
                occupant.EffectiveMagicDefense, occupant.OriginalMagicDefense);
        }

        private TMP_Text FindOrCreatePreviewStatText(string objectName)
        {
            var existing = s_previewCardImage.transform.Find(objectName)?.GetComponent<TMP_Text>();
            if (existing != null)
            {
                return existing;
            }

            var textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(s_previewCardImage.transform, false);
            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private void RefreshCurrentCardPreview()
        {
            if (s_previewOwner != this || s_previewOverlayRoot == null ||
                !s_previewOverlayRoot.gameObject.activeSelf)
            {
                return;
            }

            if (_tileView == null || _tileView.CurrentOccupant == null ||
                _tileView.CurrentOccupantRuntimeId != _previewOccupantRuntimeId)
            {
                HideCurrentCardPreview();
                return;
            }

            if (s_previewCardImage != null)
            {
                CardLocalizedFaceOverlay.SetEffectDisplayFlags(
                    s_previewCardImage,
                    ResolveCardFaceEffectDisplayFlags(_tileView.CurrentOccupant));
            }

            var battle = _battleBootstrapper == null ? null : _battleBootstrapper.CurrentBattleState;
            if (_previewBoundOccupant != _tileView.CurrentOccupant || _previewBoundBattle != battle ||
                _previewBoundLanguage != After333Localization.CurrentLanguage ||
                !UnityEngine.Application.isPlaying || Time.unscaledTime >= _nextPreviewTooltipRefreshTime)
            {
                ShowCurrentSpecialEffectTooltips(false);
            }
            if (_previewLayoutSize != s_previewOverlayRoot.rect.size)
            {
                ApplyPreviewOverlayLayout();
            }

            RefreshPreviewStats();
        }

        private void RefreshPreviewStats()
        {
            if (s_previewCardImage == null || s_previewCardImage.sprite == null ||
                s_previewAttackText == null || s_previewHpText == null)
            {
                return;
            }

            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            s_previewAttackText.gameObject.SetActive(occupant != null);
            s_previewHpText.gameObject.SetActive(occupant != null);
            RefreshPreviewDefenseStrip(occupant);
            if (occupant == null)
            {
                return;
            }

            var battleState = _attackIndicatorBattleState;
            if (battleState == null)
            {
                AutoAssignBootstrapper();
                battleState = _battleBootstrapper == null ? null : _battleBootstrapper.CurrentBattleState;
            }

            s_previewAttackText.text = FormatOccupantAttackStatText(
                occupant,
                battleState,
                out var isSpellPowerAmplified);
            s_previewHpText.text = Mathf.Max(0, occupant.CurrentHp).ToString();
            var renderedRect = HandCardStatOverlayLayout.CalculateRenderedSpriteRect(s_previewCardImage);
            ApplyPreviewStatLayout(s_previewAttackText, renderedRect, _cardPreviewAttackNormalizedPosition);
            ApplyPreviewStatLayout(s_previewHpText, renderedRect, _cardPreviewHpNormalizedPosition);
            if (isSpellPowerAmplified)
            {
                s_previewAttackText.color = SpellPowerStatTextColor;
            }
        }

        private void ApplyPreviewStatLayout(TMP_Text text, Rect renderedRect, Vector2 normalizedPosition)
        {
            var rect = text.rectTransform;
            HandCardStatOverlayLayout.PositionStatText(rect, s_previewCardImage.rectTransform,
                renderedRect, normalizedPosition);
            var referenceHeight = Mathf.Max(1f, _cardPreviewSize.y);
            rect.sizeDelta = _cardPreviewStatTextSize * (renderedRect.height / referenceHeight);
            rect.localScale = Vector3.one;
            text.fontSize = HandCardStatOverlayLayout.CalculateScaledFontSize(
                _cardPreviewStatFontSize, renderedRect.height, referenceHeight);
            text.color = _cardPreviewStatTextColor;
            var font = _cardPreviewStatFont != null ? _cardPreviewStatFont : _occupantStatFontOverride;
            if (font == null && _text != null)
            {
                font = _text.font;
            }

            if (font != null && text.font != font)
            {
                text.font = font;
            }
        }

        private void ShowCurrentSpecialEffectTooltips(bool force = true)
        {
            var occupant = _tileView == null ? null : _tileView.CurrentOccupant;
            if (occupant == null || s_previewTooltipRoot == null)
            {
                HideSpecialEffectTooltips();
                ApplyPreviewOverlayLayout();
                return;
            }

            CardDefinition definition = null;
            AutoAssignBootstrapper();
            _battleBootstrapper?.TryGetCardDefinition(occupant.CardId, out definition);
            var battle = _battleBootstrapper == null ? null : _battleBootstrapper.CurrentBattleState;
            var abilities = OccupantSpecialEffectTooltipCatalog.Build(definition, occupant);
            var attached = OccupantStatusTooltipCatalog.BuildAttached(
                definition, occupant, battle, ResolveTooltipCardDefinition);
            var influences = OccupantStatusTooltipCatalog.BuildInfluences(definition, occupant, battle);
            _previewBoundOccupant = occupant;
            _previewBoundBattle = battle;
            _previewBoundLanguage = After333Localization.CurrentLanguage;
            _nextPreviewTooltipRefreshTime = Time.unscaledTime + 0.15f;
            if (!force && SameTooltipEntries(_previewAbilityEntries, abilities) &&
                SameTooltipEntries(_previewAttachedEntries, attached) &&
                SameTooltipEntries(_previewInfluenceEntries, influences))
            {
                return;
            }

            _previewAbilityEntries = abilities;
            _previewAttachedEntries = attached;
            _previewInfluenceEntries = influences;
            BindPreviewTooltipPanels(PreviewTooltipPanels, AutoPreviewTooltipPanelPrefix, abilities);
            BindPreviewTooltipPanels(PreviewAttachedPanels, "AttachedEffectTooltip", attached);
            BindPreviewTooltipPanels(PreviewInfluencePanels, "InfluenceTooltip", influences);
            s_previewTooltipRoot.gameObject.SetActive(abilities.Count + attached.Count + influences.Count > 0);
            ApplyPreviewOverlayLayout();
        }

        private CardDefinition ResolveTooltipCardDefinition(string cardId)
        {
            return !string.IsNullOrWhiteSpace(cardId) && _battleBootstrapper != null &&
                   _battleBootstrapper.TryGetCardDefinition(cardId, out var resolved)
                ? resolved
                : null;
        }

        private static bool SameTooltipEntries(
            IReadOnlyList<OccupantSpecialEffectTooltip> previous,
            IReadOnlyList<OccupantSpecialEffectTooltip> current)
        {
            if (previous.Count != current.Count) return false;
            for (var index = 0; index < previous.Count; index++)
            {
                if (previous[index].Title != current[index].Title ||
                    previous[index].Description != current[index].Description ||
                    previous[index].Kind != current[index].Kind) return false;
            }
            return true;
        }

        private void BindPreviewTooltipPanels(List<PreviewTooltipPanel> panels, string prefix,
            IReadOnlyList<OccupantSpecialEffectTooltip> entries)
        {
            while (panels.Count < entries.Count)
                panels.Add(FindOrCreatePreviewTooltipPanel(prefix, panels.Count));
            var font = ResolvePreviewTooltipFont();
            for (var index = 0; index < panels.Count; index++)
            {
                var panel = panels[index];
                panel.Root.gameObject.SetActive(index < entries.Count);
                if (index >= entries.Count) continue;
                var entry = entries[index];
                var color = ResolvePreviewTooltipKindColor(entry.Kind);
                panel.Background.color = _cardPreviewTooltipPanelColor;
                panel.Background.raycastTarget = false;
                panel.Outline.effectColor = entry.Kind == OccupantTooltipKind.Ability
                    ? _cardPreviewTooltipBorderColor : color;
                panel.Outline.effectDistance = new Vector2(2f, -2f);
                panel.Title.text = entry.Title;
                panel.Title.color = color;
                panel.Title.fontStyle = FontStyles.Bold;
                panel.Title.enableAutoSizing = false;
                panel.Title.textWrappingMode = TextWrappingModes.Normal;
                panel.Title.overflowMode = TextOverflowModes.Overflow;
                panel.Title.raycastTarget = false;
                panel.Description.text = entry.Description;
                panel.Description.gameObject.SetActive(!string.IsNullOrWhiteSpace(entry.Description));
                panel.Description.color = _cardPreviewTooltipDescriptionColor;
                panel.Description.fontStyle = FontStyles.Normal;
                panel.Description.enableAutoSizing = false;
                panel.Description.textWrappingMode = TextWrappingModes.Normal;
                panel.Description.overflowMode = TextOverflowModes.Overflow;
                panel.Description.raycastTarget = false;
                if (font != null)
                {
                    panel.Title.font = font;
                    panel.Description.font = font;
                }
            }
        }

        private Color ResolvePreviewTooltipKindColor(OccupantTooltipKind kind)
        {
            switch (kind)
            {
                case OccupantTooltipKind.Buff: return new Color(0.58f, 1f, 0.66f, 1f);
                case OccupantTooltipKind.Debuff: return new Color(1f, 0.62f, 0.59f, 1f);
                case OccupantTooltipKind.State: return new Color(0.60f, 0.82f, 1f, 1f);
                case OccupantTooltipKind.Influence: return new Color(1f, 0.88f, 0.50f, 1f);
                default: return _cardPreviewTooltipTitleColor;
            }
        }

        private void HideSpecialEffectTooltips()
        {
            HideTooltipPanels(PreviewTooltipPanels);
            HideTooltipPanels(PreviewAttachedPanels);
            HideTooltipPanels(PreviewInfluencePanels);
            _previewAbilityEntries = Array.Empty<OccupantSpecialEffectTooltip>();
            _previewAttachedEntries = Array.Empty<OccupantSpecialEffectTooltip>();
            _previewInfluenceEntries = Array.Empty<OccupantSpecialEffectTooltip>();
            _previewBoundOccupant = null;
            _previewBoundBattle = null;
            if (s_previewTooltipRoot != null) s_previewTooltipRoot.gameObject.SetActive(false);
        }

        private static void HideTooltipPanels(List<PreviewTooltipPanel> panels)
        {
            foreach (var panel in panels)
                if (panel?.Root != null) panel.Root.gameObject.SetActive(false);
        }

        private PreviewTooltipPanel FindOrCreatePreviewTooltipPanel(string prefix, int index)
        {
            var panelName = $"{prefix}_{index:00}";
            var existingRoot = s_previewTooltipRoot.Find(panelName) as RectTransform;
            if (existingRoot != null)
            {
                var existingBackground = existingRoot.GetComponent<UnityEngine.UI.Image>();
                var existingOutline = existingRoot.GetComponent<UnityEngine.UI.Outline>();
                var existingTitle = existingRoot.Find(AutoPreviewTooltipTitleName)?.GetComponent<TMP_Text>();
                var existingDescription = existingRoot.Find(AutoPreviewTooltipDescriptionName)?.GetComponent<TMP_Text>();
                if (existingBackground != null && existingOutline != null &&
                    existingTitle != null && existingDescription != null)
                    return new PreviewTooltipPanel(existingRoot, existingBackground,
                        existingOutline, existingTitle, existingDescription);
            }

            var panelObject = new GameObject(panelName, typeof(RectTransform),
                typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Outline));
            panelObject.transform.SetParent(s_previewTooltipRoot, false);
            var panelRoot = panelObject.GetComponent<RectTransform>();
            var background = panelObject.GetComponent<UnityEngine.UI.Image>();
            var outline = panelObject.GetComponent<UnityEngine.UI.Outline>();
            background.raycastTarget = false;
            TMP_Text CreateText(string name, TextAlignmentOptions alignment)
            {
                var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
                textObject.transform.SetParent(panelRoot, false);
                var text = textObject.GetComponent<TextMeshProUGUI>();
                text.alignment = alignment;
                text.enableAutoSizing = false;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.overflowMode = TextOverflowModes.Overflow;
                text.raycastTarget = false;
                return text;
            }
            return new PreviewTooltipPanel(panelRoot, background, outline,
                CreateText(AutoPreviewTooltipTitleName, TextAlignmentOptions.TopLeft),
                CreateText(AutoPreviewTooltipDescriptionName, TextAlignmentOptions.TopLeft));
        }

        private void ApplyPreviewOverlayLayout()
        {
            if (s_previewOverlayRoot == null || s_previewCardImage == null) return;
            Canvas.ForceUpdateCanvases();
            _previewLayoutSize = s_previewOverlayRoot.rect.size;
            var overlaySize = _previewLayoutSize;
            if (overlaySize.x <= 1f || overlaySize.y <= 1f)
                overlaySize = new Vector2(1920f, 1080f);
            var layout = CardPreviewTooltipLayout.Calculate(overlaySize.x, overlaySize.y,
                _cardPreviewSize.x, _cardPreviewSize.y, _previewAbilityEntries.Count,
                _previewAttachedEntries.Count, _previewInfluenceEntries.Count,
                MeasurePreviewTooltip, _cardPreviewTooltipSize.x, _cardPreviewTooltipSize.y,
                _cardPreviewTooltipEdgePadding, _cardPreviewTooltipSideGap, _cardPreviewTooltipVerticalGap,
                PreviewDefenseStripHeight * (_cardPreviewSize.y / 930f),
                PreviewDefenseStripGap * (_cardPreviewSize.y / 930f));
            SetPreviewRect(s_previewCardImage.rectTransform, layout.Card);
            ApplyPreviewDefenseStripLayout(layout.CardFooter);
            ApplyPreviewTooltipGroupLayout(PreviewTooltipPanels, layout.Abilities, layout.TextScale);
            ApplyPreviewTooltipGroupLayout(PreviewAttachedPanels, layout.Attached, layout.TextScale);
            ApplyPreviewTooltipGroupLayout(PreviewInfluencePanels, layout.Influences, layout.TextScale);
        }

        private float MeasurePreviewTooltip(CardPreviewTooltipZone zone, int index, float width, float scale)
        {
            var panel = zone == CardPreviewTooltipZone.Ability ? PreviewTooltipPanels[index] :
                zone == CardPreviewTooltipZone.Attached ? PreviewAttachedPanels[index] : PreviewInfluencePanels[index];
            ApplyPreviewTooltipFontSize(panel, scale);
            var textWidth = Mathf.Max(1f, width - 24f * scale);
            var titleHeight = panel.Title.GetPreferredValues(panel.Title.text, textWidth, Mathf.Infinity).y;
            if (!panel.Description.gameObject.activeSelf)
                return titleHeight + 16f * scale;
            var bodyHeight = panel.Description.GetPreferredValues(panel.Description.text, textWidth, Mathf.Infinity).y;
            return Mathf.Max(_cardPreviewTooltipSize.y * scale, titleHeight + bodyHeight + 24f * scale);
        }

        private void ApplyPreviewTooltipGroupLayout(List<PreviewTooltipPanel> panels,
            IReadOnlyList<CardPreviewTooltipRect> boxes, float scale)
        {
            for (var index = 0; index < boxes.Count; index++)
            {
                var panel = panels[index];
                var box = boxes[index];
                SetPreviewRect(panel.Root, box);
                ApplyPreviewTooltipFontSize(panel, scale);
                var horizontalPadding = 12f * scale;
                var verticalPadding = 8f * scale;
                var titleHeight = panel.Title.GetPreferredValues(panel.Title.text,
                    Mathf.Max(1f, box.Width - 2f * horizontalPadding), Mathf.Infinity).y;
                if (!panel.Description.gameObject.activeSelf)
                    verticalPadding = Mathf.Max(verticalPadding, (box.Height - titleHeight) * 0.5f);
                var titleRect = panel.Title.rectTransform;
                titleRect.anchorMin = new Vector2(0f, 1f);
                titleRect.anchorMax = Vector2.one;
                titleRect.pivot = new Vector2(0.5f, 1f);
                titleRect.offsetMin = new Vector2(horizontalPadding, -verticalPadding - titleHeight);
                titleRect.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);
                if (!panel.Description.gameObject.activeSelf) continue;
                var descriptionRect = panel.Description.rectTransform;
                descriptionRect.anchorMin = Vector2.zero;
                descriptionRect.anchorMax = Vector2.one;
                descriptionRect.offsetMin = new Vector2(horizontalPadding, verticalPadding);
                descriptionRect.offsetMax = new Vector2(-horizontalPadding, -verticalPadding - titleHeight - 6f * scale);
            }
        }

        private void ApplyPreviewTooltipFontSize(PreviewTooltipPanel panel, float scale)
        {
            panel.Title.fontSize = Mathf.Max(18f, _cardPreviewTooltipTitleFontSize) * scale;
            panel.Description.fontSize = Mathf.Max(14f, _cardPreviewTooltipDescriptionFontSize) * scale;
        }

        private static void SetPreviewRect(RectTransform rect, CardPreviewTooltipRect box)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(box.X, box.Y);
            rect.sizeDelta = new Vector2(box.Width, box.Height);
            rect.localScale = Vector3.one;
        }

        private TMP_FontAsset ResolvePreviewTooltipFont()
        {
            if (_cardPreviewTooltipFont != null)
            {
                return _cardPreviewTooltipFont;
            }

            var runtimeKoreanFont = CombatLogTextView.ResolveRuntimeKoreanFontAsset();
            return runtimeKoreanFont != null
                ? runtimeKoreanFont
                : _text == null
                    ? null
                    : _text.font;
        }

        private Transform ResolveOverlayCanvasTransform()
        {
            if (_text != null && _text.canvas != null)
            {
                var rootCanvas = _text.canvas.rootCanvas;
                if (rootCanvas != null)
                {
                    return rootCanvas.transform;
                }

                return _text.canvas.transform;
            }

            return null;
        }

        private void AutoAssignView()
        {
            if (_tileView == null)
            {
                _tileView = GetComponent<TileView>();
            }
        }

        private float GetAnimationDurationSeconds(string stateName)
        {
            var matchingClip = FindMatchingClip(stateName);
            return matchingClip == null ? 0f : matchingClip.length;
        }

        private bool ShouldLoopState(string stateName, AnimationClip matchingClip)
        {
            if (string.Equals(stateName, _idleStateName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(stateName, _drainedStateName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(stateName, _runStateName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return matchingClip != null && matchingClip.isLooping &&
                   !string.Equals(stateName, _attackStateName, StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(stateName, _beAttackedStateName, StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(stateName, _deathStateName, StringComparison.OrdinalIgnoreCase);
        }

        private void AutoAssignBootstrapper()
        {
            if (_battleBootstrapper == null)
            {
                _battleBootstrapper = UnityEngine.Object.FindFirstObjectByType<BattleBootstrapper>();
            }
        }

        private bool TryShouldShowCheonraJimangMark()
        {
            if (!_isOccupied || _tileView == null || _tileView.CurrentOccupant == null)
            {
                return false;
            }

            var runtimeId = _tileView.CurrentOccupantRuntimeId;
            if (string.IsNullOrWhiteSpace(runtimeId))
            {
                return false;
            }

            AutoAssignBootstrapper();
            var battleState = _battleBootstrapper == null ? null : _battleBootstrapper.CurrentBattleState;
            if (battleState == null)
            {
                return false;
            }

            var persistentEffects = battleState.PersistentEffects;
            var count = persistentEffects.Count;
            if (count == 0)
            {
                return false;
            }

            for (var i = 0; i < count; i++)
            {
                var persistentEffect = persistentEffects[i];
                if (persistentEffect == null || persistentEffect.IsExpired)
                {
                    continue;
                }

                if (!string.Equals(persistentEffect.EffectId, CheonraJimangEffectId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (string.Equals(persistentEffect.TargetRuntimeId, runtimeId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static Sprite[] GetCheonraJimangNetFrames()
        {
            if (s_cheonraJimangNetFrames != null) return s_cheonraJimangNetFrames;
            s_cheonraJimangNetFrames = Resources.LoadAll<Sprite>(CheonraJimangNetResourcePath);
            Array.Sort(s_cheonraJimangNetFrames, (left, right) => string.CompareOrdinal(left.name, right.name));
            return s_cheonraJimangNetFrames;
        }

        private static Sprite GetCheonraJimangMarkSprite()
        {
            if (s_cheonraJimangMarkSprite != null)
            {
                return s_cheonraJimangMarkSprite;
            }

            s_cheonraJimangMarkSprite = Resources.Load<Sprite>(CheonraJimangMarkResourcePath);
            if (s_cheonraJimangMarkSprite != null)
            {
                return s_cheonraJimangMarkSprite;
            }

            var texture = Resources.Load<Texture2D>(CheonraJimangMarkResourcePath);
            if (texture == null)
            {
                return null;
            }

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            s_cheonraJimangMarkSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            s_cheonraJimangMarkSprite.name = "CheonraJimangMarkSprite";
            return s_cheonraJimangMarkSprite;
        }

        private void AutoAssignVisualReferences()
        {
            if (_occupantVisualRoot == null)
            {
                var existingTransform = transform.Find(AutoVisualName);
                if (existingTransform is RectTransform rectTransform)
                {
                    _occupantVisualRoot = rectTransform;
                }
            }

            if (_occupantVisualRoot == null && _text != null)
            {
                var existingTextTransform = _text.rectTransform.Find(AutoVisualName);
                if (existingTextTransform is RectTransform textRectTransform)
                {
                    _occupantVisualRoot = textRectTransform;
                }
            }

            if (_occupantVisualRoot == null && _text != null && _text.rectTransform.parent != null)
            {
                var existingCanvasTransform = _text.rectTransform.parent.Find(AutoVisualName);
                if (existingCanvasTransform is RectTransform canvasRectTransform)
                {
                    _occupantVisualRoot = canvasRectTransform;
                }
            }

            if (_occupantVisualRoot != null && _occupantVisualImage == null)
            {
                _occupantVisualImage = _occupantVisualRoot.GetComponent<Image>();
            }

            if (_occupantVisualRoot != null && _occupantVisualAnimator == null)
            {
                _occupantVisualAnimator = _occupantVisualRoot.GetComponent<Animator>();
            }

            if (_occupantVisualRoot != null && _occupantVisualSpriteRenderer == null)
            {
                _occupantVisualSpriteRenderer = _occupantVisualRoot.GetComponent<SpriteRenderer>();
            }

            if (_occupantVisualRoot != null && _occupantVisualCanvas == null)
            {
                _occupantVisualCanvas = _occupantVisualRoot.GetComponent<Canvas>();
            }

            if (_occupantVisualRoot != null && _occupantStatRoot == null)
            {
                var statRoot = _occupantVisualRoot.Find(AutoStatBarName);
                if (statRoot is RectTransform statRectTransform)
                {
                    _occupantStatRoot = statRectTransform;
                    _occupantStatBackgroundImage = statRectTransform.GetComponent<Image>();
                    _occupantStatHeartImage = statRectTransform.Find("HeartIcon")?.GetComponent<Image>();
                    _occupantStatHpText = statRectTransform.Find("HpText")?.GetComponent<TMP_Text>();
                    _occupantStatAttackTypeImage = statRectTransform.Find("AttackTypeIcon")?.GetComponent<Image>();
                    _occupantStatAttackText = statRectTransform.Find("AttackText")?.GetComponent<TMP_Text>();
                    _attackReadyIndicator = statRectTransform.Find(AutoAttackReadyIndicatorName)?.GetComponent<Image>();
                    var huanShuIcon = statRectTransform.Find(AutoHuanShuIconName) as RectTransform;
                    if (huanShuIcon != null)
                    {
                        _huanShuStatusIconRoot = huanShuIcon;
                        _huanShuStatusIconBackground = huanShuIcon.GetComponent<Image>();
                        _huanShuStatusIconGlyph = huanShuIcon.Find("Glyph")?.GetComponent<Image>();
                        _huanShuStatusIconCore = huanShuIcon.Find("Core")?.GetComponent<Image>();
                    }
                }
            }
        }

        private void EnsureRuntimeVisualObjects()
        {
            var visualParent = ResolveOccupantVisualParent();

            if (_occupantVisualRoot != null)
            {
                if (visualParent != null && _occupantVisualRoot.parent != visualParent)
                {
                    _occupantVisualRoot.SetParent(visualParent, false);
                }

                EnsureOccupantVisualSpriteRenderer();
                return;
            }

            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            var visualObject = new GameObject(
                AutoVisualName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(Image),
                typeof(Animator),
                typeof(SpriteRenderer));
            visualObject.transform.SetParent(visualParent, false);

            _occupantVisualRoot = visualObject.GetComponent<RectTransform>();
            _occupantVisualCanvas = visualObject.GetComponent<Canvas>();
            _occupantVisualImage = visualObject.GetComponent<Image>();
            _occupantVisualAnimator = visualObject.GetComponent<Animator>();
            _occupantVisualSpriteRenderer = visualObject.GetComponent<SpriteRenderer>();
            ConfigureOccupantVisualSpriteRenderer();
        }

        private Transform ResolveOccupantVisualParent()
        {
            if (_text != null && _text.rectTransform.parent != null)
            {
                return _text.rectTransform.parent;
            }

            if (_text != null)
            {
                return _text.rectTransform;
            }

            return transform;
        }

        private RectTransform FindTileBackgroundRect()
        {
            if (_text == null)
            {
                return null;
            }

            var parent = _text.rectTransform.parent;
            if (parent == null)
            {
                return null;
            }

            if (_cachedTileBackgroundRect != null && _cachedTileBackgroundRect.parent == parent)
            {
                return _cachedTileBackgroundRect;
            }

            var tileBackground = parent.Find("TileBackground");
            _cachedTileBackgroundRect = tileBackground as RectTransform;
            _cachedTileBackgroundImage = null;
            return _cachedTileBackgroundRect;
        }

        private static void ApplyCenteredRectLayout(
            RectTransform rectTransform,
            Vector2 anchoredPosition,
            Vector2 size)
        {
            if (rectTransform == null)
            {
                return;
            }

            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = size;
            rectTransform.localScale = Vector3.one;
        }

        private Image FindTileBackgroundImage()
        {
            var tileBackgroundRect = FindTileBackgroundRect();
            if (tileBackgroundRect == null)
            {
                return null;
            }

            if (_cachedTileBackgroundImage != null && _cachedTileBackgroundImage.rectTransform == tileBackgroundRect)
            {
                return _cachedTileBackgroundImage;
            }

            _cachedTileBackgroundImage = tileBackgroundRect.GetComponent<Image>();
            return _cachedTileBackgroundImage;
        }

        private void EnsureRuntimeStatObjects()
        {
            if (!UnityEngine.Application.isPlaying || _occupantVisualRoot == null)
            {
                return;
            }

            if (_occupantStatRoot == null)
            {
                var statBarObject = new GameObject(AutoStatBarName, typeof(RectTransform), typeof(Image));
                statBarObject.transform.SetParent(_occupantVisualRoot, false);

                _occupantStatRoot = statBarObject.GetComponent<RectTransform>();
                _occupantStatBackgroundImage = statBarObject.GetComponent<Image>();
                _occupantStatBackgroundImage.raycastTarget = false;

                _occupantStatHeartImage = CreateStatImage("HeartIcon", _occupantStatRoot);
                _occupantStatHpText = CreateStatText("HpText", _occupantStatRoot, TextAlignmentOptions.Center);
                _occupantStatAttackTypeImage = CreateStatImage("AttackTypeIcon", _occupantStatRoot);
                _occupantStatAttackText = CreateStatText("AttackText", _occupantStatRoot, TextAlignmentOptions.Center);
            }

            if (_occupantStatCanvas == null)
            {
                _occupantStatCanvas = _occupantStatRoot.GetComponent<Canvas>();

                if (_occupantStatCanvas == null)
                {
                    _occupantStatCanvas =
                        _occupantStatRoot.gameObject.AddComponent<Canvas>();
                }
            }

            if (!_occupantStatCanvas.overrideSorting)
            {
                _occupantStatCanvas.overrideSorting = true;
            }

            var targetSortingLayerId = _occupantVisualCanvas != null
                ? _occupantVisualCanvas.sortingLayerID
                : 0;
            if (_occupantStatCanvas.sortingLayerID != targetSortingLayerId)
            {
                _occupantStatCanvas.sortingLayerID = targetSortingLayerId;
            }

            if (_occupantStatCanvas.sortingOrder != OccupantStatSortingOrder)
            {
                _occupantStatCanvas.sortingOrder = OccupantStatSortingOrder;
            }

            EnsureRuntimeAttackReadyIndicator();
            EnsureRuntimeHuanShuStatusIcon();
        }

        private void EnsureRuntimeAttackReadyIndicator()
        {
            if (_attackReadyIndicator != null || _occupantStatRoot == null) return;
            _attackReadyIndicator = CreateStatImage(AutoAttackReadyIndicatorName, _occupantStatRoot);
            if (s_attackReadyIndicatorSprite == null)
            {
                s_attackReadyIndicatorSprite = CreateIconSprite("AttackReadyDot", new[]
                {
                    "...XXX...", ".XXXXXXX.", ".XXXXXXX.", "XXXXXXXXX", "XXXXXXXXX",
                    "XXXXXXXXX", ".XXXXXXX.", ".XXXXXXX.", "...XXX..."
                }, Color.white);
            }
            _attackReadyIndicator.sprite = s_attackReadyIndicatorSprite;
            _attackReadyIndicator.preserveAspect = true;
            _attackReadyIndicator.gameObject.SetActive(false);
        }

        private void EnsureRuntimeHuanShuStatusIcon()
        {
            if (_huanShuStatusIconRoot != null || _occupantStatRoot == null)
            {
                return;
            }

            var iconObject = new GameObject(AutoHuanShuIconName, typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(_occupantStatRoot, false);
            _huanShuStatusIconRoot = iconObject.GetComponent<RectTransform>();
            _huanShuStatusIconBackground = iconObject.GetComponent<Image>();
            _huanShuStatusIconBackground.raycastTarget = false;

            _huanShuStatusIconGlyph = CreateStatImage("Glyph", _huanShuStatusIconRoot);
            _huanShuStatusIconCore = CreateStatImage("Core", _huanShuStatusIconRoot);
            SetHuanShuStatusIconActive(false);
        }

        private void EnsureRuntimeSpellEffectObjects()
        {
            var effectParent = EnsureSpellEffectOverlayRoot();
            if (_spellEffectRoot != null)
            {
                if (effectParent != null && _spellEffectRoot.parent != effectParent)
                {
                    _spellEffectRoot.SetParent(effectParent, false);
                }

                ApplySpellEffectLayout(_spellEffectSize);
                return;
            }

            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            if (effectParent == null)
            {
                return;
            }

            var effectObject = new GameObject(AutoSpellEffectName, typeof(RectTransform), typeof(Canvas), typeof(Image));
            effectObject.transform.SetParent(effectParent, false);
            _spellEffectRoot = effectObject.GetComponent<RectTransform>();
            _spellEffectCanvas = effectObject.GetComponent<Canvas>();
            _spellEffectImage = effectObject.GetComponent<Image>();
            _spellEffectImage.raycastTarget = false;
            _spellEffectImage.preserveAspect = true;
            _spellEffectImage.color = Color.white;
            _spellEffectImage.enabled = false;
            ApplySpellEffectLayout(_spellEffectSize);
        }

        private void EnsureRuntimePersistentMarkObjects()
        {
            var markParent = ResolveOccupantVisualParent();
            if (_persistentMarkRoot != null)
            {
                if (markParent != null && _persistentMarkRoot.parent != markParent)
                {
                    _persistentMarkRoot.SetParent(markParent, false);
                    ApplyPersistentMarkLayout();
                }

                return;
            }

            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            if (markParent == null)
            {
                return;
            }

            var markObject = new GameObject(AutoPersistentMarkName, typeof(RectTransform), typeof(Canvas), typeof(Image));
            markObject.transform.SetParent(markParent, false);
            _persistentMarkRoot = markObject.GetComponent<RectTransform>();
            _persistentMarkCanvas = markObject.GetComponent<Canvas>();
            _persistentMarkImage = markObject.GetComponent<Image>();
            _persistentMarkImage.raycastTarget = false;
            _persistentMarkImage.preserveAspect = true;
            _persistentMarkImage.color = Color.white;
            _persistentMarkImage.enabled = false;
            ApplyPersistentMarkLayout();
        }

        private IEnumerator PlayTransientSpriteEffectSequence(IReadOnlyList<Sprite> frames, float framesPerSecond, Vector2 size)
        {
            ApplySpellEffectLayout(size);
            if (_spellEffectRoot == null || _spellEffectImage == null)
            {
                yield break;
            }

            _spellEffectRoot.gameObject.SetActive(true);
            _spellEffectRoot.SetAsLastSibling();
            _spellEffectImage.enabled = true;

            var frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
            for (var frameIndex = 0; frameIndex < frames.Count; frameIndex++)
            {
                _spellEffectImage.sprite = frames[frameIndex];
                yield return new WaitForSecondsRealtime(frameDuration);
            }

            _spellEffectImage.sprite = null;
            _spellEffectImage.enabled = false;
            _spellEffectRoot.gameObject.SetActive(false);
            _spellEffectCoroutine = null;
        }

        private IEnumerator PlayFloatingValuePopupSequence(int amount, bool isHealing, float delaySeconds, int stackIndex,
            DamageType damageType, bool isCritical)
        {
            yield return PlayFloatingPopupSequence(
                FormatValuePopup(amount, isHealing, isCritical),
                ResolveValuePopupColor(isHealing, damageType, isCritical),
                isHealing,
                delaySeconds,
                stackIndex,
                numeric: true,
                sizeMultiplier: ResolveValuePopupSizeMultiplier(amount, isCritical),
                isCritical: isCritical);
        }

        private IEnumerator PlayFloatingPopupSequence(
            string popupValue,
            Color popupColor,
            bool isHealing,
            float delaySeconds,
            int stackIndex,
            bool numeric = false,
            float sizeMultiplier = 1f,
            bool isCritical = false)
        {
            if (delaySeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(delaySeconds);
            }

            var overlayRoot = EnsureValuePopupOverlayRoot();
            if (overlayRoot == null)
            {
                yield break;
            }

            var popupText = AcquireFloatingValueText(overlayRoot, isHealing);
            if (popupText == null)
            {
                yield break;
            }

            try
            {
                if (numeric) ApplyValuePopupNumberStyle(popupText);
                else ApplyValuePopupKeywordStyle(popupText);
                var popupRect = popupText.rectTransform;
                var baseAnchoredPosition = ResolveValuePopupAnchoredPosition(stackIndex);
                popupText.text = popupValue;
                popupText.color = popupColor;
                popupRect.anchoredPosition = baseAnchoredPosition;

                var duration = Mathf.Max(0.05f, _valuePopupDuration);
                var elapsed = 0f;
                EvaluateValuePopupMotion(0f, duration, _valuePopupRiseDistance, isHealing, stackIndex,
                    out var startScale, out _, out _, isCritical);
                popupRect.localScale = Vector3.one * (startScale * sizeMultiplier);
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    EvaluateValuePopupMotion(elapsed, duration, _valuePopupRiseDistance, isHealing, stackIndex,
                        out var scale, out var offset, out var alpha, isCritical);
                    var currentColor = popupColor;
                    currentColor.a = alpha;
                    popupText.color = currentColor;
                    popupRect.localScale = Vector3.one * (scale * sizeMultiplier);
                    popupRect.anchoredPosition = baseAnchoredPosition + offset;
                    yield return null;
                }
            }
            finally
            {
                ReleaseFloatingValueText(popupText);
            }
        }

        private Transform EnsureSpellEffectOverlayRoot()
        {
            if (s_spellEffectOverlayRoot != null)
            {
                return s_spellEffectOverlayRoot;
            }

            var overlayCanvasTransform = ResolveOverlayCanvasTransform();
            if (overlayCanvasTransform == null)
            {
                return null;
            }

            var existingOverlayTransform = overlayCanvasTransform.Find(AutoSpellEffectOverlayName);
            if (existingOverlayTransform is RectTransform existingOverlayRoot)
            {
                s_spellEffectOverlayRoot = existingOverlayRoot;
            }

            if (s_spellEffectOverlayRoot == null)
            {
                var overlayObject = new GameObject(
                    AutoSpellEffectOverlayName,
                    typeof(RectTransform),
                    typeof(Canvas));
                overlayObject.transform.SetParent(overlayCanvasTransform, false);
                s_spellEffectOverlayRoot = overlayObject.GetComponent<RectTransform>();
            }

            var overlayCanvas = s_spellEffectOverlayRoot.GetComponent<Canvas>();
            if (overlayCanvas != null)
            {
                overlayCanvas.overrideSorting = true;
                overlayCanvas.sortingOrder = _spellEffectSortingOrder;
            }

            s_spellEffectOverlayRoot.anchorMin = Vector2.zero;
            s_spellEffectOverlayRoot.anchorMax = Vector2.one;
            s_spellEffectOverlayRoot.pivot = new Vector2(0.5f, 0.5f);
            s_spellEffectOverlayRoot.offsetMin = Vector2.zero;
            s_spellEffectOverlayRoot.offsetMax = Vector2.zero;
            s_spellEffectOverlayRoot.localScale = Vector3.one;
            s_spellEffectOverlayRoot.SetAsLastSibling();
            return s_spellEffectOverlayRoot;
        }

        private Transform EnsureValuePopupOverlayRoot()
        {
            if (s_valuePopupOverlayRoot != null)
            {
                return s_valuePopupOverlayRoot;
            }

            var overlayCanvasTransform = ResolveOverlayCanvasTransform();
            if (overlayCanvasTransform == null)
            {
                return null;
            }

            var existingOverlayTransform = overlayCanvasTransform.Find(AutoValuePopupOverlayName);
            if (existingOverlayTransform is RectTransform existingOverlayRoot)
            {
                s_valuePopupOverlayRoot = existingOverlayRoot;
            }

            if (s_valuePopupOverlayRoot == null)
            {
                var overlayObject = new GameObject(
                    AutoValuePopupOverlayName,
                    typeof(RectTransform),
                    typeof(Canvas));
                overlayObject.transform.SetParent(overlayCanvasTransform, false);
                s_valuePopupOverlayRoot = overlayObject.GetComponent<RectTransform>();
            }

            var overlayCanvas = s_valuePopupOverlayRoot.GetComponent<Canvas>();
            if (overlayCanvas != null)
            {
                overlayCanvas.overrideSorting = true;
                overlayCanvas.sortingOrder = _valuePopupSortingOrder;
            }

            s_valuePopupOverlayRoot.anchorMin = Vector2.zero;
            s_valuePopupOverlayRoot.anchorMax = Vector2.one;
            s_valuePopupOverlayRoot.pivot = new Vector2(0.5f, 0.5f);
            s_valuePopupOverlayRoot.offsetMin = Vector2.zero;
            s_valuePopupOverlayRoot.offsetMax = Vector2.zero;
            s_valuePopupOverlayRoot.localScale = Vector3.one;
            s_valuePopupOverlayRoot.SetAsLastSibling();
            return s_valuePopupOverlayRoot;
        }

        private const int MaxPooledFloatingPopups = 24;
        private static readonly Stack<TMP_Text> s_floatingPopupPool = new Stack<TMP_Text>(MaxPooledFloatingPopups);
        private static Transform s_floatingPopupPoolParent;

        internal static int FloatingPopupCreateCount { get; private set; }
        internal static int FloatingPopupReuseCount { get; private set; }

        internal static void ResetFloatingPopupPoolStatsForTests()
        {
            FloatingPopupCreateCount = 0;
            FloatingPopupReuseCount = 0;
            while (s_floatingPopupPool.Count > 0)
            {
                var pooled = s_floatingPopupPool.Pop();
                if (pooled != null)
                {
                    if (UnityEngine.Application.isPlaying) Destroy(pooled.gameObject);
                    else DestroyImmediate(pooled.gameObject);
                }
            }
            s_floatingPopupPoolParent = null;
        }

        private TMP_Text AcquireFloatingValueText(Transform parent, bool isHealing)
        {
            if (s_floatingPopupPoolParent != parent)
            {
                s_floatingPopupPool.Clear();
                s_floatingPopupPoolParent = parent;
            }

            while (s_floatingPopupPool.Count > 0)
            {
                var pooled = s_floatingPopupPool.Pop();
                if (pooled == null) continue;
                if (pooled.transform.parent != parent) pooled.transform.SetParent(parent, false);
                pooled.gameObject.SetActive(true);
                pooled.transform.SetAsLastSibling();
                pooled.rectTransform.localScale = Vector3.one;
                pooled.color = isHealing ? _healingPopupColor : _damagePopupColor;
                FloatingPopupReuseCount++;
                return pooled;
            }

            FloatingPopupCreateCount++;
            return CreateFloatingValueText(parent, isHealing);
        }

        private static void ReleaseFloatingValueText(TMP_Text popupText)
        {
            if (popupText == null) return;
            if (s_floatingPopupPoolParent != null &&
                popupText.transform.parent == s_floatingPopupPoolParent &&
                s_floatingPopupPool.Count < MaxPooledFloatingPopups)
            {
                popupText.gameObject.SetActive(false);
                s_floatingPopupPool.Push(popupText);
                return;
            }

            if (UnityEngine.Application.isPlaying) Destroy(popupText.gameObject);
            else DestroyImmediate(popupText.gameObject);
        }

        private void ApplyValuePopupKeywordStyle(TMP_Text popupText)
        {
            if (popupText == null) return;
            if (_text != null && _text.font != null)
            {
                popupText.font = _text.font;
                if (_text.font.material != null) popupText.fontSharedMaterial = _text.font.material;
            }
            popupText.fontSize = _valuePopupFontSize;
            popupText.rectTransform.sizeDelta = new Vector2(120f, 44f);
        }

        private TMP_Text CreateFloatingValueText(Transform parent, bool isHealing)
        {
            var textObject = new GameObject("ValuePopupText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            var popupText = textObject.GetComponent<TextMeshProUGUI>();
            if (_text != null && _text.font != null)
            {
                popupText.font = _text.font;
            }

            popupText.fontSize = _valuePopupFontSize;
            popupText.alignment = TextAlignmentOptions.Center;
            popupText.textWrappingMode = TextWrappingModes.NoWrap;
            popupText.overflowMode = TextOverflowModes.Overflow;
            popupText.raycastTarget = false;
            popupText.text = "0";
            popupText.color = isHealing ? _healingPopupColor : _damagePopupColor;

            var popupRect = popupText.rectTransform;
            popupRect.anchorMin = new Vector2(0.5f, 0.5f);
            popupRect.anchorMax = new Vector2(0.5f, 0.5f);
            popupRect.pivot = new Vector2(0.5f, 0.5f);
            popupRect.sizeDelta = new Vector2(72f, 36f);
            popupRect.localScale = Vector3.one;
            return popupText;
        }

        // ThaleahFat digits with one shared outline + drop-shadow material (no per-popup material instances).
        private void ApplyValuePopupNumberStyle(TMP_Text popupText)
        {
            var font = ResolveValuePopupFont();
            if (font == null) return;
            popupText.font = font;
            popupText.fontSize = _valuePopupFontSize * Mathf.Max(0.1f, _valuePopupNumberScale);
            popupText.rectTransform.sizeDelta = new Vector2(160f, 64f);
            var material = ResolveValuePopupNumberMaterial(font);
            if (material != null) popupText.fontSharedMaterial = material;
        }

        internal TMP_FontAsset ResolveValuePopupFont()
        {
            if (_valuePopupFont != null) return _valuePopupFont;
            if (s_defaultValuePopupFont == null)
                s_defaultValuePopupFont = Resources.Load<TMP_FontAsset>(ValuePopupFontResourcePath);
            return s_defaultValuePopupFont;
        }

        private static Material ResolveValuePopupNumberMaterial(TMP_FontAsset font)
        {
            if (font == null || font.material == null) return null;
            if (s_valuePopupNumberMaterial != null && s_valuePopupNumberMaterialFont == font)
                return s_valuePopupNumberMaterial;
            var material = new Material(font.material) { name = "ValuePopupNumberOutline" };
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.32f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.04f, 0.04f, 0.06f, 1f));
            material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.75f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.55f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.1f);
            s_valuePopupNumberMaterial = material;
            s_valuePopupNumberMaterialFont = font;
            return material;
        }

        private Vector2 ResolveValuePopupAnchoredPosition(int stackIndex)
        {
            var overlayRoot = s_valuePopupOverlayRoot;
            if (overlayRoot == null)
            {
                return _valuePopupOffset;
            }

            var worldPosition = _occupantVisualRoot != null
                ? _occupantVisualRoot.position
                : GetTileAnchorWorldPosition();
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, worldPosition);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    overlayRoot,
                    screenPoint,
                    null,
                    out var localPoint))
            {
                return localPoint + _valuePopupOffset + new Vector2(0f, stackIndex * 16f);
            }

            return _valuePopupOffset + new Vector2(0f, stackIndex * 16f);
        }

        private void ApplyPersistentMarkLayout()
        {
            if (_persistentMarkRoot == null)
            {
                return;
            }

            var responsiveTileScale = GetResponsiveTileScale();
            var resolvedMarkOffset = _persistentMarkOffset * responsiveTileScale;
            Vector2 targetAnchorMin;
            Vector2 targetAnchorMax;
            Vector2 targetPivot;
            Vector2 targetAnchoredPosition;
            Quaternion targetLocalRotation;

            if (_occupantVisualRoot != null)
            {
                targetAnchorMin = _occupantVisualRoot.anchorMin;
                targetAnchorMax = _occupantVisualRoot.anchorMax;
                targetPivot = _occupantVisualRoot.pivot;
                targetAnchoredPosition = _occupantVisualRoot.anchoredPosition + resolvedMarkOffset;
                targetLocalRotation = _occupantVisualRoot.localRotation;
            }
            else
            {
                var tileBackgroundRect = FindTileBackgroundRect();
                if (tileBackgroundRect != null)
                {
                    targetAnchorMin = tileBackgroundRect.anchorMin;
                    targetAnchorMax = tileBackgroundRect.anchorMax;
                    targetPivot = tileBackgroundRect.pivot;
                    targetAnchoredPosition = tileBackgroundRect.anchoredPosition + resolvedMarkOffset;
                    targetLocalRotation = tileBackgroundRect.localRotation;
                }
                else
                {
                    targetAnchorMin = new Vector2(0.5f, 0.5f);
                    targetAnchorMax = new Vector2(0.5f, 0.5f);
                    targetPivot = new Vector2(0.5f, 0.5f);
                    targetAnchoredPosition = resolvedMarkOffset;
                    targetLocalRotation = Quaternion.identity;
                }
            }

            // The net sheet shares the unit's 512px cell, so it covers the unit visual exactly
            // (and follows per-card visual scaling); the legacy image keeps the scene-authored size.
            var targetSizeDelta = _persistentMarkUsesUnitCell && _occupantVisualRoot != null
                ? _occupantVisualRoot.sizeDelta
                : _persistentMarkSize * responsiveTileScale;

            if (_persistentMarkRoot.anchorMin != targetAnchorMin) _persistentMarkRoot.anchorMin = targetAnchorMin;
            if (_persistentMarkRoot.anchorMax != targetAnchorMax) _persistentMarkRoot.anchorMax = targetAnchorMax;
            if (_persistentMarkRoot.pivot != targetPivot) _persistentMarkRoot.pivot = targetPivot;
            if (_persistentMarkRoot.anchoredPosition != targetAnchoredPosition) _persistentMarkRoot.anchoredPosition = targetAnchoredPosition;
            if (_persistentMarkRoot.localRotation != targetLocalRotation) _persistentMarkRoot.localRotation = targetLocalRotation;
            if (_persistentMarkRoot.sizeDelta != targetSizeDelta) _persistentMarkRoot.sizeDelta = targetSizeDelta;
            if (_persistentMarkRoot.localScale != Vector3.one) _persistentMarkRoot.localScale = Vector3.one;

            var parent = _persistentMarkRoot.parent;
            if (parent != null)
            {
                var sharesParentWithInteractionSurface =
                    _interactionSurfaceRoot != null && _interactionSurfaceRoot.parent == parent;
                var targetSiblingIndex = sharesParentWithInteractionSurface
                    ? Mathf.Max(0, parent.childCount - 2)
                    : parent.childCount - 1;
                if (_persistentMarkRoot.GetSiblingIndex() != targetSiblingIndex)
                {
                    _persistentMarkRoot.SetSiblingIndex(targetSiblingIndex);
                }
            }

            if (_persistentMarkCanvas == null)
            {
                _persistentMarkCanvas = _persistentMarkRoot.GetComponent<Canvas>();
            }

            if (_persistentMarkCanvas == null && UnityEngine.Application.isPlaying)
            {
                _persistentMarkCanvas = _persistentMarkRoot.gameObject.AddComponent<Canvas>();
            }

            if (_persistentMarkCanvas != null)
            {
                if (!_persistentMarkCanvas.overrideSorting) _persistentMarkCanvas.overrideSorting = true;
                if (_persistentMarkCanvas.sortingOrder != _persistentMarkSortingOrder) _persistentMarkCanvas.sortingOrder = _persistentMarkSortingOrder;
            }
        }

        private Image CreateStatImage(string objectName, Transform parent)
        {
            var iconObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(parent, false);
            var image = iconObject.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = _occupantStatIconColor;
            return image;
        }

        private TMP_Text CreateStatText(string objectName, Transform parent, TextAlignmentOptions alignment)
        {
            var textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            var runtimeText = textObject.GetComponent<TextMeshProUGUI>();
            if (_occupantStatFontOverride != null)
            {
                runtimeText.font = _occupantStatFontOverride;
            }
            else if (_text != null && _text.font != null)
            {
                runtimeText.font = _text.font;
            }

            runtimeText.fontSize = _occupantStatFontSize;
            runtimeText.alignment = alignment;
            runtimeText.textWrappingMode = TextWrappingModes.NoWrap;
            runtimeText.overflowMode = TextOverflowModes.Overflow;
            runtimeText.raycastTarget = false;
            runtimeText.color = _occupantStatTextColor;
            return runtimeText;
        }

        private void CacheBaseScale()
        {
            if (_text != null)
            {
                _baseScale = _text.rectTransform.localScale;
            }
        }

        private void ApplyVisualLayout()
        {
            if (_occupantVisualRoot == null)
            {
                return;
            }

            EnsureOccupantVisualCanvas();
            var facingScaleX = GetOccupantFacingScaleX();
            var tileBackgroundRect = FindTileBackgroundRect();
            var responsiveVisualScale = GetResponsiveTileScale();
            var referenceVisualOffset = _occupantVisualFineOffset + DefaultOccupantVisualLiftOffset;
            var resolvedVisualOffset = tileBackgroundRect == null
                ? referenceVisualOffset
                : BoardResponsiveLayoutCalculator.ScaleTileRelativeOffset(
                    referenceVisualOffset,
                    tileBackgroundRect.rect.size,
                    _occupantVisualReferenceTileSize);
            if (tileBackgroundRect != null)
            {
                _occupantVisualRoot.anchorMin = tileBackgroundRect.anchorMin;
                _occupantVisualRoot.anchorMax = tileBackgroundRect.anchorMax;
                _occupantVisualRoot.pivot = tileBackgroundRect.pivot;
                _occupantVisualRoot.anchoredPosition = tileBackgroundRect.anchoredPosition + resolvedVisualOffset;
                _occupantVisualRoot.localRotation = tileBackgroundRect.localRotation;
            }
            else
            {
                _occupantVisualRoot.anchorMin = new Vector2(0.5f, 0.5f);
                _occupantVisualRoot.anchorMax = new Vector2(0.5f, 0.5f);
                _occupantVisualRoot.pivot = new Vector2(0.5f, 0.5f);
                _occupantVisualRoot.anchoredPosition = _occupantVisualAnchoredPosition + resolvedVisualOffset;
                _occupantVisualRoot.localRotation = Quaternion.identity;
            }

            _occupantVisualRoot.sizeDelta = _occupantVisualSize *
                                            Mathf.Max(0.1f, _occupantVisualScaleMultiplier) *
                                            responsiveVisualScale;
            var atlasScale = _lastVisualCardId == GwangmaPresentationAssets.CardId
                ? GwangmaPresentationAssets.BoardScale
                : _lastVisualCardId == BlueDragonPresentationAssets.CardId && _blueDragonUsesScaledMotion
                    ? BlueDragonPresentationAssets.BoardScale
                    : 1f;
            if (atlasScale != 1f)
            {
                // New art fills its cells; keep its ground line at the existing tile lift.
                var originalHeight = _occupantVisualRoot.sizeDelta.y;
                _occupantVisualRoot.sizeDelta *= atlasScale;
                _occupantVisualRoot.anchoredPosition -= Vector2.up * originalHeight * (1f - atlasScale) * 0.5f;
            }
            _occupantVisualRoot.localScale = new Vector3(facingScaleX, 1f, 1f);
            _occupantVisualRoot.SetAsFirstSibling();

            if (_occupantVisualImage != null)
            {
                ApplyDrainedVisualBrightness(_lastVisualWasDrained);
                _occupantVisualImage.preserveAspect = true;
                _occupantVisualImage.raycastTarget = false;
            }
        }

        private void ApplyDrainedVisualBrightness(bool isDrained)
        {
            if (_occupantVisualImage == null)
            {
                return;
            }

            var targetColor = isDrained
                ? new Color(0.55f, 0.55f, 0.55f, 1f)
                : Color.white;
            if (_occupantVisualImage.color != targetColor)
            {
                _occupantVisualImage.color = targetColor;
            }
        }

        private void EnsureOccupantVisualCanvas()
        {
            if (_occupantVisualRoot == null)
            {
                return;
            }

            if (_occupantVisualCanvas == null)
            {
                _occupantVisualCanvas = _occupantVisualRoot.GetComponent<Canvas>();
            }

            if (_occupantVisualCanvas == null && UnityEngine.Application.isPlaying)
            {
                _occupantVisualCanvas = _occupantVisualRoot.gameObject.AddComponent<Canvas>();
            }

            if (_occupantVisualCanvas == null)
            {
                return;
            }

            if (_occupantVisualCanvas.overrideSorting != _overrideOccupantVisualSorting)
            {
                _occupantVisualCanvas.overrideSorting = _overrideOccupantVisualSorting;
            }

            if (_occupantVisualCanvas.sortingOrder != _occupantVisualSortingOrder)
            {
                _occupantVisualCanvas.sortingOrder = _occupantVisualSortingOrder;
            }
        }

        private void ApplySpellEffectLayout(Vector2 size)
        {
            if (_spellEffectRoot == null)
            {
                return;
            }

            _spellEffectRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _spellEffectRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _spellEffectRoot.pivot = new Vector2(0.5f, 0.5f);
            _spellEffectRoot.localRotation = Quaternion.identity;
            _spellEffectRoot.localScale = Vector3.one;
            var responsiveTileScale = GetResponsiveTileScale();
            var resolvedEffectOffset = _spellEffectOffset * responsiveTileScale;

            if (s_spellEffectOverlayRoot != null)
            {
                var worldPosition = _occupantVisualRoot != null
                    ? _occupantVisualRoot.position
                    : GetTileAnchorWorldPosition();
                var screenPoint = RectTransformUtility.WorldToScreenPoint(null, worldPosition);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        s_spellEffectOverlayRoot,
                        screenPoint,
                        null,
                        out var localPoint))
                {
                    _spellEffectRoot.anchoredPosition = localPoint + resolvedEffectOffset;
                }
                else
                {
                    _spellEffectRoot.anchoredPosition = resolvedEffectOffset;
                }
            }
            else
            {
                _spellEffectRoot.anchoredPosition = resolvedEffectOffset;
            }

            var resolvedEffectSize = size == Vector2.zero ? _spellEffectSize : size;
            _spellEffectRoot.sizeDelta = resolvedEffectSize * responsiveTileScale;
            _spellEffectRoot.gameObject.SetActive(false);

            if (_spellEffectCanvas == null)
            {
                _spellEffectCanvas = _spellEffectRoot.GetComponent<Canvas>();
            }

            if (_spellEffectCanvas == null && UnityEngine.Application.isPlaying)
            {
                _spellEffectCanvas = _spellEffectRoot.gameObject.AddComponent<Canvas>();
            }

            if (_spellEffectCanvas != null)
            {
                _spellEffectCanvas.overrideSorting = true;
                _spellEffectCanvas.sortingOrder = _spellEffectSortingOrder;
            }
        }

        private void ApplyStatBarLayout()
        {
            ApplyStatBarLayout(
                _statBarCacheValid ? _cachedStatBarColor : _occupantStatBarColor,
                _cachedStatBarAttackReadyForLayout);
        }

        private void ApplyStatBarLayout(Color backgroundColor, bool isAttackReadyVisible = false)
        {
            if (_occupantStatRoot == null)
            {
                return;
            }

            StatBarLayoutCount++;

            var facingScaleX = GetOccupantFacingScaleX();
            var responsiveTileScale = GetResponsiveTileScale();
            _occupantStatRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _occupantStatRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _occupantStatRoot.pivot = new Vector2(0.5f, 0.5f);
            _occupantStatRoot.anchoredPosition = new Vector2(
                _occupantStatBarOffset.x * responsiveTileScale,
                _occupantStatBarOffset.y *
                Mathf.Max(1f, _occupantVisualScaleMultiplier) *
                responsiveTileScale);
            _occupantStatRoot.localScale = new Vector3(facingScaleX, 1f, 1f);

            if (_occupantStatBackgroundImage != null)
            {
                if (_occupantStatBackgroundImage.color != backgroundColor)
                {
                    _occupantStatBackgroundImage.color = backgroundColor;
                }

                if (_occupantStatBackgroundImage.raycastTarget)
                {
                    _occupantStatBackgroundImage.raycastTarget = false;
                }
            }

            var dotSize = Mathf.Clamp(_attackReadyIndicatorSize, 2f, Mathf.Max(2f, _occupantStatBarSize.y - 4f));
            var hasStatusDurations = _activeStatusDurationCount > 0;
            // The dot keeps its own right-hand lane. Normal occupants reserve it even while hidden so attacking
            // never shifts stats; occupants with timed status badges reclaim that lane unless the dot is also shown.
            var reserveIndicatorLane = hasStatusDurations ? isAttackReadyVisible : _showAttackReadyIndicator;
            var indicatorLane = reserveIndicatorLane ? dotSize + 6f : 0f;
            var hpWidth = MeasureStatTextWidth(_occupantStatHpText);
            var attackWidth = MeasureStatTextWidth(_occupantStatAttackText);
            const float iconTextGap = 3f;
            const float pairGap = 8f;
            var defenseLane = DefenseIconLaneWidth;
            var weaponDurabilityLane = WeaponDurabilityLaneWidth;
            var baseGroupWidth = weaponDurabilityLane + _occupantStatIconSize.x * 2f + hpWidth + attackWidth + iconTextGap * 2f + pairGap + defenseLane;
            // CC-20261218-15 + 2026-12-21 weapon durability + 2026-12-26 status duration badges:
            // extra lanes widen the bar up to the tile cap before scaling text down.
            var useTwoRowStatus = false;
            float groupWidth;
            float barWidth;
            float fitScale;
            if (!hasStatusDurations)
            {
                groupWidth = baseGroupWidth;
                var extraLane = defenseLane + weaponDurabilityLane;
                barWidth = extraLane > 0f
                    ? Mathf.Clamp(groupWidth + indicatorLane + 8f, _occupantStatBarSize.x,
                        _occupantStatBarSize.x + _defenseIconMaxBarGrowth + (weaponDurabilityLane > 0f ? 20f : 0f))
                    : _occupantStatBarSize.x;
                if (_responsiveTileWidth > 0f) barWidth = Mathf.Min(barWidth, _responsiveTileWidth);
                var availableWidth = Mathf.Max(1f, barWidth - indicatorLane - 8f);
                fitScale = Mathf.Min(1f, availableWidth / Mathf.Max(1f, groupWidth));
            }
            else
            {
                var maxStatusBarWidth = _occupantStatBarSize.x + _defenseIconMaxBarGrowth +
                    (weaponDurabilityLane > 0f ? 20f : 0f) + StatusDurationMaxBarGrowth;
                if (_responsiveTileWidth > 0f)
                {
                    maxStatusBarWidth = Mathf.Min(maxStatusBarWidth, _responsiveTileWidth);
                }

                var singleRowStatusLane = MeasureSingleRowStatusDurationLaneWidth();
                var singleRowGroupWidth = baseGroupWidth + singleRowStatusLane;
                var singleRowBarWidth = Mathf.Clamp(
                    singleRowGroupWidth + indicatorLane + 8f,
                    Mathf.Min(_occupantStatBarSize.x, maxStatusBarWidth),
                    maxStatusBarWidth);
                var singleRowAvailableWidth = Mathf.Max(1f, singleRowBarWidth - indicatorLane - 8f);
                var singleRowFitScale = Mathf.Min(1f, singleRowAvailableWidth / Mathf.Max(1f, singleRowGroupWidth));

                if (_activeStatusDurationCount >= 2 && singleRowFitScale < StatusDurationTwoRowScaleThreshold)
                {
                    useTwoRowStatus = true;
                    var twoRowStatusLane = MeasureTwoRowStatusDurationLaneWidth();
                    groupWidth = baseGroupWidth + twoRowStatusLane;
                    barWidth = Mathf.Clamp(
                        groupWidth + indicatorLane + 8f,
                        Mathf.Min(_occupantStatBarSize.x, maxStatusBarWidth),
                        maxStatusBarWidth);
                    var availableWidth = Mathf.Max(1f, barWidth - indicatorLane - 8f);
                    fitScale = Mathf.Min(1f, availableWidth / Mathf.Max(1f, groupWidth));
                }
                else
                {
                    groupWidth = singleRowGroupWidth;
                    barWidth = singleRowBarWidth;
                    fitScale = singleRowFitScale;
                }
            }

            _occupantStatRoot.sizeDelta = new Vector2(barWidth, _occupantStatBarSize.y);
            var cursor = -indicatorLane * 0.5f - groupWidth * fitScale * 0.5f;
            var iconWidth = _occupantStatIconSize.x * fitScale;
            var textHeight = Mathf.Max(22f, _occupantStatBarSize.y - 4f);
            // User request 2026-12-08 & 2026-12-21 & 2026-12-26:
            // [yellow weapon durability] attack icon/value on the left, shields, heart/HP, [status duration badges] on the right.
            cursor = PlaceWeaponDurability(cursor, fitScale, textHeight);
            ApplyStatIconLayout(_occupantStatAttackTypeImage, new Vector2(cursor + iconWidth * 0.5f, 0f), fitScale);
            cursor += iconWidth + iconTextGap * fitScale;
            ApplyStatTextLayout(_occupantStatAttackText, new Vector2(cursor + attackWidth * fitScale * 0.5f, 0f),
                new Vector2(attackWidth, textHeight), fitScale);
            cursor += (attackWidth + pairGap) * fitScale;
            cursor = PlaceDefenseIcons(cursor, fitScale);
            ApplyStatIconLayout(_occupantStatHeartImage, new Vector2(cursor + iconWidth * 0.5f, 0f), fitScale);
            cursor += iconWidth + iconTextGap * fitScale;
            ApplyStatTextLayout(_occupantStatHpText, new Vector2(cursor + hpWidth * fitScale * 0.5f, 0f),
                new Vector2(hpWidth, textHeight), fitScale);
            cursor += hpWidth * fitScale;
            PlaceStatusDurationBadges(cursor, fitScale, useTwoRowStatus);
            if (_attackReadyIndicator != null)
            {
                var dot = _attackReadyIndicator.rectTransform;
                dot.anchorMin = dot.anchorMax = new Vector2(1f, 0.5f);
                dot.pivot = new Vector2(0.5f, 0.5f);
                dot.anchoredPosition = new Vector2(-3f - dotSize * 0.5f, 0f);
                dot.sizeDelta = new Vector2(dotSize, dotSize);
                dot.localScale = Vector3.one;
                _attackReadyIndicator.color = _attackReadyIndicatorColor;
                _attackReadyIndicator.raycastTarget = false;
            }
            ApplyOccupantStatFont(_occupantStatHpText);
            ApplyOccupantStatFont(_occupantStatAttackText);
            ApplyHuanShuStatusIconLayout();
        }

        private void ApplyOccupantStatFont(TMP_Text textComponent)
        {
            if (textComponent != null && _occupantStatFontOverride != null)
            {
                textComponent.font = _occupantStatFontOverride;
            }
        }

        private void ApplyHuanShuStatusIconLayout()
        {
            if (_huanShuStatusIconRoot == null)
            {
                return;
            }

            _huanShuStatusIconRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _huanShuStatusIconRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _huanShuStatusIconRoot.pivot = new Vector2(0.5f, 0.5f);
            _huanShuStatusIconRoot.anchoredPosition = _huanShuStatusIconOffset;
            _huanShuStatusIconRoot.sizeDelta = _huanShuStatusIconSize;
            _huanShuStatusIconRoot.localScale = Vector3.one;
            _huanShuStatusIconRoot.localRotation = Quaternion.identity;

            if (_huanShuStatusIconBackground != null)
            {
                _huanShuStatusIconBackground.color = _huanShuStatusIconColor;
                _huanShuStatusIconBackground.raycastTarget = false;
            }

            ApplyHuanShuGlyphLayout(
                _huanShuStatusIconGlyph,
                0.58f,
                45f,
                _huanShuStatusGlyphColor);
            ApplyHuanShuGlyphLayout(
                _huanShuStatusIconCore,
                0.22f,
                0f,
                _huanShuStatusIconColor);
        }

        private static void ApplyHuanShuGlyphLayout(
            Image image,
            float sizeRatio,
            float rotationDegrees,
            Color color)
        {
            if (image == null)
            {
                return;
            }

            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = new Vector3(sizeRatio, sizeRatio, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, rotationDegrees);
            image.color = color;
            image.raycastTarget = false;
        }

        private float MeasureStatTextWidth(TMP_Text textComponent)
        {
            if (textComponent == null) return 0f;
            ApplyOccupantStatFont(textComponent);
            textComponent.fontSize = _occupantStatFontSize;
            return Mathf.Max(1f, textComponent.preferredWidth);
        }

        private void ApplyStatIconLayout(Image image, Vector2 anchoredPosition, float scale)
        {
            if (image == null)
            {
                return;
            }

            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = _occupantStatIconSize;
            rect.localScale = new Vector3(scale, scale, 1f);
        }

        private void ApplyStatTextLayout(TMP_Text textComponent, Vector2 anchoredPosition, Vector2 size, float scale)
        {
            if (textComponent == null)
            {
                return;
            }

            var rect = textComponent.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            rect.localScale = new Vector3(scale, scale, 1f);
            textComponent.fontSize = _occupantStatFontSize;
            textComponent.alignment = TextAlignmentOptions.Center;
        }

        private float GetOccupantFacingScaleX()
        {
            if (_visualFacingScaleXOverride.HasValue)
            {
                return _visualFacingScaleXOverride.Value;
            }

            if (_tileView?.CurrentOccupant?.OwnerId == PlayerId.AI)
            {
                return -1f;
            }

            return 1f;
        }

        private void ApplyPulse()
        {
            if (_text == null)
            {
                return;
            }

            var shouldPulse = _lastHighlightState != BattleHighlightState.None;
            var targetScale = _baseScale;

            if (shouldPulse)
            {
                var pulse = 1f + (Mathf.Sin(Time.unscaledTime * _pulseSpeed) * (_pulseScale - 1f));
                targetScale = _baseScale * pulse;
            }

            var currentScale = _text.rectTransform.localScale;
            if (!shouldPulse && (currentScale - targetScale).sqrMagnitude < 1e-6f)
            {
                if (currentScale != targetScale)
                {
                    _text.rectTransform.localScale = targetScale;
                }

                return;
            }

            var lerpT = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            _text.rectTransform.localScale = Vector3.Lerp(
                currentScale,
                targetScale,
                lerpT);
        }

        private Color ResolveColor(BattleHighlightState highlightState)
        {
            return highlightState switch
            {
                BattleHighlightState.Selected => _selectedColor,
                BattleHighlightState.Playable => _playableColor,
                BattleHighlightState.MoveTarget => _moveTargetColor,
                BattleHighlightState.SwapTarget => _swapTargetColor,
                BattleHighlightState.AttackTarget => _attackTargetColor,
                BattleHighlightState.SpellTarget => _spellTargetColor,
                BattleHighlightState.DragHoverTarget => _attackTargetColor,
                BattleHighlightState.PiercingSecondaryTarget => new Color(1f, 0.84f, 0.45f),
                _ => _normalColor,
            };
        }

        private void RefreshTileBackgroundHighlight()
        {
            var tileBackgroundImage = FindTileBackgroundImage();
            if (tileBackgroundImage == null)
            {
                if (_piercingPreviewOverlay != null) _piercingPreviewOverlay.Hide();
                return;
            }

            var highlight = _tileView != null ? _tileView.HighlightState : _lastHighlightState;
            var showTargetPulse = highlight == BattleHighlightState.Playable ||
                                  highlight == BattleHighlightState.SpellTarget;
            if (showTargetPulse && _cardTargetPulse == null)
                _cardTargetPulse = TileTargetPulse.Create(tileBackgroundImage);
            if (_cardTargetPulse != null)
                _cardTargetPulse.Refresh(tileBackgroundImage, showTargetPulse, Time.unscaledTime);

            var showPiercingPreview = highlight == BattleHighlightState.PiercingSecondaryTarget;
            if (showPiercingPreview && _piercingPreviewOverlay == null)
                _piercingPreviewOverlay = TilePiercingPreviewOverlay.Create(tileBackgroundImage.rectTransform);
            if (_piercingPreviewOverlay != null)
            {
                var pointsRight = _tileView == null ||
                                  BattlePiercingPreviewResolver.ResolvePointsRight(_tileView.OwnerId, _tileView.Coord.Row);
                _piercingPreviewOverlay.Refresh(
                    tileBackgroundImage.rectTransform,
                    showPiercingPreview,
                    pointsRight,
                    Time.unscaledTime);
            }

            var targetColor = highlight switch
            {
                BattleHighlightState.Selected => _tileBackgroundSelectedTint,
                BattleHighlightState.DragHoverTarget => _tileBackgroundDragHoverTint,
                BattleHighlightState.PiercingSecondaryTarget => new Color(1f, 0.90f, 0.72f, 1f),
                _ => _tileBackgroundNormalColor,
            };
            if (tileBackgroundImage.color != targetColor)
            {
                tileBackgroundImage.color = targetColor;
            }
        }

        private static Sprite GetHeartIconSprite()
        {
            if (s_heartIconSprite == null)
            {
                s_heartIconSprite = CreateIconSprite(
                    "TileHeartIcon",
                    new[]
                    {
                        ".XX...XX.",
                        "XXXX.XXXX",
                        "XXXXXXXXX",
                        "XXXXXXXXX",
                        ".XXXXXXX.",
                        "..XXXXX..",
                        "...XXX...",
                        "....X....",
                    },
                    new Color(0.95f, 0.24f, 0.3f));
            }

            return s_heartIconSprite;
        }

        private static Sprite GetSwordIconSprite()
        {
            if (s_swordIconSprite == null)
            {
                s_swordIconSprite = CreateIconSprite(
                    "TileSwordIcon",
                    new[]
                    {
                        ".............XXX",
                        "............XXXs",
                        "...........XXXss",
                        "..........XXXss.",
                        ".........XXXss..",
                        "........XXXss...",
                        ".......XXXss....",
                        "..XX..XXXss.....",
                        "..XXsXXXss......",
                        "...XXXXss.......",
                        "....XXXs........",
                        "...XXsXXs.......",
                        "..XXs..XXs......",
                        "XXXs....ss......",
                        "XXs.............",
                        "ss..............",
                    },
                    Color.white);
            }

            return s_swordIconSprite;
        }

        private static Sprite GetBowIconSprite()
        {
            if (s_bowIconSprite == null)
            {
                s_bowIconSprite = CreateIconSprite(
                    "TileBowIcon",
                    new[]
                    {
                        "...XXX..........",
                        "...XXsXX........",
                        "...X..XXX.......",
                        "...X...sXX......",
                        "...X....XXs.....",
                        "...X.....XX..X..",
                        "XX.X.....XX..XX.",
                        ".XXXXXXXXXXXXXXX",
                        ".XXXXXXXXXXXXXXX",
                        "XX.X.....XX..XX.",
                        "...X.....XX..X..",
                        "...X....XXs.....",
                        "...X...sXX......",
                        "...X..XXX.......",
                        "...XXsXX........",
                        "...XXX..........",
                    },
                    Color.white);
            }

            return s_bowIconSprite;
        }

        private static Sprite GetMagicStaffIconSprite()
        {
            if (s_magicStaffIconSprite == null)
            {
                s_magicStaffIconSprite = CreateIconSprite(
                    "TileMagicStaffIcon",
                    new[]
                    {
                        "..........XXXX..",
                        ".........XXXXXX.",
                        ".........XXXXss.",
                        ".......X.XXXsss.",
                        ".......Xs.ssss.X",
                        ".......XXs....XX",
                        "........XXXXXXXs",
                        ".......XXsXXsss.",
                        "......XXs.......",
                        ".....XXs........",
                        "....XXs.........",
                        "...XXs..........",
                        "..XXs...........",
                        ".XXs............",
                        "XXs.............",
                        "Xs..............",
                    },
                    Color.white);
            }

            return s_magicStaffIconSprite;
        }

        public static Sprite GetBattleStatHeartSprite() => GetHeartIconSprite();
        public static Sprite GetBattleStatAttackIconSprite(AttackType attackType, DamageType damageType) => GetAttackIconSprite(attackType, damageType);
        public static Color GetBattleStatAttackIconColor(DamageType damageType) => GetAttackIconColor(damageType);

        private static Sprite GetAttackIconSprite(AttackType attackType, DamageType damageType)
        {
            if (attackType == AttackType.Ranged && damageType == DamageType.Magic)
            {
                return GetMagicStaffIconSprite();
            }

            return attackType == AttackType.Melee
                ? GetSwordIconSprite()
                : GetBowIconSprite();
        }

        private static Color GetAttackIconColor(DamageType damageType)
        {
            if (damageType == DamageType.Magic)
            {
                return MagicAttackIconColor;
            }

            if (damageType == DamageType.Physical)
            {
                return PhysicalAttackIconColor;
            }

            return damageType == DamageType.Fixed ? FixedAttackIconColor : NeutralAttackIconColor;
        }

        private static Sprite GetFallbackOccupantSprite(OccupantState occupant)
        {
            if (occupant == null)
            {
                return null;
            }

            if (occupant.Kind == OccupantKind.Master)
            {
                if (s_masterIconSprite == null)
                {
                    s_masterIconSprite = CreateIconSprite(
                        "TileMasterIcon",
                        new[]
                        {
                            "..X.X.X..",
                            "..XXXXX..",
                            ".XXXXXXX.",
                            ".XX.X.XX.",
                            ".XXXXXXX.",
                            "..XXXXX..",
                            "..X...X..",
                            ".XXXXXXX.",
                            ".XXXXXXX.",
                        },
                        new Color(0.92f, 0.82f, 0.28f));
                }

                return s_masterIconSprite;
            }

            if (s_fallbackOccupantSprite == null)
            {
                s_fallbackOccupantSprite = CreateIconSprite(
                    "TileFallbackOccupantIcon",
                    new[]
                    {
                        "...XXX...",
                        "..XXXXX..",
                        "..XXXXX..",
                        "...XXX...",
                        "..X.X.X..",
                        ".XX.X.XX.",
                        ".XX...XX.",
                        ".XXXXXXX.",
                        "..XXXXX..",
                    },
                    new Color(0.72f, 0.76f, 0.9f));
            }

            return s_fallbackOccupantSprite;
        }

        private static Sprite CreateIconSprite(string name, IReadOnlyList<string> rows, Color color)
        {
            var height = rows.Count;
            var width = rows[0].Length;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            var clear = new Color(0f, 0f, 0f, 0f);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var row = rows[y];
                    var pixelColor = row[x] switch
                    {
                        'X' => color,
                        's' => new Color(color.r * .62f, color.g * .62f, color.b * .62f, color.a),
                        _ => clear,
                    };
                    texture.SetPixel(x, height - y - 1, pixelColor);
                }
            }

            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 16f);
            sprite.name = name;
            return sprite;
        }

        private sealed class PreviewTooltipPanel
        {
            public PreviewTooltipPanel(
                RectTransform root,
                Image background,
                Outline outline,
                TMP_Text title,
                TMP_Text description)
            {
                Root = root;
                Background = background;
                Outline = outline;
                Title = title;
                Description = description;
            }

            public RectTransform Root { get; }
            public Image Background { get; }
            public Outline Outline { get; }
            public TMP_Text Title { get; }
            public TMP_Text Description { get; }
        }

        private sealed class SpriteAnimationSequence
        {
            public SpriteAnimationSequence(IReadOnlyList<Sprite> frames, float framesPerSecond, bool isLooping)
            {
                Frames = frames;
                FramesPerSecond = framesPerSecond;
                IsLooping = isLooping;
            }

            public IReadOnlyList<Sprite> Frames { get; }
            public float FramesPerSecond { get; }
            public bool IsLooping { get; }
        }
    }
}
