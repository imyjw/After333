using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // 대공포 shot: a glowing shell leaves the muzzle on the Attack firing frame, flies almost straight to the target
    // and bursts into flak. Purely visual; damage timing comes from the returned contact delay.
    [DisallowMultipleComponent]
    internal sealed class AntiAircraftGunShell : MonoBehaviour
    {
        private RectTransform _root;
        private Image _shell, _burst;
        private Coroutine _strike;
        private int _generation;

        internal bool IsPlaying => _strike != null;

        /// <summary>Starts the shot; returns seconds from now until the shell bursts on the target (0 when not played).</summary>
        internal float PlayStrike(TileTextView attacker, TileTextView target)
        {
            Cancel();
            if (!isActiveAndEnabled || attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled) return 0f;
            var shell = AntiAircraftGunPresentationAssets.ShellFrames;
            var burst = AntiAircraftGunPresentationAssets.BurstFrames;
            if (shell.Count < AntiAircraftGunPresentationAssets.ShellFrameCount ||
                burst.Count < AntiAircraftGunPresentationAssets.BurstFrameCount || !EnsureOverlay(attacker)) return 0f;

            var muzzle = (Vector2)_root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(AntiAircraftGunPresentationAssets.MuzzlePoint));
            var cellSide = Vector2.Distance(
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
            if (cellSide < 1f) return 0f;
            var end = (Vector2)_root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            var flight = AntiAircraftGunPresentationAssets.GetFlightDuration(Vector2.Distance(muzzle, end) / cellSide);
            _strike = StartCoroutine(Strike(muzzle, end, cellSide, flight, _generation));
            return AntiAircraftGunPresentationAssets.LaunchDelay + flight;
        }

        private IEnumerator Strike(Vector2 muzzle, Vector2 end, float cellSide, float flight, int generation)
        {
            var shell = AntiAircraftGunPresentationAssets.ShellFrames;
            var burst = AntiAircraftGunPresentationAssets.BurstFrames;
            var launchAt = AntiAircraftGunPresentationAssets.LaunchDelay;
            var hitAt = launchAt + flight;
            var endAt = hitAt + AntiAircraftGunPresentationAssets.BurstDuration;
            _shell.rectTransform.sizeDelta = Vector2.one * (cellSide * AntiAircraftGunPresentationAssets.ShellCellScale);
            _burst.rectTransform.sizeDelta = Vector2.one * (cellSide * AntiAircraftGunPresentationAssets.BurstCellScale);
            _burst.rectTransform.localPosition = end + Vector2.up * (cellSide * AntiAircraftGunPresentationAssets.BurstLift);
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
                        var position = AntiAircraftGunPresentationAssets.FlightPoint(
                            muzzle, end, cellSide, (elapsed - launchAt) / flight, out var tangent);
                        _shell.sprite = shell[Mathf.FloorToInt(elapsed * 30f) % shell.Count];
                        _shell.rectTransform.localPosition = position;
                        _shell.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
                        // Keep the bright top row up when flying leftwards (a ~180 degree rotation would turn it over).
                        _shell.rectTransform.localScale = new Vector3(1f, tangent.x >= 0f ? 1f : -1f, 1f);
                        _shell.gameObject.SetActive(true);
                    }
                    else
                    {
                        _shell.gameObject.SetActive(false);
                    }

                    if (elapsed >= hitAt)
                    {
                        _burst.sprite = burst[Mathf.Min(burst.Count - 1,
                            Mathf.FloorToInt((elapsed - hitAt) * AntiAircraftGunPresentationAssets.BurstFrameRate))];
                        _burst.gameObject.SetActive(true);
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
                    rebound.overrideSorting = true; rebound.sortingOrder = 4905;
                }
                return true;
            }
            var rootObject = new GameObject("AntiAircraftGunShellOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>(); effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4905;
            var group = rootObject.GetComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
            _shell = CreateImage("AntiAircraftGunShell");
            _burst = CreateImage("AntiAircraftGunFlakBurst");
            return true;
        }

        private Image CreateImage(string name)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(_root, false); image.rectTransform.pivot = Vector2.one * .5f;
            image.raycastTarget = false; image.preserveAspect = true;
            image.gameObject.SetActive(false);
            return image;
        }

        private void HideAll()
        {
            if (_shell != null) _shell.gameObject.SetActive(false);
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
