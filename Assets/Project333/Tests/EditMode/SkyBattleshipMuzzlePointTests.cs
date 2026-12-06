using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // Guards the beam start against sprite edits: the emitter points must sit on the muzzle
    // (an opaque pixel) of the frames that use them in Assets/Unit/SkyBattleship/Attack.png.
    public sealed class SkyBattleshipMuzzlePointTests
    {
        private const string AttackSheet = "Assets/Unit/SkyBattleship/Attack.png";

        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(2, false)]
        [TestCase(3, false)]
        public void EmitterPointLandsOnOpaqueMuzzlePixel(int frame, bool charge)
        {
            var png = System.IO.File.ReadAllBytes(AttackSheet);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(texture.LoadImage(png), Is.True);
                Assert.That(texture.height, Is.EqualTo(512));
                var point = charge ? SkyBattleshipPresentationAssets.ChargeEmitterPoint : SkyBattleshipPresentationAssets.FireEmitterPoint;
                // Normalized point: x from the left, y from the bottom (same as Texture2D pixel rows).
                var x = frame * 512 + Mathf.FloorToInt(point.x * 512f);
                var y = Mathf.FloorToInt(point.y * 512f);
                Assert.That(texture.GetPixel(x, y).a, Is.EqualTo(1f), $"frame {frame} emitter ({x},{y}) is not on the ship");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
