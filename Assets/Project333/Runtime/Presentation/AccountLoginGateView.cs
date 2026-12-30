using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // Start-screen login gate.
    // - 2026-12-09 (CC-20261209-01): Google sign-in only (Game ID form removed; server keeps
    //   /auth/register and /auth/login for test tools).
    // - 2026-12-09 (CC-20261209-02): terms of service + privacy policy agreement with tappable
    //   link words, "aged 14 or over" confirmation, Google-style button, consent-only mode for an
    //   already signed-in account that has not agreed to the current versions, pixel panel style.
    [DisallowMultipleComponent]
    public sealed class AccountLoginGateView : MonoBehaviour
    {
        // Above tutorial/gifts/wallet, while the settings gear and menu remain at 30000.
        public const int SortingOrder = 29995;
        public const string DefaultStatus = "약관에 동의한 뒤 Google 계정으로 로그인해주세요.";
        public const string ConsentOnlyStatus = "서비스를 계속 이용하려면 약관 동의가 필요합니다.";
        public const string GoogleButtonText = "Google 계정으로 로그인";
        public const string ContinueButtonText = "동의하고 계속하기";
        public const string GoogleLogoResourcePath = "Project333/UI/GoogleG";
        private const int ConsentLayoutVersion = 3;
        private const float DotIntervalSeconds = 0.4f;
        private static readonly Color LinkColor = new Color(0.55f, 0.85f, 1f, 1f);
        private static readonly Color BodyTextColor = new Color(0.93f, 0.95f, 0.98f, 1f);
        private static readonly Color InfoStatusColor = new Color(0.74f, 0.79f, 0.86f, 1f);
        private static readonly Color ErrorStatusColor = new Color(1f, 0.52f, 0.46f, 1f);
        private static readonly Color CheckColor = new Color(1f, 0.82f, 0.36f, 1f);
        private static readonly string[] ObsoleteControlNames =
        {
            "GameIdInput", "PasswordInput", "DisplayNameInput", "LoginButton", "RegisterButton",
            "GuestButton", "CloseButton"
        };

        private Canvas _canvas;
        private readonly Vector3[] _screenCorners = new Vector3[4];
        [SerializeField, HideInInspector] private int _layoutVersion;
        [SerializeField] private Image _backdrop;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _statusText;
        [SerializeField] private Button _googleButton;
        [SerializeField] private Text _googleButtonLabel;
        [SerializeField] private Image _googleLogo;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Text _continueButtonLabel;
        [SerializeField] private Toggle _termsToggle;
        [SerializeField] private Toggle _ageToggle;
        [SerializeField] private Button _termsLink;
        [SerializeField] private Button _privacyLink;

        private bool _consentOnly;
        private bool _busy;
        private int _dotCount;
        private float _nextDotAt;
        private Text _termsLinkLabel;
        private Text _termsJoinLabel;
        private Text _privacyLinkLabel;
        private Text _termsSuffixLabel;
        private Text _ageLabel;
        private string _lastStatus = string.Empty;
        private bool _lastStatusIsError;
        private bool _lastGoogleAvailable = true;
        private string _lastGoogleUnavailableLabel = string.Empty;
        private bool _subscribedLanguageChanged;

        public bool HasRequiredConsent => _termsToggle != null && _termsToggle.isOn && _ageToggle != null && _ageToggle.isOn;
        public bool IsConsentOnlyMode => _consentOnly;

        public void EnsureEditableHierarchy()
        {
            var rootRect = GetComponent<RectTransform>();
            if (rootRect == null)
            {
                rootRect = gameObject.AddComponent<RectTransform>();
            }

            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            var canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
            }

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            _canvas = canvas;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = gameObject.AddComponent<CanvasScaler>();
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            if (GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            _backdrop = ResolveOrCreateImage(
                _backdrop,
                "Backdrop",
                transform,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                new Color(0.005f, 0.012f, 0.02f, 0.55f));
            _backdrop.raycastTarget = true;
            _backdrop.transform.SetAsFirstSibling();
            ApplyBackdropLayout();

            _panel = ResolveOrCreatePanel(_panel);
            _titleText = ResolveOrCreateText(_titleText, "TitleText", _panel, new Vector2(0f, -26f), new Vector2(780f, 52f), 32, After333Localization.T("login.title_login"));
            foreach (var name in ObsoleteControlNames)
            {
                RemoveObsoleteControl(name);
            }

            EnsureConsentRows();
            _googleButton = ResolveOrCreateButton(_googleButton, "GoogleButton", After333Localization.T("login.google_button", GoogleButtonText),
                new Vector2(0f, -250f), new Vector2(560f, 80f), out _googleButtonLabel);
            _googleLogo = EnsureGoogleLogo();
            _continueButton = ResolveOrCreateButton(_continueButton, "ContinueButton", After333Localization.T("login.continue_button", ContinueButtonText),
                new Vector2(0f, -250f), new Vector2(560f, 80f), out _continueButtonLabel);
            _statusText = ResolveOrCreateText(_statusText, "StatusText", _panel, new Vector2(0f, -346f), new Vector2(780f, 64f), 22, After333Localization.T("login.default_status", DefaultStatus));
            ApplyConsentLayoutOnce();
            ApplyStyle();
            NoticeTheme.Frame(_panel, _titleText);
            ApplyMode();
            SubscribeLanguageChanged();
            RefreshLocalizedLabels();
        }

        private void OnEnable()
        {
            ApplyBackdropLayout();
            SubscribeLanguageChanged();
            RefreshLocalizedLabels();
        }

        private void OnDisable() => UnsubscribeLanguageChanged();
        private void OnDestroy() => UnsubscribeLanguageChanged();
        private void OnRectTransformDimensionsChange() => ApplyBackdropLayout();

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
            ApplyMode();
            if (_termsLinkLabel != null) _termsLinkLabel.text = After333Localization.T("login.terms_link");
            if (_termsJoinLabel != null) _termsJoinLabel.text = After333Localization.T("login.terms_join");
            if (_privacyLinkLabel != null) _privacyLinkLabel.text = After333Localization.T("login.privacy_link");
            if (_termsSuffixLabel != null) _termsSuffixLabel.text = After333Localization.T("login.terms_suffix");
            if (_ageLabel != null) _ageLabel.text = After333Localization.T("login.age_label");

            if (_statusText != null && string.IsNullOrWhiteSpace(_lastStatus))
            {
                _statusText.text = _consentOnly
                    ? After333Localization.T("login.consent_only_status", ConsentOnlyStatus)
                    : After333Localization.T("login.default_status", DefaultStatus);
                _statusText.color = _lastStatusIsError ? ErrorStatusColor : InfoStatusColor;
            }

            if (_busy)
            {
                ApplyBusyLabel();
            }
            else
            {
                if (_googleButtonLabel != null)
                {
                    _googleButtonLabel.text = _lastGoogleAvailable
                        ? After333Localization.T("login.google_button", GoogleButtonText)
                        : string.IsNullOrWhiteSpace(_lastGoogleUnavailableLabel)
                            ? After333Localization.T("login.google_preparing")
                            : _lastGoogleUnavailableLabel;
                }

                if (_continueButtonLabel != null)
                {
                    _continueButtonLabel.text = After333Localization.T("login.continue_button", ContinueButtonText);
                }
            }
        }

        private void LateUpdate()
        {
            ApplyBackdropLayout();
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

            // This view lives inside the start screen's safe area. Convert the
            // actual root Canvas corners back into its local coordinates so only
            // the dim/input blocker extends through cutout margins and rotation.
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
            if (rect.localScale != Vector3.one) rect.localScale = Vector3.one;
            if (rect.localRotation != Quaternion.identity) rect.localRotation = Quaternion.identity;
            if (rect.sizeDelta != size) rect.sizeDelta = size;
            if (rect.anchoredPosition != position) rect.anchoredPosition = position;
        }

        public void Bind(UnityAction googleAction, UnityAction continueAction, UnityAction openTerms, UnityAction openPrivacy)
        {
            BindButton(_googleButton, googleAction);
            BindButton(_continueButton, continueAction);
            BindButton(_termsLink, openTerms);
            BindButton(_privacyLink, openPrivacy);
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }
        }

        // Pre-ticks both boxes when this device already agreed to the current versions.
        public void SetConsentChecked(bool termsAgreed, bool ageConfirmed)
        {
            if (_termsToggle != null) _termsToggle.SetIsOnWithoutNotify(termsAgreed);
            if (_ageToggle != null) _ageToggle.SetIsOnWithoutNotify(ageConfirmed);
            ApplyActionReadiness();
        }

        public void SetConsentOnlyMode(bool consentOnly)
        {
            if (_consentOnly == consentOnly) return;
            _consentOnly = consentOnly;
            ApplyMode();
        }

        public void SetState(bool busy, string status, bool googleAvailable) =>
            SetState(busy, status, false, googleAvailable, null);

        public void SetState(bool busy, string status, bool googleAvailable, string googleUnavailableLabel) =>
            SetState(busy, status, false, googleAvailable, googleUnavailableLabel);

        // statusIsError shows the line in the error colour; googleUnavailableLabel says why Google is off.
        public void SetState(bool busy, string status, bool statusIsError, bool googleAvailable, string googleUnavailableLabel)
        {
            _busy = busy;
            _lastStatus = status ?? string.Empty;
            _lastStatusIsError = statusIsError;
            _lastGoogleAvailable = googleAvailable;
            _lastGoogleUnavailableLabel = googleUnavailableLabel ?? string.Empty;

            if (_statusText != null)
            {
                _statusText.text = string.IsNullOrWhiteSpace(status)
                    ? _consentOnly
                        ? After333Localization.T("login.consent_only_status", ConsentOnlyStatus)
                        : After333Localization.T("login.default_status", DefaultStatus)
                    : status;
                _statusText.color = statusIsError ? ErrorStatusColor : InfoStatusColor;
            }

            // Kept tappable without consent so a tap can explain what is missing.
            SetInteractable(_googleButton, !busy && googleAvailable);
            SetInteractable(_continueButton, !busy);
            if (_googleButtonLabel != null && !busy)
            {
                _googleButtonLabel.text = googleAvailable
                    ? After333Localization.T("login.google_button", GoogleButtonText)
                    : string.IsNullOrWhiteSpace(googleUnavailableLabel)
                        ? After333Localization.T("login.google_preparing")
                        : googleUnavailableLabel;
            }

            if (_continueButtonLabel != null && !busy)
            {
                _continueButtonLabel.text = After333Localization.T("login.continue_button", ContinueButtonText);
            }

            if (busy) ApplyBusyLabel();
            ApplyActionReadiness();
        }

        private void ApplyBusyLabel()
        {
            var dots = new string('.', _dotCount);
            if (_googleButtonLabel != null) _googleButtonLabel.text = After333Localization.Tf("login.logging_in", dots);
            if (_continueButtonLabel != null) _continueButtonLabel.text = After333Localization.Tf("login.processing", dots);
        }

        // The action button looks dimmed until both required boxes are ticked.
        private void ApplyActionReadiness()
        {
            void Highlight(Toggle toggle)
            {
                if (toggle == null) return;
                toggle.transform.parent.GetComponent<Image>().color = toggle.isOn
                    ? new Color(.06f, .45f, .41f, .32f) : new Color(.14f, .21f, .3f, .32f);
            }
            Highlight(_termsToggle);
            Highlight(_ageToggle);
            var ready = HasRequiredConsent;
            SetGroupAlpha(_googleButton, ready ? 1f : 0.55f);
            SetGroupAlpha(_continueButton, ready ? 1f : 0.55f);
        }

        private static void SetGroupAlpha(Button button, float alpha)
        {
            if (button == null) return;
            var group = button.GetComponent<CanvasGroup>();
            if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
            group.alpha = alpha;
        }

        private void ApplyMode()
        {
            if (_titleText != null)
            {
                _titleText.text = _consentOnly
                    ? After333Localization.T("login.title_consent")
                    : After333Localization.T("login.title_login");
            }
            if (_googleButton != null) _googleButton.gameObject.SetActive(!_consentOnly);
            if (_continueButton != null) _continueButton.gameObject.SetActive(_consentOnly);
        }

        private void EnsureConsentRows()
        {
            var termsRow = ResolveOrCreateRow("TermsRow", -96f);
            _termsToggle = ResolveOrCreateToggle(_termsToggle, termsRow);
            _termsLink = ResolveOrCreateLink(_termsLink, termsRow, "TermsLink", After333Localization.T("login.terms_link"));
            _termsLinkLabel = _termsLink != null ? _termsLink.GetComponent<Text>() : null;
            _termsJoinLabel = ResolveOrCreateRowText(termsRow, "TermsJoin", After333Localization.T("login.terms_join"));
            _privacyLink = ResolveOrCreateLink(_privacyLink, termsRow, "PrivacyLink", After333Localization.T("login.privacy_link"));
            _privacyLinkLabel = _privacyLink != null ? _privacyLink.GetComponent<Text>() : null;
            _termsSuffixLabel = ResolveOrCreateRowText(termsRow, "TermsSuffix", After333Localization.T("login.terms_suffix"));
            BindRowToggle(termsRow, _termsToggle);

            var ageRow = ResolveOrCreateRow("AgeRow", -160f);
            _ageToggle = ResolveOrCreateToggle(_ageToggle, ageRow);
            _ageLabel = ResolveOrCreateRowText(ageRow, "AgeLabel", After333Localization.T("login.age_label"));
            BindRowToggle(ageRow, _ageToggle);

            _termsToggle.onValueChanged.RemoveListener(OnConsentToggleChanged);
            _termsToggle.onValueChanged.AddListener(OnConsentToggleChanged);
            _ageToggle.onValueChanged.RemoveListener(OnConsentToggleChanged);
            _ageToggle.onValueChanged.AddListener(OnConsentToggleChanged);
        }

        private void OnConsentToggleChanged(bool _) => ApplyActionReadiness();

        private RectTransform ResolveOrCreateRow(string name, float y)
        {
            var row = _panel.Find(name) as RectTransform;
            if (row == null)
            {
                row = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup)).transform;
                row.SetParent(_panel, false);
                row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
                row.pivot = new Vector2(0.5f, 1f);
                row.anchoredPosition = new Vector2(0f, y);
                row.sizeDelta = new Vector2(780f, 56f);
            }

            row.sizeDelta = new Vector2(780, 61);
            row.anchoredPosition = new Vector2(0, y);
            // The whole row toggles its box (larger touch target); link words sit above it.
            var image = row.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 4f;
            layout.padding = new RectOffset(8, 8, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            return row;
        }

        private static void BindRowToggle(RectTransform row, Toggle toggle)
        {
            var button = row.GetComponent<Button>();
            var box = (RectTransform)toggle.transform.Find("Box");
            box.sizeDelta = new Vector2(44, 44);
            toggle.graphic.rectTransform.sizeDelta = new Vector2(28, 28);
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => { if (toggle != null && toggle.IsInteractable()) toggle.isOn = !toggle.isOn; });
        }

        private Toggle ResolveOrCreateToggle(Toggle current, RectTransform row)
        {
            if (current == null && row.Find("Toggle") is RectTransform found) current = found.GetComponent<Toggle>();
            if (current != null) return current;

            var go = new GameObject("Toggle", typeof(RectTransform), typeof(LayoutElement), typeof(Toggle));
            var rect = (RectTransform)go.transform;
            rect.SetParent(row, false);
            var element = go.GetComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = 52f;
            element.flexibleWidth = 0f;

            var box = new GameObject("Box", typeof(RectTransform), typeof(Image), typeof(Outline));
            var boxRect = (RectTransform)box.transform;
            boxRect.SetParent(rect, false);
            boxRect.anchorMin = boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.sizeDelta = new Vector2(36f, 36f);
            var boxImage = box.GetComponent<Image>();
            boxImage.color = new Color(0.05f, 0.07f, 0.1f, 1f);
            var outline = box.GetComponent<Outline>();
            outline.effectColor = new Color(0.75f, 0.8f, 0.88f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            // Pixel style: a solid square instead of a glyph that a font might not have.
            var check = new GameObject("Check", typeof(RectTransform), typeof(Image));
            var checkRect = (RectTransform)check.transform;
            checkRect.SetParent(boxRect, false);
            checkRect.anchorMin = checkRect.anchorMax = new Vector2(0.5f, 0.5f);
            checkRect.sizeDelta = new Vector2(20f, 20f);
            var checkImage = check.GetComponent<Image>();
            checkImage.color = CheckColor;
            checkImage.raycastTarget = false;

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = boxImage;
            toggle.graphic = checkImage;
            toggle.isOn = false;
            return toggle;
        }

        private Button ResolveOrCreateLink(Button current, RectTransform row, string name, string label)
        {
            if (current == null && row.Find(name) is RectTransform found) current = found.GetComponent<Button>();
            if (current == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Button));
                go.transform.SetParent(row, false);
                var underline = new GameObject("Underline", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                var lineRect = (RectTransform)underline.transform;
                lineRect.SetParent(go.transform, false);
                lineRect.anchorMin = new Vector2(0f, 0.5f);
                lineRect.anchorMax = new Vector2(1f, 0.5f);
                lineRect.pivot = new Vector2(0.5f, 1f);
                lineRect.anchoredPosition = new Vector2(0f, -14f);
                lineRect.sizeDelta = new Vector2(0f, 2f);
                underline.GetComponent<LayoutElement>().ignoreLayout = true;
                var lineImage = underline.GetComponent<Image>();
                lineImage.color = LinkColor;
                lineImage.raycastTarget = false;
                current = go.GetComponent<Button>();
            }

            var text = current.GetComponent<Text>();
            StyleRowText(text, label, LinkColor);
            text.raycastTarget = true;
            current.targetGraphic = text;
            current.transition = Selectable.Transition.ColorTint;
            return current;
        }

        private Text ResolveOrCreateRowText(RectTransform row, string name, string value)
        {
            var text = row.Find(name)?.GetComponent<Text>();
            if (text == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Text));
                go.transform.SetParent(row, false);
                text = go.GetComponent<Text>();
            }

            StyleRowText(text, value, BodyTextColor);
            text.raycastTarget = false;
            return text;
        }

        private static void StyleRowText(Text text, string value, Color color)
        {
            text.font = ResolveUiFont();
            text.fontSize = 24;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.text = value;
        }

        private Image EnsureGoogleLogo()
        {
            if (_googleButton == null) return null;
            var logo = _googleLogo;
            if (logo == null && _googleButton.transform.Find("GoogleLogo") is RectTransform found) logo = found.GetComponent<Image>();
            if (logo == null)
            {
                var go = new GameObject("GoogleLogo", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(_googleButton.transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(24f, 0f);
                rect.sizeDelta = new Vector2(36f, 36f);
                logo = go.GetComponent<Image>();
                logo.preserveAspect = true;
                logo.raycastTarget = false;
            }

            // Official Google "G" mark (see docs). Without the file the button shows text only.
            if (logo.sprite == null) logo.sprite = Resources.Load<Sprite>(GoogleLogoResourcePath);
            logo.enabled = logo.sprite != null;
            return logo;
        }

        // Existing scenes were laid out for older forms. Arrange once; later Inspector edits stay.
        private void ApplyConsentLayoutOnce()
        {
            if (_layoutVersion >= ConsentLayoutVersion) return;
            // Below the logo baked into the start background.
            Place(_panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(860f, 430f));
            Place(_titleText != null ? _titleText.rectTransform : null, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(780f, 52f));
            Place(_googleButton != null ? (RectTransform)_googleButton.transform : null, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(560f, 80f));
            Place(_continueButton != null ? (RectTransform)_continueButton.transform : null, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(560f, 80f));
            Place(_statusText != null ? _statusText.rectTransform : null, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -346f), new Vector2(780f, 64f));
            if (_backdrop != null) _backdrop.color = new Color(0.005f, 0.012f, 0.02f, 0.55f);
            _layoutVersion = ConsentLayoutVersion;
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
                _titleText.alignment = TextAnchor.MiddleCenter;
            }

            if (_statusText != null)
            {
                _statusText.font = ResolveUiFont();
                _statusText.fontSize = 22;
                _statusText.alignment = TextAnchor.MiddleCenter;
                _statusText.horizontalOverflow = HorizontalWrapMode.Wrap;
                _statusText.verticalOverflow = VerticalWrapMode.Truncate;
            }

            // Google sign-in branding: white button, dark text, official "G" on the left.
            if (_googleButton != null)
            {
                var image = _googleButton.GetComponent<Image>();
                image.sprite = null;
                image.color = Color.white;
                var outline = _googleButton.GetComponent<Outline>();
                if (outline == null) outline = _googleButton.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.45f, 0.47f, 0.5f, 1f);
                outline.effectDistance = new Vector2(1f, -1f);
                var colors = _googleButton.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
                colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
                colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.7f);
                _googleButton.colors = colors;
            }

            if (_googleButtonLabel != null)
            {
                _googleButtonLabel.font = ResolveRuntimeFont();
                _googleButtonLabel.fontSize = 26;
                _googleButtonLabel.fontStyle = FontStyle.Normal;
                _googleButtonLabel.color = new Color(0.12f, 0.12f, 0.12f, 1f);
                _googleButtonLabel.alignment = TextAnchor.MiddleCenter;
                var labelRect = _googleButtonLabel.rectTransform;
                labelRect.offsetMin = new Vector2(_googleLogo != null && _googleLogo.enabled ? 72f : 18f, 4f);
                labelRect.offsetMax = new Vector2(-18f, -4f);
            }

            if (_continueButton != null)
            {
                NoticeTheme.Button(_continueButton);
            }
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            if (rect == null) return;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private RectTransform ResolveOrCreatePanel(RectTransform current)
        {
            if (current == null && transform.Find("Panel") is RectTransform found)
            {
                current = found;
            }

            if (current != null)
            {
                return current;
            }

            var panelObject = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            current = panelObject.GetComponent<RectTransform>();
            current.SetParent(transform, false);
            current.anchorMin = new Vector2(0.5f, 0.5f);
            current.anchorMax = new Vector2(0.5f, 0.5f);
            current.pivot = new Vector2(0.5f, 0.5f);
            current.sizeDelta = new Vector2(860f, 430f);
            current.anchoredPosition = new Vector2(0f, -170f);
            panelObject.GetComponent<Image>().color = new Color(0.025f, 0.05f, 0.075f, 0.98f);
            return current;
        }

        private void RemoveObsoleteControl(string objectName)
        {
            if (_panel == null || string.IsNullOrWhiteSpace(objectName))
            {
                return;
            }

            var obsoleteTransform = _panel.Find(objectName);
            if (obsoleteTransform == null)
            {
                return;
            }

            obsoleteTransform.gameObject.SetActive(false);
            if (UnityEngine.Application.isPlaying)
            {
                Destroy(obsoleteTransform.gameObject);
            }
            else
            {
                DestroyImmediate(obsoleteTransform.gameObject);
            }
        }

        private Button ResolveOrCreateButton(
            Button current,
            string objectName,
            string label,
            Vector2 position,
            Vector2 size,
            out Text labelText)
        {
            if (current == null && _panel.Find(objectName) is RectTransform found)
            {
                current = found.GetComponent<Button>();
            }

            if (current != null)
            {
                var labelTransform = current.transform.Find("Label");
                labelText = labelTransform != null ? labelTransform.GetComponent<Text>() : null;
                if (labelText == null) labelText = current.GetComponentInChildren<Text>(true);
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
            image.color = new Color(0.07f, 0.34f, 0.48f, 0.98f);

            current = buttonObject.GetComponent<Button>();
            current.targetGraphic = image;
            labelText = CreateTextChild(
                "Label",
                buttonRect,
                label,
                24,
                Color.white,
                TextAnchor.MiddleCenter);
            return current;
        }

        private static Image ResolveOrCreateImage(
            Image current,
            string objectName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            if (current == null && parent.Find(objectName) is RectTransform found)
            {
                current = found.GetComponent<Image>();
            }

            if (current != null)
            {
                return current;
            }

            var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            var rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            current = imageObject.GetComponent<Image>();
            current.color = color;
            return current;
        }

        private static Text ResolveOrCreateText(
            Text current,
            string objectName,
            Transform parent,
            Vector2 position,
            Vector2 size,
            int fontSize,
            string value)
        {
            if (current == null && parent.Find(objectName) is RectTransform found)
            {
                current = found.GetComponent<Text>();
            }

            if (current != null)
            {
                return current;
            }

            var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            var rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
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
            current.text = value;
            return current;
        }

        private static Text CreateTextChild(
            string objectName,
            RectTransform parent,
            string value,
            int fontSize,
            Color color,
            TextAnchor alignment)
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

        private static void BindButton(Button button, UnityAction action)
        {
            if (button == null || action == null)
            {
                return;
            }

            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private static void SetInteractable(Button button, bool interactable)
        {
            if (button != null)
            {
                button.interactable = interactable;
            }
        }

        // Pixel UI font shared with notices; the OS font is the fallback.
        private static Font ResolveUiFont() => NoticeTheme.Font != null ? NoticeTheme.Font : ResolveRuntimeFont();

        private static Font _cachedRuntimeFont;

        // Shared instance so newly created labels do not each embed their own OS font copy.
        private static Font ResolveRuntimeFont()
        {
            if (_cachedRuntimeFont != null)
            {
                return _cachedRuntimeFont;
            }

            try
            {
                var font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Malgun Gothic", "맑은 고딕", "Arial Unicode MS" },
                    32);
                if (font != null)
                {
                    return _cachedRuntimeFont = font;
                }
            }
            catch
            {
            }

            return _cachedRuntimeFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
