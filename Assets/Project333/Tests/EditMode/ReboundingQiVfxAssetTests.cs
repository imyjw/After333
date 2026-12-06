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
    public sealed class ReboundingQiVfxAssetTests
    {
        private const string Folder = "Assets/Project333/Resources/Project333/Presentation/ReboundingQi/";
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type VfxType => typeof(TileTextView).Assembly.GetType("Project333.Runtime.Presentation.Battle.ReboundingQiVfx", true);

        [TestCase("Shield", "ShieldFrames", 8, 512)]
        [TestCase("Palm", "PalmFrames", 3, 192)]
        [TestCase("Hit", "HitFrames", 4, 256)]
        public void SheetIsPointImportedAndLoadsInOrder(string name, string property, int count, int cell)
        {
            var path = Folder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            Assert.That(sprites.Length, Is.EqualTo(count));
            for (var i = 0; i < count; i++)
                Assert.That(sprites[i].rect, Is.EqualTo(new Rect(i * cell, 0, cell, cell)));
            var frames = (IReadOnlyList<Sprite>)VfxType.GetProperty(property, Static).GetValue(null);
            Assert.That(frames.Select(f => f.name), Is.EqualTo(sprites.Select(s => s.name)));
        }

        [Test]
        public void PalmLandsAfterTheShieldFlashAndBeforeTheEffectEnds()
        {
            Assert.That(VfxType.GetField("CardId", Static).GetValue(null),
                Is.EqualTo(Project333.Runtime.Infrastructure.Data.ReboundingQiCardRules.CardId));
            var launch = (float)VfxType.GetField("LaunchAt", Static).GetValue(null);
            var impact = (float)VfxType.GetField("ImpactDelaySeconds", Static).GetValue(null);
            var total = (float)VfxType.GetField("TotalDuration", Static).GetValue(null);
            Assert.That(launch, Is.GreaterThan(0f));
            Assert.That(impact, Is.GreaterThan(launch));
            Assert.That(total, Is.GreaterThan(impact));
            Assert.That(total, Is.LessThan(1.5f));
        }
    }
}
