using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // Guards the laser start against sprite edits: the emitter point must sit on the glowing emitter
    // (a bright, opaque pixel) of the firing frames in Assets/Unit/A-301/Attack.png.
    public sealed class A301EmitterPointTests
    {
        private const string AttackSheet = "Assets/Unit/A-301/Attack.png";

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void EmitterPointLandsOnTheGlowingEmitter(int frame)
        {
            var assets = typeof(TileTextView).Assembly.GetType(
                "Project333.Runtime.Presentation.Battle.A301PresentationAssets", true);
            var point = (Vector2)assets.GetField("EmitterPoint", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(texture.LoadImage(System.IO.File.ReadAllBytes(AttackSheet)), Is.True);
                Assert.That(texture.height, Is.EqualTo(512));
                // Normalized point: x from the left, y from the bottom (same as Texture2D pixel rows).
                var x = frame * 512 + Mathf.FloorToInt(point.x * 512f);
                var y = Mathf.FloorToInt(point.y * 512f);
                var pixel = texture.GetPixel(x, y);
                Assert.That(pixel.a, Is.GreaterThan(.9f), $"frame {frame} emitter ({x},{y}) is not on the unit");
                // The emitter core glows cyan, white or red (firing) depending on the frame; never the dark hull.
                Assert.That(Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b)), Is.GreaterThan(.7f),
                    $"frame {frame} emitter ({x},{y}) is not on the bright emitter glow: {pixel}");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
