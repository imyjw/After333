using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    /// <summary>
    /// Interactive press/hover animator for GameStart main icon buttons (AG-20261214-03).
    /// Swaps between idle (Normal) and active (Pressed) sprites immediately on pointer down
    /// and holds the active sprite briefly on release so quick taps clearly show the reaction.
    /// </summary>
    public sealed class StartIconButtonAnimator : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private const float PressFlashHoldSeconds = 0.14f;
        private const float HoverScale = 1.06f;
        private const float PressedScale = 0.94f;
        private const float ReleasePopScale = 1.05f;
        private const float LerpSpeed = 18f;

        private Button _button;
        private RectTransform _iconRect;
        private Image _iconImage;
        private Image _glowImage;
        private Image _plateImage;
        private Sprite _normalSprite;
        private Sprite _pressedSprite;
        private Color _plateNormalColor = new Color(0.11f, 0.14f, 0.21f, 0.5f); // 기본 상태 투명도
        private Color _plateHoverColor = new Color(0.17f, 0.21f, 0.31f, 0.92f); // 마우스 오버 시
        private Color _platePressedColor = new Color(0.24f, 0.22f, 0.16f, 0.96f);  // 누르고 있을 때
        private Color _plateDisabledColor = new Color(0.10f, 0.11f, 0.14f, 0.62f); // 비활성 상태
        private Color _glowColor = new Color(1.00f, 0.84f, 0.38f, 1f);

        private bool _idleGlow;
        private bool _subdued;
        private float IdleAlpha => _subdued ? 0f : _idleGlow ? .36f : .14f;

        public void SetIdleGlow(bool active)
        {
            if (_idleGlow == active) return;
            _idleGlow = active;
            ApplyVisualStateImmediate();
        }

        public void SetSubdued(bool subdued)
        {
            if (_subdued == subdued) return;
            _subdued = subdued;
            ApplyVisualStateImmediate();
        }

        private bool _isHovered;
        private bool _isPointerDown;
        private float _pressHoldUntil;
        private float _currentScale = 1f;
        private float _currentGlowAlpha = 0.14f;
        private bool _lastInteractable = true;
        private Vector2 _baseIconPos;
        private float _normalExtraOffsetY;
        private float _pressedExtraOffsetY;

        public bool IsPressedVisualActive => _isPointerDown || (UnityEngine.Application.isPlaying && Time.unscaledTime < _pressHoldUntil);
        public Sprite NormalSprite => _normalSprite;
        public Sprite PressedSprite => _pressedSprite;
        public Image IconImage => _iconImage;
        public Image GlowImage => _glowImage;
        public Image PlateImage => _plateImage;

        public void Configure(
            Button button,
            Image iconImage,
            Image glowImage,
            Image plateImage,
            Sprite normalSprite,
            Sprite pressedSprite,
            Color glowColor,
            float normalExtraOffsetY = 0f,
            float pressedExtraOffsetY = 0f)
        {
            _button = button;
            _iconImage = iconImage;
            _iconRect = iconImage != null ? iconImage.rectTransform : null;
            _glowImage = glowImage;
            _plateImage = plateImage;
            _glowColor = glowColor;
            _normalSprite = normalSprite;
            _pressedSprite = pressedSprite;
            _baseIconPos = _iconRect != null ? _iconRect.anchoredPosition : Vector2.zero;
            _normalExtraOffsetY = normalExtraOffsetY;
            _pressedExtraOffsetY = pressedExtraOffsetY;
            _lastInteractable = IsInteractable();
            ApplyVisualStateImmediate();
        }

        public void SetSprites(Sprite normalSprite, Sprite pressedSprite, Color? glowColor = null)
        {
            _normalSprite = normalSprite;
            _pressedSprite = pressedSprite;
            if (glowColor.HasValue)
            {
                _glowColor = glowColor.Value;
            }

            ApplyVisualStateImmediate();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInteractable())
            {
                return;
            }

            _isPointerDown = true;
            _pressHoldUntil = 0f;
            ApplyVisualStateImmediate();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPointerDown)
            {
                return;
            }

            _isPointerDown = false;
            if (UnityEngine.Application.isPlaying && IsInteractable() && _isHovered)
            {
                _pressHoldUntil = Time.unscaledTime + PressFlashHoldSeconds;
            }
            else
            {
                _pressHoldUntil = 0f;
            }

            ApplyVisualStateImmediate();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            if (!IsInteractable())
            {
                return;
            }

            ApplyVisualStateImmediate();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            if (!_isPointerDown)
            {
                ApplyVisualStateImmediate();
            }
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isPointerDown = false;
            _pressHoldUntil = 0f;
            _currentScale = 1f;
            _currentGlowAlpha = 0.14f;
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

            var pressedActive = interactable && IsPressedVisualActive;
            var targetScale = !interactable
                ? 1f
                : _isPointerDown
                    ? PressedScale
                    : pressedActive
                        ? ReleasePopScale
                        : _isHovered
                            ? HoverScale
                            : 1f;
            var targetGlow = !interactable
                ? 0f
                : pressedActive
                    ? 0.72f
                    : _isHovered
                        ? 0.38f
                        : IdleAlpha;

            var t = 1f - Mathf.Exp(-LerpSpeed * Time.unscaledDeltaTime);
            if (Mathf.Abs(_currentScale - targetScale) < 0.0005f)
            {
                _currentScale = targetScale;
            }
            else
            {
                _currentScale = Mathf.Lerp(_currentScale, targetScale, t);
            }

            if (Mathf.Abs(_currentGlowAlpha - targetGlow) < 0.0005f)
            {
                _currentGlowAlpha = targetGlow;
            }
            else
            {
                _currentGlowAlpha = Mathf.Lerp(_currentGlowAlpha, targetGlow, t);
            }

            if (_iconRect != null)
            {
                var desiredIconScale = new Vector3(_currentScale, _currentScale, 1f);
                if (_iconRect.localScale != desiredIconScale)
                {
                    _iconRect.localScale = desiredIconScale;
                }
            }

            if (_glowImage != null)
            {
                var c = _glowColor;
                c.a = _currentGlowAlpha;
                if (_glowImage.color != c)
                {
                    _glowImage.color = c;
                }

                var glowScale = pressedActive ? 1.18f : (_isHovered ? 1.08f : 0.98f);
                var desiredGlowScale = new Vector3(glowScale, glowScale, 1f);
                var currentGlowScale = _glowImage.rectTransform.localScale;
                if ((currentGlowScale - desiredGlowScale).sqrMagnitude < 1e-6f)
                {
                    if (currentGlowScale != desiredGlowScale)
                    {
                        _glowImage.rectTransform.localScale = desiredGlowScale;
                    }
                }
                else
                {
                    _glowImage.rectTransform.localScale = Vector3.Lerp(
                        currentGlowScale,
                        desiredGlowScale,
                        t);
                }
            }
        }

        public void ApplyVisualStateImmediate()
        {
            var interactable = IsInteractable();
            var pressedActive = interactable && IsPressedVisualActive;

            if (_iconImage != null)
            {
                var desiredSprite = pressedActive && _pressedSprite != null
                    ? _pressedSprite
                    : _normalSprite;
                if (desiredSprite != null && _iconImage.sprite != desiredSprite)
                {
                    _iconImage.sprite = desiredSprite;
                }

                _iconImage.color = interactable
                    ? (_subdued && !pressedActive ? new Color(.59f, .63f, .70f, .82f) : Color.white)
                    : new Color(0.55f, 0.57f, 0.62f, 0.72f);
            }

            if (_iconRect != null)
            {
                var extraY = pressedActive ? _pressedExtraOffsetY : _normalExtraOffsetY;
                _iconRect.anchoredPosition = new Vector2(_baseIconPos.x, _baseIconPos.y + extraY);
            }

            if (_plateImage != null)
            {
                _plateImage.color = !interactable
                    ? _plateDisabledColor
                    : pressedActive
                        ? _platePressedColor
                        : _isHovered
                            ? _plateHoverColor
                            : _plateNormalColor;
            }

            if (_iconRect != null && !UnityEngine.Application.isPlaying)
            {
                _currentScale = !interactable
                    ? 1f
                    : _isPointerDown
                        ? PressedScale
                        : _isHovered
                            ? HoverScale
                            : 1f;
                _iconRect.localScale = new Vector3(_currentScale, _currentScale, 1f);
            }

            if (_glowImage != null)
            {
                var c = _glowColor;
                c.a = !interactable
                    ? 0f
                    : pressedActive
                        ? 0.72f
                        : _isHovered
                            ? 0.38f
                            : IdleAlpha;
                _glowImage.color = c;
            }
        }

        private bool IsInteractable()
        {
            return _button == null || _button.IsInteractable();
        }
    }
}
