using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Tutorial
{
    public enum IntroPointerMode
    {
        None,
        Tap,
        Point,
        Drag,
        Attack
    }

    /// <summary>
    /// Pixel-art white-gloved finger guide for the simplified intro tutorial.
    /// Waits ~1s while idle before repeating Tap / Point / Drag / Attack motion,
    /// hides immediately when pointer/touch input starts, resumes after cancel,
    /// and never intercepts raycasts.
    /// </summary>
    public sealed class IntroTutorialPointerView : MonoBehaviour
    {
        public const string FingerSpriteResourcePath = "Project333/UI/Tutorial/IntroFingerPointer";
        public const float DefaultIdleDelaySeconds = 1.0f;

        private const int TrailDotCount = 5;
        private static readonly Vector2 FingerSize = new Vector2(88f, 88f);
        private static readonly Color RingColor = new Color(0.55f, 1f, 0.35f, 0.85f);
        private static readonly Color TrailDotColor = new Color(1f, 0.94f, 0.55f, 0.82f);

        private RectTransform _hostRect;
        private RectTransform _rootRect;
        private CanvasGroup _group;
        private Image _fingerImage;
        private RectTransform _fingerRect;
        private Image _ringImage;
        private RectTransform _ringRect;
        private readonly Image[] _trailDots = new Image[TrailDotCount];

        private Sprite _loadedFingerSprite;
        private Texture2D _fallbackTexture;
        private Sprite _fallbackSprite;
        private Texture2D _ringTexture;
        private Sprite _ringSprite;

        private IntroPointerMode _mode;
        private RectTransform _fromTarget;
        private Image _fromArtwork;
        private RectTransform _toTarget;
        private Image _toArtwork;

        private float _idleTimer;
        private float _animTimer;
        private bool _pointerDownSuppressed;
        private bool _temporarilyHidden;
        private float _idleDelaySeconds = DefaultIdleDelaySeconds;

        public IntroPointerMode Mode => _mode;
        public bool IsVisible => _rootRect != null && _rootRect.gameObject.activeSelf && _group != null && _group.alpha > 0.05f;
        public float IdleDelaySeconds
        {
            get => _idleDelaySeconds;
            set => _idleDelaySeconds = Mathf.Max(0f, value);
        }

        public void Initialize(RectTransform hostRect)
        {
            if (_rootRect != null) return;
            _hostRect = hostRect;
            transform.SetParent(hostRect, false);

            _rootRect = (RectTransform)transform;
            _rootRect.anchorMin = Vector2.zero;
            _rootRect.anchorMax = Vector2.one;
            _rootRect.offsetMin = Vector2.zero;
            _rootRect.offsetMax = Vector2.zero;

            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _group.alpha = 0f;

            BuildPixelSprites();

            for (var i = 0; i < TrailDotCount; i++)
            {
                var dotGo = new GameObject("TrailDot_" + i, typeof(RectTransform), typeof(Image));
                var dotRect = (RectTransform)dotGo.transform;
                dotRect.SetParent(_rootRect, false);
                dotRect.anchorMin = dotRect.anchorMax = _rootRect.pivot;
                dotRect.sizeDelta = new Vector2(10f, 10f);
                var dotImg = dotGo.GetComponent<Image>();
                dotImg.color = TrailDotColor;
                dotImg.raycastTarget = false;
                dotGo.SetActive(false);
                _trailDots[i] = dotImg;
            }

            var ringGo = new GameObject("TapRing", typeof(RectTransform), typeof(Image));
            _ringRect = (RectTransform)ringGo.transform;
            _ringRect.SetParent(_rootRect, false);
            _ringRect.anchorMin = _ringRect.anchorMax = _rootRect.pivot;
            _ringRect.sizeDelta = new Vector2(56f, 56f);
            _ringImage = ringGo.GetComponent<Image>();
            _ringImage.sprite = _ringSprite;
            _ringImage.color = RingColor;
            _ringImage.raycastTarget = false;
            ringGo.SetActive(false);

            var fingerGo = new GameObject("FingerSprite", typeof(RectTransform), typeof(Image));
            _fingerRect = (RectTransform)fingerGo.transform;
            _fingerRect.SetParent(_rootRect, false);
            _fingerRect.anchorMin = _fingerRect.anchorMax = _rootRect.pivot;
            _fingerRect.pivot = new Vector2(0.18f, 0.90f);
            _fingerRect.sizeDelta = FingerSize;
            _fingerImage = fingerGo.GetComponent<Image>();
            _fingerImage.sprite = _loadedFingerSprite != null ? _loadedFingerSprite : _fallbackSprite;
            _fingerImage.preserveAspect = true;
            _fingerImage.raycastTarget = false;

            _rootRect.gameObject.SetActive(false);
        }

        public void SetGuidance(
            IntroPointerMode mode,
            RectTransform fromTarget,
            Image fromArtwork = null,
            RectTransform toTarget = null,
            Image toArtwork = null,
            bool resetIdleDelay = true)
        {
            var same = _mode == mode &&
                       ReferenceEquals(_fromTarget, fromTarget) &&
                       ReferenceEquals(_fromArtwork, fromArtwork) &&
                       ReferenceEquals(_toTarget, toTarget) &&
                       ReferenceEquals(_toArtwork, toArtwork);

            _mode = mode;
            _fromTarget = fromTarget;
            _fromArtwork = fromArtwork;
            _toTarget = toTarget;
            _toArtwork = toArtwork;

            if (mode == IntroPointerMode.None || fromTarget == null)
            {
                HideImmediate();
                return;
            }

            if (!same || resetIdleDelay)
            {
                _idleTimer = 0f;
                _animTimer = 0f;
                if (_group != null) _group.alpha = 0f;
            }

            if (_rootRect != null) _rootRect.gameObject.SetActive(true);
        }

        public void HideImmediate()
        {
            _mode = IntroPointerMode.None;
            _fromTarget = null;
            _fromArtwork = null;
            _toTarget = null;
            _toArtwork = null;
            _idleTimer = 0f;
            _animTimer = 0f;
            if (_group != null) _group.alpha = 0f;
            if (_ringRect != null) _ringRect.gameObject.SetActive(false);
            HideTrailDots();
            if (_rootRect != null) _rootRect.gameObject.SetActive(false);
        }

        public void SetTemporarilyHidden(bool hidden)
        {
            _temporarilyHidden = hidden;
            if (hidden)
            {
                _idleTimer = 0f;
                _animTimer = 0f;
                if (_group != null) _group.alpha = 0f;
            }
        }

        public void NotifyInteractionStarted()
        {
            _pointerDownSuppressed = true;
            _idleTimer = 0f;
            _animTimer = 0f;
            if (_group != null) _group.alpha = 0f;
        }

        public void NotifyInteractionCancelled()
        {
            _pointerDownSuppressed = false;
            _idleTimer = 0f;
            _animTimer = 0f;
        }

        public void ForceRevealNowForTests()
        {
            _pointerDownSuppressed = false;
            _temporarilyHidden = false;
            _idleTimer = _idleDelaySeconds + 0.1f;
            Tick(0.05f);
        }

        public void RefreshPositionOnly()
        {
            if (_rootRect == null || _mode == IntroPointerMode.None || _group == null || _group.alpha <= 0.01f)
                return;
            if (_temporarilyHidden || !TryResolveAnchor(_fromTarget, _fromArtwork, out var startPoint))
                return;

            var fadeIn = Mathf.Clamp01((_idleTimer - _idleDelaySeconds) / 0.18f);
            switch (_mode)
            {
                case IntroPointerMode.Tap:
                    UpdateTapMotion(startPoint, fadeIn);
                    break;
                case IntroPointerMode.Point:
                    UpdatePointMotion(startPoint, fadeIn);
                    break;
                case IntroPointerMode.Drag:
                case IntroPointerMode.Attack:
                    if (TryResolveAnchor(_toTarget, _toArtwork, out var endPoint))
                        UpdateGlideMotion(startPoint, endPoint, fadeIn, _mode == IntroPointerMode.Attack);
                    else
                        UpdateTapMotion(startPoint, fadeIn);
                    break;
            }
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (_rootRect == null || _mode == IntroPointerMode.None) return;

            var inputActive = UnityEngine.Input.GetMouseButton(0) || UnityEngine.Input.touchCount > 0;
            if (inputActive)
            {
                _pointerDownSuppressed = true;
                _idleTimer = 0f;
                _animTimer = 0f;
                _group.alpha = 0f;
                return;
            }

            if (_pointerDownSuppressed)
            {
                _pointerDownSuppressed = false;
                _idleTimer = 0f;
                _animTimer = 0f;
            }

            if (_temporarilyHidden || !TryResolveAnchor(_fromTarget, _fromArtwork, out var startPoint))
            {
                _group.alpha = 0f;
                return;
            }

            var dt = Mathf.Max(0f, unscaledDeltaTime);
            _idleTimer += dt;
            if (_idleTimer < _idleDelaySeconds)
            {
                _group.alpha = 0f;
                return;
            }

            _animTimer += dt;
            var fadeIn = Mathf.Clamp01((_idleTimer - _idleDelaySeconds) / 0.18f);

            switch (_mode)
            {
                case IntroPointerMode.Tap:
                    UpdateTapMotion(startPoint, fadeIn);
                    break;
                case IntroPointerMode.Point:
                    UpdatePointMotion(startPoint, fadeIn);
                    break;
                case IntroPointerMode.Drag:
                case IntroPointerMode.Attack:
                    if (TryResolveAnchor(_toTarget, _toArtwork, out var endPoint))
                    {
                        UpdateGlideMotion(startPoint, endPoint, fadeIn, _mode == IntroPointerMode.Attack);
                    }
                    else
                    {
                        UpdateTapMotion(startPoint, fadeIn);
                    }
                    break;
            }
        }

        private void UpdateTapMotion(Vector2 target, float fadeIn)
        {
            HideTrailDots();
            const float cycle = 1.05f;
            var phase = (_animTimer % cycle) / cycle;

            // Hover slightly down-right, press smoothly onto target, release.
            float press;
            if (phase < 0.35f) press = Mathf.SmoothStep(0f, 1f, phase / 0.35f);
            else if (phase < 0.55f) press = 1f;
            else press = 1f - Mathf.SmoothStep(0f, 1f, (phase - 0.55f) / 0.45f);

            var offset = Vector2.Lerp(new Vector2(22f, -24f), new Vector2(2f, -2f), press);
            _fingerRect.anchoredPosition = target + offset;
            _fingerRect.localScale = Vector3.one * Mathf.Lerp(1.04f, 0.90f, press);
            _fingerRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-8f, 4f, press));
            _group.alpha = fadeIn;

            var showRing = phase >= 0.32f && phase <= 0.85f;
            _ringRect.gameObject.SetActive(showRing);
            if (showRing)
            {
                var ringT = Mathf.Clamp01((phase - 0.32f) / 0.53f);
                _ringRect.anchoredPosition = target;
                _ringRect.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.35f, ringT);
                var c = RingColor;
                c.a = (1f - ringT) * 0.85f * fadeIn;
                _ringImage.color = c;
            }
        }

        private void UpdatePointMotion(Vector2 target, float fadeIn)
        {
            HideTrailDots();
            _ringRect.gameObject.SetActive(false);
            var bob = Mathf.Sin(_animTimer * 4.5f) * 10f;
            _fingerRect.anchoredPosition = target + new Vector2(18f + bob * 0.5f, -22f - bob * 0.5f);
            _fingerRect.localScale = Vector3.one;
            _fingerRect.localRotation = Quaternion.Euler(0f, 0f, -6f);
            _group.alpha = fadeIn;
        }

        private void UpdateGlideMotion(Vector2 start, Vector2 end, float fadeIn, bool isAttack)
        {
            const float cycle = 1.65f;
            var phase = (_animTimer % cycle) / cycle;

            // 0..0.15 hold at start, 0.15..0.72 glide arc to end, 0.72..0.88 press/hold, 0.88..1.0 fade out
            float t;
            float alphaMul = 1f;
            float scale = 1f;
            if (phase < 0.15f)
            {
                t = 0f;
                scale = Mathf.Lerp(1.06f, 0.92f, phase / 0.15f);
            }
            else if (phase < 0.72f)
            {
                t = Mathf.SmoothStep(0f, 1f, (phase - 0.15f) / 0.57f);
                scale = 0.92f;
            }
            else if (phase < 0.88f)
            {
                t = 1f;
                scale = Mathf.Lerp(0.92f, 1.02f, (phase - 0.72f) / 0.16f);
            }
            else
            {
                t = 1f;
                alphaMul = 1f - (phase - 0.88f) / 0.12f;
            }

            var arcHeight = isAttack ? 36f : 26f;
            var pos = EvaluateArc(start, end, t, arcHeight);
            _fingerRect.anchoredPosition = pos;
            _fingerRect.localScale = Vector3.one * scale;
            _fingerRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-6f, 8f, t));
            _group.alpha = fadeIn * alphaMul;

            // Dotted guide path
            var dotColor = isAttack ? new Color(1f, 0.48f, 0.35f, 0.82f) : TrailDotColor;
            for (var i = 0; i < TrailDotCount; i++)
            {
                var dotT = (i + 1f) / (TrailDotCount + 1f);
                var dot = _trailDots[i];
                if (dot == null) continue;
                var visible = dotT <= t + 0.04f && alphaMul > 0.05f;
                dot.gameObject.SetActive(visible);
                if (!visible) continue;
                dot.rectTransform.anchoredPosition = EvaluateArc(start, end, dotT, arcHeight);
                var c = dotColor;
                c.a = dotColor.a * fadeIn * alphaMul;
                dot.color = c;
            }

            var showRing = phase >= 0.70f && phase <= 0.96f;
            _ringRect.gameObject.SetActive(showRing);
            if (showRing)
            {
                var ringT = Mathf.Clamp01((phase - 0.70f) / 0.26f);
                _ringRect.anchoredPosition = end;
                _ringRect.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.35f, ringT);
                var c = isAttack ? new Color(1f, 0.52f, 0.34f, 0.85f) : RingColor;
                c.a = (1f - ringT) * 0.85f * fadeIn;
                _ringImage.color = c;
            }
        }

        private static Vector2 EvaluateArc(Vector2 start, Vector2 end, float t, float arcHeight)
        {
            var linear = Vector2.Lerp(start, end, t);
            linear.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
            return linear;
        }

        private void HideTrailDots()
        {
            for (var i = 0; i < _trailDots.Length; i++)
            {
                if (_trailDots[i] != null) _trailDots[i].gameObject.SetActive(false);
            }
        }

        private bool TryResolveAnchor(RectTransform target, Image artwork, out Vector2 hostLocal)
        {
            hostLocal = default;
            if (_hostRect == null || target == null || !target.gameObject.activeInHierarchy) return false;
            var localCenter = artwork != null
                ? Hand.HandCardStatOverlayLayout.CalculateRenderedSpriteRect(artwork).center
                : target.rect.center;
            var srcCam = ResolveEventCamera(target);
            var dstCam = ResolveEventCamera(_hostRect);
            var screen = RectTransformUtility.WorldToScreenPoint(srcCam, target.TransformPoint(localCenter));
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_hostRect, screen, dstCam, out hostLocal);
        }

        private static Camera ResolveEventCamera(RectTransform rect)
        {
            var canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        }

        private void BuildPixelSprites()
        {
            _loadedFingerSprite = Resources.Load<Sprite>(FingerSpriteResourcePath);
            if (_loadedFingerSprite == null)
            {
                // Procedural pixel fallback if running in an isolated unit test without asset import.
                const int size = 16;
                _fallbackTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "IntroFingerFallback",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                var outline = new Color(0.08f, 0.06f, 0.11f, 1f);
                var pixels = new Color[size * size];
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var inBody = (x >= 2 && x <= 6 && y >= 7 && y <= 14) ||
                                     (x >= 4 && x <= 12 && y >= 3 && y <= 10);
                        var border = inBody && (x == 2 || x == 12 || y == 3 || y == 14);
                        pixels[y * size + x] = border ? outline : inBody ? Color.white : Color.clear;
                    }
                }
                _fallbackTexture.SetPixels(pixels);
                _fallbackTexture.Apply(false, true);
                _fallbackSprite = Sprite.Create(_fallbackTexture, new Rect(0, 0, size, size), new Vector2(0.18f, 0.90f), 100f);
            }

            // 16x16 pixel ring for tap impact pulse
            const int rSize = 16;
            _ringTexture = new Texture2D(rSize, rSize, TextureFormat.RGBA32, false)
            {
                name = "IntroTapRing",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var rPixels = new Color[rSize * rSize];
            var center = (rSize - 1) * 0.5f;
            for (var y = 0; y < rSize; y++)
            {
                for (var x = 0; x < rSize; x++)
                {
                    var d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    rPixels[y * rSize + x] = d >= 5.2f && d <= 7.2f ? Color.white : Color.clear;
                }
            }
            _ringTexture.SetPixels(rPixels);
            _ringTexture.Apply(false, true);
            _ringSprite = Sprite.Create(_ringTexture, new Rect(0, 0, rSize, rSize), new Vector2(0.5f, 0.5f), 100f);
        }

        private void OnDestroy()
        {
            Release(_fallbackSprite);
            Release(_fallbackTexture);
            Release(_ringSprite);
            Release(_ringTexture);
        }

        private static void Release(Object obj)
        {
            if (obj == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
