using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>
    /// Stage 2 (B-option Ancient Ruins Magic Card Exhibition Hall) animated background controller.
    /// Keeps AncientGallery_B.png and every atmospheric overlay locked inside one AspectRatioFitter
    /// (EnvelopeParent) stage so 4:3, 16:9, and 20:9 move in lockstep without double-crystal overlap.
    /// 0-GC Update, raycastTarget=false, pauses cleanly when disabled or destroyed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnedCardsGalleryAtmosphere : MonoBehaviour
    {
        public const string BackgroundResourcePath = "Project333/UI/OwnedCards/AncientGallery_B";
        public const string PortalPatchResourcePath = "Project333/UI/OwnedCards/AncientGallery_PortalPatch";
        public const string CrystalResourcePath = "Project333/UI/OwnedCards/AncientGallery_Crystal";
        public const string RuneGlowResourcePath = "Project333/UI/OwnedCards/AncientGallery_RuneGlow";
        public const string BrazierLeftPatchResourcePath = "Project333/UI/OwnedCards/AncientGallery_BrazierLeftPatch";
        public const string BrazierRightPatchResourcePath = "Project333/UI/OwnedCards/AncientGallery_BrazierRightPatch";
        public const string BrazierFlameSheetResourcePath = "Project333/UI/OwnedCards/AncientGallery_BrazierFlameSheet";

        public const float ArtworkAspectRatio = 1672f / 941f;
        public const int BrazierFlameFrameCount = 8;
        public const float BrazierFlameFps = 9.5f;
        private const int MoteCount = 12;

        // Exact normalized UV coordinates computed from AncientGallery_B.png (1672x941).
        private static readonly Vector2 CrystalAnchorMin = new Vector2(0.464115f, 0.536663f);
        private static readonly Vector2 CrystalAnchorMax = new Vector2(0.535885f, 0.706695f);
        private static readonly Vector2 LeftBrazierPatchMin = new Vector2(0.000000f, 0.386823f);
        private static readonly Vector2 LeftBrazierPatchMax = new Vector2(0.090909f, 0.545165f);
        private static readonly Vector2 RightBrazierPatchMin = new Vector2(0.909091f, 0.386823f);
        private static readonly Vector2 RightBrazierPatchMax = new Vector2(1.000000f, 0.545165f);
        private static readonly Vector2 LeftFlameAnchorMin = new Vector2(0.001196f, 0.387885f);
        private static readonly Vector2 LeftFlameAnchorMax = new Vector2(0.087321f, 0.557917f);
        private static readonly Vector2 RightFlameAnchorMin = new Vector2(0.912679f, 0.387885f);
        private static readonly Vector2 RightFlameAnchorMax = new Vector2(0.998804f, 0.557917f);

        private static Sprite[] s_cachedBrazierFrames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache() => s_cachedBrazierFrames = null;

        private RectTransform _stage;
        private Image _backdrop;
        private Image _portalPatch;
        private Image _crystalGlow;
        private RectTransform _floatingCrystal;
        private Image _floatingCrystalImage;
        private Image _runeGlow;
        private Image _leftBrazierPatch;
        private Image _rightBrazierPatch;
        private Image _leftFlameCore;
        private Image _leftFlameAura;
        private Image _rightFlameCore;
        private Image _rightFlameAura;
        private Image _readabilityVeil;
        private int _leftBrazierFrameIndex = -1;
        private int _rightBrazierFrameIndex = -1;

        private readonly RectTransform[] _moteRects = new RectTransform[MoteCount];
        private readonly Image[] _moteImages = new Image[MoteCount];
        private readonly float[] _moteBaseX = new float[MoteCount];
        private readonly float[] _moteBaseY = new float[MoteCount];
        private readonly float[] _moteSpeed = new float[MoteCount];
        private readonly float[] _motePhase = new float[MoteCount];
        private readonly float[] _moteDrift = new float[MoteCount];

        private bool _built;
        private bool _paused;
        private float _elapsed;

        public RectTransform Stage => _stage;
        public Image BackdropImage => _backdrop;
        public Image PortalPatchImage => _portalPatch;
        public RectTransform FloatingCrystalRect => _floatingCrystal;
        public Image RuneGlowImage => _runeGlow;
        public Image LeftBrazierPatchImage => _leftBrazierPatch;
        public Image RightBrazierPatchImage => _rightBrazierPatch;
        public Image LeftBrazierFlameImage => _leftFlameCore;
        public Image RightBrazierFlameImage => _rightFlameCore;
        public int LeftBrazierFrameIndex => _leftBrazierFrameIndex;
        public int RightBrazierFrameIndex => _rightBrazierFrameIndex;
        public bool HasSeparateCrystalLayer =>
            _portalPatch != null && _portalPatch.sprite != null &&
            _floatingCrystalImage != null && _floatingCrystalImage.sprite != null;
        public bool HasAnimatedBrazierFlames =>
            _leftBrazierPatch != null && _leftBrazierPatch.sprite != null &&
            _rightBrazierPatch != null && _rightBrazierPatch.sprite != null &&
            GetBrazierFlameFrames() != null;

        public void EnsureBuilt(RectTransform backgroundRoot)
        {
            if (backgroundRoot == null) return;
            if (_built && _stage != null && _stage.parent == backgroundRoot)
            {
                RefreshSprites();
                ApplyPose(UnityEngine.Application.isPlaying ? _elapsed : 0f);
                return;
            }

            if (backgroundRoot.GetComponent<RectMask2D>() == null)
                backgroundRoot.gameObject.AddComponent<RectMask2D>();

            _stage = FindOrCreateRect(backgroundRoot, "AncientGalleryStage");
            _stage.anchorMin = Vector2.zero;
            _stage.anchorMax = Vector2.one;
            _stage.pivot = new Vector2(0.5f, 0.5f);
            _stage.offsetMin = Vector2.zero;
            _stage.offsetMax = Vector2.zero;
            _stage.SetAsFirstSibling();

            var fitter = _stage.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = _stage.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = ArtworkAspectRatio;

            // 1. Base user-confirmed artwork
            var backdropRect = FindOrCreateRect(_stage, "AncientGalleryBackdrop");
            StretchFull(backdropRect);
            _backdrop = GetOrAddImage(backdropRect);
            _backdrop.preserveAspect = false;
            _backdrop.color = Color.white;

            // 2. Pillar runes slow brightness breathing overlay (exact UV match to base artwork)
            var runeRect = FindOrCreateRect(_stage, "AncientGalleryRuneGlow");
            StretchFull(runeRect);
            _runeGlow = GetOrAddImage(runeRect);
            _runeGlow.color = new Color(0.55f, 0.96f, 1f, 0.25f);

            // 3. Portal patch covers the static crystal in AncientGallery_B.png so ONLY the floating crystal appears
            var patchRect = FindOrCreateRect(_stage, "AncientGalleryPortalPatch");
            SetAnchors(patchRect, CrystalAnchorMin, CrystalAnchorMax);
            _portalPatch = GetOrAddImage(patchRect);
            _portalPatch.color = Color.white;

            // 4. Soft cyan halo behind the floating crystal
            var haloRect = FindOrCreateRect(_stage, "AncientGalleryCrystalGlow");
            SetAnchors(haloRect, new Vector2(0.425f, 0.495f), new Vector2(0.575f, 0.745f));
            _crystalGlow = GetOrAddImage(haloRect);
            _crystalGlow.sprite = OwnedCardsPixelIcons.SoftGlowCircle();
            _crystalGlow.color = new Color(0.24f, 0.92f, 1f, 0.24f);

            // 5. Floating crystal cutout extracted pixel-for-pixel from AncientGallery_B.png
            _floatingCrystal = FindOrCreateRect(_stage, "AncientGalleryFloatingCrystal");
            SetAnchors(_floatingCrystal, CrystalAnchorMin, CrystalAnchorMax);
            _floatingCrystalImage = GetOrAddImage(_floatingCrystal);
            _floatingCrystalImage.color = Color.white;

            // 6. Left & right brazier static-flame patches + 8-frame animated pixel flames + stone cast aura
            BuildFlameLayer("LeftBrazier", LeftBrazierPatchMin, LeftBrazierPatchMax, LeftFlameAnchorMin, LeftFlameAnchorMax,
                out _leftBrazierPatch, out _leftFlameAura, out _leftFlameCore);
            BuildFlameLayer("RightBrazier", RightBrazierPatchMin, RightBrazierPatchMax, RightFlameAnchorMin, RightFlameAnchorMax,
                out _rightBrazierPatch, out _rightFlameAura, out _rightFlameCore);

            // 7. Sparse floating cyan/gold pixel magic motes
            BuildMotes();

            // 8. Subtle dark veil over the stage so cards remain the primary hero
            var veilRect = FindOrCreateRect(backgroundRoot, "AncientGalleryReadabilityVeil");
            StretchFull(veilRect);
            veilRect.SetAsLastSibling();
            _readabilityVeil = GetOrAddImage(veilRect);
            _readabilityVeil.sprite = null;
            _readabilityVeil.color = new Color(0.012f, 0.036f, 0.048f, 0.22f);

            RefreshSprites();
            _built = true;
            ApplyPose(0f);
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
        }

        private void RefreshSprites()
        {
            var bgSprite = LoadSprite(BackgroundResourcePath);
            if (_backdrop != null)
            {
                _backdrop.sprite = bgSprite;
                _backdrop.enabled = bgSprite != null;
            }

            var patchSprite = LoadSprite(PortalPatchResourcePath);
            var crystalSprite = LoadSprite(CrystalResourcePath);
            var separateReady = patchSprite != null && crystalSprite != null;
            if (_portalPatch != null)
            {
                _portalPatch.sprite = patchSprite;
                _portalPatch.gameObject.SetActive(separateReady);
            }
            if (_floatingCrystalImage != null)
            {
                _floatingCrystalImage.sprite = crystalSprite;
                _floatingCrystalImage.gameObject.SetActive(separateReady);
            }

            var runeSprite = LoadSprite(RuneGlowResourcePath);
            if (_runeGlow != null)
            {
                _runeGlow.sprite = runeSprite;
                _runeGlow.gameObject.SetActive(runeSprite != null);
            }

            var flameFrames = GetBrazierFlameFrames();
            var leftPatch = LoadSprite(BrazierLeftPatchResourcePath);
            var rightPatch = LoadSprite(BrazierRightPatchResourcePath);
            var leftReady = leftPatch != null && flameFrames != null;
            var rightReady = rightPatch != null && flameFrames != null;
            if (_leftBrazierPatch != null)
            {
                _leftBrazierPatch.sprite = leftPatch;
                _leftBrazierPatch.gameObject.SetActive(leftReady);
            }
            if (_rightBrazierPatch != null)
            {
                _rightBrazierPatch.sprite = rightPatch;
                _rightBrazierPatch.gameObject.SetActive(rightReady);
            }
            _leftBrazierFrameIndex = -1;
            _rightBrazierFrameIndex = -1;
        }

        private void BuildFlameLayer(string prefix, Vector2 patchMin, Vector2 patchMax, Vector2 flameMin, Vector2 flameMax,
            out Image patch, out Image aura, out Image core)
        {
            var patchRect = FindOrCreateRect(_stage, prefix + "Patch");
            SetAnchors(patchRect, patchMin, patchMax);
            patch = GetOrAddImage(patchRect);
            patch.preserveAspect = false;
            patch.color = Color.white;

            var auraRect = FindOrCreateRect(_stage, prefix + "Aura");
            SetAnchors(auraRect, new Vector2(flameMin.x - 0.035f, flameMin.y - 0.035f), new Vector2(flameMax.x + 0.035f, flameMax.y + 0.045f));
            aura = GetOrAddImage(auraRect);
            aura.sprite = OwnedCardsPixelIcons.SoftGlowCircle();
            aura.color = new Color(0.18f, 0.88f, 0.98f, 0.22f);

            var coreRect = FindOrCreateRect(_stage, prefix + "FlameCore");
            SetAnchors(coreRect, flameMin, flameMax);
            coreRect.pivot = new Vector2(0.5f, 0.0f);
            core = GetOrAddImage(coreRect);
            core.preserveAspect = false;
            core.sprite = OwnedCardsPixelIcons.CyanFlameFlicker();
            core.color = Color.white;
        }

        private void BuildMotes()
        {
            var motesRoot = FindOrCreateRect(_stage, "AncientGalleryMotes");
            StretchFull(motesRoot);
            var moteSprite = OwnedCardsPixelIcons.MagicMote();
            // Curated sparse anchors distributed in the open ruins areas (portal, aisles, near braziers).
            float[] xs = { 0.05f, 0.09f, 0.16f, 0.24f, 0.36f, 0.46f, 0.54f, 0.64f, 0.76f, 0.84f, 0.91f, 0.95f };
            float[] ys = { 0.56f, 0.42f, 0.64f, 0.30f, 0.72f, 0.58f, 0.68f, 0.45f, 0.34f, 0.66f, 0.48f, 0.60f };
            for (var i = 0; i < MoteCount; i++)
            {
                var rt = FindOrCreateRect(motesRoot, "Mote_" + i);
                var img = GetOrAddImage(rt);
                img.sprite = moteSprite;
                var size = (i % 3 == 0) ? 8f : (i % 2 == 0 ? 6f : 5f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchorMin = rt.anchorMax = new Vector2(xs[i], ys[i]);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                var goldTint = i % 4 == 0;
                img.color = goldTint
                    ? new Color(1f, 0.88f, 0.48f, 0.38f)
                    : new Color(0.45f, 0.96f, 1f, 0.42f);
                _moteRects[i] = rt;
                _moteImages[i] = img;
                _moteBaseX[i] = xs[i];
                _moteBaseY[i] = ys[i];
                _moteSpeed[i] = 0.012f + (i % 5) * 0.003f;
                _motePhase[i] = i * 1.37f;
                _moteDrift[i] = (i % 2 == 0 ? 1f : -1f) * (0.004f + (i % 3) * 0.002f);
            }
        }

        private void OnDisable()
        {
            ApplyPose(0f);
        }

        private void OnDestroy()
        {
            _built = false;
        }

        private void Update()
        {
            if (!_built || _paused || !UnityEngine.Application.isPlaying) return;
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            ApplyPose(_elapsed);
        }

        public void ApplyPose(float time)
        {
            if (!_built) return;

            // 1. Central crystal subtle float (+-5.5px) + synchronized cyan glow pulse
            var crystalWave = Mathf.Sin(time * 1.85f);
            if (_floatingCrystal != null)
            {
                _floatingCrystal.anchoredPosition = new Vector2(0f, crystalWave * 5.5f);
            }
            if (_crystalGlow != null)
            {
                var glowAlpha = 0.18f + 0.14f * (0.5f + 0.5f * Mathf.Sin(time * 1.85f + 0.4f));
                _crystalGlow.color = new Color(0.24f, 0.92f, 1f, glowAlpha);
                var glowScale = 0.95f + 0.08f * crystalWave;
                _crystalGlow.rectTransform.localScale = new Vector3(glowScale, glowScale, 1f);
                _crystalGlow.rectTransform.anchoredPosition = new Vector2(0f, crystalWave * 4.5f);
            }

            // 2. Pillar runes slow brightness breathing (~4.4s period)
            if (_runeGlow != null && _runeGlow.gameObject.activeSelf)
            {
                var runeAlpha = 0.08f + 0.34f * (0.5f + 0.5f * Mathf.Sin(time * 1.42f));
                _runeGlow.color = new Color(0.55f, 0.96f, 1f, runeAlpha);
            }

            // 3. Left & right brazier blazing 8-frame pixel flames (independent phase + horizontal mirror) & cast aura
            var flameFrames = GetBrazierFlameFrames();
            UpdateFlame(_leftFlameAura, _leftFlameCore, flameFrames, time, 1.13f, frameOffset: 0, mirrorX: false, ref _leftBrazierFrameIndex);
            UpdateFlame(_rightFlameAura, _rightFlameCore, flameFrames, time, 4.79f, frameOffset: BrazierFlameFrameCount / 2, mirrorX: true, ref _rightBrazierFrameIndex);

            // 4. Sparse slow drifting magic motes (0-GC)
            for (var i = 0; i < MoteCount; i++)
            {
                var rt = _moteRects[i];
                var img = _moteImages[i];
                if (rt == null || img == null) continue;
                var cycle = Mathf.Repeat(_moteBaseY[i] + time * _moteSpeed[i] - 0.18f, 0.72f);
                var ny = 0.18f + cycle;
                var nx = _moteBaseX[i] + Mathf.Sin(time * 0.9f + _motePhase[i]) * _moteDrift[i];
                rt.anchorMin = rt.anchorMax = new Vector2(nx, ny);
                var edgeFade = Mathf.Sin((cycle / 0.72f) * Mathf.PI);
                var twinkle = 0.65f + 0.35f * Mathf.Sin(time * 2.2f + _motePhase[i]);
                var c = img.color;
                c.a = Mathf.Clamp01(edgeFade * twinkle * 0.48f);
                img.color = c;
            }
        }

        private static void UpdateFlame(Image aura, Image core, Sprite[] frames, float time, float seed,
            int frameOffset, bool mirrorX, ref int currentFrameIndex)
        {
            var n1 = Mathf.PerlinNoise(seed, time * 4.8f) - 0.5f;
            var n2 = Mathf.PerlinNoise(seed + 7.3f, time * 8.2f) - 0.5f;
            var signX = mirrorX ? -1f : 1f;

            if (core != null)
            {
                var rt = core.rectTransform;
                if (frames != null && frames.Length == BrazierFlameFrameCount)
                {
                    var idx = (Mathf.FloorToInt(Mathf.Max(0f, time) * BrazierFlameFps) + frameOffset) % BrazierFlameFrameCount;
                    if (idx < 0) idx += BrazierFlameFrameCount;
                    if (currentFrameIndex != idx || core.sprite != frames[idx])
                    {
                        currentFrameIndex = idx;
                        core.sprite = frames[idx];
                    }
                    // Keep pixel art crisp and rooted to the brazier rim with subtle organic breathing.
                    rt.localScale = new Vector3(signX * (1f - n1 * 0.03f), 1f + n1 * 0.05f + n2 * 0.02f, 1f);
                    rt.localEulerAngles = Vector3.zero;
                    var brightness = Mathf.Clamp(0.95f + n1 * 0.08f, 0.90f, 1.0f);
                    core.color = new Color(brightness, 1f, 1f, 1f);
                }
                else
                {
                    // Fallback if sheet is missing
                    rt.localScale = new Vector3(signX * (1f - n1 * 0.14f), 1f + n1 * 0.24f + n2 * 0.08f, 1f);
                    rt.localEulerAngles = new Vector3(0f, 0f, n2 * 7f);
                    core.color = new Color(0.68f, 1f, 1f, Mathf.Clamp(0.28f + n1 * 0.18f + n2 * 0.08f, 0.14f, 0.48f));
                }
            }
            if (aura != null)
            {
                var s = 0.96f + n1 * 0.14f;
                aura.rectTransform.localScale = new Vector3(s, s, 1f);
                aura.color = new Color(0.18f, 0.90f, 0.98f, Mathf.Clamp(0.20f + n1 * 0.13f + n2 * 0.05f, 0.12f, 0.34f));
            }
        }

        private static Sprite[] GetBrazierFlameFrames()
        {
            if (s_cachedBrazierFrames != null && s_cachedBrazierFrames.Length == BrazierFlameFrameCount && s_cachedBrazierFrames[0] != null)
                return s_cachedBrazierFrames;

            var tex = Resources.Load<Texture2D>(BrazierFlameSheetResourcePath);
            if (tex == null || tex.width < BrazierFlameFrameCount) return null;

            var frameWidth = tex.width / (float)BrazierFlameFrameCount;
            var frameHeight = (float)tex.height;
            var frames = new Sprite[BrazierFlameFrameCount];
            for (var i = 0; i < BrazierFlameFrameCount; i++)
            {
                var rect = new Rect(i * frameWidth, 0f, frameWidth, frameHeight);
                var sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0f), 100f);
                sp.name = "AncientGallery_BrazierFlame_" + i;
                sp.hideFlags = HideFlags.HideAndDontSave;
                frames[i] = sp;
            }
            s_cachedBrazierFrames = frames;
            return s_cachedBrazierFrames;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite != null) return sprite;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static RectTransform FindOrCreateRect(RectTransform parent, string name)
        {
            if (parent.Find(name) is RectTransform existing) return existing;
            var obj = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)obj.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static Image GetOrAddImage(RectTransform rect)
        {
            var img = rect.GetComponent<Image>();
            if (img == null) img = rect.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
