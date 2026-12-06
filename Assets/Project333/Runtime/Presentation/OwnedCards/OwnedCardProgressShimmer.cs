using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>
    /// Sweeps a soft translucent highlight across a completed copy-progress bar (user 2026-12-02).
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform), typeof(Image))]
    public sealed class OwnedCardProgressShimmer : MonoBehaviour
    {
        [SerializeField] private float _sweepDuration = .95f;
        [SerializeField] private float _pauseDuration = .95f;
        [SerializeField] private float _bandWidth = .28f;

        private RectTransform _rect;

        public static float NormalizedCenterAt(float time, float sweepDuration, float pauseDuration, float bandWidth)
        {
            var sweep = Mathf.Max(.05f, sweepDuration);
            var cycle = sweep + Mathf.Max(0f, pauseDuration);
            var local = Mathf.Repeat(Mathf.Max(0f, time), cycle);
            if (local >= sweep) return 1f + bandWidth;
            var t = local / sweep;
            return Mathf.Lerp(-bandWidth, 1f + bandWidth, t);
        }

        private void OnEnable()
        {
            _rect = (RectTransform)transform;
            Apply(UnityEngine.Application.isPlaying ? Time.unscaledTime : 0f);
        }

        private void Update()
        {
            Apply(Time.unscaledTime);
        }

        private void Apply(float time)
        {
            if (_rect == null) return;
            var center = NormalizedCenterAt(time, _sweepDuration, _pauseDuration, _bandWidth);
            var half = _bandWidth * .5f;
            _rect.anchorMin = new Vector2(center - half, 0f);
            _rect.anchorMax = new Vector2(center + half, 1f);
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
