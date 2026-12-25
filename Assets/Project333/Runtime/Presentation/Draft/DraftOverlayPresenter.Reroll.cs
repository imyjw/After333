using Project333.Runtime.Domain.Draft;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Draft
{
    // 2026-12-12 (CC-20261212-01) deck-building offer reroll button (user decisions):
    // - Replaces the "스크롤해서 전체 목록 보기" hint under the current-deck panel.
    // - Icon (pixel refresh tile, Resources/Project333/UI/DeckBuildingRerollIcon) + "리롤 n/3" text.
    // - 3 per run, free, the Legendary opening offer included; at 0 the button stays visible but grey and disabled.
    // - Only shown for a real deck-building host (IDraftOfferRerollHost) with a server reroll state, or for the
    //   tutorial's local practice (CC-20261218-07); loading/error/celebration states never show it.
    //   The server decides every real reroll. The tutorial never calls the server: its host swaps in an authored
    //   offer, and the button only responds during the reroll practice step.
    public sealed partial class DraftOverlayPresenter
    {
        public const string RerollButtonName = "DeckRerollButton";
        public const string RerollIconResourcePath = "Project333/UI/DeckBuildingRerollIcon";
        public const string DeckScrollHintName = "DeckScrollHint";
        private const float RerollIconSize = 46f;
        private static readonly Color RerollFaceColor = new Color(0.065f, 0.15f, 0.16f, 1f);
        private static readonly Color RerollDisabledFaceColor = new Color(0.07f, 0.09f, 0.095f, 1f);
        private static readonly Color RerollOutlineColor = new Color(0.78f, 0.59f, 0.29f, 1f);
        private static readonly Color RerollDisabledOutlineColor = new Color(0.33f, 0.36f, 0.36f, 1f);
        private static readonly Color RerollLabelColor = new Color(0.96f, 0.89f, 0.72f, 1f);
        private static readonly Color RerollDisabledLabelColor = new Color(0.5f, 0.54f, 0.54f, 1f);
        private static readonly Color RerollDisabledIconTint = new Color(0.42f, 0.42f, 0.42f, 1f);

        private Button _rerollButton;
        private Image _rerollFace;
        private Outline _rerollOutline;
        private Image _rerollIcon;
        private Text _rerollLabel;
        private bool _rerollStateKnown;
        private int _rerollsUsed;
        private int _rerollLimit;
        private bool _rerollBusy;
        private System.Action _tutorialRerollRequested;
        private bool _tutorialRerollEnabled;

        public bool IsRerollButtonVisible => _rerollButton != null && _rerollButton.gameObject.activeSelf;
        public bool IsRerollButtonInteractable => IsRerollButtonVisible && _rerollButton.interactable;
        public string RerollLabelText => _rerollLabel != null ? _rerollLabel.text : string.Empty;
        public RectTransform TutorialRerollButtonRect => IsRerollButtonVisible ? (RectTransform)_rerollButton.transform : null;

        public static string FormatRerollLabel(int remaining, int limit) =>
            After333Localization.Tf("draft.reroll", remaining, limit);

        // Server-reported state: rerolls already used in this run and the per-run limit.
        public void SetRerollState(int rerollsUsed, int rerollLimit)
        {
            _rerollStateKnown = true;
            _rerollsUsed = Mathf.Max(0, rerollsUsed);
            _rerollLimit = Mathf.Max(0, rerollLimit);
            RefreshRerollButton();
        }

        // Tutorial practice state: shown like the real button, pressable only while the lesson asks for it.
        public void ConfigureTutorialReroll(int rerollsUsed, int rerollLimit, bool clickable, System.Action requested)
        {
            if (!_tutorialMode) return;
            _tutorialRerollRequested = requested;
            _tutorialRerollEnabled = clickable && requested != null;
            _rerollBusy = false;
            SetRerollState(rerollsUsed, rerollLimit);
        }

        public void ClearRerollState()
        {
            _rerollStateKnown = false;
            _rerollBusy = false;
            RefreshRerollButton();
        }

        // While a pick or reroll is being sent the button cannot start another request.
        public void SetRerollBusy(bool busy)
        {
            if (_rerollBusy == busy) return;
            _rerollBusy = busy;
            foreach (var option in _optionViews)
            {
                if (option?.Button == null) continue;
                if (busy) option.Button.GetComponent<CardHoldPreview>()?.InvalidatePress();
                option.Button.interactable = !busy && _lastPresentedOfferKey != null;
            }
            RefreshRerollButton();
        }

        private bool ShouldShowRerollButton =>
            _rerollStateKnown &&
            !_isShowingLoading &&
            _lastPresentedOfferKey != null &&
            _deckBuildingVisualVersion >= 1 &&
            _deckPanelRectTransform != null &&
            (_tutorialMode ? _tutorialRerollRequested != null : _host is IDraftOfferRerollHost);

        private void RefreshRerollButton()
        {
            if (!ShouldShowRerollButton)
            {
                if (_rerollButton != null) _rerollButton.gameObject.SetActive(false);
                return;
            }

            EnsureRerollButton();
            var displayLimit = _rerollLimit > 0 ? _rerollLimit : DraftRerollRules.MaxRerollsPerRun;
            var remaining = DraftRerollRules.GetRemaining(_rerollsUsed, _rerollLimit);
            var hasRerolls = remaining > 0;
            _rerollButton.gameObject.SetActive(true);
            _rerollButton.interactable = hasRerolls && !_rerollBusy && (!_tutorialMode || _tutorialRerollEnabled);
            _rerollLabel.text = FormatRerollLabel(remaining, displayLimit);
            _rerollLabel.color = hasRerolls ? RerollLabelColor : RerollDisabledLabelColor;
            Startup.StartMenuStyle.Frame(_rerollFace);
            _rerollFace.color = hasRerolls ? RerollFaceColor : RerollDisabledFaceColor;
            _rerollOutline.effectColor = hasRerolls ? RerollOutlineColor : RerollDisabledOutlineColor;
            _rerollIcon.color = hasRerolls ? Color.white : RerollDisabledIconTint;
        }

        private void OnRerollButtonClicked()
        {
            if (!ShouldShowRerollButton || _rerollBusy || !TutorialInputAllowed) return;
            if (DraftRerollRules.GetRemaining(_rerollsUsed, _rerollLimit) <= 0) return;
            if (_tutorialMode)
            {
                if (_tutorialRerollEnabled) _tutorialRerollRequested?.Invoke();
                return;
            }
            StartRerollMotion();
            (_host as IDraftOfferRerollHost)?.RerollDraftOffer();
        }

        // The hint is the scene object the reroll button replaces (removed like BottomRule; the Editor
        // marks the scene dirty and the user's next save stores it).
        private bool RemoveDeckScrollHint()
        {
            if (_deckPanelRectTransform == null) return false;
            var hint = _deckPanelRectTransform.Find(DeckScrollHintName);
            if (hint == null) return false;
            hint.gameObject.SetActive(false);
            if (UnityEngine.Application.isPlaying) Destroy(hint.gameObject);
            else DestroyImmediate(hint.gameObject);
            return true;
        }

        // Runtime-only button (never saved), in the band the scroll hint used below the deck list.
        private void EnsureRerollButton()
        {
            if (_rerollButton != null) return;
            var existing = _deckPanelRectTransform.Find(RerollButtonName);
            if (existing != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            var buttonObject = new GameObject(RerollButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.hideFlags = HideFlags.DontSave;
            var rect = (RectTransform)buttonObject.transform;
            rect.SetParent(_deckPanelRectTransform, false);
            SetRegion(rect, 0.16f, 0.012f, 0.84f, 0.078f);

            _rerollFace = buttonObject.GetComponent<Image>();
            _rerollFace.color = RerollFaceColor;
            _rerollFace.raycastTarget = true;
            _rerollOutline = buttonObject.AddComponent<Outline>();
            _rerollOutline.effectColor = RerollOutlineColor;
            _rerollOutline.effectDistance = new Vector2(2f, -2f);
            _rerollOutline.useGraphicAlpha = false;

            _rerollButton = buttonObject.GetComponent<Button>();
            _rerollButton.targetGraphic = _rerollFace;
            _rerollButton.transition = Selectable.Transition.ColorTint;
            var colors = _rerollButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.74f);
            colors.pressedColor = new Color(0.65f, 0.85f, 0.78f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            _rerollButton.colors = colors;
            _rerollButton.onClick.AddListener(OnRerollButtonClicked);
            if (UnityEngine.Application.isPlaying) buttonObject.AddComponent<ButtonTouchSound>();

            var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObject.hideFlags = HideFlags.DontSave;
            var iconRect = (RectTransform)iconObject.transform;
            iconRect.SetParent(rect, false);
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(RerollIconSize, RerollIconSize);
            iconRect.anchoredPosition = new Vector2(-62f, 0f);
            _rerollIcon = iconObject.GetComponent<Image>();
            _rerollIcon.sprite = Resources.Load<Sprite>(RerollIconResourcePath);
            _rerollIcon.preserveAspect = true;
            _rerollIcon.raycastTarget = false;

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.hideFlags = HideFlags.DontSave;
            var labelRect = (RectTransform)labelObject.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.sizeDelta = new Vector2(150f, RerollIconSize);
            labelRect.anchoredPosition = new Vector2(-30f, 0f);
            _rerollLabel = labelObject.GetComponent<Text>();
            _rerollLabel.font = ResolveFont();
            _rerollLabel.fontSize = 28;
            _rerollLabel.color = RerollLabelColor;
            _rerollLabel.alignment = TextAnchor.MiddleLeft;
            _rerollLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _rerollLabel.verticalOverflow = VerticalWrapMode.Overflow;
            _rerollLabel.raycastTarget = false;
            _rerollLabel.supportRichText = false;
        }
    }
}
