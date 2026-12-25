using System.Collections.Generic;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Draft
{
    // 2026-12-10 (CC-20261210-04) deck-building screen updates (user decisions):
    // - Korean text. Until the server draft state arrives the empty deck-building frame (no loading text,
    //   user 2026-12-10) covers the controller's development panel.
    // - BottomRule and DeckBuildingFooter removed; the footer guide moved to the header line.
    // - Upgrade level as stars under each offered card (Lv.0 none, Lv.1-3 one to three stars).
    // - Deck composition summary (type / civilization / cost curve) in the deck panel.
    // - Every text in the scene uses NeoDunggeunmo.
    public sealed partial class DraftOverlayPresenter
    {
        // Korean originals; the screen shows them through After333Localization (keys below, ui_ko/ui_en.json).
        public const string OfferTitle = "카드 1장을 선택해 덱을 완성하세요.";
        public const string LegendaryOfferTitle = OfferTitle;
        public const string GuideText = "카드를 길게 누르면 상세 정보를 확인할 수 있습니다.";
        public const string DeckTitlePrefix = "현재 덱";
        public const string EmptyDeckText = "아직 고른 카드가 없습니다.";
        public const string ErrorTitle = "덱 빌딩을 진행할 수 없습니다";
        public const string ErrorFallbackMessage = "덱 빌딩 정보를 불러오지 못했습니다. 잠시 후 다시 시도해주세요.";
        public const string BackButtonDefaultLabel = "시작 화면";
        private const string OfferTitleKey = "draft.offer_title";
        private const string LegendaryOfferTitleKey = "draft.legendary_offer_title";
        private const string GuideTextKey = "draft.guide";
        private const string DeckTitleKey = "draft.deck_title";
        private const string DeckTitleCountKey = "draft.deck_title_count";
        private const string EmptyDeckTextKey = "draft.deck_empty";
        private const string ErrorTitleKey = "draft.error_title";
        private const string ErrorFallbackMessageKey = "draft.error_fallback";
        private const string BackButtonDefaultLabelKey = "draft.back_to_start";
        private const string CostLabelKey = "draft.summary_cost";
        public const string UpgradeStarsName = "UpgradeStars";
        public const string DeckSummaryName = "DeckSummary";
        private const int MaxUpgradeStars = 3;
        private const float StarSize = 46f;
        private const float StarGap = 10f;
        private const float StarTopGap = 22f;
        private static readonly string[] RemovedLayoutObjects = { "BottomRule", "DeckBuildingFooter" };
        private static readonly string[] CostBucketLabels = { "0", "1", "2", "3", "4", "5", "6", "7+" };
        private static readonly Color SummaryTextColor = new Color(0.85f, 0.91f, 0.87f, 1f);
        private static readonly Color SummaryMutedColor = new Color(0.63f, 0.77f, 0.76f, 1f);
        private static readonly Color CostBarColor = new Color(0.78f, 0.59f, 0.29f, 1f);
        private static readonly Color CostBarTrackColor = new Color(0.1f, 0.18f, 0.19f, 1f);
        private static Sprite s_starSprite;

        private bool _isShowingLoading;
        private bool _layoutV2Applied;
        private RectTransform _deckSummaryRoot;
        private Text _deckSummaryTypeText;
        private Text _deckSummaryCivilizationText;
        private Text _deckSummaryCostLabel;
        private readonly List<Image> _costBars = new List<Image>();
        private readonly List<Text> _costCountTexts = new List<Text>();

        public bool IsShowingLoading => _isShowingLoading;
        public string TitleTextValue => _titleText != null ? _titleText.text : string.Empty;
        public string StatusTextValue => _statusText != null ? _statusText.text : string.Empty;
        public string DeckSummaryTypeText => _deckSummaryTypeText != null ? _deckSummaryTypeText.text : string.Empty;
        public string DeckSummaryCivilizationText => _deckSummaryCivilizationText != null ? _deckSummaryCivilizationText.text : string.Empty;

        public void ShowLoading()
        {
            EnsureUi();
            _lastPresentedOfferKey = null;
            _isShowingLoading = true;
            ResetDeckChrome();
            SetVisible(true);
            if (_titleText != null)
            {
                _titleText.text = string.Empty;
                _titleText.color = _titleColor;
            }

            if (_statusText != null)
            {
                _statusText.text = string.Empty;
                _statusText.color = _bodyColor;
            }

            foreach (var optionView in _optionViews)
            {
                optionView?.RarityAura?.Clear();
                if (optionView?.Button != null) optionView.Button.gameObject.SetActive(false);
            }

            RefreshDeckList(null);
            RefreshRerollButton();
        }

        public int GetShownUpgradeStars(int optionIndex)
        {
            if (optionIndex < 0 || optionIndex >= _optionViews.Count) return -1;
            var stars = _optionViews[optionIndex]?.Button != null
                ? _optionViews[optionIndex].Button.transform.Find(UpgradeStarsName)
                : null;
            if (stars == null || !stars.gameObject.activeSelf) return 0;
            var count = 0;
            for (var i = 0; i < stars.childCount; i++)
                if (stars.GetChild(i).gameObject.activeSelf) count++;
            return count;
        }

        public int GetCostCurveCount(int bucket) =>
            bucket >= 0 && bucket < _costCountTexts.Count && int.TryParse(_costCountTexts[bucket].text, out var value) ? value : -1;

        // Idempotent. Runs on the pixel deck-building layout only (visual version 1, set by the builder).
        private void ApplyDeckBuildingLayoutV2()
        {
            if (_layoutV2Applied || _deckBuildingVisualVersion < 1 || _rootCanvasGroup == null) return;
            var root = _rootCanvasGroup.transform as RectTransform;
            if (root == null) return;
            var changed = false;

            foreach (var name in RemovedLayoutObjects)
            {
                var removed = root.Find(name);
                if (removed == null) continue;
                removed.gameObject.SetActive(false);
                if (UnityEngine.Application.isPlaying) Destroy(removed.gameObject);
                else DestroyImmediate(removed.gameObject);
                changed = true;
            }

            // The reroll button (CC-20261212-01) takes the scroll hint's place under the deck list.
            if (RemoveDeckScrollHint()) changed = true;

            var font = NoticeTheme.Font;
            if (font != null && gameObject.scene.IsValid())
            {
                foreach (var sceneRoot in gameObject.scene.GetRootGameObjects())
                {
                    foreach (var text in sceneRoot.GetComponentsInChildren<Text>(true))
                    {
                        if (text.font == font) continue;
                        text.font = font;
                        changed = true;
                    }
                }
            }

            if (_deckListScrollRect != null && _deckPanelRectTransform != null &&
                _deckListScrollRect.transform is RectTransform scrollRect &&
                scrollRect.parent == _deckPanelRectTransform &&
                !Mathf.Approximately(scrollRect.anchorMax.y, 0.695f))
            {
                // Room for the composition summary between the deck heading and the card list.
                scrollRect.anchorMin = new Vector2(scrollRect.anchorMin.x, 0.085f);
                scrollRect.anchorMax = new Vector2(scrollRect.anchorMax.x, 0.695f);
                scrollRect.offsetMin = new Vector2(scrollRect.offsetMin.x, 0f);
                scrollRect.offsetMax = new Vector2(scrollRect.offsetMax.x, 0f);
                changed = true;
            }

            _layoutV2Applied = true;
#if UNITY_EDITOR
            if (changed && !UnityEngine.Application.isPlaying && gameObject.scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

#if UNITY_EDITOR
        // Opening the scene in the Editor applies the same changes so the next save stores them
        // (removed objects, NeoDunggeunmo everywhere). Nothing is saved automatically.
        private void OnValidate()
        {
            if (UnityEngine.Application.isPlaying || _deckBuildingVisualVersion < 1) return;
            UnityEditor.EditorApplication.delayCall += ApplyDeckBuildingLayoutV2InEditor;
        }

        private void ApplyDeckBuildingLayoutV2InEditor()
        {
            if (this == null || UnityEngine.Application.isPlaying) return;
            if (UnityEditor.EditorUtility.IsPersistent(this)) return;
            ApplyDeckBuildingLayoutV2();
        }
#endif

        private void RefreshOptionUpgradeStars(DraftOptionView optionView, CardDefinitionAsset cardAsset)
        {
            if (optionView?.Button == null) return;
            var level = 0;
            if (cardAsset != null && !string.IsNullOrWhiteSpace(cardAsset.CardId) && IsUpgradeable(cardAsset))
            {
                level = Mathf.Clamp(
                    _localUpgradeLevelOverride ?? AccountSessionState.GetOwnedCardUpgradeLevel(cardAsset.CardId),
                    0,
                    MaxUpgradeStars);
            }

            var container = EnsureUpgradeStars((RectTransform)optionView.Button.transform);
            container.gameObject.SetActive(level > 0);
            var totalWidth = level * StarSize + Mathf.Max(0, level - 1) * StarGap;
            for (var i = 0; i < container.childCount; i++)
            {
                var star = (RectTransform)container.GetChild(i);
                var visible = i < level;
                star.gameObject.SetActive(visible);
                if (!visible) continue;
                star.anchoredPosition = new Vector2(-totalWidth * 0.5f + StarSize * 0.5f + i * (StarSize + StarGap), 0f);
            }
        }

        private static bool IsUpgradeable(CardDefinitionAsset cardAsset)
        {
            try { return CardUpgradeRules.IsCardUpgradeable(cardAsset.ToDefinition()); }
            catch (System.Exception) { return false; }
        }

        // Stars hang below the card (the old footer band) and are never saved into the scene.
        private static RectTransform EnsureUpgradeStars(RectTransform optionRect)
        {
            var existing = optionRect.Find(UpgradeStarsName) as RectTransform;
            if (existing != null) return existing;

            var containerObject = new GameObject(UpgradeStarsName, typeof(RectTransform));
            containerObject.hideFlags = HideFlags.DontSave;
            var container = (RectTransform)containerObject.transform;
            container.SetParent(optionRect, false);
            container.anchorMin = container.anchorMax = new Vector2(0.5f, 0f);
            container.pivot = new Vector2(0.5f, 1f);
            container.anchoredPosition = new Vector2(0f, -StarTopGap);
            container.sizeDelta = new Vector2(MaxUpgradeStars * StarSize + (MaxUpgradeStars - 1) * StarGap, StarSize);
            for (var i = 0; i < MaxUpgradeStars; i++)
            {
                var starObject = new GameObject("Star" + (i + 1), typeof(RectTransform), typeof(Image));
                starObject.hideFlags = HideFlags.DontSave;
                var star = (RectTransform)starObject.transform;
                star.SetParent(container, false);
                star.anchorMin = star.anchorMax = new Vector2(0.5f, 0.5f);
                star.pivot = new Vector2(0.5f, 0.5f);
                star.sizeDelta = new Vector2(StarSize, StarSize);
                var image = starObject.GetComponent<Image>();
                image.sprite = StarSprite;
                image.raycastTarget = false;
                image.preserveAspect = true;
            }

            return container;
        }

        // 16x16 pixel star (gold with a dark outline), drawn in code so no image asset is added.
        public static Sprite StarSprite
        {
            get
            {
                if (s_starSprite != null) return s_starSprite;
                const int size = 16;
                var inside = new bool[size, size];
                var points = new Vector2[10];
                for (var i = 0; i < 10; i++)
                {
                    var angle = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                    var radius = i % 2 == 0 ? 7.6f : 3.3f;
                    points[i] = new Vector2(7.5f + Mathf.Cos(angle) * radius, 7.2f + Mathf.Sin(angle) * radius);
                }

                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    inside[x, y] = PointInPolygon(new Vector2(x, y), points);

                var gold = new Color(1f, 0.82f, 0.26f, 1f);
                var light = new Color(1f, 0.94f, 0.62f, 1f);
                var outline = new Color(0.36f, 0.2f, 0.05f, 1f);
                var pixels = new Color[size * size];
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    if (inside[x, y])
                    {
                        pixels[y * size + x] = y >= 8 && x <= 8 ? light : gold;
                        continue;
                    }

                    var touches = false;
                    for (var dy = -1; dy <= 1 && !touches; dy++)
                    for (var dx = -1; dx <= 1 && !touches; dx++)
                    {
                        var nx = x + dx;
                        var ny = y + dy;
                        touches = nx >= 0 && ny >= 0 && nx < size && ny < size && inside[nx, ny];
                    }

                    pixels[y * size + x] = touches ? outline : Color.clear;
                }

                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "DeckBuildingUpgradeStar",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                s_starSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
                s_starSprite.name = "DeckBuildingUpgradeStar";
                s_starSprite.hideFlags = HideFlags.DontSave;
                return s_starSprite;
            }
        }

        private static bool PointInPolygon(Vector2 point, Vector2[] polygon)
        {
            var inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                    point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        private void RefreshDeckSummary(IReadOnlyList<string> draftedCardIds)
        {
            if (_deckPanelRectTransform == null || _deckBuildingVisualVersion < 1) return;
            EnsureDeckSummary();
            _deckSummaryRoot.gameObject.SetActive(!_isShowingLoading);
            int units = 0, buildings = 0, spells = 0;
            int fantasy = 0, murim = 0, science = 0, neutral = 0;
            var buckets = _counts;
            System.Array.Clear(buckets,0,buckets.Length);
            if (draftedCardIds != null)
            {
                foreach (var cardId in draftedCardIds)
                {
                    var asset = ResolveCardAsset(cardId);
                    if (asset == null) continue;
                    if (asset is UnitCardDefinitionAsset) units++;
                    else if (asset is BuildingCardDefinitionAsset) buildings++;
                    else spells++;

                    switch (asset.Affiliation)
                    {
                        case CardAffiliation.Fantasy: fantasy++; break;
                        case CardAffiliation.Murim: murim++; break;
                        case CardAffiliation.ScienceCivilization: science++; break;
                        default: neutral++; break;
                    }

                    var cost = asset.Cost;
                    var total = cost.Mana + cost.Qi + cost.Power + cost.Gold;
                    buckets[Mathf.Clamp(total, 0, buckets.Length - 1)]++;
                }
            }

            _deckSummaryTypeText.text = After333Localization.Tf("draft.summary_types", units, buildings, spells);
            _deckSummaryCivilizationText.text =
                After333Localization.Tf("draft.summary_civilizations", fantasy, murim, science, neutral);
            if (_deckSummaryCostLabel != null) _deckSummaryCostLabel.text = After333Localization.T(CostLabelKey);
            UpdateSummaryParts(units, buildings, spells);
            var max = 1;
            foreach (var count in buckets) max = Mathf.Max(max, count);
            for (var i = 0; i < buckets.Length && i < _costBars.Count; i++)
            {
                var bar = _costBars[i].rectTransform;
                var fill = buckets[i] == 0 ? 0f : Mathf.Max(0.08f, buckets[i] / (float)max);
                bar.anchorMax = new Vector2(bar.anchorMax.x, fill);
                _costBars[i].enabled = buckets[i] > 0;
                _costCountTexts[i].text = buckets[i].ToString();
                _costCountTexts[i].color = buckets[i] > 0 ? SummaryTextColor : SummaryMutedColor;
            }
        }

        private readonly Text[] _parts = new Text[7];
        private void UpdateSummaryParts(int units, int buildings, int spells)
        {
            string[] civ = _deckSummaryCivilizationText.text.Split('·');
            if (civ.Length != 4) return;
            _deckSummaryTypeText.enabled = _deckSummaryCivilizationText.enabled = false;
            for (int i=0;i<7;i++)
            {
                bool type = i<3;
                int slot = type ? i : i-3;
                float step = type ? 1f/3 : .25f;
                if (_parts[i] == null)
                {
                    var parent = type ? _deckSummaryTypeText.rectTransform : _deckSummaryCivilizationText.rectTransform;
                    var color = type ? SummaryTextColor : i==3 ? new Color(.55f,.8f,1) :
                        i==4 ? new Color(.57f,1,.75f) : i==5 ? new Color(1,.68f,.49f) : SummaryTextColor;
                    var label = CreateSummaryText("Part"+i,parent,0,1,type?23:21,color);
                    SetRegion(label.rectTransform,slot*step,0,(slot+1)*step,1);
                    if (type)
                    {
                        SetRegion(label.rectTransform,(slot+.5f)*step,0,(slot+.5f)*step,1);
                        label.rectTransform.offsetMin = new Vector2(2,0);
                        label.rectTransform.offsetMax = new Vector2(42,0);
                        label.alignment = TextAnchor.MiddleLeft;
                    }
                    else label.rectTransform.offsetMin = new Vector2(1,0);
                    Fit(label,12);
                    label.verticalOverflow = VerticalWrapMode.Truncate;
                    _parts[i] = label;
                    if (type)
                        Startup.StartMenuStyle.Decoration(parent,"Type"+i,new Vector2((slot+.5f)*step,.5f),
                            new Vector2(-18,0),Vector2.one*24,DeckGlyphs.Get(i),Startup.StartMenuStyle.Gold);
                }
                _parts[i].text = type
                    ? (i == 0 ? units : i == 1 ? buildings : spells).ToString()
                    : civ[slot].Trim().Replace(' ', '\u00A0');
            }
        }

        // Runtime-only block (never saved): two count lines and a cost curve of total resource cost.
        private void EnsureDeckSummary()
        {
            if (_deckSummaryRoot != null) return;
            var existing = _deckPanelRectTransform.Find(DeckSummaryName) as RectTransform;
            if (existing != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            var rootObject = new GameObject(DeckSummaryName, typeof(RectTransform));
            rootObject.hideFlags = HideFlags.DontSave;
            _deckSummaryRoot = (RectTransform)rootObject.transform;
            _deckSummaryRoot.SetParent(_deckPanelRectTransform, false);
            SetRegion(_deckSummaryRoot, 0.035f, 0.705f, 0.965f, 0.881f);

            _deckSummaryTypeText = CreateSummaryText("TypeCounts", _deckSummaryRoot, 0.80f, 1f, 22, SummaryTextColor);
            _deckSummaryCivilizationText = CreateSummaryText("CivilizationCounts", _deckSummaryRoot, 0.60f, 0.80f, 20, SummaryTextColor);

            var curve = new GameObject("CostCurve", typeof(RectTransform)).GetComponent<RectTransform>();
            curve.gameObject.hideFlags = HideFlags.DontSave;
            curve.SetParent(_deckSummaryRoot, false);
            SetRegion(curve, 0f, 0f, 1f, 0.58f);
            var label = CreateSummaryText("CostLabel", curve, 0f, 0.36f, 16, SummaryMutedColor);
            label.text = After333Localization.T(CostLabelKey);
            _deckSummaryCostLabel = label;
            label.alignment = TextAnchor.MiddleLeft;
            SetRegion(label.rectTransform, 0f, 0f, 0.13f, 0.36f);

            _costBars.Clear();
            _costCountTexts.Clear();
            const float left = 0.14f;
            var column = (1f - left) / CostBucketLabels.Length;
            for (var i = 0; i < CostBucketLabels.Length; i++)
            {
                var x0 = left + i * column + column * 0.15f;
                var x1 = left + (i + 1) * column - column * 0.15f;
                var track = CreateSummaryImage("Track" + i, curve, CostBarTrackColor);
                SetRegion(track.rectTransform, x0, 0.34f, x1, 0.76f);
                var bar = CreateSummaryImage("Bar", track.rectTransform, i<=2 ? new Color(.3f,.76f,.68f) : i<=5 ? CostBarColor : new Color(.87f,.46f,.39f));
                SetRegion(bar.rectTransform, 0f, 0f, 1f, 0f);
                _costBars.Add(bar);

                var count = CreateSummaryText("Count" + i, curve, 0.76f, 1f, 19, SummaryTextColor);
                SetRegion(count.rectTransform, x0 - column * 0.15f, 0.76f, x1 + column * 0.15f, 1f);
                _costCountTexts.Add(count);

                var costLabel = CreateSummaryText("Cost" + i, curve, 0f, 0.36f, 18, SummaryMutedColor);
                costLabel.text = CostBucketLabels[i];
                SetRegion(costLabel.rectTransform, x0 - column * 0.15f, 0f, x1 + column * 0.15f, 0.36f);
            }
        }

        private Text CreateSummaryText(string name, RectTransform parent, float y0, float y1, int size, Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.hideFlags = HideFlags.DontSave;
            var rect = (RectTransform)textObject.transform;
            rect.SetParent(parent, false);
            SetRegion(rect, 0f, y0, 1f, y1);
            var text = textObject.GetComponent<Text>();
            text.font = ResolveFont();
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        private static Image CreateSummaryImage(string name, RectTransform parent, Color color)
        {
            var imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.hideFlags = HideFlags.DontSave;
            imageObject.transform.SetParent(parent, false);
            var image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void SetRegion(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
