using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class HidingStatusVfxAssetTests
    {
        private const string Folder = "Assets/Project333/Resources/Project333/StatusEffects/Hiding/";
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type VfxType => typeof(TileTextView).Assembly.GetType("Project333.Runtime.Presentation.Battle.HidingStatusVfx", true);

        [TestCase("Enter", 5)]
        [TestCase("Loop", 6)]
        [TestCase("Reveal", 5)]
        public void SheetIsPointImportedFullUnitCells(string name, int count)
        {
            var path = Folder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            Assert.That(sprites.Length, Is.EqualTo(count));
            for (var i = 0; i < count; i++)
            {
                Assert.That(sprites[i].name, Is.EqualTo(name + "_" + i));
                Assert.That(sprites[i].rect, Is.EqualTo(new Rect(i * 512, 0, 512, 512)));
                Assert.That(sprites[i].pivot, Is.EqualTo(new Vector2(256, 256)));
            }
        }

        [TestCase("EnterFrames", 5)]
        [TestCase("LoopFrames", 6)]
        [TestCase("RevealFrames", 5)]
        public void ComponentLoadsOrderedFramesFromResources(string property, int count)
        {
            var frames = (IReadOnlyList<Sprite>)VfxType.GetProperty(property, Static).GetValue(null);
            Assert.That(frames.Count, Is.EqualTo(count));
            for (var i = 1; i < frames.Count; i++)
                Assert.That(string.CompareOrdinal(frames[i - 1].name, frames[i].name), Is.LessThan(0));
        }
    }
}
