using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // 샐러맨더 attack VFX: renders Fire.png (5 frames at 12 fps, user art 2026-11-30) from the mouth,
    // starting with Attack.png frame 3 (0-indexed frame 2). Purely visual.
    [DisallowMultipleComponent]
    public sealed class SalamanderFireBreathVfx : MonoBehaviour
    {
        public const string CardId = "Salamander";
        public const string FireResourcePath = "Project333/Units/Salamander/Fire";
        public const int FrameCount = 5;
        public const float FrameRate = 12f;
        public const float WindupDuration = 2f / FrameRate;
        public const float BreathDuration = FrameCount / FrameRate;
        // Pixel anchors in 512 cells (x from the left, y from the top), user-specified 2026-11-30:
        // the open mouth in Attack.png frames 3-4 and the start (back tip) of the flame in Fire.png frames 1-2.
        public const float MouthX = 355f;
        public const float MouthYFromTop = 421f;
        public const float FlameOriginX = 0f;
        public const float FlameOriginYFromTop = 312f;
        // Offset of the flame cell's centre from the Salamander's centre, in cells, so the two anchors coincide.
        public const float HorizontalOffsetFraction = (MouthX - FlameOriginX) / 512f;
        public const float VerticalOffsetFraction = (FlameOriginYFromTop - MouthYFromTop) / 512f;
        // Fire.png's fully developed flame (frame 3, x 26..268) is centred at x 147 of its cell.
        public const float FlameBodyCenterFraction = HorizontalOffsetFraction + (147f - 256f) / 512f;
        // User 2026-11-30: stand a little closer to the target than "flame body exactly on the target".
        public const float ContactCloserFraction = 0.1f;
        public const float ContactStandoffFraction = FlameBodyCenterFraction - ContactCloserFraction;
        private const int OverlaySortingOrder = 4906;

        private static IReadOnlyList<Sprite> s_fireFrames;

        private RectTransform _root;
        private readonly Image[] _flames = new Image[2];
        private readonly Coroutine[] _strikes = new Coroutine[2];
        private readonly int[] _generations = new int[2];

        public static IReadOnlyList<Sprite> FireFrames
        {
            get
            {
                if (s_fireFrames == null)
                {
                    var loaded = LoadSortedFrames(FireResourcePath);
                    if (loaded.Length > 0)
                    {
                        s_fireFrames = loaded;
                    }
                    else
                    {
                        return Array.Empty<Sprite>();
                    }
                }

                return s_fireFrames;
            }
        }

        public static void ClearCacheForTests()
        {
            s_fireFrames = null;
        }

        public void PlayStrike(TileTextView attacker, TileTextView target, bool counterattack = false)
        {
            var slot = counterattack ? 1 : 0;
            CancelSlot(slot);
            if (!isActiveAndEnabled || attacker == null || target == null ||
                !attacker.isActiveAndEnabled || !target.isActiveAndEnabled)
            {
                return;
            }

            var frames = FireFrames;
            if (frames.Count < FrameCount || !EnsureOverlay(attacker))
            {
                return;
            }

            var attackerCenter = (Vector2)_root.InverseTransformPoint(
                attacker.GetVisualNormalizedWorldPosition(new Vector2(0.5f, 0.5f)));
            var targetCenter = (Vector2)_root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            var facing = targetCenter.x >= attackerCenter.x ? 1f : -1f;
            _strikes[slot] = StartCoroutine(Strike(slot, attacker, facing, _generations[slot]));
        }

        internal void Cancel()
        {
            CancelSlot(0);
            CancelSlot(1);
        }

        // Bug 2026-11-30: with the ordinary melee stop (almost on top of the target) the flame's main body
        // burned about half a cell beyond the target, like Piercing. Stop where that body lands on the target.
        internal static Vector3 GetMeleeContactPosition(TileTextView attacker, TileTextView target, Vector3 baseContact)
        {
            if (attacker == null || target == null) return baseContact;
            var facingVector = attacker.GetVisualNormalizedWorldPosition(Vector2.right) -
                               attacker.GetVisualNormalizedWorldPosition(Vector2.zero);
            return ResolveMeleeContactPosition(baseContact, target.GetVisualImpactWorldPosition(), facingVector.magnitude);
        }

        // Counterattack: the attacker approaches a countering Salamander and stops at the same standoff,
        // measured with the Salamander's own cell size (its flame scales with its visual cell).
        internal static Vector3 GetCounterMeleeContactPosition(TileTextView salamander, Vector3 baseContact)
        {
            if (salamander == null) return baseContact;
            var cellSide = (salamander.GetVisualNormalizedWorldPosition(Vector2.right) -
                            salamander.GetVisualNormalizedWorldPosition(Vector2.zero)).magnitude;
            return ResolveMeleeContactPosition(baseContact, salamander.GetVisualImpactWorldPosition(), cellSide);
        }

        // Pure geometry: only the facing-axis (x) coordinate moves, so the approach keeps its ground line.
        public static Vector3 ResolveMeleeContactPosition(Vector3 baseContact, Vector3 targetBody, float cellSide)
        {
            if (cellSide <= 0.0001f) return baseContact;
            var facing = targetBody.x >= baseContact.x ? 1f : -1f;
            return new Vector3(targetBody.x - facing * cellSide * ContactStandoffFraction, baseContact.y, baseContact.z);
        }

        private void CancelSlot(int slot)
        {
            _generations[slot]++;
            if (_strikes[slot] != null)
            {
                StopCoroutine(_strikes[slot]);
                _strikes[slot] = null;
            }

            if (_flames[slot] != null)
            {
                _flames[slot].gameObject.SetActive(false);
            }
        }

        private IEnumerator Strike(int slot, TileTextView attacker, float facing, int generation)
        {
            var frames = FireFrames;
            var flame = _flames[slot];
            var startedAt = Time.unscaledTime;
            var endAt = WindupDuration + BreathDuration;
            var placed = false;

            try
            {
                while (true)
                {
                    if (generation != _generations[slot])
                    {
                        yield break;
                    }

                    if (attacker == null || !attacker.isActiveAndEnabled || _root == null || flame == null)
                    {
                        break;
                    }

                    var elapsed = Time.unscaledTime - startedAt;
                    if (elapsed >= endAt)
                    {
                        break;
                    }

                    if (elapsed < WindupDuration)
                    {
                        flame.gameObject.SetActive(false);
                    }
                    else
                    {
                        var frameIndex = Mathf.Clamp(
                            Mathf.FloorToInt((elapsed - WindupDuration) * FrameRate),
                            0,
                            frames.Count - 1);
                        if (!placed)
                        {
                            // Place once at the mouth when the flame starts: the smoke tail must not follow the
                            // Salamander when it turns and runs back after its Attack clip ends.
                            var p0 = (Vector2)_root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.zero));
                            var p1 = (Vector2)_root.InverseTransformPoint(attacker.GetVisualNormalizedWorldPosition(Vector2.right));
                            var cellSide = Vector2.Distance(p0, p1);
                            if (cellSide < 1f)
                            {
                                flame.gameObject.SetActive(false);
                                yield return null;
                                continue;
                            }

                            var center = (Vector2)_root.InverseTransformPoint(
                                attacker.GetVisualNormalizedWorldPosition(new Vector2(0.5f, 0.5f)));
                            flame.rectTransform.sizeDelta = new Vector2(cellSide, cellSide);
                            flame.rectTransform.localPosition = center + new Vector2(
                                facing * cellSide * HorizontalOffsetFraction,
                                cellSide * VerticalOffsetFraction);
                            flame.rectTransform.localScale = new Vector3(facing, 1f, 1f);
                            placed = true;
                        }

                        flame.sprite = frames[frameIndex];
                        flame.gameObject.SetActive(true);
                    }

                    yield return null;
                }
            }
            finally
            {
                if (generation == _generations[slot])
                {
                    if (flame != null)
                    {
                        flame.gameObject.SetActive(false);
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
                "SalamanderFireBreathOverlay",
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
            _flames[0] = CreateImage("SalamanderFirePrimary");
            _flames[1] = CreateImage("SalamanderFireCounter");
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
