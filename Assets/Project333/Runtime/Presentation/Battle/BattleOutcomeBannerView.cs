using System;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Settings;
using Project333.Runtime.Presentation.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Waits up to <see cref="WaitTime"/> seconds before returning to Draft, pauses while the player
    /// reviews the combat log, and completes immediately when the player taps to continue.
    /// </summary>
    public sealed class BattleOutcomeReturnWait : CustomYieldInstruction
    {
        private readonly float _waitTime;
        private float _elapsed;
        private float _lastRealtime;

        public BattleOutcomeReturnWait(float waitTime)
        {
            _waitTime = Mathf.Max(0f, waitTime);
            _lastRealtime = Time.realtimeSinceStartup;
        }

        public float WaitTime => _waitTime;

        public override bool keepWaiting
        {
            get
            {
                if (BattleOutcomeBannerView.HasAnyRequestedContinue)
                {
                    return false;
                }

                var now = Time.realtimeSinceStartup;
                var delta = Mathf.Max(0f, now - _lastRealtime);
                _lastRealtime = now;

                if (BattleOutcomeBannerView.IsAnyReviewingCombatLog)
                {
                    return true;
                }

                _elapsed += delta;
                return _elapsed < _waitTime;
            }
        }
    }

    /// <summary>Presentation only: never records a result or changes battle state.</summary>
    public sealed class BattleOutcomeBannerView : MonoBehaviour
    {
        public const float MinimumDisplaySeconds = 3.2f;
        public const float AutoReturnDelaySeconds = 60f;
        public const int BannerCanvasSortingOrder = 26000;
        public const int ControlsCanvasSortingOrder = 26050;
        private const string ResourceRoot = "Project333/UI/BattleOutcomes/";
        private const string SoundResourceRoot = "Project333/Audio/BattleOutcomes/";
        private const string PixelButtonResourcePath = "Project333/StartScene/PixelMenuButton";
        [SerializeField, Range(0f, 1f)] private float _victorySoundVolume = 0.65f;
        [SerializeField, Range(0f, 1f)] private float _defeatSoundVolume = 1f;
        private AudioSource _soundSource;
        private AudioSource _victorySoundSource;
        private AudioSource _defeatSoundSource;
        private AudioClip _victorySound;
        private AudioClip _defeatSound;

        private RectTransform _root;
        private RectTransform _banner;
        private CanvasGroup _group;
        private CanvasGroup _bannerGroup;
        private UnityEngine.UI.Image _shade;
        private UnityEngine.UI.Image _art;
        private TextMeshProUGUI _title;
        private BattleOutcomeAccentGraphic _accent;
        private TMP_FontAsset _font;
        private Sprite _victory;
        private Sprite _defeat;
        private string _outcome;
        private float _elapsed;
        private bool _isReviewingCombatLog;
        private bool _hasRequestedContinue;
        private GameObject _reviewControlsRoot;
        private Button _dismissScreenButton;
        private Button _reviewButton;
        private Image _reviewButtonBg;
        private TMP_Text _reviewButtonLabel;
        private TMP_Text _tapContinueHint;
        private static Sprite s_pixelButtonSprite;
        private static bool s_pixelButtonUsesSliced;
        private static BattleOutcomeBannerView s_reviewingInstance;
        private static BattleOutcomeBannerView s_continueRequestedInstance;
        private static bool s_notifiedAnyReviewing;

        public static event Action<bool> CombatLogReviewStateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_pixelButtonSprite = null;
            s_pixelButtonUsesSliced = false;
            s_reviewingInstance = null;
            s_continueRequestedInstance = null;
            s_notifiedAnyReviewing = false;
        }

        public static bool IsAnyReviewingCombatLog =>
            s_reviewingInstance != null &&
            s_reviewingInstance._isReviewingCombatLog &&
            s_reviewingInstance.isActiveAndEnabled;

        public static bool HasAnyRequestedContinue =>
            s_continueRequestedInstance != null &&
            s_continueRequestedInstance._hasRequestedContinue &&
            s_continueRequestedInstance.isActiveAndEnabled;

        public bool IsReviewingCombatLog => _isReviewingCombatLog;
        public bool HasRequestedContinue => _hasRequestedContinue;
        public Button ReviewCombatLogButton => _reviewButton;
        public Button DismissScreenButton => _dismissScreenButton;
        public TMP_Text TapToContinueHintText => _tapContinueHint;

        public void Initialize()
        {
            if (_root != null) return;
            _root = (RectTransform)transform;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            // Above ResourceBarTextView (25000) so resource HUD dims with the battleground,
            // while remaining below settings (30000), card preview (31000) and tutorial (32000).
            canvas.sortingOrder = BannerCanvasSortingOrder;
            var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.interactable = false;
            _group.blocksRaycasts = false;

            _shade = CreateImage("BattleDim", _root);
            Stretch(_shade.rectTransform);
            _shade.color = new Color(.015f, .02f, .035f, 0f);
            var accentObject = new GameObject("ResultLightAndMotes", typeof(RectTransform), typeof(CanvasRenderer));
            accentObject.transform.SetParent(_root, false);
            _accent = accentObject.AddComponent<BattleOutcomeAccentGraphic>();
            Stretch(_accent.rectTransform);
            _accent.raycastTarget = false;

            _banner = NewRect("AnimatedBanner", _root);
            _bannerGroup = _banner.gameObject.AddComponent<CanvasGroup>();
            _art = CreateImage("CrownBanner", _banner);
            Stretch(_art.rectTransform);
            _art.preserveAspect = true;
            _victory = Resources.Load<Sprite>(ResourceRoot + "Victory");
            _defeat = Resources.Load<Sprite>(ResourceRoot + "Defeat");
            _victorySound = Resources.Load<AudioClip>(SoundResourceRoot + "Victory");
            _defeatSound = Resources.Load<AudioClip>(SoundResourceRoot + "Defeat");

            var titleRect = NewRect("OutcomeTitle", _banner);
            titleRect.anchorMin = new Vector2(.15f, .25f);
            titleRect.anchorMax = new Vector2(.85f, .75f);
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;
            _title = titleRect.gameObject.AddComponent<TextMeshProUGUI>();
            // The scene's old LiberationSans font has no Korean glyphs.
            _font = TMP_FontAsset.CreateFontAsset(NoticeTheme.Font);
            _font.name = "BattleOutcomeKoreanRuntime";
            _font.TryAddCharacters(After333Localization.T("battle.draw"));
            _title.font = _font;
            _title.alignment = TextAlignmentOptions.Center;
            _title.fontStyle = FontStyles.Bold;
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.overflowMode = TextOverflowModes.Overflow;
            _title.characterSpacing = 12f;
            _title.raycastTarget = false;
            _title.richText = false;
            Resize();
            Hide();
        }

        public void Show(string outcome)
        {
            Initialize();
            if (outcome != "Victory" && outcome != "Defeat" && outcome != "Draw")
            {
                Hide();
                return;
            }
            if (_outcome == outcome && gameObject.activeSelf) return;
            // Dismiss any open card detail preview (sortingOrder 31000 / 5000) when the battle ends so it never obscures the outcome banner.
            Project333.Runtime.Presentation.Draft.DeckCardPreviewOverlay.HideAll();
            TileTextView.HideAnyActiveCardPreview();
            Project333.Runtime.Presentation.Hand.OpponentHandPresenter.HideAnyCountInfo();
            _outcome = outcome;
            _elapsed = 0f;
            ClearContinueRequest();
            SetReviewingCombatLog(false);
            gameObject.SetActive(true);
            var victory = outcome == "Victory";
            _art.sprite = victory ? _victory : _defeat;
            _art.enabled = outcome != "Draw";
            // Victory/defeat lettering is part of the user-approved artwork.
            // Do not overlay a different runtime font or duplicate its title.
            _title.text = outcome == "Draw" ? After333Localization.T("battle.draw") : string.Empty;
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            After333Localization.LanguageChanged += HandleLanguageChanged;
            _title.color = new Color(.98f, .89f, .65f);
            Resize();
            EnsureReviewControls();
            SyncReviewControlsVisual();
            ApplyAnimation(0f);
            PlayOutcomeSound(outcome);
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            if (_title != null && _outcome == "Draw") _title.text = After333Localization.T("battle.draw");
            SyncReviewControlsVisual();
        }

        public void ToggleCombatLogReview()
        {
            if (_isReviewingCombatLog)
            {
                // Tapping "계속하기" while reviewing immediately proceeds to the Draft scene.
                SetReviewingCombatLog(false);
                RequestContinue();
                return;
            }

            SetReviewingCombatLog(true);
        }

        public void RequestContinue()
        {
            if (_isReviewingCombatLog) return;
            _hasRequestedContinue = true;
            s_continueRequestedInstance = this;
        }

        private void ClearContinueRequest()
        {
            _hasRequestedContinue = false;
            if (ReferenceEquals(s_continueRequestedInstance, this))
            {
                s_continueRequestedInstance = null;
            }
        }

        public void SetReviewingCombatLog(bool reviewing)
        {
            var effectiveReviewing = reviewing && isActiveAndEnabled;
            if (effectiveReviewing)
            {
                if (s_reviewingInstance != null && !ReferenceEquals(s_reviewingInstance, this))
                {
                    s_reviewingInstance._isReviewingCombatLog = false;
                }

                _isReviewingCombatLog = true;
                s_reviewingInstance = this;
            }
            else
            {
                _isReviewingCombatLog = false;
                if (ReferenceEquals(s_reviewingInstance, this))
                {
                    s_reviewingInstance = null;
                }
            }

            SyncAndNotifyReviewState();
            SyncReviewControlsVisual();
            if (_group != null && gameObject.activeSelf && !string.IsNullOrEmpty(_outcome))
            {
                ApplyAnimation(_elapsed);
            }
        }

        private void ReleaseReviewOwnership()
        {
            _isReviewingCombatLog = false;
            if (ReferenceEquals(s_reviewingInstance, this))
            {
                s_reviewingInstance = null;
            }

            SyncAndNotifyReviewState();
        }

        private static void SyncAndNotifyReviewState()
        {
            if (s_reviewingInstance != null &&
                (!s_reviewingInstance._isReviewingCombatLog || !s_reviewingInstance.isActiveAndEnabled))
            {
                s_reviewingInstance._isReviewingCombatLog = false;
                s_reviewingInstance = null;
            }

            var isAnyReviewing = s_reviewingInstance != null;
            if (s_notifiedAnyReviewing == isAnyReviewing)
            {
                return;
            }

            s_notifiedAnyReviewing = isAnyReviewing;
            CombatLogReviewStateChanged?.Invoke(isAnyReviewing);
        }

        private void EnsureReviewControls()
        {
            if (_reviewControlsRoot != null) return;
            var host = new GameObject(
                "BattleOutcomeReviewControls",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            if (transform.parent != null) host.transform.SetParent(transform.parent, false);
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = ControlsCanvasSortingOrder;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            _reviewControlsRoot = host;

            // User 2026-12-04: clicking anywhere outside the log-review button immediately returns to Draft.
            var dismissGo = new GameObject("DismissScreenButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var dismissRect = (RectTransform)dismissGo.transform;
            dismissRect.SetParent(host.transform, false);
            Stretch(dismissRect);
            var dismissImg = dismissGo.GetComponent<Image>();
            dismissImg.color = new Color(0f, 0f, 0f, 0f);
            dismissImg.raycastTarget = true;
            _dismissScreenButton = dismissGo.GetComponent<Button>();
            _dismissScreenButton.transition = Selectable.Transition.None;
            _dismissScreenButton.targetGraphic = dismissImg;
            _dismissScreenButton.onClick.AddListener(RequestContinue);

            var pixelFont = ResolvePixelTmpFont();

            var btnGo = new GameObject("ReviewCombatLogButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var btnRect = (RectTransform)btnGo.transform;
            btnRect.SetParent(host.transform, false);
            btnRect.anchorMin = new Vector2(0f, 0f);
            btnRect.anchorMax = new Vector2(0f, 0f);
            btnRect.pivot = new Vector2(0f, 0f);
            btnRect.anchoredPosition = new Vector2(178f, 28f);
            btnRect.sizeDelta = new Vector2(244f, 66f);

            _reviewButtonBg = btnGo.GetComponent<Image>();
            _reviewButtonBg.sprite = ResolvePixelButtonSprite();
            _reviewButtonBg.type = s_pixelButtonUsesSliced ? Image.Type.Sliced : Image.Type.Simple;
            if (s_pixelButtonUsesSliced) _reviewButtonBg.pixelsPerUnitMultiplier = 0.5f;
            _reviewButtonBg.preserveAspect = false;
            _reviewButtonBg.color = Color.white;
            _reviewButtonBg.raycastTarget = true;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.SetParent(btnRect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(18f, 6f);
            labelRect.offsetMax = new Vector2(-18f, -6f);
            labelRect.localScale = Vector3.one;
            _reviewButtonLabel = labelGo.GetComponent<TMP_Text>();
            if (pixelFont != null) _reviewButtonLabel.font = pixelFont;
            _reviewButtonLabel.fontSize = 23f;
            _reviewButtonLabel.fontStyle = FontStyles.Normal;
            _reviewButtonLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _reviewButtonLabel.alignment = TextAlignmentOptions.Midline;
            _reviewButtonLabel.color = new Color(1f, 0.955f, 0.83f, 1f);
            _reviewButtonLabel.raycastTarget = false;

            _reviewButton = btnGo.GetComponent<Button>();
            _reviewButton.targetGraphic = _reviewButtonBg;
            var colors = _reviewButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.99f, 0.88f, 1f);
            colors.pressedColor = new Color(0.76f, 0.80f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.58f, 0.60f, 0.85f);
            _reviewButton.colors = colors;
            _reviewButton.onClick.AddListener(ToggleCombatLogReview);

            var hintGo = new GameObject("TapToContinueHint", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var hintRect = (RectTransform)hintGo.transform;
            hintRect.SetParent(host.transform, false);
            hintRect.anchorMin = new Vector2(1f, 0f);
            hintRect.anchorMax = new Vector2(1f, 0f);
            hintRect.pivot = new Vector2(1f, 0f);
            hintRect.anchoredPosition = new Vector2(-34f, 24f);
            hintRect.sizeDelta = new Vector2(460f, 34f);
            hintRect.localScale = Vector3.one;
            _tapContinueHint = hintGo.GetComponent<TMP_Text>();
            if (pixelFont != null) _tapContinueHint.font = pixelFont;
            _tapContinueHint.fontSize = 18f;
            _tapContinueHint.fontStyle = FontStyles.Normal;
            _tapContinueHint.alignment = TextAlignmentOptions.BottomRight;
            _tapContinueHint.textWrappingMode = TextWrappingModes.NoWrap;
            _tapContinueHint.overflowMode = TextOverflowModes.Overflow;
            _tapContinueHint.color = new Color(0.92f, 0.90f, 0.82f, 1f);
            _tapContinueHint.raycastTarget = false;
            _tapContinueHint.richText = false;
        }

        private void SyncReviewControlsVisual()
        {
            if (_reviewControlsRoot == null) return;
            var show = gameObject.activeSelf && !string.IsNullOrEmpty(_outcome) && !TutorialRuntimeIsolation.IsActive;
            _reviewControlsRoot.SetActive(show);
            if (!show) return;

            if (_dismissScreenButton != null)
            {
                _dismissScreenButton.gameObject.SetActive(!_isReviewingCombatLog);
            }

            if (_reviewButtonLabel != null)
            {
                _reviewButtonLabel.text = After333Localization.T(_isReviewingCombatLog ? "battle.continue" : "battle.view_log");
            }

            if (_reviewButtonBg != null)
            {
                _reviewButtonBg.color = _isReviewingCombatLog
                    ? new Color(0.78f, 0.97f, 1f, 1f)
                    : Color.white;
            }

            if (_tapContinueHint != null)
            {
                _tapContinueHint.gameObject.SetActive(!_isReviewingCombatLog);
                _tapContinueHint.text = After333Localization.T("battle.outcome_tap_to_continue");
            }
        }

        private void PlayOutcomeSound(string outcome)
        {
            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled) return;
            if (_soundSource != null) _soundSource.Stop();
            var clip = outcome == "Victory" ? _victorySound : outcome == "Defeat" ? _defeatSound : null;
            var victory = outcome == "Victory";
            var volume = victory ? _victorySoundVolume : _defeatSoundVolume;
            if (clip == null || volume <= 0f) return;
            var source = victory ? _victorySoundSource : _defeatSoundSource;
            if (source == null)
            {
                // Each cue keeps its own original gain for the shared effects-volume binding.
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.volume = volume;
                if (victory) _victorySoundSource = source;
                else _defeatSoundSource = source;
            }
            _soundSource = source;
            After333SoundEffects.RegisterSource(_soundSource);
            _soundSource.clip = clip;
            _soundSource.Play();
        }

        public void Hide()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            _outcome = null;
            _elapsed = 0f;
            ClearContinueRequest();
            SetReviewingCombatLog(false);
            if (_reviewControlsRoot != null) _reviewControlsRoot.SetActive(false);
            if (_group != null) _group.alpha = 0f;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            ApplyAnimation(_elapsed);
        }

        private void ApplyAnimation(float elapsed)
        {
            if (_isReviewingCombatLog)
            {
                _group.alpha = 0f;
                return;
            }

            var victory = _outcome == "Victory";
            var arrival = Mathf.Clamp01(elapsed / (victory ? .65f : .42f));
            var settled = Mathf.SmoothStep(0f, 1f, arrival);
            var scale = victory
                ? Mathf.LerpUnclamped(.58f, 1f, EaseOutBack(arrival))
                : Mathf.Lerp(1.12f, 1f, settled);
            var shake = !victory && elapsed >= .32f && elapsed < .76f
                ? Mathf.Sin((elapsed - .32f) * 65f) * (1f - Mathf.Clamp01((elapsed - .32f) / .44f))
                : 0f;
            _banner.localScale = Vector3.one * scale;
            _banner.anchoredPosition = new Vector2(shake * 9f,
                (victory ? -65f : 150f) * (1f - settled));
            _banner.localRotation = Quaternion.Euler(0f, 0f, shake * .65f);
            _group.alpha = 1f;
            _bannerGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .18f));
            _shade.color = new Color(.015f, .02f, .035f,
                .66f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .4f)));
            _title.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .16f) / .27f));
            _accent.Animate(victory, elapsed);
            if (_tapContinueHint != null)
            {
                var hintFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .30f) / .35f));
                var pulse = .74f + .16f * Mathf.Sin(Mathf.Max(0f, elapsed - .30f) * 2.4f);
                _tapContinueHint.alpha = hintFade * pulse;
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_banner != null) Resize();
        }

        private void Resize()
        {
            if (_banner == null) return;
            var aspect = _art.sprite == null || !_art.enabled
                ? 3f : _art.sprite.rect.width / _art.sprite.rect.height;
            var width = Mathf.Min(_root.rect.width * .82f, _root.rect.height * .78f * aspect);
            if (width <= 0f) width = 1500f;
            _banner.sizeDelta = new Vector2(width, width / aspect);
            if (_title != null) _title.fontSize = width * .088f;
        }

        private void OnDisable()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            if (_soundSource != null) _soundSource.Stop();
            _outcome = null;
            _elapsed = 0f;
            ClearContinueRequest();
            ReleaseReviewOwnership();
            if (_reviewControlsRoot != null) _reviewControlsRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            ClearContinueRequest();
            ReleaseReviewOwnership();
            if (_reviewControlsRoot != null)
            {
                Release(_reviewControlsRoot);
                _reviewControlsRoot = null;
            }
            if (_font == null) return;
            foreach (var texture in _font.atlasTextures) Release(texture);
            Release(_font.material);
            Release(_font);
        }

        private static void Release(UnityEngine.Object value)
        {
            if (value == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private static float EaseOutBack(float value)
        {
            var t = value - 1f;
            return 1f + 2.70158f * t * t * t + 1.70158f * t * t;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            return rect;
        }

        private static UnityEngine.UI.Image CreateImage(string name, Transform parent)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            return image;
        }

        private TMP_FontAsset ResolvePixelTmpFont()
        {
            var pixelFont = CardFaceTmpResources.CardFontAsset;
            if (pixelFont != null) return pixelFont;
            var koreanFont = CombatLogTextView.ResolveRuntimeKoreanFontAsset();
            return koreanFont != null ? koreanFont : _font;
        }

        private static Sprite ResolvePixelButtonSprite()
        {
            if (s_pixelButtonSprite != null) return s_pixelButtonSprite;
            var authored = Resources.Load<Sprite>(PixelButtonResourcePath);
            if (authored != null && authored.texture != null)
            {
                var tex = authored.texture;
                if (tex.width >= 1857 && tex.height >= 688)
                {
                    // Tightly frame the opaque pixel-art border so hitbox and visual align 1:1.
                    s_pixelButtonSprite = Sprite.Create(
                        tex,
                        new Rect(24f, 191f, 1833f, 497f),
                        new Vector2(0.5f, 0.5f),
                        100f,
                        0,
                        SpriteMeshType.FullRect);
                    s_pixelButtonSprite.name = "BattleOutcomePixelButton";
                    s_pixelButtonSprite.hideFlags = HideFlags.HideAndDontSave;
                    s_pixelButtonUsesSliced = false;
                    return s_pixelButtonSprite;
                }

                s_pixelButtonUsesSliced = false;
                return authored;
            }

            s_pixelButtonUsesSliced = true;
            s_pixelButtonSprite = BuildFallbackPixelButtonSprite();
            return s_pixelButtonSprite;
        }

        private static Sprite BuildFallbackPixelButtonSprite()
        {
            const int size = 17;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "BattleOutcomePixelButtonFallback_Tex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var clear = new Color32(0, 0, 0, 0);
            var outline = new Color32(16, 10, 4, 255);
            var rimHighlight = new Color32(252, 224, 126, 255);
            var rimMain = new Color32(216, 168, 54, 255);
            var rimShadow = new Color32(132, 88, 22, 255);
            var innerTrench = new Color32(9, 40, 52, 246);
            var rivet = new Color32(255, 232, 148, 255);
            var fillTop = new Color32(13, 66, 82, 242);
            var fillBottom = new Color32(7, 41, 54, 246);

            for (var y = 0; y < size; y++)
            {
                var fillRow = Color32.Lerp(fillBottom, fillTop, (float)y / (size - 1));
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Min(x, size - 1 - x);
                    var dy = Mathf.Min(y, size - 1 - y);
                    var corner = dx + dy;

                    Color32 px;
                    if (corner < 2) px = clear;
                    else if (corner == 2 || dx == 0 || dy == 0) px = outline;
                    else if (corner == 3 || dx == 1 || dy == 1)
                        px = y == size - 2 ? rimHighlight : (y == 1 ? rimShadow : rimMain);
                    else if (corner == 4 || dx == 2 || dy == 2) px = innerTrench;
                    else if (dx == 3 && dy == 3) px = rivet;
                    else px = fillRow;
                    texture.SetPixel(x, y, px);
                }
            }

            texture.Apply(false, true);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(5f, 5f, 5f, 5f));
            sprite.name = "BattleOutcomePixelButtonFallback";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }
    }
}
