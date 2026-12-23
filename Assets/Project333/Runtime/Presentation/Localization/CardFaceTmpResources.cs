using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace Project333.Runtime.Presentation.Localization
{
    /// <summary>
    /// Lazily constructs in-memory TextMeshPro SDF font and inline resource-icon sprite assets
    /// for runtime localized card faces without mutating any serialized project assets on disk.
    /// </summary>
    public static class CardFaceTmpResources
    {
        private const string ResourceIconAtlasPath = "Project333/Localization/CardResourceIconsAtlas";
        private static readonly string[] ResourceIconNames = { "gold", "mana", "qi", "power", "pdef", "mdef" };
        private static readonly Regex TagPattern = new Regex("<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex IconTokenPattern = new Regex(@"\{(gold|mana|qi|power|pdef|mdef)\}", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static TMP_FontAsset _cardFontAsset;
        private static TMP_SpriteAsset _resourceIconSpriteAsset;

        public static TMP_FontAsset CardFontAsset
        {
            get
            {
                if (_cardFontAsset != null)
                {
                    return _cardFontAsset;
                }

                var sourceFont = NoticeTheme.Font;
                if (sourceFont != null)
                {
                    _cardFontAsset = TMP_FontAsset.CreateFontAsset(
                        sourceFont,
                        samplingPointSize: 48,
                        atlasPadding: 5,
                        renderMode: GlyphRenderMode.SDFAA,
                        atlasWidth: 1024,
                        atlasHeight: 1024,
                        atlasPopulationMode: AtlasPopulationMode.Dynamic,
                        enableMultiAtlasSupport: true);
                }

                if (_cardFontAsset == null)
                {
                    _cardFontAsset = TMP_Settings.defaultFontAsset;
                    return _cardFontAsset;
                }

                _cardFontAsset.name = "After333CardFaceRuntimeSDF";
                _cardFontAsset.hideFlags = HideFlags.HideAndDontSave;
                _cardFontAsset.boldStyle = 1.25f;
                _cardFontAsset.boldSpacing = 6f;
                // Ensure a consistent capLine (62% of pointSize) so TextAlignmentOptions.Capline centers
                // both Korean and English single-line titles identically regardless of descenders like 'q', 'g', 'p', 'y'.
                // Also guarantee visible, centered strikethrough metrics for Silenced / spent-Revive card previews.
                var faceInfo = _cardFontAsset.faceInfo;
                if (faceInfo.pointSize > 0)
                {
                    faceInfo.capLine = Mathf.Round(faceInfo.pointSize * 0.62f);
                    faceInfo.strikethroughOffset = Mathf.Round(faceInfo.capLine * 0.50f);
                    faceInfo.strikethroughThickness = Mathf.Max(
                        faceInfo.strikethroughThickness,
                        Mathf.Round(faceInfo.pointSize * 0.11f));
                    _cardFontAsset.faceInfo = faceInfo;
                }
                if (_cardFontAsset.material != null)
                {
                    _cardFontAsset.material.hideFlags = HideFlags.HideAndDontSave;
                }

                if (_cardFontAsset.atlasTextures != null)
                {
                    for (var i = 0; i < _cardFontAsset.atlasTextures.Length; i++)
                    {
                        if (_cardFontAsset.atlasTextures[i] != null)
                        {
                            _cardFontAsset.atlasTextures[i].hideFlags = HideFlags.HideAndDontSave;
                        }
                    }
                }

                return _cardFontAsset;
            }
        }

        public static TMP_SpriteAsset ResourceIconSpriteAsset
        {
            get
            {
                if (_resourceIconSpriteAsset != null)
                {
                    return _resourceIconSpriteAsset;
                }

                var atlas = Resources.Load<Texture2D>(ResourceIconAtlasPath);
                if (atlas == null)
                {
                    return null;
                }

                var asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                asset.name = "After333CardResourceIconsRuntime";
                asset.hideFlags = HideFlags.HideAndDontSave;
                // Mark as TMP v1.1.0 via serialized field so UpdateLookupTables uses the modern tables
                // directly without triggering UpgradeSpriteAsset() (which calls AssetDatabase.SaveAssets in Editor).
                JsonUtility.FromJsonOverwrite("{\"m_Version\":\"1.1.0\"}", asset);
                asset.spriteSheet = atlas;

                var shader = Shader.Find("TextMeshPro/Sprite");
                if (shader == null)
                {
                    shader = Shader.Find("UI/Default");
                }

                if (shader != null)
                {
                    var mat = new Material(shader)
                    {
                        name = "After333CardResourceIconsMaterial",
                        mainTexture = atlas,
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    asset.material = mat;
                }

                const int cellSize = 128;
                asset.spriteGlyphTable.Clear();
                asset.spriteCharacterTable.Clear();

                for (var i = 0; i < ResourceIconNames.Length; i++)
                {
                    var glyph = new TMP_SpriteGlyph
                    {
                        index = (uint)i,
                        metrics = new GlyphMetrics(cellSize, cellSize, 0f, 104f, 132f),
                        glyphRect = new GlyphRect(i * cellSize, 0, cellSize, cellSize),
                        scale = 1.15f,
                        atlasIndex = 0,
                    };
                    asset.spriteGlyphTable.Add(glyph);

                    var character = new TMP_SpriteCharacter(0xFFFE, glyph)
                    {
                        name = ResourceIconNames[i],
                        scale = 1.0f,
                    };
                    asset.spriteCharacterTable.Add(character);
                }

                asset.UpdateLookupTables();

                _resourceIconSpriteAsset = asset;
                return _resourceIconSpriteAsset;
            }
        }

        public static string FormatRichText(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            return IconTokenPattern.Replace(raw, match =>
                $"<sprite name=\"{match.Groups[1].Value.ToLowerInvariant()}\">");
        }

        public static int MeasureVisibleLength(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return 0;
            }

            var withIconsCounted = IconTokenPattern.Replace(raw, "XX");
            var withoutTags = TagPattern.Replace(withIconsCounted, string.Empty);
            return withoutTags.Replace("\n", string.Empty).Replace("\r", string.Empty).Trim().Length;
        }
    }
}
