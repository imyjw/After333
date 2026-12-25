using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Draft
{
    // Header tag between the back button and the title that names a borrowed mode of this screen
    // (Daily Dungeon: name + time left, user 2026-12-18, CC-20261218-02). The paid run shows none.
    public sealed partial class DraftOverlayPresenter
    {
        public const string ModeBadgeName = "DeckBuildingModeBadge";
        // Right of the shared back button (24..110 from the left, 86 high).
        private static readonly Vector2 ModeBadgePosition = new Vector2(126f, -24f);
        private static readonly Vector2 ModeBadgeSize = new Vector2(264f, 86f);
        private static readonly Color ModeBadgeFaceColor = new Color(0.1f, 0.18f, 0.19f, 0.95f);
        private static readonly Color ModeBadgeAccentColor = new Color(1f, 0.82f, 0.36f, 1f);

        private RectTransform _modeBadge;
        private Text _modeBadgeTitle;
        private Text _modeBadgeDetail;

        public bool IsModeBadgeVisible => _modeBadge != null && _modeBadge.gameObject.activeSelf;
        public string ModeBadgeTitleText => IsModeBadgeVisible ? _modeBadgeTitle.text : string.Empty;
        public string ModeBadgeDetailText => IsModeBadgeVisible ? _modeBadgeDetail.text : string.Empty;

        // An empty title hides the tag.
        public void SetModeBadge(string title, string detail)
        {
            if (string.IsNullOrEmpty(title))
            {
                if (_modeBadge != null) _modeBadge.gameObject.SetActive(false);
                FitHeader();
                return;
            }

            EnsureUi();
            if (_rootCanvasGroup == null) return;
            EnsureModeBadge();
            if (!_modeBadge.gameObject.activeSelf) _modeBadge.gameObject.SetActive(true);
            if (_modeBadgeTitle.text != title) FitHeader();
            _modeBadgeTitle.text = title;
            _modeBadgeDetail.text = detail ?? string.Empty;
        }

        // Runtime-only (never saved into the scene).
        private void EnsureModeBadge()
        {
            if (_modeBadge != null) return;
            var face = CreateSummaryImage(ModeBadgeName, (RectTransform)_rootCanvasGroup.transform, ModeBadgeFaceColor);
            _modeBadge = face.rectTransform;
            Startup.StartMenuStyle.Frame(face);
            _modeBadge.anchorMin = _modeBadge.anchorMax = _modeBadge.pivot = new Vector2(0f, 1f);
            _modeBadge.anchoredPosition = ModeBadgePosition;
            _modeBadge.sizeDelta = ModeBadgeSize;
            face.color = ModeBadgeFaceColor;

            _modeBadgeTitle = CreateSummaryText("Title", _modeBadge, 0.46f, 0.96f, 32, ModeBadgeAccentColor);
            _modeBadgeDetail = CreateSummaryText("Detail", _modeBadge, 0.06f, 0.46f, 22, SummaryTextColor);
        }
    }
}
