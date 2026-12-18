using System;
using System.Collections.Generic;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Settings;
using UnityEngine;

namespace Project333.Runtime.Presentation.PackOpening
{
    public sealed class CardPackVisualSpec
    {
        private readonly string _displayNameKey;
        private readonly string _shortLabelKey;
        private readonly string _altarSubtitleKey;
        private readonly string _defaultDisplayName;
        private readonly string _defaultShortLabel;
        private readonly string _defaultAltarSubtitle;

        public string PackId { get; }
        public string DisplayName => string.IsNullOrEmpty(_displayNameKey)
            ? _defaultDisplayName
            : After333Localization.T(_displayNameKey, _defaultDisplayName);
        public string ShortLabel => string.IsNullOrEmpty(_shortLabelKey)
            ? _defaultShortLabel
            : After333Localization.T(_shortLabelKey, _defaultShortLabel);
        public string AltarSubtitle => string.IsNullOrEmpty(_altarSubtitleKey)
            ? _defaultAltarSubtitle
            : After333Localization.T(_altarSubtitleKey, _defaultAltarSubtitle);
        public string ResourcePath { get; }
        public Color AccentColor { get; }
        public Color LightLeakColor { get; }
        public Color ShelfBadgeColor { get; }
        public CardRarity? FixedRarity { get; }

        public CardPackVisualSpec(
            string packId,
            string displayName,
            string shortLabel,
            string altarSubtitle,
            string resourcePath,
            Color accentColor,
            Color lightLeakColor,
            Color shelfBadgeColor,
            CardRarity? fixedRarity,
            string displayNameKey = null,
            string shortLabelKey = null,
            string altarSubtitleKey = null)
        {
            PackId = packId;
            _defaultDisplayName = displayName;
            _defaultShortLabel = shortLabel;
            _defaultAltarSubtitle = altarSubtitle;
            _displayNameKey = displayNameKey ?? string.Empty;
            _shortLabelKey = shortLabelKey ?? string.Empty;
            _altarSubtitleKey = altarSubtitleKey ?? string.Empty;
            ResourcePath = resourcePath;
            AccentColor = accentColor;
            LightLeakColor = lightLeakColor;
            ShelfBadgeColor = shelfBadgeColor;
            FixedRarity = fixedRarity;
        }
    }

    public readonly struct CardPackSpriteSet
    {
        public Sprite Closed { get; }
        public Sprite CroppedClosed { get; }
        public Sprite Open { get; }
        public Sprite TornTop { get; }
        public bool HasClosed => Closed != null;

        public CardPackSpriteSet(Sprite closed, Sprite croppedClosed, Sprite open, Sprite tornTop)
        {
            Closed = closed;
            CroppedClosed = croppedClosed ?? closed;
            Open = open;
            TornTop = tornTop;
        }
    }

    /// <summary>
    /// Navigation state passed when entering CardPackOpening_VSlice from Start, Shop, or Draft.
    /// </summary>
    public static class CardPackOpeningNavigation
    {
        public const string SceneName = "CardPackOpening_VSlice";
        public static string ReturnSceneName { get; private set; } = "GameStart_VSlice";
        public static string PreferredPackId { get; private set; } = string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            ReturnSceneName = "GameStart_VSlice";
            PreferredPackId = string.Empty;
        }

        public static void PrepareEntry(string returnSceneName, string preferredPackId = null)
        {
            ReturnSceneName = string.IsNullOrWhiteSpace(returnSceneName) ? "GameStart_VSlice" : returnSceneName.Trim();
            PreferredPackId = string.IsNullOrWhiteSpace(preferredPackId) ? string.Empty : preferredPackId.Trim();
        }

