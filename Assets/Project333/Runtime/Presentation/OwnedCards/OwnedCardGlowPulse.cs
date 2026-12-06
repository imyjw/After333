using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    /// <summary>Gently breathes an Image's alpha while active (Level Up button glow when an upgrade is possible).</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class OwnedCardGlowPulse : MonoBehaviour
    {
        [SerializeField] private float _minimumAlpha = .18f;
        [SerializeField] private float _maximumAlpha = .7f;
        [SerializeField] private float _period = 1.6f;
        private Image _image;

        public static float AlphaAt(float time, float minimum, float maximum, float period)
        {
            var phase = .5f + .5f * Mathf.Sin(time / Mathf.Max(.01f, period) * Mathf.PI * 2f);
            return Mathf.Lerp(minimum, maximum, phase);
        }

        private void OnEnable()
        {
            _image = GetComponent<Image>();
            Apply(UnityEngine.Application.isPlaying ? Time.unscaledTime : 0f);
        }

        private void Update()
        {
            Apply(Time.unscaledTime);
        }

        private void Apply(float time)
        {
            if (_image == null) return;
            var color = _image.color;
            color.a = AlphaAt(time, _minimumAlpha, _maximumAlpha, _period);
            _image.color = color;
        }
    }
}
