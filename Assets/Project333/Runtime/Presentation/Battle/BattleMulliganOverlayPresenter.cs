using System;
using Project333.Runtime.Presentation.Hand;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    public sealed partial class BattleMulliganOverlayPresenter : MonoBehaviour
    {
        private const int DefaultCanvasSortingOrder = 6000;

        private static readonly string[] KoreanFontCandidates =
        {
            "Malgun Gothic",
            "맑은 고딕",
            "Noto Sans CJK KR",
            "Noto Sans KR",
            "Arial Unicode MS"
        };
        private static Font s_koreanFont;

        [Header("Scene References")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _statusText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Text _confirmButtonText;
        [SerializeField] private Button[] _cardButtons = Array.Empty<Button>();
        [SerializeField] private Image[] _cardArtworkImages = Array.Empty<Image>();
        [SerializeField] private Image[] _selectionOverlays = Array.Empty<Image>();
        [SerializeField] private Text[] _fallbackCardIdTexts = Array.Empty<Text>();
        [SerializeField] private Text[] _attackValueTexts = Array.Empty<Text>();
        [SerializeField] private Text[] _hpValueTexts = Array.Empty<Text>();

        [Header("Presentation")]
        [SerializeField] private int _canvasSortingOrder = DefaultCanvasSortingOrder;
        [SerializeField] [Min(0f)] private float _resultDisplaySeconds = 3f;
        [SerializeField] private bool _showCardStats = true;
        [SerializeField] private Vector2 _attackStatNormalizedPosition = HandCardStatOverlayLayout.DefaultAttackPosition;
        [SerializeField] private Vector2 _hpStatNormalizedPosition = HandCardStatOverlayLayout.DefaultHpPosition;
        [SerializeField] private Vector2 _statTextSize = new Vector2(72f, 54f);
        [SerializeField] private int _statFontSize = 34;
        [SerializeField] private Color _statTextColor = Color.white;
        [SerializeField] private Color _statOutlineColor = new Color(0f, 0f, 0f, 0.95f);
        [SerializeField] private Vector2 _statOutlineDistance = new Vector2(2f, -2f);

        private readonly List<string> _openingHandCardIds = new List<string>(5);
        private readonly List<string> _displayCardIds = new List<string>(5);
        private readonly HashSet<int> _selectedSlotIndices = new HashSet<int>();

        private BattleBootstrapper _battleBootstrapper;
        private UnityAction[] _cardButtonActions = Array.Empty<UnityAction>();
        private Coroutine _resultSequence;
        private bool _buttonsBound;
        private bool _sessionActive;
        private bool _confirmationSent;
        private bool _hasReceivedConfirmedHand;
        private bool _isShowingFinalResult;
        private bool _isLocalFirstPlayer;
#if UNITY_EDITOR
        private bool _editorStatTextEnsureQueued;
#endif

        public RectTransform TutorialConfirmRect => _confirmButton != null ? _confirmButton.transform as RectTransform : null;
        public Image TutorialCardArtwork(int index) => index >= 0 && index < _cardArtworkImages.Length ? _cardArtworkImages[index] : null;
        public void ResetTutorialSession() { EndSessionAndHide(); }
        public int SelectedCardCount => _selectedSlotIndices.Count;

        public bool IsSessionActive => _sessionActive;

        public void Bind(BattleBootstrapper battleBootstrapper)
        {
            _battleBootstrapper = battleBootstrapper;
            EnsureCardStatTexts();
            ApplyPresentationDesign();
        }

        private void Awake()
        {
            ApplyCanvasSortingOrder();
            EnsureCardStatTexts();
            ApplyKoreanFonts();
            BindButtons();
            ApplyPresentationDesign();
        }

        private void OnEnable()
        {
            ApplyCanvasSortingOrder();
            EnsureCardStatTexts();
            ApplyKoreanFonts();
            BindButtons();
            ApplyPresentationDesign();
        }

        private void LateUpdate()
        {
            if (_sessionActive)
            {
                RefreshPresentationLayout();
                AnimateKeepAuras();
                RefreshCardStatLayouts();
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            ApplyCanvasSortingOrder();

            if (UnityEngine.Application.isPlaying || _editorStatTextEnsureQueued)
            {
                return;
            }

            _editorStatTextEnsureQueued = true;
            UnityEditor.EditorApplication.delayCall += EnsureEditorCardStatTexts;
        }

        private void EnsureEditorCardStatTexts()
        {
            _editorStatTextEnsureQueued = false;
            if (this == null || UnityEngine.Application.isPlaying)
            {
                return;
            }

            // The current opening hand has five slots, including before Play.
            EnsureCardCapacity(5);
            EnsureCardStatTexts();
            UnityEditor.EditorUtility.SetDirty(this);
            if (gameObject.scene.IsValid())
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
        }
#endif

        private void ApplyCanvasSortingOrder()
        {
            if (_canvas == null)
            {
                _canvas = GetComponent<Canvas>();
            }

            if (_canvas == null)
            {
                return;
            }

            _canvas.overrideSorting = true;
            _canvas.sortingOrder = _canvasSortingOrder;
        }

        private void OnDestroy()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            CancelCardDeal(finishPendingFinalResult: false);
            UnbindButtons();
        }

        public void Present(BattleState battleState)
        {
            if (battleState == null)
            {
                EndSessionAndHide();
                return;
            }

            if (battleState.Phase == PhaseType.Mulligan)
            {
                PresentSelectionOrWaitingState(battleState);
                return;
            }

            if (_sessionActive)
            {
                PresentFinalResult(battleState);
                return;
            }

            SetVisible(false);
        }

        public void ToggleCardFromUi(int slotIndex)
        {
            if (!_sessionActive ||
                IsDealingCards ||
                _confirmationSent ||
                _hasReceivedConfirmedHand ||
                slotIndex < 0 ||
                slotIndex >= _openingHandCardIds.Count)
            {
                return;
            }

            if (_battleBootstrapper != null && !_battleBootstrapper.TutorialAllowsMulliganToggle(_openingHandCardIds[slotIndex])) return;
            if (!_selectedSlotIndices.Add(slotIndex))
            {
                _selectedSlotIndices.Remove(slotIndex);
            }

            RefreshSelectionVisuals();
            UpdateSelectionStatus();
            _battleBootstrapper?.TutorialMulliganSelectionChanged(_selectedSlotIndices.Contains(slotIndex));
        }

        public void ConfirmSelectionFromUi()
        {
            if (!_sessionActive || IsDealingCards || _confirmationSent || _hasReceivedConfirmedHand)
            {
                return;
            }

            if (_battleBootstrapper == null)
            {
                SetStatus(After333Localization.T("battle.mulligan_no_connection"));
                return;
            }

            var selectedCardIds = new List<string>(_selectedSlotIndices.Count);
            for (var slotIndex = 0; slotIndex < _openingHandCardIds.Count; slotIndex++)
            {
                if (_selectedSlotIndices.Contains(slotIndex))
                {
                    selectedCardIds.Add(_openingHandCardIds[slotIndex]);
                }
            }

            _confirmationSent = true;
            HidePendingReplacementSlots();
            SetSelectionInteractable(false);
            RefreshSelectionVisuals();
            SetStatus(Project333.Runtime.Presentation.Tutorial.TutorialRuntimeIsolation.IsActive ? string.Empty : After333Localization.T("battle.mulligan_processing"));

            if (_battleBootstrapper.SubmitPlayerMulligan(selectedCardIds))
            {
                return;
            }

            _confirmationSent = false;
            RestorePendingReplacementSlots();
            SetSelectionInteractable(true);
            RefreshSelectionVisuals();
            UpdateSelectionStatus();
        }

        public static IReadOnlyList<string> BuildConfirmedCardLayout(
            IReadOnlyList<string> openingHandCardIds,
            IReadOnlyCollection<int> selectedSlotIndices,
            IReadOnlyList<string> currentHandCardIds)
        {
            var openingCards = openingHandCardIds ?? Array.Empty<string>();
            var selectedSlots = selectedSlotIndices == null
                ? new HashSet<int>()
                : new HashSet<int>(selectedSlotIndices);
            var replacementCandidates = currentHandCardIds == null
                ? new List<string>()
                : new List<string>(currentHandCardIds);

            for (var slotIndex = 0; slotIndex < openingCards.Count; slotIndex++)
            {
                if (!selectedSlots.Contains(slotIndex))
                {
                    RemoveFirst(replacementCandidates, openingCards[slotIndex]);
                }
            }

            var result = new List<string>(openingCards.Count);
            var replacementIndex = 0;
            for (var slotIndex = 0; slotIndex < openingCards.Count; slotIndex++)
            {
                if (!selectedSlots.Contains(slotIndex))
                {
                    result.Add(openingCards[slotIndex]);
                    continue;
                }

                result.Add(replacementIndex < replacementCandidates.Count
                    ? replacementCandidates[replacementIndex++]
                    : openingCards[slotIndex]);
            }

            return result;
        }

        private void PresentSelectionOrWaitingState(BattleState battleState)
        {
            if (!_sessionActive)
            {
                BeginSession(battleState);
            }

            SetVisible(true);
            if (!battleState.Player.HasUsedMulligan)
            {
                if (!_confirmationSent)
                {
                    _displayCardIds.Clear();
                    _displayCardIds.AddRange(_openingHandCardIds);
                    SetTitle("battle.mulligan_title_select");
                    SetSelectionInteractable(true);
                    UpdateSelectionStatus();
                    RefreshCardVisuals();
                }

                return;
            }

            if (!_hasReceivedConfirmedHand)
            {
                CaptureConfirmedHand(battleState.Player.Hand.CardIds);
            }

            SetTitle("battle.mulligan_title_done");
            SetStatus(IsDealingReplacementHand ? string.Empty : After333Localization.T("battle.mulligan_waiting"));
            SetSelectionInteractable(false);
            RefreshCardVisuals();
        }

        private void PresentFinalResult(BattleState battleState)
        {
            // A phase change must finish the confirmed replacement flight before the result clock begins.
            if (_isDealingOpeningHand) CancelOpeningDeal();
            if (!_hasReceivedConfirmedHand)
            {
                if (_confirmationSent)
                {
                    CaptureConfirmedHand(battleState.Player.Hand.CardIds);
                }
                else
                {
                    // A server timeout keeps the opening hand even when cards were highlighted locally.
                    _displayCardIds.Clear();
                    _displayCardIds.AddRange(_openingHandCardIds);
                    _hasReceivedConfirmedHand = true;
                    _selectedSlotIndices.Clear();
                }
            }

            SetVisible(true);
            SetTitle("battle.mulligan_title_result");
            SetStatus(IsDealingReplacementHand ? string.Empty : After333Localization.T("battle.mulligan_starting_soon"));
            SetSelectionInteractable(false);
            if (_confirmButton != null) _confirmButton.gameObject.SetActive(false);
            RefreshCardVisuals();
            if (IsDealingReplacementHand)
            {
                _finalResultPending = true;
                return;
            }

            BeginFinalResultDisplay();
        }

        private void BeginFinalResultDisplay()
        {
            if (!_sessionActive || _isShowingFinalResult || IsDealingCards) return;
            _finalResultPending = false;
            _isShowingFinalResult = true;
            SetStatus(After333Localization.T("battle.mulligan_starting_soon"));
            SetSelectionInteractable(false);
            if (_confirmButton != null) _confirmButton.gameObject.SetActive(false);
            RefreshSelectionVisuals();
            if (_resultSequence != null) StopCoroutine(_resultSequence);
            _resultSequence = StartCoroutine(HideAfterResultDelay());
        }

        public static string BuildTurnOrderTitle(bool isLocalFirstPlayer, string title)
        {
            var turnOrder = After333Localization.T(isLocalFirstPlayer ? "battle.mulligan_first" : "battle.mulligan_second");
            return $"{turnOrder}\n{title ?? string.Empty}";
        }

        // Keep existing scene slots and extend them when the actual opening hand needs more.
        // Cloning remaps the serialized artwork/stat references without requiring a scene rebuild.
        public void EnsureCardCapacity(int count)
        {
            if (count <= _cardButtons.Length) return;
            var templateIndex = Array.FindIndex(_cardButtons, button => button != null);
            if (templateIndex < 0) return;
            var template = _cardButtons[templateIndex];
            var oldCount = _cardButtons.Length;
            UnbindButtons();
            Array.Resize(ref _cardButtons, count);
            Array.Resize(ref _cardArtworkImages, count);
            Array.Resize(ref _selectionOverlays, count);
            Array.Resize(ref _fallbackCardIdTexts, count);
            Array.Resize(ref _attackValueTexts, count);
            Array.Resize(ref _hpValueTexts, count);
            for (var i = oldCount; i < count; i++)
            {
                var clone = Instantiate(template.gameObject, template.transform.parent, false);
                clone.name = $"MulliganCard_{i:00}";
                var button = clone.GetComponent<UnityEngine.UI.Button>();
                button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                _cardButtons[i] = button;
                _cardArtworkImages[i] = MapClonedSlot(GetAt(_cardArtworkImages, templateIndex), template.transform, clone.transform);
                _selectionOverlays[i] = MapClonedSlot(GetAt(_selectionOverlays, templateIndex), template.transform, clone.transform);
                _fallbackCardIdTexts[i] = MapClonedSlot(GetAt(_fallbackCardIdTexts, templateIndex), template.transform, clone.transform);
                _attackValueTexts[i] = MapClonedSlot(GetAt(_attackValueTexts, templateIndex), template.transform, clone.transform);
                _hpValueTexts[i] = MapClonedSlot(GetAt(_hpValueTexts, templateIndex), template.transform, clone.transform);
            }
            _designApplied = false;
            _designCanvasSize = Vector2.zero;
            EnsureCardStatTexts();
            ApplyKoreanFonts();
            BindButtons();
            ApplyPresentationDesign();
        }

        private static T MapClonedSlot<T>(T source, Transform template, Transform clone) where T : Component
        {
            if (source == null) return null;
            var indices = new Stack<int>();
            var current = source.transform;
            while (current != template)
            {
                if (current == null) return null;
                indices.Push(current.GetSiblingIndex());
                current = current.parent;
            }
            while (indices.Count > 0) clone = clone.GetChild(indices.Pop());
            return clone.GetComponent<T>();
        }

        private void BeginSession(BattleState battleState)
        {
            if (_resultSequence != null)
            {
                StopCoroutine(_resultSequence);
                _resultSequence = null;
            }

            _openingHandCardIds.Clear();
            var openingHandCardIds = battleState?.Player?.Hand?.CardIds;
            EnsureCardCapacity(openingHandCardIds?.Count ?? 0);
            if (openingHandCardIds != null)
            {
                for (var i = 0; i < openingHandCardIds.Count && i < _cardButtons.Length; i++)
                {
                    _openingHandCardIds.Add(openingHandCardIds[i]);
                }
            }

            _displayCardIds.Clear();
            _displayCardIds.AddRange(_openingHandCardIds);
            _selectedSlotIndices.Clear();
            _pendingReplacementSlots = Array.Empty<int>();
            _finalResultPending = false;
            _confirmationSent = false;
            _hasReceivedConfirmedHand = false;
            _isShowingFinalResult = false;
            _isLocalFirstPlayer = battleState != null &&
                                  battleState.ActivePlayerId == PlayerId.Player;
            _sessionActive = true;

            SetVisible(true);
            SetTitle("battle.mulligan_title_select");
            SetSelectionInteractable(true);
            UpdateSelectionStatus();
            RefreshCardVisuals();
            if (!battleState.Player.HasUsedMulligan) StartOpeningDeal();
        }

        private void CaptureConfirmedHand(IReadOnlyList<string> currentHandCardIds)
        {
            CancelOpeningDeal();
            _displayCardIds.Clear();
            if (_confirmationSent)
            {
                _displayCardIds.AddRange(BuildConfirmedCardLayout(
                    _openingHandCardIds,
                    _selectedSlotIndices,
                    currentHandCardIds));
            }
            else
            {
                for (var i = 0; i < _openingHandCardIds.Count; i++)
                {
                    var cardId = currentHandCardIds != null && i < currentHandCardIds.Count
                        ? currentHandCardIds[i]
                        : _openingHandCardIds[i];
                    _displayCardIds.Add(cardId);
                }
            }

            // No pending slots exist on a confirmed reconnect, so restored cards are shown immediately.
            var replacementSlots = _pendingReplacementSlots;
            _pendingReplacementSlots = Array.Empty<int>();
            _hasReceivedConfirmedHand = true;
            _selectedSlotIndices.Clear();
            RefreshCardVisuals();
            if (replacementSlots.Length > 0) StartCardDeal(replacementSlots, replacement: true);
        }

        private IEnumerator HideAfterResultDelay()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, _resultDisplaySeconds));
            _resultSequence = null;
            EndSessionAndHide();
        }

        private void EndSessionAndHide()
        {
            _finalResultPending = false;
            CancelCardDeal(finishPendingFinalResult: false);
            if (_resultSequence != null)
            {
                StopCoroutine(_resultSequence);
                _resultSequence = null;
            }

            _openingHandCardIds.Clear();
            _displayCardIds.Clear();
            _selectedSlotIndices.Clear();
            _pendingReplacementSlots = Array.Empty<int>();
            _confirmationSent = false;
            _hasReceivedConfirmedHand = false;
            _isShowingFinalResult = false;
            _isLocalFirstPlayer = false;
            _sessionActive = false;
            SetVisible(false);
        }

        private void RefreshCardVisuals()
        {
            EnsureCardStatTexts();
            for (var slotIndex = 0; slotIndex < _cardButtons.Length; slotIndex++)
            {
                var hasCard = slotIndex < _displayCardIds.Count &&
                              !string.IsNullOrWhiteSpace(_displayCardIds[slotIndex]);
                var button = _cardButtons[slotIndex];
                if (button != null)
                {
                    button.gameObject.SetActive(hasCard);
                }

                if (!hasCard)
                {
                    CardLocalizedFaceOverlay.Clear(GetAt(_cardArtworkImages, slotIndex));
                    SetCardStatVisible(slotIndex, false);
                    continue;
                }

                var cardId = _displayCardIds[slotIndex];
                var artworkImage = GetAt(_cardArtworkImages, slotIndex);
                var fallbackText = GetAt(_fallbackCardIdTexts, slotIndex);
                var hasArtwork = CardArtworkLibrary.TryGetArtwork(cardId, out var artwork);
                if (artworkImage != null)
                {
                    artworkImage.preserveAspect = true;
                    artworkImage.color = Color.white;
                    CardLocalizedFaceOverlay.Apply(artworkImage, cardId, hasArtwork ? artwork : null);
                    hasArtwork = artworkImage.sprite != null;
                    artworkImage.color = hasArtwork ? Color.white : new Color(0.12f, 0.14f, 0.19f, 1f);
                }

                if (fallbackText != null)
                {
                    fallbackText.gameObject.SetActive(!hasArtwork);
                    fallbackText.text = hasArtwork ? string.Empty : cardId;
                }

                RefreshCardStats(slotIndex, cardId);
            }

            RefreshSelectionVisuals();
            RefreshPresentationLayout();
            Canvas.ForceUpdateCanvases();
            RefreshDecorationLayouts();
            RefreshCardStatLayouts();
            ApplyPendingReplacementVisibility();
        }

        private void RefreshSelectionVisuals()
        {
            for (var slotIndex = 0; slotIndex < _cardButtons.Length; slotIndex++)
            {
                var hasCard = slotIndex < _displayCardIds.Count && !string.IsNullOrWhiteSpace(_displayCardIds[slotIndex]);
                var isSelected = hasCard && !_hasReceivedConfirmedHand && _selectedSlotIndices.Contains(slotIndex);
                var selectionOverlay = GetAt(_selectionOverlays, slotIndex);
                if (selectionOverlay != null)
                {
                    selectionOverlay.gameObject.SetActive(isSelected);
                }
                RefreshDesignSelection(slotIndex, hasCard, isSelected);
            }

            RefreshTurnOrderBadge();
            RefreshInstructionAndHoldHint();
            RefreshConfirmButtonText();
        }

        private void SetSelectionInteractable(bool interactable)
        {
            interactable = interactable && !IsDealingCards;
            for (var i = 0; i < _cardButtons.Length; i++)
            {
                if (_cardButtons[i] != null)
                {
                    _cardButtons[i].interactable = interactable;
                }
            }

            if (_confirmButton != null)
            {
                _confirmButton.gameObject.SetActive(!_isShowingFinalResult);
                _confirmButton.interactable = interactable;
            }

            RefreshConfirmButtonText();
        }

        private void RefreshConfirmButtonText()
        {
            if (_confirmButtonText == null)
            {
                return;
            }

            if (!_confirmationSent && !_hasReceivedConfirmedHand)
            {
                _confirmButtonText.text = _selectedSlotIndices.Count == 0
                    ? After333Localization.T("battle.mulligan_confirm_keep")
                    : After333Localization.Tf("battle.mulligan_confirm_replace", _selectedSlotIndices.Count);
                return;
            }

            _confirmButtonText.text = After333Localization.T(
                _confirmationSent && !_hasReceivedConfirmedHand
                    ? "battle.mulligan_confirming"
                    : "battle.mulligan_confirmed");
        }

        private void UpdateSelectionStatus()
        {
            RefreshConfirmButtonText();
            if (IsDealingCards) return;
            SetStatus(_selectedSlotIndices.Count == 0
                ? After333Localization.T("battle.mulligan_keep_hint")
                : After333Localization.Tf("battle.mulligan_replace_count", _selectedSlotIndices.Count));
        }

        private void SetVisible(bool visible)
        {
            if (!gameObject.activeSelf && visible)
            {
                gameObject.SetActive(true);
            }

            if (_canvas != null)
            {
                _canvas.enabled = visible;
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = visible ? 1f : 0f;
                _canvasGroup.interactable = visible;
                _canvasGroup.blocksRaycasts = visible;
            }

            if (gameObject.activeSelf && !visible)
            {
                gameObject.SetActive(false);
            }
            if (visible) ApplyPendingReplacementVisibility();
        }

        private string _titleKey;

        private void SetTitle(string titleKey)
        {
            SubscribeLanguageChanged();
            _titleKey = titleKey;
            if (_titleText != null)
            {
                _titleText.text = _designApplied
                    ? After333Localization.T("battle.mulligan_opening_hand")
                    : BuildTurnOrderTitle(_isLocalFirstPlayer, After333Localization.T(titleKey));
            }
        }

        private void SubscribeLanguageChanged()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            After333Localization.LanguageChanged += HandleLanguageChanged;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (!string.IsNullOrEmpty(_titleKey)) SetTitle(_titleKey);
            if (_statusText != null)
                _statusText.text = After333Localization.Relocalize(_statusText.text, "battle.mulligan_");
            RefreshConfirmButtonText();
            RefreshTurnOrderBadge();
            RefreshInstructionAndHoldHint();
            if (_replaceLabels == null) return;
            foreach (var label in _replaceLabels)
                if (label != null) label.text = After333Localization.T("battle.mulligan_replace");
        }

        private void SetStatus(string value)
        {
            if (_statusText != null)
            {
                _statusText.text = value;
            }
        }

        private void BindButtons()
        {
            if (_buttonsBound)
            {
                return;
            }

            _cardButtonActions = new UnityAction[_cardButtons.Length];
            for (var slotIndex = 0; slotIndex < _cardButtons.Length; slotIndex++)
            {
                var capturedSlotIndex = slotIndex;
                _cardButtonActions[slotIndex] = () => ToggleCardFromUi(capturedSlotIndex);
                if (_cardButtons[slotIndex] != null)
                {
                    _cardButtons[slotIndex].onClick.AddListener(_cardButtonActions[slotIndex]);
                    AttachCardHoldPreview(_cardButtons[slotIndex], capturedSlotIndex);
                }
            }

            _confirmButton?.onClick.AddListener(ConfirmSelectionFromUi);
            _buttonsBound = true;
        }

        // CC-20261218-08: the opening hand can be read in full before choosing, with the same long-press preview
        // (card + keyword tooltips) as the hand. A completed hold suppresses the tap, so it never toggles the card.
        private void AttachCardHoldPreview(UnityEngine.UI.Button button, int slotIndex)
        {
            var hold = button.GetComponent<Project333.Runtime.Presentation.Draft.CardHoldPreview>();
            if (hold == null) hold = button.gameObject.AddComponent<Project333.Runtime.Presentation.Draft.CardHoldPreview>();
            hold.Configure(() => ResolveHoldPreviewIdentity(slotIndex), owner => ShowCardHoldPreview(owner, slotIndex));
        }

        public string ResolveHoldPreviewIdentity(int slotIndex) =>
            _sessionActive && slotIndex >= 0 && slotIndex < _openingHandCardIds.Count &&
            !string.IsNullOrWhiteSpace(_openingHandCardIds[slotIndex])
                ? _openingHandCardIds[slotIndex] + "|" + slotIndex
                : null;

        private void ShowCardHoldPreview(Component owner, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _openingHandCardIds.Count) return;
            var cardId = _openingHandCardIds[slotIndex];
            CardDefinition definition = null;
            CardStatDisplay? stats = null;
            if (_battleBootstrapper != null && _battleBootstrapper.TryGetCardDefinition(cardId, out definition) &&
                CardStatDisplay.TryCreate(definition, Project333.Runtime.Presentation.Tutorial.TutorialRuntimeIsolation.IsActive
                    ? 0 : AccountSessionState.GetOwnedCardUpgradeLevel(cardId), out var value))
                stats = value;
            Project333.Runtime.Presentation.Draft.DeckCardPreviewOverlay.ShowFor(owner, cardId, null, ResolveKoreanFont(), stats,
                definition, null, () => _battleBootstrapper != null ? _battleBootstrapper.CurrentBattleState : null);
        }

        private void UnbindButtons()
        {
            if (!_buttonsBound)
            {
                return;
            }

            for (var slotIndex = 0; slotIndex < _cardButtons.Length; slotIndex++)
            {
                if (_cardButtons[slotIndex] != null && slotIndex < _cardButtonActions.Length)
                {
                    _cardButtons[slotIndex].onClick.RemoveListener(_cardButtonActions[slotIndex]);
                }
            }

            _confirmButton?.onClick.RemoveListener(ConfirmSelectionFromUi);
            _buttonsBound = false;
        }

        private void ApplyKoreanFonts()
        {
            var font = ResolveKoreanFont();
            if (font == null)
            {
                return;
            }

            ApplyFont(_titleText, font);
            ApplyFont(_statusText, font);
            ApplyFont(_confirmButtonText, font);
            ApplyFont(_instructionText, font);
            ApplyFont(_holdHintText, font);
            ApplyFont(_turnOrderText, font);
            ApplyFont(_fallbackCardIdTexts, font);
        }

        private void EnsureCardStatTexts()
        {
            var slotCount = _cardButtons?.Length ?? 0;
            if (slotCount <= 0)
            {
                return;
            }

            if (_attackValueTexts == null || _attackValueTexts.Length != slotCount)
            {
                Array.Resize(ref _attackValueTexts, slotCount);
            }

            if (_hpValueTexts == null || _hpValueTexts.Length != slotCount)
            {
                Array.Resize(ref _hpValueTexts, slotCount);
            }

            for (var slotIndex = 0; slotIndex < slotCount; slotIndex++)
            {
                var parent = _cardButtons[slotIndex]?.transform as RectTransform;
                if (parent == null)
                {
                    continue;
                }

                _attackValueTexts[slotIndex] = ResolveOrCreateStatText(
                    parent,
                    _attackValueTexts[slotIndex],
                    "AttackValueText",
                    isHp: false);
                _hpValueTexts[slotIndex] = ResolveOrCreateStatText(
                    parent,
                    _hpValueTexts[slotIndex],
                    "HpValueText",
                    isHp: true);
            }
        }

        private Text ResolveOrCreateStatText(
            RectTransform parent,
            Text current,
            string objectName,
            bool isHp)
        {
            if (current == null &&
                parent.Find(objectName) is RectTransform existingRect)
            {
                current = existingRect.GetComponent<Text>();
            }

            if (current == null)
            {
                var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text), typeof(Outline));
                textObject.layer = parent.gameObject.layer;
                textObject.transform.SetParent(parent, false);
                current = textObject.GetComponent<Text>();

