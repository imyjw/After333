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
    public sealed class TrapReturnVfxAssetTests
    {
        private const string Folder = "Assets/Project333/Resources/Project333/Presentation/TrapReturn/";
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type VfxType => typeof(TileTextView).Assembly.GetType("Project333.Runtime.Presentation.Battle.TrapReturnVfx", true);

        [TestCase("Surround", "SurroundFrames")]
        [TestCase("Vanish", "VanishFrames")]
        public void SheetIsSixPointImportedUnitCells(string name, string property)
        {
            var path = Folder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            Assert.That(sprites.Length, Is.EqualTo(6));
            for (var i = 0; i < 6; i++)
                Assert.That(sprites[i].rect, Is.EqualTo(new Rect(i * 512, 0, 512, 512)));
            var frames = (IReadOnlyList<Sprite>)VfxType.GetProperty(property, Static).GetValue(null);
            Assert.That(frames.Select(f => f.name), Is.EqualTo(sprites.Select(s => s.name)));
        }

        [Test]
        public void CardIdMatchesTrapReturnAndSequenceFollowsTheAttackClip()
        {
            Assert.That(VfxType.GetField("CardId", Static).GetValue(null),
                Is.EqualTo(Project333.Runtime.Infrastructure.Data.TrapReturnCardRules.CardId));
            var estimate = (float)VfxType.GetMethod("EstimateDuration", Static).Invoke(null, new object[] { null });
            var surround = (float)VfxType.GetField("SurroundDuration", Static).GetValue(null);
            var vanish = (float)VfxType.GetField("VanishDuration", Static).GetValue(null);
            var fallback = (float)VfxType.GetField("FallbackAttackDuration", Static).GetValue(null);
            Assert.That(estimate, Is.EqualTo(fallback + surround + vanish).Within(1e-4f));
        }
    }
}