        public static string ConsumePreferredPackId()
        {
            var id = PreferredPackId;
            PreferredPackId = string.Empty;
            return id;
        }
    }

    /// <summary>
    /// Canonical metadata, colors, sprites, and sound effects for all 6 After333 card pack kinds (AG-20261213-02).
    /// </summary>
    public static class CardPackVisualCatalog
    {
        public const string GeneralPackId = "general_5";
        public const string CommonPackId = "rarity_common_5";
        public const string UncommonPackId = "rarity_uncommon_5";
        public const string RarePackId = "rarity_rare_5";
        public const string UniquePackId = "rarity_unique_5";
        public const string LegendaryPackId = "rarity_legendary_5";

        private static readonly CardPackVisualSpec[] OrderedSpecs =
        {
            new CardPackVisualSpec(
                GeneralPackId,
                "일반 카드팩",
                "일반 팩",
                "무작위 카드 5장 (전 등급 등장)",
                "Project333/UI/Shop/CardPackStates",
                new Color(0.36f, 0.62f, 1f, 1f),
                new Color(0.86f, 0.94f, 1f, 1f),
                new Color(0.18f, 0.34f, 0.62f, 0.96f),
                null,
                "pack.spec_general_name",
                "pack.spec_general_short",
                "pack.spec_general_sub"),
            new CardPackVisualSpec(
                CommonPackId,
                "승수 달성 보너스 팩 (커먼)",
                "커먼 팩",
                "승수 달성 보너스 팩 (커먼 5장 확정)",
                "Project333/UI/Shop/CardPack_rarity_common_5",
                new Color(0.86f, 0.90f, 0.96f, 1f),
                new Color(1.00f, 0.97f, 0.88f, 1f),
                new Color(0.46f, 0.51f, 0.60f, 0.96f),
                CardRarity.Common,
                "pack.spec_common_name",
                "pack.spec_common_short",
                "pack.spec_common_sub"),
            new CardPackVisualSpec(
                UncommonPackId,
                "승수 달성 보너스 팩 (언커먼)",
                "언커먼 팩",
                "승수 달성 보너스 팩 (언커먼 5장 확정)",
                "Project333/UI/Shop/CardPack_rarity_uncommon_5",
                new Color(0.28f, 0.84f, 0.46f, 1f),
                new Color(0.66f, 1f, 0.76f, 1f),
                new Color(0.14f, 0.46f, 0.26f, 0.96f),
                CardRarity.Uncommon,
                "pack.spec_uncommon_name",
                "pack.spec_uncommon_short",
                "pack.spec_uncommon_sub"),
            new CardPackVisualSpec(
                RarePackId,
                "레어 카드팩",
                "레어 팩",
                "레어 카드 5장 확정",
                "Project333/UI/Shop/CardPack_rarity_rare_5",
                new Color(0.24f, 0.62f, 1f, 1f),
                new Color(0.56f, 0.86f, 1f, 1f),
                new Color(0.12f, 0.36f, 0.78f, 0.96f),
                CardRarity.Rare,
                "pack.spec_rare_name",
                "pack.spec_rare_short",
                "pack.spec_rare_sub"),
            new CardPackVisualSpec(
                UniquePackId,
                "유니크 카드팩",
                "유니크 팩",
                "유니크 카드 5장 확정",
                "Project333/UI/Shop/CardPack_rarity_unique_5",
                new Color(1f, 0.24f, 0.26f, 1f),
                new Color(1f, 0.56f, 0.52f, 1f),
                new Color(0.68f, 0.12f, 0.16f, 0.96f),
                CardRarity.Unique,
                "pack.spec_unique_name",
                "pack.spec_unique_short",
                "pack.spec_unique_sub"),
            new CardPackVisualSpec(
                LegendaryPackId,
                "전설 카드팩",
                "전설 팩",
                "전설 카드 5장 확정",
                "Project333/UI/Shop/CardPack_rarity_legendary_5",
                new Color(1f, 0.82f, 0.22f, 1f),
                new Color(1f, 0.95f, 0.56f, 1f),
                new Color(0.72f, 0.50f, 0.08f, 0.96f),
                CardRarity.Legendary,
                "pack.spec_legendary_name",
                "pack.spec_legendary_short",
                "pack.spec_legendary_sub"),
        };

        private static readonly Dictionary<string, CardPackVisualSpec> SpecById = BuildLookup();
        private static readonly Dictionary<string, CardPackSpriteSet> SpriteCache =
            new Dictionary<string, CardPackSpriteSet>(StringComparer.OrdinalIgnoreCase);

        public static IReadOnlyList<CardPackVisualSpec> AllSpecs => OrderedSpecs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearCache() => SpriteCache.Clear();

        private static Dictionary<string, CardPackVisualSpec> BuildLookup()
        {
            var dict = new Dictionary<string, CardPackVisualSpec>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < OrderedSpecs.Length; i++)
                dict[OrderedSpecs[i].PackId] = OrderedSpecs[i];
            return dict;
        }

        public static CardPackVisualSpec Resolve(string packId)
        {
            if (!string.IsNullOrWhiteSpace(packId) && SpecById.TryGetValue(packId.Trim(), out var spec))
                return spec;
            return OrderedSpecs[0];
        }

        public static int OrderIndex(string packId)
        {
            if (!string.IsNullOrWhiteSpace(packId))
            {
                for (var i = 0; i < OrderedSpecs.Length; i++)
                    if (string.Equals(OrderedSpecs[i].PackId, packId.Trim(), StringComparison.OrdinalIgnoreCase))
                        return i;
            }
            return int.MaxValue;
        }

        public static CardPackSpriteSet LoadSprites(string packId)
        {
            var spec = Resolve(packId);
            if (SpriteCache.TryGetValue(spec.PackId, out var cached) && cached.HasClosed)
                return cached;

            Sprite closed = null, open = null, tornTop = null;
            var loaded = Resources.LoadAll<Sprite>(spec.ResourcePath);
            if (loaded != null)
            {
                for (var i = 0; i < loaded.Length; i++)
                {
                    var sprite = loaded[i];
                    if (sprite == null) continue;
                    if (sprite.name == "CardPackClosed") closed = sprite;
                    else if (sprite.name == "CardPackOpen") open = sprite;
                    else if (sprite.name == "CardPackTornTop") tornTop = sprite;
                }
            }
            // Fallback to general pack sprites if a dedicated sheet is unavailable in a minimal test environment.
            if (closed == null && !string.Equals(spec.PackId, GeneralPackId, StringComparison.OrdinalIgnoreCase))
                return LoadSprites(GeneralPackId);

            var croppedClosed = CreateCroppedClosedSprite(closed);
            var set = new CardPackSpriteSet(closed, croppedClosed, open ?? closed, tornTop);
            if (set.HasClosed) SpriteCache[spec.PackId] = set;
            return set;
        }

        private static Sprite CreateCroppedClosedSprite(Sprite closed)
        {
            if (closed == null || closed.texture == null) return closed;
            var tight = CardPackTearMeshGraphic.ResolveTightClosedRect(closed);
            if (tight == closed.rect) return closed;
            var sprite = Sprite.Create(closed.texture, tight, new Vector2(0.5f, 0.5f), closed.pixelsPerUnit);
            sprite.name = closed.name + "_Cropped";
            return sprite;
        }

        public static Color RarityColor(CardRarity rarity) => rarity switch
        {
            CardRarity.Uncommon => new Color(0.32f, 0.88f, 0.48f, 1f),
            CardRarity.Rare => new Color(0.18f, 0.57f, 1f, 1f),
            CardRarity.Unique => new Color(1f, 0.14f, 0.16f, 1f),
            CardRarity.Legendary => new Color(1f, 0.78f, 0.06f, 1f),
            _ => new Color(0.76f, 0.80f, 0.86f, 1f),
        };

        public static string RarityKorean(CardRarity rarity) => After333Localization.GetLocalizedRarity(rarity);
    }

    /// <summary>
    /// Reusable sound effect player for CardPackOpening_VSlice. Every sound routes through
    /// After333SoundEffects so Master & Effects volume sliders apply once without overwriting source.volume.
    /// </summary>
    public sealed class CardPackSoundPlayer
    {
        private const string AudioRoot = "Project333/Audio/CardPack/";
        private readonly AudioSource _mainSource;
        private readonly AudioSource _tearSource;
        private readonly AudioClip _selectClip;
        private readonly AudioClip _tearTickClip;
        private readonly AudioClip _burstClip;
        private readonly AudioClip _flipNormalClip;
        private readonly AudioClip _flipRareClip;
        private readonly AudioClip _flipUniqueClip;
        private readonly AudioClip _flipLegendaryClip;
        private readonly AudioClip _surplusGoldClip;

        public CardPackSoundPlayer(GameObject owner)
        {
            if (owner == null) return;
            _mainSource = owner.AddComponent<AudioSource>();
            _mainSource.playOnAwake = false;
            _mainSource.spatialBlend = 0f;
            _mainSource.volume = 0.85f;
            After333SoundEffects.RegisterSource(_mainSource);

            _tearSource = owner.AddComponent<AudioSource>();
            _tearSource.playOnAwake = false;
            _tearSource.spatialBlend = 0f;
            _tearSource.volume = 0.72f;
            After333SoundEffects.RegisterSource(_tearSource);

            _selectClip = Resources.Load<AudioClip>(AudioRoot + "PackSelect");
            _tearTickClip = Resources.Load<AudioClip>(AudioRoot + "PackTearTick");
            _burstClip = Resources.Load<AudioClip>(AudioRoot + "PackBurst");
            _flipNormalClip = Resources.Load<AudioClip>(AudioRoot + "CardFlipNormal");
            _flipRareClip = Resources.Load<AudioClip>(AudioRoot + "CardFlipRare");
            _flipUniqueClip = Resources.Load<AudioClip>(AudioRoot + "CardFlipUnique");
            _flipLegendaryClip = Resources.Load<AudioClip>(AudioRoot + "CardFlipLegendary");
            _surplusGoldClip = Resources.Load<AudioClip>(AudioRoot + "SurplusGoldConvert");
        }

        public void PlaySelect() => Play(_mainSource, _selectClip, 0.82f);

        public void PlayTearTick(float progress)
        {
            if (_tearSource == null || _tearTickClip == null) return;
            _tearSource.pitch = 0.88f + 0.48f * Mathf.Clamp01(progress);
            After333SoundEffects.PlayOneShot(_tearSource, _tearTickClip, 0.78f);
        }

        public void PlayBurst() => Play(_mainSource, _burstClip, 0.92f);

        public void PlayFlip(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Legendary:
                    Play(_mainSource, _flipLegendaryClip, 0.96f);
                    break;
                case CardRarity.Unique:
                    Play(_mainSource, _flipUniqueClip, 0.90f);
                    break;
                case CardRarity.Rare:
                    Play(_mainSource, _flipRareClip, 0.84f);
                    break;
                default:
                    Play(_mainSource, _flipNormalClip, 0.76f);
                    break;
            }
        }

        public void PlaySurplusGold() => Play(_mainSource, _surplusGoldClip, 0.82f);

        private static void Play(AudioSource source, AudioClip clip, float scale)
        {
            if (source == null || clip == null) return;
            source.pitch = 1f;
            After333SoundEffects.PlayOneShot(source, clip, scale);
        }
    }

    /// <summary>
    /// Shared anti-aliased 9-Slice rounded UI sprites for CardPackOpening_VSlice so every panel,
    /// shelf cell, badge, drop highlight, and button has crisp rounded corners with zero sharp boxes.
    /// </summary>
    public static class CardPackRoundedUiSprites
    {
        private static Sprite _roundedRect;
        private static Sprite _roundedBorder;
        private static Sprite _roundedPill;
        private static Sprite _roundedPillBorder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _roundedRect = null;
            _roundedBorder = null;
            _roundedPill = null;
            _roundedPillBorder = null;
        }

        public static Sprite RoundedRect => _roundedRect != null ? _roundedRect : (_roundedRect = BuildRounded(64, 14f, 0f, 18f, "PackUiRoundedRect"));
        public static Sprite RoundedBorder => _roundedBorder != null ? _roundedBorder : (_roundedBorder = BuildRounded(64, 14f, 3.0f, 18f, "PackUiRoundedBorder"));
        public static Sprite RoundedPill => _roundedPill != null ? _roundedPill : (_roundedPill = BuildRounded(64, 26f, 0f, 28f, "PackUiRoundedPill"));
        public static Sprite RoundedPillBorder => _roundedPillBorder != null ? _roundedPillBorder : (_roundedPillBorder = BuildRounded(64, 26f, 0.1f, 28f, "PackUiRoundedPillBorder"));

        public static void ApplyRoundedFill(UnityEngine.UI.Image image, Color fill, bool pill = false)
        {
            if (image == null) return;
            image.sprite = pill ? RoundedPill : RoundedRect;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.preserveAspect = false;
            image.color = fill;
        }

        public static UnityEngine.UI.Image EnsureRoundedBorder(RectTransform parent, string name, Color borderColor, bool pill = false)
        {
            var existing = parent.Find(name);
            RectTransform rt;
            UnityEngine.UI.Image img;
            if (existing != null)
            {
                rt = existing as RectTransform;
                img = existing.GetComponent<UnityEngine.UI.Image>() ?? existing.gameObject.AddComponent<UnityEngine.UI.Image>();
            }
            else
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                rt = go.GetComponent<RectTransform>();
                rt.SetParent(parent, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                img = go.GetComponent<UnityEngine.UI.Image>();
            }
            img.sprite = pill ? RoundedPillBorder : RoundedBorder;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = borderColor;
            img.raycastTarget = false;
            return img;
        }

        public static void StyleWarmRoundedButton(UnityEngine.UI.Button button, int fontSize = 26)
        {
            if (button == null) return;
            var img = button.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                ApplyRoundedFill(img, new Color(0.24f, 0.17f, 0.12f, 0.96f), pill: false);
                img.raycastTarget = true;
                // Remove legacy sharp Outline if present; replace with clean 9-slice rounded border.
                var legacyOutline = img.GetComponent<UnityEngine.UI.Outline>();
                if (legacyOutline != null) legacyOutline.enabled = false;
                EnsureRoundedBorder(img.rectTransform, "RoundedButtonBorder", new Color(0.86f, 0.72f, 0.46f, 0.72f));
            }
            button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.12f, 1.04f, 1f);
            colors.pressedColor = new Color(0.84f, 0.78f, 0.70f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.65f, 0.60f, 0.56f, 0.55f);
            button.colors = colors;
            foreach (var txt in button.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                NoticeTheme.Text(txt, fontSize);
                txt.color = new Color(0.98f, 0.94f, 0.86f, 1f);
            }
        }

        private static Sprite BuildRounded(int dim, float radius, float strokeThickness, float border, string name)
        {
            var tex = new Texture2D(dim, dim, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[dim * dim];
            var half = (dim - 1) * 0.5f;
            var innerHalf = half - 1.0f;
            var r = Mathf.Min(radius, innerHalf - 1f);
            for (var y = 0; y < dim; y++)
            {
                var py = Mathf.Abs(y - half) - (innerHalf - r);
                for (var x = 0; x < dim; x++)
                {
                    var px = Mathf.Abs(x - half) - (innerHalf - r);
                    var outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                    var inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                    var sd = outDist + inDist - r; // <= 0 inside, > 0 outside
                    float alpha;
                    if (strokeThickness <= 0.01f)
                    {
                        alpha = Mathf.Clamp01(0.5f - sd);
                    }
                    else
                    {
                        var outerMask = Mathf.Clamp01(0.5f - sd);
                        var innerMask = Mathf.Clamp01(sd + strokeThickness + 0.5f);
                        alpha = outerMask * innerMask;
                    }
                    pixels[y * dim + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, dim, dim),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            sprite.name = name;
            return sprite;
        }
    }
}
