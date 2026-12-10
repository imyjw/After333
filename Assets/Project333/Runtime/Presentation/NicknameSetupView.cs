using System;
using Project333.Runtime.Application.Accounts;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // 2026-12-10 (CC-20261210-01): nickname window on the start screen.
    // - Setup mode: shown after sign-in + consent while the account has no nickname; it cannot be
    //   closed (only the settings menu stays reachable for logout / account deletion).
    // - Change mode: opened from the settings menu; can be cancelled.
    // "확인" checks the shared rules locally, then asks once more before sending the nickname.
    [DisallowMultipleComponent]
    public sealed class NicknameSetupView : MonoBehaviour
    {
        // Same layer as the login gate (never shown together); settings stay above at 30000.
        public const int SortingOrder = 29995;
        public const string SetupTitle = "닉네임 정하기";
        public const string ChangeTitle = "닉네임 변경";
        public const string SetupDescription = "게임에서 사용할 닉네임을 정해주세요.";
        public const string ConfirmButtonText = "확인";
        public const string FinalConfirmButtonText = "이 닉네임으로 정하기";
        public const string RetryButtonText = "다시 입력";
        public const string CancelButtonText = "취소";
        public const string SuggestButtonText = "추천";
        public const string InputPlaceholder = "닉네임 입력";
        private const float DotIntervalSeconds = 0.4f;
        private static readonly Vector2 PanelPosition = new Vector2(0f, -170f);
        private static readonly Vector2 FocusedPanelPosition = new Vector2(0f, 120f);
        private static readonly Color InfoStatusColor = new Color(0.74f, 0.79f, 0.86f, 1f);
        private static readonly Color ErrorStatusColor = new Color(1f, 0.52f, 0.46f, 1f);
        private static readonly Color ConfirmStatusColor = new Color(1f, 0.9f, 0.62f, 1f);

        private Canvas _canvas;
        private readonly Vector3[] _screenCorners = new Vector3[4];
        [SerializeField] private Image _backdrop;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _descriptionText;
        [SerializeField] private InputField _input;
        [SerializeField] private Text _counterText;
        [SerializeField] private Button _suggestButton;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Text _confirmButtonLabel;
        [SerializeField] private Button _secondaryButton;
        [SerializeField] private Text _secondaryButtonLabel;
        [SerializeField] private Text _statusText;

        private Action<string> _submit;
        private UnityAction _cancel;
        private readonly System.Random _random = new System.Random();
        private bool _changeMode;
        private bool _busy;
        private bool _awaitingConfirmation;
        private string _pendingNickname = string.Empty;
        private string _currentNickname = string.Empty;
        private string _idleStatus = string.Empty;
        private int _dotCount;
        private float _nextDotAt;

        public bool IsChangeMode => _changeMode;
        public bool IsAwaitingConfirmation => _awaitingConfirmation;
        public bool IsBusy => _busy;
        public string InputText => _input != null ? _input.text ?? string.Empty : string.Empty;
        public string StatusText => _statusText != null ? _statusText.text : string.Empty;
        public bool IsVisible => gameObject.activeSelf;

        public void EnsureEditableHierarchy()
        {
            var rootRect = GetComponent<RectTransform>();
            if (rootRect == null) rootRect = gameObject.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            var canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            _canvas = canvas;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            _backdrop = ResolveOrCreateImage(_backdrop, "Backdrop", transform, new Color(0.005f, 0.012f, 0.02f, 0.55f));
            _backdrop.raycastTarget = true;
            _backdrop.transform.SetAsFirstSibling();
            ApplyBackdropLayout();

            _panel = ResolveOrCreatePanel(_panel);
            _titleText = ResolveOrCreateText(_titleText, "TitleText", new Vector2(0f, -26f), new Vector2(780f, 52f), 32, SetupTitle);
            _descriptionText = ResolveOrCreateText(_descriptionText, "DescriptionText", new Vector2(0f, -86f),
                new Vector2(780f, 70f), 22, SetupDescription + "\n" + NicknameRules.RuleDescription);
            _input = ResolveOrCreateInput(_input);
            _counterText = ResolveOrCreateText(_counterText, "CounterText", new Vector2(190f, -186f), new Vector2(110f, 40f), 20, "0/" + NicknameRules.MaxLength);
            _suggestButton = ResolveOrCreateButton(_suggestButton, "SuggestButton", SuggestButtonText,
                new Vector2(315f, -170f), new Vector2(120f, 72f), out _);
            _confirmButton = ResolveOrCreateButton(_confirmButton, "ConfirmButton", ConfirmButtonText,
                new Vector2(0f, -268f), new Vector2(400f, 76f), out _confirmButtonLabel);
            _secondaryButton = ResolveOrCreateButton(_secondaryButton, "SecondaryButton", CancelButtonText,
                new Vector2(170f, -268f), new Vector2(230f, 76f), out _secondaryButtonLabel);
            _statusText = ResolveOrCreateText(_statusText, "StatusText", new Vector2(0f, -354f), new Vector2(780f, 60f), 22, string.Empty);
            ApplyStyle();
            BindInternal();
            ApplyButtons();
        }

        public void Bind(Action<string> submit, UnityAction cancel)
        {
            _submit = submit;
            _cancel = cancel;
        }

        // Opens the window. Called on every UI refresh: while it stays open in the same mode, the
        // typed text, the confirmation step and the current status/error are kept.
        public void Open(bool changeMode, string currentNickname, string playerCode)
        {
            var reopened = changeMode != _changeMode || !gameObject.activeSelf;
            _changeMode = changeMode;
            _currentNickname = currentNickname ?? string.Empty;
            if (_titleText != null) _titleText.text = changeMode ? ChangeTitle : SetupTitle;
            if (_descriptionText != null)
            {
                var code = NicknameRules.FormatPlayerCode(playerCode);
                _descriptionText.text = changeMode
                    ? $"현재 닉네임: {_currentNickname}  {code}\n{NicknameRules.RuleDescription}"
                    : SetupDescription + "\n" + NicknameRules.RuleDescription;
            }

            if (reopened)
            {
                if (_input != null) _input.SetTextWithoutNotify(string.Empty);
                CancelConfirmation();
                _idleStatus = changeMode
                    ? $"닉네임은 {NicknameRules.ChangeCooldownDays}일에 한 번 바꿀 수 있습니다."
                    : "다른 플레이어와 같은 닉네임도 쓸 수 있습니다.";
                ApplyStatus(_idleStatus, false);
                SetVisible(true);
            }

            UpdateCounter();
            ApplyButtons();
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
            if (!visible)
            {
                _busy = false;
                CancelConfirmation();
            }
        }

        public void SetBusy(bool busy)
        {
            _busy = busy;
            _dotCount = 0;
            _nextDotAt = Time.unscaledTime + DotIntervalSeconds;
            ApplyButtons();
        }

        public void ShowError(string message)
        {
            CancelConfirmation();
            ApplyStatus(message, true);
            ApplyButtons();
        }

        public void ShowInfo(string message)
        {
            _idleStatus = message ?? string.Empty;
            ApplyStatus(_idleStatus, false);
        }

        // UI entry points (also used by tests).
        public void SetInputText(string value)
        {
            if (_input == null) return;
            _input.text = value ?? string.Empty;
        }

        public void PressConfirm()
        {
            if (_busy) return;
            if (_awaitingConfirmation)
            {
                var nickname = _pendingNickname;
                _awaitingConfirmation = false;
                _submit?.Invoke(nickname);
                ApplyButtons();
                return;
            }

            if (!NicknameRules.TryNormalize(InputText, out var normalized, out _, out var error))
            {
                ShowError(error);
                return;
            }

            if (_changeMode && string.Equals(normalized, _currentNickname, StringComparison.Ordinal))
            {
                ShowError("현재 닉네임과 같습니다.");
                return;
            }

            _pendingNickname = normalized;
            _awaitingConfirmation = true;
            ApplyStatus(
                $"'{normalized}'(으)로 정할까요?\n정한 뒤 {NicknameRules.ChangeCooldownDays}일 동안 바꿀 수 없습니다.",
                false,
                ConfirmStatusColor);
            ApplyButtons();
        }

        public void PressSecondary()
        {
            if (_busy) return;
            if (_awaitingConfirmation)
            {
                CancelConfirmation();
                ApplyStatus(_idleStatus, false);
                ApplyButtons();
                return;
            }

            if (_changeMode) _cancel?.Invoke();
        }

        public void PressSuggest()
        {
            if (_busy) return;
            SetInputText(NicknameRules.SuggestNickname(_random));
        }

        private void BindInternal()
        {
            ReplaceListener(_confirmButton, PressConfirm);
            ReplaceListener(_secondaryButton, PressSecondary);
            ReplaceListener(_suggestButton, PressSuggest);
            if (_input != null)
            {
                _input.onValueChanged.RemoveListener(OnInputChanged);
                _input.onValueChanged.AddListener(OnInputChanged);
            }
        }

        private void OnInputChanged(string _)
        {
            UpdateCounter();
            if (_awaitingConfirmation)
            {
                CancelConfirmation();
                ApplyStatus(_idleStatus, false);
                ApplyButtons();
            }
        }

        private void CancelConfirmation()
        {
            _awaitingConfirmation = false;
            _pendingNickname = string.Empty;
        }

        private void UpdateCounter()
        {
            if (_counterText == null) return;
            var length = InputText.Trim().Length;
            _counterText.text = $"{length}/{NicknameRules.MaxLength}";
            _counterText.color = length > NicknameRules.MaxLength ? ErrorStatusColor : InfoStatusColor;
        }

        private void ApplyButtons()
        {
            var showSecondary = _awaitingConfirmation || _changeMode;
            if (_secondaryButton != null)
            {
                _secondaryButton.gameObject.SetActive(showSecondary);
                _secondaryButton.interactable = !_busy;
                if (_secondaryButtonLabel != null)
                {
                    _secondaryButtonLabel.text = _awaitingConfirmation ? RetryButtonText : CancelButtonText;
                }
            }

            if (_confirmButton != null)
            {
                var rect = (RectTransform)_confirmButton.transform;
                rect.anchoredPosition = showSecondary ? new Vector2(-125f, -268f) : new Vector2(0f, -268f);
                rect.sizeDelta = showSecondary ? new Vector2(380f, 76f) : new Vector2(400f, 76f);
                _confirmButton.interactable = !_busy;
            }

            if (_suggestButton != null) _suggestButton.interactable = !_busy;
            if (_input != null) _input.interactable = !_busy;
            ApplyBusyLabel();
        }

        private void ApplyBusyLabel()
        {
            if (_confirmButtonLabel == null) return;
            if (_busy)
            {
                _confirmButtonLabel.text = "저장 중" + new string('.', _dotCount);
                return;
            }

            _confirmButtonLabel.text = _awaitingConfirmation ? FinalConfirmButtonText : ConfirmButtonText;
        }

        private void ApplyStatus(string message, bool isError, Color? colorOverride = null)
        {
            if (_statusText == null) return;
            _statusText.text = message ?? string.Empty;
            _statusText.color = colorOverride ?? (isError ? ErrorStatusColor : InfoStatusColor);
        }

        private void OnEnable() => ApplyBackdropLayout();
        private void OnRectTransformDimensionsChange() => ApplyBackdropLayout();

        private void LateUpdate()
        {
            ApplyBackdropLayout();
            // Keep the panel above the on-screen keyboard while typing.
            if (_panel != null && _input != null)
            {
                var target = _input.isFocused && TouchScreenKeyboard.isSupported ? FocusedPanelPosition : PanelPosition;
                if (_panel.anchoredPosition != target) _panel.anchoredPosition = target;
            }

            if (_busy && Time.unscaledTime >= _nextDotAt)
            {
                _dotCount = (_dotCount + 1) % 4;
                _nextDotAt = Time.unscaledTime + DotIntervalSeconds;
                ApplyBusyLabel();
            }
        }

        private void ApplyBackdropLayout()
        {
            if (_backdrop == null || !(transform is RectTransform container)) return;
            if (_canvas == null) _canvas = GetComponent<Canvas>();
            if (_canvas == null || !(_canvas.rootCanvas.transform is RectTransform screenRoot)) return;

            // Same as the login gate: the dim layer extends through safe-area margins.
            screenRoot.GetWorldCorners(_screenCorners);
            var first = container.InverseTransformPoint(_screenCorners[0]);
            var min = new Vector2(first.x, first.y);
            var max = min;
            for (var i = 1; i < _screenCorners.Length; i++)
            {
                var point = container.InverseTransformPoint(_screenCorners[i]);
                min = Vector2.Min(min, new Vector2(point.x, point.y));
                max = Vector2.Max(max, new Vector2(point.x, point.y));
            }

            var size = max - min;
            if (size.x <= 0f || size.y <= 0f) return;
            var rect = _backdrop.rectTransform;
            var position = (min + max) * 0.5f - container.rect.min;
            if (rect.anchorMin != Vector2.zero) rect.anchorMin = Vector2.zero;
            if (rect.anchorMax != Vector2.zero) rect.anchorMax = Vector2.zero;
            if (rect.pivot != new Vector2(0.5f, 0.5f)) rect.pivot = new Vector2(0.5f, 0.5f);
            if (rect.sizeDelta != size) rect.sizeDelta = size;
            if (rect.anchoredPosition != position) rect.anchoredPosition = position;
        }

        private void ApplyStyle()
        {
            if (_panel != null)
            {
                var panelImage = _panel.GetComponent<Image>();
                if (panelImage != null) NoticeTheme.Panel(panelImage, true);
            }

            if (_titleText != null)
            {
                _titleText.font = ResolveUiFont();
                _titleText.fontSize = 32;
                _titleText.color = new Color(1f, 0.9f, 0.62f, 1f);
            }

            if (_descriptionText != null)
            {
                _descriptionText.font = ResolveUiFont();
                _descriptionText.fontSize = 22;
                _descriptionText.color = new Color(0.93f, 0.95f, 0.98f, 1f);
                _descriptionText.lineSpacing = 1.15f;
            }

            if (_counterText != null)
            {
                _counterText.font = ResolveUiFont();
                _counterText.alignment = TextAnchor.MiddleRight;
                _counterText.color = InfoStatusColor;
            }

            if (_statusText != null)
            {
                _statusText.font = ResolveUiFont();
                _statusText.color = InfoStatusColor;
            }

            NoticeTheme.Button(_confirmButton);
            NoticeTheme.Button(_secondaryButton);
            NoticeTheme.Button(_suggestButton);
            if (_suggestButton != null)
            {
                foreach (var label in _suggestButton.GetComponentsInChildren<Text>(true)) label.fontSize = 22;
            }
        }

        private RectTransform ResolveOrCreatePanel(RectTransform current)
        {
            if (current == null && transform.Find("Panel") is RectTransform found) current = found;
            if (current != null) return current;

            var panelObject = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            current = panelObject.GetComponent<RectTransform>();
            current.SetParent(transform, false);
            current.anchorMin = new Vector2(0.5f, 0.5f);
            current.anchorMax = new Vector2(0.5f, 0.5f);
            current.pivot = new Vector2(0.5f, 0.5f);
            current.sizeDelta = new Vector2(860f, 430f);
            current.anchoredPosition = PanelPosition;
            return current;
        }

        private InputField ResolveOrCreateInput(InputField current)
        {
            if (current == null && _panel.Find("NicknameInput") is RectTransform found) current = found.GetComponent<InputField>();
            if (current == null)
            {
                var inputObject = new GameObject("NicknameInput", typeof(RectTransform), typeof(Image), typeof(InputField));
                var rect = inputObject.GetComponent<RectTransform>();
                rect.SetParent(_panel, false);
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(520f, 72f);
                rect.anchoredPosition = new Vector2(-70f, -170f);
                var image = inputObject.GetComponent<Image>();
                image.color = new Color(0.01f, 0.025f, 0.04f, 0.95f);

                var text = CreateTextChild("Text", rect, string.Empty, 28, Color.white, TextAnchor.MiddleLeft);
                text.supportRichText = false;
                var placeholder = CreateTextChild("Placeholder", rect, InputPlaceholder, 26,
                    new Color(0.6f, 0.65f, 0.72f, 0.85f), TextAnchor.MiddleLeft);
                current = inputObject.GetComponent<InputField>();
                current.targetGraphic = image;
                current.textComponent = text;
                current.placeholder = placeholder;
            }

            current.characterLimit = NicknameRules.MaxLength;
            current.contentType = InputField.ContentType.Standard;
            current.lineType = InputField.LineType.SingleLine;
            current.keyboardType = TouchScreenKeyboardType.Default;
            current.shouldHideMobileInput = false;
            var outline = current.GetComponent<Outline>();
            if (outline == null) outline = current.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.58f, 0.64f, 0.72f, 0.8f);
            outline.effectDistance = new Vector2(1f, -1f);
            return current;
        }

        private Button ResolveOrCreateButton(Button current, string objectName, string label, Vector2 position, Vector2 size, out Text labelText)
        {
            if (current == null && _panel.Find(objectName) is RectTransform found) current = found.GetComponent<Button>();
            if (current != null)
            {
                var labelTransform = current.transform.Find("Label");
                labelText = labelTransform != null ? labelTransform.GetComponent<Text>() : current.GetComponentInChildren<Text>(true);
                return current;
            }

            var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.SetParent(_panel, false);
            buttonRect.anchorMin = new Vector2(0.5f, 1f);
            buttonRect.anchorMax = new Vector2(0.5f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.sizeDelta = size;
            buttonRect.anchoredPosition = position;
            var image = buttonObject.GetComponent<Image>();
            current = buttonObject.GetComponent<Button>();
            current.targetGraphic = image;
            labelText = CreateTextChild("Label", buttonRect, label, 24, Color.white, TextAnchor.MiddleCenter);
            return current;
        }

        private static Image ResolveOrCreateImage(Image current, string objectName, Transform parent, Color color)
        {
            if (current == null && parent.Find(objectName) is RectTransform found) current = found.GetComponent<Image>();
            if (current != null) return current;

            var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            var rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            current = imageObject.GetComponent<Image>();
            current.color = color;
            return current;
        }

        private Text ResolveOrCreateText(Text current, string objectName, Vector2 position, Vector2 size, int fontSize, string value)
        {
            if (current == null && _panel.Find(objectName) is RectTransform found) current = found.GetComponent<Text>();
            if (current != null) return current;

            var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            var rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(_panel, false);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            current = textObject.GetComponent<Text>();
            current.font = ResolveUiFont();
            current.fontSize = fontSize;
            current.color = Color.white;
            current.alignment = TextAnchor.MiddleCenter;
            current.horizontalOverflow = HorizontalWrapMode.Wrap;
            current.verticalOverflow = VerticalWrapMode.Truncate;
            current.raycastTarget = false;
            current.supportRichText = false;
            current.text = value;
            return current;
        }

        private static Text CreateTextChild(string objectName, RectTransform parent, string value, int fontSize, Color color, TextAnchor alignment)
        {
            var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            var rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(18f, 4f);
            rect.offsetMax = new Vector2(-18f, -4f);
            var text = textObject.GetComponent<Text>();
            text.font = ResolveUiFont();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        private static void ReplaceListener(Button button, UnityAction action)
        {
            if (button == null) return;
            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private static Font ResolveUiFont()
        {
            if (NoticeTheme.Font != null) return NoticeTheme.Font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
