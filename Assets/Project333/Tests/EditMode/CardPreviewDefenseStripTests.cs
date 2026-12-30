using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // 소환물 롱프레스 창 카드 아래 물리·마법 방어력 띠 (user 2026-12-03).
    public sealed class CardPreviewDefenseStripTests
    {
        [TestCase(TileTextView.PhysicalDefenseIconResourcePath)]
        [TestCase(TileTextView.MagicDefenseIconResourcePath)]
        public void DefenseIcons_LoadAsSprites(string resourcePath)
        {
            var sprite = Resources.Load<Sprite>(resourcePath);
            Assert.That(sprite, Is.Not.Null, resourcePath);
            Assert.That(sprite.texture.width, Is.EqualTo(128), resourcePath);
            Assert.That(sprite.texture.height, Is.EqualTo(128), resourcePath);
            Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Trilinear),
                "Power-of-two defense icons use Trilinear + MipMaps so 18-21px downscales stay clean.");
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite.texture)) as TextureImporter;
            Assert.That(importer, Is.Not.Null, resourcePath);
            Assert.That(importer.mipmapEnabled, Is.True, resourcePath);
            Assert.That(importer.alphaIsTransparency, Is.True, resourcePath);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), resourcePath);
        }

        [Test]
        public void DefenseTextColor_ShowsRaisedAndLoweredAgainstOriginal()
        {
            Assert.That(TileTextView.ResolveDefenseTextColor(20, 20), Is.EqualTo(Color.white));
            Assert.That(TileTextView.ResolveDefenseTextColor(30, 20), Is.EqualTo(TileTextView.DefenseRaisedTextColor));
            Assert.That(TileTextView.ResolveDefenseTextColor(0, 20), Is.EqualTo(TileTextView.DefenseLoweredTextColor));
        }
    }
}
