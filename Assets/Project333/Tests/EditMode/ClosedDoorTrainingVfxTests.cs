using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class ClosedDoorTrainingVfxTests
    {
        private const string Folder = "Assets/Project333/Resources/Project333/StatusEffects/ClosedDoorTraining/";
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type VfxType => typeof(TileTextView).Assembly.GetType("Project333.Runtime.Presentation.Battle.ClosedDoorTrainingVfx", true);

        [TestCase("Meditate", "MeditateFrames", 2)]
        [TestCase("Aura", "AuraFrames", 6)]
        public void SheetIsPointImportedUnitCells(string name, string property, int count)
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
                Assert.That(sprites[i].rect, Is.EqualTo(new Rect(i * 512, 0, 512, 512)));
            var frames = (IReadOnlyList<Sprite>)VfxType.GetProperty(property, Static).GetValue(null);
            Assert.That(frames.Select(f => f.name), Is.EqualTo(sprites.Select(s => s.name)));
        }

        [Test]
        public void OnlyMasterIdleFramesSwapToTheMeditationPose()
        {
            var map = VfxType.GetMethod("MeditateFrameFor", Static);
            int Frame(string textureName, string spriteName)
            {
                var texture = new Texture2D(4, 4) { name = textureName };
                var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.one * .5f);
                sprite.name = spriteName;
                try { return (int)map.Invoke(null, new object[] { sprite }); }
                finally { Object.DestroyImmediate(sprite); Object.DestroyImmediate(texture); }
            }
            Assert.That(Frame("Idle", "Idle_0"), Is.EqualTo(0));
            Assert.That(Frame("Idle", "Idle_1"), Is.EqualTo(1));
            Assert.That(Frame("BeAttacked", "BeAttacked_0"), Is.EqualTo(-1));
            Assert.That(Frame("Attack", "Attack_1"), Is.EqualTo(-1));
            Assert.That((int)map.Invoke(null, new object[] { null }), Is.EqualTo(-1));
        }
    }
}
