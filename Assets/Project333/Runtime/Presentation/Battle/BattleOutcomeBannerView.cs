using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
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
        private const string ResourceRoot = "Project333/UI/BattleOutcomes/";
        private const string SoundResourceRoot = "Project333/Audio/BattleOutcomes/";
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
        private static BattleOutcomeBannerView s_reviewingInstance;
        private static BattleOutcomeBannerView s_continueRequestedInstance;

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

        public void Initialize()
        {
            if (_root != null) return;
            _root = (RectTransform)transform;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 12000; // Below the tutorial dialogue/skip controls (32000).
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
            _isReviewingCombatLog = reviewing;
            if (reviewing)
            {
                s_reviewingInstance = this;
            }
            else if (ReferenceEquals(s_reviewingInstance, this))
            {
                s_reviewingInstance = null;
            }

            SyncReviewControlsVisual();
            if (_group != null && gameObject.activeSelf && !string.IsNullOrEmpty(_outcome))
            {
                ApplyAnimation(_elapsed);
            }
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
            canvas.sortingOrder = 12050;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            _reviewControlsRoot = host;

            // User 2026-12-04: clicking anywhere outside "전투기록 보기" immediately returns to Draft.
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

            var btnGo = new GameObject("ReviewCombatLogButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var btnRect = (RectTransform)btnGo.transform;
            btnRect.SetParent(host.transform, false);
            btnRect.anchorMin = new Vector2(.5f, 0f);
            btnRect.anchorMax = new Vector2(.5f, 0f);
            btnRect.pivot = new Vector2(.5f, 0f);
            btnRect.anchoredPosition = new Vector2(0f, 46f);
            btnRect.sizeDelta = new Vector2(216f, 52f);

            _reviewButtonBg = btnGo.GetComponent<Image>();
            OwnedCardRoundedSprites.ApplySliced(_reviewButtonBg, OwnedCardRoundedSprites.Filled(14));
            _reviewButtonBg.color = new Color(.08f, .17f, .30f, .86f);
            _reviewButtonBg.raycastTarget = true;

            var borderGo = new GameObject("BorderRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var borderRect = (RectTransform)borderGo.transform;
            borderRect.SetParent(btnRect, false);
            Stretch(borderRect);
            var borderImg = borderGo.GetComponent<Image>();
            OwnedCardRoundedSprites.ApplySliced(borderImg, OwnedCardRoundedSprites.Ring(14, 2));
            borderImg.color = new Color(.54f, .80f, 1f, .74f);
            borderImg.raycastTarget = false;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.SetParent(btnRect, false);
            Stretch(labelRect);
            _reviewButtonLabel = labelGo.GetComponent<TMP_Text>();
            var koreanFont = CombatLogTextView.ResolveRuntimeKoreanFontAsset();
            if (koreanFont != null) _reviewButtonLabel.font = koreanFont;
            else if (_font != null) _reviewButtonLabel.font = _font;
            _reviewButtonLabel.fontSize = 22f;
            _reviewButtonLabel.fontStyle = FontStyles.Bold;
            _reviewButtonLabel.alignment = TextAlignmentOptions.Midline;
            _reviewButtonLabel.color = new Color(.94f, .98f, 1f, 1f);
            _reviewButtonLabel.raycastTarget = false;

            _reviewButton = btnGo.GetComponent<Button>();
            _reviewButton.targetGraphic = _reviewButtonBg;
            _reviewButton.onClick.AddListener(ToggleCombatLogReview);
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
                    ? new Color(.14f, .38f, .52f, .94f)
                    : new Color(.08f, .17f, .30f, .86f);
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
            _isReviewingCombatLog = false;
            ClearContinueRequest();
            if (ReferenceEquals(s_reviewingInstance, this)) s_reviewingInstance = null;
            if (_reviewControlsRoot != null) _reviewControlsRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            After333Localization.LanguageChanged -= HandleLanguageChanged;
            if (ReferenceEquals(s_reviewingInstance, this)) s_reviewingInstance = null;
            ClearContinueRequest();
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

        private static void Release(Object value)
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

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }
    }
}
