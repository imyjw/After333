using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // Shadow smoke for a hidden (Hiding) occupant. Reads the current occupant only; it never applies
    // or clears Hiding. Enter plays once when the occupant becomes hidden, Loop repeats while it stays
    // hidden, and Reveal plays once when the same occupant is revealed. Shown for both players' units.
    internal sealed class HidingStatusVfx : MonoBehaviour
    {
        internal const string ResourceFolder = "Project333/StatusEffects/Hiding/";
        internal const string OverlayImageName = "HidingShadowSmoke";
        internal const float FramesPerSecond = 12f;
        internal const float MaximumAlpha = .9f;

        private enum Phase { None, Enter, Loop, Reveal }

        private static readonly Color SmokeColor = new Color(1f, 1f, 1f, MaximumAlpha);
        private static Sprite[] s_enter, s_loop, s_reveal;
        private Image _image;
        private string _runtimeId;
        private Phase _phase;
        private float _phaseStartedAt;
        private bool _layoutCacheValid;
        private Sprite _cachedLayoutSprite;
        private Vector2 _cachedVisualRectSize;
        private Vector2 _cachedVisualPivot;
        private bool _cachedPreserveAspect;

        internal int VisualWriteCount { get; private set; }

        internal static IReadOnlyList<Sprite> EnterFrames => Load(ref s_enter, "Enter");
        internal static IReadOnlyList<Sprite> LoopFrames => Load(ref s_loop, "Loop");
        internal static IReadOnlyList<Sprite> RevealFrames => Load(ref s_reveal, "Reveal");

        private static Sprite[] Load(ref Sprite[] cache, string name)
        {
            if (cache != null) return cache;
            cache = Resources.LoadAll<Sprite>(ResourceFolder + name);
            Array.Sort(cache, (left, right) => string.CompareOrdinal(left.name, right.name));
            return cache;
        }

        // The tile calls this after its own visual synchronization (same contract as DrainedStatusVfx).
        internal void Refresh(OccupantState occupant, RectTransform visualRoot,
            Image visualImage, bool isVisualActive, bool isDeathPresentation)
        {
            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled || !isVisualActive ||
                isDeathPresentation || occupant == null || !occupant.IsAlive ||
                visualRoot == null || !visualRoot.gameObject.activeInHierarchy ||
                visualImage == null || !visualImage.isActiveAndEnabled || visualImage.sprite == null)
            {
                Cancel();
                return;
            }

            var now = Time.unscaledTime;
            var sameOccupant = string.Equals(_runtimeId, occupant.RuntimeId, StringComparison.Ordinal);
            if (occupant.IsHiding)
            {
                if (!sameOccupant || _phase == Phase.None || _phase == Phase.Reveal)
                    StartPhase(Phase.Enter, now);
            }
            else if (sameOccupant && (_phase == Phase.Enter || _phase == Phase.Loop))
            {
                StartPhase(Phase.Reveal, now);
            }
            else if (!sameOccupant || _phase != Phase.Reveal)
            {
                Cancel();
                return;
            }
            if (!sameOccupant) _layoutCacheValid = false;
            _runtimeId = occupant.RuntimeId;

            var frames = _phase == Phase.Enter ? EnterFrames : _phase == Phase.Loop ? LoopFrames : RevealFrames;
            if (frames.Count == 0) { Cancel(); return; }
            var index = Mathf.FloorToInt((now - _phaseStartedAt) * FramesPerSecond);
            if (index >= frames.Count)
            {
                if (_phase == Phase.Enter) { StartPhase(Phase.Loop, now); frames = LoopFrames; index = 0; }
                else if (_phase == Phase.Loop) index %= frames.Count;
                else { Cancel(); return; }
                if (frames.Count == 0) { Cancel(); return; }
            }

            EnsureImage(visualRoot);
            UpdateCellLayoutIfNeeded(visualImage);
            var wrote = false;
            if (_image.sprite != frames[index]) { _image.sprite = frames[index]; wrote = true; }
            if (_image.color != SmokeColor) { _image.color = SmokeColor; wrote = true; }
            if (!_image.enabled) { _image.enabled = true; wrote = true; }
            if (wrote) VisualWriteCount++;
        }

        internal void Cancel()
        {
            _runtimeId = null;
            _phase = Phase.None;
            _layoutCacheValid = false;
            if (_image != null && _image.enabled) _image.enabled = false;
        }

        private void StartPhase(Phase phase, float now)
        {
            _phase = phase;
            _phaseStartedAt = now;
        }

        private void EnsureImage(RectTransform visualRoot)
        {
            if (_image == null)
            {
                var overlay = new GameObject(OverlayImageName, typeof(RectTransform), typeof(Image));
                _image = overlay.GetComponent<Image>();
                _image.raycastTarget = false;
                _image.preserveAspect = false;
                _layoutCacheValid = false;
            }
            if (_image.rectTransform.parent != visualRoot)
            {
                _image.rectTransform.SetParent(visualRoot, false);
                _layoutCacheValid = false;
            }
            // Like the other status overlays: above the sprite, below the tile's stat children.
            if (_image.rectTransform.GetSiblingIndex() != 0)
                _image.rectTransform.SetAsFirstSibling();
        }

        private void UpdateCellLayoutIfNeeded(Image visualImage)
        {
            var sprite = visualImage.sprite;
            var rectSize = visualImage.rectTransform.rect.size;
            var pivot = visualImage.rectTransform.pivot;
            var preserveAspect = visualImage.preserveAspect;
            if (_layoutCacheValid &&
                _cachedLayoutSprite == sprite &&
                _cachedVisualRectSize == rectSize &&
                _cachedVisualPivot == pivot &&
                _cachedPreserveAspect == preserveAspect)
            {
                return;
            }

            _layoutCacheValid = true;
            _cachedLayoutSprite = sprite;
            _cachedVisualRectSize = rectSize;
            _cachedVisualPivot = pivot;
            _cachedPreserveAspect = preserveAspect;
            ApplyCellLayout(visualImage);
            VisualWriteCount++;
        }

        // The sheets are authored on the unit's own 512px cell (same ground line and centre),
        // so the overlay simply covers the drawn sprite cell.
        private void ApplyCellLayout(Image visualImage)
        {
            var drawRect = visualImage.GetPixelAdjustedRect();
            var spriteSize = visualImage.sprite.rect.size;
            if (visualImage.preserveAspect && spriteSize.x > 0f && spriteSize.y > 0f &&
                drawRect.width > 0f && drawRect.height > 0f)
            {
                var scale = Mathf.Min(drawRect.width / spriteSize.x, drawRect.height / spriteSize.y);
                var drawSize = spriteSize * scale;
                drawRect = new Rect(drawRect.center - drawSize * .5f, drawSize);
            }
            var rect = _image.rectTransform;
            var anchor = visualImage.rectTransform.pivot;
            var centerPivot = new Vector2(.5f, .5f);
            if (rect.anchorMin != anchor) rect.anchorMin = anchor;
            if (rect.anchorMax != anchor) rect.anchorMax = anchor;
            if (rect.pivot != centerPivot) rect.pivot = centerPivot;
            if (rect.anchoredPosition != drawRect.center) rect.anchoredPosition = drawRect.center;
            if (rect.sizeDelta != drawRect.size) rect.sizeDelta = drawRect.size;
            if (rect.localScale != Vector3.one) rect.localScale = Vector3.one;
            if (rect.localRotation != Quaternion.identity) rect.localRotation = Quaternion.identity;
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            if (_image == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(_image.gameObject);
            else DestroyImmediate(_image.gameObject);
            _image = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => s_enter = s_loop = s_reveal = null;
    }
}
