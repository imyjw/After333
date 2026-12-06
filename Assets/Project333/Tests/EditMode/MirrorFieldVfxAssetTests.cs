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
    public sealed class MirrorFieldVfxAssetTests
    {
        private const string Folder = "Assets/Project333/Resources/Project333/Presentation/MirrorField/";
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type VfxType => typeof(TileTextView).Assembly.GetType("Project333.Runtime.Presentation.Battle.MirrorFieldVfx", true);

        [TestCase("Mirror", "MirrorFrames", 8, 512, 512)]
        [TestCase("Beam", "BeamFrames", 3, 384, 64)]
        [TestCase("Hit", "HitFrames", 4, 256, 256)]
        public void SheetIsPointImportedAndLoadsInOrder(string name, string property, int count, int w, int h)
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
                Assert.That(sprites[i].rect, Is.EqualTo(new Rect(i * w, 0, w, h)));
            var frames = (IReadOnlyList<Sprite>)VfxType.GetProperty(property, Static).GetValue(null);
            Assert.That(frames.Select(f => f.name), Is.EqualTo(sprites.Select(s => s.name)));
        }

        [Test]
        public void MirrorAppearsReflectsThenShattersInOrder()
        {
            Assert.That(VfxType.GetField("CardId", Static).GetValue(null),
                Is.EqualTo(Project333.Runtime.Infrastructure.Data.TrapMirrorFieldCardRules.CardId));
            var frameAt = VfxType.GetMethod("MirrorFrameAt", Static);
            int At(float t) => (int)frameAt.Invoke(null, new object[] { t });
            var reflect = (float)VfxType.GetField("ReflectAt", Static).GetValue(null);
            var impact = (float)VfxType.GetField("ImpactDelaySeconds", Static).GetValue(null);
            var total = (float)VfxType.GetField("TotalDuration", Static).GetValue(null);
            Assert.That(At(0f), Is.EqualTo(0));
            Assert.That(At(reflect + .01f), Is.EqualTo(5));
            Assert.That(At(impact + .01f), Is.EqualTo(6));
            Assert.That(At(impact + .15f), Is.EqualTo(7));
            Assert.That(At(total + 1f), Is.EqualTo(-1));
            Assert.That(impact, Is.GreaterThan(reflect));
            Assert.That(total, Is.LessThan(1.5f));
        }
    }
}
