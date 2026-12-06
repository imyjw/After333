using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Transient Yamato plasma cannon charge, beam, and target impact burst overlay for SkyBattleship.
    // Combat damage and legality remain gateway-owned.
    [DisallowMultipleComponent]
    public sealed class SkyBattleshipCannonAttack : MonoBehaviour
    {
        private static readonly Color HaloColor = new Color(0.929f, 0.463f, 0.078f, 0.36f);
        private static readonly Color ChargeOuterColor = new Color(1.000f, 0.635f, 0.078f, 0.85f);
        private static readonly Color ChargeMidColor = new Color(1.000f, 0.922f, 0.341f, 0.95f);
        private static readonly Color ChargeCoreColor = Color.white;

        private RectTransform _root;
        private Image _beamHalo;
        private Image _beamSprite;
        private readonly Image[] _muzzle = new Image[3];
        private Image _impactBurst;
        private Coroutine _activeRoutine;
        private int _generation;

        public RectTransform OverlayRoot => _root;
        public Image BeamSpriteImage => _beamSprite;
        public Image BeamHaloImage => _beamHalo;
        public Image ImpactBurstImage => _impactBurst;
        public bool IsPlaying => _activeRoutine != null;

        public void PlayCharge(TileTextView attacker, float windupDuration)
        {
            Cancel();
            if (!isActiveAndEnabled || attacker == null || !attacker.isActiveAndEnabled || !EnsureOverlay(attacker))
            {
                return;
            }

            var duration = Mathf.Max(0.05f, windupDuration);
            _activeRoutine = StartCoroutine(ChargeRoutine(attacker, duration, _generation));
        }

        public void PlayShot(TileTextView attacker, TileTextView target)
        {
            Cancel();
            if (!isActiveAndEnabled || attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled || !EnsureOverlay(attacker))
            {
                return;
            }

            UpdateShotVisuals(attacker, target, 0f);
            _activeRoutine = StartCoroutine(ShotRoutine(attacker, target, _generation));
        }

        private IEnumerator ChargeRoutine(TileTextView attacker, float duration, int generation)
        {
            var sourceId = attacker.VisualRuntimeId;
            var startedAt = Time.unscaledTime;
            try
            {
                while (true)
                {
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= duration)
                    {
                        yield break;
                    }

                    if (generation != _generation || attacker == null || !attacker.isActiveAndEnabled ||
                        attacker.VisualRuntimeId != sourceId)
                    {
                        yield break;
                    }

                    UpdateChargeVisuals(attacker, Mathf.Clamp01(elapsed / duration));
                    yield return null;
                }
            }
            finally
            {
                if (generation == _generation)
                {
                    HideAll();
                    _activeRoutine = null;
                }
            }
        }

        private IEnumerator ShotRoutine(TileTextView attacker, TileTextView target, int generation)
        {
            var sourceId = attacker.VisualRuntimeId;
            var targetId = target.VisualRuntimeId;
            var startedAt = Time.unscaledTime;
            var totalDuration = Mathf.Max(SkyBattleshipPresentationAssets.BeamDuration, SkyBattleshipPresentationAssets.ImpactDuration);
            try
            {
                while (true)
                {
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= totalDuration)
                    {
                        yield break;
                    }

                    if (generation != _generation || attacker == null || target == null ||
                        !attacker.isActiveAndEnabled || !target.isActiveAndEnabled ||
                        attacker.VisualRuntimeId != sourceId || target.VisualRuntimeId != targetId)
                    {
                        yield break;
                    }

                    UpdateShotVisuals(attacker, target, elapsed);
                    yield return null;
                }
            }
            finally
            {
                if (generation == _generation)
                {
                    HideAll();
                    _activeRoutine = null;
                }
            }
        }

        private void UpdateChargeVisuals(TileTextView attacker, float progress)
        {
            if (_root == null) return;
            var pos = _root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(SkyBattleshipPresentationAssets.ChargeEmitterPoint));
            var tileWidth = MeasureVisualWidth(attacker);
            // Swell smoothly across Attack[0..1] with spinning golden-white diamond flare.
            var swell = Mathf.Lerp(0.35f, 1.15f, progress * progress);
            var spin = progress * 180f;

            _beamHalo.gameObject.SetActive(false);
            _beamSprite.gameObject.SetActive(false);
            _impactBurst.gameObject.SetActive(false);

            ConfigureMuzzleLayer(_muzzle[0], pos, tileWidth * 0.14f * swell, 45f + spin, ChargeOuterColor, progress);
            ConfigureMuzzleLayer(_muzzle[1], pos, tileWidth * 0.09f * swell, -spin, ChargeMidColor, progress);
            ConfigureMuzzleLayer(_muzzle[2], pos, tileWidth * 0.045f * swell, 45f, ChargeCoreColor, Mathf.Clamp01(progress * 1.4f));
        }

        private void UpdateShotVisuals(TileTextView attacker, TileTextView target, float elapsed)
        {
            if (_root == null) return;
            var start = _root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(SkyBattleshipPresentationAssets.FireEmitterPoint));
            var end = _root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            var delta = end - start;
            var dist = delta.magnitude;
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            var tileWidth = MeasureVisualWidth(attacker);

            var beamActive = elapsed < SkyBattleshipPresentationAssets.BeamDuration && delta.sqrMagnitude > 0.001f;
            var beamProgress = Mathf.Clamp01(elapsed / SkyBattleshipPresentationAssets.BeamDuration);
            // Hold full width during Attack[2..3], then taper sharply on Attack[4] cooldown.
            var widthScale = beamProgress < 0.65f
                ? 1f + 0.08f * Mathf.Sin(elapsed * 55f)
                : Mathf.Lerp(1f, 0.18f, (beamProgress - 0.65f) / 0.35f);
            var beamAlpha = beamProgress < 0.72f
                ? 1f
                : Mathf.Clamp01((1f - beamProgress) / 0.28f);

            var beamFrames = SkyBattleshipPresentationAssets.BeamFrames;
            if (beamActive && beamFrames != null && beamFrames.Count > 0)
            {
                var frameIndex = Mathf.FloorToInt(elapsed * SkyBattleshipPresentationAssets.BeamFramesPerSecond) % beamFrames.Count;
                _beamSprite.sprite = beamFrames[frameIndex];
                _beamSprite.gameObject.SetActive(true);
                _beamSprite.rectTransform.localPosition = start;
                _beamSprite.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                _beamSprite.rectTransform.sizeDelta = new Vector2(dist, Mathf.Max(8f, tileWidth * 0.30f * widthScale));
                _beamSprite.color = new Color(1f, 1f, 1f, beamAlpha);

                _beamHalo.gameObject.SetActive(true);
                _beamHalo.rectTransform.localPosition = start;
                _beamHalo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                _beamHalo.rectTransform.sizeDelta = new Vector2(dist, Mathf.Max(10f, tileWidth * 0.22f * widthScale));
                var halo = HaloColor;
                halo.a *= beamAlpha;
                _beamHalo.color = halo;
            }
            else
            {
                _beamSprite.gameObject.SetActive(false);
                _beamHalo.gameObject.SetActive(false);
            }

            if (beamActive)
            {
                var muzzleScale = Mathf.Lerp(1.25f, 0.35f, beamProgress);
                ConfigureMuzzleLayer(_muzzle[0], start, tileWidth * 0.18f * muzzleScale, angle + 45f, ChargeOuterColor, beamAlpha);
                ConfigureMuzzleLayer(_muzzle[1], start, tileWidth * 0.11f * muzzleScale, angle, ChargeMidColor, beamAlpha);
                ConfigureMuzzleLayer(_muzzle[2], start, tileWidth * 0.06f * muzzleScale, angle + 45f, ChargeCoreColor, beamAlpha);
            }
            else
            {
                foreach (var m in _muzzle)
                {
                    if (m != null) m.gameObject.SetActive(false);
                }
            }

            var impactFrames = SkyBattleshipPresentationAssets.ImpactFrames;
            var impactActive = elapsed < SkyBattleshipPresentationAssets.ImpactDuration &&
                               impactFrames != null && impactFrames.Count > 0;
            if (impactActive)
            {
                var impactIdx = Mathf.Min(
                    impactFrames.Count - 1,
                    Mathf.FloorToInt(elapsed * SkyBattleshipPresentationAssets.ImpactFramesPerSecond));
                _impactBurst.sprite = impactFrames[impactIdx];
                _impactBurst.gameObject.SetActive(true);
                _impactBurst.rectTransform.localPosition = end;
                _impactBurst.rectTransform.localRotation = Quaternion.identity;
                var impactSize = Mathf.Max(90f, tileWidth * 0.92f);
                _impactBurst.rectTransform.sizeDelta = Vector2.one * impactSize;
                _impactBurst.color = Color.white;
            }
            else
            {
                _impactBurst.gameObject.SetActive(false);
            }
        }

        private float MeasureVisualWidth(TileTextView attacker)
        {
            var width = Vector3.Distance(
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
            return Mathf.Max(60f, width);
        }

        private static void ConfigureMuzzleLayer(Image image, Vector3 position, float size, float angleDeg, Color baseColor, float alpha)
        {
            if (image == null) return;
            image.gameObject.SetActive(alpha > 0.01f);
            image.rectTransform.localPosition = position;
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            image.rectTransform.sizeDelta = Vector2.one * Mathf.Max(2f, size);
            var col = baseColor;
            col.a *= Mathf.Clamp01(alpha);
            image.color = col;
        }

        private bool EnsureOverlay(TileTextView attacker)
        {
            if (_root != null) return true;
            var canvas = attacker.GetVisualRootCanvas();
            if (canvas == null) return false;

            var rootObject = new GameObject("SkyBattleshipCannonOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;

            var effectCanvas = rootObject.GetComponent<Canvas>();
            effectCanvas.overrideSorting = true;
            effectCanvas.sortingOrder = 4906;

            var group = rootObject.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            _beamHalo = CreateImage("YamatoBeamHalo", new Vector2(0f, 0.5f));
            _beamSprite = CreateImage("YamatoBeamCore", new Vector2(0f, 0.5f));
            for (var i = 0; i < _muzzle.Length; i++)
            {
                _muzzle[i] = CreateImage("YamatoMuzzle" + i, Vector2.one * 0.5f);
            }
            _impactBurst = CreateImage("YamatoImpactBurst", Vector2.one * 0.5f);
            _impactBurst.preserveAspect = true;
            return true;
        }

        private Image CreateImage(string name, Vector2 pivot)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(_root, false);
            image.rectTransform.pivot = pivot;
            image.raycastTarget = false;
            image.gameObject.SetActive(false);
            return image;
        }

        private void HideAll()
        {
            if (_beamHalo != null) _beamHalo.gameObject.SetActive(false);
            if (_beamSprite != null) _beamSprite.gameObject.SetActive(false);
            foreach (var m in _muzzle)
            {
                if (m != null) m.gameObject.SetActive(false);
            }
            if (_impactBurst != null) _impactBurst.gameObject.SetActive(false);
        }

        public void Cancel()
        {
            _generation++;
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            HideAll();
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            if (_root == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(_root.gameObject);
            else DestroyImmediate(_root.gameObject);
        }
    }
}
