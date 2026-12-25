using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    public sealed partial class BattleMulliganOverlayPresenter
    {
        [Header("Opening Hand Animation")]
        [SerializeField] private bool _dealOpeningHand = true;
        [SerializeField, Min(0.1f)] private float _openingCardFlightSeconds = 0.48f;
        [SerializeField, Min(0f)] private float _openingCardStaggerSeconds = 0.13f;

        private static readonly Color32 FirstBadgeOutline = new Color32(18, 10, 4, 255);
        private static readonly Color32 FirstBadgeRimMain = new Color32(232, 184, 58, 255);
        private static readonly Color32 FirstBadgeRimHighlight = new Color32(255, 238, 152, 255);
        private static readonly Color32 FirstBadgeRimShadow = new Color32(146, 98, 22, 255);
        private static readonly Color32 FirstBadgeInnerTrench = new Color32(66, 42, 10, 246);
        private static readonly Color32 FirstBadgeRivet = new Color32(255, 242, 174, 255);
        private static readonly Color32 FirstBadgeFillTop = new Color32(108, 74, 18, 242);
        private static readonly Color32 FirstBadgeFillBottom = new Color32(62, 39, 9, 246);
        private static readonly Color FirstBadgeTextColor = new Color(1f, 0.96f, 0.76f, 1f);

        private static readonly Color32 SecondBadgeOutline = new Color32(4, 12, 17, 255);
        private static readonly Color32 SecondBadgeRimMain = new Color32(54, 214, 214, 255);
        private static readonly Color32 SecondBadgeRimHighlight = new Color32(148, 248, 245, 255);
        private static readonly Color32 SecondBadgeRimShadow = new Color32(24, 118, 132, 255);
        private static readonly Color32 SecondBadgeInnerTrench = new Color32(10, 44, 54, 246);
        private static readonly Color32 SecondBadgeRivet = new Color32(118, 246, 242, 255);
        private static readonly Color32 SecondBadgeFillTop = new Color32(16, 66, 78, 242);
        private static readonly Color32 SecondBadgeFillBottom = new Color32(8, 34, 44, 246);
        private static readonly Color SecondBadgeTextColor = new Color(0.84f, 0.98f, 0.99f, 1f);

        private RectTransform _designRoot;
        private RectTransform _drawSourceRect;
        private Sprite _drawCardBack;
        private Image _turnOrderBadgeFrame;
        private Text _instructionText;
        private Text _holdHintText;
        private Text _turnOrderText;
        private RectTransform[] _keepAuras;
        private RectTransform[] _replaceCrosses;
        private Text[] _replaceLabels;
        private CanvasGroup[] _cardVisualGroups;
        private CanvasGroup[] _auraGroups;
        private Image[] _dealGhosts;
        private int[] _dealSlotIndices = Array.Empty<int>();
        private int[] _pendingReplacementSlots = Array.Empty<int>();
        private Vector2[] _dealStarts;
        private Vector2[] _dealTargets;
        private Vector2[] _dealStartSizes;
        private Vector2[] _dealEndSizes;
        private Coroutine _openingDeal;
        private bool _isDealingOpeningHand;
        private bool _isDealingReplacementHand;
        private bool _finalResultPending;
        private bool _designApplied;
        private Vector2 _designCanvasSize;
        private Rect _designSafeArea;
        private int _designCardCount;
        private float _designScale = 1f;
        private static Sprite s_frameSprite;
        private static Sprite s_firstBadgeSprite;
        private static Sprite s_secondBadgeSprite;

        public bool IsDealingOpeningHand => _isDealingOpeningHand;
        public bool IsDealingReplacementHand => _isDealingReplacementHand;
        private bool IsDealingCards => _isDealingOpeningHand || _isDealingReplacementHand;

        public void ConfigureDrawSource(RectTransform source, Sprite cardBack)
        {
            _drawSourceRect = source;
            _drawCardBack = cardBack;
        }

        // Upgrade the existing serialized UI in place; the authored scene references remain valid.
        public void ApplyPresentationDesign()
        {
            ApplyCanvasSortingOrder();
            if (_canvas == null) return;
            if (_designRoot == null)
                _designRoot = transform.Find("CenterPanel") as RectTransform;
            if (_designRoot == null) return;

            if (!_designApplied)
            {
                var dimmer = transform.Find("Dimmer")?.GetComponent<UnityEngine.UI.Image>();
                if (dimmer != null) dimmer.color = new Color(0.015f, 0.025f, 0.045f, 0.78f);
                var panel = _designRoot.GetComponent<UnityEngine.UI.Image>();
                if (panel != null) { panel.color = Color.clear; panel.raycastTarget = false; }

                var plate = EnsureDesignImage(_designRoot, "HeaderPlate");
                plate.sprite = Resources.Load<Sprite>("Project333/StartScene/PixelMenuButton");
                plate.type = UnityEngine.UI.Image.Type.Sliced;
                plate.color = new Color(0.42f, 0.61f, 0.65f, 0.96f);
                if (_titleText != null) _titleText.transform.SetParent(plate.transform, false);

                _turnOrderBadgeFrame = EnsureDesignImage(_designRoot, "TurnOrderBadgeFrame");
                _turnOrderBadgeFrame.type = UnityEngine.UI.Image.Type.Sliced;
                _turnOrderBadgeFrame.pixelsPerUnitMultiplier = 0.5f;
                _turnOrderBadgeFrame.color = Color.white;
                var legacyBadge = _designRoot.Find("TurnOrderBadge");
                if (legacyBadge != null) legacyBadge.SetParent(_turnOrderBadgeFrame.transform, false);
                _turnOrderText = EnsureDesignText(_turnOrderBadgeFrame.rectTransform, "TurnOrderBadge", 24);
                _turnOrderText.horizontalOverflow = HorizontalWrapMode.Overflow;
                _turnOrderText.verticalOverflow = VerticalWrapMode.Overflow;

                _instructionText = EnsureDesignText(_designRoot, "InstructionText", 27);
                _instructionText.text = After333Localization.T("battle.mulligan_choose");
                _instructionText.color = new Color(1f, 0.87f, 0.48f, 1f);

                _holdHintText = EnsureDesignText(_designRoot, "HoldHintText", 20);
                _holdHintText.text = After333Localization.T("battle.mulligan_hold_hint");
                _holdHintText.color = new Color(0.82f, 0.90f, 0.92f, 0.92f);

                StyleDesignText(_titleText, 44, new Color(1f, 0.93f, 0.70f, 1f));
                StyleDesignText(_statusText, 22, new Color(0.78f, 0.85f, 0.87f, 1f));
                StyleDesignText(_confirmButtonText, 30, new Color(1f, 0.94f, 0.76f, 1f));
                if (_confirmButton != null)
                {
                    var image = _confirmButton.GetComponent<UnityEngine.UI.Image>();
                    if (image != null)
                    {
                        image.sprite = Resources.Load<Sprite>("Project333/StartScene/PixelMenuButton");
                        image.type = UnityEngine.UI.Image.Type.Sliced;
                        image.color = new Color(0.46f, 0.84f, 0.80f, 1f);
                    }
                    var colors = _confirmButton.colors;
                    colors.normalColor = Color.white;
                    colors.highlightedColor = new Color(1f, 1f, 0.86f, 1f);
                    colors.pressedColor = new Color(0.67f, 0.83f, 0.79f, 1f);
                    colors.selectedColor = colors.normalColor;
                    colors.disabledColor = new Color(0.48f, 0.57f, 0.58f, 0.85f);
                    _confirmButton.colors = colors;
                }

                var count = _cardButtons.Length;
                _keepAuras = new RectTransform[count];
                _replaceCrosses = new RectTransform[count];
                _replaceLabels = new Text[count];
                _cardVisualGroups = new CanvasGroup[count];
                _auraGroups = new CanvasGroup[count];
                for (var i = 0; i < count; i++)
                {
                    var card = _cardButtons[i]?.transform as RectTransform;
                    if (card == null) continue;
                    var layout = card.parent.GetComponent<HorizontalLayoutGroup>();
                    if (layout != null) layout.enabled = false;
                    _cardVisualGroups[i] = card.GetComponent<CanvasGroup>();
                    if (_cardVisualGroups[i] == null) _cardVisualGroups[i] = card.gameObject.AddComponent<CanvasGroup>();
                    var backing = card.GetComponent<UnityEngine.UI.Image>();
                    if (backing != null) backing.color = Color.clear;
                    _cardButtons[i].transition = UnityEngine.UI.Selectable.Transition.None;
                    _keepAuras[i] = EnsureDesignRect(card, "KeepAura");
                    _keepAuras[i].SetAsFirstSibling();
                    _auraGroups[i] = _keepAuras[i].GetComponent<CanvasGroup>();
                    if (_auraGroups[i] == null) _auraGroups[i] = _keepAuras[i].gameObject.AddComponent<CanvasGroup>();
                    _auraGroups[i].blocksRaycasts = false;
                    for (var layer = 0; layer < 7; layer++)
                    {
                        var glow = EnsureDesignImage(_keepAuras[i], "Glow_" + layer);
                        glow.sprite = FrameSprite;
                        glow.type = UnityEngine.UI.Image.Type.Sliced;
                        glow.color = layer == 6
                            ? new Color(0.60f, 1f, 0.34f, 0.92f)
                            : new Color(0.24f, 1f, 0.14f, 0.04f + layer * 0.035f);
                        StretchDesignRect(glow.rectTransform, -(layer == 6 ? 2f : 18f - layer * 3f));
                    }
                    var overlay = GetAt(_selectionOverlays, i);
                    if (overlay != null) overlay.color = new Color(0.19f, 0.015f, 0.02f, 0.14f);
                    _replaceCrosses[i] = EnsureDesignRect(card, "ReplaceCross");
                    var replaceMark = EnsureDesignImage(_replaceCrosses[i], "ReplaceMark");
                    replaceMark.sprite = Resources.Load<Sprite>("Project333/UI/MulliganReplaceMark");
                    replaceMark.preserveAspect = true;
                    replaceMark.color = Color.white;
                    replaceMark.gameObject.SetActive(replaceMark.sprite != null);
                    // Keep the old geometry solely as an asset-missing fallback.
                    for (var line = 0; line < 2; line++)
                    {
                        var shadow = EnsureDesignImage(_replaceCrosses[i], "Shadow_" + line);
                        var stroke = EnsureDesignImage(_replaceCrosses[i], "Stroke_" + line);
                        shadow.color = new Color(0.24f, 0.015f, 0.018f, 0.93f);
                        stroke.color = new Color(0.98f, 0.16f, 0.13f, 0.98f);
                        shadow.gameObject.SetActive(replaceMark.sprite == null);
                        stroke.gameObject.SetActive(replaceMark.sprite == null);
                    }
                    _replaceCrosses[i].Find("Shadow_0").SetSiblingIndex(0);
                    _replaceCrosses[i].Find("Shadow_1").SetSiblingIndex(1);
                    replaceMark.transform.SetAsLastSibling();

                    _replaceLabels[i] = EnsureDesignText(card, "ReplaceLabel", 28);
                    _replaceLabels[i].text = After333Localization.T("battle.mulligan_replace");
                    _replaceLabels[i].color = new Color(1f, 0.43f, 0.36f, 1f);
                    _replaceCrosses[i].SetAsLastSibling();
                    _replaceLabels[i].transform.SetAsLastSibling();
                }
                _designApplied = true;
            }
            RefreshPresentationLayout(force: true);
            RefreshSelectionVisuals();
        }

        private void RefreshPresentationLayout(bool force = false)
        {
            if (!_designApplied || _canvas == null || _designRoot == null) return;
            var canvasRect = _canvas.transform as RectTransform;
            var size = canvasRect.rect.size;
            var safe = Screen.safeArea;
            var count = Mathf.Max(1, Mathf.Min(_cardButtons.Length, _displayCardIds.Count > 0 ? _displayCardIds.Count : 3));
            if (!force && size == _designCanvasSize && safe == _designSafeArea && count == _designCardCount) return;
            if (IsDealingCards) CancelOpeningDeal();
            _designCanvasSize = size;
            _designSafeArea = safe;
            _designCardCount = count;
            var screenSize = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            _designRoot.anchorMin = new Vector2(safe.xMin / screenSize.x, safe.yMin / screenSize.y);
            _designRoot.anchorMax = new Vector2(safe.xMax / screenSize.x, safe.yMax / screenSize.y);
            _designRoot.pivot = new Vector2(0.5f, 0.5f);
            _designRoot.offsetMin = new Vector2(30f, 20f);
            _designRoot.offsetMax = new Vector2(-30f, -20f);
            var available = _designRoot.rect.size;
            var scale = Mathf.Clamp(available.y / 980f, 0.55f, 1f);
            _designScale = scale;
            SetDesignRect(_designRoot.Find("HeaderPlate") as RectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -122f * scale), new Vector2(560f, 82f) * scale);
            if (_titleText != null) StretchDesignRect(_titleText.rectTransform, 10f);
            SetDesignRect(_instructionText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -242f * scale), new Vector2(Mathf.Min(available.x - 40f, 1080f * scale), 40f * scale));
            if (_holdHintText != null) SetDesignRect(_holdHintText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -282f * scale), new Vector2(Mathf.Min(available.x - 40f, 1140f * scale), 34f * scale));
            if (_statusText != null) SetDesignRect(_statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 148f * scale), new Vector2(Mathf.Min(available.x - 40f, 1260f), 40f * scale));
            if (_confirmButton != null) SetDesignRect(_confirmButton.transform as RectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 76f * scale), new Vector2(320f, 84f) * scale);
            if (_confirmButtonText != null) StretchDesignRect(_confirmButtonText.rectTransform, 10f);
            // Space the visible hand, preserving unused authored card slots.
            var spacing = Mathf.Min(64f * scale, available.x * 0.036f);
            var height = Mathf.Min(480f * scale, available.y - 540f * scale);
            var width = Mathf.Min(height * (2f / 3f), (available.x - (count - 1) * spacing - 130f * scale) / count);
            height = Mathf.Min(height, width * 1.5f);
            for (var i = 0; i < _cardButtons.Length; i++)
            {
                var card = _cardButtons[i]?.transform as RectTransform;
                if (card == null) continue;
                var row = card.parent as RectTransform;
                SetDesignRect(row, new Vector2(0.5f, 0.5f), new Vector2(0f, -42f * scale), new Vector2(available.x, height));
                SetDesignRect(card, new Vector2(0.5f, 0.5f), new Vector2((i - (count - 1) * 0.5f) * (width + spacing), 0f), new Vector2(width, height));
            }
            if (_titleText != null) _titleText.fontSize = Mathf.RoundToInt(44f * scale);
            _instructionText.fontSize = Mathf.RoundToInt(27f * scale);
            if (_holdHintText != null) _holdHintText.fontSize = Mathf.RoundToInt(20f * scale);
            if (_turnOrderText != null) _turnOrderText.fontSize = Mathf.RoundToInt(24f * scale);
            if (_statusText != null) _statusText.fontSize = Mathf.RoundToInt(22f * scale);
            if (_confirmButtonText != null) _confirmButtonText.fontSize = Mathf.RoundToInt(30f * scale);
            RefreshTurnOrderBadge();
            RefreshInstructionAndHoldHint();
            Canvas.ForceUpdateCanvases();
            RefreshDecorationLayouts();
            if (_sessionActive) SetSelectionInteractable(!_confirmationSent && !_hasReceivedConfirmedHand);
        }

        private void RefreshDecorationLayouts()
        {
            if (!_designApplied) return;
            for (var i = 0; i < _cardButtons.Length; i++)
            {
                var artwork = GetAt(_cardArtworkImages, i);
                if (artwork == null || _keepAuras[i] == null) continue;
                var rendered = Hand.HandCardStatOverlayLayout.CalculateRenderedSpriteRect(artwork);
                var parent = _cardButtons[i].transform as RectTransform;
                var center = (Vector2)parent.InverseTransformPoint(artwork.rectTransform.TransformPoint(rendered.center));
                SetDesignRect(_keepAuras[i], new Vector2(0.5f, 0.5f), center, rendered.size);
                SetDesignRect(_replaceCrosses[i], new Vector2(0.5f, 0.5f), center, rendered.size);
                var mark = _replaceCrosses[i].Find("ReplaceMark") as RectTransform;
                SetDesignRect(mark, new Vector2(0.5f, 0.5f), Vector2.zero, rendered.size * 0.90f);
                var dx = rendered.width * 0.74f;
                var dy = rendered.height * 0.74f;
                var length = Mathf.Sqrt(dx * dx + dy * dy);
                var angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                var thickness = Mathf.Max(12f, rendered.width * 0.058f);
                for (var line = 0; line < 2; line++)
                {
                    var shadow = _replaceCrosses[i].Find("Shadow_" + line) as RectTransform;
                    var stroke = _replaceCrosses[i].Find("Stroke_" + line) as RectTransform;
                    SetDesignRect(shadow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(length + 6f, thickness + 8f));
                    SetDesignRect(stroke, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(length, thickness));
                    shadow.localRotation = stroke.localRotation = Quaternion.Euler(0, 0, line == 0 ? angle : -angle);
                }
                SetDesignRect(_replaceLabels[i].rectTransform, new Vector2(0.5f, 0.5f), center + new Vector2(0, -rendered.height * 0.5f - 32f), new Vector2(rendered.width, 42f));
            }
        }

        private void RefreshDesignSelection(int slot, bool hasCard, bool selected)
        {
            if (!_designApplied || slot >= _keepAuras.Length) return;
            var choosing = !_hasReceivedConfirmedHand && !_isShowingFinalResult;
            if (_keepAuras[slot] != null) _keepAuras[slot].gameObject.SetActive(hasCard && choosing && !selected && !_confirmationSent);
            if (_replaceCrosses[slot] != null) _replaceCrosses[slot].gameObject.SetActive(hasCard && choosing && selected);
            if (_replaceLabels[slot] != null) _replaceLabels[slot].gameObject.SetActive(hasCard && choosing && selected);
        }

        private void RefreshTurnOrderBadge()
        {
            if (!_designApplied) return;
            if (_turnOrderText != null)
            {
                _turnOrderText.text = After333Localization.T(_isLocalFirstPlayer ? "battle.mulligan_first" : "battle.mulligan_second");
                _turnOrderText.color = _isLocalFirstPlayer ? FirstBadgeTextColor : SecondBadgeTextColor;
            }

            if (_turnOrderBadgeFrame != null)
            {
                _turnOrderBadgeFrame.sprite = _isLocalFirstPlayer ? FirstBadgeSprite : SecondBadgeSprite;
                _turnOrderBadgeFrame.color = Color.white;
            }

            UpdateTurnOrderBadgeSize();
        }

        private void UpdateTurnOrderBadgeSize()
        {
            if (_turnOrderBadgeFrame == null || _turnOrderText == null) return;
            var scale = _designScale > 0f ? _designScale : 1f;
            var badgeHeight = 44f * scale;
            var horizontalInset = 14f * scale;
            var verticalInset = 4f * scale;
            var settings = _turnOrderText.GetGenerationSettings(Vector2.zero);
            settings.fontSize = Mathf.Max(1, _turnOrderText.fontSize);
            settings.resizeTextForBestFit = false;
            var generator = new TextGenerator();
            var ppu = _turnOrderText.pixelsPerUnit > 0f ? _turnOrderText.pixelsPerUnit : 1f;
            var textWidth = generator.GetPreferredWidth(_turnOrderText.text ?? string.Empty, settings) / ppu;
            var badgeWidth = Mathf.Clamp(
                Mathf.Ceil(textWidth) + horizontalInset * 2f + 22f * scale,
                136f * scale,
                360f * scale);
            SetDesignRect(_turnOrderBadgeFrame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -193f * scale), new Vector2(badgeWidth, badgeHeight));
            var textRect = _turnOrderText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(horizontalInset, verticalInset);
            textRect.offsetMax = new Vector2(-horizontalInset, -verticalInset);
        }

        private void RefreshInstructionAndHoldHint()
        {
            if (!_designApplied) return;
            if (_instructionText != null)
            {
                _instructionText.text = After333Localization.T(_hasReceivedConfirmedHand
                    ? (_isShowingFinalResult ? "battle.mulligan_battle_ready" : "battle.mulligan_replaced")
                    : "battle.mulligan_choose");
            }

            if (_holdHintText != null)
            {
                var showHoldHint = !_hasReceivedConfirmedHand && !_isShowingFinalResult;
                _holdHintText.gameObject.SetActive(showHoldHint);
                _holdHintText.text = After333Localization.T("battle.mulligan_hold_hint");
            }
        }

        private void AnimateKeepAuras()
        {
            if (!_designApplied || !_sessionActive || IsDealingCards) return;
            var alpha = 0.84f + Mathf.Sin(Time.unscaledTime * 2.7f) * 0.13f;
            for (var i = 0; i < _auraGroups.Length; i++) if (_auraGroups[i] != null) _auraGroups[i].alpha = alpha;
        }

        private void HidePendingReplacementSlots()
        {
            var slots = new List<int>(_selectedSlotIndices.Count);
            for (var slot = 0; slot < _openingHandCardIds.Count; slot++)
                if (_selectedSlotIndices.Contains(slot)) slots.Add(slot);
            _pendingReplacementSlots = slots.ToArray();
            ApplyPendingReplacementVisibility();
        }

        private void ApplyPendingReplacementVisibility()
        {
            if (!_confirmationSent || _hasReceivedConfirmedHand || _cardVisualGroups == null) return;
            foreach (var slot in _pendingReplacementSlots)
            {
                if (slot >= 0 && slot < _cardVisualGroups.Length && _cardVisualGroups[slot] != null)
                    _cardVisualGroups[slot].alpha = 0f;
            }
        }

        private void RestorePendingReplacementSlots()
        {
            _pendingReplacementSlots = Array.Empty<int>();
            if (_cardVisualGroups != null)
                foreach (var group in _cardVisualGroups) if (group != null) group.alpha = 1f;
        }

        private void StartOpeningDeal()
        {
            if (!_dealOpeningHand || _openingHandCardIds.Count == 0) return;
            var slots = new int[_openingHandCardIds.Count];
            for (var i = 0; i < slots.Length; i++) slots[i] = i;
            StartCardDeal(slots, replacement: false);
        }

        private void StartCardDeal(IReadOnlyList<int> slots, bool replacement)
        {
            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled || !_designApplied || slots == null || slots.Count == 0) return;
            CancelOpeningDeal();
            Canvas.ForceUpdateCanvases();
            RefreshPresentationLayout();
            var count = slots.Count;
            _dealGhosts = new Image[count];
            _dealSlotIndices = new int[count];
            _dealStarts = new Vector2[count]; _dealTargets = new Vector2[count];
            _dealStartSizes = new Vector2[count]; _dealEndSizes = new Vector2[count];
            var canvasRect = _canvas.transform as RectTransform;
            var targetCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            for (var i = 0; i < count; i++)
            {
                var slot = slots[i];
                _dealSlotIndices[i] = slot;
                if (slot < 0 || slot >= _cardButtons.Length || _cardButtons[slot] == null) continue;
                var artwork = GetAt(_cardArtworkImages, slot);
                var target = artwork != null ? artwork.rectTransform : _cardButtons[slot].transform as RectTransform;
                var rendered = artwork != null ? Hand.HandCardStatOverlayLayout.CalculateRenderedSpriteRect(artwork) : target.rect;
                var targetScreen = RectTransformUtility.WorldToScreenPoint(targetCamera, target.TransformPoint(rendered.center));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, targetScreen, targetCamera, out _dealTargets[i]);
                var sourceScreen = new Vector2(Screen.safeArea.xMax - 75f, Screen.safeArea.yMin + 95f);
                var startSize = new Vector2(100f, 133f);
                if (_drawSourceRect != null)
                {
                    var sourceCanvas = _drawSourceRect.GetComponentInParent<Canvas>();
                    var sourceCamera = sourceCanvas == null || sourceCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : sourceCanvas.worldCamera;
                    sourceScreen = RectTransformUtility.WorldToScreenPoint(sourceCamera, _drawSourceRect.TransformPoint(_drawSourceRect.rect.center));
                    var minScreen = RectTransformUtility.WorldToScreenPoint(sourceCamera, _drawSourceRect.TransformPoint(_drawSourceRect.rect.min));
                    var maxScreen = RectTransformUtility.WorldToScreenPoint(sourceCamera, _drawSourceRect.TransformPoint(_drawSourceRect.rect.max));
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, minScreen, targetCamera, out var minLocal);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, maxScreen, targetCamera, out var maxLocal);
                    startSize = new Vector2(Mathf.Abs(maxLocal.x - minLocal.x), Mathf.Abs(maxLocal.y - minLocal.y));
                }
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sourceScreen, targetCamera, out _dealStarts[i]);
                _dealStartSizes[i] = startSize;
                _dealEndSizes[i] = rendered.size * (Vector2)target.lossyScale / (Vector2)canvasRect.lossyScale;
                var ghost = EnsureDesignImage(canvasRect, "DrawingCard_" + i.ToString("00"));
                ghost.sprite = _drawCardBack != null ? _drawCardBack : Resources.Load<Sprite>("Project333/CardArtwork/OpponentCardBack");
                ghost.preserveAspect = true;
                ghost.color = Color.white;
                ghost.transform.SetAsLastSibling();
                _dealGhosts[i] = ghost;
                if (_cardVisualGroups[slot] != null) _cardVisualGroups[slot].alpha = 0f;
            }
            _isDealingOpeningHand = !replacement;
            _isDealingReplacementHand = replacement;
            SetSelectionInteractable(false);
            SetStatus(replacement ? string.Empty : After333Localization.T("battle.mulligan_drawing"));
            _openingDeal = StartCoroutine(DealOpeningHand());
        }

        private IEnumerator DealOpeningHand()
        {
            var elapsed = 0f;
            while (!UpdateOpeningDeal(elapsed))
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            var replacement = _isDealingReplacementHand;
            _openingDeal = null;
            CancelOpeningDeal();
            if (!_sessionActive) yield break;
            if (replacement && !_isShowingFinalResult)
                SetStatus(After333Localization.T("battle.mulligan_waiting"));
            if (!_confirmationSent && !_hasReceivedConfirmedHand)
            {
                SetSelectionInteractable(true);
                UpdateSelectionStatus();
            }
            RefreshSelectionVisuals();
        }

        private bool UpdateOpeningDeal(float elapsedSeconds)
        {
            if (!IsDealingCards || _dealGhosts == null) return true;
            var allLanded = true;
            for (var i = 0; i < _dealGhosts.Length; i++)
            {
                var ghost = _dealGhosts[i];
                if (ghost == null) continue;
                var slot = _dealSlotIndices[i];
                var localTime = elapsedSeconds - i * Mathf.Max(0f, _openingCardStaggerSeconds);
                var t = Mathf.Clamp01(localTime / Mathf.Max(0.1f, _openingCardFlightSeconds));
                if (t < 1f) allLanded = false;
                ghost.gameObject.SetActive(localTime >= 0f && t < 1f);
                if (t >= 1f) { if (_cardVisualGroups[slot] != null) _cardVisualGroups[slot].alpha = 1f; continue; }
                var ease = 1f - Mathf.Pow(1f - t, 3f);
                var position = Vector2.Lerp(_dealStarts[i], _dealTargets[i], ease);
                position.y += Mathf.Sin(t * Mathf.PI) * 90f;
                SetDesignRect(ghost.rectTransform, new Vector2(0.5f, 0.5f), position, Vector2.Lerp(_dealStartSizes[i], _dealEndSizes[i], ease));
                ghost.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-18f, 0f, ease));
                var flip = Mathf.InverseLerp(0.48f, 0.82f, t);
                ghost.rectTransform.localScale = new Vector3(Mathf.Max(0.035f, Mathf.Abs(1f - flip * 2f)), 1f, 1f);
                if (flip >= 0.5f) ghost.sprite = GetAt(_cardArtworkImages, slot)?.sprite;
            }
            return allLanded;
        }

        private void CancelOpeningDeal()
        {
            CancelCardDeal(finishPendingFinalResult: true);
        }

        private void CancelCardDeal(bool finishPendingFinalResult)
        {
            var wasDealing = IsDealingCards;
            var wasReplacement = _isDealingReplacementHand;
            if (_openingDeal != null) { StopCoroutine(_openingDeal); _openingDeal = null; }
            _isDealingOpeningHand = false;
            _isDealingReplacementHand = false;
            if (_cardVisualGroups != null) foreach (var group in _cardVisualGroups) if (group != null) group.alpha = 1f;
            if (_dealGhosts != null)
            {
                foreach (var ghost in _dealGhosts)
                {
                    if (ghost == null) continue;
                    ghost.gameObject.SetActive(false);
                    if (UnityEngine.Application.isPlaying) Destroy(ghost.gameObject);
                    else DestroyImmediate(ghost.gameObject);
                }
            }
            _dealGhosts = null;
            _dealSlotIndices = Array.Empty<int>();
            if (wasDealing && _sessionActive && !_confirmationSent && !_hasReceivedConfirmedHand && !_isShowingFinalResult)
                UpdateSelectionStatus();
            if (wasReplacement && _sessionActive && !_finalResultPending && !_isShowingFinalResult)
                SetStatus(After333Localization.T("battle.mulligan_waiting"));
            if (finishPendingFinalResult && _finalResultPending && isActiveAndEnabled)
                BeginFinalResultDisplay();
        }

        private void OnDisable()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            CancelCardDeal(finishPendingFinalResult: false);
            if (_resultSequence != null)
            {
                StopCoroutine(_resultSequence);
                _resultSequence = null;
                _isShowingFinalResult = false;
                _finalResultPending = _sessionActive && _hasReceivedConfirmedHand;
            }
        }

        private static Image EnsureDesignImage(RectTransform parent, string name)
        {
            var found = parent.Find(name);
            var image = found == null ? null : found.GetComponent<UnityEngine.UI.Image>();
            if (image == null)
            {
                var child = found != null ? found.gameObject : new GameObject(name, typeof(RectTransform));
                child.transform.SetParent(parent, false);
                child.layer = parent.gameObject.layer;
                image = child.GetComponent<UnityEngine.UI.Image>();
                if (image == null) image = child.AddComponent<UnityEngine.UI.Image>();
            }
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform EnsureDesignRect(RectTransform parent, string name)
        {
            var found = parent.Find(name) as RectTransform;
            if (found != null) return found;
            var child = new GameObject(name, typeof(RectTransform));
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return child.GetComponent<RectTransform>();
        }

        private static Text EnsureDesignText(RectTransform parent, string name, int size)
        {
            var rect = EnsureDesignRect(parent, name);
            var text = rect.GetComponent<UnityEngine.UI.Text>();
            if (text == null) text = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            StyleDesignText(text, size, Color.white);
            return text;
        }

        private static void StyleDesignText(Text text, int size, Color color)
        {
            if (text == null) return;
            text.font = ResolveKoreanFont(); text.fontSize = size; text.fontStyle = FontStyle.Normal;
            text.alignment = TextAnchor.MiddleCenter; text.color = color; text.raycastTarget = false;
            text.supportRichText = false; text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            var outline = text.GetComponent<UnityEngine.UI.Outline>();
            if (outline == null) outline = text.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.015f, 0.025f, 0.035f, 0.95f);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private static void SetDesignRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }

        private static void StretchDesignRect(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset); rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static Sprite FirstBadgeSprite
        {
            get
            {
                if (s_firstBadgeSprite != null) return s_firstBadgeSprite;
                s_firstBadgeSprite = BuildTurnOrderBadgeSprite(
                    "MulliganTurnOrderBadge_First",
                    FirstBadgeOutline,
                    FirstBadgeRimMain,
                    FirstBadgeRimHighlight,
                    FirstBadgeRimShadow,
                    FirstBadgeInnerTrench,
                    FirstBadgeRivet,
                    FirstBadgeFillTop,
                    FirstBadgeFillBottom);
                return s_firstBadgeSprite;
            }
        }

        private static Sprite SecondBadgeSprite
        {
            get
            {
                if (s_secondBadgeSprite != null) return s_secondBadgeSprite;
                s_secondBadgeSprite = BuildTurnOrderBadgeSprite(
                    "MulliganTurnOrderBadge_Second",
                    SecondBadgeOutline,
                    SecondBadgeRimMain,
                    SecondBadgeRimHighlight,
                    SecondBadgeRimShadow,
                    SecondBadgeInnerTrench,
                    SecondBadgeRivet,
                    SecondBadgeFillTop,
                    SecondBadgeFillBottom);
                return s_secondBadgeSprite;
            }
        }

        private static Sprite BuildTurnOrderBadgeSprite(
            string spriteName,
            Color32 outline,
            Color32 rimMain,
            Color32 rimHighlight,
            Color32 rimShadow,
            Color32 innerTrench,
            Color32 rivet,
            Color32 fillTop,
            Color32 fillBottom)
        {
            const int size = 17;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = spriteName + "_Tex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var clear = new Color32(0, 0, 0, 0);
            for (var y = 0; y < size; y++)
            {
                var verticalT = (float)y / (size - 1);
                var fillRow = Color32.Lerp(fillBottom, fillTop, verticalT);
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Min(x, size - 1 - x);
                    var dy = Mathf.Min(y, size - 1 - y);
                    var corner = dx + dy;

                    Color32 px;
                    if (corner < 2)
                    {
                        px = clear;
                    }
                    else if (corner == 2 || dx == 0 || dy == 0)
                    {
                        px = outline;
                    }
                    else if (corner == 3 || dx == 1 || dy == 1)
                    {
                        if (y == size - 2) px = rimHighlight;
                        else if (y == 1) px = rimShadow;
                        else px = rimMain;
                    }
                    else if (corner == 4 || dx == 2 || dy == 2)
                    {
                        px = innerTrench;
                    }
                    else if (dx == 3 && dy == 3)
                    {
                        px = rivet;
                    }
                    else
                    {
                        px = fillRow;
                    }

                    texture.SetPixel(x, y, px);
                }
            }

            texture.Apply(false, true);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(5f, 5f, 5f, 5f));
            sprite.name = spriteName;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite FrameSprite
        {
            get
            {
                if (s_frameSprite != null) return s_frameSprite;
                const int size = 32;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "MulliganPixelFrame", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[size * size];
                for (var y = 0; y < size; y++) for (var x = 0; x < size; x++)
                {
                    var outer = x + y >= 3 && (size - 1 - x) + y >= 3 && x + (size - 1 - y) >= 3 && (size - 1 - x) + (size - 1 - y) >= 3;
                    var edge = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                    pixels[y * size + x] = outer && edge ? Color.white : Color.clear;
                }
                texture.SetPixels(pixels); texture.Apply(false, true);
                s_frameSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
                return s_frameSprite;
            }
        }
    }
}
