using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Defence on the tile (user 2026-12-18, CC-20261218-15; replaces the CC-20261218-06 strip above the bar):
    // inside the stat bar, just left of the heart, a red shield marks physical defence and a blue shield
    // magic defence that currently applies. Icons only; the values stay in the long-press preview.
    // Drained makes defence 0, so the icons hide then. Runtime-only, never saved into the scene.
    public sealed partial class TileTextView
    {
        public const string PhysicalDefenseIconName = "PhysicalDefenseIcon";
        public const string MagicDefenseIconName = "MagicDefenseIcon";
        private const float DefenseIconHeartGap = 2f;

        [Header("Defense Icons")]
        [SerializeField] private bool _showDefenseIcons = true;
        [SerializeField] private Vector2 _defenseIconSize = new Vector2(21f, 21f);
        [Tooltip("How much of the physical shield the magic shield covers when both show (0 = side by side).")]
        [Range(0f, 0.8f)] [SerializeField] private float _defenseIconOverlap = 0.4f;
        [Tooltip("The bar may grow this much wider for the icons before the stat text starts to shrink.")]
        [Min(0f)] [SerializeField] private float _defenseIconMaxBarGrowth = 42f;

        private Image _physicalDefenseIcon;
        private Image _magicDefenseIcon;
        private bool _hasPhysicalDefenseIcon;
        private bool _hasMagicDefenseIcon;
        private static Sprite s_tilePhysicalDefenseSprite;
        private static Sprite s_tileMagicDefenseSprite;

        public bool IsPhysicalDefenseIconVisible => IsIconShown(_physicalDefenseIcon);
        public bool IsMagicDefenseIconVisible => IsIconShown(_magicDefenseIcon);
        public RectTransform PhysicalDefenseIconRect => _physicalDefenseIcon == null ? null : _physicalDefenseIcon.rectTransform;
        public RectTransform MagicDefenseIconRect => _magicDefenseIcon == null ? null : _magicDefenseIcon.rectTransform;

        private static bool IsIconShown(Image icon) => icon != null && icon.gameObject.activeInHierarchy;

        // Decide before ApplyStatBarLayout so the layout reserves the lane in the same pass.
        private void RefreshDefenseIconState(OccupantState occupant)
        {
            var physical = occupant != null && occupant.EffectivePhysicalDefense > 0;
            var magic = occupant != null && occupant.EffectiveMagicDefense > 0;
            var show = _showDefenseIcons && _occupantStatRoot != null && (physical || magic) && EnsureDefenseIcons();
            _hasPhysicalDefenseIcon = show && physical;
            _hasMagicDefenseIcon = show && magic;
            if (_physicalDefenseIcon != null && _physicalDefenseIcon.gameObject.activeSelf != _hasPhysicalDefenseIcon)
                _physicalDefenseIcon.gameObject.SetActive(_hasPhysicalDefenseIcon);
            if (_magicDefenseIcon != null && _magicDefenseIcon.gameObject.activeSelf != _hasMagicDefenseIcon)
                _magicDefenseIcon.gameObject.SetActive(_hasMagicDefenseIcon);
        }

        private bool EnsureDefenseIcons()
        {
            if (_physicalDefenseIcon != null && _magicDefenseIcon != null) return true;
            if (!UnityEngine.Application.isPlaying) return false;
            if (s_tilePhysicalDefenseSprite == null) s_tilePhysicalDefenseSprite = Resources.Load<Sprite>(PhysicalDefenseIconResourcePath);
            if (s_tileMagicDefenseSprite == null) s_tileMagicDefenseSprite = Resources.Load<Sprite>(MagicDefenseIconResourcePath);
            // Physical first so the magic shield draws on top where they overlap.
            if (_physicalDefenseIcon == null) _physicalDefenseIcon = CreateDefenseIcon(PhysicalDefenseIconName, s_tilePhysicalDefenseSprite);
            if (_magicDefenseIcon == null) _magicDefenseIcon = CreateDefenseIcon(MagicDefenseIconName, s_tileMagicDefenseSprite);
            return true;
        }

        private Image CreateDefenseIcon(string objectName, Sprite sprite)
        {
            var stale = _occupantStatRoot.Find(objectName);
            if (stale != null) Destroy(stale.gameObject);
            var icon = CreateStatImage(objectName, _occupantStatRoot);
            icon.gameObject.hideFlags = HideFlags.DontSave;
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.color = Color.white;
            icon.gameObject.SetActive(false);
            return icon;
        }

        // Width the shields take in the bar, before fit scaling (0 when none shows).
        private float DefenseIconLaneWidth
        {
            get
            {
                if (!_hasPhysicalDefenseIcon && !_hasMagicDefenseIcon) return 0f;
                var width = Mathf.Max(1f, _defenseIconSize.x);
                if (_hasPhysicalDefenseIcon && _hasMagicDefenseIcon) width += width * (1f - _defenseIconOverlap);
                return width + DefenseIconHeartGap;
            }
        }

        // cursor is the lane's left edge in bar space; returns the cursor after the lane.
        private float PlaceDefenseIcons(float cursor, float fitScale)
        {
            if (!_hasPhysicalDefenseIcon && !_hasMagicDefenseIcon) return cursor;
            var iconWidth = Mathf.Max(1f, _defenseIconSize.x) * fitScale;
            if (_hasPhysicalDefenseIcon)
            {
                PlaceDefenseIcon(_physicalDefenseIcon, cursor + iconWidth * 0.5f, fitScale);
                cursor += _hasMagicDefenseIcon ? iconWidth * (1f - _defenseIconOverlap) : iconWidth;
            }
            if (_hasMagicDefenseIcon)
            {
                PlaceDefenseIcon(_magicDefenseIcon, cursor + iconWidth * 0.5f, fitScale);
                cursor += iconWidth;
            }
            return cursor + DefenseIconHeartGap * fitScale;
        }

        private void PlaceDefenseIcon(Image icon, float centerX, float fitScale)
        {
            var rect = icon.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(centerX, 0f);
            rect.sizeDelta = _defenseIconSize;
            rect.localScale = new Vector3(fitScale, fitScale, 1f);
        }

        // Suppressed bars (Erasure, Sealbound) grey the shields like the heart; full colour otherwise.
        private void ApplyDefenseIconColor(bool suppressed)
        {
            var color = suppressed ? _occupantStatErasureIconColor : Color.white;
            if (_physicalDefenseIcon != null && _physicalDefenseIcon.color != color) _physicalDefenseIcon.color = color;
            if (_magicDefenseIcon != null && _magicDefenseIcon.color != color) _magicDefenseIcon.color = color;
        }
    }
}
