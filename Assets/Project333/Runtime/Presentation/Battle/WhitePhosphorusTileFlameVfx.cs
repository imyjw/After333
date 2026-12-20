using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Persistent looping small-flame overlay shown on each tile currently affected by
    /// WhitePhosphorusGrenade. Sized strictly to the tile anchor (independent of occupant size)
    /// and placed below occupants so units/buildings remain unobstructed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WhitePhosphorusTileFlameVfx : MonoBehaviour
    {
        public const string SheetResourcePath = "Project333/Presentation/WhitePhosphorusGrenade/WhitePhosphorusTileFlameSheet";
        public const int FrameCount = 6;
        public const float FramesPerSecond = 10f;
        private const int FlameSortingOrder = 242; // Above tiles & biochemical gas (240), below occupants (250) and stat bars.
        private const float FadeInSeconds = 0.25f;
        private const float FadeOutSeconds = 0.35f;

        private readonly Dictionary<TileView, Patch> _patches = new Dictionary<TileView, Patch>();
        private IReadOnlyList<Sprite> _frames;

        public static IReadOnlyList<Sprite> FlameFrames =>
            SangunClawSlashVfx.GetFrames(SheetResourcePath, FrameCount);

        private sealed class Patch
        {
            public RectTransform Root;
            public Image Image;
            public float Visibility;
            public int FrameOffset;
            public int Count;
            public int Triggers;
            public float Pulse;
            public bool Seen;
            public bool HasRenderedState;
            public int LastFrameIndex;
            public float LastAlpha;
        }

        internal int VisualWriteCount { get; private set; }

        public static int CountAt(BattleState state, TileView tile, out int triggers)
        {
            triggers = 0;
            if (state == null || state.IsEnded || tile == null) return 0;
            var count = 0;
            foreach (var effect in state.PersistentEffects)
            {
                if (effect == null ||
                    effect.IsExpired ||
                    effect.RemainingTriggers <= 0 ||
                    effect.EffectId != WhitePhosphorusGrenadeRules.EffectId)
                {
                    continue;
                }

                var owner = effect.TargetsOwnerBoard ? effect.OwnerId : state.GetOpponent(effect.OwnerId).Id;
                if (owner != tile.OwnerId ||
                    !WhitePhosphorusGrenadeRules.ContainsColumn(effect.TargetStartColumn, tile.Coord.Column))
                {
                    continue;
                }

                count++;
                triggers += effect.RemainingTriggers;
            }

            return count;
        }

        public void Present(BattleState state, TileView[] playerTiles, TileView[] opponentTiles)
        {
            foreach (var patch in _patches.Values) patch.Seen = false;
            Sync(state, playerTiles);
            Sync(state, opponentTiles);
            foreach (var patch in _patches.Values)
            {
                if (!patch.Seen)
                {
                    patch.Count = 0;
                    patch.Triggers = 0;
                }
            }
        }

        private void Sync(BattleState state, TileView[] tiles)
        {
            if (tiles == null) return;
            foreach (var tile in tiles)
            {
                if (tile == null) continue;
                var count = CountAt(state, tile, out var triggers);
                if (!_patches.TryGetValue(tile, out var patch))
                {
                    if (count == 0) continue;
                    var anchor = tile.GetComponent<TileTextView>()?.ActiveEffectButtonAnchor;
                    if (anchor == null) anchor = tile.transform as RectTransform;
                    if (anchor == null) continue;
                    if (_frames == null || _frames.Count != FrameCount) _frames = FlameFrames;
                    if (_frames == null || _frames.Count != FrameCount) continue;
                    patch = CreatePatch(anchor, tile);
                    _patches.Add(tile, patch);
                }

                patch.Seen = true;
                if (count > 0 && patch.Count == count && triggers < patch.Triggers) patch.Pulse = 1f;
                patch.Count = count;
                patch.Triggers = triggers;
                if (count > 0)
                {
                    patch.Root.gameObject.SetActive(true);
                }
            }
        }

        private Patch CreatePatch(RectTransform anchor, TileView tile)
        {
            var root = new GameObject("WhitePhosphorusTileFlame", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            root.transform.SetParent(anchor, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var canvas = root.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = FlameSortingOrder;

            var group = root.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var imageObject = new GameObject("FlameSprite", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(rect, false);
            var imageRect = (RectTransform)imageObject.transform;
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = imageRect.offsetMax = Vector2.zero;

            var image = imageObject.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.sprite = _frames[0];
            image.color = new Color(1f, 1f, 1f, 0f);

            var frameOffset = ((tile.Coord.Column * 2) + (tile.Coord.Row * 3) + (int)tile.OwnerId) % FrameCount;
            return new Patch
            {
                Root = rect,
                Image = image,
                FrameOffset = frameOffset < 0 ? 0 : frameOffset
            };
        }

        private void LateUpdate() => Animate(Time.unscaledTime, Time.unscaledDeltaTime);

        private void Animate(float time, float delta)
        {
            if (_patches.Count == 0) return;
            if (_frames == null || _frames.Count != FrameCount) _frames = FlameFrames;
            if (_frames == null || _frames.Count != FrameCount) return;

            var baseFrame = Mathf.FloorToInt(time * FramesPerSecond);
            foreach (var patch in _patches.Values)
            {
                if (patch.Root == null || patch.Image == null) continue;
                var targetVisibility = patch.Count > 0 ? 1f : 0f;
                var fadeDuration = patch.Count > 0 ? FadeInSeconds : FadeOutSeconds;
                patch.Visibility = Mathf.MoveTowards(patch.Visibility, targetVisibility, delta / fadeDuration);
                patch.Pulse = Mathf.MoveTowards(patch.Pulse, 0f, delta * 2.5f);

                if (patch.Visibility <= 0f)
                {
                    if (patch.Root.gameObject.activeSelf) patch.Root.gameObject.SetActive(false);
                    patch.HasRenderedState = false;
                    continue;
                }

                var frameIndex = (baseFrame + patch.FrameOffset) % FrameCount;
                if (frameIndex < 0) frameIndex += FrameCount;
                var baseAlpha = patch.Count > 1 ? 0.96f : 0.88f;
                var alpha = Mathf.Clamp01(baseAlpha + patch.Pulse * 0.12f) * patch.Visibility;

                var frameChanged = !patch.HasRenderedState || patch.LastFrameIndex != frameIndex;
                var alphaChanged = !patch.HasRenderedState || !Mathf.Approximately(patch.LastAlpha, alpha);
                if (!frameChanged && !alphaChanged)
                {
                    continue;
                }

                if (frameChanged)
                {
                    var nextSprite = _frames[frameIndex];
                    if (patch.Image.sprite != nextSprite) patch.Image.sprite = nextSprite;
                }

                if (alphaChanged)
                {
                    var nextColor = new Color(1f, 1f, 1f, alpha);
                    if (patch.Image.color != nextColor) patch.Image.color = nextColor;
                }

                patch.HasRenderedState = true;
                patch.LastFrameIndex = frameIndex;
                patch.LastAlpha = alpha;
                VisualWriteCount++;
            }
        }

        private void OnDisable()
        {
            foreach (var patch in _patches.Values)
            {
                patch.Count = 0;
                patch.Triggers = 0;
                patch.Visibility = 0f;
                patch.Pulse = 0f;
                patch.HasRenderedState = false;
                if (patch.Root != null) patch.Root.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            foreach (var patch in _patches.Values)
            {
                if (patch.Root != null)
                {
                    if (UnityEngine.Application.isPlaying) Destroy(patch.Root.gameObject);
                    else DestroyImmediate(patch.Root.gameObject);
                }
            }

            _patches.Clear();
        }
    }
}
