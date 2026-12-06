using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // 트랩-미러 필드 activation: a mirror appears in front of the attacked unit, the attacker's blue beam
    // strikes it and is reflected back into the attacker. Presentation only; the gateway already canceled
    // the attack and applied the magic damage (shown by the ordinary popup at ImpactDelaySeconds).
    [DisallowMultipleComponent]
    internal sealed class MirrorFieldVfx : MonoBehaviour
    {
        internal const string CardId = "TrapMirrorField";
        internal const string ResourceFolder = "Project333/Presentation/MirrorField/";
        internal const float AppearDuration = 3f / 12f;                    // mirror frames 0-2
        internal const float IncomingStart = AppearDuration;
        internal const float BeamGrowDuration = .12f;
        internal const float ReflectAt = .5f;                             // mirror flash (frame 5)
        internal const float ReflectedGrowDuration = .18f;
        internal const float ImpactDelaySeconds = .75f;
        internal const float HitFramesPerSecond = 14f;
        internal const int HitFrameCount = 4;
        internal const float TotalDuration = ImpactDelaySeconds + HitFrameCount / HitFramesPerSecond;
        // Glass centre on the 512 unit cell (native 50,46 of 64), drawn on the cell's right (facing) side.
        internal static readonly Vector2 GlassPoint = new Vector2(50.5f / 64f, 1f - 46.5f / 64f);
        private static readonly Vector2 BodyPoint = new Vector2(.5f, .4f);

        private static Sprite[] s_mirror, s_beam, s_hit;
        private RectTransform _root;
        private Image _mirror, _incoming, _reflected, _hit;
        private Coroutine _play;
        private int _generation;

        internal static IReadOnlyList<Sprite> MirrorFrames => Load(ref s_mirror, "Mirror");
        internal static IReadOnlyList<Sprite> BeamFrames => Load(ref s_beam, "Beam");
        internal static IReadOnlyList<Sprite> HitFrames => Load(ref s_hit, "Hit");

        private static Sprite[] Load(ref Sprite[] cache, string name)
        {
            if (cache != null) return cache;
            cache = Resources.LoadAll<Sprite>(ResourceFolder + name);
            Array.Sort(cache, (a, b) => string.CompareOrdinal(a.name, b.name));
            return cache;
        }

        // Mirror sheet frame for a given time: appear, shimmer, flash on reflection, crack, shatter.
        internal static int MirrorFrameAt(float elapsed)
        {
            if (elapsed < AppearDuration) return Mathf.Clamp(Mathf.FloorToInt(elapsed * 12f), 0, 2);
            if (elapsed >= ReflectAt && elapsed < ReflectAt + .1f) return 5;
            if (elapsed < ImpactDelaySeconds) return 3 + Mathf.FloorToInt(elapsed * 8f) % 2;
            if (elapsed < ImpactDelaySeconds + .12f) return 6;
            if (elapsed < ImpactDelaySeconds + .24f) return 7;
            return -1;
        }

        /// <summary>Starts the effect and returns its total duration (0 when it cannot play).</summary>
        internal float Play(TileTextView defender, string defenderRuntimeId, TileTextView attacker, string attackerRuntimeId)
        {
            Cancel();
            if (!isActiveAndEnabled || defender == null || attacker == null ||
                !defender.isActiveAndEnabled || !attacker.isActiveAndEnabled ||
                (!string.IsNullOrEmpty(defenderRuntimeId) && defender.VisualRuntimeId != defenderRuntimeId) ||
                (!string.IsNullOrEmpty(attackerRuntimeId) && attacker.VisualRuntimeId != attackerRuntimeId) ||
                MirrorFrames.Count == 0 || BeamFrames.Count == 0 || HitFrames.Count == 0 ||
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
                    var attackerPoint = attackerOk ? _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(BodyPoint)) : Vector3.zero;
                    // The mirror stands on the side facing the attacker.
                    var faceLeft = defenderOk && attackerOk &&
                        attackerPoint.x < _root.InverseTransformPoint(defender.GetVisualNormalizedWorldPosition(BodyPoint)).x;
                    var glass = defenderOk ? _root.InverseTransformPoint(defender.GetVisualNormalizedWorldPosition(
                        faceLeft ? new Vector2(1f - GlassPoint.x, GlassPoint.y) : GlassPoint)) : Vector3.zero;
                    var cell = defenderOk ? CellWidth(defender) : 0f;

                    var mirrorFrame = MirrorFrameAt(elapsed);
                    if (defenderOk && mirrorFrame >= 0)
                    {
                        PlaceOnCell(_mirror.rectTransform, defender);
                        _mirror.rectTransform.localScale = new Vector3(faceLeft ? -1f : 1f, 1f, 1f);
                        _mirror.sprite = MirrorFrames[Mathf.Min(mirrorFrame, MirrorFrames.Count - 1)];
                        _mirror.gameObject.SetActive(true);
                    }
                    else _mirror.gameObject.SetActive(false);

                    // Incoming beam: attacker -> mirror.
                    if (defenderOk && attackerOk && elapsed >= IncomingStart && elapsed < ReflectAt)
                        PlaceBeam(_incoming, attackerPoint, glass, Mathf.Clamp01((elapsed - IncomingStart) / BeamGrowDuration), cell, elapsed);
                    else _incoming.gameObject.SetActive(false);

                    // Reflected beam: mirror -> attacker.
                    if (defenderOk && attackerOk && elapsed >= ReflectAt && elapsed < ImpactDelaySeconds + .08f)
                        PlaceBeam(_reflected, glass, attackerPoint, Mathf.Clamp01((elapsed - ReflectAt) / ReflectedGrowDuration), cell * 1.2f, elapsed);
                    else _reflected.gameObject.SetActive(false);

                    if (attackerOk && elapsed >= ImpactDelaySeconds)
                    {
                        var rect = _hit.rectTransform;
                        rect.localPosition = attackerPoint;
                        rect.localRotation = Quaternion.identity;
                        rect.localScale = Vector3.one;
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

        private void PlaceBeam(Image beam, Vector3 from, Vector3 to, float grow, float cellWidth, float elapsed)
        {
            var delta = to - from;
            var rect = beam.rectTransform;
            rect.localPosition = from;
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(Mathf.Max(1f, delta.magnitude * grow), Mathf.Max(6f, cellWidth * .14f));
            beam.sprite = BeamFrames[Mathf.FloorToInt(elapsed * 20f) % BeamFrames.Count];
            beam.gameObject.SetActive(true);
        }

        private float CellWidth(TileTextView view) => Vector3.Distance(
            _root.InverseTransformPoint(view.GetVisualNormalizedWorldPosition(Vector2.zero)),
            _root.InverseTransformPoint(view.GetVisualNormalizedWorldPosition(Vector2.right)));

        private void PlaceOnCell(RectTransform rect, TileTextView view)
        {
            var lowerLeft = _root.InverseTransformPoint(view.GetVisualNormalizedWorldPosition(Vector2.zero));
            var upperRight = _root.InverseTransformPoint(view.GetVisualNormalizedWorldPosition(Vector2.one));
            rect.localPosition = (lowerLeft + upperRight) * .5f;
            rect.localRotation = Quaternion.identity;
            rect.sizeDelta = new Vector2(Mathf.Abs(upperRight.x - lowerLeft.x), Mathf.Abs(upperRight.y - lowerLeft.y));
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
            var rootObject = new GameObject("MirrorFieldVfx", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>();
            effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4906;
            var group = rootObject.GetComponent<CanvasGroup>();
            group.interactable = false; group.blocksRaycasts = false;
            _incoming = CreateImage("MirrorFieldIncomingBeam", new Vector2(0f, .5f), false);
            _reflected = CreateImage("MirrorFieldReflectedBeam", new Vector2(0f, .5f), false);
            _mirror = CreateImage("MirrorFieldMirror", Vector2.one * .5f, true);
            _hit = CreateImage("MirrorFieldHit", Vector2.one * .5f, true);
            return true;
        }

        private Image CreateImage(string name, Vector2 pivot, bool preserveAspect)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(_root, false);
            image.rectTransform.pivot = pivot;
            image.raycastTarget = false;
            image.preserveAspect = preserveAspect;
            image.gameObject.SetActive(false);
            return image;
        }

        private void HideAll()
        {
            if (_mirror != null) _mirror.gameObject.SetActive(false);
            if (_incoming != null) _incoming.gameObject.SetActive(false);
            if (_reflected != null) _reflected.gameObject.SetActive(false);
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
        private static void ResetCache() => s_mirror = s_beam = s_hit = null;
    }
}
