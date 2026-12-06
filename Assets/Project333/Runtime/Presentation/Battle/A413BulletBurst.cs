using System.Collections;
using Project333.Runtime.Presentation.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // A-413 rifle burst: tracer rounds leave the muzzle while the Attack animation flashes, fly straight to the
    // target and spark on impact. Purely visual; damage timing comes from the returned contact delay.
    [DisallowMultipleComponent]
    internal sealed class A413BulletBurst : MonoBehaviour
    {
        private RectTransform _root;
        private readonly Image[] _bullets = new Image[A413PresentationAssets.MaxRounds];
        private readonly Image[] _impacts = new Image[A413PresentationAssets.MaxRounds];
        private Coroutine _burst;
        private AudioSource _audio;
        private int _generation;

        internal bool IsPlaying => _burst != null;

        /// <summary>Starts the burst; returns seconds from now until the last round hits (0 when not played).</summary>
        internal float PlayStrike(TileTextView attacker, TileTextView target, int presentedHits)
        {
            Cancel();
            if (!isActiveAndEnabled || attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled) return 0f;
            var bullet = A413PresentationAssets.BulletFrames;
            var impact = A413PresentationAssets.ImpactFrames;
            if (bullet.Count < A413PresentationAssets.BulletFrameCount ||
                impact.Count < A413PresentationAssets.ImpactFrameCount || !EnsureOverlay(attacker)) return 0f;

            var muzzle = (Vector2)_root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(A413PresentationAssets.MuzzlePoint));
            var cellSide = Vector2.Distance(
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
            if (cellSide < 1f) return 0f;
            var end = (Vector2)_root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            var flight = A413PresentationAssets.GetFlightDuration(Vector2.Distance(muzzle, end) / cellSide);
            _burst = StartCoroutine(Burst(muzzle, end, cellSide, presentedHits, flight, _generation));
            PlayAttackSound();
            var rounds = A413PresentationAssets.GetRoundCount(presentedHits);
            return A413PresentationAssets.GetShotTime(rounds - 1, rounds) + flight;
        }

        private IEnumerator Burst(Vector2 muzzle, Vector2 end, float cellSide, int presentedHits, float flight, int generation)
        {
            var bullet = A413PresentationAssets.BulletFrames;
            var impact = A413PresentationAssets.ImpactFrames;
            var rounds = A413PresentationAssets.GetRoundCount(presentedHits);
            var pixel = cellSide / 64f;
            var direction = end - muzzle;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var facingRight = direction.x >= 0f;
            var bulletSize = Vector2.one * (cellSide * A413PresentationAssets.BulletCellScale);
            var impactSize = Vector2.one * (cellSide * A413PresentationAssets.ImpactCellScale);
            var endAt = A413PresentationAssets.GetShotTime(rounds - 1, rounds) + flight + A413PresentationAssets.ImpactDuration;
            var startedAt = Time.unscaledTime;
            try
            {
                while (true)
                {
                    if (generation != _generation) yield break;
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= endAt) break;
                    for (var i = 0; i < rounds; i++)
                    {
                        // Small deterministic spread so consecutive rounds read as separate shots.
                        var spread = ((i % 3) - 1) * pixel;
                        var shotAt = A413PresentationAssets.GetShotTime(i, rounds);
                        var hitAt = shotAt + flight;
                        var round = _bullets[i];
                        var spark = _impacts[i];
                        if (elapsed >= shotAt && elapsed < hitAt)
                        {
                            var p = (elapsed - shotAt) / flight;
                            round.sprite = bullet[(i + Mathf.FloorToInt(elapsed * 30f)) % bullet.Count];
                            round.rectTransform.sizeDelta = bulletSize;
                            round.rectTransform.localPosition = Vector2.Lerp(muzzle, end + Vector2.up * spread, p);
                            round.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                            round.rectTransform.localScale = new Vector3(1f, facingRight ? 1f : -1f, 1f);
                            round.gameObject.SetActive(true);
                        }
                        else
                        {
                            round.gameObject.SetActive(false);
                        }

                        var age = elapsed - hitAt;
                        if (age >= 0f && age < A413PresentationAssets.ImpactDuration)
                        {
                            spark.sprite = impact[Mathf.Min(impact.Count - 1,
                                Mathf.FloorToInt(age * A413PresentationAssets.ImpactFrameRate))];
                            spark.rectTransform.sizeDelta = impactSize;
                            spark.rectTransform.localPosition = end + new Vector2((i % 2 == 0 ? -1f : 1f) * pixel, spread);
                            spark.gameObject.SetActive(true);
                        }
                        else
                        {
                            spark.gameObject.SetActive(false);
                        }
                    }
                    yield return null;
                }
            }
            finally
            {
                if (generation == _generation)
                {
                    HideAll();
                    _burst = null;
                }
            }
        }

        // RifleBurst.wav starts with the Attack clip; its first gunshot is trimmed to land on the first muzzle flash.
        private void PlayAttackSound()
        {
            var clip = A413PresentationAssets.AttackSound;
            if (clip == null) return;
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false; _audio.spatialBlend = 0f; _audio.dopplerLevel = 0f;
            }
            After333SoundEffects.PlayOneShot(_audio, clip, A413PresentationAssets.AttackSoundVolume);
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
            var rootObject = new GameObject("A413BulletBurstOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>(); effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4905;
            var group = rootObject.GetComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
            for (var i = 0; i < _impacts.Length; i++) _impacts[i] = CreateImage("A413Impact" + i);
            for (var i = 0; i < _bullets.Length; i++) _bullets[i] = CreateImage("A413Bullet" + i);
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
            foreach (var round in _bullets) if (round != null) round.gameObject.SetActive(false);
            foreach (var spark in _impacts) if (spark != null) spark.gameObject.SetActive(false);
        }

        internal void Cancel()
        {
            _generation++;
            if (_burst != null) StopCoroutine(_burst);
            _burst = null;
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
