using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Startup
{
    // Golden fireflies drifting over the start background's left forest and right
    // lantern garden (2026-12-08 trial, CC-20261208-08; the portal and waterfall motes
    // were removed at the user's request). Turn off with
    // GameStartSceneController._enableBackgroundAmbience.
    // Pixel style: opaque square pixels only (no glow or soft alpha), positions snap to
    // a 4-unit grid and update at 10 steps per second. Areas use the background image's
    // own 0..1 coordinates and follow the cover crop on any aspect ratio.
    [DisallowMultipleComponent]
    public sealed class StartBackgroundAmbience : MonoBehaviour
    {
        public const string ContainerName = "BackgroundAmbience";
        private const float StepSeconds = 0.1f;
        private const float Grid = 4f;
        private const float FireflySize = 4f;

        private static readonly Color[] FireflyColors =
        {
            new Color32(0xFF, 0xD3, 0x6B, 0xFF),
            new Color32(0xFF, 0xF2, 0xB0, 0xFF)
        };

        // Image u (left→right), v (top→bottom). Both stay above the part a 20:9 screen crops off.
        private static readonly (Rect Area, int Count)[] Swarms =
        {
            (new Rect(0.03f, 0.44f, 0.27f, 0.26f), 7), // left forest
            (new Rect(0.74f, 0.50f, 0.20f, 0.28f), 6)  // right lantern garden
        };

        private sealed class Firefly
        {
            public Rect Area;
            public Image Image;
            public Vector2 Uv;
            public float Age;
            public bool On;
            public float Toggle;
        }

        private readonly List<Firefly> _fireflies = new List<Firefly>();
        private readonly System.Random _random = new System.Random(333);
        private Image _background;
        private RectTransform _container;
        private float _accumulator;

        public int MoteCount => _fireflies.Count;

        public static StartBackgroundAmbience Attach(Image background)
        {
            if (background == null) return null;
            var ambience = background.GetComponent<StartBackgroundAmbience>();
            if (ambience == null) ambience = background.gameObject.AddComponent<StartBackgroundAmbience>();
            ambience._background = background;
            ambience.Build();
            return ambience;
        }

        // Maps an image coordinate (u right, v down) to the background's local position.
        public static bool TryMapImagePoint(Rect rect, Vector2 spriteSize, Vector2 uv, out Vector2 local)
        {
            var crop = CoverImageMeshEffect.CalculateCoverCrop(rect.size, spriteSize);
            var x = (uv.x - crop.xMin) / crop.width;
            var y = ((1f - uv.y) - crop.yMin) / crop.height;
            local = new Vector2(rect.xMin + x * rect.width, rect.yMin + y * rect.height);
            return x >= 0f && x <= 1f && y >= 0f && y <= 1f;
        }

        private void Build()
        {
            if (_container == null)
            {
                _container = transform.Find(ContainerName) as RectTransform;
                if (_container == null)
                {
                    _container = (RectTransform)new GameObject(ContainerName, typeof(RectTransform)).transform;
                    _container.SetParent(transform, false);
                }

                _container.anchorMin = Vector2.zero;
                _container.anchorMax = Vector2.one;
                _container.offsetMin = Vector2.zero;
                _container.offsetMax = Vector2.zero;
            }

            if (_fireflies.Count > 0) return;
            foreach (var swarm in Swarms)
            {
                for (var i = 0; i < swarm.Count; i++)
                {
                    var go = new GameObject("Firefly", typeof(RectTransform), typeof(Image));
                    var rect = (RectTransform)go.transform;
                    rect.SetParent(_container, false);
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.sizeDelta = new Vector2(FireflySize, FireflySize);
                    var image = go.GetComponent<Image>();
                    image.raycastTarget = false;
                    image.color = FireflyColors[_random.Next(FireflyColors.Length)];
                    _fireflies.Add(new Firefly
                    {
                        Area = swarm.Area,
                        Image = image,
                        Uv = new Vector2(Range(swarm.Area.xMin, swarm.Area.xMax), Range(swarm.Area.yMin, swarm.Area.yMax)),
                        Age = Range(0f, 1.5f),
                        On = _random.NextDouble() < 0.6,
                        Toggle = Range(0.6f, 2f)
                    });
                }
            }

            Step();
        }

        private void Update()
        {
            _accumulator += Time.unscaledDeltaTime;
            if (_accumulator < StepSeconds) return;
            _accumulator %= StepSeconds;
            Step();
        }

        private void Step()
        {
            if (_background == null) return;
            var sprite = _background.overrideSprite;
            if (sprite == null) return;
            var rect = ((RectTransform)_background.transform).rect;
            var spriteSize = sprite.rect.size;
            foreach (var firefly in _fireflies)
            {
                Advance(firefly);
                var inside = TryMapImagePoint(rect, spriteSize, firefly.Uv, out var local);
                var visible = firefly.On && inside;
                firefly.Image.enabled = visible;
                if (!visible) continue;
                var anchored = local - rect.center;
                firefly.Image.rectTransform.anchoredPosition = new Vector2(
                    Mathf.Round(anchored.x / Grid) * Grid, Mathf.Round(anchored.y / Grid) * Grid);
            }
        }

        // Slow random drift inside its area, glowing on and off.
        private void Advance(Firefly firefly)
        {
            var area = firefly.Area;
            firefly.Age += StepSeconds;
            firefly.Uv += new Vector2(Range(-1f, 1f) * area.width * 0.012f, Range(-1f, 1f) * area.height * 0.012f);
            firefly.Uv.x = Mathf.Clamp(firefly.Uv.x, area.xMin, area.xMax);
            firefly.Uv.y = Mathf.Clamp(firefly.Uv.y, area.yMin, area.yMax);
            if (firefly.Age < firefly.Toggle) return;
            firefly.On = !firefly.On;
            firefly.Age = 0f;
            firefly.Toggle = firefly.On ? Range(1.2f, 2.6f) : Range(0.4f, 1.4f);
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
