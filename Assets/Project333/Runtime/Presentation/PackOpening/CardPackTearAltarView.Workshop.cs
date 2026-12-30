using System;
using System.Collections.Generic;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.PackOpening
{
    public sealed partial class CardPackTearAltarView
    {
        internal event Action<Component, string> PreviewRequested;
        internal event Action<RectTransform> GoldOrigin;
        private bool _openingEnabled = true;
        private Text _owned;
        private int _ownedCount;
        private Image _guide;
        private readonly struct WorkshopLightDef
        {
            public readonly string Name;
            public readonly float U, V;
            public readonly float HaloSize;
            public readonly float CoreW, CoreH;
            public readonly float MinHaloAlpha, MaxHaloAlpha;
            public readonly float MinCoreAlpha, MaxCoreAlpha;
            public readonly Color HaloColor, CoreColor;
            public readonly float Freq1, Freq2, Phase;
            public readonly bool IsCandleFlame;

            public WorkshopLightDef(
                string name, float u, float v, float haloSize, float coreW, float coreH,
                float minHaloAlpha, float maxHaloAlpha, float minCoreAlpha, float maxCoreAlpha,
                Color haloColor, Color coreColor,
                float freq1, float freq2, float phase, bool isCandleFlame)
            {
                Name = name;
                U = u; V = v;
                HaloSize = haloSize;
                CoreW = coreW; CoreH = coreH;
                MinHaloAlpha = minHaloAlpha; MaxHaloAlpha = maxHaloAlpha;
                MinCoreAlpha = minCoreAlpha; MaxCoreAlpha = maxCoreAlpha;
                HaloColor = haloColor; CoreColor = coreColor;
                Freq1 = freq1; Freq2 = freq2; Phase = phase;
                IsCandleFlame = isCandleFlame;
            }
        }

        // Exact normalized light coordinates for the Mage's Candlelit Workshop backdrop (Option A, Workshop.png 1344x756).
        private static readonly WorkshopLightDef[] WorkshopLights =
        {
            new WorkshopLightDef("LeftDeskCandle",   0.4176f, 0.4090f, 176f, 22f, 38f, 0.17f, 0.33f, 0.22f, 0.46f,
                new Color(1f, 0.72f, 0.30f, 1f), new Color(1f, 0.94f, 0.64f, 1f), 2.30f, 5.35f, 0.35f, true),
            new WorkshopLightDef("RightDeskCandle",  0.8779f, 0.4405f, 176f, 22f, 38f, 0.17f, 0.33f, 0.22f, 0.46f,
                new Color(1f, 0.72f, 0.30f, 1f), new Color(1f, 0.94f, 0.64f, 1f), 2.55f, 5.85f, 2.25f, true),
            new WorkshopLightDef("RightWallLantern", 0.9142f, 0.5861f, 210f, 64f, 78f, 0.19f, 0.36f, 0.16f, 0.34f,
                new Color(1f, 0.74f, 0.32f, 1f), new Color(1f, 0.92f, 0.58f, 1f), 1.55f, 3.60f, 4.10f, false),
            new WorkshopLightDef("LeftPurplePotion", 0.4838f, 0.2535f,  92f, 32f, 36f, 0.08f, 0.19f, 0.07f, 0.18f,
                new Color(0.76f, 0.36f, 1.00f, 1f), new Color(0.92f, 0.68f, 1.00f, 1f), 1.20f, 2.55f, 1.15f, false),
            new WorkshopLightDef("RightTealPotion",  0.8005f, 0.2674f,  92f, 32f, 36f, 0.08f, 0.19f, 0.07f, 0.18f,
                new Color(0.24f, 0.88f, 0.90f, 1f), new Color(0.68f, 0.98f, 0.98f, 1f), 1.35f, 2.80f, 3.45f, false),
        };

        private Image[] _lampHalos, _flames, _stars;
        private Sprite _starSprite, _coinSprite;
        private float _switchTime;
        private CanvasGroup _packOpacity;
        private ScrollRect _batchScroll;
        private GridLayoutGroup _grid;
        private float _viewportWidth, _revealWidth;
        private int _opened, _totalCards, _newKinds;
        private long _gold;
        private readonly int[] _rarities = new int[5];

        internal void SetOpeningInputEnabled(bool value)
        {
            _openingEnabled = value;
            if (!value && Phase == CardPackAltarPhase.Tearing) CancelCommitAndRestoreStaged();
            if (Phase == CardPackAltarPhase.Staged) _tearHintText.gameObject.SetActive(value);
        }

        internal void SetOwnedCount(int count)
        {
            _ownedCount = count;
            _owned.gameObject.SetActive(count > 0);
            if (count > 0) _owned.text = After333Localization.Tf("pack.selected_count", count);
        }

        internal void BuildAtmosphere(RectTransform backdrop)
        {
            _lampHalos = new Image[WorkshopLights.Length];
            _flames = new Image[WorkshopLights.Length];
            for (var i = 0; i < WorkshopLights.Length; i++)
            {
                var light = WorkshopLights[i];
                var anchor = new Vector2(light.U, light.V);

                var halo = CreateImage(light.Name + "Halo", backdrop, anchor, anchor,
                    new Color(light.HaloColor.r, light.HaloColor.g, light.HaloColor.b, light.MinHaloAlpha));
                halo.raycastTarget = false;
                halo.sprite = _glowSprite;
                halo.rectTransform.sizeDelta = new Vector2(light.HaloSize, light.HaloSize);
                _lampHalos[i] = halo;

                var core = CreateImage(light.Name + "Glow", backdrop, anchor, anchor,
                    new Color(light.CoreColor.r, light.CoreColor.g, light.CoreColor.b, light.MinCoreAlpha));
                core.raycastTarget = false;
                core.sprite = _glowSprite;
                core.rectTransform.pivot = light.IsCandleFlame ? new Vector2(0.5f, 0.25f) : new Vector2(0.5f, 0.5f);
                core.rectTransform.sizeDelta = new Vector2(light.CoreW, light.CoreH);
                _flames[i] = core;
            }
            _stars = new Image[20];
            for (var i = 0; i < _stars.Length; i++)
            {
                var star = CreateImage("Mote", backdrop, Vector2.zero, Vector2.zero, Color.clear);
                star.raycastTarget = false;
                star.sprite = _starSprite;
                star.rectTransform.sizeDelta = Vector2.one * (5 + i % 4 * 2);
                _stars[i] = star;
            }
        }

        private void TickWorkshop(float dt)
        {
            if (_flames != null)
            {
                for (int i = 0; i < _flames.Length && i < WorkshopLights.Length; i++)
                {
                    var light = WorkshopLights[i];
                    var wave = 0.55f * Mathf.Sin(_ambientTime * light.Freq1 + light.Phase)
                             + 0.30f * Mathf.Sin(_ambientTime * light.Freq2 + light.Phase * 1.61f)
                             + 0.15f * ((Mathf.PerlinNoise(i * 3.17f, _ambientTime * 4.2f) - 0.5f) * 2f);
                    var unit = Mathf.Clamp01(0.5f + 0.5f * wave);

                    var halo = _lampHalos != null && i < _lampHalos.Length ? _lampHalos[i] : null;
                    if (halo != null)
                    {
                        var haloScale = Mathf.Lerp(0.93f, 1.09f, unit);
                        halo.rectTransform.localScale = new Vector3(haloScale, haloScale, 1f);
                        halo.color = new Color(light.HaloColor.r, light.HaloColor.g, light.HaloColor.b,
                            Mathf.Lerp(light.MinHaloAlpha, light.MaxHaloAlpha, unit));
                    }

                    var core = _flames[i];
                    if (core != null)
                    {
                        var rt = core.rectTransform;
                        if (light.IsCandleFlame)
                        {
                            var sway = Mathf.PerlinNoise(i * 2.71f + 9f, _ambientTime * 5.2f) - 0.5f;
                            rt.localScale = new Vector3(1f - sway * 0.16f, Mathf.Lerp(0.90f, 1.18f, unit), 1f);
                            rt.localEulerAngles = new Vector3(0f, 0f, sway * 11f);
                        }
                        else
                        {
                            var pulse = Mathf.Lerp(0.94f, 1.07f, unit);
                            rt.localScale = new Vector3(pulse, pulse, 1f);
                        }
                        core.color = new Color(light.CoreColor.r, light.CoreColor.g, light.CoreColor.b,
                            Mathf.Lerp(light.MinCoreAlpha, light.MaxCoreAlpha, unit));
                    }
                }
                for (int i = 0; i < _stars.Length; i++)
                {
                    var t = Mathf.Repeat(i * .317f + _ambientTime * (.08f + .013f * (i % 5)), 1f);
                    var p = new Vector2(.36f + Mathf.Repeat(i * .239f,.58f) + .015f * Mathf.Sin(i + 6f*t), .18f + .60f * t);
                    var star = _stars[i];
                    star.rectTransform.anchorMin = star.rectTransform.anchorMax = p;
                    star.color = new Color(1f, .91f, .66f, Mathf.Sin(t * Mathf.PI) * .72f);
                }
            }
            if (_switchTime > 0)
            {
                _switchTime = Phase == CardPackAltarPhase.Staged ? Mathf.Max(0f, _switchTime - dt) : 0f;
                var fade = Mathf.SmoothStep(0f, 1f, 1f - _switchTime / .2f);
                _packOpacity.alpha = fade;
                _packVisualRoot.localScale = Vector3.one * (.9f + .1f * fade);
            }
            bool idle = Phase == CardPackAltarPhase.Staged && _openingEnabled && _tutorialTearEnabled && _tearProgress < .01f;
            _guide.enabled = idle;
            if (idle)
            {
                float t = Mathf.Repeat(_ambientTime * .64f, 1.3f);
                _guide.rectTransform.anchoredPosition = new Vector2((t - .5f) * PackWidth, 0);
                _guide.color = new Color(1f,.92f,.54f,Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI));
            }
            if (Phase == CardPackAltarPhase.BatchSummary) ResizeBatchGrid();
            if (!IsRevealing) return;
            if (Mathf.Abs(_revealWidth - _revealStage.rect.width) > 1f) LayoutRevealSlots();
            foreach (var slot in _slots)
            {
                if (!slot.FaceRevealed || slot.Item == null || !slot.Item.IsNew || slot.NewAge >= 1f) continue;
                slot.NewAge = Mathf.Min(1f, slot.NewAge + dt * 1.45f);
                var t = slot.NewAge;
                slot.Ribbon.rectTransform.localScale = Vector3.one * (1f + .24f * Mathf.Sin(t * 2f * Mathf.PI) * (1f - t));
                slot.Spark.color = new Color(1f,.96f,.76f,1f - t);
                slot.Spark.rectTransform.anchoredPosition = new Vector2(-50f + 100f*t, 14f + 14f*Mathf.Sin(t*Mathf.PI));
            }
        }

        private void BindHold(GameObject target, Func<string> identity)
        {
            target.AddComponent<CardHoldPreview>().Configure(identity, owner =>
            {
                var id = identity();
                if (!string.IsNullOrEmpty(id)) PreviewRequested?.Invoke(owner, id);
            });
        }

        private static void AddTextShade(Text text)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.05f, .026f, .025f, .95f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void Fit(Text text, int min, int max)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = max;
        }

        private Image AddCoin(Transform parent, float x)
        {
            var coin = CreateImage("Gold", parent, new Vector2(x,.5f), new Vector2(x,.5f), Color.white);
            coin.sprite = _coinSprite;
            coin.rectTransform.sizeDelta = new Vector2(27, 27);
            coin.raycastTarget = false;
            return coin;
        }

        private void AddResultDetails(RevealSlot slot)
        {
            BindHold(slot.CardPivot.gameObject, () => IsRevealing && slot.FlipComplete ? slot.Item?.CardId : null);
            AddTextShade(slot.RarityText);
            AddTextShade(slot.StatusText);
            Fit(slot.StatusText, 15, 25);
            Fit(slot.RarityText, 13, 21);
            slot.Coin = AddCoin(slot.StatusText.transform, .28f);
            slot.Ribbon = CreateImage("NewRibbon", slot.StatusText.transform, new Vector2(.22f,.02f), new Vector2(.78f,.98f), Color.white);
            CardPackRoundedUiSprites.ApplyRoundedFill(slot.Ribbon, new Color(.59f,.18f,.06f,.96f));
            slot.Ribbon.raycastTarget = false;
            var text = CreateText("New", slot.Ribbon.transform, "NEW!", 24, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Color(1f,.93f,.45f));
            Fit(text, 15, 24);
            slot.Spark = CreateImage("Spark", slot.Ribbon.transform, Vector2.one*.5f, Vector2.one*.5f, Color.clear);
            slot.Spark.sprite = _starSprite;
            slot.Spark.raycastTarget = false;
            slot.Spark.rectTransform.sizeDelta = Vector2.one * 30f;
        }

        private void BuildSummary(IReadOnlyList<CardPackOpenedDisplayItem> items, int count, long gold)
        {
            _opened = count;
            _totalCards = 0;
            _gold = gold;
            Array.Clear(_rarities, 0, _rarities.Length);
            var fresh = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (items != null)
                foreach (var item in items)
                {
                    if (item == null) continue;
                    _totalCards++;
                    _rarities[(int)item.Rarity]++;
                    if (item.IsNew) fresh.Add(item.CardId);
                }
            _newKinds = fresh.Count;
            RefreshSummary();
        }

        private void RefreshSummary()
        {
            _batchHeaderText.text = After333Localization.Tf("pack.summary", _stagedSpec.DisplayName, _opened, _totalCards, _newKinds, _gold);
            var labels = new string[_rarities.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                var rarity = (CardRarity)i;
                var color = ColorUtility.ToHtmlStringRGB(CardPackVisualCatalog.RarityColor(rarity));
                labels[i] = $"<color=#{color}>{After333Localization.GetLocalizedRarity(rarity)} {_rarities[i]}</color>";
            }
            _batchSurplusText.text = string.Join("     ", labels);
        }

        private void BuildBatchFooter(RectTransform rt, CardPackOpenedDisplayItem sample, bool fresh, int count, long gold)
        {
            rt.GetComponent<Image>().raycastTarget = true;
            BindHold(rt.gameObject, () => Phase == CardPackAltarPhase.BatchSummary ? sample.CardId : null);
            var quantity = CreateText("Count", rt, $"×{count}", 24, TextAnchor.MiddleCenter,
                new Vector2(.02f,.012f),new Vector2(gold > 0 ? .43f : .98f,.15f),Color.white);
            Fit(quantity, 15, 24);
            if (gold > 0)
            {
                var reward = CreateText("Conversion",rt,$"+{gold}",22,TextAnchor.MiddleCenter,
                    new Vector2(.57f,.012f),new Vector2(.99f,.15f),new Color(1f,.85f,.28f));
                Fit(reward,14,22);
                AddCoin(reward.transform, -.12f);
            }
            if (fresh)
            {
                var badge = CreateImage("NewBadge", rt, new Vector2(.02f,.88f), new Vector2(.43f,.995f), Color.white);
                CardPackRoundedUiSprites.ApplyRoundedFill(badge,new Color(.59f,.18f,.06f,1f));
                badge.raycastTarget = false;
                Fit(CreateText("New",badge.transform,"NEW!",20,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,
                    new Color(1f,.93f,.45f)),13,20);
            }
        }

        private void SetupBatchScroll(ScrollRect scroll, GridLayoutGroup grid)
        {
            _batchScroll = scroll;
            _grid = grid;
            _batchSurplusText.supportRichText = true;
            Fit(_batchHeaderText, 17, 28);
            Fit(_batchSurplusText, 15, 23);
            var track = CreateImage("Track", _batchStage, new Vector2(.974f,.035f), new Vector2(.986f,.79f),new Color(.06f,.04f,.03f,.82f));
            var handle = CreateImage("Thumb",track.transform,Vector2.zero,Vector2.one,Color.white);
            CardPackRoundedUiSprites.ApplyRoundedFill(handle,new Color(.79f,.58f,.31f));
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.targetGraphic = handle;
            bar.handleRect = handle.rectTransform;
            bar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        private void ResizeBatchGrid()
        {
            var width = _batchScroll.viewport.rect.width;
            if (width < 1 || Mathf.Abs(width - _viewportWidth) < .5f) return;
            _viewportWidth = width;
            int columns = width >= 1064 ? 5 : width >= 800 ? 4 : 3;
            _grid.constraintCount = columns;
            float cell = Mathf.Floor((width - _grid.padding.horizontal - _grid.spacing.x*(columns-1)) / columns);
            _grid.cellSize = new Vector2(Mathf.Min(222f,cell), 256f);
        }
    }
}
