using System;
using System.Collections.Generic;
using Project333.Runtime.Infrastructure.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Draft
{
    // Real UI columns keep costs pinned to the right without padding card names with spaces.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class DeckListColumnsView : MonoBehaviour
    {
        private sealed class Row
        {
            public string CardId;
            public RectTransform Rect;
            public Text Name;
            public Text Cost;
            public Image Rarity;
            public Image Background;
            public float IconWidth;
            public int LobbyStarLevel;
            public string CostKey;
        }

        private readonly List<Row> _rows = new List<Row>();
        private Text _source;
        private bool _layingOut;
        public bool HasRows => _rows.Count > 0;
        public float ContentHeight { get; private set; }

        // The row of a just-picked card glows briefly (user 2026-12-18, CC-20261218-02).
        public const float HighlightDurationSeconds = 1.2f;
        private const float HighlightHoldFraction = 0.4f;
        private static readonly Color HighlightColor = new Color(1f, 0.8f, 0.28f, 0.5f);
        private Row _highlightedRow;
        private float _highlightElapsed;
        public string HighlightedCardId => _highlightedRow?.CardId;

        public bool HighlightCard(string cardId)
        {
            ClearHighlight();
            _highlightedRow = _rows.Find(row => string.Equals(row.CardId, cardId, StringComparison.Ordinal));
            _highlightElapsed = 0f;
            AdvanceHighlight(0f);
            return _highlightedRow != null;
        }

        public void ClearHighlight()
        {
            if (_highlightedRow?.Background != null) _highlightedRow.Background.color = Color.clear;
            _highlightedRow = null;
        }

        // Full glow first, then a fade to nothing.
        public static float EvaluateHighlight(float progress) =>
            1f - Mathf.Clamp01((progress - HighlightHoldFraction) / (1f - HighlightHoldFraction));

        public void AdvanceHighlight(float deltaSeconds)
        {
            if (_highlightedRow == null) return;
            _highlightElapsed += Mathf.Max(0f, deltaSeconds);
            if (_highlightElapsed >= HighlightDurationSeconds || _highlightedRow.Background == null)
            {
                ClearHighlight();
                return;
            }
            var color = HighlightColor;
            color.a *= EvaluateHighlight(_highlightElapsed / HighlightDurationSeconds);
            _highlightedRow.Background.color = color;
        }

        private void Update() => AdvanceHighlight(Time.unscaledDeltaTime);
        private void OnDisable() => ClearHighlight();

        // Distance of the row from the top of the list, and its height.
        public bool TryGetRowSpan(string cardId, out float top, out float height)
        {
            var row = _rows.Find(x => string.Equals(x.CardId, cardId, StringComparison.Ordinal));
            top = row != null ? -row.Rect.anchoredPosition.y : 0f;
            height = row != null ? row.Rect.rect.height : 0f;
            return row != null;
        }

        // Rows show a rarity strip left of the "Nx" count (user 2026-12-02); showCosts false hides the cost column (Draft scene).
        public bool Configure(Text source, IReadOnlyList<string> cardIds,
            Func<string, CardDefinitionAsset> resolver, string emptyText, bool showCosts = true)
        {
            _source = source;
            var values = new List<Tuple<string, string, string>>();
            DraftDeckListFormatter.BuildNameAndCostRows(cardIds, resolver, emptyText,
                (id, name, cost) => values.Add(Tuple.Create(id, name, showCosts ? cost : string.Empty)));
            var unchanged = _rows.Count == values.Count;
            for (var i = 0; unchanged && i < values.Count; i++)
                unchanged = _rows[i].CardId == values[i].Item1 &&
                    _rows[i].Name.text == values[i].Item2 && _rows[i].CostKey == values[i].Item3;
            if (!unchanged)
            {
                ClearHighlight();
                var previous = new Dictionary<string,Row>();
                foreach (var old in _rows) previous[old.CardId] = old;
                _rows.Clear();
                var icons = showCosts && GetComponentInParent<DraftOverlayPresenter>() != null;
                foreach (var value in values)
                {
                    if (previous.TryGetValue(value.Item1,out var kept) && kept.CostKey == value.Item3)
                    {
                        previous.Remove(value.Item1);
                        kept.Name.text = value.Item2;
                        kept.Rect.SetAsLastSibling();
                        _rows.Add(kept);
                        continue;
                    }
                    var rowObject = new GameObject("DeckCardRow", typeof(RectTransform), typeof(Image));
                    rowObject.transform.SetParent(transform, false);
                    var image = rowObject.GetComponent<Image>();
                    image.color = Color.clear;
                    image.raycastTarget = true;
                    var row = new Row { CardId = value.Item1, Rect = (RectTransform)rowObject.transform, Background = image };
                    row.Name = CreateText(row.Rect, "CardName", value.Item2, TextAnchor.UpperLeft);
                    row.Cost = CreateText(row.Rect, "CardCost", value.Item3, TextAnchor.UpperRight);
                    row.Rarity = CreateRarityStrip(row.Rect, resolver?.Invoke(value.Item1)?.Rarity ?? CardRarity.Common);
                    row.CostKey = value.Item3;
                    if (icons) AddCosts(row,resolver?.Invoke(value.Item1));
                    _rows.Add(row);
                }
                foreach(var old in previous.Values)
                {
                    old.Rect.gameObject.SetActive(false);
                    if (UnityEngine.Application.isPlaying) Destroy(old.Rect.gameObject);
                    else DestroyImmediate(old.Rect.gameObject);
                }
            }
            source.text = HasRows ? string.Empty : emptyText;
            RefreshLayout();
            return !unchanged;
        }

        internal void ShowLobbyStars()
        {
            foreach (var row in _rows)
            {
                int level = Mathf.Clamp(Project333.Runtime.Application.Accounts.AccountSessionState.GetOwnedCardUpgradeLevel(row.CardId),0,3);
                row.LobbyStarLevel = level;
                row.IconWidth = 0f;
                for (int i=0; i<3; i++)
                {
                    string name = "Upgrade"+i;
                    var star = row.Rect.Find(name);
                    if (star != null) star.gameObject.SetActive(i<level);
                    else if (i<level)
                        Startup.StartMenuStyle.Decoration(row.Rect,name,new Vector2(0f,1f),
                            Vector2.zero,Vector2.one*23,DraftOverlayPresenter.StarSprite,Color.white);
                }
            }
            RefreshLayout();
        }

        private void AddCosts(Row row, CardDefinitionAsset asset)
        {
            if (asset == null) return;
            var trap = asset as TrapSpellCardDefinitionAsset;
            var cost = trap != null ? trap.ActivationCost : asset.Cost;
            float offset = 14;
            void Add(string name, int amount)
            {
                if (amount <= 0) return;
                var texture = Resources.Load<Texture2D>("Project333/BattleUI/ResourceIcons/"+name);
                var text = CreateText(row.Rect,name+"Amount",amount.ToString(),TextAnchor.MiddleRight);
                CopyStyle(text);
                text.fontSize = 26;
                float digits = amount > 9 ? 30 : 16;
                var rect = text.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
                rect.sizeDelta = new Vector2(digits,34);
                rect.anchoredPosition = new Vector2(-offset,0);
                offset += digits+15;
                var icon = new GameObject(name,typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                icon.rectTransform.SetParent(row.Rect,false);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = Vector2.one;
                icon.rectTransform.anchoredPosition = new Vector2(-offset,-17);
                icon.rectTransform.sizeDelta = Vector2.one*29;
                icon.raycastTarget = false;
                icon.texture = texture;
                offset += 18;
            }
            Add("Power",cost.Power);
            Add("Qi",cost.Qi);
            Add("Mana",cost.Mana);
            Add("ServerGoldIcon256",cost.Gold);
            if (trap != null)
            {
                Startup.StartMenuStyle.Decoration(row.Rect,"Activation",Vector2.one,new Vector2(-offset-15,-17),
                    new Vector2(28,24),DeckGlyphs.Get(3),Startup.StartMenuStyle.Gold);
                offset += 32;
            }
            row.IconWidth = offset > 14 ? offset : 0;
            row.Cost.text = row.IconWidth > 0 ? string.Empty : Localization.After333Localization.T("draft.cost_free");
        }

        private Text CreateText(RectTransform parent, string name, string value, TextAnchor alignment)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<Text>();
            text.text = value;
            text.alignment = alignment;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Image CreateRarityStrip(RectTransform parent, CardRarity rarity)
        {
            var obj = new GameObject("RarityStrip", typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.color = Project333.Runtime.Presentation.CardRarityColors.Strip(rarity);
            image.raycastTarget = false;
            return image;
        }

        private void CopyStyle(Text target)
        {
            target.font = _source.font;
            target.fontSize = _source.fontSize;
            target.fontStyle = _source.fontStyle;
            target.lineSpacing = _source.lineSpacing;
            target.color = _source.color;
            target.resizeTextForBestFit = false;
        }

        public void RefreshLayout()
        {
            if (_source == null || _layingOut) return;
            _layingOut = true;
            try
            {
                var width = Mathf.Max(1f, _source.rectTransform.rect.width);
                var costWidth = 0f;
                foreach (var row in _rows)
                {
                    CopyStyle(row.Name);
                    CopyStyle(row.Cost);
                    costWidth = Mathf.Max(costWidth, row.Cost.preferredWidth);
                }
                var hasCosts = costWidth > 0f;
                costWidth = hasCosts ? Mathf.Min(width - 1f, Mathf.Ceil(costWidth) + 2f) : 0f;
                float nameWidth;
                var fontSize = Mathf.Max(1f, _source.fontSize);
                var stripWidth = Mathf.Max(4f, Mathf.Round(fontSize * .22f));
                var nameLeft = stripWidth + Mathf.Round(fontSize * .35f);

                var top = 0f;
                foreach (var row in _rows)
                {
                    var starSize = Mathf.Clamp(Mathf.Round(fontSize * 0.72f), 16f, 24f);
                    var starStep = starSize + 2f;
                    var starGap = Mathf.Round(fontSize * 0.30f);
                    var starBlockWidth = row.LobbyStarLevel > 0
                        ? starGap + (row.LobbyStarLevel - 1) * starStep + starSize
                        : 0f;
                    var rightReserve = Mathf.Max(row.IconWidth, costWidth);
                    var reserved = Mathf.Max(
                        rightReserve > 0f ? rightReserve + 12f : 0f,
                        starBlockWidth > 0f ? starBlockWidth + 4f : 0f);
                    nameWidth = Mathf.Max(1f, width - reserved - nameLeft);
                    if (width < 350 && (row.IconWidth > 0 || row.LobbyStarLevel > 0)) row.Name.fontSize = Mathf.Min(26, _source.fontSize);
                    row.Name.horizontalOverflow = HorizontalWrapMode.Wrap;
                    row.Cost.horizontalOverflow = HorizontalWrapMode.Overflow;
                    Position(row.Name.rectTransform, nameLeft, 0f, nameWidth, 1f);
                    var height = Mathf.Ceil(Mathf.Max(row.Name.preferredHeight, row.Cost.preferredHeight));
                    Position(row.Rect, 0f, -top, width, height);
                    Position(row.Name.rectTransform, nameLeft, 0f, nameWidth, height);
                    Position(row.Cost.rectTransform, width - costWidth, 0f, costWidth, height);
                    var lineHeight = Mathf.Min(height, Mathf.Ceil(row.Name.fontSize * 1.15f));
                    if (row.Rarity != null)
                    {
                        // Centered on the first text line, left of the "Nx" count.
                        var stripHeight = Mathf.Min(lineHeight, Mathf.Round(fontSize * .9f));
                        Position(row.Rarity.rectTransform, 0f, -Mathf.Round((lineHeight - stripHeight) * .5f), stripWidth, stripHeight);
                    }
                    if (row.LobbyStarLevel > 0)
                    {
                        var effectiveStarSize = Mathf.Clamp(Mathf.Round(row.Name.fontSize * 0.72f), 16f, 24f);
                        var effectiveStarStep = effectiveStarSize + 2f;
                        var effectiveStarGap = Mathf.Round(row.Name.fontSize * 0.30f);
                        var measuredNameWidth = Mathf.Min(nameWidth, Mathf.Ceil(row.Name.preferredWidth));
                        var maxStartX = Mathf.Max(nameLeft, width - 4f - (row.LobbyStarLevel - 1) * effectiveStarStep - effectiveStarSize);
                        var firstStarX = Mathf.Min(nameLeft + measuredNameWidth + effectiveStarGap, maxStartX);
                        var starCenterY = -Mathf.Round(lineHeight * 0.5f);
                        for (var i = 0; i < row.LobbyStarLevel; i++)
                        {
                            var star = row.Rect.Find("Upgrade" + i) as RectTransform;
                            if (star == null) continue;
                            star.anchorMin = star.anchorMax = new Vector2(0f, 1f);
                            star.pivot = new Vector2(0f, 0.5f);
                            star.sizeDelta = Vector2.one * effectiveStarSize;
                            star.anchoredPosition = new Vector2(firstStarX + i * effectiveStarStep, starCenterY);
                        }
                    }
                    top += height + 4f;
                }
                ContentHeight = Mathf.Max(0f, top - 4f);
            }
            finally { _layingOut = false; }
        }

        private static void Position(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void OnRectTransformDimensionsChange() => RefreshLayout();

        public bool TryGetCardBounds(string cardId, out Rect bounds)
        {
            foreach (var row in _rows)
                if (string.Equals(row.CardId, cardId, StringComparison.Ordinal))
                {
                    bounds = Bounds(row);
                    return true;
                }
            bounds = default;
            return false;
        }

        public bool TryGetCardAtPoint(Vector2 point, out string cardId)
        {
            foreach (var row in _rows)
                if (Bounds(row).Contains(point)) { cardId = row.CardId; return true; }
            cardId = null;
            return false;
        }

        private Rect Bounds(Row row) => new Rect(
            _source.rectTransform.rect.xMin,
            _source.rectTransform.rect.yMax + row.Rect.anchoredPosition.y - row.Rect.rect.height,
            row.Rect.rect.width, row.Rect.rect.height);

        public void Clear()
        {
            ClearHighlight();
            foreach (var row in _rows)
            {
                row.Rect.gameObject.SetActive(false);
                if (UnityEngine.Application.isPlaying) Destroy(row.Rect.gameObject);
                else DestroyImmediate(row.Rect.gameObject);
            }
            _rows.Clear();
            ContentHeight = 0f;
        }
    }
}
