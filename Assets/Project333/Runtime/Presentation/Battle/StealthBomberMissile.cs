using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Missile dropped by the stealth bomber's Attack animation: sinks out of the bomb bay, ignites,
    // curves into the target and explodes. Purely visual; damage timing comes from the returned delay.
    [DisallowMultipleComponent]
    internal sealed class StealthBomberMissile : MonoBehaviour
    {
        private const int TrailPuffCount = 8;
        private const float TrailInterval = .045f;
        private const float TrailLifetime = .32f;

        private RectTransform _root;
        private Image _missile, _explosion;
        private readonly Image[] _trail = new Image[TrailPuffCount];
        private Coroutine _strike;
        private int _generation;

        internal bool IsPlaying => _strike != null;

        /// <summary>Starts the effect; returns seconds from now until the missile hits (0 when not played).</summary>
        internal float PlayStrike(TileTextView attacker, TileTextView target)
        {
            Cancel();
            if (!isActiveAndEnabled || attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled) return 0f;
            var missile = StealthBomberPresentationAssets.MissileFrames;
            var explosion = StealthBomberPresentationAssets.ExplosionFrames;
            if (missile.Count < StealthBomberPresentationAssets.MissileFrameCount ||
                explosion.Count < StealthBomberPresentationAssets.ExplosionFrameCount || !EnsureOverlay(attacker)) return 0f;

            var start = (Vector2)_root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(StealthBomberPresentationAssets.ReleasePoint));
            var cellSide = Vector2.Distance(
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right)));
            if (cellSide < 1f) return 0f;
            var end = (Vector2)_root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            _strike = StartCoroutine(Strike(start, end, cellSide, _generation));
            return StealthBomberPresentationAssets.ContactDelay;
        }

        private IEnumerator Strike(Vector2 start, Vector2 end, float cellSide, int generation)
        {
            var missile = StealthBomberPresentationAssets.MissileFrames;
            var explosion = StealthBomberPresentationAssets.ExplosionFrames;
            var spawnAt = StealthBomberPresentationAssets.SpawnDelay;
            var igniteAt = spawnAt + StealthBomberPresentationAssets.DropDuration;
            var hitAt = StealthBomberPresentationAssets.ContactDelay;
            var endAt = StealthBomberPresentationAssets.TotalDuration;
            var facingRight = end.x >= start.x;
            var dropped = start + Vector2.down * (cellSide * StealthBomberPresentationAssets.DropDistance);
            var bornAt = new float[TrailPuffCount];
            var puffAt = new Vector2[TrailPuffCount];
            for (var i = 0; i < TrailPuffCount; i++) bornAt[i] = -10f;
            var nextPuff = 0;
            var lastPuff = 0f;
            _missile.rectTransform.sizeDelta = Vector2.one * (cellSide * StealthBomberPresentationAssets.MissileCellScale);
            _explosion.rectTransform.sizeDelta = Vector2.one * (cellSide * StealthBomberPresentationAssets.ExplosionCellScale);
            var startedAt = Time.unscaledTime;
            try
            {
                while (true)
                {
                    if (generation != _generation) yield break;
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= endAt) break;
                    if (elapsed < spawnAt)
                    {
                        _missile.gameObject.SetActive(false);
                    }
                    else if (elapsed < igniteAt)
                    {
                        // Free fall out of the bay, level, flame not lit yet.
                        var p = (elapsed - spawnAt) / StealthBomberPresentationAssets.DropDuration;
                        SetMissile(missile[1], Vector2.Lerp(start, dropped, p * p), facingRight ? 0f : 180f, facingRight, false);
                    }
                    else if (elapsed < hitAt)
                    {
                        var p = (elapsed - igniteAt) / StealthBomberPresentationAssets.FlightDuration;
                        var position = StealthBomberPresentationAssets.FlightPoint(dropped, end, cellSide, p * p * (1.6f - .6f * p), out var tangent);
                        var angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
                        SetMissile(missile[Mathf.FloorToInt(elapsed * 24f) % 2], position, angle, tangent.x >= 0f, true);
                        if (elapsed - lastPuff >= TrailInterval)
                        {
                            var back = tangent.sqrMagnitude > .0001f ? -tangent.normalized : Vector2.left;
                            puffAt[nextPuff] = position + back * (cellSide * .12f);
                            bornAt[nextPuff] = elapsed;
                            nextPuff = (nextPuff + 1) % TrailPuffCount;
                            lastPuff = elapsed;
                        }
                    }
                    else
                    {
                        _missile.gameObject.SetActive(false);
                        _explosion.rectTransform.localPosition = end;
                        _explosion.sprite = explosion[Mathf.Min(explosion.Count - 1,
                            Mathf.FloorToInt((elapsed - hitAt) * StealthBomberPresentationAssets.ExplosionFrameRate))];
                        _explosion.gameObject.SetActive(true);
                    }
                    for (var i = 0; i < TrailPuffCount; i++)
                    {
                        var age = elapsed - bornAt[i];
                        var puff = _trail[i];
                        if (age < 0f || age >= TrailLifetime) { puff.gameObject.SetActive(false); continue; }
                        var t = age / TrailLifetime;
                        puff.sprite = missile[2];
                        puff.rectTransform.localPosition = puffAt[i] + Vector2.up * (cellSide * .04f * t);
                        puff.rectTransform.sizeDelta = Vector2.one * (cellSide * StealthBomberPresentationAssets.MissileCellScale * (.7f + .5f * t));
                        // Shrink-out instead of alpha so the pixels stay 0/255.
                        puff.rectTransform.localScale = Vector3.one * (1f - t * .8f);
                        puff.gameObject.SetActive(true);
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

        private void SetMissile(Sprite sprite, Vector2 position, float angle, bool facingRight, bool lit)
        {
            _missile.sprite = sprite;
            _missile.rectTransform.localPosition = position;
            _missile.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            // Keep the light top row up when flying leftwards (rotation by ~180 would turn it over).
            _missile.rectTransform.localScale = new Vector3(1f, facingRight ? 1f : -1f, 1f);
            _missile.gameObject.SetActive(true);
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
            var rootObject = new GameObject("StealthBomberMissileOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>(); effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4905;
            var group = rootObject.GetComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
            for (var i = 0; i < TrailPuffCount; i++) _trail[i] = CreateImage("StealthBomberSmoke" + i);   // behind the missile
            _missile = CreateImage("StealthBomberMissile");
            _explosion = CreateImage("StealthBomberExplosion");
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
            if (_missile != null) _missile.gameObject.SetActive(false);
            if (_explosion != null) _explosion.gameObject.SetActive(false);
            foreach (var puff in _trail) if (puff != null) puff.gameObject.SetActive(false);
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
