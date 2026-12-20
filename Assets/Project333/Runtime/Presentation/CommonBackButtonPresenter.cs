using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation
{
    /// <summary>
    /// Unified top-left Back icon button presenter shared across Draft, DeckBuilding/DailyDungeon,
    /// Shop, CardPackOpening, and OwnedCards scenes (AG-20261214-04).
    /// Mirrors GlobalSettingsMenuController's top-right GearButton symmetrically across the screen
    /// regardless of scene CanvasScaler matchWidthOrHeight or aspect ratio.
    /// </summary>
    public sealed class CommonBackButtonPresenter : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public const string NormalSpriteResourcePath = "Project333/UI/CommonBackButton_Normal";
        public const string PressedSpriteResourcePath = "Project333/UI/CommonBackButton_Pressed";

        // Default left mirror of GlobalSettingsMenuController's GearButton (86x86 at -24, -24 on 1920x1080 match=1).
        public static readonly Vector2 UnifiedPosition = new Vector2(24f, -24f);
        public static readonly Vector2 UnifiedSize = new Vector2(86f, 86f);
        public const float HeaderTitleLeftInset = 132f;

        private const float PressFlashHoldSeconds = 0.12f;
        private const float HoverScale = 1.06f;
        private const float PressedScale = 0.93f;
        private const float LerpSpeed = 20f;

        private static Sprite s_normalSprite;
        private static Sprite s_pressedSprite;

        private Button _button;
        private Image _image;
        private RectTransform _rect;
        private Sprite _normal;
        private Sprite _pressed;
        private bool _isHovered;
        private bool _isPointerDown;
        private float _pressHoldUntil;
        private float _currentScale = 1f;
        private bool _lastInteractable = true;

        private RectTransform _cachedGearButtonRect;
        private Canvas _cachedGearCanvas;
        private Canvas _cachedOwnCanvas;
        private float _lastGearSyncScaleRatio = -1f;
        private Vector2 _lastGearAnchoredPos = new Vector2(float.NaN, float.NaN);
        private Vector2 _lastGearSize = new Vector2(float.NaN, float.NaN);

        public bool IsPressedVisualActive =>
            _isPointerDown || (UnityEngine.Application.isPlaying && Time.unscaledTime < _pressHoldUntil);
        public Sprite NormalSprite => _normal;
        public Sprite PressedSprite => _pressed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticSprites()
        {
            s_normalSprite = null;
            s_pressedSprite = null;
        }

        public static Sprite LoadNormalSprite()
        {
            if (s_normalSprite == null) s_normalSprite = LoadSprite(NormalSpriteResourcePath);
            return s_normalSprite;
        }

        public static Sprite LoadPressedSprite()
        {
            if (s_pressedSprite == null) s_pressedSprite = LoadSprite(PressedSpriteResourcePath);
            return s_pressedSprite;
        }

        /// <summary>
        /// Converts an existing scene Back button into the unified top-left 3-D square icon button,
        /// hides any legacy text label without destroying serialized references, clears any lingering
        /// Selectable ColorTint on CanvasRenderer, and attaches press feedback + GearButton mirror sync.
        /// </summary>
        public static CommonBackButtonPresenter Apply(Button button, RectTransform preferredParent = null)
        {
            if (button == null) return null;
            var rect = button.transform as RectTransform;
            if (rect != null)
            {
                if (preferredParent != null && rect.parent != preferredParent)
                {
                    rect.SetParent(preferredParent, false);
                }

                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = UnifiedPosition;
                rect.sizeDelta = UnifiedSize;
                rect.localScale = Vector3.one;
                rect.SetAsLastSibling();
            }

            // Hide legacy text labels ("시작 화면으로", "뒤로" etc.) and rounded borders from old buttons.
            for (var i = 0; i < button.transform.childCount; i++)
            {
                var child = button.transform.GetChild(i);
                if (child != null && child.gameObject.activeSelf)
                {
                    child.gameObject.SetActive(false);
                }
            }

            var outline = button.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            var shadow = button.GetComponent<Shadow>();
            if (shadow != null) shadow.enabled = false;

            var image = button.GetComponent<Image>() ?? button.gameObject.AddComponent<Image>();
            var normal = LoadNormalSprite();
            var pressed = LoadPressedSprite();
            if (normal != null)
            {
                image.sprite = normal;
            }
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
            image.raycastTarget = true;

            // Clear any lingering Selectable ColorTint (e.g., disabledColor applied during DraftOverlayPresenter.Awake
            // while CanvasGroup.interactable was false before switching transition to None).
            image.CrossFadeColor(Color.white, 0f, true, true);
            image.canvasRenderer.SetColor(Color.white);

            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;

            var presenter = button.GetComponent<CommonBackButtonPresenter>()
                ?? button.gameObject.AddComponent<CommonBackButtonPresenter>();
            presenter.Initialize(button, image, normal, pressed);
            return presenter;
        }

        /// <summary>
        /// Shifts a left-aligned header title cleanly to the right of the unified top-left Back button
        /// using a fixed pixel offset so it never overlaps on any screen aspect ratio.
        /// </summary>
        public static void ShiftHeaderTitleRightOfBackButton(Text titleText, float maxAnchorX = 0.38f)
        {
            if (titleText == null) return;
            var rt = titleText.rectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 0.22f);
            rt.anchorMax = new Vector2(maxAnchorX, 0.86f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = new Vector2(HeaderTitleLeftInset, 0f);
            rt.offsetMax = Vector2.zero;
        }

        private void Initialize(Button button, Image image, Sprite normal, Sprite pressed)
        {
            _button = button;
            _image = image;
            _rect = transform as RectTransform;
            _normal = normal;
            _pressed = pressed;
            _cachedOwnCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
            _lastGearSyncScaleRatio = -1f;
            _lastInteractable = IsInteractable();
            SyncMirrorWithGearButton();
            ApplyVisualStateImmediate();
        }

        private void OnEnable()
        {
            _lastGearSyncScaleRatio = -1f;
            SyncMirrorWithGearButton();
            ApplyVisualStateImmediate();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            _isPointerDown = true;
            _pressHoldUntil = 0f;
            ApplyVisualStateImmediate();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPointerDown) return;
            _isPointerDown = false;
            _pressHoldUntil = UnityEngine.Application.isPlaying && IsInteractable() && _isHovered
                ? Time.unscaledTime + PressFlashHoldSeconds
                : 0f;
            ApplyVisualStateImmediate();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            if (IsInteractable()) ApplyVisualStateImmediate();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            if (!_isPointerDown) ApplyVisualStateImmediate();
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isPointerDown = false;
            _pressHoldUntil = 0f;
            _currentScale = 1f;
            ApplyVisualStateImmediate();
        }

        private void Update()
        {
            var interactable = IsInteractable();
            if (interactable != _lastInteractable)
            {
                _lastInteractable = interactable;
                if (!interactable)
                {
                    _isPointerDown = false;
                    _pressHoldUntil = 0f;
                }
                ApplyVisualStateImmediate();
            }

            if (_pressHoldUntil > 0f && Time.unscaledTime >= _pressHoldUntil)
            {
                _pressHoldUntil = 0f;
                ApplyVisualStateImmediate();
            }

            var targetScale = !interactable
                ? 1f
                : _isPointerDown
                    ? PressedScale
                    : _isHovered
                        ? HoverScale
                        : 1f;
            if (Mathf.Abs(_currentScale - targetScale) < 0.0005f)
            {
                _currentScale = targetScale;
            }
            else
            {
                var t = 1f - Mathf.Exp(-LerpSpeed * Time.unscaledDeltaTime);
                _currentScale = Mathf.Lerp(_currentScale, targetScale, t);
            }
            if (_rect != null)
            {
                var desiredScale = new Vector3(_currentScale, _currentScale, 1f);
                if (_rect.localScale != desiredScale)
                {
                    _rect.localScale = desiredScale;
                }
            }
        }

        private void LateUpdate()
        {
            SyncMirrorWithGearButton();
        }

        /// <summary>
        /// Mirrors the scene's top-right GearButton (GlobalSettingsMenuCanvas) in physical screen pixels,
        /// compensating for CanvasScaler differences (e.g., Shop/CardPackOpening match=0.5 vs GearButton match=1.0).
        /// </summary>
        public void SyncMirrorWithGearButton()
        {
            if (_rect == null) _rect = transform as RectTransform;
            if (_rect == null) return;
            if (_cachedOwnCanvas == null) _cachedOwnCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
            if (_cachedGearButtonRect == null || _cachedGearCanvas == null)
            {
                TryResolveGearButton();
            }

            if (_cachedGearButtonRect == null || _cachedGearCanvas == null || _cachedOwnCanvas == null)
            {
                return;
            }

            if (_cachedOwnCanvas.renderMode == RenderMode.WorldSpace ||
                _cachedGearCanvas.renderMode == RenderMode.WorldSpace)
            {
                return;
            }

            var ownScale = _cachedOwnCanvas.scaleFactor;
            var gearScale = _cachedGearCanvas.scaleFactor;
            if (ownScale <= 0.001f || gearScale <= 0.001f)
            {
                return;
            }

            var ratio = gearScale / ownScale;
            var gearPos = _cachedGearButtonRect.anchoredPosition;
            var gearSize = _cachedGearButtonRect.sizeDelta;
            if (gearSize.x <= 1f || gearSize.y <= 1f)
            {
                return;
            }

            if (Mathf.Approximately(ratio, _lastGearSyncScaleRatio) &&
                gearPos == _lastGearAnchoredPos &&
                gearSize == _lastGearSize)
            {
                return;
            }

            _lastGearSyncScaleRatio = ratio;
            _lastGearAnchoredPos = gearPos;
            _lastGearSize = gearSize;

            // Mirror GearButton's top-right (-24, -24, 86x86) into our Canvas's top-left coordinate space.
            _rect.anchorMin = new Vector2(0f, 1f);
            _rect.anchorMax = new Vector2(0f, 1f);
            _rect.pivot = new Vector2(0f, 1f);
            _rect.anchoredPosition = new Vector2(Mathf.Abs(gearPos.x) * ratio, gearPos.y * ratio);
            _rect.sizeDelta = gearSize * ratio;
        }

        private void TryResolveGearButton()
        {
            var scene = gameObject.scene;
            if (!scene.IsValid()) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var settings = root.GetComponentInChildren<Project333.Runtime.Presentation.Settings.GlobalSettingsMenuController>(true);
                if (settings == null) continue;
                var gearTransform = settings.transform.Find("SafeAreaRoot/GearButton") as RectTransform;
                if (gearTransform == null)
                {
                    foreach (var rt in settings.GetComponentsInChildren<RectTransform>(true))
                    {
                        if (string.Equals(rt.name, "GearButton", System.StringComparison.Ordinal))
                        {
                            gearTransform = rt;
                            break;
                        }
                    }
                }

                if (gearTransform != null)
                {
                    _cachedGearButtonRect = gearTransform;
                    _cachedGearCanvas = gearTransform.GetComponentInParent<Canvas>()?.rootCanvas;
                    return;
                }
            }
        }

        public void ApplyVisualStateImmediate()
        {
            var interactable = IsInteractable();
            var pressedActive = interactable && IsPressedVisualActive;
            if (_image != null)
            {
                var desired = pressedActive && _pressed != null ? _pressed : _normal;
                if (desired != null && _image.sprite != desired)
                {
                    _image.sprite = desired;
                }

                _image.canvasRenderer.SetColor(Color.white);
                _image.color = interactable
                    ? Color.white
                    : new Color(0.55f, 0.57f, 0.62f, 0.68f);
            }

            if (_rect != null && !UnityEngine.Application.isPlaying)
            {
                _currentScale = !interactable
                    ? 1f
                    : _isPointerDown
                        ? PressedScale
                        : _isHovered
                            ? HoverScale
                            : 1f;
                _rect.localScale = new Vector3(_currentScale, _currentScale, 1f);
            }
        }

        private bool IsInteractable()
        {
            return _button == null || _button.IsInteractable();
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            var runtime = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            runtime.name = tex.name;
            return runtime;
        }
    }
}
