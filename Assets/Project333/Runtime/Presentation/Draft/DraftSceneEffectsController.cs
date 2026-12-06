using System.Collections.Generic;
using Project333.Runtime.Infrastructure.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Draft
{
    /// <summary>
    /// Scene-level Draft VFX controller:
    /// - Legendary opening golden radial rays + bloom
    /// - Card pick-to-deck curved absorption trail + deck panel absorption pulse
    /// - 33/33 completed deck golden celebration border pulse + spark burst
    /// </summary>
    public sealed class DraftSceneEffectsController : MonoBehaviour
    {
        private const int OpeningRayCount = 12;
        private const int TrailDotCount = 8;
        private const int CelebrationSparkCount = 22;
        private const float LegendaryOpeningDuration = 0.78f;
        private const float PickTrailDuration = 0.34f;
        private const float DeckPulseDuration = 0.32f;
        private const float CelebrationDuration = 0.68f;

        private static readonly Color LegendaryGold = new Color(1f, 0.8f, 0.16f, 1f);
        private static readonly Color DefaultPickCyan = new Color(0.58f, 0.88f, 1f, 1f);

        private sealed class OpeningBurstInstance
        {
            public RectTransform Root;
            public RectTransform TargetRect;
            public Image Bloom;
            public readonly Image[] Rays = new Image[OpeningRayCount];
        }

        private sealed class PickTrailInstance
        {
            public RectTransform Root;
            public Image Head;
            public readonly Image[] Dots = new Image[TrailDotCount];
            public Vector2 Start;
            public Vector2 Control;
            public Vector2 End;
            public Color Color;
            public float Elapsed;
            public RectTransform DeckPanelTarget;
            public Text DeckTitleTarget;
        }

        private sealed class CelebrationSpark
        {
            public Image Image;
            public Vector2 StartPos;
            public Vector2 Velocity;
            public float BaseSize;
        }

        private RectTransform _hostRoot;
        private RectTransform _backLayer;
        private RectTransform _frontLayer;

        // Legendary opening bursts (one behind each offered card)
        private readonly List<OpeningBurstInstance> _openingBursts = new List<OpeningBurstInstance>();
        private int _activeOpeningBurstCount;
        private float _openingElapsed = -1f;

        // Pick-to-deck trails
        private readonly List<PickTrailInstance> _activeTrails = new List<PickTrailInstance>();

        // Deck panel absorption pulse / 33-card celebration
        private RectTransform _deckPulseRoot;
        private readonly Image[] _deckPulseEdges = new Image[4];
        private float _deckPulseElapsed = -1f;
        private float _deckPulseDuration = DeckPulseDuration;
        private Color _deckPulseColor = DefaultPickCyan;
        private RectTransform _deckPulseTarget;
        private Text _deckTitleTarget;
        private Color _deckTitleOriginalColor = Color.white;
        private bool _hasOriginalTitleColor;

        // 33/33 celebration sparks
        private RectTransform _celebrationSparksRoot;
        private readonly List<CelebrationSpark> _celebrationSparks = new List<CelebrationSpark>();
        private float _celebrationElapsed = -1f;

        public bool IsLegendaryOpeningActive => _openingElapsed >= 0f;
        public int ActiveLegendaryOpeningBurstCount => _openingElapsed >= 0f ? _activeOpeningBurstCount : 0;
        public int ActiveTrailCount => _activeTrails.Count;
        public bool IsDeckPulseActive => _deckPulseElapsed >= 0f;
        public bool IsDeckCelebrationActive => _celebrationElapsed >= 0f;

        public static DraftSceneEffectsController EnsureAttached(RectTransform rootRect, RectTransform optionsRoot)
        {
            if (rootRect == null)
            {
                return null;
            }

            if (!rootRect.TryGetComponent<DraftSceneEffectsController>(out var controller))
            {
                controller = rootRect.gameObject.AddComponent<DraftSceneEffectsController>();
            }

            controller.Initialize(rootRect, optionsRoot);
            return controller;
        }

        public void Initialize(RectTransform rootRect, RectTransform optionsRoot)
        {
            _hostRoot = rootRect;
            EnsureLayers(optionsRoot);
        }

        public void PlayLegendaryOpeningBurst(RectTransform optionsRoot)
        {
            PlayLegendaryOpeningBurst(optionsRoot, null);
        }

        public void PlayLegendaryOpeningBurst(RectTransform optionsRoot, IReadOnlyList<RectTransform> optionCardRects)
        {
            if (_hostRoot == null)
            {
                return;
            }

            EnsureLayers(optionsRoot);

            var targets = new List<RectTransform>();
            if (optionCardRects != null)
            {
                for (var i = 0; i < optionCardRects.Count; i++)
                {
                    if (optionCardRects[i] != null)
                    {
                        targets.Add(optionCardRects[i]);
                    }
                }
            }

            if (targets.Count == 0 && optionsRoot != null)
            {
                targets.Add(optionsRoot);
            }

            var burstCount = Mathf.Max(1, targets.Count);
            EnsureOpeningBurstVisuals(burstCount);

            var isMultiCard = targets.Count > 1;
            var bloomSize = isMultiCard ? new Vector2(460f, 520f) : new Vector2(960f, 640f);
            var raySize = isMultiCard ? new Vector2(38f, 320f) : new Vector2(54f, 520f);

            _activeOpeningBurstCount = burstCount;
            for (var i = 0; i < _openingBursts.Count; i++)
            {
                var burst = _openingBursts[i];
                if (i >= burstCount)
                {
                    burst.TargetRect = null;
                    if (burst.Root != null) burst.Root.gameObject.SetActive(false);
                    continue;
                }

                burst.TargetRect = i < targets.Count ? targets[i] : null;
                if (burst.Bloom != null) burst.Bloom.rectTransform.sizeDelta = bloomSize;
                for (var r = 0; r < burst.Rays.Length; r++)
                {
                    if (burst.Rays[r] != null) burst.Rays[r].rectTransform.sizeDelta = raySize;
                }

                PositionOpeningBurst(burst);
                burst.Root.gameObject.SetActive(true);
            }

            _openingElapsed = 0f;
            UpdateOpeningBurst(0f);
        }

        public void PlayPickToDeckTrail(
            RectTransform sourceCardRect,
            RectTransform deckPanelRect,
            Text deckTitleText,
            CardRarity? rarity)
        {
            if (_hostRoot == null || sourceCardRect == null || deckPanelRect == null)
            {
                return;
            }

            EnsureLayers(null);

            var color = ResolvePickColor(rarity);
            var start = WorldToLocal(_frontLayer, sourceCardRect.TransformPoint(sourceCardRect.rect.center));
            var end = WorldToLocal(_frontLayer, deckPanelRect.TransformPoint(deckPanelRect.rect.center));
            var mid = (start + end) * 0.5f;
            var control = mid + new Vector2(0f, Mathf.Clamp(Vector2.Distance(start, end) * 0.24f, 60f, 180f));

            var trailRoot = CreateChildRect("PickTrail", _frontLayer);
            var glowSprite = DraftCardRarityAuraView.GetOrCreateSharedGlowSprite();
            var instance = new PickTrailInstance
            {
                Root = trailRoot,
                Start = start,
                Control = control,
                End = end,
                Color = color,
                Elapsed = 0f,
                DeckPanelTarget = deckPanelRect,
                DeckTitleTarget = deckTitleText
            };

            instance.Head = CreateGlowImage("Head", trailRoot, glowSprite, new Vector2(46f, 46f), color);
            for (var i = 0; i < TrailDotCount; i++)
            {
                var size = Mathf.Lerp(32f, 12f, i / (float)(TrailDotCount - 1));
                instance.Dots[i] = CreateGlowImage("Dot_" + i, trailRoot, glowSprite, new Vector2(size, size), color);
            }

            _activeTrails.Add(instance);
            UpdateTrailInstance(instance);
        }

        public void PlayDeckAbsorptionPulse(RectTransform deckPanelRect, Text deckTitleText, Color color)
        {
            if (_hostRoot == null || deckPanelRect == null)
            {
                return;
            }

            EnsureLayers(null);
            EnsureDeckPulseVisuals();
            PositionDeckPulse(deckPanelRect);

            _deckPulseTarget = deckPanelRect;
            CaptureDeckTitle(deckTitleText);
            _deckPulseColor = color;
            _deckPulseDuration = DeckPulseDuration;
            _deckPulseElapsed = 0f;
            _deckPulseRoot.gameObject.SetActive(true);
            UpdateDeckPulse(0f);
        }

        public void PlayDeckCompleteCelebration(RectTransform deckPanelRect, Text deckTitleText)
        {
            if (_hostRoot == null || deckPanelRect == null)
            {
                return;
            }

            EnsureLayers(null);
            EnsureDeckPulseVisuals();
            EnsureCelebrationSparkVisuals();
            PositionDeckPulse(deckPanelRect);

            _deckPulseTarget = deckPanelRect;
            CaptureDeckTitle(deckTitleText);
            _deckPulseColor = LegendaryGold;
            _deckPulseDuration = CelebrationDuration;
            _deckPulseElapsed = 0f;
            _deckPulseRoot.gameObject.SetActive(true);

            var panelCenter = WorldToLocal(_frontLayer, deckPanelRect.TransformPoint(deckPanelRect.rect.center));
            var panelSize = ComputeLocalRectSize(_frontLayer, deckPanelRect);
            _celebrationSparksRoot.anchoredPosition = panelCenter;
            _celebrationSparksRoot.gameObject.SetActive(true);

            for (var i = 0; i < _celebrationSparks.Count; i++)
            {
                var spark = _celebrationSparks[i];
                var angle = (i / (float)_celebrationSparks.Count) * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var perimeter = new Vector2(
                    dir.x * (panelSize.x * 0.46f),
                    dir.y * (panelSize.y * 0.46f));
                spark.StartPos = perimeter;
                var speed = 150f + (i % 4) * 55f;
                spark.Velocity = dir * speed + new Vector2(0f, 45f);
                spark.Image.rectTransform.anchoredPosition = perimeter;
                spark.Image.color = LegendaryGold;
            }

            _celebrationElapsed = 0f;
            UpdateDeckPulse(0f);
            UpdateCelebrationSparks(0f);
        }

        public void ClearAllEffects()
        {
            _openingElapsed = -1f;
            _activeOpeningBurstCount = 0;
            for (var i = 0; i < _openingBursts.Count; i++)
            {
                var burst = _openingBursts[i];
                if (burst == null) continue;
                burst.TargetRect = null;
                if (burst.Root != null) burst.Root.gameObject.SetActive(false);
            }

            _deckPulseElapsed = -1f;
            if (_deckPulseRoot != null) _deckPulseRoot.gameObject.SetActive(false);
            RestoreDeckTitle();

            _celebrationElapsed = -1f;
            if (_celebrationSparksRoot != null) _celebrationSparksRoot.gameObject.SetActive(false);

            for (var i = 0; i < _activeTrails.Count; i++)
            {
                if (_activeTrails[i]?.Root != null)
                {
                    DestroySafe(_activeTrails[i].Root.gameObject);
                }
            }

            _activeTrails.Clear();
        }

        public void AdvanceEffects(float deltaTime)
        {
            var dt = Mathf.Max(0f, deltaTime);

            if (_openingElapsed >= 0f)
            {
                _openingElapsed += dt;
                UpdateOpeningBurst(_openingElapsed);
            }

            if (_deckPulseElapsed >= 0f)
            {
                _deckPulseElapsed += dt;
                UpdateDeckPulse(_deckPulseElapsed);
            }

            if (_celebrationElapsed >= 0f)
            {
                _celebrationElapsed += dt;
                UpdateCelebrationSparks(_celebrationElapsed);
            }

            for (var i = _activeTrails.Count - 1; i >= 0; i--)
            {
                var trail = _activeTrails[i];
                trail.Elapsed += dt;
                if (trail.Elapsed >= PickTrailDuration)
                {
                    PlayDeckAbsorptionPulse(trail.DeckPanelTarget, trail.DeckTitleTarget, trail.Color);
                    if (trail.Root != null) DestroySafe(trail.Root.gameObject);
                    _activeTrails.RemoveAt(i);
                }
                else
                {
                    UpdateTrailInstance(trail);
                }
            }
        }

        private void Update()
        {
            AdvanceEffects(Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
            ClearAllEffects();
        }

        private void UpdateOpeningBurst(float elapsed)
        {
            if (_activeOpeningBurstCount <= 0) return;
            var t = Mathf.Clamp01(elapsed / LegendaryOpeningDuration);
            if (t >= 1f)
            {
                _openingElapsed = -1f;
                _activeOpeningBurstCount = 0;
                for (var b = 0; b < _openingBursts.Count; b++)
                {
                    if (_openingBursts[b]?.Root != null)
                    {
                        _openingBursts[b].Root.gameObject.SetActive(false);
                    }
                }
                return;
            }

            var fadeIn = Mathf.Clamp01(t / 0.16f);
            var fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.24f, 1f, t));
            var alpha = fadeIn * fadeOut;

            for (var b = 0; b < _activeOpeningBurstCount && b < _openingBursts.Count; b++)
            {
                var burst = _openingBursts[b];
                if (burst?.Root == null) continue;

                PositionOpeningBurst(burst);

                if (burst.Bloom != null)
                {
                    burst.Bloom.color = new Color(LegendaryGold.r, LegendaryGold.g, LegendaryGold.b, 0.34f * alpha);
                    burst.Bloom.rectTransform.localScale = Vector3.one * (0.82f + 0.38f * t);
                }

                for (var i = 0; i < burst.Rays.Length; i++)
                {
                    var ray = burst.Rays[i];
                    if (ray == null) continue;
                    var baseAngle = i * (360f / OpeningRayCount);
                    ray.rectTransform.localEulerAngles = new Vector3(0f, 0f, baseAngle + t * 24f);
                    ray.rectTransform.localScale = new Vector3(1f, 0.7f + 0.55f * t, 1f);
                    ray.color = new Color(1f, 0.88f, 0.42f, 0.28f * alpha);
                }
            }
        }

        private void PositionOpeningBurst(OpeningBurstInstance burst)
        {
            if (burst?.Root == null || _backLayer == null) return;
            var center = burst.TargetRect != null
                ? WorldToLocal(_backLayer, burst.TargetRect.TransformPoint(burst.TargetRect.rect.center))
                : Vector2.zero;
            burst.Root.anchoredPosition = center;
        }

        private void UpdateTrailInstance(PickTrailInstance trail)
        {
            var t = Mathf.Clamp01(trail.Elapsed / PickTrailDuration);
            var eased = 1f - Mathf.Pow(1f - t, 2f);
            var headPos = EvaluateQuadratic(trail.Start, trail.Control, trail.End, eased);
            trail.Head.rectTransform.anchoredPosition = headPos;
            var headAlpha = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI * 0.85f + 0.15f);
            trail.Head.color = new Color(trail.Color.r, trail.Color.g, trail.Color.b, Mathf.Clamp01(headAlpha));

            for (var i = 0; i < trail.Dots.Length; i++)
            {
                var lag = (i + 1) * 0.055f;
                var dotT = Mathf.Clamp01(eased - lag);
                var dotPos = EvaluateQuadratic(trail.Start, trail.Control, trail.End, dotT);
                trail.Dots[i].rectTransform.anchoredPosition = dotPos;
                var dotAlpha = (1f - i / (float)trail.Dots.Length) * 0.78f * (1f - t * 0.35f);
                trail.Dots[i].color = new Color(trail.Color.r, trail.Color.g, trail.Color.b, Mathf.Clamp01(dotAlpha));
            }
        }

        private void UpdateDeckPulse(float elapsed)
        {
            if (_deckPulseRoot == null) return;
            var t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, _deckPulseDuration));
            if (t >= 1f)
            {
                _deckPulseElapsed = -1f;
                _deckPulseRoot.gameObject.SetActive(false);
                RestoreDeckTitle();
                return;
            }

            if (_deckPulseTarget != null)
            {
                PositionDeckPulse(_deckPulseTarget);
            }

            var pulse = Mathf.Sin(t * Mathf.PI);
            var edgeColor = new Color(_deckPulseColor.r, _deckPulseColor.g, _deckPulseColor.b, 0.88f * pulse);
            for (var i = 0; i < _deckPulseEdges.Length; i++)
            {
                if (_deckPulseEdges[i] != null)
                {
                    _deckPulseEdges[i].color = edgeColor;
                }
            }

            if (_deckTitleTarget != null)
            {
                _deckTitleTarget.rectTransform.localScale = Vector3.one * (1f + 0.08f * pulse);
                _deckTitleTarget.color = Color.Lerp(_deckTitleOriginalColor, _deckPulseColor, pulse * 0.7f);
            }
        }

        private void UpdateCelebrationSparks(float elapsed)
        {
            if (_celebrationSparksRoot == null) return;
            var t = Mathf.Clamp01(elapsed / CelebrationDuration);
            if (t >= 1f)
            {
                _celebrationElapsed = -1f;
                _celebrationSparksRoot.gameObject.SetActive(false);
                return;
            }

            var dragT = 1f - Mathf.Pow(1f - t, 2.2f);
            var alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, t));
            for (var i = 0; i < _celebrationSparks.Count; i++)
            {
                var spark = _celebrationSparks[i];
                var gravity = new Vector2(0f, -120f * t * t);
                spark.Image.rectTransform.anchoredPosition = spark.StartPos + spark.Velocity * (dragT * 0.65f) + gravity;
                spark.Image.rectTransform.localScale = Vector3.one * (1.25f - 0.55f * t);
                var tint = i % 2 == 0 ? LegendaryGold : new Color(1f, 0.96f, 0.72f, 1f);
                spark.Image.color = new Color(tint.r, tint.g, tint.b, alpha);
            }
        }

        private void CaptureDeckTitle(Text deckTitleText)
        {
            if (deckTitleText == null) return;
            if (_deckTitleTarget != deckTitleText || !_hasOriginalTitleColor)
            {
                RestoreDeckTitle();
                _deckTitleTarget = deckTitleText;
                _deckTitleOriginalColor = deckTitleText.color;
                _hasOriginalTitleColor = true;
            }
        }

        private void RestoreDeckTitle()
        {
            if (_deckTitleTarget != null)
            {
                _deckTitleTarget.rectTransform.localScale = Vector3.one;
                if (_hasOriginalTitleColor)
                {
                    _deckTitleTarget.color = _deckTitleOriginalColor;
                }
            }

            _deckTitleTarget = null;
            _hasOriginalTitleColor = false;
        }

        private void EnsureLayers(RectTransform optionsRoot)
        {
            if (_hostRoot == null) return;

            if (_backLayer == null)
            {
                _backLayer = FindOrCreateStretchLayer(_hostRoot, "DraftBackEffectsLayer");
            }

            if (optionsRoot != null && optionsRoot.parent == _hostRoot)
            {
                var optionsIndex = optionsRoot.GetSiblingIndex();
                _backLayer.SetSiblingIndex(Mathf.Max(0, optionsIndex));
            }

            if (_frontLayer == null)
            {
                _frontLayer = FindOrCreateStretchLayer(_hostRoot, "DraftFrontEffectsLayer");
            }

            _frontLayer.SetAsLastSibling();
        }

        private void EnsureOpeningBurstVisuals(int requiredCount)
        {
            var glowSprite = DraftCardRarityAuraView.GetOrCreateSharedGlowSprite();
            while (_openingBursts.Count < requiredCount)
            {
                var index = _openingBursts.Count;
                var root = CreateChildRect("LegendaryOpeningBurst_" + index, _backLayer);
                var burst = new OpeningBurstInstance
                {
                    Root = root,
                    Bloom = CreateGlowImage("Bloom", root, glowSprite, new Vector2(460f, 520f), Color.clear)
                };

                for (var i = 0; i < OpeningRayCount; i++)
                {
                    var ray = CreateGlowImage("Ray_" + i, root, glowSprite, new Vector2(38f, 320f), Color.clear);
                    ray.rectTransform.pivot = new Vector2(0.5f, 0f);
                    ray.rectTransform.anchoredPosition = Vector2.zero;
                    burst.Rays[i] = ray;
                }

                root.gameObject.SetActive(false);
                _openingBursts.Add(burst);
            }
        }

        private void EnsureDeckPulseVisuals()
        {
            if (_deckPulseRoot != null) return;

            var glowSprite = DraftCardRarityAuraView.GetOrCreateSharedGlowSprite();
            _deckPulseRoot = CreateChildRect("DeckPulseBorder", _frontLayer);
            string[] edgeNames = { "Top", "Bottom", "Left", "Right" };
            for (var i = 0; i < _deckPulseEdges.Length; i++)
            {
                _deckPulseEdges[i] = CreateGlowImage(edgeNames[i], _deckPulseRoot, glowSprite, Vector2.one * 32f, Color.clear);
            }

            _deckPulseRoot.gameObject.SetActive(false);
        }

        private void EnsureCelebrationSparkVisuals()
        {
            if (_celebrationSparksRoot != null) return;

            var glowSprite = DraftCardRarityAuraView.GetOrCreateSharedGlowSprite();
            _celebrationSparksRoot = CreateChildRect("DeckCelebrationSparks", _frontLayer);
            _celebrationSparks.Clear();

            for (var i = 0; i < CelebrationSparkCount; i++)
            {
                var size = i % 3 == 0 ? 34f : 22f;
                var img = CreateGlowImage("Spark_" + i, _celebrationSparksRoot, glowSprite, new Vector2(size, size), Color.clear);
                _celebrationSparks.Add(new CelebrationSpark
                {
                    Image = img,
                    BaseSize = size
                });
            }

            _celebrationSparksRoot.gameObject.SetActive(false);
        }

        private void PositionDeckPulse(RectTransform deckPanelRect)
        {
            if (_deckPulseRoot == null || deckPanelRect == null) return;

            var center = WorldToLocal(_frontLayer, deckPanelRect.TransformPoint(deckPanelRect.rect.center));
            var size = ComputeLocalRectSize(_frontLayer, deckPanelRect);
            var width = Mathf.Max(40f, size.x);
            var height = Mathf.Max(40f, size.y);
            var thickness = Mathf.Clamp(Mathf.Min(width, height) * 0.12f, 22f, 52f);
            var overhang = thickness * 0.7f;

            _deckPulseRoot.anchoredPosition = center;
            SetRect(_deckPulseEdges[0].rectTransform, new Vector2(width + overhang, thickness), new Vector2(0f, height * 0.5f));
            SetRect(_deckPulseEdges[1].rectTransform, new Vector2(width + overhang, thickness), new Vector2(0f, -height * 0.5f));
            SetRect(_deckPulseEdges[2].rectTransform, new Vector2(thickness, height + overhang), new Vector2(-width * 0.5f, 0f));
            SetRect(_deckPulseEdges[3].rectTransform, new Vector2(thickness, height + overhang), new Vector2(width * 0.5f, 0f));
        }

        private static Color ResolvePickColor(CardRarity? rarity)
        {
            if (rarity.HasValue && DraftCardRarityAuraView.TryGetRarityAuraPalette(rarity.Value, out var auraColor, out _, out _))
            {
                return auraColor;
            }

            return DefaultPickCyan;
        }

        private static Vector2 EvaluateQuadratic(Vector2 p0, Vector2 p1, Vector2 p2, float t)
        {
            var inv = 1f - t;
            return (inv * inv * p0) + (2f * inv * t * p1) + (t * t * p2);
        }

        private static Vector2 WorldToLocal(RectTransform target, Vector3 worldPos)
        {
            var local = target.InverseTransformPoint(worldPos);
            return new Vector2(local.x, local.y);
        }

        private static Vector2 ComputeLocalRectSize(RectTransform reference, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var bl = WorldToLocal(reference, corners[0]);
            var tr = WorldToLocal(reference, corners[2]);
            return new Vector2(Mathf.Abs(tr.x - bl.x), Mathf.Abs(tr.y - bl.y));
        }

        private static RectTransform FindOrCreateStretchLayer(RectTransform parent, string objectName)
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

        private static RectTransform CreateChildRect(string objectName, RectTransform parent)
        {
            var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            return rect;
        }

        private static Image CreateGlowImage(string objectName, RectTransform parent, Sprite sprite, Vector2 size, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            SetRect(img.rectTransform, size, Vector2.zero);
            return img;
        }

        private static void SetRect(RectTransform rect, Vector2 size, Vector2 pos)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;
        }

        private static void DestroySafe(Object obj)
        {
            if (obj == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
