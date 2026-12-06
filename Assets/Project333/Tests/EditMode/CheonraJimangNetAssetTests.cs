using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class CheonraJimangNetAssetTests
    {
        private const string Sheet = "Assets/Project333/Resources/Project333/SpellEffects/CheonraJimangNet.png";

        [Test]
        public void NetLoopIsFourPointImportedUnitCells()
        {
            var importer = AssetImporter.GetAtPath(Sheet) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            var sprites = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            Assert.That(sprites.Length, Is.EqualTo(4));
            for (var i = 0; i < 4; i++)
            {
                Assert.That(sprites[i].name, Is.EqualTo("CheonraJimangNet_" + i));
                Assert.That(sprites[i].rect, Is.EqualTo(new Rect(i * 512, 0, 512, 512)));
                Assert.That(sprites[i].pivot, Is.EqualTo(new Vector2(256, 256)));
            }
            var runtime = Resources.LoadAll<Sprite>("Project333/SpellEffects/CheonraJimangNet");
            Assert.That(runtime.Length, Is.EqualTo(4));
        }
    }
}
