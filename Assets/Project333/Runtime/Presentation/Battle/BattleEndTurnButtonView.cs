using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Controls the Battle Scene End Turn pixel button:
    /// - Preserves the original PixelEndTurnButton gold-and-teal pixel-art frame via 9-slice.
    /// - Enlarges both visual size (146x88) and actual touch hit area (160x128) while staying clear of opponent tiles.
    /// - Localizes caption live ("턴 종료" / "END TURN") with the Korean-capable pixel font.
    /// - Distinct active (bright golden rim, full saturation) vs inactive (desaturated, dimmed) visuals.
    /// - Immediate tactile press depression on pointer-down and right when End Turn is requested.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleEndTurnButtonView : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerExitHandler
    {
        public const string BlankButtonTextureResourcePath = "Project333/UI/PixelEndTurnButton";
        public const string ButtonShaderResourcePath = "Project333/BattleScene/BattleEndTurnButton";
        public const string LocalizationKey = "battle.end_turn_button";
        public const string VisualRootObjectName = "EndTurnVisualRoot";
        public const string PlateImageObjectName = "EndTurnPlateImage";

        // Geometry inside BattleResourcesSafeArea (1080p height-scaled canvas).
        // Opponent back tiles stop at safeRight - 164px; hit rect stops at safeRight - 160px (4px clear).
        public const float RightEdgeInset = 10f;
        public static readonly Vector2 ButtonVisualSize = new Vector2(146f, 88f);
        // Negative raycastPadding expands the real touch area to 160x128 (left +4, bottom +20, right +10, top +20).
        public static readonly Vector4 TouchRaycastPadding = new Vector4(-4f, -20f, -10f, -20f);

        private const float PressScale = 0.91f;
        private const float PressOffsetY = -4f;
        private const float RequestPressPulseDuration = 0.17f;

        private const float ActiveSaturation = 1.08f;
        private const float ActiveBrightness = 1.06f;
        private const float ActiveRimBoost = 0.72f;

        private const float InactiveSaturation = 0.22f;
        private const float InactiveBrightness = 0.56f;
        private const float InactiveRimBoost = 0.0f;

        private const float PressedBrightnessFactor = 0.84f;

        private static readonly Color ActiveLabelColor = new Color(1f, 0.988f, 0.945f, 1f);
        private static readonly Color InactiveLabelColor = new Color(0.60f, 0.65f, 0.70f, 0.88f);
        private static readonly Color LabelOutlineColor = new Color(0.03f, 0.06f, 0.08f, 1f);
        private static readonly Color FallbackInactiveTint = new Color(0.46f, 0.49f, 0.53f, 0.94f);

        private static readonly int SaturationId = Shader.PropertyToID("_Saturation");
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        private static readonly int RimBoostId = Shader.PropertyToID("_RimBoost");
        private static readonly int PressFlashId = Shader.PropertyToID("_PressFlash");

        // Tight crop & 9-slice metrics matching PixelEndTurnButton.png (2021x778).
        private const float SourceRefWidth = 2021f;
        private const float SourceRefHeight = 778f;
        private const float SourceCropLeft = 31f;
        private const float SourceCropBottom = 24f;
        private const float SourceCropWidth = 1957f;
        private const float SourceCropHeight = 713f;
        private const float SourceBorderX = 360f;
        private const float SourceBorderY = 180f;

        private static Sprite s_cachedSlicedPlateSprite;
        private static Texture2D s_cachedPlateSourceTexture;
        private static Shader s_cachedButtonShader;

        private Button _button;
        private Image _hitImage;
        private RectTransform _visualRoot;
        private Image _plateImage;
        private TMP_Text _captionText;
        private Material _buttonMaterial;

        private bool _isInteractable = true;
        private bool _isPointerHeld;
        private float _pressPulseRemaining;
        private float _currentPressAmount;
        private bool _visualStateInitialized;
        private bool _languageSubscribed;

        public Button Button => _button;
        public Image HitImage => _hitImage;
        public RectTransform VisualRoot => _visualRoot;
        public Image PlateImage => _plateImage;
        public TMP_Text CaptionText => _captionText;
        public Material ButtonMaterial => _buttonMaterial;
        public bool IsInteractableState => _isInteractable;
        public float CurrentPressAmount => _currentPressAmount;
        public bool IsPressPulseActive => _pressPulseRemaining > 0f;

        public static Sprite LoadSlicedPlateSprite()
        {
            var texture = Resources.Load<Texture2D>(BlankButtonTextureResourcePath);
            if (texture == null)
            {
                return null;
            }

            if (s_cachedSlicedPlateSprite != null && s_cachedPlateSourceTexture == texture)
            {
                return s_cachedSlicedPlateSprite;
            }

            var sx = texture.width / SourceRefWidth;
            var sy = texture.height / SourceRefHeight;
            var rect = new Rect(
                Mathf.Round(SourceCropLeft * sx),
                Mathf.Round(SourceCropBottom * sy),
                Mathf.Round(SourceCropWidth * sx),
                Mathf.Round(SourceCropHeight * sy));
            var border = new Vector4(
                Mathf.Round(SourceBorderX * sx),
                Mathf.Round(SourceBorderY * sy),
                Mathf.Round(SourceBorderX * sx),
                Mathf.Round(SourceBorderY * sy));

            s_cachedSlicedPlateSprite = Sprite.Create(
                texture,
                rect,
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                border);
            s_cachedSlicedPlateSprite.name = "PixelEndTurnButton_9Slice";
            s_cachedSlicedPlateSprite.hideFlags = HideFlags.HideAndDontSave;
            s_cachedPlateSourceTexture = texture;
            return s_cachedSlicedPlateSprite;
        }

        public static Shader LoadButtonShader()
        {
            if (s_cachedButtonShader == null)
            {
                s_cachedButtonShader = Resources.Load<Shader>(ButtonShaderResourcePath);
                if (s_cachedButtonShader == null)
                {
                    s_cachedButtonShader = Shader.Find("Project333/UI/BattleEndTurnButton");
                }
            }

            return s_cachedButtonShader;
        }

        public static BattleEndTurnButtonView Attach(Button button)
        {
            if (button == null)
            {
                return null;
            }

            var view = button.GetComponent<BattleEndTurnButtonView>();
            if (view == null)
            {
                view = button.gameObject.AddComponent<BattleEndTurnButtonView>();
            }

            view.Initialize(button);
            return view;
        }

        public void Initialize(Button button)
        {
            _button = button;
            if (_button == null)
            {
                return;
            }

            var buttonRect = _button.transform as RectTransform;
            if (buttonRect != null)
            {
                buttonRect.anchorMin = new Vector2(1f, 0.5f);
                buttonRect.anchorMax = new Vector2(1f, 0.5f);
                buttonRect.pivot = new Vector2(1f, 0.5f);
                buttonRect.anchoredPosition = new Vector2(-RightEdgeInset, 0f);
                buttonRect.sizeDelta = ButtonVisualSize;
                buttonRect.localRotation = Quaternion.identity;
                buttonRect.localScale = Vector3.one;
            }

            // Root Graphic acts as a stationary expanded touch hitbox so press animations never shift hit rects.
            _hitImage = _button.GetComponent<Image>();
            if (_hitImage == null)
            {
                _hitImage = _button.gameObject.AddComponent<Image>();
            }

            _hitImage.sprite = null;
            _hitImage.overrideSprite = null;
            _hitImage.color = Color.clear;
            _hitImage.raycastTarget = true;
            _hitImage.raycastPadding = TouchRaycastPadding;

            _button.targetGraphic = _hitImage;
            _button.transition = Selectable.Transition.None;

            EnsureVisualHierarchy();
            EnsureMaterial();
            SubscribeLanguageChanged();
            RefreshCaption();

            _isInteractable = _button.interactable;
            _visualStateInitialized = false;
            ApplyVisualState(force: true);
        }

        public void SetInteractableState(bool interactable)
        {
            if (_visualStateInitialized && _isInteractable == interactable)
            {
                return;
            }

            _isInteractable = interactable;
            if (!interactable)
            {
                _isPointerHeld = false;
            }

            ApplyVisualState(force: true);
        }

        public void TriggerRequestPressFeedback()
        {
            _pressPulseRemaining = RequestPressPulseDuration;
            _currentPressAmount = 1f;
            ApplyVisualState(force: true);
        }

        public void ResetPressFeedback()
        {
            _isPointerHeld = false;
            _pressPulseRemaining = 0f;
            _currentPressAmount = 0f;
            ApplyVisualState(force: true);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_isInteractable || (_button != null && !_button.interactable))
            {
                return;
            }

            _isPointerHeld = true;
            _currentPressAmount = 1f;
            ApplyVisualState(force: true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPointerHeld)
            {
                return;
            }

            _isPointerHeld = false;
            if (_pressPulseRemaining <= 0f)
            {
                _currentPressAmount = 0f;
                ApplyVisualState(force: true);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isPointerHeld)
            {
                return;
            }

            _isPointerHeld = false;
            if (_pressPulseRemaining <= 0f)
            {
                _currentPressAmount = 0f;
                ApplyVisualState(force: true);
            }
        }

        private void OnEnable()
        {
            SubscribeLanguageChanged();
            RefreshCaption();
        }

        private void OnDisable()
        {
            UnsubscribeLanguageChanged();
            ResetPressFeedback();
        }

        private void OnDestroy()
        {
            UnsubscribeLanguageChanged();
            if (_buttonMaterial != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(_buttonMaterial);
                }
                else
                {
                    DestroyImmediate(_buttonMaterial);
                }

                _buttonMaterial = null;
            }
        }

        private void Update()
        {
            if (_pressPulseRemaining <= 0f)
            {
                return;
            }

            _pressPulseRemaining = Mathf.Max(0f, _pressPulseRemaining - Time.unscaledDeltaTime);
            var pulseT = _pressPulseRemaining / RequestPressPulseDuration;
            // Hold full press briefly at start, then snap smoothly back out.
            _currentPressAmount = _isPointerHeld ? 1f : Mathf.Clamp01(pulseT * 1.35f);
            ApplyVisualState(force: true);
        }

        private void SubscribeLanguageChanged()
        {
            if (_languageSubscribed)
            {
                return;
            }

            After333Localization.LanguageChanged -= HandleLanguageChanged;
            After333Localization.LanguageChanged += HandleLanguageChanged;
            _languageSubscribed = true;
        }

        private void UnsubscribeLanguageChanged()
        {
            if (!_languageSubscribed)
            {
                return;
            }

            After333Localization.LanguageChanged -= HandleLanguageChanged;
            _languageSubscribed = false;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshCaption();
        }

        public void RefreshCaption()
        {
            if (_captionText == null)
            {
                return;
            }

            var label = After333Localization.T(LocalizationKey);
            if (_captionText.text != label)
            {
                _captionText.text = label;
            }
        }

        private void EnsureVisualHierarchy()
        {
            if (_button == null)
            {
                return;
            }

            var buttonTransform = _button.transform;
            var existingRoot = buttonTransform.Find(VisualRootObjectName) as RectTransform;
            if (existingRoot != null)
            {
                _visualRoot = existingRoot;
            }
            else
            {
                var rootGo = new GameObject(VisualRootObjectName, typeof(RectTransform));
                rootGo.layer = gameObject.layer;
                rootGo.transform.SetParent(buttonTransform, false);
                _visualRoot = rootGo.GetComponent<RectTransform>();
            }

            _visualRoot.anchorMin = Vector2.zero;
            _visualRoot.anchorMax = Vector2.one;
            _visualRoot.pivot = new Vector2(0.5f, 0.5f);
            _visualRoot.offsetMin = Vector2.zero;
            _visualRoot.offsetMax = Vector2.zero;
            _visualRoot.localRotation = Quaternion.identity;
            _visualRoot.localScale = Vector3.one;

            var existingPlate = _visualRoot.Find(PlateImageObjectName);
            GameObject plateGo;
            if (existingPlate != null)
            {
                plateGo = existingPlate.gameObject;
            }
            else
            {
                plateGo = new GameObject(PlateImageObjectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                plateGo.layer = gameObject.layer;
                plateGo.transform.SetParent(_visualRoot, false);
            }

            var plateRect = plateGo.GetComponent<RectTransform>();
            plateRect.anchorMin = Vector2.zero;
            plateRect.anchorMax = Vector2.one;
            plateRect.pivot = new Vector2(0.5f, 0.5f);
            plateRect.offsetMin = Vector2.zero;
            plateRect.offsetMax = Vector2.zero;
            plateRect.SetAsFirstSibling();

            _plateImage = plateGo.GetComponent<Image>();
            var plateSprite = LoadSlicedPlateSprite();
            _plateImage.sprite = plateSprite;
            _plateImage.overrideSprite = null;
            _plateImage.type = plateSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            _plateImage.preserveAspect = false;
            if (plateSprite != null)
            {
                _plateImage.pixelsPerUnitMultiplier = plateSprite.rect.height / Mathf.Max(1f, ButtonVisualSize.y);
            }
            _plateImage.color = Color.white;
            _plateImage.raycastTarget = false;

            // Reuse existing authored TMP_Text child if present, otherwise create one inside _visualRoot.
            foreach (var legacyText in _button.GetComponentsInChildren<Text>(true))
            {
                legacyText.enabled = false;
            }

            _captionText = _button.GetComponentInChildren<TMP_Text>(true);
            if (_captionText == null)
            {
                var captionGo = new GameObject("CaptionText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                captionGo.layer = gameObject.layer;
                captionGo.transform.SetParent(_visualRoot, false);
                _captionText = captionGo.GetComponent<TextMeshProUGUI>();
            }
            else if (_captionText.transform.parent != _visualRoot)
            {
                _captionText.transform.SetParent(_visualRoot, false);
            }

            var captionRect = _captionText.rectTransform;
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.pivot = new Vector2(0.5f, 0.5f);
            captionRect.offsetMin = new Vector2(18f, 14f);
            captionRect.offsetMax = new Vector2(-18f, -14f);
            captionRect.localRotation = Quaternion.identity;
            captionRect.localScale = Vector3.one;
            captionRect.SetAsLastSibling();

            var pixelFont = CardFaceTmpResources.CardFontAsset;
            if (pixelFont != null)
            {
                _captionText.font = pixelFont;
            }

            _captionText.enabled = true;
            _captionText.richText = false;
            _captionText.fontStyle = FontStyles.Bold;
            _captionText.alignment = TextAlignmentOptions.Midline;
            _captionText.textWrappingMode = TextWrappingModes.NoWrap;
            _captionText.overflowMode = TextOverflowModes.Overflow;
            _captionText.enableAutoSizing = true;
            _captionText.fontSizeMin = 15f;
            _captionText.fontSizeMax = 26f;
            _captionText.outlineWidth = 0.22f;
            _captionText.outlineColor = LabelOutlineColor;
            _captionText.raycastTarget = false;
        }

        private void EnsureMaterial()
        {
            if (_plateImage == null)
            {
                return;
            }

            if (_buttonMaterial == null)
            {
                var shader = LoadButtonShader();
                if (shader != null && shader.isSupported)
                {
                    _buttonMaterial = new Material(shader)
                    {
                        name = "BattleEndTurnButtonRuntimeMaterial",
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                }
            }

            if (_buttonMaterial != null)
            {
                _plateImage.material = _buttonMaterial;
            }
        }

        private void ApplyVisualState(bool force)
        {
            if (!force && _visualStateInitialized)
            {
                return;
            }

            _visualStateInitialized = true;

            var press = Mathf.Clamp01(_currentPressAmount);
            var pulseFlash = _pressPulseRemaining > 0f
                ? Mathf.Clamp01(_pressPulseRemaining / RequestPressPulseDuration)
                : 0f;

            if (_visualRoot != null)
            {
                var scale = Mathf.Lerp(1f, PressScale, press);
                _visualRoot.localScale = new Vector3(scale, scale, 1f);
                _visualRoot.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, PressOffsetY, press));
            }

            // While the immediate request-press pulse is finishing, keep a hint of active warmth
            // before settling into the fully desaturated inactive state.
            var visualActive = _isInteractable ? 1f : pulseFlash * 0.45f;
            var saturation = Mathf.Lerp(InactiveSaturation, ActiveSaturation, visualActive);
            var brightness = Mathf.Lerp(InactiveBrightness, ActiveBrightness, visualActive) *
                             Mathf.Lerp(1f, PressedBrightnessFactor, press);
            var rimBoost = Mathf.Lerp(InactiveRimBoost, ActiveRimBoost, visualActive);

            if (_buttonMaterial != null)
            {
                _buttonMaterial.SetFloat(SaturationId, saturation);
                _buttonMaterial.SetFloat(BrightnessId, brightness);
                _buttonMaterial.SetFloat(RimBoostId, rimBoost);
                _buttonMaterial.SetFloat(PressFlashId, pulseFlash * 0.55f);
                if (_plateImage != null)
                {
                    _plateImage.color = Color.white;
                }
            }
            else if (_plateImage != null)
            {
                var baseColor = Color.Lerp(FallbackInactiveTint, Color.white, visualActive);
                var pressMul = Mathf.Lerp(1f, PressedBrightnessFactor, press);
                _plateImage.color = new Color(
                    baseColor.r * pressMul,
                    baseColor.g * pressMul,
                    baseColor.b * pressMul,
                    baseColor.a);
            }

            if (_captionText != null)
            {
                var labelColor = Color.Lerp(InactiveLabelColor, ActiveLabelColor, visualActive);
                var labelMul = Mathf.Lerp(1f, 0.88f, press);
                _captionText.color = new Color(
                    labelColor.r * labelMul,
                    labelColor.g * labelMul,
                    labelColor.b * labelMul,
                    labelColor.a);
            }
        }
    }
}
