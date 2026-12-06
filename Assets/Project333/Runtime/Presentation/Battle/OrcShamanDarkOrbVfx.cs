using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // 오크 주술사 attack VFX: dark-crimson aura gathers at the staff tip, launches a dark-crimson energy orb
    // toward the target, and bursts on impact. Purely visual; damage timing comes from the returned contact delay.
    [DisallowMultipleComponent]
    internal sealed class OrcShamanDarkOrbVfx : MonoBehaviour
    {
        private RectTransform _root;
        private Image _aura, _orb, _burst;
        private Coroutine _strike;
        private int _generation;

        internal bool IsPlaying => _strike != null;

        /// <summary>Starts the staff aura + dark-crimson orb strike; returns seconds until impact (0 when not played).</summary>
        internal float PlayStrike(TileTextView attacker, TileTextView target)
        {
            Cancel();
            if (!isActiveAndEnabled || attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled) return 0f;
            var aura = OrcShamanPresentationAssets.AuraFrames;
            var orb = OrcShamanPresentationAssets.OrbFrames;
            var burst = OrcShamanPresentationAssets.BurstFrames;
            if (aura.Count < OrcShamanPresentationAssets.AuraFrameCount ||
                orb.Count < OrcShamanPresentationAssets.OrbFrameCount ||
                burst.Count < OrcShamanPresentationAssets.BurstFrameCount || !EnsureOverlay(attacker)) return 0f;

            var chargeStart = (Vector2)_root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(OrcShamanPresentationAssets.StaffChargeStartPoint));
            var staffTip = (Vector2)_root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(OrcShamanPresentationAssets.StaffTipPoint));
            var cellSide = Vector2.Distance(
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
            if (cellSide < 1f) return 0f;
            var end = (Vector2)_root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            var flight = OrcShamanPresentationAssets.GetFlightDuration(Vector2.Distance(staffTip, end) / cellSide);
            _strike = StartCoroutine(Strike(chargeStart, staffTip, end, cellSide, flight, _generation));
            return OrcShamanPresentationAssets.LaunchDelay + flight;
        }

        private IEnumerator Strike(Vector2 chargeStart, Vector2 staffTip, Vector2 end, float cellSide, float flight, int generation)
        {
            var aura = OrcShamanPresentationAssets.AuraFrames;
            var orb = OrcShamanPresentationAssets.OrbFrames;
            var burst = OrcShamanPresentationAssets.BurstFrames;
            var launchAt = OrcShamanPresentationAssets.LaunchDelay;
            var auraEndAt = OrcShamanPresentationAssets.AuraDuration;
            var hitAt = launchAt + flight;
            var endAt = Mathf.Max(auraEndAt, hitAt + OrcShamanPresentationAssets.BurstDuration);

            _aura.rectTransform.sizeDelta = Vector2.one * (cellSide * OrcShamanPresentationAssets.AuraCellScale);
            _orb.rectTransform.sizeDelta = Vector2.one * (cellSide * OrcShamanPresentationAssets.OrbCellScale);
            _burst.rectTransform.sizeDelta = Vector2.one * (cellSide * OrcShamanPresentationAssets.BurstCellScale);
            _burst.rectTransform.localPosition = end;

            var startedAt = Time.unscaledTime;
            try
            {
                while (true)
                {
                    if (generation != _generation) yield break;
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= endAt) break;

                    if (elapsed < auraEndAt)
                    {
                        var chargeT = launchAt > 0f ? Mathf.Clamp01(elapsed / launchAt) : 1f;
                        _aura.rectTransform.localPosition = Vector2.Lerp(chargeStart, staffTip, chargeT);
                        var auraIndex = Mathf.Min(aura.Count - 1, Mathf.FloorToInt(elapsed * OrcShamanPresentationAssets.AuraFrameRate));
                        _aura.sprite = aura[auraIndex];
                        _aura.gameObject.SetActive(true);
                    }
                    else
                    {
                        _aura.gameObject.SetActive(false);
                    }

                    if (elapsed >= launchAt && elapsed < hitAt)
                    {
                        var position = OrcShamanPresentationAssets.FlightPoint(
                            staffTip, end, cellSide, (elapsed - launchAt) / flight, out var tangent);
                        _orb.sprite = orb[Mathf.FloorToInt((elapsed - launchAt) * OrcShamanPresentationAssets.OrbFrameRate) % orb.Count];
                        _orb.rectTransform.localPosition = position;
                        _orb.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
                        _orb.rectTransform.localScale = new Vector3(1f, tangent.x >= 0f ? 1f : -1f, 1f);
                        _orb.gameObject.SetActive(true);
                    }
                    else
                    {
                        _orb.gameObject.SetActive(false);
                    }

                    if (elapsed >= hitAt)
                    {
                        _burst.sprite = burst[Mathf.Min(burst.Count - 1,
                            Mathf.FloorToInt((elapsed - hitAt) * OrcShamanPresentationAssets.BurstFrameRate))];
                        _burst.gameObject.SetActive(true);
                    }
                    else
                    {
                        _burst.gameObject.SetActive(false);
                    }

                    yield return null;
                }
            }
            finally
            {
                if (generation == _generation)
                {
                    HideAll();
                    _strike = null;
                }
            }
        }

        private bool EnsureOverlay(TileTextView attacker)
        {
            var canvas = attacker.GetVisualRootCanvas();
            if (canvas == null) return false;
            if (_root != null)
            {
                if (_root.parent != canvas.transform)
                {
                    _root.SetParent(canvas.transform, false);
                    var rebound = _root.GetComponent<Canvas>();
                    rebound.overrideSorting = true; rebound.sortingOrder = 4906;
                }
                return true;
            }
            var rootObject = new GameObject("OrcShamanDarkOrbOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>(); effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4906;
            var group = rootObject.GetComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
            _aura = CreateImage("OrcShamanStaffAura");
            _orb = CreateImage("OrcShamanDarkOrb");
            _burst = CreateImage("OrcShamanDarkBurst");
            return true;
        }

        private Image CreateImage(string name)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(_root, false); image.rectTransform.pivot = Vector2.one * 0.5f;
            image.raycastTarget = false; image.preserveAspect = true;
            image.gameObject.SetActive(false);
            return image;
        }

        private void HideAll()
        {
            if (_aura != null) _aura.gameObject.SetActive(false);
            if (_orb != null) _orb.gameObject.SetActive(false);
            if (_burst != null) _burst.gameObject.SetActive(false);
        }

        internal void Cancel()
        {
            _generation++;
            if (_strike != null) StopCoroutine(_strike);
            _strike = null;
            HideAll();
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
