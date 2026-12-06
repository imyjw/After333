using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    [DisallowMultipleComponent]
    public sealed class GreenDragonEarthEruptionVfx : MonoBehaviour
    {
        public const string CardId = "GreenDragon";
        public const float TotalDuration = 0.48f;
        public const float StrikeDelay = 0.16f;
        public const float BaseTileEffectSize = 100f;
        private const int FrameCount = 6;
        private const string ResourcePath = "Project333/Presentation/GreenDragon/EarthEruption";

        private static Sprite[] s_frames;

        private RectTransform _root;
        private Image _effectImage;
        private Coroutine _activeRoutine;
        private int _generation;

        public static IReadOnlyList<Sprite> Frames
        {
            get
            {
                LoadFrames();
                return s_frames;
            }
        }

        public void PlayEruption(TileTextView target)
        {
            if (target == null || !EnsureOverlay(target))
            {
                return;
            }

            var frames = Frames;
            if (frames == null || frames.Count == 0)
            {
                return;
            }

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            var generation = ++_generation;
            // TileTextView itself sits outside the UI Canvas; use the shared UI impact anchor.
            var targetPosition = _root.InverseTransformPoint(target.GetVisualImpactWorldPosition());
            targetPosition.z = 0f;
            // Fixed tile-based size: intentionally independent of the target occupant's visual dimensions.
            var fixedSize = Vector3.Distance(
                _root.InverseTransformPoint(target.GetTileAnchorWorldPosition(Vector2.zero)),
                _root.InverseTransformPoint(target.GetTileAnchorWorldPosition(new Vector2(BaseTileEffectSize, 0f))));
            if (fixedSize <= 0.01f)
            {
                fixedSize = BaseTileEffectSize * target.GetResponsiveTileScale();
            }

            _activeRoutine = StartCoroutine(AnimateEruption(generation, targetPosition, fixedSize, frames));
        }

        public void Cancel()
        {
            _generation++;
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            if (_effectImage != null)
            {
                _effectImage.gameObject.SetActive(false);
            }
        }

        private IEnumerator AnimateEruption(
            int generation,
            Vector3 position,
            float size,
            IReadOnlyList<Sprite> frames)
        {
            _effectImage.rectTransform.localPosition = position;
            _effectImage.rectTransform.sizeDelta = Vector2.one * size;
            _effectImage.sprite = frames[0];
            _effectImage.gameObject.SetActive(true);

            var elapsed = 0f;
            try
            {
                while (elapsed < TotalDuration)
                {
                    if (generation != _generation || _effectImage == null)
                    {
                        yield break;
                    }

                    var index = Mathf.Min(
                        frames.Count - 1,
                        Mathf.FloorToInt(elapsed / TotalDuration * frames.Count));
                    _effectImage.sprite = frames[index];
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            finally
            {
                if (generation == _generation && _effectImage != null)
                {
                    _effectImage.gameObject.SetActive(false);
                }

                if (generation == _generation)
                {
                    _activeRoutine = null;
                }
            }
        }

        private bool EnsureOverlay(TileTextView target)
        {
            var tileRect = target.GetTileImageRectTransform();
            var canvas = tileRect != null ? tileRect.GetComponentInParent<Canvas>(true) : null;
            if (canvas != null && canvas.rootCanvas != null)
            {
                canvas = canvas.rootCanvas;
            }

            if (canvas == null)
            {
                canvas = target.GetVisualRootCanvas();
            }

            if (canvas == null)
            {
                return false;
            }

            if (_root != null)
            {
                if (_root.parent != canvas.transform)
                {
                    _root.SetParent(canvas.transform, false);
                    _root.anchorMin = Vector2.zero;
                    _root.anchorMax = Vector2.one;
                    _root.offsetMin = Vector2.zero;
                    _root.offsetMax = Vector2.zero;
                }

                return true;
            }

            var rootObject = new GameObject("GreenDragonEarthEruptionOverlay",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            _root = rootObject.GetComponent<RectTransform>();
            _root.SetParent(canvas.transform, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;

            var overlayCanvas = rootObject.GetComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 4905;

            var group = rootObject.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var imageObject = new GameObject("EarthEruption", typeof(RectTransform), typeof(Image));
            var rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            rect.pivot = new Vector2(0.5f, 0.5f);
            _effectImage = imageObject.GetComponent<Image>();
            _effectImage.preserveAspect = true;
            _effectImage.raycastTarget = false;
            imageObject.SetActive(false);
            return true;
        }

        private static void LoadFrames()
        {
            if (s_frames != null)
            {
                return;
            }

            var texture = Resources.Load<Texture2D>(ResourcePath);
            if (texture == null)
            {
                return;
            }

            var frameWidth = (float)texture.width / FrameCount;
            var frameHeight = (float)texture.height;
            var frames = new Sprite[FrameCount];
            for (var i = 0; i < FrameCount; i++)
            {
                frames[i] = Sprite.Create(
                    texture,
                    new Rect(i * frameWidth, 0f, frameWidth, frameHeight),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect);
                frames[i].name = texture.name + "_" + i;
                frames[i].hideFlags = HideFlags.DontSave;
            }

            s_frames = frames;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            s_frames = null;
        }
    }
}
