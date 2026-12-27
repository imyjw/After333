using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    public enum GroundShadowShape
    {
        None = 0,
        Oval = 1,
        BuildingBase = 2,
    }

    public readonly struct GroundShadowSpec
    {
        public GroundShadowSpec(
            GroundShadowShape shape,
            float widthRatio,
            float heightRatio,
            float centerXNormalized,
            float groundYNormalized,
            float peakAlpha,
            bool isFlyingStyle)
        {
            Shape = shape;
            WidthRatio = widthRatio;
            HeightRatio = heightRatio;
            CenterXNormalized = centerXNormalized;
            GroundYNormalized = groundYNormalized;
            PeakAlpha = peakAlpha;
            IsFlyingStyle = isFlyingStyle;
        }

        public GroundShadowShape Shape { get; }
        public float WidthRatio { get; }
        public float HeightRatio { get; }
        public float CenterXNormalized { get; }
        public float GroundYNormalized { get; }
        public float PeakAlpha { get; }
        public bool IsFlyingStyle { get; }
    }

    /// <summary>
    /// Battle Scene #17: Lightweight pixel-art contact shadow rendered beneath each board occupant.
    /// Lives as a child of OccupantVisual with its own sub-Canvas (sortingOrder = 235: strictly above
    /// tile backgrounds/highlights and strictly below tile flames/inspect cues [240..243], occupant body [250],
    /// status VFX [250], persistent marks [360], and stat bars [1150]). Follows visual travel automatically
    /// with zero per-frame pixel scanning, zero idle Canvas writes, and zero allocations.
    /// </summary>
    public sealed class OccupantGroundShadow : MonoBehaviour
    {
        public const string ShadowObjectName = "OccupantGroundShadow";
        public const int GroundShadowSortingOrder = 235;
        private const float StandardGroundY = 16f / 512f;
        private const float BuildingGroundY = 0.012f;
        private const float GroundedUnitPeakAlpha = 0.56f;
        private const float GroundedBuildingPeakAlpha = 0.58f;
        private const float FlyingPeakAlpha = 0.34f;
        private const float MaxTileWidthFillRatio = 0.90f;

        // Dark navy-black shadow tint (#070B14): blends subtly with cool stone battle tiles without harsh pure-black puddles.
        private static readonly Color ShadowTintRgb = new Color(0.027f, 0.043f, 0.078f, 1f);

        // Global presentation toggle for clean before/after comparison tests (always true in gameplay).
        public static bool Enabled { get; set; } = true;

        private static Sprite s_ovalShadowSprite;
        private static Sprite s_buildingShadowSprite;

        private RectTransform _shadowRect;
        private Canvas _shadowCanvas;
        private Image _shadowImage;

        private bool _cacheValid;
        private bool _cachedVisible;
        private string _cachedRuntimeId;
        private string _cachedCardId;
        private OccupantKind _cachedKind;
        private bool _cachedHasActiveFlying;
        private bool _cachedIsHiding;
        private bool _cachedIsDemonKingPending;
        private bool _cachedIsDeathPresentation;
        private float _cachedEffectiveAlpha;
        private Vector2 _cachedVisualSize;
        private float _cachedTileWidth;
        private int _cachedSortingLayerId;
        private GroundShadowShape _cachedShape;

        public bool IsShadowVisible =>
            _shadowImage != null &&
            _shadowImage.enabled &&
            _shadowRect != null &&
            _shadowRect.gameObject.activeInHierarchy;

        public RectTransform ShadowRect => _shadowRect;
        public Image ShadowImage => _shadowImage;
        public Canvas ShadowCanvas => _shadowCanvas;
        public GroundShadowShape CurrentShape => _cachedShape;
        public float CurrentAlpha => _shadowImage == null ? 0f : _shadowImage.color.a;
        public int VisualWriteCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCaches()
        {
            s_ovalShadowSprite = null;
            s_buildingShadowSprite = null;
            Enabled = true;
        }

        public static Sprite GetShadowSprite(GroundShadowShape shape)
        {
            if (shape == GroundShadowShape.BuildingBase)
            {
                if (s_buildingShadowSprite == null)
                {
                    s_buildingShadowSprite = CreatePixelShadowSprite(
                        "OccupantGroundShadowBase",
                        width: 36,
                        height: 12,
                        exponent: 3.1f);
                }

                return s_buildingShadowSprite;
            }

            if (shape == GroundShadowShape.Oval)
            {
                if (s_ovalShadowSprite == null)
                {
                    s_ovalShadowSprite = CreatePixelShadowSprite(
                        "OccupantGroundShadowOval",
                        width: 32,
                        height: 12,
                        exponent: 2.0f);
                }

                return s_ovalShadowSprite;
            }

            return null;
        }

        public static GroundShadowSpec ResolveSpec(
            OccupantState occupant,
            Sprite idleReferenceSprite = null,
            string visualKey = null)
        {
            if (occupant == null)
            {
                return new GroundShadowSpec(GroundShadowShape.None, 0f, 0f, 0.5f, StandardGroundY, 0f, false);
            }

            var hasActiveFlying = occupant.HasActiveFlying;

            // Master always keeps a fixed body-grounded oval regardless of equipped weapon size (Lightsaber, HolySword, DemonicSword, Necronomicon).
            if (occupant.Kind == OccupantKind.Master ||
                string.Equals(occupant.CardId, "master", StringComparison.OrdinalIgnoreCase))
            {
                return ApplyDynamicFlyingState(
                    new GroundShadowSpec(
                        GroundShadowShape.Oval,
                        widthRatio: 0.36f,
                        heightRatio: 0.086f,
                        centerXNormalized: 0.50f,
                        groundYNormalized: StandardGroundY,
                        peakAlpha: GroundedUnitPeakAlpha,
                        isFlyingStyle: false),
                    nativelyFlying: false,
                    hasActiveFlying: hasActiveFlying);
            }

            var cardId = occupant.CardId ?? string.Empty;
            if (TryResolveCardOverride(cardId, occupant.Kind, out var baseSpec, out var nativelyFlying))
            {
                if (baseSpec.Shape == GroundShadowShape.None)
                {
                    return baseSpec;
                }

                return ApplyDynamicFlyingState(baseSpec, nativelyFlying, hasActiveFlying);
            }

            // Automatic fallback for all other / future cards using baked BodyBounds metadata (zero pixel reads).
            var hasBakedBounds = ActionDebuffStatusVfx.TryGetBakedBodyBounds(
                idleReferenceSprite,
                string.IsNullOrEmpty(visualKey) ? cardId : visualKey,
                out var bounds) &&
                bounds.width > 0.01f &&
                bounds.height > 0.01f;

            var isBuilding = occupant.Kind == OccupantKind.Building;
            if (isBuilding)
            {
                var bw = hasBakedBounds ? Mathf.Clamp(bounds.width * 0.88f, 0.42f, 0.72f) : 0.54f;
                var bh = Mathf.Clamp(bw * 0.22f, 0.095f, 0.145f);
                var bcx = hasBakedBounds ? Mathf.Clamp(bounds.center.x, 0.44f, 0.56f) : 0.50f;
                var by = hasBakedBounds ? Mathf.Clamp(bounds.yMin, 0.008f, 0.045f) : BuildingGroundY;
                var spec = new GroundShadowSpec(
                    hasActiveFlying ? GroundShadowShape.Oval : GroundShadowShape.BuildingBase,
                    bw, bh, bcx, by,
                    hasActiveFlying ? FlyingPeakAlpha : GroundedBuildingPeakAlpha,
                    hasActiveFlying);
                return ApplyDynamicFlyingState(spec, nativelyFlying: occupant.HasFlying, hasActiveFlying: hasActiveFlying);
            }

            var uw = hasBakedBounds ? Mathf.Clamp(bounds.width * 0.80f, 0.27f, 0.56f) : 0.36f;
            var uh = Mathf.Clamp(uw * 0.235f, 0.068f, 0.125f);
            var ucx = hasBakedBounds ? Mathf.Clamp(bounds.center.x, 0.44f, 0.56f) : 0.50f;
            var uy = hasBakedBounds ? Mathf.Clamp(bounds.yMin, 0.010f, 0.060f) : StandardGroundY;
            return ApplyDynamicFlyingState(
                new GroundShadowSpec(
                    GroundShadowShape.Oval,
                    uw, uh, ucx, uy,
                    occupant.HasFlying ? FlyingPeakAlpha : GroundedUnitPeakAlpha,
                    occupant.HasFlying),
                nativelyFlying: occupant.HasFlying,
                hasActiveFlying: hasActiveFlying);
        }

        private static GroundShadowSpec ApplyDynamicFlyingState(
            GroundShadowSpec spec,
            bool nativelyFlying,
            bool hasActiveFlying)
        {
            if (spec.Shape == GroundShadowShape.None)
            {
                return spec;
            }

            if (hasActiveFlying && !nativelyFlying)
            {
                // Grounded unit or building granted Flying (e.g., Jetpack): soften opacity and show slight elevation.
                return new GroundShadowSpec(
                    GroundShadowShape.Oval,
                    widthRatio: spec.WidthRatio * 0.88f,
                    heightRatio: spec.HeightRatio * 0.90f,
                    centerXNormalized: spec.CenterXNormalized,
                    groundYNormalized: Mathf.Max(0.018f, spec.GroundYNormalized - 0.010f),
                    peakAlpha: FlyingPeakAlpha,
                    isFlyingStyle: true);
            }

            if (!hasActiveFlying && nativelyFlying)
            {
                // Native flyer suppressed (e.g., Silenced): transition smoothly to grounded shadow opacity.
                return new GroundShadowSpec(
                    spec.Shape,
                    widthRatio: Mathf.Min(0.72f, spec.WidthRatio * 1.05f),
                    heightRatio: spec.HeightRatio * 1.04f,
                    centerXNormalized: spec.CenterXNormalized,
                    groundYNormalized: spec.GroundYNormalized,
                    peakAlpha: GroundedUnitPeakAlpha,
                    isFlyingStyle: false);
            }

            return new GroundShadowSpec(
                spec.Shape,
                spec.WidthRatio,
                spec.HeightRatio,
                spec.CenterXNormalized,
                spec.GroundYNormalized,
                spec.PeakAlpha,
                hasActiveFlying);
        }

        private static bool TryResolveCardOverride(
            string cardId,
            OccupantKind kind,
            out GroundShadowSpec spec,
            out bool nativelyFlying)
        {
            nativelyFlying = false;
            switch (cardId)
            {
                // Special: flat glowing floor rune circle — adding a dark oval underneath looks unnatural.
                case "MagicAmplificationCircle":
                    spec = new GroundShadowSpec(GroundShadowShape.None, 0f, 0f, 0.50f, BuildingGroundY, 0f, false);
                    return true;

                // Small grounded units (tight oval directly under feet)
                case "Goblin":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.29f, 0.072f, 0.50f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "Skeleton":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.28f, 0.070f, 0.50f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "SkeletonArcher":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.31f, 0.074f, 0.51f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "Zombie":
                case "Shaolin_1st_Disciple":
                case "Emei_1st_Disciple":
                case "Huashan_1st_Disciple":
                case "Assassin":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.30f, 0.072f, 0.50f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "GoldMiner":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.30f, 0.072f, 0.48f, 0.010f, GroundedUnitPeakAlpha, false);
                    return true;
                case "GaebangBeggar":
                case "RelicCollector":
                case "A-111":
                case "Hero":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.32f, 0.076f, 0.50f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;

                // Standard grounded humanoid units
                case "OrcWarrior":
                case "OrcBerserker":
                case "OrcChieftain":
                case "OrcShaman":
                case "Shieldbearer":
                case "Vampire":
                case "A-112":
                case "A-113":
                case "ShaolinAbbot":
                case "EmeiAbbot":
                case "HuashanElder":
                case "MasterAssassin":
                case "MurimGrandStrategist":
                case "DemonKing":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.38f, 0.088f, 0.50f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "ManaWeaver":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.34f, 0.080f, 0.50f, 0.010f, GroundedUnitPeakAlpha, false);
                    return true;
                case "ElfLongbowScout":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.33f, 0.078f, 0.52f, 30f / 512f, GroundedUnitPeakAlpha, false);
                    return true;
                case "ElfElder":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.38f, 0.088f, 0.53f, 30f / 512f, GroundedUnitPeakAlpha, false);
                    return true;
                case "GaebangChief":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.38f, 0.088f, 0.50f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "Gwangma":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.38f, 0.088f, 0.49f, 0.028f, GroundedUnitPeakAlpha, false);
                    return true;
                case "Golem":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.42f, 0.096f, 0.50f, 0.010f, GroundedUnitPeakAlpha, false);
                    return true;
                case "A-212":
                    // Exclude outstretched chainsaw arms; anchor to chassis/legs.
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.46f, 0.104f, 0.50f, 0.014f, GroundedUnitPeakAlpha, false);
                    return true;
                case "A-413":
                case "R-320":
                case "Werewolf":
                case "Troll":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.42f, 0.096f, 0.50f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;

                // Large grounded units (feet/chassis span; excludes tail tips & weapons)
                case "Cerberus":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.52f, 0.114f, 0.49f, StandardGroundY, 0.57f, false);
                    return true;
                case "Unicorn":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.46f, 0.104f, 0.50f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "Kraken":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.46f, 0.104f, 0.50f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "Mimic":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.52f, 0.114f, 0.48f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "Salamander":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.54f, 0.112f, 0.47f, StandardGroundY, GroundedUnitPeakAlpha, false);
                    return true;
                case "Sangun":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.56f, 0.120f, 0.48f, StandardGroundY, 0.57f, false);
                    return true;
                case "OrcWarchief":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.56f, 0.120f, 0.51f, StandardGroundY, 0.57f, false);
                    return true;
                case "Orge":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.56f, 0.120f, 0.53f, StandardGroundY, 0.57f, false);
                    return true;
                case "ManaCannon":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.56f, 0.120f, 0.49f, StandardGroundY, 0.58f, false);
                    return true;
                case "ArmoredVehicle":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.58f, 0.122f, 0.49f, StandardGroundY, 0.58f, false);
                    return true;
                case "AntiAircraftGun":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.58f, 0.122f, 0.48f, StandardGroundY, 0.58f, false);
                    return true;
                case "Tank":
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.64f, 0.128f, 0.51f, StandardGroundY, 0.58f, false);
                    return true;

                // Elementals / special shapes
                case "Frost":
                    // Floating ice crystals above the floor line: soft grounded shadow beneath the shards.
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.36f, 0.084f, 0.50f, 0.030f, 0.40f, false);
                    return true;
                case "Ignis":
                    // Narrow luminous flame base: subtle compact shadow so it grounds without fighting the flame glow.
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.28f, 0.068f, 0.50f, 0.014f, 0.36f, false);
                    return true;

                // Native Flying units & flying building (lighter, floor-anchored shadow)
                case "BlueDragon":
                case "RedDragon":
                case "GreenDragon":
                    // Anchored under all four paws & belly (matches approved Codex mockup; excludes raised curled tail).
                    nativelyFlying = true;
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.54f, 0.114f, 0.57f, StandardGroundY, 0.42f, true);
                    return true;
                case "Phoenix":
                    nativelyFlying = true;
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.40f, 0.092f, 0.48f, 0.028f, FlyingPeakAlpha, true);
                    return true;
                case "A-301":
                    nativelyFlying = true;
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.40f, 0.092f, 0.50f, 0.026f, FlyingPeakAlpha, true);
                    return true;
                case "ScoutDrone":
                    nativelyFlying = true;
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.30f, 0.072f, 0.50f, 0.026f, 0.31f, true);
                    return true;
                case "FlyingEye":
                    nativelyFlying = true;
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.30f, 0.072f, 0.50f, 0.028f, FlyingPeakAlpha, true);
                    return true;
                case "FlyingEyes":
                    nativelyFlying = true;
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.36f, 0.084f, 0.50f, 0.028f, FlyingPeakAlpha, true);
                    return true;
                case "StealthBomber":
                    nativelyFlying = true;
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.50f, 0.108f, 0.48f, 0.026f, FlyingPeakAlpha, true);
                    return true;
                case "SkyBattleship":
                    nativelyFlying = true;
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.60f, 0.122f, 0.50f, 0.026f, 0.36f, true);
                    return true;
                case "PowerSatellite":
                    nativelyFlying = true;
                    spec = new GroundShadowSpec(GroundShadowShape.Oval, 0.48f, 0.104f, 0.48f, 0.026f, FlyingPeakAlpha, true);
                    return true;

                // Grounded Buildings (flattened chamfered base tucked tightly beneath foundation)
                case "PowerPlant":
                case "GaebangBranch":
                case "RandomMachine":
                    spec = new GroundShadowSpec(GroundShadowShape.BuildingBase, 0.48f, 0.110f, 0.50f, BuildingGroundY, GroundedBuildingPeakAlpha, false);
                    return true;
                case "NuclearPowerPlant":
                    spec = new GroundShadowSpec(GroundShadowShape.BuildingBase, 0.54f, 0.118f, 0.50f, BuildingGroundY, GroundedBuildingPeakAlpha, false);
                    return true;
                case "Inn":
                    spec = new GroundShadowSpec(GroundShadowShape.BuildingBase, 0.56f, 0.122f, 0.51f, BuildingGroundY, GroundedBuildingPeakAlpha, false);
                    return true;
                case "RobotFactory":
                    spec = new GroundShadowSpec(GroundShadowShape.BuildingBase, 0.60f, 0.126f, 0.50f, BuildingGroundY, GroundedBuildingPeakAlpha, false);
                    return true;
                case "GigaFactory":
                    spec = new GroundShadowSpec(GroundShadowShape.BuildingBase, 0.62f, 0.130f, 0.49f, BuildingGroundY, GroundedBuildingPeakAlpha, false);
                    return true;
                case "MerchantCaravan":
                    spec = new GroundShadowSpec(GroundShadowShape.BuildingBase, 0.66f, 0.134f, 0.50f, BuildingGroundY, GroundedBuildingPeakAlpha, false);
                    return true;
                case "ManaPond":
                    spec = new GroundShadowSpec(GroundShadowShape.BuildingBase, 0.70f, 0.138f, 0.51f, BuildingGroundY, 0.44f, false);
                    return true;

                default:
                    spec = default;
                    return false;
            }
        }

        internal void Refresh(
            OccupantState occupant,
            RectTransform visualRoot,
            Canvas visualCanvas,
            Image visualImage,
            bool isVisualActive,
            bool isDeathPresentation,
            float deathFadeFactor,
            string visualKey,
            float responsiveTileWidth)
        {
            if (!Enabled || !UnityEngine.Application.isPlaying || !isActiveAndEnabled ||
                !isVisualActive || occupant == null ||
                visualRoot == null || !visualRoot.gameObject.activeInHierarchy ||
                visualImage == null || !visualImage.isActiveAndEnabled || visualImage.sprite == null)
            {
                Hide();
                return;
            }

            if (!occupant.IsAlive && !isDeathPresentation && !occupant.IsDemonKingRevivalPending)
            {
                Hide();
                return;
            }

            var bodyAlpha = occupant.IsInClosedDoorTraining && occupant.IsAlive
                ? 1f
                : Mathf.Clamp01(visualImage.color.a);
            var effectiveFade = bodyAlpha * (isDeathPresentation ? Mathf.Clamp01(deathFadeFactor) : 1f);
            if (occupant.IsHiding)
            {
                effectiveFade *= 0.72f;
            }
            else if (occupant.IsDemonKingRevivalPending)
            {
                effectiveFade *= 0.65f;
            }

            if (effectiveFade <= 0.01f)
            {
                Hide();
                return;
            }

            var visualSize = visualRoot.rect.size;
            if (visualSize.x <= 1f || visualSize.y <= 1f)
            {
                visualSize = visualRoot.sizeDelta;
            }

            var sortingLayerId = visualCanvas != null ? visualCanvas.sortingLayerID : 0;
            var hasActiveFlying = occupant.HasActiveFlying;
            var isHiding = occupant.IsHiding;
            var isDemonKingPending = occupant.IsDemonKingRevivalPending;

            if (_cacheValid &&
                _cachedVisible &&
                _shadowRect != null &&
                _shadowRect.parent == visualRoot &&
                string.Equals(_cachedRuntimeId, occupant.RuntimeId, StringComparison.Ordinal) &&
                string.Equals(_cachedCardId, occupant.CardId, StringComparison.Ordinal) &&
                _cachedKind == occupant.Kind &&
                _cachedHasActiveFlying == hasActiveFlying &&
                _cachedIsHiding == isHiding &&
                _cachedIsDemonKingPending == isDemonKingPending &&
                _cachedIsDeathPresentation == isDeathPresentation &&
                Mathf.Abs(_cachedEffectiveAlpha - effectiveFade) < 0.004f &&
                (_cachedVisualSize - visualSize).sqrMagnitude < 0.01f &&
                Mathf.Abs(_cachedTileWidth - responsiveTileWidth) < 0.1f &&
                _cachedSortingLayerId == sortingLayerId)
            {
                return;
            }

            var spec = ResolveSpec(occupant, visualImage.sprite, visualKey);
            if (spec.Shape == GroundShadowShape.None || spec.PeakAlpha <= 0.001f)
            {
                _cachedShape = GroundShadowShape.None;
                Hide();
                return;
            }

            EnsureShadowObjects(visualRoot, sortingLayerId);
            if (_shadowRect == null || _shadowImage == null)
            {
                return;
            }

            var sprite = GetShadowSprite(spec.Shape);
            if (_shadowImage.sprite != sprite)
            {
                _shadowImage.sprite = sprite;
            }

            var targetColor = new Color(
                ShadowTintRgb.r,
                ShadowTintRgb.g,
                ShadowTintRgb.b,
                Mathf.Clamp01(spec.PeakAlpha * effectiveFade));
            if (_shadowImage.color != targetColor)
            {
                _shadowImage.color = targetColor;
            }

            // Compute exact draw square inside visualRoot (preserveAspect = true on 512x512 cell)
            var drawSide = Mathf.Min(visualSize.x, visualSize.y);
            var shadowWidth = drawSide * spec.WidthRatio;
            var shadowHeight = drawSide * spec.HeightRatio;
            if (responsiveTileWidth > 1f)
            {
                var maxAllowedWidth = responsiveTileWidth * MaxTileWidthFillRatio;
                if (shadowWidth > maxAllowedWidth)
                {
                    var shrink = maxAllowedWidth / shadowWidth;
                    shadowWidth = maxAllowedWidth;
                    shadowHeight *= shrink;
                }
            }

            var offsetX = (spec.CenterXNormalized - 0.5f) * drawSide;
            var offsetY = (spec.GroundYNormalized - 0.5f) * drawSide;
            var targetPos = new Vector2(offsetX, offsetY);
            var targetSize = new Vector2(Mathf.Max(4f, shadowWidth), Mathf.Max(2f, shadowHeight));

            if (_shadowRect.anchorMin != new Vector2(0.5f, 0.5f)) _shadowRect.anchorMin = new Vector2(0.5f, 0.5f);
            if (_shadowRect.anchorMax != new Vector2(0.5f, 0.5f)) _shadowRect.anchorMax = new Vector2(0.5f, 0.5f);
            if (_shadowRect.pivot != new Vector2(0.5f, 0.5f)) _shadowRect.pivot = new Vector2(0.5f, 0.5f);
            if ((_shadowRect.anchoredPosition - targetPos).sqrMagnitude > 0.001f) _shadowRect.anchoredPosition = targetPos;
            if ((_shadowRect.sizeDelta - targetSize).sqrMagnitude > 0.001f) _shadowRect.sizeDelta = targetSize;
            if (_shadowRect.localScale != Vector3.one) _shadowRect.localScale = Vector3.one;
            if (_shadowRect.localRotation != Quaternion.identity) _shadowRect.localRotation = Quaternion.identity;

            if (!_shadowRect.gameObject.activeSelf) _shadowRect.gameObject.SetActive(true);
            if (!_shadowImage.enabled) _shadowImage.enabled = true;
            ApplyShadowCanvasSorting(sortingLayerId);

            _cacheValid = true;
            _cachedVisible = true;
            _cachedRuntimeId = occupant.RuntimeId;
            _cachedCardId = occupant.CardId;
            _cachedKind = occupant.Kind;
            _cachedHasActiveFlying = hasActiveFlying;
            _cachedIsHiding = isHiding;
            _cachedIsDemonKingPending = isDemonKingPending;
            _cachedIsDeathPresentation = isDeathPresentation;
            _cachedEffectiveAlpha = effectiveFade;
            _cachedVisualSize = visualSize;
            _cachedTileWidth = responsiveTileWidth;
            _cachedSortingLayerId = sortingLayerId;
            _cachedShape = spec.Shape;
            VisualWriteCount++;
        }

        internal void Hide()
        {
            if (_cacheValid && !_cachedVisible)
            {
                return;
            }

            _cacheValid = true;
            _cachedVisible = false;
            _cachedRuntimeId = null;
            if (_shadowImage != null && _shadowImage.enabled)
            {
                _shadowImage.enabled = false;
            }

            if (_shadowRect != null && _shadowRect.gameObject.activeSelf)
            {
                _shadowRect.gameObject.SetActive(false);
            }
        }

        private void EnsureShadowObjects(RectTransform visualRoot, int sortingLayerId)
        {
            if (_shadowRect == null)
            {
                var stale = visualRoot.Find(ShadowObjectName);
                if (stale != null)
                {
                    if (UnityEngine.Application.isPlaying) Destroy(stale.gameObject);
                    else DestroyImmediate(stale.gameObject);
                }

                var shadowObject = new GameObject(
                    ShadowObjectName,
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(Image));
                shadowObject.hideFlags = HideFlags.DontSave;
                shadowObject.transform.SetParent(visualRoot, false);
                _shadowRect = shadowObject.GetComponent<RectTransform>();
                _shadowCanvas = shadowObject.GetComponent<Canvas>();
                _shadowImage = shadowObject.GetComponent<Image>();
                _shadowImage.raycastTarget = false;
                _shadowImage.preserveAspect = false;
                _shadowImage.enabled = false;
            }
            else if (_shadowRect.parent != visualRoot)
            {
                _shadowRect.SetParent(visualRoot, false);
            }

            if (!_shadowRect.gameObject.activeSelf)
            {
                _shadowRect.gameObject.SetActive(true);
            }

            ApplyShadowCanvasSorting(sortingLayerId);
        }

        private void ApplyShadowCanvasSorting(int sortingLayerId)
        {
            if (_shadowCanvas == null)
            {
                return;
            }

            if (!_shadowCanvas.overrideSorting) _shadowCanvas.overrideSorting = true;
            if (_shadowCanvas.sortingLayerID != sortingLayerId) _shadowCanvas.sortingLayerID = sortingLayerId;
            if (_shadowCanvas.sortingOrder != GroundShadowSortingOrder) _shadowCanvas.sortingOrder = GroundShadowSortingOrder;
        }

        private static Sprite CreatePixelShadowSprite(string name, int width, int height, float exponent)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name + "Texture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var cx = (width - 1) * 0.5f;
            var cy = (height - 1) * 0.5f;
            var rx = width * 0.5f - 0.35f;
            var ry = height * 0.5f - 0.35f;
            var clear = new Color(1f, 1f, 1f, 0f);

            for (var y = 0; y < height; y++)
            {
                var ny = Mathf.Abs((y - cy) / ry);
                for (var x = 0; x < width; x++)
                {
                    var nx = Mathf.Abs((x - cx) / rx);
                    var dist = Mathf.Pow(Mathf.Pow(nx, exponent) + Mathf.Pow(ny, exponent), 1f / exponent);

                    // Crisp 3-step concentric pixel shading (100% / 72% / 42% relative alpha; Image.color sets final opacity).
                    float relAlpha;
                    if (dist <= 0.58f)
                    {
                        relAlpha = 1.00f;
                    }
                    else if (dist <= 0.82f)
                    {
                        relAlpha = 0.72f;
                    }
                    else if (dist <= 1.00f)
                    {
                        relAlpha = 0.42f;
                    }
                    else
                    {
                        relAlpha = 0f;
                    }

                    texture.SetPixel(x, y, relAlpha > 0f ? new Color(1f, 1f, 1f, relAlpha) : clear);
                }
            }

            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 16f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private void OnDisable()
        {
            Hide();
        }

        private void OnDestroy()
        {
            Hide();
            if (_shadowRect != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(_shadowRect.gameObject);
                else DestroyImmediate(_shadowRect.gameObject);
                _shadowRect = null;
                _shadowCanvas = null;
                _shadowImage = null;
            }
        }
    }
}
