using Project333.Runtime.Domain.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Defence on the tile (user 2026-12-18, CC-20261218-06): a small strip just above the stat bar shows the
    // physical (orange shield) and magic (blue shield) defence that currently applies. Only values above 0
    // appear; Drained makes defence 0, so the strip hides then. Runtime-only, never saved into the scene.
    public sealed partial class TileTextView
    {
        public const string DefenseStripName = "OccupantDefenseStrip";

        [Header("Defense Strip")]
        [SerializeField] private bool _showDefenseStrip = true;
        [SerializeField] private float _defenseStripHeight = 22f;
        [SerializeField] private float _defenseStripGap = 2f;
        [SerializeField] private Vector2 _defenseStripIconSize = new Vector2(16f, 16f);
        [SerializeField] private int _defenseStripFontSize = 16;

        private RectTransform _defenseStripRoot;
        private Image _defenseStripBackground;
        private Image _physicalDefenseIcon;
        private Image _magicDefenseIcon;
        private TMP_Text _physicalDefenseText;
        private TMP_Text _magicDefenseText;
        private static Sprite s_tilePhysicalDefenseSprite;
        private static Sprite s_tileMagicDefenseSprite;

        public bool IsDefenseStripVisible =>
            _defenseStripRoot != null && _defenseStripRoot.gameObject.activeInHierarchy;

        public string DefenseStripPhysicalText =>
            IsDefenseStripVisible && _physicalDefenseText.gameObject.activeSelf ? _physicalDefenseText.text : string.Empty;

        public string DefenseStripMagicText =>
            IsDefenseStripVisible && _magicDefenseText.gameObject.activeSelf ? _magicDefenseText.text : string.Empty;

        public RectTransform DefenseStripRect => _defenseStripRoot;

        private void RefreshDefenseStrip(OccupantState occupant)
        {
            var physical = occupant == null ? 0 : Mathf.Max(0, occupant.EffectivePhysicalDefense);
            var magic = occupant == null ? 0 : Mathf.Max(0, occupant.EffectiveMagicDefense);
            if (!_showDefenseStrip || _occupantStatRoot == null || (physical <= 0 && magic <= 0))
            {
                if (_defenseStripRoot != null) _defenseStripRoot.gameObject.SetActive(false);
                return;
            }

            if (!EnsureDefenseStrip()) return;
            _physicalDefenseIcon.gameObject.SetActive(physical > 0);
            _physicalDefenseText.gameObject.SetActive(physical > 0);
            _magicDefenseIcon.gameObject.SetActive(magic > 0);
            _magicDefenseText.gameObject.SetActive(magic > 0);
            _physicalDefenseText.text = physical.ToString();
            _magicDefenseText.text = magic.ToString();
            _defenseStripRoot.gameObject.SetActive(true);
            ApplyDefenseStripLayout(physical > 0, magic > 0);
        }

        private bool EnsureDefenseStrip()
        {
            if (_defenseStripRoot != null) return true;
            if (!UnityEngine.Application.isPlaying) return false;

            var existing = _occupantStatRoot.Find(DefenseStripName) as RectTransform;
            if (existing != null) Destroy(existing.gameObject);

            var stripObject = new GameObject(DefenseStripName, typeof(RectTransform), typeof(Image));
            stripObject.hideFlags = HideFlags.DontSave;
            _defenseStripRoot = (RectTransform)stripObject.transform;
            _defenseStripRoot.SetParent(_occupantStatRoot, false);
            _defenseStripBackground = stripObject.GetComponent<Image>();
            _defenseStripBackground.raycastTarget = false;

            if (s_tilePhysicalDefenseSprite == null) s_tilePhysicalDefenseSprite = Resources.Load<Sprite>(PhysicalDefenseIconResourcePath);
            if (s_tileMagicDefenseSprite == null) s_tileMagicDefenseSprite = Resources.Load<Sprite>(MagicDefenseIconResourcePath);
            _physicalDefenseIcon = CreateDefenseIcon("PhysicalDefenseIcon", s_tilePhysicalDefenseSprite);
            _physicalDefenseText = CreateStatText("PhysicalDefenseText", _defenseStripRoot, TextAlignmentOptions.Center);
            _magicDefenseIcon = CreateDefenseIcon("MagicDefenseIcon", s_tileMagicDefenseSprite);
            _magicDefenseText = CreateStatText("MagicDefenseText", _defenseStripRoot, TextAlignmentOptions.Center);
            return true;
        }

        private Image CreateDefenseIcon(string objectName, Sprite sprite)
        {
            var icon = CreateStatImage(objectName, _defenseStripRoot);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.color = Color.white;
            return icon;
        }

        // Centered above the bar; pushed left when the HuanShu badge sits at the bar's upper right.
        private void ApplyDefenseStripLayout(bool showPhysical, bool showMagic)
        {
            const float iconTextGap = 2f;
            const float pairGap = 8f;
            const float padding = 6f;
            var iconWidth = Mathf.Max(1f, _defenseStripIconSize.x);
            var physicalWidth = showPhysical ? MeasureDefenseText(_physicalDefenseText) : 0f;
            var magicWidth = showMagic ? MeasureDefenseText(_magicDefenseText) : 0f;
            var content = (showPhysical ? iconWidth + iconTextGap + physicalWidth : 0f) +
                (showPhysical && showMagic ? pairGap : 0f) +
                (showMagic ? iconWidth + iconTextGap + magicWidth : 0f);
            var width = content + padding * 2f;
            var height = Mathf.Max(1f, _defenseStripHeight);

            var centerX = 0f;
            if (_huanShuStatusIconRoot != null && _huanShuStatusIconRoot.gameObject.activeSelf)
            {
                var limit = _huanShuStatusIconOffset.x - _huanShuStatusIconSize.x * 0.5f - 2f;
                if (centerX + width * 0.5f > limit) centerX = limit - width * 0.5f;
            }

            _defenseStripRoot.anchorMin = _defenseStripRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _defenseStripRoot.pivot = new Vector2(0.5f, 0.5f);
            _defenseStripRoot.sizeDelta = new Vector2(width, height);
            _defenseStripRoot.anchoredPosition = new Vector2(
                centerX, _occupantStatBarSize.y * 0.5f + _defenseStripGap + height * 0.5f);
            _defenseStripRoot.localScale = Vector3.one;
            _defenseStripRoot.SetAsLastSibling();
            _defenseStripBackground.color = _occupantStatBarColor;

            var cursor = -content * 0.5f;
            if (showPhysical) cursor = PlaceDefensePair(_physicalDefenseIcon, _physicalDefenseText, cursor, iconWidth, iconTextGap, physicalWidth, height) + pairGap;
            if (showMagic) PlaceDefensePair(_magicDefenseIcon, _magicDefenseText, cursor, iconWidth, iconTextGap, magicWidth, height);
        }

        private float PlaceDefensePair(Image icon, TMP_Text text, float cursor, float iconWidth, float gap, float textWidth, float height)
        {
            var iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = _defenseStripIconSize;
            iconRect.anchoredPosition = new Vector2(cursor + iconWidth * 0.5f, 0f);
            iconRect.localScale = Vector3.one;
            cursor += iconWidth + gap;
            var textRect = text.rectTransform;
            textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = new Vector2(textWidth, height);
            textRect.anchoredPosition = new Vector2(cursor + textWidth * 0.5f, 0f);
            textRect.localScale = Vector3.one;
            text.color = _occupantStatTextColor;
            return cursor + textWidth;
        }

        private float MeasureDefenseText(TMP_Text text)
        {
            ApplyOccupantStatFont(text);
            text.fontSize = _defenseStripFontSize;
            return Mathf.Max(1f, text.preferredWidth);
        }
    }
}
