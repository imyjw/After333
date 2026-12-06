using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Attack slash VFX for units whose art was redrawn 1.5x larger inside its 512 cells, so the slash no longer fits
    // the cell and was split into its own AttackEffect.png (user art 2026-12-01: 프로스트, 크라켄).
    // The effect cell has Frost/Kraken's visual cell size, starts on a given Attack frame, sits at a measured pixel
    // offset (forward = towards the target) and follows the attacker while its Attack clip plays. Purely visual.
    [DisallowMultipleComponent]
    public sealed class SplitAttackEffectVfx : MonoBehaviour
    {
        public sealed class Spec
        {
            public Spec(string cardId, string resourcePath, int frameCount, int firstAttackFrame,
                float forwardPixels, float upPixels, float frameRate = 12f)
            {
                CardId = cardId;
                ResourcePath = resourcePath;
                FrameCount = frameCount;
                FirstAttackFrame = firstAttackFrame;
                ForwardPixels = forwardPixels;
                UpPixels = upPixels;
                FrameRate = frameRate;
            }

            public string CardId { get; }
            public string ResourcePath { get; }
            public int FrameCount { get; }
            // 0-indexed Attack clip frame on which effect frame 1 appears.
            public int FirstAttackFrame { get; }
            // Offset of the effect cell from the attacker's 512 cell, in source pixels (y up).
            public float ForwardPixels { get; }
            public float UpPixels { get; }
            public float FrameRate { get; }
            public float WindupDuration => FirstAttackFrame / FrameRate;
            public float EffectDuration => FrameCount / FrameRate;

            // Effect cell centre relative to the attacker's visual centre, in cells.
            public Vector2 GetCenterOffsetFraction(float facing)
            {
                return new Vector2((facing >= 0f ? 1f : -1f) * ForwardPixels / 512f, UpPixels / 512f);
            }
        }

        private const int OverlaySortingOrder = 4906;

        private static readonly Spec[] s_specs =
        {
            FrostPresentationAssets.AttackEffect,
            KrakenPresentationAssets.AttackEffect,
        };

        private static readonly Dictionary<string, Sprite[]> s_frames = new Dictionary<string, Sprite[]>(StringComparer.Ordinal);

        private RectTransform _root;
        private readonly Image[] _effects = new Image[2];
        private readonly Coroutine[] _strikes = new Coroutine[2];
        private readonly int[] _generations = new int[2];

        public static bool TryGetSpec(string cardId, out Spec spec)
        {
            foreach (var candidate in s_specs)
            {
                if (string.Equals(candidate.CardId, cardId, StringComparison.Ordinal))
                {
                    spec = candidate;
                    return true;
                }
            }

            spec = null;
            return false;
        }

        public static IReadOnlyList<Sprite> GetFrames(Spec spec)
        {
            if (spec == null)
            {
                return Array.Empty<Sprite>();
            }

            if (!s_frames.TryGetValue(spec.ResourcePath, out var frames))
            {
                frames = LoadSortedFrames(spec.ResourcePath);
                if (frames.Length == 0)
                {
                    return frames;
                }

                s_frames[spec.ResourcePath] = frames;
            }

            return frames;
        }

        public static void ClearCacheForTests()
        {
            s_frames.Clear();
        }

        public void PlayStrike(Spec spec, TileTextView attacker, TileTextView target, bool counterattack = false)
        {
            var slot = counterattack ? 1 : 0;
            CancelSlot(slot);
            if (spec == null || !isActiveAndEnabled || attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled)
            {
                return;
            }

            var frames = GetFrames(spec);
            if (frames.Count < spec.FrameCount || !EnsureOverlay(attacker))
            {
                return;
            }

            var attackerCenter = (Vector2)_root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(new Vector2(0.5f, 0.5f)));
            var targetCenter = (Vector2)_root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            var facing = targetCenter.x >= attackerCenter.x ? 1f : -1f;
            _strikes[slot] = StartCoroutine(Strike(slot, spec, frames, attacker, facing, _generations[slot]));
        }

        internal void Cancel()
        {
            CancelSlot(0);
            CancelSlot(1);
        }

        private void CancelSlot(int slot)
        {
            _generations[slot]++;
            if (_strikes[slot] != null)
            {
                StopCoroutine(_strikes[slot]);
                _strikes[slot] = null;
            }

            if (_effects[slot] != null)
            {
                _effects[slot].gameObject.SetActive(false);
            }
        }

        private IEnumerator Strike(int slot, Spec spec, IReadOnlyList<Sprite> frames, TileTextView attacker,
            float facing, int generation)
        {
            var effect = _effects[slot];
            var startedAt = Time.unscaledTime;
            var windup = spec.WindupDuration;
            var endAt = windup + spec.EffectDuration;
            var offset = spec.GetCenterOffsetFraction(facing);

            try
            {
                while (true)
                {
                    if (generation != _generations[slot])
                    {
                        yield break;
                    }

                    if (attacker == null || !attacker.isActiveAndEnabled || _root == null || effect == null)
                    {
                        break;
                    }

                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= endAt)
                    {
                        break;
                    }

                    if (elapsed < windup)
                    {
                        effect.gameObject.SetActive(false);
                        yield return null;
                        continue;
                    }

                    // Follow the attacker's visual each frame like the Attack sprite the effect was cut from.
                    var p0 = (Vector2)_root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero));
                    var p1 = (Vector2)_root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right));
                    var cellSide = Vector2.Distance(p0, p1);
                    if (cellSide < 1f)
                    {
                        effect.gameObject.SetActive(false);
                        yield return null;
                        continue;
                    }

                    var center = (Vector2)_root.InverseTransformPoint(
                        attacker.GetVisualNormalizedWorldPosition(new Vector2(0.5f, 0.5f)));
                    var frameIndex = Mathf.Clamp(
                        Mathf.FloorToInt((elapsed - windup) * spec.FrameRate),
                        0,
                        frames.Count - 1);
                    effect.rectTransform.sizeDelta = new Vector2(cellSide, cellSide);
                    effect.rectTransform.localPosition = center + offset * cellSide;
                    effect.rectTransform.localScale = new Vector3(facing, 1f, 1f);
                    effect.sprite = frames[frameIndex];
                    effect.gameObject.SetActive(true);
                    yield return null;
                }
            }
            finally
            {
                if (generation == _generations[slot])
                {
                    if (effect != null)
                    {
                        effect.gameObject.SetActive(false);
                    }

                    _strikes[slot] = null;
                }
            }
        }

        private bool EnsureOverlay(TileTextView attacker)
        {
            var canvas = attacker.GetVisualRootCanvas();
            if (canvas == null)
            {
                return false;
            }

            if (_root != null)
            {
                if (_root.parent != canvas.transform)
                {
                    _root.SetParent(canvas.transform, false);
                    var rebound = _root.GetComponent<Canvas>();
                    rebound.overrideSorting = true;
                    rebound.sortingOrder = OverlaySortingOrder;
                }

                return true;
            }

            var rootObject = new GameObject(
                "SplitAttackEffectOverlay",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;
            var effectCanvas = rootObject.GetComponent<Canvas>();
            effectCanvas.overrideSorting = true;
            effectCanvas.sortingOrder = OverlaySortingOrder;
            var group = rootObject.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            _effects[0] = CreateImage("SplitAttackEffectPrimary");
            _effects[1] = CreateImage("SplitAttackEffectCounter");
            return true;
        }

        private Image CreateImage(string objectName)
        {
            var image = new GameObject(objectName, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(_root, false);
            image.rectTransform.pivot = Vector2.one * 0.5f;
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.gameObject.SetActive(false);
            return image;
        }

        private static Sprite[] LoadSortedFrames(string resourcePath)
        {
            var sprites = Resources.LoadAll<Sprite>(resourcePath);
            if (sprites == null || sprites.Length == 0)
            {
                return Array.Empty<Sprite>();
            }

            Array.Sort(sprites, CompareSpriteFrameName);
            return sprites;
        }

        private static int CompareSpriteFrameName(Sprite a, Sprite b)
        {
            var nameA = a != null ? a.name : string.Empty;
            var nameB = b != null ? b.name : string.Empty;
            var indexA = ParseTrailingIndex(nameA);
            var indexB = ParseTrailingIndex(nameB);
            if (indexA != indexB)
            {
                return indexA.CompareTo(indexB);
            }

            return string.Compare(nameA, nameB, StringComparison.Ordinal);
        }

        private static int ParseTrailingIndex(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName))
            {
                return int.MaxValue;
            }

            var separator = spriteName.LastIndexOf('_');
            if (separator >= 0 && separator + 1 < spriteName.Length &&
                int.TryParse(spriteName.Substring(separator + 1), out var parsed))
            {
                return parsed;
            }

            return int.MaxValue;
        }

        private void OnDisable()
        {
            Cancel();
        }

        private void OnDestroy()
        {
            Cancel();
            if (_root != null)
            {
                Destroy(_root.gameObject);
                _root = null;
            }
        }
    }
}
