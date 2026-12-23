using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // 트랩-리턴 activation: the returned attacker plays its Attack clip, is wrapped in sky-blue mana
    // and then blinks away like a teleport. Presentation only; the gateway already returned the unit.
    [DisallowMultipleComponent]
    internal sealed class TrapReturnVfx : MonoBehaviour
    {
        internal const string CardId = "TrapReturn";
        internal const string ResourceFolder = "Project333/Presentation/TrapReturn/";
        internal const float FramesPerSecond = 12f;
        internal const float SurroundDuration = 6f / FramesPerSecond;
        internal const float VanishDuration = 6f / FramesPerSecond;
        internal const float FallbackAttackDuration = 0.4f;
        // Vanish frames 0-3: the body narrows into the pillar and is gone by the flash (frame 3).
        private static readonly float[] SqueezeX = { 0.6f, 0.35f, 0.15f, 0f };
        private static readonly Color ManaTint = new Color(0.55f, 1f, 1f, 1f);

        private static Sprite[] s_surround, s_vanish;
        private RectTransform _root;
        private Image _overlay;
        private Coroutine _play;
        private TileTextView _attacker;
        private int _generation;

        internal static IReadOnlyList<Sprite> SurroundFrames => Load(ref s_surround, "Surround");
        internal static IReadOnlyList<Sprite> VanishFrames => Load(ref s_vanish, "Vanish");

        private static Sprite[] Load(ref Sprite[] cache, string name)
        {
            if (cache != null) return cache;
            cache = Resources.LoadAll<Sprite>(ResourceFolder + name);
            Array.Sort(cache, (a, b) => string.CompareOrdinal(a.name, b.name));
            return cache;
        }

        internal static float EstimateDuration(TileTextView attacker) =>
            ResolveAttackDuration(attacker) + SurroundDuration + VanishDuration;

        private static float ResolveAttackDuration(TileTextView attacker)
        {
            var duration = attacker == null ? 0f : attacker.GetAttackAnimationDurationSeconds();
            return duration > 0.05f ? duration : FallbackAttackDuration;
        }

        /// <summary>Starts the sequence on the returned attacker and returns its total duration (0 when skipped).</summary>
        internal float Play(TileTextView attacker, string attackerRuntimeId)
        {
            Cancel();
            if (!isActiveAndEnabled || attacker == null || !attacker.isActiveAndEnabled ||
                (!string.IsNullOrEmpty(attackerRuntimeId) && attacker.VisualRuntimeId != attackerRuntimeId) ||
                !EnsureOverlay(attacker)) return 0f;
            var total = EstimateDuration(attacker);
            _attacker = attacker;
            _play = StartCoroutine(Sequence(attacker, attacker.VisualRuntimeId, _generation));
            return total;
        }

        private IEnumerator Sequence(TileTextView attacker, string runtimeId, int generation)
        {
            var surround = SurroundFrames;
            var vanish = VanishFrames;
            var visualRoot = attacker.OccupantVisualRoot;
            var visualImage = attacker.OccupantVisualImage;
            var baseScale = visualRoot != null ? visualRoot.localScale : Vector3.one;
            var completed = false;
            try
            {
                // 1) The attack is declared: the unit plays its Attack clip in place.
                attacker.PlayAttackAnimation();
                var attackEnd = Time.unscaledTime + ResolveAttackDuration(attacker);
                while (Time.unscaledTime < attackEnd)
                {
                    if (!IsCurrent(attacker, runtimeId, generation)) yield break;
                    yield return null;
                }
                // 2) Sky-blue mana wraps the unit.
                var startedAt = Time.unscaledTime;
                while (Time.unscaledTime - startedAt < SurroundDuration)
                {
                    if (!IsCurrent(attacker, runtimeId, generation)) yield break;
                    var t = (Time.unscaledTime - startedAt) / SurroundDuration;
                    if (visualImage != null) visualImage.color = Color.Lerp(Color.white, ManaTint, Mathf.Clamp01(t * 2f));
                    ShowFrame(attacker, surround, (Time.unscaledTime - startedAt) * FramesPerSecond);
                    yield return null;
                }
                // 3) Teleport: the body narrows into the light pillar and is gone at the flash.
                startedAt = Time.unscaledTime;
                while (Time.unscaledTime - startedAt < VanishDuration)
                {
                    if (!IsCurrent(attacker, runtimeId, generation)) yield break;
                    var frame = Mathf.FloorToInt((Time.unscaledTime - startedAt) * FramesPerSecond);
                    if (visualRoot != null)
                    {
                        var sx = frame < SqueezeX.Length ? SqueezeX[frame] : 0f;
                        visualRoot.localScale = new Vector3(baseScale.x * sx, baseScale.y * (1f + (1f - sx) * 0.25f), baseScale.z);
                    }
                    ShowFrame(attacker, vanish, (Time.unscaledTime - startedAt) * FramesPerSecond);
                    yield return null;
                }
                completed = true;   // stay hidden; the board refresh removes the returned unit
            }
            finally
            {
                if (_overlay != null) _overlay.gameObject.SetActive(false);
                if (!completed && generation == _generation) RestoreAttacker(attacker, visualRoot, visualImage, baseScale);
                if (generation == _generation) { _play = null; if (completed) _attacker = null; }
            }
        }

        private bool IsCurrent(TileTextView attacker, string runtimeId, int generation) =>
            generation == _generation && attacker != null && attacker.isActiveAndEnabled &&
            attacker.VisualRuntimeId == runtimeId;

        private void ShowFrame(TileTextView attacker, IReadOnlyList<Sprite> frames, float frameTime)
        {
            if (frames == null || frames.Count == 0) { _overlay.gameObject.SetActive(false); return; }
            var index = Mathf.Clamp(Mathf.FloorToInt(frameTime), 0, frames.Count - 1);
            // The sheets share the unit's 512px cell: cover the drawn cell exactly.
            var lowerLeft = _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero));
            var upperRight = _root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.one));
            var rect = _overlay.rectTransform;
            rect.localPosition = (lowerLeft + upperRight) * 0.5f;
            rect.sizeDelta = new Vector2(Mathf.Abs(upperRight.x - lowerLeft.x), Mathf.Abs(upperRight.y - lowerLeft.y));
            _overlay.sprite = frames[index];
            _overlay.gameObject.SetActive(true);
        }

        private static void RestoreAttacker(TileTextView attacker, RectTransform visualRoot, Image visualImage, Vector3 baseScale)
        {
            if (visualImage != null) visualImage.color = Color.white;
            if (visualRoot != null) visualRoot.localScale = baseScale;
            if (attacker != null)
            {
                attacker.RestoreVisualLayout();
                if (!attacker.IsDeathPresentation) attacker.RestorePassiveAnimation();
            }
        }

        private bool EnsureOverlay(TileTextView attacker)
        {
            var canvas = attacker.GetVisualRootCanvas();
            if (canvas == null) return false;
            if (_root != null)
            {
                if (_root.parent != canvas.transform) _root.SetParent(canvas.transform, false);
                return true;
            }
            var rootObject = new GameObject("TrapReturnVfx", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero; _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero; _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>();
            effectCanvas.overrideSorting = true; effectCanvas.sortingOrder = 4905;
            var group = rootObject.GetComponent<CanvasGroup>();
            group.interactable = false; group.blocksRaycasts = false;
            _overlay = new GameObject("TrapReturnMana", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _overlay.rectTransform.SetParent(_root, false);
            _overlay.rectTransform.pivot = Vector2.one * 0.5f;
            _overlay.raycastTarget = false;
            _overlay.preserveAspect = false;
            _overlay.gameObject.SetActive(false);
            return true;
        }

        internal void Cancel()
        {
            _generation++;
            if (_play != null) StopCoroutine(_play);
            _play = null;
            if (_overlay != null) _overlay.gameObject.SetActive(false);
            if (_attacker != null && _attacker.isActiveAndEnabled) _attacker.ResetCombatPresentation();
            _attacker = null;
        }

        private void OnDisable() => Cancel();
        private void OnDestroy()
        {
            Cancel();
            if (_root != null) Destroy(_root.gameObject);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => s_surround = s_vanish = null;
    }
}