#if UNITY_EDITOR
                if (!UnityEngine.Application.isPlaying)
                {
                    UnityEditor.Undo.RegisterCreatedObjectUndo(textObject, $"Create {objectName}");
                }
#endif
            }

            ApplyStatTextStyle(current, isHp);
            current.transform.SetAsLastSibling();
            return current;
        }

        private void ApplyStatTextStyle(Text text, bool isHp)
        {
            if (text == null)
            {
                return;
            }

            // Numeric stat labels keep their per-object Inspector font across initialization and reactivation.
            if (text.font == null)
            {
                text.font = ResolveKoreanFont();
            }

            text.fontSize = Mathf.Max(1, _statFontSize);
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            text.color = _statTextColor;
            text.raycastTarget = false;

            var normalizedPosition = isHp
                ? _hpStatNormalizedPosition
                : _attackStatNormalizedPosition;
            var rectTransform = text.rectTransform;
            rectTransform.anchorMin = normalizedPosition;
            rectTransform.anchorMax = normalizedPosition;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.sizeDelta = _statTextSize;
            rectTransform.localScale = Vector3.one;
            rectTransform.localRotation = Quaternion.identity;

            if (text.TryGetComponent<Outline>(out var outline))
            {
                outline.effectColor = _statOutlineColor;
                outline.effectDistance = _statOutlineDistance;
                outline.useGraphicAlpha = true;
            }
        }

        private void RefreshCardStats(int slotIndex, string cardId)
        {
            if (!_showCardStats ||
                _battleBootstrapper == null ||
                !_battleBootstrapper.TryGetCardDefinition(cardId, out var definition) ||
                !CardStatDisplay.TryCreate(definition, Project333.Runtime.Presentation.Tutorial.TutorialRuntimeIsolation.IsActive ? 0 : AccountSessionState.GetOwnedCardUpgradeLevel(cardId), out var stats))
            {
                SetCardStatVisible(slotIndex, false);
                return;
            }

            var attackText = GetAt(_attackValueTexts, slotIndex);
            var hpText = GetAt(_hpValueTexts, slotIndex);
            if (attackText != null)
            {
                attackText.text = stats.Attack.ToString();
            }

            if (hpText != null)
            {
                hpText.text = stats.HasHp ? stats.Hp.ToString() : string.Empty;
            }

            SetCardStatVisible(slotIndex, true, stats.HasHp);
        }

        private void RefreshCardStatLayouts()
        {
            var slotCount = _cardButtons?.Length ?? 0;
            for (var slotIndex = 0; slotIndex < slotCount; slotIndex++)
            {
                var button = GetAt(_cardButtons, slotIndex);
                if (button == null || !button.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var artworkImage = GetAt(_cardArtworkImages, slotIndex);
                PositionCardStatText(
                    GetAt(_attackValueTexts, slotIndex),
                    artworkImage,
                    _attackStatNormalizedPosition);
                PositionCardStatText(
                    GetAt(_hpValueTexts, slotIndex),
                    artworkImage,
                    _hpStatNormalizedPosition);
            }
        }

        private static void PositionCardStatText(Text text, Image artworkImage, Vector2 normalizedSpritePosition)
        {
            if (artworkImage == null) return;
            HandCardStatOverlayLayout.PositionStatText(text?.rectTransform, artworkImage.rectTransform,
                HandCardStatOverlayLayout.CalculateRenderedSpriteRect(artworkImage), normalizedSpritePosition);
        }


        public static bool TryBuildCardStatValues(
            CardDefinition definition,
            int upgradeLevel,
            out int attack,
            out int hp)
        {
            var hasStats = CardStatDisplay.TryCreate(definition, upgradeLevel, out var stats);
            attack = stats.Attack;
            hp = stats.Hp;
            return hasStats;
        }

        private void SetCardStatVisible(int slotIndex, bool visible, bool showHp = true)
        {
            var attackText = GetAt(_attackValueTexts, slotIndex);
            if (attackText != null)
            {
                attackText.enabled = visible;
            }

            var hpText = GetAt(_hpValueTexts, slotIndex);
            if (hpText != null)
            {
                hpText.enabled = visible && showHp;
            }
        }

        private static Font ResolveKoreanFont()
        {
            if (NoticeTheme.Font != null) return NoticeTheme.Font;
            if (s_koreanFont != null)
            {
                return s_koreanFont;
            }

            for (var i = 0; i < KoreanFontCandidates.Length; i++)
            {
                var font = Font.CreateDynamicFontFromOSFont(KoreanFontCandidates[i], 32);
                if (font != null)
                {
                    s_koreanFont = font;
                    return s_koreanFont;
                }
            }

            s_koreanFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return s_koreanFont;
        }

        private static void ApplyFont(Text text, Font font)
        {
            if (text != null)
            {
                text.font = font;
            }
        }

        private static void ApplyFont(Text[] texts, Font font)
        {
            if (texts == null)
            {
                return;
            }

            for (var i = 0; i < texts.Length; i++)
            {
                ApplyFont(texts[i], font);
            }
        }

        private static T GetAt<T>(T[] values, int index) where T : class
        {
            return values != null && index >= 0 && index < values.Length
                ? values[index]
                : null;
        }

        private static void RemoveFirst(List<string> values, string value)
        {
            for (var i = 0; i < values.Count; i++)
            {
                if (!string.Equals(values[i], value, StringComparison.Ordinal))
                {
                    continue;
                }

                values.RemoveAt(i);
                return;
            }
        }
    }
}
