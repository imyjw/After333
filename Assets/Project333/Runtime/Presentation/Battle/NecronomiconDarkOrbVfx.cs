using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // 네크로노미콘 장착 마스터 원거리 공격 VFX: 펼쳐진 네크로노미콘에서 어두운 보라·녹빛 에너지볼을 발사해
    // 대상 타일에서 폭발시킨다. 순수 연출 전용이며 피해 판정은 서버/도메인 규칙이 확정한다.
    [DisallowMultipleComponent]
    internal sealed class NecronomiconDarkOrbVfx : MonoBehaviour
    {
        private RectTransform _root;
        private Image _orb, _burst;
        private Coroutine _strike;
        private int _generation;

        internal bool IsPlaying => _strike != null;

        /// <summary>Starts the dark energy orb projectile + impact burst; returns seconds until impact (0 when not played).</summary>
        internal float PlayStrike(TileTextView attacker, TileTextView target)
        {
            Cancel();
            if (!isActiveAndEnabled || attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled) return 0f;
            var orb = NecronomiconPresentationAssets.OrbFrames;
            var burst = NecronomiconPresentationAssets.BurstFrames;
            if (orb == null || orb.Count < NecronomiconPresentationAssets.OrbFrameCount ||
                burst == null || burst.Count < NecronomiconPresentationAssets.BurstFrameCount ||
                !EnsureOverlay(attacker)) return 0f;

            var launchPos = (Vector2)_root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(NecronomiconPresentationAssets.LaunchPoint));
            var cellSide = Vector2.Distance(
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
            if (cellSide < 1f) return 0f;
            var end = (Vector2)_root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            var flight = NecronomiconPresentationAssets.GetFlightDuration(Vector2.Distance(launchPos, end) / cellSide);
            _strike = StartCoroutine(Strike(launchPos, end, cellSide, flight, _generation));
            return NecronomiconPresentationAssets.LaunchDelay + flight;
        }

        private IEnumerator Strike(Vector2 launchPos, Vector2 end, float cellSide, float flight, int generation)
        {
            var orb = NecronomiconPresentationAssets.OrbFrames;
            var burst = NecronomiconPresentationAssets.BurstFrames;
            var launchAt = NecronomiconPresentationAssets.LaunchDelay;
            var hitAt = launchAt + flight;
            var endAt = hitAt + NecronomiconPresentationAssets.BurstDuration;

            _orb.rectTransform.sizeDelta = Vector2.one * (cellSide * NecronomiconPresentationAssets.OrbCellScale);
            _burst.rectTransform.sizeDelta = Vector2.one * (cellSide * NecronomiconPresentationAssets.BurstCellScale);
            _burst.rectTransform.localPosition = end;

            var startedAt = Time.unscaledTime;
            try
            {
                while (true)
                {
                    if (generation != _generation) yield break;
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= endAt) break;

                    if (elapsed >= launchAt && elapsed < hitAt)
                    {
                        var position = NecronomiconPresentationAssets.FlightPoint(
                            launchPos, end, cellSide, (elapsed - launchAt) / flight, out var tangent);
                        _orb.sprite = orb[Mathf.FloorToInt((elapsed - launchAt) * NecronomiconPresentationAssets.OrbFrameRate) % orb.Count];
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
                            Mathf.FloorToInt((elapsed - hitAt) * NecronomiconPresentationAssets.BurstFrameRate))];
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
            var rootObject = new GameObject("NecronomiconDarkOrbOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>(); effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4906;
            var group = rootObject.GetComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
            _orb = CreateImage("NecronomiconDarkOrb");
            _burst = CreateImage("NecronomiconDarkBurst");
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
            if (_orb != null) _orb.gameObject.SetActive(false);
            if (_burst != null) _burst.gameObject.SetActive(false);
        }

        internal void Cancel()
        {
            _generation++;
            if (_strike != null) { StopCoroutine(_strike); _strike = null; }
            HideAll();
        }

        private void OnDisable() => Cancel();
        private void OnDestroy() { Cancel(); if (_root != null) Destroy(_root.gameObject); }
    }
}
