using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Renders the diegetic Battle Scene turn timer directly on BattleSceneBackgroundCanvas:
    /// 1) Soft volumetric light seeping from the outermost carved stone border (BattleTurnTimerBorder.shader),
    ///    receding counter-clockwise from 20s to 0s (warm amber-orange 20..>5s, balanced crimson <=5s).
    /// 2) Clean ENDESGA 64 pixel-art falling-sand hourglass + pixel countdown digits anchored at top-center
    ///    of the carved border (zero shake, zero outer halo, zero overlap with combat log / opponent hand / tiles).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleTurnTimerArenaView : MonoBehaviour
    {
        public const string BorderShaderResourcePath = "Project333/BattleScene/BattleTurnTimerBorder";
        public const string BorderMaskResourcePath = "Project333/BattleScene/TurnTimerBorderMask";
        public const string HourglassSheetResourcePath = "Project333/BattleScene/TurnTimerHourglassSheet";
        public const string PixelFontResourcePath = "Project333/Fonts/ThaleahFat_TTF SDF";
        public const string HourglassRootObjectName = "BattleTurnTimerHourglassRoot";

        public const int HourglassFillSteps = 13; // 0 (full top) .. 12 (empty top)
        public const int HourglassGrainPhases = 2;
        public const int HourglassFrameCount = HourglassFillSteps * HourglassGrainPhases; // 26
        public const float DefaultRedZoneThresholdSeconds = 5f;

        // Exact top-center stone border anchor matching v9 approved preview (bottom-left UV, 48x3 = 144px integer scale).
        private static readonly Vector2 HourglassAnchorUv = new Vector2(0.50234f, 0.736f);
        private const float ReferenceCanvasHeight = 1080f;
        private const float HourglassReferenceSize = 144f;
        private const float NumberReferenceOffsetY = -80f;
        private const float NumberReferenceFontSize = 52f;

        private static readonly Color OrangeDigitColor = new Color(1f, 0.922f, 0.341f, 1f); // #FFEB57
        private static readonly Color RedDigitColor = new Color(0.961f, 0.333f, 0.365f, 1f); // #F5555D
        private static readonly Color DigitOutlineColor = new Color(0.05f, 0.04f, 0.07f, 1f);

        private static readonly int TimerMaskTexId = Shader.PropertyToID("_TimerMaskTex");
        private static readonly int TimerActiveId = Shader.PropertyToID("_TimerActive");
        private static readonly int BurnProgressId = Shader.PropertyToID("_BurnProgress");
        private static readonly int RedBlendId = Shader.PropertyToID("_RedBlend");
        private static readonly int PulseBoostId = Shader.PropertyToID("_PulseBoost");
        private static readonly int WavePhaseId = Shader.PropertyToID("_WavePhase");

        private static Shader s_cachedShader;
        private static Texture2D s_cachedMaskTexture;
        private static Sprite[] s_cachedHourglassFrames;
        private static TMP_FontAsset s_cachedPixelFont;

        private Image _backgroundImage;
        private Material _originalBackgroundMaterial;
        private Material _borderMaterial;
        private bool _usingBorderMaterial;

        private RectTransform _hourglassRoot;
        private Image _hourglassImage;
        private TMP_Text _countdownTmpText;
        private Text _countdownFallbackText;

        private bool _isVisible;
        private float _burnProgress;
        private bool _isRedZone;
        private int _displayedSeconds = -1;
        private int _lastSpriteIndex = -1;
        private bool _lastDigitRedState;
        private bool _digitColorInitialized;
        private float _lastScaledCanvasHeight = -1f;

        public bool IsVisible => _isVisible;
        public float BurnProgress => _burnProgress;
        public bool IsRedZone => _isRedZone;
        public int DisplayedSeconds => _displayedSeconds;
        public RectTransform HourglassRoot => _hourglassRoot;
        public Image HourglassImage => _hourglassImage;
        public Material BorderMaterial => _borderMaterial;
        public Sprite CurrentHourglassSprite => _hourglassImage != null ? _hourglassImage.sprite : null;
        public string DisplayedSecondsText =>
            _countdownTmpText != null
                ? _countdownTmpText.text
                : (_countdownFallbackText != null ? _countdownFallbackText.text : string.Empty);

        public static Sprite[] LoadHourglassFrames()
        {
            if (s_cachedHourglassFrames != null && s_cachedHourglassFrames.Length == HourglassFrameCount)
            {
                return s_cachedHourglassFrames;
            }

            var loaded = Resources.LoadAll<Sprite>(HourglassSheetResourcePath);
            if (loaded == null || loaded.Length == 0)
            {
                return Array.Empty<Sprite>();
            }

            Array.Sort(loaded, CompareHourglassSprites);
            s_cachedHourglassFrames = loaded;
            return s_cachedHourglassFrames;
        }

        public static Texture2D LoadBorderMaskTexture()
        {
            if (s_cachedMaskTexture == null)
            {
                s_cachedMaskTexture = Resources.Load<Texture2D>(BorderMaskResourcePath);
            }

            return s_cachedMaskTexture;
        }

        public static Shader LoadBorderShader()
        {
            if (s_cachedShader == null)
            {
                s_cachedShader = Resources.Load<Shader>(BorderShaderResourcePath);
                if (s_cachedShader == null)
                {
                    s_cachedShader = Shader.Find("Project333/UI/BattleTurnTimerBorder");
                }
            }

            return s_cachedShader;
        }

        public static int CalculateHourglassFrameIndex(float normalizedRemaining, float unscaledTime)
        {
            var clamped = Mathf.Clamp01(normalizedRemaining);
            var fillStep = Mathf.Clamp(Mathf.RoundToInt((1f - clamped) * (HourglassFillSteps - 1)), 0, HourglassFillSteps - 1);
            var grainPhase = fillStep >= HourglassFillSteps - 1
                ? 0
                : (Mathf.FloorToInt(Mathf.Max(0f, unscaledTime) * 8f) & 1);
            return fillStep * HourglassGrainPhases + grainPhase;
        }

        public void BindBackground(Image backgroundImage)
        {
            if (_backgroundImage == backgroundImage && _hourglassRoot != null)
            {
                return;
            }

            RestoreBackgroundMaterial();
            _backgroundImage = backgroundImage;
            if (_backgroundImage == null)
            {
                return;
            }

            _originalBackgroundMaterial = _backgroundImage.material;
            EnsureHourglassHierarchy();
        }

        public void Present(
            float remainingSeconds,
            float revealThresholdSeconds,
            float dangerThresholdSeconds,
            float redThresholdSeconds,
            float unscaledTime)
        {
            if (_backgroundImage == null)
            {
                return;
            }

            var safeReveal = Mathf.Max(1f, revealThresholdSeconds);
            var safeRemaining = Mathf.Max(0f, remainingSeconds);
            var shouldShow = safeRemaining <= safeReveal;
            if (!shouldShow)
            {
                Hide();
                return;
            }

            EnsureHourglassHierarchy();
            EnsureBorderMaterial();

            var normalizedRemaining = Mathf.Clamp01(safeRemaining / safeReveal);
            var burnProgress = 1f - normalizedRemaining;
            var isRedZone = safeRemaining <= Mathf.Max(0f, redThresholdSeconds);
            var isTickZone = safeRemaining <= Mathf.Max(0f, dangerThresholdSeconds);
            var wholeSeconds = Mathf.Max(0, Mathf.CeilToInt(safeRemaining));

            _isVisible = true;
            _burnProgress = burnProgress;
            _isRedZone = isRedZone;

            // 1. Update border glow shader directly on BattleBackground image (zero alignment drift at any aspect ratio).
            if (_borderMaterial != null)
            {
                if (!_usingBorderMaterial)
                {
                    _backgroundImage.material = _borderMaterial;
                    _usingBorderMaterial = true;
                }

                float pulseBoost;
                if (isRedZone)
                {
                    var redBreath = 0.5f + 0.5f * Mathf.Sin(unscaledTime * 8.5f);
                    pulseBoost = 1f + 0.25f * redBreath;
                }
                else if (isTickZone)
                {
                    var tickPhase = safeRemaining - Mathf.Floor(safeRemaining);
                    pulseBoost = 1f + 0.28f * Mathf.Pow(Mathf.Clamp01(tickPhase), 2.4f);
                }
                else
                {
                    pulseBoost = 1f;
                }

                _borderMaterial.SetFloat(TimerActiveId, 1f);
                _borderMaterial.SetFloat(BurnProgressId, burnProgress);
                _borderMaterial.SetFloat(RedBlendId, isRedZone ? 1f : 0f);
                _borderMaterial.SetFloat(PulseBoostId, pulseBoost);
                _borderMaterial.SetFloat(WavePhaseId, unscaledTime * 3.6f);
            }

            // 2. Update clean falling-sand pixel hourglass + pixel countdown digits.
            if (_hourglassRoot != null)
            {
                if (!_hourglassRoot.gameObject.activeSelf)
                {
                    _hourglassRoot.gameObject.SetActive(true);
                }

                SyncHourglassLayout();
            }

            var frames = LoadHourglassFrames();
            if (_hourglassImage != null && frames.Length > 0)
            {
                var frameIndex = Mathf.Clamp(CalculateHourglassFrameIndex(normalizedRemaining, unscaledTime), 0, frames.Length - 1);
                if (frameIndex != _lastSpriteIndex || _hourglassImage.sprite != frames[frameIndex])
                {
                    _hourglassImage.sprite = frames[frameIndex];
                    _lastSpriteIndex = frameIndex;
                }
            }

            if (wholeSeconds != _displayedSeconds)
            {
                _displayedSeconds = wholeSeconds;
                var textValue = wholeSeconds.ToString();
                if (_countdownTmpText != null)
                {
                    _countdownTmpText.text = textValue;
                }
                else if (_countdownFallbackText != null)
                {
                    _countdownFallbackText.text = textValue;
                }
            }

            if (!_digitColorInitialized || _lastDigitRedState != isRedZone)
            {
                _digitColorInitialized = true;
                _lastDigitRedState = isRedZone;
                var digitColor = isRedZone ? RedDigitColor : OrangeDigitColor;
                if (_countdownTmpText != null)
                {
                    _countdownTmpText.color = digitColor;
                }
                else if (_countdownFallbackText != null)
                {
                    _countdownFallbackText.color = digitColor;
                }
            }
        }

        public void Hide()
        {
            _isVisible = false;
            _burnProgress = 0f;
            _isRedZone = false;
            _displayedSeconds = -1;
            _lastSpriteIndex = -1;
            _digitColorInitialized = false;

            if (_borderMaterial != null)
            {
                _borderMaterial.SetFloat(TimerActiveId, 0f);
            }

            RestoreBackgroundMaterial();

            if (_hourglassRoot != null && _hourglassRoot.gameObject.activeSelf)
            {
                _hourglassRoot.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            Hide();
        }

        private void OnDestroy()
        {
            Hide();
            if (_borderMaterial != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(_borderMaterial);
                }
                else
                {
                    DestroyImmediate(_borderMaterial);
                }

                _borderMaterial = null;
            }
        }

        private void EnsureBorderMaterial()
        {
            if (_borderMaterial != null)
            {
                return;
            }

            var shader = LoadBorderShader();
            var mask = LoadBorderMaskTexture();
            if (shader == null || !shader.isSupported || mask == null)
            {
                return;
            }

            _borderMaterial = new Material(shader)
            {
                name = "BattleTurnTimerBorderRuntimeMaterial",
                hideFlags = HideFlags.HideAndDontSave,
            };
            _borderMaterial.SetTexture(TimerMaskTexId, mask);
            _borderMaterial.SetFloat(TimerActiveId, 0f);
        }

        private void RestoreBackgroundMaterial()
        {
            if (_usingBorderMaterial && _backgroundImage != null)
            {
                _backgroundImage.material = _originalBackgroundMaterial;
            }

            _usingBorderMaterial = false;
        }

        private void EnsureHourglassHierarchy()
        {
            if (_backgroundImage == null)
            {
                return;
            }

            var parentRect = _backgroundImage.rectTransform;
            if (_hourglassRoot == null)
            {
                var existing = parentRect.Find(HourglassRootObjectName) as RectTransform;
                if (existing != null)
                {
                    _hourglassRoot = existing;
                }
                else
                {
                    var rootGo = new GameObject(HourglassRootObjectName, typeof(RectTransform));
                    _hourglassRoot = rootGo.GetComponent<RectTransform>();
                    _hourglassRoot.SetParent(parentRect, false);
                }

                _hourglassRoot.anchorMin = HourglassAnchorUv;
                _hourglassRoot.anchorMax = HourglassAnchorUv;
                _hourglassRoot.pivot = new Vector2(0.5f, 0.5f);
                _hourglassRoot.anchoredPosition = Vector2.zero;
                _hourglassRoot.localRotation = Quaternion.identity;
                _hourglassRoot.localScale = Vector3.one;
                _hourglassRoot.gameObject.SetActive(false);
            }

            if (_hourglassImage == null)
            {
                var hgTransform = _hourglassRoot.Find("HourglassImage");
                GameObject hgGo;
                if (hgTransform != null)
                {
                    hgGo = hgTransform.gameObject;
                }
                else
                {
                    hgGo = new GameObject("HourglassImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    hgGo.transform.SetParent(_hourglassRoot, false);
                }

                var hgRect = hgGo.GetComponent<RectTransform>();
                hgRect.anchorMin = new Vector2(0.5f, 0.5f);
                hgRect.anchorMax = new Vector2(0.5f, 0.5f);
                hgRect.pivot = new Vector2(0.5f, 0.5f);
                hgRect.anchoredPosition = Vector2.zero;
                hgRect.sizeDelta = new Vector2(HourglassReferenceSize, HourglassReferenceSize);

                _hourglassImage = hgGo.GetComponent<Image>();
                _hourglassImage.color = Color.white;
                _hourglassImage.preserveAspect = true;
                _hourglassImage.raycastTarget = false;
            }

            if (_countdownTmpText == null && _countdownFallbackText == null)
            {
                if (s_cachedPixelFont == null)
                {
                    s_cachedPixelFont = Resources.Load<TMP_FontAsset>(PixelFontResourcePath);
                }

                var existingNum = _hourglassRoot.Find("CountdownText");
                if (existingNum != null)
                {
                    _countdownTmpText = existingNum.GetComponent<TMP_Text>();
                    _countdownFallbackText = existingNum.GetComponent<Text>();
                }

                if (_countdownTmpText == null && _countdownFallbackText == null)
                {
                    if (s_cachedPixelFont != null)
                    {
                        var numGo = new GameObject("CountdownText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                        numGo.transform.SetParent(_hourglassRoot, false);
                        var numRect = numGo.GetComponent<RectTransform>();
                        numRect.anchorMin = new Vector2(0.5f, 0.5f);
                        numRect.anchorMax = new Vector2(0.5f, 0.5f);
                        numRect.pivot = new Vector2(0.5f, 0.5f);
                        numRect.anchoredPosition = new Vector2(0f, NumberReferenceOffsetY);
                        numRect.sizeDelta = new Vector2(180f, 76f);

                        var tmp = numGo.GetComponent<TextMeshProUGUI>();
                        tmp.font = s_cachedPixelFont;
                        tmp.fontSize = NumberReferenceFontSize;
                        tmp.alignment = TextAlignmentOptions.Center;
                        tmp.textWrappingMode = TextWrappingModes.NoWrap;
                        tmp.overflowMode = TextOverflowModes.Overflow;
                        tmp.color = OrangeDigitColor;
                        tmp.outlineWidth = 0.28f;
                        tmp.outlineColor = DigitOutlineColor;
                        tmp.raycastTarget = false;
                        _countdownTmpText = tmp;
                    }
                    else
                    {
                        var numGo = new GameObject("CountdownText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
                        numGo.transform.SetParent(_hourglassRoot, false);
                        var numRect = numGo.GetComponent<RectTransform>();
                        numRect.anchorMin = new Vector2(0.5f, 0.5f);
                        numRect.anchorMax = new Vector2(0.5f, 0.5f);
                        numRect.pivot = new Vector2(0.5f, 0.5f);
                        numRect.anchoredPosition = new Vector2(0f, NumberReferenceOffsetY);
                        numRect.sizeDelta = new Vector2(120f, 44f);

                        var txt = numGo.GetComponent<Text>();
                        if (NoticeTheme.Font != null)
                        {
                            txt.font = NoticeTheme.Font;
                        }
                        txt.fontSize = Mathf.RoundToInt(NumberReferenceFontSize);
                        txt.fontStyle = FontStyle.Bold;
                        txt.alignment = TextAnchor.MiddleCenter;
                        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                        txt.verticalOverflow = VerticalWrapMode.Overflow;
                        txt.color = OrangeDigitColor;
                        txt.raycastTarget = false;

                        var outline = numGo.GetComponent<Outline>();
                        outline.effectColor = DigitOutlineColor;
                        outline.effectDistance = new Vector2(2f, -2f);
                        _countdownFallbackText = txt;
                    }
                }
            }

            SyncHourglassLayout();
        }

        private void SyncHourglassLayout()
        {
            if (_backgroundImage == null || _hourglassRoot == null)
            {
                return;
            }

            var bgHeight = _backgroundImage.rectTransform.rect.height;
            if (bgHeight <= 1f)
            {
                bgHeight = ReferenceCanvasHeight;
            }

            if (Mathf.Abs(bgHeight - _lastScaledCanvasHeight) < 0.5f)
            {
                return;
            }

            _lastScaledCanvasHeight = bgHeight;
            var uniformScale = bgHeight / ReferenceCanvasHeight;
            _hourglassRoot.localScale = new Vector3(uniformScale, uniformScale, 1f);
        }

        private static int CompareHourglassSprites(Sprite a, Sprite b)
        {
            return ExtractTrailingNumber(a != null ? a.name : string.Empty)
                .CompareTo(ExtractTrailingNumber(b != null ? b.name : string.Empty));
        }

        private static int ExtractTrailingNumber(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName))
            {
                return 0;
            }

            var underscore = spriteName.LastIndexOf('_');
            if (underscore >= 0 && int.TryParse(spriteName.Substring(underscore + 1), out var parsed))
            {
                return parsed;
            }

            return 0;
        }
    }
}
