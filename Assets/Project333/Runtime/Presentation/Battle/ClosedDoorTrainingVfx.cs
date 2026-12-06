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
            }
            EnsureImages(visualRoot);
            ApplyCellLayout(_meditate.rectTransform, visualImage);
            ApplyCellLayout(_aura.rectTransform, visualImage);

            if (_dimmedImage != null && _dimmedImage != visualImage) RestoreBase();
            _dimmedImage = visualImage;
            var frame = MeditateFrameFor(visualImage.sprite);
            if (frame >= 0)
            {
                // Idle: show the seated meditation pose instead of the standing idle body.
                visualImage.color = new Color(Dim.r, Dim.g, Dim.b, 0f);
                _meditate.sprite = meditate[Mathf.Min(frame, meditate.Count - 1)];
                _meditate.color = Dim;
                _meditate.enabled = true;
            }
            else
            {
                visualImage.color = Dim;
                _meditate.enabled = false;
            }
            _aura.sprite = aura[Mathf.FloorToInt((Time.unscaledTime - _startedAt) * AuraFramesPerSecond) % aura.Count];
            _aura.color = Color.white;
            _aura.enabled = true;
        }

        internal void Cancel()
        {
            _runtimeId = null;
            RestoreBase();
            if (_meditate != null) _meditate.enabled = false;
            if (_aura != null) _aura.enabled = false;
        }

        private void RestoreBase()
        {
            if (_dimmedImage != null) _dimmedImage.color = Color.white;
            _dimmedImage = null;
        }

        private void EnsureImages(RectTransform visualRoot)
        {
            if (_meditate == null) _meditate = CreateImage("ClosedDoorTrainingMeditate");
            if (_aura == null) _aura = CreateImage("ClosedDoorTrainingAura");
            foreach (var image in new[] { _aura, _meditate })      // meditate ends up first (drawn right over the body)
            {
                if (image.rectTransform.parent != visualRoot) image.rectTransform.SetParent(visualRoot, false);
                image.rectTransform.SetAsFirstSibling();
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
            rect.anchorMin = rect.anchorMax = visualImage.rectTransform.pivot;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = drawRect.center;
            rect.sizeDelta = drawRect.size;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            foreach (var image in new[] { _meditate, _aura })
            {
                if (image == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(image.gameObject);
                else DestroyImmediate(image.gameObject);
            }
            _meditate = _aura = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => s_meditate = s_aura = null;
    }
}
