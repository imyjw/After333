using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Presentation only (user 2026-12-19, CC-20261218-16): between its turn-start triggers a Firewall leaves
    // low, faint embers on every tile of its row, empty tiles included, so the row stays readable on the board.
    // Reuses the FlameWall frames; one pooled patch per tile, under occupants, never blocking touches.
    // Hidden while the full Firewall wall plays on that row. No trigger-count badge (user decision).
    public sealed class FirewallRowEmberVfx : MonoBehaviour
    {
        internal const int EmberSortingOrder = 241; // Above tiles and biochemical gas (240), below white phosphorus (242) and occupants (250).
        public const int EmbersPerTile = 3;
        public const float EmberCellHeightRatio = 0.42f; // The 512px cell's narrow flame stands about 1/3 of the tile.
        internal const float BaseAlpha = 0.34f;
        internal const float ExtraFirewallAlpha = 0.08f; // Per additional Firewall on the same row, up to two.
        private const float FramesPerSecond = 6f;
        private const float FadeInSeconds = 0.3f;
        private const float FadeOutSeconds = 0.35f;
        private static readonly float[] EmberColumns = { 0.24f, 0.5f, 0.76f };
        private static readonly float[] EmberScales = { 0.82f, 1f, 0.88f };

        private readonly Dictionary<TileView, Patch> _patches = new Dictionary<TileView, Patch>();
        private Sprite[] _frames;

        private sealed class Patch
        {
            public RectTransform Root;
            public Image[] Embers;
            public TileView Tile;
            public float Visibility;
            public int FrameOffset;
            public int Count;
            public bool Seen;
            public bool HasRenderedState;
            public bool IsCleared;
            public int LastBaseFrame;
            public float LastHeight;
            public float LastAlpha;
        }

        internal int EmberVisualWriteCount { get; private set; }

        // How many live Firewalls currently cover this tile's row (0 when none).
        public static int CountAt(BattleState state, TileView tile)
        {
            if (state == null || state.IsEnded || tile == null) return 0;
            var count = 0;
            foreach (var effect in state.PersistentEffects)
            {
                if (effect == null || effect.IsExpired || effect.RemainingTriggers <= 0 ||
                    !string.Equals(effect.EffectId, FirewallRules.EffectId, StringComparison.Ordinal)) continue;
                var owner = effect.TargetsOwnerBoard ? effect.OwnerId : state.GetOpponent(effect.OwnerId).Id;
                if (owner == tile.OwnerId && effect.TargetRow == tile.Coord.Row) count++;
            }
            return count;
        }

        public bool IsShowing(TileView tile) =>
            tile != null && _patches.TryGetValue(tile, out var patch) && patch.Root != null &&
            patch.Root.gameObject.activeInHierarchy && patch.Visibility > 0f;

        public int PatchCount => _patches.Count;

        public void Present(BattleState state, TileView[] playerTiles, TileView[] opponentTiles)
        {
            foreach (var patch in _patches.Values) patch.Seen = false;
            Sync(state, playerTiles);
            Sync(state, opponentTiles);
            foreach (var patch in _patches.Values)
                if (!patch.Seen) patch.Count = 0;
        }

        private void Sync(BattleState state, TileView[] tiles)
        {
            if (tiles == null) return;
            foreach (var tile in tiles)
            {
                if (tile == null) continue;
                var count = CountAt(state, tile);
                if (!_patches.TryGetValue(tile, out var patch))
                {
                    if (count == 0 || !EnsureFrames()) continue;
                    var anchor = tile.GetComponent<TileTextView>()?.ActiveEffectButtonAnchor;
                    if (anchor == null) anchor = tile.transform as RectTransform;
                    if (anchor == null) continue;
                    patch = CreatePatch(anchor, tile);
                    _patches.Add(tile, patch);
                }
                patch.Seen = true;
                patch.Count = count;
                if (count > 0) patch.Root.gameObject.SetActive(true);
            }
        }

        private bool EnsureFrames()
        {
            if (_frames != null && _frames.Length == FirewallVfx.FrameCount) return true;
            _frames = Resources.LoadAll<Sprite>(FirewallVfx.FramesResourcePath);
            Array.Sort(_frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            return _frames.Length == FirewallVfx.FrameCount;
        }

        private Patch CreatePatch(RectTransform anchor, TileView tile)
        {
            var root = new GameObject("FirewallRowEmbers", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            root.transform.SetParent(anchor, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var canvas = root.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = EmberSortingOrder;
            var group = root.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var patch = new Patch
            {
                Root = rect,
                Tile = tile,
                Embers = new Image[EmbersPerTile],
                FrameOffset = (tile.Coord.Column * 5 + tile.Coord.Row * 3 + (int)tile.OwnerId * 7) % FirewallVfx.FrameCount,
            };
            for (var i = 0; i < EmbersPerTile; i++)
            {
                var ember = new GameObject("Ember" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                ember.rectTransform.SetParent(rect, false);
                ember.raycastTarget = false;
                ember.preserveAspect = true;
                ember.sprite = _frames[0];
                ember.color = new Color(1f, 1f, 1f, 0f);
                var emberRect = ember.rectTransform;
                emberRect.anchorMin = emberRect.anchorMax = new Vector2(EmberColumns[i], 0f);
                emberRect.pivot = FirewallVfx.OriginPoint;
                patch.Embers[i] = ember;
            }
            root.SetActive(false);
            return patch;
        }

        private void LateUpdate() => Animate(Time.unscaledTime, Time.unscaledDeltaTime);

        private void Animate(float time, float delta)
        {
            if (_patches.Count == 0 || !EnsureFrames()) return;
            var baseFrame = Mathf.FloorToInt(time * FramesPerSecond);
            foreach (var patch in _patches.Values)
            {
                if (patch.Root == null) continue;
                // The full wall already burns there during a trigger or the cast; do not stack flames.
                var wallPlaying = patch.Tile != null && FirewallVfx.IsPlayingRow(patch.Tile.OwnerId, patch.Tile.Coord.Row);
                var target = patch.Count > 0 && !wallPlaying ? 1f : 0f;
                var fade = target > 0f ? FadeInSeconds : FadeOutSeconds;
                patch.Visibility = wallPlaying ? 0f : Mathf.MoveTowards(patch.Visibility, target, delta / fade);
                if (patch.Visibility <= 0f)
                {
                    // Expired: release the patch. Wall playing: keep it ready to fade back in afterwards.
                    if (patch.Count <= 0 && patch.Root.gameObject.activeSelf) patch.Root.gameObject.SetActive(false);
                    if (!patch.IsCleared)
                    {
                        var clear = new Color(1f, 1f, 1f, 0f);
                        foreach (var ember in patch.Embers)
                        {
                            if (ember.color != clear) ember.color = clear;
                        }
                        patch.IsCleared = true;
                        patch.HasRenderedState = false;
                    }
                    continue;
                }

                var height = patch.Root.rect.height;
                var alpha = (BaseAlpha + Mathf.Min(2, Mathf.Max(0, patch.Count - 1)) * ExtraFirewallAlpha) * patch.Visibility;
                var frameChanged = !patch.HasRenderedState || patch.LastBaseFrame != baseFrame;
                var heightChanged = !patch.HasRenderedState || !Mathf.Approximately(patch.LastHeight, height);
                var alphaChanged = !patch.HasRenderedState || !Mathf.Approximately(patch.LastAlpha, alpha);
                if (!frameChanged && !heightChanged && !alphaChanged)
                {
                    continue;
                }

                var cell = height * EmberCellHeightRatio;
                var anchoredPos = new Vector2(0f, height * 0.04f);
                var color = new Color(1f, 1f, 1f, alpha);
                for (var i = 0; i < patch.Embers.Length; i++)
                {
                    var ember = patch.Embers[i];
                    if (frameChanged)
                    {
                        var frame = (baseFrame + patch.FrameOffset + i * 5) % FirewallVfx.FrameCount;
                        var nextSprite = _frames[frame < 0 ? frame + FirewallVfx.FrameCount : frame];
                        if (ember.sprite != nextSprite) ember.sprite = nextSprite;
                    }
                    if (heightChanged)
                    {
                        ember.rectTransform.sizeDelta = Vector2.one * (cell * EmberScales[i]);
                        ember.rectTransform.anchoredPosition = anchoredPos;
                    }
                    if (alphaChanged && ember.color != color)
                    {
                        ember.color = color;
                    }
                }

                patch.HasRenderedState = true;
                patch.IsCleared = false;
                patch.LastBaseFrame = baseFrame;
                patch.LastHeight = height;
                patch.LastAlpha = alpha;
                EmberVisualWriteCount++;
            }
        }

        private void OnDisable()
        {
            foreach (var patch in _patches.Values)
            {
                patch.Count = 0;
                patch.Visibility = 0f;
                patch.HasRenderedState = false;
                patch.IsCleared = false;
                if (patch.Root != null) patch.Root.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            foreach (var patch in _patches.Values)
            {
                if (patch.Root == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(patch.Root.gameObject);
                else DestroyImmediate(patch.Root.gameObject);
            }
            _patches.Clear();
        }
    }
}
