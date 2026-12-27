using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    // 폐관수련 on the Master: while training, the Master sits in meditation with closed eyes (replacing the
    // Idle pose), is shown darker, and green qi wavers around it. Reads the current occupant only; it never
    // applies or clears the state. Other motions (hit, attack, death) keep the ordinary sprite, darkened.
    internal sealed class ClosedDoorTrainingVfx : MonoBehaviour
    {
        internal const string ResourceFolder = "Project333/StatusEffects/ClosedDoorTraining/";
        internal const float AuraFramesPerSecond = 10f;
        internal static readonly Color Dim = new Color(.6f, .6f, .6f, 1f);
        private const string IdleTextureName = "Idle";

        private static Sprite[] s_meditate, s_aura;
        private Image _meditate, _aura, _dimmedImage;
        private string _runtimeId;
        private float _startedAt;
        private bool _layoutCacheValid;
        private Sprite _cachedLayoutSprite;
        private Vector2 _cachedVisualRectSize;
        private Vector2 _cachedVisualPivot;
        private bool _cachedPreserveAspect;

        internal int VisualWriteCount { get; private set; }

        internal static IReadOnlyList<Sprite> MeditateFrames => Load(ref s_meditate, "Meditate");
        internal static IReadOnlyList<Sprite> AuraFrames => Load(ref s_aura, "Aura");

        private static Sprite[] Load(ref Sprite[] cache, string name)
        {
            if (cache != null) return cache;
            cache = Resources.LoadAll<Sprite>(ResourceFolder + name);
            Array.Sort(cache, (a, b) => string.CompareOrdinal(a.name, b.name));
            return cache;
        }

        // Idle_0 / Idle_1 of the Master idle sheet map to meditation frame 0 / 1; anything else is not idle.
        internal static int MeditateFrameFor(Sprite baseSprite)
        {
            if (baseSprite == null || baseSprite.texture == null ||
                !string.Equals(baseSprite.texture.name, IdleTextureName, StringComparison.Ordinal)) return -1;
            var name = baseSprite.name;
            return name.EndsWith("_1", StringComparison.Ordinal) ? 1 : 0;
        }

        internal void Refresh(OccupantState occupant, RectTransform visualRoot, Image visualImage,
            bool isVisualActive, bool isDeathPresentation)
        {
            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled || !isVisualActive || isDeathPresentation ||
                occupant == null || !occupant.IsAlive || !occupant.IsInClosedDoorTraining ||
                visualRoot == null || !visualRoot.gameObject.activeInHierarchy ||
                visualImage == null || !visualImage.isActiveAndEnabled || visualImage.sprite == null)
            {
                Cancel();
                return;
            }
            var meditate = MeditateFrames;
            var aura = AuraFrames;
            if (meditate.Count < 2 || aura.Count == 0) { Cancel(); return; }
            if (!string.Equals(_runtimeId, occupant.RuntimeId, StringComparison.Ordinal))
            {
                _runtimeId = occupant.RuntimeId;
                _startedAt = Time.unscaledTime;
                _layoutCacheValid = false;
            }
            EnsureImages(visualRoot);
            UpdateCellLayoutIfNeeded(visualImage);

            if (_dimmedImage != null && _dimmedImage != visualImage) RestoreBase();
            _dimmedImage = visualImage;
            var frame = MeditateFrameFor(visualImage.sprite);
            var wrote = false;
            if (frame >= 0)
            {
                // Idle: show the seated meditation pose instead of the standing idle body.
                var hiddenDim = new Color(Dim.r, Dim.g, Dim.b, 0f);
                if (visualImage.color != hiddenDim) { visualImage.color = hiddenDim; wrote = true; }
                var medSprite = meditate[Mathf.Min(frame, meditate.Count - 1)];
                if (_meditate.sprite != medSprite) { _meditate.sprite = medSprite; wrote = true; }
                if (_meditate.color != Dim) { _meditate.color = Dim; wrote = true; }
                if (!_meditate.enabled) { _meditate.enabled = true; wrote = true; }
            }
            else
            {
                if (visualImage.color != Dim) { visualImage.color = Dim; wrote = true; }
                if (_meditate.enabled) { _meditate.enabled = false; wrote = true; }
            }
            var auraSprite = aura[Mathf.FloorToInt((Time.unscaledTime - _startedAt) * AuraFramesPerSecond) % aura.Count];
            if (_aura.sprite != auraSprite) { _aura.sprite = auraSprite; wrote = true; }
            if (_aura.color != Color.white) { _aura.color = Color.white; wrote = true; }
            if (!_aura.enabled) { _aura.enabled = true; wrote = true; }
            if (wrote) VisualWriteCount++;
        }

        internal void Cancel()
        {
            _runtimeId = null;
            _layoutCacheValid = false;
            RestoreBase();
            if (_meditate != null && _meditate.enabled) _meditate.enabled = false;
            if (_aura != null && _aura.enabled) _aura.enabled = false;
        }

        private void RestoreBase()
        {
            if (_dimmedImage != null && _dimmedImage.color != Color.white) _dimmedImage.color = Color.white;
            _dimmedImage = null;
        }

        private void EnsureImages(RectTransform visualRoot)
        {
            if (_meditate == null) { _meditate = CreateImage("ClosedDoorTrainingMeditate"); _layoutCacheValid = false; }
            if (_aura == null) { _aura = CreateImage("ClosedDoorTrainingAura"); _layoutCacheValid = false; }
            if (_aura.rectTransform.parent != visualRoot)
            {
                _aura.rectTransform.SetParent(visualRoot, false);
                _layoutCacheValid = false;
            }
            if (_meditate.rectTransform.parent != visualRoot)
            {
                _meditate.rectTransform.SetParent(visualRoot, false);
                _layoutCacheValid = false;
            }
            // meditate ends up at sibling index 0, aura at index 1 (drawn right over the body).
            if (_meditate.rectTransform.GetSiblingIndex() != 0 || _aura.rectTransform.GetSiblingIndex() != 1)
            {
                _aura.rectTransform.SetAsFirstSibling();
                _meditate.rectTransform.SetAsFirstSibling();
            }
        }

        private static Image CreateImage(string name)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = false;
            image.enabled = false;
            return image;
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
            ApplyCellLayout(_meditate.rectTransform, visualImage);
            ApplyCellLayout(_aura.rectTransform, visualImage);
            VisualWriteCount++;
        }

        // Both sheets share the Master's 512px cell, so the overlays cover the drawn sprite cell exactly.
        private static void ApplyCellLayout(RectTransform rect, Image visualImage)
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
            DestroyOverlayImage(ref _meditate);
            DestroyOverlayImage(ref _aura);
        }

        private static void DestroyOverlayImage(ref Image image)
        {
            if (image == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(image.gameObject);
            else DestroyImmediate(image.gameObject);
            image = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => s_meditate = s_aura = null;
    }
}
