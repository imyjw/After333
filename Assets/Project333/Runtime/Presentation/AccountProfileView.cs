using System;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // 2026-12-10 (CC-20261210-02): profile window opened by tapping the start screen's account
    // panel. Shows nickname, permanent player code (with a copy icon to its right) and the current
    // run. Created at runtime only, so it never changes the saved scene.
    [DisallowMultipleComponent]
    public sealed class AccountProfileView : MonoBehaviour
    {
        // Above the gift inbox (29990), below the login gate / nickname window (29995) and settings (30000).
        public const int SortingOrder = NoticeTheme.StartPopupOrder;
        public const string TitleText = "프로필";
        public const string HintMessage = "문의하실 때 플레이어 코드를 알려주세요.";
        public const string CopiedMessage = "플레이어 코드를 복사했습니다.";
        public const string MissingCodeText = "확인 중";
        private static readonly Color LabelColor = new Color(0.66f, 0.72f, 0.8f, 1f);
        private static readonly Color ValueColor = new Color(0.96f, 0.97f, 0.99f, 1f);
        private static readonly Color HintColor = new Color(0.66f, 0.72f, 0.8f, 1f);
        private static readonly Color CopiedColor = new Color(1f, 0.85f, 0.42f, 1f);
        private const float LabelX = -300f;
        private const float ValueX = -90f;
        private static Sprite _copyIconSprite;

        private Image _backdrop;
        private RectTransform _panel;
        private Text _titleText;
        private Text _nicknameRowLabel;
        private Text _playerCodeRowLabel;
        private Text _runRowLabel;
        private Text _nicknameValue;
        private Text _codeValue;
        private Text _runValue;
        private Text _feedbackText;
        private Button _copyButton;
        private Button _closeButton;
        private string _playerCode = string.Empty;
        private bool _showingCopiedFeedback;
        private bool _subscribedLanguageChanged;

        private Text _copyDone;
        private Button _changeButton;
        public event Func<string> ChangeNickname;
        public event Action Closed;

        public bool IsOpen => gameObject.activeSelf;
        public string NicknameText => _nicknameValue != null ? _nicknameValue.text : string.Empty;
        public string PlayerCodeText => _codeValue != null ? _codeValue.text : string.Empty;
        public string RunText => _runValue != null ? _runValue.text : string.Empty;
        public string FeedbackText => _feedbackText != null ? _feedbackText.text : string.Empty;
        public Button CopyButton => _copyButton;
        public RectTransform PanelRect => _panel;

        public static AccountProfileView Create(Scene scene)
        {
            var root = new GameObject("AccountProfileCanvas", typeof(RectTransform));
            if (scene.IsValid() && root.scene != scene) SceneManager.MoveGameObjectToScene(root, scene);
            var view = root.AddComponent<AccountProfileView>();
            view.Build();
            root.SetActive(false);
            return view;
        }

        public void Build()
        {
            if (_panel != null) return;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();

            // Tapping outside the panel closes the window.
            _backdrop = CreateImage("Backdrop", transform, new Color(0f, 0f, 0f, 0.5f));
            Stretch(_backdrop.rectTransform);
            var backdropButton = _backdrop.gameObject.AddComponent<Button>();
            backdropButton.transition = Selectable.Transition.None;
            backdropButton.onClick.AddListener(Close);

            var panelImage = CreateImage("Panel", transform, NoticeTheme.PanelColor);
            _panel = panelImage.rectTransform;
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.sizeDelta = new Vector2(680f, 380f);
            _panel.anchoredPosition = Vector2.zero;
            NoticeTheme.Panel(panelImage, true);

            _titleText = CreateText("TitleText", After333Localization.T("profile.title", TitleText), 32, new Color(1f, 0.9f, 0.62f, 1f), TextAnchor.MiddleCenter);
            Place(_titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(560f, 52f));

            _closeButton = CreateButton("CloseButton", "X", new Vector2(56f, 56f));
            var closeRect = (RectTransform)_closeButton.transform;
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-16f, -16f);
            _closeButton.onClick.AddListener(Close);

            _nicknameRowLabel = CreateRowLabel("NicknameLabel", After333Localization.T("profile.label_nickname"), -110f);
            NoticeTheme.Frame(_panel, _titleText);
            _nicknameValue = CreateRowValue("NicknameValue", -110f, 224f);
            _nicknameValue.resizeTextForBestFit = true;
            _nicknameValue.resizeTextMinSize = 16;
            _nicknameValue.resizeTextMaxSize = 26;
            _nicknameValue.horizontalOverflow = HorizontalWrapMode.Wrap;
            _changeButton = CreateButton("ChangeNickname", "", new Vector2(178, 52));
            Place((RectTransform)_changeButton.transform, new Vector2(1, .5f), new Vector2(305, -110), new Vector2(178, 52));
            _changeButton.image.color = new Color(.055f, .41f, .43f);
            _changeButton.onClick.AddListener(() =>
            {
                if (ChangeNickname == null) return;
                var reason = ChangeNickname();
                if (string.IsNullOrEmpty(reason)) Close();
                else
                {
                    _showingCopiedFeedback = false;
                    SetFeedback(reason, CopiedColor);
                }
            });
            _copyDone = CreateText("CopyDone", "", 18, CopiedColor, TextAnchor.MiddleLeft);
            Place(_copyDone.rectTransform, new Vector2(0, .5f), new Vector2(232, -178), new Vector2(98, 40));
            _playerCodeRowLabel = CreateRowLabel("PlayerCodeLabel", After333Localization.T("profile.label_player_code"), -178f);
            _codeValue = CreateRowValue("PlayerCodeValue", -178f, 240f);
            _runRowLabel = CreateRowLabel("RunLabel", After333Localization.T("profile.label_run"), -246f);
            _runValue = CreateRowValue("RunValue", -246f, 410f);
            _runValue.fontSize = 24;
            _runValue.horizontalOverflow = HorizontalWrapMode.Wrap;
            _runValue.rectTransform.sizeDelta = new Vector2(410f, 64f);

            _copyButton = CreateCopyButton();
            _copyButton.onClick.AddListener(PressCopy);

            _feedbackText = CreateText("FeedbackText", After333Localization.T("profile.hint", HintMessage), 22, HintColor, TextAnchor.MiddleCenter);
            Place(_feedbackText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -318f), new Vector2(620f, 44f));
            SubscribeLanguageChanged();
        }

        private void OnEnable()
        {
            SubscribeLanguageChanged();
            RefreshLocalizedLabels();
        }

        private void OnDisable() => UnsubscribeLanguageChanged();
        private void OnDestroy() => UnsubscribeLanguageChanged();

        private void SubscribeLanguageChanged()
        {
            if (_subscribedLanguageChanged) return;
            After333Localization.LanguageChanged += HandleLanguageChanged;
            _subscribedLanguageChanged = true;
        }

        private void UnsubscribeLanguageChanged()
        {
            if (!_subscribedLanguageChanged) return;
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            _subscribedLanguageChanged = false;
        }

        private void HandleLanguageChanged(GameLanguage _) => RefreshLocalizedLabels();

        private void RefreshLocalizedLabels()
        {
            if (_titleText != null) _titleText.text = After333Localization.T("profile.title", TitleText);
            if (_changeButton != null)
            {
                _changeButton.gameObject.SetActive(ChangeNickname != null);
                var label = _changeButton.GetComponentInChildren<Text>(true);
                label.fontSize = 19;
                label.text = After333Localization.T("settings.change_nickname");
            }
            if (_nicknameRowLabel != null) _nicknameRowLabel.text = After333Localization.T("profile.label_nickname");
            if (_playerCodeRowLabel != null) _playerCodeRowLabel.text = After333Localization.T("profile.label_player_code");
            if (_runRowLabel != null) _runRowLabel.text = After333Localization.T("profile.label_run");
            if (_codeValue != null && string.IsNullOrEmpty(_playerCode))
            {
                _codeValue.text = After333Localization.T("profile.missing_code", MissingCodeText);
            }
            if (_feedbackText != null)
            {
                SetFeedback(
                    _showingCopiedFeedback
                        ? After333Localization.T("profile.copied", CopiedMessage)
                        : After333Localization.T("profile.hint", HintMessage),
                    _showingCopiedFeedback ? CopiedColor : HintColor);
            }
        }

        public void Show(string nickname, string playerCode, string runSummary)
        {
            Build();
            _playerCode = playerCode ?? string.Empty;
            _showingCopiedFeedback = false;
            _nicknameValue.text = string.IsNullOrWhiteSpace(nickname) ? "-" : nickname;
            _codeValue.text = string.IsNullOrEmpty(_playerCode)
                ? After333Localization.T("profile.missing_code", MissingCodeText)
                : NicknameRules.FormatPlayerCode(_playerCode);
            _runValue.text = runSummary ?? string.Empty;
            RefreshLocalizedLabels();
            SetFeedback(After333Localization.T("profile.hint", HintMessage), HintColor);
            _copyButton.gameObject.SetActive(!string.IsNullOrEmpty(_playerCode));
            PlaceCopyButton();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        // Keeps an open window current (e.g. a run summary that changed) without resetting the copy notice.
        public void Refresh(string nickname, string playerCode, string runSummary)
        {
            if (!IsOpen) return;
            var wasCopied = _showingCopiedFeedback;
            var feedback = FeedbackText;
            var color = _feedbackText.color;
            Show(nickname, playerCode, runSummary);
            _showingCopiedFeedback = wasCopied;
            SetFeedback(
                wasCopied
                    ? After333Localization.T("profile.copied", CopiedMessage)
                    : feedback,
                color);
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        public void PressCopy()
        {
            if (string.IsNullOrEmpty(_playerCode)) return;
            GUIUtility.systemCopyBuffer = NicknameRules.FormatPlayerCode(_playerCode);
            _showingCopiedFeedback = true;
            SetFeedback(After333Localization.T("profile.copied", CopiedMessage), CopiedColor);
        }

        private void SetFeedback(string message, Color color)
        {
            if (_feedbackText == null) return;
            _copyDone.text = _showingCopiedFeedback ? After333Localization.T("profile.done") : "";
            _feedbackText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _feedbackText.resizeTextForBestFit = true;
            _feedbackText.resizeTextMinSize = 16;
            _feedbackText.resizeTextMaxSize = 22;
            _feedbackText.text = message ?? string.Empty;
            _feedbackText.color = color;
        }

        // Copy icon sits just right of the code text.
        private void PlaceCopyButton()
        {
            if (_copyButton == null || _codeValue == null) return;
            var width = Mathf.Clamp(_codeValue.preferredWidth, 80f, 240f);
            var rect = (RectTransform)_copyButton.transform;
            rect.anchoredPosition = new Vector2(ValueX + width + 16f, -178f);
        }

        private Text CreateRowLabel(string name, string value, float y)
        {
            var label = CreateText(name, value, 24, LabelColor, TextAnchor.MiddleLeft);
            Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(LabelX, y), new Vector2(200f, 48f));
            return label;
        }

        private Text CreateRowValue(string name, float y, float width)
        {
            var value = CreateText(name, string.Empty, 28, ValueColor, TextAnchor.MiddleLeft);
            Place(value.rectTransform, new Vector2(0f, 0.5f), new Vector2(ValueX, y), new Vector2(width, 48f));
            return value;
        }

        private Button CreateCopyButton()
        {
            var image = CreateImage("CopyCodeButton", _panel, new Color(0.13f, 0.18f, 0.24f, 1f));
            var rect = image.rectTransform;
            Place(rect, new Vector2(0f, 0.5f), new Vector2(ValueX + 200f, -178f), new Vector2(60f, 60f));
            NoticeTheme.Panel(image, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(0.72f, 0.8f, 0.91f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.55f, 0.67f, 0.82f, 1f);
            colors.selectedColor = colors.normalColor;
            button.colors = colors;

            var icon = CreateImage("CopyIcon", rect, Color.white);
            icon.sprite = CopyIconSprite;
            icon.raycastTarget = false;
            var iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(36f, 36f);
            iconRect.anchoredPosition = Vector2.zero;
            return button;
        }

        // 16x16 pixel "two sheets" copy mark, drawn in code (no new image asset).
        public static Sprite CopyIconSprite
        {
            get
            {
                if (_copyIconSprite != null) return _copyIconSprite;
                const int size = 16;
                var pixels = new Color[size * size];
                void Outline(int x0, int y0, int x1, int y1, bool clearInside)
                {
                    for (var y = y0; y <= y1; y++)
                    for (var x = x0; x <= x1; x++)
                    {
                        var edge = x == x0 || x == x1 || y == y0 || y == y1;
                        if (edge) pixels[y * size + x] = Color.white;
                        else if (clearInside) pixels[y * size + x] = Color.clear;
                    }
                }

                Outline(1, 5, 10, 14, false);   // back sheet (top-left)
                Outline(5, 1, 14, 10, true);    // front sheet (bottom-right) hides the back lines
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "ProfileCopyIcon",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                _copyIconSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
                _copyIconSprite.name = "ProfileCopyIcon";
                return _copyIconSprite;
            }
        }

        private Button CreateButton(string name, string label, Vector2 size)
        {
            var image = CreateImage(name, _panel, NoticeTheme.PanelColor);
            image.rectTransform.sizeDelta = size;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = CreateText("Label", label, 26, ValueColor, TextAnchor.MiddleCenter, image.rectTransform);
            Stretch(text.rectTransform);
            NoticeTheme.Button(button);
            return button;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private Text CreateText(string name, string value, int size, Color color, TextAnchor alignment, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent != null ? parent : _panel, false);
            var text = go.GetComponent<Text>();
            NoticeTheme.Text(text, size);
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            text.text = value;
            return text;
        }

        private static void Place(RectTransform rect, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
