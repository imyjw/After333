using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // 2026-12-18 (CC-20261218-13): the 33OR3 title logo is its own image drawn over a
    // logo-free start background instead of being painted into the background.
    // Like the start menu and the login panel it is laid out in screen-height units
    // (centre measured from the top, height as a share of the screen height), so it
    // keeps the same gap to them on 16:9, 20:9 and wider screens; the width follows
    // the logo's own aspect ratio. It is a child of the background, behind all UI.
    [DisallowMultipleComponent]
    public sealed class StartTitleLogo : MonoBehaviour
    {
        public const string ObjectName = "TitleLogo";
        public const string DefaultResourcePath = "Project333/StartScene/GameStartLogo";
        public const float DefaultCenterFromTop = 0.255f;
        public const float DefaultHeight = 0.36f;

        private RectTransform _host;
        private RectTransform _logo;
        private Image _logoImage;
        private float _centerFromTop = DefaultCenterFromTop;
        private float _height = DefaultHeight;

        public RectTransform LogoRect => _logo;
        public Image LogoImage => _logoImage;

        public static StartTitleLogo Attach(Image background, Sprite logo, float centerFromTop, float height)
        {
            if (background == null || logo == null) return null;
            var title = background.GetComponent<StartTitleLogo>();
            if (title == null) title = background.gameObject.AddComponent<StartTitleLogo>();
            title._host = (RectTransform)background.transform;
            title._centerFromTop = Mathf.Clamp01(centerFromTop);
            title._height = Mathf.Clamp(height, 0.05f, 1f);
            title.Build(logo);
            title.Layout();
            return title;
        }

        private void Build(Sprite logo)
        {
            if (_logo == null)
            {
                _logo = _host.Find(ObjectName) as RectTransform;
                if (_logo == null)
                {
                    _logo = (RectTransform)new GameObject(ObjectName, typeof(RectTransform), typeof(Image)).transform;
                    _logo.SetParent(_host, false);
                }

                _logoImage = _logo.GetComponent<Image>();
            }

            _logo.anchorMin = _logo.anchorMax = new Vector2(0.5f, 1f);
            _logo.pivot = new Vector2(0.5f, 0.5f);
            _logoImage.sprite = logo;
            _logoImage.raycastTarget = false;
            _logoImage.preserveAspect = true;
            _logoImage.type = Image.Type.Simple;
            _logoImage.color = Color.white;
            _logo.SetAsLastSibling();
        }

        private Material _emberMaterial;
        private Image[] _sparks;
        private float _nextSparkStep;

        public void EnableAmbience()
        {
            if (_logoImage == null || _sparks != null) return;
            var shader = Resources.Load<Shader>("Project333/StartScene/TitleEmbers");
            if (shader != null && shader.isSupported)
            {
                _emberMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                _logoImage.material = _emberMaterial;
            }

            _sparks = new Image[4];
            for (var i = 0; i < _sparks.Length; i++)
            {
                var origin = new Vector2(.76f + .035f * i, .56f - .08f * (i % 2));
                var spark = StartMenuStyle.Decoration(_logo, "Ember" + i, origin,
                    Vector2.zero, Vector2.one * (i % 2 == 0 ? 4f : 3f), null, Color.clear);
                spark.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                _sparks[i] = spark;
            }
        }

        private void LateUpdate()
        {
            Layout();
            var now = Time.unscaledTime;
            if (_sparks == null || now < _nextSparkStep) return;
            _nextSparkStep = now + .08f;
            for (var i = 0; i < _sparks.Length; i++)
            {
                var spark = _sparks[i];
                var life = Mathf.Repeat(now - i * .31f, 5f) / 1.45f;
                spark.enabled = life < 1f;
                if (!spark.enabled) continue;
                spark.rectTransform.anchoredPosition = new Vector2(
                    (24 + 7 * i) * life + 7 * Mathf.Sin(6 * life + i), 122 * life);
                spark.color = new Color(1f, .86f - .55f * life, .2f, Mathf.Sin(life * Mathf.PI));
            }
        }

        private void OnDestroy()
        {
            if (_emberMaterial == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(_emberMaterial);
            else DestroyImmediate(_emberMaterial);
        }

        public void Layout()
        {
            if (_host == null || _logo == null || _logoImage == null || _logoImage.sprite == null) return;
            var hostHeight = _host.rect.height;
            if (hostHeight <= 0f) return;

            var logoSize = _logoImage.sprite.rect.size;
            var height = hostHeight * _height;
            var size = new Vector2(logoSize.y > 0f ? height * logoSize.x / logoSize.y : 0f, height);
            var position = new Vector2(0f, -hostHeight * _centerFromTop);
            if (_logo.sizeDelta != size) _logo.sizeDelta = size;
            if (_logo.anchoredPosition != position) _logo.anchoredPosition = position;
        }
    }
}
