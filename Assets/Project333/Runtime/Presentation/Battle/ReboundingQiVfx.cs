using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // 트랩-반탄강기 activation: a golden qi dome forms on the attacked unit, then a yellow palm blast
    // leaves the dome and strikes the attacker. Presentation only; the gateway already canceled the
    // attack and applied the physical damage (shown by the ordinary popup at ImpactDelaySeconds).
    [DisallowMultipleComponent]
    internal sealed class ReboundingQiVfx : MonoBehaviour
    {
        internal const string CardId = "ReboundingQi";
        internal const string ResourceFolder = "Project333/Presentation/ReboundingQi/";
        internal const float ShieldFramesPerSecond = 12f;
        internal const int ShieldFrameCount = 8;
        internal const float LaunchAt = 5f / ShieldFramesPerSecond;          // shield flash frame
        internal const float FlightDuration = .3f;
        internal const float ImpactDelaySeconds = LaunchAt + FlightDuration;
        internal const float HitFramesPerSecond = 14f;
        internal const int HitFrameCount = 4;
        internal const float TotalDuration = ImpactDelaySeconds + HitFrameCount / HitFramesPerSecond;
        private static readonly Vector2 BodyPoint = new Vector2(.5f, .4f);

        private static Sprite[] s_shield, s_palm, s_hit;
        private RectTransform _root;
        private Image _shield, _palm, _hit;
        private Coroutine _play;
        private int _generation;

        internal static IReadOnlyList<Sprite> ShieldFrames => Load(ref s_shield, "Shield");
        internal static IReadOnlyList<Sprite> PalmFrames => Load(ref s_palm, "Palm");
        internal static IReadOnlyList<Sprite> HitFrames => Load(ref s_hit, "Hit");

        private static Sprite[] Load(ref Sprite[] cache, string name)
        {
            if (cache != null) return cache;
            cache = Resources.LoadAll<Sprite>(ResourceFolder + name);
            Array.Sort(cache, (a, b) => string.CompareOrdinal(a.name, b.name));
            return cache;
        }

        /// <summary>Starts the effect and returns its total duration (0 when it cannot play).</summary>
        internal float Play(TileTextView defender, string defenderRuntimeId, TileTextView attacker, string attackerRuntimeId)
        {
            Cancel();
            if (!isActiveAndEnabled || defender == null || attacker == null ||
                !defender.isActiveAndEnabled || !attacker.isActiveAndEnabled ||
                (!string.IsNullOrEmpty(defenderRuntimeId) && defender.VisualRuntimeId != defenderRuntimeId) ||
                (!string.IsNullOrEmpty(attackerRuntimeId) && attacker.VisualRuntimeId != attackerRuntimeId) ||
                ShieldFrames.Count == 0 || PalmFrames.Count == 0 || HitFrames.Count == 0 ||
                !EnsureOverlay(defender)) return 0f;
            _play = StartCoroutine(Sequence(defender, defender.VisualRuntimeId, attacker, attacker.VisualRuntimeId, _generation));
            return TotalDuration;
        }

        private IEnumerator Sequence(TileTextView defender, string defenderId, TileTextView attacker, string attackerId, int generation)
        {
            var startedAt = Time.unscaledTime;
            try
            {
                while (true)
                {
                    if (generation != _generation) yield break;
                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= TotalDuration) break;
                    var defenderOk = defender != null && defender.isActiveAndEnabled && defender.VisualRuntimeId == defenderId;
                    var attackerOk = attacker != null && attacker.isActiveAndEnabled && attacker.VisualRuntimeId == attackerId;

                    // Dome on the attacked unit (whole unit cell; the sheet shares the unit grid).
                    var shieldFrame = Mathf.FloorToInt(elapsed * ShieldFramesPerSecond);
                    if (defenderOk && shieldFrame < ShieldFrameCount)
                    {
                        PlaceOnCell(_shield.rectTransform, defender, 1f);
                        _shield.sprite = ShieldFrames[Mathf.Min(shieldFrame, ShieldFrames.Count - 1)];
                        _shield.gameObject.SetActive(true);
                    }
                    else _shield.gameObject.SetActive(false);

                    // Palm blast from the dome to the attacker.
                    if (elapsed >= LaunchAt && elapsed < ImpactDelaySeconds && defenderOk && attackerOk)
                    {
                        var start = _root.InverseTransformPoint(defender.GetVisualNormalizedWorldPosition(BodyPoint));
                        var end = _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(BodyPoint));
                        var t = Mathf.Clamp01((elapsed - LaunchAt) / FlightDuration);
                        var delta = end - start;
                        var rect = _palm.rectTransform;
                        rect.localPosition = Vector3.Lerp(start, end, t * t * (3f - 2f * t) * .3f + t * .7f);
                        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                        rect.sizeDelta = Vector2.one * CellWidth(defender) * .6f;
                        _palm.sprite = PalmFrames[Mathf.FloorToInt(elapsed * 18f) % PalmFrames.Count];
                        _palm.gameObject.SetActive(true);
                    }
                    else _palm.gameObject.SetActive(false);

                    // Burst on the attacker where the palm lands.
                    if (elapsed >= ImpactDelaySeconds && attackerOk)
                    {
                        var rect = _hit.rectTransform;
                        rect.localPosition = _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(BodyPoint));
                        rect.localRotation = Quaternion.identity;
                        rect.sizeDelta = Vector2.one * CellWidth(attacker) * .85f;
                        _hit.sprite = HitFrames[Mathf.Min(HitFrames.Count - 1,
                            Mathf.FloorToInt((elapsed - ImpactDelaySeconds) * HitFramesPerSecond))];
                        _hit.gameObject.SetActive(true);
                    }
                    else _hit.gameObject.SetActive(false);
                    yield return null;
                }
            }
            finally
            {
                if (generation == _generation) { HideAll(); _play = null; }
            }
        }

        private float CellWidth(TileTextView view) => Vector3.Distance(
            _root.InverseTransformPoint(view.GetVisualNormalizedWorldPosition(Vector2.zero)),
            _root.InverseTransformPoint(view.GetVisualNormalizedWorldPosition(Vector2.right)));

        private void PlaceOnCell(RectTransform rect, TileTextView view, float scale)
        {
            var lowerLeft = _root.InverseTransformPoint(view.GetVisualNormalizedWorldPosition(Vector2.zero));
            var upperRight = _root.InverseTransformPoint(view.GetVisualNormalizedWorldPosition(Vector2.one));
            rect.localPosition = (lowerLeft + upperRight) * .5f;
            rect.localRotation = Quaternion.identity;
            rect.sizeDelta = new Vector2(Mathf.Abs(upperRight.x - lowerLeft.x), Mathf.Abs(upperRight.y - lowerLeft.y)) * scale;
        }

        private bool EnsureOverlay(TileTextView view)
        {
            var canvas = view.GetVisualRootCanvas();
            if (canvas == null) return false;
            if (_root != null)
            {
                if (_root.parent != canvas.transform) _root.SetParent(canvas.transform, false);
                return true;
            }
            var rootObject = new GameObject("ReboundingQiVfx", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>();
            effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4906;
            var group = rootObject.GetComponent<CanvasGroup>();
            group.interactable = false; group.blocksRaycasts = false;
            _shield = CreateImage("ReboundingQiShield");
            _palm = CreateImage("ReboundingQiPalm");
            _hit = CreateImage("ReboundingQiHit");
            return true;
        }

        private Image CreateImage(string name)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(_root, false);
            image.rectTransform.pivot = Vector2.one * .5f;
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.gameObject.SetActive(false);
            return image;
        }

        private void HideAll()
        {
            if (_shield != null) _shield.gameObject.SetActive(false);
            if (_palm != null) _palm.gameObject.SetActive(false);
            if (_hit != null) _hit.gameObject.SetActive(false);
        }

        internal void Cancel()
        {
            _generation++;
            if (_play != null) StopCoroutine(_play);
            _play = null;
            HideAll();
        }

        private void OnDisable() => Cancel();
        private void OnDestroy()
        {
            Cancel();
            if (_root != null) Destroy(_root.gameObject);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => s_shield = s_palm = s_hit = null;
    }
}
