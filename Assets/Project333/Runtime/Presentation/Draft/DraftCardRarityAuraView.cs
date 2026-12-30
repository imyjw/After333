using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Hand;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Draft
{
    /// <summary>
    /// Per-card Draft offer VFX:
    /// - Rarity border aura (Rare=Blue, Unique=Red, Legendary=Gold)
    /// - Simultaneous card entrance rise/fade
    /// - Hover/press focus scale and aura brighten
    /// - Pick flash and non-selected fade feedback
    /// </summary>
    public sealed class DraftCardRarityAuraView :
        MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        private const int GlowTextureSize = 64;
        private const float EntranceDuration = 0.26f;
        private const float EntranceStartScale = 0.92f;
        private const float EntranceLiftDistance = 28f;
        private const float HoverScale = 1.04f;
        private const float PressedScale = 0.985f;
        private const float PickFlashDuration = 0.24f;
        private const float NonSelectedDimDuration = 0.18f;
        private const float NonSelectedDimAlpha = 0.36f;

        private static Texture2D s_sharedGlowTexture;
        private static Sprite s_sharedGlowSprite;

        private Image _artworkImage;
        private CanvasGroup _canvasGroup;
        private RectTransform _backRoot;
        private RectTransform _pickFlashRoot;
        private Image _pickFlashImage;
        private readonly Image[] _edges = new Image[4];
        private readonly Image[] _coreEdges = new Image[4];

        private CardRarity _rarity = CardRarity.Common;
        private bool _hasAura;
        private Color _auraColor = Color.clear;
        private Color _coreColor = Color.white;
        private float _intensityBoost = 1f;
        private float _phaseOffset;
        private float _ambientTime;
        private Vector2 _lastRenderedCenter;
        private Vector2 _lastRenderedSize;

        // Entrance animation state (simultaneous across all 3 cards)
        private bool _isPlayingEntrance;
        private float _entranceElapsed;
        private float _entranceScale = 1f;
        private float _entranceLiftY;
        private float _entranceAlpha = 1f;

        // Hover / touch focus state
        private bool _isHovered;
        private bool _isPressed;
        private float _focusScale = 1f;
        private float _focusAuraBoost;

        // Pick flash & non-selected dim state
        private float _pickFlashRemaining;
        private bool _isDimmed;
        private float _dimElapsed;
        private float _dimAlpha = 1f;

        // Tutorial focus highlight multiplier (persists across per-frame Update in PlayMode)
        private float _tutorialAlphaMultiplier = 1f;
        private float _tutorialScaleMultiplier = 1f;

        public bool HasAura => _hasAura;
        public CardRarity ActiveRarity => _rarity;
        public Color ActiveAuraColor => _auraColor;
        public bool IsHovered => _isHovered;
        public bool IsPressed => _isPressed;
        public bool IsPlayingEntrance => _isPlayingEntrance;
        public bool IsDimmed => _isDimmed;
        public bool IsPickFlashActive => _pickFlashRemaining > 0f;
        public float CurrentFocusScale => _focusScale;
        public RectTransform BackRoot => _backRoot;
        public RectTransform PickFlashRoot => _pickFlashRoot;

        public static bool TryGetRarityAuraPalette(
            CardRarity rarity,
            out Color auraColor,
            out Color coreColor,
            out float intensityBoost)
        {
            switch (rarity)
            {
                case CardRarity.Rare:
                    auraColor = new Color(0.18f, 0.57f, 1f, 1f);
                    coreColor = new Color(0.72f, 0.9f, 1f, 1f);
                    intensityBoost = 1f;
                    return true;
                case CardRarity.Unique:
                    auraColor = new Color(1f, 0.08f, 0.1f, 1f);
                    coreColor = new Color(1f, 0.26f, 0.22f, 1f);
                    intensityBoost = 1.32f;
                    return true;
                case CardRarity.Legendary:
                    auraColor = new Color(1f, 0.78f, 0.06f, 1f);
                    coreColor = new Color(1f, 0.95f, 0.66f, 1f);
                    intensityBoost = 1.18f;
                    return true;
                default:
                    auraColor = Color.clear;
                    coreColor = Color.clear;
                    intensityBoost = 0f;
                    return false;
            }
        }

        public static DraftCardRarityAuraView EnsureAttached(Button optionButton, Image artworkImage)
        {
            if (optionButton == null || artworkImage == null)
            {
                return null;
            }

            if (!optionButton.TryGetComponent<DraftCardRarityAuraView>(out var view))
            {
                view = optionButton.gameObject.AddComponent<DraftCardRarityAuraView>();
            }

            view.Initialize(artworkImage);
            return view;
        }

        public void Initialize(Image artworkImage)
        {
            if (artworkImage == null)
            {
                return;
            }

            _artworkImage = artworkImage;
            if (!TryGetComponent<CanvasGroup>(out _canvasGroup))
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            EnsureVisuals();
            SyncSiblingOrder();
        }

        public void SetRarity(CardRarity? rarity, int slotIndex = 0)
        {
            _phaseOffset = slotIndex * 1.1f;
            ResetPickAndDimState();

            if (!rarity.HasValue)
            {
                Clear();
                return;
            }

            EnsureVisuals();
            SyncSiblingOrder();

            _rarity = rarity.Value;
            if (!TryGetRarityAuraPalette(
                _rarity,
                out var auraColor,
                out var coreColor,
                out var intensityBoost))
            {
                _hasAura = false;
                _auraColor = Color.clear;
                _coreColor = Color.clear;
                _intensityBoost = 0f;
                if (_backRoot != null) _backRoot.gameObject.SetActive(false);
            }
            else
            {
                _hasAura = true;
                _auraColor = auraColor;
                _coreColor = coreColor;
                _intensityBoost = intensityBoost;

                if (_backRoot != null) _backRoot.gameObject.SetActive(true);
                var showCoreRim = _rarity == CardRarity.Unique;
                for (var i = 0; i < _edges.Length; i++)
                {
                    if (_edges[i] != null) _edges[i].gameObject.SetActive(true);
                    if (_coreEdges[i] != null) _coreEdges[i].gameObject.SetActive(showCoreRim);
                }
            }

            UpdatePickFlashVisibility();
            RefreshBounds();
            ApplyAnimationFrame();
        }

        /// <summary>Starts simultaneous rise + fade-in entrance for this draft option card.</summary>
        public void PlayEntrance()
        {
            EnsureVisuals();
            ResetPickAndDimState();
            _isPlayingEntrance = true;
            _entranceElapsed = 0f;
            _entranceScale = EntranceStartScale;
            _entranceLiftY = -EntranceLiftDistance;
            _entranceAlpha = 0f;
            ApplyTransformAndAlpha();
        }

        /// <summary>Flashes the selected card briefly when picked.</summary>
        public void PlayPickFlash()
        {
            EnsureVisuals();
            _isDimmed = false;
            _dimAlpha = 1f;
            _pickFlashRemaining = PickFlashDuration;
            UpdatePickFlashVisibility();
            RefreshBounds();
            ApplyAnimationFrame();
            ApplyTransformAndAlpha();
        }

        /// <summary>Softly dims a non-selected card when another option is picked.</summary>
        public void PlayNonSelectedDim()
        {
            _isDimmed = true;
            _dimElapsed = 0f;
            _isHovered = false;
            _isPressed = false;
            ApplyTransformAndAlpha();
        }

        public void SetTutorialFocusStyle(float alphaMultiplier, float scaleMultiplier)
        {
            _tutorialAlphaMultiplier = Mathf.Clamp01(alphaMultiplier);
            _tutorialScaleMultiplier = Mathf.Clamp(scaleMultiplier, 0.5f, 1.5f);
            ApplyTransformAndAlpha();
        }

        public void ResetInteractionState()
        {
            _isHovered = false;
            _isPressed = false;
            _focusScale = 1f;
            _focusAuraBoost = 0f;
            ApplyTransformAndAlpha();
        }

        public void Clear()
        {
            _rarity = CardRarity.Common;
            _hasAura = false;
            _auraColor = Color.clear;
            _coreColor = Color.clear;
            _intensityBoost = 0f;
            _isPlayingEntrance = false;
            _entranceScale = 1f;
            _entranceLiftY = 0f;
            _entranceAlpha = 1f;
            _tutorialAlphaMultiplier = 1f;
            _tutorialScaleMultiplier = 1f;
            ResetPickAndDimState();
            ResetInteractionState();

            if (_backRoot != null) _backRoot.gameObject.SetActive(false);
            if (_pickFlashRoot != null) _pickFlashRoot.gameObject.SetActive(false);
        }

        public void RefreshBounds()
        {
            if (_artworkImage == null)
            {
                return;
            }

            var renderedRect = ResolveRenderedCardRect(_artworkImage);
            if (renderedRect.width <= 1f || renderedRect.height <= 1f)
            {
                return;
            }

            _lastRenderedCenter = renderedRect.center;
            _lastRenderedSize = renderedRect.size;

            if (_hasAura && _backRoot != null)
            {
                var minSide = Mathf.Min(renderedRect.width, renderedRect.height);
                var thicknessMultiplier = _rarity == CardRarity.Unique ? 1.24f : 1f;
                var edgeThickness = Mathf.Clamp(minSide * 0.145f * thicknessMultiplier, 24f, 102f);
                var cornerOverhang = edgeThickness * 0.72f;
                var halfW = renderedRect.width * 0.5f;
                var halfH = renderedRect.height * 0.5f;

                PositionRect(
                    _edges[0].rectTransform,
                    new Vector2(renderedRect.width + cornerOverhang, edgeThickness),
                    renderedRect.center + new Vector2(0f, halfH));
                PositionRect(
                    _edges[1].rectTransform,
                    new Vector2(renderedRect.width + cornerOverhang, edgeThickness),
                    renderedRect.center + new Vector2(0f, -halfH));
                PositionRect(
                    _edges[2].rectTransform,
                    new Vector2(edgeThickness, renderedRect.height + cornerOverhang),
                    renderedRect.center + new Vector2(-halfW, 0f));
                PositionRect(
                    _edges[3].rectTransform,
                    new Vector2(edgeThickness, renderedRect.height + cornerOverhang),
                    renderedRect.center + new Vector2(halfW, 0f));

                var coreThickness = edgeThickness * 0.52f;
                var coreOverhang = coreThickness * 0.72f;
                PositionRect(
                    _coreEdges[0].rectTransform,
                    new Vector2(renderedRect.width + coreOverhang, coreThickness),
                    renderedRect.center + new Vector2(0f, halfH));
                PositionRect(
                    _coreEdges[1].rectTransform,
                    new Vector2(renderedRect.width + coreOverhang, coreThickness),
                    renderedRect.center + new Vector2(0f, -halfH));
                PositionRect(
                    _coreEdges[2].rectTransform,
                    new Vector2(coreThickness, renderedRect.height + coreOverhang),
                    renderedRect.center + new Vector2(-halfW, 0f));
                PositionRect(
                    _coreEdges[3].rectTransform,
                    new Vector2(coreThickness, renderedRect.height + coreOverhang),
                    renderedRect.center + new Vector2(halfW, 0f));
            }

            if (_pickFlashRoot != null && _pickFlashRoot.gameObject.activeSelf)
            {
                PositionRect(_pickFlashRoot, renderedRect.size, renderedRect.center + new Vector2(0f, _entranceLiftY));
            }
        }

        public void AdvanceAnimation(float deltaTime)
        {
            var dt = Mathf.Max(0f, deltaTime);
            _ambientTime += dt;

            if (_isPlayingEntrance)
            {
                _entranceElapsed += dt;
                var raw = Mathf.Clamp01(_entranceElapsed / EntranceDuration);
                var eased = 1f - Mathf.Pow(1f - raw, 3f);
                _entranceScale = Mathf.Lerp(EntranceStartScale, 1f, eased);
                _entranceLiftY = Mathf.Lerp(-EntranceLiftDistance, 0f, eased);
                _entranceAlpha = eased;
                if (raw >= 1f)
                {
                    _isPlayingEntrance = false;
                    _entranceScale = 1f;
                    _entranceLiftY = 0f;
                    _entranceAlpha = 1f;
                }
            }

            if (_isDimmed)
            {
                _dimElapsed += dt;
                var dimT = Mathf.Clamp01(_dimElapsed / NonSelectedDimDuration);
                _dimAlpha = Mathf.Lerp(1f, NonSelectedDimAlpha, dimT);
            }
            else
            {
                _dimAlpha = 1f;
            }

            if (_pickFlashRemaining > 0f)
            {
                _pickFlashRemaining = Mathf.Max(0f, _pickFlashRemaining - dt);
                if (_pickFlashRemaining <= 0f)
                {
                    UpdatePickFlashVisibility();
                }
            }

            var targetFocusScale = _isPressed ? PressedScale : _isHovered ? HoverScale : 1f;
            var targetFocusBoost = (_isHovered || _isPressed) ? 0.28f : 0f;
            var lerpFactor = dt > 0f ? 1f - Mathf.Exp(-14f * dt) : 1f;
            _focusScale = Mathf.Lerp(_focusScale, targetFocusScale, lerpFactor);
            _focusAuraBoost = Mathf.Lerp(_focusAuraBoost, targetFocusBoost, lerpFactor);

            ApplyTransformAndAlpha();
            ApplyAnimationFrame();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_isDimmed) return;
            _isHovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isDimmed) return;
            _isPressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isPressed = false;
            _focusScale = 1f;
            _focusAuraBoost = 0f;
            _entranceLiftY = 0f;
            _entranceScale = 1f;
            _entranceAlpha = 1f;
            _isPlayingEntrance = false;
            _tutorialAlphaMultiplier = 1f;
            _tutorialScaleMultiplier = 1f;
            ApplyTransformAndAlpha();
        }

        private void Update()
        {
            AdvanceAnimation(Time.unscaledDeltaTime);
        }

        private void ResetPickAndDimState()
        {
            _pickFlashRemaining = 0f;
            _isDimmed = false;
            _dimElapsed = 0f;
            _dimAlpha = 1f;
            if (_pickFlashImage != null)
            {
                _pickFlashImage.color = Color.clear;
            }
        }

        private void UpdatePickFlashVisibility()
        {
            var showFlash = _pickFlashRemaining > 0f;
            if (_pickFlashRoot != null)
            {
                _pickFlashRoot.gameObject.SetActive(showFlash);
            }

            if (_pickFlashImage != null)
            {
                _pickFlashImage.gameObject.SetActive(showFlash);
            }
        }

        private void ApplyTransformAndAlpha()
        {
            transform.localScale = Vector3.one * (_entranceScale * _focusScale * _tutorialScaleMultiplier);

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = _entranceAlpha * _dimAlpha * _tutorialAlphaMultiplier;
            }

            var liftOffset = new Vector2(0f, _entranceLiftY);
            if (_artworkImage != null && _artworkImage.rectTransform != null)
            {
                _artworkImage.rectTransform.anchoredPosition = liftOffset;
            }

            if (_backRoot != null)
            {
                _backRoot.anchoredPosition = liftOffset;
            }

            if (_pickFlashRoot != null && _pickFlashRoot.gameObject.activeSelf && _lastRenderedSize.x > 1f)
            {
                _pickFlashRoot.anchoredPosition = _lastRenderedCenter + liftOffset;
            }
        }

        private void ApplyAnimationFrame()
        {
            if (_hasAura)
            {
                var wave = Mathf.Sin(_ambientTime * 3.1f + _phaseOffset);
                var pulse = Mathf.Clamp01(
                    (0.68f + 0.22f * wave + _focusAuraBoost) * _intensityBoost);
                var edgeColor = new Color(_auraColor.r, _auraColor.g, _auraColor.b, pulse);
                var corePulse = Mathf.Clamp01(0.84f + 0.16f * wave + _focusAuraBoost * 0.5f);
                var coreEdgeColor = new Color(_coreColor.r, _coreColor.g, _coreColor.b, corePulse);
                for (var i = 0; i < _edges.Length; i++)
                {
                    if (_edges[i] != null)
                    {
                        _edges[i].color = edgeColor;
                    }

                    if (_coreEdges[i] != null && _coreEdges[i].gameObject.activeSelf)
                    {
                        _coreEdges[i].color = coreEdgeColor;
                    }
                }
            }

            if (_pickFlashImage != null && _pickFlashRemaining > 0f)
            {
                var flashT = Mathf.Clamp01(_pickFlashRemaining / PickFlashDuration);
                var tint = _hasAura
                    ? Color.Lerp(Color.white, _coreColor, 0.45f)
                    : new Color(0.86f, 0.96f, 1f, 1f);
                _pickFlashImage.color = new Color(tint.r, tint.g, tint.b, 0.58f * flashT);
            }
        }

        private void EnsureVisuals()
        {
            if (_backRoot != null && _pickFlashRoot != null)
            {
                return;
            }

            var glowSprite = GetOrCreateGlowSprite();
            var hostTransform = transform;

            _backRoot = FindOrCreateLayer(hostTransform, "RarityAuraBack");
            _pickFlashRoot = FindOrCreateMaskLayer(hostTransform, "PickFlashMask");

            string[] edgeNames = { "AuraEdgeTop", "AuraEdgeBottom", "AuraEdgeLeft", "AuraEdgeRight" };
            string[] coreEdgeNames = { "AuraCoreEdgeTop", "AuraCoreEdgeBottom", "AuraCoreEdgeLeft", "AuraCoreEdgeRight" };
            for (var i = 0; i < _edges.Length; i++)
            {
                _edges[i] = FindOrCreateGlowImage(_backRoot, edgeNames[i], glowSprite);
                _coreEdges[i] = FindOrCreateGlowImage(_backRoot, coreEdgeNames[i], glowSprite);
                _coreEdges[i].gameObject.SetActive(false);
            }

            _pickFlashImage = FindOrCreateFillImage(_pickFlashRoot, "PickFlashOverlay");

            _backRoot.gameObject.SetActive(false);
            _pickFlashRoot.gameObject.SetActive(false);
        }

        private void SyncSiblingOrder()
        {
            if (_artworkImage == null || _backRoot == null || _pickFlashRoot == null)
            {
                return;
            }

            var artworkParent = _artworkImage.rectTransform.parent;
            if (artworkParent == transform)
            {
                _backRoot.SetAsFirstSibling();
                var artworkIndex = _artworkImage.rectTransform.GetSiblingIndex();
                if (_backRoot.GetSiblingIndex() > artworkIndex)
                {
                    _backRoot.SetSiblingIndex(artworkIndex);
                }

                _pickFlashRoot.SetSiblingIndex(_artworkImage.rectTransform.GetSiblingIndex() + 1);
            }
        }

        private static Rect ResolveRenderedCardRect(Image artworkImage)
        {
            if (artworkImage == null)
            {
                return default;
            }

            if (artworkImage.sprite != null)
            {
                return HandCardStatOverlayLayout.CalculateRenderedSpriteRect(artworkImage);
            }

            return artworkImage.rectTransform != null ? artworkImage.rectTransform.rect : default;
        }

        private static RectTransform FindOrCreateLayer(Transform parent, string objectName)
        {
            var existing = parent.Find(objectName) as RectTransform;
            var rect = existing != null
                ? existing
                : new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            return rect;
        }

        private static RectTransform FindOrCreateMaskLayer(Transform parent, string objectName)
        {
            var existing = parent.Find(objectName) as RectTransform;
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(objectName, typeof(RectTransform), typeof(RectMask2D));
                go.transform.SetParent(parent, false);
            }

            if (!go.TryGetComponent<RectMask2D>(out _))
            {
                go.AddComponent<RectMask2D>();
            }

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            return rect;
        }

        private static Image FindOrCreateGlowImage(RectTransform parent, string objectName, Sprite sprite)
        {
            var existing = parent.Find(objectName);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
            }

            var image = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.clear;
            image.raycastTarget = false;
            image.preserveAspect = false;

            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            return image;
        }

        private static Image FindOrCreateFillImage(RectTransform parent, string objectName)
        {
            var existing = parent.Find(objectName);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
            }

            var image = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            image.sprite = null;
            image.color = Color.clear;
            image.raycastTarget = false;

            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            return image;
        }

        private static void PositionRect(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        internal static Sprite GetOrCreateSharedGlowSprite()
        {
            return GetOrCreateGlowSprite();
        }

        private static Sprite GetOrCreateGlowSprite()
        {
            if (s_sharedGlowSprite != null && s_sharedGlowTexture != null)
            {
                return s_sharedGlowSprite;
            }

            s_sharedGlowTexture = new Texture2D(GlowTextureSize, GlowTextureSize, TextureFormat.RGBA32, false)
            {
                name = "DraftCardRarityAuraGlow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var half = GlowTextureSize * 0.5f;
            var pixels = new Color[GlowTextureSize * GlowTextureSize];
            for (var y = 0; y < GlowTextureSize; y++)
            {
                for (var x = 0; x < GlowTextureSize; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    var alpha = Mathf.Pow(Mathf.Clamp01(1f - d), 1.85f);
                    pixels[y * GlowTextureSize + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            s_sharedGlowTexture.SetPixels(pixels);
            s_sharedGlowTexture.Apply(false, true);

            s_sharedGlowSprite = Sprite.Create(
                s_sharedGlowTexture,
                new Rect(0f, 0f, GlowTextureSize, GlowTextureSize),
                new Vector2(0.5f, 0.5f));
            s_sharedGlowSprite.name = "DraftCardRarityAuraGlowSprite";
            s_sharedGlowSprite.hideFlags = HideFlags.HideAndDontSave;
            return s_sharedGlowSprite;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearSharedResources()
        {
            ReleaseResource(ref s_sharedGlowSprite);
            ReleaseResource(ref s_sharedGlowTexture);
        }

        private static void ReleaseResource<T>(ref T resource) where T : Object
        {
            if (resource == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(resource);
            else DestroyImmediate(resource);
            resource = null;
        }
    }
}
