using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation
{
    // 2026-12-10 (CC-20261210-04): one shared "불러오는 중" cover for the moment a scene waits for its
    // first server answer, so half-filled or development UI is never shown (Shop, Owned Cards, Draft,
    // server-AI battle; the deck-building screen uses its own loading state). The start screen has
    // none by user decision (2026-12-08: no routine "connecting" overlay there).
    // The settings gear (30000) stays usable above it. A failsafe hides it after a while so a missed
    // Hide can never lock a scene.
    public sealed class SceneLoadingCover : MonoBehaviour
    {
        public const int SortingOrder = 29980;
        public const string DefaultMessage = "불러오는 중";
        public const float FailsafeSeconds = 20f;
        private const string ObjectName = "SceneLoadingCover";
        private static readonly Color BackgroundColor = new Color(0.026f, 0.063f, 0.073f, 1f);
        private static readonly Color TextColor = new Color(0.96f, 0.89f, 0.72f, 1f);
        private static readonly Dictionary<Scene, SceneLoadingCover> Covers = new Dictionary<Scene, SceneLoadingCover>();

        // EditMode tests opt in; otherwise the cover only appears in Play / builds.
        public static bool AllowInEditMode { get; set; }

        private Text _label;
        private string _message = DefaultMessage;
        private float _shownAt;
        private int _dots;
        private float _nextDotAt;

        public string Message => _label != null ? _label.text : string.Empty;

        public static bool IsVisible(Scene scene) =>
            Covers.TryGetValue(scene, out var cover) && cover != null && cover.gameObject.activeSelf;

        public static SceneLoadingCover Show(Component owner, string message = null)
        {
            if (owner == null || (!UnityEngine.Application.isPlaying && !AllowInEditMode)) return null;
            var scene = owner.gameObject.scene;
            if (!scene.IsValid()) return null;
            if (!Covers.TryGetValue(scene, out var cover) || cover == null)
            {
                cover = Create(scene);
                Covers[scene] = cover;
            }

            cover._message = string.IsNullOrWhiteSpace(message) ? DefaultMessage : message;
            cover._shownAt = Time.unscaledTime;
            cover._dots = 0;
            cover.ApplyLabel();
            cover.gameObject.SetActive(true);
            return cover;
        }

        public static void Hide(Component owner)
        {
            if (owner == null) return;
            Hide(owner.gameObject.scene);
        }

        public static void Hide(Scene scene)
        {
            if (Covers.TryGetValue(scene, out var cover) && cover != null) cover.gameObject.SetActive(false);
        }

        // For tests and scene teardown.
        public static void DestroyAll()
        {
            foreach (var cover in Covers.Values)
            {
                if (cover == null) continue;
                if (UnityEngine.Application.isPlaying) Destroy(cover.gameObject);
                else DestroyImmediate(cover.gameObject);
            }

            Covers.Clear();
        }

        private static SceneLoadingCover Create(Scene scene)
        {
            var root = new GameObject(ObjectName, typeof(RectTransform));
            root.hideFlags = HideFlags.DontSave;
            if (root.scene != scene) SceneManager.MoveGameObjectToScene(root, scene);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            root.AddComponent<GraphicRaycaster>();

            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root.transform, false);
            var backgroundRect = (RectTransform)background.transform;
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            var image = background.GetComponent<Image>();
            image.color = BackgroundColor;
            image.raycastTarget = true; // blocks taps on the half-loaded scene

            var labelObject = new GameObject("Message", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(root.transform, false);
            var labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = new Vector2(900f, 80f);
            var label = labelObject.GetComponent<Text>();
            NoticeTheme.Text(label, 34);
            if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.color = TextColor;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;

            var cover = root.AddComponent<SceneLoadingCover>();
            cover._label = label;
            return cover;
        }

        private void Update()
        {
            if (Time.unscaledTime - _shownAt >= FailsafeSeconds)
            {
                gameObject.SetActive(false);
                return;
            }

            if (Time.unscaledTime < _nextDotAt) return;
            _nextDotAt = Time.unscaledTime + 0.4f;
            _dots = (_dots + 1) % 4;
            ApplyLabel();
        }

        private void ApplyLabel()
        {
            if (_label != null) _label.text = _message + new string('.', _dots);
        }

        private void OnDestroy()
        {
            var scene = gameObject.scene;
            if (Covers.TryGetValue(scene, out var cover) && cover == this) Covers.Remove(scene);
        }
    }
}
