using UnityEngine;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>
    /// Run deck upgrade-ready arrow motion (user 2026-12-02): the arrow bobs gently while a faint copy rises and fades
    /// once per cycle. Runs only in Play mode; Edit Mode shows the arrow at rest. All rows share the clock, so they move together.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnedCardUpgradeArrowMotion : MonoBehaviour
    {
        public const float Period = 1.8f; // slower (user 2026-12-02; was 1.2)
        public const float BobAmplitude = 2f; // user 2026-12-02 (was 3)
        public const float EchoRise = 6f; // user 2026-12-02 (was 10)
        public const float EchoStartAlpha = .55f;

        [SerializeField] private RectTransform _arrow;
        [SerializeField] private RectTransform _echo;
        [SerializeField] private CanvasGroup _echoGroup;

        public void Bind(RectTransform arrow, RectTransform echo, CanvasGroup echoGroup)
        {
            _arrow = arrow;
            _echo = echo;
            _echoGroup = echoGroup;
            Apply(UnityEngine.Application.isPlaying ? Time.unscaledTime : 0f);
        }

        /// <summary>Vertical offset of the main arrow (px): a smooth bob in [-BobAmplitude, BobAmplitude].</summary>
        public static float BobOffsetAt(float time) =>
            Mathf.Sin(Phase(time) * Mathf.PI * 2f) * BobAmplitude;

        /// <summary>Echo rise (px, eased out) and alpha (fades to 0) for the given time.</summary>
        public static void EchoAt(float time, out float rise, out float alpha)
        {
            var phase = Phase(time);
            var eased = 1f - (1f - phase) * (1f - phase);
            rise = eased * EchoRise;
            alpha = EchoStartAlpha * (1f - phase);
        }

        private static float Phase(float time) => Mathf.Repeat(time / Period, 1f);

        private void OnEnable() => Apply(UnityEngine.Application.isPlaying ? Time.unscaledTime : 0f);

        private void OnDisable() => Apply(0f);

        private void Update()
        {
            if (UnityEngine.Application.isPlaying) Apply(Time.unscaledTime);
        }

        private void Apply(float time)
        {
            var playing = UnityEngine.Application.isPlaying && isActiveAndEnabled;
            if (_arrow != null) _arrow.anchoredPosition = new Vector2(0f, playing ? BobOffsetAt(time) : 0f);
            if (_echo == null) return;
            EchoAt(time, out var rise, out var alpha);
            _echo.anchoredPosition = new Vector2(0f, playing ? rise : 0f);
            if (_echoGroup != null) _echoGroup.alpha = playing ? alpha : 0f;
        }
    }
}
