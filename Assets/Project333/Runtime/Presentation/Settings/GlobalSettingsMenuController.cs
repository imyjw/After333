using System;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.PackOpening;
using Project333.Runtime.Presentation.Startup;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Settings
{
    [DisallowMultipleComponent]
    public sealed class GlobalSettingsMenuController : MonoBehaviour
    {
        public const string RootObjectName = "GlobalSettingsMenuCanvas";
        private const string GearSpriteResourcePath = "Project333/UI/Settings";
        private const int MenuSortingOrder = 30000;

        private static readonly string[] SupportedSceneNames =
        {
            "GameStart_VSlice",
            "Draft_VSlice",
            "DeckBuilding_VSlice",
            "Battle_VSlice",
            "OwnedCards_VSlice",
            "Shop_VSlice",
            "CardPackOpening_VSlice"
        };

        [Header("Canvas")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private RectTransform _safeAreaRoot;
        [SerializeField] private int _sortingOrder = MenuSortingOrder;

        [Header("Gear Button")]
        [SerializeField] private Button _gearButton;
        [SerializeField] private Image _gearIcon;

        [Header("Menu")]
        [SerializeField] private RectTransform _modalRoot;
        [SerializeField] private Button _backdropButton;
        [SerializeField] private RectTransform _mainPanel;
        [SerializeField] private Text _mainTitleText;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _abandonRunButton;
        [SerializeField] private Text _abandonRunButtonLabel;
        [SerializeField] private Button _surrenderButton;
        [SerializeField] private Text _surrenderButtonLabel;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Text _settingsButtonLabel;
        [SerializeField] private Button _nicknameButton;
        [SerializeField] private Text _nicknameButtonLabel;
        [SerializeField] private Button _logoutButton;
        [SerializeField] private Text _logoutButtonLabel;
        [SerializeField] private Button _deleteAccountButton;
        [SerializeField] private Text _deleteAccountButtonLabel;
        [SerializeField] private Button _quitButton;
        [SerializeField] private Text _quitButtonLabel;

        [Header("Audio Settings")]
        [SerializeField] private RectTransform _audioPanel;
        [SerializeField] private Slider _masterVolumeSlider;
        [SerializeField] private Text _masterVolumeValueText;
        [SerializeField] private Slider _musicVolumeSlider;
        [SerializeField] private Text _musicVolumeValueText;
        [SerializeField] private Slider _effectsVolumeSlider;
        [SerializeField] private Text _effectsVolumeValueText;
        [SerializeField] private Button _audioBackButton;

        private Text _audioTitleText;
        private Text _masterVolumeLabel;
        private Text _musicVolumeLabel;
        private Text _effectsVolumeLabel;
        private Text _combatLogSizeLabel;
        private Text _combatLogHiddenLabel;
        private Text _combatLogCompactLabel;
        private Text _combatLogExpandedLabel;
        private Text _combatLogFontSizeLabel;
        private Text _combatLogFontSmallLabel;
        private Text _combatLogFontNormalLabel;
        private Text _combatLogFontLargeLabel;
        private Text _combatLogOpacityLabel;
        private Text _combatLogOpacityLightLabel;
        private Text _combatLogOpacityNormalLabel;
        private Text _combatLogOpacityDarkLabel;
        private Text _languageLabel;
        private Text _vibrationLabel;
        private Button _vibrationOnButton;
        private Button _vibrationOffButton;
        private Text _vibrationOnLabel;
        private Text _vibrationOffLabel;
        private Text _frameRateLabel;
        private Button _frameRate30Button;
        private Button _frameRate60Button;
        private Text _frameRate30Label;
        private Text _frameRate60Label;
        private Text _audioBackButtonLabel;
        private Button _combatLogHiddenButton;
        private Button _combatLogCompactButton;
        private Button _combatLogExpandedButton;
        private Button _combatLogFontSmallButton;
        private Button _combatLogFontNormalButton;
        private Button _combatLogFontLargeButton;
        private Button _combatLogOpacityLightButton;
        private Button _combatLogOpacityNormalButton;
        private Button _combatLogOpacityDarkButton;
        private Button _languageKoreanButton;
        private Button _languageEnglishButton;

        [Header("Confirmation")]
        [SerializeField] private RectTransform _confirmationPanel;
        [SerializeField] private Text _confirmationTitleText;
        [SerializeField] private Text _confirmationMessageText;
        [SerializeField] private Button _confirmationCancelButton;
        [SerializeField] private Text _confirmationCancelButtonLabel;
        [SerializeField] private Button _confirmationAcceptButton;
        [SerializeField] private Text _confirmationAcceptButtonLabel;

        private Text _buildInfoText;
        private Action _pendingConfirmationAction;
        private string _sceneName = string.Empty;
        private bool _isHandlingSceneBackNavigation;
        private bool _tutorialPracticeLoaded;
        private bool _subscribedLanguageChanged;
        private bool IsTutorialPracticeMode => _tutorialPracticeLoaded || TutorialRuntimeIsolation.IsActive;

        public static bool IsSupportedScene(string sceneName)
        {
            for (var i = 0; i < SupportedSceneNames.Length; i++)
            {
                if (string.Equals(SupportedSceneNames[i], sceneName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public static GlobalSettingsMenuController EnsureForScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || !IsSupportedScene(scene.name))
            {
                return null;
            }

            var existing = FindSceneComponent<GlobalSettingsMenuController>(scene);
            if (existing != null)
            {
                existing.EnsureEditableHierarchy();
                return existing;
            }

            var rootObject = new GameObject(RootObjectName, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            var controller = rootObject.AddComponent<GlobalSettingsMenuController>();
            controller.EnsureEditableHierarchy();
            return controller;
        }

        public void EnsureEditableHierarchy()
        {
            var rootRect = GetComponent<RectTransform>();
            if (rootRect == null)
            {
                rootRect = gameObject.AddComponent<RectTransform>();
            }

            SetFullStretch(rootRect);
            _canvas = ResolveOrAddComponent(_canvas, gameObject);
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = _sortingOrder;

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

            _safeAreaRoot = ResolveOrCreateRect(
                _safeAreaRoot,
                "SafeAreaRoot",
                transform,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                out _);
            if (!_safeAreaRoot.TryGetComponent<SafeAreaFitter>(out var safeAreaFitter))
            {
                safeAreaFitter = _safeAreaRoot.gameObject.AddComponent<SafeAreaFitter>();
            }

            safeAreaFitter.Configure();
            // Wallet graphics share this high settings Canvas in the authored
            // start scene. Keep just that row beneath login; the gear/menu retain
            // their original30000 priority and stay available before sign-in.
            if (gameObject.scene.name == "GameStart_VSlice" &&
                _safeAreaRoot.Find("WalletPanel") is RectTransform wallet)
            {
                var walletCanvas = wallet.GetComponent<Canvas>();
                if (walletCanvas == null) walletCanvas = wallet.gameObject.AddComponent<Canvas>();
                walletCanvas.overrideSorting = true;
                walletCanvas.sortingLayerID = _canvas.sortingLayerID;
                walletCanvas.sortingOrder = AccountLoginGateView.SortingOrder - 1;
            }
            EnsureGearButton();
            EnsureModalHierarchy();
            SubscribeLanguageChanged();
            RefreshLocalizedLabels();
        }

        private void Awake()
        {
            _tutorialPracticeLoaded = TutorialRuntimeIsolation.IsActive;
            _sceneName = gameObject.scene.name;
            EnsureEditableHierarchy();
            BindUi();
            CloseMenu();
        }

        private void OnEnable()
        {
            SubscribeLanguageChanged();
            RefreshLocalizedLabels();
            if (IsTutorialPracticeMode)
            {
                if (_gearButton != null) _gearButton.interactable = true;
                SetActive(_modalRoot, false);
                return;
            }
            _sceneName = gameObject.scene.name;
            if (UnityEngine.Application.isPlaying)
            {
                BindUi();
                CloseMenu();
            }
        }

        private void OnDisable()
        {
            UnsubscribeLanguageChanged();
            if (!IsTutorialPracticeMode)
            {
                After333AudioSettings.Save();
                After333CombatLogSettings.Save();
                After333Localization.Save();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeLanguageChanged();
        }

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

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshLocalizedLabels();
            RefreshLanguageSettingButtons();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && !IsTutorialPracticeMode)
            {
                After333AudioSettings.Save();
                After333CombatLogSettings.Save();
                After333Localization.Save();
            }
        }

        private void OnApplicationQuit()
        {
            if (!IsTutorialPracticeMode)
            {
                After333AudioSettings.Save();
                After333CombatLogSettings.Save();
                After333Localization.Save();
            }
        }

        private void Update()
        {
            if (IsTutorialPracticeMode) return;
            if (_modalRoot != null &&
                _modalRoot.gameObject.activeSelf &&
                string.Equals(_sceneName, "Battle_VSlice", StringComparison.Ordinal))
            {
                RefreshContextButtons();
            }

            if (!Input.GetKeyDown(KeyCode.Escape))
            {
                return;
            }

            if (_modalRoot != null && _modalRoot.gameObject.activeSelf)
            {
                CloseMenu();
                return;
            }

            HandleSceneBackNavigation();
        }

        private void HandleSceneBackNavigation()
        {
            if (IsTutorialPracticeMode) return;
            if (_isHandlingSceneBackNavigation)
            {
                return;
            }

            switch (_sceneName)
            {
                case "GameStart_VSlice":
                    // Back closes an open gift inbox before opening the game menu (2026-12-08).
                    var giftInbox = FindSceneComponent<GiftInboxController>(gameObject.scene);
                    if (giftInbox != null && giftInbox.IsOpen)
                    {
                        giftInbox.Close();
                        return;
                    }

                    // Then the account profile window (2026-12-10).
                    var startController = FindSceneComponent<GameStartSceneController>(gameObject.scene);
                    if (startController != null && startController.IsTicketDialogOpen)
                    {
                        startController.CloseTicketDialog();
                        return;
                    }
                    if (startController != null && startController.IsAccountProfileOpen)
                    {
                        startController.CloseAccountProfile();
                        return;
                    }

                    OpenMenu();
                    return;

                case "Battle_VSlice":
                    OpenMenu();
                    return;

                case "OwnedCards_VSlice":
                    var ownedCardsController = FindSceneComponent<OwnedCardsSceneController>(gameObject.scene);
                    if (ownedCardsController != null && ownedCardsController.IsCopyPurchasePopupOpen)
                    {
                        ownedCardsController.CloseCopyPurchaseFromUi();
                        return;
                    }
                    if (ownedCardsController != null && ownedCardsController.IsCardDetailOpen)
                    {
                        ownedCardsController.CloseCardDetailFromUi();
                        return;
                    }

                    // The collection filter popup closes before the scene is left (2026-12-02).
                    if (ownedCardsController != null && ownedCardsController.IsCollectionFilterPopupOpen)
                    {
                        ownedCardsController.CloseCollectionFilterPopupFromUi();
                        return;
                    }

                    if (ownedCardsController != null && ownedCardsController.IsSearchBarOpen)
                    {
                        ownedCardsController.CloseSearchBarFromUi();
                        return;
                    }

                    _isHandlingSceneBackNavigation = true;
                    if (ownedCardsController != null)
                    {
                        ownedCardsController.ReturnToStartSceneFromUi();
                        return;
                    }

                    SceneManager.LoadScene("GameStart_VSlice");
                    return;

                case "Shop_VSlice":
                    var shop = FindSceneComponent<Project333.Runtime.Presentation.Shop.ShopSceneController>(gameObject.scene);
                    if (shop != null && shop.IsPurchaseDialogOpen)
                    {
                        shop.ClosePurchaseDialog();
                        return;
                    }
                    _isHandlingSceneBackNavigation = true;
                    SceneManager.LoadScene("GameStart_VSlice");
                    return;

                case "CardPackOpening_VSlice":
                    var packOpeningController = FindSceneComponent<CardPackOpeningSceneController>(gameObject.scene);
                    if (packOpeningController != null)
                    {
                        if (packOpeningController.AltarView != null && packOpeningController.AltarView.IsBusy) return;
                        _isHandlingSceneBackNavigation = true;
                        packOpeningController.ReturnFromUi();
                        return;
                    }
                    _isHandlingSceneBackNavigation = true;
                    SceneManager.LoadScene("GameStart_VSlice");
                    return;

                case "Draft_VSlice":
                case "DeckBuilding_VSlice":
                    _isHandlingSceneBackNavigation = false;
                    var draftController = FindSceneComponent<DraftSceneController>(gameObject.scene);
                    if (draftController != null)
                    {
                        if (draftController.HandleLobbyBack()) return;
                        _isHandlingSceneBackNavigation = _sceneName == "Draft_VSlice";
                        draftController.ReturnToStartSceneFromUi();
                        return;
                    }

                    SceneManager.LoadScene("GameStart_VSlice");
                    return;
            }
        }

        public void OpenMenu()
        {
            if (IsTutorialPracticeMode) return;
            if (gameObject.scene.name == "Shop_VSlice")
                FindSceneComponent<Project333.Runtime.Presentation.Shop.ShopSceneController>(gameObject.scene)?.ClosePurchaseDialog();
            ClearBattleSelection();
            RefreshLocalizedLabels();
            RefreshContextButtons();
            SetActive(_modalRoot, true);
            ShowOnly(_mainPanel);
        }

        public void CloseMenu()
        {
            _pendingConfirmationAction = null;
            SetActive(_modalRoot, false);
            if (!IsTutorialPracticeMode) After333AudioSettings.Save();
        }

        private void EnsureGearButton()
        {
            _gearButton = ResolveOrCreateButton(
                _gearButton,
                "GearButton",
                _safeAreaRoot,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(86f, 86f),
                new Vector2(-24f, -24f),
                new Color(0.025f, 0.075f, 0.1f, 0.94f),
                out _);

            Project333.Runtime.Presentation.Hand.PreserveExpandedHand.Attach(_gearButton.gameObject);

            var iconTransform = _gearButton.transform.Find("GearIcon") as RectTransform;
            if (_gearIcon == null && iconTransform != null)
            {
                _gearIcon = iconTransform.GetComponent<Image>();
            }

            if (_gearIcon == null)
            {
                var iconObject = new GameObject("GearIcon", typeof(RectTransform), typeof(Image));
                iconTransform = iconObject.GetComponent<RectTransform>();
                iconTransform.SetParent(_gearButton.transform, false);
                iconTransform.anchorMin = Vector2.zero;
                iconTransform.anchorMax = Vector2.one;
                iconTransform.offsetMin = Vector2.zero;
                iconTransform.offsetMax = Vector2.zero;
                _gearIcon = iconObject.GetComponent<Image>();
                _gearIcon.preserveAspect = true;
                _gearIcon.raycastTarget = false;
            }

            if (_gearIcon.sprite == null)
            {
                _gearIcon.sprite = Resources.Load<Sprite>(GearSpriteResourcePath);
            }

            _gearIcon.color = Color.white;
            if (UnityEngine.Application.isPlaying && (_sceneName == "GameStart_VSlice" || _sceneName == "DeckBuilding_VSlice" || _sceneName == "Draft_VSlice") && !IsTutorialPracticeMode)
                StyleStartGear();
        }

        private void StyleStartGear()
        {
            StartMenuStyle.Frame(_gearButton.image);
            StartMenuStyle.PressTint(_gearButton);
            _gearIcon.sprite = GameStartSceneController.LoadStartMenuIconSprite("StartIcon_Gear");
            _gearIcon.rectTransform.offsetMin = new Vector2(14f, 14f);
            _gearIcon.rectTransform.offsetMax = new Vector2(-14f, -14f);
        }

        private void EnsureModalHierarchy()
        {
            _modalRoot = ResolveOrCreateRect(
                _modalRoot,
                "ModalRoot",
                _safeAreaRoot,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                out var modalCreated);

            var backdropImage = ResolveOrCreateImage(
                "Backdrop",
                _modalRoot,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                new Color(0.005f, 0.012f, 0.018f, 0.72f),
                out _);
            _backdropButton = backdropImage.GetComponent<Button>();
            if (_backdropButton == null)
            {
                _backdropButton = backdropImage.gameObject.AddComponent<Button>();
            }

            _backdropButton.targetGraphic = backdropImage;

            _mainPanel = ResolveOrCreatePanel(
                _mainPanel,
                "MainPanel",
                _modalRoot,
                new Vector2(620f, 620f),
                new Color(0.025f, 0.065f, 0.085f, 0.99f));
            _mainTitleText = ResolveOrCreateText(
                _mainTitleText,
                "TitleText",
                _mainPanel,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(420f, 70f),
                new Vector2(0f, -42f),
                36,
                FontStyle.Bold,
                After333Localization.T("settings.menu_title"));
            _closeButton = ResolveOrCreateButton(
                _closeButton,
                "CloseButton",
                _mainPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(62f, 62f),
                new Vector2(-18f, -18f),
                new Color(0.12f, 0.17f, 0.2f, 1f),
                out var closeLabel);
            ConfigureLabel(closeLabel, "X", 26);

            var stack = ResolveOrCreateRect(
                null,
                "MainButtonStack",
                _mainPanel,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(480f, 410f),
                new Vector2(0f, -142f),
                out _);
            var layout = stack.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
            {
                layout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 18f;
                layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
            }

            _abandonRunButton = ResolveOrCreateStackButton(
                _abandonRunButton,
                "AbandonRunButton",
                stack,
                new Color(0.65f, 0.055f, 0.045f, 1f),
                out _abandonRunButtonLabel);
            ConfigureLabel(_abandonRunButtonLabel, After333Localization.T("settings.abandon_run"), 28);
            if (_abandonRunButton != null)
            {
                _abandonRunButton.transform.SetAsFirstSibling();
            }
            _surrenderButton = ResolveOrCreateStackButton(
                _surrenderButton,
                "SurrenderButton",
                stack,
                new Color(0.65f, 0.055f, 0.045f, 1f),
                out _surrenderButtonLabel);
            ConfigureLabel(_surrenderButtonLabel, After333Localization.T("settings.surrender"), 28);
            _settingsButton = ResolveOrCreateStackButton(
                _settingsButton,
                "SettingsButton",
                stack,
                new Color(0.05f, 0.3f, 0.4f, 1f),
                out _settingsButtonLabel);
            ConfigureLabel(_settingsButtonLabel, After333Localization.T("settings.settings"), 28);
            RemoveObsoleteChild(stack, "AccountButton");
            _logoutButton = ResolveOrCreateStackButton(
                _logoutButton,
                "LogoutButton",
                stack,
                new Color(0.34f, 0.17f, 0.08f, 1f),
                out _logoutButtonLabel);
            ConfigureLabel(_logoutButtonLabel, After333Localization.T("settings.logout"), 28);
            // Start scene only, signed in with a chosen nickname (2026-12-10, CC-20261210-01).
            _nicknameButton = ResolveOrCreateStackButton(
                _nicknameButton,
                "NicknameButton",
                stack,
                new Color(0.05f, 0.3f, 0.4f, 1f),
                out _nicknameButtonLabel);
            ConfigureLabel(_nicknameButtonLabel, After333Localization.T("settings.change_nickname"), 28);
            if (_nicknameButton != null && _logoutButton != null &&
                _nicknameButton.transform.parent == _logoutButton.transform.parent &&
                _nicknameButton.transform.GetSiblingIndex() != _logoutButton.transform.GetSiblingIndex() - 1)
            {
                _nicknameButton.transform.SetSiblingIndex(_logoutButton.transform.GetSiblingIndex());
            }
            // Start scene only, signed in: Google Play account deletion requirement (2026-12-09).
            _deleteAccountButton = ResolveOrCreateStackButton(
                _deleteAccountButton,
                "DeleteAccountButton",
                stack,
                new Color(0.4f, 0.06f, 0.05f, 1f),
                out _deleteAccountButtonLabel);
            ConfigureLabel(_deleteAccountButtonLabel, After333Localization.T("settings.delete_account"), 28);
            _quitButton = ResolveOrCreateStackButton(
                _quitButton,
                "QuitButton",
                stack,
                new Color(0.16f, 0.19f, 0.21f, 1f),
                out _quitButtonLabel);
            ConfigureLabel(_quitButtonLabel, After333Localization.T("settings.quit_game"), 28);

            if (UnityEngine.Application.isPlaying)
            {
                EnsureBuildInfoLabel();
            }

            ApplyMainPanelTheme();

            EnsureAudioPanel();
            EnsureConfirmationPanel();

            if (modalCreated)
            {
                _modalRoot.gameObject.SetActive(false);
            }
        }

        private void EnsureBuildInfoLabel()
        {
            _buildInfoText = ResolveOrCreateText(
                _buildInfoText,
                "BuildInfoText",
                _mainPanel,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(540f, 80f),
                new Vector2(0f, 20f),
                18,
                FontStyle.Normal,
                Project333ClientBuildInfo.BuildDisplayText);
            _buildInfoText.text = Project333ClientBuildInfo.BuildDisplayText;
            _buildInfoText.color = new Color(0.7f, 0.78f, 0.82f, 1f);
            _buildInfoText.supportRichText = false;
        }

        private void ApplyMainPanelTheme()
        {
            if (_mainPanel == null)
            {
                return;
            }

            NoticeTheme.Dialog(_mainPanel);
            if (_mainTitleText != null)
            {
                _mainTitleText.fontSize = 36;
            }

            if (_buildInfoText != null)
            {
                _buildInfoText.fontSize = 18;
                _buildInfoText.color = new Color(0.7f, 0.78f, 0.82f, 1f);
            }

            ApplyRedActionButtonStyle(_abandonRunButton);
            ApplyRedActionButtonStyle(_deleteAccountButton);
        }

        private static void ApplyRedActionButtonStyle(Button button)
        {
            if (button == null)
            {
                return;
            }

            if (button.TryGetComponent<Image>(out var image))
            {
                image.color = new Color(0.65f, 0.055f, 0.045f, 1f);
            }

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.88f, 0.88f, 1f);
            colors.pressedColor = new Color(0.82f, 0.68f, 0.68f, 1f);
            colors.selectedColor = colors.normalColor;
            button.colors = colors;
        }

        private void EnsureAudioPanel()
        {
            _audioPanel = ResolveOrCreatePanel(
                _audioPanel,
                "AudioPanel",
                _modalRoot,
                new Vector2(720f, 720f),
                new Color(0.025f, 0.065f, 0.085f, 0.99f));
            // Existing saved panels retain their authored dimensions; make room for audio, combat log, and language settings.
            _audioPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(1040f, _audioPanel.rect.height));
            _audioTitleText = ResolveOrCreateText(
                _audioTitleText,
                "TitleText",
                _audioPanel,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(500f, 70f),
                new Vector2(0f, -46f),
                36,
                FontStyle.Bold,
                After333Localization.T("settings.audio_title"));
            _masterVolumeLabel = ResolveOrCreateText(
                _masterVolumeLabel,
                "MasterVolumeLabel",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(300f, 48f),
                new Vector2(72f, -150f),
                26,
                FontStyle.Bold,
                After333Localization.T("settings.master_volume"),
                TextAnchor.MiddleLeft);
            _masterVolumeSlider = ResolveOrCreateSlider(
                _masterVolumeSlider,
                "MasterVolumeSlider",
                _audioPanel,
                new Vector2(0f, -218f));
            _masterVolumeValueText = ResolveOrCreateText(
                _masterVolumeValueText,
                "MasterVolumeValueText",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(110f, 48f),
                new Vector2(-64f, -150f),
                25,
                FontStyle.Bold,
                "100%");

            _musicVolumeLabel = ResolveOrCreateText(
                _musicVolumeLabel,
                "MusicVolumeLabel",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(300f, 48f),
                new Vector2(72f, -296f),
                26,
                FontStyle.Bold,
                After333Localization.T("settings.bgm_volume"),
                TextAnchor.MiddleLeft);
            _musicVolumeSlider = ResolveOrCreateSlider(
                _musicVolumeSlider,
                "MusicVolumeSlider",
                _audioPanel,
                new Vector2(0f, -364f));
            _musicVolumeValueText = ResolveOrCreateText(
                _musicVolumeValueText,
                "MusicVolumeValueText",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(110f, 48f),
                new Vector2(-64f, -296f),
                25,
                FontStyle.Bold,
                "100%");

            _effectsVolumeLabel = ResolveOrCreateText(
                _effectsVolumeLabel,
                "EffectsVolumeLabel",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(300f, 48f),
                new Vector2(72f, -442f),
                26,
                FontStyle.Bold,
                After333Localization.T("settings.sfx_volume"),
                TextAnchor.MiddleLeft);
            _effectsVolumeSlider = ResolveOrCreateSlider(
                _effectsVolumeSlider,
                "EffectsVolumeSlider",
                _audioPanel,
                new Vector2(0f, -510f));
            _effectsVolumeValueText = ResolveOrCreateText(
                _effectsVolumeValueText,
                "EffectsVolumeValueText",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(110f, 48f),
                new Vector2(-64f, -442f),
                25,
                FontStyle.Bold,
                "100%");

            _combatLogSizeLabel = ResolveOrCreateText(
                _combatLogSizeLabel,
                "CombatLogSizeLabel",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(300f, 44f),
                new Vector2(72f, -580f),
                25,
                FontStyle.Bold,
                After333Localization.T("settings.combat_log_window"),
                TextAnchor.MiddleLeft);
            _combatLogHiddenButton = ResolveOrCreateButton(
                _combatLogHiddenButton,
                "CombatLogHiddenButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(90f, 48f),
                new Vector2(-272f, -580f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _combatLogHiddenLabel);
            ConfigureToggleLabel(_combatLogHiddenLabel, After333Localization.T("settings.combat_log_hidden"), 22);
            _combatLogCompactButton = ResolveOrCreateButton(
                _combatLogCompactButton,
                "CombatLogCompactButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(90f, 48f),
                new Vector2(-172f, -580f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _combatLogCompactLabel);
            ConfigureToggleLabel(_combatLogCompactLabel, After333Localization.T("settings.combat_log_compact"), 22);
            _combatLogExpandedButton = ResolveOrCreateButton(
                _combatLogExpandedButton,
                "CombatLogExpandedButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(90f, 48f),
                new Vector2(-72f, -580f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _combatLogExpandedLabel);
            ConfigureToggleLabel(_combatLogExpandedLabel, After333Localization.T("settings.combat_log_expanded"), 22);

            _combatLogFontSizeLabel = ResolveOrCreateText(
                _combatLogFontSizeLabel,
                "CombatLogFontSizeLabel",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(300f, 44f),
                new Vector2(72f, -654f),
                25,
                FontStyle.Bold,
                After333Localization.T("settings.combat_log_font"),
                TextAnchor.MiddleLeft);
            _combatLogFontSmallButton = ResolveOrCreateButton(
                _combatLogFontSmallButton,
                "CombatLogFontSmallButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(90f, 48f),
                new Vector2(-272f, -654f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _combatLogFontSmallLabel);
            ConfigureToggleLabel(_combatLogFontSmallLabel, After333Localization.T("settings.combat_log_small"), 22);
            _combatLogFontNormalButton = ResolveOrCreateButton(
                _combatLogFontNormalButton,
                "CombatLogFontNormalButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(90f, 48f),
                new Vector2(-172f, -654f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _combatLogFontNormalLabel);
            ConfigureToggleLabel(_combatLogFontNormalLabel, After333Localization.T("settings.combat_log_normal"), 22);
            _combatLogFontLargeButton = ResolveOrCreateButton(
                _combatLogFontLargeButton,
                "CombatLogFontLargeButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(90f, 48f),
                new Vector2(-72f, -654f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _combatLogFontLargeLabel);
            ConfigureToggleLabel(_combatLogFontLargeLabel, After333Localization.T("settings.combat_log_large"), 22);

            _combatLogOpacityLabel = ResolveOrCreateText(
                _combatLogOpacityLabel,
                "CombatLogOpacityLabel",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(300f, 44f),
                new Vector2(72f, -728f),
                25,
                FontStyle.Bold,
                After333Localization.T("settings.combat_log_bg"),
                TextAnchor.MiddleLeft);
            _combatLogOpacityLightButton = ResolveOrCreateButton(
                _combatLogOpacityLightButton,
                "CombatLogOpacityLightButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(90f, 48f),
                new Vector2(-272f, -728f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _combatLogOpacityLightLabel);
            ConfigureToggleLabel(_combatLogOpacityLightLabel, After333Localization.T("settings.combat_log_bg_light"), 21);
            _combatLogOpacityNormalButton = ResolveOrCreateButton(
                _combatLogOpacityNormalButton,
                "CombatLogOpacityNormalButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(90f, 48f),
                new Vector2(-172f, -728f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _combatLogOpacityNormalLabel);
            ConfigureToggleLabel(_combatLogOpacityNormalLabel, After333Localization.T("settings.combat_log_bg_normal"), 21);
            _combatLogOpacityDarkButton = ResolveOrCreateButton(
                _combatLogOpacityDarkButton,
                "CombatLogOpacityDarkButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(90f, 48f),
                new Vector2(-72f, -728f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _combatLogOpacityDarkLabel);
            ConfigureToggleLabel(_combatLogOpacityDarkLabel, After333Localization.T("settings.combat_log_bg_dark"), 21);

            _languageLabel = ResolveOrCreateText(
                _languageLabel,
                "LanguageLabel",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(300f, 44f),
                new Vector2(72f, -802f),
                25,
                FontStyle.Bold,
                After333Localization.T("settings.language"),
                TextAnchor.MiddleLeft);
            _languageKoreanButton = ResolveOrCreateButton(
                _languageKoreanButton,
                "LanguageKoreanButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(140f, 48f),
                new Vector2(-222f, -802f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out var koreanLabel);
            ConfigureLabel(koreanLabel, "한국어", 22);
            _languageEnglishButton = ResolveOrCreateButton(
                _languageEnglishButton,
                "LanguageEnglishButton",
                _audioPanel,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(140f, 48f),
                new Vector2(-72f, -802f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out var englishLabel);
            ConfigureLabel(englishLabel, "English", 22);

            // CC-20261218-05: vibration on/off (on by default), under the language row.
            _vibrationLabel = ResolveOrCreateText(
                _vibrationLabel,
                "VibrationLabel",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(116f, 44f),
                new Vector2(72f, -876f),
                23,
                FontStyle.Bold,
                After333Localization.T("settings.vibration"),
                TextAnchor.MiddleLeft);
            _vibrationOnButton = ResolveOrCreateButton(
                _vibrationOnButton,
                "VibrationOnButton",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(76f, 48f),
                new Vector2(192f, -876f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _vibrationOnLabel);
            ConfigureToggleLabel(_vibrationOnLabel, After333Localization.T("settings.vibration_on"), 22);
            _vibrationOffButton = ResolveOrCreateButton(
                _vibrationOffButton,
                "VibrationOffButton",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(76f, 48f),
                new Vector2(274f, -876f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _vibrationOffLabel);
            ConfigureToggleLabel(_vibrationOffLabel, After333Localization.T("settings.vibration_off"), 22);

            // CC-20261218-08: frame rate 30/60 (60 by default) shares the vibration row; the panel has no room left.
            _frameRateLabel = ResolveOrCreateText(
                _frameRateLabel,
                "FrameRateLabel",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(76f, 44f),
                new Vector2(366f, -876f),
                23,
                FontStyle.Bold,
                After333Localization.T("settings.frame_rate"),
                TextAnchor.MiddleLeft);
            _frameRate30Button = ResolveOrCreateButton(
                _frameRate30Button,
                "FrameRate30Button",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(76f, 48f),
                new Vector2(446f, -876f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _frameRate30Label);
            ConfigureToggleLabel(_frameRate30Label, After333Localization.T("settings.frame_rate_30"), 22);
            _frameRate60Button = ResolveOrCreateButton(
                _frameRate60Button,
                "FrameRate60Button",
                _audioPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(76f, 48f),
                new Vector2(528f, -876f),
                new Color(0.08f, 0.20f, 0.28f, 1f),
                out _frameRate60Label);
            ConfigureToggleLabel(_frameRate60Label, After333Localization.T("settings.frame_rate_60"), 22);

            _audioBackButton = ResolveOrCreateButton(
                _audioBackButton,
                "BackButton",
                _audioPanel,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(300f, 68f),
                new Vector2(0f, 38f),
                new Color(0.06f, 0.31f, 0.4f, 1f),
                out _audioBackButtonLabel);
            ConfigureLabel(_audioBackButtonLabel, After333Localization.T("common.back"), 27);
            _audioPanel.gameObject.SetActive(false);
        }

        private void EnsureConfirmationPanel()
        {
            _confirmationPanel = ResolveOrCreatePanel(
                _confirmationPanel,
                "ConfirmationPanel",
                _modalRoot,
                new Vector2(680f, 390f),
                new Color(0.035f, 0.06f, 0.075f, 1f));
            _confirmationTitleText = ResolveOrCreateText(
                _confirmationTitleText,
                "TitleText",
                _confirmationPanel,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(540f, 64f),
                new Vector2(0f, -44f),
                34,
                FontStyle.Bold,
                After333Localization.T("common.ok"));
            _confirmationMessageText = ResolveOrCreateText(
                _confirmationMessageText,
                "MessageText",
                _confirmationPanel,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(560f, 150f),
                new Vector2(0f, 22f),
                25,
                FontStyle.Normal,
                string.Empty);
            _confirmationCancelButton = ResolveOrCreateButton(
                _confirmationCancelButton,
                "CancelButton",
                _confirmationPanel,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(250f, 68f),
                new Vector2(-142f, 34f),
                new Color(0.15f, 0.18f, 0.2f, 1f),
                out _confirmationCancelButtonLabel);
            ConfigureLabel(_confirmationCancelButtonLabel, After333Localization.T("common.cancel"), 26);
            _confirmationAcceptButton = ResolveOrCreateButton(
                _confirmationAcceptButton,
                "AcceptButton",
                _confirmationPanel,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(250f, 68f),
                new Vector2(142f, 34f),
                new Color(0.58f, 0.075f, 0.055f, 1f),
                out _confirmationAcceptButtonLabel);
            ConfigureLabel(_confirmationAcceptButtonLabel, After333Localization.T("common.ok"), 26);
            _confirmationPanel.gameObject.SetActive(false);
        }

        private void RefreshLocalizedLabels()
        {
            if (_mainTitleText != null) _mainTitleText.text = After333Localization.T("settings.menu_title");
            ConfigureLabel(_abandonRunButtonLabel, After333Localization.T("settings.abandon_run"), 28);
            ConfigureLabel(_surrenderButtonLabel, After333Localization.T("settings.surrender"), 28);
            ConfigureLabel(_settingsButtonLabel, After333Localization.T("settings.settings"), 28);
            ConfigureLabel(_logoutButtonLabel, After333Localization.T("settings.logout"), 28);
            ConfigureLabel(_nicknameButtonLabel, After333Localization.T("settings.change_nickname"), 28);
            ConfigureLabel(_deleteAccountButtonLabel, After333Localization.T("settings.delete_account"), 28);
            ConfigureLabel(_quitButtonLabel, After333Localization.T("settings.quit_game"), 28);
            if (_buildInfoText != null) _buildInfoText.text = Project333ClientBuildInfo.BuildDisplayText;

            if (_audioTitleText != null) _audioTitleText.text = After333Localization.T("settings.audio_title");
            if (_masterVolumeLabel != null) _masterVolumeLabel.text = After333Localization.T("settings.master_volume");
            if (_musicVolumeLabel != null) _musicVolumeLabel.text = After333Localization.T("settings.bgm_volume");
            if (_effectsVolumeLabel != null) _effectsVolumeLabel.text = After333Localization.T("settings.sfx_volume");
            if (_combatLogSizeLabel != null) _combatLogSizeLabel.text = After333Localization.T("settings.combat_log_window");
            if (_vibrationLabel != null) _vibrationLabel.text = After333Localization.T("settings.vibration");
            ConfigureToggleLabel(_vibrationOnLabel, After333Localization.T("settings.vibration_on"), 22);
            ConfigureToggleLabel(_vibrationOffLabel, After333Localization.T("settings.vibration_off"), 22);
            if (_frameRateLabel != null) _frameRateLabel.text = After333Localization.T("settings.frame_rate");
            ConfigureToggleLabel(_frameRate30Label, After333Localization.T("settings.frame_rate_30"), 22);
            ConfigureToggleLabel(_frameRate60Label, After333Localization.T("settings.frame_rate_60"), 22);
            ConfigureToggleLabel(_combatLogHiddenLabel, After333Localization.T("settings.combat_log_hidden"), 22);
            ConfigureToggleLabel(_combatLogCompactLabel, After333Localization.T("settings.combat_log_compact"), 22);
            ConfigureToggleLabel(_combatLogExpandedLabel, After333Localization.T("settings.combat_log_expanded"), 22);
            if (_combatLogFontSizeLabel != null) _combatLogFontSizeLabel.text = After333Localization.T("settings.combat_log_font");
            ConfigureToggleLabel(_combatLogFontSmallLabel, After333Localization.T("settings.combat_log_small"), 22);
            ConfigureToggleLabel(_combatLogFontNormalLabel, After333Localization.T("settings.combat_log_normal"), 22);
            ConfigureToggleLabel(_combatLogFontLargeLabel, After333Localization.T("settings.combat_log_large"), 22);
            if (_combatLogOpacityLabel != null) _combatLogOpacityLabel.text = After333Localization.T("settings.combat_log_bg");
            ConfigureToggleLabel(_combatLogOpacityLightLabel, After333Localization.T("settings.combat_log_bg_light"), 21);
            ConfigureToggleLabel(_combatLogOpacityNormalLabel, After333Localization.T("settings.combat_log_bg_normal"), 21);
            ConfigureToggleLabel(_combatLogOpacityDarkLabel, After333Localization.T("settings.combat_log_bg_dark"), 21);
            if (_languageLabel != null) _languageLabel.text = After333Localization.T("settings.language");
            ConfigureLabel(_audioBackButtonLabel, After333Localization.T("common.back"), 27);
            ConfigureLabel(_confirmationCancelButtonLabel, After333Localization.T("common.cancel"), 26);
        }

        private void BindUi()
        {
            BindButton(_gearButton, OpenMenu);
            BindButton(_backdropButton, CloseMenu);
            BindButton(_closeButton, CloseMenu);
            BindButton(_settingsButton, OpenAudioSettings);
            BindButton(_nicknameButton, RequestChangeNickname);
            BindButton(_logoutButton, RequestLogout);
            BindButton(_deleteAccountButton, RequestDeleteAccount);
            BindButton(_quitButton, RequestQuit);
            BindButton(_abandonRunButton, RequestAbandonRun);
            BindButton(_surrenderButton, RequestSurrender);
            BindButton(_audioBackButton, ReturnToMainMenu);
            BindButton(_combatLogHiddenButton, SetCombatLogHidden);
            BindButton(_combatLogCompactButton, () => SetCombatLogExpanded(false));
            BindButton(_combatLogExpandedButton, () => SetCombatLogExpanded(true));
            BindButton(_combatLogFontSmallButton, () => SetCombatLogTextSize(CombatLogTextSizeOption.Small));
            BindButton(_combatLogFontNormalButton, () => SetCombatLogTextSize(CombatLogTextSizeOption.Normal));
            BindButton(_combatLogFontLargeButton, () => SetCombatLogTextSize(CombatLogTextSizeOption.Large));
            BindButton(_combatLogOpacityLightButton, () => SetCombatLogBackgroundOpacity(CombatLogOpacityOption.Light));
            BindButton(_combatLogOpacityNormalButton, () => SetCombatLogBackgroundOpacity(CombatLogOpacityOption.Normal));
            BindButton(_combatLogOpacityDarkButton, () => SetCombatLogBackgroundOpacity(CombatLogOpacityOption.Dark));
            BindButton(_languageKoreanButton, () => SetGameLanguage(GameLanguage.Korean));
            BindButton(_languageEnglishButton, () => SetGameLanguage(GameLanguage.English));
            BindButton(_vibrationOnButton, () => SetVibrationEnabled(true));
            BindButton(_vibrationOffButton, () => SetVibrationEnabled(false));
            BindButton(_frameRate30Button, () => SetFrameRate(After333DisplaySettings.LowFrameRate));
            BindButton(_frameRate60Button, () => SetFrameRate(After333DisplaySettings.HighFrameRate));
            BindButton(_confirmationCancelButton, ReturnToMainMenu);
            BindButton(_confirmationAcceptButton, AcceptConfirmation);

            if (_masterVolumeSlider != null)
            {
                _masterVolumeSlider.onValueChanged.RemoveListener(HandleMasterVolumeChanged);
                _masterVolumeSlider.onValueChanged.AddListener(HandleMasterVolumeChanged);
            }

            if (_musicVolumeSlider != null)
            {
                _musicVolumeSlider.onValueChanged.RemoveListener(HandleMusicVolumeChanged);
                _musicVolumeSlider.onValueChanged.AddListener(HandleMusicVolumeChanged);
            }

            if (_effectsVolumeSlider != null)
            {
                _effectsVolumeSlider.onValueChanged.RemoveListener(HandleEffectsVolumeChanged);
                _effectsVolumeSlider.onValueChanged.AddListener(HandleEffectsVolumeChanged);
            }
        }

        private void RefreshContextButtons()
        {
            // Draft and (since 2026-12-10, CC-20261210-04) DeckBuilding: both run DraftSceneController.
            var isDraftScene = string.Equals(_sceneName, "Draft_VSlice", StringComparison.Ordinal) ||
                               string.Equals(_sceneName, "DeckBuilding_VSlice", StringComparison.Ordinal);
            var draftController = isDraftScene
                ? FindSceneComponent<DraftSceneController>(gameObject.scene)
                : null;
            var canShowAbandonRun = !IsTutorialPracticeMode && draftController != null && draftController.CanAbandonCurrentRun;
            SetActive(_abandonRunButton == null ? null : _abandonRunButton.transform as RectTransform, canShowAbandonRun);
            if (_abandonRunButton != null)
            {
                _abandonRunButton.interactable = canShowAbandonRun;
            }

            var isBattleScene = string.Equals(_sceneName, "Battle_VSlice", StringComparison.Ordinal);
            var battleBootstrapper = isBattleScene
                ? FindSceneComponent<BattleBootstrapper>(gameObject.scene)
                : null;
            var canShowSurrender = battleBootstrapper != null && battleBootstrapper.CanPlayerSurrender;
            SetActive(_surrenderButton == null ? null : _surrenderButton.transform as RectTransform, canShowSurrender);
            if (_surrenderButton != null)
            {
                _surrenderButton.interactable = canShowSurrender && battleBootstrapper.CanSendPlayerSurrender;
            }

            var isGameStartScene = string.Equals(_sceneName, "GameStart_VSlice", StringComparison.Ordinal);
            var gameStartController = isGameStartScene
                ? FindSceneComponent<GameStartSceneController>(gameObject.scene)
                : null;
            var canShowLogout = gameStartController != null && gameStartController.IsAccountLoggedIn;
            SetActive(_logoutButton == null ? null : _logoutButton.transform as RectTransform, canShowLogout);
            if (_logoutButton != null)
            {
                _logoutButton.interactable = canShowLogout && gameStartController.CanLogoutAccount;
            }

            SetActive(_deleteAccountButton == null ? null : _deleteAccountButton.transform as RectTransform, canShowLogout);
            if (_deleteAccountButton != null)
            {
                _deleteAccountButton.interactable = canShowLogout && gameStartController.CanDeleteAccount;
            }

            var canShowNickname = canShowLogout && gameStartController.IsNicknameChosen;
            SetActive(_nicknameButton == null ? null : _nicknameButton.transform as RectTransform, canShowNickname);
            if (_nicknameButton != null)
            {
                _nicknameButton.interactable = canShowNickname && gameStartController.CanOpenNicknameChange;
            }

            FitMainButtonStackSpacing();
        }

        // Five start-screen buttons (설정·닉네임 변경·로그아웃·계정 삭제·게임 종료) must stay above the
        // build label: with more than four visible, buttons get 62px and 12px gaps instead of 72/18.
        private void FitMainButtonStackSpacing()
        {
            var stackButton = _quitButton != null ? _quitButton : _settingsButton;
            if (stackButton == null || !(stackButton.transform.parent is RectTransform stack)) return;
            var layout = stack.GetComponent<VerticalLayoutGroup>();
            if (layout == null) return;
            var visible = 0;
            for (var i = 0; i < stack.childCount; i++)
            {
                if (stack.GetChild(i).gameObject.activeSelf) visible++;
            }

            var compact = visible > 4;
            var spacing = compact ? 12f : 18f;
            var height = compact ? 62f : 72f;
            if (!Mathf.Approximately(layout.spacing, spacing)) layout.spacing = spacing;
            for (var i = 0; i < stack.childCount; i++)
            {
                var element = stack.GetChild(i).GetComponent<LayoutElement>();
                if (element == null) continue;
                if (!Mathf.Approximately(element.preferredHeight, height)) element.preferredHeight = height;
                if (!Mathf.Approximately(element.minHeight, height)) element.minHeight = height;
            }
        }

        private void OpenAudioSettings()
        {
            if (IsTutorialPracticeMode) return;
            if (_masterVolumeSlider != null)
            {
                _masterVolumeSlider.SetValueWithoutNotify(After333AudioSettings.MasterVolume);
            }

            if (_musicVolumeSlider != null)
            {
                _musicVolumeSlider.SetValueWithoutNotify(After333AudioSettings.MusicVolume);
            }

            if (_effectsVolumeSlider != null)
            {
                _effectsVolumeSlider.SetValueWithoutNotify(After333AudioSettings.EffectsVolume);
            }

            RefreshVolumeLabels();
            RefreshCombatLogSettingButtons();
            RefreshLanguageSettingButtons();
            RefreshVibrationSettingButtons();
            RefreshFrameRateSettingButtons();
            ShowOnly(_audioPanel);
        }

        private void SetCombatLogHidden()
        {
            if (IsTutorialPracticeMode) return;
            After333CombatLogSettings.SetHidden(true);
            RefreshCombatLogSettingButtons();
        }

        private void SetCombatLogExpanded(bool expanded)
        {
            if (IsTutorialPracticeMode) return;
            After333CombatLogSettings.SetWindowMode(hidden: false, expanded: expanded);
            RefreshCombatLogSettingButtons();
        }

        private void SetCombatLogTextSize(CombatLogTextSizeOption size)
        {
            if (IsTutorialPracticeMode) return;
            After333CombatLogSettings.SetTextSize(size);
            RefreshCombatLogSettingButtons();
        }

        private void SetCombatLogBackgroundOpacity(CombatLogOpacityOption opacity)
        {
            if (IsTutorialPracticeMode) return;
            After333CombatLogSettings.SetBackgroundOpacity(opacity);
            RefreshCombatLogSettingButtons();
        }

        private void SetGameLanguage(GameLanguage language)
        {
            if (IsTutorialPracticeMode) return;
            After333Localization.SetLanguage(language);
            RefreshLanguageSettingButtons();
        }

        private void SetVibrationEnabled(bool enabled)
        {
            if (IsTutorialPracticeMode) return;
            After333HapticsSettings.SetEnabled(enabled);
            RefreshVibrationSettingButtons();
        }

        private void SetFrameRate(int framesPerSecond)
        {
            if (IsTutorialPracticeMode) return;
            After333DisplaySettings.SetFrameRate(framesPerSecond);
            RefreshFrameRateSettingButtons();
        }

        private void RefreshFrameRateSettingButtons()
        {
            ApplyToggleOptionStyle(_frameRate30Button, After333DisplaySettings.FrameRate == After333DisplaySettings.LowFrameRate);
            ApplyToggleOptionStyle(_frameRate60Button, After333DisplaySettings.FrameRate == After333DisplaySettings.HighFrameRate);
        }

        private void RefreshVibrationSettingButtons()
        {
            ApplyToggleOptionStyle(_vibrationOnButton, After333HapticsSettings.IsEnabled);
            ApplyToggleOptionStyle(_vibrationOffButton, !After333HapticsSettings.IsEnabled);
        }

        private void RefreshLanguageSettingButtons()
        {
            ApplyToggleOptionStyle(_languageKoreanButton, After333Localization.CurrentLanguage == GameLanguage.Korean);
            ApplyToggleOptionStyle(_languageEnglishButton, After333Localization.CurrentLanguage == GameLanguage.English);
        }

        private void RefreshCombatLogSettingButtons()
        {
            ApplyToggleOptionStyle(_combatLogHiddenButton, After333CombatLogSettings.IsHidden);
            ApplyToggleOptionStyle(_combatLogCompactButton, !After333CombatLogSettings.IsHidden && !After333CombatLogSettings.IsExpanded);
            ApplyToggleOptionStyle(_combatLogExpandedButton, !After333CombatLogSettings.IsHidden && After333CombatLogSettings.IsExpanded);
            ApplyToggleOptionStyle(_combatLogFontSmallButton, After333CombatLogSettings.TextSize == CombatLogTextSizeOption.Small);
            ApplyToggleOptionStyle(_combatLogFontNormalButton, After333CombatLogSettings.TextSize == CombatLogTextSizeOption.Normal);
            ApplyToggleOptionStyle(_combatLogFontLargeButton, After333CombatLogSettings.TextSize == CombatLogTextSizeOption.Large);
            ApplyToggleOptionStyle(_combatLogOpacityLightButton, After333CombatLogSettings.BackgroundOpacity == CombatLogOpacityOption.Light);
            ApplyToggleOptionStyle(_combatLogOpacityNormalButton, After333CombatLogSettings.BackgroundOpacity == CombatLogOpacityOption.Normal);
            ApplyToggleOptionStyle(_combatLogOpacityDarkButton, After333CombatLogSettings.BackgroundOpacity == CombatLogOpacityOption.Dark);
        }

        private static void ApplyToggleOptionStyle(Button button, bool selected)
        {
            if (button == null) return;
            var img = button.GetComponent<Image>();
            if (img != null)
            {
                img.color = selected
                    ? new Color(0.14f, 0.45f, 0.58f, 1f)
                    : new Color(0.08f, 0.16f, 0.22f, 0.92f);
            }
        }

        private void ReturnToMainMenu()
        {
            _pendingConfirmationAction = null;
            if (!IsTutorialPracticeMode)
            {
                After333AudioSettings.Save();
                After333CombatLogSettings.Save();
                After333Localization.Save();
            }
            ApplyMainPanelTheme();
            RefreshContextButtons();
            ShowOnly(_mainPanel);
        }

        private void HandleMasterVolumeChanged(float value)
        {
            if (IsTutorialPracticeMode) return;
            After333AudioSettings.SetMasterVolume(value);
            RefreshVolumeLabels();
        }

        private void HandleMusicVolumeChanged(float value)
        {
            if (IsTutorialPracticeMode) return;
            After333AudioSettings.SetMusicVolume(value);
            RefreshVolumeLabels();
        }

        private void HandleEffectsVolumeChanged(float value)
        {
            if (IsTutorialPracticeMode) return;
            After333AudioSettings.SetEffectsVolume(value);
            RefreshVolumeLabels();
        }

        private void RefreshVolumeLabels()
        {
            if (_masterVolumeValueText != null)
            {
                _masterVolumeValueText.text = $"{Mathf.RoundToInt(After333AudioSettings.MasterVolume * 100f)}%";
            }

            if (_musicVolumeValueText != null)
            {
                _musicVolumeValueText.text = $"{Mathf.RoundToInt(After333AudioSettings.MusicVolume * 100f)}%";
            }

            if (_effectsVolumeValueText != null)
            {
                _effectsVolumeValueText.text = $"{Mathf.RoundToInt(After333AudioSettings.EffectsVolume * 100f)}%";
            }
        }

        private void RequestAbandonRun()
        {
            if (IsTutorialPracticeMode) return;
            var draftController = FindSceneComponent<DraftSceneController>(gameObject.scene);
            if (draftController == null || !draftController.CanAbandonCurrentRun)
            {
                ShowNotice(
                    After333Localization.T("settings.abandon_unavailable_title"),
                    After333Localization.T("settings.abandon_unavailable_body"));
                return;
            }

            ShowConfirmation(
                After333Localization.T("settings.abandon_confirm_title"),
                After333Localization.T("settings.abandon_confirm_body"),
                After333Localization.T("settings.abandon_confirm_accept"),
                () =>
                {
                    var controller = FindSceneComponent<DraftSceneController>(gameObject.scene);
                    CloseMenu();
                    controller?.AbandonRunFromSettingsMenu();
                });
        }

        private void RequestSurrender()
        {
            if (IsTutorialPracticeMode) return;
            var currentBattle = FindSceneComponent<BattleBootstrapper>(gameObject.scene);
            if (currentBattle == null || !currentBattle.CanPlayerSurrender)
            {
                ShowNotice(
                    After333Localization.T("settings.surrender_failed_title"),
                    After333Localization.T("settings.surrender_no_battle"));
                return;
            }

            ShowConfirmation(
                After333Localization.T("settings.surrender_confirm_title"),
                After333Localization.T("settings.surrender_confirm_body"),
                After333Localization.T("settings.surrender_confirm_accept"),
                () =>
                {
                    var bootstrapper = FindSceneComponent<BattleBootstrapper>(gameObject.scene);
                    if (bootstrapper != null && bootstrapper.TrySurrenderPlayer(out _))
                    {
                        CloseMenu();
                        return;
                    }

                    ShowNotice(
                        After333Localization.T("settings.surrender_failed_title"),
                        After333Localization.T("settings.surrender_cannot_send"));
                });
        }

        private void RequestLogout()
        {
            if (IsTutorialPracticeMode) return;
            var gameStartController = FindSceneComponent<GameStartSceneController>(gameObject.scene);
            if (gameStartController == null || !gameStartController.IsAccountLoggedIn)
            {
                ShowNotice(
                    After333Localization.T("settings.logout_failed_title"),
                    After333Localization.T("settings.logout_no_account"));
                return;
            }

            if (!gameStartController.CanLogoutAccount)
            {
                ShowNotice(
                    After333Localization.T("settings.logout_wait_title"),
                    After333Localization.T("settings.logout_wait_body"));
                return;
            }

            ShowConfirmation(
                After333Localization.T("settings.logout_confirm_title"),
                After333Localization.T("settings.logout_confirm_body"),
                After333Localization.T("settings.logout"),
                () =>
                {
                    var controller = FindSceneComponent<GameStartSceneController>(gameObject.scene);
                    CloseMenu();
                    controller?.LogoutAccountFromSettingsMenu();
                });
        }

        // Opens the start screen's nickname window in change mode, or explains why it cannot open
        // (30-day cooldown). Shows the current nickname and permanent player code either way.
        private void RequestChangeNickname()
        {
            if (IsTutorialPracticeMode) return;
            var gameStartController = FindSceneComponent<GameStartSceneController>(gameObject.scene);
            if (gameStartController == null || !gameStartController.IsAccountLoggedIn)
            {
                ShowNotice(
                    After333Localization.T("settings.change_nickname"),
                    After333Localization.T("settings.logout_no_account"));
                return;
            }

            var blockedMessage = gameStartController.OpenNicknameChangeFromSettingsMenu();
            if (!string.IsNullOrWhiteSpace(blockedMessage))
            {
                ShowNotice(After333Localization.T("settings.change_nickname"), blockedMessage);
                return;
            }

            CloseMenu();
        }

        // Two confirmations, then immediate deletion on the server (user decision 2026-12-09).
        private void RequestDeleteAccount()
        {
            if (IsTutorialPracticeMode) return;
            var gameStartController = FindSceneComponent<GameStartSceneController>(gameObject.scene);
            if (gameStartController == null || !gameStartController.IsAccountLoggedIn)
            {
                ShowNotice(
                    After333Localization.T("settings.delete_account"),
                    After333Localization.T("settings.logout_no_account"));
                return;
            }

            if (!gameStartController.CanDeleteAccount)
            {
                ShowNotice(
                    After333Localization.T("settings.delete_account"),
                    After333Localization.T("settings.logout_wait_body"));
                return;
            }

            ShowConfirmation(
                After333Localization.T("settings.delete_account"),
                After333Localization.T("settings.delete_confirm1_body"),
                After333Localization.T("common.continue"),
                () => ShowConfirmation(
                    After333Localization.T("settings.delete_confirm2_title"),
                    After333Localization.T("settings.delete_confirm2_body"),
                    After333Localization.T("settings.delete_account"),
                    DeleteAccountConfirmed));
        }

        private async void DeleteAccountConfirmed()
        {
            var controller = FindSceneComponent<GameStartSceneController>(gameObject.scene);
            if (controller == null) return;
            ShowNotice(
                After333Localization.T("settings.delete_account"),
                After333Localization.T("settings.delete_in_progress"));
            var message = await controller.DeleteAccountFromSettingsMenuAsync();
            if (this == null || string.IsNullOrWhiteSpace(message)) return;
            ShowNotice(After333Localization.T("settings.delete_account"), message);
            RefreshContextButtons();
        }

        private void RequestQuit()
        {
            if (IsTutorialPracticeMode) return;
            var message = string.Equals(_sceneName, "Battle_VSlice", StringComparison.Ordinal)
                ? After333Localization.T("settings.quit_confirm_battle")
                : After333Localization.T("settings.quit_confirm_default");
            ShowConfirmation(
                After333Localization.T("settings.quit_game"),
                message,
                After333Localization.T("settings.quit_accept"),
                QuitApplication);
        }

        private void ShowConfirmation(string title, string message, string acceptLabel, Action action)
        {
            _pendingConfirmationAction = action;
            if (_confirmationTitleText != null)
            {
                _confirmationTitleText.text = title;
            }

            if (_confirmationMessageText != null)
            {
                _confirmationMessageText.text = message;
            }

            ConfigureLabel(_confirmationCancelButtonLabel, After333Localization.T("common.cancel"), 26);
            ConfigureLabel(_confirmationAcceptButtonLabel, acceptLabel, 26);
            SetActive(_confirmationCancelButton == null ? null : _confirmationCancelButton.transform as RectTransform, true);
            NoticeTheme.Dialog(_confirmationPanel);
            ShowOnly(_confirmationPanel);
        }

        private void ShowNotice(string title, string message)
        {
            _pendingConfirmationAction = ReturnToMainMenu;
            if (_confirmationTitleText != null)
            {
                _confirmationTitleText.text = title;
            }

            if (_confirmationMessageText != null)
            {
                _confirmationMessageText.text = message;
            }

            ConfigureLabel(_confirmationAcceptButtonLabel, After333Localization.T("common.ok"), 26);
            SetActive(_confirmationCancelButton == null ? null : _confirmationCancelButton.transform as RectTransform, false);
            NoticeTheme.Dialog(_confirmationPanel);
            ShowOnly(_confirmationPanel);
        }

        private void AcceptConfirmation()
        {
            if (IsTutorialPracticeMode) return;
            var action = _pendingConfirmationAction;
            _pendingConfirmationAction = null;
            action?.Invoke();
        }

        private void ShowOnly(RectTransform panel)
        {
            SetActive(_mainPanel, panel == _mainPanel);
            SetActive(_audioPanel, panel == _audioPanel);
            SetActive(_confirmationPanel, panel == _confirmationPanel);
        }

        private void ClearBattleSelection()
        {
            FindSceneComponent<BattlePlayerInputController>(gameObject.scene)?.ClearSelection();
        }

        private static void QuitApplication()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            After333AudioSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }

        private static void SetActive(RectTransform target, bool active)
        {
            if (target != null && target.gameObject.activeSelf != active)
            {
                target.gameObject.SetActive(active);
            }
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

        private static T FindSceneComponent<T>(Scene scene) where T : Component
        {
            var components = Resources.FindObjectsOfTypeAll<T>();
            for (var i = 0; i < components.Length; i++)
            {
                if (components[i] != null && components[i].gameObject.scene == scene)
                {
                    return components[i];
                }
            }

            return null;
        }

        private static T ResolveOrAddComponent<T>(T current, GameObject owner) where T : Component
        {
            if (current != null)
            {
                return current;
            }

            current = owner.GetComponent<T>();
            return current == null ? owner.AddComponent<T>() : current;
        }

        private static RectTransform ResolveOrCreateRect(
            RectTransform current,
            string objectName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 size,
            Vector2 position,
            out bool created)
        {
            if (current == null && parent.Find(objectName) is RectTransform found)
            {
                current = found;
            }

            created = current == null;
            if (!created)
            {
                return current;
            }

            var child = new GameObject(objectName, typeof(RectTransform));
            current = child.GetComponent<RectTransform>();
            current.SetParent(parent, false);
            current.anchorMin = anchorMin;
            current.anchorMax = anchorMax;
            current.pivot = ResolvePivot(anchorMin, anchorMax);
            current.sizeDelta = size;
            current.anchoredPosition = position;
            return current;
        }

        private static RectTransform ResolveOrCreatePanel(
            RectTransform current,
            string objectName,
            Transform parent,
            Vector2 size,
            Color color)
        {
            current = ResolveOrCreateRect(
                current,
                objectName,
                parent,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                size,
                Vector2.zero,
                out var created);
            var image = current.GetComponent<Image>();
            if (image == null)
            {
                image = current.gameObject.AddComponent<Image>();
                image.color = color;
            }
            else if (created)
            {
                image.color = color;
            }

            return current;
        }

        private static Image ResolveOrCreateImage(
            string objectName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color,
            out bool created)
        {
            Image image = null;
            if (parent.Find(objectName) is RectTransform found)
            {
                image = found.GetComponent<Image>();
            }

            created = image == null;
            if (!created)
            {
                return image;
            }

            var child = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            var rect = child.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            image = child.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Button ResolveOrCreateStackButton(
            Button current,
            string objectName,
            Transform parent,
            Color color,
            out Text label)
        {
            current = ResolveOrCreateButton(
                current,
                objectName,
                parent,
                Vector2.zero,
                Vector2.one,
                new Vector2(440f, 72f),
                Vector2.zero,
                color,
                out label);
            var layoutElement = current.GetComponent<LayoutElement>();
            if (layoutElement == null)
            {
                layoutElement = current.gameObject.AddComponent<LayoutElement>();
                layoutElement.preferredHeight = 72f;
                layoutElement.minHeight = 72f;
            }

            return current;
        }

        private static Button ResolveOrCreateButton(
            Button current,
            string objectName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 size,
            Vector2 position,
            Color color,
            out Text label)
        {
            if (current == null && parent.Find(objectName) is RectTransform found)
            {
                current = found.GetComponent<Button>();
            }

            if (current != null)
            {
                label = current.GetComponentInChildren<Text>(true);
                return current;
            }

            var child = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = child.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = ResolvePivot(anchorMin, anchorMax);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var image = child.GetComponent<Image>();
            image.color = color;
            current = child.GetComponent<Button>();
            current.targetGraphic = image;
            var colors = current.colors;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.2f);
            colors.selectedColor = colors.highlightedColor;
            current.colors = colors;
            label = CreateButtonLabel(rect);
            return current;
        }

        private static Slider ResolveOrCreateSlider(
            Slider current,
            string objectName,
            Transform parent,
            Vector2 position)
        {
            if (current == null && parent.Find(objectName) is RectTransform found)
            {
                current = found.GetComponent<Slider>();
            }

            if (current != null)
            {
                return current;
            }

            var sliderObject = new GameObject(objectName, typeof(RectTransform), typeof(Slider));
            var sliderRect = sliderObject.GetComponent<RectTransform>();
            sliderRect.SetParent(parent, false);
            sliderRect.anchorMin = new Vector2(0.5f, 1f);
            sliderRect.anchorMax = new Vector2(0.5f, 1f);
            sliderRect.pivot = new Vector2(0.5f, 1f);
            sliderRect.sizeDelta = new Vector2(576f, 52f);
            sliderRect.anchoredPosition = position;

            var background = ResolveOrCreateImage(
                "Background",
                sliderRect,
                new Vector2(0f, 0.35f),
                new Vector2(1f, 0.65f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.08f, 0.12f, 0.14f, 1f),
                out _);
            var fillArea = ResolveOrCreateRect(
                null,
                "Fill Area",
                sliderRect,
                new Vector2(0f, 0.35f),
                new Vector2(1f, 0.65f),
                new Vector2(-28f, 0f),
                new Vector2(0f, 0f),
                out _);
            fillArea.offsetMin = new Vector2(14f, 0f);
            fillArea.offsetMax = new Vector2(-14f, 0f);
            var fill = ResolveOrCreateImage(
                "Fill",
                fillArea,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                new Color(0.02f, 0.65f, 0.72f, 1f),
                out _);
            var handleArea = ResolveOrCreateRect(
                null,
                "Handle Slide Area",
                sliderRect,
                Vector2.zero,
                Vector2.one,
                new Vector2(-30f, 0f),
                Vector2.zero,
                out _);
            handleArea.offsetMin = new Vector2(15f, 0f);
            handleArea.offsetMax = new Vector2(-15f, 0f);
            var handle = ResolveOrCreateImage(
                "Handle",
                handleArea,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(-18f, -18f),
                new Vector2(18f, 18f),
                new Color(0.93f, 0.78f, 0.28f, 1f),
                out _);

            current = sliderObject.GetComponent<Slider>();
            current.minValue = 0f;
            current.maxValue = 1f;
            current.wholeNumbers = false;
            current.fillRect = fill.rectTransform;
            current.handleRect = handle.rectTransform;
            current.targetGraphic = handle;
            current.direction = Slider.Direction.LeftToRight;
            background.raycastTarget = true;
            return current;
        }

        private static Text ResolveOrCreateText(
            Text current,
            string objectName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 size,
            Vector2 position,
            int fontSize,
            FontStyle fontStyle,
            string value,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            if (current == null && parent.Find(objectName) is RectTransform found)
            {
                current = found.GetComponent<Text>();
            }

            if (current != null)
            {
                return current;
            }

            var child = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            var rect = child.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = ResolvePivot(anchorMin, anchorMax);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            current = child.GetComponent<Text>();
            current.font = ResolveRuntimeFont();
            current.fontSize = fontSize;
            current.fontStyle = fontStyle;
            current.color = Color.white;
            current.alignment = alignment;
            current.horizontalOverflow = HorizontalWrapMode.Wrap;
            current.verticalOverflow = VerticalWrapMode.Truncate;
            current.raycastTarget = false;
            current.text = value;
            return current;
        }

        private static Text CreateButtonLabel(RectTransform parent)
        {
            var child = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var rect = child.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            SetFullStretch(rect);
            rect.offsetMin = new Vector2(12f, 4f);
            rect.offsetMax = new Vector2(-12f, -4f);
            var label = child.GetComponent<Text>();
            label.font = ResolveRuntimeFont();
            label.fontSize = 26;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }

        private static void ConfigureToggleLabel(Text label, string value, int fontSize)
        {
            ConfigureLabel(label, value, fontSize);
            if (label == null) return;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = fontSize;
        }

        private static void ConfigureLabel(Text label, string value, int fontSize)
        {
            if (label == null)
            {
                return;
            }

            label.text = value;
            if (label.font == null)
            {
                label.font = ResolveRuntimeFont();
            }

            if (label.fontSize <= 0)
            {
                label.fontSize = fontSize;
            }
        }

        private static void RemoveObsoleteChild(Transform parent, string objectName)
        {
            if (parent == null || string.IsNullOrWhiteSpace(objectName))
            {
                return;
            }

            var obsoleteChild = parent.Find(objectName);
            if (obsoleteChild == null)
            {
                return;
            }

            obsoleteChild.gameObject.SetActive(false);
            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obsoleteChild.gameObject);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obsoleteChild.gameObject);
            }
        }

        private static Vector2 ResolvePivot(Vector2 anchorMin, Vector2 anchorMax)
        {
            if (anchorMin == anchorMax)
            {
                return anchorMin;
            }

            return new Vector2(0.5f, 0.5f);
        }

        private static void SetFullStretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Font ResolveRuntimeFont()
        {
            try
            {
                var font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR" },
                    32);
                if (font != null)
                {
                    return font;
                }
            }
            catch
            {
            }

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
