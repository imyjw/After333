using System.Collections;
using Project333.Runtime.Presentation.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Tank main-gun shot: a tracer shell leaves the muzzle on the Attack animation's firing frame, flies straight
    // to the target and explodes. Purely visual; damage timing comes from the returned contact delay.
    [DisallowMultipleComponent]
    internal sealed class TankShell : MonoBehaviour
    {
        private RectTransform _root;
        private Image _shell, _explosion;
        private Coroutine _strike;
        private AudioSource _audio;
        private int _generation;

        internal bool IsPlaying => _strike != null;

        /// <summary>Starts the shot; returns seconds from now until the shell hits (0 when not played).</summary>
        internal float PlayStrike(TileTextView attacker, TileTextView target)
        {
            Cancel();
            if (!isActiveAndEnabled || attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled) return 0f;
            var shell = TankPresentationAssets.ShellFrames;
            var explosion = TankPresentationAssets.ExplosionFrames;
            if (shell.Count < TankPresentationAssets.ShellFrameCount ||
                explosion.Count < TankPresentationAssets.ExplosionFrameCount || !EnsureOverlay(attacker)) return 0f;

            var muzzle = (Vector2)_root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(TankPresentationAssets.MuzzlePoint));
            var cellSide = Vector2.Distance(
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
            if (cellSide < 1f) return 0f;
            var end = (Vector2)_root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            var flight = TankPresentationAssets.GetFlightDuration(Vector2.Distance(muzzle, end) / cellSide);
            _strike = StartCoroutine(Strike(muzzle, end, cellSide, flight, _generation));
            PlayFireSound();
            return TankPresentationAssets.LaunchDelay + flight;
        }

        // CannonFire.wav starts with the Attack animation; its blast is placed on the firing frame.
        private void PlayFireSound()
        {
            var clip = TankPresentationAssets.AttackSound;
            if (clip == null) return;
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false; _audio.spatialBlend = 0f; _audio.dopplerLevel = 0f;
            }
            After333SoundEffects.PlayOneShot(_audio, clip, TankPresentationAssets.AttackSoundVolume);
        }

        private IEnumerator Strike(Vector2 muzzle, Vector2 end, float cellSide, float flight, int generation)
        {
            var shell = TankPresentationAssets.ShellFrames;
            var explosion = TankPresentationAssets.ExplosionFrames;
            var launchAt = TankPresentationAssets.LaunchDelay;
            var hitAt = launchAt + flight;
            var endAt = hitAt + TankPresentationAssets.ExplosionDuration;
            var direction = end - muzzle;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var facingRight = direction.x >= 0f;
            _shell.rectTransform.sizeDelta = Vector2.one * (cellSide * TankPresentationAssets.ShellCellScale);
            _shell.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            // Keep the bright top row up when flying leftwards (a ~180 degree rotation would turn it over).
            _shell.rectTransform.localScale = new Vector3(1f, facingRight ? 1f : -1f, 1f);
            _explosion.rectTransform.sizeDelta = Vector2.one * (cellSide * TankPresentationAssets.ExplosionCellScale);
            _explosion.rectTransform.localPosition = end;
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
                        _shell.sprite = shell[Mathf.FloorToInt(elapsed * 30f) % shell.Count];
                        _shell.rectTransform.localPosition = Vector2.Lerp(muzzle, end, (elapsed - launchAt) / flight);
                        _shell.gameObject.SetActive(true);
                    }
                    else
                    {
                        _shell.gameObject.SetActive(false);
                    }

                    if (elapsed >= hitAt)
                    {
                        _explosion.sprite = explosion[Mathf.Min(explosion.Count - 1,
                            Mathf.FloorToInt((elapsed - hitAt) * TankPresentationAssets.ExplosionFrameRate))];
                        _explosion.gameObject.SetActive(true);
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
            var rootObject = new GameObject("TankShellOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>(); effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4905;
            var group = rootObject.GetComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
            _shell = CreateImage("TankShell");
            _explosion = CreateImage("TankShellExplosion");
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
            if (_explosion != null) _explosion.gameObject.SetActive(false);
        }

        internal void Cancel()
        {
            _generation++;
            if (_strike != null) StopCoroutine(_strike);
            _strike = null;
            if (_audio != null) _audio.Stop();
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
