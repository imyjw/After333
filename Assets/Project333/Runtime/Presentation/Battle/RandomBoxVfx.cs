using System.Collections.Generic;
using Project333.Runtime.Domain.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Battle
{
    public enum RandomBoxAnimationPhase
    {
        None = 0,
        Idle = 1,
        Open = 2,
        Outcome = 3,
    }

    // Transient screen-center RandomBox opening overlay: Idle -> Open -> Open_{Mana|Qi|Power}.
    // Battle services remain authoritative for the rolled resource gain.
    public sealed class RandomBoxVfx : MonoBehaviour
    {
        public const string IdleSheetResourcePath = "Project333/Presentation/RandomBox/Idle";
        public const string OpenSheetResourcePath = "Project333/Presentation/RandomBox/Open";
        public const string OpenManaSheetResourcePath = "Project333/Presentation/RandomBox/Open_Mana";
        public const string OpenQiSheetResourcePath = "Project333/Presentation/RandomBox/Open_Qi";
        public const string OpenPowerSheetResourcePath = "Project333/Presentation/RandomBox/Open_Power";

        public const int IdleFrameCount = 2;
        public const int OpenFrameCount = 4;
        public const int OutcomeFrameCount = 2;

        public const int IdleCycles = 2;
        public const int OutcomeCycles = 2;

        public const float IdleStepSeconds = 0.15f;
        public const float OpenStepSeconds = 0.125f;
        public const float OutcomeStepSeconds = 0.20f;

        public const float IdleDurationSeconds = IdleFrameCount * IdleCycles * IdleStepSeconds;
        public const float OpenDurationSeconds = OpenFrameCount * OpenStepSeconds;
        public const float OutcomeDurationSeconds = OutcomeFrameCount * OutcomeCycles * OutcomeStepSeconds;
        public const float DurationSeconds = IdleDurationSeconds + OpenDurationSeconds + OutcomeDurationSeconds;

        public const float ScreenHeightRatio = 0.52f;
        public const float MinBoxSize = 240f;
        public const float MaxBoxSize = 520f;
        public const float FallbackBoxSize = 360f;
        public const int OverlaySortingOrder = 4908;

        private RectTransform _root;
        private RectTransform _canvasRect;
        private Image _image;
        private RandomBoxOutcome _outcome;
        private float _startedAt;
        private bool _playing;

        public static IReadOnlyList<Sprite> IdleFrames =>
            SangunClawSlashVfx.GetFrames(IdleSheetResourcePath, IdleFrameCount);

        public static IReadOnlyList<Sprite> OpenFrames =>
            SangunClawSlashVfx.GetFrames(OpenSheetResourcePath, OpenFrameCount);

        public static IReadOnlyList<Sprite> OpenManaFrames =>
            SangunClawSlashVfx.GetFrames(OpenManaSheetResourcePath, OutcomeFrameCount);

        public static IReadOnlyList<Sprite> OpenQiFrames =>
            SangunClawSlashVfx.GetFrames(OpenQiSheetResourcePath, OutcomeFrameCount);

        public static IReadOnlyList<Sprite> OpenPowerFrames =>
            SangunClawSlashVfx.GetFrames(OpenPowerSheetResourcePath, OutcomeFrameCount);

        public static IReadOnlyList<Sprite> GetOutcomeFrames(RandomBoxOutcome outcome)
        {
            switch (outcome)
            {
                case RandomBoxOutcome.Mana:
                    return OpenManaFrames;
                case RandomBoxOutcome.Qi:
                    return OpenQiFrames;
                case RandomBoxOutcome.Power:
                    return OpenPowerFrames;
                default:
                    return null;
            }
        }

        public static bool ResolveFrame(
            float elapsedSeconds,
            RandomBoxOutcome outcome,
            out RandomBoxAnimationPhase phase,
            out int frameIndex)
        {
            phase = RandomBoxAnimationPhase.None;
            frameIndex = -1;

            if (outcome == RandomBoxOutcome.None || elapsedSeconds < 0f || elapsedSeconds >= DurationSeconds)
            {
                return false;
            }

            if (elapsedSeconds < IdleDurationSeconds)
            {
                phase = RandomBoxAnimationPhase.Idle;
                var step = Mathf.FloorToInt(elapsedSeconds / IdleStepSeconds);
                frameIndex = step % IdleFrameCount;
                return true;
            }

            var openElapsed = elapsedSeconds - IdleDurationSeconds;
            if (openElapsed < OpenDurationSeconds)
            {
                phase = RandomBoxAnimationPhase.Open;
                frameIndex = Mathf.Min(OpenFrameCount - 1, Mathf.FloorToInt(openElapsed / OpenStepSeconds));
                return true;
            }

            var outcomeElapsed = openElapsed - OpenDurationSeconds;
            phase = RandomBoxAnimationPhase.Outcome;
            var outcomeStep = Mathf.FloorToInt(outcomeElapsed / OutcomeStepSeconds);
            frameIndex = outcomeStep % OutcomeFrameCount;
            return true;
        }

        public RectTransform OverlayRoot => _root;
        public Image BoxImage => _image;
        public bool IsPlaying => _playing;
        public RandomBoxOutcome ActiveOutcome => _outcome;

        public float Play(BoardPresenter board, RandomBoxOutcome outcome)
        {
            Cancel();
            if (!isActiveAndEnabled || outcome == RandomBoxOutcome.None)
            {
                return 0f;
            }

            var canvas = ResolveRootCanvas(board);
            if (canvas == null || !(canvas.transform is RectTransform))
            {
                return 0f;
            }

            var idleFrames = IdleFrames;
            var openFrames = OpenFrames;
            var outcomeFrames = GetOutcomeFrames(outcome);
            if (idleFrames == null || idleFrames.Count != IdleFrameCount ||
                openFrames == null || openFrames.Count != OpenFrameCount ||
                outcomeFrames == null || outcomeFrames.Count != OutcomeFrameCount)
            {
                return 0f;
            }

            EnsureOverlay(canvas);
            if (!UpdateLayout())
            {
                Cancel();
                return 0f;
            }

            _outcome = outcome;
            _startedAt = Time.unscaledTime;
            _playing = true;
            _image.color = Color.white;
            _image.sprite = idleFrames[0];
            _root.gameObject.SetActive(true);
            var overlayCanvas = _root.GetComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = OverlaySortingOrder;
            return DurationSeconds;
        }

        private Canvas ResolveRootCanvas(BoardPresenter board)
        {
            if (board != null)
            {
                var canvas = FindCanvasFromTiles(board.PlayerTileViews) ?? FindCanvasFromTiles(board.AITileViews);
                if (canvas != null)
                {
                    return canvas;
                }
            }

            var parentCanvas = GetComponentInParent<Canvas>(true);
            if (parentCanvas != null)
            {
                return parentCanvas.rootCanvas;
            }

            var anyCanvas = FindFirstObjectByType<Canvas>();
            return anyCanvas == null ? null : anyCanvas.rootCanvas;
        }

        private static Canvas FindCanvasFromTiles(TileView[] tiles)
        {
            if (tiles == null)
            {
                return null;
            }

            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                if (tile == null)
                {
                    continue;
                }

                var view = tile.GetComponent<TileTextView>();
                var anchor = view != null ? view.ActiveEffectButtonAnchor : tile.transform as RectTransform;
                var tileCanvas = anchor != null ? anchor.GetComponentInParent<Canvas>(true) : tile.GetComponentInParent<Canvas>(true);
                if (tileCanvas == null && view != null)
                {
                    tileCanvas = view.GetVisualRootCanvas();
                }

                if (tileCanvas != null)
                {
                    return tileCanvas.rootCanvas;
                }
            }

            return null;
        }

        private void EnsureOverlay(Canvas canvas)
        {
            _canvasRect = (RectTransform)canvas.transform;
            if (_root == null)
            {
                var root = new GameObject("RandomBoxOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                root.SetActive(false);
                _root = root.GetComponent<RectTransform>();
                var effectCanvas = root.GetComponent<Canvas>();
                effectCanvas.overrideSorting = true;
                effectCanvas.sortingOrder = OverlaySortingOrder;
                var group = root.GetComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;

                _image = new GameObject("RandomBoxSprite", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                _image.rectTransform.SetParent(_root, false);
                _image.rectTransform.anchorMin = Vector2.one * 0.5f;
                _image.rectTransform.anchorMax = Vector2.one * 0.5f;
                _image.rectTransform.pivot = Vector2.one * 0.5f;
                _image.rectTransform.anchoredPosition = Vector2.zero;
                _image.preserveAspect = true;
                _image.raycastTarget = false;
            }

            _root.SetParent(_canvasRect, false);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;
        }

        private bool UpdateLayout()
        {
            if (_root == null || _canvasRect == null || !_canvasRect.gameObject.activeInHierarchy)
            {
                return false;
            }

            var rect = _canvasRect.rect;
            var referenceExtent = rect.width > 0f && rect.height > 0f
                ? Mathf.Min(rect.width, rect.height)
                : FallbackBoxSize / ScreenHeightRatio;
            var size = Mathf.Clamp(referenceExtent * ScreenHeightRatio, MinBoxSize, MaxBoxSize);
            _image.rectTransform.anchoredPosition = Vector2.zero;
            _image.rectTransform.localPosition = Vector3.zero;
            _image.rectTransform.sizeDelta = new Vector2(size, size);
            return true;
        }

        private void LateUpdate()
        {
            if (!_playing)
            {
                return;
            }

            var elapsed = Mathf.Max(0f, Time.unscaledTime - _startedAt);
            if (!ResolveFrame(elapsed, _outcome, out var phase, out var frameIndex) || !UpdateLayout())
            {
                Cancel();
                return;
            }

            IReadOnlyList<Sprite> frames;
            switch (phase)
            {
                case RandomBoxAnimationPhase.Idle:
                    frames = IdleFrames;
                    break;
                case RandomBoxAnimationPhase.Open:
                    frames = OpenFrames;
                    break;
                case RandomBoxAnimationPhase.Outcome:
                    frames = GetOutcomeFrames(_outcome);
                    break;
                default:
                    Cancel();
                    return;
            }

            if (frames == null || frameIndex < 0 || frameIndex >= frames.Count)
            {
                Cancel();
                return;
            }

            _image.sprite = frames[frameIndex];
        }

        public void Cancel()
        {
            _playing = false;
            _outcome = RandomBoxOutcome.None;
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
            }
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            Cancel();
            if (_root == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Destroy(_root.gameObject);
            }
            else
            {
                DestroyImmediate(_root.gameObject);
            }
        }
    }
}
