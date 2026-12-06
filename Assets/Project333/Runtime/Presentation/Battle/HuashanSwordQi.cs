using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // White sword-qi crescent: launches at the attacker, crosses the target and, for a
    // front-row target (Piercing), keeps flying to the rear tile of that column before shattering.
    [DisallowMultipleComponent]
    internal sealed class HuashanSwordQi : MonoBehaviour
    {
        private RectTransform _root;
        private Image _qi;
        private Image _counterQi;
        private Coroutine _strike;
        private Coroutine _counterStrike;
        private int _generation;
        private int _counterGeneration;

        /// <summary>Starts the effect and returns seconds until the crescent reaches the target (0 when not played).</summary>
        internal float PlayStrike(TileTextView attacker, TileTextView target, TileTextView frontTile, TileTextView rearTile, bool pierceToRear, bool counterattack = false)
        {
            if (counterattack) CancelCounter();
            else CancelPrimary();
            if (!isActiveAndEnabled || attacker == null || target == null || frontTile == null || rearTile == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled || !EnsureOverlay(attacker)) return 0f;
            var launch = HuashanSwordQiPresentationAssets.LaunchFrames;
            var fly = HuashanSwordQiPresentationAssets.FlyFrames;
            var hit = HuashanSwordQiPresentationAssets.HitFrames;
            if (launch == null || fly == null || hit == null) return 0f;

            // Flight axis = this column's front -> rear tile, so the crescent travels along the row direction.
            var front = _root.InverseTransformPoint(frontTile.GetTileAnchorWorldPosition());
            var rear = _root.InverseTransformPoint(rearTile.GetTileAnchorWorldPosition());
            var axis = rear - front;
            var spacing = axis.magnitude;
            if (spacing < 1f) return 0f;
            var dir = axis / spacing;

            var targetPoint = _root.InverseTransformPoint(target.GetVisualNormalizedWorldPosition(HuashanSwordQiPresentationAssets.BodyPoint));
            var attackerPoint = _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(HuashanSwordQiPresentationAssets.BodyPoint));
            // Start on the target's line, level with the target, at the attacker's distance along the axis.
            var lead = Mathf.Max(Vector3.Dot(targetPoint - attackerPoint, dir), spacing * .25f);
            var start = targetPoint - dir * lead;
            var end = pierceToRear ? targetPoint + axis : targetPoint;
            var toTarget = HuashanSwordQiPresentationAssets.GetFlightDuration(lead / spacing);
            var total = HuashanSwordQiPresentationAssets.GetFlightDuration((end - start).magnitude / spacing);
            if (pierceToRear) total = Mathf.Max(total, toTarget + HuashanSwordQiPresentationAssets.MinFlightDuration);
            else total = toTarget;

            var image = counterattack ? _counterQi : _qi;
            var size = Vector3.Distance(
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
            image.rectTransform.sizeDelta = Vector2.one * Mathf.Max(48f, size);
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            if (counterattack) _counterStrike = StartCoroutine(Strike(image, start, end, total, _counterGeneration, true));
            else _strike = StartCoroutine(Strike(image, start, end, total, _generation, false));
            return HuashanSwordQiPresentationAssets.LaunchDuration + toTarget;
        }

        private IEnumerator Strike(Image image, Vector3 start, Vector3 end, float flight, int generation, bool counterattack)
        {
            var launch = HuashanSwordQiPresentationAssets.LaunchFrames;
            var fly = HuashanSwordQiPresentationAssets.FlyFrames;
            var hit = HuashanSwordQiPresentationAssets.HitFrames;
            var rate = HuashanSwordQiPresentationAssets.FrameRate;
            var launchEnd = HuashanSwordQiPresentationAssets.LaunchDuration;
            var flightEnd = launchEnd + flight;
            var totalEnd = flightEnd + HuashanSwordQiPresentationAssets.HitDuration;
            var startedAt = Time.unscaledTime;
            try
            {
                image.gameObject.SetActive(true);
                while (true)
                {
                    if (generation != (counterattack ? _counterGeneration : _generation)) yield break;
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= totalEnd) break;
                    if (elapsed < launchEnd)
                    {
                        image.sprite = launch[Mathf.Min(launch.Count - 1, Mathf.FloorToInt(elapsed * rate))];
                        image.rectTransform.localPosition = start;
                    }
                    else if (elapsed < flightEnd)
                    {
                        var t = elapsed - launchEnd;
                        image.sprite = fly[Mathf.FloorToInt(t * rate * 1.5f) % fly.Count];
                        image.rectTransform.localPosition = Vector3.Lerp(start, end, Mathf.Clamp01(t / flight));
                    }
                    else
                    {
                        image.sprite = hit[Mathf.Min(hit.Count - 1, Mathf.FloorToInt((elapsed - flightEnd) * rate))];
                        image.rectTransform.localPosition = end;
                    }
                    yield return null;
                }
            }
            finally
            {
                if (generation == (counterattack ? _counterGeneration : _generation))
                {
                    if (image != null) image.gameObject.SetActive(false);
                    if (counterattack) _counterStrike = null;
                    else _strike = null;
                }
            }
        }

        private bool EnsureOverlay(TileTextView attacker)
        {
            var canvas = attacker.GetVisualRootCanvas();
            if (canvas == null) return false;
            if (_root != null)
            {
                // An effect component may survive a screen/canvas rebind.
                if (_root.parent != canvas.transform)
                {
                    _root.SetParent(canvas.transform, false);
                    var reboundCanvas = _root.GetComponent<Canvas>();
                    reboundCanvas.overrideSorting = true; reboundCanvas.sortingOrder = 4905;
                }
                return true;
            }
            var rootObject = new GameObject("HuashanSwordQiOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>(); effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4905;
            var group = rootObject.GetComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
            _qi = CreateQiImage("HuashanSwordQi");
            _counterQi = CreateQiImage("HuashanSwordQiCounter");
            return true;
        }

        private Image CreateQiImage(string name)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(_root, false); image.rectTransform.pivot = Vector2.one * .5f;
            image.raycastTarget = false; image.preserveAspect = true;
            image.gameObject.SetActive(false);
            return image;
        }

        private void CancelPrimary()
        {
            _generation++;
            if (_strike != null) StopCoroutine(_strike);
            _strike = null;
            if (_qi != null) _qi.gameObject.SetActive(false);
        }

        private void CancelCounter()
        {
            _counterGeneration++;
            if (_counterStrike != null) StopCoroutine(_counterStrike);
            _counterStrike = null;
            if (_counterQi != null) _counterQi.gameObject.SetActive(false);
        }

        internal void Cancel()
        {
            CancelPrimary();
            CancelCounter();
        }
        private void OnDisable() { Cancel(); }
        private void OnDestroy()
        {
            Cancel();
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
